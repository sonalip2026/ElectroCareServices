using EMMS.API.DTOs.Schedules;
using EMMS.API.DTOs.ServiceRequests;

namespace EMMS.API.Interfaces;

public interface IMaintenanceScheduleService
{
    Task<MaintenanceScheduleResponseDto> CreateAsync(CreateMaintenanceScheduleDto dto, string currentUserId, bool isAdmin);
    Task<IEnumerable<MaintenanceScheduleResponseDto>> GetAllAsync(string currentUserId, bool isAdmin, bool? isActive);
    Task<IEnumerable<MaintenanceScheduleResponseDto>> GetUpcomingAsync(string currentUserId, bool isAdmin, int days = 30);
    Task<IEnumerable<MaintenanceScheduleResponseDto>> GetOverdueAsync(string currentUserId, bool isAdmin);
    Task<MaintenanceScheduleResponseDto> UpdateAsync(int id, UpdateMaintenanceScheduleDto dto, string currentUserId, bool isAdmin);
    Task<ServiceRequestResponseDto> CreateServiceRequestFromScheduleAsync(int id, string currentUserId, bool isAdmin);
    Task<MaintenanceScheduleResponseDto> StopAsync(int id, string currentUserId, bool isAdmin);
}
