import { redirect } from "next/navigation";
import { getSession } from "@/lib/auth/session";
import { canAccessAdminConsole } from "@/lib/auth/portal-roles";
import Link from "next/link";
import { ArrowRight, Bot, BrainCircuit, Database, Sparkles } from "lucide-react";
import {
  getPublicRagAgentCard,
  getPublicRagStats,
} from "@/lib/api/public-rag";

export const dynamic = "force-dynamic";

export default async function EntryPage() {
  const session = await getSession();
  const roles =
    (session?.user as { roles?: string[] } | undefined)?.roles ?? [];
  const hasFinanceRole = canAccessAdminConsole(roles);

  if (session?.user) {
    redirect(hasFinanceRole ? "/admin" : "/dashboard");
  }

  const [stats, agentCard] = await Promise.all([
    getPublicRagStats(),
    getPublicRagAgentCard(),
  ]);

  const capabilities = (agentCard?.capabilities ?? []).slice(0, 3);

  return (
    <main className="h-screen overflow-hidden bg-[var(--mg-bg)]">
      <div className="relative h-full">
        <div className="absolute inset-0 bg-[radial-gradient(circle_at_top_left,rgba(59,130,246,0.18),transparent_35%),radial-gradient(circle_at_bottom_right,rgba(16,185,129,0.14),transparent_30%)]" />
        <div className="relative mx-auto flex h-full max-w-7xl flex-col px-4 py-6 sm:px-6 lg:px-8">
          <header className="flex items-center justify-between">
            <Link href="/" className="flex items-center gap-3">
              <div className="flex h-10 w-10 items-center justify-center rounded-2xl bg-gradient-to-br from-blue-500 to-cyan-400 text-white shadow-lg shadow-blue-500/20">
                <Bot className="h-5 w-5" />
              </div>
              <div>
                <p className="text-xs font-semibold uppercase tracking-[0.28em] text-[var(--mg-text-muted)]">
                  SmartFund
                </p>
                <p className="text-sm font-semibold text-[var(--mg-text-primary)]">
                  Financial RAG Agent
                </p>
              </div>
            </Link>
            <div className="flex items-center gap-3">
              <Link
                href="/auth/signin"
                className="inline-flex items-center justify-center rounded-xl border border-[var(--mg-border)] bg-[var(--mg-surface)] px-4 py-2 text-sm font-semibold text-[var(--mg-text-primary)] transition-colors hover:bg-[var(--mg-surface-hover)]"
              >
                Sign in
              </Link>
              <Link
                href="/auth/register"
                className="inline-flex items-center justify-center rounded-xl bg-gradient-to-r from-blue-600 to-cyan-500 px-4 py-2 text-sm font-semibold text-white shadow-lg shadow-blue-600/20 transition-opacity hover:opacity-95"
              >
                Register
              </Link>
            </div>
          </header>

          <section className="grid flex-1 grid-cols-1 items-center gap-8 py-6 lg:grid-cols-[1.1fr_0.9fr] lg:gap-12">
            <div className="flex min-h-0 flex-col justify-center">
              <div className="mb-5 inline-flex w-fit items-center gap-2 rounded-full border border-emerald-500/20 bg-emerald-500/10 px-3 py-1 text-[11px] font-semibold uppercase tracking-[0.22em] text-emerald-300">
                <span className={`h-2 w-2 rounded-full ${stats?.aiReady ? "bg-emerald-400" : "bg-amber-400"}`} />
                {stats?.aiReady ? "AI ready" : "Service starting"}
              </div>

              <h1 className="max-w-3xl text-4xl font-black tracking-tight text-[var(--mg-text-primary)] sm:text-5xl lg:text-6xl">
                Ask SmartFund’s financial agent instead of digging through files.
              </h1>
              <p className="mt-5 max-w-2xl text-base leading-7 text-[var(--mg-text-secondary)] sm:text-lg">
                The main experience is now one screen: a real Financial RAG agent backed by indexed fund documents,
                structured fund context, and live gateway-connected services. No mock market cards, no demo figures.
              </p>

              <div className="mt-8 grid grid-cols-2 gap-3 sm:grid-cols-4">
                <div className="rounded-2xl border border-[var(--mg-border)] bg-[var(--mg-surface)]/90 p-4">
                  <p className="text-[11px] font-semibold uppercase tracking-[0.2em] text-[var(--mg-text-muted)]">
                    Used
                  </p>
                  <p className="mt-2 text-2xl font-black text-[var(--mg-text-primary)]">
                    {stats?.totalQueries?.toLocaleString() ?? "--"}
                  </p>
                  <p className="mt-1 text-xs text-[var(--mg-text-secondary)]">total questions answered</p>
                </div>
                <div className="rounded-2xl border border-[var(--mg-border)] bg-[var(--mg-surface)]/90 p-4">
                  <p className="text-[11px] font-semibold uppercase tracking-[0.2em] text-[var(--mg-text-muted)]">
                    Today
                  </p>
                  <p className="mt-2 text-2xl font-black text-[var(--mg-text-primary)]">
                    {stats?.queriesToday?.toLocaleString() ?? "--"}
                  </p>
                  <p className="mt-1 text-xs text-[var(--mg-text-secondary)]">questions processed</p>
                </div>
                <div className="rounded-2xl border border-[var(--mg-border)] bg-[var(--mg-surface)]/90 p-4">
                  <p className="text-[11px] font-semibold uppercase tracking-[0.2em] text-[var(--mg-text-muted)]">
                    Documents
                  </p>
                  <p className="mt-2 text-2xl font-black text-[var(--mg-text-primary)]">
                    {stats?.indexedDocuments?.toLocaleString() ?? "--"}
                  </p>
                  <p className="mt-1 text-xs text-[var(--mg-text-secondary)]">ready for retrieval</p>
                </div>
                <div className="rounded-2xl border border-[var(--mg-border)] bg-[var(--mg-surface)]/90 p-4">
                  <p className="text-[11px] font-semibold uppercase tracking-[0.2em] text-[var(--mg-text-muted)]">
                    Funds
                  </p>
                  <p className="mt-2 text-2xl font-black text-[var(--mg-text-primary)]">
                    {stats?.indexedFunds?.toLocaleString() ?? "--"}
                  </p>
                  <p className="mt-1 text-xs text-[var(--mg-text-secondary)]">with indexed knowledge</p>
                </div>
              </div>

              <div className="mt-8 flex flex-wrap gap-3">
                <Link
                  href="/auth/register"
                  className="inline-flex items-center justify-center rounded-2xl bg-gradient-to-r from-blue-600 to-cyan-500 px-6 py-3 text-sm font-semibold text-white shadow-lg shadow-blue-600/20"
                >
                  Open the agent
                  <ArrowRight className="ml-2 h-4 w-4" />
                </Link>
                <Link
                  href="/auth/signin"
                  className="inline-flex items-center justify-center rounded-2xl border border-[var(--mg-border)] bg-[var(--mg-surface)] px-6 py-3 text-sm font-semibold text-[var(--mg-text-primary)]"
                >
                  Continue with account
                </Link>
              </div>
            </div>

            <div className="min-h-0">
              <div className="flex h-full min-h-[420px] flex-col overflow-hidden rounded-[28px] border border-[var(--mg-border)] bg-[linear-gradient(180deg,rgba(15,23,42,0.96),rgba(15,23,42,0.88))] shadow-2xl shadow-slate-950/30">
                <div className="flex items-center justify-between border-b border-white/10 px-5 py-4">
                  <div className="flex items-center gap-3">
                    <div className="flex h-11 w-11 items-center justify-center rounded-2xl bg-emerald-500/15 text-emerald-300">
                      <BrainCircuit className="h-5 w-5" />
                    </div>
                    <div>
                      <p className="text-sm font-semibold text-white">
                        {agentCard?.title ?? "SmartFund Financial RAG"}
                      </p>
                      <p className="text-xs text-slate-400">
                        Version {stats?.version ?? agentCard?.version ?? "--"}
                      </p>
                    </div>
                  </div>
                  <div className="rounded-full border border-white/10 bg-white/5 px-3 py-1 text-[11px] font-semibold uppercase tracking-[0.2em] text-slate-300">
                    {stats?.aiReady ? "Live" : "Config required"}
                  </div>
                </div>

                <div className="flex-1 space-y-4 px-5 py-5">
                  <div className="rounded-3xl border border-cyan-400/20 bg-cyan-400/10 p-4">
                    <p className="text-[11px] font-semibold uppercase tracking-[0.22em] text-cyan-200">
                      Main agent
                    </p>
                    <p className="mt-2 text-lg font-semibold text-white">
                      Ask about fund documents, indexed narratives, and operational context.
                    </p>
                  </div>

                  <div className="space-y-3">
                    {capabilities.length > 0 ? (
                      capabilities.map((capability) => (
                        <div
                          key={capability.id}
                          className="rounded-2xl border border-white/10 bg-white/5 p-4"
                        >
                          <div className="flex items-start gap-3">
                            <Database className="mt-0.5 h-4 w-4 shrink-0 text-cyan-300" />
                            <div>
                              <p className="text-sm font-semibold text-white">{capability.id}</p>
                              <p className="mt-1 text-sm leading-6 text-slate-300">
                                {capability.description}
                              </p>
                            </div>
                          </div>
                        </div>
                      ))
                    ) : (
                      <div className="rounded-2xl border border-white/10 bg-white/5 p-4 text-sm text-slate-300">
                        Agent metadata is temporarily unavailable, but the page is still using live service status.
                      </div>
                    )}
                  </div>
                </div>

                <div className="border-t border-white/10 px-5 py-4">
                  <div className="rounded-2xl border border-white/10 bg-white/5 px-4 py-3">
                    <div className="flex items-center gap-3 text-slate-300">
                      <Sparkles className="h-4 w-4 text-emerald-300" />
                      <p className="text-sm">
                        Sign in to start asking questions against the live Financial RAG agent.
                      </p>
                    </div>
                  </div>
                </div>
              </div>
            </div>
          </section>
        </div>
      </div>
    </main>
  );
}
