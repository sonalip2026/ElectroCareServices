using System;
using EMMS.API.Models;

namespace EMMS.API.DTOs.Complaints;

public class ComplaintResponseDto
{
    public int Id { get; set; }
    public string CustomerId { get; set; } = string.Empty;
    public string? CustomerName { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public ComplaintCategory Category { get; set; }
    public ComplaintPriority Priority { get; set; }
    public string ServiceAddress { get; set; } = string.Empty;
    public ComplaintStatus Status { get; set; }
    public string? AdminRemarks { get; set; }
    public DateTime CreatedAt { get; set; }
}