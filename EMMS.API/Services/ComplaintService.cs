using EMMS.API.Data;
using EMMS.API.DTOs.CommonAndReportDtos;
using EMMS.API.DTOs.Complaints;
using EMMS.API.Interfaces;
using EMMS.API.Models;
using Microsoft.EntityFrameworkCore;

namespace EMMS.API.Services;

public class ComplaintService : IComplaintService
{
    private readonly EmmsDbContext _context;
    private readonly ILogger<ComplaintService> _logger;

    public ComplaintService(EmmsDbContext context, ILogger<ComplaintService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<ComplaintResponseDto> CreateAsync(CreateComplaintDto dto, string customerId)
    {
        var complaint = new Complaint
        {
            CustomerId = customerId,
            Title = dto.Title.Trim(),
            Description = dto.Description.Trim(),
            Category = dto.Category,
            Priority = dto.Priority,
            ServiceAddress = dto.ServiceAddress.Trim(),
            Status = ComplaintStatus.Open,
            CreatedAt = DateTime.UtcNow
        };

        _context.Complaints.Add(complaint);
        await _context.SaveChangesAsync();

        var customerName = await _context.Users
            .Where(u => u.Id == customerId)
            .Select(u => u.FullName)
            .FirstOrDefaultAsync();

        return MapToDto(complaint, customerName);
    }

    public async Task<PagedResultDto<ComplaintResponseDto>> GetAllAsync(
        string userId,
        bool isAdmin,
        ComplaintStatus? status,
        ComplaintCategory? category,
        ComplaintPriority? priority,
        int pageNumber = 1,
        int pageSize = 10)
    {
        pageNumber = pageNumber < 1 ? 1 : pageNumber;
        pageSize = pageSize < 1 ? 10 : Math.Min(pageSize, 100);

        var query = _context.Complaints
            .Include(c => c.Customer)
            .AsNoTracking()
            .AsQueryable();

        if (!isAdmin)
        {
            query = query.Where(c => c.CustomerId == userId);
        }

        if (status.HasValue)
            query = query.Where(c => c.Status == status.Value);

        if (category.HasValue)
            query = query.Where(c => c.Category == category.Value);

        if (priority.HasValue)
            query = query.Where(c => c.Priority == priority.Value);

        var totalCount = await query.CountAsync();

        // Rule C4: Emergency priority comes first for admin
        IOrderedQueryable<Complaint> orderedQuery = isAdmin
            ? query
                .OrderByDescending(c => c.Priority == ComplaintPriority.Emergency)
                .ThenByDescending(c => c.Priority)
                .ThenByDescending(c => c.CreatedAt)
            : query.OrderByDescending(c => c.CreatedAt);

        var items = await orderedQuery
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new ComplaintResponseDto
            {
                Id = c.Id,
                CustomerId = c.CustomerId,
                CustomerName = c.Customer != null ? c.Customer.FullName : null,
                Title = c.Title,
                Description = c.Description,
                Category = c.Category,
                Priority = c.Priority,
                ServiceAddress = c.ServiceAddress,
                Status = c.Status,
                AdminRemarks = c.AdminRemarks,
                CreatedAt = c.CreatedAt
            })
            .ToListAsync();

        return new PagedResultDto<ComplaintResponseDto>
        {
            Items = items,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<ComplaintResponseDto> GetByIdAsync(int id, string userId, bool isAdmin)
    {
        var complaint = await _context.Complaints
            .Include(c => c.Customer)
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new KeyNotFoundException($"Complaint {id} was not found.");

        if (!isAdmin && complaint.CustomerId != userId)
            throw new UnauthorizedAccessException("You are not authorized to view this complaint.");

        return MapToDto(complaint, complaint.Customer?.FullName);
    }

    public async Task<ComplaintResponseDto> UpdateAsync(int id, UpdateComplaintDto dto, string customerId)
    {
        var complaint = await _context.Complaints
            .Include(c => c.Customer)
            .FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new KeyNotFoundException($"Complaint {id} was not found.");

        // Rule C1
        if (complaint.CustomerId != customerId)
            throw new UnauthorizedAccessException("You can edit only your own complaints.");

        // Rule C2
        if (complaint.Status != ComplaintStatus.Open)
            throw new InvalidOperationException("A complaint can be edited only while its status is Open.");

        complaint.Title = dto.Title.Trim();
        complaint.Description = dto.Description.Trim();
        complaint.Category = dto.Category;
        complaint.Priority = dto.Priority;
        complaint.ServiceAddress = dto.ServiceAddress.Trim();

        await _context.SaveChangesAsync();

        return MapToDto(complaint, complaint.Customer?.FullName);
    }

    public async Task<ComplaintResponseDto> ReviewAsync(int id, ReviewComplaintDto dto)
    {
        var complaint = await _context.Complaints
            .Include(c => c.Customer)
            .FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new KeyNotFoundException($"Complaint {id} was not found.");

        // Rule C3: Rejected complaint must have remarks
        if (!dto.Approve && string.IsNullOrWhiteSpace(dto.AdminRemarks))
            throw new InvalidOperationException("AdminRemarks are required when rejecting a complaint.");

        complaint.Status = dto.Approve ? ComplaintStatus.Approved : ComplaintStatus.Rejected;
        complaint.AdminRemarks = dto.AdminRemarks?.Trim();

        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Complaint {ComplaintId} reviewed: Status={Status}",
            complaint.Id,
            complaint.Status);

        return MapToDto(complaint, complaint.Customer?.FullName);
    }

    private static ComplaintResponseDto MapToDto(Complaint c, string? customerName) => new()
    {
        Id = c.Id,
        CustomerId = c.CustomerId,
        CustomerName = customerName,
        Title = c.Title,
        Description = c.Description,
        Category = c.Category,
        Priority = c.Priority,
        ServiceAddress = c.ServiceAddress,
        Status = c.Status,
        AdminRemarks = c.AdminRemarks,
        CreatedAt = c.CreatedAt
    };
}
