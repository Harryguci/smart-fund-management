export default function EkycPage() {
  return (
    <section className="space-y-4">
      <div className="flex flex-col gap-1">
        <h2 className="text-2xl font-bold text-white tracking-tight">eKYC Verification</h2>
        <p className="text-sm text-[var(--mg-text-secondary)]">
          Secure identity verification and status tracking for your investment account.
        </p>
      </div>
      
      <div className="mg-card mt-6 py-12 text-center flex flex-col items-center justify-center">
        <div className="w-16 h-16 rounded-full bg-white/5 flex items-center justify-center mb-4 border border-white/10 text-[var(--mg-text-muted)]">
          <svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
            <rect x="3" y="11" width="18" height="11" rx="2" ry="2" />
            <path d="M7 11V7a5 5 0 0 1 10 0v4" />
          </svg>
        </div>
        <p className="text-base font-bold text-white mb-2">Module coming soon</p>
        <p className="text-sm text-[var(--mg-text-muted)] max-w-sm mx-auto">
          We are currently integrating with secure KYC providers to bring you a seamless onboarding experience.
        </p>
      </div>
    </section>
  );
}
