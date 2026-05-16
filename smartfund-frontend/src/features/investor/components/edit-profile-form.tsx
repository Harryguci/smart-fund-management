"use client";

import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { z } from "zod";
import { useSession } from "next-auth/react";
import {
  useInvestorProfile,
  useUpdateInvestorProfile,
} from "@/features/investor/queries/use-investor-queries";
import { useEffect } from "react";
import {
  Phone,
  MapPin,
  Globe,
  Building,
  Save,
  AlertCircle,
  CheckCircle2,
} from "lucide-react";
import { ApiError, mapApiError } from "@/lib/api/errors";

const updateProfileSchema = z.object({
  phone: z.string().min(8, "Phone number is too short"),
  address: z.object({
    street: z.string().optional(),
    city: z.string().optional(),
    province: z.string().optional(),
    postalCode: z.string().optional(),
    country: z.string().optional(),
  }),
});

type UpdateProfileValues = z.infer<typeof updateProfileSchema>;

export function EditProfileForm() {
  const { data: session } = useSession();
  const userId = session?.user?.id;

  const { data: profile, isLoading } = useInvestorProfile(userId);
  const updateMutation = useUpdateInvestorProfile();

  const form = useForm<UpdateProfileValues>({
    resolver: zodResolver(updateProfileSchema),
    defaultValues: {
      phone: "",
      address: {
        street: "",
        city: "",
        province: "",
        postalCode: "",
        country: "",
      },
    },
  });

  useEffect(() => {
    if (profile) {
      form.reset({
        phone: profile.phone || "",
        address: {
          street: profile.address?.street || "",
          city: profile.address?.city || "",
          province: profile.address?.province || "",
          postalCode: profile.address?.postalCode || "",
          country: profile.address?.country || "",
        },
      });
    }
  }, [profile, form]);

  const onSubmit = (values: UpdateProfileValues) => {
    if (!profile) return;

    updateMutation.mutate({
      id: profile.id,
      data: values,
    });
  };

  if (isLoading || !profile) {
    return (
      <div className="mg-card animate-pulse space-y-4">
        <div className="h-6 w-48 bg-[var(--mg-bg-subtle)] rounded-md" />
        <div className="space-y-3">
          <div className="h-10 w-full bg-[var(--mg-bg-subtle)] rounded-md" />
          <div className="grid grid-cols-2 gap-4">
            <div className="h-10 w-full bg-[var(--mg-bg-subtle)] rounded-md" />
            <div className="h-10 w-full bg-[var(--mg-bg-subtle)] rounded-md" />
          </div>
        </div>
      </div>
    );
  }

  return (
    <div className="mg-card h-full">
      <div className="flex items-center gap-3 mb-8">
        <div className="w-10 h-10 rounded-xl bg-[var(--mg-accent-start)]/10 border border-[var(--mg-accent-start)]/20 flex items-center justify-center text-[var(--mg-accent-start)] shadow-[0_0_12px_rgba(var(--mg-accent-glow),0.2)]">
          <MapPin className="w-5 h-5" />
        </div>
        <div>
          <h3 className="text-xl font-bold text-[var(--mg-text-primary)] tracking-tight leading-none">
            Contact Information
          </h3>
          <p className="text-xs text-[var(--mg-text-muted)] mt-1.5 font-bold uppercase tracking-wider">
            Update your current residency
          </p>
        </div>
      </div>

      {updateMutation.isSuccess && (
        <div className="mb-6 rounded-xl border border-[var(--mg-success)]/20 bg-[var(--mg-success)]/5 p-4 text-xs font-bold text-[var(--mg-success)] flex items-center gap-2 animate-in fade-in slide-in-from-top-2">
          <CheckCircle2 className="w-4 h-4" />
          Profile updated successfully.
        </div>
      )}

      {updateMutation.isError && (
        <div className="mb-6 rounded-xl border border-rose-500/20 bg-rose-500/5 p-4 text-xs font-bold text-rose-300 flex items-center gap-2 animate-in fade-in slide-in-from-top-2">
          <AlertCircle className="w-4 h-4" />
          {updateMutation.error instanceof ApiError
            ? mapApiError(updateMutation.error.status, updateMutation.error.code)
            : "Failed to update profile. Please try again."}
        </div>
      )}

      <form onSubmit={form.handleSubmit(onSubmit)} className="space-y-6">
        <div className="space-y-2">
          <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest flex items-center gap-1.5 pl-1">
            <Phone className="w-3 h-3" /> Phone Number
          </label>
          <input
            {...form.register("phone")}
            placeholder="+1 (555) 000-0000"
            className="h-11 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-sm text-[var(--mg-text-primary)] placeholder-white/10 focus:border-[var(--mg-accent-start)] focus:outline-none transition-all shadow-inner"
          />
          {form.formState.errors.phone && (
            <p className="mt-1.5 text-[10px] font-bold text-rose-400 pl-1">
              {form.formState.errors.phone.message}
            </p>
          )}
        </div>

        <div className="grid grid-cols-1 gap-6 md:grid-cols-2">
          <div className="md:col-span-2 space-y-2">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest flex items-center gap-1.5 pl-1">
              <Building className="w-3 h-3" /> Street Address
            </label>
            <input
              {...form.register("address.street")}
              placeholder="123 Financial Way"
              className="h-11 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-sm text-[var(--mg-text-primary)] placeholder-white/10 focus:border-[var(--mg-accent-start)] focus:outline-none transition-all shadow-inner"
            />
          </div>

          <div className="space-y-2">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest flex items-center gap-1.5 pl-1">
              City
            </label>
            <input
              {...form.register("address.city")}
              placeholder="New York"
              className="h-11 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-sm text-[var(--mg-text-primary)] placeholder-white/10 focus:border-[var(--mg-accent-start)] focus:outline-none transition-all shadow-inner"
            />
          </div>

          <div className="space-y-2">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest flex items-center gap-1.5 pl-1">
              Province/State
            </label>
            <input
              {...form.register("address.province")}
              placeholder="NY"
              className="h-11 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-sm text-[var(--mg-text-primary)] placeholder-white/10 focus:border-[var(--mg-accent-start)] focus:outline-none transition-all shadow-inner"
            />
          </div>

          <div className="space-y-2">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest flex items-center gap-1.5 pl-1">
              Postal Code
            </label>
            <input
              {...form.register("address.postalCode")}
              placeholder="10001"
              className="h-11 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-sm text-[var(--mg-text-primary)] placeholder-white/10 focus:border-[var(--mg-accent-start)] focus:outline-none transition-all shadow-inner"
            />
          </div>

          <div className="space-y-2">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest flex items-center gap-1.5 pl-1 text-[var(--mg-text-primary)]">
              <Globe className="w-3 h-3 text-[var(--mg-accent-start)]" />{" "}
              Country
            </label>
            <input
              {...form.register("address.country")}
              placeholder="United States"
              className="h-11 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-sm text-[var(--mg-text-primary)] placeholder-white/10 focus:border-[var(--mg-accent-start)] focus:outline-none transition-all shadow-inner font-bold"
            />
          </div>
        </div>

        <div className="flex justify-end pt-4">
          <button
            type="submit"
            disabled={updateMutation.isPending}
            className="mg-btn-primary py-3 px-8 text-sm flex items-center gap-2 group shadow-[0_8px_20px_var(--mg-accent-glow)] transition-all hover:scale-[1.02]"
          >
            {updateMutation.isPending ? "Syncing..." : "Save Changes"}
            <Save
              className={`w-4 h-4 transition-transform ${updateMutation.isPending ? "animate-pulse" : "group-hover:translate-x-0.5"}`}
            />
          </button>
        </div>
      </form>
    </div>
  );
}
