using EoaBackend.Data;
using EoaBackend.DTOs.Leave.Holiday;
using EoaBackend.Models.Leave;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EoaBackend.Controllers.Leave;

[Authorize]
[ApiController]
[Route("api/leaves")]
public class HolidayController(ApplicationDbContext dbContext) : ControllerBase
{
    // Permissions need to be created
    [HttpGet]
    public async Task<ActionResult<IEnumerable<HolidayResponse>>> GetHolidays()
    {
        var holidays = await dbContext
            .Holidays.AsNoTracking()
            .Select(holiday => new HolidayResponse
            {
                Id = holiday.Id,
                Name = holiday.Name,
                Description = holiday.Description,
                Date = holiday.Date,
            })
            .ToListAsync();

        return Ok(holidays);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<HolidayResponse>> GetHoliday(Guid id)
    {
        var holiday = await dbContext
            .Holidays.AsNoTracking()
            .Where(holiday => holiday.Id == id)
            .Select(holiday => new HolidayResponse
            {
                Id = holiday.Id,
                Name = holiday.Name,
                Description = holiday.Description,
                Date = holiday.Date,
            })
            .SingleOrDefaultAsync();

        if (holiday is null)
        {
            return NotFound("Holiday not found.");
        }

        return Ok(holiday);
    }

    [HttpPost]
    public async Task<ActionResult<HolidayResponse>> CreateHoliday(CreateHolidayRequest request)
    {
        var holiday = new Holiday
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Description = request.Description,
            Date = request.Date,
        };

        dbContext.Holidays.Add(holiday);
        await dbContext.SaveChangesAsync();

        var response = new HolidayResponse
        {
            Id = holiday.Id,
            Name = holiday.Name,
            Description = holiday.Description,
            Date = holiday.Date,
        };

        return CreatedAtAction(nameof(GetHoliday), new { id = holiday.Id }, response);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateHoliday(Guid id, UpdateHolidayRequest request)
    {
        var holiday = await dbContext.Holidays.SingleOrDefaultAsync(holiday => holiday.Id == id);

        if (holiday is null)
        {
            return NotFound("Holiday is not found.");
        }

        holiday.Name = request.Name;
        holiday.Description = request.Description;
        holiday.Date = request.Date;

        await dbContext.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteHoliday(Guid id)
    {
        var holiday = await dbContext.Holidays.SingleOrDefaultAsync(holiday => holiday.Id == id);

        if (holiday is null)
        {
            return NotFound("Holiday not found.");
        }

        dbContext.Holidays.Remove(holiday);
        await dbContext.SaveChangesAsync();

        return NoContent();
    }
}
