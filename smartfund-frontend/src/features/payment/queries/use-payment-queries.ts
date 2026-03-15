import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { useSession } from "next-auth/react";
import { initiateDeposit, getTransactionStatus } from "@/lib/api/payment";
import { PaymentRequestDto } from "@/lib/api/payment-types";

export function useInitiateDeposit() {
  const { data: session } = useSession();
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (data: PaymentRequestDto) =>
      initiateDeposit(data, session?.accessToken as string),
    onSuccess: () => {
      // We could invalidate past transactions if we had a list endpoint
      queryClient.invalidateQueries({ queryKey: ["paymentTransactions"] });
    },
  });
}

export function usePaymentTransactionStatus(transactionId?: string, enabled: boolean = true) {
  const { data: session } = useSession();

  return useQuery({
    queryKey: ["paymentTransaction", transactionId],
    queryFn: () => getTransactionStatus(transactionId!, session?.accessToken as string),
    enabled: !!transactionId && !!session?.accessToken && enabled,
    // Automatically refetch every 5 seconds if enabled is true (for polling)
    refetchInterval: enabled ? 5000 : false,
  });
}
