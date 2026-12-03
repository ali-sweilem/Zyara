using Zyara.Services.Common;
using Zyara.Services.Features.Bans.Dtos;

namespace Zyara.Services.Features.Bans.Interfaces;

/// <summary>
/// A ban lasts 7 days and then ends by itself (Provider.BannedUntil passes).
/// A banned provider can also send an excuse; an admin can approve it (ban lifted at once) or reject it.
/// </summary>
public interface IBanAppealService
{
    Task<ProviderBanStatusDto> GetStatusAsync(int providerId, CancellationToken cancellationToken = default);

    Task<ServiceResult> SubmitAppealAsync(int providerId, string? message, CancellationToken cancellationToken = default);

    /// <summary>Pending appeals first, then the most recent ones.</summary>
    Task<IReadOnlyList<BanAppealDto>> GetAppealsAsync(CancellationToken cancellationToken = default);

    Task<ServiceResult> ReviewAsync(int adminId, int appealId, bool approve, string? note, CancellationToken cancellationToken = default);
}
