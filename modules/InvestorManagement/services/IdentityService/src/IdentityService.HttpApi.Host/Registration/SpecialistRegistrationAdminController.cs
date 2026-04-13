using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using IdentityService.Registration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Mvc;

namespace IdentityService.Registration;

[ApiController]
[Route("api/identity/admin/specialist-registrations")]
[Authorize]
public class SpecialistRegistrationAdminController : AbpControllerBase
{
    private readonly SpecialistRegistrationAdminAppService _adminAppService;

    public SpecialistRegistrationAdminController(SpecialistRegistrationAdminAppService adminAppService)
    {
        _adminAppService = adminAppService;
    }

    [HttpGet("pending")]
    public Task<IReadOnlyList<SpecialistRegistrationRequestDto>> GetPendingAsync()
    {
        return _adminAppService.GetPendingListAsync();
    }

    [HttpPost("{id:guid}/approve")]
    public Task ApproveAsync(Guid id)
    {
        return _adminAppService.ApproveAsync(id);
    }

    [HttpPost("{id:guid}/reject")]
    public Task RejectAsync(Guid id)
    {
        return _adminAppService.RejectAsync(id);
    }
}
