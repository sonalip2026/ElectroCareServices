using System;
using System.ComponentModel.DataAnnotations;
using EMMS.API.Models;

namespace EMMS.API.DTOs.Complaints;

public class CreateComplaintDto
{
    [Required, StringLength(100, MinimumLength = 2)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(1000, MinimumLength = 5)]
    public string Description { get; set; } = string.Empty;

    [Required]
    public ComplaintCategory Category { get; set; }

    [Required]
    public ComplaintPriority Priority { get; set; }

    [Required, MaxLength(250)]
    public string ServiceAddress { get; set; } = string.Empty;
}