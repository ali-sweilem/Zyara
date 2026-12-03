using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Zyara.Domain.Entities;
using Zyara.Domain.Enums;
using Zyara.Domain.Rules;
using Zyara.Services.Common;
using Zyara.Repositories.Data.Repositories;
using Zyara.Services.Features.Bookings.Dtos;
using Zyara.Services.Features.Cancellations;
using Zyara.Services.Features.Bookings.Interfaces;
using Zyara.Services.Features.Providers;

namespace Zyara.Services.Features.Bookings;

public sealed class BookingService : IBookingService
{
    private readonly IRepository<Booking> _bookingRepo;
    private readonly IRepository<TimeSlot> _slotRepo;
    private readonly IRepository<Provider> _providerRepo;
    private readonly IRepository<Patient> _patientRepo;
    private readonly IRepository<CareRecipient> _careRecipientRepo;
    private readonly IRepository<ProviderService> _providerServiceRepo;
    private readonly IRepository<Address> _addressRepo;
    private readonly IRepository<PlatformSettings> _settingsRepo;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public BookingService(
        IRepository<Booking> bookingRepo,
        IRepository<TimeSlot> slotRepo,
        IRepository<Provider> providerRepo,
        IRepository<Patient> patientRepo,
        IRepository<CareRecipient> careRecipientRepo,
        IRepository<ProviderService> providerServiceRepo,
        IRepository<Address> addressRepo,
        IRepository<PlatformSettings> settingsRepo,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _bookingRepo = bookingRepo;
        _slotRepo = slotRepo;
        _providerRepo = providerRepo;
        _patientRepo = patientRepo;
        _careRecipientRepo = careRecipientRepo;
        _providerServiceRepo = providerServiceRepo;
        _addressRepo = addressRepo;
        _settingsRepo = settingsRepo;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public Task<Booking?> GetBookingAsync(
        int bookingId,
        CancellationToken cancellationToken = default)
    {
        return _bookingRepo.Query()
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == bookingId, cancellationToken);
    }

    // ─────────────────────────────────────────────────────────────────
    // GetAvailableSlotsAsync
    // ─────────────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<BookingSlotDto>> GetAvailableSlotsAsync(
        int providerId,
        CancellationToken cancellationToken = default)
    {
        var egyptNow = EgyptTime.Now(_timeProvider);
        var today = egyptNow.Date;
        var nowTime = egyptNow.TimeOfDay;

        return await _slotRepo.Query()
            .AsNoTracking()
            .Where(ts =>
                ts.ProviderId == providerId &&
                ts.Status == TimeSlotStatus.Available &&
                // future slots only: either a future date, or today but start time hasn't passed yet
                (ts.Date > today || (ts.Date == today && ts.StartTime > nowTime)))
            .OrderBy(ts => ts.Date)
            .ThenBy(ts => ts.StartTime)
            .Select(ts => new BookingSlotDto
            {
                Id = ts.Id,
                Date = ts.Date,
                StartTime = ts.StartTime,
                EndTime = ts.EndTime
            })
            .ToListAsync(cancellationToken);
    }

    public Task<decimal> GetOutstandingPenaltyAsync(int patientId, CancellationToken cancellationToken = default) =>
        PatientPenaltyDebt.GetAsync(_bookingRepo, patientId, cancellationToken);

    // ─────────────────────────────────────────────────────────────────
    // CreateBookingAsync
    // ─────────────────────────────────────────────────────────────────

    public async Task<ServiceResult<int>> CreateBookingAsync(
        BookAppointmentDto dto,
        CancellationToken cancellationToken = default)
    {
        // --- 1. Validate provider exists and is publicly visible ------------------
        var providerExists = await _providerRepo.Query()
            .AsNoTracking()
            .PubliclyVisible()
            .AnyAsync(p => p.Id == dto.ProviderId, cancellationToken);

        if (!providerExists)
        {
            return ServiceResult<int>.Fail("Provider not found or is not currently accepting bookings.");
        }

        // --- 2. Validate patient exists -------------------------------------------
        var patientExists = await _patientRepo.Query()
            .AsNoTracking()
            .AnyAsync(p => p.Id == dto.PatientId, cancellationToken);

        if (!patientExists)
        {
            return ServiceResult<int>.Fail("Patient account not found. Please log in and try again.");
        }

        // --- 2b. Validate care recipient belongs to this patient ------------------
        var careRecipientExists = await _careRecipientRepo.Query()
            .AsNoTracking()
            .AnyAsync(c => c.Id == dto.SelectedCareRecipientId
                        && c.PatientId == dto.PatientId
                        && !c.IsArchived, cancellationToken);

        if (!careRecipientExists)
        {
            return ServiceResult<int>.Fail("Please choose who this visit is for.");
        }

        // --- 3. Load the chosen time slot with a tracking query (we will update it) -
        var slot = await _slotRepo.Query()
            .FirstOrDefaultAsync(ts =>
                ts.Id == dto.TimeSlotId &&
                ts.ProviderId == dto.ProviderId,
                cancellationToken);

        if (slot is null)
        {
            return ServiceResult<int>.Fail("The selected time slot does not exist for this provider.");
        }

        // --- 4. Validate the slot is still in the future -------------------------
        var egyptNow = EgyptTime.Now(_timeProvider);
        var slotDateTime = slot.Date.Date + slot.StartTime;
        if (slotDateTime <= egyptNow)
        {
            return ServiceResult<int>.Fail("The selected time slot is in the past. Please choose a future slot.");
        }

        // --- 5. Validate the slot is still available (re-check inside save) ------
        if (slot.Status != TimeSlotStatus.Available)
        {
            return ServiceResult<int>.Fail("Sorry, this slot is no longer available. Please choose another slot.");
        }

        // --- 6. Validate the chosen ProviderService belongs to this provider ------
        var providerService = await _providerServiceRepo.Query()
            .AsNoTracking()
            .Include(ps => ps.Service)
            .FirstOrDefaultAsync(ps =>
                ps.Id == dto.ProviderServiceId &&
                ps.ProviderId == dto.ProviderId &&
                ps.Service != null &&
                ps.Service.IsActive,
                cancellationToken);

        if (providerService is null)
        {
            return ServiceResult<int>.Fail("The selected service is not offered by this provider.");
        }

        // --- 6b. Home visits: remember where the provider has to go ----------------
        string? visitAddress = null;
        double? visitLatitude = null;
        double? visitLongitude = null;

        if (providerService.Service!.Type != ServiceType.RemoteConsultation)
        {
            if (dto.SelectedAddressId is > 0)
            {
                // Only the patient's OWN saved addresses (never trust an id from the form).
                var saved = await _addressRepo.Query()
                    .AsNoTracking()
                    .FirstOrDefaultAsync(a => a.Id == dto.SelectedAddressId.Value && a.PatientId == dto.PatientId, cancellationToken);

                if (saved is null)
                {
                    return ServiceResult<int>.Fail("The selected address was not found. Please choose another one.");
                }

                visitAddress = $"{saved.Label}: {saved.StreetAndBuilding}, {saved.District}, {saved.City}";
                visitLatitude = saved.Latitude;
                visitLongitude = saved.Longitude;
            }
            else if (!string.IsNullOrWhiteSpace(dto.CustomAddress))
            {
                visitAddress = dto.CustomAddress.Trim();
            }
            else
            {
                return ServiceResult<int>.Fail("Please choose where the visit should take place.");
            }

            if (visitAddress.Length > 300) visitAddress = visitAddress[..300];
        }

        // --- 7. Load platform settings for commission calculation -----------------
        var settings = await _settingsRepo.Query()
            .AsNoTracking()
            .FirstOrDefaultAsync(cancellationToken)
            ?? new PlatformSettings(); // fallback to defaults if none seeded

        var commission = CommissionCalculator.Calculate(
            providerService.Fee,
            settings.CommissionPercentage / 100m);

        // The patient pays exactly the service price (+ any cancellation fee he still owes).
        // The platform commission is deducted from the provider's share, never added on top.
        var penalty = await PatientPenaltyDebt.GetAsync(_bookingRepo, dto.PatientId, cancellationToken);
        var totalPrice = providerService.Fee + penalty;

        // --- 8. Create the booking and mark the slot as Booked in a single SaveChanges ---
        var booking = new Booking
        {
            PatientId = dto.PatientId,
            CareRecipientId = dto.SelectedCareRecipientId,
            ProviderId = dto.ProviderId,
            ServiceId = providerService.ServiceId,
            TimeSlotId = slot.Id,
            Status = BookingStatus.PendingProviderApproval,
            ServiceFee = 0m,
            PenaltyAmount = penalty,
            TotalPrice = totalPrice,
            Commission = commission,
            OtpCode = string.Empty,
            VisitAddress = visitAddress,
            VisitLatitude = visitLatitude,
            VisitLongitude = visitLongitude
        };

        slot.Status = TimeSlotStatus.Booked;

        _bookingRepo.Add(booking);

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            // Unique constraint on Bookings.TimeSlotId was violated — slot was booked
            // by another patient between our availability check and our save.
            return ServiceResult<int>.Fail(
                "This slot was just taken by another patient. Please refresh and choose a different slot.");
        }

        return ServiceResult<int>.Ok(booking.Id);
    }
}


