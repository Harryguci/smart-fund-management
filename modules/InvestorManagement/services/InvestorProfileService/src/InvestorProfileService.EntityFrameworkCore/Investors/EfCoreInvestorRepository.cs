using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using InvestorProfileService.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq.Dynamic.Core;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace InvestorProfileService.Investors;

public class EfCoreInvestorRepository :
    EfCoreRepository<InvestorProfileServiceDbContext, Investor, Guid>,
    IInvestorRepository
{
    public EfCoreInvestorRepository(
        IDbContextProvider<InvestorProfileServiceDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<Investor?> FindByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var dbSet = await GetDbSetAsync();
        return await dbSet
            .Where(x => x.UserId == userId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<Investor?> FindByUserIdAndTenantAsync(
        Guid userId,
        Guid? tenantId,
        CancellationToken cancellationToken = default)
    {
        return FindByUserIdAsync(userId, cancellationToken);
    }

    public async Task<Investor?> FindByEmailAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var dbSet = await GetDbSetAsync();
        return await dbSet
            .Where(x => x.Email.ToLower() == normalized)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<Investor?> FindByEmailAndTenantAsync(
        string email,
        Guid? tenantId,
        CancellationToken cancellationToken = default)
    {
        return FindByEmailAsync(email, cancellationToken);
    }

    public async Task<Investor?> FindByIdentityNumberAsync(
        string identityNumber,
        CancellationToken cancellationToken = default)
    {
        var dbSet = await GetDbSetAsync();
        return await dbSet
            .Where(x => x.IdentityNumber == identityNumber)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<Investor?> FindByIdentityNumberAndTenantAsync(
        string identityNumber,
        Guid? tenantId,
        CancellationToken cancellationToken = default)
    {
        return FindByIdentityNumberAsync(identityNumber, cancellationToken);
    }

    public async Task<bool> IsEmailUniqueAsync(
        string email,
        Guid? tenantId = null,
        Guid? excludeInvestorId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var dbSet = await GetDbSetAsync();
        var query = dbSet.Where(x => x.Email.ToLower() == normalized);

        if (excludeInvestorId.HasValue)
        {
            query = query.Where(x => x.Id != excludeInvestorId.Value);
        }

        return !await query.AnyAsync(cancellationToken);
    }

    public async Task<bool> IsIdentityNumberUniqueAsync(
        string identityNumber,
        Guid? tenantId = null,
        Guid? excludeInvestorId = null,
        CancellationToken cancellationToken = default)
    {
        var dbSet = await GetDbSetAsync();
        var query = dbSet.Where(x => x.IdentityNumber == identityNumber);

        if (excludeInvestorId.HasValue)
        {
            query = query.Where(x => x.Id != excludeInvestorId.Value);
        }

        return !await query.AnyAsync(cancellationToken);
    }

    public override async Task<IQueryable<Investor>> WithDetailsAsync()
    {
        // Include BankAccounts when querying investors
        return (await GetQueryableAsync()).Include(x => x.BankAccounts);
    }

    public async Task<List<Investor>> GetListAsync(
        string? filter = null,
        InvestorStatus? status = null,
        Guid? tenantId = null,
        string? sorting = null,
        int skipCount = 0,
        int maxResultCount = int.MaxValue,
        CancellationToken cancellationToken = default)
    {
        var dbSet = await GetDbSetAsync();
        var query = ApplyFilter(dbSet, filter, status);
        query = query.OrderBy(string.IsNullOrWhiteSpace(sorting) ? nameof(Investor.CreationTime) + " desc" : sorting);
        return await query.PageBy(skipCount, maxResultCount).ToListAsync(cancellationToken);
    }

    public async Task<long> GetCountAsync(
        string? filter = null,
        InvestorStatus? status = null,
        Guid? tenantId = null,
        CancellationToken cancellationToken = default)
    {
        var dbSet = await GetDbSetAsync();
        var query = ApplyFilter(dbSet, filter, status);
        return await query.LongCountAsync(cancellationToken);
    }

    protected virtual IQueryable<Investor> ApplyFilter(
        IQueryable<Investor> query,
        string? filter,
        InvestorStatus? status)
    {
        return query
            .WhereIf(!string.IsNullOrWhiteSpace(filter), e =>
                e.FullName.Contains(filter!) ||
                e.Email.Contains(filter!) ||
                e.IdentityNumber.Contains(filter!)
            )
            .WhereIf(status.HasValue, e => e.Status == status);
    }
}
