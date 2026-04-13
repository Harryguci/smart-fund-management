"use client";

import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useSession } from "next-auth/react";
import type { NotificationBroadcastRequest } from "@/lib/api/notifications-types";
import { postNotificationBroadcast } from "@/lib/api/notifications";

export function useNotificationBroadcastMutation() {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (body: NotificationBroadcastRequest) => {
      if (!accessToken) throw new Error("Not signed in");
      return postNotificationBroadcast(accessToken, body);
    },
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ["notifications"] });
      void queryClient.invalidateQueries({ queryKey: ["adminNotifications"] });
    },
  });
}
