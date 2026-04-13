import { apiRequest } from "@/lib/api/http";
import type {
  NotificationBroadcastRequest,
  NotificationBroadcastResponse,
  NotificationUnreadCountResponse,
  NotificationsListResponse,
  NotificationsQuery,
} from "@/lib/api/notifications-types";

export async function getMyNotifications(
  accessToken: string,
  query: NotificationsQuery = {}
): Promise<NotificationsListResponse> {
  const search = new URLSearchParams();
  if (typeof query.unreadOnly === "boolean") search.set("unreadOnly", String(query.unreadOnly));
  if (query.limit) search.set("limit", String(query.limit));
  if (query.offset) search.set("offset", String(query.offset));
  const suffix = search.toString();

  return apiRequest<NotificationsListResponse>(`/api/notifications/v1/me${suffix ? `?${suffix}` : ""}`, {
    accessToken,
  });
}

export async function getMyUnreadNotificationCount(accessToken: string): Promise<NotificationUnreadCountResponse> {
  return apiRequest<NotificationUnreadCountResponse>("/api/notifications/v1/me/unread-count", {
    accessToken,
  });
}

export async function markNotificationRead(accessToken: string, id: string): Promise<void> {
  await apiRequest<void>(`/api/notifications/v1/${encodeURIComponent(id)}/read`, {
    accessToken,
    method: "POST",
  });
}

export async function markAllNotificationsRead(accessToken: string): Promise<{ updated: number }> {
  return apiRequest<{ updated: number }>("/api/notifications/v1/me/read-all", {
    accessToken,
    method: "POST",
  });
}

export async function postNotificationBroadcast(
  accessToken: string,
  body: NotificationBroadcastRequest,
): Promise<NotificationBroadcastResponse> {
  return apiRequest<NotificationBroadcastResponse>("/api/notifications/v1/admin/broadcast", {
    accessToken,
    method: "POST",
    body: JSON.stringify(body),
  });
}
