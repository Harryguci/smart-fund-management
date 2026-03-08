export default function BalancesPage() {
  return (
    <section className="space-y-4">
      <div className="flex flex-col gap-1">
        <h2 className="text-2xl font-bold text-white tracking-tight">Fund Balances</h2>
        <p className="text-sm text-[var(--mg-text-secondary)]">
          Comprehensive overview of your assets, NAV snapshots, and historical summaries.
        </p>
      </div>

      <div className="mg-card mt-6 py-12 text-center flex flex-col items-center justify-center">
        <div className="w-16 h-16 rounded-full bg-white/5 flex items-center justify-center mb-4 border border-white/10 text-[var(--mg-text-muted)]">
          <svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
            <line x1="12" y1="1" x2="12" y2="23" />
            <path d="M17 5H9.5a3.5 3.5 0 0 0 0 7h5a3.5 3.5 0 0 1 0 7H6" />
          </svg>
        </div>
        <p className="text-base font-bold text-white mb-2">Portfolio View coming soon</p>
        <p className="text-sm text-[var(--mg-text-muted)] max-w-sm mx-auto">
          Transaction history and multi-currency balance tracking are currently in development.
        </p>
      </div>
    </section>
  );
}
