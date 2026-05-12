using AuditService.Api.Contracts;

namespace AuditService.Api.Infrastructure;

public interface IAuditLogRepository
{
    Task<IReadOnlyList<AuditEntryDto>> QueryAsync(
        AuditStreamFiltersDto filters,
        CancellationToken cancellationToken);

    Task CreateAsync(
        CreateAuditEntryRequestDto request,
        CancellationToken cancellationToken);
}

