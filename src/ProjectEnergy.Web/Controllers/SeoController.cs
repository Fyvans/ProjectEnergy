using System.Xml.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using ProjectEnergy.Web.Content;
using ProjectEnergy.Web.Infrastructure;
using Umbraco.Cms.Core;
using Umbraco.Extensions;

namespace ProjectEnergy.Web.Controllers;

public sealed class SeoController(IOptions<SiteOptions> site, IPublishedContentQuery content) : Controller
{
    [HttpGet("/robots.txt")]
    public IActionResult Robots() => Content(site.Value.CanIndex
        ? $"User-agent: *\nDisallow: /umbraco/\nDisallow: /forms/\nSitemap: {site.Value.AbsoluteUrl("/sitemap.xml")}\n"
        : "User-agent: *\nDisallow: /\n", "text/plain");

    [HttpGet("/sitemap.xml")]
    public IActionResult Sitemap()
    {
        if (!site.Value.CanIndex) return NotFound();
        XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
        var urls = content.ContentAtRoot().SelectMany(root => root.DescendantsOrSelf())
            .Where(page => page.TemplateId > 0 && !page.Value<bool>(ContentAliases.Props.IsDemoContent))
            .SelectMany(page => page.Cultures.Keys.Select(culture => page.Url(culture: culture)))
            .Where(url => url.StartsWith('/') && url != "#").Distinct()
            .Select(url => new XElement(ns + "url", new XElement(ns + "loc", site.Value.AbsoluteUrl(url))));
        return Content(new XDocument(new XElement(ns + "urlset", urls)).ToString(), "application/xml");
    }
}
