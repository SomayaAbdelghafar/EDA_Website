using System.ComponentModel.DataAnnotations;
using EDA_Website.Data;

namespace EDA_Website.Models;

/// <summary>
/// The contact form. ErrorMessage and Display(Name) values are translation keys (Contact.json → Form / Validation):
/// ASP.NET Core's data-annotations localization looks them up in the visitor's language, for the labels,
/// the server-side checks and the in-browser validation messages alike.
/// The attachments are checked in the controller (Services/ContactAttachments.cs).
/// </summary>
public class ContactViewModel
{
    /// <summary>Value of the "other" choice in the service and building-type lists.</summary>
    public const string OtherService = "other";

    /// <summary>Value of the "site survey" choice in the service list (the home page's "request a site visit" button selects it).</summary>
    public const string SiteSurvey = "site-survey";

    /// <summary>Choices of the building-type list, in order; their names are in Contact.json → Facilities.</summary>
    public static readonly IReadOnlyList<string> FacilityTypes =
    [
        "villa", "apartment", "residential-building", "office", "retail", "restaurant", "hotel",
        "mosque", "hall", "healthcare", "education", "industrial", "government", OtherService
    ];

    /// <summary>The service-list value for <paramref name="value"/> (a service slug, site survey or other), or null if it is not one.</summary>
    public static string? ServiceChoice(string? value) =>
        string.Equals(value, SiteSurvey, StringComparison.OrdinalIgnoreCase) ? SiteSurvey
        : string.Equals(value, OtherService, StringComparison.OrdinalIgnoreCase) ? OtherService
        : CompanyData.FindService(value)?.Slug;

    /// <summary>The building-type value for <paramref name="value"/>, or null if it is not one.</summary>
    public static string? FacilityChoice(string? value) =>
        FacilityTypes.FirstOrDefault(f => string.Equals(f, value, StringComparison.OrdinalIgnoreCase));

    [Required(ErrorMessage = "Contact.Validation.NameRequired")]
    [StringLength(100, ErrorMessage = "Contact.Validation.NameTooLong")]
    [Display(Name = "Contact.Form.Name")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Contact.Validation.PhoneRequired")]
    [RegularExpression(@"^[0-9+\s\-]{9,16}$", ErrorMessage = "Contact.Validation.PhoneInvalid")]
    [Display(Name = "Contact.Form.Phone")]
    public string Phone { get; set; } = "";

    [Required(ErrorMessage = "Contact.Validation.CityRequired")]
    [StringLength(100, ErrorMessage = "Contact.Validation.CityTooLong")]
    [Display(Name = "Contact.Form.City")]
    public string? City { get; set; }

    /// <summary>Slug of the chosen service (see CompanyData.Services), <see cref="SiteSurvey"/> or <see cref="OtherService"/>.</summary>
    [Required(ErrorMessage = "Contact.Validation.ServiceRequired")]
    [StringLength(100, ErrorMessage = "Contact.Validation.ServiceInvalid")]
    [Display(Name = "Contact.Form.Service")]
    public string? Service { get; set; }

    /// <summary>One of <see cref="FacilityTypes"/>.</summary>
    [Required(ErrorMessage = "Contact.Validation.FacilityRequired")]
    [StringLength(50, ErrorMessage = "Contact.Validation.FacilityInvalid")]
    [Display(Name = "Contact.Form.Facility")]
    public string? FacilityType { get; set; }

    [Required(ErrorMessage = "Contact.Validation.MessageRequired")]
    [StringLength(2000, MinimumLength = 10, ErrorMessage = "Contact.Validation.MessageLength")]
    [Display(Name = "Contact.Form.Message")]
    public string Message { get; set; } = "";

    /// <summary>Optional plan or photos (rules: Services/ContactAttachments.cs).</summary>
    [Display(Name = "Contact.Form.Attachments")]
    public List<IFormFile> Attachments { get; set; } = [];

    [EmailAddress(ErrorMessage = "Contact.Validation.EmailInvalid")]
    [StringLength(150, ErrorMessage = "Contact.Validation.EmailTooLong")]
    [Display(Name = "Contact.Form.Email")]
    public string? Email { get; set; }

    /// <summary>Honeypot: hidden from visitors, so only spam bots fill it in.</summary>
    public string? Website { get; set; }
}
