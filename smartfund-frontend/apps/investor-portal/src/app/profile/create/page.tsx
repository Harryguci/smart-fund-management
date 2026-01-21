"use client";

import { useState } from "react";
import { useSession } from "next-auth/react";
import { useRouter } from "next/navigation";
import { useCreateInvestorProfile } from "@sfms/api-client";
import type { CreateInvestorDto, AddressDto } from "@sfms/types";
import Link from "next/link";
import {
  Card,
  Form,
  Input,
  DatePicker,
  Button,
  Typography,
  Space,
  Divider,
  Alert,
  Steps,
  message,
  theme,
} from "antd";
import {
  UserOutlined,
  MailOutlined,
  PhoneOutlined,
  HomeOutlined,
  IdcardOutlined,
  CalendarOutlined,
  ArrowLeftOutlined,
  CheckCircleOutlined,
  SafetyOutlined,
  ArrowRightOutlined,
} from "@ant-design/icons";
import dayjs from "dayjs";

const { Title, Text, Paragraph } = Typography;

interface FormValues {
  fullName: string;
  dateOfBirth: dayjs.Dayjs;
  identityNumber: string;
  email: string;
  phone: string;
  street: string;
  city: string;
  province: string;
  postalCode: string;
  country: string;
}

export default function CreateProfilePage() {
  const { data: session } = useSession();
  const router = useRouter();
  const createProfile = useCreateInvestorProfile();
  const [form] = Form.useForm<FormValues>();
  const [currentStep, setCurrentStep] = useState(0);
  const [submitError, setSubmitError] = useState<string | null>(null);
  const { token } = theme.useToken();

  const handleSubmit = async (values: FormValues) => {
    setSubmitError(null);

    if (!session?.user?.id) {
      setSubmitError("You must be logged in to create a profile");
      return;
    }

    const address: AddressDto = {
      street: values.street || "",
      city: values.city || "",
      province: values.province || "",
      postalCode: values.postalCode || "",
      country: values.country || "Thailand",
    };

    const createData: CreateInvestorDto = {
      userId: session.user.id,
      fullName: values.fullName,
      dateOfBirth: values.dateOfBirth.format("YYYY-MM-DD"),
      identityNumber: values.identityNumber,
      email: values.email,
      phone: values.phone,
      address,
    };

    try {
      await createProfile.mutateAsync(createData);
      message.success("Profile created successfully!");
      router.push("/dashboard");
    } catch (error) {
      setSubmitError(
        error instanceof Error ? error.message : "Failed to create profile"
      );
    }
  };

  const validateAndProceed = async () => {
    try {
      if (currentStep === 0) {
        await form.validateFields([
          "fullName",
          "dateOfBirth",
          "identityNumber",
          "email",
          "phone",
        ]);
      }
      setCurrentStep(currentStep + 1);
    } catch {
      // Validation failed, errors will be shown
    }
  };

  const steps = [
    {
      title: "Personal Info",
      icon: <UserOutlined />,
    },
    {
      title: "Address",
      icon: <HomeOutlined />,
    },
    {
      title: "Confirm",
      icon: <CheckCircleOutlined />,
    },
  ];

  const cardStyle = {
    borderRadius: 16,
    border: `1px solid ${token.colorBorderSecondary}`,
    boxShadow: "0 2px 8px rgba(0, 0, 0, 0.04)",
  };

  return (
    <div
      style={{
        minHeight: "100vh",
        background: token.colorBgLayout,
        padding: "40px 24px",
      }}
    >
      <div style={{ maxWidth: 720, margin: "0 auto" }}>
        {/* Header */}
        <div style={{ textAlign: "center", marginBottom: 40 }}>
          <Link href="/dashboard">
            <div
              style={{
                width: 72,
                height: 72,
                borderRadius: 20,
                background: "linear-gradient(135deg, #2563eb 0%, #4f46e5 100%)",
                display: "inline-flex",
                alignItems: "center",
                justifyContent: "center",
                marginBottom: 20,
                boxShadow: "0 10px 40px rgba(37, 99, 235, 0.3)",
              }}
            >
              <span
                style={{ color: "white", fontWeight: "bold", fontSize: 28 }}
              >
                SF
              </span>
            </div>
          </Link>
          <Title level={2} style={{ marginBottom: 8 }}>
            Complete Your Investor Profile
          </Title>
          <Paragraph type="secondary" style={{ fontSize: 16, marginBottom: 0 }}>
            We need a few details to set up your investment account
          </Paragraph>
        </div>

        {/* Progress Steps */}
        <Card
          style={{ ...cardStyle, marginBottom: 24 }}
          styles={{ body: { padding: "24px 32px" } }}
        >
          <Steps
            current={currentStep}
            items={steps}
            style={{ marginBottom: 0 }}
          />
        </Card>

        <Form
          form={form}
          layout="vertical"
          onFinish={handleSubmit}
          initialValues={{
            email: session?.user?.email || "",
            country: "Thailand",
          }}
          requiredMark={(label, { required }) => (
            <>
              {label}
              {required && (
                <span style={{ color: token.colorError, marginLeft: 4 }}>*</span>
              )}
            </>
          )}
        >
          {/* Step 1: Personal Information */}
          <div style={{ display: currentStep === 0 ? "block" : "none" }}>
            <Card style={cardStyle}>
              <div style={{ marginBottom: 24 }}>
                <Space align="center" style={{ marginBottom: 8 }}>
                  <div
                    style={{
                      width: 44,
                      height: 44,
                      borderRadius: 12,
                      background:
                        "linear-gradient(135deg, #2563eb 0%, #4f46e5 100%)",
                      display: "flex",
                      alignItems: "center",
                      justifyContent: "center",
                    }}
                  >
                    <UserOutlined style={{ color: "white", fontSize: 20 }} />
                  </div>
                  <div>
                    <Title level={4} style={{ marginBottom: 0 }}>
                      Personal Information
                    </Title>
                    <Text type="secondary">
                      Enter your details as they appear on your ID
                    </Text>
                  </div>
                </Space>
              </div>

              <Form.Item
                name="fullName"
                label="Full Name"
                rules={[
                  { required: true, message: "Please enter your full name" },
                  { max: 200, message: "Maximum 200 characters" },
                ]}
              >
                <Input
                  prefix={
                    <UserOutlined style={{ color: token.colorTextQuaternary }} />
                  }
                  placeholder="Enter your full name"
                  size="large"
                  maxLength={200}
                />
              </Form.Item>

              <Form.Item
                name="dateOfBirth"
                label="Date of Birth"
                rules={[
                  {
                    required: true,
                    message: "Please select your date of birth",
                  },
                ]}
              >
                <DatePicker
                  style={{ width: "100%" }}
                  size="large"
                  placeholder="Select your date of birth"
                  disabledDate={(current) =>
                    current && current > dayjs().endOf("day")
                  }
                  format="MMMM D, YYYY"
                  suffixIcon={
                    <CalendarOutlined
                      style={{ color: token.colorTextQuaternary }}
                    />
                  }
                />
              </Form.Item>

              <Form.Item
                name="identityNumber"
                label="Identity Number"
                tooltip="Your national ID card number or passport number"
                rules={[
                  {
                    required: true,
                    message: "Please enter your identity number",
                  },
                  { max: 50, message: "Maximum 50 characters" },
                ]}
              >
                <Input
                  prefix={
                    <IdcardOutlined
                      style={{ color: token.colorTextQuaternary }}
                    />
                  }
                  placeholder="Enter your ID card number"
                  size="large"
                  maxLength={50}
                />
              </Form.Item>

              <Divider style={{ margin: "24px 0" }}>
                <Space>
                  <MailOutlined style={{ color: token.colorPrimary }} />
                  <Text type="secondary">Contact Information</Text>
                </Space>
              </Divider>

              <div
                style={{
                  display: "grid",
                  gridTemplateColumns: "1fr 1fr",
                  gap: 16,
                }}
              >
                <Form.Item
                  name="email"
                  label="Email Address"
                  rules={[
                    { required: true, message: "Please enter your email" },
                    { type: "email", message: "Please enter a valid email" },
                    { max: 256, message: "Maximum 256 characters" },
                  ]}
                >
                  <Input
                    prefix={
                      <MailOutlined
                        style={{ color: token.colorTextQuaternary }}
                      />
                    }
                    placeholder="your@email.com"
                    size="large"
                    maxLength={256}
                  />
                </Form.Item>

                <Form.Item
                  name="phone"
                  label="Phone Number"
                  rules={[
                    {
                      required: true,
                      message: "Please enter your phone number",
                    },
                    { max: 20, message: "Maximum 20 characters" },
                  ]}
                >
                  <Input
                    prefix={
                      <PhoneOutlined
                        style={{ color: token.colorTextQuaternary }}
                      />
                    }
                    placeholder="+66 XX XXX XXXX"
                    size="large"
                    maxLength={20}
                  />
                </Form.Item>
              </div>
            </Card>
          </div>

          {/* Step 2: Address */}
          <div style={{ display: currentStep === 1 ? "block" : "none" }}>
            <Card style={cardStyle}>
              <div style={{ marginBottom: 24 }}>
                <Space align="center" style={{ marginBottom: 8 }}>
                  <div
                    style={{
                      width: 44,
                      height: 44,
                      borderRadius: 12,
                      background:
                        "linear-gradient(135deg, #10b981 0%, #059669 100%)",
                      display: "flex",
                      alignItems: "center",
                      justifyContent: "center",
                    }}
                  >
                    <HomeOutlined style={{ color: "white", fontSize: 20 }} />
                  </div>
                  <div>
                    <Title level={4} style={{ marginBottom: 0 }}>
                      Residential Address
                    </Title>
                    <Text type="secondary">
                      Enter your current residential address
                    </Text>
                  </div>
                </Space>
              </div>

              <Form.Item
                name="street"
                label="Street Address"
                rules={[{ max: 500, message: "Maximum 500 characters" }]}
              >
                <Input.TextArea
                  placeholder="House number, street name, building, etc."
                  size="large"
                  maxLength={500}
                  autoSize={{ minRows: 2, maxRows: 4 }}
                  showCount
                />
              </Form.Item>

              <div
                style={{
                  display: "grid",
                  gridTemplateColumns: "1fr 1fr",
                  gap: 16,
                }}
              >
                <Form.Item
                  name="city"
                  label="City / District"
                  rules={[{ max: 100, message: "Maximum 100 characters" }]}
                >
                  <Input
                    placeholder="e.g., Bangkok"
                    size="large"
                    maxLength={100}
                  />
                </Form.Item>

                <Form.Item
                  name="province"
                  label="Province / State"
                  rules={[{ max: 100, message: "Maximum 100 characters" }]}
                >
                  <Input
                    placeholder="e.g., Bangkok"
                    size="large"
                    maxLength={100}
                  />
                </Form.Item>
              </div>

              <div
                style={{
                  display: "grid",
                  gridTemplateColumns: "1fr 1fr",
                  gap: 16,
                }}
              >
                <Form.Item
                  name="postalCode"
                  label="Postal Code"
                  rules={[{ max: 20, message: "Maximum 20 characters" }]}
                >
                  <Input
                    placeholder="e.g., 10110"
                    size="large"
                    maxLength={20}
                  />
                </Form.Item>

                <Form.Item
                  name="country"
                  label="Country"
                  rules={[{ max: 100, message: "Maximum 100 characters" }]}
                >
                  <Input
                    placeholder="e.g., Thailand"
                    size="large"
                    maxLength={100}
                  />
                </Form.Item>
              </div>
            </Card>
          </div>

          {/* Step 3: Confirmation */}
          <div style={{ display: currentStep === 2 ? "block" : "none" }}>
            <Card style={cardStyle}>
              <div style={{ marginBottom: 24 }}>
                <Space align="center" style={{ marginBottom: 8 }}>
                  <div
                    style={{
                      width: 44,
                      height: 44,
                      borderRadius: 12,
                      background:
                        "linear-gradient(135deg, #f59e0b 0%, #d97706 100%)",
                      display: "flex",
                      alignItems: "center",
                      justifyContent: "center",
                    }}
                  >
                    <CheckCircleOutlined
                      style={{ color: "white", fontSize: 20 }}
                    />
                  </div>
                  <div>
                    <Title level={4} style={{ marginBottom: 0 }}>
                      Review & Confirm
                    </Title>
                    <Text type="secondary">
                      Please review your information before submitting
                    </Text>
                  </div>
                </Space>
              </div>

              <ConfirmationSummary form={form} />

              <Divider />

              <Alert
                message="Important Notice"
                description={
                  <ul style={{ margin: 0, paddingLeft: 20, lineHeight: 1.8 }}>
                    <li>
                      Your identity number cannot be changed after submission
                    </li>
                    <li>
                      All information should match your official documents
                    </li>
                    <li>
                      You may be required to verify your identity (KYC) before
                      investing
                    </li>
                  </ul>
                }
                type="info"
                showIcon
                icon={<SafetyOutlined />}
                style={{ borderRadius: 12 }}
              />
            </Card>
          </div>

          {/* Error Alert */}
          {submitError && (
            <Alert
              message="Error"
              description={submitError}
              type="error"
              showIcon
              closable
              onClose={() => setSubmitError(null)}
              style={{ marginTop: 24, borderRadius: 12 }}
            />
          )}

          {/* Navigation Buttons */}
          <Card
            style={{ ...cardStyle, marginTop: 24 }}
            styles={{ body: { padding: "16px 24px" } }}
          >
            <div
              style={{
                display: "flex",
                justifyContent: "space-between",
                alignItems: "center",
              }}
            >
              <div>
                {currentStep === 0 ? (
                  <Link href="/dashboard">
                    <Button icon={<ArrowLeftOutlined />} size="large">
                      Back to Dashboard
                    </Button>
                  </Link>
                ) : (
                  <Button
                    icon={<ArrowLeftOutlined />}
                    onClick={() => setCurrentStep(currentStep - 1)}
                    size="large"
                  >
                    Previous
                  </Button>
                )}
              </div>

              <div>
                {currentStep < 2 ? (
                  <Button
                    type="primary"
                    onClick={validateAndProceed}
                    size="large"
                    icon={<ArrowRightOutlined />}
                    iconPosition="end"
                    style={{
                      height: 44,
                      paddingInline: 28,
                      fontWeight: 500,
                    }}
                  >
                    Continue
                  </Button>
                ) : (
                  <Button
                    type="primary"
                    htmlType="submit"
                    loading={createProfile.isPending}
                    size="large"
                    icon={<CheckCircleOutlined />}
                    style={{
                      height: 44,
                      paddingInline: 28,
                      fontWeight: 500,
                      background:
                        "linear-gradient(135deg, #10b981 0%, #059669 100%)",
                      border: "none",
                    }}
                  >
                    {createProfile.isPending
                      ? "Creating Profile..."
                      : "Create Profile"}
                  </Button>
                )}
              </div>
            </div>
          </Card>
        </Form>
      </div>
    </div>
  );
}

function ConfirmationSummary({
  form,
}: {
  form: ReturnType<typeof Form.useForm<FormValues>>[0];
}) {
  const { token } = theme.useToken();
  const values = form.getFieldsValue();

  const sections = [
    {
      title: "Personal Information",
      icon: <UserOutlined />,
      gradient: "linear-gradient(135deg, #2563eb 0%, #4f46e5 100%)",
      items: [
        { label: "Full Name", value: values.fullName },
        {
          label: "Date of Birth",
          value: values.dateOfBirth
            ? dayjs(values.dateOfBirth).format("MMMM D, YYYY")
            : "-",
        },
        { label: "Identity Number", value: values.identityNumber },
        { label: "Email", value: values.email },
        { label: "Phone", value: values.phone },
      ],
    },
    {
      title: "Address",
      icon: <HomeOutlined />,
      gradient: "linear-gradient(135deg, #10b981 0%, #059669 100%)",
      items: [
        { label: "Street", value: values.street || "-" },
        {
          label: "City / Province",
          value:
            [values.city, values.province].filter(Boolean).join(", ") || "-",
        },
        {
          label: "Postal Code / Country",
          value:
            [values.postalCode, values.country].filter(Boolean).join(", ") ||
            "-",
        },
      ],
    },
  ];

  return (
    <div style={{ display: "flex", flexDirection: "column", gap: 24 }}>
      {sections.map((section, index) => (
        <div key={index}>
          <Space align="center" style={{ marginBottom: 12 }}>
            <div
              style={{
                width: 32,
                height: 32,
                borderRadius: 8,
                background: section.gradient,
                display: "flex",
                alignItems: "center",
                justifyContent: "center",
              }}
            >
              <span style={{ color: "white", fontSize: 14 }}>
                {section.icon}
              </span>
            </div>
            <Text strong style={{ fontSize: 15 }}>
              {section.title}
            </Text>
          </Space>
          <div
            style={{
              background: token.colorFillQuaternary,
              borderRadius: 12,
              padding: 16,
              border: `1px solid ${token.colorBorderSecondary}`,
            }}
          >
            {section.items.map((item, itemIndex) => (
              <div
                key={itemIndex}
                style={{
                  display: "flex",
                  justifyContent: "space-between",
                  alignItems: "center",
                  padding: "10px 0",
                  borderBottom:
                    itemIndex < section.items.length - 1
                      ? `1px solid ${token.colorBorderSecondary}`
                      : "none",
                }}
              >
                <Text type="secondary">{item.label}</Text>
                <Text strong style={{ textAlign: "right", maxWidth: "60%" }}>
                  {item.value || "-"}
                </Text>
              </div>
            ))}
          </div>
        </div>
      ))}
    </div>
  );
}
