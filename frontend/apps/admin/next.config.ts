import type { NextConfig } from 'next';

const nextConfig: NextConfig = {
  reactStrictMode: true,
  // The shared packages ship TypeScript sources, so Next transpiles them (06 §1).
  transpilePackages: ['@shop/ui', '@shop/api-client', '@shop/i18n'],
  output: 'standalone',
  poweredByHeader: false
};

export default nextConfig;
