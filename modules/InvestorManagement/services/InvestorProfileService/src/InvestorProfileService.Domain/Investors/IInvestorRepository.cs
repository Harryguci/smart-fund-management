using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;

namespace InvestorProfileService.Investors;

/// <summary>
/// Repository interface for Investor aggregate
/// </summary>
public interface IInvestorRepository : IRepository<Investor, Guid>
{
    Task<Investor?> FindByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<Investor?> FindByUserIdAndTenantAsync(Guid userId, Guid? tenantId, CancellationToken cancellationToken = default);

    Task<Investor?> FindByEmailAsync(string email, CancellationToken cancellationToken = default);

    Task<Investor?> FindByEmailAndTenantAsync(string email, Guid? tenantId, CancellationToken cancellationToken = default);

    Task<Investor?> FindByIdentityNumberAsync(string identityNumber, CancellationToken cancellationToken = default);

    Task<Investor?> FindByIdentityNumberAndTenantAsync(string identityNumber, Guid? tenantId, CancellationToken cancellationToken = default);

    Task<bool> IsEmailUniqueAsync(string email, Guid? tenantId = null, Guid? excludeInvestorId = null, CancellationToken cancellationToken = default);

    Task<bool> IsIdentityNumberUniqueAsync(string identityNumber, Guid? tenantId = null, Guid? excludeInvestorId = null, CancellationToken cancellationToken = default);

    Task<List<Investor>> GetListAsync(
        string? filter = null,
        InvestorStatus? status = null,
        Guid? tenantId = null,
        string? sorting = null,
        int skipCount = 0,
        int maxResultCount = int.MaxValue,
        CancellationToken cancellationToken = default
    );

    Task<long> GetCountAsync(
        string? filter = null,
        InvestorStatus? status = null,
        Guid? tenantId = null,
        CancellationToken cancellationToken = default
    );
}
