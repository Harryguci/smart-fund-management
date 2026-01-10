"use client";

import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { identityService } from "@/services/identity.service";
import { CreateIdentityUserDto } from "@/types/abp";
import { Button } from "@/components/ui/button";

interface UserCreateDialogProps {
  isOpen: boolean;
  onClose: () => void;
}

export function UserCreateDialog({ isOpen, onClose }: UserCreateDialogProps) {
  const queryClient = useQueryClient();
  const [formData, setFormData] = useState<CreateIdentityUserDto>({
    userName: "",
    name: "",
    surname: "",
    email: "",
    phoneNumber: "",
    isActive: true,
    lockoutEnabled: true,
    roleNames: [],
    password: "",
  });

  // Fetch all assignable roles
  const { data: allRoles } = useQuery({
    queryKey: ["assignableRoles"],
    queryFn: () => identityService.getAssignableRoles(),
    enabled: isOpen,
  });

  const createMutation = useMutation({
    mutationFn: (data: CreateIdentityUserDto) =>
      identityService.createUser(data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["users"] });
      onClose();
      // Reset form
      setFormData({
        userName: "",
        name: "",
        surname: "",
        email: "",
        phoneNumber: "",
        isActive: true,
        lockoutEnabled: true,
        roleNames: [],
        password: "",
      });
    },
  });

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    createMutation.mutate(formData);
  };

  if (!isOpen) return null;

  return (
    <div className="fixed inset-0 bg-black bg-opacity-50 flex items-center justify-center z-50">
      <div className="bg-white rounded-lg p-6 max-w-2xl w-full max-h-[90vh] overflow-y-auto">
        <h2 className="text-2xl font-bold mb-4">Create New User</h2>

        <form onSubmit={handleSubmit} className="space-y-4">
          <div className="grid grid-cols-2 gap-4">
            <div>
              <label className="block text-sm font-medium text-gray-700 mb-1">
                Username *
              </label>
              <input
                type="text"
                value={formData.userName}
                onChange={(e) =>
                  setFormData({ ...formData, userName: e.target.value })
                }
                className="w-full px-3 py-2 border rounded-md"
                required
              />
            </div>

            <div>
              <label className="block text-sm font-medium text-gray-700 mb-1">
                Email *
              </label>
              <input
                type="email"
                value={formData.email}
                onChange={(e) =>
                  setFormData({ ...formData, email: e.target.value })
                }
                className="w-full px-3 py-2 border rounded-md"
                required
              />
            </div>

            <div>
              <label className="block text-sm font-medium text-gray-700 mb-1">
                Password *
              </label>
              <input
                type="password"
                value={formData.password}
                onChange={(e) =>
                  setFormData({ ...formData, password: e.target.value })
                }
                className="w-full px-3 py-2 border rounded-md"
                required
                minLength={6}
                placeholder="Min 6 characters"
              />
              <p className="text-xs text-gray-500 mt-1">
                Password must contain at least one uppercase, one lowercase, one number, and one special character
              </p>
            </div>

            <div>
              <label className="block text-sm font-medium text-gray-700 mb-1">
                Phone Number
              </label>
              <input
                type="tel"
                value={formData.phoneNumber || ""}
                onChange={(e) =>
                  setFormData({ ...formData, phoneNumber: e.target.value })
                }
                className="w-full px-3 py-2 border rounded-md"
              />
            </div>

            <div>
              <label className="block text-sm font-medium text-gray-700 mb-1">
                First Name
              </label>
              <input
                type="text"
                value={formData.name || ""}
                onChange={(e) =>
                  setFormData({ ...formData, name: e.target.value })
                }
                className="w-full px-3 py-2 border rounded-md"
              />
            </div>

            <div>
              <label className="block text-sm font-medium text-gray-700 mb-1">
                Last Name
              </label>
              <input
                type="text"
                value={formData.surname || ""}
                onChange={(e) =>
                  setFormData({ ...formData, surname: e.target.value })
                }
                className="w-full px-3 py-2 border rounded-md"
              />
            </div>
          </div>

          <div className="space-y-2">
            <label className="flex items-center">
              <input
                type="checkbox"
                checked={formData.isActive}
                onChange={(e) =>
                  setFormData({ ...formData, isActive: e.target.checked })
                }
                className="mr-2"
              />
              <span className="text-sm font-medium text-gray-700">
                Is Active
              </span>
            </label>

            <label className="flex items-center">
              <input
                type="checkbox"
                checked={formData.lockoutEnabled}
                onChange={(e) =>
                  setFormData({ ...formData, lockoutEnabled: e.target.checked })
                }
                className="mr-2"
              />
              <span className="text-sm font-medium text-gray-700">
                Lockout Enabled
              </span>
            </label>
          </div>

          <div>
            <label className="block text-sm font-medium text-gray-700 mb-2">
              Roles
            </label>
            <div className="space-y-2 max-h-40 overflow-y-auto border rounded-md p-3">
              {allRoles?.map((role) => (
                <label key={role.id} className="flex items-center">
                  <input
                    type="checkbox"
                    checked={formData.roleNames.includes(role.name)}
                    onChange={(e) => {
                      if (e.target.checked) {
                        setFormData({
                          ...formData,
                          roleNames: [...formData.roleNames, role.name],
                        });
                      } else {
                        setFormData({
                          ...formData,
                          roleNames: formData.roleNames.filter(
                            (n) => n !== role.name
                          ),
                        });
                      }
                    }}
                    className="mr-2"
                  />
                  <span className="text-sm">{role.name}</span>
                </label>
              ))}
            </div>
          </div>

          {createMutation.isError && (
            <div className="bg-red-50 border border-red-200 text-red-700 px-4 py-3 rounded">
              <p className="font-medium">Failed to create user</p>
              <p className="text-sm mt-1">
                {(createMutation.error as any)?.response?.data?.error?.message ||
                  "Please check the form and try again. Make sure the password meets requirements."}
              </p>
            </div>
          )}

          <div className="flex justify-end gap-2 pt-4">
            <Button
              type="button"
              variant="outline"
              onClick={onClose}
              disabled={createMutation.isPending}
            >
              Cancel
            </Button>
            <Button type="submit" disabled={createMutation.isPending}>
              {createMutation.isPending ? "Creating..." : "Create User"}
            </Button>
          </div>
        </form>
      </div>
    </div>
  );
}
