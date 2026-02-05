export default function CompliancePage() {
  return (
    <div className="flex flex-col gap-4">
      <div className="flex items-center justify-between">
        <h1 className="text-2xl font-bold tracking-tight">Compliance</h1>
      </div>
      <div className="rounded-lg border bg-card text-card-foreground shadow-sm p-6">
        <div className="flex flex-col space-y-1.5">
          <h3 className="font-semibold leading-none tracking-tight">
            Overview
          </h3>
          <p className="text-sm text-muted-foreground">
            Compliance status and alerts will appear here.
          </p>
        </div>
      </div>
    </div>
  );
}
