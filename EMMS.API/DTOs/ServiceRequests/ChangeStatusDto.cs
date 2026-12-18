using System;
using System.ComponentModel.DataAnnotations;
using EMMS.API.Models;

namespace EMMS.API.DTOs.ServiceRequests;

public class ChangeStatusDto
{
    [Required]
    public ServiceRequestStatus Status { get; set; }

    [MaxLength(1000)]
    public string? WorkNotes { get; set; }
}