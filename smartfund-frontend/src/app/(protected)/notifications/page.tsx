"use client";

import { useMemo, useState } from "react";
import { Bell, CheckCheck } from "lucide-react";
import { useRouter } from "next/navigation";
import { useMarkAllNotificationsRead, useMarkNotificationRead, useMyNotifications } from "@/features/investor/queries/use-notifications";
import { resolveNotificationLink } from "@/features/investor/notifications/resolve-notification-link";
import { useTranslations } from "next-intl";

export default function InvestorNotificationsPage() {
  const t = useTranslations("InvestorNotifications");
  const tc = useTranslations("Common");
  const pageSize = 20;
  const [unreadOnly, setUnreadOnly] = useState(false);
  const [page, setPage] = useState(1);
  const router = useRouter();
  const offset = (page - 1) * pageSize;
  const { data, isLoading } = useMyNotifications({ unreadOnly, limit: pageSize, offset });
  const markRead = useMarkNotificationRead();
  const markAllRead = useMarkAllNotificationsRead();
  const items = data?.items ?? [];
  const hasPrev = page > 1;
  const hasNext = items.length === pageSize;
  const unreadCount = useMemo(() => items.filter((x) => !x.readAt).length, [items]);

  const handleNotificationClick = async (id: string, unread: boolean, to: string | null) => {
    if (unread) {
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
          <h2 className="text-2xl font-semibold text-[var(--mg-text-primary)]">{t("title")}</h2>
          <p className="text-sm text-[var(--mg-text-secondary)]">{t("subtitle")}</p>
        </div>
        <div className="flex items-center gap-2">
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
            onClick={() => markAllRead.mutate()}
            disabled={markAllRead.isPending || unreadCount === 0}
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
              const unread = !item.readAt;
              return (
                <li key={item.id} className={`p-4 md:p-5 ${unread ? "bg-[var(--mg-bg-subtle)]" : ""}`}>
                  <div className="flex items-start justify-between gap-3">
                    <button
                      type="button"
                      className="text-left"
                      onClick={() => handleNotificationClick(item.id, unread, resolveNotificationLink(item))}
                    >
                      <p className="text-sm font-semibold text-[var(--mg-text-primary)]">{item.title}</p>
                      <p className="mt-1 text-sm text-[var(--mg-text-secondary)]">{item.body}</p>
                      <p className="mt-2 text-[11px] uppercase tracking-[0.08em] text-[var(--mg-text-muted)]">
                        {item.category} - {new Date(item.createdAt).toLocaleString()}
                      </p>
                    </button>
                    {unread && (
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
