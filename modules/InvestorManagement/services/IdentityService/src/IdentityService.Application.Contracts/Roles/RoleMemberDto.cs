using System;

namespace IdentityService.Roles;

public class RoleMemberDto
{
    public Guid Id { get; set; }
    public string? UserName { get; set; }
    public string? Email { get; set; }
    public string? Name { get; set; }
    public string? Surname { get; set; }
    public bool IsActive { get; set; }
}

