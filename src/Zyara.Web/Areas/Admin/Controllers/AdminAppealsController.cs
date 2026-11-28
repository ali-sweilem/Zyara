using Microsoft.AspNetCore.Mvc;
using Zyara.Services.Features.Bans;
using Zyara.Services.Features.Identity.Interfaces;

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
        public async Task<IActionResult> Review(int id, bool approve, string? note, CancellationToken cancellationToken)
        {
            var result = await _bans.ReviewAsync(_currentUser.RequireUserId(), id, approve, note, cancellationToken);
            TempData[result.Succeeded ? "Success" : "Error"] =
                result.Succeeded ? (approve ? "Excuse accepted: the ban was lifted." : "Excuse rejected.") : result.Error;

            return RedirectToAction(nameof(Index));
        }
    }
}
