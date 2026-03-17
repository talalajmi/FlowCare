using FlowCare.Domain.Common;
using FlowCare.Domain.Enums;

namespace FlowCare.Domain.Entities;

public class Appointment : BaseEntity
{
    public string? SlotId { get; set; }
    public string CustomerId { get; set; } = string.Empty;
    public string BranchId { get; set; } = string.Empty;
    public string ServiceTypeId { get; set; } = string.Empty;
    public string? StaffId { get; set; }
    public AppointmentStatus Status { get; set; } = AppointmentStatus.BOOKED;
    public string? Notes { get; set; }
    public string? AttachmentPath { get; set; }
    public int? QueueNumber { get; set; }

    public Slot? Slot { get; set; }
    public User Customer { get; set; } = null!;
    public Branch Branch { get; set; } = null!;
    public ServiceType ServiceType { get; set; } = null!;
    public User? Staff { get; set; }
}
