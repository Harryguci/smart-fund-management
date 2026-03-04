import Link from "next/link";
import { ProfileSummaryCard } from "@/features/investor/components/profile-summary-card";

export default function DashboardPage() {
  return (
    <section className="space-y-4">
      <div className="flex items-center justify-between gap-2">
        <div>
          <h2 className="text-2xl font-semibold">Dashboard</h2>
          <p className="text-sm text-slate-600">
            Authenticated landing page for the SFMS frontend core.
          </p>
        </div>
        <Link
          href="/sentiment"
          className="inline-flex items-center rounded-md border border-slate-200 bg-white px-3 py-1 text-xs font-medium text-slate-700 shadow-sm hover:bg-slate-50"
        >
          View sentiment
        </Link>
      </div>
      <ProfileSummaryCard />
    </section>
  );
}
