using System;
using System.ComponentModel.DataAnnotations;

namespace InvestorProfileService.Investors;

[Serializable]
public class UpdateInvestorDto
{
    [Required]
    [StringLength(InvestorConsts.MaxFullNameLength)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    public DateTime DateOfBirth { get; set; }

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
