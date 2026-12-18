using EMMS.API.Data;
using EMMS.API.DTOs.Schedules;
using EMMS.API.DTOs.ServiceRequests;
using EMMS.API.Interfaces;
using EMMS.API.Models;
using Microsoft.EntityFrameworkCore;

namespace EMMS.API.Services;

public class MaintenanceScheduleService : IMaintenanceScheduleService
{
    private readonly EmmsDbContext _context;
    private readonly ILogger<MaintenanceScheduleService> _logger;

    public MaintenanceScheduleService(EmmsDbContext context, ILogger<MaintenanceScheduleService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<MaintenanceScheduleResponseDto> CreateAsync(CreateMaintenanceScheduleDto dto, string currentUserId, bool isAdmin)
    {
        // Rule MS1: NextDueDate must be in the future
        if (dto.NextDueDate <= DateTime.UtcNow)
            throw new InvalidOperationException("NextDueDate must be in the future.");

        var targetCustomerId = isAdmin && !string.IsNullOrWhiteSpace(dto.CustomerId)
            ? dto.CustomerId!
            : currentUserId;

        if (dto.PreferredElectricianId.HasValue)
        {
            var exists = await _context.Electricians.AnyAsync(e => e.Id == dto.PreferredElectricianId.Value);
            if (!exists)
                throw new KeyNotFoundException($"Preferred electrician {dto.PreferredElectricianId.Value} was not found.");
        }

        var schedule = new MaintenanceSchedule
        {
            CustomerId = targetCustomerId,
            Title = dto.Title.Trim(),
            Category = dto.Category,
            Frequency = dto.Frequency,
            NextDueDate = dto.NextDueDate,
            PreferredElectricianId = dto.PreferredElectricianId,
            IsActive = true
        };

        _context.MaintenanceSchedules.Add(schedule);
        await _context.SaveChangesAsync();

        return await GetDtoByIdAsync(schedule.Id);
    }

    public async Task<IEnumerable<MaintenanceScheduleResponseDto>> GetAllAsync(string currentUserId, bool isAdmin, bool? isActive)
    {
        var query = _context.MaintenanceSchedules
            .Include(ms => ms.Customer)
            .Include(ms => ms.PreferredElectrician!)
                .ThenInclude(e => e.User)
            .AsNoTracking()
            .AsQueryable();

        if (!isAdmin)
            query = query.Where(ms => ms.CustomerId == currentUserId);

        if (isActive.HasValue)
            query = query.Where(ms => ms.IsActive == isActive.Value);

        var items = await query.OrderBy(ms => ms.NextDueDate).ToListAsync();
        return items.Select(MapToDto);
    }

    public async Task<IEnumerable<MaintenanceScheduleResponseDto>> GetUpcomingAsync(string currentUserId, bool isAdmin, int days = 30)
    {
        var now = DateTime.UtcNow;
        var cutoff = now.AddDays(days <= 0 ? 30 : days);

        var query = _context.MaintenanceSchedules
            .Include(ms => ms.Customer)
            .Include(ms => ms.PreferredElectrician!)
                .ThenInclude(e => e.User)
            .AsNoTracking()
            .Where(ms => ms.IsActive && ms.NextDueDate >= now && ms.NextDueDate <= cutoff);

        if (!isAdmin)
            query = query.Where(ms => ms.CustomerId == currentUserId);

        var items = await query.OrderBy(ms => ms.NextDueDate).ToListAsync();
        return items.Select(MapToDto);
    }

    public async Task<IEnumerable<MaintenanceScheduleResponseDto>> GetOverdueAsync(string currentUserId, bool isAdmin)
    {
        var now = DateTime.UtcNow;

        var query = _context.MaintenanceSchedules
            .Include(ms => ms.Customer)
            .Include(ms => ms.PreferredElectrician!)
                .ThenInclude(e => e.User)
            .AsNoTracking()
            .Where(ms => ms.IsActive && ms.NextDueDate < now);

        if (!isAdmin)
            query = query.Where(ms => ms.CustomerId == currentUserId);

        var items = await query.OrderBy(ms => ms.NextDueDate).ToListAsync();
        return items.Select(MapToDto);
    }

    public async Task<MaintenanceScheduleResponseDto> UpdateAsync(int id, UpdateMaintenanceScheduleDto dto, string currentUserId, bool isAdmin)
    {
        var schedule = await _context.MaintenanceSchedules.FirstOrDefaultAsync(ms => ms.Id == id)
            ?? throw new KeyNotFoundException($"MaintenanceSchedule {id} was not found.");

        if (!isAdmin && schedule.CustomerId != currentUserId)
            throw new UnauthorizedAccessException("You can update only your own maintenance schedules.");

        if (dto.NextDueDate <= DateTime.UtcNow)
            throw new InvalidOperationException("NextDueDate must be in the future.");

        schedule.Title = dto.Title.Trim();
        schedule.Category = dto.Category;
        schedule.Frequency = dto.Frequency;
        schedule.NextDueDate = dto.NextDueDate;
        schedule.PreferredElectricianId = dto.PreferredElectricianId;

        await _context.SaveChangesAsync();
        return await GetDtoByIdAsync(schedule.Id);
    }

    public async Task<ServiceRequestResponseDto> CreateServiceRequestFromScheduleAsync(int id, string currentUserId, bool isAdmin)
    {
        var schedule = await _context.MaintenanceSchedules
            .Include(ms => ms.Customer)
            .FirstOrDefaultAsync(ms => ms.Id == id)
            ?? throw new KeyNotFoundException($"MaintenanceSchedule {id} was not found.");

        if (!isAdmin && schedule.CustomerId != currentUserId)
            throw new UnauthorizedAccessException("You can trigger service requests only for your own schedules.");

        if (!schedule.IsActive)
            throw new InvalidOperationException("Cannot generate a service request from an inactive schedule.");

        var serviceAddress = schedule.Customer?.Address ?? "Customer Registered Address";

        // Create backing Approved -> InProgress Complaint so the unique ComplaintId link on ServiceRequest is valid
        var complaint = new Complaint
        {
            CustomerId = schedule.CustomerId,
            Title = $"Scheduled Maintenance: {schedule.Title}",
            Description = $"Auto-generated from {schedule.Frequency} maintenance schedule '{schedule.Title}'.",
            Category = schedule.Category,
            Priority = ComplaintPriority.Medium,
            ServiceAddress = serviceAddress,
            Status = ComplaintStatus.UnderReview,
            CreatedAt = DateTime.UtcNow
        };

        _context.Complaints.Add(complaint);
        await _context.SaveChangesAsync();

        var request = new ServiceRequest
        {
            ComplaintId = complaint.Id,
            ElectricianId = schedule.PreferredElectricianId,
            ScheduledDate = schedule.NextDueDate,
            Status = schedule.PreferredElectricianId.HasValue
                ? ServiceRequestStatus.Assigned
                : ServiceRequestStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        _context.ServiceRequests.Add(request);

        // Rule MS2: Advance NextDueDate based on Frequency
        schedule.NextDueDate = CalculateNextDueDate(schedule.NextDueDate, schedule.Frequency);

        await _context.SaveChangesAsync();

        _logger.LogInformation("Generated ServiceRequest {RequestId} from Schedule {ScheduleId}", request.Id, schedule.Id);

        return new ServiceRequestResponseDto
        {
            Id = request.Id,
            ComplaintId = complaint.Id,
            ComplaintTitle = complaint.Title,
            ServiceAddress = complaint.ServiceAddress,
            ElectricianId = request.ElectricianId,
            ScheduledDate = request.ScheduledDate,
            Status = request.Status,
            CreatedAt = request.CreatedAt
        };
    }

    public async Task<MaintenanceScheduleResponseDto> StopAsync(int id, string currentUserId, bool isAdmin)
    {
        // Rule MS3: Soft stop (IsActive = false)
        var schedule = await _context.MaintenanceSchedules.FirstOrDefaultAsync(ms => ms.Id == id)
            ?? throw new KeyNotFoundException($"MaintenanceSchedule {id} was not found.");

        if (!isAdmin && schedule.CustomerId != currentUserId)
            throw new UnauthorizedAccessException("You can stop only your own maintenance schedules.");

        schedule.IsActive = false;
        await _context.SaveChangesAsync();

        return await GetDtoByIdAsync(schedule.Id);
    }

    private static DateTime CalculateNextDueDate(DateTime currentDueDate, MaintenanceFrequency frequency) => frequency switch
    {
        MaintenanceFrequency.Monthly => currentDueDate.AddMonths(1),
        MaintenanceFrequency.Quarterly => currentDueDate.AddMonths(3),
        MaintenanceFrequency.HalfYearly => currentDueDate.AddMonths(6),
        MaintenanceFrequency.Yearly => currentDueDate.AddYears(1),
        _ => currentDueDate.AddMonths(1)
    };

    private async Task<MaintenanceScheduleResponseDto> GetDtoByIdAsync(int id)
    {
        var schedule = await _context.MaintenanceSchedules
            .Include(ms => ms.Customer)
            .Include(ms => ms.PreferredElectrician!)
                .ThenInclude(e => e.User)
            .AsNoTracking()
            .FirstAsync(ms => ms.Id == id);

        return MapToDto(schedule);
    }

    private static MaintenanceScheduleResponseDto MapToDto(MaintenanceSchedule ms) => new()
    {
        Id = ms.Id,
        CustomerId = ms.CustomerId,
        CustomerName = ms.Customer?.FullName,
        Title = ms.Title,
        Category = ms.Category,
        Frequency = ms.Frequency,
        NextDueDate = ms.NextDueDate,
        PreferredElectricianId = ms.PreferredElectricianId,
        PreferredElectricianName = ms.PreferredElectrician?.User?.FullName,
        IsActive = ms.IsActive
    };
}
