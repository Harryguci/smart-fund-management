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

export type ComplianceBreachStatus = "open" | "investigating" | "approved" | "rejected" | "closed";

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

export type AuditEntityType = "fund" | "investor" | "transaction" | "compliance" | "system";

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

export type FundRagDocument = {
  documentId: string;
  title: string;
  uploadedAt: string;
  docType: string;
};

export type FundRagSource = {
  documentId: string;
  title: string;
  page: number;
  snippet: string;
};

export type FundRagAnswer = {
  answer: string;
  confidence: number;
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
export type TradingOrderType = "Market" | "Limit";
export type TradingOrderStatus =
  | "Draft"
  | "Submitted"
  | "Approved"
  | "Rejected"
  | "PartiallyExecuted"
  | "Completed"
  | "Cancelled";

export type TradingOrder = {
  orderId: string;
  portfolioId: string;
  side: TradingOrderSide;
  symbol: string;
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
  updatedAt: string;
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
  quantity: number;
  avgCost: number;
  updatedAt: string;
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


