using FlowCare.Application.Common.Exceptions;
using FlowCare.Application.Common.Interfaces;
using FlowCare.Application.Common.Models;
using FlowCare.Application.Slots.Commands.CreateSlot;
using FlowCare.Domain.Entities;
using FlowCare.Domain.Enums;
using FlowCare.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using NSubstitute;

namespace FlowCare.Tests;

public class SlotOverlapTests : IDisposable
{
    private readonly AppDbContext _context;
    private readonly ICurrentUserService _managerUser;
    private readonly IAuditService _auditService;

    public SlotOverlapTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new AppDbContext(options);
        _auditService = Substitute.For<IAuditService>();

        _managerUser = Substitute.For<ICurrentUserService>();
        _managerUser.UserId.Returns("usr_mgr_001");
        _managerUser.Role.Returns(RoleType.ADMIN);
        _managerUser.BranchId.Returns("br_test_001");

        // Seed
        _context.Branches.Add(
            new Branch
            {
                Id = "br_test_001",
                Name = "Test",
                Address = "Test",
            }
        );
        _context.ServiceTypes.Add(
            new ServiceType
            {
                Id = "svc_test_001",
                BranchId = "br_test_001",
                Name = "Service",
                Description = "Test",
            }
        );
        _context.Users.Add(
            new User
            {
                Id = "usr_staff_001",
                Username = "staff",
                PasswordHash = "h",
                FullName = "Staff",
                Email = "s@t.com",
                Role = RoleType.STAFF,
                BranchId = "br_test_001",
            }
        );

        // Existing slot: 9:00–9:30 for staff_001
        var tomorrow = DateTimeOffset.UtcNow.Date.AddDays(1);
        var start = new DateTimeOffset(
            tomorrow.Year,
            tomorrow.Month,
            tomorrow.Day,
            9,
            0,
            0,
            TimeSpan.FromHours(4)
        );
        _context.Slots.Add(
            new Slot
            {
                Id = "slot_existing_001",
                BranchId = "br_test_001",
                ServiceTypeId = "svc_test_001",
                StaffId = "usr_staff_001",
                StartAt = start,
                EndAt = start.AddMinutes(30),
                Capacity = 1,
                IsActive = true,
            }
        );

        _context.SaveChanges();
    }

    [Fact]
    public async Task CreateSlot_OverlappingSameStaff_ThrowsConflict()
    {
        var handler = new CreateSlotCommandHandler(_context, _managerUser, _auditService);

        var tomorrow = DateTimeOffset.UtcNow.Date.AddDays(1);
        var start = new DateTimeOffset(
            tomorrow.Year,
            tomorrow.Month,
            tomorrow.Day,
            9,
            15,
            0,
            TimeSpan.FromHours(4)
        );

        // This slot overlaps with 9:00–9:30 for the same staff
        await Assert.ThrowsAsync<ConflictException>(() =>
            handler.Handle(
                new CreateSlotCommand
                {
                    Slots =
                    [
                        new SlotInput
                        {
                            BranchId = "br_test_001",
                            ServiceTypeId = "svc_test_001",
                            StaffId = "usr_staff_001",
                            StartAt = start,
                            EndAt = start.AddMinutes(15),
                            Capacity = 1,
                        },
                    ],
                },
                CancellationToken.None
            )
        );
    }

    [Fact]
    public async Task CreateSlot_NonOverlappingSameStaff_Succeeds()
    {
        var handler = new CreateSlotCommandHandler(_context, _managerUser, _auditService);

        var tomorrow = DateTimeOffset.UtcNow.Date.AddDays(1);
        var start = new DateTimeOffset(
            tomorrow.Year,
            tomorrow.Month,
            tomorrow.Day,
            10,
            0,
            0,
            TimeSpan.FromHours(4)
        );

        // This slot is 10:00–10:15, no overlap with 9:00–9:30
        var result = await handler.Handle(
            new CreateSlotCommand
            {
                Slots =
                [
                    new SlotInput
                    {
                        BranchId = "br_test_001",
                        ServiceTypeId = "svc_test_001",
                        StaffId = "usr_staff_001",
                        StartAt = start,
                        EndAt = start.AddMinutes(15),
                        Capacity = 1,
                    },
                ],
            },
            CancellationToken.None
        );

        Assert.Single(result);
    }

    [Fact]
    public async Task CreateSlot_NoStaffAssigned_SkipsOverlapCheck()
    {
        var handler = new CreateSlotCommandHandler(_context, _managerUser, _auditService);

        var tomorrow = DateTimeOffset.UtcNow.Date.AddDays(1);
        var start = new DateTimeOffset(
            tomorrow.Year,
            tomorrow.Month,
            tomorrow.Day,
            9,
            0,
            0,
            TimeSpan.FromHours(4)
        );

        // Same time as existing slot but no staff assigned — should succeed
        var result = await handler.Handle(
            new CreateSlotCommand
            {
                Slots =
                [
                    new SlotInput
                    {
                        BranchId = "br_test_001",
                        ServiceTypeId = "svc_test_001",
                        StaffId = null,
                        StartAt = start,
                        EndAt = start.AddMinutes(30),
                        Capacity = 1,
                    },
                ],
            },
            CancellationToken.None
        );

        Assert.Single(result);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }
}
