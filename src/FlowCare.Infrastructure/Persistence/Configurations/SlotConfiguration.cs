using FlowCare.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FlowCare.Infrastructure.Persistence.Configurations;

public class SlotConfiguration : IEntityTypeConfiguration<Slot>
{
    public void Configure(EntityTypeBuilder<Slot> builder)
    {
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).HasMaxLength(50);

        builder.Property(s => s.BranchId).IsRequired();
        builder.Property(s => s.ServiceTypeId).IsRequired();

        builder
            .HasIndex(s => new
            {
                s.BranchId,
                s.ServiceTypeId,
                s.StartAt,
            })
            .HasFilter("\"DeletedAt\" IS NULL");

        builder
            .HasOne(s => s.Branch)
            .WithMany(b => b.Slots)
            .HasForeignKey(s => s.BranchId)
            .OnDelete(DeleteBehavior.Cascade);

        builder
            .HasOne(s => s.ServiceType)
            .WithMany(st => st.Slots)
            .HasForeignKey(s => s.ServiceTypeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder
            .HasOne(s => s.Staff)
            .WithMany()
            .HasForeignKey(s => s.StaffId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
