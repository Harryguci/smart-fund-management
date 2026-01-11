using System;
using Volo.Abp.Application.Dtos;

namespace InvestorProfileService.Investors;

[Serializable]
public class BankAccountDto : FullAuditedEntityDto<Guid>
{
    public Guid InvestorId { get; set; }
    public string BankName { get; set; } = string.Empty;
    public string AccountNumber { get; set; } = string.Empty;
    public string AccountHolderName { get; set; } = string.Empty;
    public string? Branch { get; set; }
    public string? SwiftCode { get; set; }
    public bool IsDefault { get; set; }
    public BankAccountStatus Status { get; set; }
}
