using System;
using System.ComponentModel.DataAnnotations;

namespace EkycService.Registration;

public class UpdateRegistrationSessionDto
{
    [Required]
    [StringLength(256)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [StringLength(64)]
    public string IdentityNumber { get; set; } = string.Empty;

    public DateTime? DateOfBirth { get; set; }

    [StringLength(256)]
    public string Street { get; set; } = string.Empty;

    [StringLength(128)]
    public string City { get; set; } = string.Empty;

    [StringLength(128)]
    public string Province { get; set; } = string.Empty;

    [StringLength(32)]
    public string PostalCode { get; set; } = string.Empty;

    [StringLength(128)]
    public string Country { get; set; } = string.Empty;
}
