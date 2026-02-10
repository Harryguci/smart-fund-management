"use client";

import * as React from "react";
import Link from "next/link";
import {
  Card,
  CardHeader,
  CardTitle,
  CardDescription,
  CardContent,
} from "@sfms/ui-components/components/card";
import { Button } from "@sfms/ui-components/components/button";
import { Input } from "@sfms/ui-components/components/input";
import { Select } from "@sfms/ui-components/components/select";
import {
  useInvestorProfiles,
  useDeleteInvestorProfile,
} from "@sfms/api-client";
import { InvestorStatus } from "@sfms/types";
import { format } from "date-fns";
import { useSession } from "next-auth/react";
import { Edit, Trash2, Eye, Plus } from "lucide-react";
import Modal from "antd/es/modal";
const { confirm } = Modal;
export default function InvestorProfilePage() {
  const [searchTerm, setSearchTerm] = React.useState("");
  const [statusFilter, setStatusFilter] = React.useState("");
  const [sorting, setSorting] = React.useState("creationTime desc");
  const [page, setPage] = React.useState(0);
  const [pageSize, setPageSize] = React.useState(10);
  const { data: session, status } = useSession();

  const deleteMutation = useDeleteInvestorProfile();

  // Debounce search term to avoid excessive API calls
  const [debouncedSearch, setDebouncedSearch] = React.useState(searchTerm);
  React.useEffect(() => {
    const timer = setTimeout(() => setDebouncedSearch(searchTerm), 500);
    return () => clearTimeout(timer);
  }, [searchTerm]);

  const { data, isLoading, isError, error } = useInvestorProfiles({
    skipCount: page * pageSize,
    maxResultCount: pageSize,
    sorting: sorting,
    filter: debouncedSearch || undefined,
    status: statusFilter || undefined,
    enabled: status === "authenticated",
  });

  const investors = data?.items || [];
  const totalCount = data?.totalCount || 0;
  const totalPages = Math.ceil(totalCount / pageSize);

  const handleNextPage = () => {
    if (page < totalPages - 1) setPage((p) => p + 1);
  };

  const handlePrevPage = () => {
    if (page > 0) setPage((p) => p - 1);
  };

  const handleDelete = async (id: string) => {
    if (
      confirm(
        "Are you sure you want to delete this investor? This action cannot be undone.",
      )
    ) {
      try {
        await deleteMutation.mutateAsync(id);
      } catch (e) {
        console.error("Failed to delete investor", e);
        alert("Failed to delete investor");
      }
    }
  };

  const getStatusBadge = (status: InvestorStatus) => {
    switch (status) {
      case InvestorStatus.Active:
        return (
          <span className="inline-flex items-center rounded-full px-2.5 py-0.5 text-xs font-semibold bg-green-100 text-green-800 dark:bg-green-800/20 dark:text-green-400">
            Active
          </span>
        );
      case InvestorStatus.Pending:
        return (
          <span className="inline-flex items-center rounded-full px-2.5 py-0.5 text-xs font-semibold bg-yellow-100 text-yellow-800 dark:bg-yellow-800/20 dark:text-yellow-400">
            Pending
          </span>
        );
      case InvestorStatus.Suspended:
        return (
          <span className="inline-flex items-center rounded-full px-2.5 py-0.5 text-xs font-semibold bg-red-100 text-red-800 dark:bg-red-800/20 dark:text-red-400">
            Suspended
          </span>
        );
      case InvestorStatus.Inactive:
        return (
          <span className="inline-flex items-center rounded-full px-2.5 py-0.5 text-xs font-semibold bg-gray-100 text-gray-800 dark:bg-gray-800/20 dark:text-gray-400">
            Inactive
          </span>
        );
      case InvestorStatus.RequiresKyc:
        return (
          <span className="inline-flex items-center rounded-full px-2.5 py-0.5 text-xs font-semibold bg-orange-100 text-orange-800 dark:bg-orange-800/20 dark:text-orange-400">
            Requires KYC
          </span>
        );
      case InvestorStatus.ComplianceReview:
        return (
          <span className="inline-flex items-center rounded-full px-2.5 py-0.5 text-xs font-semibold bg-blue-100 text-blue-800 dark:bg-blue-800/20 dark:text-blue-400">
            Review
          </span>
        );
      default:
        return (
          <span className="inline-flex items-center rounded-full px-2.5 py-0.5 text-xs font-semibold bg-gray-100 text-gray-800 dark:bg-gray-800/20 dark:text-gray-400">
            Unknown
          </span>
        );
    }
  };

  return (
    <div className="container mx-auto py-6 space-y-6">
      <div className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
        <div>
          <h1 className="text-3xl font-bold tracking-tight">Investors</h1>
          <p className="text-muted-foreground">
            Manage investor profiles and verification status.
          </p>
        </div>
        <div className="flex items-center space-x-2">
          <Link href="/investors/create">
            <Button>
              <Plus className="mr-2 h-4 w-4" />
              Add Investor
            </Button>
          </Link>
        </div>
      </div>
      <Card>
        <CardHeader>
          <CardTitle>Investors</CardTitle>
          <CardDescription>
            Manage and view registered investor profiles.
          </CardDescription>
        </CardHeader>
        <CardContent>
          <div className="flex items-center justify-between py-4">
            <div className="flex flex-1 items-center space-x-2 me-2">
              <Input
                placeholder="Filter investors..."
                value={searchTerm}
                onChange={(e) => setSearchTerm(e.target.value)}
                className="max-w-sm py-1 px-3"
              />
              <div className="w-[180px]">
                <Select
                  value={statusFilter}
                  onChange={(e) => setStatusFilter(e.target.value)}
                  options={[
                    { value: "", label: "All Statuses" },
                    { value: "Active", label: "Active" },
                    { value: "Pending", label: "Pending" },
                    { value: "Suspended", label: "Suspended" },
                    { value: "Inactive", label: "Inactive" },
                    { value: "RequiresKyc", label: "Requires KYC" },
                    { value: "ComplianceReview", label: "Compliance Review" },
                  ]}
                  placeholder="Filter by Status"
                />
              </div>
            </div>
            <div className="flex items-center space-x-2">
              <span className="text-sm text-gray-500 p-1">
                Showing {investors.length} of {totalCount}
              </span>
              <Button
                variant="outline"
                size="icon"
                onClick={handlePrevPage}
                disabled={page === 0 || isLoading}
                className="p-1"
              >
                &lt;
              </Button>
              <Button
                variant="outline"
                size="icon"
                onClick={handleNextPage}
                disabled={page >= totalPages - 1 || isLoading}
                className="p-1"
              >
                &gt;
              </Button>
            </div>
          </div>
          <div className="rounded-md border border-gray-200 dark:border-gray-800">
            <div className="w-full overflow-auto">
              <table className="w-full text-sm text-left text-gray-900 dark:text-gray-200">
                <thead className="bg-gray-50 dark:bg-gray-900 text-gray-500 dark:text-gray-400 font-medium border-b border-gray-200 dark:border-gray-800">
                  <tr>
                    <th className="h-12 px-4 align-middle">Name</th>
                    <th className="h-12 px-4 align-middle">Email</th>
                    <th className="h-12 px-4 align-middle">Identity</th>
                    <th className="h-12 px-4 align-middle">Status</th>
                    <th className="h-12 px-4 align-middle">Date of Birth</th>
                    <th className="h-12 px-4 align-middle">Created At</th>
                    <th className="h-12 px-4 align-middle text-right">
                      Actions
                    </th>
                  </tr>
                </thead>
                <tbody>
                  {isLoading ? (
                    <tr>
                      <td
                        colSpan={7}
                        className="h-24 text-center text-gray-500 dark:text-gray-400"
                      >
                        Loading...
                      </td>
                    </tr>
                  ) : isError ? (
                    <tr>
                      <td
                        colSpan={7}
                        className="h-24 text-center text-red-500 dark:text-red-400"
                      >
                        Error loading investors:{" "}
                        {error instanceof Error
                          ? error.message
                          : "Unknown error"}
                      </td>
                    </tr>
                  ) : investors.length === 0 ? (
                    <tr>
                      <td
                        colSpan={7}
                        className="h-24 text-center text-gray-500 dark:text-gray-400"
                      >
                        No results.
                      </td>
                    </tr>
                  ) : (
                    investors.map((investor) => (
                      <tr
                        key={investor.id}
                        className="border-b border-gray-100 dark:border-gray-800 hover:bg-gray-50 dark:hover:bg-gray-800/50 transition-colors"
                      >
                        <td className="p-4 font-medium">{investor.fullName}</td>
                        <td className="p-4">{investor.email}</td>
                        <td className="p-4">{investor.identityNumber}</td>
                        <td className="p-4">
                          {getStatusBadge(investor.status)}
                        </td>
                        <td className="p-4">
                          {investor.dateOfBirth
                            ? format(
                                new Date(investor.dateOfBirth),
                                "MMM d, yyyy",
                              )
                            : "-"}
                        </td>
                        <td className="p-4">
                          {investor.creationTime
                            ? format(
                                new Date(investor.creationTime),
                                "MMM d, yyyy",
                              )
                            : "-"}
                        </td>
                        <td className="p-4 text-right">
                          <div className="flex items-center justify-end gap-2">
                            <Link
                              className="flex items-center justify-center"
                              href={`/investors/${investor.id}/edit`}
                            >
                              <Button
                                variant="outline"
                                size="icon"
                                title="Edit"
                                className="p-2 cursor-pointer"
                              >
                                <Edit className="h-4 w-4" />
                              </Button>
                            </Link>
                            <div className="flex items-center justify-center">
                              <Button
                                variant="outline"
                                size="icon"
                                className="text-red-500 hover:text-red-600 hover:bg-red-50 p-2 cursor-pointer"
                                title="Delete"
                                onClick={() => handleDelete(investor.id)}
                              >
                                <Trash2 className="h-4 w-4" />
                              </Button>
                            </div>
                          </div>
                        </td>
                      </tr>
                    ))
                  )}
                </tbody>
              </table>
            </div>
          </div>
        </CardContent>
      </Card>
    </div>
  );
}
