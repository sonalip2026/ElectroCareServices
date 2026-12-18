using EMMS.API.Data;
using EMMS.API.DTOs.Invoices;
using EMMS.API.Interfaces;
using EMMS.API.Models;
using Microsoft.EntityFrameworkCore;

namespace EMMS.API.Services;

public class InvoiceService : IInvoiceService
{
    private readonly EmmsDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly ILogger<InvoiceService> _logger;

    public InvoiceService(
        EmmsDbContext context,
        IConfiguration configuration,
        ILogger<InvoiceService> logger)
    {
        _context = context;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<InvoiceResponseDto> CreateAsync(CreateInvoiceDto dto)
    {
        var sr = await _context.ServiceRequests
            .FirstOrDefaultAsync(x => x.Id == dto.ServiceRequestId)
            ?? throw new KeyNotFoundException($"ServiceRequest {dto.ServiceRequestId} was not found.");

        // Rule I1: Invoice allowed only when ServiceRequest is Completed
        if (sr.Status != ServiceRequestStatus.Completed)
            throw new InvalidOperationException("Invoices can only be generated for Completed service requests.");

        var duplicateInvoice = await _context.Invoices
            .AnyAsync(i => i.ServiceRequestId == dto.ServiceRequestId);
        if (duplicateInvoice)
            throw new InvalidOperationException($"An invoice already exists for ServiceRequest {dto.ServiceRequestId}.");

        // Rule I2: Server-side totals & tax calculation from appsettings.json
        var taxRatePercent = _configuration.GetValue<decimal>("Billing:TaxRatePercent");
        var labourCharge = Math.Round(dto.LabourCharge, 2);

        var itemsInput = dto.Items ?? new List<CreateInvoiceItemDto>();
        decimal materialTotal = 0m;

        var invoiceItems = new List<InvoiceItem>();
        foreach (var itemDto in itemsInput)
        {
            var unitPrice = Math.Round(itemDto.UnitPrice, 2);
            var lineTotal = Math.Round(unitPrice * itemDto.Quantity, 2);
            materialTotal += lineTotal;

            invoiceItems.Add(new InvoiceItem
            {
                ItemName = itemDto.ItemName.Trim(),
                Quantity = itemDto.Quantity,
                UnitPrice = unitPrice
            });
        }

        materialTotal = Math.Round(materialTotal, 2);
        var subtotal = labourCharge + materialTotal;
        var taxAmount = Math.Round(subtotal * (taxRatePercent / 100m), 2);
        var totalAmount = Math.Round(subtotal + taxAmount, 2);

        var invoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

        var invoice = new Invoice
        {
            ServiceRequestId = sr.Id,
            InvoiceNumber = invoiceNumber,
            LabourCharge = labourCharge,
            MaterialTotal = materialTotal,
            TaxAmount = taxAmount,
            TotalAmount = totalAmount,
            IsPaid = false,
            PaidOn = null,
            Items = invoiceItems
        };

        _context.Invoices.Add(invoice);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Generated Invoice {InvoiceNumber} for ServiceRequest {RequestId}", invoice.InvoiceNumber, sr.Id);

        return MapToDto(invoice);
    }

    public async Task<InvoiceResponseDto> GetByIdAsync(int id, string userId, bool isAdmin)
    {
        var invoice = await _context.Invoices
            .Include(i => i.Items)
            .Include(i => i.ServiceRequest!)
                .ThenInclude(sr => sr.Complaint)
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.Id == id)
            ?? throw new KeyNotFoundException($"Invoice {id} was not found.");

        if (!isAdmin && invoice.ServiceRequest?.Complaint?.CustomerId != userId)
            throw new UnauthorizedAccessException("You are not authorized to view this invoice.");

        return MapToDto(invoice);
    }

    public async Task<InvoiceResponseDto> GetByServiceRequestIdAsync(int serviceRequestId, string userId, bool isAdmin)
    {
        var invoice = await _context.Invoices
            .Include(i => i.Items)
            .Include(i => i.ServiceRequest!)
                .ThenInclude(sr => sr.Complaint)
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.ServiceRequestId == serviceRequestId)
            ?? throw new KeyNotFoundException($"Invoice for ServiceRequest {serviceRequestId} was not found.");

        if (!isAdmin && invoice.ServiceRequest?.Complaint?.CustomerId != userId)
            throw new UnauthorizedAccessException("You are not authorized to view this invoice.");

        return MapToDto(invoice);
    }

    public async Task<IEnumerable<InvoiceResponseDto>> GetAllAsync(string userId, bool isAdmin, bool? isPaid)
    {
        var query = _context.Invoices
            .Include(i => i.Items)
            .Include(i => i.ServiceRequest!)
                .ThenInclude(sr => sr.Complaint)
            .AsNoTracking()
            .AsQueryable();

        if (!isAdmin)
            query = query.Where(i => i.ServiceRequest != null && i.ServiceRequest.Complaint != null && i.ServiceRequest.Complaint.CustomerId == userId);

        if (isPaid.HasValue)
            query = query.Where(i => i.IsPaid == isPaid.Value);

        var invoices = await query.OrderByDescending(i => i.Id).ToListAsync();
        return invoices.Select(MapToDto);
    }

    public async Task<InvoiceResponseDto> MarkAsPaidAsync(int id)
    {
        var invoice = await _context.Invoices
            .Include(i => i.Items)
            .FirstOrDefaultAsync(i => i.Id == id)
            ?? throw new KeyNotFoundException($"Invoice {id} was not found.");

        // Rule I3: Paid invoice cannot be paid again
        if (invoice.IsPaid)
            throw new InvalidOperationException("Invoice is already marked as paid.");

        invoice.IsPaid = true;
        invoice.PaidOn = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return MapToDto(invoice);
    }

    public async Task<IEnumerable<InvoiceResponseDto>> GetHistoryByCustomerAsync(string customerId, string currentUserId, bool isAdmin)
    {
        if (!isAdmin && customerId != currentUserId)
            throw new UnauthorizedAccessException("You are not authorized to view invoice history for this customer.");

        var invoices = await _context.Invoices
            .Include(i => i.Items)
            .Include(i => i.ServiceRequest!)
                .ThenInclude(sr => sr.Complaint)
            .AsNoTracking()
            .Where(i => i.ServiceRequest != null && i.ServiceRequest.Complaint != null && i.ServiceRequest.Complaint.CustomerId == customerId)
            .OrderByDescending(i => i.Id)
            .ToListAsync();

        return invoices.Select(MapToDto);
    }

    private static InvoiceResponseDto MapToDto(Invoice invoice) => new()
    {
        Id = invoice.Id,
        ServiceRequestId = invoice.ServiceRequestId,
        InvoiceNumber = invoice.InvoiceNumber,
        LabourCharge = invoice.LabourCharge,
        MaterialTotal = invoice.MaterialTotal,
        TaxAmount = invoice.TaxAmount,
        TotalAmount = invoice.TotalAmount,
        IsPaid = invoice.IsPaid,
        PaidOn = invoice.PaidOn,
        Items = invoice.Items.Select(item => new InvoiceItemResponseDto
        {
            Id = item.Id,
            ItemName = item.ItemName,
            Quantity = item.Quantity,
            UnitPrice = item.UnitPrice,
            LineTotal = Math.Round(item.UnitPrice * item.Quantity, 2)
        }).ToList()
    };
}
