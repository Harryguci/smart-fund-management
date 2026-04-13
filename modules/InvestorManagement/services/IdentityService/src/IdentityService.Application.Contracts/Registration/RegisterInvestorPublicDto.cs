using System;
using System.ComponentModel.DataAnnotations;

namespace IdentityService.Registration;

public class RegisterInvestorPublicDto
{
    [Required]
    [StringLength(256)]
    public string UserName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string EmailAddress { get; set; } = string.Empty;

    [Required]
    [StringLength(128)]
    public string Password { get; set; } = string.Empty;

    [Required]
    [StringLength(128)]
    public string AppName { get; set; } = string.Empty;

    [Required]
    [StringLength(256)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    public DateTime DateOfBirth { get; set; }

    [Required]
    [StringLength(64)]
    public string IdentityNumber { get; set; } = string.Empty;

    [Required]
    [StringLength(32)]
    public string Phone { get; set; } = string.Empty;

    [StringLength(256)]
    public string? Street { get; set; }

    [StringLength(128)]
    public string? City { get; set; }

    [StringLength(128)]
    public string? Province { get; set; }

    [StringLength(32)]
    public string? PostalCode { get; set; }

    [StringLength(128)]
    public string? Country { get; set; }
}
