import type { NextConfig } from "next";

const nextConfig: NextConfig = {
  transpilePackages: [
    "@sfms/ui-components",
    "@sfms/auth",
    "@sfms/api-client",
    "@sfms/types",
    "@sfms/utils",
  ],
  output: "standalone",
};

export default nextConfig;
