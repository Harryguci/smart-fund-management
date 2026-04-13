using System.ComponentModel.DataAnnotations;

namespace IdentityService.Registration;

public class RegisterSpecialistPublicDto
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
    public string Department { get; set; } = string.Empty;

    [Required]
    [StringLength(2000)]
    public string Reason { get; set; } = string.Empty;
}
