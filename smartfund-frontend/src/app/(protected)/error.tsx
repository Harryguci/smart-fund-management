"use client";

export default function ProtectedError({
  error,
  reset,
}: {
  error: Error;
  reset: () => void;
}) {
  return (
    <div className="rounded border border-rose-200 bg-rose-50 p-4 text-rose-900">
      <p className="font-medium">Something went wrong in a protected route.</p>
      <p className="mt-2 text-sm">{error.message}</p>
      <button
        type="button"
        onClick={() => reset()}
        className="mt-3 rounded bg-rose-900 px-3 py-1 text-sm text-[var(--mg-text-primary)]"
      >
        Try again
      </button>
    </div>
  );
}
