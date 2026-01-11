using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace InvestorProfileService.Investors;

/// <summary>
/// Bank account entity for investor payments
/// </summary>
public class BankAccount : FullAuditedAggregateRoot<Guid>
{
    public Guid InvestorId { get; private set; }
    public string BankName { get; private set; }
    public string AccountNumber { get; private set; }
    public string AccountHolderName { get; private set; }
    public string? Branch { get; private set; }
    public string? SwiftCode { get; private set; }
    public bool IsDefault { get; private set; }
    public BankAccountStatus Status { get; private set; }

    private BankAccount()
    {
        // For EF Core
        BankName = string.Empty;
        AccountNumber = string.Empty;
        AccountHolderName = string.Empty;
    }

    public BankAccount(
        Guid id,
        Guid investorId,
        string bankName,
        string accountNumber,
        string accountHolderName,
        string? branch = null,
        string? swiftCode = null,
        bool isDefault = false)
        : base(id)
    {
        SetBankDetails(bankName, accountNumber, accountHolderName);
        InvestorId = investorId;
        Branch = branch;
        SwiftCode = swiftCode;
        IsDefault = isDefault;
        Status = BankAccountStatus.Pending;
    }

    public void SetBankDetails(string bankName, string accountNumber, string accountHolderName)
    {
        BankName = Check.NotNullOrWhiteSpace(bankName, nameof(bankName), BankAccountConsts.MaxBankNameLength);
        AccountNumber = Check.NotNullOrWhiteSpace(accountNumber, nameof(accountNumber), BankAccountConsts.MaxAccountNumberLength);
        AccountHolderName = Check.NotNullOrWhiteSpace(accountHolderName, nameof(accountHolderName), BankAccountConsts.MaxAccountHolderNameLength);
    }

    public void SetAsDefault()
    {
        IsDefault = true;
    }

    public void RemoveAsDefault()
    {
        IsDefault = false;
    }

    public void Activate()
    {
        Status = BankAccountStatus.Active;
    }

    public void Deactivate()
    {
        Status = BankAccountStatus.Inactive;
    }

    public void MarkAsFailed()
    {
        Status = BankAccountStatus.Failed;
    }
}
