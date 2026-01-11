using System;
using System.ComponentModel.DataAnnotations;

namespace InvestorProfileService.Investors;

[Serializable]
public class CreateInvestorDto
{
    [Required]
    public Guid UserId { get; set; }

    [Required]
    [StringLength(InvestorConsts.MaxFullNameLength)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    public DateTime DateOfBirth { get; set; }

    [Required]
    [StringLength(InvestorConsts.MaxIdentityNumberLength)]
    public string IdentityNumber { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(InvestorConsts.MaxEmailLength)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [Phone]
    [StringLength(InvestorConsts.MaxPhoneLength)]
    public string Phone { get; set; } = string.Empty;

    [Required]
    public AddressDto Address { get; set; } = new();
}
