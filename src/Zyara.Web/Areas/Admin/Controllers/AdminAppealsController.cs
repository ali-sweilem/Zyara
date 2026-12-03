using Microsoft.AspNetCore.Mvc;
using Zyara.Services.Features.Bans.Interfaces;
using Zyara.Services.Features.Identity.Interfaces;
using Zyara.Services.Features.Bans.Dtos;

namespace Zyara.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class AdminAppealsController : Controller
    {
        private readonly IBanAppealService _bans;
        private readonly ICurrentUser _currentUser;

        public AdminAppealsController(IBanAppealService bans, ICurrentUser currentUser)
        {
            _bans = bans;
            _currentUser = currentUser;
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
            View(await _bans.GetAppealsAsync(cancellationToken));

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Review(ReviewBanAppealDto dto, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please enter a valid appeal review.";
                return RedirectToAction(nameof(Index));
            }

            var result = await _bans.ReviewAsync(_currentUser.RequireUserId(), dto.Id, dto.Approve, dto.Note, cancellationToken);
            TempData[result.Succeeded ? "Success" : "Error"] =
                result.Succeeded ? (dto.Approve ? "Excuse accepted: the ban was lifted." : "Excuse rejected.") : result.Error;

            return RedirectToAction(nameof(Index));
        }
    }
}
