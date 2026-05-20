using ComplianceService.Api.Contracts;
using ComplianceService.Api.Infrastructure;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace ComplianceService.Api.Tests;

public sealed class ComplianceTradeValidatorTests
{
    private readonly Mock<IComplianceBreachRepository> _breachRepository = new();

    private ComplianceTradeValidator CreateValidator(ComplianceOptions? options = null)
    {
        return new ComplianceTradeValidator(
            Options.Create(options ?? new ComplianceOptions
            {
                MaxOrderNotionalVnd = 1_000_000_000m,
                MaxSingleOrderQuantity = 10_000m,
                DefaultEstimatedPriceVnd = 100_000m,
            }),
            _breachRepository.Object);
    }

    [Fact]
    public async Task ValidateAsync_Passes_WhenWithinLimits()
    {
        var validator = CreateValidator();
        var request = CreateRequest(quantity: 100, limitPrice: 50_000m);

        var result = await validator.ValidateAsync(request, CancellationToken.None);

        Assert.Equal(TradeValidationStatus.Pass, result.ValidationStatus);
        _breachRepository.Verify(
            r => r.CreateBreachAsync(It.IsAny<CreateComplianceBreachDto>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ValidateAsync_Fails_WhenNotionalExceedsLimit()
    {
        var validator = CreateValidator(new ComplianceOptions
        {
            MaxOrderNotionalVnd = 1_000_000_000m,
            MaxSingleOrderQuantity = 100_000m,
            DefaultEstimatedPriceVnd = 100_000m,
        });
        var request = CreateRequest(quantity: 50_000, limitPrice: 100_000m);

        var result = await validator.ValidateAsync(request, CancellationToken.None);

        Assert.Equal(TradeValidationStatus.Fail, result.ValidationStatus);
        Assert.Equal("MAX_ORDER_NOTIONAL", result.BreachCode);
        _breachRepository.Verify(
            r => r.CreateBreachAsync(
                It.Is<CreateComplianceBreachDto>(b => b.RuleCode == "MAX_ORDER_NOTIONAL"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ValidateAsync_Fails_WhenSymbolBlocked()
    {
        var validator = CreateValidator(new ComplianceOptions
        {
            MaxOrderNotionalVnd = 1_000_000_000m,
            BlockedSymbols = ["ABC"],
        });
        var request = CreateRequest(symbol: "abc");

        var result = await validator.ValidateAsync(request, CancellationToken.None);

        Assert.Equal(TradeValidationStatus.Fail, result.ValidationStatus);
        Assert.Equal("BLOCKED_SYMBOL", result.BreachCode);
    }

    private static ComplianceValidationRequestDto CreateRequest(
        decimal quantity = 100,
        decimal? limitPrice = 100_000m,
        string symbol = "FPT")
    {
        return new ComplianceValidationRequestDto(
            PortfolioId: Guid.NewGuid(),
            FundId: "SFMS-GROWTH",
            Symbol: symbol,
            Side: TradeOrderSide.Buy,
            Quantity: quantity,
            OrderType: TradeOrderType.Limit,
            LimitPrice: limitPrice,
            CurrentPositionQuantity: null,
            CurrentPositionAvgCost: null,
            Actor: "admin@test");
    }
}
