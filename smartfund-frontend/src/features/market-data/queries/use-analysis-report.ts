import { useQuery } from "@tanstack/react-query";
import { useSession } from "next-auth/react";
import { getAIAnalysisReport } from "@/lib/api/predictive-analytics";

export function useAnalysisReport(symbol: string) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery({
    queryKey: ["ai-analysis-report", symbol],
    queryFn: async () => {
      if (!accessToken) throw new Error("No access token");
      return getAIAnalysisReport(symbol, accessToken);
    },
    enabled: Boolean(symbol && accessToken),
    // Reports can be regenerated server-side; do not serve hour-old JSON while DOCX download is fresh.
    staleTime: 0,
    refetchOnMount: "always",
    refetchOnWindowFocus: true,
  });
}
