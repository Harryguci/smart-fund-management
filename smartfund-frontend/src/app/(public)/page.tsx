import type { ReactNode } from "react";
import { redirect } from "next/navigation";
import Link from "next/link";
import { getSession } from "@/lib/auth/session";
import { canAccessAdminConsole } from "@/lib/auth/portal-roles";
import { ArrowRight, Bot, TrendingUp } from "lucide-react";
import { PublicMarketHighlight } from "@/features/public/components/public-market-highlight";
import { PublicSentimentSection } from "@/features/public/components/public-sentiment-section";
import { MarketIndicesStrip } from "@/features/public/market-indices-strip";
import { PublicSectorHeatmap } from "@/features/public/public-sector-heatmap";
import { FinanceNewsFeed } from "@/features/public/finance-news-feed";
import { PublicGuestRagShell } from "@/features/public/components/public-guest-rag-shell";
import { PUBLIC_LANDING_SENTIMENT_TICKERS } from "@/features/sentiment/default-symbols";
import {
  getPublicBenchmarks,
  getPublicLatestQuotes,
} from "@/lib/api/public-market-data";
import {
  getPublicLandingSentiment,
  getPublicTickerNews,
} from "@/lib/api/public-sentiment";
import {
  getPublicRagAgentCard,
  getPublicRagFunds,
  getPublicRagStats,
} from "@/lib/api/public-rag";
import { formatChatbotDisplayText } from "@/lib/format-chatbot-display-text";

export const dynamic = "force-dynamic";

export default async function EntryPage() {
  const session = await getSession();
  const roles =
    (session?.user as { roles?: string[] } | undefined)?.roles ?? [];
  const hasFinanceRole = canAccessAdminConsole(roles);

  if (session?.user) {
    redirect(hasFinanceRole ? "/admin" : "/dashboard");
  }

  const sentimentSymbols = PUBLIC_LANDING_SENTIMENT_TICKERS.map((t) => t.symbol);

  const benchmarks = await getPublicBenchmarks();
  const benchmarkSymbols = benchmarks.map((b) => b.symbol);

  const [stats, agentCard, funds, initialSentiment, initialQuotes, initialNews] =
    await Promise.all([
      getPublicRagStats(),
      getPublicRagAgentCard(),
      getPublicRagFunds(),
      getPublicLandingSentiment(sentimentSymbols, { lookbackHours: 24, limit: 50 }),
      getPublicLatestQuotes(benchmarkSymbols),
      getPublicTickerNews("VNINDEX", 12),
    ]);

  const vnIndexQuote =
    initialQuotes.find((q) => q.symbol.toUpperCase() === "VNINDEX") ?? null;

  const agentTitle = formatChatbotDisplayText(
    agentCard?.title ?? "Trợ lý AI Tài chính (Chatbot) — SmartFund",
  );

  return (
    <div className="min-h-screen bg-[var(--mg-bg)]">
      {/* Hero */}
      <div className="relative overflow-hidden border-b border-[var(--mg-border-ghost)]">
        <div className="pointer-events-none absolute inset-0 bg-gradient-to-b from-blue-600/5 to-transparent" />
        <div className="container relative z-10 mx-auto px-4 pb-16 pt-14 text-center">
          <div className="mx-auto max-w-4xl">
            <div className="mb-6 inline-flex items-center gap-2 rounded-full border border-[var(--mg-accent-start)]/20 bg-[var(--mg-accent-start)]/10 px-3 py-1 text-[11px] font-semibold text-[var(--mg-accent-start)]">
              <span className="h-1.5 w-1.5 animate-pulse rounded-full bg-[var(--mg-success)]" />
              Dữ liệu thị trường trực tiếp
            </div>
            <h1 className="mb-5 text-4xl font-bold tracking-tight text-[var(--mg-text-primary)] md:text-5xl">
              Quản lý quỹ thông minh
              <span className="mt-2 block text-[var(--mg-accent-start)]">
                Được hỗ trợ bởi AI
              </span>
            </h1>
            <p className="mx-auto mb-8 max-w-3xl text-base leading-relaxed text-[var(--mg-text-secondary)] md:text-lg">
              Nền tảng toàn diện cho nhà đầu tư và quản lý quỹ. Theo dõi thị
              trường, đọc tin tài chính và hỏi đáp tài liệu quỹ qua chatbot tài chính
              — không cần đăng nhập.
            </p>
            <div className="mb-10 flex flex-col justify-center gap-3 sm:flex-row sm:gap-4">
              <Link
                href="/auth/register"
                className="inline-flex items-center justify-center rounded-xl bg-gradient-to-r from-blue-600 to-indigo-600 px-7 py-3 text-sm font-semibold text-white shadow-lg shadow-blue-600/20 transition-all hover:from-blue-700 hover:to-indigo-700"
              >
                Bắt đầu miễn phí
                <ArrowRight className="ml-2 h-4 w-4" />
              </Link>
              <Link
                href="/auth/signin"
                className="inline-flex items-center justify-center rounded-xl border border-[var(--mg-border)] bg-[var(--mg-surface)] px-7 py-3 text-sm font-semibold text-[var(--mg-text-primary)] transition-all hover:bg-[var(--mg-surface-hover)]"
              >
                Đăng nhập
              </Link>
            </div>
            <div className="mx-auto max-w-5xl">
              <MarketIndicesStrip
                initialBenchmarks={benchmarks}
                initialQuotes={initialQuotes}
              />
            </div>
          </div>
        </div>
      </div>

      <div className="container mx-auto space-y-16 px-4 py-14">
        {/* Market data */}
        <section id="thi-truong">
          <SectionHeading
            accentClass="bg-[var(--mg-accent-start)]"
            title="Dữ liệu thị trường"
            subtitle="Chỉ số chính và hiệu suất theo ngành — dữ liệu trực tiếp từ MarketDataService"
          />
          <div className="grid grid-cols-1 gap-4 lg:grid-cols-3">
            <div className="lg:col-span-2">
              <PublicSectorHeatmap />
            </div>
            <PublicMarketHighlight initialQuote={vnIndexQuote} />
          </div>
        </section>

        {/* Market sentiment */}
        <section id="tam-ly">
          <SectionHeading
            accentClass="bg-emerald-500"
            title="Tâm lý thị trường"
            subtitle="Phân tích tâm lý từ tin tài chính — VN-Index, FPT, VIC và các mã bluechip"
            icon={<TrendingUp className="h-4 w-4 text-emerald-600" />}
          />
          <PublicSentimentSection initialSentiment={initialSentiment} />
        </section>

        {/* Finance news */}
        <section id="tin-tuc">
          <SectionHeading
            accentClass="bg-[var(--mg-info)]"
            title="Tin tài chính"
            subtitle="Tin thị trường, kinh tế, quỹ và quy định mới nhất"
          />
          <FinanceNewsFeed initialNews={initialNews} />
        </section>

        {/* Financial chatbot */}
        <section id="tro-ly-ai">
          <SectionHeading
            accentClass="bg-gradient-to-b from-violet-500 to-blue-500"
            title="Trợ lý AI Tài chính (Chatbot)"
            subtitle="Hỏi về tài liệu quỹ, dữ liệu ETL và tin tài chính — không cần đăng nhập"
            icon={<Bot className="h-4 w-4 text-[var(--mg-accent-start)]" />}
          />
          <div className="overflow-hidden rounded-2xl border border-[var(--mg-border-ghost)] shadow-[var(--mg-shadow-soft)]">
            <PublicGuestRagShell
              embedded
              stats={stats}
              agentTitle={agentTitle}
              initialFunds={funds}
            />
          </div>
        </section>
      </div>

      <footer className="border-t border-[var(--mg-border-ghost)] py-8">
        <div className="container mx-auto flex flex-col items-center justify-between gap-3 px-4 md:flex-row">
          <div className="flex items-center gap-2">
            <div className="flex h-6 w-6 items-center justify-center rounded-md bg-gradient-to-br from-blue-500 to-indigo-600">
              <span className="text-[9px] font-bold text-white">SF</span>
            </div>
            <span className="text-xs font-semibold text-[var(--mg-text-primary)]">
              SmartFund
            </span>
          </div>
          <p className="text-xs text-[var(--mg-text-muted)]">
            © {new Date().getFullYear()} Hệ thống Quản lý Quỹ Thông minh. Bảo lưu
            mọi quyền.
          </p>
        </div>
      </footer>
    </div>
  );
}

function SectionHeading({
  accentClass,
  title,
  subtitle,
  icon,
}: {
  accentClass: string;
  title: string;
  subtitle: string;
  icon?: ReactNode;
}) {
  return (
    <div className="mb-6 flex items-center gap-3">
      <div className={`h-6 w-1 rounded-full ${accentClass}`} />
      <div className="flex items-center gap-2">
        {icon}
        <div>
          <h2 className="text-xl font-bold text-[var(--mg-text-primary)]">
            {title}
          </h2>
          <p className="text-[12px] text-[var(--mg-text-secondary)]">{subtitle}</p>
        </div>
      </div>
    </div>
  );
}
