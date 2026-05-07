"use client";

import { useState } from "react";
import { useRouter } from "next/navigation";
import { Building2, CircleUserRound, FileBadge, Landmark, LocateFixed } from "lucide-react";
import { useTranslations } from "next-intl";
import { ApiError, mapApiError } from "@/lib/api/errors";
import {
  registerInvestorPublic,
  registerSpecialistPublic,
  ocrIdentityDocument,
  type PublicRegisterInvestorMetadata,
  type OcrIdentityResult,
} from "@/lib/api/registration";
import { Scan } from "lucide-react";

type RegistrationRole = "investor" | "specialist";

const labelCls = "mb-1 block text-[11px] font-semibold uppercase text-slate-500";
const inputCls = "w-full rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm outline-none ring-slate-300 focus:ring-1";

function Field({ label, id, children }: { label: string; id: string; children: React.ReactNode }) {
  return (
    <div>
      <label htmlFor={id} className={labelCls}>
        {label}
      </label>
      {children}
    </div>
  );
}

export default function RegisterPage() {
  const t = useTranslations("AuthRegister");
  const router = useRouter();
  const [role, setRole] = useState<RegistrationRole>("investor");
  const [isLoading, setIsLoading] = useState(false);
  const [isScanning, setIsScanning] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [scanInfo, setScanInfo] = useState<string | null>(null);
  const [account, setAccount] = useState({ userName: "", emailAddress: "", password: "" });
  const [investorPersonal, setInvestorPersonal] = useState({
    fullName: "",
    dateOfBirth: "",
    identityNumber: "",
    phone: "",
    street: "",
    city: "",
    province: "",
    postalCode: "",
    country: "",
  });
  const [identityFile, setIdentityFile] = useState<File | null>(null);
  const [financialProfile, setFinancialProfile] = useState({
    annualIncomeRange: "$100K - $250K",
    netWorthRange: "$1M - $5M",
    sourceOfWealth: "",
  });
  const [specialistApp, setSpecialistApp] = useState({ department: "", reason: "" });

  const handleAccountChange = (e: React.ChangeEvent<HTMLInputElement>) =>
    setAccount((p) => ({ ...p, [e.target.name]: e.target.value }));
  const handleInvestorPersonalChange = (e: React.ChangeEvent<HTMLInputElement>) =>
    setInvestorPersonal((p) => ({ ...p, [e.target.name]: e.target.value }));
  const handleFinancialProfileChange = (e: React.ChangeEvent<HTMLSelectElement | HTMLInputElement>) =>
    setFinancialProfile((p) => ({ ...p, [e.target.name]: e.target.value }));
  const handleSpecialistChange = (e: React.ChangeEvent<HTMLInputElement | HTMLTextAreaElement>) =>
    setSpecialistApp((p) => ({ ...p, [e.target.name]: e.target.value }));

  const handleScanIdentity = async () => {
    if (!identityFile) return;
    setIsScanning(true);
    setError(null);
    setScanInfo(null);
    try {
      const result = await ocrIdentityDocument(identityFile);
      setInvestorPersonal((p) => ({
        ...p,
        fullName: result.fullName || p.fullName,
        identityNumber: result.identityNumber || p.identityNumber,
        dateOfBirth: result.dateOfBirth || p.dateOfBirth,
        street: result.street || p.street,
        city: result.city || p.city,
        province: result.province || p.province,
        country: result.country || p.country,
      }));
      setScanInfo(t("scanSuccess"));
    } catch (err) {
      console.error("OCR Error:", err);
      setError(t("scanError"));
    } finally {
      setIsScanning(false);
    }
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setIsLoading(true);
    setError(null);
    try {
      if (role === "investor") {
        if (!identityFile) throw new Error(t("errIdentityDoc"));
        if (!investorPersonal.dateOfBirth) throw new Error(t("errDob"));

        const metadata: PublicRegisterInvestorMetadata = {
          userName: account.userName.trim(),
          emailAddress: account.emailAddress.trim(),
          password: account.password,
          appName: "SmartFund",
          fullName: investorPersonal.fullName.trim(),
          dateOfBirth: new Date(`${investorPersonal.dateOfBirth}T12:00:00.000Z`).toISOString(),
          identityNumber: investorPersonal.identityNumber.trim(),
          phone: investorPersonal.phone.trim(),
          street: investorPersonal.street.trim() || undefined,
          city: investorPersonal.city.trim() || undefined,
          province: investorPersonal.province.trim() || undefined,
          postalCode: investorPersonal.postalCode.trim() || undefined,
          country: investorPersonal.country.trim() || undefined,
        };
        await registerInvestorPublic(metadata, identityFile);
        router.push("/auth/signin?registered=true");
      } else {
        await registerSpecialistPublic({
          userName: account.userName.trim(),
          emailAddress: account.emailAddress.trim(),
          password: account.password,
          appName: "SmartFund",
          department: specialistApp.department.trim(),
          reason: specialistApp.reason.trim(),
        });
        router.push("/auth/signin?registered=specialist-pending");
      }
    } catch (err) {
      if (err instanceof ApiError) setError(err.message || mapApiError(err.status, err.code));
      else if (err instanceof Error) setError(err.message);
      else setError(t("errGeneric"));
    } finally {
      setIsLoading(false);
    }
  };

  return (
    <div className="bg-[#f5f5f8] py-8">
      <div className="w-full rounded-none border-y border-slate-200 bg-white shadow-sm md:mx-auto md:max-w-5xl md:rounded-2xl md:border">
        <div className="border-b border-slate-200 px-5 py-4 text-black">
          <div className="mb-2 flex items-center justify-between text-xs text-slate-600">
            <span className="font-semibold uppercase tracking-[0.14em]">{t("step")}</span>
            <button type="button" onClick={() => router.push("/auth/signin")} className="font-medium hover:text-slate-900">
              {t("signInLink")}
            </button>
          </div>
          <h1 className="text-4xl font-semibold leading-tight tracking-tight text-slate-900">{t("title")}</h1>
          <p className="mt-3 text-sm leading-6 text-slate-500">{t("subtitle")}</p>
        </div>

        <div className="px-5 py-4">
          <div className="mb-4 flex rounded-lg border border-slate-200 bg-slate-50 p-1">
            <button
              type="button"
              onClick={() => setRole("investor")}
              className={`flex-1 rounded-md py-2 text-sm font-medium ${role === "investor" ? "bg-white text-slate-900 shadow-sm" : "text-slate-600"}`}
            >
              {t("roleInvestor")}
            </button>
            <button
              type="button"
              onClick={() => setRole("specialist")}
              className={`flex-1 rounded-md py-2 text-sm font-medium ${role === "specialist" ? "bg-white text-slate-900 shadow-sm" : "text-slate-600"}`}
            >
              {t("roleSpecialist")}
            </button>
          </div>
        </div>

        {error && <div className="mx-5 mb-4 rounded-md border border-red-100 bg-red-50 p-3 text-sm text-red-700">{error}</div>}
        {scanInfo && <div className="mx-5 mb-4 rounded-md border border-blue-100 bg-blue-50 p-3 text-sm text-blue-700">{scanInfo}</div>}

        <form onSubmit={handleSubmit} className="space-y-4 px-5 pb-6 text-black">
          <section className="space-y-4 rounded-xl border border-slate-100 bg-[#fcfcfd] p-4">
            <h2 className="flex items-center gap-2 text-lg font-semibold text-slate-900">
              <CircleUserRound size={18} /> {t("sectionPersonal")}
            </h2>
            <Field label={t("labelFullName")} id="fullName">
              <input
                id="fullName"
                name="fullName"
                type="text"
                required={role === "investor"}
                className={inputCls}
                value={investorPersonal.fullName}
                onChange={handleInvestorPersonalChange}
              />
            </Field>
            <Field label={t("labelEmail")} id="emailAddress">
              <input
                id="emailAddress"
                name="emailAddress"
                type="email"
                required
                className={inputCls}
                value={account.emailAddress}
                onChange={handleAccountChange}
              />
            </Field>
            <Field label={t("labelStreet")} id="street">
              <input id="street" name="street" className={inputCls} value={investorPersonal.street} onChange={handleInvestorPersonalChange} />
            </Field>
          </section>

          {role === "investor" && (
            <>
              <section className="space-y-4 rounded-xl border border-slate-100 bg-[#fcfcfd] p-4">
                <h2 className="flex items-center gap-2 text-lg font-semibold text-slate-900">
                  <FileBadge size={18} /> {t("sectionIdentity")}
                </h2>
                <Field label={t("labelIdentityNumber")} id="identityNumber">
                  <input
                    id="identityNumber"
                    name="identityNumber"
                    required
                    className={inputCls}
                    value={investorPersonal.identityNumber}
                    onChange={handleInvestorPersonalChange}
                  />
                </Field>
                <Field label={t("labelPhone")} id="phone">
                  <input id="phone" name="phone" required className={inputCls} value={investorPersonal.phone} onChange={handleInvestorPersonalChange} />
                </Field>
                <Field label={t("labelDob")} id="dateOfBirth">
                  <input
                    id="dateOfBirth"
                    name="dateOfBirth"
                    type="date"
                    required
                    className={inputCls}
                    value={investorPersonal.dateOfBirth}
                    onChange={handleInvestorPersonalChange}
                  />
                </Field>
                <Field label={t("labelDocument")} id="document">
                  <input
                    id="document"
                    name="document"
                    type="file"
                    required
                    accept="application/pdf,image/*"
                    className={inputCls}
                    onChange={(e) => {
                      setIdentityFile(e.target.files?.[0] ?? null);
                      setScanInfo(null);
                    }}
                  />
                </Field>
                <button
                  type="button"
                  disabled={!identityFile || isScanning || isLoading}
                  onClick={handleScanIdentity}
                  className="flex w-full items-center justify-center gap-2 rounded-lg border border-slate-200 bg-white py-2 text-sm font-medium text-slate-700 hover:bg-slate-50 disabled:opacity-50"
                >
                  {isScanning ? (
                    t("scanning")
                  ) : (
                    <>
                      <Scan size={16} /> {t("scanIdentity")}
                    </>
                  )}
                </button>
              </section>

              <section className="space-y-4 rounded-xl border border-slate-100 bg-[#fcfcfd] p-4">
                <h2 className="flex items-center gap-2 text-lg font-semibold text-slate-900">
                  <Landmark size={18} /> {t("sectionFinancial")}
                </h2>
                <Field label={t("labelAnnualIncome")} id="annualIncomeRange">
                  <select
                    id="annualIncomeRange"
                    name="annualIncomeRange"
                    className={inputCls}
                    value={financialProfile.annualIncomeRange}
                    onChange={handleFinancialProfileChange}
                  >
                    <option value="$50K - $100K">{t("income50_100")}</option>
                    <option value="$100K - $250K">{t("income100_250")}</option>
                    <option value="$250K - $500K">{t("income250_500")}</option>
                    <option value="$500K+">{t("income500p")}</option>
                  </select>
                </Field>
                <Field label={t("labelNetWorth")} id="netWorthRange">
                  <select
                    id="netWorthRange"
                    name="netWorthRange"
                    className={inputCls}
                    value={financialProfile.netWorthRange}
                    onChange={handleFinancialProfileChange}
                  >
                    <option value="$100K - $1M">{t("worth100_1m")}</option>
                    <option value="$1M - $5M">{t("worth1_5m")}</option>
                    <option value="$5M - $25M">{t("worth5_25m")}</option>
                    <option value="$25M+">{t("worth25p")}</option>
                  </select>
                </Field>
                <Field label={t("labelSourceWealth")} id="sourceOfWealth">
                  <input
                    id="sourceOfWealth"
                    name="sourceOfWealth"
                    className={inputCls}
                    value={financialProfile.sourceOfWealth}
                    onChange={handleFinancialProfileChange}
                  />
                </Field>
              </section>

              <section className="space-y-3 rounded-xl border border-slate-100 bg-[#fcfcfd] p-4">
                <h2 className="flex items-center gap-2 text-lg font-semibold text-slate-900">
                  <LocateFixed size={18} /> {t("sectionCredentials")}
                </h2>
                <Field label={t("labelUsername")} id="userName">
                  <input id="userName" name="userName" required className={inputCls} value={account.userName} onChange={handleAccountChange} />
                </Field>
                <Field label={t("labelPassword")} id="password">
                  <input id="password" name="password" type="password" required className={inputCls} value={account.password} onChange={handleAccountChange} />
                </Field>
              </section>
            </>
          )}

          {role === "specialist" && (
            <section className="space-y-4 rounded-xl border border-slate-100 bg-[#fcfcfd] p-4">
              <h2 className="flex items-center gap-2 text-lg font-semibold text-slate-900">
                <Building2 size={18} /> {t("sectionSpecialist")}
              </h2>
              <Field label={t("labelUsername")} id="userName">
                <input id="userName" name="userName" required className={inputCls} value={account.userName} onChange={handleAccountChange} />
              </Field>
              <Field label={t("labelPassword")} id="password">
                <input id="password" name="password" type="password" required className={inputCls} value={account.password} onChange={handleAccountChange} />
              </Field>
              <Field label={t("labelDepartment")} id="department">
                <input id="department" name="department" required className={inputCls} value={specialistApp.department} onChange={handleSpecialistChange} />
              </Field>
              <Field label={t("labelReasonAccess")} id="reason">
                <textarea id="reason" name="reason" required rows={4} className={inputCls} value={specialistApp.reason} onChange={handleSpecialistChange} />
              </Field>
            </section>
          )}

          <button
            type="submit"
            disabled={isLoading}
            className="mt-3 w-full rounded-md bg-[#0a2a68] px-4 py-3 text-sm font-semibold text-white hover:bg-[#092256] disabled:opacity-70"
          >
            {isLoading ? t("submitting") : role === "investor" ? t("createAccount") : t("submitSpecialist")}
          </button>
        </form>
      </div>
    </div>
  );
}
