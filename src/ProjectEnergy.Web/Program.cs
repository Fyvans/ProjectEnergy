using System.Net;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.DataProtection;
using System.Security.Cryptography;
using ProjectEnergy.Web.Infrastructure;
using ProjectEnergy.Web.Forms;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

#if DEBUG
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);
#endif

// Configuração específica da máquina publicada; não entra no Git nem em dotnet publish.
var hostConfiguration = Environment.GetEnvironmentVariable("PROJECTENERGY_CONFIG");
if (!string.IsNullOrWhiteSpace(hostConfiguration))
{
    builder.Configuration.AddJsonFile(Path.GetFullPath(hostConfiguration), optional: false, reloadOnChange: false);
    builder.Configuration.AddEnvironmentVariables();
}

var dataDirectory = Path.Combine(builder.Environment.ContentRootPath, "umbraco", "Data");
builder.Services.AddDataProtection().SetApplicationName("ProjectEnergy.Web")
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(dataDirectory, "DataProtectionKeys")));
// Evitar que Umbraco gere uma chave e a escreva no appsettings.json versionado.
if (string.IsNullOrWhiteSpace(builder.Configuration["Umbraco:CMS:Imaging:HMACSecretKey"]))
{
    if (!builder.Environment.IsDevelopment())
        throw new InvalidOperationException("Defina Umbraco:CMS:Imaging:HMACSecretKey na configuração privada da máquina.");
    Directory.CreateDirectory(dataDirectory);
    var keyPath = Path.Combine(dataDirectory, "image-hmac.key");
    if (!File.Exists(keyPath)) File.WriteAllText(keyPath, Convert.ToBase64String(RandomNumberGenerator.GetBytes(64)));
    builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        { ["Umbraco:CMS:Imaging:HMACSecretKey"] = File.ReadAllText(keyPath).Trim() });
}

builder.Services.AddOptions<SiteOptions>().BindConfiguration("Site")
    .Validate(o => string.IsNullOrEmpty(o.PublicBaseUrl) ||
        (Uri.TryCreate(o.PublicBaseUrl, UriKind.Absolute, out var uri) && uri.Scheme == "https" &&
         uri.AbsolutePath == "/" && string.IsNullOrEmpty(uri.Query) && string.IsNullOrEmpty(uri.Fragment) &&
         string.IsNullOrEmpty(uri.UserInfo)), "Site:PublicBaseUrl tem de ser uma origem HTTPS sem caminho.")
    .ValidateOnStart();
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = 1;
    options.KnownProxies.Add(IPAddress.Loopback);
    options.KnownProxies.Add(IPAddress.IPv6Loopback);
});
builder.Services.Configure<ContactOptions>(builder.Configuration.GetSection("Contact"));
builder.Services.AddTransient<IContactDelivery, SmtpContactDelivery>();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("contact", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5, Window = TimeSpan.FromMinutes(10), QueueLimit = 0,
        }));
});

builder.CreateUmbracoBuilder()
    .AddBackOffice()
    .AddWebsite()
    .AddComposers()
    .Build();

WebApplication app = builder.Build();

await app.BootUmbracoAsync();

// Apenas o cloudflared local é um proxy de confiança; nunca aceitar cabeçalhos de qualquer origem.
app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler(handler => handler.Run(async context =>
    {
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.Headers.CacheControl = "no-store";
        await context.Response.WriteAsync("Serviço temporariamente indisponível. / Service temporarily unavailable.");
    }));
    app.UseHsts();
}

app.UseHttpsRedirection();

// Pré-visualização por túnel: palavra-passe obrigatória e backoffice inacessível para pedidos externos.
app.UseMiddleware<ProjectEnergy.Web.Infrastructure.PreviewAccessMiddleware>();
app.Use(async (context, next) =>
{
    var site = context.RequestServices.GetRequiredService<Microsoft.Extensions.Options.IOptions<SiteOptions>>().Value;
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    if (!site.CanIndex) context.Response.Headers["X-Robots-Tag"] = "noindex, nofollow";
    await next();
});

// O site vive em /pt e /en (domínios configurados no Umbraco); a raiz encaminha para o idioma por omissão.
app.Use(async (context, next) =>
{
    if (context.Request.Path == "/")
    {
        context.Response.Redirect("/pt/");
        return;
    }

    await next();
});

app.UseRouting();
app.UseRateLimiter();

app.UseUmbraco()
    .WithMiddleware(u =>
    {
        u.UseBackOffice();
        u.UseWebsite();
    })
    .WithEndpoints(u =>
    {
        u.UseBackOfficeEndpoints();
        u.UseWebsiteEndpoints();
    });

app.MapControllers();

await app.RunAsync();
