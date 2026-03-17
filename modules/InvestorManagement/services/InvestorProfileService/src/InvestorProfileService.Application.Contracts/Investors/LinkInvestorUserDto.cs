using System;
using System.ComponentModel.DataAnnotations;

namespace InvestorProfileService.Investors;

[Serializable]
public class LinkInvestorUserDto
{
    [Required]
    public Guid UserId { get; set; }
}

