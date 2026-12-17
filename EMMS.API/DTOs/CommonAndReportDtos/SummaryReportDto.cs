using System;

namespace EMMS.API.DTOs.CommonAndReportDtos;

public class SummaryReportDto
{
    public int OpenComplaints { get; set; }
    public Dictionary<string, int> RequestsByStatus { get; set; } = new Dictionary<string, int>();
    public int AvailableElectricians { get; set; }
    public int OverdueSchedules { get; set; }
}
