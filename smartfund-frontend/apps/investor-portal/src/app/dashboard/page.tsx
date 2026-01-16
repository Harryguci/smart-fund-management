"use client";

import { useSession } from "next-auth/react";
import { useInvestorProfileByUserId } from "@sfms/api-client";
import Link from "next/link";
import { Card, Row, Col, Statistic, Typography, Alert, Button, Space } from "antd";
import {
  WalletOutlined,
  RiseOutlined,
  FundOutlined,
  ArrowUpOutlined,
  ArrowDownOutlined,
  UserOutlined,
} from "@ant-design/icons";

const { Title, Text } = Typography;

export default function DashboardPage() {
  const { data: session } = useSession();

  const {
    data: profile,
    isLoading: profileLoading,
    error: profileError,
  } = useInvestorProfileByUserId(session?.user?.id);

  const hasProfile = !!profile && !profileError;

  return (
    <div>
      {/* Welcome Section */}
      <div style={{ marginBottom: 24 }}>
        <Title level={3} style={{ marginBottom: 4 }}>
          Welcome back, {session?.user?.name || "Investor"}!
        </Title>
        <Text type="secondary">
          Here&apos;s an overview of your investment portfolio
        </Text>
      </div>

      {/* Profile Alert */}
      {!profileLoading && !hasProfile && (
        <Alert
          message="Complete Your Profile"
          description="Your investor profile is not complete. Please complete your profile to start investing and access all features."
          type="warning"
          showIcon
          icon={<UserOutlined />}
          action={
            <Link href="/profile/create">
              <Button type="primary" size="small">
                Complete Profile
              </Button>
            </Link>
          }
          style={{ marginBottom: 24 }}
        />
      )}

      {/* Stats Cards */}
      <Row gutter={[16, 16]} style={{ marginBottom: 24 }}>
        <Col xs={24} sm={12} lg={6}>
          <Card>
            <Statistic
              title="Total Portfolio Value"
              value={0}
              precision={2}
              prefix={<WalletOutlined />}
              suffix="THB"
            />
            <div style={{ marginTop: 8 }}>
              <Text type="secondary" style={{ fontSize: 12 }}>
                <ArrowUpOutlined style={{ color: "#52c41a" }} /> 0% from last month
              </Text>
            </div>
          </Card>
        </Col>
        <Col xs={24} sm={12} lg={6}>
          <Card>
            <Statistic
              title="Total Investments"
              value={0}
              prefix={<FundOutlined />}
            />
            <div style={{ marginTop: 8 }}>
              <Text type="secondary" style={{ fontSize: 12 }}>
                Active funds
              </Text>
            </div>
          </Card>
        </Col>
        <Col xs={24} sm={12} lg={6}>
          <Card>
            <Statistic
              title="Monthly Returns"
              value={0}
              precision={2}
              prefix={<RiseOutlined />}
              suffix="%"
              valueStyle={{ color: "#52c41a" }}
            />
            <div style={{ marginTop: 8 }}>
              <Text type="secondary" style={{ fontSize: 12 }}>
                This month&apos;s performance
              </Text>
            </div>
          </Card>
        </Col>
        <Col xs={24} sm={12} lg={6}>
          <Card>
            <Statistic
              title="Pending Transactions"
              value={0}
              prefix={<WalletOutlined />}
            />
            <div style={{ marginTop: 8 }}>
              <Text type="secondary" style={{ fontSize: 12 }}>
                Awaiting processing
              </Text>
            </div>
          </Card>
        </Col>
      </Row>

      {/* Quick Actions */}
      <Row gutter={[16, 16]}>
        <Col xs={24} lg={16}>
          <Card title="Recent Activity" extra={<Link href="/portfolio/transactions">View All</Link>}>
            <div
              style={{
                display: "flex",
                alignItems: "center",
                justifyContent: "center",
                padding: 48,
                color: "#999",
              }}
            >
              <Text type="secondary">No recent activity to display</Text>
            </div>
          </Card>
        </Col>
        <Col xs={24} lg={8}>
          <Card title="Quick Actions">
            <Space direction="vertical" style={{ width: "100%" }}>
              <Link href="/investments/opportunities" style={{ display: "block" }}>
                <Button type="primary" block icon={<FundOutlined />}>
                  Browse Funds
                </Button>
              </Link>
              <Link href="/portfolio" style={{ display: "block" }}>
                <Button block icon={<WalletOutlined />}>
                  View Portfolio
                </Button>
              </Link>
              <Link href="/documents/reports" style={{ display: "block" }}>
                <Button block icon={<RiseOutlined />}>
                  View Reports
                </Button>
              </Link>
            </Space>
          </Card>
        </Col>
      </Row>
    </div>
  );
}
