using System;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace InvestorProfileService.Investors;

/// <summary>
/// Repository interface for Investor aggregate
/// </summary>
public interface IInvestorRepository : IRepository<Investor, Guid>
{
    Task<Investor?> FindByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<Investor?> FindByEmailAsync(string email, CancellationToken cancellationToken = default);

    Task<Investor?> FindByIdentityNumberAsync(string identityNumber, CancellationToken cancellationToken = default);

    Task<bool> IsEmailUniqueAsync(string email, Guid? excludeInvestorId = null, CancellationToken cancellationToken = default);

    Task<bool> IsIdentityNumberUniqueAsync(string identityNumber, Guid? excludeInvestorId = null, CancellationToken cancellationToken = default);
}
