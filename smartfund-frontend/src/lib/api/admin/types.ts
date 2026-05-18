export type FundSummary = {
  fundId: string;
  name: string;
  currency: string;
  nav: number;
  navDate: string;
  aum: number;
  aumChange1d?: number;
  cashPercentage?: number;
  investorCount?: number;
  status: "active" | "closed" | "pending";
};

export type DashboardChartDataPoint = {
  date: string;
  totalAum: number;
};

export type FundDetails = FundSummary & {
  isDeleted: boolean;
  createdAtUtc: string;
  createdBy?: string | null;
  updatedAtUtc?: string | null;
  updatedBy?: string | null;
  deletedAtUtc?: string | null;
  deletedBy?: string | null;
};

export type CreateFundRequest = {
  fundId: string;
  name: string;
  currency: string;
  nav?: number;
  navDate?: string;
  aum?: number;
  aumChange1d?: number;
  cashPercentage?: number;
  investorCount?: number;
  status?: "active" | "closed" | "pending";
};

export type UpdateFundRequest = {
  name?: string;
  currency?: string;
  nav?: number;
  navDate?: string;
  aum?: number;
  aumChange1d?: number;
  cashPercentage?: number;
  investorCount?: number;
  status?: "active" | "closed" | "pending";
};

export type FundFlowsFilters = {
  fromDate?: string;
  toDate?: string;
  fundId?: string;
  transactionType?: "subscription" | "redemption";
  channel?: string;
};

export type FundFlowEntry = {
  id: string;
  fundId: string;
  fundName: string;
  type: "subscription" | "redemption";
  amount: number;
  currency: string;
  investorName?: string;
  channel?: string;
  createdAt: string;
};

export type NetFlowsOverview = {
  asOfDate: string;
  todayNetFlow: number;
  last7DaysNetFlow: number;
  totalSubscriptionsToday: number;
  totalRedemptionsToday: number;
};

export type ComplianceBreachStatus =
  | "open"
  | "investigating"
  | "approved"
  | "rejected"
  | "closed";

export type ComplianceSeverity = "low" | "medium" | "high" | "critical";

export type ComplianceBreach = {
  id: string;
  fundId: string;
  fundName: string;
  ruleCode: string;
  ruleDescription: string;
  severity: ComplianceSeverity;
  status: ComplianceBreachStatus;
  openedAt: string;
  lastUpdatedAt: string;
  metricName: string;
  metricValue: number;
  limitValue: number;
  currency?: string;
};

export type ComplianceBreachFilters = {
  status?: ComplianceBreachStatus;
  severity?: ComplianceSeverity;
  fundId?: string;
  ruleCode?: string;
};

export type ComplianceActionType = "approve" | "reject" | "investigating";

export type ComplianceActionRequest = {
  action: ComplianceActionType;
  comment: string;
};

export type AuditEntityType =
  | "fund"
  | "investor"
  | "transaction"
  | "compliance"
  | "system";

export type AuditEntry = {
  id: string;
  timestamp: string;
  userId: string;
  userName?: string;
  action: string;
  entityType: AuditEntityType;
  entityId: string;
  entityDisplay?: string;
  details?: string;
  result?: string;
};

export type AuditStreamFilters = {
  fromDate?: string;
  toDate?: string;
  userId?: string;
  action?: string;
  entityType?: AuditEntityType;
  entityId?: string;
};

export type CreateAuditEntryRequest = {
  userId: string;
  userName?: string;
  action: string;
  entityType: AuditEntityType;
  entityId: string;
  entityDisplay?: string;
  details?: string;
  result?: string;
  timestamp?: string;
};

export type FundRagDocument = {
  documentId: string;
  title: string;
  uploadedAt: string;
  docType: string;
  status: "processing" | "ready" | "failed";
  errorMessage?: string | null;
};

export type FundRagSource = {
  documentId: string;
  title: string;
  page: number;
  snippet: string;
  score?: number;
  chunkId?: string;
  sourceType?: "document" | "web";
  url?: string | null;
  displayUrl?: string | null;
  publishedAt?: string | null;
};

export type FundRagQueryContext = {
  portfolioId?: string;
  symbols?: string[];
  asOf?: string;
  view?: "holdings" | "risk" | "flows";
  useWebSearch?: boolean;
  webSearchQuery?: string;
  webSearchFreshness?: string;
  webSearchMaxResults?: number;
  fundName?: string;
};

export type ChatMessageRole = "user" | "assistant";

export type ChatMessage = {
  id: string;
  role: ChatMessageRole;
  content: string;
  timestamp: string;
  sources?: FundRagSource[];
  confidence?: number;
  latencyMs?: number;
  disclaimer?: string;
  conversationId?: string;
};

export type ChatConversation = {
  id: string;
  title: string;
  messages: ChatMessage[];
  createdAt: string;
  updatedAt: string;
};

export type FundRagAnswer = {
  answer: string;
  confidence: number;
  conversationId?: string;
  latencyMs?: number;
  disclaimer?: string;
  sources: FundRagSource[];
};

export type FlowsForecastPoint = {
  timestamp: string;
  expectedNetFlow: number;
  p10: number;
  p90: number;
};

export type FlowsForecastResponse = {
  fundId: string;
  horizonDays: number;
  points: FlowsForecastPoint[];
};

export type LiquidityAlert = {
  id: string;
  level: "info" | "warning" | "critical";
  title: string;
  description: string;
  createdAt: string;
};

export type LiquidityAlertResponse = {
  alerts: LiquidityAlert[];
};

export type TradingPortfolio = {
  portfolioId: string;
  fundId: string;
  name: string;
  baseCurrency: string;
  status: string;
  createdAt: string;
  updatedAt: string;
};

export type TradingOrderSide = "Buy" | "Sell";
export type TradingOrderType =
  | "Market"
  | "Limit"
  | "Stop"
  | "StopLimit"
  | "TrailingStop";
export type TradingOrderStatus =
  | "Draft"
  | "Submitted"
  | "Approved"
  | "Rejected"
  | "PartiallyExecuted"
  | "Completed"
  | "Cancelled";

// Phase 4: Time-in-Force
export type TimeInForce = "Day" | "GTC" | "IOC" | "FOK";

// Phase 5: Asset Class Support
export type AssetClass = "Stock" | "Bond" | "Cash" | "ETF" | "RealEstate" | "Other";
export type PortfolioMoneyFlowType =
  | "CapitalContribution"
  | "CapitalWithdrawal"
  | "TradeBuy"
  | "TradeSell";

// Phase 4: Amendment Type
export type AmendmentType =
  | "Quantity"
  | "LimitPrice"
  | "StopPrice"
  | "TIF"
  | "TrailingStop";

// Phase 4: Commission Type
export type CommissionType = "Broker" | "Exchange" | "Tax" | "Fee";

// Phase 4: Settlement Types
export type SettlementBatchType = "DailyNetting" | "TradeForTrade";
export type SettlementBatchStatus =
  | "Pending"
  | "Settled"
  | "Failed"
  | "PartiallySettled";
export type SettlementDirection = "Receive" | "Pay";

export type TradingOrder = {
  orderId: string;
  portfolioId: string;
  side: TradingOrderSide;
  symbol: string;
  assetClass: AssetClass;
  orderType: TradingOrderType;
  quantity: number;
  limitPrice?: number | null;
  status: TradingOrderStatus;
  notes?: string | null;
  executedQuantity: number;
  executedNotional: number;
  createdBy: string;
  createdAt: string;
  submittedBy?: string | null;
  submittedAt?: string | null;
  approvedBy?: string | null;
  approvedAt?: string | null;
  cancelledBy?: string | null;
  cancelledAt?: string | null;
  cancelReason?: string | null;
  // Phase 4: Enhanced Order Types
  timeInForce?: string | null;
  stopPrice?: number | null;
  trailingStopPercent?: number | null;
  stopTriggered?: boolean;
  stopTriggeredAt?: string | null;
  originalOrderType?: string | null;
  settlementDate?: string | null;
  commissionAmount?: number | null;
  commissionCurrency?: string | null;
  parentOrderId?: string | null;
  triggeredByStopOrderId?: string | null;
  updatedAt: string;
};

// Phase 4: Amendment DTO
export type AmendmentDto = {
  amendmentId: string;
  orderId: string;
  amendmentType: AmendmentType;
  oldQuantity?: number | null;
  newQuantity?: number | null;
  oldLimitPrice?: number | null;
  newLimitPrice?: number | null;
  oldStopPrice?: number | null;
  newStopPrice?: number | null;
  oldTimeInForce?: string | null;
  newTimeInForce?: string | null;
  oldTrailingStopPercent?: number | null;
  newTrailingStopPercent?: number | null;
  reason?: string | null;
  changedBy: string;
  changedAt: string;
};

// Phase 4: Commission DTO
export type OrderCommissionDto = {
  commissionId: string;
  orderId: string;
  executionId?: string | null;
  commissionType: CommissionType;
  amount: number;
  currency: string;
  description?: string | null;
  createdAt: string;
};

// Phase 4: Settlement Batch DTO
export type SettlementBatchDto = {
  batchId: string;
  batchType: SettlementBatchType;
  settlementDate: string;
  status: SettlementBatchStatus;
  currency: string;
  totalSettlementAmount: number;
  totalItems: number;
  settledItems: number;
  failedItems: number;
  notes?: string | null;
  createdAt: string;
  settledAt?: string | null;
  processedBy?: string | null;
  updatedAt: string;
};

// Phase 4: Settlement Batch Item DTO
export type SettlementBatchItemDto = {
  itemId: string;
  batchId: string;
  orderId: string;
  settlementAmount: number;
  currency: string;
  direction: SettlementDirection;
  status: string;
  failureReason?: string | null;
  createdAt: string;
  settledAt?: string | null;
};

export type TradingOrderHistoryEntry = {
  id: number;
  orderId: string;
  fromStatus?: TradingOrderStatus | null;
  toStatus: TradingOrderStatus;
  changedBy: string;
  changedAt: string;
  note?: string | null;
};

export type TradingExecution = {
  executionId: string;
  orderId: string;
  executedQty: number;
  executedPrice: number;
  executedAt: string;
  venue?: string | null;
  recordedBy: string;
  createdAt: string;
};

export type TradingPosition = {
  portfolioId: string;
  symbol: string;
  assetClass: AssetClass;
  quantity: number;
  avgCost: number;
  updatedAt: string;
};

export type TradingCashBalance = {
  portfolioId: string;
  currency: string;
  balance: number;
  updatedAt: string;
};

export type TradingMoneyFlow = {
  entryId: string;
  portfolioId: string;
  fundId: string;
  entryType: PortfolioMoneyFlowType;
  direction: "In" | "Out";
  amount: number;
  currency: string;
  occurredAt: string;
  source?: string | null;
  reason?: string | null;
  notes?: string | null;
  sourceOrderId?: string | null;
  sourceExecutionId?: string | null;
  isSystemGenerated: boolean;
  createdBy: string;
  createdAt: string;
};

export type PortfolioValuationPosition = {
  symbol: string;
  quantity: number;
  price: number;
  value: number;
  tsUtc: string;
  ageSeconds: number;
  isStale: boolean;
};

export type PortfolioValuationPreview = {
  portfolioId: string;
  currency: string;
  asOf: string;
  maxQuoteAgeSeconds: number;
  positions: PortfolioValuationPosition[];
  totalValue: number;
  usedStaleQuotes: boolean;
};

// ──────────────────────────────────────────────
// Liquidation Management (Phase 3.3)
// ──────────────────────────────────────────────

export type LiquidationPlanStatus =
  | "Draft"
  | "Submitted"
  | "Approved"
  | "Executing"
  | "Completed"
  | "Cancelled"
  | "Failed"
  | "Rejected";

export type LiquidationTaskStatus =
  | "Pending"
  | "GeneratingOrders"
  | "OrdersCreated"
  | "Executing"
  | "Completed"
  | "Failed"
  | "Cancelled";

export type TaxLotSelectionStrategy =
  | "FIFO"
  | "LIFO"
  | "HighestCost"
  | "SpecificIdentification"
  | "WeightedAverage";

export type LiquidationType =
  | "FullDivestment"
  | "PartialDivestment"
  | "Rebalancing"
  | "ForcedLiquidation";

export type LiquidationPlan = {
  planId: string;
  portfolioId: string;
  portfolioName: string;
  name: string;
  description?: string | null;
  liquidationType: LiquidationType;
  status: LiquidationPlanStatus;
  targetPercentage?: number | null;
  targetAmount?: number | null;
  currency: string;
  targetCompletionDate?: string | null;
  taxLotStrategy: TaxLotSelectionStrategy;
  allowPartialExecution: boolean;
  complianceStatus?: string | null;
  complianceNotes?: string | null;
  totalTasks: number;
  completedTasks: number;
  totalTargetValue?: number | null;
  executedValue: number;
  progressPercentage: number;
  createdBy: string;
  createdAt: string;
  submittedBy?: string | null;
  submittedAt?: string | null;
  approvedBy?: string | null;
  approvedAt?: string | null;
  executedBy?: string | null;
  executedAt?: string | null;
  cancelledBy?: string | null;
  cancelledAt?: string | null;
  cancelReason?: string | null;
  updatedAt: string;
  notes?: string | null;
};

export type LiquidationTask = {
  taskId: string;
  planId: string;
  symbol: string;
  targetQuantity: number;
  executedQuantity: number;
  targetPrice?: number | null;
  status: LiquidationTaskStatus;
  orderBatchId?: string | null;
  generatedOrderCount: number;
  completedOrderCount: number;
  averageExecutionPrice?: number | null;
  startedAt?: string | null;
  completedAt?: string | null;
  errorMessage?: string | null;
  retryCount: number;
  createdAt: string;
  updatedAt: string;
  notes?: string | null;
};

export type TaxLot = {
  lotId: string;
  portfolioId: string;
  symbol: string;
  quantity: number;
  availableQuantity: number;
  reservedQuantity: number;
  costBasis: number;
  costPerUnit: number;
  purchaseDate: string;
  settlementDate: string;
  holdingDays: number;
  sourceExecutionId?: string | null;
  isActive: boolean;
  createdAt: string;
  updatedAt: string;
  notes?: string | null;
};

export type TaxLotAssignment = {
  assignmentId: string;
  lotId: string;
  taskId?: string | null;
  orderId?: string | null;
  assignedQuantity: number;
  assignedAt: string;
  assignedBy: string;
  isReleased: boolean;
  releasedAt?: string | null;
  releaseReason?: string | null;
};

export type BulkOrderBatch = {
  batchId: string;
  planId: string;
  totalOrders: number;
  createdOrders: number;
  failedOrders: number;
  totalQuantity: number;
  estimatedProceeds?: number | null;
  status: string;
  createdAt: string;
  completedAt?: string | null;
  createdBy: string;
};

export type LiquidationProgress = {
  planId: string;
  totalTasks: number;
  completedTasks: number;
  pendingTasks: number;
  failedTasks: number;
  totalTargetValue?: number | null;
  executedValue: number;
  progressPercentage: number;
  estimatedCompletionTime?: string | null;
  lastUpdated: string;
};

export type TaxLotStrategyInfo = {
  strategy: TaxLotSelectionStrategy;
  displayName: string;
  description: string;
};

// ── Request types ──────────────────────────────

export type LiquidationPlanFilters = {
  portfolioId?: string;
  status?: LiquidationPlanStatus;
  liquidationType?: LiquidationType;
  createdBy?: string;
  fromDate?: string;
  toDate?: string;
  page?: number;
  pageSize?: number;
};

export type TaxLotFilters = {
  portfolioId: string;
  symbol?: string;
  isActive?: boolean;
  hasAvailableQuantity?: boolean;
  page?: number;
  pageSize?: number;
};

export type CreateLiquidationPlanRequest = {
  portfolioId: string;
  name: string;
  description?: string | null;
  liquidationType: LiquidationType;
  targetPercentage?: number | null;
  targetAmount?: number | null;
  targetCompletionDate?: string | null;
  currency?: string;
  taxLotStrategy?: TaxLotSelectionStrategy;
  allowPartialExecution?: boolean;
  notes?: string | null;
};

export type UpdateLiquidationPlanRequest = {
  name?: string | null;
  description?: string | null;
  targetPercentage?: number | null;
  targetAmount?: number | null;
  targetCompletionDate?: string | null;
  taxLotStrategy?: TaxLotSelectionStrategy | null;
  allowPartialExecution?: boolean | null;
  notes?: string | null;
};

export type SubmitLiquidationPlanRequest = {
  notes?: string | null;
};

export type ApproveLiquidationPlanRequest = {
  notes?: string | null;
};

export type RejectLiquidationPlanRequest = {
  reason: string;
};

export type ExecuteLiquidationPlanRequest = {
  executeImmediately?: boolean;
  notes?: string | null;
};

export type CancelLiquidationPlanRequest = {
  reason: string;
};

export type CreateTaxLotRequest = {
  symbol: string;
  quantity: number;
  costBasis: number;
  costPerUnit: number;
  purchaseDate: string;
  settlementDate?: string | null;
  sourceExecutionId?: string | null;
  notes?: string | null;
};

export type UpdateTaxLotRequest = {
  quantity?: number | null;
  costBasis?: number | null;
  costPerUnit?: number | null;
  purchaseDate?: string | null;
  settlementDate?: string | null;
  isActive?: boolean | null;
  availableQuantity?: number | null;
  notes?: string | null;
};

export type AssignTaxLotsRequest = {
  planId: string;
  symbol: string;
  quantity: number;
  strategy?: TaxLotSelectionStrategy;
  dryRun?: boolean;
};

export type AssignTaxLotsResponse = {
  success: boolean;
  planId: string;
  symbol: string;
  requestedQuantity: number;
  assignedQuantity: number;
  assignedLotCount: number;
  message: string;
  assignments: TaxLotAssignment[];
  assignedAt: string;
};

export type CreateBulkOrdersRequest = {
  planId: string;
  taskIds: string[];
  orderSizeLimit?: number | null;
  venueId?: string | null;
  dryRun?: boolean;
};

export type RetryLiquidationTaskRequest = {
  notes?: string | null;
};

export type CancelLiquidationTaskRequest = {
  reason: string;
};

export type UpdateLiquidationTaskRequest = {
  targetQuantity?: number | null;
  targetPrice?: number | null;
  notes?: string | null;
};

export type {
  NavReportArtifact,
  NavReportArtifactFormat,
  NavReportDetail,
  NavReportPreviewResponse,
  NavReportsListResponse,
  NavReportSpreadsheetPreview,
  NavReportSummary,
} from "@/lib/api/nav-reports-types";
