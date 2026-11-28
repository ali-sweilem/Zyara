using System;
using System.Collections.Generic;
using Zyara.Domain.Enums;
using Zyara.Domain.Rules;

namespace Zyara.Services.Features.Patients.Dtos;

public sealed class PatientDashboardDto
{
    public string PatientName { get; init; } = string.Empty;
    public IReadOnlyList<PatientBookingDto> Bookings { get; init; } = Array.Empty<PatientBookingDto>();
    public IReadOnlyList<PatientAddressDto> Addresses { get; init; } = Array.Empty<PatientAddressDto>();

    /// <summary>Egypt local time when the page was built (used to decide late-cancel / reschedule rules).</summary>
    public DateTime NowEgypt { get; init; }
}

public sealed class PatientBookingDto
{
    public int Id { get; init; }
    public string ProviderName { get; init; } = string.Empty;
    public string ServiceName { get; init; } = string.Empty;
    public BookingStatus Status { get; init; }
    public DateOnly? Date { get; init; }
    public TimeSpan? StartTime { get; init; }
    public decimal Commission { get; init; }
    public bool CanCancel => Status is BookingStatus.PendingProviderApproval or BookingStatus.Confirmed or BookingStatus.ConfirmedCollectionPending;

    public DateTime? StartsAt =>
        Date.HasValue && StartTime.HasValue ? Date.Value.ToDateTime(TimeOnly.FromTimeSpan(StartTime.Value)) : null;

    private bool IsAccepted => Status is BookingStatus.Confirmed or BookingStatus.ConfirmedCollectionPending;

    private bool InsideLateWindow(DateTime nowEgypt) =>
        StartsAt is { } start && CancellationRules.IsInsideLateWindow(start, nowEgypt);

    /// <summary>Patients cannot reschedule less than 1 hour before the visit.</summary>
    public bool CanReschedule(DateTime nowEgypt) =>
        CanCancel && StartsAt is { } start && start > nowEgypt && !InsideLateWindow(nowEgypt);

    /// <summary>What cancelling now costs: the commission when an ACCEPTED visit is less than 1 hour away, otherwise 0.</summary>
    public decimal CancelFee(DateTime nowEgypt) => IsAccepted && InsideLateWindow(nowEgypt) ? Commission : 0m;
    public bool HasReview { get; init; }
    public bool CanReview => Status == BookingStatus.Completed && !HasReview;
}

public sealed class PatientAddressDto
{
    public int Id { get; init; }
    public string Label { get; init; } = string.Empty;
    public string FullAddress { get; init; } = string.Empty;
}
