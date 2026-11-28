using System;
using Zyara.Domain.Enums;
using Zyara.Domain.Rules;

namespace Zyara.Domain.Entities
{
    public class Booking
    {
        public int Id { get; set; }
        public BookingStatus Status { get; set; }
        public decimal ServiceFee { get; set; }
        public decimal TotalPrice { get; set; }
        public decimal Commission { get; set; }
        public string OtpCode { get; set; } = string.Empty;

        // Home visits: where the provider has to go. Copied (snapshot) when the booking is made, so later edits or
        // deletes of the patient's saved address do not change an existing booking. Null for remote consultations.
        public string? VisitAddress { get; set; }
        public double? VisitLatitude { get; set; }
        public double? VisitLongitude { get; set; }

        // Cancellation (set when Status becomes Cancelled)
        public CancelledBy? CancelledBy { get; set; }
        /// <summary>UTC.</summary>
        public DateTime? CancelledAt { get; set; }
        /// <summary>True when a PROVIDER cancelled on the day of the appointment (counts towards the weekly ban).</summary>
        public bool CancelledOnAppointmentDay { get; set; }
        /// <summary>The fee charged for a late cancellation (= this booking's Commission): the provider's fine or the patient's fee.</summary>
        public decimal CancellationFee { get; set; }
        /// <summary>Unpaid cancellation fees of the patient that were added to THIS booking's total.</summary>
        public decimal PenaltyAmount { get; set; }

        // FKs
        public int PatientId { get; set; }
        public int CareRecipientId { get; set; }
        public int ProviderId { get; set; }
        public int ServiceId { get; set; }
        public int TimeSlotId { get; set; }

        // Navigation properties
        public Patient? Patient { get; set; }
        public CareRecipient? CareRecipient { get; set; }
        // TODO(M2): change to Provider once the class exists
        public Provider? Provider { get; set; }
        public Service? Service { get; set; }
        public TimeSlot? TimeSlot { get; set; }
        public Payment? Payment { get; set; }

        public Review? Review { get; set; }

    }
}

