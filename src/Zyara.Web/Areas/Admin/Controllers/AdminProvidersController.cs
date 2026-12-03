using Microsoft.AspNetCore.Mvc;
using Zyara.Domain.Enums;
using Zyara.Services.Features.Administration.Interfaces;
using Zyara.Services.Features.Administration.Dtos;
using Zyara.Services.Features.Identity.Interfaces;

namespace Zyara.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class AdminProvidersController : Controller
    {
        private readonly IAdminProviderReviewService _service;
        private readonly ICurrentUser _currentUser;

        public AdminProvidersController(IAdminProviderReviewService service, ICurrentUser currentUser)
        {
            _service = service;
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

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Review(
            ProviderReviewInputDto dto,
            VerificationStatus? returnStatus = VerificationStatus.Pending,
            bool all = false,
            CancellationToken cancellationToken = default)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please enter a valid review reason.";
                return RedirectToAction(nameof(Index), new { status = returnStatus, all });
            }

            if (!dto.Approve && string.IsNullOrWhiteSpace(dto.Reason))
            {
                TempData["Error"] = "A rejection reason is required.";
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
