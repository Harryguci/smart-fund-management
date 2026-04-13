import { beforeEach, describe, expect, it, vi } from "vitest";
import {
  getMyNotifications,
  getMyUnreadNotificationCount,
  markAllNotificationsRead,
  markNotificationRead,
} from "@/lib/api/notifications";

vi.mock("@/lib/api/http", () => ({
  apiRequest: vi.fn(),
}));

import * as HttpModule from "@/lib/api/http";

const apiRequest = HttpModule.apiRequest as ReturnType<typeof vi.fn>;
const ACCESS_TOKEN = "test-token";

beforeEach(() => {
  apiRequest.mockReset();
});

describe("notifications api", () => {
  it("calls notifications list endpoint with query", async () => {
    apiRequest.mockResolvedValueOnce({ items: [], limit: 20, offset: 0 });
    await getMyNotifications(ACCESS_TOKEN, { unreadOnly: true, limit: 20 });
    expect(apiRequest).toHaveBeenCalledWith("/api/notifications/v1/me?unreadOnly=true&limit=20", {
      accessToken: ACCESS_TOKEN,
    });
  });

  it("calls unread count endpoint", async () => {
    apiRequest.mockResolvedValueOnce({ unreadCount: 1 });
    await getMyUnreadNotificationCount(ACCESS_TOKEN);
    expect(apiRequest).toHaveBeenCalledWith("/api/notifications/v1/me/unread-count", {
      accessToken: ACCESS_TOKEN,
    });
  });

  it("calls mark read endpoint", async () => {
    apiRequest.mockResolvedValueOnce(undefined);
    await markNotificationRead(ACCESS_TOKEN, "n-1");
    expect(apiRequest).toHaveBeenCalledWith("/api/notifications/v1/n-1/read", {
      accessToken: ACCESS_TOKEN,
      method: "POST",
    });
  });

  it("calls mark all read endpoint", async () => {
    apiRequest.mockResolvedValueOnce({ updated: 3 });
    await markAllNotificationsRead(ACCESS_TOKEN);
    expect(apiRequest).toHaveBeenCalledWith("/api/notifications/v1/me/read-all", {
      accessToken: ACCESS_TOKEN,
      method: "POST",
    });
  });
});
