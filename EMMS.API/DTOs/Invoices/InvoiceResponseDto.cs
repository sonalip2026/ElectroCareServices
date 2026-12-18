using System;

namespace EMMS.API.DTOs.Invoices;

public class InvoiceResponseDto
{
    public int Id { get; set; }
    public int ServiceRequestId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public decimal LabourCharge { get; set; }
    public decimal MaterialTotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public bool IsPaid { get; set; }
    public DateTime? PaidOn { get; set; }
    public List<InvoiceItemResponseDto> Items { get; set; } = new List<InvoiceItemResponseDto>();
}