using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace InvestorProfileService.Investors;

public interface IInvestorAppService : IApplicationService
{
    Task<InvestorDto> GetAsync(Guid id);

    Task<InvestorDto> GetByUserIdAsync(Guid userId);

    Task<PagedResultDto<InvestorDto>> GetListAsync(GetInvestorsInput input);

    Task<InvestorDto> CreateAsync(CreateInvestorDto input);

    Task<InvestorDto> UpdateAsync(Guid id, UpdateInvestorDto input);

    Task<InvestorDto> LinkUserAsync(Guid id, LinkInvestorUserDto input);

    Task DeleteAsync(Guid id);

    Task<InvestorDto> ActivateAsync(Guid id);

    Task<InvestorDto> SuspendAsync(Guid id);

    Task<InvestorDto> DeactivateAsync(Guid id);

    Task<InvestorDto> RejectAsync(Guid id);

    Task<PagedResultDto<BankAccountDto>> GetBankAccountsAsync(Guid investorId, PagedAndSortedResultRequestDto input);

    Task<BankAccountDto> AddBankAccountAsync(Guid investorId, CreateBankAccountDto input);

    Task<BankAccountDto> SetDefaultBankAccountAsync(Guid investorId, Guid bankAccountId);

    Task RemoveBankAccountAsync(Guid investorId, Guid bankAccountId);

    Task<DashboardPreferencesDto> GetMyDashboardPreferencesAsync();

    Task<DashboardPreferencesDto> UpdateMyDashboardPreferencesAsync(UpdateDashboardPreferencesDto input);
}
