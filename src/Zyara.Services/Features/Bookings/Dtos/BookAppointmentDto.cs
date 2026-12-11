using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Zyara.Domain.Enums;
using Zyara.Services.Features.Patients.Dtos;
using Zyara.Services.Features.Providers.Dtos;

namespace Zyara.Services.Features.Bookings.Dtos;

public sealed class BookAppointmentDto
{
    public int PatientId { get; set; }
    public int ProviderId { get; set; }
    public UserRole ProviderRole { get; set; }
    public int TimeSlotId { get; set; }
    public int ProviderServiceId { get; set; }
    public string ProviderFullName { get; set; } = string.Empty;
    public string ProviderSpecialty { get; set; } = string.Empty;
    public string? ProviderPhotoUrl { get; set; }
    public string ProviderBaseCity { get; set; } = string.Empty;
    public IReadOnlyList<BookingSlotDto> AvailableSlots { get; set; } = [];
    public IReadOnlyList<ProviderServiceItemDto> ProviderServices { get; set; } = [];

    [Required(ErrorMessage = "Please select a time slot.")]
    [Range(1, int.MaxValue, ErrorMessage = "Please select a valid time slot.")]
    public int SelectedTimeSlotId { get; set; }

    [Required(ErrorMessage = "Please select a service.")]
    [Range(1, int.MaxValue, ErrorMessage = "Please select a valid service.")]
    public int SelectedProviderServiceId { get; set; }

    [MaxLength(500, ErrorMessage = "Notes cannot exceed 500 characters.")]
    public string? Notes { get; set; }

    // Patient Addresses for Visit
    public IReadOnlyList<PatientAddressItemDto> PatientAddresses { get; set; } = [];
    public int? SelectedAddressId { get; set; }
    [StringLength(500, ErrorMessage = "Custom address cannot exceed 500 characters.")]
    public string? CustomAddress { get; set; }

    // ── Care recipient (who the visit is for) ──
    /// <summary>Loaded from DB for the booking form; not posted back.</summary>
    public IReadOnlyList<CareRecipientDto> CareRecipients { get; set; } = [];

    [Required(ErrorMessage = "Please choose who this visit is for.")]
    [Range(1, int.MaxValue, ErrorMessage = "Please choose who this visit is for.")]
    public int SelectedCareRecipientId { get; set; }

    /// <summary>Unpaid cancellation fees added to this booking's total. Display only: the server recomputes it.</summary>
    public decimal OutstandingPenalty { get; set; }

    // Payment Selection
    [RegularExpression("^(Cash|Card)$", ErrorMessage = "Choose a valid payment method.")]
    public string PaymentMethod { get; set; } = "Cash"; // "Cash" or "Card"

    // Card Details (when PaymentMethod == "Card")
    [Display(Name = "Cardholder Name")]
    [StringLength(100, ErrorMessage = "Cardholder name cannot exceed 100 characters.")]
    public string? CardHolderName { get; set; }

    [Display(Name = "Card Number")]
    [StringLength(25, ErrorMessage = "Card number is too long.")]
    public string? CardNumber { get; set; }

    [Display(Name = "Expiry Date (MM/YY)")]
    [RegularExpression(@"^(0[1-9]|1[0-2])\/\d{2}$", ErrorMessage = "Use expiry format MM/YY.")]
    public string? CardExpiry { get; set; }

    [Display(Name = "CVV")]
    [RegularExpression(@"^\d{3,4}$", ErrorMessage = "CVV must contain 3 or 4 digits.")]
    public string? CardCvv { get; set; }
}
