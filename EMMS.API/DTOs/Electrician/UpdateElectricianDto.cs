using System;
using System.ComponentModel.DataAnnotations;
using EMMS.API.Models;

namespace EMMS.API.DTOs.Electrician;

public class UpdateElectricianDto
{
    [Required, Phone]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required]
    public ComplaintCategory Specialization { get; set; }

    [Range(0, 60)]
    public int ExperienceYears { get; set; }

    [Required, MaxLength(120)]
    public string ServiceArea { get; set; } = string.Empty;

    public bool IsActive { get; set; }
}