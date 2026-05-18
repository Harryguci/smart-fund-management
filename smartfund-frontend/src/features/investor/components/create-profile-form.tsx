"use client";

import { useState } from "react";
import { useSession } from "next-auth/react";
import { useCreateInvestorProfile } from "./../queries/use-investor-queries";
import { CreateInvestorDto } from "@/lib/api/investor";
import { ApiError, mapApiError } from "@/lib/api/errors";
import { FileText, User, Mail, Calendar, Hash, Phone, MapPin, Globe, Save } from "lucide-react";
import { useTranslations } from "next-intl";

export function CreateProfileForm() {
  const t = useTranslations("CreateProfileForm");
  const { data: session } = useSession();
  const userId = session?.user?.id;
  const userEmail = session?.user?.email;
  const userName = session?.user?.name;

  const createProfile = useCreateInvestorProfile();

  const [formData, setFormData] = useState<Partial<CreateInvestorDto>>({
    fullName: userName || "",
    email: userEmail || "",
    dateOfBirth: "",
    identityNumber: "",
    phone: "",
    address: {
      street: "",
      city: "",
      province: "",
      postalCode: "",
      country: "",
    },
  });

  const [isSubmitting, setIsSubmitting] = useState(false);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!userId) return;

    setIsSubmitting(true);
    try {
      await createProfile.mutateAsync({
        ...(formData as CreateInvestorDto),
        userId: userId,
      });
    } catch (error) {
      console.error("Failed to create profile:", error);
    } finally {
      setIsSubmitting(false);
    }
  };

  const handleChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    const { name, value } = e.target;
    if (name.startsWith("address.")) {
      const field = name.split(".")[1];
      setFormData((prev) => ({
        ...prev,
        address: {
          ...prev.address,
          [field]: value,
        },
      }));
    } else {
      setFormData((prev) => ({ ...prev, [name]: value }));
    }
  };

  return (
    <div className="mg-card">
      <div className="flex items-center gap-3 mb-8">
        <div className="w-10 h-10 rounded-xl bg-[var(--mg-accent-start)]/10 border border-[var(--mg-accent-start)]/20 flex items-center justify-center text-[var(--mg-accent-start)] shadow-[0_0_12px_rgba(var(--mg-accent-glow),0.2)]">
          <FileText className="w-5 h-5" />
        </div>
        <div>
          <h3 className="text-xl font-bold text-[var(--mg-text-primary)] tracking-tight">{t("title")}</h3>
          <p className="text-sm text-[var(--mg-text-secondary)] mt-1">
            {t("subtitle")}
          </p>
        </div>
      </div>

      <form onSubmit={handleSubmit} className="space-y-8">
        <div className="grid grid-cols-1 gap-6 md:grid-cols-2">
          <div className="space-y-2">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest flex items-center gap-1.5 pl-1">
              <User className="w-3 h-3" /> {t("fullName")}
            </label>
            <input
              required
              type="text"
              name="fullName"
              value={formData.fullName}
              onChange={handleChange}
              className="h-11 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-sm text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
            />
          </div>
          <div className="space-y-2">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest flex items-center gap-1.5 pl-1">
              <Mail className="w-3 h-3" /> {t("email")}
            </label>
            <input
              required
              type="email"
              name="email"
              value={formData.email}
              onChange={handleChange}
              className="h-11 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-sm text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
            />
          </div>
          <div className="space-y-2">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest flex items-center gap-1.5 pl-1">
              <Calendar className="w-3 h-3" /> {t("dateOfBirth")}
            </label>
            <input
              required
              type="date"
              name="dateOfBirth"
              value={formData.dateOfBirth}
              onChange={handleChange}
              className="h-11 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-sm text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all appearance-none"
            />
          </div>
          <div className="space-y-2">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest flex items-center gap-1.5 pl-1">
              <Hash className="w-3 h-3" /> {t("identityNumber")}
            </label>
            <input
              required
              type="text"
              name="identityNumber"
              value={formData.identityNumber}
              onChange={handleChange}
              className="h-11 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-sm text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
            />
          </div>
          <div className="space-y-2 md:col-span-2">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest flex items-center gap-1.5 pl-1">
              <Phone className="w-3 h-3" /> {t("phone")}
            </label>
            <input
              required
              type="tel"
              name="phone"
              value={formData.phone}
              onChange={handleChange}
              className="h-11 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-sm text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
            />
          </div>
        </div>

        <div className="pt-8 border-t border-[var(--mg-border-ghost)]">
          <div className="flex items-center gap-2 mb-6 pl-1">
            <MapPin className="w-4 h-4 text-[var(--mg-accent-start)]" />
            <span className="text-xs font-bold text-[var(--mg-text-primary)] uppercase tracking-widest">{t("residentialAddress")}</span>
          </div>
          <div className="grid grid-cols-1 gap-6 md:grid-cols-2">
            <div className="md:col-span-2 space-y-2">
              <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest pl-1">{t("street")}</label>
              <input
                type="text"
                name="address.street"
                value={formData.address?.street}
                onChange={handleChange}
                className="h-11 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-sm text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
              />
            </div>
            <div className="space-y-2">
              <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest pl-1">{t("city")}</label>
              <input
                type="text"
                name="address.city"
                value={formData.address?.city}
                onChange={handleChange}
                className="h-11 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-sm text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
              />
            </div>
            <div className="space-y-2">
              <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest pl-1">{t("province")}</label>
              <input
                type="text"
                name="address.province"
                value={formData.address?.province}
                onChange={handleChange}
                className="h-11 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-sm text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
              />
            </div>
            <div className="space-y-2">
              <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest pl-1">{t("postalCode")}</label>
              <input
                type="text"
                name="address.postalCode"
                value={formData.address?.postalCode}
                onChange={handleChange}
                className="h-11 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-sm text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
              />
            </div>
            <div className="space-y-2">
              <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest flex items-center gap-1.5 pl-1">
                <Globe className="w-3 h-3" /> {t("country")}
              </label>
              <input
                type="text"
                name="address.country"
                value={formData.address?.country}
                onChange={handleChange}
                className="h-11 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-sm text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
              />
            </div>
          </div>
        </div>

        {createProfile.isError && (
          <div className="rounded-xl border border-rose-500/20 bg-rose-500/5 p-4 text-sm text-rose-300 flex items-center gap-3">
            <AlertCircle className="w-5 h-5 flex-shrink-0" />
            <span>
              {createProfile.error instanceof ApiError
                ? mapApiError(createProfile.error.status, createProfile.error.code)
                : t("submitError")}
            </span>
          </div>
        )}

        <div className="flex justify-end pt-4">
          <button
            type="submit"
            disabled={isSubmitting}
            className="mg-btn-primary py-3 px-8 text-sm flex items-center gap-2 group shadow-[0_8px_20px_var(--mg-accent-glow)] transition-all hover:scale-[1.02]"
          >
            {isSubmitting ? t("syncing") : t("submit")}
            <Save className={`w-4 h-4 transition-transform ${isSubmitting ? 'animate-pulse' : 'group-hover:translate-x-0.5'}`} />
          </button>
        </div>
      </form>
    </div>
  );
}

function AlertCircle(props: any) {
  return (
    <svg
      {...props}
      xmlns="http://www.w3.org/2000/svg"
      width="24"
      height="24"
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="2"
      strokeLinecap="round"
      strokeLinejoin="round"
    >
      <circle cx="12" cy="12" r="10" />
      <line x1="12" y1="8" x2="12" y2="12" />
      <line x1="12" y1="16" x2="12.01" y2="16" />
    </svg>
  );
}
