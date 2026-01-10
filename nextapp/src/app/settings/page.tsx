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
              <h1 className="text-3xl font-bold">Settings Management</h1>
            </div>

            {isLoading ? (
              <div className="text-center py-12">
                <p>Loading settings...</p>
              </div>
            ) : (
              <div className="grid gap-6">
                <div className="bg-white rounded-lg shadow p-6">
                  <h2 className="text-xl font-semibold mb-4">Application Settings</h2>
                  <div className="space-y-4">
                    <div>
                      <label className="block text-sm font-medium text-gray-700 mb-2">
                        Default Language
                      </label>
                      <p className="text-sm text-gray-600">
                        {config?.localization.currentCulture.displayName}
                      </p>
                    </div>
                    <div>
                      <label className="block text-sm font-medium text-gray-700 mb-2">
                        Time Zone
                      </label>
                      <p className="text-sm text-gray-600">
                        {config?.timing.timeZone.iana.timeZoneName}
                      </p>
                    </div>
                  </div>
                </div>

                <div className="bg-white rounded-lg shadow p-6">
                  <h2 className="text-xl font-semibold mb-4">Multi-Tenancy</h2>
                  <div className="space-y-4">
                    <div>
                      <label className="block text-sm font-medium text-gray-700 mb-2">
                        Status
                      </label>
                      <span
                        className={`px-2 inline-flex text-xs leading-5 font-semibold rounded-full ${
                          config?.multiTenancy.isEnabled
                            ? "bg-green-100 text-green-800"
                            : "bg-gray-100 text-gray-800"
                        }`}
                      >
                        {config?.multiTenancy.isEnabled ? "Enabled" : "Disabled"}
                      </span>
                    </div>
                    {config?.currentTenant.isAvailable && (
                      <div>
                        <label className="block text-sm font-medium text-gray-700 mb-2">
                          Current Tenant
                        </label>
                        <p className="text-sm text-gray-600">
                          {config.currentTenant.name || "N/A"}
                        </p>
                      </div>
                    )}
                  </div>
                </div>

                <div className="bg-white rounded-lg shadow p-6">
                  <h2 className="text-xl font-semibold mb-4">Available Languages</h2>
                  <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                    {config?.localization.languages.map((lang) => (
                      <div
                        key={lang.cultureName}
                        className="flex items-center justify-between p-3 border rounded-md"
                      >
                        <div>
                          <p className="font-medium">{lang.displayName}</p>
                          <p className="text-sm text-gray-500">{lang.cultureName}</p>
                        </div>
                        {config.localization.currentCulture.cultureName ===
                          lang.cultureName && (
                          <span className="px-2 py-1 text-xs bg-blue-100 text-blue-800 rounded">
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
