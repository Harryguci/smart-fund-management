"use client";

import { useState } from "react";
import { useSession } from "next-auth/react";
import { useRouter } from "next/navigation";
import {
  useInvestorProfileByUserId,
  useUpdateInvestorProfile,
} from "@sfms/api-client";
import type { UpdateInvestorDto, AddressDto, InvestorDto } from "@sfms/types";
import { InvestorStatus } from "@sfms/types";
import {
  Card,
  Row,
  Col,
  Typography,
  Descriptions,
  Tag,
  Button,
  Space,
  Spin,
  Alert,
  Form,
  Input,
  DatePicker,
  Divider,
  message,
} from "antd";
import {
  UserOutlined,
  MailOutlined,
  PhoneOutlined,
  HomeOutlined,
  IdcardOutlined,
  CalendarOutlined,
  EditOutlined,
  SaveOutlined,
  CloseOutlined,
} from "@ant-design/icons";
import Link from "next/link";
import dayjs from "dayjs";

const { Title, Text } = Typography;

const statusConfig: Record<
  InvestorStatus,
  { color: string; label: string }
> = {
  [InvestorStatus.Pending]: { color: "orange", label: "Pending" },
  [InvestorStatus.Active]: { color: "green", label: "Active" },
  [InvestorStatus.Suspended]: { color: "red", label: "Suspended" },
  [InvestorStatus.Inactive]: { color: "default", label: "Inactive" },
  [InvestorStatus.RequiresKyc]: { color: "warning", label: "Requires KYC" },
  [InvestorStatus.ComplianceReview]: { color: "processing", label: "Compliance Review" },
};

function ProfileStatusTag({ status }: { status: InvestorStatus }) {
  const config = statusConfig[status] || { color: "default", label: "Unknown" };
  return <Tag color={config.color}>{config.label}</Tag>;
}

function formatDate(dateString: string): string {
  if (!dateString) return "-";
  return dayjs(dateString).format("MMMM D, YYYY");
}

function formatAddress(address: AddressDto | undefined): string {
  if (!address) return "-";
  const parts = [
    address.street,
    address.city,
    address.province,
    address.postalCode,
    address.country,
  ].filter(Boolean);
  return parts.length > 0 ? parts.join(", ") : "-";
}

interface ProfileFormValues {
  fullName: string;
  dateOfBirth: dayjs.Dayjs;
  email: string;
  phone: string;
  street: string;
  city: string;
  province: string;
  postalCode: string;
  country: string;
}

export default function ProfilePage() {
  const { data: session } = useSession();
  const router = useRouter();
  const [isEditing, setIsEditing] = useState(false);
  const [form] = Form.useForm<ProfileFormValues>();

  const {
    data: profile,
    isLoading,
    error,
    refetch,
  } = useInvestorProfileByUserId(session?.user?.id);

  const updateProfile = useUpdateInvestorProfile();

  const hasProfile = !!profile && !error;

  const handleEdit = () => {
    if (profile) {
      form.setFieldsValue({
        fullName: profile.fullName,
        dateOfBirth: dayjs(profile.dateOfBirth),
        email: profile.email,
        phone: profile.phone,
        street: profile.address?.street || "",
        city: profile.address?.city || "",
        province: profile.address?.province || "",
        postalCode: profile.address?.postalCode || "",
        country: profile.address?.country || "",
      });
    }
    setIsEditing(true);
  };

  const handleCancel = () => {
    setIsEditing(false);
    form.resetFields();
  };

  const handleSave = async (values: ProfileFormValues) => {
    if (!profile) return;

    const address: AddressDto = {
      street: values.street,
      city: values.city,
      province: values.province,
      postalCode: values.postalCode,
      country: values.country,
    };

    const updateData: UpdateInvestorDto = {
      fullName: values.fullName,
      dateOfBirth: values.dateOfBirth.format("YYYY-MM-DD"),
      email: values.email,
      phone: values.phone,
      address,
    };

    try {
      await updateProfile.mutateAsync({ id: profile.id, data: updateData });
      message.success("Profile updated successfully");
      setIsEditing(false);
      refetch();
    } catch (err) {
      message.error(
        err instanceof Error ? err.message : "Failed to update profile"
      );
    }
  };

  if (isLoading) {
    return (
      <div
        style={{
          display: "flex",
          alignItems: "center",
          justifyContent: "center",
          minHeight: 400,
        }}
      >
        <Spin size="large" />
      </div>
    );
  }

  if (!hasProfile) {
    return (
      <div>
        <Title level={3}>My Profile</Title>
        <Alert
          message="Profile Not Found"
          description="You haven't created your investor profile yet. Please complete your profile to access all features."
          type="warning"
          showIcon
          icon={<UserOutlined />}
          action={
            <Link href="/profile/create">
              <Button type="primary">Create Profile</Button>
            </Link>
          }
          style={{ marginTop: 24 }}
        />
      </div>
    );
  }

  return (
    <div>
      <div
        style={{
          display: "flex",
          justifyContent: "space-between",
          alignItems: "center",
          marginBottom: 24,
        }}
      >
        <div>
          <Title level={3} style={{ marginBottom: 4 }}>
            My Profile
          </Title>
          <Text type="secondary">View and manage your personal information</Text>
        </div>
        {!isEditing && (
          <Button type="primary" icon={<EditOutlined />} onClick={handleEdit}>
            Edit Profile
          </Button>
        )}
      </div>

      {isEditing ? (
        <ProfileEditForm
          form={form}
          profile={profile}
          onSave={handleSave}
          onCancel={handleCancel}
          isLoading={updateProfile.isPending}
        />
      ) : (
        <ProfileView profile={profile} />
      )}
    </div>
  );
}

function ProfileView({ profile }: { profile: InvestorDto }) {
  return (
    <Row gutter={[24, 24]}>
      <Col xs={24} lg={16}>
        <Card
          title={
            <Space>
              <UserOutlined />
              Personal Information
            </Space>
          }
        >
          <Descriptions column={{ xs: 1, sm: 2 }} layout="vertical">
            <Descriptions.Item
              label={
                <Space>
                  <UserOutlined />
                  Full Name
                </Space>
              }
            >
              <Text strong>{profile.fullName}</Text>
            </Descriptions.Item>
            <Descriptions.Item
              label={
                <Space>
                  <IdcardOutlined />
                  Identity Number
                </Space>
              }
            >
              <Text>{profile.identityNumber}</Text>
            </Descriptions.Item>
            <Descriptions.Item
              label={
                <Space>
                  <CalendarOutlined />
                  Date of Birth
                </Space>
              }
            >
              <Text>{formatDate(profile.dateOfBirth)}</Text>
            </Descriptions.Item>
            <Descriptions.Item label="Account Status">
              <ProfileStatusTag status={profile.status} />
            </Descriptions.Item>
          </Descriptions>
        </Card>

        <Card
          title={
            <Space>
              <MailOutlined />
              Contact Information
            </Space>
          }
          style={{ marginTop: 24 }}
        >
          <Descriptions column={{ xs: 1, sm: 2 }} layout="vertical">
            <Descriptions.Item
              label={
                <Space>
                  <MailOutlined />
                  Email Address
                </Space>
              }
            >
              <Text>{profile.email}</Text>
            </Descriptions.Item>
            <Descriptions.Item
              label={
                <Space>
                  <PhoneOutlined />
                  Phone Number
                </Space>
              }
            >
              <Text>{profile.phone}</Text>
            </Descriptions.Item>
          </Descriptions>
        </Card>

        <Card
          title={
            <Space>
              <HomeOutlined />
              Address
            </Space>
          }
          style={{ marginTop: 24 }}
        >
          <Descriptions column={1} layout="vertical">
            <Descriptions.Item label="Street Address">
              <Text>{profile.address?.street || "-"}</Text>
            </Descriptions.Item>
            <Descriptions.Item label="City / Province">
              <Text>
                {[profile.address?.city, profile.address?.province]
                  .filter(Boolean)
                  .join(", ") || "-"}
              </Text>
            </Descriptions.Item>
            <Descriptions.Item label="Postal Code / Country">
              <Text>
                {[profile.address?.postalCode, profile.address?.country]
                  .filter(Boolean)
                  .join(", ") || "-"}
              </Text>
            </Descriptions.Item>
          </Descriptions>
        </Card>
      </Col>

      <Col xs={24} lg={8}>
        <Card title="Account Summary">
          <Space direction="vertical" style={{ width: "100%" }} size="middle">
            <div>
              <Text type="secondary">Account Status</Text>
              <div style={{ marginTop: 4 }}>
                <ProfileStatusTag status={profile.status} />
              </div>
            </div>
            <Divider style={{ margin: "12px 0" }} />
            <div>
              <Text type="secondary">Account Created</Text>
              <div style={{ marginTop: 4 }}>
                <Text>{formatDate(profile.creationTime)}</Text>
              </div>
            </div>
            {profile.lastModificationTime && (
              <div>
                <Text type="secondary">Last Updated</Text>
                <div style={{ marginTop: 4 }}>
                  <Text>{formatDate(profile.lastModificationTime)}</Text>
                </div>
              </div>
            )}
          </Space>
        </Card>

        <Card title="Quick Links" style={{ marginTop: 24 }}>
          <Space direction="vertical" style={{ width: "100%" }}>
            <Link href="/bank-accounts" style={{ display: "block" }}>
              <Button block>Manage Bank Accounts</Button>
            </Link>
            <Link href="/kyc" style={{ display: "block" }}>
              <Button block>KYC & Compliance</Button>
            </Link>
            <Link href="/settings" style={{ display: "block" }}>
              <Button block>Account Settings</Button>
            </Link>
          </Space>
        </Card>
      </Col>
    </Row>
  );
}

interface ProfileEditFormProps {
  form: ReturnType<typeof Form.useForm<ProfileFormValues>>[0];
  profile: InvestorDto;
  onSave: (values: ProfileFormValues) => Promise<void>;
  onCancel: () => void;
  isLoading: boolean;
}

function ProfileEditForm({
  form,
  profile,
  onSave,
  onCancel,
  isLoading,
}: ProfileEditFormProps) {
  return (
    <Form form={form} layout="vertical" onFinish={onSave}>
      <Row gutter={[24, 24]}>
        <Col xs={24} lg={16}>
          <Card
            title={
              <Space>
                <UserOutlined />
                Personal Information
              </Space>
            }
          >
            <Row gutter={16}>
              <Col xs={24} sm={12}>
                <Form.Item
                  name="fullName"
                  label="Full Name"
                  rules={[
                    { required: true, message: "Full name is required" },
                    { max: 200, message: "Maximum 200 characters" },
                  ]}
                >
                  <Input
                    prefix={<UserOutlined />}
                    placeholder="Enter your full name"
                    maxLength={200}
                  />
                </Form.Item>
              </Col>
              <Col xs={24} sm={12}>
                <Form.Item
                  name="dateOfBirth"
                  label="Date of Birth"
                  rules={[
                    { required: true, message: "Date of birth is required" },
                  ]}
                >
                  <DatePicker
                    style={{ width: "100%" }}
                    placeholder="Select date of birth"
                    disabledDate={(current) =>
                      current && current > dayjs().endOf("day")
                    }
                  />
                </Form.Item>
              </Col>
            </Row>
            <Form.Item label="Identity Number">
              <Input
                prefix={<IdcardOutlined />}
                value={profile.identityNumber}
                disabled
              />
              <Text type="secondary" style={{ fontSize: 12, marginTop: 4 }}>
                Identity number cannot be changed
              </Text>
            </Form.Item>
          </Card>

          <Card
            title={
              <Space>
                <MailOutlined />
                Contact Information
              </Space>
            }
            style={{ marginTop: 24 }}
          >
            <Row gutter={16}>
              <Col xs={24} sm={12}>
                <Form.Item
                  name="email"
                  label="Email Address"
                  rules={[
                    { required: true, message: "Email is required" },
                    { type: "email", message: "Invalid email format" },
                    { max: 256, message: "Maximum 256 characters" },
                  ]}
                >
                  <Input
                    prefix={<MailOutlined />}
                    placeholder="Enter your email"
                    maxLength={256}
                  />
                </Form.Item>
              </Col>
              <Col xs={24} sm={12}>
                <Form.Item
                  name="phone"
                  label="Phone Number"
                  rules={[
                    { required: true, message: "Phone number is required" },
                    { max: 20, message: "Maximum 20 characters" },
                  ]}
                >
                  <Input
                    prefix={<PhoneOutlined />}
                    placeholder="Enter your phone number"
                    maxLength={20}
                  />
                </Form.Item>
              </Col>
            </Row>
          </Card>

          <Card
            title={
              <Space>
                <HomeOutlined />
                Address
              </Space>
            }
            style={{ marginTop: 24 }}
          >
            <Form.Item
              name="street"
              label="Street Address"
              rules={[{ max: 500, message: "Maximum 500 characters" }]}
            >
              <Input placeholder="Enter street address" maxLength={500} />
            </Form.Item>
            <Row gutter={16}>
              <Col xs={24} sm={12}>
                <Form.Item
                  name="city"
                  label="City"
                  rules={[{ max: 100, message: "Maximum 100 characters" }]}
                >
                  <Input placeholder="Enter city" maxLength={100} />
                </Form.Item>
              </Col>
              <Col xs={24} sm={12}>
                <Form.Item
                  name="province"
                  label="Province"
                  rules={[{ max: 100, message: "Maximum 100 characters" }]}
                >
                  <Input placeholder="Enter province" maxLength={100} />
                </Form.Item>
              </Col>
            </Row>
            <Row gutter={16}>
              <Col xs={24} sm={12}>
                <Form.Item
                  name="postalCode"
                  label="Postal Code"
                  rules={[{ max: 20, message: "Maximum 20 characters" }]}
                >
                  <Input placeholder="Enter postal code" maxLength={20} />
                </Form.Item>
              </Col>
              <Col xs={24} sm={12}>
                <Form.Item
                  name="country"
                  label="Country"
                  rules={[{ max: 100, message: "Maximum 100 characters" }]}
                >
                  <Input placeholder="Enter country" maxLength={100} />
                </Form.Item>
              </Col>
            </Row>
          </Card>
        </Col>

        <Col xs={24} lg={8}>
          <Card title="Actions">
            <Space direction="vertical" style={{ width: "100%" }}>
              <Button
                type="primary"
                icon={<SaveOutlined />}
                htmlType="submit"
                loading={isLoading}
                block
              >
                Save Changes
              </Button>
              <Button
                icon={<CloseOutlined />}
                onClick={onCancel}
                disabled={isLoading}
                block
              >
                Cancel
              </Button>
            </Space>
          </Card>

          <Card title="Account Info" style={{ marginTop: 24 }}>
            <Space direction="vertical" style={{ width: "100%" }} size="middle">
              <div>
                <Text type="secondary">Account Status</Text>
                <div style={{ marginTop: 4 }}>
                  <ProfileStatusTag status={profile.status} />
                </div>
              </div>
              <div>
                <Text type="secondary">Account ID</Text>
                <div style={{ marginTop: 4 }}>
                  <Text copyable style={{ fontSize: 12 }}>
                    {profile.id}
                  </Text>
                </div>
              </div>
            </Space>
          </Card>
        </Col>
      </Row>
    </Form>
  );
}
