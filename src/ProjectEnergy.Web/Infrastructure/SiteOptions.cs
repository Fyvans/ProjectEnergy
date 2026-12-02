namespace ProjectEnergy.Web.Infrastructure;

/// <summary>Publicação é uma decisão explícita, independente de ASPNETCORE_ENVIRONMENT.</summary>
public sealed class SiteOptions
{
    public bool PreviewEnabled { get; set; } = true;
    public bool AllowIndexing { get; set; }
    public string PublicBaseUrl { get; set; } = "";
    public bool SeedDemoContent { get; set; } = true;

    public bool CanIndex => !PreviewEnabled && AllowIndexing &&
        Uri.TryCreate(PublicBaseUrl, UriKind.Absolute, out var uri) && uri.Scheme == "https";

    public string AbsoluteUrl(string path) => string.IsNullOrWhiteSpace(PublicBaseUrl)
        ? path : PublicBaseUrl.TrimEnd('/') + "/" + path.TrimStart('/');
}
