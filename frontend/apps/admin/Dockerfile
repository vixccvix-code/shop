# Admin app image (T010). Build context is the repository root:
#   docker build -f frontend/apps/admin/Dockerfile -t shop-admin .
FROM node:22-alpine AS base
RUN corepack enable
WORKDIR /repo

FROM base AS deps
COPY package.json pnpm-workspace.yaml pnpm-lock.yaml ./
COPY frontend/apps/admin/package.json frontend/apps/admin/
COPY frontend/packages/ui/package.json frontend/packages/ui/
COPY frontend/packages/api-client/package.json frontend/packages/api-client/
COPY frontend/packages/i18n/package.json frontend/packages/i18n/
COPY frontend/packages/config/package.json frontend/packages/config/
RUN pnpm install --frozen-lockfile

FROM deps AS build
COPY . .
ARG NEXT_PUBLIC_API_URL=http://localhost:5080
ENV NEXT_PUBLIC_API_URL=$NEXT_PUBLIC_API_URL
RUN pnpm --filter admin build

FROM base AS runtime
ENV NODE_ENV=production
ENV PORT=3001
COPY --from=build /repo/frontend/apps/admin/.next/standalone ./
COPY --from=build /repo/frontend/apps/admin/.next/static ./frontend/apps/admin/.next/static
COPY --from=build /repo/frontend/apps/admin/public ./frontend/apps/admin/public
EXPOSE 3001
CMD ["node", "frontend/apps/admin/server.js"]
