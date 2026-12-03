using Microsoft.EntityFrameworkCore;
using Zyara.Domain.Entities;
using Zyara.Domain.Enums;
using Zyara.Repositories.Data.Repositories;
using Zyara.Services.Features.Providers.Dtos;
using Zyara.Services.Features.Providers.Interfaces;

namespace Zyara.Services.Features.Providers
{
    public class ProviderVerificationService : IProviderVerficationService
    {
        private readonly IRepository<Provider> _providerRepo;
        private readonly IUnitOfWork _unitOfWork;

        public ProviderVerificationService(IRepository<Provider> providerRepo, IUnitOfWork unitOfWork)
        {
            _providerRepo = providerRepo;
            _unitOfWork = unitOfWork;
        }

        public async Task<VerificationStatusDto?> GetStatusAsync(int providerId)
        {
            return await _providerRepo.Query()
                .AsNoTracking()
                .Where(p => p.Id == providerId)
                .Select(p => new VerificationStatusDto
                {
                    Status = p.VerificationStatus,
                    RejectionReason = p.RejectionReason
                })
                .FirstOrDefaultAsync();
        }



        public async Task<bool> IsApprovedAsync(int providerId)
        {
            return await _providerRepo.Query()
                .AnyAsync(p => p.Id == providerId
                            && p.VerificationStatus == VerificationStatus.Verified);
        }



        public async Task ResetToPendingAsync(int providerId)
        {
            var provider = await _providerRepo.FindAsync(new object[] { providerId });
            if (provider == null) return;

            // Approved or Rejected -> Pending (new documents need a new review)
            if (provider.VerificationStatus != VerificationStatus.Pending)
            {
                provider.VerificationStatus = VerificationStatus.Pending;
                provider.RejectionReason = null;
                await _unitOfWork.SaveChangesAsync();
            }
        }
    }
}
