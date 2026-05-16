'use client';

import { FundListItemDto, NavCalculationDto } from '@/lib/api/accounting';

interface RecentCalculationsTableProps {
  recentCalculations?: {
    items: NavCalculationDto[];
    totalCount?: number;
  };
  historyFilterFundCode: string;
  onHistoryFilterFundCodeChange: (fundCode: string) => void;
  funds?: FundListItemDto[];
  fundsLoading: boolean;
  isLoading: boolean;
}

export default function RecentCalculationsTable({
  recentCalculations,
  historyFilterFundCode,
  onHistoryFilterFundCodeChange,
  funds,
  fundsLoading,
  isLoading,
}: RecentCalculationsTableProps) {
  const items = recentCalculations?.items ?? [];
  const totalCount = recentCalculations?.totalCount;

  return (
    <div className="mg-card p-6">
      <div className="flex flex-col gap-4 sm:flex-row sm:items-end sm:justify-between mb-4">
        <h3 className="text-lg font-semibold">NAV calculation history</h3>
        <div className="w-full sm:w-72">
          <label className="block text-sm font-medium mb-1">Filter by fund</label>
          <select
            className="w-full px-3 py-2 border border-[var(--mg-border-strong)] rounded-md bg-[var(--mg-bg-subtle)] text-[var(--mg-text-primary)]"
            value={historyFilterFundCode}
            onChange={(e) => onHistoryFilterFundCodeChange(e.target.value)}
            disabled={fundsLoading}
            aria-label="Filter NAV history by fund"
          >
            <option value="">All funds</option>
            {funds?.map((fund) => (
              <option key={`hist-${fund.code}-${fund.id}`} value={fund.code}>
                {fund.code} — {fund.name}
              </option>
            ))}
          </select>
        </div>
      </div>

      {totalCount != null && items.length > 0 && (
        <p className="text-sm text-[var(--mg-text-muted)] mb-3">
          Showing {items.length}
          {totalCount > items.length ? ` of ${totalCount} matching rows` : ` row${items.length === 1 ? '' : 's'}`}
          {historyFilterFundCode.trim() ? ` (fund: ${historyFilterFundCode})` : ''}
        </p>
      )}

      {isLoading ? (
        <p>Loading...</p>
      ) : items.length === 0 ? (
        <p className="text-[var(--mg-text-muted)]">No calculations yet.</p>
      ) : (
        <div className="overflow-x-auto">
          <table className="w-full border-collapse">
            <thead>
              <tr className="border-b border-[var(--mg-border-strong)]">
                <th className="text-left py-2">Fund</th>
                <th className="text-left py-2">Date</th>
                <th className="text-left py-2">Status</th>
                <th className="text-left py-2">NAV/Share</th>
              </tr>
            </thead>
            <tbody>
              {items.map((calc) => (
                <tr key={calc.id} className="border-b border-[var(--mg-border)] hover:bg-[var(--mg-surface-hover)]">
                  <td className="py-2">
                    <div className="font-medium">{calc.fundCode || 'N/A'}</div>
                    <div className="text-xs text-[var(--mg-text-muted)]">{calc.fundId}</div>
                  </td>
                  <td className="py-2">{new Date(calc.calculationDate).toLocaleDateString()}</td>
                  <td className="py-2">
                    <span
                      className={`px-2 py-1 rounded text-xs ${
                        calc.status === 'Completed' ? 'bg-green-900/30 text-green-300' : 'bg-yellow-900/30 text-yellow-300'
                      }`}
                    >
                      {calc.status}
                    </span>
                  </td>
                  <td className="py-2 font-mono">{calc.navPerShare.toLocaleString()}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}
