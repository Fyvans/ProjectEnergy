using System.ComponentModel.DataAnnotations;
using System.Net.Mail;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ProjectEnergy.Web.Controllers;
using ProjectEnergy.Web.Forms;
using ProjectEnergy.Web.Infrastructure;
using Xunit;

namespace ProjectEnergy.Web.Tests;

public class ContactTests
{
    private sealed class Sender(bool fail = false) : IContactDelivery
    {
        public int Calls { get; private set; }
        public Task SendAsync(ContactRequest request, CancellationToken cancellationToken)
        {
            Calls++; if (fail) throw new SmtpException("not logged"); return Task.CompletedTask;
        }
    }
    private sealed class TempProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }
    private static ContactOptions Ready() => new()
    {
        Enabled = true, PrivacyApproved = true, PrivacyPolicyUrl = "/pt/privacidade/", Recipient = "team@example.test",
        Smtp = new() { Host = "smtp.example.test", From = "website@example.test" },
    };
    private static ContactRequest Valid() => new() { Name = "Test", Email = "visitor@example.test", Message = "Pedido para testar", Consent = true, ReturnUrl = "/pt/contacto/" };
    private static ContactController Controller(Sender sender, ContactOptions? options = null)
    {
        var context = new DefaultHttpContext();
        var controller = new ContactController(Options.Create(options ?? Ready()), sender, NullLogger<ContactController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = context },
            TempData = new TempDataDictionary(context, new TempProvider()),
        };
        controller.Url = new UrlHelper(new ActionContext(context, new Microsoft.AspNetCore.Routing.RouteData(), new Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor()));
        return controller;
    }
    [Fact] public void MissingConsentAndInvalidEmailAreRejectedByModelValidation()
    {
        var request = Valid(); request.Email = "invalid"; request.Consent = false;
        var results = new List<ValidationResult>();
        Assert.False(Validator.TryValidateObject(request, new ValidationContext(request), results, true));
        Assert.Contains(results, r => r.MemberNames.Contains("Email"));
        Assert.Contains(results, r => r.MemberNames.Contains("Consent"));
    }
    [Fact] public async Task InvalidModelDoesNotSend()
    {
        var sender = new Sender(); var controller = Controller(sender); controller.ModelState.AddModelError("Email", "invalid");
        await controller.Submit(Valid(), default); Assert.Equal(0, sender.Calls); Assert.Equal("invalid", controller.TempData["ContactResult"]);
    }
    [Fact] public async Task DisabledContactDoesNotSend()
    {
        var sender = new Sender(); var controller = Controller(sender, new ContactOptions());
        var result = Assert.IsType<StatusCodeResult>(await controller.Submit(Valid(), default));
        Assert.Equal(503, result.StatusCode); Assert.Equal(0, sender.Calls);
    }
    [Fact] public async Task HoneypotDoesNotSend()
    {
        var sender = new Sender(); var controller = Controller(sender); var request = Valid(); request.Website = "spam";
        await controller.Submit(request, default); Assert.Equal(0, sender.Calls);
    }
    [Fact] public async Task SuccessfulSubmissionOnlyStoresStatusAndRejectsExternalReturnUrl()
    {
        var sender = new Sender(); var controller = Controller(sender); var request = Valid(); request.ReturnUrl = "https://attacker.test";
        var result = Assert.IsType<LocalRedirectResult>(await controller.Submit(request, default));
        Assert.Equal(1, sender.Calls); Assert.Equal("/pt/#contact-form", result.Url);
        Assert.Single(controller.TempData); Assert.Equal("sent", controller.TempData["ContactResult"]);
    }
    [Fact] public async Task SmtpFailureIsNotReportedAsSuccess()
    {
        var controller = Controller(new Sender(true)); await controller.Submit(Valid(), default);
        Assert.Equal("failed", controller.TempData["ContactResult"]);
    }
    [Fact] public void PrivacyApprovalIsRequiredEvenWithSmtpConfigured()
    {
        var settings = Ready(); settings.PrivacyApproved = false; Assert.False(settings.IsReady);
    }
    [Fact] public void IndexingRequiresExplicitLaunchAndHttpsOrigin()
    {
        var site = new SiteOptions { AllowIndexing = true, PublicBaseUrl = "https://example.ao" };
        Assert.False(site.CanIndex); site.PreviewEnabled = false; Assert.True(site.CanIndex);
        site.PublicBaseUrl = "http://example.ao"; Assert.False(site.CanIndex);
    }
}
