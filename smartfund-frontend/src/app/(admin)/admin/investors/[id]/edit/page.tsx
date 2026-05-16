"use client";

import { useMemo, useState } from "react";
import { useParams, useRouter } from "next/navigation";
import type { Route } from "next";
import { useSession } from "next-auth/react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import Link from "next/link";
import { AlertTriangle, ArrowLeft, Save } from "lucide-react";
import { PageHeader } from "@/components/layout/page-header";
import { useAdminInvestorDetail } from "@/features/admin/queries/use-admin-investors";
import {
  linkInvestorUserAdmin,
  updateInvestorProfileAdmin,
  type AdminUpdateInvestorDto,
} from "@/lib/api/admin-investors";
import {
  createIdentityUser,
  getIdentityUser,
  updateUserRoles,
  type CreateIdentityUserInput,
} from "@/lib/identity/iam-api";

export default function AdminEditInvestorPage() {
  const params = useParams();
  const id = params.id as string;
  const router = useRouter();
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  const { data: investor, isLoading, error } = useAdminInvestorDetail(id);

  if (isLoading) {
    return <div className="p-6 text-sm text-[var(--mg-text-muted)]">Loading investor...</div>;
  }

  if (error || !investor) {
    return (
      <div className="p-6">
        <div className="mg-card border-rose-500/30 bg-rose-500/5 text-rose-200">
          Failed to load investor profile.
        </div>
        <button
          type="button"
          className="mt-6 inline-flex items-center text-sm font-bold text-[var(--mg-accent-start)] hover:underline"
          onClick={() => router.back()}
        >
          <ArrowLeft className="mr-2 h-4 w-4" /> Go Back
        </button>
      </div>
    );
  }

  return (
    <AdminEditInvestorInner
      key={investor.id}
      investor={investor}
      accessToken={accessToken}
      onDone={() => router.push((`/admin/investors/${id}` as unknown) as Route)}
    />
  );
}

function AdminEditInvestorInner(props: {
  investor: {
    id: string;
    userId: string;
    fullName: string;
    dateOfBirth: string;
    identityNumber: string;
    email: string;
    phone: string;
    address?: {
      street?: string;
      city?: string;
      province?: string;
      postalCode?: string;
      country?: string;
    };
  };
  accessToken?: string;
  onDone: () => void;
}) {
  const router = useRouter();
  const queryClient = useQueryClient();

  const linkedIdentityUserQuery = useQuery({
    queryKey: ["iam-identity-user", props.investor.userId, props.accessToken],
    queryFn: () => getIdentityUser(props.investor.userId, props.accessToken),
    enabled: !!props.accessToken && !!props.investor.userId,
  });
  const linkedIdentityUser = linkedIdentityUserQuery.data;

  const [accountForm, setAccountForm] = useState({
    email: props.investor.email ?? "",
    userName: props.investor.email ? props.investor.email.split("@")[0] : "",
    name: props.investor.fullName ? props.investor.fullName.split(" ")[0] : "",
    surname: props.investor.fullName ? props.investor.fullName.split(" ").slice(1).join(" ") : "",
    phoneNumber: props.investor.phone ?? "",
    password: "",
    confirmPassword: "",
    forcePasswordChange: true,
  });

  const [form, setForm] = useState<AdminUpdateInvestorDto>({
    fullName: props.investor.fullName ?? "",
    dateOfBirth: props.investor.dateOfBirth ? props.investor.dateOfBirth.slice(0, 10) : "",
    email: props.investor.email ?? "",
    phone: props.investor.phone ?? "",
    address: {
      street: props.investor.address?.street ?? "",
      city: props.investor.address?.city ?? "",
      province: props.investor.address?.province ?? "",
      postalCode: props.investor.address?.postalCode ?? "",
      country: props.investor.address?.country ?? "",
    },
  });

  const updateMutation = useMutation({
    mutationFn: (data: AdminUpdateInvestorDto) =>
      updateInvestorProfileAdmin(props.investor.id, data, props.accessToken!),
    onSuccess: (updated) => {
      queryClient.setQueryData(["adminInvestor", props.investor.id], updated);
      queryClient.invalidateQueries({ queryKey: ["adminInvestors"] });
      props.onDone();
    },
  });

  const relinkMutation = useMutation({
    mutationFn: async (input: CreateIdentityUserInput) => {
      const created = await createIdentityUser(input, props.accessToken);
      await updateUserRoles(created.id, ["Investor"], props.accessToken);
      return await linkInvestorUserAdmin(props.investor.id, created.id, props.accessToken!);
    },
    onSuccess: (updatedInvestor) => {
      queryClient.setQueryData(["adminInvestor", props.investor.id], updatedInvestor);
      queryClient.invalidateQueries({ queryKey: ["adminInvestors"] });
      queryClient.invalidateQueries({ queryKey: ["iam-identity-user", updatedInvestor.userId] });
    },
  });

  const isValid = useMemo(() => {
    return (
      form.fullName.trim().length > 0 &&
      form.dateOfBirth.trim().length > 0 &&
      form.email.trim().length > 0 &&
      form.phone.trim().length > 0
    );
  }, [form]);

  const onChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    const { name, value } = e.target;
    if (name.startsWith("address.")) {
      const key = name.split(".")[1] as keyof AdminUpdateInvestorDto["address"];
      setForm((prev) => ({ ...prev, address: { ...prev.address, [key]: value } }));
      return;
    }
    setForm((prev) => ({ ...prev, [name]: value }));
  };

  const onSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    if (!props.accessToken || !isValid) return;
    updateMutation.mutate(form);
  };

  return (
    <div className="space-y-8">
      <Link
        href={(("/admin/investors/" + props.investor.id) as unknown) as Route}
        className="inline-flex items-center text-xs font-bold text-[var(--mg-text-muted)] uppercase tracking-widest hover:text-[var(--mg-text-primary)] transition-colors group"
      >
        <ArrowLeft className="mr-2 h-3.5 w-3.5 group-hover:-translate-x-1 transition-transform" />
        Back to Details
      </Link>

      <PageHeader
        title={`Edit: ${props.investor.fullName}`}
        description={`Investor ID: ${props.investor.id}`}
      />

      <div className="mg-card">
        <div className="text-xs font-bold text-[var(--mg-text-primary)] uppercase tracking-widest">Linked account</div>
        <div className="mt-3 text-sm text-[var(--mg-text-secondary)]">
          UserId: <span className="text-[var(--mg-text-primary)] mg-data">{props.investor.userId}</span>
        </div>

        {!props.accessToken ? (
          <div className="mt-3 text-xs text-[var(--mg-text-muted)]">
            Unable to verify linked Identity account (missing access token).
          </div>
        ) : linkedIdentityUserQuery.isLoading ? (
          <div className="mt-3 text-xs text-[var(--mg-text-muted)]">
            Checking linked Identity account...
          </div>
        ) : linkedIdentityUser ? (
          <div className="mt-2 text-xs text-[var(--mg-text-secondary)]">
            Linked user: <span className="text-[var(--mg-text-primary)] font-semibold">{linkedIdentityUser.userName}</span>{" "}
            <span className="text-[var(--mg-text-muted)]">({linkedIdentityUser.email})</span>
          </div>
        ) : (
          <div className="mt-4 rounded-xl border border-amber-500/20 bg-amber-500/5 p-4">
            <div className="flex items-start gap-3">
              <AlertTriangle className="w-5 h-5 text-amber-400 mt-0.5" />
              <div className="space-y-1">
                <div className="text-sm font-bold text-[var(--mg-text-primary)]">Missing Identity account</div>
                <div className="text-xs text-[var(--mg-text-secondary)]">
                  Create a new account and re-link this investor profile to the new userId.
                </div>
              </div>
            </div>

            <div className="mt-4 grid grid-cols-1 gap-4 md:grid-cols-2">
              <Field
                label="Email"
                name="link.email"
                value={accountForm.email}
                onChange={(e) =>
                  setAccountForm((p) => ({
                    ...p,
                    email: e.target.value,
                    userName: p.userName || (e.target.value.split("@")[0] ?? ""),
                  }))
                }
                required
              />
              <Field
                label="UserName"
                name="link.userName"
                value={accountForm.userName}
                onChange={(e) => setAccountForm((p) => ({ ...p, userName: e.target.value }))}
                required
              />
              <Field
                label="Name"
                name="link.name"
                value={accountForm.name}
                onChange={(e) => setAccountForm((p) => ({ ...p, name: e.target.value }))}
              />
              <Field
                label="Surname"
                name="link.surname"
                value={accountForm.surname}
                onChange={(e) => setAccountForm((p) => ({ ...p, surname: e.target.value }))}
              />
              <Field
                label="Phone (optional)"
                name="link.phoneNumber"
                value={accountForm.phoneNumber}
                onChange={(e) =>
                  setAccountForm((p) => ({ ...p, phoneNumber: e.target.value }))
                }
                className="md:col-span-2"
              />
              <Field
                label="Temporary password"
                name="link.password"
                type="password"
                value={accountForm.password}
                onChange={(e) => setAccountForm((p) => ({ ...p, password: e.target.value }))}
                required
              />
              <Field
                label="Confirm password"
                name="link.confirmPassword"
                type="password"
                value={accountForm.confirmPassword}
                onChange={(e) =>
                  setAccountForm((p) => ({ ...p, confirmPassword: e.target.value }))
                }
                required
              />
            </div>

            <label className="mt-4 flex items-center gap-2 text-xs text-[var(--mg-text-secondary)]">
              <input
                type="checkbox"
                className="h-3 w-3"
                checked={accountForm.forcePasswordChange}
                onChange={(e) =>
                  setAccountForm((p) => ({ ...p, forcePasswordChange: e.target.checked }))
                }
              />
              Force password change on next login
            </label>

            {relinkMutation.isError && (
              <div className="mt-3 text-xs text-rose-300">
                Failed to create account / assign role / re-link profile. Check if email/username already exists or if the new userId already has a profile.
              </div>
            )}

            <div className="mt-4 flex justify-end">
              <button
                type="button"
                disabled={
                  relinkMutation.isPending ||
                  !accountForm.email.trim() ||
                  !accountForm.userName.trim() ||
                  !accountForm.password ||
                  accountForm.password !== accountForm.confirmPassword
                }
                onClick={() =>
                  relinkMutation.mutate({
                    userName: accountForm.userName.trim(),
                    name: accountForm.name.trim() || undefined,
                    surname: accountForm.surname.trim() || undefined,
                    email: accountForm.email.trim(),
                    phoneNumber: accountForm.phoneNumber.trim() || undefined,
                    isActive: true,
                    password: accountForm.password,
                    shouldChangePasswordOnNextLogin: accountForm.forcePasswordChange,
                  })
                }
                className="mg-btn-primary py-2 px-4 text-xs disabled:opacity-40"
              >
                {relinkMutation.isPending ? "Creating & relinking..." : "Create & relink"}
              </button>
            </div>
          </div>
        )}
      </div>

      <form onSubmit={onSubmit} className="mg-card space-y-8">
        <div className="grid grid-cols-1 gap-6 md:grid-cols-2">
          <Field label="Full Name" name="fullName" value={form.fullName} onChange={onChange} required />
          <Field label="Email" name="email" type="email" value={form.email} onChange={onChange} required />
          <Field label="Date of Birth" name="dateOfBirth" type="date" value={form.dateOfBirth} onChange={onChange} required />

          <div>
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest pl-1">
              Identity Number (read-only)
            </label>
            <input
              value={props.investor.identityNumber ?? ""}
              disabled
              className="mt-2 h-11 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-sm text-[var(--mg-text-primary)]/60"
            />
          </div>

          <Field label="Phone" name="phone" value={form.phone} onChange={onChange} required className="md:col-span-2" />
        </div>

        <div className="pt-6 border-t border-[var(--mg-border-ghost)]">
          <div className="text-xs font-bold text-[var(--mg-text-primary)] uppercase tracking-widest mb-4">Address</div>
          <div className="grid grid-cols-1 gap-6 md:grid-cols-2">
            <Field label="Street" name="address.street" value={form.address.street ?? ""} onChange={onChange} className="md:col-span-2" />
            <Field label="City" name="address.city" value={form.address.city ?? ""} onChange={onChange} />
            <Field label="Province/State" name="address.province" value={form.address.province ?? ""} onChange={onChange} />
            <Field label="Postal Code" name="address.postalCode" value={form.address.postalCode ?? ""} onChange={onChange} />
            <Field label="Country" name="address.country" value={form.address.country ?? ""} onChange={onChange} />
          </div>
        </div>

        {updateMutation.isError && (
          <div className="rounded-xl border border-rose-500/20 bg-rose-500/5 p-4 text-sm text-rose-300">
            Failed to update investor profile. Please try again.
          </div>
        )}

        <div className="flex justify-end gap-2">
          <button
            type="button"
            className="mg-btn-secondary py-2.5 px-5 text-sm"
            onClick={() =>
              router.push((`/admin/investors/${props.investor.id}` as unknown) as Route)
            }
          >
            Cancel
          </button>
          <button
            type="submit"
            disabled={!isValid || updateMutation.isPending}
            className="mg-btn-primary py-2.5 px-5 text-sm flex items-center gap-2 disabled:opacity-40"
          >
            {updateMutation.isPending ? "Saving..." : "Save changes"}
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

