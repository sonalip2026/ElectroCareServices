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
public class ElectriciansController : ControllerBase
{
    private readonly EmmsDbContext _context;

    public ElectriciansController(EmmsDbContext context)
    {
        _context = context;
    }

    private string? GetUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Electrician>>> GetElectricians(
        [FromQuery] bool? availableOnly = null,
        [FromQuery] string? serviceArea = null)
    {
        var query = _context.Electricians
            .AsNoTracking()
            .Include(e => e.User)
            .AsQueryable();

        if (availableOnly == true)
            query = query.Where(e => e.IsAvailable && e.IsActive);

        if (!string.IsNullOrWhiteSpace(serviceArea))
            query = query.Where(e => e.ServiceArea.Contains(serviceArea));

        var electricians = await query
            .OrderBy(e => e.Id)
            .ToListAsync();

        return Ok(electricians);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Electrician>> GetElectrician(int id)
    {
        var electrician = await _context.Electricians
            .AsNoTracking()
            .Include(e => e.User)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (electrician is null)
            return NotFound();

        return Ok(electrician);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<Electrician>> CreateElectrician([FromBody] Electrician electrician)
    {
        var userExists = await _context.Users.AnyAsync(u => u.Id == electrician.UserId);
        if (!userExists)
            return BadRequest(new { message = "Specified UserId does not exist." });

        var alreadyProfiled = await _context.Electricians.AnyAsync(e => e.UserId == electrician.UserId);
        if (alreadyProfiled)
            return Conflict(new { message = "An electrician profile already exists for this user." });

        electrician.Id = 0;
        electrician.IsActive = true;

        _context.Electricians.Add(electrician);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetElectrician), new { id = electrician.Id }, electrician);
    }

    [HttpPatch("{id:int}/availability")]
    [Authorize(Roles = "Admin,Electrician")]
    public async Task<IActionResult> UpdateAvailability(int id, [FromQuery] bool isAvailable)
    {
        var electrician = await _context.Electricians.FirstOrDefaultAsync(e => e.Id == id);
        if (electrician is null)
            return NotFound();

        var userId = GetUserId();
        if (!User.IsInRole("Admin") && electrician.UserId != userId)
            return Forbid();

        electrician.IsAvailable = isAvailable;
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
