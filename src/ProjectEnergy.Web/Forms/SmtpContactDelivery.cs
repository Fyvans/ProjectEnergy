using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;

namespace ProjectEnergy.Web.Forms;

public interface IContactDelivery
{
    Task SendAsync(ContactRequest request, CancellationToken cancellationToken);
}

/// <summary>Envio em texto simples, sem guardar dados pessoais em logs, cookies ou ficheiros.</summary>
public sealed class SmtpContactDelivery(IOptions<ContactOptions> options) : IContactDelivery
{
    public async Task SendAsync(ContactRequest request, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (!settings.IsReadyForCulture(request.Culture)) throw new InvalidOperationException("Contacto não configurado para este idioma.");

        using var message = new MailMessage(settings.Smtp.From, settings.Recipient)
        {
            Subject = $"Project Energy — {request.EnquiryType}",
            Body = $"Nome: {request.Name}\nEmpresa: {request.Company}\nEmail: {request.Email}\nTelefone: {request.Phone}\nIdioma: {request.Culture}\nConsentimento: sim\n\n{request.Message}",
            IsBodyHtml = false,
        };
        message.ReplyToList.Add(new MailAddress(request.Email));
        using var smtp = new SmtpClient(settings.Smtp.Host, settings.Smtp.Port)
        {
            EnableSsl = settings.Smtp.UseTls,
            UseDefaultCredentials = false,
        };
        if (!string.IsNullOrWhiteSpace(settings.Smtp.Username))
            smtp.Credentials = new NetworkCredential(settings.Smtp.Username, settings.Smtp.Password);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(15));
        await smtp.SendMailAsync(message, timeout.Token);
    }
}
