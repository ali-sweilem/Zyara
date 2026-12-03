using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Zyara.Domain.Entities;
using Zyara.Services.Common;
using Zyara.Repositories.Data.Repositories;
using Zyara.Services.Features.Administration.Dtos;
using Zyara.Services.Features.Administration.Interfaces;

namespace Zyara.Services.Features.Administration
{
    public class AdminFeeService : IAdminFeeService
    {
        private readonly IRepository<PlatformSettings> _settingsRepo;
        private readonly IUnitOfWork _unitOfWork;

        public AdminFeeService(IRepository<PlatformSettings> settingsRepo, IUnitOfWork unitOfWork)
        {
            _settingsRepo = settingsRepo;
            _unitOfWork = unitOfWork;
        }

        public async Task<PlatformSettingsDto> GetSettingsAsync(CancellationToken cancellationToken = default)
        {
            var settings = await _settingsRepo.Query()
                .AsNoTracking()
                .OrderBy(s => s.Id)
                .FirstOrDefaultAsync(cancellationToken);

            // No row yet: show the entity defaults, nothing is saved until the admin submits.
            settings ??= new PlatformSettings();

            return new PlatformSettingsDto
            {
                CommissionPercentage = settings.CommissionPercentage
            };
        }

        public async Task<ServiceResult> UpdateSettingsAsync(PlatformSettingsDto dto, CancellationToken cancellationToken = default)
        {
            if (dto.CommissionPercentage < 0 || dto.CommissionPercentage > 100)
            {
                return ServiceResult.Fail("Commission must be between 0 and 100.");
            }

            var settings = await _settingsRepo.Query()
                .OrderBy(s => s.Id)
                .FirstOrDefaultAsync(cancellationToken);

            if (settings is null)
            {
                // Id is an IDENTITY column: the entity default (Id = 1) would be sent as an explicit value and rejected.
                settings = new PlatformSettings { Id = 0 };
                _settingsRepo.Add(settings);
            }

            settings.CommissionPercentage = dto.CommissionPercentage;

            await _unitOfWork.ExecuteInTransactionAsync(
                ct => _unitOfWork.SaveChangesAsync(ct), cancellationToken);
            return ServiceResult.Ok();
        }
    }
}

