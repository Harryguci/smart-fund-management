using System;
using System.ComponentModel.DataAnnotations;

namespace InvestorProfileService.Investors;

[Serializable]
public class CreateBankAccountDto
{
    [Required]
    [StringLength(BankAccountConsts.MaxBankNameLength)]
    public string BankName { get; set; } = string.Empty;

    [Required]
    [StringLength(BankAccountConsts.MaxAccountNumberLength)]
    public string AccountNumber { get; set; } = string.Empty;

    [Required]
    [StringLength(BankAccountConsts.MaxAccountHolderNameLength)]
    public string AccountHolderName { get; set; } = string.Empty;

    [StringLength(BankAccountConsts.MaxBranchLength)]
    public string? Branch { get; set; }

    [StringLength(BankAccountConsts.MaxSwiftCodeLength)]
    public string? SwiftCode { get; set; }
}
