'use client';

import { useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import dynamic from 'next/dynamic';
import { useTranslations } from 'next-intl';
import {
  AlertCircle,
  BarChart3,
  Building2,
  Calculator,
  Calendar,
  CalendarClock,
  CheckCircle2,
  ClipboardList,
  Eye,
  Filter,
  History,
  Inbox,
  Layers,
  Loader2,
  Percent,
  TrendingDown,
  Wallet,
  X,
} from 'lucide-react';
import {
  calculateNav,
  getNavResults,
  CalculateNavRequest,
  getFunds,
  type NavCalculationDto,
} from '@/lib/api/accounting';

const PageHeader = dynamic(
  () => import('@/components/layout/page-header').then((mod) => mod.PageHeader),
  { ssr: false }
);

function formatNavDate(iso: string | undefined | null): string {
  if (iso == null || iso === '') return 'N/A';
  const d = new Date(iso);
  return Number.isNaN(d.getTime()) ? 'N/A' : d.toLocaleDateString();
}

const inputClassName =
  'w-full rounded-md border border-[var(--mg-border)] bg-[var(--mg-bg-elevated)] px-3 py-2 text-[var(--mg-text-primary)] shadow-sm focus:outline-none focus:ring-2 focus:ring-[var(--mg-accent-start)]/35';

export default function AccountingNavPage() {
  const t = useTranslations('Nav');
  const queryClient = useQueryClient();
  const [selectedDate, setSelectedDate] = useState<string>(() => {
    const today = new Date();
    return today.toISOString().split('T')[0];
  });
  const [fundCode, setFundCode] = useState<string>('');
  /** Empty = show all NAV runs; otherwise filter history by fund code (matches stored fund_id). */
  const [historyFilterFundCode, setHistoryFilterFundCode] = useState<string>('');
  const [calculationResult, setCalculationResult] = useState<NavCalculationDto | null>(null);
  const [error, setError] = useState<string>('');
  const [selectedDetail, setSelectedDetail] = useState<NavCalculationDto | null>(null);

  // Fetch funds for dropdown
  const { data: funds, isLoading: fundsLoading } = useQuery({
    queryKey: ['funds'],
    queryFn: () => getFunds(),
  });

  // Fetch NAV calculation history (all funds by default; optional fundCode filter)
  const { data: recentCalculations, isLoading: navResultsLoading } = useQuery({
    queryKey: ['navResults', historyFilterFundCode],
    queryFn: () =>
      getNavResults({
        maxResultCount: 500,
        ...(historyFilterFundCode.trim() ? { fundCode: historyFilterFundCode.trim() } : {}),
      }),
  });

  // Mutation for triggering calculation
  const calculateMutation = useMutation({
    mutationFn: (request: CalculateNavRequest) => calculateNav(request),
    onSuccess: (data) => {
      setCalculationResult(data);
      setError('');
      // Invalidate and refetch recent calculations
      queryClient.invalidateQueries({ queryKey: ['navResults'] });
    },
    onError: (err: Error) => {
      setError(err.message);
      setCalculationResult(null);
    },
  });

  const handleCalculate = () => {
    if (!fundCode.trim()) {
      setError('Please select a fund');
      return;
    }
    const request: CalculateNavRequest = {
      tradingDate: new Date(selectedDate).toISOString(),
      fundCode,
    };
    calculateMutation.mutate(request);
  };

  const mergedRecentItems = useMemo(() => {
    const fromApi = recentCalculations?.items ?? [];
    if (!calculationResult) return fromApi;
    const filter = historyFilterFundCode.trim();
    if (filter && calculationResult.fundCode !== filter) return fromApi;
    if (fromApi.some((x) => x.id === calculationResult.id)) return fromApi;
    return [calculationResult, ...fromApi];
  }, [recentCalculations, calculationResult, historyFilterFundCode]);

  const handleViewDetails = (item: NavCalculationDto) => {
    setSelectedDetail(item);
  };

  return (
    <div className="space-y-6">
      <PageHeader
        title="NAV Calculation"
        description="Automated Net Asset Value (NAV) calculation for funds."
      />

      <div className="mg-card p-6">
        <div className="mb-4 flex items-center gap-2">
          <Calculator className="h-5 w-5 shrink-0 text-[var(--mg-text-muted)]" aria-hidden />
          <h3 className="text-lg font-semibold text-[var(--mg-text-primary)]">{t('calculate')}</h3>
        </div>
        <div className="grid grid-cols-1 gap-4 md:grid-cols-2">
          <div>
            <label className="mb-1 flex items-center gap-1.5 text-sm font-medium text-[var(--mg-text-primary)]">
              <Calendar className="h-4 w-4 shrink-0 text-[var(--mg-text-muted)]" aria-hidden />
              {t('tradingDate')}
            </label>
            <input type="date" className={inputClassName} value={selectedDate} onChange={(e) => setSelectedDate(e.target.value)} />
          </div>
          <div>
            <label className="mb-1 flex items-center gap-1.5 text-sm font-medium text-[var(--mg-text-primary)]">
              <Building2 className="h-4 w-4 shrink-0 text-[var(--mg-text-muted)]" aria-hidden />
              {t('fund')}
            </label>
            <select
              className={inputClassName}
              value={fundCode}
              onChange={(e) => setFundCode(e.target.value)}
              disabled={fundsLoading}
            >
              <option value="">— Select a fund —</option>
              {funds?.map((fund) => (
                <option key={`${fund.code}-${fund.id}`} value={fund.code}>
                  {fund.code} - {fund.name}
                </option>
              ))}
            </select>
          </div>
        </div>
        <div className="mt-6">
          <button
            type="button"
            onClick={handleCalculate}
            disabled={calculateMutation.isPending || !fundCode}
            className="mg-btn-primary inline-flex items-center gap-2 disabled:cursor-not-allowed disabled:opacity-50"
          >
            {calculateMutation.isPending ? (
              <Loader2 className="h-4 w-4 shrink-0 animate-spin" aria-hidden />
            ) : (
              <Calculator className="h-4 w-4 shrink-0" aria-hidden />
            )}
            {calculateMutation.isPending ? 'Calculating…' : t('calculate')}
          </button>
        </div>
        {error && (
          <div className="mt-4 flex gap-3 rounded-md border border-red-600/40 bg-red-500/10 p-3 text-red-900 dark:border-red-700 dark:bg-red-950/40 dark:text-red-200">
            <AlertCircle className="mt-0.5 h-5 w-5 shrink-0 text-red-600 dark:text-red-400" aria-hidden />
            <span>{error}</span>
          </div>
        )}
        {calculationResult && (
          <div className="mt-6 rounded-md border border-emerald-600/35 bg-emerald-500/[0.08] p-4 dark:border-green-700/60 dark:bg-green-950/25">
            <h4 className="flex items-center gap-2 text-lg font-semibold text-emerald-900 dark:text-green-300">
              <CheckCircle2 className="h-5 w-5 shrink-0" aria-hidden />
              Calculation successful
            </h4>
            <div className="mt-3 grid grid-cols-1 gap-3 sm:grid-cols-2">
              <div className="flex items-start gap-2">
                <Wallet className="mt-0.5 h-4 w-4 shrink-0 text-emerald-700 dark:text-green-400" aria-hidden />
                <div>
                  <div className="text-xs text-[var(--mg-text-muted)]">Total assets</div>
                  <strong className="mg-data text-[var(--mg-text-primary)]">{calculationResult.totalAssets.toLocaleString()}</strong>
                </div>
              </div>
              <div className="flex items-start gap-2">
                <TrendingDown className="mt-0.5 h-4 w-4 shrink-0 text-red-700 dark:text-red-400" aria-hidden />
                <div>
                  <div className="text-xs text-[var(--mg-text-muted)]">Total liabilities</div>
                  <strong className="mg-data text-[var(--mg-text-primary)]">{calculationResult.totalLiabilities.toLocaleString()}</strong>
                </div>
              </div>
              <div className="flex items-start gap-2">
                <Layers className="mt-0.5 h-4 w-4 shrink-0 text-sky-700 dark:text-sky-400" aria-hidden />
                <div>
                  <div className="text-xs text-[var(--mg-text-muted)]">Outstanding shares</div>
                  <strong className="mg-data text-[var(--mg-text-primary)]">{calculationResult.outstandingShares.toLocaleString()}</strong>
                </div>
              </div>
              <div className="flex items-start gap-2">
                <Percent className="mt-0.5 h-4 w-4 shrink-0 text-violet-700 dark:text-purple-400" aria-hidden />
                <div>
                  <div className="text-xs text-[var(--mg-text-muted)]">NAV per share</div>
                  <strong className="mg-data text-[var(--mg-text-primary)]">{calculationResult.navPerShare.toLocaleString()}</strong>
                </div>
              </div>
            </div>
            <p className="mt-3 flex items-start gap-1.5 text-sm text-[var(--mg-text-secondary)]">
              <ClipboardList className="mt-0.5 h-4 w-4 shrink-0 opacity-70" aria-hidden />
              <span className="font-mono text-xs break-all">ID: {calculationResult.id}</span>
            </p>
          </div>
        )}
      </div>

      {/* Recent Calculations Table with View Details */}
      <div className="mg-card p-6">
        <div className="mb-4 flex flex-col gap-3 sm:flex-row sm:items-end sm:justify-between">
          <div className="flex items-center gap-2">
            <History className="h-5 w-5 shrink-0 text-[var(--mg-text-muted)]" aria-hidden />
            <h3 className="text-lg font-semibold text-[var(--mg-text-primary)]">{t('recentCalculations')}</h3>
          </div>
          <div>
            <label className="mb-1 flex items-center gap-1.5 text-sm font-medium text-[var(--mg-text-primary)]">
              <Filter className="h-4 w-4 shrink-0 text-[var(--mg-text-muted)]" aria-hidden />
              {t('filterByFund')}
            </label>
            <select
              className={`${inputClassName} min-w-[220px]`}
              value={historyFilterFundCode}
              onChange={(e) => setHistoryFilterFundCode(e.target.value)}
              disabled={fundsLoading}
              aria-label="Filter NAV history by fund"
            >
              <option value="">All funds</option>
              {funds?.map((fund) => (
                <option key={fund.code} value={fund.code}>
                  {fund.code}
                </option>
              ))}
            </select>
          </div>
        </div>
        {navResultsLoading ? (
          <div className="flex items-center gap-2 py-6 text-[var(--mg-text-secondary)]">
            <Loader2 className="h-5 w-5 shrink-0 animate-spin" aria-hidden />
            <span>Loading calculations…</span>
          </div>
        ) : mergedRecentItems.length === 0 ? (
          <div className="flex flex-col items-center gap-2 py-10 text-center">
            <Inbox className="h-12 w-12 text-[var(--mg-text-muted)] opacity-50" aria-hidden />
            <p className="text-[var(--mg-text-secondary)]">No recent calculations yet.</p>
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="min-w-full divide-y divide-[var(--mg-border)]">
              <thead>
                <tr className="text-left text-sm font-semibold text-[var(--mg-text-secondary)]">
                  <th className="px-4 py-3">
                    <span className="inline-flex items-center gap-1.5">
                      <Building2 className="h-3.5 w-3.5 shrink-0 opacity-80" aria-hidden />
                      Fund
                    </span>
                  </th>
                  <th className="px-4 py-3">
                    <span className="inline-flex items-center gap-1.5">
                      <Calendar className="h-3.5 w-3.5 shrink-0 opacity-80" aria-hidden />
                      Trading date
                    </span>
                  </th>
                  <th className="px-4 py-3">
                    <span className="inline-flex items-center gap-1.5">
                      <Wallet className="h-3.5 w-3.5 shrink-0 opacity-80" aria-hidden />
                      Total assets
                    </span>
                  </th>
                  <th className="px-4 py-3">
                    <span className="inline-flex items-center gap-1.5">
                      <TrendingDown className="h-3.5 w-3.5 shrink-0 opacity-80" aria-hidden />
                      Total liabilities
                    </span>
                  </th>
                  <th className="px-4 py-3">
                    <span className="inline-flex items-center gap-1.5">
                      <Layers className="h-3.5 w-3.5 shrink-0 opacity-80" aria-hidden />
                      Shares
                    </span>
                  </th>
                  <th className="px-4 py-3">
                    <span className="inline-flex items-center gap-1.5">
                      <Percent className="h-3.5 w-3.5 shrink-0 opacity-80" aria-hidden />
                      NAV/share
                    </span>
                  </th>
                  <th className="w-14 px-2 py-3 text-center" scope="col">
                    <span className="sr-only">View details</span>
                    <Eye className="mx-auto h-4 w-4 text-[var(--mg-text-muted)]" aria-hidden />
                  </th>
                </tr>
              </thead>
              <tbody className="divide-y divide-[var(--mg-border)] text-[var(--mg-text-primary)]">
                {mergedRecentItems.map((item) => (
                  <tr key={item.id} className="hover:bg-[var(--mg-border-ghost)]/80">
                    <td className="px-4 py-3">{item.fundCode}</td>
                    <td className="px-4 py-3 mg-data">{formatNavDate(item.calculationDate)}</td>
                    <td className="px-4 py-3 mg-data">{item.totalAssets.toLocaleString()}</td>
                    <td className="px-4 py-3 mg-data">{item.totalLiabilities.toLocaleString()}</td>
                    <td className="px-4 py-3 mg-data">{item.outstandingShares.toLocaleString()}</td>
                    <td className="px-4 py-3 mg-data">{item.navPerShare.toLocaleString()}</td>
                    <td className="px-2 py-2 text-center">
                      <button
                        type="button"
                        onClick={() => handleViewDetails(item)}
                        className="inline-flex items-center justify-center rounded-lg p-2 text-sky-700 hover:bg-sky-500/15 dark:text-sky-400 dark:hover:bg-sky-500/10"
                        title="View details"
                        aria-label={`View details for ${item.fundCode}`}
                      >
                        <Eye className="h-5 w-5" aria-hidden />
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>

      {/* Details Modal */}
      {selectedDetail && (
        <div
          className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-[var(--mg-overlay)]"
          onClick={() => setSelectedDetail(null)}
        >
          <div
            className="mg-card max-w-2xl w-full p-6 bg-[var(--mg-bg-elevated)] shadow-[var(--mg-shadow-float)]"
            onClick={(e) => e.stopPropagation()}
          >
            <div className="mb-4 flex items-center justify-between gap-3">
              <h3 className="flex items-center gap-2 text-xl font-bold text-[var(--mg-text-primary)]">
                <ClipboardList className="h-6 w-6 shrink-0 text-[var(--mg-text-muted)]" aria-hidden />
                Calculation details
              </h3>
              <button
                type="button"
                onClick={() => setSelectedDetail(null)}
                className="rounded-md p-2 text-[var(--mg-text-muted)] hover:bg-[var(--mg-border-ghost)] hover:text-[var(--mg-text-primary)]"
                aria-label="Close"
              >
                <X className="h-5 w-5" aria-hidden />
              </button>
            </div>
            <div className="space-y-6">
              <div className="grid grid-cols-2 gap-4">
                <div>
                  <p className="flex items-center gap-1.5 text-sm font-medium text-[var(--mg-text-muted)]">
                    <ClipboardList className="h-3.5 w-3.5 shrink-0" aria-hidden />
                    ID
                  </p>
                  <p className="truncate font-mono text-sm text-[var(--mg-text-primary)]">{selectedDetail.id}</p>
                </div>
                <div>
                  <p className="flex items-center gap-1.5 text-sm font-medium text-[var(--mg-text-muted)]">
                    <Building2 className="h-3.5 w-3.5 shrink-0" aria-hidden />
                    Fund code
                  </p>
                  <p className="text-[var(--mg-text-primary)]">{selectedDetail.fundCode}</p>
                </div>
                <div>
                  <p className="flex items-center gap-1.5 text-sm font-medium text-[var(--mg-text-muted)]">
                    <Building2 className="h-3.5 w-3.5 shrink-0" aria-hidden />
                    Fund ID
                  </p>
                  <p className="font-mono text-sm text-[var(--mg-text-primary)]">{selectedDetail.fundId}</p>
                </div>
                <div>
                  <p className="flex items-center gap-1.5 text-sm font-medium text-[var(--mg-text-muted)]">
                    <CalendarClock className="h-3.5 w-3.5 shrink-0" aria-hidden />
                    Calculation date
                  </p>
                  <p className="text-[var(--mg-text-primary)]">
                    {selectedDetail.calculationDate ? new Date(selectedDetail.calculationDate).toLocaleString() : 'N/A'}
                  </p>
                </div>
                <div>
                  <p className="flex items-center gap-1.5 text-sm font-medium text-[var(--mg-text-muted)]">
                    <Calendar className="h-3.5 w-3.5 shrink-0" aria-hidden />
                    Trading date
                  </p>
                  <p className="text-[var(--mg-text-primary)]">{formatNavDate(selectedDetail.calculationDate)}</p>
                </div>
                <div>
                  <p className="flex items-center gap-1.5 text-sm font-medium text-[var(--mg-text-muted)]">
                    <CheckCircle2 className="h-3.5 w-3.5 shrink-0" aria-hidden />
                    Status
                  </p>
                  <span
                    className={`inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-medium ${
                      selectedDetail.status === 'Completed'
                        ? 'bg-emerald-500/15 text-emerald-800 dark:bg-green-900/80 dark:text-green-300'
                        : selectedDetail.status === 'Failed'
                          ? 'bg-red-500/15 text-red-800 dark:bg-red-900/80 dark:text-red-300'
                          : 'bg-amber-500/15 text-amber-900 dark:bg-yellow-900/80 dark:text-yellow-200'
                    }`}
                  >
                    {selectedDetail.status}
                  </span>
                </div>
              </div>
              <div className="border-t border-[var(--mg-border)] pt-4">
                <h4 className="mb-3 flex items-center gap-2 text-lg font-semibold text-[var(--mg-text-primary)]">
                  <BarChart3 className="h-5 w-5 shrink-0 text-[var(--mg-text-muted)]" aria-hidden />
                  Financials
                </h4>
                <div className="grid grid-cols-2 gap-4 md:grid-cols-4">
                  <div className="rounded border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] p-4">
                    <p className="flex items-center gap-1.5 text-sm font-medium text-[var(--mg-text-muted)]">
                      <Wallet className="h-3.5 w-3.5 shrink-0 text-emerald-700 dark:text-green-400" aria-hidden />
                      Total assets
                    </p>
                    <p className="text-2xl font-bold text-emerald-700 dark:text-green-300 mg-data">
                      {selectedDetail.totalAssets.toLocaleString(undefined, { minimumFractionDigits: 2, maximumFractionDigits: 2 })}
                    </p>
                  </div>
                  <div className="rounded border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] p-4">
                    <p className="flex items-center gap-1.5 text-sm font-medium text-[var(--mg-text-muted)]">
                      <TrendingDown className="h-3.5 w-3.5 shrink-0 text-red-700 dark:text-red-400" aria-hidden />
                      Total liabilities
                    </p>
                    <p className="text-2xl font-bold text-red-700 dark:text-red-300 mg-data">
                      {selectedDetail.totalLiabilities.toLocaleString(undefined, { minimumFractionDigits: 2, maximumFractionDigits: 2 })}
                    </p>
                  </div>
                  <div className="rounded border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] p-4">
                    <p className="flex items-center gap-1.5 text-sm font-medium text-[var(--mg-text-muted)]">
                      <Layers className="h-3.5 w-3.5 shrink-0 text-sky-700 dark:text-sky-400" aria-hidden />
                      Outstanding shares
                    </p>
                    <p className="text-2xl font-bold text-sky-700 dark:text-blue-300 mg-data">
                      {selectedDetail.outstandingShares.toLocaleString(undefined, { minimumFractionDigits: 2, maximumFractionDigits: 2 })}
                    </p>
                  </div>
                  <div className="rounded border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] p-4">
                    <p className="flex items-center gap-1.5 text-sm font-medium text-[var(--mg-text-muted)]">
                      <Percent className="h-3.5 w-3.5 shrink-0 text-violet-700 dark:text-purple-400" aria-hidden />
                      NAV per share
                    </p>
                    <p className="text-2xl font-bold text-violet-700 dark:text-purple-300 mg-data">
                      {selectedDetail.navPerShare.toLocaleString(undefined, { minimumFractionDigits: 4, maximumFractionDigits: 4 })}
                    </p>
                  </div>
                </div>
              </div>
            </div>
            <div className="mt-6 flex justify-end">
              <button
                type="button"
                onClick={() => setSelectedDetail(null)}
                className="mg-btn-secondary inline-flex items-center gap-2 px-4 py-2"
              >
                <X className="h-4 w-4" aria-hidden />
                Close
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
