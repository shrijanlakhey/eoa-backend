using EoaBackend.Data;
using EoaBackend.DTOs.Leave.LeaveBalance;
using EoaBackend.Models.Leave;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EoaBackend.Controllers.Leave;

[Authorize]
[ApiController]
[Route("api/leave-balance")]
public class LeaveBalanceController(ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<LeaveBalanceResponse>>> GetLeaveBalances()
    {
        var leaveBalances = await dbContext
            .LeaveBalances.AsNoTracking()
            .Select(balance => new LeaveBalanceResponse
            {
                Id = balance.Id,
                TotalDays = balance.TotalDays,
                UsedDays = balance.UsedDays,
                EmployeeName = balance.Employee.FirstName + " " + balance.Employee.LastName,
            })
            .ToListAsync();

        return Ok(leaveBalances);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<LeaveBalanceResponse>> GetLeaveBalance(Guid id)
    {
        var leaveBalance = await dbContext
            .LeaveBalances.AsNoTracking()
            .Where(balance => balance.Id == id)
            .Select(balance => new LeaveBalanceResponse
            {
                Id = balance.Id,
                TotalDays = balance.TotalDays,
                UsedDays = balance.UsedDays,
                EmployeeName = balance.Employee.FirstName + " " + balance.Employee.LastName,
            })
            .SingleOrDefaultAsync();

        if (leaveBalance is null)
        {
            return NotFound("Leave balance not found.");
        }

        return Ok(leaveBalance);
    }

    [HttpPost]
    public async Task<ActionResult<LeaveBalanceResponse>> CreateLeaveBalance(
        CreateLeaveBalanceRequest request
    )
    {
        var referenceExist = await dbContext.Employees.AnyAsync(x => x.Id == request.EmployeeId);

        if (!referenceExist)
        {
            return BadRequest("Employee was not found");
        }

        if (await dbContext.LeaveBalances.AnyAsync(x => x.EmployeeId == request.EmployeeId))
        {
            return Conflict("That leave balance is already linked to an Employee");
        }

        var leaveBalance = new LeaveBalance
        {
            Id = Guid.NewGuid(),
            TotalDays = request.TotalDays,
            EmployeeId = request.EmployeeId,
        };

        dbContext.LeaveBalances.Add(leaveBalance);
        await dbContext.SaveChangesAsync();

        var response = await dbContext
            .LeaveBalances.AsNoTracking()
            .Where(balance => balance.Id == leaveBalance.Id)
            .Select(balance => new LeaveBalanceResponse
            {
                Id = balance.Id,
                TotalDays = balance.TotalDays,
                EmployeeId = balance.EmployeeId,
            })
            .SingleAsync();

        return CreatedAtAction(nameof(GetLeaveBalance), new { id = leaveBalance.Id }, response);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateLeaveBalance(Guid id, UpdateLeaveBalanceRequest request)
    {
        var leaveBalance = await dbContext.LeaveBalances.SingleOrDefaultAsync(leaveBalance =>
            leaveBalance.Id == id
        );

        if (leaveBalance is null)
        {
            return NotFound("Leave balance not found.");
        }

        if (
            await dbContext.LeaveBalances.AnyAsync(x =>
                x.EmployeeId == request.EmployeeId && x.Id != id
            )
        )
        {
            return Conflict("That employee is already linked to a leave balance.");
        }

        leaveBalance.TotalDays = request.TotalDays;
        leaveBalance.UsedDays = request.UsedDays;
        leaveBalance.EmployeeId = request.EmployeeId;

        await dbContext.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteLeaveBalance(Guid id)
    {
        var leaveBalance = await dbContext.LeaveBalances.SingleOrDefaultAsync(leaveBalance =>
            leaveBalance.Id == id
        );

        if (leaveBalance is null)
        {
            return NotFound("Leave balance not found.");
        }

        dbContext.LeaveBalances.Remove(leaveBalance);
        await dbContext.SaveChangesAsync();

        return NoContent();
    }
}
