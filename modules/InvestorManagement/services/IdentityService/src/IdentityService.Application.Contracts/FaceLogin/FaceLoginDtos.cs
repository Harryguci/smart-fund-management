using System;
using System.ComponentModel.DataAnnotations;

namespace IdentityService.FaceLogin;

public class FaceLoginCompleteDto
{
    [Required]
    public string Assertion { get; set; } = string.Empty;
}

public class InternalUserLookupDto
{
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool HasInvestorRole { get; set; }
}
