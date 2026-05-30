"use client";

import { useRouter } from "next/navigation";
import type { Route } from "next";
import Link from "next/link";
import { useTranslations } from "next-intl";
import { useSession } from "next-auth/react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { message } from "antd";
import { ArrowLeft } from "lucide-react";
import { PageHeader } from "@/components/layout/page-header";
import { createTradingOrder } from "@/lib/api/admin/trading";
import { usePermissions } from "@/lib/auth/permissions";
import { OrderCreateForm } from "@/features/trading/components/order-create-form";

export default function AdminCreateOrderPage() {
  const t = useTranslations("AdminOrders");
  const router = useRouter();
  const queryClient = useQueryClient();
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const { hasPermission } = usePermissions();
  const canCreate = hasPermission("SmartFund.Portfolio.Orders.Create");

  const createMutation = useMutation({
    mutationFn: (payload: Parameters<typeof createTradingOrder>[1]) =>
      createTradingOrder(accessToken ?? "", payload),
    onSuccess: (order) => {
      queryClient.invalidateQueries({
        queryKey: ["admin", "trading", "orders"],
      });
      message.success(t("createDraft"));
      router.push(`/admin/orders/${order.orderId}` as Route);
    },
  });

  if (!canCreate) {
    return (
      <section className="space-y-6">
        <PageHeader title={t("newOrderTitle")} description={t("newOrderSubtitle")} />
        <div className="mg-card">
          <p className="text-sm text-rose-400 font-medium">
            {t("noViewPermission")}
          </p>
        </div>
      </section>
    );
  }

  return (
    <section className="space-y-6">
      <Link
        href={"/admin/orders" as Route}
        className="inline-flex items-center gap-2 text-xs font-bold text-[var(--mg-text-muted)] hover:text-[var(--mg-text-primary)] transition-colors"
      >
        <ArrowLeft className="w-4 h-4" />
        {t("backToOrders")}
      </Link>

      <PageHeader title={t("newOrderTitle")} description={t("newOrderSubtitle")} />

      <div className="mg-card max-w-3xl">
        <OrderCreateForm
          isLoading={createMutation.isPending}
          errorMessage={
            createMutation.error instanceof Error
              ? createMutation.error.message
              : createMutation.error
                ? t("failedCreate")
                : null
          }
          onCancel={() => router.push("/admin/orders" as Route)}
          onSubmit={(payload) => createMutation.mutate(payload)}
        />
      </div>
    </section>
  );
}
