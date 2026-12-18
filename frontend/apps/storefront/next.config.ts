import type { NextConfig } from 'next';

const nextConfig: NextConfig = {
  reactStrictMode: true,
  transpilePackages: ['@shop/ui', '@shop/api-client', '@shop/i18n'],
  output: 'standalone',
  poweredByHeader: false,
  async rewrites() {
    // The API stores product images under /uploads and returns them as paths. Serving them through the
    // storefront's own origin keeps the pages free of cross-origin URLs and makes the JSON-LD and the OG
    // images absolute without the components having to know where the API lives.
    return [
      {
        source: '/uploads/:path*',
        destination: `${process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5080'}/uploads/:path*`
      }
    ];
  },
  images: {
    // Product images come from the API's storage, which is a different origin in development.
    remotePatterns: [{ protocol: 'http', hostname: 'localhost' }]
  }
};

export default nextConfig;
