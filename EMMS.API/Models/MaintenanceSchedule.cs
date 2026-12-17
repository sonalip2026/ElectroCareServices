using System;

namespace EMMS.API.Models;

public class MaintenanceSchedule
{
    public int Id { get; set; }
    public string CustomerId { get; set; } = string.Empty;
    public ApplicationUser? Customer { get; set; }

    public string Title { get; set; } = string.Empty;
    public ComplaintCategory Category { get; set; }
    public MaintenanceFrequency Frequency { get; set; }
    public DateTime NextDueDate { get; set; }

    public int? PreferredElectricianId { get; set; }
    public Electrician? PreferredElectrician { get; set; }

    public bool IsActive { get; set; } = true;
}
