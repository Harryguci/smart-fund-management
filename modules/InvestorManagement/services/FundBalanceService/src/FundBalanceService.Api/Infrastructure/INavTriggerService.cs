namespace FundBalanceService.Api.Infrastructure;

/// <summary>
/// Triggers NAV calculation via AccountingService HTTP API.
/// </summary>
public interface INavTriggerService
{
    /// <summary>
    /// Triggers a NAV calculation for the specified fund on the given trading date.
    /// Returns true if the trigger was accepted (AccountingService responded 2xx).
    /// </summary>
    Task<bool> TriggerNavCalculationAsync(
        string fundId,
        DateTime tradingDate,
        CancellationToken cancellationToken);
}
