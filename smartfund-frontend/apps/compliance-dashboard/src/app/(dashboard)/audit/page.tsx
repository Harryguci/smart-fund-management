export default function AuditPage() {
  return (
    <div className="flex flex-col gap-4">
      <div className="flex items-center justify-between">
        <h1 className="text-2xl font-bold tracking-tight">Audit Logs</h1>
      </div>
      <div className="rounded-lg border bg-card text-card-foreground shadow-sm p-6">
        <div className="flex flex-col space-y-1.5">
          <h3 className="font-semibold leading-none tracking-tight">
            Recent Activity
          </h3>
          <p className="text-sm text-muted-foreground">
            System audit logs and history will appear here.
          </p>
        </div>
      </div>
    </div>
  );
}
