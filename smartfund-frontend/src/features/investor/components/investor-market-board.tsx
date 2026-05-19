"use client";

import { MarketBoard } from "@/features/market-intelligence/components/market-board";

export function InvestorMarketBoard() {
  return (
    <MarketBoard
      variant="investor"
      symbolDetailBasePath="/market"
      showTopMovers
      showRegistryMode={false}
    />
  );
}
