using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Zyara.Services.Features.Bans.Interfaces;
using Zyara.Services.Features.Bans.Dtos;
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
        public async Task<IActionResult> Appeal(BanAppealInputDto dto, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = ModelState.Values.SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage).FirstOrDefault(m => !string.IsNullOrWhiteSpace(m))
                    ?? "Please check your excuse.";
                return RedirectToAction(nameof(Index));
            }

            var result = await _bans.SubmitAppealAsync(_currentUser.RequireUserId(), dto.Message, cancellationToken);
            if (result.Succeeded) TempData["Message"] = "Your excuse was sent to the admin.";
            else TempData["Error"] = result.Error;

            return RedirectToAction(nameof(Index));
        }
    }
}
