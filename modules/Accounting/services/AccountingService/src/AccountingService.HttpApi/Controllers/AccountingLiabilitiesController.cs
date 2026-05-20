using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AccountingService.Application.Contracts.Accounting;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc;

namespace AccountingService.HttpApi.Controllers;

[Route("api/accounting/liabilities")]
public class AccountingLiabilitiesController : AbpController
{
    private readonly ILiabilityAppService _liabilityAppService;

    public AccountingLiabilitiesController(ILiabilityAppService liabilityAppService)
    {
        _liabilityAppService = liabilityAppService;
    }

    [HttpGet("types")]
    public Task<IReadOnlyList<LiabilityTypeCatalogItemDto>> GetTypes()
        => _liabilityAppService.GetTypeCatalogAsync();

    [HttpGet]
    public Task<PagedResultDto<LiabilityDto>> GetList([FromQuery] LiabilityListQueryDto query)
        => _liabilityAppService.GetListAsync(query);

    [HttpGet("{id:guid}")]
    public Task<LiabilityDto> Get(Guid id)
        => _liabilityAppService.GetAsync(id);

    [HttpPost]
    public Task<LiabilityDto> Create([FromBody] CreateLiabilityDto input)
        => _liabilityAppService.CreateAsync(input);

    [HttpPut("{id:guid}")]
    public Task<LiabilityDto> Update(Guid id, [FromBody] UpdateLiabilityDto input)
        => _liabilityAppService.UpdateAsync(id, input);

    [HttpDelete("{id:guid}")]
    public Task Delete(Guid id)
        => _liabilityAppService.DeleteAsync(id);

    [HttpPost("{id:guid}/mark-paid")]
    public Task<LiabilityDto> MarkPaid(Guid id)
        => _liabilityAppService.MarkPaidAsync(id);

    [HttpGet("outstanding")]
    public Task<IReadOnlyList<LiabilityLineDto>> GetOutstanding(
        [FromQuery] Guid fundId,
        [FromQuery] DateTime? asOfDate)
    {
        var date = asOfDate ?? DateTime.UtcNow.Date;
        return _liabilityAppService.GetOutstandingForNavAsync(fundId, date);
    }
}
