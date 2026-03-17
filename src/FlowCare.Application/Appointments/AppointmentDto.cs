namespace FlowCare.Application.Appointments;

public class AppointmentDto
{
    public string Id { get; set; } = string.Empty;
    public string? SlotId { get; set; }
    public string CustomerId { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string BranchId { get; set; } = string.Empty;
    public string BranchName { get; set; } = string.Empty;
    public string ServiceTypeId { get; set; } = string.Empty;
    public string ServiceTypeName { get; set; } = string.Empty;
    public string? StaffId { get; set; }
    public string? StaffName { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public bool HasAttachment { get; set; }
    public int? QueueNumber { get; set; }
    public DateTimeOffset StartAt { get; set; }
    public DateTimeOffset EndAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
