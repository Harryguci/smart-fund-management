"use client";

import * as React from "react";
import { useTranslations } from "next-intl";
import { Modal, Input } from "antd";

export function RejectCancelDialog(props: {
  open: boolean;
  mode: "reject" | "cancel";
  isLoading: boolean;
  onClose: () => void;
  onConfirm: (reason: string | null) => void;
}) {
  const t = useTranslations("AdminOrders");
  const tc = useTranslations("Common");
  const [reason, setReason] = React.useState("");

  React.useEffect(() => {
    if (props.open) setReason("");
  }, [props.open]);

  const title =
    props.mode === "reject" ? t("rejectOrderTitle") : t("cancelOrderTitle");
  const prompt =
    props.mode === "reject" ? t("promptReject") : t("promptCancel");

  return (
    <Modal
      open={props.open}
      title={title}
      okText={props.mode === "reject" ? t("reject") : t("cancel")}
      cancelText={tc("cancel")}
      confirmLoading={props.isLoading}
      okButtonProps={{
        danger: true,
      }}
      onCancel={props.onClose}
      onOk={() => props.onConfirm(reason.trim() || null)}
    >
      <p className="text-sm text-[var(--mg-text-secondary)] mb-3">{prompt}</p>
      <Input.TextArea
        rows={3}
        value={reason}
        onChange={(e) => setReason(e.target.value)}
        placeholder={t("reasonPlaceholder")}
      />
    </Modal>
  );
}
