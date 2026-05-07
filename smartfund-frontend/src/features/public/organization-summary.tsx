"use client";

import { ORGANIZATION } from "@/features/public/public-mock-data";
import {
  Building2,
  MapPin,
  Phone,
  Mail,
  Globe,
  Award,
  Users,
  Banknote,
  Clock,
} from "lucide-react";

function formatCurrency(value: number) {
  if (value >= 1e9) return `$${(value / 1e9).toFixed(2)}B`;
  if (value >= 1e6) return `$${(value / 1e6).toFixed(2)}M`;
  return `$${value.toLocaleString()}`;
}

export function OrganizationSummary() {
  const org = ORGANIZATION;
  const currentYear = new Date().getFullYear();
  const yearsActive = currentYear - org.establishedYear;

  return (
    <div className="mg-card p-5 rounded-2xl border-[var(--mg-border-ghost)]">
      {/* Header */}
      <div className="flex items-center gap-3 mb-5">
        <div className="w-10 h-10 rounded-xl bg-gradient-to-br from-blue-500/20 to-indigo-500/20 flex items-center justify-center">
          <Building2 size={18} className="text-[var(--mg-accent-start)]" />
        </div>
        <div>
          <h3 className="text-sm font-bold text-[var(--mg-text-primary)]">
            {org.name}
          </h3>
          <p className="text-[10px] text-[var(--mg-text-muted)]">
            Asset Management Company
          </p>
        </div>
      </div>

      {/* Description */}
      <p className="text-[12px] text-[var(--mg-text-secondary)] leading-relaxed mb-5">
        {org.description}
      </p>

      {/* Stats grid */}
      <div className="grid grid-cols-2 sm:grid-cols-4 gap-3 mb-5">
        <div className="bg-[var(--mg-border-ghost)]/40 rounded-xl p-3">
          <Banknote
            size={14}
            className="text-[var(--mg-accent-start)] mb-1.5"
          />
          <p className="text-lg font-black text-[var(--mg-text-primary)] mg-data">
            {formatCurrency(org.aum)}
          </p>
          <p className="text-[9px] text-[var(--mg-text-muted)] uppercase tracking-wider font-semibold mt-0.5">
            Total AUM
          </p>
        </div>
        <div className="bg-[var(--mg-border-ghost)]/40 rounded-xl p-3">
          <Award size={14} className="text-[var(--mg-accent-start)] mb-1.5" />
          <p className="text-lg font-black text-[var(--mg-text-primary)] mg-data">
            {org.fundCount}
          </p>
          <p className="text-[9px] text-[var(--mg-text-muted)] uppercase tracking-wider font-semibold mt-0.5">
            Funds
          </p>
        </div>
        <div className="bg-[var(--mg-border-ghost)]/40 rounded-xl p-3">
          <Users size={14} className="text-[var(--mg-accent-start)] mb-1.5" />
          <p className="text-lg font-black text-[var(--mg-text-primary)] mg-data">
            {org.investorCount.toLocaleString()}
          </p>
          <p className="text-[9px] text-[var(--mg-text-muted)] uppercase tracking-wider font-semibold mt-0.5">
            Investors
          </p>
        </div>
        <div className="bg-[var(--mg-border-ghost)]/40 rounded-xl p-3">
          <Clock size={14} className="text-[var(--mg-accent-start)] mb-1.5" />
          <p className="text-lg font-black text-[var(--mg-text-primary)] mg-data">
            {yearsActive}y
          </p>
          <p className="text-[9px] text-[var(--mg-text-muted)] uppercase tracking-wider font-semibold mt-0.5">
            Since {org.establishedYear}
          </p>
        </div>
      </div>

      {/* Contact & License info */}
      <div className="space-y-2.5">
        <div className="flex items-center gap-2.5 text-[11px] text-[var(--mg-text-secondary)]">
          <MapPin size={12} className="shrink-0 text-[var(--mg-text-muted)]" />
          <span>{org.address}</span>
        </div>
        <div className="flex items-center gap-2.5 text-[11px] text-[var(--mg-text-secondary)]">
          <Phone size={12} className="shrink-0 text-[var(--mg-text-muted)]" />
          <span>{org.phone}</span>
        </div>
        <div className="flex items-center gap-2.5 text-[11px] text-[var(--mg-text-secondary)]">
          <Mail size={12} className="shrink-0 text-[var(--mg-text-muted)]" />
          <span>{org.email}</span>
        </div>
        <div className="flex items-center gap-2.5 text-[11px] text-[var(--mg-text-secondary)]">
          <Globe size={12} className="shrink-0 text-[var(--mg-text-muted)]" />
          <span>{org.website}</span>
        </div>
        <div className="flex items-center gap-2.5 text-[11px] text-[var(--mg-text-secondary)]">
          <Award size={12} className="shrink-0 text-[var(--mg-text-muted)]" />
          <span>{org.license}</span>
        </div>
      </div>
    </div>
  );
}
