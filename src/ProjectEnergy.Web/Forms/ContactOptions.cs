using System.Net.Mail;

namespace ProjectEnergy.Web.Forms;

public sealed class ContactOptions
{
    public bool Enabled { get; set; }
    public bool PrivacyApproved { get; set; }
    public string PrivacyPolicyUrl { get; set; } = "";
    public Dictionary<string, string> PrivacyPolicyUrls { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public string Recipient { get; set; } = "";
    public SmtpOptions Smtp { get; set; } = new();

    public bool IsReady => IsReadyForCulture("pt") || IsReadyForCulture("en");

    public string PolicyUrl(string culture) => PrivacyPolicyUrls.TryGetValue(culture, out var url) ? url : PrivacyPolicyUrl;

    public bool IsReadyForCulture(string culture) => culture is "pt" or "en" && Enabled && PrivacyApproved &&
        IsSafePolicyUrl(PolicyUrl(culture)) &&
        MailAddress.TryCreate(Recipient, out _) && MailAddress.TryCreate(Smtp.From, out _) &&
        !string.IsNullOrWhiteSpace(Smtp.Host) && Smtp.Port is > 0 and <= 65535;

    private static bool IsSafePolicyUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url) || !url.StartsWith('/')) return false;
        var decoded = Uri.UnescapeDataString(url);
        return !decoded.StartsWith("//") && !decoded.Contains('\\') && !decoded.Any(char.IsControl);
    }
}

public sealed class SmtpOptions
{
    public string Host { get; set; } = "";
    public int Port { get; set; } = 587;
    public bool UseTls { get; set; } = true;
    public string From { get; set; } = "";
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
}
