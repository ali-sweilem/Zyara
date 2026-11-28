namespace Zyara.Domain.Rules;

/// <summary>
/// Pure rules for cancelling / rescheduling / banning (no database, no clock: "now" is passed in).
/// All DateTimes here are Egypt local time, the same as TimeSlot.Date + TimeSlot.StartTime.
/// </summary>
public static class CancellationRules
{
    /// <summary>Less than this before the visit: a patient's cancellation costs a fee and rescheduling is locked.</summary>
    public static readonly TimeSpan LateWindow = TimeSpan.FromHours(1);

    /// <summary>A banned provider is hidden from patients for this long (or until an admin accepts the excuse).</summary>
    public static readonly TimeSpan BanDuration = TimeSpan.FromDays(7);

    /// <summary>Same-day provider cancellations inside one week that trigger the ban.</summary>
    public const int SameDayCancellationsForBan = 2;

    public static bool IsInsideLateWindow(DateTime slotStart, DateTime now) => slotStart - now < LateWindow;

    public static bool IsAppointmentDay(DateTime slotStart, DateTime now) => slotStart.Date == now.Date;

    /// <summary>The week runs Saturday -> Friday (Egypt). Returns the Saturday (00:00) of the week that contains <paramref name="now"/>.</summary>
    public static DateTime WeekStart(DateTime now)
    {
        var daysSinceSaturday = ((int)now.DayOfWeek - (int)DayOfWeek.Saturday + 7) % 7;
        return now.Date.AddDays(-daysSinceSaturday);
    }
}
