using System;
using System.Collections.Generic;
using System.Linq;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace InvestorProfileService.Investors;

/// <summary>
/// Investor aggregate root - manages investor profile and bank accounts
/// </summary>
public class Investor : FullAuditedAggregateRoot<Guid>
{
    public Guid UserId { get; private set; }
    public string FullName { get; private set; }
    public DateTime DateOfBirth { get; private set; }
    public string IdentityNumber { get; private set; }
    public string Email { get; private set; }
    public string Phone { get; private set; }
    public Address Address { get; private set; }
    public InvestorStatus Status { get; private set; }

    private readonly List<BankAccount> _bankAccounts = new();
    public IReadOnlyList<BankAccount> BankAccounts => _bankAccounts;

    private Investor()
    {
        // For EF Core
        FullName = string.Empty;
        IdentityNumber = string.Empty;
        Email = string.Empty;
        Phone = string.Empty;
        Address = null!;
    }

    public Investor(
        Guid id,
        Guid userId,
        string fullName,
        DateTime dateOfBirth,
        string identityNumber,
        string email,
        string phone,
        Address address)
        : base(id)
    {
        SetPersonalInfo(fullName, dateOfBirth, identityNumber);
        SetContactInfo(email, phone);
        UserId = userId;
        Address = Check.NotNull(address, nameof(address));
        Status = InvestorStatus.Pending;
    }

    public void SetPersonalInfo(string fullName, DateTime dateOfBirth, string identityNumber)
    {
        FullName = Check.NotNullOrWhiteSpace(fullName, nameof(fullName), InvestorConsts.MaxFullNameLength);

        if (dateOfBirth >= DateTime.Now)
        {
            throw new BusinessException("InvestorProfileService:InvalidDateOfBirth")
                .WithData("DateOfBirth", dateOfBirth);
        }

        DateOfBirth = dateOfBirth;
        IdentityNumber = Check.NotNullOrWhiteSpace(identityNumber, nameof(identityNumber), InvestorConsts.MaxIdentityNumberLength);
    }

    public void SetContactInfo(string email, string phone)
    {
        Email = Check.NotNullOrWhiteSpace(email, nameof(email), InvestorConsts.MaxEmailLength);
        Phone = Check.NotNullOrWhiteSpace(phone, nameof(phone), InvestorConsts.MaxPhoneLength);
    }

    public void UpdateAddress(Address address)
    {
        Address = Check.NotNull(address, nameof(address));
    }

    public void LinkUser(Guid newUserId)
    {
        if (newUserId == Guid.Empty)
        {
            throw new BusinessException("InvestorProfileService:InvalidUserId");
        }

        UserId = newUserId;
    }

    public void Activate()
    {
        if (Status == InvestorStatus.Active)
        {
            throw new BusinessException("InvestorProfileService:AlreadyActive");
        }

        Status = InvestorStatus.Active;
        AddDistributedEvent(new InvestorStatusChangedEvent
        {
            InvestorId = Id,
            OldStatus = Status,
            NewStatus = InvestorStatus.Active,
            ChangedAt = DateTime.UtcNow
        });
    }

    public void Suspend()
    {
        Status = InvestorStatus.Suspended;
        AddDistributedEvent(new InvestorStatusChangedEvent
        {
            InvestorId = Id,
            OldStatus = Status,
            NewStatus = InvestorStatus.Suspended,
            ChangedAt = DateTime.UtcNow
        });
    }

    public void Deactivate()
    {
        Status = InvestorStatus.Inactive;
        AddDistributedEvent(new InvestorStatusChangedEvent
        {
            InvestorId = Id,
            OldStatus = Status,
            NewStatus = InvestorStatus.Inactive,
            ChangedAt = DateTime.UtcNow
        });
    }

    public void Reject()
    {
        Status = InvestorStatus.Rejected;
        AddDistributedEvent(new InvestorStatusChangedEvent
        {
            InvestorId = Id,
            OldStatus = Status,
            NewStatus = InvestorStatus.Rejected,
            ChangedAt = DateTime.UtcNow
        });
    }

    public void RequireKyc()
    {
        Status = InvestorStatus.RequiresKyc;
    }

    public void RequireComplianceReview()
    {
        Status = InvestorStatus.ComplianceReview;
    }

    public BankAccount AddBankAccount(
        Guid bankAccountId,
        string bankName,
        string accountNumber,
        string accountHolderName,
        string? branch = null,
        string? swiftCode = null)
    {
        // If this is the first bank account, make it default
        var isDefault = _bankAccounts.Count == 0;

        var bankAccount = new BankAccount(
            bankAccountId,
            Id,
            bankName,
            accountNumber,
            accountHolderName,
            branch,
            swiftCode,
            isDefault);

        _bankAccounts.Add(bankAccount);

        AddDistributedEvent(new BankAccountAddedEvent
        {
            InvestorId = Id,
            BankAccountId = bankAccountId,
            BankName = bankName,
            AccountNumber = accountNumber,
            IsDefault = isDefault,
            AddedAt = DateTime.UtcNow
        });

        return bankAccount;
    }

    public void SetDefaultBankAccount(Guid bankAccountId)
    {
        var bankAccount = _bankAccounts.FirstOrDefault(ba => ba.Id == bankAccountId);
        if (bankAccount == null)
        {
            throw new BusinessException("InvestorProfileService:BankAccountNotFound")
                .WithData("BankAccountId", bankAccountId);
        }

        // Remove default from all others
        foreach (var ba in _bankAccounts.Where(ba => ba.IsDefault))
        {
            ba.RemoveAsDefault();
        }

        bankAccount.SetAsDefault();
    }

    public void RemoveBankAccount(Guid bankAccountId)
    {
        var bankAccount = _bankAccounts.FirstOrDefault(ba => ba.Id == bankAccountId);
        if (bankAccount == null)
        {
            throw new BusinessException("InvestorProfileService:BankAccountNotFound")
                .WithData("BankAccountId", bankAccountId);
        }

        if (bankAccount.IsDefault && _bankAccounts.Count > 1)
        {
            throw new BusinessException("InvestorProfileService:CannotRemoveDefaultBankAccount");
        }

        _bankAccounts.Remove(bankAccount);
    }
}
