using System;

namespace InvestorProfileService.Investors;

/// <summary>
/// Event published when a bank account is added
/// </summary>
[Serializable]
public class BankAccountAddedEvent
{
    public Guid InvestorId { get; set; }
    public Guid BankAccountId { get; set; }
    public string BankName { get; set; } = string.Empty;
    public string AccountNumber { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
    public DateTime AddedAt { get; set; }
}
