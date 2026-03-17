using System;
using System.Threading.Tasks;
using IdentityService.Roles;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.Application.Dtos;

namespace IdentityService.Controllers;

[Route("api/identity/roles/{roleId:guid}/users")]
public class RoleMembersController : IdentityServiceController
{
    private readonly IRoleMembersAppService _roleMembersAppService;

    public RoleMembersController(IRoleMembersAppService roleMembersAppService)
    {
        _roleMembersAppService = roleMembersAppService;
    }

    [HttpGet]
    public Task<PagedResultDto<RoleMemberDto>> GetListAsync(Guid roleId, [FromQuery] GetRoleMembersInput input)
    {
        return _roleMembersAppService.GetListAsync(roleId, input);
    }
}

