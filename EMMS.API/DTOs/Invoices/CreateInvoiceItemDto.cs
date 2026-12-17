using System;
using System.ComponentModel.DataAnnotations;

namespace EMMS.API.DTOs.Invoices;

public class CreateInvoiceItemDto
{
    [Required, MaxLength(150)]
    public string ItemName { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }

    [Range(0, 10000000)]
    public decimal UnitPrice { get; set; }
}