using System.ComponentModel.DataAnnotations;

namespace ProjectEnergy.Web.Forms;

public sealed class ContactRequest
{
    [Required, StringLength(120)] public string Name { get; set; } = "";
    [StringLength(160)] public string? Company { get; set; }
    [Required, EmailAddress, StringLength(254)] public string Email { get; set; } = "";
    [StringLength(40)] public string? Phone { get; set; }
    [Required, RegularExpression("^(quote|general|partnership)$")] public string EnquiryType { get; set; } = "quote";
    [Required, StringLength(5000, MinimumLength = 10)] public string Message { get; set; } = "";
    [Range(typeof(bool), "true", "true")] public bool Consent { get; set; }
    [StringLength(200)] public string? Website { get; set; } // Honeypot; utilizadores deixam vazio.
    [RegularExpression("^(pt|en)$")] public string Culture { get; set; } = "pt";
    public string ReturnUrl { get; set; } = "/pt/";
}
