using FlowCare.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FlowCare.Application.Common.Interfaces;

public interface IAppDbContext
{
    DbSet<Branch> Branches { get; }
    DbSet<ServiceType> ServiceTypes { get; }
    DbSet<Slot> Slots { get; }
    DbSet<User> Users { get; }
    DbSet<Appointment> Appointments { get; }
    DbSet<AuditLog> AuditLogs { get; }
    DbSet<SystemConfig> SystemConfigs { get; }
    DbSet<StaffServiceType> StaffServiceTypes { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
