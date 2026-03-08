"use client";

import { useAdminInvestors } from "@/features/admin/queries/use-admin-investors";
import { useState } from "react";
import { PageHeader } from "@/components/layout/page-header";
import Link from "next/link";
import { Search } from "lucide-react";

export default function AdminInvestorsPage() {
  const [page, setPage] = useState(1);
  const pageSize = 10;
  
  const { data, isLoading } = useAdminInvestors({
    skipCount: (page - 1) * pageSize,
    maxResultCount: pageSize,
  });

  return (
    <div className="space-y-6">
      <PageHeader
        title="Investor Profiles"
        description="Manage all signed-up investors on the platform."
      />

      <div className="flex items-center justify-between">
        <div className="relative w-full max-w-sm">
          <div className="pointer-events-none absolute inset-y-0 left-0 flex items-center pl-3">
            <Search className="h-4 w-4 text-slate-400" />
          </div>
          <input
            type="text"
            className="block w-full rounded-md border border-slate-300 bg-white py-2 pl-10 pr-3 text-sm placeholder-slate-500 focus:border-blue-500 focus:outline-none focus:ring-1 focus:ring-blue-500"
            placeholder="Search investors (Name, Email, ID)..."
          />
        </div>
      </div>

      <div className="overflow-hidden rounded-xl border border-slate-200 bg-white">
        <table className="min-w-full divide-y divide-slate-200">
          <thead className="bg-slate-50">
            <tr>
              <th className="px-6 py-3 text-left text-xs font-medium uppercase tracking-wider text-slate-500">Name & Email</th>
              <th className="px-6 py-3 text-left text-xs font-medium uppercase tracking-wider text-slate-500">Identity Number</th>
              <th className="px-6 py-3 text-left text-xs font-medium uppercase tracking-wider text-slate-500">Status</th>
              <th className="px-6 py-3 text-right text-xs font-medium uppercase tracking-wider text-slate-500">Actions</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-200 bg-white">
            {isLoading ? (
              <tr>
                <td colSpan={4} className="px-6 py-12 text-center text-sm text-slate-500">
                  Loading investors...
                </td>
              </tr>
            ) : (!data?.items || data.items.length === 0) ? (
              <tr>
                <td colSpan={4} className="px-6 py-12 text-center text-sm text-slate-500">
                  No investors found.
                </td>
              </tr>
            ) : (
              data.items.map((investor) => (
                <tr key={investor.id} className="hover:bg-slate-50">
                  <td className="whitespace-nowrap px-6 py-4">
                    <div className="flex items-center">
                      <div>
                        <div className="font-medium text-slate-900">{investor.fullName}</div>
                        <div className="text-sm text-slate-500">{investor.email}</div>
                      </div>
                    </div>
                  </td>
                  <td className="whitespace-nowrap px-6 py-4 text-sm text-slate-500">
                    {investor.identityNumber}
                  </td>
                  <td className="whitespace-nowrap px-6 py-4">
                    <span className={`inline-flex items-center rounded-full px-2.5 py-0.5 text-xs font-medium ${
                      investor.status === "Active" ? "bg-green-100 text-green-800" :
                      investor.status === "Pending" ? "bg-yellow-100 text-yellow-800" :
                      "bg-slate-100 text-slate-800"
                    }`}>
                      {investor.status}
                    </span>
                  </td>
                  <td className="whitespace-nowrap px-6 py-4 text-right text-sm font-medium">
                    <Link
                      href={`/admin/investors/${investor.id}` as any}
                      className="text-blue-600 hover:text-blue-900"
                    >
                      View Details
                    </Link>
                  </td>
                </tr>
              ))
            )}
          </tbody>
        </table>
        
        {data && data.totalCount > pageSize && (
          <div className="flex items-center justify-between border-t border-slate-200 bg-white px-6 py-3">
            <div className="text-sm text-slate-500">
              Showing <span className="font-medium">{(page - 1) * pageSize + 1}</span> to <span className="font-medium">{Math.min(page * pageSize, data.totalCount)}</span> of <span className="font-medium">{data.totalCount}</span> results
            </div>
            <div className="flex gap-2">
              <button
                onClick={() => setPage((p) => Math.max(1, p - 1))}
                disabled={page === 1}
                className="rounded border px-3 py-1 text-sm disabled:opacity-50"
              >
                Previous
              </button>
              <button
                onClick={() => setPage((p) => p + 1)}
                disabled={page * pageSize >= data.totalCount}
                className="rounded border px-3 py-1 text-sm disabled:opacity-50"
              >
                Next
              </button>
            </div>
          </div>
        )}
      </div>
    </div>
  );
}
