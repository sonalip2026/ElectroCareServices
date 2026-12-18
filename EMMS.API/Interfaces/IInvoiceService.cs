using EMMS.API.DTOs.Invoices;

namespace EMMS.API.Interfaces;

public interface IInvoiceService
{
    Task<InvoiceResponseDto> CreateAsync(CreateInvoiceDto dto);
    Task<InvoiceResponseDto> GetByIdAsync(int id, string userId, bool isAdmin);
    Task<InvoiceResponseDto> GetByServiceRequestIdAsync(int serviceRequestId, string userId, bool isAdmin);
    Task<IEnumerable<InvoiceResponseDto>> GetAllAsync(string userId, bool isAdmin, bool? isPaid);
    Task<InvoiceResponseDto> MarkAsPaidAsync(int id);
    Task<IEnumerable<InvoiceResponseDto>> GetHistoryByCustomerAsync(string customerId, string currentUserId, bool isAdmin);
}
