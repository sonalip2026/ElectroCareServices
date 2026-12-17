using System;
using System.ComponentModel.DataAnnotations;

namespace EMMS.API.DTOs.Invoices;


    public class CreateInvoiceDto
{
    [Range(1, int.MaxValue)]
    public int ServiceRequestId { get; set; }

    [Range(0, 10000000)]
    public decimal LabourCharge { get; set; }

    public List<CreateInvoiceItemDto>? Items { get; set; }
}

