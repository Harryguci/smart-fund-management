import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { useSession } from "next-auth/react";
import {
  getInvestors,
  getInvestorById,
  setInvestorStatus,
} from "@/lib/api/admin-investors";
import { getBankAccounts } from "@/lib/api/investor";

export function useAdminInvestors(params: {
  filter?: string;
  skipCount?: number;
  maxResultCount?: number;
  sorting?: string;
}) {
  const { data: session } = useSession();

  return useQuery({
    queryKey: ["adminInvestors", params],
    queryFn: () => getInvestors(params, session?.accessToken as string),
    enabled: !!session?.accessToken,
  });
}

export function useAdminInvestorDetail(id?: string) {
  const { data: session } = useSession();

  return useQuery({
    queryKey: ["adminInvestor", id],
    queryFn: () => getInvestorById(id!, session?.accessToken as string),
    enabled: !!id && !!session?.accessToken,
  });
}

export function useAdminInvestorStatusMutation() {
  const { data: session } = useSession();
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({
      id,
      action,
    }: {
      id: string;
      action: "activate" | "suspend" | "deactivate";
    }) => setInvestorStatus(id, action, session?.accessToken as string),
    onSuccess: (_, variables) => {
      queryClient.invalidateQueries({ queryKey: ["adminInvestor", variables.id] });
      queryClient.invalidateQueries({ queryKey: ["adminInvestors"] });
    },
  });
}

export function useAdminInvestorBankAccounts(investorId?: string) {
  const { data: session } = useSession();

  return useQuery({
    queryKey: ["adminInvestorBankAccounts", investorId],
    queryFn: () => getBankAccounts(investorId!, session?.accessToken as string),
    enabled: !!investorId && !!session?.accessToken,
  });
}
