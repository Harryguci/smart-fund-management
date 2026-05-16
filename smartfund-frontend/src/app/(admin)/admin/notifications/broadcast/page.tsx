"use client";

import { useEffect, useMemo, useState } from "react";
import { useSession } from "next-auth/react";
import { useQuery } from "@tanstack/react-query";
import { Megaphone, Search, User } from "lucide-react";
import { PageHeader } from "@/components/layout/page-header";
import { useNotificationBroadcastMutation } from "@/features/admin-ops/queries/use-notification-broadcast";
import { getRoles, searchUsers, type UserSummaryDto } from "@/lib/identity/iam-api";
import type { NotificationBroadcastTarget } from "@/lib/api/notifications-types";
import Link from "next/link";
import type { Route } from "next";

const SEVERITIES = ["Info", "Warning", "Critical"] as const;

export default function AdminNotificationBroadcastPage() {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  const [target, setTarget] = useState<NotificationBroadcastTarget>("all");
  const [title, setTitle] = useState("");
  const [body, setBody] = useState("");
  const [category, setCategory] = useState("Broadcast");
  const [severity, setSeverity] = useState<string>("Info");
  const [selectedRoleNames, setSelectedRoleNames] = useState<string[]>([]);
  const [userSearchInput, setUserSearchInput] = useState("");
  const [userSearch, setUserSearch] = useState("");
  const [selectedUser, setSelectedUser] = useState<UserSummaryDto | null>(null);
  const [feedback, setFeedback] = useState<{ type: "ok" | "err"; text: string } | null>(null);

  const broadcast = useNotificationBroadcastMutation();

  useEffect(() => {
    const t = setTimeout(() => setUserSearch(userSearchInput.trim()), 300);
    return () => clearTimeout(t);
  }, [userSearchInput]);

  const rolesQuery = useQuery({
    queryKey: ["iam-roles-broadcast", accessToken],
    queryFn: () => getRoles(accessToken),
    enabled: !!accessToken,
  });

  const usersQuery = useQuery({
    queryKey: ["iam-users-broadcast-search", userSearch, accessToken],
    queryFn: () => searchUsers(userSearch, accessToken),
    enabled: !!accessToken && userSearch.length >= 2,
  });

  const roleOptions = useMemo(() => rolesQuery.data?.items ?? [], [rolesQuery.data?.items]);

  const toggleRole = (name: string) => {
    setSelectedRoleNames((prev) =>
      prev.includes(name) ? prev.filter((x) => x !== name) : [...prev, name],
    );
  };

  const onSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    setFeedback(null);
    if (!accessToken) return;

    const payload = {
      target,
      title: title.trim(),
      body: body.trim(),
      category: category.trim() || "Broadcast",
      severity: severity.trim() || "Info",
      ...(target === "roles" ? { roleNames: selectedRoleNames } : {}),
      ...(target === "user" && selectedUser ? { userId: selectedUser.id } : {}),
    };

    if (payload.title.length === 0 || payload.body.length === 0) {
      setFeedback({ type: "err", text: "Title and body are required." });
      return;
    }
    if (target === "roles" && selectedRoleNames.length === 0) {
      setFeedback({ type: "err", text: "Select at least one role." });
      return;
    }
    if (target === "user" && !selectedUser) {
      setFeedback({ type: "err", text: "Select a user." });
      return;
    }

    broadcast.mutate(payload, {
      onSuccess: (res) => {
        setFeedback({
          type: "ok",
          text: `Sent. Recipients written: ${res.recipientsWritten}.`,
        });
        setTitle("");
        setBody("");
        setSelectedRoleNames([]);
        setSelectedUser(null);
        setUserSearchInput("");
      },
      onError: (err: unknown) => {
        const msg = err instanceof Error ? err.message : "Broadcast failed.";
        setFeedback({ type: "err", text: msg });
      },
    });
  };

  const users = usersQuery.data?.items ?? [];

  return (
    <div className="space-y-8">
      <PageHeader
        title="Notification broadcast"
        description="Send in-app notifications to all configured roles, specific roles, or one user."
        action={
          <Link href={"/admin/notifications" as Route} className="mg-btn-secondary py-2.5 px-5 text-sm">
            Back to inbox
          </Link>
        }
      />

      <div className="mg-card p-6 space-y-6">
        <div className="flex items-start gap-3 rounded-xl border border-amber-500/25 bg-amber-500/5 p-4 text-sm text-[var(--mg-text-secondary)]">
          <Megaphone className="mt-0.5 shrink-0 text-amber-400" size={18} />
          <div>
            <p className="font-semibold text-[var(--mg-text-primary)]">Role-targeted and “all users” behavior</p>
            <p className="mt-1">
              Messages to a role (or “all users”, which uses configured roles such as Investor) are stored as one row
              per role. If one recipient marks the message read, it appears read for everyone in that role.
            </p>
            <p className="mt-2">User-targeted messages have independent read state per user.</p>
          </div>
        </div>

        {feedback && (
          <p
            className={`text-sm font-medium ${feedback.type === "ok" ? "text-[var(--mg-success)]" : "text-red-400"}`}
            role="status"
          >
            {feedback.text}
          </p>
        )}

        <form onSubmit={onSubmit} className="space-y-6">
          <fieldset className="space-y-3">
            <legend className="text-xs font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">Audience</legend>
            <div className="flex flex-wrap gap-4">
              <label className="flex cursor-pointer items-center gap-2 text-sm">
                <input
                  type="radio"
                  name="target"
                  checked={target === "all"}
                  onChange={() => setTarget("all")}
                  className="accent-[var(--mg-accent-start)]"
                />
                All users (configured roles, e.g. investors)
              </label>
              <label className="flex cursor-pointer items-center gap-2 text-sm">
                <input
                  type="radio"
                  name="target"
                  checked={target === "roles"}
                  onChange={() => setTarget("roles")}
                  className="accent-[var(--mg-accent-start)]"
                />
                Specific roles
              </label>
              <label className="flex cursor-pointer items-center gap-2 text-sm">
                <input
                  type="radio"
                  name="target"
                  checked={target === "user"}
                  onChange={() => setTarget("user")}
                  className="accent-[var(--mg-accent-start)]"
                />
                Specific user
              </label>
            </div>
          </fieldset>

          {target === "roles" && (
            <div className="space-y-2">
              <label className="text-xs font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">Roles</label>
              {rolesQuery.isLoading ? (
                <p className="text-sm text-[var(--mg-text-muted)]">Loading roles…</p>
              ) : (
                <div className="flex max-h-48 flex-col gap-2 overflow-y-auto rounded-xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] p-3">
                  {roleOptions.length === 0 ? (
                    <p className="text-sm text-[var(--mg-text-muted)]">No roles returned.</p>
                  ) : (
                    roleOptions.map((r) => (
                      <label key={r.id} className="flex cursor-pointer items-center gap-2 text-sm">
                        <input
                          type="checkbox"
                          checked={selectedRoleNames.includes(r.name)}
                          onChange={() => toggleRole(r.name)}
                          className="accent-[var(--mg-accent-start)]"
                        />
                        {r.name}
                      </label>
                    ))
                  )}
                </div>
              )}
            </div>
          )}

          {target === "user" && (
            <div className="space-y-3">
              <label className="text-xs font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">User</label>
              <div className="relative max-w-xl">
                <div className="pointer-events-none absolute inset-y-0 left-0 flex items-center pl-4">
                  <Search className="h-4 w-4 text-[var(--mg-text-muted)]" />
                </div>
                <input
                  type="text"
                  value={userSearchInput}
                  onChange={(e) => {
                    setUserSearchInput(e.target.value);
                    setSelectedUser(null);
                  }}
                  className="block w-full rounded-xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] py-2.5 pl-11 pr-4 text-sm text-[var(--mg-text-primary)] placeholder-[var(--mg-text-muted)] focus:border-[var(--mg-accent-start)] focus:outline-none focus:ring-1 focus:ring-[var(--mg-accent-start)]"
                  placeholder="Search users (email / username, min 2 chars)…"
                />
              </div>
              {selectedUser && (
                <div className="flex items-center gap-2 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 py-2 text-sm">
                  <User size={16} className="text-[var(--mg-accent-start)]" />
                  <span>{selectedUser.userName ?? selectedUser.email ?? selectedUser.id}</span>
                  <button type="button" className="ml-auto text-xs text-red-400 hover:underline" onClick={() => setSelectedUser(null)}>
                    Clear
                  </button>
                </div>
              )}
              {userSearch.length >= 2 && !selectedUser && users.length > 0 && (
                <ul className="max-h-48 overflow-y-auto rounded-xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)]">
                  {users.map((u) => (
                    <li key={u.id}>
                      <button
                        type="button"
                        className="w-full px-4 py-2 text-left text-sm hover:bg-[var(--mg-surface-hover)]"
                        onClick={() => {
                          setSelectedUser(u);
                          setUserSearchInput(u.userName ?? u.email ?? u.id);
                        }}
                      >
                        {u.userName ?? u.email} {u.email && u.userName ? `· ${u.email}` : ""}
                      </button>
                    </li>
                  ))}
                </ul>
              )}
            </div>
          )}

          <div className="grid gap-4 md:grid-cols-2">
            <div className="space-y-2 md:col-span-2">
              <label className="text-xs font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">Title</label>
              <input
                value={title}
                onChange={(e) => setTitle(e.target.value)}
                maxLength={200}
                required
                className="w-full rounded-xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-4 py-2.5 text-sm text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none focus:ring-1 focus:ring-[var(--mg-accent-start)]"
              />
            </div>
            <div className="space-y-2 md:col-span-2">
              <label className="text-xs font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">Body</label>
              <textarea
                value={body}
                onChange={(e) => setBody(e.target.value)}
                required
                rows={5}
                maxLength={8000}
                className="w-full rounded-xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-4 py-2.5 text-sm text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none focus:ring-1 focus:ring-[var(--mg-accent-start)]"
              />
            </div>
            <div className="space-y-2">
              <label className="text-xs font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">Category</label>
              <input
                value={category}
                onChange={(e) => setCategory(e.target.value)}
                maxLength={64}
                className="w-full rounded-xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-4 py-2.5 text-sm text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none focus:ring-1 focus:ring-[var(--mg-accent-start)]"
              />
            </div>
            <div className="space-y-2">
              <label className="text-xs font-bold uppercase tracking-widest text-[var(--mg-text-muted)]">Severity</label>
              <select
                value={severity}
                onChange={(e) => setSeverity(e.target.value)}
                className="w-full rounded-xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-4 py-2.5 text-sm text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none focus:ring-1 focus:ring-[var(--mg-accent-start)]"
              >
                {SEVERITIES.map((s) => (
                  <option key={s} value={s}>
                    {s}
                  </option>
                ))}
              </select>
            </div>
          </div>

          <button
            type="submit"
            disabled={broadcast.isPending || !accessToken}
            className="mg-btn-primary py-3 px-6 text-sm font-semibold disabled:opacity-40"
          >
            {broadcast.isPending ? "Sending…" : "Send notification"}
          </button>
        </form>
      </div>
    </div>
  );
}
