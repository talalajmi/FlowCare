using MediatR;

namespace FlowCare.Application.Queue.Queries.GetQueuePosition;

public record GetQueuePositionQuery : IRequest<QueuePositionDto>
{
    public string BranchId { get; init; } = string.Empty;
}

public class QueuePositionDto
{
    public string BranchId { get; set; } = string.Empty;
    public string BranchName { get; set; } = string.Empty;
    public DateOnly Date { get; set; }
    public int CurrentServing { get; set; }
    public int NextInLine { get; set; }
    public int TotalWaiting { get; set; }
    public int TotalCheckedIn { get; set; }
    public int TotalCompleted { get; set; }
    public int TotalNoShow { get; set; }
    public int TotalBooked { get; set; }
}
