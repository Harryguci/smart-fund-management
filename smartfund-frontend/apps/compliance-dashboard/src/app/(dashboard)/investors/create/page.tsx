"use client";

import * as React from "react";
import { useRouter } from "next/navigation";
import { useCreateInvestorProfile, useUsers } from "@sfms/api-client";
import {
  Card,
  CardHeader,
  CardTitle,
  CardDescription,
  CardContent,
  CardFooter,
} from "@sfms/ui-components/components/card";
import { Button } from "@sfms/ui-components/components/button";
import { Input } from "@sfms/ui-components/components/input";
import { Label } from "@sfms/ui-components/components/label";
import { ChevronLeft, Check, Search } from "lucide-react";
import { CreateInvestorDto } from "@sfms/types";

export default function CreateInvestorPage() {
  const router = useRouter();
  const createMutation = useCreateInvestorProfile();
  const [step, setStep] = React.useState(1);
  const [selectedUser, setSelectedUser] = React.useState<{
    id: string;
    userName: string;
    email: string;
    name?: string;
    surname?: string;
  } | null>(null);

  // Step 1: User Search State
  const [userSearch, setUserSearch] = React.useState("");
  const [debouncedUserSearch, setDebouncedUserSearch] = React.useState("");

  React.useEffect(() => {
    const timer = setTimeout(() => setDebouncedUserSearch(userSearch), 500);
    return () => clearTimeout(timer);
  }, [userSearch]);

  const { data: usersData, isLoading: isLoadingUsers } = useUsers({
    filter: debouncedUserSearch,
    maxResultCount: 10,
  });

  // Step 2: Form State
  const [formData, setFormData] = React.useState<
    Omit<CreateInvestorDto, "userId">
  >({
    fullName: "",
    email: "",
    phone: "",
    identityNumber: "",
    dateOfBirth: "",
    address: {
      street: "",
      city: "",
      province: "",
      postalCode: "",
      country: "",
    },
  });

  const handleUserSelect = (user: any) => {
    setSelectedUser(user);
    setFormData((prev) => ({
      ...prev,
      fullName:
        `${user.name || ""} ${user.surname || ""}`.trim() || user.userName,
      email: user.email,
      phone: user.phoneNumber || "",
    }));
    setStep(2);
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedUser) return;

    try {
      await createMutation.mutateAsync({
        userId: selectedUser.id,
        ...formData,
      });
      router.push("/investors");
    } catch (error) {
      console.error("Failed to create investor", error);
      alert("Failed to create investor profile. Please check the inputs.");
    }
  };

  const handleInputChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    const { name, value } = e.target;
    if (name.startsWith("address.")) {
      const addressField = name.split(".")[1] as keyof typeof formData.address;
      setFormData((prev) => ({
        ...prev,
        address: {
          ...prev.address,
          [addressField]: value,
        },
      }));
    } else {
      setFormData((prev) => ({ ...prev, [name]: value }));
    }
  };

  return (
    <div className="container mx-auto py-6 max-w-3xl">
      <div className="mb-6">
        <Button variant="ghost" onClick={() => router.back()} className="pl-0">
          <ChevronLeft className="mr-2 h-4 w-4" />
          Back to Investors
        </Button>
      </div>

      <div className="grid gap-6">
        <div>
          <h1 className="text-3xl font-bold tracking-tight">
            Add New Investor
          </h1>
          <p className="text-muted-foreground">
            Create a new investor profile for an existing user.
          </p>
        </div>

        {step === 1 && (
          <Card>
            <CardHeader>
              <CardTitle>Step 1: Select User</CardTitle>
              <CardDescription>
                Search for an existing user in the system to associate with this
                investor profile.
              </CardDescription>
            </CardHeader>
            <CardContent>
              <div className="space-y-4">
                <div className="relative">
                  <Search className="absolute left-2.5 top-2.5 h-4 w-4 text-gray-500" />
                  <Input
                    placeholder="Search by name, email or username..."
                    className="pl-8"
                    value={userSearch}
                    onChange={(e) => setUserSearch(e.target.value)}
                  />
                </div>

                <div className="border rounded-md divide-y dark:border-gray-800 dark:divide-gray-800 max-h-[400px] overflow-y-auto">
                  {isLoadingUsers ? (
                    <div className="p-4 text-center text-sm text-gray-500">
                      Loading users...
                    </div>
                  ) : usersData?.items?.length === 0 ? (
                    <div className="p-4 text-center text-sm text-gray-500">
                      No users found.
                    </div>
                  ) : (
                    usersData?.items?.map((user) => (
                      <div
                        key={user.id}
                        className="flex items-center justify-between p-4 hover:bg-gray-50 dark:hover:bg-gray-800/50 cursor-pointer transition-colors"
                        onClick={() => handleUserSelect(user)}
                      >
                        <div>
                          <p className="font-medium">{user.userName}</p>
                          <p className="text-sm text-gray-500">{user.email}</p>
                          <p className="text-xs text-gray-400">
                            {user.name} {user.surname}
                          </p>
                        </div>
                        <Button size="sm" variant="ghost">
                          Select
                        </Button>
                      </div>
                    ))
                  )}
                </div>
              </div>
            </CardContent>
          </Card>
        )}

        {step === 2 && selectedUser && (
          <form onSubmit={handleSubmit}>
            <Card>
              <CardHeader>
                <CardTitle>Step 2: Investor Details</CardTitle>
                <CardDescription>
                  Enter the profile information for{" "}
                  <strong>{selectedUser.userName}</strong>.
                </CardDescription>
              </CardHeader>
              <CardContent className="space-y-6">
                <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                  <div className="space-y-2">
                    <Label htmlFor="fullName">Full Name</Label>
                    <Input
                      id="fullName"
                      name="fullName"
                      required
                      value={formData.fullName}
                      onChange={handleInputChange}
                    />
                  </div>
                  <div className="space-y-2">
                    <Label htmlFor="email">Email</Label>
                    <Input
                      id="email"
                      name="email"
                      type="email"
                      required
                      value={formData.email}
                      onChange={handleInputChange}
                    />
                  </div>
                  <div className="space-y-2">
                    <Label htmlFor="dateOfBirth">Date of Birth</Label>
                    <Input
                      id="dateOfBirth"
                      name="dateOfBirth"
                      type="date"
                      required
                      value={formData.dateOfBirth}
                      onChange={handleInputChange}
                    />
                  </div>
                  <div className="space-y-2">
                    <Label htmlFor="identityNumber">Identity Number</Label>
                    <Input
                      id="identityNumber"
                      name="identityNumber"
                      required
                      value={formData.identityNumber}
                      onChange={handleInputChange}
                    />
                  </div>
                  <div className="space-y-2">
                    <Label htmlFor="phone">Phone</Label>
                    <Input
                      id="phone"
                      name="phone"
                      value={formData.phone}
                      onChange={handleInputChange}
                    />
                  </div>
                </div>

                <div className="space-y-4">
                  <h3 className="text-lg font-medium">Address</h3>
                  <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                    <div className="col-span-2 space-y-2">
                      <Label htmlFor="address.street">Street</Label>
                      <Input
                        id="address.street"
                        name="address.street"
                        required
                        value={formData.address.street}
                        onChange={handleInputChange}
                      />
                    </div>
                    <div className="space-y-2">
                      <Label htmlFor="address.city">City</Label>
                      <Input
                        id="address.city"
                        name="address.city"
                        required
                        value={formData.address.city}
                        onChange={handleInputChange}
                      />
                    </div>
                    <div className="space-y-2">
                      <Label htmlFor="address.province">Province/State</Label>
                      <Input
                        id="address.province"
                        name="address.province"
                        required
                        value={formData.address.province}
                        onChange={handleInputChange}
                      />
                    </div>
                    <div className="space-y-2">
                      <Label htmlFor="address.postalCode">Postal Code</Label>
                      <Input
                        id="address.postalCode"
                        name="address.postalCode"
                        required
                        value={formData.address.postalCode}
                        onChange={handleInputChange}
                      />
                    </div>
                    <div className="space-y-2">
                      <Label htmlFor="address.country">Country</Label>
                      <Input
                        id="address.country"
                        name="address.country"
                        required
                        value={formData.address.country}
                        onChange={handleInputChange}
                      />
                    </div>
                  </div>
                </div>
              </CardContent>
              <CardFooter className="flex justify-between">
                <Button
                  type="button"
                  variant="outline"
                  onClick={() => setStep(1)}
                >
                  Back
                </Button>
                <Button type="submit" disabled={createMutation.isPending}>
                  {createMutation.isPending ? "Creating..." : "Create Investor"}
                </Button>
              </CardFooter>
            </Card>
          </form>
        )}
      </div>
    </div>
  );
}
