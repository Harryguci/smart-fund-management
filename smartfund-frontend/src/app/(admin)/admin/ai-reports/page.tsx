"use client";

import React, { useState, useEffect } from "react";
import {
  Typography,
  Card,
  Table,
  Button,
  Space,
  Tag,
  message,
  Breadcrumb,
  Tooltip,
} from "antd";
import {
  RobotOutlined,
  DownloadOutlined,
  ReloadOutlined,
  CheckCircleOutlined,
  CloseCircleOutlined,
  ClockCircleOutlined,
} from "@ant-design/icons";
import { useSession } from "next-auth/react";
import {
  listAnalysisReports,
  triggerAnalysisReport,
  getAnalysisReportDocxUrl,
  type AnalysisReportSummaryItem,
} from "@/lib/api/predictive-analytics";

const { Title, Text } = Typography;

export default function AIReportsAdminPage() {
  const { data: session } = useSession();
  const [reports, setReports] = useState<AnalysisReportSummaryItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [regeneratingSymbol, setRegeneratingSymbol] = useState<string | null>(
    null,
  );
  const [regeneratingAll, setRegeneratingAll] = useState(false);

  const fetchReports = async () => {
    if (!session?.accessToken) return;
    setLoading(true);
    try {
      const data = await listAnalysisReports(session.accessToken);
      setReports(data);
    } catch (error) {
      console.error("Failed to fetch reports", error);
      message.error("Failed to load AI reports");
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    if (session?.accessToken) {
      fetchReports();
    }
  }, [session?.accessToken]);

  const handleRegenerateAll = async () => {
    if (!session?.accessToken) return;
    setRegeneratingAll(true);
    try {
      const result = await triggerAnalysisReport(
        { symbols: ["*"], force_regenerate: true },
        session.accessToken,
      );
      message.success(
        `Report generation completed: ${result.completed} success, ${result.failed} failed, ${result.skipped} skipped`,
      );
      fetchReports();
    } catch (error) {
      message.error("Failed to trigger report generation");
    } finally {
      setRegeneratingAll(false);
    }
  };

  const handleRegenerateSymbol = async (symbol: string) => {
    if (!session?.accessToken) return;
    setRegeneratingSymbol(symbol);
    try {
      const result = await triggerAnalysisReport(
        { symbols: [symbol], force_regenerate: true },
        session.accessToken,
      );
      if (result.completed > 0) {
        message.success(`Report for ${symbol} regenerated successfully`);
      } else if (result.failed > 0) {
        message.error(`Failed to regenerate report for ${symbol}`);
      } else {
        message.info(`Report for ${symbol} already up to date`);
      }
      fetchReports();
    } catch (error) {
      message.error(`Failed to regenerate report for ${symbol}`);
    } finally {
      setRegeneratingSymbol(null);
    }
  };

  const statusRender = (status: string) => {
    switch (status) {
      case "completed":
        return (
          <Tag icon={<CheckCircleOutlined />} color="success">
            Completed
          </Tag>
        );
      case "failed":
        return (
          <Tag icon={<CloseCircleOutlined />} color="error">
            Failed
          </Tag>
        );
      case "pending":
        return (
          <Tag icon={<ClockCircleOutlined />} color="processing">
            Pending
          </Tag>
        );
      default:
        return <Tag>{status}</Tag>;
    }
  };

  const columns = [
    {
      title: "Symbol",
      dataIndex: "symbol",
      key: "symbol",
      render: (text: string) => (
        <Text strong className="text-lg">
          {text}
        </Text>
      ),
    },
    {
      title: "Status",
      dataIndex: "status",
      key: "status",
      render: (status: string) => statusRender(status),
    },
    {
      title: "Generated At",
      dataIndex: "generated_at",
      key: "generated_at",
      render: (date: string) =>
        date ? new Date(date).toLocaleString() : "N/A",
    },
    {
      title: "Has File",
      dataIndex: "has_file",
      key: "has_file",
      render: (hasFile: boolean) =>
        hasFile ? (
          <Tag color="blue">DOCX Ready</Tag>
        ) : (
          <Tag color="default">No File</Tag>
        ),
    },
    {
      title: "Actions",
      key: "actions",
      render: (_: unknown, record: AnalysisReportSummaryItem) => (
        <Space>
          <Tooltip title="Regenerate report for this symbol">
            <Button
              type="primary"
              size="small"
              icon={<ReloadOutlined />}
              loading={regeneratingSymbol === record.symbol}
              onClick={() => handleRegenerateSymbol(record.symbol)}
            >
              Regenerate
            </Button>
          </Tooltip>
          {record.has_file && (
            <Tooltip title="Download DOCX report">
              <Button
                type="default"
                size="small"
                icon={<DownloadOutlined />}
                href={getAnalysisReportDocxUrl(record.symbol)}
                target="_blank"
                rel="noopener noreferrer"
              >
                Download DOCX
              </Button>
            </Tooltip>
          )}
        </Space>
      ),
    },
  ];

  return (
    <div className="p-6 max-w-7xl mx-auto space-y-6">
      <Breadcrumb items={[{ title: "Admin" }, { title: "AI Reports" }]} />

      <div className="flex justify-between items-center mb-4">
        <div>
          <Title level={2}>AI Analysis Reports</Title>
          <Text type="secondary">
            Manage per-symbol AI analysis report generation, view status, and
            download DOCX files.
          </Text>
        </div>
        <Button
          type="primary"
          icon={<ReloadOutlined />}
          loading={regeneratingAll}
          onClick={handleRegenerateAll}
        >
          Regenerate All Reports
        </Button>
      </div>

      <Card
        title={
          <span>
            <RobotOutlined className="mr-2" /> Reports Summary
          </span>
        }
      >
        <Table
          columns={columns}
          dataSource={reports}
          rowKey="symbol"
          loading={loading}
          pagination={{ pageSize: 20 }}
        />
      </Card>

      <Card>
        <div className="text-sm text-[var(--mg-text-secondary)] space-y-2">
          <Text strong>About this page:</Text>
          <ul className="list-disc pl-5 space-y-1">
            <li>
              Reports are automatically generated on a configurable schedule
              (see Settings {">"} Market Data {">"} AI Reports tab)
            </li>
            <li>
              Use <strong>Regenerate</strong> to manually create or update a
              report for a specific symbol
            </li>
            <li>
              Use <strong>Regenerate All</strong> to refresh reports for all
              tracked symbols at once
            </li>
            <li>
              Once generated, reports are stored in the database and as{" "}
              <strong>.docx</strong> files, viewable by end users
            </li>
          </ul>
        </div>
      </Card>
    </div>
  );
}
