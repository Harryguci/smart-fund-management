import Link from "next/link";
import { getTranslations } from "next-intl/server";
import { ProfileSummaryCard } from "@/features/investor/components/profile-summary-card";
import { StockBoard } from "@/features/market-data/components/stock-board";
import { ThemeToggle } from "@/components/theme-toggle";

export default async function DashboardPage() {
  const t = await getTranslations("Dashboard");

  return (
    <section className="space-y-8">
      <div className="flex items-center justify-between gap-4">
        <div className="flex flex-col gap-1">
          <h2 className="text-2xl font-bold text-[var(--mg-text-primary)] tracking-tight">{t("title")}</h2>
          <p className="text-sm text-[var(--mg-text-secondary)]">{t("subtitle")}</p>
        </div>
        <div className="flex items-center gap-3">
          <ThemeToggle />
          <Link href="/sentiment" className="mg-btn-secondary py-2 px-5 text-xs flex items-center gap-2">
            <svg
              width="14"
              height="14"
              viewBox="0 0 24 24"
              fill="none"
              stroke="currentColor"
              strokeWidth="2"
              strokeLinecap="round"
              strokeLinejoin="round"
            >
              <path d="M21 12V3H12" />
              <path d="M21 3 13.5 10.5" />
              <path d="M10.5 13.5 3 21" />
            </svg>
            {t("marketSentiment")}
          </Link>
        </div>
      </div>

      <ProfileSummaryCard />

      <StockBoard />
    </section>
  );
}
