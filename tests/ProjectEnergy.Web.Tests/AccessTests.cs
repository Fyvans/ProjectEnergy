using System.Net;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ProjectEnergy.Web.Infrastructure;
using Xunit;

namespace ProjectEnergy.Web.Tests;

public class AccessTests
{
    private static DefaultHttpContext Request(string path = "/pt/", string host = "example.ao", string ip = "203.0.113.5")
    {
        var context = new DefaultHttpContext();
        context.Request.Path = path;
        context.Request.Host = new HostString(host);
        context.Connection.RemoteIpAddress = IPAddress.Parse(ip);
        return context;
    }

    private static Task Run(DefaultHttpContext context, bool preview = true, string? password = "secret")
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            { ["Preview:Password"] = password }).Build();
        return new PreviewAccessMiddleware(c => { c.Response.StatusCode = 204; return Task.CompletedTask; },
            config, Options.Create(new SiteOptions { PreviewEnabled = preview }), NullLogger<PreviewAccessMiddleware>.Instance)
            .InvokeAsync(context);
    }

    [Fact] public async Task ProductionAllowsPublicWebsite()
    {
        var context = Request(); await Run(context, preview: false);
        Assert.Equal(204, context.Response.StatusCode);
    }
    [Theory]
    [InlineData(true)] [InlineData(false)]
    public async Task ExternalBackofficeIsHiddenInBothModes(bool preview)
    {
        var context = Request("/umbraco/management/api/v1/security"); await Run(context, preview);
        Assert.Equal(404, context.Response.StatusCode);
    }
    [Fact] public async Task LocalHostHeaderCannotBypassProtectionFromRemoteConnection()
    {
        var context = Request(host: "localhost"); await Run(context);
        Assert.Equal(401, context.Response.StatusCode);
    }
    [Fact] public async Task DirectLocalAdminWorks()
    {
        var context = Request("/umbraco", "localhost", "127.0.0.1"); await Run(context);
        Assert.Equal(204, context.Response.StatusCode);
    }
    [Fact] public async Task CloudflareRequestCannotBecomeLocalAdmin()
    {
        var context = Request("/umbraco", "localhost", "127.0.0.1"); context.Request.Headers["Cf-Ray"] = "test";
        await Run(context, preview: false); Assert.Equal(404, context.Response.StatusCode);
    }
    [Fact] public async Task PreviewFailsClosedWithoutPassword()
    {
        var context = Request(); await Run(context, password: null);
        Assert.Equal(403, context.Response.StatusCode);
    }
    [Theory]
    [InlineData("Basic !!!", 401)]
    [InlineData("Basic c2VjcmV0", 401)] // Sem separador username:password.
    [InlineData("Basic dXNlcjpzZWNyZXQ=", 204)]
    public async Task BasicAuthenticationRejectsMalformedCredentials(string authorization, int status)
    {
        var context = Request(); context.Request.Headers.Authorization = authorization; await Run(context);
        Assert.Equal(status, context.Response.StatusCode);
        Assert.Equal("no-store", context.Response.Headers.CacheControl.ToString());
    }
    [Theory]
    [InlineData("127.0.0.1", "https")]
    [InlineData("203.0.113.9", "http")]
    public async Task ForwardedHttpsIsAcceptedOnlyFromLocalProxy(string ip, string expectedScheme)
    {
        var context = Request(ip: ip); context.Request.Scheme = "http";
        context.Request.Headers["X-Forwarded-Proto"] = "https";
        var options = new ForwardedHeadersOptions { ForwardedHeaders = ForwardedHeaders.XForwardedProto };
        options.KnownProxies.Add(IPAddress.Loopback);
        await new ForwardedHeadersMiddleware(_ => Task.CompletedTask, NullLoggerFactory.Instance, Options.Create(options)).Invoke(context);
        Assert.Equal(expectedScheme, context.Request.Scheme);
    }
}
