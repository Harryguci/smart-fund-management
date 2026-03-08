"use client";

import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { z } from "zod";
import { useSession } from "next-auth/react";
import {
  useInvestorProfile,
  useUpdateInvestorProfile,
} from "@/features/investor/queries/use-investor-queries";
import { useEffect } from "react";

const updateProfileSchema = z.object({
  phone: z.string().min(8, "Phone number is too short"),
  address: z.object({
    street: z.string().optional(),
    city: z.string().optional(),
    province: z.string().optional(),
    postalCode: z.string().optional(),
    country: z.string().optional(),
  }),
});

type UpdateProfileValues = z.infer<typeof updateProfileSchema>;

export function EditProfileForm() {
  const { data: session } = useSession();
  const userId = session?.user?.id;
  
  const { data: profile, isLoading } = useInvestorProfile(userId);
  const updateMutation = useUpdateInvestorProfile();

  const form = useForm<UpdateProfileValues>({
    resolver: zodResolver(updateProfileSchema),
    defaultValues: {
      phone: "",
      address: {
        street: "",
        city: "",
        province: "",
        postalCode: "",
        country: "",
      },
    },
  });

  useEffect(() => {
    if (profile) {
      form.reset({
        phone: profile.phone || "",
        address: {
          street: profile.address?.street || "",
          city: profile.address?.city || "",
          province: profile.address?.province || "",
          postalCode: profile.address?.postalCode || "",
          country: profile.address?.country || "",
        },
      });
    }
  }, [profile, form]);

  const onSubmit = (values: UpdateProfileValues) => {
    if (!profile) return;
    
    updateMutation.mutate({
      id: profile.id,
      data: values,
    });
  };

  if (isLoading || !profile) {
    return <p className="text-sm text-slate-600">Loading profile data...</p>;
  }

  return (
    <div className="rounded-xl border border-slate-200 bg-white p-6 shadow-sm">
      <h3 className="mb-4 text-lg font-semibold text-slate-800">Contact Information</h3>
      
      {updateMutation.isSuccess && (
        <div className="mb-4 rounded bg-green-50 p-3 text-sm text-green-800">
          Profile updated successfully.
        </div>
      )}
      
      {updateMutation.isError && (
        <div className="mb-4 rounded bg-rose-50 p-3 text-sm text-rose-800">
          Failed to update profile. Please try again.
        </div>
      )}

      <form onSubmit={form.handleSubmit(onSubmit)} className="space-y-4">
        <div>
          <label className="block text-sm font-medium text-slate-700">Phone</label>
          <input
            {...form.register("phone")}
            className="mt-1 block w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none focus:ring-1 focus:ring-blue-500"
          />
          {form.formState.errors.phone && (
            <p className="mt-1 text-xs text-rose-500">{form.formState.errors.phone.message}</p>
          )}
        </div>

        <div className="grid grid-cols-1 gap-4 md:grid-cols-2">
          <div className="md:col-span-2">
            <label className="block text-sm font-medium text-slate-700">Street</label>
            <input
              {...form.register("address.street")}
              className="mt-1 block w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none focus:ring-1 focus:ring-blue-500"
            />
          </div>
          
          <div>
            <label className="block text-sm font-medium text-slate-700">City</label>
            <input
              {...form.register("address.city")}
              className="mt-1 block w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none focus:ring-1 focus:ring-blue-500"
            />
          </div>
          
          <div>
            <label className="block text-sm font-medium text-slate-700">Province/State</label>
            <input
              {...form.register("address.province")}
              className="mt-1 block w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none focus:ring-1 focus:ring-blue-500"
            />
          </div>
          
          <div>
            <label className="block text-sm font-medium text-slate-700">Postal Code</label>
            <input
              {...form.register("address.postalCode")}
              className="mt-1 block w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none focus:ring-1 focus:ring-blue-500"
            />
          </div>
          
          <div>
            <label className="block text-sm font-medium text-slate-700">Country</label>
            <input
              {...form.register("address.country")}
              className="mt-1 block w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none focus:ring-1 focus:ring-blue-500"
            />
          </div>
        </div>

        <div className="flex justify-end pt-4">
          <button
            type="submit"
            disabled={updateMutation.isPending}
            className="inline-flex justify-center rounded-md border border-transparent bg-blue-600 px-4 py-2 text-sm font-medium text-white shadow-sm hover:bg-blue-700 focus:outline-none focus:ring-2 focus:ring-blue-500 focus:ring-offset-2 disabled:opacity-50"
          >
            {updateMutation.isPending ? "Saving..." : "Save Changes"}
          </button>
        </div>
      </form>
    </div>
  );
}
