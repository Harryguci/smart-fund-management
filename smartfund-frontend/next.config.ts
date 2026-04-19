import type { NextConfig } from "next";
import createNextIntlPlugin from "next-intl/plugin";

const withNextIntl = createNextIntlPlugin("./i18n/request.ts");

const nextConfig: NextConfig = {
  output: "standalone",
  typedRoutes: true,
  transpilePackages: ["antd", "@ant-design/icons", "@ant-design/icons-svg", "rc-util", "rc-pagination", "rc-picker"],
};

export default withNextIntl(nextConfig);
