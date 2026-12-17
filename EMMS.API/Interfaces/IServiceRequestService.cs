using EMMS.API.DTOs.CommonAndReportDtos;
using EMMS.API.DTOs.ServiceRequests;
using EMMS.API.Models;

namespace EMMS.API.Interfaces;

public interface IServiceRequestService
{
    Task<ServiceRequestResponseDto> CreateAsync(CreateServiceRequestDto dto);
    Task<PagedResultDto<ServiceRequestResponseDto>> GetAllAsync(
        string userId,
        bool isAdmin,
        bool isElectrician,
        ServiceRequestStatus? status,
        int pageNumber = 1,
        int pageSize = 10);
    Task<ServiceRequestResponseDto> GetByIdAsync(int id, string userId, bool isAdmin, bool isElectrician);
    Task<ServiceRequestResponseDto> AssignElectricianAsync(int id, AssignElectricianDto dto);
    Task<ServiceRequestResponseDto> ChangeStatusAsync(int id, ChangeStatusDto dto, string userId, bool isAdmin);
    Task<ServiceRequestResponseDto> CancelAsync(int id, string userId, bool isAdmin);
    Task<IEnumerable<ServiceRequestResponseDto>> GetHistoryByComplaintAsync(int complaintId, string userId, bool isAdmin);
}
