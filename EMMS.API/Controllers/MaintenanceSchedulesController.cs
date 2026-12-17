using System.Security.Claims;
using EMMS.API.Data;
using EMMS.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EMMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MaintenanceSchedulesController : ControllerBase
{
    private readonly EmmsDbContext _context;

    public MaintenanceSchedulesController(EmmsDbContext context)
    {
        _context = context;
    }

    private string? GetUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

    [HttpGet]
    public async Task<ActionResult<IEnumerable<MaintenanceSchedule>>> GetSchedules()
    {
        var userId = GetUserId();
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var query = _context.MaintenanceSchedules
            .AsNoTracking()
            .Include(m => m.PreferredElectrician)
            .AsQueryable();

        if (User.IsInRole("Admin"))
        {
            return Ok(await query.OrderBy(m => m.NextDueDate).ToListAsync());
        }

        if (User.IsInRole("Electrician"))
        {
            var electrician = await _context.Electricians
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.UserId == userId);

            if (electrician is null)
                return Ok(Array.Empty<MaintenanceSchedule>());

            return Ok(await query
                .Where(m => m.PreferredElectricianId == electrician.Id)
                .OrderBy(m => m.NextDueDate)
                .ToListAsync());
        }

        return Ok(await query
            .Where(m => m.CustomerId == userId)
            .OrderBy(m => m.NextDueDate)
            .ToListAsync());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<MaintenanceSchedule>> GetSchedule(int id)
    {
        var userId = GetUserId();
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var schedule = await _context.MaintenanceSchedules
            .AsNoTracking()
            .Include(m => m.PreferredElectrician)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (schedule is null)
            return NotFound();

        if (User.IsInRole("Admin") || schedule.CustomerId == userId)
            return Ok(schedule);

        if (User.IsInRole("Electrician"))
        {
            var electrician = await _context.Electricians
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.UserId == userId);

            if (electrician is not null && schedule.PreferredElectricianId == electrician.Id)
                return Ok(schedule);
        }

        return Forbid();
    }

    [HttpPost]
    public async Task<ActionResult<MaintenanceSchedule>> CreateSchedule([FromBody] MaintenanceSchedule schedule)
    {
        var userId = GetUserId();
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        if (schedule.PreferredElectricianId.HasValue)
        {
            var electricianExists = await _context.Electricians
                .AnyAsync(e => e.Id == schedule.PreferredElectricianId.Value);
            if (!electricianExists)
                return BadRequest(new { message = "Specified PreferredElectricianId does not exist." });
        }

        schedule.Id = 0;
        schedule.CustomerId = User.IsInRole("Admin") && !string.IsNullOrWhiteSpace(schedule.CustomerId)
            ? schedule.CustomerId
            : userId;
        schedule.IsActive = true;

        _context.MaintenanceSchedules.Add(schedule);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetSchedule), new { id = schedule.Id }, schedule);
    }

    [HttpPatch("{id:int}/schedule")]
    [Authorize(Roles = "Admin,Electrician")]
    public async Task<IActionResult> UpdateSchedule(
        int id,
        [FromQuery] DateTime? nextDueDate = null,
        [FromQuery] bool? isActive = null)
    {
        var schedule = await _context.MaintenanceSchedules.FirstOrDefaultAsync(m => m.Id == id);
        if (schedule is null)
            return NotFound();

        if (!User.IsInRole("Admin"))
        {
            var userId = GetUserId();
            var electrician = await _context.Electricians
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.UserId == userId);

            if (electrician is null || schedule.PreferredElectricianId != electrician.Id)
                return Forbid();
        }

        if (nextDueDate.HasValue)
            schedule.NextDueDate = nextDueDate.Value;

        if (isActive.HasValue)
            schedule.IsActive = isActive.Value;

        await _context.SaveChangesAsync();

        return NoContent();
    }
}
