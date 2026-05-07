import { redirect } from "next/navigation";
import { getSession } from "@/lib/auth/session";
import { canAccessAdminConsole } from "@/lib/auth/portal-roles";
import Link from "next/link";
import { getTranslations } from "next-intl/server";
import { ArrowRight, BarChart3, Shield, Brain, Zap, TrendingUp, Newspaper } from "lucide-react";
import { NewsBrowser } from "@/components/news/NewsBrowser";

export const dynamic = "force-dynamic";

export default async function EntryPage() {
  const t = await getTranslations("Landing");
  const session = await getSession();
  const roles = (session?.user as { roles?: string[] } | undefined)?.roles ?? [];
  const hasFinanceRole = canAccessAdminConsole(roles);

  if (session?.user) {
    redirect(hasFinanceRole ? "/admin" : "/dashboard");
  }

  return (
    <div className="min-h-screen bg-gradient-to-b from-slate-50 to-white">
      <div className="container mx-auto px-4 pt-16 pb-24 text-center">
        <div className="max-w-4xl mx-auto">
          <h1 className="text-5xl md:text-6xl font-bold text-slate-900 mb-6">
            {t("heroTitle")}
            <span className="block text-blue-600 mt-2">{t("heroSubtitle")}</span>
          </h1>
          <p className="text-xl text-slate-600 mb-10 max-w-3xl mx-auto">{t("heroDescription")}</p>
          <div className="flex flex-col sm:flex-row gap-4 justify-center mb-20">
            <Link
              href="/auth/register"
              className="inline-flex items-center justify-center px-8 py-3 text-lg font-medium text-white bg-blue-600 rounded-lg hover:bg-blue-700 transition-colors shadow-lg"
            >
              {t("ctaRegister")}
              <ArrowRight className="ml-2 h-5 w-5" />
            </Link>
            <Link
              href="/auth/signin"
              className="inline-flex items-center justify-center px-8 py-3 text-lg font-medium text-slate-700 bg-white border border-slate-300 rounded-lg hover:bg-slate-50 transition-colors shadow"
            >
              {t("ctaSignIn")}
            </Link>
          </div>
        </div>

        <div id="features" className="max-w-6xl mx-auto">
          <h2 className="text-3xl font-bold text-slate-900 mb-12">{t("whyTitle")}</h2>
          <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-8 mb-20">
            <div className="bg-white p-8 rounded-xl shadow-md border border-slate-200 hover:shadow-lg transition-shadow">
              <div className="inline-flex items-center justify-center w-14 h-14 bg-blue-100 text-blue-600 rounded-lg mb-6">
                <Brain className="h-7 w-7" />
              </div>
              <h3 className="text-xl font-semibold text-slate-900 mb-4">{t("featureAiTitle")}</h3>
              <p className="text-slate-600">{t("featureAiBody")}</p>
            </div>

            <div className="bg-white p-8 rounded-xl shadow-md border border-slate-200 hover:shadow-lg transition-shadow">
              <div className="inline-flex items-center justify-center w-14 h-14 bg-green-100 text-green-600 rounded-lg mb-6">
                <BarChart3 className="h-7 w-7" />
              </div>
              <h3 className="text-xl font-semibold text-slate-900 mb-4">{t("featurePortfolioTitle")}</h3>
              <p className="text-slate-600">{t("featurePortfolioBody")}</p>
            </div>

            <div className="bg-white p-8 rounded-xl shadow-md border border-slate-200 hover:shadow-lg transition-shadow">
              <div className="inline-flex items-center justify-center w-14 h-14 bg-purple-100 text-purple-600 rounded-lg mb-6">
                <Shield className="h-7 w-7" />
              </div>
              <h3 className="text-xl font-semibold text-slate-900 mb-4">{t("featureSecureTitle")}</h3>
              <p className="text-slate-600">{t("featureSecureBody")}</p>
            </div>

            <div className="bg-white p-8 rounded-xl shadow-md border border-slate-200 hover:shadow-lg transition-shadow">
              <div className="inline-flex items-center justify-center w-14 h-14 bg-amber-100 text-amber-600 rounded-lg mb-6">
                <TrendingUp className="h-7 w-7" />
              </div>
              <h3 className="text-xl font-semibold text-slate-900 mb-4">{t("featureNavTitle")}</h3>
              <p className="text-slate-600">{t("featureNavBody")}</p>
            </div>

            <div className="bg-white p-8 rounded-xl shadow-md border border-slate-200 hover:shadow-lg transition-shadow">
              <div className="inline-flex items-center justify-center w-14 h-14 bg-red-100 text-red-600 rounded-lg mb-6">
                <Zap className="h-7 w-7" />
              </div>
              <h3 className="text-xl font-semibold text-slate-900 mb-4">{t("featureAnalyticsTitle")}</h3>
              <p className="text-slate-600">{t("featureAnalyticsBody")}</p>
            </div>

            <div className="bg-white p-8 rounded-xl shadow-md border border-slate-200 hover:shadow-lg transition-shadow">
              <div className="inline-flex items-center justify-center w-14 h-14 bg-indigo-100 text-indigo-600 rounded-lg mb-6">
                <BarChart3 className="h-7 w-7" />
              </div>
              <h3 className="text-xl font-semibold text-slate-900 mb-4">{t("featureInvestorTypesTitle")}</h3>
              <p className="text-slate-600">{t("featureInvestorTypesBody")}</p>
            </div>
          </div>

          <div className="mb-20 text-left">
            <h2 className="text-3xl font-bold text-slate-900 mb-8 flex items-center gap-3">
              <Newspaper className="text-blue-600 h-8 w-8" />
              {t("latestNewsTitle")}
            </h2>
            <div className="bg-slate-50 p-6 rounded-2xl border border-slate-200">
              <NewsBrowser />
            </div>
          </div>

          <div className="bg-gradient-to-r from-blue-600 to-indigo-700 rounded-2xl p-12 text-white text-center">
            <h2 className="text-3xl font-bold mb-6">{t("ctaBannerTitle")}</h2>
            <p className="text-xl mb-8 opacity-90 max-w-3xl mx-auto">{t("ctaBannerBody")}</p>
            <div className="flex flex-col sm:flex-row gap-4 justify-center">
              <Link
                href="/auth/register"
                className="inline-flex items-center justify-center px-8 py-3 text-lg font-medium text-blue-600 bg-white rounded-lg hover:bg-slate-100 transition-colors shadow-lg"
              >
                {t("ctaGetStarted")}
                <ArrowRight className="ml-2 h-5 w-5" />
              </Link>
              <a
                href="#features"
                className="inline-flex items-center justify-center px-8 py-3 text-lg font-medium text-white bg-transparent border-2 border-white rounded-lg hover:bg-white/10 transition-colors cursor-pointer"
              >
                {t("ctaLearnMore")}
              </a>
            </div>
            <p className="mt-8 text-sm opacity-80">{t("ctaFinePrint")}</p>
          </div>
        </div>
      </div>

      <footer className="border-t border-slate-200 py-8">
        <div className="container mx-auto px-4 text-center text-slate-600">
          <p className="mb-2">{t("footerRights", { year: new Date().getFullYear() })}</p>
          <p className="text-sm">{t("footerTech")}</p>
        </div>
      </footer>
    </div>
  );
}
