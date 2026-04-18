"use client";

import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useSession } from "next-auth/react";
import { createFund, deleteFund, updateFund } from "@/lib/api/admin/funds";
import type { CreateFundRequest, UpdateFundRequest } from "@/lib/api/admin/types";

type FundMutationOptions = {
  fundId: string;
  payload: UpdateFundRequest;
};

export function useCreateFundMutation() {
  const { data: session } = useSession();
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (payload: CreateFundRequest) => createFund(payload, (session?.accessToken as string) ?? ""),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["admin", "funds", "summary"] });
    },
  });
}

export function useUpdateFundMutation() {
  const { data: session } = useSession();
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ fundId, payload }: FundMutationOptions) =>
      updateFund(fundId, payload, (session?.accessToken as string) ?? ""),
    onSuccess: (_, variables) => {
      queryClient.invalidateQueries({ queryKey: ["admin", "funds", "summary"] });
      queryClient.invalidateQueries({ queryKey: ["admin", "funds", "details", variables.fundId] });
    },
  });
}

export function useDeleteFundMutation() {
  const { data: session } = useSession();
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (fundId: string) => deleteFund(fundId, (session?.accessToken as string) ?? ""),
    onSuccess: (_, fundId) => {
      queryClient.invalidateQueries({ queryKey: ["admin", "funds", "summary"] });
      queryClient.invalidateQueries({ queryKey: ["admin", "funds", "details", fundId] });
    },
  });
}
