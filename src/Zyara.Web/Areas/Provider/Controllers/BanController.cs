using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Zyara.Services.Features.Bans;
using Zyara.Services.Features.Identity.Interfaces;

namespace Zyara.Web.Areas.Provider.Controllers
{
    /// <summary>Ban status + the excuse form. The provider id ALWAYS comes from ICurrentUser.</summary>
    [Area("Provider")]
    [Authorize(Roles = "Doctor,Nurse")]
    public sealed class BanController : Controller
    {
        private readonly IBanAppealService _bans;
        private readonly ICurrentUser _currentUser;

        public BanController(IBanAppealService bans, ICurrentUser currentUser)
        {
            _bans = bans;
            _currentUser = currentUser;
        }

        // GET /Provider/Ban
        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
            View(await _bans.GetStatusAsync(_currentUser.RequireUserId(), cancellationToken));

        // POST /Provider/Ban/Appeal
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Appeal(string? message, CancellationToken cancellationToken)
        {
            var result = await _bans.SubmitAppealAsync(_currentUser.RequireUserId(), message, cancellationToken);
            if (result.Succeeded) TempData["Message"] = "Your excuse was sent to the admin.";
            else TempData["Error"] = result.Error;

            return RedirectToAction(nameof(Index));
        }
    }
}
