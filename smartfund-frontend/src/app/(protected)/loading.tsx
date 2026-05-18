import { getTranslations } from "next-intl/server";

export default async function ProtectedLoading() {
  const t = await getTranslations("ProtectedRoute");
  return <p className="text-sm text-slate-600">{t("loading")}</p>;
}
