import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { useSession } from "next-auth/react";
import {
  getInvestorProfile,
  createInvestorProfile,
  updateInvestorProfile,
  getBankAccounts,
  addBankAccount,
  setBankAccountDefault,
  deleteBankAccount,
  CreateInvestorDto,
} from "@/lib/api/investor";
import { CreateBankAccountDto, UpdateInvestorDto } from "@/lib/api/investor-types";

export function useCreateInvestorProfile() {
  const { data: session } = useSession();
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (data: CreateInvestorDto) =>
      createInvestorProfile(data, session?.accessToken as string),
    onSuccess: (data) => {
      queryClient.setQueryData(["investorProfile", data.userId], data);
      queryClient.invalidateQueries({ queryKey: ["investorProfile"] });
    },
  });
}

export function useInvestorProfile(userId?: string) {
  const { data: session } = useSession();

  return useQuery({
    queryKey: ["investorProfile", userId],
    queryFn: () => getInvestorProfile(userId!, session?.accessToken as string),
    enabled: !!userId && !!session?.accessToken,
  });
}

export function useUpdateInvestorProfile() {
  const { data: session } = useSession();
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({
      id,
      data,
    }: {
      id: string;
      data: UpdateInvestorDto;
    }) => updateInvestorProfile(id, data, session?.accessToken as string),
    onSuccess: (data) => {
      queryClient.setQueryData(["investorProfile", data.userId], data);
      queryClient.invalidateQueries({ queryKey: ["investorProfile"] });
    },
  });
}

export function useInvestorBankAccounts(investorId?: string) {
  const { data: session } = useSession();

  return useQuery({
    queryKey: ["bankAccounts", investorId],
    queryFn: () => getBankAccounts(investorId!, session?.accessToken as string),
    enabled: !!investorId && !!session?.accessToken,
  });
}

export function useAddBankAccount() {
  const { data: session } = useSession();
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({
      investorId,
      data,
    }: {
      investorId: string;
      data: CreateBankAccountDto;
    }) => addBankAccount(investorId, data, session?.accessToken as string),
    onSuccess: (_, variables) => {
      queryClient.invalidateQueries({
        queryKey: ["bankAccounts", variables.investorId],
      });
    },
  });
}

export function useSetBankAccountDefault() {
  const { data: session } = useSession();
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({
      investorId,
      bankAccountId,
    }: {
      investorId: string;
      bankAccountId: string;
    }) =>
      setBankAccountDefault(investorId, bankAccountId, session?.accessToken as string),
    onSuccess: (_, variables) => {
      queryClient.invalidateQueries({
        queryKey: ["bankAccounts", variables.investorId],
      });
    },
  });
}

export function useDeleteBankAccount() {
  const { data: session } = useSession();
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({
      investorId,
      bankAccountId,
    }: {
      investorId: string;
      bankAccountId: string;
    }) =>
      deleteBankAccount(investorId, bankAccountId, session?.accessToken as string),
    onSuccess: (_, variables) => {
      queryClient.invalidateQueries({
        queryKey: ["bankAccounts", variables.investorId],
      });
    },
  });
}
