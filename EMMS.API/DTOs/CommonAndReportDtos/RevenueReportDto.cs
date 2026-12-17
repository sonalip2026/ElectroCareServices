using System;

namespace EMMS.API.DTOs.CommonAndReportDtos;

public class RevenueReportDto
{
    public int Month { get; set; }
    public int Year { get; set; }
    public decimal TotalBilled { get; set; }
    public decimal TotalPaid { get; set; }
}
