using FlowCare.Application.Admin.Commands.ConfigureRetentionPeriod;
using FlowCare.Application.Appointments.Commands.BookAppointment;
using FlowCare.Application.Appointments.Commands.RescheduleAppointment;
using FlowCare.Application.Auth.Commands.RegisterCustomer;

namespace FlowCare.Tests;

public class ValidationTests
{
    [Fact]
    public void RegisterCustomer_EmptyUsername_Fails()
    {
        var validator = new RegisterCustomerCommandValidator();
        var command = new RegisterCustomerCommand
        {
            Username = "",
            Password = "Valid@123",
            FullName = "Test User",
            Email = "test@example.com",
        };

        var result = validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Username");
    }

    [Fact]
    public void RegisterCustomer_ValidInput_Passes()
    {
        var validator = new RegisterCustomerCommandValidator();
        var command = new RegisterCustomerCommand
        {
            Username = "validuser",
            Password = "Valid@123",
            FullName = "Test User",
            Email = "test@example.com",
            IdImageStream = new MemoryStream([0x00]),
            IdImageContentType = "image/jpeg",
        };

        var result = validator.Validate(command);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void BookAppointment_EmptySlotId_Fails()
    {
        var validator = new BookAppointmentCommandValidator();
        var command = new BookAppointmentCommand { SlotId = "" };

        var result = validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "SlotId");
    }

    [Fact]
    public void ConfigureRetention_ZeroDays_Fails()
    {
        var validator = new ConfigureRetentionPeriodCommandValidator();
        var command = new ConfigureRetentionPeriodCommand { Days = 0 };

        var result = validator.Validate(command);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void ConfigureRetention_ThirtyDays_Passes()
    {
        var validator = new ConfigureRetentionPeriodCommandValidator();
        var command = new ConfigureRetentionPeriodCommand { Days = 30 };

        var result = validator.Validate(command);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void RescheduleAppointment_EmptyNewSlotId_Fails()
    {
        var validator = new RescheduleAppointmentCommandValidator();
        var command = new RescheduleAppointmentCommand { Id = "appt_001", NewSlotId = "" };

        var result = validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "NewSlotId");
    }
}
