using System;
using System.ComponentModel.DataAnnotations;

namespace EMMS.API.DTOs.ServiceRequests;

public class CreateServiceRequestDto
{
    [Range(1, int.MaxValue)]
    public int ComplaintId { get; set; }

    [Range(0.01, 10000000)]
    public decimal? EstimatedCost { get; set; }
}