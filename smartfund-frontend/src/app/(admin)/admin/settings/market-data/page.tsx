'use client';

import React, { useState, useEffect } from 'react';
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
  Breadcrumb
} from 'antd';
import { 
  PlusOutlined, 
  DeleteOutlined, 
  SettingOutlined, 
  DatabaseOutlined,
  ClockCircleOutlined,
  CalendarOutlined,
  ThunderboltOutlined
} from '@ant-design/icons';

import dayjs from 'dayjs';
import { useSession } from 'next-auth/react';
import { 
  listMarketSymbols, 
  getSchedulerSettings, 
  updateSchedulerSettings, 
  upsertMarketSymbol, 
  deleteMarketSymbol,
  triggerSync,
  MarketSymbolConfig, 
  SchedulerSettings 
} from '@/lib/api/market-data';

const { Title, Text } = Typography;

export default function MarketDataSettingsPage() {
  const { data: session } = useSession();
  const [symbols, setSymbols] = useState<MarketSymbolConfig[]>([]);
  const [settings, setSettings] = useState<SchedulerSettings | null>(null);
  const [loading, setLoading] = useState(true);
  const [isModalOpen, setIsModalOpen] = useState(false);
  const [form] = Form.useForm();
  const [schedulerForm] = Form.useForm();

  const fetchData = async () => {
    if (!session?.accessToken) return;
    setLoading(true);
    try {
      const token = session.accessToken;
      const [symbolsData, settingsData] = await Promise.all([
        listMarketSymbols(token),
        getSchedulerSettings(token)
      ]);
      setSymbols(symbolsData);
      setSettings(settingsData);
      
      // Initialize scheduler form
      schedulerForm.setFieldsValue({
        pollingIntervalSeconds: settingsData.pollingIntervalSeconds,
        startTime: dayjs(settingsData.startTimeUtc, 'HH:mm:ss'),
        endTime: dayjs(settingsData.endTimeUtc, 'HH:mm:ss'),
        ignoredDaysOfWeek: settingsData.ignoredDaysOfWeek || []
      });
    } catch (error) {
      console.error('Failed to fetch settings', error);
      message.error('Failed to load settings');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    if (session?.accessToken) {
      fetchData();
    }
  }, [session?.accessToken]);

  const handleToggleSymbol = async (symbol: string, currentStatus: boolean) => {
    if (!session?.accessToken) return;
    try {
      await upsertMarketSymbol({ symbol, isActive: !currentStatus }, session.accessToken);
      message.success(`Symbol ${symbol} ${!currentStatus ? 'activated' : 'deactivated'}`);
      fetchData();
    } catch (error) {
      message.error('Update failed');
    }
  };

  const handleDeleteSymbol = async (symbol: string) => {
    const token = session?.accessToken;
    if (!token) return;

    Modal.confirm({
      title: 'Are you sure you want to delete this symbol?',
      content: 'This ticker will no longer be tracked by the system.',
      onOk: async () => {
        try {
          await deleteMarketSymbol(symbol, token);
          message.success('Symbol deleted');
          fetchData();
        } catch (error) {
          message.error('Delete failed');
        }
      },
    });
  };


  const handleAddSymbol = async (values: { symbol: string; tier: string }) => {
    if (!session?.accessToken) return;
    try {
      await upsertMarketSymbol({ symbol: values.symbol, isActive: true, pollingTier: values.tier }, session.accessToken);
      message.success('Symbol added successfully');
      setIsModalOpen(false);
      form.resetFields();
      fetchData();
    } catch (error) {
      message.error('Failed to add symbol');
    }
  };

  const handleUpdateScheduler = async (values: any) => {
    if (!session?.accessToken) return;
    try {
      await updateSchedulerSettings({
        pollingIntervalSeconds: values.pollingIntervalSeconds,
        startTimeUtc: values.startTime.format('HH:mm:ss'),
        endTimeUtc: values.endTime.format('HH:mm:ss'),
        ignoredDaysOfWeek: values.ignoredDaysOfWeek
      }, session.accessToken);
      message.success('Scheduler settings updated');
      fetchData();
    } catch (error) {
      message.error('Failed to update scheduler');
    }
  };

  const [syncing, setSyncing] = useState(false);
  const handleTriggerSync = async () => {
    if (!session?.accessToken) return;
    setSyncing(true);
    try {
      await triggerSync(session.accessToken);
      message.success('Manual sync triggered successfully');
    } catch (error) {
      message.error('Failed to trigger sync');
    } finally {
      setSyncing(false);
    }
  };


  const columns = [
    {
      title: 'Symbol',
      dataIndex: 'symbol',
      key: 'symbol',
      render: (text: string) => <Text strong>{text}</Text>,
    },
    {
      title: 'Status',
      dataIndex: 'isActive',
      key: 'isActive',
      render: (isActive: boolean, record: MarketSymbolConfig) => (
        <Switch 
          checked={isActive} 
          onChange={() => handleToggleSymbol(record.symbol, isActive)}
        />
      ),
    },

    {
      title: 'Tier',
      dataIndex: 'pollingTier',
      key: 'pollingTier',
      render: (tier: string) => <Tag color="blue">{tier}</Tag>,
    },
    {
      title: 'Created At',
      dataIndex: 'createdAt',
      key: 'createdAt',
      render: (date: string) => dayjs(date).format('YYYY-MM-DD HH:mm'),
    },
    {
      title: 'Action',
      key: 'action',
      render: (_: any, record: MarketSymbolConfig) => (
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
    { label: 'Sunday', value: 0 },
    { label: 'Monday', value: 1 },
    { label: 'Tuesday', value: 2 },
    { label: 'Wednesday', value: 3 },
    { label: 'Thursday', value: 4 },
    { label: 'Friday', value: 5 },
    { label: 'Saturday', value: 6 },
  ];

  return (
    <div className="p-6 max-w-7xl mx-auto space-y-6">
      <Breadcrumb items={[{ title: 'Admin' }, { title: 'Settings' }, { title: 'Market Data' }]} />
      
      <div className="flex justify-between items-center mb-4">
        <div>
          <Title level={2}>Market Data Settings</Title>
          <Text type="secondary">Manage watched symbols and global synchronization rules.</Text>
        </div>
      </div>

      <Row gutter={[24, 24]}>
        <Col xs={24} lg={16}>
          <Card 
            title={<span><DatabaseOutlined className="mr-2" /> Symbol Watchlist</span>}
            extra={
              <Button type="primary" icon={<PlusOutlined />} onClick={() => setIsModalOpen(true)}>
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
            title={<span><ClockCircleOutlined className="mr-2" /> Scheduler Config</span>}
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
                  <Form.Item label="Start Time (UTC)" name="startTime" rules={[{ required: true }]}>
                    <TimePicker className="w-full" />
                  </Form.Item>
                </Col>
                <Col span={12}>
                  <Form.Item label="End Time (UTC)" name="endTime" rules={[{ required: true }]}>
                    <TimePicker className="w-full" />
                  </Form.Item>
                </Col>
              </Row>

              <Form.Item label="Ignored Days" name="ignoredDaysOfWeek">
                <Checkbox.Group options={daysOfWeek} />
              </Form.Item>

              <Divider />

              <Form.Item>
                <Button type="primary" htmlType="submit" icon={<SettingOutlined />} block>
                  Save Settings
                </Button>
              </Form.Item>
            </Form>
          </Card>

          <Card title={<span><CalendarOutlined className="mr-2" /> Holiday Exclusions</span>} className="mt-6">
             <Text type="secondary" className="mb-4 block">Select specific dates when data polling should be paused.</Text>
             <DatePicker.RangePicker className="w-full mb-4" />
             <Button block disabled>Update Holidays (Coming Soon)</Button>
          </Card>
        </Col>
      </Row>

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
            rules={[{ required: true, message: 'Please input ticker symbol!' }]}
          >
            <Input placeholder="e.g. VNM, AAPL" />
          </Form.Item>
          <Form.Item 
            label="Polling Tier" 
            name="tier" 
            initialValue="default"
          >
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
