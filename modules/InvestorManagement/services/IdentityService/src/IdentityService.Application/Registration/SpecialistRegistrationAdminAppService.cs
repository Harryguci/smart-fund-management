using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using IdentityService.Permissions;
using IdentityService.Registration;
using IdentityService.Staffing;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Identity;

namespace IdentityService.Registration;

[Authorize(IdentityServicePermissions.Staffing.ApproveSpecialistRegistration)]
public class SpecialistRegistrationAdminAppService : IdentityServiceAppService, ISpecialistRegistrationAdminAppService
{
    private readonly IRepository<SpecialistRegistrationRequest, Guid> _requestRepository;
    private readonly IdentityUserManager _userManager;
    private readonly IdentityRoleManager _roleManager;
    private readonly IDistributedEventBus _distributedEventBus;

    public SpecialistRegistrationAdminAppService(
        IRepository<SpecialistRegistrationRequest, Guid> requestRepository,
        IdentityUserManager userManager,
        IdentityRoleManager roleManager,
        IDistributedEventBus distributedEventBus)
    {
        _requestRepository = requestRepository;
        _userManager = userManager;
        _roleManager = roleManager;
        _distributedEventBus = distributedEventBus;
    }

    public virtual async Task<IReadOnlyList<SpecialistRegistrationRequestDto>> GetPendingListAsync()
    {
        var queryable = await _requestRepository.GetQueryableAsync();
        var pending = queryable
            .Where(x => x.Status == SpecialistRegistrationStatus.Pending)
            .OrderBy(x => x.CreationTime)
            .ToList();

        var result = new List<SpecialistRegistrationRequestDto>();
        foreach (var r in pending)
        {
            var user = await _userManager.GetByIdAsync(r.UserId);
            result.Add(new SpecialistRegistrationRequestDto
            {
                Id = r.Id,
                UserId = r.UserId,
                UserName = user?.UserName,
                Email = user?.Email,
                Department = r.Department,
                Reason = r.Reason,
                Status = r.Status.ToString(),
                CreationTime = r.CreationTime
            });
        }

        return result;
    }

    public virtual async Task ApproveAsync(Guid id)
    {
        var request = await _requestRepository.GetAsync(id);
        if (request.Status != SpecialistRegistrationStatus.Pending)
        {
            throw new BusinessException("IdentityService:SpecialistRequestNotPending");
        }

        var user = await _userManager.GetByIdAsync(request.UserId);
        if (user == null)
        {
            throw new BusinessException("IdentityService:SpecialistUserMissing");
        }

        var specialistRole = await _roleManager.FindByNameAsync("FinanceSpecialist");
        if (specialistRole == null)
        {
            throw new BusinessException("IdentityService:FinanceSpecialistRoleMissing");
        }

        user.SetIsActive(true);
        await _userManager.UpdateAsync(user);

        var roles = await _userManager.GetRolesAsync(user);
        if (!roles.Contains(specialistRole.Name!))
        {
            await _userManager.AddToRoleAsync(user, specialistRole.Name!);
        }

        var operatorId = CurrentUser.Id ?? throw new BusinessException("IdentityService:OperatorRequired");
        request.Approve(operatorId);
        await _requestRepository.UpdateAsync(request);

        await _distributedEventBus.PublishAsync(new SpecialistRegistrationApprovedIntegrationEvent
        {
            RequestId = request.Id,
            UserId = request.UserId,
            Email = user.Email,
            OccurredAtUtc = DateTime.UtcNow
        });
    }

    public virtual async Task RejectAsync(Guid id)
    {
        var request = await _requestRepository.GetAsync(id);
        if (request.Status != SpecialistRegistrationStatus.Pending)
        {
            throw new BusinessException("IdentityService:SpecialistRequestNotPending");
        }

        var operatorId = CurrentUser.Id ?? throw new BusinessException("IdentityService:OperatorRequired");
        request.Reject(operatorId);
        await _requestRepository.UpdateAsync(request);

        var user = await _userManager.GetByIdAsync(request.UserId);
        if (user != null)
        {
            user.SetIsActive(false);
            await _userManager.UpdateAsync(user);
        }
    }
}
