# Taklifnoma API (.NET 10)

The backend API for Taklifnoma, built on ASP.NET Core 10 and EF Core with PostgreSQL.

## Local Development Configuration

### User Secrets
For local development, configure the initial super-admin seed and local database connection string using `dotnet user-secrets`:

```bash
cd apps/api/src/Taklifnoma.Api
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5433;Database=taklifnoma_dev;Username=postgres;Password=postgres"
dotnet user-secrets set "Seed:AdminEmail" "admin@taklifnoma.uz"
dotnet user-secrets set "Seed:AdminPassword" "YourSecurePassword123"
```

In production or containerized environments, these settings are supplied via environment variables:
- `ConnectionStrings__Default`
- `Seed__AdminEmail`
- `Seed__AdminPassword`
- `Auth__AllowSignup` (boolean, defaults to `false`)

## Authentication & Security
- Cookie authentication (`__Host-tk` in production with `Secure=Always`, `tk_auth` in development with `SameAsRequest`).
- CSRF defense requires `X-Taklifnoma-Csrf: 1` header on all non-GET requests to `/api/*` except `/api/public/*`, and verifies `Origin` header matching request host.
- Rate limiting:
  - `/api/auth/login`: 5 requests per minute per IP.
  - `/api/auth/signup`: 3 requests per hour per IP.
