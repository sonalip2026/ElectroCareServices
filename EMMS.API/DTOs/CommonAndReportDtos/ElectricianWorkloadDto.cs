using System;

namespace EMMS.API.DTOs.CommonAndReportDtos;

public class ElectricianWorkloadDto
{
    public int ElectricianId { get; set; }
    public string ElectricianName { get; set; } = string.Empty;
    public int ActiveJobs { get; set; }
    public int CompletedJobs { get; set; }
}
