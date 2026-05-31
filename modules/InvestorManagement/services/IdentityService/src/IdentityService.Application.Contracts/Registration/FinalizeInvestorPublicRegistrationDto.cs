using System;
using System.ComponentModel.DataAnnotations;

namespace IdentityService.Registration;

public class FinalizeInvestorPublicRegistrationDto
{
    [Required]
    public Guid EkycSessionId { get; set; }

    [Required]
    [StringLength(64)]
    public string EkycCompletionToken { get; set; } = string.Empty;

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
    [StringLength(32)]
    public string Phone { get; set; } = string.Empty;
}
