"use client";

import { useEffect, useMemo, useRef, useState } from "react";
import { useRouter } from "next/navigation";
import { Building2, Camera, CheckCircle2, CircleUserRound, FileBadge, Landmark, LocateFixed, ScanFace } from "lucide-react";
import { useTranslations } from "next-intl";
import { ApiError, mapApiError } from "@/lib/api/errors";
import { registerInvestorPublic, registerSpecialistPublic } from "@/lib/api/registration";
import {
  completeRegistrationSession,
  createRegistrationSession,
  feedRegistrationTracker,
  startRegistrationTracker,
  stopRegistrationTracker,
  updateRegistrationSession,
  uploadRegistrationDocument,
  type RegistrationOcrData,
  type RegistrationSession,
} from "@/lib/api/ekyc";

type RegistrationRole = "investor" | "specialist";
type InvestorStep = 1 | 2 | 3 | 4;

const labelCls = "mb-1 block text-[11px] font-semibold uppercase text-slate-500";
const inputCls = "w-full rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm outline-none ring-slate-300 focus:ring-1";
const directions = ["front", "left", "right"] as const;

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
  const videoRef = useRef<HTMLVideoElement | null>(null);
  const canvasRef = useRef<HTMLCanvasElement | null>(null);
  const streamRef = useRef<MediaStream | null>(null);

  const [role, setRole] = useState<RegistrationRole>("investor");
  const [investorStep, setInvestorStep] = useState<InvestorStep>(1);
  const [isLoading, setIsLoading] = useState(false);
  const [isFaceSubmitting, setIsFaceSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [info, setInfo] = useState<string | null>(null);
  const [identityFile, setIdentityFile] = useState<File | null>(null);
  const [ekycSession, setEkycSession] = useState<RegistrationSession | null>(null);
  const [trackerId, setTrackerId] = useState<string | null>(null);
  const [completionToken, setCompletionToken] = useState<string | null>(null);
  const [account, setAccount] = useState({ userName: "", emailAddress: "", password: "" });
  const [investorPersonal, setInvestorPersonal] = useState<RegistrationOcrData>({
    fullName: "",
    identityNumber: "",
    dateOfBirth: "",
    street: "",
    city: "",
    province: "",
    postalCode: "",
    country: "",
  });
  const [phone, setPhone] = useState("");
  const [financialProfile, setFinancialProfile] = useState({
    annualIncomeRange: "$100K - $250K",
    netWorthRange: "$1M - $5M",
    sourceOfWealth: "",
  });
  const [specialistApp, setSpecialistApp] = useState({ department: "", reason: "" });

  useEffect(() => {
    if (role !== "investor" || investorStep !== 3) {
      stopCamera();
      return;
    }

    let cancelled = false;
    navigator.mediaDevices
      .getUserMedia({ video: { facingMode: "user" }, audio: false })
      .then((stream) => {
        if (cancelled) {
          stream.getTracks().forEach((track) => track.stop());
          return;
        }
        streamRef.current = stream;
        if (videoRef.current) {
          videoRef.current.srcObject = stream;
        }
      })
      .catch(() => setError(t("cameraError")));

    return () => {
      cancelled = true;
      stopCamera();
    };
  }, [investorStep, role, t]);

  const completedDirections = useMemo(() => new Set(ekycSession?.completedDirections ?? []), [ekycSession]);
  const nextDirection = directions.find((direction) => !completedDirections.has(direction)) ?? "front";

  function stopCamera() {
    streamRef.current?.getTracks().forEach((track) => track.stop());
    streamRef.current = null;
    if (videoRef.current) {
      videoRef.current.srcObject = null;
    }
  }

  const handleAccountChange = (e: React.ChangeEvent<HTMLInputElement>) =>
    setAccount((p) => ({ ...p, [e.target.name]: e.target.value }));
  const handleInvestorPersonalChange = (e: React.ChangeEvent<HTMLInputElement>) =>
    setInvestorPersonal((p) => ({ ...p, [e.target.name]: e.target.value }));
  const handleFinancialProfileChange = (e: React.ChangeEvent<HTMLSelectElement | HTMLInputElement>) =>
    setFinancialProfile((p) => ({ ...p, [e.target.name]: e.target.value }));
  const handleSpecialistChange = (e: React.ChangeEvent<HTMLInputElement | HTMLTextAreaElement>) =>
    setSpecialistApp((p) => ({ ...p, [e.target.name]: e.target.value }));

  const handleUploadDocument = async () => {
    if (!identityFile) {
      setError(t("errIdentityDoc"));
      return;
    }

    setIsLoading(true);
    setError(null);
    setInfo(null);
    try {
      const session = ekycSession ?? (await createRegistrationSession());
      const uploaded = await uploadRegistrationDocument(session.id, identityFile);
      setEkycSession(uploaded);
      setInvestorPersonal({
        fullName: uploaded.ocrData.fullName ?? "",
        identityNumber: uploaded.ocrData.identityNumber ?? "",
        dateOfBirth: uploaded.ocrData.dateOfBirth?.slice(0, 10) ?? "",
        street: uploaded.ocrData.street ?? "",
        city: uploaded.ocrData.city ?? "",
        province: uploaded.ocrData.province ?? "",
        postalCode: uploaded.ocrData.postalCode ?? "",
        country: uploaded.ocrData.country ?? "",
      });
      setInvestorStep(2);
      setInfo(t("documentUploaded"));
    } catch (err) {
      setError(err instanceof ApiError ? err.message : t("scanError"));
    } finally {
      setIsLoading(false);
    }
  };

  const handleSaveReview = async () => {
    if (!ekycSession) return;
    setIsLoading(true);
    setError(null);
    try {
      const updated = await updateRegistrationSession(ekycSession.id, investorPersonal);
      setEkycSession(updated);
      setInvestorStep(3);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : t("errGeneric"));
    } finally {
      setIsLoading(false);
    }
  };

  const captureDirection = async () => {
    if (!ekycSession) return;
    if (!videoRef.current || !canvasRef.current) {
      setError(t("cameraError"));
      return;
    }

    setIsFaceSubmitting(true);
    setError(null);
    setInfo(null);
    try {
      let activeTrackerId = trackerId;
      if (!activeTrackerId) {
        const tracker = await startRegistrationTracker(ekycSession.id);
        activeTrackerId = tracker.trackerId;
        setTrackerId(tracker.trackerId);
        setEkycSession(tracker.session);
      }

      const video = videoRef.current;
      const canvas = canvasRef.current;
      canvas.width = video.videoWidth || 640;
      canvas.height = video.videoHeight || 480;
      canvas.getContext("2d")?.drawImage(video, 0, 0, canvas.width, canvas.height);
      const imageBase64 = canvas.toDataURL("image/jpeg", 0.92);

      const result = await feedRegistrationTracker(ekycSession.id, activeTrackerId, {
        direction: nextDirection,
        imageBase64,
      });
      setEkycSession(result.session);
      setInfo(result.message ?? (result.matched ? t("faceCaptureAccepted") : t("faceCaptureRetry")));

      if (result.session.canComplete) {
        const completed = await completeRegistrationSession(ekycSession.id);
        setCompletionToken(completed.completionToken);
        setEkycSession(completed.session);
        setInvestorStep(4);
        setInfo(t("faceVerificationComplete"));
        if (activeTrackerId) {
          await stopRegistrationTracker(ekycSession.id, activeTrackerId);
          setTrackerId(null);
        }
      }
    } catch (err) {
      setError(err instanceof ApiError ? err.message : t("faceCaptureRetry"));
    } finally {
      setIsFaceSubmitting(false);
    }
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setIsLoading(true);
    setError(null);
    try {
      if (role === "investor") {
        if (!ekycSession || !completionToken) throw new Error(t("ekycRequired"));
        await registerInvestorPublic({
          ekycSessionId: ekycSession.id,
          ekycCompletionToken: completionToken,
          userName: account.userName.trim(),
          emailAddress: account.emailAddress.trim(),
          password: account.password,
          appName: "SmartFund",
          phone: phone.trim(),
        });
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
            <span className="font-semibold uppercase tracking-[0.14em]">
              {role === "investor" ? t("stepDynamic", { step: investorStep, total: 4 }) : t("stepSpecialist")}
            </span>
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

          {role === "investor" && (
            <div className="grid gap-2 md:grid-cols-4">
              {[t("stepUpload"), t("stepReview"), t("stepFace"), t("stepCredentials")].map((label, index) => {
                const stepNumber = (index + 1) as InvestorStep;
                const active = investorStep === stepNumber;
                const done = investorStep > stepNumber;
                return (
                  <div
                    key={label}
                    className={`rounded-xl border px-3 py-3 text-sm ${done ? "border-emerald-200 bg-emerald-50 text-emerald-700" : active ? "border-slate-900 bg-slate-900 text-white" : "border-slate-200 bg-slate-50 text-slate-500"}`}
                  >
                    <div className="text-[11px] uppercase tracking-[0.12em]">{t("stepLabel", { step: stepNumber })}</div>
                    <div className="mt-1 font-medium">{label}</div>
                  </div>
                );
              })}
            </div>
          )}
        </div>

        {error && <div className="mx-5 mb-4 rounded-md border border-red-100 bg-red-50 p-3 text-sm text-red-700">{error}</div>}
        {info && <div className="mx-5 mb-4 rounded-md border border-blue-100 bg-blue-50 p-3 text-sm text-blue-700">{info}</div>}

        <form onSubmit={handleSubmit} className="space-y-4 px-5 pb-6 text-black">
          {role === "investor" && investorStep === 1 && (
            <section className="space-y-4 rounded-xl border border-slate-100 bg-[#fcfcfd] p-4">
              <h2 className="flex items-center gap-2 text-lg font-semibold text-slate-900">
                <FileBadge size={18} /> {t("sectionIdentity")}
              </h2>
              <p className="text-sm text-slate-500">{t("uploadHelp")}</p>
              <Field label={t("labelDocument")} id="document">
                <input
                  id="document"
                  name="document"
                  type="file"
                  accept="image/png,image/jpeg,image/jpg"
                  className={inputCls}
                  onChange={(e) => setIdentityFile(e.target.files?.[0] ?? null)}
                />
              </Field>
              <button
                type="button"
                disabled={!identityFile || isLoading}
                onClick={handleUploadDocument}
                className="flex w-full items-center justify-center gap-2 rounded-lg bg-[#0a2a68] py-3 text-sm font-semibold text-white hover:bg-[#092256] disabled:opacity-60"
              >
                <Camera size={16} /> {isLoading ? t("scanning") : t("scanIdentity")}
              </button>
            </section>
          )}

          {role === "investor" && investorStep === 2 && (
            <section className="space-y-4 rounded-xl border border-slate-100 bg-[#fcfcfd] p-4">
              <h2 className="flex items-center gap-2 text-lg font-semibold text-slate-900">
                <CircleUserRound size={18} /> {t("sectionPersonal")}
              </h2>
              <div className="grid gap-4 md:grid-cols-2">
                <Field label={t("labelFullName")} id="fullName">
                  <input id="fullName" name="fullName" className={inputCls} value={investorPersonal.fullName} onChange={handleInvestorPersonalChange} />
                </Field>
                <Field label={t("labelIdentityNumber")} id="identityNumber">
                  <input id="identityNumber" name="identityNumber" className={inputCls} value={investorPersonal.identityNumber} onChange={handleInvestorPersonalChange} />
                </Field>
                <Field label={t("labelDob")} id="dateOfBirth">
                  <input id="dateOfBirth" name="dateOfBirth" type="date" className={inputCls} value={investorPersonal.dateOfBirth ?? ""} onChange={handleInvestorPersonalChange} />
                </Field>
                <Field label={t("labelStreet")} id="street">
                  <input id="street" name="street" className={inputCls} value={investorPersonal.street} onChange={handleInvestorPersonalChange} />
                </Field>
                <Field label={t("labelCity")} id="city">
                  <input id="city" name="city" className={inputCls} value={investorPersonal.city} onChange={handleInvestorPersonalChange} />
                </Field>
                <Field label={t("labelProvince")} id="province">
                  <input id="province" name="province" className={inputCls} value={investorPersonal.province} onChange={handleInvestorPersonalChange} />
                </Field>
                <Field label={t("labelPostalCode")} id="postalCode">
                  <input id="postalCode" name="postalCode" className={inputCls} value={investorPersonal.postalCode} onChange={handleInvestorPersonalChange} />
                </Field>
                <Field label={t("labelCountry")} id="country">
                  <input id="country" name="country" className={inputCls} value={investorPersonal.country} onChange={handleInvestorPersonalChange} />
                </Field>
              </div>
              <button
                type="button"
                disabled={isLoading}
                onClick={handleSaveReview}
                className="flex w-full items-center justify-center gap-2 rounded-lg bg-[#0a2a68] py-3 text-sm font-semibold text-white hover:bg-[#092256] disabled:opacity-60"
              >
                <CheckCircle2 size={16} /> {isLoading ? t("savingReview") : t("continueFace")}
              </button>
            </section>
          )}

          {role === "investor" && investorStep === 3 && (
            <section className="space-y-4 rounded-xl border border-slate-100 bg-[#fcfcfd] p-4">
              <h2 className="flex items-center gap-2 text-lg font-semibold text-slate-900">
                <ScanFace size={18} /> {t("sectionFace")}
              </h2>
              <p className="text-sm text-slate-500">{t("faceHelp", { direction: t(`direction.${nextDirection}`) })}</p>
              <div className="grid gap-4 md:grid-cols-[minmax(0,1fr)_220px]">
                <div className="overflow-hidden rounded-2xl border border-slate-200 bg-slate-950">
                  <video ref={videoRef} autoPlay playsInline muted className="aspect-video w-full object-cover" />
                  <canvas ref={canvasRef} className="hidden" />
                </div>
                <div className="space-y-2 rounded-2xl border border-slate-200 bg-slate-50 p-4">
                  {directions.map((direction) => (
                    <div
                      key={direction}
                      className={`rounded-xl px-3 py-2 text-sm ${completedDirections.has(direction) ? "bg-emerald-100 text-emerald-700" : nextDirection === direction ? "bg-slate-900 text-white" : "bg-white text-slate-500"}`}
                    >
                      {t(`direction.${direction}`)}
                    </div>
                  ))}
                  {ekycSession?.bestSimilarityScore ? (
                    <p className="text-xs text-slate-500">{t("similarity", { score: ekycSession.bestSimilarityScore.toFixed(3) })}</p>
                  ) : null}
                </div>
              </div>
              <button
                type="button"
                disabled={isFaceSubmitting}
                onClick={captureDirection}
                className="flex w-full items-center justify-center gap-2 rounded-lg bg-[#0a2a68] py-3 text-sm font-semibold text-white hover:bg-[#092256] disabled:opacity-60"
              >
                <Camera size={16} /> {isFaceSubmitting ? t("capturingFace") : t("captureDirection", { direction: t(`direction.${nextDirection}`) })}
              </button>
            </section>
          )}

          {role === "investor" && investorStep === 4 && (
            <>
              <section className="space-y-4 rounded-xl border border-slate-100 bg-[#fcfcfd] p-4">
                <h2 className="flex items-center gap-2 text-lg font-semibold text-slate-900">
                  <Landmark size={18} /> {t("sectionFinancial")}
                </h2>
                <Field label={t("labelAnnualIncome")} id="annualIncomeRange">
                  <select id="annualIncomeRange" name="annualIncomeRange" className={inputCls} value={financialProfile.annualIncomeRange} onChange={handleFinancialProfileChange}>
                    <option value="$50K - $100K">{t("income50_100")}</option>
                    <option value="$100K - $250K">{t("income100_250")}</option>
                    <option value="$250K - $500K">{t("income250_500")}</option>
                    <option value="$500K+">{t("income500p")}</option>
                  </select>
                </Field>
                <Field label={t("labelNetWorth")} id="netWorthRange">
                  <select id="netWorthRange" name="netWorthRange" className={inputCls} value={financialProfile.netWorthRange} onChange={handleFinancialProfileChange}>
                    <option value="$100K - $1M">{t("worth100_1m")}</option>
                    <option value="$1M - $5M">{t("worth1_5m")}</option>
                    <option value="$5M - $25M">{t("worth5_25m")}</option>
                    <option value="$25M+">{t("worth25p")}</option>
                  </select>
                </Field>
                <Field label={t("labelSourceWealth")} id="sourceOfWealth">
                  <input id="sourceOfWealth" name="sourceOfWealth" className={inputCls} value={financialProfile.sourceOfWealth} onChange={handleFinancialProfileChange} />
                </Field>
              </section>

              <section className="space-y-3 rounded-xl border border-slate-100 bg-[#fcfcfd] p-4">
                <h2 className="flex items-center gap-2 text-lg font-semibold text-slate-900">
                  <LocateFixed size={18} /> {t("sectionCredentials")}
                </h2>
                <Field label={t("labelEmail")} id="emailAddress">
                  <input id="emailAddress" name="emailAddress" type="email" required className={inputCls} value={account.emailAddress} onChange={handleAccountChange} />
                </Field>
                <Field label={t("labelPhone")} id="phone">
                  <input id="phone" name="phone" required className={inputCls} value={phone} onChange={(e) => setPhone(e.target.value)} />
                </Field>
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
            <>
              <section className="space-y-4 rounded-xl border border-slate-100 bg-[#fcfcfd] p-4">
                <h2 className="flex items-center gap-2 text-lg font-semibold text-slate-900">
                  <CircleUserRound size={18} /> {t("sectionPersonal")}
                </h2>
                <Field label={t("labelEmail")} id="emailAddress">
                  <input id="emailAddress" name="emailAddress" type="email" required className={inputCls} value={account.emailAddress} onChange={handleAccountChange} />
                </Field>
                <Field label={t("labelUsername")} id="userName">
                  <input id="userName" name="userName" required className={inputCls} value={account.userName} onChange={handleAccountChange} />
                </Field>
                <Field label={t("labelPassword")} id="password">
                  <input id="password" name="password" type="password" required className={inputCls} value={account.password} onChange={handleAccountChange} />
                </Field>
              </section>

              <section className="space-y-4 rounded-xl border border-slate-100 bg-[#fcfcfd] p-4">
                <h2 className="flex items-center gap-2 text-lg font-semibold text-slate-900">
                  <Building2 size={18} /> {t("sectionSpecialist")}
                </h2>
                <Field label={t("labelDepartment")} id="department">
                  <input id="department" name="department" required className={inputCls} value={specialistApp.department} onChange={handleSpecialistChange} />
                </Field>
                <Field label={t("labelReasonAccess")} id="reason">
                  <textarea id="reason" name="reason" required rows={4} className={inputCls} value={specialistApp.reason} onChange={handleSpecialistChange} />
                </Field>
              </section>
            </>
          )}

          <button
            type={role === "investor" && investorStep !== 4 ? "button" : "submit"}
            disabled={isLoading || (role === "investor" && investorStep !== 4)}
            className="mt-3 w-full rounded-md bg-[#0a2a68] px-4 py-3 text-sm font-semibold text-white hover:bg-[#092256] disabled:opacity-70"
          >
            {isLoading ? t("submitting") : role === "investor" ? t("createAccount") : t("submitSpecialist")}
          </button>
        </form>
      </div>
    </div>
  );
}
