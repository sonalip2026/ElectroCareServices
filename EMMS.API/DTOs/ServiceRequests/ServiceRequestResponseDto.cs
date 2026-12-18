using System;
using EMMS.API.Models;

namespace EMMS.API.DTOs.ServiceRequests;


public class ServiceRequestResponseDto
{
    public int Id { get; set; }
    public int ComplaintId { get; set; }
    public string ComplaintTitle { get; set; } = string.Empty;
    public string ServiceAddress { get; set; } = string.Empty;
    public int? ElectricianId { get; set; }
    public string? ElectricianName { get; set; }
    public DateTime? ScheduledDate { get; set; }
    public ServiceRequestStatus Status { get; set; }
    public decimal? EstimatedCost { get; set; }
    public string? WorkNotes { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}