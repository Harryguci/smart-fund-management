"use client";

import { Button } from "antd";
import { Bell, CheckCheck, ExternalLink } from "lucide-react";
import { useTranslations } from "next-intl";
import type { NotificationItem } from "@/lib/api/notifications-types";
import { resolveNotificationLink } from "@/features/investor/notifications/resolve-notification-link";

type NotificationPopoverContentProps = {
  items: NotificationItem[];
  unreadCount: number;
  isMarkingAll: boolean;
  onMarkAllRead: () => void;
  onItemClick: (id: string, isUnread: boolean, to: string | null) => void;
  onViewAll: () => void;
};

export function NotificationPopoverContent({
  items,
  unreadCount,
  isMarkingAll,
  onMarkAllRead,
  onItemClick,
  onViewAll,
}: NotificationPopoverContentProps) {
  const t = useTranslations("NotificationPopover");

  return (
    <div className="w-[340px] max-w-[80vw]">
      <div className="flex items-center justify-between gap-3 pb-2 border-b border-[var(--mg-border-ghost)]">
        <p className="text-sm font-semibold text-[var(--mg-text-primary)] m-0">{t("title")}</p>
        <button
          type="button"
          className="inline-flex items-center gap-1 text-xs text-[var(--mg-accent-start)] hover:underline disabled:opacity-50 cursor-pointer"
          disabled={unreadCount === 0 || isMarkingAll}
          onClick={onMarkAllRead}
        >
          <CheckCheck size={12} />
          {t("markAllRead")}
        </button>
      </div>
      <div className="max-h-[340px] overflow-y-auto py-2 space-y-1">
        {items.length === 0 ? (
          <div className="py-6 text-center text-[var(--mg-text-muted)]">
            <Bell className="mx-auto mb-2 opacity-70" size={16} />
            <p className="text-xs m-0">{t("empty")}</p>
          </div>
        ) : (
          items.map((item) => {
            const isUnread = !item.readAt;
            return (
              <button
                key={item.id}
                type="button"
                onClick={() => onItemClick(item.id, isUnread, resolveNotificationLink(item))}
                className={`w-full text-left p-2.5 rounded-lg transition-colors cursor-pointer active:scale-[0.99] ${
                  isUnread ? "bg-[var(--mg-bg-subtle)] hover:bg-[var(--mg-border-ghost)]" : "hover:bg-[var(--mg-border-ghost)]"
                }`}
              >
                <p className="text-xs font-semibold text-[var(--mg-text-primary)] m-0">{item.title}</p>
                <p className="text-xs text-[var(--mg-text-secondary)] mt-1 mb-0 line-clamp-2">{item.body}</p>
                <p className="text-[10px] text-[var(--mg-text-muted)] mt-1 mb-0">
                  {item.category} - {new Date(item.createdAt).toLocaleString()}
                </p>
              </button>
            );
          })
        )}
      </div>
      <div className="pt-2 border-t border-[var(--mg-border-ghost)]">
        <Button block size="small" onClick={onViewAll} icon={<ExternalLink size={12} />}>
          {t("viewAll")}
        </Button>
      </div>
    </div>
  );
}
