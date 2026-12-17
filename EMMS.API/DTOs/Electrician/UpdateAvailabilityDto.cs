using System;
using System.ComponentModel.DataAnnotations;

namespace EMMS.API.DTOs.Electrician;

public class UpdateAvailabilityDto
{
    [Required]
    public bool IsAvailable { get; set; }
}