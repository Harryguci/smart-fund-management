'use client';

import { NavCalculationDto } from '@/lib/api/accounting';

interface RecentCalculationsTableProps {
  recentCalculations?: {
    items: NavCalculationDto[];
  };
  isLoading: boolean;
}

export default function RecentCalculationsTable({ recentCalculations, isLoading }: RecentCalculationsTableProps) {
  return (
    <div className="mg-card p-6">
      <h3 className="text-lg font-semibold mb-4">Recent NAV Calculations</h3>
      {isLoading ? (
        <p>Loading...</p>
      ) : recentCalculations?.items.length === 0 ? (
        <p className="text-white/60">No calculations yet.</p>
      ) : (
        <div className="overflow-x-auto">
          <table className="w-full border-collapse">
            <thead>
              <tr className="border-b border-white/20">
                <th className="text-left py-2">Fund</th>
                <th className="text-left py-2">Date</th>
                <th className="text-left py-2">Status</th>
                <th className="text-left py-2">NAV/Share</th>
              </tr>
            </thead>
            <tbody>
              {recentCalculations?.items.map((calc) => (
                <tr key={calc.id} className="border-b border-white/10 hover:bg-white/5">
                  <td className="py-2">
                    <div className="font-medium">{calc.fundCode || 'N/A'}</div>
                    <div className="text-xs text-white/60">{calc.fundId}</div>
                  </td>
                  <td className="py-2">{new Date(calc.calculationDate).toLocaleDateString()}</td>
                  <td className="py-2">
                    <span className={`px-2 py-1 rounded text-xs ${calc.status === 'Completed' ? 'bg-green-900/30 text-green-300' : 'bg-yellow-900/30 text-yellow-300'}`}>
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
