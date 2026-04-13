"use client";

export {
  useMyNotifications as useAdminNotifications,
  useMyUnreadNotificationCount as useAdminUnreadNotificationCount,
  useMarkNotificationRead as useMarkAdminNotificationRead,
  useMarkAllNotificationsRead as useMarkAllAdminNotificationsRead,
} from "@/features/investor/queries/use-notifications";
