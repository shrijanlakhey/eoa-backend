using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using EoaBackend.Data;
using EoaBackend.DTOs.Leave.LeaveRequest;
using EoaBackend.Enums.Leave;
using EoaBackend.Models.Identity;
using EoaBackend.Models.Leave;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EoaBackend.Controllers.Leave;

[Authorize]
[ApiController]
[Route("/api/leave-request")]
public class LeaveRequestController(ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<LeaveRequestResponse>>> GetLeaveRequests()
    {
        var query = RequestQuery();

        if (User.IsInRole(Roles.Employee))
        {
            if (!TryGetUserId(out var userId))
            {
                return Unauthorized();
            }

            query = query.Where(leaveRequest => leaveRequest.Employee.UserId == userId);
        }
        else if (!CanReviewRequests())
        {
            return Forbid();
        }
        var leaveRequests = await query
            .OrderByDescending(leaveRequest => leaveRequest.StartDate)
            .ToListAsync();

        return Ok(leaveRequests);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<LeaveRequestResponse>> GetLeaveRequest(Guid id)
    {
        var query = RequestQuery().Where(leaveRequest => leaveRequest.Id == id);

        if (User.IsInRole(Roles.Employee))
        {
            if (!TryGetUserId(out var userId))
            {
                return Unauthorized();
            }

            query = query.Where(request => request.Employee.UserId == userId);
        }
        else if (!CanReviewRequests())
        {
            return Forbid();
        }

        var leaveRequest = await query.SingleOrDefaultAsync();

        if (leaveRequest is null)
        {
            return NotFound("Leave request not found.");
        }

        return Ok(leaveRequest);
    }

    [HttpPost]
    [Authorize(Roles = "Employee")]
    public async Task<ActionResult<LeaveRequestResponse>> CreateLeaveRequest(
        CreateLeaveRequestRequest request
    )
    {
        if (request.EndDate < request.StartDate)
        {
            return BadRequest("End date must be on or after start date.");
        }
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var employeeId = await dbContext
            .Employees.Where(employee => employee.UserId == userId)
            .Select(employee => (Guid?)employee.Id)
            .SingleOrDefaultAsync();

        if (employeeId is null)
        {
            return BadRequest("Your user account is not linked to an employee.");
        }

        if (!await dbContext.LeaveTypes.AnyAsync(type => type.Id == request.LeaveTypeId))
        {
            return BadRequest("Leave type not found.");
        }

        var leaveRequest = new LeaveRequest
        {
            Id = Guid.NewGuid(),
            Reason = request.Reason,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            LeaveTypeId = request.LeaveTypeId,
            EmployeeId = request.EmployeeId,
        };

        dbContext.LeaveRequests.Add(leaveRequest);
        await dbContext.SaveChangesAsync();

        var response = await RequestQuery().SingleAsync(item => item.Id == leaveRequest.Id);

        return CreatedAtAction(
            nameof(GetLeaveRequest),
            new { id = leaveRequest.Id },
            ToResponse(response)
        );
    }

    [HttpPost("{id:guid}/manager-review")]
    [Authorize(Roles = "Manager,Admin")]
    public async Task<IActionResult> ReviewLeaveRequest(Guid id, ManagerReviewRequest request)
    {
        var leaveRequest = await dbContext.LeaveRequests.SingleOrDefaultAsync(item =>
            item.Id == id
        );

        if (leaveRequest is null)
        {
            return NotFound("Leave request not found.");
        }

        if (leaveRequest.Status != LeaveRequestStatus.Pending)
        {
            return Conflict("Only pending requests can be reviewed.");
        }

        if (
            request.Decision == ManagerReviewDecisionStatus.Reject
            && string.IsNullOrWhiteSpace(request.Comment)
        )
        {
            return BadRequest("A comment is required when rejecting a request.");
        }

        if (request.Decision == ManagerReviewDecisionStatus.Verify)
        {
            leaveRequest.Status = LeaveRequestStatus.UnderReview;
        }
        else if (request.Decision == ManagerReviewDecisionStatus.Reject)
        {
            leaveRequest.Status = LeaveRequestStatus.Rejected;
        }
        else
        {
            throw new ArgumentOutOfRangeException(
                nameof(request),
                request.Decision,
                "Unsupported review decision."
            );
        }

        await dbContext.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("{id:guid}/hr-decision")]
    [Authorize(Roles = "HR,Admin")]
    public async Task<IActionResult> DecideLeaveRequest(Guid id, HrDecisonRequest request)
    {
        var leaveRequest = await dbContext.LeaveRequests.SingleOrDefaultAsync(item =>
            item.Id == id
        );

        if (leaveRequest is null)
        {
            return NotFound("Leave request not found.");
        }

        if (leaveRequest.Status != LeaveRequestStatus.UnderReview)
        {
            return Conflict("Only requests under review can receive an HR decision.");
        }

        if (!request.Approve && string.IsNullOrWhiteSpace(request.RejectionReason))
        {
            return BadRequest("A rejection reason is required");
        }

        leaveRequest.Status = request.Approve
            ? LeaveRequestStatus.Approved
            : LeaveRequestStatus.Rejected;

        await dbContext.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Roles = "Employee")]
    public async Task<IActionResult> CancelLeaveRequest(Guid id, CancelLeaveRequestRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var employeeId = await dbContext
            .Employees.Where(employee => employee.UserId == userId)
            .Select(employee => (Guid?)employee.Id)
            .SingleOrDefaultAsync();

        if (employeeId is null)
        {
            return BadRequest("Your user account is not linked to an employee.");
        }

        var leaveRequest = await dbContext.LeaveRequests.SingleOrDefaultAsync(item =>
            item.Id == id && item.EmployeeId == employeeId.Value
        );

        if (leaveRequest is null)
        {
            return NotFound("Leave request not found.");
        }

        if (leaveRequest.Status != LeaveRequestStatus.Pending)
        {
            return Conflict("Only pending requests can be cancelled.");
        }

        leaveRequest.Status = LeaveRequestStatus.Cancelled;
        leaveRequest.CancellationReason = request.Reason;
        leaveRequest.CancelledAt = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync();
        return NoContent();
    }

    private IQueryable<LeaveRequest> RequestQuery() =>
        dbContext
            .LeaveRequests.AsNoTracking()
            .Include(request => request.Employee)
            .Include(request => request.LeaveType);

    private bool CanReviewRequests() =>
        User.IsInRole(Roles.Manager) || User.IsInRole(Roles.HR) || User.IsInRole(Roles.Admin);

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out userId);

    private static LeaveRequestResponse ToResponse(LeaveRequest request) =>
        new()
        {
            Id = request.Id,
            Reason = request.Reason,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Status = request.Status,
            LeaveTypeId = request.LeaveTypeId,
            LeaveTypeName = request.LeaveType.Name,
            EmployeeId = request.EmployeeId,
            EmployeeName = $"{request.Employee.FirstName} {request.Employee.LastName}",
        };
}
