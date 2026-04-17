using System;
using System.Linq;
using System.Threading.Tasks;
using InvestorProfileService.Dashboard;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;

namespace InvestorProfileService.Investors;

[Authorize]
public class InvestorAppService : ApplicationService, IInvestorAppService
{
    private readonly IInvestorRepository _investorRepository;
    private readonly IRepository<BankAccount, Guid> _bankAccountRepository;
    private readonly IDashboardPreferencesRepository _dashboardPreferencesRepository;
    private readonly ICurrentTenant _currentTenant;

    public InvestorAppService(
        IInvestorRepository investorRepository,
        IRepository<BankAccount, Guid> bankAccountRepository,
        IDashboardPreferencesRepository dashboardPreferencesRepository,
        ICurrentTenant currentTenant)
    {
        _investorRepository = investorRepository;
        _bankAccountRepository = bankAccountRepository;
        _dashboardPreferencesRepository = dashboardPreferencesRepository;
        _currentTenant = currentTenant;
    }

    public virtual async Task<InvestorDto> GetAsync(Guid id)
    {
        var investor = await _investorRepository.GetAsync(id);
        return ObjectMapper.Map<Investor, InvestorDto>(investor);
    }

    public virtual async Task<InvestorDto> GetByUserIdAsync(Guid userId)
    {
        var currentTenantId = _currentTenant.Id;
        var investor = await _investorRepository.FindByUserIdAndTenantAsync(userId, currentTenantId);
        if (investor == null)
        {
            throw new BusinessException("InvestorProfileService:InvestorNotFound")
                .WithData("UserId", userId);
        }

        return ObjectMapper.Map<Investor, InvestorDto>(investor);
    }

    public virtual async Task<PagedResultDto<InvestorDto>> GetListAsync(GetInvestorsInput input)
    {
        var currentTenantId = _currentTenant.Id;
        var totalCount = await _investorRepository.GetCountAsync(input.Filter, input.Status, currentTenantId);

        var investors = await _investorRepository.GetListAsync(
            input.Filter,
            input.Status,
            currentTenantId,
            input.Sorting ?? nameof(Investor.CreationTime),
            input.SkipCount,
            input.MaxResultCount
        );

        return new PagedResultDto<InvestorDto>(
            totalCount,
            ObjectMapper.Map<System.Collections.Generic.List<Investor>, System.Collections.Generic.List<InvestorDto>>(investors)
        );
    }

    public virtual async Task<InvestorDto> CreateAsync(CreateInvestorDto input)
    {
        var normalizedEmail = NormalizeEmail(input.Email);
        var normalizedIdentity = input.IdentityNumber.Trim();
        var currentTenantId = _currentTenant.Id;

        // Check if user already has an investor profile in current tenant
        var existingInvestor = await _investorRepository.FindByUserIdAndTenantAsync(input.UserId, currentTenantId);
        if (existingInvestor != null)
        {
            throw new BusinessException("InvestorProfileService:UserAlreadyHasProfile")
                .WithData("UserId", input.UserId);
        }

        // Check if email is unique within current tenant
        var isEmailUnique = await _investorRepository.IsEmailUniqueAsync(normalizedEmail, currentTenantId, null);
        if (!isEmailUnique)
        {
            throw new BusinessException("InvestorProfileService:EmailAlreadyExists")
                .WithData("Email", normalizedEmail);
        }

        // Check if identity number is unique within current tenant
        var isIdentityNumberUnique = await _investorRepository.IsIdentityNumberUniqueAsync(normalizedIdentity, currentTenantId, null);
        if (!isIdentityNumberUnique)
        {
            throw new BusinessException("InvestorProfileService:IdentityNumberAlreadyExists")
                .WithData("IdentityNumber", normalizedIdentity);
        }

        var address = new Address(
            input.Address.Street,
            input.Address.City,
            input.Address.Province,
            input.Address.PostalCode,
            input.Address.Country
        );

        var investor = new Investor(
            GuidGenerator.Create(),
            input.UserId,
            input.FullName,
            input.DateOfBirth,
            normalizedIdentity,
            normalizedEmail,
            input.Phone,
            address
        );

        await _investorRepository.InsertAsync(investor);

        return ObjectMapper.Map<Investor, InvestorDto>(investor);
    }

    public virtual async Task<InvestorDto> UpdateAsync(Guid id, UpdateInvestorDto input)
    {
        var investor = await _investorRepository.GetAsync(id);
        var normalizedEmail = NormalizeEmail(input.Email);
        var currentTenantId = _currentTenant.Id;

        // Check if email is unique within current tenant (excluding current investor)
        var isEmailUnique = await _investorRepository.IsEmailUniqueAsync(normalizedEmail, currentTenantId, id);
        if (!isEmailUnique)
        {
            throw new BusinessException("InvestorProfileService:EmailAlreadyExists")
                .WithData("Email", normalizedEmail);
        }

        investor.SetPersonalInfo(input.FullName, input.DateOfBirth, investor.IdentityNumber);
        investor.SetContactInfo(normalizedEmail, input.Phone);

        var address = new Address(
            input.Address.Street,
            input.Address.City,
            input.Address.Province,
            input.Address.PostalCode,
            input.Address.Country
        );
        investor.UpdateAddress(address);

        await _investorRepository.UpdateAsync(investor);

        return ObjectMapper.Map<Investor, InvestorDto>(investor);
    }

    public virtual async Task<InvestorDto> LinkUserAsync(Guid id, LinkInvestorUserDto input)
    {
        var investor = await _investorRepository.GetAsync(id);
        var currentTenantId = _currentTenant.Id;

        var existingInvestor = await _investorRepository.FindByUserIdAndTenantAsync(input.UserId, currentTenantId);
        if (existingInvestor != null && existingInvestor.Id != investor.Id)
        {
            throw new BusinessException("InvestorProfileService:UserAlreadyHasProfile")
                .WithData("UserId", input.UserId);
        }

        investor.LinkUser(input.UserId);
        await _investorRepository.UpdateAsync(investor);

        return ObjectMapper.Map<Investor, InvestorDto>(investor);
    }

    public virtual async Task DeleteAsync(Guid id)
    {
        await _investorRepository.DeleteAsync(id);
    }

    public virtual async Task<InvestorDto> ActivateAsync(Guid id)
    {
        var investor = await _investorRepository.GetAsync(id);
        investor.Activate();
        await _investorRepository.UpdateAsync(investor);

        return ObjectMapper.Map<Investor, InvestorDto>(investor);
    }

    public virtual async Task<InvestorDto> SuspendAsync(Guid id)
    {
        var investor = await _investorRepository.GetAsync(id);
        investor.Suspend();
        await _investorRepository.UpdateAsync(investor);

        return ObjectMapper.Map<Investor, InvestorDto>(investor);
    }

    public virtual async Task<InvestorDto> DeactivateAsync(Guid id)
    {
        var investor = await _investorRepository.GetAsync(id);
        investor.Deactivate();
        await _investorRepository.UpdateAsync(investor);

        return ObjectMapper.Map<Investor, InvestorDto>(investor);
    }

    public virtual async Task<InvestorDto> RejectAsync(Guid id)
    {
        var investor = await _investorRepository.GetAsync(id);
        investor.Reject();
        await _investorRepository.UpdateAsync(investor);

        return ObjectMapper.Map<Investor, InvestorDto>(investor);
    }

    public virtual async Task<PagedResultDto<BankAccountDto>> GetBankAccountsAsync(
        Guid investorId,
        PagedAndSortedResultRequestDto input)
    {
        var queryable = await _bankAccountRepository.GetQueryableAsync();

        var query = queryable.Where(x => x.InvestorId == investorId);

        var totalCount = query.Count();

        var bankAccounts = query
            .OrderBy(x => x.CreationTime)
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount)
            .ToList();

        return new PagedResultDto<BankAccountDto>(
            totalCount,
            ObjectMapper.Map<System.Collections.Generic.List<BankAccount>, System.Collections.Generic.List<BankAccountDto>>(bankAccounts)
        );
    }

    public virtual async Task<BankAccountDto> AddBankAccountAsync(Guid investorId, CreateBankAccountDto input)
    {
        var investor = await _investorRepository.GetAsync(investorId);

        var bankAccount = investor.AddBankAccount(
            GuidGenerator.Create(),
            input.BankName,
            input.AccountNumber,
            input.AccountHolderName,
            input.Branch,
            input.SwiftCode
        );

        await _investorRepository.UpdateAsync(investor);

        return ObjectMapper.Map<BankAccount, BankAccountDto>(bankAccount);
    }

    public virtual async Task<BankAccountDto> SetDefaultBankAccountAsync(Guid investorId, Guid bankAccountId)
    {
        var investor = await _investorRepository.GetAsync(investorId);
        investor.SetDefaultBankAccount(bankAccountId);

        await _investorRepository.UpdateAsync(investor);

        var bankAccount = await _bankAccountRepository.GetAsync(bankAccountId);
        return ObjectMapper.Map<BankAccount, BankAccountDto>(bankAccount);
    }

    public virtual async Task RemoveBankAccountAsync(Guid investorId, Guid bankAccountId)
    {
        var investor = await _investorRepository.GetAsync(investorId);
        investor.RemoveBankAccount(bankAccountId);

        await _investorRepository.UpdateAsync(investor);
    }

    public virtual async Task<DashboardPreferencesDto> GetMyDashboardPreferencesAsync()
    {
        var investor = await GetCurrentInvestorAsync();
        var preferences = await _dashboardPreferencesRepository.GetOrCreateForInvestorAsync(investor.Id);
        return MapDashboardPreferences(preferences);
    }

    public virtual async Task<DashboardPreferencesDto> UpdateMyDashboardPreferencesAsync(UpdateDashboardPreferencesDto input)
    {
        var investor = await GetCurrentInvestorAsync();
        var preferences = await _dashboardPreferencesRepository.GetOrCreateForInvestorAsync(investor.Id);

        preferences.Update(
            input.WatchlistSymbols ?? preferences.WatchlistSymbols,
            input.WidgetLayout ?? preferences.WidgetLayout,
            input.SelectedBenchmarks ?? preferences.SelectedBenchmarks,
            input.RefreshMode ?? preferences.RefreshMode,
            input.DefaultSymbols ?? preferences.DefaultSymbols
        );

        await _dashboardPreferencesRepository.UpdateAsync(preferences, autoSave: true);
        return MapDashboardPreferences(preferences);
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private async Task<Investor> GetCurrentInvestorAsync()
    {
        var currentUserId = CurrentUser.Id;
        if (!currentUserId.HasValue)
        {
            throw new BusinessException("InvestorProfileService:Unauthorized");
        }

        var investor = await _investorRepository.FindByUserIdAsync(currentUserId.Value);
        if (investor == null)
        {
            throw new BusinessException("InvestorProfileService:InvestorNotFound")
                .WithData("UserId", currentUserId.Value);
        }

        return investor;
    }

    private static DashboardPreferencesDto MapDashboardPreferences(DashboardPreferences preferences)
    {
        return new DashboardPreferencesDto
        {
            Id = preferences.Id,
            InvestorId = preferences.InvestorId,
            WatchlistSymbols = preferences.WatchlistSymbols,
            WidgetLayout = preferences.WidgetLayout,
            SelectedBenchmarks = preferences.SelectedBenchmarks,
            RefreshMode = preferences.RefreshMode,
            DefaultSymbols = preferences.DefaultSymbols
        };
    }
}
