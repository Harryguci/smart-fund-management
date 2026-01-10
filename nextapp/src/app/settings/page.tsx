"use client";

import { MainLayout } from "@/components/layout/main-layout";
import { AuthGuard } from "@/components/auth/auth-guard";
import { PermissionGuard } from "@/components/auth/permission-guard";
import { useAppConfig } from "@/hooks/use-auth";
import { Button } from "@/components/ui/button";

export default function SettingsPage() {
  const { config, isLoading } = useAppConfig();

  return (
    <AuthGuard>
      <MainLayout>
        <PermissionGuard
          permission="SettingManagement.Emailing"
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
              <h1 className="text-3xl font-bold text-gray-900 dark:text-white">Settings Management</h1>
            </div>

            {isLoading ? (
              <div className="text-center py-12">
                <p className="text-gray-600 dark:text-gray-400">Loading settings...</p>
              </div>
            ) : (
              <div className="grid gap-6">
                <div className="bg-white dark:bg-gray-800 rounded-lg shadow dark:shadow-gray-700/50 p-6 border border-gray-200 dark:border-gray-700">
                  <h2 className="text-xl font-semibold mb-4 text-gray-900 dark:text-white">Application Settings</h2>
                  <div className="space-y-4">
                    <div>
                      <label className="block text-sm font-medium text-gray-700 dark:text-gray-300 mb-2">
                        Default Language
                      </label>
                      <p className="text-sm text-gray-600 dark:text-gray-400">
                        {config?.localization.currentCulture.displayName}
                      </p>
                    </div>
                    <div>
                      <label className="block text-sm font-medium text-gray-700 dark:text-gray-300 mb-2">
                        Time Zone
                      </label>
                      <p className="text-sm text-gray-600 dark:text-gray-400">
                        {config?.timing.timeZone.iana.timeZoneName}
                      </p>
                    </div>
                  </div>
                </div>

                <div className="bg-white dark:bg-gray-800 rounded-lg shadow dark:shadow-gray-700/50 p-6 border border-gray-200 dark:border-gray-700">
                  <h2 className="text-xl font-semibold mb-4 text-gray-900 dark:text-white">Multi-Tenancy</h2>
                  <div className="space-y-4">
                    <div>
                      <label className="block text-sm font-medium text-gray-700 dark:text-gray-300 mb-2">
                        Status
                      </label>
                      <span
                        className={`px-2 inline-flex text-xs leading-5 font-semibold rounded-full ${
                          config?.multiTenancy.isEnabled
                            ? "bg-green-100 text-green-800 dark:bg-green-900/30 dark:text-green-400"
                            : "bg-gray-100 text-gray-800 dark:bg-gray-700 dark:text-gray-300"
                        }`}
                      >
                        {config?.multiTenancy.isEnabled ? "Enabled" : "Disabled"}
                      </span>
                    </div>
                    {config?.currentTenant.isAvailable && (
                      <div>
                        <label className="block text-sm font-medium text-gray-700 dark:text-gray-300 mb-2">
                          Current Tenant
                        </label>
                        <p className="text-sm text-gray-600 dark:text-gray-400">
                          {config.currentTenant.name || "N/A"}
                        </p>
                      </div>
                    )}
                  </div>
                </div>

                <div className="bg-white dark:bg-gray-800 rounded-lg shadow dark:shadow-gray-700/50 p-6 border border-gray-200 dark:border-gray-700">
                  <h2 className="text-xl font-semibold mb-4 text-gray-900 dark:text-white">Available Languages</h2>
                  <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                    {config?.localization.languages.map((lang) => (
                      <div
                        key={lang.cultureName}
                        className="flex items-center justify-between p-3 border border-gray-200 dark:border-gray-700 rounded-md bg-gray-50 dark:bg-gray-700/50"
                      >
                        <div>
                          <p className="font-medium text-gray-900 dark:text-white">{lang.displayName}</p>
                          <p className="text-sm text-gray-500 dark:text-gray-400">{lang.cultureName}</p>
                        </div>
                        {config.localization.currentCulture.cultureName ===
                          lang.cultureName && (
                          <span className="px-2 py-1 text-xs bg-blue-100 text-blue-800 dark:bg-blue-900/30 dark:text-blue-400 rounded">
                            Current
                          </span>
                        )}
                      </div>
                    ))}
                  </div>
                </div>

                <div className="flex justify-end">
                  <Button>Save Settings</Button>
                </div>
              </div>
            )}
          </div>
        </PermissionGuard>
      </MainLayout>
    </AuthGuard>
  );
}
