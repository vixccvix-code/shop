import type { NextConfig } from 'next';

const nextConfig: NextConfig = {
  reactStrictMode: true,
  transpilePackages: ['@shop/ui', '@shop/api-client', '@shop/i18n'],
  output: 'standalone',
  poweredByHeader: false,
  images: {
    // Product images come from the API's storage, which is a different origin in development.
    remotePatterns: [{ protocol: 'http', hostname: 'localhost' }]
  }
};

export default nextConfig;
