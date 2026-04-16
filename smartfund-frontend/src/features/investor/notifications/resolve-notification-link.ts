import type { NotificationItem } from "@/lib/api/notifications-types";

export function resolveNotificationLink(item: NotificationItem): string | null {
  if (item.deepLink && item.deepLink.trim().length > 0) {
    return item.deepLink;
  }

  if (item.targetType === "investor" && item.targetId) {
    const actionContext = item.actionContext ?? "pending_review";
    return `/admin/investors/${item.targetId}?fromNotification=1&actionContext=${encodeURIComponent(actionContext)}`;
  }

  return null;
}
