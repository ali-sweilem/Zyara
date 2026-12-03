using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Zyara.Domain.Entities;
using Zyara.Domain.Enums;
using Zyara.Domain.Rules;
using Zyara.Repositories.Data.Repositories;
using Zyara.Services.Common;
using Zyara.Services.Features.Bookings.Dtos;
using Zyara.Services.Features.Cancellations.Dtos;
using Zyara.Services.Features.Cancellations.Interfaces;
using Zyara.Services.Features.Notifications.Interfaces;
using Zyara.Services.Features.Shared;
using Zyara.Services.Features.Wallet.Interfaces;

namespace Zyara.Services.Features.Cancellations;

public sealed class CancellationService : ICancellationService
{
    private readonly IRepository<Booking> _bookingRepo;
    private readonly IRepository<TimeSlot> _slotRepo;
    private readonly IRepository<Provider> _providerRepo;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;
    private readonly INotificationService _notifications;
    private readonly IWalletService _wallet;

    public CancellationService(
        IRepository<Booking> bookingRepo,
        IRepository<TimeSlot> slotRepo,
        IRepository<Provider> providerRepo,
        IUnitOfWork unitOfWork, TimeProvider timeProvider,
        INotificationService notifications, IWalletService wallet)
    {
        _bookingRepo = bookingRepo;
        _slotRepo = slotRepo;
        _providerRepo = providerRepo;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
        _notifications = notifications;
        _wallet = wallet;
    }

    // ───────────────────────── patient cancels ─────────────────────────

    public async Task<ServiceResult<CancellationOutcomeDto>> CancelByPatientAsync(
        int patientId, int bookingId, CancellationToken cancellationToken = default)
    {
        var booking = await LoadAsync(b => b.Id == bookingId && b.PatientId == patientId, cancellationToken);
        if (booking is null) return Fail<CancellationOutcomeDto>("Booking not found.");

        if (!IsCancellable(booking.Status))
            return Fail<CancellationOutcomeDto>("This booking cannot be cancelled at its current status.");

        var now = EgyptTime.Now(_timeProvider);
        var start = SlotStart(booking);
        if (start <= now)
            return Fail<CancellationOutcomeDto>("The appointment time has already passed.");

        var accepted = booking.Status is BookingStatus.Confirmed or BookingStatus.ConfirmedCollectionPending;
        var late = accepted && CancellationRules.IsInsideLateWindow(start, now);

        // An online payment that was never authorized has no money to take a fee from.
        var feeCollectable = !(booking.Payment is { Method: PaymentMethod.OnlinePayment } p && p.Status != PaymentStatus.Authorized);
        var fee = late && feeCollectable ? booking.Commission : 0m;

        MarkCancelled(booking, CancelledBy.Patient, _timeProvider.GetUtcNow().UtcDateTime);

        if (fee > 0m)
        {
            booking.CancellationFee = fee;

            if (booking.Payment is { Method: PaymentMethod.OnlinePayment, Status: PaymentStatus.Authorized } card)
            {
                // Card: take the fee from the held money right now and give the rest back.
                card.Capture();
                var refund = card.Amount - fee;
                if (refund > 0m) card.Refund(refund);
            }
            // Cash: nothing was collected, so the fee stays on this cancelled booking as the patient's debt
            // (PatientPenaltyDebt) and is added to the patient's next booking.

            _wallet.RecordCancellationAdjustment(
                booking.ProviderId, booking.Id, WalletTransactionType.CancellationFee, fee,
                $"Booking #{booking.Id}: patient cancelled less than 1 hour before the visit");
        }
        else
        {
            ReleaseHeldPayment(booking);
        }

        _notifications.Notify(booking.ProviderId, NotificationType.BookingCancelled,
            "Booking cancelled by patient",
            fee > 0m
                ? $"Booking #{booking.Id} was cancelled by the patient less than 1 hour before the visit. You received {fee:0.##} EGP as a cancellation fee."
                : $"Booking #{booking.Id} was cancelled by the patient. Your time slot is available again.",
            "/Provider/Bookings/History");

        await SaveAsync(booking.ProviderId, fee, cancellationToken);

        var message = fee > 0m
            ? booking.Payment is { Method: PaymentMethod.OnlinePayment }
                ? $"Booking cancelled. A late-cancellation fee of {fee:0.##} EGP was taken from your payment and the rest is refunded."
                : $"Booking cancelled. A late-cancellation fee of {fee:0.##} EGP will be added to your next booking."
            : "Booking cancelled.";

        return ServiceResult<CancellationOutcomeDto>.Ok(new CancellationOutcomeDto(message, fee, false));
    }

    // ───────────────────────── provider cancels ─────────────────────────

    public async Task<ServiceResult<CancellationOutcomeDto>> CancelByProviderAsync(
        int providerId, int bookingId, CancellationToken cancellationToken = default)
    {
        var booking = await LoadAsync(b => b.Id == bookingId && b.ProviderId == providerId, cancellationToken);
        if (booking is null) return Fail<CancellationOutcomeDto>("Booking not found.");

        if (booking.Status == BookingStatus.PendingProviderApproval)
            return Fail<CancellationOutcomeDto>("This request is still waiting for your answer. Use Reject instead.");

        if (booking.Status is not (BookingStatus.Confirmed or BookingStatus.ConfirmedCollectionPending))
            return Fail<CancellationOutcomeDto>("Only an accepted booking that has not started can be cancelled.");

        var now = EgyptTime.Now(_timeProvider);
        var utcNow = _timeProvider.GetUtcNow().UtcDateTime;
        var start = SlotStart(booking);
        if (start <= now)
            return Fail<CancellationOutcomeDto>("The appointment time has already passed.");

        MarkCancelled(booking, CancelledBy.Provider, utcNow);
        ReleaseHeldPayment(booking);   // the patient always gets the whole payment back

        decimal fine = 0m;
        var banned = false;

        if (CancellationRules.IsAppointmentDay(start, now))
        {
            booking.CancelledOnAppointmentDay = true;
            fine = booking.Commission;
            booking.CancellationFee = fine;

            if (fine > 0m)
            {
                _wallet.RecordCancellationAdjustment(
                    providerId, booking.Id, WalletTransactionType.CancellationFine, -fine,
                    $"Booking #{booking.Id}: fine for cancelling on the appointment day");
            }

            // Strikes: same-day cancellations this week (Sat-Fri) that came after the last ban started.
            var provider = await _providerRepo.Query().FirstAsync(p => p.Id == providerId, cancellationToken);
            var weekStartUtc = EgyptTime.ConvertEgyptToUtc(CancellationRules.WeekStart(now));
            var since = provider.LastBannedAt is { } last && last > weekStartUtc ? last : weekStartUtc;

            var earlierStrikes = await _bookingRepo.Query().CountAsync(b =>
                b.ProviderId == providerId
                && b.Id != booking.Id
                && b.CancelledBy == CancelledBy.Provider
                && b.CancelledOnAppointmentDay
                && b.CancelledAt >= since, cancellationToken);

            if (earlierStrikes + 1 >= CancellationRules.SameDayCancellationsForBan)
            {
                provider.BannedUntil = utcNow + CancellationRules.BanDuration;
                provider.LastBannedAt = utcNow;
                banned = true;

                _notifications.Notify(providerId, NotificationType.General,
                    "Your account is banned for a week",
                    "You cancelled two bookings on the appointment day in the same week, so patients cannot book you for 7 days. Your existing bookings continue. You can send an excuse to the admin.",
                    "/Provider/Ban");
            }
        }

        _notifications.Notify(booking.PatientId, NotificationType.BookingCancelled,
            "Booking cancelled by the provider",
            $"Sorry, your booking #{booking.Id} was cancelled by the provider. Any online payment is refunded in full.",
            $"/Booking/Confirmation?id={booking.Id}");

        await SaveAsync(providerId, -fine, cancellationToken);

        var message = "Booking cancelled.";
        if (fine > 0m) message += $" A fine of {fine:0.##} EGP was deducted from your wallet because the appointment was today.";
        if (banned) message += " This is your second same-day cancellation this week, so you are banned for 7 days.";

        return ServiceResult<CancellationOutcomeDto>.Ok(new CancellationOutcomeDto(message, fine, banned));
    }

    // ───────────────────────── reschedule ─────────────────────────

    public async Task<ServiceResult<RescheduleOptionsDto>> GetRescheduleOptionsAsync(
        int patientId, int bookingId, CancellationToken cancellationToken = default)
    {
        var booking = await _bookingRepo.Query().AsNoTracking()
            .Include(b => b.TimeSlot)
            .Include(b => b.Provider)
            .Include(b => b.Service)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.PatientId == patientId, cancellationToken);

        if (booking is null) return Fail<RescheduleOptionsDto>("Booking not found.");

        var now = EgyptTime.Now(_timeProvider);
        var denied = CheckCanReschedule(booking, now);
        if (denied is not null) return Fail<RescheduleOptionsDto>(denied);

        var today = now.Date;
        var nowTime = now.TimeOfDay;

        var slots = await _slotRepo.Query().AsNoTracking()
            .Where(ts => ts.ProviderId == booking.ProviderId
                         && ts.Status == TimeSlotStatus.Available
                         && ts.Id != booking.TimeSlotId
                         && (ts.Date > today || (ts.Date == today && ts.StartTime > nowTime)))
            .OrderBy(ts => ts.Date).ThenBy(ts => ts.StartTime)
            .Take(100)
            .Select(ts => new BookingSlotDto
            {
                Id = ts.Id,
                Date = ts.Date,
                StartTime = ts.StartTime,
                EndTime = ts.EndTime
            })
            .ToListAsync(cancellationToken);

        return ServiceResult<RescheduleOptionsDto>.Ok(new RescheduleOptionsDto
        {
            BookingId = booking.Id,
            ProviderName = booking.Provider!.FullName,
            ServiceName = booking.Service!.Name,
            CurrentDate = booking.TimeSlot!.Date,
            CurrentStartTime = booking.TimeSlot.StartTime,
            Slots = slots
        });
    }

    public async Task<ServiceResult> RescheduleAsync(
        int patientId, int bookingId, int newTimeSlotId, CancellationToken cancellationToken = default)
    {
        var booking = await LoadAsync(b => b.Id == bookingId && b.PatientId == patientId, cancellationToken);
        if (booking is null) return ServiceResult.Fail("Booking not found.");

        var now = EgyptTime.Now(_timeProvider);
        var denied = CheckCanReschedule(booking, now);
        if (denied is not null) return ServiceResult.Fail(denied);

        if (newTimeSlotId == booking.TimeSlotId)
            return ServiceResult.Fail("Please choose a different time.");

        var newSlot = await _slotRepo.FirstOrDefaultAsync(
            ts => ts.Id == newTimeSlotId && ts.ProviderId == booking.ProviderId, cancellationToken);

        if (newSlot is null)
            return ServiceResult.Fail("The selected time slot does not exist for this provider.");
        if (newSlot.Date.Date + newSlot.StartTime <= now)
            return ServiceResult.Fail("The selected time slot is in the past. Please choose a future slot.");
        if (newSlot.Status != TimeSlotStatus.Available)
            return ServiceResult.Fail("Sorry, this slot is no longer available. Please choose another slot.");

        var oldSlot = booking.TimeSlot!;
        oldSlot.Status = TimeSlotStatus.Available;
        newSlot.Status = TimeSlotStatus.Booked;
        booking.TimeSlot = newSlot;

        _notifications.Notify(booking.ProviderId, NotificationType.General,
            "Booking rescheduled",
            $"The patient moved booking #{booking.Id} to {newSlot.Date:ddd, dd MMM yyyy} at {DateTime.Today.Add(newSlot.StartTime):hh:mm tt}.",
            "/Provider/Bookings");

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return ServiceResult.Fail("This slot was just taken by another patient. Please choose a different slot.");
        }

        return ServiceResult.Ok();
    }

    // ───────────────────────── helpers ─────────────────────────

    private static bool IsCancellable(BookingStatus status) =>
        status is BookingStatus.PendingProviderApproval or BookingStatus.Confirmed or BookingStatus.ConfirmedCollectionPending;

    /// <summary>Null = allowed, otherwise the reason it is not.</summary>
    private static string? CheckCanReschedule(Booking booking, DateTime now)
    {
        if (!IsCancellable(booking.Status))
            return "This booking cannot be rescheduled at its current status.";

        var start = SlotStart(booking);
        if (start <= now)
            return "The appointment time has already passed.";

        if (CancellationRules.IsInsideLateWindow(start, now))
            return "You cannot reschedule less than 1 hour before the appointment.";

        return null;
    }

    private Task<Booking?> LoadAsync(System.Linq.Expressions.Expression<Func<Booking, bool>> predicate, CancellationToken ct) =>
        _bookingRepo.Query()
            .Include(b => b.TimeSlot)
            .Include(b => b.Payment)
            .FirstOrDefaultAsync(predicate, ct);

    /// <summary>Status + who/when + frees the time slot so someone else can book it.</summary>
    private static void MarkCancelled(Booking booking, CancelledBy who, DateTime utcNow)
    {
        booking.Status = BookingStatus.Cancelled;
        booking.CancelledBy = who;
        booking.CancelledAt = utcNow;
        if (booking.TimeSlot is not null) booking.TimeSlot.Status = TimeSlotStatus.Available;
    }

    /// <summary>Online money that is only held: give it back.</summary>
    private static void ReleaseHeldPayment(Booking booking)
    {
        if (booking.Payment is { Method: PaymentMethod.OnlinePayment, Status: PaymentStatus.Authorized } payment)
            payment.Release();
    }

    /// <summary>Saves the booking change + wallet ledger line and moves the provider's balance in ONE transaction.</summary>
    private Task SaveAsync(int providerId, decimal balanceDelta, CancellationToken cancellationToken) =>
        _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            await _unitOfWork.SaveChangesAsync(ct);
            if (balanceDelta != 0m) await _wallet.ApplyBalanceDeltaAsync(providerId, balanceDelta, ct);
        }, cancellationToken);

    private static DateTime SlotStart(Booking booking) => booking.TimeSlot!.Date.Date + booking.TimeSlot.StartTime;

    private static ServiceResult<T> Fail<T>(string error) => ServiceResult<T>.Fail(error);
}
