using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using SchoolManagementSystem;
using SMS.BLL.Contracts;
using SMS.Entities;
using SMS_App.Utilities.MACIPServices;
using SMS_App.Utilities.Reports;
using SMS_App.ViewModels.ReportSignatures;
using System.Security.Claims;
using System.Threading.Tasks;

namespace SMS_App.Controllers;

/// <summary>
/// Admin › Institute › Signatures: the signatures printed on Admit Cards and Mark Sheets. Each
/// document prints its one active signature (image, optional name, title); without one it prints
/// the older Images/Institute/signature.jpg. Images are private and open only through <see cref="Image"/>.
/// </summary>
[Authorize(Policy = "ViewReportSignaturesPolicy")]
public class ReportSignaturesController : Controller
{
    private readonly IReportSignatureManager _signatures;
    private readonly SignatureFileStore _files;
    private readonly IAuthorizationService _authorization;
    private readonly IStringLocalizer<SharedResource> L;

    public ReportSignaturesController(IReportSignatureManager signatures, SignatureFileStore files,
        IAuthorizationService authorization, IStringLocalizer<SharedResource> localizer)
    {
        _signatures = signatures;
        _files = files;
        _authorization = authorization;
        L = localizer;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.Identity?.Name;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        GlobalUI.PageTitle = "Signatures";
        return View(new ReportSignaturesVM
        {
            Signatures = await _signatures.GetListAsync(),
            CanManage = (await _authorization.AuthorizeAsync(User, "ManageReportSignaturesPolicy")).Succeeded
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "ManageReportSignaturesPolicy")]
    public async Task<IActionResult> Save(ReportSignatureFormVM form, IFormFile image)
    {
        ReportSignature existing = null;
        if (form.Id > 0)
        {
            existing = await _signatures.GetByIdAsync(form.Id);
            if (existing == null) return Fail("This signature no longer exists.");
        }

        string newFile = null;
        if (image != null && image.Length > 0)
        {
            var (stored, error) = await _files.SaveAsync(image);
            if (error != null) return Fail(error);
            newFile = stored;
        }

        var result = await _signatures.SaveAsync(new ReportSignature
        {
            Id = form.Id,
            Document = form.Document,
            Title = form.Title,
            SignerName = form.SignerName,
            IsActive = form.IsActive,
            ImageFile = newFile ?? existing?.ImageFile,
            CreatedBy = existing?.CreatedBy,
            CreatedAt = existing?.CreatedAt ?? default,
            MACAddress = MACService.GetMAC()
        }, UserId);

        if (!result.Succeeded)
        {
            _files.TryDelete(newFile);
            return Fail(result.Error);
        }
        if (newFile != null && existing?.ImageFile != null && existing.ImageFile != newFile) _files.TryDelete(existing.ImageFile);

        TempData["success"] = L[form.Id > 0 ? "The signature was updated." : "The signature was added."].Value;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "ManageReportSignaturesPolicy")]
    public async Task<IActionResult> Delete(int id)
    {
        var signature = await _signatures.GetByIdAsync(id);
        if (signature == null) return Fail("This signature no longer exists.");
        if (!await _signatures.RemoveAsync(signature)) return Fail("The signature could not be deleted. Try again.");
        _files.TryDelete(signature.ImageFile);
        TempData["success"] = L["The signature was deleted."].Value;
        return RedirectToAction(nameof(Index));
    }

    /// <summary>The signature image, for people who may see this page.</summary>
    [HttpGet]
    public async Task<IActionResult> Image(int id)
    {
        var signature = await _signatures.GetByIdAsync(id);
        var stream = signature == null ? null : _files.OpenRead(signature.ImageFile);
        if (stream == null) return NotFound();
        Response.Headers["Cache-Control"] = "private, no-store";
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(stream, SignatureFileStore.ContentType(signature.ImageFile));
    }

    private IActionResult Fail(string error)
    {
        TempData["error"] = L[error].Value;
        return RedirectToAction(nameof(Index));
    }
}
