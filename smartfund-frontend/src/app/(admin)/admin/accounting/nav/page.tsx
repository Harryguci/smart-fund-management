'use client';

import { useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import dynamic from 'next/dynamic';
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

export default function AccountingNavPage() {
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
  const [detailViewMode, setDetailViewMode] = useState<'friendly' | 'raw'>('friendly');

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
    setDetailViewMode('friendly');
  };

  return (
    <div className="space-y-6">
      <PageHeader
        title="NAV Calculation"
        description="Automated Net Asset Value (NAV) calculation for funds."
      />

      <div className="mg-card p-6">
        <h3 className="text-lg font-semibold mb-4">Calculate NAV</h3>
        <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
          <div>
            <label className="block text-sm font-medium mb-1">Trading Date</label>
            <input
              type="date"
              className="w-full px-3 py-2 border border-white/20 rounded-md bg-black/30 text-white"
              value={selectedDate}
              onChange={(e) => setSelectedDate(e.target.value)}
            />
          </div>
          <div>
            <label className="block text-sm font-medium mb-1">Fund</label>
            <select
              className="w-full px-3 py-2 border border-white/20 rounded-md bg-black/30 text-white"
              value={fundCode}
              onChange={(e) => setFundCode(e.target.value)}
              disabled={fundsLoading}
            >
              <option value="">-- Select a fund --</option>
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
            onClick={handleCalculate}
            disabled={calculateMutation.isPending || !fundCode}
            className="px-4 py-2 bg-blue-600 hover:bg-blue-700 disabled:bg-gray-600 rounded-md text-white font-medium"
          >
            {calculateMutation.isPending ? 'Calculating...' : 'Calculate NAV'}
          </button>
        </div>
        {error && (
          <div className="mt-4 p-3 bg-red-900/30 border border-red-700 rounded-md text-red-200">
            {error}
          </div>
        )}
        {calculationResult && (
          <div className="mt-6 p-4 border border-green-700 rounded-md bg-green-900/20">
            <h4 className="text-lg font-semibold text-green-300">Calculation Successful</h4>
            <div className="grid grid-cols-2 gap-2 mt-2">
              <div>Total Assets: <strong>{calculationResult.totalAssets.toLocaleString()}</strong></div>
              <div>Total Liabilities: <strong>{calculationResult.totalLiabilities.toLocaleString()}</strong></div>
              <div>Outstanding Shares: <strong>{calculationResult.outstandingShares.toLocaleString()}</strong></div>
              <div>NAV per Share: <strong>{calculationResult.navPerShare.toLocaleString()}</strong></div>
            </div>
            <p className="text-sm mt-3 text-green-200">ID: {calculationResult.id}</p>
          </div>
        )}
      </div>

      {/* Recent Calculations Table with View Details */}
      <div className="mg-card p-6">
        <div className="flex justify-between items-center mb-4">
          <h3 className="text-lg font-semibold">Recent NAV Calculations</h3>
          <div className="flex items-center space-x-4">
            <div>
              <label className="block text-sm font-medium mb-1">Filter by Fund</label>
              <select
                className="px-3 py-2 border border-white/20 rounded-md bg-black/30 text-white"
                value={historyFilterFundCode}
                onChange={(e) => setHistoryFilterFundCode(e.target.value)}
                disabled={fundsLoading}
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
        </div>
        {navResultsLoading ? (
          <p>Loading...</p>
        ) : mergedRecentItems.length === 0 ? (
          <p>No recent calculations.</p>
        ) : (
          <div className="overflow-x-auto">
            <table className="min-w-full divide-y divide-white/20">
              <thead>
                <tr className="text-left text-sm font-semibold">
                  <th className="py-3 px-4">Fund</th>
                  <th className="py-3 px-4">Trading Date</th>
                  <th className="py-3 px-4">Total Assets</th>
                  <th className="py-3 px-4">Total Liabilities</th>
                  <th className="py-3 px-4">Outstanding Shares</th>
                  <th className="py-3 px-4">NAV/Share</th>
                  <th className="py-3 px-4">Actions</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-white/10">
                {mergedRecentItems.map((item) => (
                  <tr key={item.id} className="hover:bg-white/5">
                    <td className="py-3 px-4">{item.fundCode}</td>
                    <td className="py-3 px-4">{new Date(item.tradingDate).toLocaleDateString()}</td>
                    <td className="py-3 px-4">{item.totalAssets.toLocaleString()}</td>
                    <td className="py-3 px-4">{item.totalLiabilities.toLocaleString()}</td>
                    <td className="py-3 px-4">{item.outstandingShares.toLocaleString()}</td>
                    <td className="py-3 px-4">{item.navPerShare.toLocaleString()}</td>
                    <td className="py-3 px-4">
                      <button
                        onClick={() => handleViewDetails(item)}
                        className="text-blue-400 hover:text-blue-300 underline"
                      >
                        View Details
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
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/70">
          <div className="mg-card max-w-2xl w-full p-6">
            <div className="flex justify-between items-center mb-4">
              <h3 className="text-xl font-bold">Calculation Details</h3>
              <button
                onClick={() => setSelectedDetail(null)}
                className="text-white/60 hover:text-white text-2xl leading-none"
              >
                &times;
              </button>
            </div>
            <div className="flex border-b border-white/20 pb-2 mb-4">
              <button
                onClick={() => setDetailViewMode('friendly')}
                className={`px-4 py-2 rounded-t-lg font-medium ${detailViewMode === 'friendly' ? 'bg-blue-600 text-white' : 'bg-gray-800 text-gray-300 hover:bg-gray-700'}`}
              >
                Friendly View
              </button>
              <button
                onClick={() => setDetailViewMode('raw')}
                className={`px-4 py-2 rounded-t-lg font-medium ${detailViewMode === 'raw' ? 'bg-blue-600 text-white' : 'bg-gray-800 text-gray-300 hover:bg-gray-700'}`}
              >
                Raw JSON
              </button>
            </div>
            {detailViewMode === 'friendly' ? (
              <div className="space-y-6">
                <div className="grid grid-cols-2 gap-4">
                  <div>
                    <label className="text-sm font-medium text-gray-400">ID</label>
                    <p className="text-white font-mono text-sm truncate">{selectedDetail.id}</p>
                  </div>
                  <div>
                    <label className="text-sm font-medium text-gray-400">Fund Code</label>
                    <p className="text-white">{selectedDetail.fundCode}</p>
                  </div>
                  <div>
                    <label className="text-sm font-medium text-gray-400">Fund ID</label>
                    <p className="text-white font-mono text-sm">{selectedDetail.fundId}</p>
                  </div>
                  <div>
                    <label className="text-sm font-medium text-gray-400">Calculation Date</label>
                    <p className="text-white">{selectedDetail.calculationDate ? new Date(selectedDetail.calculationDate).toLocaleString() : 'N/A'}</p>
                  </div>
                  <div>
                    <label className="text-sm font-medium text-gray-400">Trading Date</label>
                    <p className="text-white">{selectedDetail.tradingDate ? new Date(selectedDetail.tradingDate).toLocaleDateString() : 'N/A'}</p>
                  </div>
                  <div>
                    <label className="text-sm font-medium text-gray-400">Status</label>
                    <span className={`inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-medium ${selectedDetail.status === 'Completed' ? 'bg-green-900 text-green-300' : selectedDetail.status === 'Failed' ? 'bg-red-900 text-red-300' : 'bg-yellow-900 text-yellow-300'}`}>
                      {selectedDetail.status}
                    </span>
                  </div>
                </div>
                <div className="border-t border-white/20 pt-4">
                  <h4 className="text-lg font-semibold mb-2">Financials</h4>
                  <div className="grid grid-cols-2 md:grid-cols-4 gap-4">
                    <div className="bg-black/40 p-4 rounded">
                      <label className="text-sm font-medium text-gray-400">Total Assets</label>
                      <p className="text-2xl font-bold text-green-300">{selectedDetail.totalAssets.toLocaleString(undefined, {minimumFractionDigits: 2, maximumFractionDigits: 2})}</p>
                    </div>
                    <div className="bg-black/40 p-4 rounded">
                      <label className="text-sm font-medium text-gray-400">Total Liabilities</label>
                      <p className="text-2xl font-bold text-red-300">{selectedDetail.totalLiabilities.toLocaleString(undefined, {minimumFractionDigits: 2, maximumFractionDigits: 2})}</p>
                    </div>
                    <div className="bg-black/40 p-4 rounded">
                      <label className="text-sm font-medium text-gray-400">Outstanding Shares</label>
                      <p className="text-2xl font-bold text-blue-300">{selectedDetail.outstandingShares.toLocaleString(undefined, {minimumFractionDigits: 2, maximumFractionDigits: 2})}</p>
                    </div>
                    <div className="bg-black/40 p-4 rounded">
                      <label className="text-sm font-medium text-gray-400">NAV per Share</label>
                      <p className="text-2xl font-bold text-purple-300">{selectedDetail.navPerShare.toLocaleString(undefined, {minimumFractionDigits: 4, maximumFractionDigits: 4})}</p>
                    </div>
                  </div>
                </div>
              </div>
            ) : (
              <pre className="whitespace-pre-wrap text-sm bg-black/30 p-4 rounded overflow-auto max-h-96">
                {JSON.stringify(selectedDetail, null, 2)}
              </pre>
            )}
            <div className="mt-6 flex justify-between">
              <div>
                <button
                  onClick={() => setDetailViewMode(detailViewMode === 'friendly' ? 'raw' : 'friendly')}
                  className="px-4 py-2 bg-gray-800 hover:bg-gray-700 rounded-md text-sm"
                >
                  Switch to {detailViewMode === 'friendly' ? 'Raw JSON' : 'Friendly View'}
                </button>
              </div>
              <button
                onClick={() => setSelectedDetail(null)}
                className="px-4 py-2 bg-gray-700 hover:bg-gray-600 rounded-md"
              >
                Close
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
