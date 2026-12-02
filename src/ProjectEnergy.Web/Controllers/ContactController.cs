using System.Net.Mail;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using ProjectEnergy.Web.Forms;

namespace ProjectEnergy.Web.Controllers;

public sealed class ContactController(IOptions<ContactOptions> options, IContactDelivery delivery,
    ILogger<ContactController> logger) : Controller
{
    [HttpPost("/forms/contact")]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("contact")]
    [RequestSizeLimit(32_768)]
    public async Task<IActionResult> Submit(ContactRequest request, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        if (!options.Value.IsReadyForCulture(request.Culture)) return StatusCode(StatusCodes.Status503ServiceUnavailable);

        // Só o estado é colocado no cookie de TempData. Nunca os dados preenchidos.
        var result = "invalid";
        if (!string.IsNullOrEmpty(request.Website)) result = "sent";
        else if (ModelState.IsValid)
        {
            try
            {
                await delivery.SendAsync(request, cancellationToken);
                result = "sent";
            }
            catch (Exception error) when (error is SmtpException or OperationCanceledException or FormatException)
            {
                // Não registar a exceção: fornecedores SMTP podem incluir endereços pessoais na mensagem.
                logger.LogWarning("Envio do formulário de contacto falhou ({ErrorType}).", error.GetType().Name);
                result = "failed";
            }
        }

        TempData["ContactResult"] = result;
        var returnUrl = Url.IsLocalUrl(request.ReturnUrl) &&
            (request.ReturnUrl.StartsWith("/pt/", StringComparison.Ordinal) || request.ReturnUrl.StartsWith("/en/", StringComparison.Ordinal))
            ? request.ReturnUrl : "/pt/";
        return LocalRedirect(returnUrl + "#contact-form");
    }
}
