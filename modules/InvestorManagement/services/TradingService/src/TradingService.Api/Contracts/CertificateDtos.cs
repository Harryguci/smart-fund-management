using System.Text.Json.Serialization;

namespace TradingService.Api.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum FundCertificateTransferType
{
    Issuance,
    Redemption,
    InternalTransfer
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum FundCertificateTransferStatus
{
    Draft,
    Submitted,
    Approved,
    Settled,
    Cancelled,
    Rejected
}

public sealed record CreateCertificateTypeRequest(
    [property: JsonPropertyName("fundId")] string FundId,
    [property: JsonPropertyName("certificateCode")] string CertificateCode,
    [property: JsonPropertyName("certificateName")] string CertificateName,
    [property: JsonPropertyName("currency")] string Currency = "USD",
    [property: JsonPropertyName("unitNav")] decimal UnitNav = 1.0m);

public sealed record CertificateTypeDto(
    [property: JsonPropertyName("typeId")] Guid TypeId,
    [property: JsonPropertyName("fundId")] string FundId,
    [property: JsonPropertyName("certificateCode")] string CertificateCode,
    [property: JsonPropertyName("certificateName")] string CertificateName,
    [property: JsonPropertyName("currency")] string Currency,
    [property: JsonPropertyName("unitNav")] decimal UnitNav,
    [property: JsonPropertyName("isActive")] bool IsActive,
    [property: JsonPropertyName("createdAt")] DateTimeOffset CreatedAt,
    [property: JsonPropertyName("updatedAt")] DateTimeOffset UpdatedAt);

public sealed record UpdateCertificateTypeRequest(
    [property: JsonPropertyName("certificateName")] string? CertificateName,
    [property: JsonPropertyName("currency")] string? Currency,
    [property: JsonPropertyName("unitNav")] decimal? UnitNav,
    [property: JsonPropertyName("isActive")] bool? IsActive);

public sealed class CertificateBalanceDto
{
    [JsonPropertyName("balanceId")]
    public Guid BalanceId { get; init; }

    [JsonPropertyName("portfolioId")]
    public Guid PortfolioId { get; init; }

    [JsonPropertyName("certificateTypeId")]
    public Guid CertificateTypeId { get; init; }

    [JsonPropertyName("certificateCode")]
    public string CertificateCode { get; init; } = string.Empty;

    [JsonPropertyName("certificateName")]
    public string CertificateName { get; init; } = string.Empty;

    [JsonPropertyName("quantity")]
    public decimal Quantity { get; init; }

    [JsonPropertyName("availableQuantity")]
    public decimal AvailableQuantity { get; init; }

    [JsonPropertyName("pendingInQuantity")]
    public decimal PendingInQuantity { get; init; }

    [JsonPropertyName("pendingOutQuantity")]
    public decimal PendingOutQuantity { get; init; }

    [JsonPropertyName("lastValuationPrice")]
    public decimal? LastValuationPrice { get; init; }

    [JsonPropertyName("lastValuationDate")]
    public DateOnly? LastValuationDate { get; init; }

    [JsonPropertyName("updatedAt")]
    public DateTime UpdatedAt { get; init; }
}

public sealed record AdjustCertificateBalanceRequest(
    [property: JsonPropertyName("quantityDelta")] decimal QuantityDelta,
    [property: JsonPropertyName("reason")] string Reason,
    [property: JsonPropertyName("effectiveDate")] DateTimeOffset? EffectiveDate);

public sealed record CreateCertificateTransferRequest(
    [property: JsonPropertyName("transferType")] FundCertificateTransferType TransferType,
    [property: JsonPropertyName("certificateTypeId")] Guid CertificateTypeId,
    [property: JsonPropertyName("sourcePortfolioId")] Guid? SourcePortfolioId,
    [property: JsonPropertyName("targetPortfolioId")] Guid? TargetPortfolioId,
    [property: JsonPropertyName("quantity")] decimal Quantity,
    [property: JsonPropertyName("unitPrice")] decimal? UnitPrice,
    [property: JsonPropertyName("transferDate")] DateOnly TransferDate,
    [property: JsonPropertyName("referenceNumber")] string? ReferenceNumber,
    [property: JsonPropertyName("notes")] string? Notes);

public sealed record CertificateTransferDto(
    [property: JsonPropertyName("transferId")] Guid TransferId,
    [property: JsonPropertyName("transferType")] FundCertificateTransferType TransferType,
    [property: JsonPropertyName("certificateTypeId")] Guid CertificateTypeId,
    [property: JsonPropertyName("certificateCode")] string CertificateCode,
    [property: JsonPropertyName("certificateName")] string CertificateName,
    [property: JsonPropertyName("sourcePortfolioId")] Guid? SourcePortfolioId,
    [property: JsonPropertyName("sourcePortfolioName")] string? SourcePortfolioName,
    [property: JsonPropertyName("targetPortfolioId")] Guid? TargetPortfolioId,
    [property: JsonPropertyName("targetPortfolioName")] string? TargetPortfolioName,
    [property: JsonPropertyName("quantity")] decimal Quantity,
    [property: JsonPropertyName("unitPrice")] decimal? UnitPrice,
    [property: JsonPropertyName("totalAmount")] decimal? TotalAmount,
    [property: JsonPropertyName("currency")] string Currency,
    [property: JsonPropertyName("status")] FundCertificateTransferStatus Status,
    [property: JsonPropertyName("transferDate")] DateOnly TransferDate,
    [property: JsonPropertyName("settlementDate")] DateOnly? SettlementDate,
    [property: JsonPropertyName("referenceNumber")] string? ReferenceNumber,
    [property: JsonPropertyName("notes")] string? Notes,
    [property: JsonPropertyName("createdBy")] string CreatedBy,
    [property: JsonPropertyName("createdAt")] DateTimeOffset CreatedAt,
    [property: JsonPropertyName("submittedBy")] string? SubmittedBy,
    [property: JsonPropertyName("submittedAt")] DateTimeOffset? SubmittedAt,
    [property: JsonPropertyName("approvedBy")] string? ApprovedBy,
    [property: JsonPropertyName("approvedAt")] DateTimeOffset? ApprovedAt,
    [property: JsonPropertyName("settledBy")] string? SettledBy,
    [property: JsonPropertyName("settledAt")] DateTimeOffset? SettledAt,
    [property: JsonPropertyName("cancelledBy")] string? CancelledBy,
    [property: JsonPropertyName("cancelledAt")] DateTimeOffset? CancelledAt,
    [property: JsonPropertyName("cancelReason")] string? CancelReason,
    [property: JsonPropertyName("updatedAt")] DateTimeOffset UpdatedAt);

public sealed record UpdateCertificateTransferRequest(
    [property: JsonPropertyName("quantity")] decimal? Quantity,
    [property: JsonPropertyName("unitPrice")] decimal? UnitPrice,
    [property: JsonPropertyName("transferDate")] DateOnly? TransferDate,
    [property: JsonPropertyName("referenceNumber")] string? ReferenceNumber,
    [property: JsonPropertyName("notes")] string? Notes);

public sealed record SubmitTransferRequest(
    [property: JsonPropertyName("notes")] string? Notes);

public sealed record ApproveTransferRequest(
    [property: JsonPropertyName("notes")] string? Notes);

public sealed record RejectTransferRequest(
    [property: JsonPropertyName("reason")] string Reason);

public sealed record SettleTransferRequest(
    [property: JsonPropertyName("settlementDate")] DateOnly SettlementDate,
    [property: JsonPropertyName("notes")] string? Notes);

public sealed record CancelTransferRequest(
    [property: JsonPropertyName("reason")] string Reason);

public sealed record TransferStatusHistoryDto(
    [property: JsonPropertyName("historyId")] Guid HistoryId,
    [property: JsonPropertyName("transferId")] Guid TransferId,
    [property: JsonPropertyName("fromStatus")] FundCertificateTransferStatus? FromStatus,
    [property: JsonPropertyName("toStatus")] FundCertificateTransferStatus ToStatus,
    [property: JsonPropertyName("changedBy")] string ChangedBy,
    [property: JsonPropertyName("changedAt")] DateTimeOffset ChangedAt,
    [property: JsonPropertyName("note")] string? Note,
    [property: JsonPropertyName("metadata")] Dictionary<string, object>? Metadata);

public sealed record CertificateTypeQuery(
    [property: JsonPropertyName("fundId")] string? FundId,
    [property: JsonPropertyName("isActive")] bool? IsActive,
    [property: JsonPropertyName("page")] int Page = 1,
    [property: JsonPropertyName("pageSize")] int PageSize = 50);

public sealed record CertificateTransferQuery(
    [property: JsonPropertyName("transferType")] FundCertificateTransferType? TransferType,
    [property: JsonPropertyName("certificateTypeId")] Guid? CertificateTypeId,
    [property: JsonPropertyName("portfolioId")] Guid? PortfolioId, // Either source or target
    [property: JsonPropertyName("status")] FundCertificateTransferStatus? Status,
    [property: JsonPropertyName("fromDate")] DateOnly? FromDate,
    [property: JsonPropertyName("toDate")] DateOnly? ToDate,
    [property: JsonPropertyName("page")] int Page = 1,
    [property: JsonPropertyName("pageSize")] int PageSize = 50);
