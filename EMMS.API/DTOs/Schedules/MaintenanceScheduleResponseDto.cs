using System;
using EMMS.API.Models;

namespace EMMS.API.DTOs.Schedules;

public class MaintenanceScheduleResponseDto
{
    public int Id { get; set; }
    public string CustomerId { get; set; } = string.Empty;
    public string? CustomerName { get; set; }
    public string Title { get; set; } = string.Empty;
    public ComplaintCategory Category { get; set; }
    public MaintenanceFrequency Frequency { get; set; }
    public DateTime NextDueDate { get; set; }
    public int? PreferredElectricianId { get; set; }
    public string? PreferredElectricianName { get; set; }
    public bool IsActive { get; set; }
}