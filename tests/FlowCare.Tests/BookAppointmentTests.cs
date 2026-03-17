using FlowCare.Application.Appointments.Commands.BookAppointment;
using FlowCare.Application.Common.Exceptions;
using FlowCare.Application.Common.Interfaces;
using FlowCare.Domain.Entities;
using FlowCare.Domain.Enums;
using FlowCare.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using NSubstitute;

namespace FlowCare.Tests;

public class BookAppointmentTests : IDisposable
{
    private readonly AppDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IFileStorageService _fileService;
    private readonly IAuditService _auditService;

    public BookAppointmentTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new AppDbContext(options);

        _currentUser = Substitute.For<ICurrentUserService>();
        _currentUser.UserId.Returns("usr_cust_001");
        _currentUser.Role.Returns(RoleType.CUSTOMER);
        _currentUser.BranchId.Returns((string?)null);
        _currentUser.IsAuthenticated.Returns(true);

        _fileService = Substitute.For<IFileStorageService>();
        _auditService = Substitute.For<IAuditService>();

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

        _context.Users.Add(
            new User
            {
                Id = "usr_cust_001",
                Username = "test_customer",
                PasswordHash = "hash",
                FullName = "Test Customer",
                Email = "test@test.com",
                Role = RoleType.CUSTOMER,
            }
        );

        var startAt = DateTimeOffset.UtcNow.AddDays(1);
        _context.Slots.Add(
            new Slot
            {
                Id = "slot_test_001",
                BranchId = "br_test_001",
                ServiceTypeId = "svc_test_001",
                StartAt = startAt,
                EndAt = startAt.AddMinutes(15),
                Capacity = 1,
                IsActive = true,
            }
        );

        for (int i = 2; i <= 5; i++)
        {
            _context.Slots.Add(
                new Slot
                {
                    Id = $"slot_test_00{i}",
                    BranchId = "br_test_001",
                    ServiceTypeId = "svc_test_001",
                    StartAt = startAt.AddHours(i),
                    EndAt = startAt.AddHours(i).AddMinutes(15),
                    Capacity = 1,
                    IsActive = true,
                }
            );
        }

        _context.SaveChanges();
    }

    [Fact]
    public async Task BookAppointment_HappyPath_ReturnsBookedAppointment()
    {
        var handler = new BookAppointmentCommandHandler(
            _context,
            _currentUser,
            _fileService,
            _auditService
        );

        var result = await handler.Handle(
            new BookAppointmentCommand { SlotId = "slot_test_001" },
            CancellationToken.None
        );

        Assert.NotNull(result);
        Assert.Equal("BOOKED", result.Status);
        Assert.True(result.QueueNumber > 0);
    }

    [Fact]
    public async Task BookAppointment_InvalidSlotId_ThrowsNotFound()
    {
        var handler = new BookAppointmentCommandHandler(
            _context,
            _currentUser,
            _fileService,
            _auditService
        );

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(
                new BookAppointmentCommand { SlotId = "nonexistent" },
                CancellationToken.None
            )
        );
    }

    [Fact]
    public async Task BookAppointment_DoubleBooking_ThrowsConflict()
    {
        var handler = new BookAppointmentCommandHandler(
            _context,
            _currentUser,
            _fileService,
            _auditService
        );

        // First booking
        await handler.Handle(
            new BookAppointmentCommand { SlotId = "slot_test_001" },
            CancellationToken.None
        );

        // Second booking on same full slot
        await Assert.ThrowsAsync<ConflictException>(() =>
            handler.Handle(
                new BookAppointmentCommand { SlotId = "slot_test_001" },
                CancellationToken.None
            )
        );
    }

    [Fact]
    public async Task BookAppointment_RateLimit_ThrowsAfterThreeBookings()
    {
        var handler = new BookAppointmentCommandHandler(
            _context,
            _currentUser,
            _fileService,
            _auditService
        );

        // Book 3 appointments
        await handler.Handle(
            new BookAppointmentCommand { SlotId = "slot_test_002" },
            CancellationToken.None
        );
        await handler.Handle(
            new BookAppointmentCommand { SlotId = "slot_test_003" },
            CancellationToken.None
        );
        await handler.Handle(
            new BookAppointmentCommand { SlotId = "slot_test_004" },
            CancellationToken.None
        );

        // 4th booking should be rate limited
        await Assert.ThrowsAsync<RateLimitExceededException>(() =>
            handler.Handle(
                new BookAppointmentCommand { SlotId = "slot_test_005" },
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
