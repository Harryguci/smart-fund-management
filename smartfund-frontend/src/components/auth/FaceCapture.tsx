"use client";

import { useCallback, useEffect, useRef, useState } from "react";
import { Camera, Loader2 } from "lucide-react";

type FaceCaptureProps = {
  disabled?: boolean;
  captureLabel: string;
  retryLabel: string;
  cameraUnavailableLabel: string;
  cameraErrorLabel: string;
  onCapture: (imageBase64: string) => void;
};

export function FaceCapture({
  disabled = false,
  captureLabel,
  retryLabel,
  cameraUnavailableLabel,
  cameraErrorLabel,
  onCapture,
}: FaceCaptureProps) {
  const videoRef = useRef<HTMLVideoElement | null>(null);
  const canvasRef = useRef<HTMLCanvasElement | null>(null);
  const streamRef = useRef<MediaStream | null>(null);
  const [cameraError, setCameraError] = useState<string | null>(null);
  const [preview, setPreview] = useState<string | null>(null);

  const stopCamera = useCallback(() => {
    streamRef.current?.getTracks().forEach((track) => track.stop());
    streamRef.current = null;
    if (videoRef.current) {
      videoRef.current.srcObject = null;
    }
  }, []);

  useEffect(() => {
    const mediaDevices = typeof navigator !== "undefined" ? navigator.mediaDevices : undefined;
    if (!mediaDevices?.getUserMedia) {
      setCameraError(cameraUnavailableLabel);
      return;
    }

    let cancelled = false;
    mediaDevices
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
        setCameraError(null);
      })
      .catch(() => setCameraError(cameraErrorLabel));

    return () => {
      cancelled = true;
      stopCamera();
    };
  }, [cameraErrorLabel, cameraUnavailableLabel, stopCamera]);

  const handleCapture = () => {
    if (!videoRef.current || !canvasRef.current || disabled) return;
    const video = videoRef.current;
    const canvas = canvasRef.current;
    canvas.width = video.videoWidth || 640;
    canvas.height = video.videoHeight || 480;
    canvas.getContext("2d")?.drawImage(video, 0, 0, canvas.width, canvas.height);
    const imageBase64 = canvas.toDataURL("image/jpeg", 0.92);
    setPreview(imageBase64);
    onCapture(imageBase64);
  };

  const handleRetry = () => {
    setPreview(null);
  };

  return (
    <div className="space-y-3">
      <div className="relative overflow-hidden rounded-xl border bg-slate-950">
        {preview ? (
          // eslint-disable-next-line @next/next/no-img-element
          <img src={preview} alt="" className="aspect-[4/3] w-full object-cover" />
        ) : (
          <video ref={videoRef} autoPlay playsInline muted className="aspect-[4/3] w-full object-cover" />
        )}
        <canvas ref={canvasRef} className="hidden" />
      </div>

      {cameraError ? <p className="text-sm text-red-600">{cameraError}</p> : null}

      <div className="flex gap-2">
        {!preview ? (
          <button
            type="button"
            onClick={handleCapture}
            disabled={disabled || !!cameraError}
            className="inline-flex flex-1 items-center justify-center gap-2 rounded-md bg-slate-900 px-4 py-2.5 text-sm font-medium text-white hover:bg-slate-800 disabled:cursor-not-allowed disabled:opacity-60"
          >
            <Camera size={16} />
            {captureLabel}
          </button>
        ) : (
          <button
            type="button"
            onClick={handleRetry}
            disabled={disabled}
            className="inline-flex flex-1 items-center justify-center gap-2 rounded-md border border-slate-300 bg-white px-4 py-2.5 text-sm font-medium text-slate-900 hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-60"
          >
            {retryLabel}
          </button>
        )}
      </div>
    </div>
  );
}

export function FaceCaptureLoading() {
  return (
    <div className="flex items-center justify-center gap-2 py-8 text-sm text-slate-600">
      <Loader2 className="h-4 w-4 animate-spin" />
    </div>
  );
}
