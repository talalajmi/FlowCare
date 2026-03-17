using FlowCare.Domain.Common;

namespace FlowCare.Domain.Entities;

public class Branch : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string Timezone { get; set; } = "Asia/Muscat";
    public bool IsActive { get; set; } = true;

    public ICollection<ServiceType> ServiceTypes { get; set; } = new List<ServiceType>();
    public ICollection<Slot> Slots { get; set; } = new List<Slot>();
    public ICollection<User> Users { get; set; } = new List<User>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
