using FlowCare.Application.Common.Models;
using MediatR;

namespace FlowCare.Application.Slots.Queries.ListAvailableSlots;

public record ListAvailableSlotsQuery : IRequest<PagedResult<SlotDto>>
{
    public string BranchId { get; init; } = string.Empty;
    public string? ServiceTypeId { get; init; }
    public DateOnly? Date { get; init; }
    public int Page { get; init; } = 1;
    public int Size { get; init; } = 20;
}

public class SlotDto
{
    public string Id { get; set; } = string.Empty;
    public string BranchId { get; set; } = string.Empty;
    public string ServiceTypeId { get; set; } = string.Empty;
    public string? ServiceTypeName { get; set; }
    public string? StaffId { get; set; }
    public string? StaffName { get; set; }
    public DateTimeOffset StartAt { get; set; }
    public DateTimeOffset EndAt { get; set; }
    public int Capacity { get; set; }
    public bool IsAvailable { get; set; }
}
