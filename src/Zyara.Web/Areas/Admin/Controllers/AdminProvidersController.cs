using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Zyara.Domain.Enums;
using Zyara.Services.Features.Administration.Interfaces;
using Zyara.Services.Features.Administration.Dtos;
using Zyara.Services.Features.Identity.Interfaces;
using Zyara.Services.Features.Providers.Interfaces;

namespace Zyara.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class AdminProvidersController : Controller
    {
        private readonly IAdminProviderReviewService _service;
        private readonly IProviderCredentialService _credentials;
        private readonly ICurrentUser _currentUser;

        public AdminProvidersController(
            IAdminProviderReviewService service,
            IProviderCredentialService credentials,
            ICurrentUser currentUser)
        {
            _service = service;
            _credentials = credentials;
            _currentUser = currentUser;
        }

        [HttpGet]
        public async Task<IActionResult> Index(VerificationStatus? status = VerificationStatus.Pending, bool all = false, CancellationToken cancellationToken = default)
        {
            VerificationStatus? filter = all ? null : status;
            ViewData["SelectedStatus"] = filter;
            ViewData["ShowAll"] = all;
            return View(await _service.GetProvidersAsync(filter, cancellationToken));
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id, CancellationToken cancellationToken = default)
        {
            var provider = await _service.GetProviderDetailsAsync(id, cancellationToken);
            if (provider is null)
                return NotFound();

            return View(provider);
        }

        [HttpGet]
        public async Task<IActionResult> DownloadCredential(int id)
        {
            var file = await _credentials.GetFileAsync(id);
            if (file is null)
                return NotFound();

            return PhysicalFile(file.FullPath, file.ContentType, file.FileName);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Review(
            int id,
            bool approve,
            string? reason = null,
            VerificationStatus? returnStatus = VerificationStatus.Pending,
            bool all = false,
            CancellationToken cancellationToken = default)
        {
            var dto = new ProviderReviewInputDto
            {
                Id = id,
                Approve = approve,
                Reason = reason
            };

            var validationResults = new List<ValidationResult>();
            if (!Validator.TryValidateObject(dto, new ValidationContext(dto), validationResults, validateAllProperties: true))
            {
                TempData["Error"] = validationResults.First().ErrorMessage ?? "Invalid provider review request.";
                return RedirectToAction(nameof(Index), new { status = returnStatus, all });
            }

            var result = await _service.ReviewProviderAsync(dto.Id, dto.Approve, dto.Reason, _currentUser.RequireUserId(), cancellationToken);

            if (result.Succeeded)
                TempData["Success"] = dto.Approve ? "Provider verified." : "Provider rejected.";
            else
                TempData["Error"] = result.Error;

            return RedirectToAction(nameof(Index), new { status = returnStatus, all });
        }
    }
}
