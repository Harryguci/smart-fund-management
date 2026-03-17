using Volo.Abp.Application.Dtos;

namespace IdentityService.Roles;

public class GetRoleMembersInput : PagedAndSortedResultRequestDto
{
    public string? Filter { get; set; }
}

