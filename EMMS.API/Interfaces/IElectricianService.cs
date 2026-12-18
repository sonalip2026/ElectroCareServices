using EMMS.API.DTOs.Complaints;
using EMMS.API.DTOs.Electrician;
using EMMS.API.DTOs.ServiceRequests;
using EMMS.API.Models;

namespace EMMS.API.Interfaces;

public interface IElectricianService
{
    Task<ElectricianResponseDto> CreateWithUserAsync(CreateElectricianRequestDto dto);
    Task<IEnumerable<ElectricianResponseDto>> GetAllAsync(ComplaintCategory? specialization, bool? isAvailable);
    Task<ElectricianResponseDto> GetByIdAsync(int id);
    Task<ElectricianResponseDto> UpdateProfileAsync(int id, UpdateElectricianDto dto);
    Task<ElectricianResponseDto> UpdateAvailabilityAsync(int id, UpdateAvailabilityDto dto, string userId, bool isAdmin);
    Task<IEnumerable<ElectricianResponseDto>> GetAvailableAsync(DateTime date, ComplaintCategory? category);
    Task<IEnumerable<ServiceRequestResponseDto>> GetMyJobsAsync(string userId);
}
