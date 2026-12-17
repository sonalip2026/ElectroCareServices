using System;
using System.ComponentModel.DataAnnotations;
using EMMS.API.Models;

namespace EMMS.API.DTOs.Schedules;

public class UpdateMaintenanceScheduleDto
{
    [Required, StringLength(120, MinimumLength = 2)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public ComplaintCategory Category { get; set; }

    [Required]
    public MaintenanceFrequency Frequency { get; set; }

    [Required]
    public DateTime NextDueDate { get; set; }

    public int? PreferredElectricianId { get; set; }
}