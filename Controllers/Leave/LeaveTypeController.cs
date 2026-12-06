using EoaBackend.Data;
using EoaBackend.DTOs.Leave.LeaveType;
using EoaBackend.Models.Leave;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EoaBackend.Controllers.Leave;

[Authorize]
[ApiController]
[Route("api/leave-types")]
public class LeaveTypeController(ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<LeaveTypeResponse>>> GetLeaveTypes()
    {
        var leaveTypes = await dbContext
            .LeaveTypes.AsNoTracking()
            .Select(leaveType => new LeaveTypeResponse
            {
                Id = leaveType.Id,
                Name = leaveType.Name,
                Description = leaveType.Description,
                MaximumDays = leaveType.MaximumDays,
            })
            .ToListAsync();
        return Ok(leaveTypes);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<LeaveTypeResponse>> GetLeaveType(Guid id)
    {
        var leaveType = await dbContext
            .LeaveTypes.AsNoTracking()
            .Where(leaveType => leaveType.Id == id)
            .Select(leaveType => new LeaveTypeResponse
            {
                Id = leaveType.Id,
                Name = leaveType.Name,
                Description = leaveType.Description,
            })
            .SingleOrDefaultAsync();

        if (leaveType is null)
        {
            return NotFound("Leave type not found.");
        }
        return Ok(leaveType);
    }

    [HttpPost]
    public async Task<ActionResult<LeaveTypeResponse>> CreateLeaveType(
        CraeteLeaveTypeRequest request
    )
    {
        var leaveType = new LeaveType
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Description = request.Description,
            MaximumDays = request.MaximumDays,
        };

        dbContext.LeaveTypes.Add(leaveType);

        await dbContext.SaveChangesAsync();

        var response = new LeaveTypeResponse
        {
            Id = leaveType.Id,
            Name = leaveType.Name,
            Description = leaveType.Description,
            MaximumDays = leaveType.MaximumDays,
        };

        return CreatedAtAction(nameof(GetLeaveType), new { Id = leaveType.Id }, response);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateLeaveType(Guid id, UpdateLeaveTypeRequest request)
    {
        var leaveType = await dbContext.LeaveTypes.SingleOrDefaultAsync(leaveType =>
            leaveType.Id == id
        );

        if (leaveType is null)
        {
            return NotFound("Leave type not found.");
        }

        leaveType.Name = request.Name;
        leaveType.Description = request.Description;
        leaveType.MaximumDays = request.MaximumDays;

        await dbContext.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteLeaveType(Guid id)
    {
        var leaveType = await dbContext.LeaveTypes.SingleOrDefaultAsync(leaveType =>
            leaveType.Id == id
        );

        if (leaveType is null)
        {
            return NotFound("Leave type not found");
        }

        dbContext.LeaveTypes.Remove(leaveType);
        await dbContext.SaveChangesAsync();

        return NoContent();
    }
}
