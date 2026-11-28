using System;
using System.Collections.Generic;
using System.Text;
using Zyara.Domain.Enums;

namespace Zyara.Domain.Entities
{
    /// <summary>
    /// Abstract base class representing a healthcare provider (Doctor or Nurse), derived from User (TPH).
    /// </summary>
    public abstract class Provider : User
    {
        // Professional info
        public string Specialty { get; set; } = string.Empty;
        public int ExperienceYears { get; set; }
        public string? Bio { get; set; }

        // Verification & admin review
        public VerificationStatus VerificationStatus { get; set; } = VerificationStatus.Pending;
        public string? RejectionReason { get; set; }
        public DateTime? VerifiedAt { get; set; }
        public int? VerifiedByAdminId { get; set; }
        public Admin? VerifiedByAdmin { get; set; }

        // Rating and financials
        public double AverageRating { get; set; }
        public int RatingCount { get; set; }
        public decimal WalletBalance { get; set; }

        // Ban (two same-day cancellations in one week). Patients cannot book a banned provider; existing bookings continue.
        /// <summary>UTC. The ban is over once this moment has passed (automatic lift) or when an admin clears it.</summary>
        public DateTime? BannedUntil { get; set; }
        /// <summary>UTC. When the last ban started: strikes before it no longer count.</summary>
        public DateTime? LastBannedAt { get; set; }

        public bool IsBanned(DateTime utcNow) => BannedUntil.HasValue && BannedUntil.Value > utcNow;
        
        // Location for search & distance filtering
        public string BaseCity { get; set; } = string.Empty;
        public double? BaseLatitude { get; set; }
        public double? BaseLongitude { get; set; }

        // Navigation properties
        public List<Booking> Bookings { get; set; } = new();
        public List<TimeSlot> TimeSlots { get; set; } = new();
        public List<ProviderCredential> ProviderCredentials { get; set; } = new();
        public List<ProviderService> ProviderServices { get; set; } = new();
    }
}


