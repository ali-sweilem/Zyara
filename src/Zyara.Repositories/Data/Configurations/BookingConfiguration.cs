using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Zyara.Domain.Entities;
using Zyara.Domain.Enums;

namespace Zyara.Repositories.Data.Configurations
{
    internal class BookingConfiguration : IEntityTypeConfiguration<Booking>
    {
        public void Configure(EntityTypeBuilder<Booking> builder)
        {
            builder.ToTable("Bookings");
            builder.HasKey(b => b.Id);

            builder.Property(b => b.Status)
                .IsRequired()
                .HasMaxLength(50)
                .HasConversion<string>();

            builder.Property(b => b.ServiceFee)
                .IsRequired()
                .HasPrecision(18, 2);

            builder.Property(b => b.TotalPrice)
                .IsRequired()
                .HasPrecision(18, 2);

            builder.Property(b => b.Commission)
                .IsRequired()
                .HasPrecision(18, 2);

            builder.Property(b => b.VisitAddress)
                .IsRequired(false)
                .HasMaxLength(300);

            builder.Property(b => b.CancelledBy)
                .IsRequired(false)
                .HasMaxLength(20)
                .HasConversion<string>();

            builder.Property(b => b.CancellationFee)
                .IsRequired()
                .HasPrecision(18, 2);

            builder.Property(b => b.PenaltyAmount)
                .IsRequired()
                .HasPrecision(18, 2);

            builder.Property(b => b.OtpCode)
                .IsRequired(false)
                .HasMaxLength(10);

            builder.Property(b => b.PatientId).IsRequired();
            builder.Property(b => b.CareRecipientId).IsRequired();
            builder.Property(b => b.ProviderId).IsRequired();
            builder.Property(b => b.ServiceId).IsRequired();
            builder.Property(b => b.TimeSlotId).IsRequired();

            // Booking (many) -> Patient (1): required, Restrict
            builder.HasOne(b => b.Patient)
                .WithMany()
                .HasForeignKey(b => b.PatientId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();

            // Booking (many) -> CareRecipient (1): required, Restrict
            builder.HasOne(b => b.CareRecipient)
                .WithMany()
                .HasForeignKey(b => b.CareRecipientId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();

            // Booking (many) -> Provider (1): required, Restrict
            builder.HasOne(b => b.Provider)
                .WithMany(p => p.Bookings)
                .HasForeignKey(b => b.ProviderId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();

            // Booking (many) -> Service (1): required, Restrict
            builder.HasOne(b => b.Service)
                .WithMany(s => s.Bookings)
                .HasForeignKey(b => b.ServiceId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();

            // Booking (0..1) <-> TimeSlot (1): one-to-one, FK on Booking, unique index, Restrict
            builder.HasOne(b => b.TimeSlot)
                .WithOne()
                .HasForeignKey<Booking>(b => b.TimeSlotId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();

            // A cancelled booking frees its slot, so only NON-cancelled bookings must be unique per slot.
            builder.HasIndex(b => b.TimeSlotId)
                .IsUnique()
                .HasFilter("[Status] <> 'Cancelled'");

            // Booking (1) <-> Payment (1): one-to-one, FK on Payment, Cascade
            builder.HasOne(b => b.Payment)
                .WithOne(p => p.Booking)
                .HasForeignKey<Payment>(p => p.BookingId)
                .OnDelete(DeleteBehavior.Cascade)
                .IsRequired();

            // Prescription (0..1) <-> Booking (1): one-to-one optional, Restrict, FK on Prescription, unique index
            builder.HasIndex(b => b.PatientId);
            builder.HasIndex(b => b.CareRecipientId);
            builder.HasIndex(b => b.ProviderId);
            builder.HasIndex(b => b.Status);
        }
    }
}

