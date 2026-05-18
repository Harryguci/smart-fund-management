const DEFAULT_LOCALE = "en-US";

/** Strip grouping separators and keep only valid numeric characters. */
export function sanitizeMoneyRawInput(
  input: string,
  allowDecimals = true,
): string {
  const withoutCommas = input.replace(/,/g, "");
  if (!allowDecimals) {
    return withoutCommas.replace(/\D/g, "");
  }

  let cleaned = withoutCommas.replace(/[^\d.]/g, "");
  const dotIndex = cleaned.indexOf(".");
  if (dotIndex === -1) {
    return cleaned;
  }

  const intPart = cleaned.slice(0, dotIndex);
  const decPart = cleaned.slice(dotIndex + 1).replace(/\./g, "");
  return `${intPart}.${decPart}`;
}

/** Format a raw numeric string for display (e.g. 1000000 -> 1,000,000). */
export function formatMoneyDisplay(
  value: number | string | null | undefined,
  locale = DEFAULT_LOCALE,
): string {
  if (value === null || value === undefined || value === "") {
    return "";
  }

  const raw =
    typeof value === "number"
      ? Number.isFinite(value)
        ? String(value)
        : ""
      : sanitizeMoneyRawInput(String(value));

  if (raw === "" || raw === ".") {
    return raw === "." ? "0." : "";
  }

  const [intPart = "", decPart] = raw.split(".");
  const intValue = intPart === "" ? 0 : Number(intPart);
  if (!Number.isFinite(intValue)) {
    return "";
  }

  const formattedInt = intValue.toLocaleString(locale);

  if (decPart === undefined) {
    return formattedInt;
  }

  if (decPart === "" && raw.endsWith(".")) {
    return `${formattedInt}.`;
  }

  return `${formattedInt}.${decPart}`;
}

/** Parse display text to a raw numeric string (no separators). */
export function parseMoneyInput(
  input: string,
  allowDecimals = true,
): string {
  return sanitizeMoneyRawInput(input, allowDecimals);
}

/** Ant Design InputNumber formatter/parser pair. */
export function antdMoneyFormatter(value: string | number | undefined): string {
  if (value === undefined || value === null || value === "") {
    return "";
  }
  return formatMoneyDisplay(String(value));
}

export function antdMoneyParser(value: string | undefined): string {
  if (!value) {
    return "";
  }
  return parseMoneyInput(value);
}
