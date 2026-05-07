import { redirect } from "next/navigation";
import { getSession } from "@/lib/auth/session";
import { canAccessAdminConsole } from "@/lib/auth/portal-roles";
import Link from "next/link";
import { getTranslations } from "next-intl/server";
import {
  ArrowRight,
  BarChart3,
  Shield,
  Brain,
  Zap,
  TrendingUp,
} from "lucide-react";
import { MarketIndicesStrip } from "@/features/public/market-indices-strip";
import { PublicSectorHeatmap } from "@/features/public/public-sector-heatmap";
import { FundSnapshotCards } from "@/features/public/fund-snapshot-cards";
import { FinanceNewsFeed } from "@/features/public/finance-news-feed";
import { OrganizationSummary } from "@/features/public/organization-summary";

export const dynamic = "force-dynamic";

export default async function EntryPage() {
  const t = await getTranslations("Landing");
  const session = await getSession();
  const roles =
    (session?.user as { roles?: string[] } | undefined)?.roles ?? [];
  const hasFinanceRole = canAccessAdminConsole(roles);

  if (session?.user) {
    redirect(hasFinanceRole ? "/admin" : "/dashboard");
  }

  return (
    <div className="min-h-screen bg-[var(--mg-bg)]">
      {/* ── Hero Section ─────────────────────────────────── */}
      <div className="relative overflow-hidden border-b border-[var(--mg-border-ghost)]">
        <div className="absolute inset-0 bg-gradient-to-b from-blue-600/5 to-transparent pointer-events-none" />
        <div className="container mx-auto px-4 pt-16 pb-20 text-center relative z-10">
          <div className="max-w-4xl mx-auto">
            <div className="inline-flex items-center gap-2 px-3 py-1 rounded-full bg-[var(--mg-accent-start)]/10 border border-[var(--mg-accent-start)]/20 text-[11px] font-semibold text-[var(--mg-accent-start)] mb-6">
              <span className="w-1.5 h-1.5 rounded-full bg-[var(--mg-success)] animate-pulse" />
              Live market data
            </div>
            <h1 className="text-5xl md:text-6xl font-bold text-[var(--mg-text-primary)] mb-6 tracking-tight">
              {t("heroTitle")}
              <span className="block text-[var(--mg-accent-start)] mt-2">
                {t("heroSubtitle")}
              </span>
            </h1>
            <p className="text-lg text-[var(--mg-text-secondary)] mb-10 max-w-3xl mx-auto leading-relaxed">
              {t("heroDescription")}
            </p>
            <div className="flex flex-col sm:flex-row gap-4 justify-center mb-12">
              <Link
                href="/auth/register"
                className="inline-flex items-center justify-center px-8 py-3 text-base font-semibold text-white bg-gradient-to-r from-blue-600 to-indigo-600 rounded-xl hover:from-blue-700 hover:to-indigo-700 transition-all duration-200 shadow-lg shadow-blue-600/20"
              >
                {t("ctaRegister")}
                <ArrowRight className="ml-2 h-5 w-5" />
              </Link>
              <Link
                href="/auth/signin"
                className="inline-flex items-center justify-center px-8 py-3 text-base font-semibold text-[var(--mg-text-primary)] bg-[var(--mg-surface)] border border-[var(--mg-border)] rounded-xl hover:bg-[var(--mg-surface-hover)] transition-all duration-200"
              >
                {t("ctaSignIn")}
              </Link>
            </div>

            {/* Market indices strip */}
            <div className="max-w-5xl mx-auto">
              <MarketIndicesStrip />
            </div>
          </div>
        </div>
      </div>

      {/* ── Market Dashboard Section ────────────────────── */}
      <div className="container mx-auto px-4 py-16">
        {/* Section: Market Overview */}
        <div className="mb-16">
          <div className="flex items-center gap-3 mb-8">
            <div className="w-1 h-6 rounded-full bg-[var(--mg-accent-start)]" />
            <div>
              <h2 className="text-xl font-bold text-[var(--mg-text-primary)]">
                Market Overview
              </h2>
              <p className="text-[12px] text-[var(--mg-text-secondary)]">
                Real-time market performance across sectors
              </p>
            </div>
          </div>
          <div className="grid grid-cols-1 lg:grid-cols-3 gap-4">
            <div className="lg:col-span-2">
              <PublicSectorHeatmap />
            </div>
            <div className="lg:col-span-1">
              <div className="mg-card p-5 rounded-2xl border-[var(--mg-border-ghost)] h-full flex flex-col items-center justify-center text-center gap-2">
                <div className="w-12 h-12 rounded-full bg-gradient-to-br from-amber-500/20 to-amber-600/10 flex items-center justify-center">
                  <TrendingUp size={22} className="text-amber-400" />
                </div>
                <p className="text-[11px] font-semibold text-[var(--mg-text-muted)] uppercase tracking-wider">
                  Market summary
                </p>
                <p className="text-2xl font-black text-[var(--mg-text-primary)] mg-data">
                  52.7
                </p>
                <p className="text-xs text-[var(--mg-text-secondary)]">
                  Vietnam PMI (Apr 2026)
                </p>
                <span className="inline-flex items-center gap-1 text-[11px] font-semibold text-[var(--mg-success)]">
                  <ArrowRight size={10} className="rotate-[-45deg]" />
                  Expanding
                </span>
              </div>
            </div>
          </div>
        </div>

        {/* Section: Fund Figures */}
        <div className="mb-16">
          <div className="flex items-center gap-3 mb-8">
            <div className="w-1 h-6 rounded-full bg-[var(--mg-success)]" />
            <div>
              <h2 className="text-xl font-bold text-[var(--mg-text-primary)]">
                Fund Performance
              </h2>
              <p className="text-[12px] text-[var(--mg-text-secondary)]">
                Daily NAV, AUM, and key metrics for all public funds
              </p>
            </div>
          </div>
          <FundSnapshotCards />
        </div>

        {/* Section: News & Organization */}
        <div className="mb-16">
          <div className="flex items-center gap-3 mb-8">
            <div className="w-1 h-6 rounded-full bg-[var(--mg-info)]" />
            <div>
              <h2 className="text-xl font-bold text-[var(--mg-text-primary)]">
                News & About
              </h2>
              <p className="text-[12px] text-[var(--mg-text-secondary)]">
                Latest financial news and organization info
              </p>
            </div>
          </div>
          <div className="grid grid-cols-1 lg:grid-cols-3 gap-4">
            <div className="lg:col-span-2">
              <FinanceNewsFeed />
            </div>
            <div className="lg:col-span-1">
              <OrganizationSummary />
            </div>
          </div>
        </div>
      </div>

      {/* ── Features Section ────────────────────────────── */}
      <div className="border-t border-[var(--mg-border-ghost)] py-20">
        <div className="container mx-auto px-4">
          <div id="features" className="max-w-6xl mx-auto">
            <h2 className="text-3xl font-bold text-[var(--mg-text-primary)] text-center mb-12">
              {t("whyTitle")}
            </h2>
            <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6 mb-20">
              <div className="mg-card p-6 rounded-2xl border-[var(--mg-border-ghost)] hover:border-[var(--mg-border-strong)] transition-all duration-200">
                <div className="inline-flex items-center justify-center w-11 h-11 bg-blue-500/10 text-[var(--mg-accent-start)] rounded-xl mb-4">
                  <Brain className="h-6 w-6" />
                </div>
                <h3 className="text-base font-semibold text-[var(--mg-text-primary)] mb-2">
                  {t("featureAiTitle")}
                </h3>
                <p className="text-[13px] text-[var(--mg-text-secondary)] leading-relaxed">
                  {t("featureAiBody")}
                </p>
              </div>

              <div className="mg-card p-6 rounded-2xl border-[var(--mg-border-ghost)] hover:border-[var(--mg-border-strong)] transition-all duration-200">
                <div className="inline-flex items-center justify-center w-11 h-11 bg-green-500/10 text-[var(--mg-success)] rounded-xl mb-4">
                  <BarChart3 className="h-6 w-6" />
                </div>
                <h3 className="text-base font-semibold text-[var(--mg-text-primary)] mb-2">
                  {t("featurePortfolioTitle")}
                </h3>
                <p className="text-[13px] text-[var(--mg-text-secondary)] leading-relaxed">
                  {t("featurePortfolioBody")}
                </p>
              </div>

              <div className="mg-card p-6 rounded-2xl border-[var(--mg-border-ghost)] hover:border-[var(--mg-border-strong)] transition-all duration-200">
                <div className="inline-flex items-center justify-center w-11 h-11 bg-purple-500/10 text-purple-400 rounded-xl mb-4">
                  <Shield className="h-6 w-6" />
                </div>
                <h3 className="text-base font-semibold text-[var(--mg-text-primary)] mb-2">
                  {t("featureSecureTitle")}
                </h3>
                <p className="text-[13px] text-[var(--mg-text-secondary)] leading-relaxed">
                  {t("featureSecureBody")}
                </p>
              </div>

              <div className="mg-card p-6 rounded-2xl border-[var(--mg-border-ghost)] hover:border-[var(--mg-border-strong)] transition-all duration-200">
                <div className="inline-flex items-center justify-center w-11 h-11 bg-amber-500/10 text-amber-400 rounded-xl mb-4">
                  <TrendingUp className="h-6 w-6" />
                </div>
                <h3 className="text-base font-semibold text-[var(--mg-text-primary)] mb-2">
                  {t("featureNavTitle")}
                </h3>
                <p className="text-[13px] text-[var(--mg-text-secondary)] leading-relaxed">
                  {t("featureNavBody")}
                </p>
              </div>

              <div className="mg-card p-6 rounded-2xl border-[var(--mg-border-ghost)] hover:border-[var(--mg-border-strong)] transition-all duration-200">
                <div className="inline-flex items-center justify-center w-11 h-11 bg-red-500/10 text-red-400 rounded-xl mb-4">
                  <Zap className="h-6 w-6" />
                </div>
                <h3 className="text-base font-semibold text-[var(--mg-text-primary)] mb-2">
                  {t("featureAnalyticsTitle")}
                </h3>
                <p className="text-[13px] text-[var(--mg-text-secondary)] leading-relaxed">
                  {t("featureAnalyticsBody")}
                </p>
              </div>

              <div className="mg-card p-6 rounded-2xl border-[var(--mg-border-ghost)] hover:border-[var(--mg-border-strong)] transition-all duration-200">
                <div className="inline-flex items-center justify-center w-11 h-11 bg-indigo-500/10 text-indigo-400 rounded-xl mb-4">
                  <BarChart3 className="h-6 w-6" />
                </div>
                <h3 className="text-base font-semibold text-[var(--mg-text-primary)] mb-2">
                  {t("featureInvestorTypesTitle")}
                </h3>
                <p className="text-[13px] text-[var(--mg-text-secondary)] leading-relaxed">
                  {t("featureInvestorTypesBody")}
                </p>
              </div>
            </div>

            <div className="bg-gradient-to-r from-blue-600/90 to-indigo-700/90 rounded-2xl p-12 text-white text-center border border-blue-400/20">
              <h2 className="text-3xl font-bold mb-6">{t("ctaBannerTitle")}</h2>
              <p className="text-lg mb-8 opacity-90 max-w-3xl mx-auto">
                {t("ctaBannerBody")}
              </p>
              <div className="flex flex-col sm:flex-row gap-4 justify-center">
                <Link
                  href="/auth/register"
                  className="inline-flex items-center justify-center px-8 py-3 text-base font-semibold text-blue-600 bg-white rounded-xl hover:bg-slate-100 transition-all duration-200 shadow-lg"
                >
                  {t("ctaGetStarted")}
                  <ArrowRight className="ml-2 h-5 w-5" />
                </Link>
                <a
                  href="#features"
                  className="inline-flex items-center justify-center px-8 py-3 text-base font-semibold text-white bg-transparent border-2 border-white/30 rounded-xl hover:bg-white/10 transition-all duration-200"
                >
                  {t("ctaLearnMore")}
                </a>
              </div>
              <p className="mt-8 text-sm opacity-70">{t("ctaFinePrint")}</p>
            </div>
          </div>
        </div>
      </div>

      {/* ── Footer ──────────────────────────────────────── */}
      <footer className="border-t border-[var(--mg-border-ghost)] py-10">
        <div className="container mx-auto px-4 flex flex-col md:flex-row items-center justify-between gap-4">
          <div className="flex items-center gap-2">
            <div className="w-6 h-6 rounded-md bg-gradient-to-br from-blue-500 to-indigo-600 flex items-center justify-center">
              <span className="text-[9px] font-bold text-white">SF</span>
            </div>
            <span className="text-xs font-semibold text-[var(--mg-text-primary)]">
              SmartFund
            </span>
          </div>
          <p className="text-xs text-[var(--mg-text-muted)]">
            {t("footerRights", { year: new Date().getFullYear() })}
          </p>
          <p className="text-[10px] text-[var(--mg-text-muted)]">
            {t("footerTech")}
          </p>
        </div>
      </footer>
    </div>
  );
}
