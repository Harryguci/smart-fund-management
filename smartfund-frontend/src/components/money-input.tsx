"use client";

import * as React from "react";
import {
  formatMoneyDisplay,
  parseMoneyInput,
} from "@/lib/format/money-input";

export type MoneyInputProps = Omit<
  React.InputHTMLAttributes<HTMLInputElement>,
  "value" | "onChange" | "type" | "inputMode" | "defaultValue"
> & {
  value: number | string;
  /** Raw numeric string without separators (e.g. "1000000" or "1234.56"). */
  onChange: (raw: string) => void;
  allowDecimals?: boolean;
  locale?: string;
};

export const MoneyInput = React.forwardRef<HTMLInputElement, MoneyInputProps>(
  function MoneyInput(
    {
      value,
      onChange,
      allowDecimals = true,
      locale,
      className,
      onBlur,
      onFocus,
      ...rest
    },
    ref,
  ) {
    const displayValue = formatMoneyDisplay(value, locale);

    const handleChange = (event: React.ChangeEvent<HTMLInputElement>) => {
      onChange(parseMoneyInput(event.target.value, allowDecimals));
    };

    return (
      <input
        {...rest}
        ref={ref}
        type="text"
        inputMode={allowDecimals ? "decimal" : "numeric"}
        autoComplete="off"
        className={className}
        value={displayValue}
        onChange={handleChange}
        onFocus={onFocus}
        onBlur={onBlur}
      />
    );
  },
);
