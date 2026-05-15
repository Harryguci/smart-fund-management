"use client";

import React, { useState, useEffect } from "react";
import {
  Typography,
  Card,
  Table,
  Switch,
  Button,
  Space,
  Input,
  Tag,
  TimePicker,
  InputNumber,
  Form,
  Modal,
  message,
  Divider,
  Checkbox,
  DatePicker,
  Row,
  Col,
  Breadcrumb,
  Tabs,
  Select,
} from "antd";
import {
  PlusOutlined,
  DeleteOutlined,
  SettingOutlined,
  DatabaseOutlined,
  ClockCircleOutlined,
  CalendarOutlined,
  ThunderboltOutlined,
  RobotOutlined,
  FieldTimeOutlined,
  InfoCircleOutlined,
} from "@ant-design/icons";

import dayjs from "dayjs";
import { useSession } from "next-auth/react";
import {
  listMarketSymbols,
  getSchedulerSettings,
  updateSchedulerSettings,
  upsertMarketSymbol,
  deleteMarketSymbol,
  triggerSync,
  MarketSymbolConfig,
  SchedulerSettings,
} from "@/lib/api/market-data";
import {
  getAnalysisSchedulerSettings,
  updateAnalysisSchedulerSettings,
  triggerAnalysisReport,
  AnalysisSchedulerSettings as AnalysisSchedulerSettingsType,
} from "@/lib/api/predictive-analytics";

const { Title, Text } = Typography;

const CRON_PRESETS = [
  { label: "Daily at 6:00 AM (Weekdays)", value: "0 6 * * 1-5" },
  { label: "Daily at 6:00 AM", value: "0 6 * * *" },
  { label: "Daily at 8:00 PM", value: "0 20 * * *" },
  { label: "Every 12 Hours", value: "0 */12 * * *" },
  { label: "Every Monday 7:00 AM", value: "0 7 * * 1" },
];

export default function MarketDataSettingsPage() {
  const { data: session } = useSession();
  const [symbols, setSymbols] = useState<MarketSymbolConfig[]>([]);
  const [settings, setSettings] = useState<SchedulerSettings | null>(null);
  const [loading, setLoading] = useState(true);
  const [isModalOpen, setIsModalOpen] = useState(false);
  const [form] = Form.useForm();
  const [schedulerForm] = Form.useForm();

  // AI Report Scheduler state
  const [analysisSettings, setAnalysisSettings] =
    useState<AnalysisSchedulerSettingsType | null>(null);
  const [analysisSettingsLoading, setAnalysisSettingsLoading] = useState(false);
  const [analysisForm] = Form.useForm();
  const [syncingAnalysis, setSyncingAnalysis] = useState(false);

  const fetchData = async () => {
    if (!session?.accessToken) return;
    setLoading(true);
    try {
      const token = session.accessToken;
      const [symbolsResult, settingsResult] = await Promise.allSettled([
        listMarketSymbols(token),
        getSchedulerSettings(token),
      ]);

      if (symbolsResult.status === "fulfilled") {
        setSymbols(symbolsResult.value);
      } else {
        console.error("Failed to load market symbols", symbolsResult.reason);
        message.error("Failed to load symbol watchlist");
      }

      if (settingsResult.status === "fulfilled") {
        const settingsData = settingsResult.value;
        setSettings(settingsData);

        // Initialize scheduler form
        schedulerForm.setFieldsValue({
          pollingIntervalSeconds: settingsData.pollingIntervalSeconds,
          startTime: dayjs(settingsData.startTimeUtc, "HH:mm:ss"),
          endTime: dayjs(settingsData.endTimeUtc, "HH:mm:ss"),
          ignoredDaysOfWeek: settingsData.ignoredDaysOfWeek || [],
        });
      } else {
        console.error("Failed to load scheduler settings", settingsResult.reason);
        message.error("Failed to load scheduler settings");
      }
    } catch (error) {
      console.error("Failed to fetch settings", error);
      message.error("Failed to load settings");
    } finally {
      setLoading(false);
    }
  };

  const fetchAnalysisSettings = async () => {
    if (!session?.accessToken) return;
    setAnalysisSettingsLoading(true);
    try {
      const token = session.accessToken;
      const data = await getAnalysisSchedulerSettings(token);
      setAnalysisSettings(data);
      analysisForm.setFieldsValue({
        enabled: data.enabled,
        cron_expression: data.cron_expression,
        symbol_filter: data.symbol_filter,
      });
    } catch (error) {
      console.error("Failed to fetch analysis scheduler settings", error);
    } finally {
      setAnalysisSettingsLoading(false);
    }
  };

  useEffect(() => {
    if (session?.accessToken) {
      fetchData();
      fetchAnalysisSettings();
    }
  }, [session?.accessToken]);

  const handleToggleSymbol = async (symbol: string, currentStatus: boolean) => {
    if (!session?.accessToken) return;
    try {
      await upsertMarketSymbol(
        { symbol, isActive: !currentStatus },
        session.accessToken,
      );
      message.success(
        `Symbol ${symbol} ${!currentStatus ? "activated" : "deactivated"}`,
      );
      fetchData();
    } catch (error) {
      message.error("Update failed");
    }
  };

  const handleDeleteSymbol = async (symbol: string) => {
    const token = session?.accessToken;
    if (!token) return;

    Modal.confirm({
      title: "Are you sure you want to delete this symbol?",
      content: "This ticker will no longer be tracked by the system.",
      onOk: async () => {
        try {
          await deleteMarketSymbol(symbol, token);
          message.success("Symbol deleted");
          fetchData();
        } catch (error) {
          message.error("Delete failed");
        }
      },
    });
  };

  const handleAddSymbol = async (values: { symbol: string; tier: string }) => {
    if (!session?.accessToken) return;
    try {
      await upsertMarketSymbol(
        { symbol: values.symbol, isActive: true, pollingTier: values.tier },
        session.accessToken,
      );
      message.success("Symbol added successfully");
      setIsModalOpen(false);
      form.resetFields();
      fetchData();
    } catch (error) {
      message.error("Failed to add symbol");
    }
  };

  const handleUpdateScheduler = async (values: {
    pollingIntervalSeconds: number;
    startTime: dayjs.Dayjs;
    endTime: dayjs.Dayjs;
    ignoredDaysOfWeek: number[];
  }) => {
    if (!session?.accessToken) return;
    try {
      await updateSchedulerSettings(
        {
          pollingIntervalSeconds: values.pollingIntervalSeconds,
          startTimeUtc: values.startTime.format("HH:mm:ss"),
          endTimeUtc: values.endTime.format("HH:mm:ss"),
          ignoredDaysOfWeek: values.ignoredDaysOfWeek,
        },
        session.accessToken,
      );
      message.success("Scheduler settings updated");
      fetchData();
    } catch (error) {
      message.error("Failed to update scheduler");
    }
  };

  const [syncing, setSyncing] = useState(false);
  const handleTriggerSync = async () => {
    if (!session?.accessToken) return;
    setSyncing(true);
    try {
      await triggerSync(session.accessToken);
      message.success("Manual sync triggered successfully");
    } catch (error) {
      message.error("Failed to trigger sync");
    } finally {
      setSyncing(false);
    }
  };

  // AI Report Scheduler handlers
  const handleUpdateAnalysisScheduler = async (values: {
    enabled: boolean;
    cron_expression: string;
    symbol_filter: string[];
  }) => {
    if (!session?.accessToken) return;
    try {
      await updateAnalysisSchedulerSettings(
        {
          enabled: values.enabled,
          cron_expression: values.cron_expression,
          symbol_filter: values.symbol_filter,
        },
        session.accessToken,
      );
      message.success("AI Report scheduler settings updated");
      fetchAnalysisSettings();
    } catch (error) {
      message.error("Failed to update AI Report scheduler");
    }
  };

  const handleTriggerAnalysis = async () => {
    if (!session?.accessToken) return;
    setSyncingAnalysis(true);
    try {
      const result = await triggerAnalysisReport(
        { symbols: ["*"], force_regenerate: false },
        session.accessToken,
      );
      message.success(
        `Report generation triggered: ${result.completed} completed, ${result.failed} failed, ${result.skipped} skipped`,
      );
      fetchAnalysisSettings();
    } catch (error) {
      message.error("Failed to trigger report generation");
    } finally {
      setSyncingAnalysis(false);
    }
  };

  const columns = [
    {
      title: "Symbol",
      dataIndex: "symbol",
      key: "symbol",
      render: (text: string) => <Text strong>{text}</Text>,
    },
    {
      title: "Status",
      dataIndex: "isActive",
      key: "isActive",
      render: (isActive: boolean, record: MarketSymbolConfig) => (
        <Switch
          checked={isActive}
          onChange={() => handleToggleSymbol(record.symbol, isActive)}
        />
      ),
    },
    {
      title: "Tier",
      dataIndex: "pollingTier",
      key: "pollingTier",
      render: (tier: string) => <Tag color="blue">{tier}</Tag>,
    },
    {
      title: "Created At",
      dataIndex: "createdAt",
      key: "createdAt",
      render: (date: string) => dayjs(date).format("YYYY-MM-DD HH:mm"),
    },
    {
      title: "Action",
      key: "action",
      render: (_: unknown, record: MarketSymbolConfig) => (
        <Button
          type="text"
          danger
          icon={<DeleteOutlined />}
          onClick={() => handleDeleteSymbol(record.symbol)}
        />
      ),
    },
  ];

  const daysOfWeek = [
    { label: "Sunday", value: 0 },
    { label: "Monday", value: 1 },
    { label: "Tuesday", value: 2 },
    { label: "Wednesday", value: 3 },
    { label: "Thursday", value: 4 },
    { label: "Friday", value: 5 },
    { label: "Saturday", value: 6 },
  ];

  return (
    <div className="p-6 max-w-7xl mx-auto space-y-6">
      <Breadcrumb
        items={[
          { title: "Admin" },
          { title: "Settings" },
          { title: "Market Data" },
        ]}
      />

      <div className="flex justify-between items-center mb-4">
        <div>
          <Title level={2}>Market Data Settings</Title>
          <Text type="secondary">
            Manage watched symbols, global synchronization rules, and AI report
            scheduling.
          </Text>
        </div>
      </div>

      <Tabs
        defaultActiveKey="sync"
        items={[
          {
            key: "sync",
            label: (
              <span>
                <DatabaseOutlined /> Data Sync
              </span>
            ),
            children: (
              <Row gutter={[24, 24]}>
                <Col xs={24} lg={16}>
                  <Card
                    title={
                      <span>
                        <DatabaseOutlined className="mr-2" /> Symbol Watchlist
                      </span>
                    }
                    extra={
                      <Button
                        type="primary"
                        icon={<PlusOutlined />}
                        onClick={() => setIsModalOpen(true)}
                      >
                        Add Symbol
                      </Button>
                    }
                  >
                    <Table
                      columns={columns}
                      dataSource={symbols}
                      rowKey="symbol"
                      loading={loading}
                      pagination={{ pageSize: 10 }}
                    />
                  </Card>
                </Col>

                <Col xs={24} lg={8}>
                  <Card
                    title={
                      <span>
                        <ClockCircleOutlined className="mr-2" /> Scheduler
                        Config
                      </span>
                    }
                    extra={
                      <Button
                        type="link"
                        size="small"
                        loading={syncing}
                        onClick={handleTriggerSync}
                        icon={<ThunderboltOutlined />}
                      >
                        Sync Now
                      </Button>
                    }
                  >
                    <Form
                      form={schedulerForm}
                      layout="vertical"
                      onFinish={handleUpdateScheduler}
                      disabled={loading}
                    >
                      <Form.Item
                        label="Polling Interval (seconds)"
                        name="pollingIntervalSeconds"
                        rules={[{ required: true }]}
                      >
                        <InputNumber min={1} max={3600} className="w-full" />
                      </Form.Item>

                      <Row gutter={16}>
                        <Col span={12}>
                          <Form.Item
                            label="Start Time (UTC)"
                            name="startTime"
                            rules={[{ required: true }]}
                          >
                            <TimePicker className="w-full" />
                          </Form.Item>
                        </Col>
                        <Col span={12}>
                          <Form.Item
                            label="End Time (UTC)"
                            name="endTime"
                            rules={[{ required: true }]}
                          >
                            <TimePicker className="w-full" />
                          </Form.Item>
                        </Col>
                      </Row>

                      <Form.Item label="Ignored Days" name="ignoredDaysOfWeek">
                        <Checkbox.Group options={daysOfWeek} />
                      </Form.Item>

                      <Divider />

                      <Form.Item>
                        <Button
                          type="primary"
                          htmlType="submit"
                          icon={<SettingOutlined />}
                          block
                        >
                          Save Settings
                        </Button>
                      </Form.Item>
                    </Form>
                  </Card>
                </Col>
              </Row>
            ),
          },
          {
            key: "ai-reports",
            label: (
              <span>
                <RobotOutlined /> AI Reports
              </span>
            ),
            children: (
              <Row gutter={[24, 24]}>
                <Col xs={24} lg={16}>
                  <Card
                    title={
                      <span>
                        <RobotOutlined className="mr-2" /> AI Analysis Report
                        Scheduler
                      </span>
                    }
                    extra={
                      <Space>
                        <Button
                          type="default"
                          size="small"
                          loading={syncingAnalysis}
                          onClick={handleTriggerAnalysis}
                          icon={<ThunderboltOutlined />}
                        >
                          Generate All Now
                        </Button>
                      </Space>
                    }
                  >
                    <Form
                      form={analysisForm}
                      layout="vertical"
                      onFinish={handleUpdateAnalysisScheduler}
                      disabled={analysisSettingsLoading}
                      initialValues={{
                        enabled: true,
                        cron_expression: "0 6 * * 1-5",
                        symbol_filter: ["*"],
                      }}
                    >
                      <Form.Item
                        label="Enable Scheduled Generation"
                        name="enabled"
                        valuePropName="checked"
                      >
                        <Switch
                          checkedChildren="Enabled"
                          unCheckedChildren="Disabled"
                        />
                      </Form.Item>

                      <Form.Item
                        label="Cron Expression"
                        name="cron_expression"
                        rules={[
                          {
                            required: true,
                            message: "Please select or enter a cron expression",
                          },
                        ]}
                        help="Standard 5-field cron: minute hour day month weekday"
                      >
                        <Select
                          mode="tags"
                          maxCount={1}
                          placeholder="Select a preset or type custom"
                          options={CRON_PRESETS}
                          className="w-full"
                        />
                      </Form.Item>

                      <Form.Item
                        label="Symbol Filter"
                        name="symbol_filter"
                        rules={[
                          {
                            required: true,
                            message:
                              'Please specify symbols or use ["*"] for all',
                          },
                        ]}
                        help='Use ["*"] for all active symbols, or specify tickers like ["VNM", "AAPL"]'
                      >
                        <Select
                          mode="tags"
                          placeholder='Type "*" for all or specific tickers'
                          className="w-full"
                        />
                      </Form.Item>

                      {analysisSettings?.last_run_at && (
                        <div className="mb-4">
                          <Text type="secondary">
                            <FieldTimeOutlined className="mr-1" />
                            Last run:{" "}
                            {new Date(
                              analysisSettings.last_run_at,
                            ).toLocaleString()}
                          </Text>
                        </div>
                      )}

                      <Divider />

                      <Form.Item>
                        <Button
                          type="primary"
                          htmlType="submit"
                          icon={<SettingOutlined />}
                          block
                        >
                          Save Scheduler Settings
                        </Button>
                      </Form.Item>
                    </Form>
                  </Card>
                </Col>

                <Col xs={24} lg={8}>
                  <Card
                    title={
                      <span>
                        <InfoCircleOutlined className="mr-2" /> How It Works
                      </span>
                    }
                  >
                    <div className="space-y-4">
                      <div>
                        <Text strong>Report Generation Flow</Text>
                        <ul className="text-sm text-[var(--mg-text-secondary)] mt-2 space-y-2">
                          <li>
                            Reports are <strong>pre-generated</strong> on a
                            schedule
                          </li>
                          <li>
                            Each report includes technical indicators, news
                            sentiment, and AI forecast analysis
                          </li>
                          <li>
                            Reports are stored in the database and as{" "}
                            <strong>.docx</strong> files
                          </li>
                          <li>
                            Users view reports from the cached results (no
                            on-the-fly generation)
                          </li>
                        </ul>
                      </div>
                      <Divider />
                      <div>
                        <Text strong>Manual Trigger</Text>
                        <p className="text-sm text-[var(--mg-text-secondary)] mt-2">
                          Specialists can click &ldquo;Generate All Now&rdquo;
                          to immediately create or update reports.
                        </p>
                      </div>
                      <Divider />
                      <div>
                        <Text strong>Admin Reports Page</Text>
                        <p className="text-sm text-[var(--mg-text-secondary)] mt-2">
                          Visit the <a href="/admin/ai-reports">AI Reports</a>{" "}
                          page for per-symbol management and DOCX downloads.
                        </p>
                      </div>
                    </div>
                  </Card>
                </Col>
              </Row>
            ),
          },
        ]}
      />

      <Modal
        title="Add New Symbol"
        open={isModalOpen}
        onCancel={() => setIsModalOpen(false)}
        footer={null}
      >
        <Form form={form} layout="vertical" onFinish={handleAddSymbol}>
          <Form.Item
            label="Ticker Symbol"
            name="symbol"
            rules={[{ required: true, message: "Please input ticker symbol!" }]}
          >
            <Input placeholder="e.g. VNM, AAPL" />
          </Form.Item>
          <Form.Item label="Polling Tier" name="tier" initialValue="default">
            <Input placeholder="default, priority, etc." />
          </Form.Item>
          <Form.Item>
            <Button type="primary" htmlType="submit" block>
              Add Ticker
            </Button>
          </Form.Item>
        </Form>
      </Modal>
    </div>
  );
}
