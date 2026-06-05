"use client";

import * as React from "react";
import { Segmented } from "antd";
import { useTranslations } from "next-intl";
import {
  type ForecastHorizonTier,
  FORECAST_HORIZON_TIERS,
  HORIZON_DAYS_BY_TIER,
} from "../../constants/forecast-horizons";

interface ForecastHorizonSelectorProps {
  value: ForecastHorizonTier;
  onChange: (tier: ForecastHorizonTier) => void;
  size?: "small" | "middle" | "large";
  className?: string;
  showDays?: boolean;
}

export function ForecastHorizonSelector({
  value,
  onChange,
  size = "small",
  className,
  showDays = true,
}: ForecastHorizonSelectorProps) {
  const t = useTranslations("MarketData");

  const options = React.useMemo(
    () =>
      FORECAST_HORIZON_TIERS.map((tier) => {
        const days = HORIZON_DAYS_BY_TIER[tier];
        const label = t(`horizonTier.${tier}`);
        return {
          label: showDays ? `${label} (${days}d)` : label,
          value: tier,
        };
      }),
    [showDays, t],
  );

  return (
    <Segmented
      size={size}
      className={className}
      value={value}
      options={options}
      onChange={(next) => onChange(next as ForecastHorizonTier)}
    />
  );
}
