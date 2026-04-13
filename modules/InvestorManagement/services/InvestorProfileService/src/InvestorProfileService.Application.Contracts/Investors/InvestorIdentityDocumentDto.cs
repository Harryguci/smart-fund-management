using System;

namespace InvestorProfileService.Investors;

[Serializable]
public class InvestorIdentityDocumentDto
{
    public Guid Id { get; set; }

    public Guid InvestorId { get; set; }

    public string OriginalFileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long SizeBytes { get; set; }
}
