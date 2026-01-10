"use client";

import { useLocalization } from "@/hooks/use-auth";

interface LocalizedTextProps {
  resourceKey: string;
  defaultValue?: string;
}

/**
 * Component to render localized text
 */
export function LocalizedText({ resourceKey, defaultValue }: LocalizedTextProps) {
  const { localize } = useLocalization();
  return <>{localize(resourceKey, defaultValue)}</>;
}
