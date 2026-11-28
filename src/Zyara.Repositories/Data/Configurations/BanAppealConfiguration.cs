using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Zyara.Domain.Entities;

namespace Zyara.Repositories.Data.Configurations
{
    internal class BanAppealConfiguration : IEntityTypeConfiguration<BanAppeal>
    {
        public void Configure(EntityTypeBuilder<BanAppeal> builder)
        {
            builder.ToTable("BanAppeals");
            builder.HasKey(a => a.Id);

            builder.Property(a => a.Message).IsRequired().HasMaxLength(1000);
            builder.Property(a => a.AdminNote).HasMaxLength(500);

            builder.Property(a => a.Status)
                .IsRequired()
                .HasMaxLength(20)
                .HasConversion<string>();

            builder.HasOne(a => a.Provider)
                .WithMany()
                .HasForeignKey(a => a.ProviderId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();

            builder.HasIndex(a => new { a.ProviderId, a.Status });
        }
    }
}
