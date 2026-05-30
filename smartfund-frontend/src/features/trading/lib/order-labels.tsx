import {
  Banknote,
  Briefcase,
  Building,
  CircleDollarSign,
  LineChart,
  Package,
} from "lucide-react";
import type { AssetClass } from "@/lib/api/admin/types";
import { useTranslations } from "next-intl";

export type AdminOrdersT = ReturnType<typeof useTranslations<"AdminOrders">>;

export function orderStatusLabel(t: AdminOrdersT, status: string) {
  const key: Record<string, string> = {
    Draft: "statusDraft",
    Submitted: "statusSubmitted",
    Approved: "statusApproved",
    Rejected: "statusRejected",
    PartiallyExecuted: "statusPartiallyExecuted",
    Completed: "statusCompleted",
    Cancelled: "statusCancelled",
  };
  const k = key[status];
  return k ? t(k as Parameters<AdminOrdersT>[0]) : status;
}

export function orderSideLabel(t: AdminOrdersT, side: string) {
  if (side === "Buy") return t("sideBuy");
  if (side === "Sell") return t("sideSell");
  return side;
}

export function orderTypeLabel(t: AdminOrdersT, orderType: string) {
  const key: Record<string, string> = {
    Market: "orderTypeMarket",
    Limit: "orderTypeLimit",
    Stop: "orderTypeStop",
    StopLimit: "orderTypeStopLimit",
    TrailingStop: "orderTypeTrailingStop",
  };
  const k = key[orderType];
  return k ? t(k as Parameters<AdminOrdersT>[0]) : orderType;
}

export function assetClassLabel(t: AdminOrdersT, assetClass: string) {
  const key: Record<string, string> = {
    Stock: "assetClassStock",
    Bond: "assetClassBond",
    Cash: "assetClassCash",
    ETF: "assetClassETF",
    RealEstate: "assetClassRealEstate",
    Other: "assetClassOther",
  };
  const k = key[assetClass];
  return k ? t(k as Parameters<AdminOrdersT>[0]) : assetClass;
}

export function tifLabel(t: AdminOrdersT, tif: string | null | undefined) {
  if (!tif) return "—";
  const key: Record<string, string> = {
    Day: "tifDay",
    GTC: "tifGTC",
    IOC: "tifIOC",
    FOK: "tifFOK",
  };
  const k = key[tif];
  return k ? t(k as Parameters<AdminOrdersT>[0]) : tif;
}

export function settlementStatusLabel(t: AdminOrdersT, status: string) {
  const key: Record<string, string> = {
    Settled: "settlementSettled",
    Failed: "settlementFailed",
    PartiallySettled: "settlementPartiallySettled",
    Pending: "settlementPending",
  };
  const k = key[status];
  return k ? t(k as Parameters<AdminOrdersT>[0]) : status;
}

export function commissionTypeLabel(t: AdminOrdersT, type: string) {
  const key: Record<string, string> = {
    Broker: "commissionBroker",
    Exchange: "commissionExchange",
    Tax: "commissionTax",
    Fee: "commissionFee",
  };
  const k = key[type];
  return k ? t(k as Parameters<AdminOrdersT>[0]) : type;
}

export function workflowStepLabel(t: AdminOrdersT, step: number) {
  const key: Record<number, string> = {
    1: "stepDraft",
    2: "stepReview",
    3: "stepApproved",
    4: "stepExecution",
    5: "stepComplete",
  };
  const k = key[step];
  return k ? t(k as Parameters<AdminOrdersT>[0]) : String(step);
}

export function getAssetClassIcon(assetClass: AssetClass) {
  switch (assetClass) {
    case "Stock":
      return <Briefcase className="w-3 h-3 text-blue-400" />;
    case "Bond":
      return <Package className="w-3 h-3 text-indigo-400" />;
    case "Cash":
      return <Banknote className="w-3 h-3 text-green-400" />;
    case "ETF":
      return <LineChart className="w-3 h-3 text-teal-400" />;
    case "RealEstate":
      return <Building className="w-3 h-3 text-purple-400" />;
    case "Other":
      return <CircleDollarSign className="w-3 h-3 text-gray-400" />;
    default:
      return null;
  }
}
