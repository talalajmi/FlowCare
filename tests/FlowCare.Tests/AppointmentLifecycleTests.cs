using FlowCare.Application.Appointments.Commands.CancelAppointment;
using FlowCare.Application.Appointments.Commands.UpdateAppointmentStatus;
using FlowCare.Application.Common.Exceptions;
using FlowCare.Application.Common.Interfaces;
using FlowCare.Domain.Entities;
using FlowCare.Domain.Enums;
using FlowCare.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using NSubstitute;

namespace FlowCare.Tests;

public class AppointmentLifecycleTests : IDisposable
{
    private readonly AppDbContext _context;
    private readonly ICurrentUserService _staffUser;
    private readonly ICurrentUserService _customerUser;
    private readonly ICurrentUserService _otherCustomerUser;
    private readonly IAuditService _auditService;

    public AppointmentLifecycleTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new AppDbContext(options);
        _auditService = Substitute.For<IAuditService>();

        _staffUser = Substitute.For<ICurrentUserService>();
        _staffUser.UserId.Returns("usr_staff_001");
        _staffUser.Role.Returns(RoleType.STAFF);
        _staffUser.BranchId.Returns("br_test_001");

        _customerUser = Substitute.For<ICurrentUserService>();
        _customerUser.UserId.Returns("usr_cust_001");
        _customerUser.Role.Returns(RoleType.CUSTOMER);

        _otherCustomerUser = Substitute.For<ICurrentUserService>();
        _otherCustomerUser.UserId.Returns("usr_cust_002");
        _otherCustomerUser.Role.Returns(RoleType.CUSTOMER);

        // Seed data
        _context.Branches.Add(
            new Branch
            {
                Id = "br_test_001",
                Name = "Test Branch",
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
        _context.Users.Add(
            new User
            {
                Id = "usr_cust_001",
                Username = "cust1",
                PasswordHash = "h",
                FullName = "Customer 1",
                Email = "c1@t.com",
                Role = RoleType.CUSTOMER,
            }
        );
        _context.Users.Add(
            new User
            {
                Id = "usr_cust_002",
                Username = "cust2",
                PasswordHash = "h",
                FullName = "Customer 2",
                Email = "c2@t.com",
                Role = RoleType.CUSTOMER,
            }
        );

        var start = DateTimeOffset.UtcNow.AddDays(1);
        _context.Slots.Add(
            new Slot
            {
                Id = "slot_lc_001",
                BranchId = "br_test_001",
                ServiceTypeId = "svc_test_001",
                StaffId = "usr_staff_001",
                StartAt = start,
                EndAt = start.AddMinutes(15),
                Capacity = 1,
                IsActive = true,
            }
        );

        _context.Appointments.Add(
            new Appointment
            {
                Id = "appt_lc_001",
                SlotId = "slot_lc_001",
                CustomerId = "usr_cust_001",
                BranchId = "br_test_001",
                ServiceTypeId = "svc_test_001",
                StaffId = "usr_staff_001",
                Status = AppointmentStatus.BOOKED,
                QueueNumber = 1,
            }
        );

        _context.SaveChanges();
    }

    // --- Cancel Tests ---

    [Fact]
    public async Task Cancel_OwnBookedAppointment_Succeeds()
    {
        var handler = new CancelAppointmentCommandHandler(_context, _customerUser, _auditService);

        var result = await handler.Handle(
            new CancelAppointmentCommand { Id = "appt_lc_001" },
            CancellationToken.None
        );

        Assert.Equal("CANCELLED", result.Status);
    }

    [Fact]
    public async Task Cancel_OtherCustomerAppointment_ThrowsForbidden()
    {
        var handler = new CancelAppointmentCommandHandler(
            _context,
            _otherCustomerUser,
            _auditService
        );

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            handler.Handle(
                new CancelAppointmentCommand { Id = "appt_lc_001" },
                CancellationToken.None
            )
        );
    }

    [Fact]
    public async Task Cancel_AlreadyCancelled_ThrowsConflict()
    {
        var appt = await _context.Appointments.FirstAsync(a => a.Id == "appt_lc_001");
        appt.Status = AppointmentStatus.CANCELLED;
        await _context.SaveChangesAsync();

        var handler = new CancelAppointmentCommandHandler(_context, _customerUser, _auditService);

        await Assert.ThrowsAsync<ConflictException>(() =>
            handler.Handle(
                new CancelAppointmentCommand { Id = "appt_lc_001" },
                CancellationToken.None
            )
        );
    }

    // --- Status Transition Tests ---

    [Fact]
    public async Task StatusUpdate_BookedToCheckedIn_Succeeds()
    {
        var handler = new UpdateAppointmentStatusCommandHandler(
            _context,
            _staffUser,
            _auditService
        );

        var result = await handler.Handle(
            new UpdateAppointmentStatusCommand { Id = "appt_lc_001", Status = "CHECKED_IN" },
            CancellationToken.None
        );

        Assert.Equal("CHECKED_IN", result.Status);
    }

    [Fact]
    public async Task StatusUpdate_BookedToCompleted_ThrowsConflict()
    {
        var handler = new UpdateAppointmentStatusCommandHandler(
            _context,
            _staffUser,
            _auditService
        );

        // BOOKED → COMPLETED is not a valid transition (must go through CHECKED_IN first)
        await Assert.ThrowsAsync<ConflictException>(() =>
            handler.Handle(
                new UpdateAppointmentStatusCommand { Id = "appt_lc_001", Status = "COMPLETED" },
                CancellationToken.None
            )
        );
    }

    [Fact]
    public async Task StatusUpdate_CheckedInToCompleted_Succeeds()
    {
        var appt = await _context.Appointments.FirstAsync(a => a.Id == "appt_lc_001");
        appt.Status = AppointmentStatus.CHECKED_IN;
        await _context.SaveChangesAsync();

        var handler = new UpdateAppointmentStatusCommandHandler(
            _context,
            _staffUser,
            _auditService
        );

        var result = await handler.Handle(
            new UpdateAppointmentStatusCommand { Id = "appt_lc_001", Status = "COMPLETED" },
            CancellationToken.None
        );

        Assert.Equal("COMPLETED", result.Status);
    }

    [Fact]
    public async Task StatusUpdate_CheckedInToNoShow_Succeeds()
    {
        var appt = await _context.Appointments.FirstAsync(a => a.Id == "appt_lc_001");
        appt.Status = AppointmentStatus.CHECKED_IN;
        await _context.SaveChangesAsync();

        var handler = new UpdateAppointmentStatusCommandHandler(
            _context,
            _staffUser,
            _auditService
        );

        var result = await handler.Handle(
            new UpdateAppointmentStatusCommand { Id = "appt_lc_001", Status = "NO_SHOW" },
            CancellationToken.None
        );

        Assert.Equal("NO_SHOW", result.Status);
    }

    [Fact]
    public async Task StatusUpdate_CompletedToAnything_ThrowsConflict()
    {
        var appt = await _context.Appointments.FirstAsync(a => a.Id == "appt_lc_001");
        appt.Status = AppointmentStatus.COMPLETED;
        await _context.SaveChangesAsync();

        var handler = new UpdateAppointmentStatusCommandHandler(
            _context,
            _staffUser,
            _auditService
        );

        // COMPLETED is a terminal state — no transitions allowed
        await Assert.ThrowsAsync<ConflictException>(() =>
            handler.Handle(
                new UpdateAppointmentStatusCommand { Id = "appt_lc_001", Status = "CHECKED_IN" },
                CancellationToken.None
            )
        );
    }

    [Fact]
    public async Task StatusUpdate_NonExistentAppointment_ThrowsNotFound()
    {
        var handler = new UpdateAppointmentStatusCommandHandler(
            _context,
            _staffUser,
            _auditService
        );

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(
                new UpdateAppointmentStatusCommand { Id = "nonexistent", Status = "CHECKED_IN" },
                CancellationToken.None
            )
        );
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }
}
