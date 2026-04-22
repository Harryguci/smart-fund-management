using System.Text.Json.Serialization;
using TradingService.Api.Contracts;

namespace TradingService.Api.Infrastructure;

/// <summary>
/// Service for selecting tax lots based on different strategies.
/// Implements FIFO, LIFO, Highest Cost, Specific Identification, and Weighted Average strategies.
/// </summary>
internal sealed class TaxLotSelectionService
{
    /// <summary>
    /// Select tax lots for liquidation based on the specified strategy.
    /// </summary>
    /// <param name="availableLots">Available tax lots for the symbol</param>
    /// <param name="requestedQuantity">Quantity to liquidate</param>
    /// <param name="strategy">Selection strategy to use</param>
    /// <param name="specificLotIds">Optional specific lot IDs for Specific Identification strategy</param>
    /// <returns>List of selected tax lots with assigned quantities</returns>
    public IReadOnlyList<TaxLotSelectionResult> SelectTaxLots(
        IReadOnlyList<TaxLotDto> availableLots,
        decimal requestedQuantity,
        TaxLotSelectionStrategy strategy,
        IReadOnlyList<Guid>? specificLotIds = null)
    {
        if (availableLots.Count == 0)
        {
            return Array.Empty<TaxLotSelectionResult>();
        }

        // Filter to only active lots with available quantity
        var eligibleLots = availableLots
            .Where(lot => lot.IsActive && lot.AvailableQuantity > 0)
            .ToList();

        if (eligibleLots.Count == 0)
        {
            return Array.Empty<TaxLotSelectionResult>();
        }

        return strategy switch
        {
            TaxLotSelectionStrategy.FIFO => SelectByFIFO(eligibleLots, requestedQuantity),
            TaxLotSelectionStrategy.LIFO => SelectByLIFO(eligibleLots, requestedQuantity),
            TaxLotSelectionStrategy.HighestCost => SelectByHighestCost(eligibleLots, requestedQuantity),
            TaxLotSelectionStrategy.SpecificIdentification => SelectBySpecificIdentification(eligibleLots, requestedQuantity, specificLotIds),
            TaxLotSelectionStrategy.WeightedAverage => SelectByWeightedAverage(eligibleLots, requestedQuantity),
            _ => SelectByFIFO(eligibleLots, requestedQuantity) // Default to FIFO
        };
    }

    /// <summary>
    /// First-In, First-Out: Select oldest lots first (by purchase date).
    /// </summary>
    private IReadOnlyList<TaxLotSelectionResult> SelectByFIFO(
        List<TaxLotDto> eligibleLots,
        decimal requestedQuantity)
    {
        // Sort by purchase date ascending (oldest first)
        var sortedLots = eligibleLots
            .OrderBy(lot => lot.PurchaseDate)
            .ThenBy(lot => lot.SettlementDate)
            .ToList();

        return SelectLotsProRata(sortedLots, requestedQuantity);
    }

    /// <summary>
    /// Last-In, First-Out: Select newest lots first (by purchase date).
    /// </summary>
    private IReadOnlyList<TaxLotSelectionResult> SelectByLIFO(
        List<TaxLotDto> eligibleLots,
        decimal requestedQuantity)
    {
        // Sort by purchase date descending (newest first)
        var sortedLots = eligibleLots
            .OrderByDescending(lot => lot.PurchaseDate)
            .ThenByDescending(lot => lot.SettlementDate)
            .ToList();

        return SelectLotsProRata(sortedLots, requestedQuantity);
    }

    /// <summary>
    /// Highest Cost: Select lots with highest cost per unit first.
    /// </summary>
    private IReadOnlyList<TaxLotSelectionResult> SelectByHighestCost(
        List<TaxLotDto> eligibleLots,
        decimal requestedQuantity)
    {
        // Sort by cost per unit descending (highest cost first)
        var sortedLots = eligibleLots
            .OrderByDescending(lot => lot.CostPerUnit)
            .ThenBy(lot => lot.PurchaseDate) // Tie-breaker: older lots first
            .ToList();

        return SelectLotsProRata(sortedLots, requestedQuantity);
    }

    /// <summary>
    /// Specific Identification: Select specific lots by ID.
    /// </summary>
    private IReadOnlyList<TaxLotSelectionResult> SelectBySpecificIdentification(
        List<TaxLotDto> eligibleLots,
        decimal requestedQuantity,
        IReadOnlyList<Guid>? specificLotIds)
    {
        if (specificLotIds == null || specificLotIds.Count == 0)
        {
            // If no specific lots provided, fall back to FIFO
            return SelectByFIFO(eligibleLots, requestedQuantity);
        }

        // Filter to only specified lots
        var specifiedLots = eligibleLots
            .Where(lot => specificLotIds.Contains(lot.LotId))
            .OrderBy(lot => lot.PurchaseDate) // Sort for consistent selection
            .ToList();

        if (specifiedLots.Count == 0)
        {
            // If specified lots not found, fall back to FIFO
            return SelectByFIFO(eligibleLots, requestedQuantity);
        }

        return SelectLotsProRata(specifiedLots, requestedQuantity);
    }

    /// <summary>
    /// Weighted Average: Allocate proportionally across all lots based on available quantity.
    /// </summary>
    private IReadOnlyList<TaxLotSelectionResult> SelectByWeightedAverage(
        List<TaxLotDto> eligibleLots,
        decimal requestedQuantity)
    {
        var results = new List<TaxLotSelectionResult>();
        var totalAvailable = eligibleLots.Sum(lot => lot.AvailableQuantity);

        if (totalAvailable <= 0)
        {
            return results;
        }

        decimal remainingQuantity = requestedQuantity;

        // First pass: allocate proportionally
        foreach (var lot in eligibleLots)
        {
            if (remainingQuantity <= 0)
            {
                break;
            }

            // Calculate proportional allocation
            var proportion = lot.AvailableQuantity / totalAvailable;
            var allocatedQuantity = Math.Min(
                Math.Round(requestedQuantity * proportion, 6),
                lot.AvailableQuantity);

            // Ensure we don't overallocate
            allocatedQuantity = Math.Min(allocatedQuantity, remainingQuantity);

            if (allocatedQuantity > 0)
            {
                results.Add(new TaxLotSelectionResult(
                    LotId: lot.LotId,
                    AssignedQuantity: allocatedQuantity,
                    CostPerUnit: lot.CostPerUnit,
                    PurchaseDate: lot.PurchaseDate));

                remainingQuantity -= allocatedQuantity;
            }
        }

        // Second pass: if there's still remaining quantity due to rounding,
        // allocate to lots with the highest cost (minimize tax impact)
        if (remainingQuantity > 0)
        {
            var lotsByHighestCost = eligibleLots
                .Where(lot => lot.AvailableQuantity > 0)
                .OrderByDescending(lot => lot.CostPerUnit)
                .ToList();

            foreach (var lot in lotsByHighestCost)
            {
                if (remainingQuantity <= 0)
                {
                    break;
                }

                var alreadyAllocated = results.FirstOrDefault(r => r.LotId == lot.LotId)?.AssignedQuantity ?? 0;
                var available = lot.AvailableQuantity - alreadyAllocated;

                if (available > 0)
                {
                    var allocate = Math.Min(available, remainingQuantity);
                    if (allocate > 0)
                    {
                        var existingResult = results.FirstOrDefault(r => r.LotId == lot.LotId);
                        if (existingResult != null)
                        {
                            // Update existing allocation
                            results.Remove(existingResult);
                            results.Add(new TaxLotSelectionResult(
                                LotId: lot.LotId,
                                AssignedQuantity: existingResult.AssignedQuantity + allocate,
                                CostPerUnit: lot.CostPerUnit,
                                PurchaseDate: lot.PurchaseDate));
                        }
                        else
                        {
                            // Add new allocation
                            results.Add(new TaxLotSelectionResult(
                                LotId: lot.LotId,
                                AssignedQuantity: allocate,
                                CostPerUnit: lot.CostPerUnit,
                                PurchaseDate: lot.PurchaseDate));
                        }

                        remainingQuantity -= allocate;
                    }
                }
            }
        }

        return results;
    }

    /// <summary>
    /// Common method to select lots pro-rata from a sorted list.
    /// </summary>
    private IReadOnlyList<TaxLotSelectionResult> SelectLotsProRata(
        List<TaxLotDto> sortedLots,
        decimal requestedQuantity)
    {
        var results = new List<TaxLotSelectionResult>();
        decimal remainingQuantity = requestedQuantity;

        foreach (var lot in sortedLots)
        {
            if (remainingQuantity <= 0)
            {
                break;
            }

            var available = lot.AvailableQuantity;
            var allocate = Math.Min(available, remainingQuantity);

            if (allocate > 0)
            {
                results.Add(new TaxLotSelectionResult(
                    LotId: lot.LotId,
                    AssignedQuantity: allocate,
                    CostPerUnit: lot.CostPerUnit,
                    PurchaseDate: lot.PurchaseDate));

                remainingQuantity -= allocate;
            }
        }

        return results;
    }

    /// <summary>
    /// Calculate the weighted average cost of selected tax lots.
    /// </summary>
    public decimal CalculateWeightedAverageCost(IReadOnlyList<TaxLotSelectionResult> selectedLots)
    {
        if (selectedLots.Count == 0)
        {
            return 0m;
        }

        var totalCost = selectedLots.Sum(lot => lot.AssignedQuantity * lot.CostPerUnit);
        var totalQuantity = selectedLots.Sum(lot => lot.AssignedQuantity);

        return totalQuantity > 0 ? totalCost / totalQuantity : 0m;
    }

    /// <summary>
    /// Calculate the total cost basis of selected tax lots.
    /// </summary>
    public decimal CalculateTotalCostBasis(IReadOnlyList<TaxLotSelectionResult> selectedLots)
    {
        return selectedLots.Sum(lot => lot.AssignedQuantity * lot.CostPerUnit);
    }

    /// <summary>
    /// Validate if requested quantity can be satisfied with available lots.
    /// </summary>
    public (bool CanSatisfy, decimal AvailableQuantity) ValidateQuantity(
        IReadOnlyList<TaxLotDto> availableLots,
        decimal requestedQuantity)
    {
        var totalAvailable = availableLots
            .Where(lot => lot.IsActive)
            .Sum(lot => lot.AvailableQuantity);

        return (totalAvailable >= requestedQuantity, totalAvailable);
    }
}

/// <summary>
/// Result of tax lot selection.
/// </summary>
public sealed record TaxLotSelectionResult(
    [property: JsonPropertyName("lotId")] Guid LotId,
    [property: JsonPropertyName("assignedQuantity")] decimal AssignedQuantity,
    [property: JsonPropertyName("costPerUnit")] decimal CostPerUnit,
    [property: JsonPropertyName("purchaseDate")] DateTimeOffset PurchaseDate);