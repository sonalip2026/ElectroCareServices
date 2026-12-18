using EMMS.API.Data;
using EMMS.API.DTOs.Complaints;
using EMMS.API.DTOs.Electrician;
using EMMS.API.DTOs.ServiceRequests;
using EMMS.API.Interfaces;
using EMMS.API.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EMMS.API.Services;

public class ElectricianService : IElectricianService
{
    private readonly EmmsDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<ElectricianService> _logger;

    public ElectricianService(
        EmmsDbContext context,
        UserManager<ApplicationUser> userManager,
        ILogger<ElectricianService> logger)
    {
        _context = context;
        _userManager = userManager;
        _logger = logger;
    }

    public async Task<ElectricianResponseDto> CreateWithUserAsync(CreateElectricianRequestDto dto)
    {
        var existingUser = await _userManager.FindByEmailAsync(dto.Email);
        if (existingUser is not null)
            throw new InvalidOperationException($"A user with email '{dto.Email}' already exists.");

        await using var transaction = await _context.Database.BeginTransactionAsync();

        var user = new ApplicationUser
        {
            UserName = dto.Email.Trim(),
            Email = dto.Email.Trim(),
            FullName = dto.FullName.Trim(),
            Address = dto.Address?.Trim(),
            CreatedAt = DateTime.UtcNow,
            EmailConfirmed = true
        };

        var createResult = await _userManager.CreateAsync(user, dto.Password);
        if (!createResult.Succeeded)
        {
            var errors = string.Join("; ", createResult.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Failed to create electrician user: {errors}");
        }

        var roleResult = await _userManager.AddToRoleAsync(user, "Electrician");
        if (!roleResult.Succeeded)
        {
            var errors = string.Join("; ", roleResult.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Failed to assign Electrician role: {errors}");
        }

        var electrician = new Electrician
        {
            UserId = user.Id,
            PhoneNumber = dto.PhoneNumber.Trim(),
            Specialization = dto.Specialization,
            ExperienceYears = dto.ExperienceYears,
            ServiceArea = dto.ServiceArea.Trim(),
            IsAvailable = true,
            IsActive = true
        };

        _context.Electricians.Add(electrician);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        _logger.LogInformation("Created electrician profile {ElectricianId} for user {Email}", electrician.Id, user.Email);

        return MapToDto(electrician, user);
    }

    public async Task<IEnumerable<ElectricianResponseDto>> GetAllAsync(ComplaintCategory? specialization, bool? isAvailable)
    {
        var query = _context.Electricians
            .Include(e => e.User)
            .AsNoTracking()
            .AsQueryable();

        if (specialization.HasValue)
            query = query.Where(e => e.Specialization == specialization.Value);

        if (isAvailable.HasValue)
            query = query.Where(e => e.IsAvailable == isAvailable.Value);

        var list = await query.ToListAsync();
        return list.Select(e => MapToDto(e, e.User!));
    }

    public async Task<ElectricianResponseDto> GetByIdAsync(int id)
    {
        var electrician = await _context.Electricians
            .Include(e => e.User)
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id)
            ?? throw new KeyNotFoundException($"Electrician {id} was not found.");

        return MapToDto(electrician, electrician.User!);
    }

    public async Task<ElectricianResponseDto> UpdateProfileAsync(int id, UpdateElectricianDto dto)
    {
        var electrician = await _context.Electricians
            .Include(e => e.User)
            .FirstOrDefaultAsync(e => e.Id == id)
            ?? throw new KeyNotFoundException($"Electrician {id} was not found.");

        electrician.PhoneNumber = dto.PhoneNumber.Trim();
        electrician.Specialization = dto.Specialization;
        electrician.ExperienceYears = dto.ExperienceYears;
        electrician.ServiceArea = dto.ServiceArea.Trim();
        electrician.IsActive = dto.IsActive;

        await _context.SaveChangesAsync();
        return MapToDto(electrician, electrician.User!);
    }

    public async Task<ElectricianResponseDto> UpdateAvailabilityAsync(int id, UpdateAvailabilityDto dto, string userId, bool isAdmin)
    {
        var electrician = await _context.Electricians
            .Include(e => e.User)
            .FirstOrDefaultAsync(e => e.Id == id)
            ?? throw new KeyNotFoundException($"Electrician {id} was not found.");

        if (!isAdmin && electrician.UserId != userId)
            throw new UnauthorizedAccessException("You can update availability only for your own electrician profile.");

        electrician.IsAvailable = dto.IsAvailable;
        await _context.SaveChangesAsync();

        return MapToDto(electrician, electrician.User!);
    }

    public async Task<IEnumerable<ElectricianResponseDto>> GetAvailableAsync(DateTime date, ComplaintCategory? category)
    {
        var targetDate = date.Date;
        var nextDay = targetDate.AddDays(1);

        // Electricians who already have a non-cancelled service request scheduled on that date
        var busyElectricianIds = await _context.ServiceRequests
            .Where(sr => sr.ElectricianId != null
                && sr.ScheduledDate != null
                && sr.ScheduledDate.Value >= targetDate
                && sr.ScheduledDate.Value < nextDay
                && sr.Status != ServiceRequestStatus.Cancelled)
            .Select(sr => sr.ElectricianId!.Value)
            .Distinct()
            .ToListAsync();

        var query = _context.Electricians
            .Include(e => e.User)
            .AsNoTracking()
            .Where(e => e.IsActive && e.IsAvailable && !busyElectricianIds.Contains(e.Id));

        if (category.HasValue)
            query = query.Where(e => e.Specialization == category.Value);

        var list = await query.ToListAsync();
        return list.Select(e => MapToDto(e, e.User!));
    }

    public async Task<IEnumerable<ServiceRequestResponseDto>> GetMyJobsAsync(string userId)
    {
        var electrician = await _context.Electricians
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.UserId == userId)
            ?? throw new KeyNotFoundException("Electrician profile not found for the current user.");

        return await _context.ServiceRequests
            .Include(sr => sr.Complaint)
            .Include(sr => sr.Electrician!)
                .ThenInclude(e => e.User)
            .AsNoTracking()
            .Where(sr => sr.ElectricianId == electrician.Id)
            .OrderByDescending(sr => sr.CreatedAt)
            .Select(sr => new ServiceRequestResponseDto
            {
                Id = sr.Id,
                ComplaintId = sr.ComplaintId,
                ComplaintTitle = sr.Complaint != null ? sr.Complaint.Title : string.Empty,
                ServiceAddress = sr.Complaint != null ? sr.Complaint.ServiceAddress : string.Empty,
                ElectricianId = sr.ElectricianId,
                ElectricianName = sr.Electrician != null && sr.Electrician.User != null ? sr.Electrician.User.FullName : null,
                ScheduledDate = sr.ScheduledDate,
                Status = sr.Status,
                EstimatedCost = sr.EstimatedCost,
                WorkNotes = sr.WorkNotes,
                StartedAt = sr.StartedAt,
                CompletedAt = sr.CompletedAt,
                CreatedAt = sr.CreatedAt
            })
            .ToListAsync();
    }

    private static ElectricianResponseDto MapToDto(Electrician e, ApplicationUser user) => new()
    {
        Id = e.Id,
        UserId = e.UserId,
        FullName = user.FullName,
        Email = user.Email ?? string.Empty,
        PhoneNumber = e.PhoneNumber,
        Specialization = e.Specialization,
        ExperienceYears = e.ExperienceYears,
        ServiceArea = e.ServiceArea,
        IsAvailable = e.IsAvailable,
        IsActive = e.IsActive
    };
}
