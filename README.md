# Taklifnoma

[![CI](https://github.com/Oybek-M/Taklifnoma/actions/workflows/ci.yml/badge.svg)](https://github.com/Oybek-M/Taklifnoma/actions/workflows/ci.yml)

Taklifnoma — an invitation builder for weddings and celebrations.

## Repository layout

```
apps/
  api/        ASP.NET Core (.NET 10) solution
  public/     Nuxt 4, server-rendered guest-facing pages
  studio/     Nuxt 4 single-page app (editor and dashboards) with Nuxt UI
packages/
  kit/        shared Vue invitation renderer (plain Vue 3 + own CSS)
deploy/       Docker Compose files and environment examples
```

## Prerequisites

- Node.js 24
- pnpm 12
- .NET 10 SDK
- Docker (for the local database)

## Quick start

```bash
pnpm install

# local database (PostgreSQL 18 on 127.0.0.1:5433)
cp deploy/.env.example deploy/.env   # then change the password
docker compose -f deploy/docker-compose.dev.yml --env-file deploy/.env up -d

# frontends
pnpm dev:public    # http://localhost:3000
pnpm dev:studio    # http://localhost:3001

# API
dotnet run --project apps/api/src/Taklifnoma.Api   # http://localhost:5300
```

Checks:

```bash
pnpm verify
```

Runs all linting, typechecking, tests, builds, license checks, Docker configuration verification, and repository hygiene audits locally.

## License

To be decided.
