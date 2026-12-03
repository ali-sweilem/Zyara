using Microsoft.EntityFrameworkCore;
using Zyara.Domain.Entities;
using Zyara.Domain.Enums;
using Zyara.Repositories.Data.Repositories;
using Zyara.Services.Features.Providers.Dtos;
using Zyara.Services.Features.Providers.Interfaces;
using Zyara.Services.Features.Shared;

namespace Zyara.Services.Features.Providers;

public interface IProviderDashboardService
{
    Task<ProviderDashboardDto?> GetDashboardDataAsync(int providerId, CancellationToken cancellationToken = default);
}

public sealed class ProviderDashboardService : IProviderDashboardService
{
    private readonly IRepository<Provider> _providerRepo;
    private readonly IRepository<Booking> _bookingRepo;
    private readonly IRepository<ProviderService> _providerServiceRepo;
    private readonly IRepository<TimeSlot> _slotRepo;
    private readonly IRepository<ProviderCredential> _credentialRepo;
    private readonly TimeProvider _timeProvider;

    public ProviderDashboardService(
        IRepository<Provider> providerRepo,
        IRepository<Booking> bookingRepo,
        IRepository<ProviderService> providerServiceRepo,
        IRepository<TimeSlot> slotRepo,
        IRepository<ProviderCredential> credentialRepo,
        TimeProvider timeProvider)
    {
        _providerRepo = providerRepo;
        _bookingRepo = bookingRepo;
        _providerServiceRepo = providerServiceRepo;
        _slotRepo = slotRepo;
        _credentialRepo = credentialRepo;
        _timeProvider = timeProvider;
    }

    public async Task<ProviderDashboardDto?> GetDashboardDataAsync(int providerId, CancellationToken cancellationToken = default)
    {
        var provider = await _providerRepo.Query()
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == providerId, cancellationToken);

        if (provider is null) return null;

        var egyptToday = EgyptTime.Now(_timeProvider).Date;

        var pendingCount = await _bookingRepo.Query()
            .CountAsync(b => b.ProviderId == providerId && b.Status == BookingStatus.PendingProviderApproval, cancellationToken);

        var activeCount = await _bookingRepo.Query()
            .CountAsync(b => b.ProviderId == providerId &&
                (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.ConfirmedCollectionPending || b.Status == BookingStatus.Started),
                cancellationToken);

        var servicesCount = await _providerServiceRepo.Query()
            .CountAsync(s => s.ProviderId == providerId && s.Service!.IsActive, cancellationToken);

        var upcomingSlotsCount = await _slotRepo.Query()
            .CountAsync(t => t.ProviderId == providerId && t.Date >= egyptToday && t.Status == TimeSlotStatus.Available, cancellationToken);

        var credentialsCount = await _credentialRepo.Query()
            .CountAsync(c => c.ProviderID == providerId, cancellationToken);

        return new ProviderDashboardDto
        {
            ProviderId = provider.Id,
            FullName = provider.FullName,
            VerificationStatus = provider.VerificationStatus,
            RejectionReason = provider.RejectionReason,
            WalletBalance = provider.WalletBalance,
            AverageRating = provider.AverageRating,
            RatingCount = provider.RatingCount,
            PendingCount = pendingCount,
            ActiveCount = activeCount,
            ServicesCount = servicesCount,
            UpcomingSlotsCount = upcomingSlotsCount,
            CredentialsCount = credentialsCount
        };
    }
}

public class ProviderDashboardDto
{
    public int ProviderId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public VerificationStatus VerificationStatus { get; set; }
    public string? RejectionReason { get; set; }
    public decimal WalletBalance { get; set; }
    public double AverageRating { get; set; }
    public int RatingCount { get; set; }
    public int PendingCount { get; set; }
    public int ActiveCount { get; set; }
    public int ServicesCount { get; set; }
    public int UpcomingSlotsCount { get; set; }
    public int CredentialsCount { get; set; }
}
