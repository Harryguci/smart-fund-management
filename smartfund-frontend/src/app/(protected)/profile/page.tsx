import { ProfileSummaryCard } from "@/features/investor/components/profile-summary-card";
import { EditProfileForm } from "@/features/investor/components/edit-profile-form";
import { PageHeader } from "@/components/layout/page-header";
import { getTranslations } from "next-intl/server";

export default async function ProfilePage() {
  const t = await getTranslations("Profile");

  return (
    <div className="space-y-6">
      <PageHeader title={t("title")} description={t("description")} />

      <div className="grid grid-cols-1 gap-6 xl:grid-cols-2">
        <div className="space-y-6">
          <ProfileSummaryCard />
        </div>
        <div className="space-y-6">
          <EditProfileForm />
        </div>
      </div>
    </div>
  );
}
