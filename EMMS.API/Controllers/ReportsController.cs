using EMMS.API.Data;
using EMMS.API.DTOs.CommonAndReportDtos;
using EMMS.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EMMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class ReportsController : ControllerBase
{
    private readonly EmmsDbContext _context;

    public ReportsController(EmmsDbContext context)
    {
        _context = context;
    }

    // GET: api/reports/summary
    [HttpGet("summary")]
    public async Task<ActionResult<SummaryReportDto>> GetSummary()
    {
        var now = DateTime.UtcNow;

        var openComplaints = await _context.Complaints
            .AsNoTracking()
            .CountAsync(c => c.Status == ComplaintStatus.Open);

        var statusCounts = await _context.ServiceRequests
            .AsNoTracking()
            .GroupBy(sr => sr.Status)
            .Select(g => new { Status = g.Key.ToString(), Count = g.Count() })
            .ToDictionaryAsync(x => x.Status, x => x.Count);

        var availableElectricians = await _context.Electricians
            .AsNoTracking()
            .CountAsync(e => e.IsActive && e.IsAvailable);

        var overdueSchedules = await _context.MaintenanceSchedules
            .AsNoTracking()
            .CountAsync(ms => ms.IsActive && ms.NextDueDate < now);

        return Ok(new SummaryReportDto
        {
            OpenComplaints = openComplaints,
            RequestsByStatus = statusCounts,
            AvailableElectricians = availableElectricians,
            OverdueSchedules = overdueSchedules
        });
    }

    // GET: api/reports/revenue?month=12&year=2026
    [HttpGet("revenue")]
    public async Task<ActionResult<RevenueReportDto>> GetRevenue(
        [FromQuery] int? month,
        [FromQuery] int? year)
    {
        var targetMonth = month ?? DateTime.UtcNow.Month;
        var targetYear = year ?? DateTime.UtcNow.Year;

        if (targetMonth is < 1 or > 12)
            return BadRequest(new { message = "Month must be between 1 and 12." });

        if (targetYear is < 2000 or > 2100)
            return BadRequest(new { message = "Year is out of valid range." });

        var invoicesInMonth = await _context.Invoices
            .AsNoTracking()
            .Include(i => i.ServiceRequest)
            .Where(i => i.ServiceRequest != null &&
                        i.ServiceRequest.CreatedAt.Month == targetMonth &&
                        i.ServiceRequest.CreatedAt.Year == targetYear)
            .ToListAsync();

        var totalBilled = Math.Round(invoicesInMonth.Sum(i => i.TotalAmount), 2);
        var totalPaid = Math.Round(invoicesInMonth.Where(i => i.IsPaid).Sum(i => i.TotalAmount), 2);

        return Ok(new RevenueReportDto
        {
            Month = targetMonth,
            Year = targetYear,
            TotalBilled = totalBilled,
            TotalPaid = totalPaid
        });
    }

    // GET: api/reports/electrician-workload
    [HttpGet("electrician-workload")]
    public async Task<ActionResult<IEnumerable<ElectricianWorkloadDto>>> GetElectricianWorkload()
    {
        var electricians = await _context.Electricians
            .AsNoTracking()
            .Include(e => e.User)
            .Include(e => e.ServiceRequests)
            .ToListAsync();

        var workload = electricians.Select(e => new ElectricianWorkloadDto
        {
            ElectricianId = e.Id,
            ElectricianName = e.User?.FullName ?? $"Electrician #{e.Id}",
            ActiveJobs = e.ServiceRequests.Count(sr =>
                sr.Status != ServiceRequestStatus.Completed &&
                sr.Status != ServiceRequestStatus.Cancelled),
            CompletedJobs = e.ServiceRequests.Count(sr =>
                sr.Status == ServiceRequestStatus.Completed)
        }).ToList();

        return Ok(workload);
    }
}
