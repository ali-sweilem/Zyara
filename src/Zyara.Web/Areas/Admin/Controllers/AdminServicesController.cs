using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Zyara.Domain.Enums;
using Zyara.Services.Features.Administration.Interfaces;
using Zyara.Services.Features.Administration.Dtos;

namespace Zyara.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class AdminServicesController : Controller
    {
        private readonly IAdminServiceCatalogService _services;

        public AdminServicesController(IAdminServiceCatalogService services)
        {
            _services = services;
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            return View(await _services.GetServicesAsync(cancellationToken));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Toggle(int id, CancellationToken cancellationToken)
        {
            var found = await _services.ToggleServiceAsync(id, cancellationToken);
            TempData[found ? "Success" : "Error"] = found ? "Service status updated." : "Service not found.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ServiceInputDto dto, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please enter valid service details.";
                return RedirectToAction(nameof(Index));
            }

            var result = await _services.CreateServiceAsync(dto.Name, dto.Description, dto.Type, cancellationToken);
            TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded ? "Service added to the catalog." : result.Error;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(int id, ServiceInputDto dto, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please enter valid service details.";
                return RedirectToAction(nameof(Index));
            }

            var result = await _services.UpdateServiceAsync(id, dto.Name, dto.Description, dto.Type, cancellationToken);
            TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded ? "Service updated." : result.Error;
            return RedirectToAction(nameof(Index));
        }
    }
}
