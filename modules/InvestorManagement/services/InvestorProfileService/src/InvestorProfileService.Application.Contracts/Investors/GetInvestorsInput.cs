using System;
using Volo.Abp.Application.Dtos;

namespace InvestorProfileService.Investors;

public class GetInvestorsInput : PagedAndSortedResultRequestDto
{
    public string? Filter { get; set; }
    public InvestorStatus? Status { get; set; }
}
