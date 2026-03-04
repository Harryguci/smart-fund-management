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

