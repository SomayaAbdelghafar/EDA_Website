using System.Diagnostics;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using Microsoft.AspNetCore.Mvc;
using EDA_Website.Data;
using EDA_Website.Localization;
using EDA_Website.Models;
using EDA_Website.Services;

namespace EDA_Website.Controllers;

public class HomeController(ILogger<HomeController> logger, IWebHostEnvironment env, ContactEmailSender emailSender) : Controller
{
    private static readonly SemaphoreSlim FileLock = new(1, 1);

    // Keep Arabic readable in the stored file instead of \uXXXX escapes
    private static readonly JsonSerializerOptions JsonOptions = new() { Encoder = JavaScriptEncoder.Create(UnicodeRanges.All) };

    [Route("")]
    public IActionResult Index() => View();

    [Route("about")]
    public IActionResult About() => View();

    [Route("services")]
    public IActionResult Services() => View();

    /// <summary>One page per service, so each can rank for its own searches (e.g. صيانة تكييف مركزي جدة).</summary>
    [Route("services/{slug}")]
    public IActionResult ServiceDetails(string slug)
    {
        var service = CompanyData.FindService(slug);
        return service is null ? NotFound() : View(service);
    }

    /// <summary>
    /// ?service={slug} preselects that service: a service's "request this service" button, or "site-survey" from the
    /// home page's "request a site visit" button. Those buttons link to /contact#request, which opens the form directly.
    /// </summary>
    [HttpGet("contact")]
    public IActionResult Contact(string? service)
    {
        var model = new ContactViewModel { Service = ContactViewModel.ServiceChoice(service) };
        return View(model);
    }

    [HttpPost("contact")]
    [ValidateAntiForgeryToken]
    // Room for the optional attachments (a plan or photos), on this form only
    [RequestSizeLimit(ContactAttachments.MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = ContactAttachments.MaxRequestBytes)]
    public async Task<IActionResult> Contact(ContactViewModel model)
    {
        // The two lists send fixed values; anything else did not come from the form
        if (!string.IsNullOrEmpty(model.Service))
        {
            model.Service = ContactViewModel.ServiceChoice(model.Service);
            if (model.Service is null)
                ModelState.AddModelError(nameof(model.Service), Translations.Get("Contact.Validation.ServiceInvalid"));
        }
        if (!string.IsNullOrEmpty(model.FacilityType))
        {
            model.FacilityType = ContactViewModel.FacilityChoice(model.FacilityType);
            if (model.FacilityType is null)
                ModelState.AddModelError(nameof(model.FacilityType), Translations.Get("Contact.Validation.FacilityInvalid"));
        }

        model.Attachments = ContactAttachments.Chosen(model.Attachments);
        if (await ContactAttachments.FindProblemAsync(model.Attachments, HttpContext.RequestAborted) is { } problem)
            ModelState.AddModelError(nameof(model.Attachments), problem);

        if (!ModelState.IsValid)
            return View(model);

        var receivedAt = DateTimeOffset.UtcNow;
        var isSpam = !string.IsNullOrWhiteSpace(model.Website);
        logger.LogInformation("Contact request from {Name} ({Phone}) about {Service} for a {FacilityType}, {Attachments} attachment(s)",
            model.Name, model.Phone, model.Service, model.FacilityType, model.Attachments.Count);

        // A backup copy goes to App_Data/contact-messages.jsonl so a request is never lost, even if email fails
        // (the attachments' names only: the files themselves are only e-mailed)
        await SaveCopyAsync(model, receivedAt, isSpam);

        if (isSpam)
        {
            // The hidden honeypot field was filled in: act as if it worked so the bot moves on, but don't email it
            logger.LogWarning("Contact request from {Name} looks like spam (honeypot filled); stored but not emailed", model.Name);
            TempData["ContactSuccess"] = model.Name;
            return RedirectToAction(nameof(Contact));
        }

        try
        {
            await emailSender.SendAsync(model, receivedAt);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not email contact request from {Name} ({Phone})", model.Name, model.Phone);
            ViewData["ContactError"] = true;
            return View(model);
        }

        TempData["ContactSuccess"] = model.Name;
        return RedirectToAction(nameof(Contact));
    }

    private async Task SaveCopyAsync(ContactViewModel model, DateTimeOffset receivedAt, bool isSpam)
    {
        try
        {
            var dir = Path.Combine(env.ContentRootPath, "App_Data");
            Directory.CreateDirectory(dir);
            var line = JsonSerializer.Serialize(new
            {
                ReceivedAt = receivedAt, model.Name, model.Phone, model.Email, model.Service, model.FacilityType, model.City, model.Message,
                Attachments = model.Attachments.Select(f => new { Name = ContactAttachments.FileName(f), Size = f.Length }),
                Language = SiteLanguages.Current.Code, Spam = isSpam
            }, JsonOptions);
            await FileLock.WaitAsync();
            try { await System.IO.File.AppendAllTextAsync(Path.Combine(dir, "contact-messages.jsonl"), line + Environment.NewLine); }
            finally { FileLock.Release(); }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not store contact request");
        }
    }

    [Route("privacy")]
    public IActionResult Privacy() => View();

    /// <summary>Target of UseStatusCodePagesWithReExecute: keeps the original status code.</summary>
    /// <remarks>
    /// The code is read from the URL rather than bound as a parameter: a re-executed POST whose body cannot be read
    /// (for example a contact form over the upload limit) makes parameter binding fail, which showed the 404 page.
    /// </remarks>
    [Route("status/{code:int}")]
    public IActionResult StatusPage()
    {
        var code = int.TryParse(Convert.ToString(RouteData.Values["code"], System.Globalization.CultureInfo.InvariantCulture), out var c) ? c : 0;
        if (code < 400 || code > 599)
            code = StatusCodes.Status404NotFound;
        Response.StatusCode = code;
        if (code == StatusCodes.Status404NotFound)
            return View("NotFound");
        return View("Error", new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
