using EMMS.API.DTOs.CommonAndReportDtos;
using EMMS.API.DTOs.Complaints;
using EMMS.API.Models;

namespace EMMS.API.Interfaces;

public interface IComplaintService
{
    Task<ComplaintResponseDto> CreateAsync(CreateComplaintDto dto, string customerId);
    Task<PagedResultDto<ComplaintResponseDto>> GetAllAsync(
        string userId,
        bool isAdmin,
        ComplaintStatus? status,
        ComplaintCategory? category,
        ComplaintPriority? priority,
        int pageNumber = 1,
        int pageSize = 10);
    Task<ComplaintResponseDto> GetByIdAsync(int id, string userId, bool isAdmin);
    Task<ComplaintResponseDto> UpdateAsync(int id, UpdateComplaintDto dto, string customerId);
    Task<ComplaintResponseDto> ReviewAsync(int id, ReviewComplaintDto dto);
}
