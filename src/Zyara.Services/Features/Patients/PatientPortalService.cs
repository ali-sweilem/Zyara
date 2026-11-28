using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Zyara.Domain.Entities;
using Zyara.Domain.Enums;
using Zyara.Repositories.Data.Repositories;
using Zyara.Services.Common;
using Zyara.Services.Features.Notifications.Interfaces;
using Zyara.Services.Features.Patients.Dtos;
using Zyara.Services.Features.Shared;

namespace Zyara.Services.Features.Patients;

public sealed class PatientPortalService(
    IRepository<Patient> patients,
    IRepository<Booking> bookings,
    IRepository<Address> addresses,
    INotificationService notifications,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IPatientPortalService
{
    public async Task<PatientDashboardDto?> GetDashboardAsync(int patientId, CancellationToken cancellationToken = default)
    {
        var patient = await patients.FirstOrDefaultAsync(p => p.Id == patientId, cancellationToken);
        if (patient is null) return null;

        var patientBookings = await bookings.Query()
            .AsNoTracking()
            .Include(b => b.Provider)
            .Include(b => b.Service)
            .Include(b => b.TimeSlot)
            .Where(b => b.PatientId == patientId)
            .OrderByDescending(b => b.TimeSlot!.Date)
            .Take(20)
            .Select(b => new PatientBookingDto
            {
                Id = b.Id,
                ProviderName = b.Provider!.FullName,
                ServiceName = b.Service!.Name,
                Status = b.Status,
                HasReview = b.Review != null,
                Commission = b.Commission,
                Date = DateOnly.FromDateTime(b.TimeSlot!.Date),
                StartTime = b.TimeSlot.StartTime
            })
            .ToListAsync(cancellationToken);

        var patientAddresses = await addresses.Query()
            .AsNoTracking()
            .Where(a => a.PatientId == patientId)
            .OrderBy(a => a.Id)
            .Select(a => new PatientAddressDto
            {
                Id = a.Id,
                Label = a.Label,
                FullAddress = a.StreetAndBuilding + ", " + a.District + ", " + a.City
            })
            .ToListAsync(cancellationToken);

        return new PatientDashboardDto
        {
            PatientName = patient.FullName,
            NowEgypt = EgyptTime.Now(timeProvider),
            Bookings = patientBookings,
            Addresses = patientAddresses
        };
    }

    public async Task<ServiceResult<bool>> CancelBookingAsync(int patientId, int bookingId, CancellationToken cancellationToken = default)
    {
        var booking = await bookings.Query()
            .Include(b => b.TimeSlot)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.PatientId == patientId, cancellationToken);

        if (booking is null) return ServiceResult<bool>.Fail("Booking not found.");
        if (booking.Status is not (BookingStatus.PendingProviderApproval or BookingStatus.Confirmed))
            return ServiceResult<bool>.Fail("This booking cannot be cancelled at its current status.");

        booking.Status = BookingStatus.Cancelled;
        if (booking.TimeSlot is not null) booking.TimeSlot.Status = TimeSlotStatus.Available;

        notifications.Notify(
            booking.ProviderId,
            NotificationType.BookingCancelled,
            "Booking cancelled by patient",
            $"Booking #{booking.Id} was cancelled by the patient. Your time slot is available again.",
            "/Provider/Bookings/History");

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return ServiceResult<bool>.Ok(true);
    }
}
