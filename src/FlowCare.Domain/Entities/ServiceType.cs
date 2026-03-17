using FlowCare.Domain.Common;

namespace FlowCare.Domain.Entities;

public class ServiceType : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DurationMinutes { get; set; }
    public string BranchId { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public Branch Branch { get; set; } = null!;
    public ICollection<StaffServiceType> StaffServiceTypes { get; set; } = [];
    public ICollection<Slot> Slots { get; set; } = [];
}
