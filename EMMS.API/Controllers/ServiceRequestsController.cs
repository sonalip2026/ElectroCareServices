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
public class ServiceRequestsController : ControllerBase
{
    private readonly EmmsDbContext _context;

    public ServiceRequestsController(EmmsDbContext context)
    {
        _context = context;
    }

    private string? GetUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ServiceRequest>>> GetServiceRequests()
    {
        var userId = GetUserId();
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var query = _context.ServiceRequests
            .AsNoTracking()
            .Include(s => s.Complaint)
            .Include(s => s.Electrician)
            .AsQueryable();

        if (User.IsInRole("Admin"))
        {
            return Ok(await query.OrderByDescending(s => s.Id).ToListAsync());
        }

        if (User.IsInRole("Electrician"))
        {
            var electrician = await _context.Electricians
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.UserId == userId);

            if (electrician is null)
                return Ok(Array.Empty<ServiceRequest>());

            return Ok(await query
                .Where(s => s.ElectricianId == electrician.Id)
                .OrderByDescending(s => s.Id)
                .ToListAsync());
        }

        return Ok(await query
            .Where(s => s.Complaint != null && s.Complaint.CustomerId == userId)
            .OrderByDescending(s => s.Id)
            .ToListAsync());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ServiceRequest>> GetServiceRequest(int id)
    {
        var userId = GetUserId();
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var request = await _context.ServiceRequests
            .AsNoTracking()
            .Include(s => s.Complaint)
            .Include(s => s.Electrician)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (request is null)
            return NotFound();

        if (User.IsInRole("Admin"))
            return Ok(request);

        if (User.IsInRole("Electrician"))
        {
            var electrician = await _context.Electricians
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.UserId == userId);

            if (electrician is null || request.ElectricianId != electrician.Id)
                return Forbid();

            return Ok(request);
        }

        if (request.Complaint is null || request.Complaint.CustomerId != userId)
            return Forbid();

        return Ok(request);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ServiceRequest>> CreateServiceRequest([FromBody] ServiceRequest request)
    {
        var complaintExists = await _context.Complaints.AnyAsync(c => c.Id == request.ComplaintId);
        if (!complaintExists)
            return BadRequest(new { message = "Specified ComplaintId does not exist." });

        var alreadyAssigned = await _context.ServiceRequests.AnyAsync(s => s.ComplaintId == request.ComplaintId);
        if (alreadyAssigned)
            return Conflict(new { message = "A service request already exists for this complaint." });

        var electricianExists = await _context.Electricians.AnyAsync(e => e.Id == request.ElectricianId);
        if (!electricianExists)
            return BadRequest(new { message = "Specified ElectricianId does not exist." });

        request.Id = 0;

        _context.ServiceRequests.Add(request);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetServiceRequest), new { id = request.Id }, request);
    }

    [HttpPatch("{id:int}/status")]
    [Authorize(Roles = "Admin,Electrician")]
    public async Task<IActionResult> UpdateStatus(int id, [FromQuery] ServiceRequestStatus status)
    {
        var request = await _context.ServiceRequests.FirstOrDefaultAsync(s => s.Id == id);
        if (request is null)
            return NotFound();

        if (!User.IsInRole("Admin"))
        {
            var userId = GetUserId();
            var electrician = await _context.Electricians
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.UserId == userId);

            if (electrician is null || request.ElectricianId != electrician.Id)
                return Forbid();
        }

        request.Status = status;
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
