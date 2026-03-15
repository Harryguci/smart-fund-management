import type { NextConfig } from "next";

const nextConfig: NextConfig = {
  output: "standalone",
  typedRoutes: true,
  transpilePackages: ["antd", "@ant-design/icons", "@ant-design/icons-svg", "rc-util", "rc-pagination", "rc-picker"],
};

export default nextConfig;
