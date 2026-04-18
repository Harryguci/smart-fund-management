'use client';

import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import dynamic from 'next/dynamic';
import { calculateNav, getNavResults, CalculateNavRequest, getFunds } from '@/lib/api/accounting';

const PageHeader = dynamic(
  () => import('@/components/layout/page-header').then((mod) => mod.PageHeader),
  { ssr: false }
);

const RecentCalculationsTable = dynamic(
  () => import('@/components/accounting/RecentCalculationsTable'),
  { ssr: false }
);

export default function AccountingNavPage() {
  const queryClient = useQueryClient();
  const [selectedDate, setSelectedDate] = useState<string>(() => {
    const today = new Date();
    return today.toISOString().split('T')[0];
  });
  const [fundId, setFundId] = useState<string>('');
  const [calculationResult, setCalculationResult] = useState<any>(null);
  const [error, setError] = useState<string>('');

  // Fetch funds for dropdown
  const { data: funds, isLoading: fundsLoading } = useQuery({
    queryKey: ['funds'],
    queryFn: () => getFunds(),
  });

  // Fetch recent NAV calculations
  const { data: recentCalculations, isLoading: navResultsLoading } = useQuery({
    queryKey: ['navResults'],
    queryFn: () => getNavResults({ maxResultCount: 10 }),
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
    if (!fundId.trim()) {
      setError('Please select a fund');
      return;
    }
    const request: CalculateNavRequest = {
      tradingDate: new Date(selectedDate).toISOString(),
      fundId,
    };
    calculateMutation.mutate(request);
  };

  const isLoading = navResultsLoading || fundsLoading;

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
              value={fundId}
              onChange={(e) => setFundId(e.target.value)}
              disabled={fundsLoading}
            >
              <option value="">-- Select a fund --</option>
              {funds?.map((fund) => (
                <option key={fund.id} value={fund.id}>
                  {fund.code} - {fund.name}
                </option>
              ))}
            </select>
          </div>
        </div>
        <div className="mt-6">
          <button
            onClick={handleCalculate}
            disabled={calculateMutation.isPending || !fundId}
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

      <RecentCalculationsTable recentCalculations={recentCalculations} isLoading={isLoading} />
    </div>
  );
}
