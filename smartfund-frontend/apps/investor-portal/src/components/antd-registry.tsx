"use client";

import React from "react";
import { AntdRegistry } from "@ant-design/nextjs-registry";

interface AntdProviderProps {
  children: React.ReactNode;
}

export function AntdProvider({ children }: AntdProviderProps) {
  return <AntdRegistry>{children}</AntdRegistry>;
}
