using Microsoft.EntityFrameworkCore;
using Zyara.Domain.Enums;
using Zyara.Repositories.Data;

namespace Zyara.Services.Features.Cancellations;

/// <summary>
/// What a patient still owes from late cancellations of CASH bookings (a card fee is taken from the held money
/// at once). It is computed, not stored: owed fees minus the fees already added to bookings that are still alive
/// (pending / confirmed / started / completed). If such a booking is cancelled, rejected, expires or is a
/// no-show, its share becomes owed again automatically.
/// </summary>
internal static class PatientPenaltyDebt
{
    public static async Task<decimal> GetAsync(ZyaraDbContext db, int patientId, CancellationToken cancellationToken)
    {
        var owed = await db.Bookings.AsNoTracking()
            .Where(b => b.PatientId == patientId
                        && b.CancelledBy == CancelledBy.Patient
                        && b.CancellationFee > 0
                        && (b.Payment == null || b.Payment.Method == PaymentMethod.CashOnArrival))
            .SumAsync(b => (decimal?)b.CancellationFee, cancellationToken) ?? 0m;

        if (owed == 0m) return 0m;

        var absorbed = await db.Bookings.AsNoTracking()
            .Where(b => b.PatientId == patientId
                        && b.PenaltyAmount > 0
                        && (b.Status == BookingStatus.PendingProviderApproval
                            || b.Status == BookingStatus.Confirmed
                            || b.Status == BookingStatus.ConfirmedCollectionPending
                            || b.Status == BookingStatus.Started
                            || b.Status == BookingStatus.Completed))
            .SumAsync(b => (decimal?)b.PenaltyAmount, cancellationToken) ?? 0m;

        return Math.Max(0m, owed - absorbed);
    }
}
