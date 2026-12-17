using System;
using System.ComponentModel.DataAnnotations;

namespace EMMS.API.DTOs.ServiceRequests;

public class AssignElectricianDto
{
    [Range(1, int.MaxValue)]
    public int ElectricianId { get; set; }

    [Required]
    public DateTime ScheduledDate { get; set; }

    [Range(0.01, 10000000)]
    public decimal? EstimatedCost { get; set; }
}