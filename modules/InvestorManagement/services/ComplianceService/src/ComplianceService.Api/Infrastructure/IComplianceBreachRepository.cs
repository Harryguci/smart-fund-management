using ComplianceService.Api.Contracts;

namespace ComplianceService.Api.Infrastructure;

public interface IComplianceBreachRepository
{
    Task<IReadOnlyList<ComplianceBreachDto>> GetBreachesAsync(
        ComplianceBreachFiltersDto filters,
        CancellationToken cancellationToken);

    Task ApplyActionAsync(
        Guid breachId,
        ComplianceActionRequestDto request,
        string performedByUserId,
        CancellationToken cancellationToken);

    Task<Guid> CreateBreachAsync(
        CreateComplianceBreachDto breach,
        CancellationToken cancellationToken);
}

