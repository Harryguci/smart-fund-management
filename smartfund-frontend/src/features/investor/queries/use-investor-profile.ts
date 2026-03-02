"use client";

import { useSession } from "next-auth/react";
import { useQuery } from "@tanstack/react-query";
import { getInvestorProfile } from "@/lib/api/investor";

export function useInvestorProfile() {
  const { data: session } = useSession();
  const userId = session?.user?.id;
  const accessToken = session?.accessToken;

  return useQuery({
    queryKey: ["investor-profile", userId],
    enabled: Boolean(accessToken && userId),
    queryFn: () => getInvestorProfile(userId ?? "", accessToken ?? ""),
  });
}
