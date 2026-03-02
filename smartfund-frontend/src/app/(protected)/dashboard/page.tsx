import { ProfileSummaryCard } from "@/features/investor/components/profile-summary-card";

export default function DashboardPage() {
  return (
    <section className="space-y-4">
      <div>
        <h2 className="text-2xl font-semibold">Dashboard</h2>
        <p className="text-sm text-slate-600">
          Authenticated landing page for the SFMS frontend core.
        </p>
      </div>
      <ProfileSummaryCard />
    </section>
  );
}
