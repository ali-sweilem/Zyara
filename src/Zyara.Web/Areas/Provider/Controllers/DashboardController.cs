using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Zyara.Services.Features.Identity.Interfaces;
using Zyara.Services.Features.Providers;
using Zyara.Services.Features.Providers.Interfaces;

namespace Zyara.Web.Areas.Provider.Controllers
{
    [Area("Provider")]
    [Authorize(Roles = "Doctor,Nurse")]
    public sealed class DashboardController : Controller
    {
        private readonly IProviderDashboardService _dashboard;
        private readonly ICurrentUser _currentUser;

        public DashboardController(IProviderDashboardService dashboard, ICurrentUser currentUser)
        {
            _dashboard = dashboard;
            _currentUser = currentUser;
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            var providerId = _currentUser.RequireUserId();
            var data = await _dashboard.GetDashboardDataAsync(providerId, cancellationToken);

            if (data is null) return NotFound();

            ViewData["ProviderId"] = data.ProviderId;
            ViewData["FullName"] = data.FullName;
            ViewData["VerificationStatus"] = data.VerificationStatus;
            ViewData["RejectionReason"] = data.RejectionReason;
            ViewData["WalletBalance"] = data.WalletBalance;
            ViewData["AverageRating"] = data.AverageRating;
            ViewData["RatingCount"] = data.RatingCount;
            ViewData["PendingCount"] = data.PendingCount;
            ViewData["ActiveCount"] = data.ActiveCount;
            ViewData["ServicesCount"] = data.ServicesCount;
            ViewData["UpcomingSlotsCount"] = data.UpcomingSlotsCount;
            ViewData["CredentialsCount"] = data.CredentialsCount;

            return View();
        }
    }
}

