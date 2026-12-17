using System;

namespace EMMS.API.Models;

public class ServiceRequest
{
    public int Id { get; set; }
    public int ComplaintId { get; set; }
    public Complaint? Complaint { get; set; }

    public int? ElectricianId { get; set; }
    public Electrician? Electrician { get; set; }

    public DateTime? ScheduledDate { get; set; }
    public ServiceRequestStatus Status { get; set; } = ServiceRequestStatus.Pending;
    public decimal? EstimatedCost { get; set; }
    public string? WorkNotes { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Invoice? Invoice { get; set; }
}
