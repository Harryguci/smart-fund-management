"use client";

import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useSession } from "next-auth/react";
import {
  getMyNotifications,
  getMyUnreadNotificationCount,
  markAllNotificationsRead,
  markNotificationRead,
} from "@/lib/api/notifications";
import type { NotificationsQuery } from "@/lib/api/notifications-types";

export function useMyNotifications(query: NotificationsQuery = {}) {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery({
    queryKey: ["notifications", "me", query],
    enabled: Boolean(accessToken),
    queryFn: () => getMyNotifications(accessToken ?? "", query),
    refetchInterval: 10000,
  });
}

export function useMyUnreadNotificationCount() {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  return useQuery({
    queryKey: ["notifications", "me", "unread-count"],
    enabled: Boolean(accessToken),
    queryFn: () => getMyUnreadNotificationCount(accessToken ?? ""),
    refetchInterval: 10000,
  });
}

export function useMarkNotificationRead() {
  const { data: session } = useSession();
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (id: string) => markNotificationRead((session?.accessToken as string) ?? "", id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["notifications"] });
    },
  });
}

export function useMarkAllNotificationsRead() {
  const { data: session } = useSession();
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: () => markAllNotificationsRead((session?.accessToken as string) ?? ""),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["notifications"] });
    },
  });
}
