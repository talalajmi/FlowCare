using FlowCare.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FlowCare.Infrastructure.Persistence.Configurations;

public class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).HasMaxLength(50);

        builder.Property(a => a.Status).HasConversion<string>().HasMaxLength(20);

        builder.Property(a => a.Notes).HasMaxLength(1000);
        builder.Property(a => a.AttachmentPath).HasMaxLength(500);

        builder.HasIndex(a => a.SlotId).IsUnique().HasFilter("\"SlotId\" IS NOT NULL");

        builder.HasIndex(a => a.CustomerId);
        builder.HasIndex(a => new { a.BranchId, a.Status });

        builder
            .HasOne(a => a.Customer)
            .WithMany(u => u.CustomerAppointments)
            .HasForeignKey(a => a.CustomerId)
            .OnDelete(DeleteBehavior.NoAction);

        builder
            .HasOne(a => a.Staff)
            .WithMany(u => u.StaffAppointments)
            .HasForeignKey(a => a.StaffId)
            .OnDelete(DeleteBehavior.NoAction);

        builder
            .HasOne(a => a.Slot)
            .WithOne(s => s.Appointment)
            .HasForeignKey<Appointment>(a => a.SlotId)
            .OnDelete(DeleteBehavior.SetNull);

        builder
            .HasOne(a => a.Branch)
            .WithMany(b => b.Appointments)
            .HasForeignKey(a => a.BranchId)
            .OnDelete(DeleteBehavior.NoAction);

        builder
            .HasOne(a => a.ServiceType)
            .WithMany()
            .HasForeignKey(a => a.ServiceTypeId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
