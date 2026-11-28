namespace Zyara.Domain.Enums;

/// <summary>Who cancelled a booking (set together with BookingStatus.Cancelled).</summary>
public enum CancelledBy
{
    Patient = 0,
    Provider = 1,
    Admin = 2
}
