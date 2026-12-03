using Zyara.Domain.Enums;

namespace Zyara.Services.Features.Bans.Dtos;

public sealed class ProviderBanStatusDto
{
    public bool IsBanned { get; init; }
    /// <summary>Egypt local time.</summary>
    public DateTime? BannedUntil { get; init; }
    public bool HasPendingAppeal { get; init; }
    public AppealStatus? LastAppealStatus { get; init; }
    public string? LastAdminNote { get; init; }
}

public sealed class BanAppealDto
{
    public int Id { get; init; }
    public int ProviderId { get; init; }
    public string ProviderName { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public AppealStatus Status { get; init; }
    /// <summary>Egypt local time.</summary>
    public DateTime CreatedAt { get; init; }
    /// <summary>Egypt local time; null when the provider is no longer banned.</summary>
    public DateTime? BannedUntil { get; init; }
    public string? AdminNote { get; init; }
}
