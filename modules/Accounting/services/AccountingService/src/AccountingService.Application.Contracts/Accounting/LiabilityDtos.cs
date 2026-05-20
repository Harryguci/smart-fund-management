using System;
using System.Collections.Generic;

namespace AccountingService.Application.Contracts.Accounting;

public class LiabilityDto
{
    public Guid Id { get; set; }
    public Guid FundId { get; set; }
    public string FundCode { get; set; } = string.Empty;
    public string LiabilityType { get; set; } = string.Empty;
    public string LiabilityTypeDisplay { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "VND";
    public DateTime AccruedDate { get; set; }
    public DateTime? DueDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Source { get; set; }
    public string? Notes { get; set; }
}

public class CreateLiabilityDto
{
    public Guid? FundId { get; set; }
    public string? FundCode { get; set; }
    public string LiabilityType { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "VND";
    public DateTime AccruedDate { get; set; }
    public DateTime? DueDate { get; set; }
    public string Status { get; set; } = "Pending";
    public string? Notes { get; set; }
}

public class UpdateLiabilityDto
{
    public string? LiabilityType { get; set; }
    public decimal? Amount { get; set; }
    public string? Currency { get; set; }
    public DateTime? AccruedDate { get; set; }
    public DateTime? DueDate { get; set; }
    public string? Status { get; set; }
    public string? Notes { get; set; }
}

public class LiabilityListQueryDto
{
    public Guid? FundId { get; set; }
    public string? FundCode { get; set; }
    public DateTime? AsOfDate { get; set; }
    public DateTime? AccruedFrom { get; set; }
    public DateTime? AccruedTo { get; set; }
    public string? Status { get; set; }
    public string? LiabilityType { get; set; }
    public bool UnpaidOnly { get; set; }
    public int SkipCount { get; set; }
    public int MaxResultCount { get; set; } = 100;
}

public class LiabilityLineDto
{
    public Guid Id { get; set; }
    public string LiabilityType { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "VND";
    public DateTime AccruedDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Basis { get; set; }
}

public class HoldingLineDto
{
    public string SecuritySymbol { get; set; } = string.Empty;
    public string SecurityType { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal? UnitPrice { get; set; }
    public decimal MarketValue { get; set; }
}

public class NavCalculationDetailsDto
{
    public NavCalculationDto Calculation { get; set; } = new();
    public IReadOnlyList<HoldingLineDto> Holdings { get; set; } = Array.Empty<HoldingLineDto>();
    public IReadOnlyList<LiabilityLineDto> Liabilities { get; set; } = Array.Empty<LiabilityLineDto>();
}

public class LiabilityTypeCatalogItemDto
{
    public string Code { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
}
