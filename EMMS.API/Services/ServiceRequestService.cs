using EMMS.API.Data;
using EMMS.API.DTOs.CommonAndReportDtos;

using EMMS.API.DTOs.ServiceRequests;
using EMMS.API.Interfaces;
using EMMS.API.Models;
using Microsoft.EntityFrameworkCore;

namespace EMMS.API.Services;

public class ServiceRequestService : IServiceRequestService
{
    private readonly EmmsDbContext _context;
    private readonly ILogger<ServiceRequestService> _logger;

    public ServiceRequestService(EmmsDbContext context, ILogger<ServiceRequestService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<ServiceRequestResponseDto> CreateAsync(CreateServiceRequestDto dto)
    {
        var complaint = await _context.Complaints
            .FirstOrDefaultAsync(c => c.Id == dto.ComplaintId)
            ?? throw new KeyNotFoundException($"Complaint {dto.ComplaintId} was not found.");

        // Rule SR1: Only Approved complaints can become a ServiceRequest
        if (complaint.Status != ComplaintStatus.Approved)
            throw new InvalidOperationException("A service request can only be created from an Approved complaint.");

        var existingRequest = await _context.ServiceRequests
            .AnyAsync(sr => sr.ComplaintId == dto.ComplaintId);
        if (existingRequest)
            throw new InvalidOperationException($"A service request already exists for complaint {dto.ComplaintId}.");

        var request = new ServiceRequest
        {
            ComplaintId = complaint.Id,
            Status = ServiceRequestStatus.Pending,
            EstimatedCost = dto.EstimatedCost,
            CreatedAt = DateTime.UtcNow
        };

        // Rule SR2: Complaint moves to InProgress when service request is created
        complaint.Status = ComplaintStatus.UnderReview;

        _context.ServiceRequests.Add(request);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Created ServiceRequest {RequestId} from Complaint {ComplaintId}", request.Id, complaint.Id);

        return await GetByIdInternalAsync(request.Id);
    }

    public async Task<PagedResultDto<ServiceRequestResponseDto>> GetAllAsync(
        string userId,
        bool isAdmin,
        bool isElectrician,
        ServiceRequestStatus? status,
        int pageNumber = 1,
        int pageSize = 10)
    {
        pageNumber = pageNumber < 1 ? 1 : pageNumber;
        pageSize = pageSize < 1 ? 10 : Math.Min(pageSize, 100);

        var query = _context.ServiceRequests
            .Include(sr => sr.Complaint)
            .Include(sr => sr.Electrician!)
                .ThenInclude(e => e.User)
            .AsNoTracking()
            .AsQueryable();

        if (!isAdmin)
        {
            if (isElectrician)
            {
                var electricianId = await _context.Electricians
                    .Where(e => e.UserId == userId)
                    .Select(e => (int?)e.Id)
                    .FirstOrDefaultAsync();

                query = query.Where(sr => electricianId != null && sr.ElectricianId == electricianId);
            }
            else
            {
                query = query.Where(sr => sr.Complaint != null && sr.Complaint.CustomerId == userId);
            }
        }

        if (status.HasValue)
            query = query.Where(sr => sr.Status == status.Value);

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(sr => sr.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(sr => MapToDto(sr))
            .ToListAsync();

        return new PagedResultDto<ServiceRequestResponseDto>
        {
            Items = items,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<ServiceRequestResponseDto> GetByIdAsync(int id, string userId, bool isAdmin, bool isElectrician)
    {
        var sr = await _context.ServiceRequests
            .Include(x => x.Complaint)
            .Include(x => x.Electrician!)
                .ThenInclude(e => e.User)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new KeyNotFoundException($"ServiceRequest {id} was not found.");

        if (!isAdmin)
        {
            var isCustomerOwner = sr.Complaint?.CustomerId == userId;
            var isAssignedElectrician = isElectrician && sr.Electrician?.UserId == userId;

            if (!isCustomerOwner && !isAssignedElectrician)
                throw new UnauthorizedAccessException("You are not authorized to view this service request.");
        }

        return MapToDto(sr);
    }

    public async Task<ServiceRequestResponseDto> AssignElectricianAsync(int id, AssignElectricianDto dto)
    {
        var sr = await _context.ServiceRequests
            .Include(x => x.Complaint)
            .Include(x => x.Electrician!)
                .ThenInclude(e => e.User)
            .FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new KeyNotFoundException($"ServiceRequest {id} was not found.");

        var electrician = await _context.Electricians
            .Include(e => e.User)
            .FirstOrDefaultAsync(e => e.Id == dto.ElectricianId)
            ?? throw new KeyNotFoundException($"Electrician {dto.ElectricianId} was not found.");

        // Rule E1: Inactive or unavailable electrician cannot be assigned
        if (!electrician.IsActive || !electrician.IsAvailable)
            throw new InvalidOperationException("Electrician is either inactive or not available.");

        // Rule E2: No double-booking on the same day for non-cancelled requests
        var targetDate = dto.ScheduledDate.Date;
        var nextDay = targetDate.AddDays(1);

        var hasConflict = await _context.ServiceRequests.AnyAsync(x =>
            x.Id != sr.Id &&
            x.ElectricianId == electrician.Id &&
            x.ScheduledDate != null &&
            x.ScheduledDate.Value >= targetDate &&
            x.ScheduledDate.Value < nextDay &&
            x.Status != ServiceRequestStatus.Cancelled);

        if (hasConflict)
            throw new InvalidOperationException("Electrician already has a scheduled job on this date.");

        sr.ElectricianId = electrician.Id;
        sr.ScheduledDate = dto.ScheduledDate;
        if (dto.EstimatedCost.HasValue)
            sr.EstimatedCost = dto.EstimatedCost.Value;

        if (sr.Status == ServiceRequestStatus.Pending)
            sr.Status = ServiceRequestStatus.Assigned;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Assigned Electrician {ElectricianId} to ServiceRequest {RequestId}", electrician.Id, sr.Id);

        return await GetByIdInternalAsync(sr.Id);
    }

    public async Task<ServiceRequestResponseDto> ChangeStatusAsync(int id, ChangeStatusDto dto, string userId, bool isAdmin)
    {
        var sr = await _context.ServiceRequests
            .Include(x => x.Complaint)
            .Include(x => x.Electrician)
            .FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new KeyNotFoundException($"ServiceRequest {id} was not found.");

        var isAssignedElectrician = sr.Electrician?.UserId == userId;
        if (!isAdmin && !isAssignedElectrician)
            throw new UnauthorizedAccessException("Only an admin or the assigned electrician can update service request status.");

        // Rule SR4: Completed or Cancelled cannot transition further
        if (sr.Status is ServiceRequestStatus.Completed or ServiceRequestStatus.Cancelled)
            throw new InvalidOperationException($"Cannot change status of a {sr.Status} service request.");

        // Rule SR3: Valid transitions
        var validTransition = (sr.Status, dto.Status) switch
        {
            (ServiceRequestStatus.Pending, ServiceRequestStatus.Assigned) => true,
            (ServiceRequestStatus.Assigned, ServiceRequestStatus.InProgress) => true,
            (ServiceRequestStatus.InProgress, ServiceRequestStatus.Completed) => true,
            (_, ServiceRequestStatus.Cancelled) => true,
            _ => false
        };

        if (!validTransition)
            throw new InvalidOperationException($"Invalid status transition from {sr.Status} to {dto.Status}.");

        sr.Status = dto.Status;
        if (!string.IsNullOrWhiteSpace(dto.WorkNotes))
            sr.WorkNotes = dto.WorkNotes.Trim();

        if (dto.Status == ServiceRequestStatus.InProgress && sr.StartedAt is null)
            sr.StartedAt = DateTime.UtcNow;

        if (dto.Status == ServiceRequestStatus.Completed)
        {
            sr.CompletedAt = DateTime.UtcNow;
            if (sr.Complaint is not null)
                sr.Complaint.Status = ComplaintStatus.Approved;
        }

        await _context.SaveChangesAsync();

        return await GetByIdInternalAsync(sr.Id);
    }

    public async Task<ServiceRequestResponseDto> CancelAsync(int id, string userId, bool isAdmin)
    {
        var sr = await _context.ServiceRequests
            .Include(x => x.Complaint)
            .FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new KeyNotFoundException($"ServiceRequest {id} was not found.");

        var isCustomerOwner = sr.Complaint?.CustomerId == userId;
        if (!isAdmin && !isCustomerOwner)
            throw new UnauthorizedAccessException("Only the owning customer or an admin can cancel this service request.");

        // Rule SR5: Cannot cancel once Completed
        if (sr.Status == ServiceRequestStatus.Completed)
            throw new InvalidOperationException("Cannot cancel a completed service request.");

        sr.Status = ServiceRequestStatus.Cancelled;
        await _context.SaveChangesAsync();

        return await GetByIdInternalAsync(sr.Id);
    }

    public async Task<IEnumerable<ServiceRequestResponseDto>> GetHistoryByComplaintAsync(int complaintId, string userId, bool isAdmin)
    {
        var complaint = await _context.Complaints
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == complaintId)
            ?? throw new KeyNotFoundException($"Complaint {complaintId} was not found.");

        if (!isAdmin && complaint.CustomerId != userId)
            throw new UnauthorizedAccessException("You are not authorized to view history for this complaint.");

        return await _context.ServiceRequests
            .Include(sr => sr.Complaint)
            .Include(sr => sr.Electrician!)
                .ThenInclude(e => e.User)
            .AsNoTracking()
            .Where(sr => sr.ComplaintId == complaintId)
            .OrderByDescending(sr => sr.CreatedAt)
            .Select(sr => MapToDto(sr))
            .ToListAsync();
    }

    private async Task<ServiceRequestResponseDto> GetByIdInternalAsync(int id)
    {
        var sr = await _context.ServiceRequests
            .Include(x => x.Complaint)
            .Include(x => x.Electrician!)
                .ThenInclude(e => e.User)
            .AsNoTracking()
            .FirstAsync(x => x.Id == id);

        return MapToDto(sr);
    }

    private static ServiceRequestResponseDto MapToDto(ServiceRequest sr) => new()
    {
        Id = sr.Id,
        ComplaintId = sr.ComplaintId,
        ComplaintTitle = sr.Complaint?.Title ?? string.Empty,
        ServiceAddress = sr.Complaint?.ServiceAddress ?? string.Empty,
        ElectricianId = sr.ElectricianId,
        ElectricianName = sr.Electrician?.User?.FullName,
        ScheduledDate = sr.ScheduledDate,
        Status = sr.Status,
        EstimatedCost = sr.EstimatedCost,
        WorkNotes = sr.WorkNotes,
        StartedAt = sr.StartedAt,
        CompletedAt = sr.CompletedAt,
        CreatedAt = sr.CreatedAt
    };
}
