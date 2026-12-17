using System;
using EMMS.API.Models;

namespace EMMS.API.DTOs.Electrician;

public class ElectricianResponseDto
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public ComplaintCategory Specialization { get; set; }
    public int ExperienceYears { get; set; }
    public string ServiceArea { get; set; } = string.Empty;
    public bool IsAvailable { get; set; }
    public bool IsActive { get; set; }
}