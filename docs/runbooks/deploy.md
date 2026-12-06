# Runbook: VPS & Self-Hosted Production Deployment Plan

## 1. How Multi-Tenancy Works (New Server vs. New School)

- **New VPS Server (Once)**: PostgreSQL initializes its roles and bootstrap RLS helpers, then the Compose migration service applies `db/migrations/0001_initial_schema.sql` to create the current schema.
- **New School / Tenant (Per School)**: You do **not** create a new database or run migrations. All schools share the single PostgreSQL database (`vidyalaya_prod`), isolated by `TenantId` + `FORCE ROW LEVEL SECURITY`. A new school is onboarded at runtime by the `SuperAdmin` via `POST /api/v1/platform/schools` (or the **Platform Schools Console → School Onboarding Wizard**).

---

## 2. VPS Server Prerequisites (Ubuntu 24.04 LTS / Debian 12)

Recommended minimum: **4 vCPU, 8 GB RAM (16 GB preferred), 100 GB NVMe SSD**.

1. Install Docker & Docker Compose plugin:
   ```bash
   curl -fsSL https://get.docker.com | sh
   sudo usermod -aG docker $USER
   ```
2. Point your domain DNS `A` records to the VPS public IP:
   - `app.yourdomain.com` → VPS IP (Flutter Web + Caddy)
   - `api.yourdomain.com` → VPS IP (Host.Api + Caddy)
3. Open firewall ports `80` and `443` (and `22` for SSH):
   ```bash
   sudo ufw allow 22,80,443/tcp && sudo ufw enable
   ```

---

## 3. Configure Secrets (`.env`)

Copy `infra/server/` to `/opt/vidyalaya` on the VPS and create `.env` with strong generated secrets:

```env
POSTGRES_DB=vidyalaya_prod
POSTGRES_USER=postgres
POSTGRES_PASSWORD=<strong-postgres-password>
SCHOOL_OWNER_PASSWORD=<strong-owner-password>
SCHOOL_APP_PASSWORD=<strong-app-password>
SCHOOL_ADMIN_BYPASS_PASSWORD=<strong-bypass-password>

# Required in Production (minimum 32 characters; Host.Api fails fast if missing)
JWT_SIGNING_KEY=<64-char-random-hex-or-base64-secret>
JWT_ISSUER=https://api.yourdomain.com
JWT_AUDIENCE=https://api.yourdomain.com
CORS_ALLOWED_ORIGINS=https://app.yourdomain.com

# Platform SuperAdmin (Restrictive Login & School Onboarding)
SuperAdmin__Email=founder@yourdomain.com
SuperAdmin__Password=<strong-superadmin-password>
SuperAdmin__MasterPin=<platform-master-pin-or-passphrase>
SuperAdmin__Mobile=+910000000000
# Optional IP/VPN CIDR Allowlist for /api/v1/platform/** and /api/v1/auth/mfa/**
# PlatformSecurity__AllowedCidrs__0=100.64.0.0/10
```

---

## 4. Database Initialization (Fresh VPS)

The production Compose stack initializes roles and applies the single initial schema migration automatically. For a manual fresh-database setup, start PostgreSQL, apply the roles/RLS helper bootstrap, then apply the schema as `school_owner`:

```bash
cd /opt/vidyalaya
docker compose -f infra/server/docker-compose.server.yml up -d postgres

# 1. Create database roles (school_owner, school_app, school_admin_bypass) & RLS helper functions
docker exec -i vidyalaya-postgres psql -v ON_ERROR_STOP=1 -U postgres -d vidyalaya_prod < db/migrations/0000_roles_and_rls_helpers.sql

# 2. Create the current schema (tables, indexes, sequences, defaults & RLS policies)
docker exec -i vidyalaya-postgres psql -v ON_ERROR_STOP=1 -U school_owner -d vidyalaya_prod < db/migrations/0001_initial_schema.sql
```

After first deployment, keep this baseline unchanged and add a new numbered SQL migration for each schema change.

---

## 5. Build & Launch Application Containers

1. Build Flutter Web pointing to your production API domain:
   ```bash
   cd apps/school_app
   flutter build web --release --dart-define=API_BASE_URL=https://api.yourdomain.com
   ```
2. Start all services (`api`, `worker`, `minio`, `caddy` with automatic Let's Encrypt HTTPS):
   ```bash
   docker compose -f infra/server/docker-compose.server.yml up -d --build
   ```

---

## 6. Post-Deployment Verification & Backups

1. **Health Check**:
   ```bash
   curl -fsS https://api.yourdomain.com/api/v1/health
   ```
   Confirm `200 OK` with `"status": "Healthy"`.
2. **Onboard First School**:
   - Sign in as Platform `SuperAdmin` (Email + Password + Platform Master PIN) → land on `/platform/schools` → click **Onboard New School** (`POST /api/v1/platform/schools`), copy the one-time Principal temporary password, and hand it over to the Principal (they will be prompted to change it on first login).
3. **Automated Daily Backups**:
   - Schedule a nightly cron job (`0 2 * * *`) running `pg_dump -Fc -U school_owner vidyalaya_prod > /backups/vidyalaya_$(date +%F).dump` and sync `/backups` off-site (e.g., S3/B2). See [restore.md](restore.md) for recovery drills.
