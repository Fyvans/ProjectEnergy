using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Extensions;

namespace ProjectEnergy.Web.Content;

/// <summary>Identidade editorial independente da posição, título ou URL da página.</summary>
public static class SectionLinks
{
    public const string About = "about";
    public const string Hseq = "hseq";
    public const string LocalContent = "local-content";

    public sealed record Candidate(Guid Key, string? Role, bool IsDemo, string? EnglishName);

    public static string? DemoRole(string? englishName) => englishName?.Trim() switch
    {
        "About Us" => About,
        "HSEQ" => Hseq,
        "Local Content" => LocalContent,
        _ => null,
    };

    public static Guid? SelectKey(IEnumerable<Candidate> candidates, string role)
    {
        var pages = candidates.ToArray();
        var explicitMatches = pages.Where(p => string.Equals(p.Role?.Trim(), role, StringComparison.OrdinalIgnoreCase)).ToArray();
        if (explicitMatches.Length > 0) return explicitMatches.Length == 1 ? explicitMatches[0].Key : null;
        // Compatibilidade com a demonstração anterior à propriedade. Nunca adivinhar conteúdo real.
        var legacyMatches = pages.Where(p => p.IsDemo && string.IsNullOrWhiteSpace(p.Role) && DemoRole(p.EnglishName) == role).ToArray();
        return legacyMatches.Length == 1 ? legacyMatches[0].Key : null;
    }

    public static IPublishedContent? Find(IPublishedContent home, string role)
    {
        var children = home.Children().Where(p => p.ContentType.Alias == ContentAliases.ContentPage).ToArray();
        var key = SelectKey(children.Select(p => new Candidate(p.Key,
            p.Value<string>(ContentAliases.Props.SectionRole), p.Value<bool>(ContentAliases.Props.IsDemoContent), p.Name("en"))), role);
        return key is null ? null : children.FirstOrDefault(p => p.Key == key);
    }
}
