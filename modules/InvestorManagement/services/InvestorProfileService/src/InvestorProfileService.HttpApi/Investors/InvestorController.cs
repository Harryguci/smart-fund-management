using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc;

namespace InvestorProfileService.Investors;

[Route("api/investors/profiles")]
public class InvestorController : AbpControllerBase, IInvestorAppService
{
    private readonly IInvestorAppService _investorAppService;

    public InvestorController(IInvestorAppService investorAppService)
    {
        _investorAppService = investorAppService;
    }

    [HttpGet("{id}")]
    public virtual Task<InvestorDto> GetAsync(Guid id)
    {
        return _investorAppService.GetAsync(id);
    }

    [HttpGet("by-user/{userId}")]
    public virtual Task<InvestorDto> GetByUserIdAsync(Guid userId)
    {
        return _investorAppService.GetByUserIdAsync(userId);
    }

    [HttpGet]
    public virtual Task<PagedResultDto<InvestorDto>> GetListAsync(GetInvestorsInput input)
    {
        return _investorAppService.GetListAsync(input);
    }

    [HttpPost]
    public virtual Task<InvestorDto> CreateAsync(CreateInvestorDto input)
    {
        return _investorAppService.CreateAsync(input);
    }

    [HttpPut("{id}")]
    public virtual Task<InvestorDto> UpdateAsync(Guid id, UpdateInvestorDto input)
    {
        return _investorAppService.UpdateAsync(id, input);
    }

    [HttpPatch("{id}/link-user")]
    public virtual Task<InvestorDto> LinkUserAsync(Guid id, LinkInvestorUserDto input)
    {
        return _investorAppService.LinkUserAsync(id, input);
    }

    [HttpDelete("{id}")]
    public virtual Task DeleteAsync(Guid id)
    {
        return _investorAppService.DeleteAsync(id);
    }

    [HttpPatch("{id}/activate")]
    public virtual Task<InvestorDto> ActivateAsync(Guid id)
    {
        return _investorAppService.ActivateAsync(id);
    }

    [HttpPatch("{id}/suspend")]
    public virtual Task<InvestorDto> SuspendAsync(Guid id)
    {
        return _investorAppService.SuspendAsync(id);
    }

    [HttpPatch("{id}/deactivate")]
    public virtual Task<InvestorDto> DeactivateAsync(Guid id)
    {
        return _investorAppService.DeactivateAsync(id);
    }

    [HttpPatch("{id}/reject")]
    public virtual Task<InvestorDto> RejectAsync(Guid id)
    {
        return _investorAppService.RejectAsync(id);
    }

    [HttpGet("{investorId}/bank-accounts")]
    public virtual Task<PagedResultDto<BankAccountDto>> GetBankAccountsAsync(
        Guid investorId,
        PagedAndSortedResultRequestDto input)
    {
        return _investorAppService.GetBankAccountsAsync(investorId, input);
    }

    [HttpPost("{investorId}/bank-accounts")]
    public virtual Task<BankAccountDto> AddBankAccountAsync(
        Guid investorId,
        CreateBankAccountDto input)
    {
        return _investorAppService.AddBankAccountAsync(investorId, input);
    }

    [HttpPatch("{investorId}/bank-accounts/{bankAccountId}/set-default")]
    public virtual Task<BankAccountDto> SetDefaultBankAccountAsync(
        Guid investorId,
        Guid bankAccountId)
    {
        return _investorAppService.SetDefaultBankAccountAsync(investorId, bankAccountId);
    }

    [HttpDelete("{investorId}/bank-accounts/{bankAccountId}")]
    public virtual Task RemoveBankAccountAsync(
        Guid investorId,
        Guid bankAccountId)
    {
        return _investorAppService.RemoveBankAccountAsync(investorId, bankAccountId);
    }

    [NonAction]
    public virtual Task<DashboardPreferencesDto> GetMyDashboardPreferencesAsync()
    {
        return _investorAppService.GetMyDashboardPreferencesAsync();
    }

    [NonAction]
    public virtual Task<DashboardPreferencesDto> UpdateMyDashboardPreferencesAsync(UpdateDashboardPreferencesDto input)
    {
        return _investorAppService.UpdateMyDashboardPreferencesAsync(input);
    }
}
