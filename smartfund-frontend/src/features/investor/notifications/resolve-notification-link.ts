import type { NotificationItem } from "@/lib/api/notifications-types";

export function resolveNotificationLink(item: NotificationItem): string | null {
  if (item.deepLink && item.deepLink.trim().length > 0) {
    return item.deepLink;
  }

  const from = "fromNotification=1";
  const actionContext = item.actionContext
    ? `&actionContext=${encodeURIComponent(item.actionContext)}`
    : "";

  if (item.targetType === "investor" && item.targetId) {
    return `/admin/investors/${item.targetId}?${from}${actionContext}`;
  }

  if (item.targetType === "certificate_request" && item.targetId) {
    return `/admin/funds/certificates?requestId=${encodeURIComponent(item.targetId)}&${from}${actionContext}`;
  }

  if (item.targetType === "nav_run" && item.targetId) {
    const fundId = (item as NotificationItem & { fundId?: string }).fundId;
    if (fundId) {
      return `/admin/funds/${encodeURIComponent(fundId)}/nav?${from}${actionContext}`;
    }
    return `/admin/funds?${from}${actionContext}`;
  }

  if (item.targetType === "recommendation_run" && item.targetId) {
    return `/admin/ai/forecast?runId=${encodeURIComponent(item.targetId)}&${from}${actionContext}`;
  }

  if (item.targetType === "nav_report" && item.targetId) {
    return `/admin/funds/nav-reports?reportId=${encodeURIComponent(item.targetId)}&${from}${actionContext}`;
  }

  return null;
}
