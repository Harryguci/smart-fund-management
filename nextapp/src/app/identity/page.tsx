"use client";

import { MainLayout } from "@/components/layout/main-layout";
import { AuthGuard } from "@/components/auth/auth-guard";
import { PermissionGuard } from "@/components/auth/permission-guard";
import { useQuery } from "@tanstack/react-query";
import { identityService } from "@/services/identity.service";
import { Button } from "@/components/ui/button";
import { useState } from "react";
import { UserEditDialog } from "@/components/identity/user-edit-dialog";
import { UserDeleteDialog } from "@/components/identity/user-delete-dialog";
import { UserCreateDialog } from "@/components/identity/user-create-dialog";
import { IdentityUserDto } from "@/types/abp";

export default function IdentityPage() {
  const [searchFilter, setSearchFilter] = useState("");
  const [filter, setFilter] = useState("");
  const [page, setPage] = useState(0);
  const pageSize = 10;
  const [editingUser, setEditingUser] = useState<IdentityUserDto | null>(null);
  const [deletingUser, setDeletingUser] = useState<IdentityUserDto | null>(
    null
  );
  const [isCreating, setIsCreating] = useState(false);

  const { data, isLoading } = useQuery({
    queryKey: ["users", filter, page],
    queryFn: () =>
      identityService.getUsers({
        filter,
        skipCount: page * pageSize,
        maxResultCount: pageSize,
      }),
  });

  const handleSearch = () => {
    setFilter(searchFilter);
    setPage(0);
  };

  return (
    <AuthGuard>
      <MainLayout>
        <PermissionGuard
          permission="AbpIdentity.Users"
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
              <h1 className="text-3xl font-bold text-gray-900 dark:text-white">User Management</h1>
              <PermissionGuard permission="AbpIdentity.Users.Create">
                <Button onClick={() => setIsCreating(true)}>
                  Create New User
                </Button>
              </PermissionGuard>
            </div>

            <div className="flex gap-4">
              <input
                type="text"
                placeholder="Search users..."
                value={searchFilter}
                onChange={(e) => setSearchFilter(e.target.value)}
                onKeyDown={(e) => e.key === "Enter" && handleSearch()}
                className="flex-1 px-4 py-2.5 border rounded-lg bg-white dark:bg-gray-900 text-gray-900 dark:text-white placeholder:text-gray-400 dark:placeholder:text-gray-500 border-gray-300 dark:border-gray-600 focus:ring-2 focus:ring-blue-500 dark:focus:ring-blue-400 focus:border-transparent outline-none transition-all"
              />
              <Button variant="outline" onClick={handleSearch}>
                Search
              </Button>
            </div>

            {isLoading ? (
              <div className="text-center py-12">
                <p className="text-gray-600 dark:text-gray-400">Loading users...</p>
              </div>
            ) : (
              <div className="bg-white dark:bg-gray-900 rounded-lg shadow-lg overflow-hidden border border-gray-200 dark:border-gray-700">
                <table className="min-w-full divide-y divide-gray-200 dark:divide-gray-700">
                  <thead className="bg-gray-50 dark:bg-gray-800/50">
                    <tr>
                      <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 dark:text-gray-400 uppercase tracking-wider">
                        Username
                      </th>
                      <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 dark:text-gray-400 uppercase tracking-wider">
                        Email
                      </th>
                      <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 dark:text-gray-400 uppercase tracking-wider">
                        Name
                      </th>
                      <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 dark:text-gray-400 uppercase tracking-wider">
                        Status
                      </th>
                      <th className="px-6 py-3 text-right text-xs font-medium text-gray-500 dark:text-gray-400 uppercase tracking-wider">
                        Actions
                      </th>
                    </tr>
                  </thead>
                  <tbody className="bg-white dark:bg-gray-900 divide-y divide-gray-200 dark:divide-gray-700">
                    {data?.items?.map((user) => (
                      <tr key={user.id} className="hover:bg-gray-50 dark:hover:bg-gray-800 transition-colors">
                        <td className="px-6 py-4 whitespace-nowrap text-sm font-medium text-gray-900 dark:text-white">
                          {user.userName}
                        </td>
                        <td className="px-6 py-4 whitespace-nowrap text-sm text-gray-500 dark:text-gray-400">
                          {user.email}
                        </td>
                        <td className="px-6 py-4 whitespace-nowrap text-sm text-gray-500 dark:text-gray-400">
                          {user.name} {user.surname}
                        </td>
                        <td className="px-6 py-4 whitespace-nowrap">
                          <span
                            className={`px-2 inline-flex text-xs leading-5 font-semibold rounded-full ${
                              user.isActive
                                ? "bg-green-100 text-green-800"
                                : "bg-red-100 text-red-800"
                            }`}
                          >
                            {user.isActive ? "Active" : "Inactive"}
                          </span>
                        </td>
                        <td className="px-6 py-4 whitespace-nowrap text-right text-sm font-medium">
                          <PermissionGuard permission="AbpIdentity.Users.Update">
                            <Button
                              variant="ghost"
                              size="sm"
                              onClick={() => setEditingUser(user)}
                            >
                              Edit
                            </Button>
                          </PermissionGuard>
                          <PermissionGuard permission="AbpIdentity.Users.Delete">
                            <Button
                              variant="ghost"
                              size="sm"
                              onClick={() => setDeletingUser(user)}
                            >
                              Delete
                            </Button>
                          </PermissionGuard>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>

                {data && data.totalCount > pageSize && (
                  <div className="bg-white dark:bg-gray-900 px-4 py-3 flex items-center justify-between border-t border-gray-200 dark:border-gray-700 sm:px-6">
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
                        <p className="text-sm text-gray-700 dark:text-gray-300">
                          Showing{" "}
                          <span className="font-medium">
                            {page * pageSize + 1}
                          </span>{" "}
                          to{" "}
                          <span className="font-medium">
                            {Math.min((page + 1) * pageSize, data.totalCount)}
                          </span>{" "}
                          of{" "}
                          <span className="font-medium">{data.totalCount}</span>{" "}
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

          {/* Create Dialog */}
          <UserCreateDialog
            isOpen={isCreating}
            onClose={() => setIsCreating(false)}
          />

          {/* Edit Dialog */}
          {editingUser && (
            <UserEditDialog
              user={editingUser}
              isOpen={!!editingUser}
              onClose={() => setEditingUser(null)}
            />
          )}

          {/* Delete Dialog */}
          {deletingUser && (
            <UserDeleteDialog
              user={deletingUser}
              isOpen={!!deletingUser}
              onClose={() => setDeletingUser(null)}
            />
          )}
        </PermissionGuard>
      </MainLayout>
    </AuthGuard>
  );
}
