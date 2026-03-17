using FlowCare.Application.Common.Interfaces;
using FlowCare.Domain.Entities;
using FlowCare.Infrastructure.Persistence;
using FlowCare.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NSubstitute;

namespace FlowCare.Tests;

public class SoftDeleteLifecycleTests : IDisposable
{
    private readonly AppDbContext _context;

    public SoftDeleteLifecycleTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new AppDbContext(options);

        // Seed test data
        _context.Branches.Add(
            new Branch
            {
                Id = "br_test_001",
                Name = "Test Branch",
                Address = "Test Address",
            }
        );

        _context.ServiceTypes.Add(
            new ServiceType
            {
                Id = "svc_test_001",
                BranchId = "br_test_001",
                Name = "Test Service",
                Description = "Test",
            }
        );

        _context.SystemConfigs.Add(
            new SystemConfig
            {
                Id = "cfg_test_001",
                Key = SystemConfig.SoftDeleteRetentionDaysKey,
                Value = "1",
            }
        );

        var startAt = DateTimeOffset.UtcNow.AddDays(1);
        _context.Slots.Add(
            new Slot
            {
                Id = "slot_test_del_001",
                BranchId = "br_test_001",
                ServiceTypeId = "svc_test_001",
                StartAt = startAt,
                EndAt = startAt.AddMinutes(15),
                Capacity = 1,
                IsActive = true,
            }
        );

        _context.SaveChanges();
    }

    [Fact]
    public async Task SoftDelete_SetsDeletedAt()
    {
        var slot = await _context.Slots.FirstAsync(s => s.Id == "slot_test_del_001");
        slot.DeletedAt = DateTimeOffset.UtcNow;
        await _context.SaveChangesAsync();

        // Normal query should NOT return the soft-deleted slot (global filter)
        var normalQuery = await _context.Slots.FirstOrDefaultAsync(s =>
            s.Id == "slot_test_del_001"
        );
        Assert.Null(normalQuery);
    }

    [Fact]
    public async Task SoftDelete_VisibleWithIgnoreQueryFilters()
    {
        var slot = await _context.Slots.FirstAsync(s => s.Id == "slot_test_del_001");
        slot.DeletedAt = DateTimeOffset.UtcNow;
        await _context.SaveChangesAsync();

        // Query WITH IgnoreQueryFilters should return the slot
        var deletedSlot = await _context
            .Slots.IgnoreQueryFilters()
            .FirstOrDefaultAsync(s => s.Id == "slot_test_del_001");
        Assert.NotNull(deletedSlot);
        Assert.NotNull(deletedSlot.DeletedAt);
    }

    [Fact]
    public async Task HardDelete_RemovesSlotAndNullifiesAppointment()
    {
        var slot = await _context.Slots.FirstAsync(s => s.Id == "slot_test_del_001");
        slot.DeletedAt = DateTimeOffset.UtcNow.AddDays(-5); // Well past 1-day retention
        await _context.SaveChangesAsync();

        // Create an appointment linked to this slot
        _context.Appointments.Add(
            new Appointment
            {
                Id = "appt_test_001",
                CustomerId = "usr_test_001",
                SlotId = "slot_test_del_001",
                BranchId = "br_test_001",
                ServiceTypeId = "svc_test_001",
                Status = Domain.Enums.AppointmentStatus.BOOKED,
                QueueNumber = 1,
            }
        );
        await _context.SaveChangesAsync();

        var logger = Substitute.For<ILogger<SlotCleanupService>>();
        var cleanupService = new SlotCleanupService(_context, logger);

        var result = await cleanupService.CleanupExpiredSlotsAsync("SYSTEM", "SYSTEM");

        Assert.Equal(1, result.DeletedCount);
        Assert.Contains("slot_test_del_001", result.DeletedSlotIds);

        // Slot should be gone
        var gone = await _context
            .Slots.IgnoreQueryFilters()
            .FirstOrDefaultAsync(s => s.Id == "slot_test_del_001");
        Assert.Null(gone);

        // Appointment should have null SlotId
        var appt = await _context.Appointments.FirstAsync(a => a.Id == "appt_test_001");
        Assert.Null(appt.SlotId);
    }

    [Fact]
    public async Task HardDelete_RunningTwice_IsIdempotent()
    {
        var slot = await _context.Slots.FirstAsync(s => s.Id == "slot_test_del_001");
        slot.DeletedAt = DateTimeOffset.UtcNow.AddDays(-5);
        await _context.SaveChangesAsync();

        var logger = Substitute.For<ILogger<SlotCleanupService>>();
        var cleanupService = new SlotCleanupService(_context, logger);

        var result1 = await cleanupService.CleanupExpiredSlotsAsync("SYSTEM", "SYSTEM");
        Assert.Equal(1, result1.DeletedCount);

        var result2 = await cleanupService.CleanupExpiredSlotsAsync("SYSTEM", "SYSTEM");
        Assert.Equal(0, result2.DeletedCount);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }
}
