"use client";

import { useParams } from "next/navigation";
import { StockDetailView } from "@/features/market-data/components/stock-detail-view";

export default function InvestorSymbolDetailPage() {
  const params = useParams();
  const symbol = (params?.symbol as string)?.toUpperCase();

  if (!symbol) return null;

  return <StockDetailView symbol={symbol} backHref="/dashboard" />;
}
