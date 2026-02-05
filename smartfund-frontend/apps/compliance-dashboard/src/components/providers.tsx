"use client";

import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { ReactQueryDevtools } from "@tanstack/react-query-devtools";
import { SessionProvider } from "next-auth/react";
import { useState } from "react";
import { AuthSync } from "./auth/auth-sync";
import { ThemeProvider } from "@/contexts/theme-context";
import { StyledComponentsRegistry } from "./providers/antd-registry";
import { AntdProvider } from "./providers/antd-provider";

interface ProvidersProps {
  children: React.ReactNode;
}

export function Providers({ children }: ProvidersProps) {
  const [queryClient] = useState(
    () =>
      new QueryClient({
        defaultOptions: {
          queries: {
            staleTime: 60 * 1000,
            refetchOnWindowFocus: false,
            retry: 1,
          },
        },
      }),
  );

  return (
    <SessionProvider>
      <QueryClientProvider client={queryClient}>
        <ThemeProvider>
          <StyledComponentsRegistry>
            <AntdProvider>
              <AuthSync />
              {children}
              <ReactQueryDevtools initialIsOpen={false} />
            </AntdProvider>
          </StyledComponentsRegistry>
        </ThemeProvider>
      </QueryClientProvider>
    </SessionProvider>
  );
}
