using Zyara.Services.Common;
using Zyara.Services.Features.Cancellations.Dtos;

namespace Zyara.Services.Features.Cancellations.Interfaces;

/// <summary>
/// Cancelling and rescheduling bookings.
///  - Patient cancels less than 1 hour before an ACCEPTED visit: pays the booking's commission to the provider
///    (card: taken from the money already held; cash: added to the patient's next booking).
///  - Provider cancels on the appointment day: fined the commission; a second same-day cancellation in the
///    same week bans the provider for 7 days (see IBanAppealService for the excuse / early lift).
///  - Patients cannot reschedule less than 1 hour before the visit.
/// </summary>
public interface ICancellationService
{
    Task<ServiceResult<CancellationOutcomeDto>> CancelByPatientAsync(int patientId, int bookingId, CancellationToken cancellationToken = default);

    Task<ServiceResult<CancellationOutcomeDto>> CancelByProviderAsync(int providerId, int bookingId, CancellationToken cancellationToken = default);

    /// <summary>The provider's free future slots a patient can move this booking to (Fail when rescheduling is not allowed).</summary>
    Task<ServiceResult<RescheduleOptionsDto>> GetRescheduleOptionsAsync(int patientId, int bookingId, CancellationToken cancellationToken = default);

    Task<ServiceResult> RescheduleAsync(int patientId, int bookingId, int newTimeSlotId, CancellationToken cancellationToken = default);
}
