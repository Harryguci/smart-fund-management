using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace AccountingService.Application.Contracts.Accounting;

public interface ILiabilityAppService : IApplicationService
{
    Task<LiabilityDto> CreateAsync(CreateLiabilityDto input);
    Task<LiabilityDto> UpdateAsync(Guid id, UpdateLiabilityDto input);
    Task DeleteAsync(Guid id);
    Task<LiabilityDto> GetAsync(Guid id);
    Task<PagedResultDto<LiabilityDto>> GetListAsync(LiabilityListQueryDto input);
    Task<LiabilityDto> MarkPaidAsync(Guid id);
    Task<IReadOnlyList<LiabilityTypeCatalogItemDto>> GetTypeCatalogAsync();
    Task<IReadOnlyList<LiabilityLineDto>> GetOutstandingForNavAsync(Guid fundId, DateTime tradingDate);
}
