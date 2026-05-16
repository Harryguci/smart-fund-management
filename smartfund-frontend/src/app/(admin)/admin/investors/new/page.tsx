"use client";

import { useEffect, useMemo, useState } from "react";
import { useRouter } from "next/navigation";
import type { Route } from "next";
import { useSession } from "next-auth/react";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { PageHeader } from "@/components/layout/page-header";
import { AlertTriangle, Search, UserPlus, Save } from "lucide-react";
import {
  createInvestorProfileAdmin,
  type AdminCreateInvestorDto,
} from "@/lib/api/admin-investors";
import {
  createIdentityUser,
  searchUsers,
  updateUserRoles,
  type CreateIdentityUserInput,
  type UserSummaryDto,
} from "@/lib/identity/iam-api";

type FormState = Omit<AdminCreateInvestorDto, "userId"> & { userId?: string };

export default function AdminCreateInvestorPage() {
  const router = useRouter();
  const queryClient = useQueryClient();
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  const [userSearchInput, setUserSearchInput] = useState("");
  const [userSearch, setUserSearch] = useState("");
  const [selectedUser, setSelectedUser] = useState<UserSummaryDto | null>(null);
  const [createAccount, setCreateAccount] = useState<{
    email: string;
    userName: string;
    name: string;
    surname: string;
    phoneNumber: string;
    password: string;
    confirmPassword: string;
    forcePasswordChange: boolean;
  }>({
    email: "",
    userName: "",
    name: "",
    surname: "",
    phoneNumber: "",
    password: "",
    confirmPassword: "",
    forcePasswordChange: true,
  });

  const [form, setForm] = useState<FormState>({
    fullName: "",
    dateOfBirth: "",
    identityNumber: "",
    email: "",
    phone: "",
    address: {
      street: "",
      city: "",
      province: "",
      postalCode: "",
      country: "",
    },
  });

  useEffect(() => {
    const t = setTimeout(() => setUserSearch(userSearchInput.trim()), 300);
    return () => clearTimeout(t);
  }, [userSearchInput]);

  const { data: userSearchResult, isLoading: isLoadingUsers } = useQuery({
    queryKey: ["iam-users-search", userSearch, accessToken],
    queryFn: () => searchUsers(userSearch, accessToken),
    enabled: !!accessToken && userSearch.length >= 2,
  });

  const users = userSearchResult?.items ?? [];

  useEffect(() => {
    const email = userSearch.includes("@") ? userSearch : "";
    if (!email) return;
    const userName = email.split("@")[0] ?? "";
    setCreateAccount((prev) => ({
      ...prev,
      email,
      userName: prev.userName || userName,
    }));
  }, [userSearch]);

  const createAccountMutation = useMutation({
    mutationFn: async (input: CreateIdentityUserInput) => {
      const created = await createIdentityUser(input, accessToken);
      await updateUserRoles(created.id, ["Investor"], accessToken);
      return created;
    },
    onSuccess: (created) => {
      const selected: UserSummaryDto = {
        id: created.id,
        userName: created.userName,
        email: created.email,
      };
      selectUser(selected);
    },
  });

  const createMutation = useMutation({
    mutationFn: (data: AdminCreateInvestorDto) => createInvestorProfileAdmin(data, accessToken!),
    onSuccess: (created) => {
      queryClient.invalidateQueries({ queryKey: ["adminInvestors"] });
      queryClient.setQueryData(["adminInvestor", created.id], created);
      router.push((`/admin/investors/${created.id}` as unknown) as Route);
    },
  });

  const isValid = useMemo(() => {
    return (
      !!selectedUser?.id &&
      form.fullName.trim().length > 0 &&
      form.dateOfBirth.trim().length > 0 &&
      form.identityNumber.trim().length > 0 &&
      form.email.trim().length > 0 &&
      form.phone.trim().length > 0
    );
  }, [form, selectedUser]);

  const selectUser = (u: UserSummaryDto) => {
    setSelectedUser(u);
    setForm((prev) => ({
      ...prev,
      fullName: prev.fullName || u.userName || "",
      email: prev.email || u.email || "",
    }));
    setUserSearchInput(u.email || u.userName || "");
  };

  const onChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    const { name, value } = e.target;
    if (name.startsWith("address.")) {
      const key = name.split(".")[1] as keyof FormState["address"];
      setForm((prev) => ({ ...prev, address: { ...prev.address, [key]: value } }));
      return;
    }
    setForm((prev) => ({ ...prev, [name]: value }));
  };

  const onSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    if (!accessToken || !selectedUser?.id || !isValid) return;
    createMutation.mutate({
      userId: selectedUser.id,
      fullName: form.fullName,
      dateOfBirth: form.dateOfBirth,
      identityNumber: form.identityNumber,
      email: form.email,
      phone: form.phone,
      address: form.address,
    });
  };

  return (
    <div className="space-y-8">
      <PageHeader
        title="Create Investor Profile"
        description="Create a new investor profile for an existing Identity user."
      />

      <div className="mg-card">
        <div className="flex items-center gap-3 mb-6">
          <div className="w-10 h-10 rounded-xl bg-[var(--mg-accent-start)]/10 border border-[var(--mg-accent-start)]/20 flex items-center justify-center text-[var(--mg-accent-start)]">
            <UserPlus className="w-5 h-5" />
          </div>
          <div>
            <div className="text-sm font-bold text-[var(--mg-text-primary)]">Select user</div>
            <div className="text-xs text-[var(--mg-text-muted)] font-medium">
              Search by email/username and pick one user.
            </div>
          </div>
        </div>

        <div className="relative max-w-xl">
          <div className="pointer-events-none absolute inset-y-0 left-0 flex items-center pl-4">
            <Search className="h-4 w-4 text-[var(--mg-text-muted)]" />
          </div>
          <input
            type="text"
            value={userSearchInput}
            onChange={(e) => setUserSearchInput(e.target.value)}
            className="block w-full rounded-xl border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] py-2.5 pl-11 pr-4 text-sm text-[var(--mg-text-primary)] placeholder-[var(--mg-text-muted)] focus:border-[var(--mg-accent-start)] focus:outline-none focus:ring-1 focus:ring-[var(--mg-accent-start)] transition-all"
            placeholder="Search Identity users (email/username)..."
          />
        </div>

        {userSearch.length >= 2 && (
          <div className="mt-4 border border-[var(--mg-border-ghost)] rounded-xl overflow-hidden bg-[var(--mg-bg-subtle)]">
            {isLoadingUsers ? (
              <div className="px-4 py-3 text-sm text-[var(--mg-text-muted)]">Searching...</div>
            ) : users.length === 0 ? (
              <div className="p-4 space-y-4">
                <div className="text-sm text-[var(--mg-text-muted)]">No users found.</div>

                <div className="rounded-xl border border-amber-500/20 bg-amber-500/5 p-4">
                  <div className="flex items-start gap-3">
                    <AlertTriangle className="w-5 h-5 text-amber-400 mt-0.5" />
                    <div className="space-y-1">
                      <div className="text-sm font-bold text-[var(--mg-text-primary)]">Create new account</div>
                      <div className="text-xs text-[var(--mg-text-secondary)]">
                        Create a new Identity account with a temporary password. The user will be forced to change password on first login.
                      </div>
                    </div>
                  </div>

                  <div className="mt-4 grid grid-cols-1 gap-4 md:grid-cols-2">
                    <Field label="Email" name="create.email" value={createAccount.email} onChange={(e) => {
                      const v = e.target.value;
                      setCreateAccount((p) => ({
                        ...p,
                        email: v,
                        userName: p.userName || (v.split("@")[0] ?? ""),
                      }));
                    }} required />
                    <Field label="UserName" name="create.userName" value={createAccount.userName} onChange={(e) => {
                      const v = e.target.value;
                      setCreateAccount((p) => ({ ...p, userName: v }));
                    }} required />
                    <Field label="Name" name="create.name" value={createAccount.name} onChange={(e) => setCreateAccount((p) => ({ ...p, name: e.target.value }))} />
                    <Field label="Surname" name="create.surname" value={createAccount.surname} onChange={(e) => setCreateAccount((p) => ({ ...p, surname: e.target.value }))} />
                    <Field label="Phone (optional)" name="create.phoneNumber" value={createAccount.phoneNumber} onChange={(e) => setCreateAccount((p) => ({ ...p, phoneNumber: e.target.value }))} className="md:col-span-2" />
                    <Field label="Temporary password" name="create.password" type="password" value={createAccount.password} onChange={(e) => setCreateAccount((p) => ({ ...p, password: e.target.value }))} required />
                    <Field label="Confirm password" name="create.confirmPassword" type="password" value={createAccount.confirmPassword} onChange={(e) => setCreateAccount((p) => ({ ...p, confirmPassword: e.target.value }))} required />
                  </div>

                  <label className="mt-4 flex items-center gap-2 text-xs text-[var(--mg-text-secondary)]">
                    <input
                      type="checkbox"
                      className="h-3 w-3"
                      checked={createAccount.forcePasswordChange}
                      onChange={(e) => setCreateAccount((p) => ({ ...p, forcePasswordChange: e.target.checked }))}
                    />
                    Force password change on next login
                  </label>

                  {createAccountMutation.isError && (
                    <div className="mt-3 text-xs text-rose-300">
                      Failed to create account or assign role. Please check if email/username already exists.
                    </div>
                  )}

                  <div className="mt-4 flex justify-end">
                    <button
                      type="button"
                      disabled={
                        createAccountMutation.isPending ||
                        !createAccount.email.trim() ||
                        !createAccount.userName.trim() ||
                        !createAccount.password ||
                        createAccount.password !== createAccount.confirmPassword
                      }
                      onClick={() =>
                        createAccountMutation.mutate({
                          userName: createAccount.userName.trim(),
                          name: createAccount.name.trim() || undefined,
                          surname: createAccount.surname.trim() || undefined,
                          email: createAccount.email.trim(),
                          phoneNumber: createAccount.phoneNumber.trim() || undefined,
                          isActive: true,
                          password: createAccount.password,
                          shouldChangePasswordOnNextLogin: createAccount.forcePasswordChange,
                        })
                      }
                      className="mg-btn-primary py-2 px-4 text-xs disabled:opacity-40"
                    >
                      {createAccountMutation.isPending ? "Creating account..." : "Create account"}
                    </button>
                  </div>
                </div>
              </div>
            ) : (
              <div className="divide-y divide-[var(--mg-border-ghost)]">
                {users.slice(0, 6).map((u) => (
                  <button
                    key={u.id}
                    type="button"
                    onClick={() => selectUser(u)}
                    className="w-full text-left px-4 py-3 hover:bg-[var(--mg-surface-hover)] transition-colors"
                  >
                    <div className="text-sm font-bold text-[var(--mg-text-primary)]">{u.userName}</div>
                    <div className="text-xs text-[var(--mg-text-secondary)]">{u.email}</div>
                  </button>
                ))}
              </div>
            )}
          </div>
        )}

        {selectedUser && (
          <div className="mt-4 text-xs text-[var(--mg-text-secondary)]">
            Selected: <span className="text-[var(--mg-text-primary)] font-semibold">{selectedUser.userName}</span>{" "}
            <span className="mg-data">({selectedUser.id})</span>
          </div>
        )}
      </div>

      <form onSubmit={onSubmit} className="mg-card space-y-8">
        <div className="grid grid-cols-1 gap-6 md:grid-cols-2">
          <Field label="Full Name" name="fullName" value={form.fullName} onChange={onChange} required />
          <Field label="Email" name="email" type="email" value={form.email} onChange={onChange} required />
          <Field label="Date of Birth" name="dateOfBirth" type="date" value={form.dateOfBirth} onChange={onChange} required />
          <Field label="Identity Number" name="identityNumber" value={form.identityNumber} onChange={onChange} required />
          <Field label="Phone" name="phone" value={form.phone} onChange={onChange} required className="md:col-span-2" />
        </div>

        <div className="pt-6 border-t border-[var(--mg-border-ghost)]">
          <div className="text-xs font-bold text-[var(--mg-text-primary)] uppercase tracking-widest mb-4">
            Address
          </div>
          <div className="grid grid-cols-1 gap-6 md:grid-cols-2">
            <Field label="Street" name="address.street" value={form.address.street ?? ""} onChange={onChange} className="md:col-span-2" />
            <Field label="City" name="address.city" value={form.address.city ?? ""} onChange={onChange} />
            <Field label="Province/State" name="address.province" value={form.address.province ?? ""} onChange={onChange} />
            <Field label="Postal Code" name="address.postalCode" value={form.address.postalCode ?? ""} onChange={onChange} />
            <Field label="Country" name="address.country" value={form.address.country ?? ""} onChange={onChange} />
          </div>
        </div>

        {createMutation.isError && (
          <div className="rounded-xl border border-rose-500/20 bg-rose-500/5 p-4 text-sm text-rose-300">
            Failed to create investor profile. Please verify the data and try again.
          </div>
        )}

        <div className="flex justify-end gap-2">
          <button
            type="button"
            className="mg-btn-secondary py-2.5 px-5 text-sm"
            onClick={() => router.push(("/admin/investors" as unknown) as Route)}
          >
            Cancel
          </button>
          <button
            type="submit"
            disabled={!isValid || createMutation.isPending}
            className="mg-btn-primary py-2.5 px-5 text-sm flex items-center gap-2 disabled:opacity-40"
          >
            {createMutation.isPending ? "Creating..." : "Create"}
            <Save className="w-4 h-4" />
          </button>
        </div>
      </form>
    </div>
  );
}

function Field(props: {
  label: string;
  name: string;
  value: string;
  onChange: (e: React.ChangeEvent<HTMLInputElement>) => void;
  type?: string;
  required?: boolean;
  className?: string;
}) {
  return (
    <div className={props.className}>
      <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest pl-1">
        {props.label}
      </label>
      <input
        type={props.type ?? "text"}
        name={props.name}
        value={props.value}
        required={props.required}
        onChange={props.onChange}
        className="mt-2 h-11 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-sm text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
      />
    </div>
  );
}

