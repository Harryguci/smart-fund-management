export type NotificationItem = {
  id: string;
  title: string;
  body: string;
  category: string;
  severity: string;
  sourceEvent: string;
  createdAt: string;
  readAt?: string | null;
};

export type NotificationsListResponse = {
  items: NotificationItem[];
  limit: number;
  offset: number;
};

export type NotificationUnreadCountResponse = {
  unreadCount: number;
};

export type NotificationsQuery = {
  unreadOnly?: boolean;
  limit?: number;
  offset?: number;
};

export type NotificationBroadcastTarget = "all" | "roles" | "user";

export type NotificationBroadcastRequest = {
  target: NotificationBroadcastTarget;
  roleNames?: string[];
  userId?: string;
  title: string;
  body: string;
  category: string;
  severity: string;
};

export type NotificationBroadcastResponse = {
  recipientsWritten: number;
};
