using EoaBackend.Enums.Leave;

namespace EoaBackend.DTOs.Leave.LeaveRequest;

public record ManagerReviewRequest
{
    public ManagerReviewDecisionStatus Decision { get; init; }
    public string? Comment { get; init; }
}

public record HrDecisonRequest
{
    public bool Approve { get; init; }
    public string? RejectionReason { get; init; }
}

public record CancelLeaveRequestRequest
{
    public string? Reason { get; init; }
}
