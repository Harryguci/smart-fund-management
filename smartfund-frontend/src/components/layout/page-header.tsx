export function PageHeader({
  title,
  description,
  action,
}: {
  title: string;
  description?: string;
  action?: React.ReactNode;
}) {
  return (
    <div className="flex flex-col gap-4 mb-8 sm:flex-row sm:items-center sm:justify-between">
      <div>
        <h1 className="m-0 text-[22px] font-bold text-[var(--mg-text-primary)] tracking-tight leading-tight">
          {title}
        </h1>
        {description && (
          <p className="mt-1.5 text-[13px] text-[var(--mg-text-secondary)] leading-relaxed">
            {description}
          </p>
        )}
      </div>
      {action && <div>{action}</div>}
    </div>
  );
}
