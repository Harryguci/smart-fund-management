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
    Task<CashBalanceDto?> GetCashBalanceAsync(Guid portfolioId, CancellationToken ct);
    Task<IReadOnlyList<PortfolioMoneyFlowDto>> GetPortfolioMoneyFlowsAsync(PortfolioMoneyFlowQuery query, CancellationToken ct);
    Task<PortfolioMoneyFlowDto> CreatePortfolioMoneyFlowAsync(Guid portfolioId, CreatePortfolioMoneyFlowRequest request, string actor, CancellationToken ct);
    Task<PortfolioMoneyFlowDto> CreateCertificateSettlementMoneyFlowAsync(
        CreateCertificateSettlementMoneyFlowRequest request,
        string actor,
        CancellationToken ct);

    Task<IReadOnlyList<OrderStatusHistoryDto>> GetOrderHistoryAsync(Guid orderId, CancellationToken ct);

    // Portfolio Analytics
    Task<PortfolioAnalyticsResponseDto> GetPortfolioAnalyticsAsync(PortfolioAnalyticsRequestDto request, CancellationToken ct);
    Task<PortfolioSnapshotDto> CreatePortfolioSnapshotAsync(CreateSnapshotRequestDto request, CancellationToken ct);
    Task<IReadOnlyList<PortfolioSnapshotDto>> GetPortfolioSnapshotsAsync(SnapshotQueryDto query, CancellationToken ct);

    // Asset Allocation Planning
    Task<AllocationPlanDto> CreateAllocationPlanAsync(CreateAllocationPlanRequest request, string actor, CancellationToken ct);
    Task<AllocationPlanDto?> GetAllocationPlanAsync(Guid planId, CancellationToken ct);
    Task<AllocationPlanDto?> UpdateAllocationPlanAsync(Guid planId, UpdateAllocationPlanRequest request, CancellationToken ct);
    Task<bool> DeleteAllocationPlanAsync(Guid planId, CancellationToken ct);
    Task<IReadOnlyList<AllocationPlanDto>> GetAllocationPlansAsync(AllocationPlanQuery query, CancellationToken ct);

    Task<AllocationTargetDto> AddAllocationTargetAsync(Guid planId, AddAllocationTargetRequest request, CancellationToken ct);
    Task<AllocationTargetDto?> UpdateAllocationTargetAsync(Guid targetId, UpdateAllocationTargetRequest request, CancellationToken ct);
    Task<bool> DeleteAllocationTargetAsync(Guid targetId, CancellationToken ct);
    Task<IReadOnlyList<AllocationTargetDto>> GetAllocationTargetsAsync(Guid planId, CancellationToken ct);

    Task<AllocationAnalysisDto> RunAllocationAnalysisAsync(Guid planId, RunAllocationAnalysisRequest request, CancellationToken ct);
    Task<AllocationAnalysisDto?> GetAllocationAnalysisAsync(Guid analysisId, CancellationToken ct);
    Task<IReadOnlyList<AllocationAnalysisDto>> GetAllocationAnalysesAsync(AllocationAnalysisQuery query, CancellationToken ct);

    // Fund Certificate Management
    Task<CertificateTypeDto> CreateCertificateTypeAsync(CreateCertificateTypeRequest request, CancellationToken ct);
    Task<CertificateTypeDto?> GetCertificateTypeAsync(Guid typeId, CancellationToken ct);
    Task<CertificateTypeDto?> UpdateCertificateTypeAsync(Guid typeId, UpdateCertificateTypeRequest request, CancellationToken ct);
    Task<IReadOnlyList<CertificateTypeDto>> GetCertificateTypesAsync(CertificateTypeQuery query, CancellationToken ct);

    Task<CertificateBalanceDto?> GetCertificateBalanceAsync(Guid portfolioId, Guid certificateTypeId, CancellationToken ct);
    Task<IReadOnlyList<CertificateBalanceDto>> GetCertificateBalancesByPortfolioAsync(Guid portfolioId, CancellationToken ct);
    Task<CertificateBalanceDto?> AdjustCertificateBalanceAsync(Guid portfolioId, Guid certificateTypeId, AdjustCertificateBalanceRequest request, string actor, CancellationToken ct);

    Task<CertificateTransferDto> CreateCertificateTransferAsync(CreateCertificateTransferRequest request, string actor, CancellationToken ct);
    Task<CertificateTransferDto?> GetCertificateTransferAsync(Guid transferId, CancellationToken ct);
    Task<CertificateTransferDto?> UpdateCertificateTransferAsync(Guid transferId, UpdateCertificateTransferRequest request, CancellationToken ct);
    Task<CertificateTransferDto?> SubmitCertificateTransferAsync(Guid transferId, string actor, SubmitTransferRequest request, CancellationToken ct);
    Task<CertificateTransferDto?> ApproveCertificateTransferAsync(Guid transferId, string actor, ApproveTransferRequest request, CancellationToken ct);
    Task<CertificateTransferDto?> RejectCertificateTransferAsync(Guid transferId, string actor, RejectTransferRequest request, CancellationToken ct);
    Task<CertificateTransferDto?> SettleCertificateTransferAsync(Guid transferId, string actor, SettleTransferRequest request, CancellationToken ct);
    Task<CertificateTransferDto?> CancelCertificateTransferAsync(Guid transferId, string actor, CancelTransferRequest request, CancellationToken ct);
    Task<IReadOnlyList<CertificateTransferDto>> GetCertificateTransfersAsync(CertificateTransferQuery query, CancellationToken ct);
    Task<IReadOnlyList<TransferStatusHistoryDto>> GetCertificateTransferHistoryAsync(Guid transferId, CancellationToken ct);

    // Venue Management
    Task<VenueDto> CreateVenueAsync(CreateVenueRequest request, string? actor, CancellationToken ct);
    Task<VenueDto?> GetVenueAsync(Guid venueId, CancellationToken ct);
    Task<VenueDto?> UpdateVenueAsync(Guid venueId, UpdateVenueRequest request, CancellationToken ct);
    Task<bool> DeleteVenueAsync(Guid venueId, CancellationToken ct);
    Task<IReadOnlyList<VenueDto>> GetVenuesAsync(VenueQuery query, CancellationToken ct);
    Task<VenueConnectionStatusDto?> GetVenueConnectionStatusAsync(Guid venueId, CancellationToken ct);
    Task<TestVenueConnectionResponse> TestVenueConnectionAsync(Guid venueId, TestVenueConnectionRequest request, CancellationToken ct);
    Task<VenueDto?> UpdateVenueConnectionStatusAsync(Guid venueId, ConnectionStatus connectionStatus, string? errorMessage, CancellationToken ct);

    // External Order Mapping
    Task<ExternalOrderMappingDto> CreateExternalOrderMappingAsync(CreateExternalOrderMappingRequest request, CancellationToken ct);
    Task<ExternalOrderMappingDto?> GetExternalOrderMappingAsync(Guid mappingId, CancellationToken ct);
    Task<ExternalOrderMappingDto?> GetExternalOrderMappingByExternalIdAsync(Guid venueId, string externalOrderId, CancellationToken ct);
    Task<ExternalOrderMappingDto?> UpdateExternalOrderMappingAsync(Guid mappingId, UpdateExternalOrderMappingRequest request, CancellationToken ct);
    Task<bool> DeleteExternalOrderMappingAsync(Guid mappingId, CancellationToken ct);
    Task<IReadOnlyList<ExternalOrderMappingDto>> GetExternalOrderMappingsAsync(ExternalOrderMappingQuery query, CancellationToken ct);
    Task<SyncExternalOrderStatusResponse> SyncExternalOrderStatusAsync(Guid mappingId, SyncExternalOrderStatusRequest request, CancellationToken ct);
    Task<BatchSyncExternalOrdersResponse> BatchSyncExternalOrdersAsync(BatchSyncExternalOrdersRequest request, CancellationToken ct);

    // Order Status Updates
    Task<OrderStatusUpdateDto> CreateOrderStatusUpdateAsync(CreateOrderStatusUpdateRequest request, CancellationToken ct);
    Task<OrderStatusUpdateDto?> GetOrderStatusUpdateAsync(Guid updateId, CancellationToken ct);
    Task<IReadOnlyList<OrderStatusUpdateDto>> GetOrderStatusUpdatesAsync(OrderStatusUpdateQuery query, CancellationToken ct);
    Task<ProcessOrderStatusUpdateResponse> ProcessOrderStatusUpdateAsync(Guid updateId, ProcessOrderStatusUpdateRequest request, CancellationToken ct);
    Task<IReadOnlyList<OrderStatusUpdateDto>> GetPendingOrderStatusUpdatesAsync(CancellationToken ct);

    // Venue Adapters
    Task<VenueAdapterDto> CreateVenueAdapterAsync(CreateVenueAdapterRequest request, CancellationToken ct);
    Task<VenueAdapterDto?> GetVenueAdapterAsync(Guid adapterId, CancellationToken ct);
    Task<VenueAdapterDto?> UpdateVenueAdapterAsync(Guid adapterId, UpdateVenueAdapterRequest request, CancellationToken ct);
    Task<bool> DeleteVenueAdapterAsync(Guid adapterId, CancellationToken ct);
    Task<IReadOnlyList<VenueAdapterDto>> GetVenueAdaptersByVenueAsync(Guid venueId, CancellationToken ct);
    Task<IReadOnlyList<VenueAdapterDto>> GetEnabledVenueAdaptersAsync(CancellationToken ct);

    // Webhook/Integration
    Task<ValidateWebhookResponse> ValidateWebhookAsync(ValidateWebhookRequest request, CancellationToken ct);
    Task<OrderStatusUpdateDto?> ProcessVenueWebhookAsync(VenueWebhookNotification notification, CancellationToken ct);

    // Phase 3.3: Divestment & Asset Liquidation Management
    Task<LiquidationPlanDto> CreateLiquidationPlanAsync(CreateLiquidationPlanRequest request, string actor, CancellationToken ct);
    Task<LiquidationPlanDto?> GetLiquidationPlanAsync(Guid planId, CancellationToken ct);
    Task<LiquidationPlanDto?> UpdateLiquidationPlanAsync(Guid planId, UpdateLiquidationPlanRequest request, CancellationToken ct);
    Task<bool> DeleteLiquidationPlanAsync(Guid planId, CancellationToken ct);
    Task<IReadOnlyList<LiquidationPlanDto>> GetLiquidationPlansAsync(LiquidationPlanQuery query, CancellationToken ct);
    Task<LiquidationPlanDto?> SubmitLiquidationPlanAsync(Guid planId, string actor, SubmitLiquidationPlanRequest request, CancellationToken ct);
    Task<LiquidationPlanDto?> ApproveLiquidationPlanAsync(Guid planId, string actor, ApproveLiquidationPlanRequest request, CancellationToken ct);
    Task<LiquidationPlanDto?> RejectLiquidationPlanAsync(Guid planId, string actor, RejectLiquidationPlanRequest request, CancellationToken ct);
    Task<LiquidationPlanDto?> ExecuteLiquidationPlanAsync(Guid planId, string actor, ExecuteLiquidationPlanRequest request, CancellationToken ct);
    Task<LiquidationPlanDto?> CancelLiquidationPlanAsync(Guid planId, string actor, CancelLiquidationPlanRequest request, CancellationToken ct);

    Task<LiquidationTaskDto> CreateLiquidationTaskAsync(Guid planId, string symbol, decimal targetQuantity, decimal? targetPrice, string actor, CancellationToken ct);
    Task<LiquidationTaskDto?> GetLiquidationTaskAsync(Guid taskId, CancellationToken ct);
    Task<LiquidationTaskDto?> UpdateLiquidationTaskAsync(Guid taskId, UpdateLiquidationTaskRequest request, CancellationToken ct);
    Task<IReadOnlyList<LiquidationTaskDto>> GetLiquidationTasksAsync(Guid planId, CancellationToken ct);
    Task<IReadOnlyList<LiquidationTaskDto>> GetLiquidationTasksByStatusAsync(Guid planId, LiquidationTaskStatus status, CancellationToken ct);

    Task<AssignTaxLotsResponse> AssignTaxLotsAsync(AssignTaxLotsRequest request, string actor, CancellationToken ct);
    Task<IReadOnlyList<TaxLotDto>> GetTaxLotsAsync(TaxLotQuery query, CancellationToken ct);
    Task<TaxLotDto> CreateTaxLotAsync(Guid portfolioId, CreateTaxLotRequest request, string actor, CancellationToken ct);
    Task<TaxLotDto?> UpdateTaxLotAsync(Guid lotId, UpdateTaxLotRequest request, CancellationToken ct);
    Task<IReadOnlyList<TaxLotAssignmentDto>> GetTaxLotAssignmentsAsync(Guid taskId, CancellationToken ct);
    Task<bool> ReleaseTaxLotAssignmentAsync(Guid assignmentId, string releaseReason, string actor, CancellationToken ct);

    Task<BulkOrderBatchDto> CreateBulkOrdersAsync(CreateBulkOrdersRequest request, string actor, CancellationToken ct);
    Task<BulkOrderBatchDto?> GetBulkOrderBatchAsync(Guid batchId, CancellationToken ct);
    Task<LiquidationProgressDto> GetLiquidationProgressAsync(Guid planId, CancellationToken ct);

    // Tax lot strategy info
    Task<IReadOnlyList<TaxLotSelectionStrategy>> GetAvailableTaxLotStrategiesAsync(CancellationToken ct);

    // Phase 3: Rebalancing Engine
    Task<RebalanceRunDto> CreateRebalanceRunAsync(CreateRebalanceRunRequest request, string actor, CancellationToken ct);
    Task<RebalanceRunDto?> GetRebalanceRunAsync(Guid runId, CancellationToken ct);
    Task<IReadOnlyList<RebalanceRunDto>> GetRebalanceRunsAsync(RebalanceRunQuery query, CancellationToken ct);
    Task<RebalanceRunDto?> UpdateRebalanceRunStatusAsync(Guid runId, string newStatus, CancellationToken ct);
    Task<RebalanceRunDto?> ApproveRebalanceRunAsync(Guid runId, string actor, ApproveRebalanceRunRequest request, CancellationToken ct);
    Task<RebalanceRunDto?> ExecuteRebalanceRunAsync(Guid runId, string actor, ExecuteRebalanceRunRequest request, CancellationToken ct);
    Task<RebalanceRunDto?> CancelRebalanceRunAsync(Guid runId, string actor, CancelRebalanceRunRequest request, CancellationToken ct);

    Task<RebalanceOrderDto> CreateRebalanceOrderAsync(Guid runId, RebalanceOrderDto order, CancellationToken ct);
    Task<IReadOnlyList<RebalanceOrderDto>> GetRebalanceOrdersAsync(Guid runId, CancellationToken ct);
    Task<RebalanceOrderDto?> UpdateRebalanceOrderAsync(Guid orderId, UpdateRebalanceOrderRequest request, CancellationToken ct);
    Task<RebalanceOrderDto?> UpdateRebalanceOrderExecutionAsync(Guid orderId, Guid executedOrderId, CancellationToken ct);

    Task<RebalanceThresholdDto> CreateRebalanceThresholdAsync(CreateRebalanceThresholdRequest request, CancellationToken ct);
    Task<RebalanceThresholdDto?> GetRebalanceThresholdAsync(Guid thresholdId, CancellationToken ct);
    Task<IReadOnlyList<RebalanceThresholdDto>> GetRebalanceThresholdsAsync(RebalanceThresholdQuery query, CancellationToken ct);
    Task<RebalanceThresholdDto?> UpdateRebalanceThresholdAsync(Guid thresholdId, UpdateRebalanceThresholdRequest request, CancellationToken ct);
    Task<bool> DeleteRebalanceThresholdAsync(Guid thresholdId, CancellationToken ct);

    Task<RebalanceScheduleDto> CreateRebalanceScheduleAsync(CreateRebalanceScheduleRequest request, CancellationToken ct);
    Task<RebalanceScheduleDto?> GetRebalanceScheduleAsync(Guid scheduleId, CancellationToken ct);
    Task<IReadOnlyList<RebalanceScheduleDto>> GetRebalanceSchedulesAsync(RebalanceScheduleQuery query, CancellationToken ct);
    Task<RebalanceScheduleDto?> UpdateRebalanceScheduleAsync(Guid scheduleId, UpdateRebalanceScheduleRequest request, CancellationToken ct);
    Task<bool> DeleteRebalanceScheduleAsync(Guid scheduleId, CancellationToken ct);

    Task<RebalanceSummaryDto> GetRebalanceSummaryAsync(Guid runId, CancellationToken ct);
    Task<WhatIfRebalanceResultDto> WhatIfRebalanceAsync(WhatIfRebalanceRequest request, CancellationToken ct);

    // ====================================================================
    // Phase 4: Enhanced Order Types & Settlement
    // ====================================================================

    // Phase 4: Order Amendments
    Task<AmendmentDto?> AmendOrderAsync(Guid orderId, AmendOrderRequest request, string actor, CancellationToken ct);
    Task<IReadOnlyList<AmendmentDto>> GetAmendmentsAsync(Guid orderId, CancellationToken ct);

    // Phase 4: Commission Tracking
    Task<OrderCommissionDto> AddCommissionAsync(Guid orderId, AddCommissionRequest request, CancellationToken ct);
    Task<IReadOnlyList<OrderCommissionDto>> GetCommissionsAsync(Guid orderId, CancellationToken ct);

    // Phase 4: Settlement Batches
    Task<SettlementBatchDto> CreateSettlementBatchAsync(CreateSettlementBatchRequest request, string? actor, CancellationToken ct);
    Task<SettlementBatchDto?> GetSettlementBatchAsync(Guid batchId, CancellationToken ct);
    Task<IReadOnlyList<SettlementBatchDto>> GetSettlementBatchesAsync(CancellationToken ct);
    Task<SettlementBatchItemDto> AddSettlementBatchItemAsync(Guid batchId, AddSettlementItemRequest request, CancellationToken ct);
    Task<IReadOnlyList<SettlementBatchItemDto>> GetSettlementBatchItemsAsync(Guid batchId, CancellationToken ct);
    Task<SettlementBatchItemDto?> UpdateSettlementBatchItemStatusAsync(Guid itemId, UpdateSettlementItemStatusRequest request, string? actor, CancellationToken ct);
    Task<SettlementBatchDto?> UpdateSettlementBatchStatusAsync(Guid batchId, UpdateSettlementBatchStatusRequest request, string? actor, CancellationToken ct);

    // Phase 4: Time-in-Force Order Cleanup
    Task<int> CancelUnfilledOrdersByTimeInForceAsync(string actor, CancellationToken ct);

    // Phase 4: Settlement Date Tracking
    Task<IReadOnlyList<OrderDto>> GetUnsettledOrdersAsync(CancellationToken ct);

}

