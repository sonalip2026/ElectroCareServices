using System;
using System.ComponentModel.DataAnnotations;
using EMMS.API.Models;

namespace EMMS.API.DTOs.Electrician;

public class CreateElectricianRequestDto
{
    [Required, MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, MinLength(6)]
    public string Password { get; set; } = string.Empty;

    [MaxLength(250)]
    public string? Address { get; set; }

    [Required, Phone]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required]
    public ComplaintCategory Specialization { get; set; }

    [Range(0, 60)]
    public int ExperienceYears { get; set; }

    [Required, MaxLength(120)]
    public string ServiceArea { get; set; } = string.Empty;
}