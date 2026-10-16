# Stage 1: Build
FROM node:24-slim AS build
ENV PNPM_HOME="/pnpm"
ENV PATH="$PNPM_HOME:$PATH"
RUN corepack enable

WORKDIR /app

# Copy root manifests and lockfiles for workspace caching
COPY pnpm-lock.yaml pnpm-workspace.yaml package.json ./
COPY packages/kit/package.json ./packages/kit/
COPY apps/public/package.json ./apps/public/

# Install workspace dependencies for public and kit
RUN pnpm install --frozen-lockfile --filter @taklifnoma/public...

# Copy source code
COPY packages/kit ./packages/kit
COPY apps/public ./apps/public

# Build public app (fonts preparation and nuxt build)
RUN pnpm --filter @taklifnoma/public build

# Stage 2: Runtime
FROM node:24-slim AS runtime
WORKDIR /app

ENV NODE_ENV=production
ENV PORT=3000
ENV HOST=0.0.0.0

USER node

COPY --from=build --chown=node:node /app/apps/public/.output ./.output

EXPOSE 3000

CMD ["node", ".output/server/index.mjs"]
