using TradingService.Api.Contracts;

namespace TradingService.Api.Repositories;

internal interface ITradingRepository
{
    Task<PortfolioDto> CreatePortfolioAsync(CreatePortfolioRequest request, CancellationToken ct);
    Task<IReadOnlyList<PortfolioDto>> GetPortfoliosAsync(string? fundId, CancellationToken ct);

    Task<OrderDto> CreateOrderAsync(CreateOrderRequest request, string actor, CancellationToken ct);
    Task<IReadOnlyList<OrderDto>> GetOrdersAsync(OrderQuery query, CancellationToken ct);
    Task<OrderDto?> GetOrderAsync(Guid orderId, CancellationToken ct);
    Task<OrderDto?> SubmitOrderAsync(Guid orderId, string actor, CancellationToken ct);
    Task<OrderDto?> ApproveOrderAsync(Guid orderId, string actor, CancellationToken ct);
    Task<OrderDto?> RejectOrderAsync(Guid orderId, string actor, string? reason, CancellationToken ct);
    Task<OrderDto?> CancelOrderAsync(Guid orderId, string actor, string? reason, CancellationToken ct);
    Task<ExecutionDto?> RecordExecutionAsync(Guid orderId, RecordExecutionRequest request, string actor, CancellationToken ct);
    Task<IReadOnlyList<ExecutionDto>> GetExecutionsAsync(Guid orderId, CancellationToken ct);
    Task<IReadOnlyList<PositionDto>> GetPositionsAsync(Guid portfolioId, CancellationToken ct);

    Task<IReadOnlyList<OrderStatusHistoryDto>> GetOrderHistoryAsync(Guid orderId, CancellationToken ct);

    // Portfolio Analytics
    Task<PortfolioAnalyticsResponseDto> GetPortfolioAnalyticsAsync(PortfolioAnalyticsRequestDto request, CancellationToken ct);
    Task<PortfolioSnapshotDto> CreatePortfolioSnapshotAsync(CreateSnapshotRequestDto request, CancellationToken ct);
    Task<IReadOnlyList<PortfolioSnapshotDto>> GetPortfolioSnapshotsAsync(SnapshotQueryDto query, CancellationToken ct);
}

