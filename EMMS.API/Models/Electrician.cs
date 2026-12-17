using System;

namespace EMMS.API.Models;

public class Electrician
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    public string PhoneNumber { get; set; } = string.Empty;
    public ComplaintCategory Specialization { get; set; }
    public int ExperienceYears { get; set; }
    public string ServiceArea { get; set; } = string.Empty;
    public bool IsAvailable { get; set; } = true;
    public bool IsActive { get; set; } = true;

    public ICollection<ServiceRequest> ServiceRequests { get; set; } = new List<ServiceRequest>();
    public ICollection<MaintenanceSchedule> PreferredMaintenanceSchedules { get; set; } = new List<MaintenanceSchedule>();
}
