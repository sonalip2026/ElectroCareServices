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
public class ComplaintsController : ControllerBase
{
    private readonly EmmsDbContext _context;

    public ComplaintsController(EmmsDbContext context)
    {
        _context = context;
    }

    private string? GetUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

    private bool IsPrivilegedStaff() =>
        User.IsInRole("Admin") || User.IsInRole("Electrician");

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Complaint>>> GetComplaints()
    {
        var userId = GetUserId();
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        if (IsPrivilegedStaff())
        {
            var allComplaints = await _context.Complaints
                .AsNoTracking()
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();

            return Ok(allComplaints);
        }

        var myComplaints = await _context.Complaints
            .AsNoTracking()
            .Where(c => c.CustomerId == userId)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();

        return Ok(myComplaints);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Complaint>> GetComplaint(int id)
    {
        var userId = GetUserId();
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var complaint = await _context.Complaints
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id);

        if (complaint is null)
            return NotFound();

        if (!IsPrivilegedStaff() && complaint.CustomerId != userId)
            return Forbid();

        return Ok(complaint);
    }

    [HttpPost]
    public async Task<ActionResult<Complaint>> CreateComplaint([FromBody] Complaint complaint)
    {
        var userId = GetUserId();
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        complaint.Id = 0;
        complaint.CustomerId = userId;
        complaint.CreatedAt = DateTime.UtcNow;

        _context.Complaints.Add(complaint);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetComplaint), new { id = complaint.Id }, complaint);
    }

    [HttpPatch("{id:int}/status")]
    [Authorize(Roles = "Admin,Electrician")]
    public async Task<IActionResult> UpdateStatus(int id, [FromQuery] ComplaintStatus status, [FromQuery] string? adminRemarks = null)
    {
        var complaint = await _context.Complaints.FirstOrDefaultAsync(c => c.Id == id);
        if (complaint is null)
            return NotFound();

        complaint.Status = status;
        if (adminRemarks is not null)
            complaint.AdminRemarks = adminRemarks;

        await _context.SaveChangesAsync();
        return NoContent();
    }
}
