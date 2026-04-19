import Link from "next/link";
import { getTranslations } from "next-intl/server";

type AuthErrorPageProps = {
  searchParams: Promise<Record<string, string | string[] | undefined>>;
};

export default async function AuthErrorPage({ searchParams }: AuthErrorPageProps) {
  const t = await getTranslations("AuthError");
  const params = await searchParams;
  const rawError = params.error;
  const error = Array.isArray(rawError) ? rawError[0] : (rawError ?? "Unknown");

  return (
    <div className="mx-auto flex min-h-[calc(100vh-6rem)] max-w-md items-center justify-center">
      <div className="w-full rounded-xl border border-rose-200 bg-rose-50 p-8">
        <h1 className="text-xl font-semibold text-rose-900">{t("title")}</h1>
        <p className="mt-2 text-sm text-rose-700">{t("reason", { error })}</p>
        <Link
          href="/auth/signin"
          className="mt-6 inline-block rounded-md bg-rose-900 px-4 py-2 text-sm font-medium text-white"
        >
          {t("back")}
        </Link>
      </div>
    </div>
  );
}
