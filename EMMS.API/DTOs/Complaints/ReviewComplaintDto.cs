using System;
using System.ComponentModel.DataAnnotations;

namespace EMMS.API.DTOs.Complaints;

public class ReviewComplaintDto
{
    [Required]
    public bool Approve { get; set; }

    [MaxLength(500)]
    public string? AdminRemarks { get; set; }
}
