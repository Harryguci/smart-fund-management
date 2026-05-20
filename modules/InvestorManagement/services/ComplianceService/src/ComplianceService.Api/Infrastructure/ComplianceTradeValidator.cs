using ComplianceService.Api.Contracts;
using Microsoft.Extensions.Options;

namespace ComplianceService.Api.Infrastructure;

public interface IComplianceTradeValidator
{
    Task<ComplianceValidationResponseDto> ValidateAsync(
        ComplianceValidationRequestDto request,
        CancellationToken cancellationToken);
}

public sealed class ComplianceOptions
{
    public const string SectionName = "Compliance";

    public decimal MaxOrderNotionalVnd { get; set; } = 1_000_000_000m;

    public decimal MaxSingleOrderQuantity { get; set; } = 1_000_000m;

    public decimal DefaultEstimatedPriceVnd { get; set; } = 100_000m;

    public string DefaultFundName { get; set; } = "Smart Fund";

    public string[] BlockedSymbols { get; set; } = [];
}

internal sealed class ComplianceTradeValidator : IComplianceTradeValidator
{
    private const string MaxNotionalRuleCode = "MAX_ORDER_NOTIONAL";
    private const string MaxQuantityRuleCode = "MAX_ORDER_QUANTITY";
    private const string BlockedSymbolRuleCode = "BLOCKED_SYMBOL";

    private readonly ComplianceOptions _options;
    private readonly IComplianceBreachRepository _breachRepository;

    public ComplianceTradeValidator(
        IOptions<ComplianceOptions> options,
        IComplianceBreachRepository breachRepository)
    {
        _options = options.Value;
        _breachRepository = breachRepository;
    }

    public async Task<ComplianceValidationResponseDto> ValidateAsync(
        ComplianceValidationRequestDto request,
        CancellationToken cancellationToken)
    {
        if (request.Quantity <= 0)
        {
            return Fail(
                MaxQuantityRuleCode,
                "Order quantity must be greater than zero.",
                ComplianceSeverityDto.Medium,
                message: "Invalid order quantity.");
        }

        var symbol = request.Symbol.Trim().ToUpperInvariant();
        if (_options.BlockedSymbols.Any(blocked =>
                string.Equals(blocked.Trim(), symbol, StringComparison.OrdinalIgnoreCase)))
        {
            await RecordBreachAsync(
                request,
                BlockedSymbolRuleCode,
                "Symbol is blocked by compliance policy.",
                ComplianceSeverityDto.High,
                metricName: "symbol",
                metricValue: 1,
                limitValue: 0,
                cancellationToken);

            return Fail(
                BlockedSymbolRuleCode,
                "Symbol is blocked by compliance policy.",
                ComplianceSeverityDto.High,
                message: $"Trading in {symbol} is not permitted.");
        }

        if (request.Quantity > _options.MaxSingleOrderQuantity)
        {
            await RecordBreachAsync(
                request,
                MaxQuantityRuleCode,
                "Single order quantity exceeds configured limit.",
                ComplianceSeverityDto.High,
                metricName: "quantity",
                metricValue: request.Quantity,
                limitValue: _options.MaxSingleOrderQuantity,
                cancellationToken);

            return Fail(
                MaxQuantityRuleCode,
                "Single order quantity exceeds configured limit.",
                ComplianceSeverityDto.High,
                message: $"Order quantity {request.Quantity:N0} exceeds limit {_options.MaxSingleOrderQuantity:N0}.");
        }

        var unitPrice = ResolveUnitPrice(request);
        var notional = request.Quantity * unitPrice;
        if (notional > _options.MaxOrderNotionalVnd)
        {
            await RecordBreachAsync(
                request,
                MaxNotionalRuleCode,
                "Estimated order notional exceeds configured limit.",
                ComplianceSeverityDto.Critical,
                metricName: "notionalVnd",
                metricValue: notional,
                limitValue: _options.MaxOrderNotionalVnd,
                cancellationToken);

            return Fail(
                MaxNotionalRuleCode,
                "Estimated order notional exceeds configured limit.",
                ComplianceSeverityDto.Critical,
                message: $"Order notional {notional:N0} VND exceeds limit {_options.MaxOrderNotionalVnd:N0} VND.");
        }

        return new ComplianceValidationResponseDto(
            ValidationStatus: TradeValidationStatus.Pass,
            Message: "Trade complies with configured limits.",
            BreachCode: null,
            BreachDescription: null,
            Severity: null,
            SuggestedAction: null);
    }

    private decimal ResolveUnitPrice(ComplianceValidationRequestDto request)
    {
        if (request.LimitPrice is > 0)
        {
            return request.LimitPrice.Value;
        }

        if (request.CurrentPositionAvgCost is > 0)
        {
            return request.CurrentPositionAvgCost.Value;
        }

        return _options.DefaultEstimatedPriceVnd;
    }

    private async Task RecordBreachAsync(
        ComplianceValidationRequestDto request,
        string ruleCode,
        string ruleDescription,
        ComplianceSeverityDto severity,
        string metricName,
        decimal metricValue,
        decimal limitValue,
        CancellationToken cancellationToken)
    {
        await _breachRepository.CreateBreachAsync(
            new CreateComplianceBreachDto
            {
                FundId = request.FundId,
                FundName = _options.DefaultFundName,
                RuleCode = ruleCode,
                RuleDescription = ruleDescription,
                Severity = severity,
                MetricName = metricName,
                MetricValue = metricValue,
                LimitValue = limitValue,
                Currency = "VND",
            },
            cancellationToken);
    }

    private static ComplianceValidationResponseDto Fail(
        string breachCode,
        string breachDescription,
        ComplianceSeverityDto severity,
        string message)
    {
        return new ComplianceValidationResponseDto(
            ValidationStatus: TradeValidationStatus.Fail,
            Message: message,
            BreachCode: breachCode,
            BreachDescription: breachDescription,
            Severity: severity.ToString(),
            SuggestedAction: "Reject order or request manual compliance review.");
    }
}
