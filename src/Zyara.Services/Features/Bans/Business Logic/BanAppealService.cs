using Microsoft.EntityFrameworkCore;
using Zyara.Domain.Entities;
using Zyara.Domain.Enums;
using Zyara.Repositories.Data.Repositories;
using Zyara.Services.Common;
using Zyara.Services.Features.Bans.Dtos;
using Zyara.Services.Features.Bans.Interfaces;
using Zyara.Services.Features.Notifications.Interfaces;
using Zyara.Services.Features.Shared;

namespace Zyara.Services.Features.Bans;

public sealed class BanAppealService : IBanAppealService
{
    private const int MinMessageLength = 10;
    private const int MaxMessageLength = 1000;
    private const int MaxNoteLength = 500;

    private readonly IRepository<BanAppeal> _appealRepo;
    private readonly IRepository<Provider> _providerRepo;
    private readonly IRepository<Admin> _adminRepo;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;
    private readonly INotificationService _notifications;

    public BanAppealService(
        IRepository<BanAppeal> appealRepo,
        IRepository<Provider> providerRepo,
        IRepository<Admin> adminRepo,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider,
        INotificationService notifications)
    {
        _appealRepo = appealRepo;
        _providerRepo = providerRepo;
        _adminRepo = adminRepo;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
        _notifications = notifications;
    }

    public async Task<ProviderBanStatusDto> GetStatusAsync(int providerId, CancellationToken cancellationToken = default)
    {
        var utcNow = _timeProvider.GetUtcNow().UtcDateTime;

        var bannedUntil = await _providerRepo.Query().AsNoTracking()
            .Where(p => p.Id == providerId)
            .Select(p => p.BannedUntil)
            .FirstOrDefaultAsync(cancellationToken);

        if (bannedUntil is null || bannedUntil <= utcNow)
            return new ProviderBanStatusDto();

        var last = await _appealRepo.Query().AsNoTracking()
            .Where(a => a.ProviderId == providerId)
            .OrderByDescending(a => a.Id)
            .Select(a => new { a.Status, a.AdminNote })
            .FirstOrDefaultAsync(cancellationToken);

        return new ProviderBanStatusDto
        {
            IsBanned = true,
            BannedUntil = EgyptTime.ConvertUtcToEgypt(bannedUntil.Value),
            HasPendingAppeal = last?.Status == AppealStatus.Pending,
            LastAppealStatus = last?.Status,
            LastAdminNote = last?.AdminNote
        };
    }

    public async Task<ServiceResult> SubmitAppealAsync(int providerId, string? message, CancellationToken cancellationToken = default)
    {
        var text = message?.Trim() ?? string.Empty;
        if (text.Length < MinMessageLength)
            return ServiceResult.Fail($"Please explain what happened (at least {MinMessageLength} characters).");
        if (text.Length > MaxMessageLength)
            return ServiceResult.Fail($"Your message is too long (max {MaxMessageLength} characters).");

        var utcNow = _timeProvider.GetUtcNow().UtcDateTime;
        var provider = await _providerRepo.Query().AsNoTracking()
            .Where(p => p.Id == providerId)
            .Select(p => new { p.FullName, p.BannedUntil })
            .FirstOrDefaultAsync(cancellationToken);

        if (provider is null) return ServiceResult.Fail("Provider not found.");
        if (provider.BannedUntil is null || provider.BannedUntil <= utcNow)
            return ServiceResult.Fail("Your account is not banned.");

        var hasPending = await _appealRepo.Query().AnyAsync(
            a => a.ProviderId == providerId && a.Status == AppealStatus.Pending, cancellationToken);
        if (hasPending)
            return ServiceResult.Fail("You already have an excuse waiting for the admin.");

        _appealRepo.Add(new BanAppeal
        {
            ProviderId = providerId,
            Message = text,
            Status = AppealStatus.Pending,
            CreatedAt = utcNow
        });

        var adminIds = await _adminRepo.Query().AsNoTracking().Select(a => a.Id).ToListAsync(cancellationToken);
        foreach (var adminId in adminIds)
        {
            _notifications.Notify(adminId, NotificationType.General,
                "Ban excuse received",
                $"{provider.FullName} sent an excuse against their ban.",
                "/Admin/AdminAppeals");
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ServiceResult.Ok();
    }

    public async Task<IReadOnlyList<BanAppealDto>> GetAppealsAsync(CancellationToken cancellationToken = default)
    {
        var utcNow = _timeProvider.GetUtcNow().UtcDateTime;

        var rows = await _appealRepo.Query().AsNoTracking()
            .OrderBy(a => a.Status == AppealStatus.Pending ? 0 : 1)
            .ThenByDescending(a => a.Id)
            .Take(100)
            .Select(a => new
            {
                a.Id, a.ProviderId, ProviderName = a.Provider!.FullName,
                a.Message, a.Status, a.CreatedAt, a.AdminNote,
                BannedUntil = a.Provider.BannedUntil
            })
            .ToListAsync(cancellationToken);

        return rows.Select(r => new BanAppealDto
        {
            Id = r.Id,
            ProviderId = r.ProviderId,
            ProviderName = r.ProviderName,
            Message = r.Message,
            Status = r.Status,
            CreatedAt = EgyptTime.ConvertUtcToEgypt(r.CreatedAt),
            BannedUntil = r.BannedUntil is { } until && until > utcNow ? EgyptTime.ConvertUtcToEgypt(until) : null,
            AdminNote = r.AdminNote
        }).ToList();
    }

    public async Task<ServiceResult> ReviewAsync(
        int adminId, int appealId, bool approve, string? note, CancellationToken cancellationToken = default)
    {
        var appeal = await _appealRepo.Query()
            .Include(a => a.Provider)
            .FirstOrDefaultAsync(a => a.Id == appealId, cancellationToken);

        if (appeal is null) return ServiceResult.Fail("Excuse not found.");
        if (appeal.Status != AppealStatus.Pending) return ServiceResult.Fail("This excuse was already reviewed.");

        var cleanNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (cleanNote is { Length: > MaxNoteLength }) cleanNote = cleanNote[..MaxNoteLength];

        appeal.Status = approve ? AppealStatus.Approved : AppealStatus.Rejected;
        appeal.ReviewedAt = _timeProvider.GetUtcNow().UtcDateTime;
        appeal.ReviewedByAdminId = adminId;
        appeal.AdminNote = cleanNote;

        if (approve && appeal.Provider is not null)
        {
            // Lift the ban now. LastBannedAt stays, so the earlier cancellations no longer count as strikes.
            appeal.Provider.BannedUntil = null;
        }

        _notifications.Notify(appeal.ProviderId, NotificationType.General,
            approve ? "Your ban was lifted" : "Your excuse was rejected",
            approve
                ? "The admin accepted your excuse. Patients can book you again."
                : "The admin rejected your excuse. The ban ends on its own after the 7 days.",
            "/Provider/Ban");

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ServiceResult.Ok();
    }
}
