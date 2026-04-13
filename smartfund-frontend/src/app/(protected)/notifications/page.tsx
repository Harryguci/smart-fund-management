"use client";

import { useMemo, useState } from "react";
import { Bell, CheckCheck } from "lucide-react";
import { useMarkAllNotificationsRead, useMarkNotificationRead, useMyNotifications } from "@/features/investor/queries/use-notifications";

export default function InvestorNotificationsPage() {
  const [unreadOnly, setUnreadOnly] = useState(false);
  const { data, isLoading } = useMyNotifications({ unreadOnly, limit: 50, offset: 0 });
  const markRead = useMarkNotificationRead();
  const markAllRead = useMarkAllNotificationsRead();
  const items = data?.items ?? [];
  const unreadCount = useMemo(() => items.filter((x) => !x.readAt).length, [items]);

  return (
    <section className="space-y-5">
      <div className="flex items-center justify-between gap-3">
        <div>
          <h2 className="text-2xl font-semibold text-[var(--mg-text-primary)]">Notifications</h2>
          <p className="text-sm text-[var(--mg-text-secondary)]">Investor notifications and important account events.</p>
        </div>
        <div className="flex items-center gap-2">
          <button type="button" className="mg-btn-secondary py-2 px-4 text-xs" onClick={() => setUnreadOnly((v) => !v)}>
            {unreadOnly ? "Show all" : "Show unread"}
          </button>
          <button
            type="button"
            className="mg-btn-primary py-2 px-4 text-xs inline-flex items-center gap-1.5"
            onClick={() => markAllRead.mutate()}
            disabled={markAllRead.isPending || unreadCount === 0}
          >
            <CheckCheck size={14} />
            Mark all read
          </button>
        </div>
      </div>

      <div className="mg-card p-0 overflow-hidden">
        {isLoading ? (
          <div className="p-6 text-sm text-[var(--mg-text-secondary)]">Loading notifications...</div>
        ) : items.length === 0 ? (
          <div className="p-8 text-center text-[var(--mg-text-secondary)]">
            <Bell className="mx-auto mb-3 opacity-70" size={18} />
            No notifications available.
          </div>
        ) : (
          <ul className="divide-y divide-[var(--mg-border-ghost)]">
            {items.map((item) => {
              const unread = !item.readAt;
              return (
                <li key={item.id} className={`p-4 md:p-5 ${unread ? "bg-[var(--mg-bg-subtle)]" : ""}`}>
                  <div className="flex items-start justify-between gap-3">
                    <div>
                      <p className="text-sm font-semibold text-[var(--mg-text-primary)]">{item.title}</p>
                      <p className="mt-1 text-sm text-[var(--mg-text-secondary)]">{item.body}</p>
                      <p className="mt-2 text-[11px] uppercase tracking-[0.08em] text-[var(--mg-text-muted)]">
                        {item.category} - {new Date(item.createdAt).toLocaleString()}
                      </p>
                    </div>
                    {unread && (
                      <button
                        type="button"
                        onClick={() => markRead.mutate(item.id)}
                        className="text-xs text-[var(--mg-accent-start)] hover:underline"
                      >
                        Mark read
                      </button>
                    )}
                  </div>
                </li>
              );
            })}
          </ul>
        )}
      </div>
    </section>
  );
}
