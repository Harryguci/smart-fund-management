"use client";

import { useState, useEffect } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { identityService } from "@/services/identity.service";
import { IdentityUserDto, UpdateIdentityUserDto } from "@/types/abp";
import { Button } from "@/components/ui/button";

interface UserEditDialogProps {
  user: IdentityUserDto;
  isOpen: boolean;
  onClose: () => void;
}

export function UserEditDialog({ user, isOpen, onClose }: UserEditDialogProps) {
  const queryClient = useQueryClient();
  const [formData, setFormData] = useState<UpdateIdentityUserDto>({
    userName: user.userName,
    name: user.name || "",
    surname: user.surname || "",
    email: user.email,
    phoneNumber: user.phoneNumber || "",
    isActive: user.isActive,
    lockoutEnabled: user.lockoutEnabled,
    roleNames: [],
    concurrencyStamp: user.concurrencyStamp,
  });

  // Fetch user roles
  const { data: userRoles } = useQuery({
    queryKey: ["userRoles", user.id],
    queryFn: () => identityService.getUserRoles(user.id),
    enabled: isOpen,
  });

  // Fetch all assignable roles
  const { data: allRoles } = useQuery({
    queryKey: ["assignableRoles"],
    queryFn: () => identityService.getAssignableRoles(),
    enabled: isOpen,
  });

  // Update form data when roles are loaded
  useEffect(() => {
    if (userRoles) {
      setFormData((prev) => ({
        ...prev,
        roleNames: userRoles.map((r) => r.name),
      }));
    }
  }, [userRoles]);

  const updateMutation = useMutation({
    mutationFn: (data: UpdateIdentityUserDto) =>
      identityService.updateUser(user.id, data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["users"] });
      onClose();
    },
  });

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    updateMutation.mutate(formData);
  };

  if (!isOpen) return null;

  return (
    <div className="fixed inset-0 bg-black bg-opacity-50 flex items-center justify-center z-50">
      <div className="bg-white rounded-lg p-6 max-w-2xl w-full max-h-[90vh] overflow-y-auto">
        <h2 className="text-2xl font-bold mb-4">Edit User</h2>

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

          {updateMutation.isError && (
            <div className="bg-red-50 border border-red-200 text-red-700 px-4 py-3 rounded">
              Failed to update user. Please try again.
            </div>
          )}

          <div className="flex justify-end gap-2 pt-4">
            <Button
              type="button"
              variant="outline"
              onClick={onClose}
              disabled={updateMutation.isPending}
            >
              Cancel
            </Button>
            <Button type="submit" disabled={updateMutation.isPending}>
              {updateMutation.isPending ? "Saving..." : "Save Changes"}
            </Button>
          </div>
        </form>
      </div>
    </div>
  );
}
