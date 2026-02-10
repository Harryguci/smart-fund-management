"use client";

import * as React from "react";
import { useRouter } from "next/navigation";
import {
  useInvestorProfile,
  useUpdateInvestorProfile,
  useActivateInvestorProfile,
  useSuspendInvestorProfile,
  useRejectInvestorProfile,
} from "@sfms/api-client";
import { useQueryClient } from "@tanstack/react-query";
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
import { ChevronLeft } from "lucide-react";
import { UpdateInvestorDto } from "@sfms/types";
import { use } from "react";
import { Modal } from "antd";

export default function EditInvestorPage({
  params,
}: {
  params: Promise<{ id: string }>;
}) {
  const resolvedParams = use(params);
  const router = useRouter();
  const investorId = resolvedParams.id;

  const updateMutation = useUpdateInvestorProfile();
  const { data: investor, isLoading, isError } = useInvestorProfile(investorId);

  // Form State
  const [formData, setFormData] = React.useState<UpdateInvestorDto>({
    fullName: "",
    email: "",
    phone: "",
    dateOfBirth: "", // Note: Identity is likely immutable or separate if critical
    address: {
      street: "",
      city: "",
      province: "",
      postalCode: "",
      country: "",
    },
  });

  React.useEffect(() => {
    if (investor) {
      setFormData({
        fullName: investor.fullName,
        email: investor.email,
        phone: investor.phone,
        dateOfBirth: investor.dateOfBirth
          ? String(investor.dateOfBirth).split("T")[0]
          : "",
        address: {
          street: investor.address?.street || "",
          city: investor.address?.city || "",
          province: investor.address?.province || "",
          postalCode: investor.address?.postalCode || "",
          country: investor.address?.country || "",
        },
      });
    }
  }, [investor]);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      await updateMutation.mutateAsync({
        id: investorId,
        data: formData,
      });
      router.push("/investors");
    } catch (error) {
      console.error("Failed to update investor", error);
      alert("Failed to update investor profile. Please check the inputs.");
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

  if (isLoading) {
    return (
      <div className="container mx-auto py-6">Loading investor profile...</div>
    );
  }

  if (isError || !investor) {
    return (
      <div className="container mx-auto py-6">
        Error loading investor profile.
      </div>
    );
  }

  return (
    <div className="container mx-auto py-6 max-w-3xl">
      <div className="mb-6">
        <Button
          variant="ghost"
          onClick={() => router.back()}
          className="pl-0 cursor-pointer flex items-center"
        >
          <ChevronLeft className="mr-2 h-4 w-4" />
          Back to Investors
        </Button>
      </div>

      <div className="grid gap-6">
        <div>
          <h1 className="text-3xl font-bold tracking-tight">
            Edit Investor Profile
          </h1>
          <p className="text-muted-foreground">
            Update profile information for <strong>{investor.fullName}</strong>.
          </p>
        </div>

        <form onSubmit={handleSubmit}>
          <Card>
            <CardHeader>
              <CardTitle>Investor Details</CardTitle>
              <CardDescription>Identity Number is read-only.</CardDescription>
            </CardHeader>
            <CardContent className="space-y-6">
              <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                <div className="space-y-2">
                  <Label>Identity Number</Label>
                  <Input
                    disabled
                    value={investor.identityNumber}
                    className="bg-gray-100 dark:bg-gray-800"
                  />
                </div>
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
                onClick={() => router.back()}
              >
                Cancel
              </Button>
              <Button type="submit" disabled={updateMutation.isPending}>
                {updateMutation.isPending ? "Saving..." : "Save Changes"}
              </Button>
            </CardFooter>
          </Card>
        </form>

        <StatusManagementCard investor={investor} />
      </div>
    </div>
  );
}

function StatusManagementCard({ investor }: { investor: any }) {
  const queryClient = useQueryClient();
  const [modal, contextHolder] = Modal.useModal();
  const activateMutation = useActivateInvestorProfile();
  const suspendMutation = useSuspendInvestorProfile();
  const rejectMutation = useRejectInvestorProfile();

  const handleStatusChange = (action: "activate" | "suspend" | "reject") => {
    modal.confirm({
      title: `Are you sure you want to ${action} this investor?`,
      content: "This action cannot be easily undone.",
      okText: "Yes",
      cancelText: "No",
      onOk: async () => {
        try {
          if (action === "activate") {
            await activateMutation.mutateAsync(investor.id);
          } else if (action === "suspend") {
            await suspendMutation.mutateAsync(investor.id);
          } else if (action === "reject") {
            await rejectMutation.mutateAsync(investor.id);
          }
        } catch (error) {
          console.error(`Failed to ${action} investor`, error);
          modal.error({
            title: "Error",
            content: `Failed to ${action} investor. Please try again.`,
          });
        }
      },
    });
  };

  const isPending =
    activateMutation.isPending ||
    suspendMutation.isPending ||
    rejectMutation.isPending;

  return (
    <Card>
      {contextHolder}
      <CardHeader>
        <CardTitle>Status Management</CardTitle>
        <CardDescription>
          Current Status:{" "}
          <span className="font-semibold text-primary">{investor.status}</span>
        </CardDescription>
      </CardHeader>
      <CardContent className="flex flex-wrap gap-4">
        {investor.status !== 1 && ( // Not Active
          <Button
            variant="default"
            onClick={() => handleStatusChange("activate")}
            disabled={isPending}
            className="bg-green-600 hover:bg-green-700"
          >
            {activateMutation.isPending
              ? "Activating..."
              : "Approve / Activate"}
          </Button>
        )}

        {investor.status === 1 && ( // Active
          <Button
            variant="secondary"
            onClick={() => handleStatusChange("suspend")}
            disabled={isPending}
            className="bg-yellow-600 hover:bg-yellow-700 text-white"
          >
            {suspendMutation.isPending ? "Suspending..." : "Suspend"}
          </Button>
        )}

        {investor.status !== 6 && ( // Not Rejected
          <Button
            variant="destructive"
            onClick={() => handleStatusChange("reject")}
            disabled={isPending}
          >
            {rejectMutation.isPending ? "Rejecting..." : "Reject"}
          </Button>
        )}
      </CardContent>
    </Card>
  );
}
