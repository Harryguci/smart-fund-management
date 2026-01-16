"use client";

import { useState } from "react";
import { useSession } from "next-auth/react";
import { useRouter } from "next/navigation";
import {
  Button,
  Input,
  Label,
  Card,
  CardHeader,
  CardTitle,
  CardDescription,
  CardContent,
  CardFooter,
} from "@sfms/ui-components";
import { useCreateInvestorProfile } from "@sfms/api-client";
import type { CreateInvestorDto, AddressDto } from "@sfms/types";
import Link from "next/link";

interface FormErrors {
  fullName?: string;
  dateOfBirth?: string;
  identityNumber?: string;
  email?: string;
  phone?: string;
  street?: string;
  city?: string;
  province?: string;
  postalCode?: string;
  country?: string;
}

export default function CreateProfilePage() {
  const { data: session } = useSession();
  const router = useRouter();
  const createProfile = useCreateInvestorProfile();

  const [formData, setFormData] = useState({
    fullName: "",
    dateOfBirth: "",
    identityNumber: "",
    email: session?.user?.email || "",
    phone: "",
    street: "",
    city: "",
    province: "",
    postalCode: "",
    country: "Thailand",
  });

  const [errors, setErrors] = useState<FormErrors>({});
  const [submitError, setSubmitError] = useState<string | null>(null);

  const validateForm = (): boolean => {
    const newErrors: FormErrors = {};

    if (!formData.fullName.trim()) {
      newErrors.fullName = "Full name is required";
    } else if (formData.fullName.length > 200) {
      newErrors.fullName = "Full name must be less than 200 characters";
    }

    if (!formData.dateOfBirth) {
      newErrors.dateOfBirth = "Date of birth is required";
    } else {
      const dob = new Date(formData.dateOfBirth);
      if (dob >= new Date()) {
        newErrors.dateOfBirth = "Date of birth must be in the past";
      }
    }

    if (!formData.identityNumber.trim()) {
      newErrors.identityNumber = "Identity number is required";
    } else if (formData.identityNumber.length > 50) {
      newErrors.identityNumber = "Identity number must be less than 50 characters";
    }

    if (!formData.email.trim()) {
      newErrors.email = "Email is required";
    } else if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(formData.email)) {
      newErrors.email = "Please enter a valid email address";
    } else if (formData.email.length > 256) {
      newErrors.email = "Email must be less than 256 characters";
    }

    if (!formData.phone.trim()) {
      newErrors.phone = "Phone number is required";
    } else if (formData.phone.length > 20) {
      newErrors.phone = "Phone number must be less than 20 characters";
    }

    if (formData.street.length > 500) {
      newErrors.street = "Street must be less than 500 characters";
    }

    if (formData.city.length > 100) {
      newErrors.city = "City must be less than 100 characters";
    }

    if (formData.province.length > 100) {
      newErrors.province = "Province must be less than 100 characters";
    }

    if (formData.postalCode.length > 20) {
      newErrors.postalCode = "Postal code must be less than 20 characters";
    }

    if (formData.country.length > 100) {
      newErrors.country = "Country must be less than 100 characters";
    }

    setErrors(newErrors);
    return Object.keys(newErrors).length === 0;
  };

  const handleChange = (
    e: React.ChangeEvent<HTMLInputElement | HTMLSelectElement>
  ) => {
    const { name, value } = e.target;
    setFormData((prev) => ({ ...prev, [name]: value }));
    if (errors[name as keyof FormErrors]) {
      setErrors((prev) => ({ ...prev, [name]: undefined }));
    }
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setSubmitError(null);

    if (!validateForm()) {
      return;
    }

    if (!session?.user?.id) {
      setSubmitError("You must be logged in to create a profile");
      return;
    }

    const address: AddressDto = {
      street: formData.street,
      city: formData.city,
      province: formData.province,
      postalCode: formData.postalCode,
      country: formData.country,
    };

    const createData: CreateInvestorDto = {
      userId: session.user.id,
      fullName: formData.fullName,
      dateOfBirth: formData.dateOfBirth,
      identityNumber: formData.identityNumber,
      email: formData.email,
      phone: formData.phone,
      address,
    };

    try {
      await createProfile.mutateAsync(createData);
      router.push("/");
    } catch (error) {
      setSubmitError(
        error instanceof Error ? error.message : "Failed to create profile"
      );
    }
  };

  return (
    <div className="min-h-screen bg-gradient-to-br from-gray-50 via-white to-blue-50/30 dark:from-gray-950 dark:via-gray-900 dark:to-blue-950/30 py-8 px-4">
      <div className="max-w-2xl mx-auto">
        <div className="mb-8 text-center">
          <Link href="/" className="inline-block">
            <div className="mx-auto mb-4 h-16 w-16 rounded-2xl bg-gradient-to-br from-blue-600 to-indigo-600 flex items-center justify-center shadow-xl">
              <span className="text-white font-bold text-2xl">SF</span>
            </div>
          </Link>
          <h1 className="text-2xl font-bold text-gray-900 dark:text-white">
            Complete Your Profile
          </h1>
          <p className="mt-2 text-sm text-gray-600 dark:text-gray-400">
            Please fill in your information to get started with SmartFund
          </p>
        </div>

        <form onSubmit={handleSubmit}>
          <Card className="mb-6">
            <CardHeader>
              <CardTitle>Personal Information</CardTitle>
              <CardDescription>
                Enter your personal details as they appear on your ID
              </CardDescription>
            </CardHeader>
            <CardContent className="space-y-4">
              <div className="space-y-2">
                <Label htmlFor="fullName" required>
                  Full Name
                </Label>
                <Input
                  id="fullName"
                  name="fullName"
                  type="text"
                  placeholder="Enter your full name"
                  value={formData.fullName}
                  onChange={handleChange}
                  error={errors.fullName}
                  maxLength={200}
                />
              </div>

              <div className="space-y-2">
                <Label htmlFor="dateOfBirth" required>
                  Date of Birth
                </Label>
                <Input
                  id="dateOfBirth"
                  name="dateOfBirth"
                  type="date"
                  value={formData.dateOfBirth}
                  onChange={handleChange}
                  error={errors.dateOfBirth}
                  max={new Date().toISOString().split("T")[0]}
                />
              </div>

              <div className="space-y-2">
                <Label htmlFor="identityNumber" required>
                  Identity Number
                </Label>
                <Input
                  id="identityNumber"
                  name="identityNumber"
                  type="text"
                  placeholder="Enter your ID card number"
                  value={formData.identityNumber}
                  onChange={handleChange}
                  error={errors.identityNumber}
                  maxLength={50}
                />
              </div>

              <div className="space-y-2">
                <Label htmlFor="email" required>
                  Email
                </Label>
                <Input
                  id="email"
                  name="email"
                  type="email"
                  placeholder="Enter your email address"
                  value={formData.email}
                  onChange={handleChange}
                  error={errors.email}
                  maxLength={256}
                />
              </div>

              <div className="space-y-2">
                <Label htmlFor="phone" required>
                  Phone Number
                </Label>
                <Input
                  id="phone"
                  name="phone"
                  type="tel"
                  placeholder="Enter your phone number"
                  value={formData.phone}
                  onChange={handleChange}
                  error={errors.phone}
                  maxLength={20}
                />
              </div>
            </CardContent>
          </Card>

          <Card className="mb-6">
            <CardHeader>
              <CardTitle>Address</CardTitle>
              <CardDescription>
                Enter your current residential address
              </CardDescription>
            </CardHeader>
            <CardContent className="space-y-4">
              <div className="space-y-2">
                <Label htmlFor="street">Street Address</Label>
                <Input
                  id="street"
                  name="street"
                  type="text"
                  placeholder="Enter your street address"
                  value={formData.street}
                  onChange={handleChange}
                  error={errors.street}
                  maxLength={500}
                />
              </div>

              <div className="grid grid-cols-2 gap-4">
                <div className="space-y-2">
                  <Label htmlFor="city">City</Label>
                  <Input
                    id="city"
                    name="city"
                    type="text"
                    placeholder="City"
                    value={formData.city}
                    onChange={handleChange}
                    error={errors.city}
                    maxLength={100}
                  />
                </div>

                <div className="space-y-2">
                  <Label htmlFor="province">Province</Label>
                  <Input
                    id="province"
                    name="province"
                    type="text"
                    placeholder="Province"
                    value={formData.province}
                    onChange={handleChange}
                    error={errors.province}
                    maxLength={100}
                  />
                </div>
              </div>

              <div className="grid grid-cols-2 gap-4">
                <div className="space-y-2">
                  <Label htmlFor="postalCode">Postal Code</Label>
                  <Input
                    id="postalCode"
                    name="postalCode"
                    type="text"
                    placeholder="Postal code"
                    value={formData.postalCode}
                    onChange={handleChange}
                    error={errors.postalCode}
                    maxLength={20}
                  />
                </div>

                <div className="space-y-2">
                  <Label htmlFor="country">Country</Label>
                  <Input
                    id="country"
                    name="country"
                    type="text"
                    placeholder="Country"
                    value={formData.country}
                    onChange={handleChange}
                    error={errors.country}
                    maxLength={100}
                  />
                </div>
              </div>
            </CardContent>
          </Card>

          {submitError && (
            <div className="mb-6 rounded-lg bg-red-50 dark:bg-red-900/20 p-4 text-sm text-red-600 dark:text-red-400">
              {submitError}
            </div>
          )}

          <Card>
            <CardFooter className="flex justify-between pt-6">
              <Link href="/">
                <Button type="button" variant="outline">
                  Cancel
                </Button>
              </Link>
              <Button type="submit" disabled={createProfile.isPending}>
                {createProfile.isPending ? (
                  <>
                    <div className="animate-spin rounded-full h-4 w-4 border-b-2 border-white mr-2"></div>
                    Creating Profile...
                  </>
                ) : (
                  "Create Profile"
                )}
              </Button>
            </CardFooter>
          </Card>
        </form>
      </div>
    </div>
  );
}
