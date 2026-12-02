using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Services;

namespace ProjectEnergy.Web.Controllers;

public sealed class HealthController(IRuntimeState runtime, IPublishedContentQuery content) : Controller
{
    [HttpGet("/health/ready")]
    public IActionResult Ready()
    {
        Response.Headers.CacheControl = "no-store";
        return runtime.Level == RuntimeLevel.Run && content.ContentAtRoot().Any()
            ? Ok(new { status = "ready" }) : StatusCode(503, new { status = "not-ready" });
    }
}
