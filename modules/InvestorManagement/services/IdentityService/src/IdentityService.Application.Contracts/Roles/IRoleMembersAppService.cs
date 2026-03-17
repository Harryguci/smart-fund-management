using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace IdentityService.Roles;

public interface IRoleMembersAppService : IApplicationService
{
    Task<PagedResultDto<RoleMemberDto>> GetListAsync(Guid roleId, GetRoleMembersInput input);
}

