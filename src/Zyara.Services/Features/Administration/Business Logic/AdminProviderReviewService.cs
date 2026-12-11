using Microsoft.EntityFrameworkCore;
using Zyara.Domain.Entities;
using Zyara.Domain.Enums;
using Zyara.Services.Common;
using Zyara.Repositories.Data.Repositories;
using Zyara.Services.Features.Administration.Dtos;
using Zyara.Services.Features.Administration.Interfaces;
using Zyara.Services.Features.Notifications.Interfaces;
using Zyara.Services.Features.Providers.Interfaces;
using Zyara.Services.Features.Shared;

namespace Zyara.Services.Features.Administration
{
    public class AdminProviderReviewService : IAdminProviderReviewService
    {
        private readonly IRepository<Provider> _providerRepo;
        private readonly IProviderCredentialService _credentials;
        private readonly INotificationService _notifications;
        private readonly IUnitOfWork _unitOfWork;

        public AdminProviderReviewService(
            IRepository<Provider> providerRepo,
            IProviderCredentialService credentials,
            INotificationService notifications,
            IUnitOfWork unitOfWork)
        {
            _providerRepo = providerRepo;
            _credentials = credentials;
            _notifications = notifications;
            _unitOfWork = unitOfWork;
        }

        public async Task<IReadOnlyList<PendingProviderDto>> GetProvidersAsync(
            VerificationStatus? status = VerificationStatus.Pending,
            CancellationToken cancellationToken = default)
        {
            var query = _providerRepo.Query().AsNoTracking();

            if (status.HasValue)
            {
                query = query.Where(p => p.VerificationStatus == status.Value);
            }

            var list = await query
                .OrderBy(p => p.VerificationStatus)
                .ThenBy(p => p.CreatedAt)
                .Select(p => new PendingProviderDto
                {
                    Id = p.Id,
                    FullName = p.FullName,
                    Email = p.Email ?? string.Empty,
                    Role = p.Role,
                    Specialty = p.Specialty,
                    ExperienceYears = p.ExperienceYears,
                    BaseCity = p.BaseCity,
                    VerificationStatus = p.VerificationStatus,
                    RejectionReason = p.RejectionReason
                })
                .ToListAsync(cancellationToken);

            // The documents of each provider (the list is small, so one call each is fine)
            foreach (var p in list)
            {
                p.IsCustomSpecialty = !string.IsNullOrWhiteSpace(p.Specialty) &&
                                      !SpecialtyCatalog.IsCatalogSpecialty(p.Specialty);
                p.Credentials = await _credentials.GetMyCredentialsAsync(p.Id);
            }

            return list;
        }

        public async Task<AdminProviderDetailsDto?> GetProviderDetailsAsync(int providerId, CancellationToken cancellationToken = default)
        {
            var provider = await _providerRepo.Query()
                .AsNoTracking()
                .Include(p => p.ProviderCredentials)
                .FirstOrDefaultAsync(p => p.Id == providerId, cancellationToken);

            if (provider is null)
                return null;

            var credentials = await _credentials.GetMyCredentialsAsync(provider.Id);

            return new AdminProviderDetailsDto
            {
                Id = provider.Id,
                FullName = provider.FullName,
                Email = provider.Email ?? string.Empty,
                PhoneNumber = provider.PhoneNumber ?? string.Empty,
                Gender = provider.Gender,
                Role = provider.Role,
                IsActive = provider.IsActive,
                CreatedAt = provider.CreatedAt,
                PhotoUrl = provider.PhotoUrl,
                Specialty = provider.Specialty,
                IsCustomSpecialty = !string.IsNullOrWhiteSpace(provider.Specialty) &&
                                    !SpecialtyCatalog.IsCatalogSpecialty(provider.Specialty),
                ExperienceYears = provider.ExperienceYears,
                Bio = provider.Bio,
                VerificationStatus = provider.VerificationStatus,
                RejectionReason = provider.RejectionReason,
                VerifiedAt = provider.VerifiedAt,
                VerifiedByAdminId = provider.VerifiedByAdminId,
                AverageRating = provider.AverageRating,
                RatingCount = provider.RatingCount,
                WalletBalance = provider.WalletBalance,
                IsBanned = provider.IsBanned(DateTime.UtcNow),
                BannedUntil = provider.BannedUntil,
                BaseCity = provider.BaseCity,
                BaseLatitude = provider.BaseLatitude,
                BaseLongitude = provider.BaseLongitude,
                Credentials = credentials
            };
        }

        public async Task<ServiceResult> ReviewProviderAsync(
            int providerId,
            bool approve,
            string? reason,
            int adminId,
            CancellationToken cancellationToken = default)
        {
            var provider = await _providerRepo.FirstOrDefaultAsync(p => p.Id == providerId, cancellationToken);
            if (provider is null)
                return ServiceResult.Fail("Provider not found.");

            if (approve && provider.VerificationStatus == VerificationStatus.Verified)
                return ServiceResult.Fail("This provider is already verified.");

            provider.VerificationStatus = approve ? VerificationStatus.Verified : VerificationStatus.Rejected;
            provider.RejectionReason = approve ? null : reason!.Trim();
            provider.VerifiedAt = DateTime.UtcNow;
            provider.VerifiedByAdminId = adminId;

            _notifications.Notify(
                provider.Id,
                NotificationType.General,
                approve ? "Account Verified" : "Verification Update",
                approve
                    ? "Your provider account has been verified. You can now receive patient bookings."
                    : $"Your provider verification was rejected: {provider.RejectionReason}",
                "/ProviderVerification/Status");

            await _unitOfWork.ExecuteInTransactionAsync(
                ct => _unitOfWork.SaveChangesAsync(ct), cancellationToken);
            return ServiceResult.Ok();
        }
    }
}
