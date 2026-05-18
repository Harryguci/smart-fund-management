"use client";

import { Bell, CheckCheck } from "lucide-react";
import { useMemo, useState } from "react";
import { useRouter } from "next/navigation";
import {
  useAdminNotifications,
  useAdminUnreadNotificationCount,
  useMarkAdminNotificationRead,
  useMarkAllAdminNotificationsRead,
} from "@/features/admin-ops/queries/use-admin-notifications";
import { resolveNotificationLink } from "@/features/investor/notifications/resolve-notification-link";
import { useTranslations } from "next-intl";

export default function AdminNotificationsPage() {
  const t = useTranslations("AdminNotifications");
  const tc = useTranslations("Common");
  const pageSize = 20;
  const [unreadOnly, setUnreadOnly] = useState(false);
  const [page, setPage] = useState(1);
  const router = useRouter();
  const offset = (page - 1) * pageSize;
  const { data, isLoading } = useAdminNotifications({ unreadOnly, limit: pageSize, offset });
  const unread = useAdminUnreadNotificationCount();
  const markRead = useMarkAdminNotificationRead();
  const markAll = useMarkAllAdminNotificationsRead();
  const items = data?.items ?? [];
  const hasPrev = page > 1;
  const hasNext = items.length === pageSize;
  const unreadCount = unread.data?.unreadCount ?? useMemo(() => items.filter((x) => !x.readAt).length, [items]);

  const handleNotificationClick = async (id: string, isUnread: boolean, to: string | null) => {
    if (isUnread) {
      try {
        await markRead.mutateAsync(id);
      } catch {
        // best effort: allow navigation even if mark-read fails
      }
    }

    if (to) {
      router.push(to as never);
    }
  };

  return (
    <section className="space-y-5">
      <div className="flex items-center justify-between gap-3">
        <div>
          <h2 className="text-[30px] leading-tight font-semibold text-[var(--mg-text-primary)] tracking-[-0.015em]">
            {t("title")}
          </h2>
          <p className="text-sm text-[var(--mg-text-secondary)]">
            {t("subtitle")}
          </p>
        </div>
        <div className="flex items-center gap-2">
          <span className="mg-badge mg-badge-accent">{t("unreadBadge", { count: unreadCount })}</span>
          <button
            type="button"
            className="mg-btn-secondary py-2 px-4 text-xs"
            onClick={() => {
              setUnreadOnly((v) => !v);
              setPage(1);
            }}
          >
            {unreadOnly ? t("showAll") : t("showUnread")}
          </button>
          <button
            type="button"
            className="mg-btn-primary py-2 px-4 text-xs inline-flex items-center gap-1.5"
            onClick={() => markAll.mutate()}
            disabled={markAll.isPending || unreadCount === 0}
          >
            <CheckCheck size={14} />
            {t("markAllRead")}
          </button>
        </div>
      </div>

      <div className="mg-card p-0 overflow-hidden">
        {isLoading ? (
          <div className="p-6 text-sm text-[var(--mg-text-secondary)]">{t("loading")}</div>
        ) : items.length === 0 ? (
          <div className="p-8 text-center text-[var(--mg-text-secondary)]">
            <Bell className="mx-auto mb-3 opacity-70" size={18} />
            {t("empty")}
          </div>
        ) : (
          <ul className="divide-y divide-[var(--mg-border-ghost)]">
            {items.map((item) => {
              const isUnread = !item.readAt;
              return (
                <li key={item.id} className={`p-4 md:p-5 ${isUnread ? "bg-[var(--mg-bg-subtle)]" : ""}`}>
                  <div className="flex items-start justify-between gap-3">
                    <button
                      type="button"
                      className="text-left"
                      onClick={() => handleNotificationClick(item.id, isUnread, resolveNotificationLink(item))}
                    >
                      <p className="text-sm font-semibold text-[var(--mg-text-primary)]">{item.title}</p>
                      <p className="mt-1 text-sm text-[var(--mg-text-secondary)]">{item.body}</p>
                      <p className="mt-2 text-[11px] uppercase tracking-[0.08em] text-[var(--mg-text-muted)]">
                        {item.category} - {new Date(item.createdAt).toLocaleString()}
                      </p>
                    </button>
                    {isUnread && (
                      <button
                        type="button"
                        onClick={() => markRead.mutate(item.id)}
                        className="text-xs text-[var(--mg-accent-start)] hover:underline"
                      >
                        {t("markRead")}
                      </button>
                    )}
                  </div>
                </li>
              );
            })}
          </ul>
        )}
      </div>

      <div className="flex items-center justify-between">
        <p className="text-xs text-[var(--mg-text-muted)] m-0">
          {t("page", { page })}
        </p>
        <div className="flex items-center gap-2">
          <button
            type="button"
            className="mg-btn-secondary py-2 px-3 text-xs"
            disabled={!hasPrev}
            onClick={() => setPage((p) => Math.max(1, p - 1))}
          >
            {tc("prev")}
          </button>
          <button
            type="button"
            className="mg-btn-secondary py-2 px-3 text-xs"
            disabled={!hasNext}
            onClick={() => setPage((p) => p + 1)}
          >
            {tc("next")}
          </button>
        </div>
      </div>
    </section>
  );
}
