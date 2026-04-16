import { describe, expect, it } from "vitest";
import { resolveNotificationLink } from "@/features/investor/notifications/resolve-notification-link";
import type { NotificationItem } from "@/lib/api/notifications-types";

function baseItem(partial: Partial<NotificationItem>): NotificationItem {
  return {
    id: "n1",
    title: "t",
    body: "b",
    category: "c",
    severity: "info",
    sourceEvent: "event",
    createdAt: new Date().toISOString(),
    ...partial,
  };
}

describe("resolveNotificationLink", () => {
  it("uses deepLink when present", () => {
    const result = resolveNotificationLink(baseItem({ deepLink: "/admin/investors/abc" }));
    expect(result).toBe("/admin/investors/abc");
  });

  it("builds investor detail link when target metadata exists", () => {
    const result = resolveNotificationLink(baseItem({ targetType: "investor", targetId: "abc", actionContext: "pending_review" }));
    expect(result).toBe("/admin/investors/abc?fromNotification=1&actionContext=pending_review");
  });

  it("returns null for non-actionable notifications", () => {
    const result = resolveNotificationLink(baseItem({}));
    expect(result).toBeNull();
  });
});
