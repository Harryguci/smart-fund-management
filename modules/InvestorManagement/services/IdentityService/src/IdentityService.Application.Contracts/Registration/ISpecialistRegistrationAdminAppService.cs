using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace IdentityService.Registration;

/// <summary>HTTP surface is SpecialistRegistrationAdminController; not exposed via ABP dynamic API.</summary>
public interface ISpecialistRegistrationAdminAppService
{
    Task<IReadOnlyList<SpecialistRegistrationRequestDto>> GetPendingListAsync();

    Task ApproveAsync(Guid id);

    Task RejectAsync(Guid id);
}
