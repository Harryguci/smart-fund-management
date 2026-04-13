"use client";

import { useState } from "react";
import { useRouter } from "next/navigation";
import { Building2, CircleUserRound, FileBadge, Landmark, LocateFixed } from "lucide-react";
import { ApiError, mapApiError } from "@/lib/api/errors";
import {
  registerInvestorPublic,
  registerSpecialistPublic,
  type PublicRegisterInvestorMetadata,
} from "@/lib/api/registration";

type RegistrationRole = "investor" | "specialist";

const labelCls = "mb-1 block text-[11px] font-semibold uppercase text-slate-500";
const inputCls = "w-full rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm outline-none ring-slate-300 focus:ring-1";

function Field({ label, id, children }: { label: string; id: string; children: React.ReactNode }) {
  return (
    <div>
      <label htmlFor={id} className={labelCls}>{label}</label>
      {children}
    </div>
  );
}

export default function RegisterPage() {
  const router = useRouter();
  const [role, setRole] = useState<RegistrationRole>("investor");
  const [isLoading, setIsLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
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
  const [financialProfile, setFinancialProfile] = useState({ annualIncomeRange: "$100K - $250K", netWorthRange: "$1M - $5M", sourceOfWealth: "" });
  const [specialistApp, setSpecialistApp] = useState({ department: "", reason: "" });

  const handleAccountChange = (e: React.ChangeEvent<HTMLInputElement>) => setAccount((p) => ({ ...p, [e.target.name]: e.target.value }));
  const handleInvestorPersonalChange = (e: React.ChangeEvent<HTMLInputElement>) => setInvestorPersonal((p) => ({ ...p, [e.target.name]: e.target.value }));
  const handleFinancialProfileChange = (e: React.ChangeEvent<HTMLSelectElement | HTMLInputElement>) => setFinancialProfile((p) => ({ ...p, [e.target.name]: e.target.value }));
  const handleSpecialistChange = (e: React.ChangeEvent<HTMLInputElement | HTMLTextAreaElement>) => setSpecialistApp((p) => ({ ...p, [e.target.name]: e.target.value }));

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setIsLoading(true);
    setError(null);
    try {
      if (role === "investor") {
        if (!identityFile) throw new Error("Please upload an identity document (PDF or image).");
        if (!investorPersonal.dateOfBirth) throw new Error("Date of birth is required.");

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
      else setError("Registration failed. Please try again.");
    } finally {
      setIsLoading(false);
    }
  };

  return (
    <div className="bg-[#f5f5f8] py-8">
      <div className="w-full rounded-none border-y border-slate-200 bg-white shadow-sm md:mx-auto md:max-w-5xl md:rounded-2xl md:border">
        <div className="border-b border-slate-200 px-5 py-4 text-black">
          <div className="mb-2 flex items-center justify-between text-xs text-slate-600">
            <span className="font-semibold uppercase tracking-[0.14em]">Step 1 of 3</span>
            <button type="button" onClick={() => router.push("/auth/signin")} className="font-medium hover:text-slate-900">Sign in</button>
          </div>
          <h1 className="text-4xl font-semibold leading-tight tracking-tight text-slate-900">Account Setup</h1>
          <p className="mt-3 text-sm leading-6 text-slate-500">Begin your journey into sophisticated asset management.</p>
        </div>

        <div className="px-5 py-4">
          <div className="mb-4 flex rounded-lg border border-slate-200 bg-slate-50 p-1">
            <button type="button" onClick={() => setRole("investor")} className={`flex-1 rounded-md py-2 text-sm font-medium ${role === "investor" ? "bg-white text-slate-900 shadow-sm" : "text-slate-600"}`}>Investor</button>
            <button type="button" onClick={() => setRole("specialist")} className={`flex-1 rounded-md py-2 text-sm font-medium ${role === "specialist" ? "bg-white text-slate-900 shadow-sm" : "text-slate-600"}`}>Specialist</button>
          </div>
        </div>

        {error && <div className="mx-5 mb-4 rounded-md border border-red-100 bg-red-50 p-3 text-sm text-red-700">{error}</div>}

        <form onSubmit={handleSubmit} className="space-y-4 px-5 pb-6 text-black">
          <section className="space-y-4 rounded-xl border border-slate-100 bg-[#fcfcfd] p-4">
            <h2 className="flex items-center gap-2 text-lg font-semibold text-slate-900"><CircleUserRound size={18} /> Personal Information</h2>
            <Field label="Full name" id="fullName"><input id="fullName" name="fullName" type="text" required={role === "investor"} className={inputCls} value={investorPersonal.fullName} onChange={handleInvestorPersonalChange} /></Field>
            <Field label="Professional email" id="emailAddress"><input id="emailAddress" name="emailAddress" type="email" required className={inputCls} value={account.emailAddress} onChange={handleAccountChange} /></Field>
            <Field label="Physical address" id="street"><input id="street" name="street" className={inputCls} value={investorPersonal.street} onChange={handleInvestorPersonalChange} /></Field>
          </section>

          {role === "investor" && (
            <>
              <section className="space-y-4 rounded-xl border border-slate-100 bg-[#fcfcfd] p-4">
                <h2 className="flex items-center gap-2 text-lg font-semibold text-slate-900"><FileBadge size={18} /> Identity Verification</h2>
                <Field label="National ID / Passport Number" id="identityNumber"><input id="identityNumber" name="identityNumber" required className={inputCls} value={investorPersonal.identityNumber} onChange={handleInvestorPersonalChange} /></Field>
                <Field label="Phone" id="phone"><input id="phone" name="phone" required className={inputCls} value={investorPersonal.phone} onChange={handleInvestorPersonalChange} /></Field>
                <Field label="Date of birth" id="dateOfBirth"><input id="dateOfBirth" name="dateOfBirth" type="date" required className={inputCls} value={investorPersonal.dateOfBirth} onChange={handleInvestorPersonalChange} /></Field>
                <Field label="ID document upload" id="document">
                  <input id="document" name="document" type="file" required accept="application/pdf,image/*" className={inputCls} onChange={(e) => setIdentityFile(e.target.files?.[0] ?? null)} />
                </Field>
              </section>

              <section className="space-y-4 rounded-xl border border-slate-100 bg-[#fcfcfd] p-4">
                <h2 className="flex items-center gap-2 text-lg font-semibold text-slate-900"><Landmark size={18} /> Financial Profile</h2>
                <Field label="Annual income range" id="annualIncomeRange"><select id="annualIncomeRange" name="annualIncomeRange" className={inputCls} value={financialProfile.annualIncomeRange} onChange={handleFinancialProfileChange}><option>$50K - $100K</option><option>$100K - $250K</option><option>$250K - $500K</option><option>$500K+</option></select></Field>
                <Field label="Net worth range" id="netWorthRange"><select id="netWorthRange" name="netWorthRange" className={inputCls} value={financialProfile.netWorthRange} onChange={handleFinancialProfileChange}><option>$100K - $1M</option><option>$1M - $5M</option><option>$5M - $25M</option><option>$25M+</option></select></Field>
                <Field label="Source of wealth" id="sourceOfWealth"><input id="sourceOfWealth" name="sourceOfWealth" className={inputCls} value={financialProfile.sourceOfWealth} onChange={handleFinancialProfileChange} /></Field>
              </section>

              <section className="space-y-3 rounded-xl border border-slate-100 bg-[#fcfcfd] p-4">
                <h2 className="flex items-center gap-2 text-lg font-semibold text-slate-900"><LocateFixed size={18} /> Account Credentials</h2>
                <Field label="Username" id="userName"><input id="userName" name="userName" required className={inputCls} value={account.userName} onChange={handleAccountChange} /></Field>
                <Field label="Password" id="password"><input id="password" name="password" type="password" required className={inputCls} value={account.password} onChange={handleAccountChange} /></Field>
              </section>
            </>
          )}

          {role === "specialist" && (
            <section className="space-y-4 rounded-xl border border-slate-100 bg-[#fcfcfd] p-4">
              <h2 className="flex items-center gap-2 text-lg font-semibold text-slate-900"><Building2 size={18} /> Specialist Application</h2>
              <Field label="Username" id="userName"><input id="userName" name="userName" required className={inputCls} value={account.userName} onChange={handleAccountChange} /></Field>
              <Field label="Password" id="password"><input id="password" name="password" type="password" required className={inputCls} value={account.password} onChange={handleAccountChange} /></Field>
              <Field label="Department / team" id="department"><input id="department" name="department" required className={inputCls} value={specialistApp.department} onChange={handleSpecialistChange} /></Field>
              <Field label="Reason for access" id="reason"><textarea id="reason" name="reason" required rows={4} className={inputCls} value={specialistApp.reason} onChange={handleSpecialistChange} /></Field>
            </section>
          )}

          <button type="submit" disabled={isLoading} className="mt-3 w-full rounded-md bg-[#0a2a68] px-4 py-3 text-sm font-semibold text-white hover:bg-[#092256] disabled:opacity-70">
            {isLoading ? "Submitting..." : role === "investor" ? "Create Account" : "Submit Specialist Application"}
          </button>
        </form>
      </div>
    </div>
  );
}
