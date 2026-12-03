using Zyara.Services.Features.Bookings.Dtos;

namespace Zyara.Services.Features.Cancellations.Dtos;

/// <param name="Message">What to tell the person who cancelled.</param>
/// <param name="Fee">The late-cancellation fee that was charged (0 = none).</param>
/// <param name="ProviderBanned">True when this cancellation got the provider banned.</param>
public sealed record CancellationOutcomeDto(string Message, decimal Fee, bool ProviderBanned);

public sealed class RescheduleOptionsDto
{
    public int BookingId { get; init; }
    public string ProviderName { get; init; } = string.Empty;
    public string ServiceName { get; init; } = string.Empty;
    public DateTime CurrentDate { get; init; }
    public TimeSpan CurrentStartTime { get; init; }
    public IReadOnlyList<BookingSlotDto> Slots { get; init; } = Array.Empty<BookingSlotDto>();
}
