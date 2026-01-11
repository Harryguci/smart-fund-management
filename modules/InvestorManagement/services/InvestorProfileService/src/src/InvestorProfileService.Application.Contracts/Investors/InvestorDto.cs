using System;
using Volo.Abp.Application.Dtos;

namespace InvestorProfileService.Investors;

[Serializable]
public class InvestorDto : FullAuditedEntityDto<Guid>
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public string IdentityNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public AddressDto Address { get; set; } = new();
    public InvestorStatus Status { get; set; }
}
