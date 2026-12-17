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
public class InvoicesController : ControllerBase
{
    private readonly EmmsDbContext _context;

    public InvoicesController(EmmsDbContext context)
    {
        _context = context;
    }

    private string? GetUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Invoice>>> GetInvoices()
    {
        var userId = GetUserId();
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var query = _context.Invoices
            .AsNoTracking()
            .Include(i => i.Items)
            .Include(i => i.ServiceRequest)
                .ThenInclude(sr => sr!.Complaint)
            .AsQueryable();

        if (User.IsInRole("Admin"))
        {
            return Ok(await query.OrderByDescending(i => i.Id).ToListAsync());
        }

        if (User.IsInRole("Electrician"))
        {
            var electrician = await _context.Electricians
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.UserId == userId);

            if (electrician is null)
                return Ok(Array.Empty<Invoice>());

            return Ok(await query
                .Where(i => i.ServiceRequest != null && i.ServiceRequest.ElectricianId == electrician.Id)
                .OrderByDescending(i => i.Id)
                .ToListAsync());
        }

        return Ok(await query
            .Where(i => i.ServiceRequest != null
                     && i.ServiceRequest.Complaint != null
                     && i.ServiceRequest.Complaint.CustomerId == userId)
            .OrderByDescending(i => i.Id)
            .ToListAsync());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Invoice>> GetInvoice(int id)
    {
        var userId = GetUserId();
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var invoice = await _context.Invoices
            .AsNoTracking()
            .Include(i => i.Items)
            .Include(i => i.ServiceRequest)
                .ThenInclude(sr => sr!.Complaint)
            .FirstOrDefaultAsync(i => i.Id == id);

        if (invoice is null)
            return NotFound();

        if (User.IsInRole("Admin"))
            return Ok(invoice);

        if (User.IsInRole("Electrician"))
        {
            var electrician = await _context.Electricians
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.UserId == userId);

            if (electrician is not null && invoice.ServiceRequest?.ElectricianId == electrician.Id)
                return Ok(invoice);
        }

        if (invoice.ServiceRequest?.Complaint?.CustomerId == userId)
            return Ok(invoice);

        return Forbid();
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<Invoice>> CreateInvoice([FromBody] Invoice invoice)
    {
        var serviceRequestExists = await _context.ServiceRequests
            .AnyAsync(sr => sr.Id == invoice.ServiceRequestId);
        if (!serviceRequestExists)
            return BadRequest(new { message = "Specified ServiceRequestId does not exist." });

        invoice.Id = 0;

        if (string.IsNullOrWhiteSpace(invoice.InvoiceNumber))
            invoice.InvoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";

        if (invoice.Items is not null && invoice.Items.Count > 0)
        {
            foreach (var item in invoice.Items)
            {
                item.Id = 0;
            }

            invoice.MaterialTotal = invoice.Items.Sum(item => item.Quantity * item.UnitPrice);
        }

        invoice.TotalAmount = invoice.LabourCharge + invoice.MaterialTotal + invoice.TaxAmount;
        invoice.PaidOn = invoice.IsPaid ? (invoice.PaidOn ?? DateTime.UtcNow) : null;

        _context.Invoices.Add(invoice);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetInvoice), new { id = invoice.Id }, invoice);
    }

    [HttpPatch("{id:int}/mark-paid")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> MarkPaid(int id, [FromQuery] bool isPaid = true)
    {
        var invoice = await _context.Invoices.FirstOrDefaultAsync(i => i.Id == id);
        if (invoice is null)
            return NotFound();

        invoice.IsPaid = isPaid;
        invoice.PaidOn = isPaid ? DateTime.UtcNow : null;

        await _context.SaveChangesAsync();
        return NoContent();
    }
}
