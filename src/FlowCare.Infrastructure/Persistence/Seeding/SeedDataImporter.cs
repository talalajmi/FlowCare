using System.Text.Json;
using FlowCare.Domain.Entities;
using FlowCare.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FlowCare.Infrastructure.Persistence.Seeding;

public static class SeedDataImporter
{
    public static async Task SeedAsync(AppDbContext context, ILogger logger)
    {
        var assembly = typeof(SeedDataImporter).Assembly;
        var resourceName = assembly
            .GetManifestResourceNames()
            .First(r => r.EndsWith("seed-data.json"));

        using var stream = assembly.GetManifestResourceStream(resourceName)!;
        var seedData = await JsonSerializer.DeserializeAsync<SeedDataRoot>(
            stream,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
        );

        if (seedData is null)
        {
            logger.LogWarning("Seed data could not be deserialized. Skipping.");
            return;
        }

        // a) Branches
        int branchCount = 0;
        foreach (var b in seedData.Branches)
        {
            if (!await context.Branches.AnyAsync(x => x.Id == b.Id))
            {
                context.Branches.Add(
                    new Branch
                    {
                        Id = b.Id,
                        Name = b.Name,
                        City = b.City,
                        Address = b.Address,
                        Timezone = b.Timezone,
                        IsActive = b.IsActive,
                    }
                );
                branchCount++;
            }
        }
        await context.SaveChangesAsync();

        // b) Users (all types combined)
        var allSeedUsers = seedData
            .Users.Admin.Concat(seedData.Users.BranchManagers)
            .Concat(seedData.Users.Staff)
            .Concat(seedData.Users.Customers);

        int userCount = 0;
        foreach (var u in allSeedUsers)
        {
            if (!await context.Users.AnyAsync(x => x.Id == u.Id))
            {
                context.Users.Add(
                    new User
                    {
                        Id = u.Id,
                        Username = u.Username,
                        PasswordHash = BCrypt.Net.BCrypt.HashPassword(u.Password),
                        FullName = u.FullName,
                        Email = u.Email,
                        Phone = u.Phone,
                        Role = Enum.Parse<RoleType>(u.Role),
                        BranchId = u.BranchId,
                        IsActive = u.IsActive,
                    }
                );
                userCount++;
            }
        }
        await context.SaveChangesAsync();

        // c) ServiceTypes
        int serviceTypeCount = 0;
        foreach (var s in seedData.ServiceTypes)
        {
            if (!await context.ServiceTypes.AnyAsync(x => x.Id == s.Id))
            {
                context.ServiceTypes.Add(
                    new ServiceType
                    {
                        Id = s.Id,
                        BranchId = s.BranchId,
                        Name = s.Name,
                        Description = s.Description,
                        DurationMinutes = s.DurationMinutes,
                        IsActive = s.IsActive,
                    }
                );
                serviceTypeCount++;
            }
        }
        await context.SaveChangesAsync();

        // d) StaffServiceTypes
        int staffServiceTypeCount = 0;
        foreach (var sst in seedData.StaffServiceTypes)
        {
            if (
                !await context.StaffServiceTypes.AnyAsync(x =>
                    x.StaffId == sst.StaffId && x.ServiceTypeId == sst.ServiceTypeId
                )
            )
            {
                context.StaffServiceTypes.Add(
                    new StaffServiceType
                    {
                        StaffId = sst.StaffId,
                        ServiceTypeId = sst.ServiceTypeId,
                    }
                );
                staffServiceTypeCount++;
            }
        }
        await context.SaveChangesAsync();

        // e) Slots
        int slotCount = 0;
        foreach (var s in seedData.Slots)
        {
            if (!await context.Slots.IgnoreQueryFilters().AnyAsync(x => x.Id == s.Id))
            {
                context.Slots.Add(
                    new Slot
                    {
                        Id = s.Id,
                        BranchId = s.BranchId,
                        ServiceTypeId = s.ServiceTypeId,
                        StaffId = s.StaffId,
                        StartAt = s.StartAt.ToUniversalTime(),
                        EndAt = s.EndAt.ToUniversalTime(),
                        Capacity = s.Capacity,
                        IsActive = s.IsActive,
                    }
                );
                slotCount++;
            }
        }
        await context.SaveChangesAsync();

        // f) Appointments
        int appointmentCount = 0;
        foreach (var a in seedData.Appointments)
        {
            if (!await context.Appointments.AnyAsync(x => x.Id == a.Id))
            {
                context.Appointments.Add(
                    new Appointment
                    {
                        Id = a.Id,
                        CustomerId = a.CustomerId,
                        BranchId = a.BranchId,
                        ServiceTypeId = a.ServiceTypeId,
                        SlotId = a.SlotId,
                        StaffId = a.StaffId,
                        Status = Enum.Parse<AppointmentStatus>(a.Status),
                        CreatedAt = a.CreatedAt.ToUniversalTime(),
                    }
                );
                appointmentCount++;
            }
        }
        await context.SaveChangesAsync();

        // g) AuditLogs
        int auditLogCount = 0;
        foreach (var al in seedData.AuditLogs)
        {
            if (!await context.AuditLogs.AnyAsync(x => x.Id == al.Id))
            {
                string? metadataJson = al.Metadata.HasValue ? al.Metadata.Value.GetRawText() : null;

                context.AuditLogs.Add(
                    new AuditLog
                    {
                        Id = al.Id,
                        ActionType = Enum.Parse<AuditActionType>(al.ActionType),
                        ActorId = al.ActorId,
                        ActorRole = al.ActorRole,
                        EntityType = al.EntityType,
                        EntityId = al.EntityId,
                        BranchId = al.BranchId,
                        Metadata = metadataJson,
                        Timestamp = al.Timestamp.ToUniversalTime(),
                    }
                );
                auditLogCount++;
            }
        }
        await context.SaveChangesAsync();

        // h) SystemConfig — default retention
        if (
            !await context.SystemConfigs.AnyAsync(c =>
                c.Key == SystemConfig.SoftDeleteRetentionDaysKey
            )
        )
        {
            context.SystemConfigs.Add(
                new SystemConfig
                {
                    Id = "cfg_retention_001",
                    Key = SystemConfig.SoftDeleteRetentionDaysKey,
                    Value = SystemConfig.DefaultRetentionDays,
                    UpdatedAt = DateTimeOffset.UtcNow,
                }
            );
            await context.SaveChangesAsync();
        }

        // i) Fresh slots relative to today (so evaluators always have bookable future slots)
        var freshSlotPrefix = "slot_fresh_";
        if (
            !await context
                .Slots.IgnoreQueryFilters()
                .AnyAsync(s => s.Id.StartsWith(freshSlotPrefix))
        )
        {
            var staffMuscat = new[] { "usr_staff_001", "usr_staff_002" };
            var staffSuhar = new[] { "usr_staff_003", "usr_staff_004" };
            var servicesMuscat = new[] { "svc_mus_001", "svc_mus_002", "svc_mus_003" };
            var servicesSuhar = new[] { "svc_suh_001", "svc_suh_002", "svc_suh_003" };
            var counter = 1;

            for (int day = 1; day <= 7; day++)
            {
                var date = DateTimeOffset.UtcNow.Date.AddDays(day);
                var muscatOffset = new TimeSpan(4, 0, 0); // Oman is +04:00

                for (int slot = 0; slot < 3; slot++)
                {
                    var hour = 9 + slot; // 9:00, 10:00, 11:00

                    var start = new DateTimeOffset(
                        date.Year,
                        date.Month,
                        date.Day,
                        hour,
                        0,
                        0,
                        muscatOffset
                    );

                    // Convert to UTC for PostgreSQL (Npgsql requires offset 0)
                    var startUtc = start.ToUniversalTime();

                    context.Slots.Add(
                        new Slot
                        {
                            Id = $"{freshSlotPrefix}mus_{counter:D3}",
                            BranchId = "br_muscat_001",
                            ServiceTypeId = servicesMuscat[slot % 3],
                            StaffId = staffMuscat[slot % 2],
                            StartAt = startUtc,
                            EndAt = startUtc.AddMinutes(slot == 2 ? 30 : 15),
                            Capacity = 1,
                            IsActive = true,
                        }
                    );

                    context.Slots.Add(
                        new Slot
                        {
                            Id = $"{freshSlotPrefix}suh_{counter:D3}",
                            BranchId = "br_suhar_001",
                            ServiceTypeId = servicesSuhar[slot % 3],
                            StaffId = staffSuhar[slot % 2],
                            StartAt = startUtc,
                            EndAt = startUtc.AddMinutes(slot == 2 ? 25 : 15),
                            Capacity = 1,
                            IsActive = true,
                        }
                    );

                    counter++;
                }
            }

            await context.SaveChangesAsync();
            logger.LogInformation(
                "Seeded {Count} fresh slots for the next 7 days",
                (counter - 1) * 2
            );
        }

        logger.LogInformation(
            "Seed complete: {Branches} branches, {Users} users, {ServiceTypes} service types, "
                + "{StaffServiceTypes} staff assignments, {Slots} slots, {Appointments} appointments, {AuditLogs} audit logs",
            branchCount,
            userCount,
            serviceTypeCount,
            staffServiceTypeCount,
            slotCount,
            appointmentCount,
            auditLogCount
        );
    }
}
