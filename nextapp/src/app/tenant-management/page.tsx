"use client";

import { MainLayout } from "@/components/layout/main-layout";
import { AuthGuard } from "@/components/auth/auth-guard";
import { PermissionGuard } from "@/components/auth/permission-guard";
import { useQuery } from "@tanstack/react-query";
import { tenantService } from "@/services/tenant.service";
import { Button } from "@/components/ui/button";
import { useState } from "react";

export default function TenantManagementPage() {
  const [filter, setFilter] = useState("");
  const [page, setPage] = useState(0);
  const pageSize = 10;

  const { data, isLoading, refetch } = useQuery({
    queryKey: ["tenants", filter, page],
    queryFn: () =>
      tenantService.getTenants({
        filter,
        skipCount: page * pageSize,
        maxResultCount: pageSize,
      }),
  });

  return (
    <AuthGuard>
      <MainLayout>
        <PermissionGuard
          permission="AbpTenantManagement.Tenants"
          fallback={
            <div className="text-center py-12">
              <p className="text-red-600">
                You don't have permission to access this page.
              </p>
            </div>
          }
        >
          <div className="space-y-6">
            <div className="flex justify-between items-center">
              <h1 className="text-3xl font-bold">Tenant Management</h1>
              <PermissionGuard permission="AbpTenantManagement.Tenants.Create">
                <Button>Create New Tenant</Button>
              </PermissionGuard>
            </div>

            <div className="flex gap-4">
              <input
                type="text"
                placeholder="Search tenants..."
                value={filter}
                onChange={(e) => setFilter(e.target.value)}
                className="flex-1 px-4 py-2 border rounded-md"
              />
              <Button variant="outline" onClick={() => refetch()}>
                Search
              </Button>
            </div>

            {isLoading ? (
              <div className="text-center py-12">
                <p>Loading tenants...</p>
              </div>
            ) : (
              <div className="bg-white rounded-lg shadow overflow-hidden">
                <table className="min-w-full divide-y divide-gray-200">
                  <thead className="bg-gray-50">
                    <tr>
                      <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase tracking-wider">
                        Name
                      </th>
                      <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase tracking-wider">
                        ID
                      </th>
                      <th className="px-6 py-3 text-right text-xs font-medium text-gray-500 uppercase tracking-wider">
                        Actions
                      </th>
                    </tr>
                  </thead>
                  <tbody className="bg-white divide-y divide-gray-200">
                    {data?.items.map((tenant) => (
                      <tr key={tenant.id}>
                        <td className="px-6 py-4 whitespace-nowrap text-sm font-medium text-gray-900">
                          {tenant.name}
                        </td>
                        <td className="px-6 py-4 whitespace-nowrap text-sm text-gray-500">
                          {tenant.id}
                        </td>
                        <td className="px-6 py-4 whitespace-nowrap text-right text-sm font-medium">
                          <PermissionGuard permission="AbpTenantManagement.Tenants.Update">
                            <Button variant="ghost" size="sm">
                              Edit
                            </Button>
                          </PermissionGuard>
                          <PermissionGuard permission="AbpTenantManagement.Tenants.Delete">
                            <Button variant="ghost" size="sm">
                              Delete
                            </Button>
                          </PermissionGuard>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>

                {data && data.totalCount > pageSize && (
                  <div className="bg-white px-4 py-3 flex items-center justify-between border-t border-gray-200 sm:px-6">
                    <div className="flex-1 flex justify-between sm:hidden">
                      <Button
                        variant="outline"
                        onClick={() => setPage(page - 1)}
                        disabled={page === 0}
                      >
                        Previous
                      </Button>
                      <Button
                        variant="outline"
                        onClick={() => setPage(page + 1)}
                        disabled={(page + 1) * pageSize >= data.totalCount}
                      >
                        Next
                      </Button>
                    </div>
                    <div className="hidden sm:flex-1 sm:flex sm:items-center sm:justify-between">
                      <div>
                        <p className="text-sm text-gray-700">
                          Showing{" "}
                          <span className="font-medium">{page * pageSize + 1}</span>{" "}
                          to{" "}
                          <span className="font-medium">
                            {Math.min((page + 1) * pageSize, data.totalCount)}
                          </span>{" "}
                          of <span className="font-medium">{data.totalCount}</span>{" "}
                          results
                        </p>
                      </div>
                      <div>
                        <nav className="relative z-0 inline-flex rounded-md shadow-sm -space-x-px">
                          <Button
                            variant="outline"
                            size="sm"
                            onClick={() => setPage(page - 1)}
                            disabled={page === 0}
                          >
                            Previous
                          </Button>
                          <Button
                            variant="outline"
                            size="sm"
                            onClick={() => setPage(page + 1)}
                            disabled={(page + 1) * pageSize >= data.totalCount}
                          >
                            Next
                          </Button>
                        </nav>
                      </div>
                    </div>
                  </div>
                )}
              </div>
            )}
          </div>
        </PermissionGuard>
      </MainLayout>
    </AuthGuard>
  );
}
