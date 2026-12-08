# Server Hosting & Production Rollout Checklist

Step-by-step checklist for hosting the **Public Website**, **Flutter Web / Mobile / Desktop App**, and **.NET Backend + PostgreSQL** on your Linux server with your domain.

---

## Step 1: Domain DNS Setup
- [x] Point `A` record `@` (`yourdomain.com`) → Server IP *(Public Website)*
- [x] Point `A` record `www` (`www.yourdomain.com`) → Server IP *(Public Website)*
- [x] Point `A` record `app` (`app.yourdomain.com`) → Server IP *(Flutter Web App)*
- [x] Point `A` record `api` (`api.yourdomain.com`) → Server IP *(Backend API & SignalR)*

---

## Step 2: Prepare the Server (Ubuntu 24.04 / Debian 12)
- [x] Install Docker & Docker Compose plugin (`curl -fsSL https://get.docker.com | sh` and `sudo usermod -aG docker $USER`)
- [x] Open firewall ports `22`, `80`, `443` (`sudo ufw allow 22,80,443/tcp && sudo ufw enable`)
- [x] Clone the repository to `/opt/vidyalaya`

---

## Step 3: Configure Secrets & Environment (`.env`)
- [x] Copy `infra/server/.env.example` to `infra/server/.env`
- [x] Set strong database passwords (`DB_POSTGRES_PASSWORD`, `DB_OWNER_PASSWORD`, `DB_APP_PASSWORD`, `DB_BYPASS_PASSWORD`)
- [x] Set `JWT_SIGNING_KEY`, `FEES_WEBHOOK_SECRET`, and `DATA_ENCRYPTION_KEY` (each `openssl rand -base64 32`)
- [x] Set `WEB_DOMAIN`, `API_DOMAIN`, `APP_DOMAIN`, `JWT_ISSUER`, and `JWT_AUDIENCE`
- [x] Configure `SuperAdmin__Email`, `SuperAdmin__Password`, `SuperAdmin__MasterPin`, and `SuperAdmin__Mobile`
- [x] Place Firebase service account JSON at `FIREBASE_SERVICE_ACCOUNT_FILE` (or `{}` placeholder if not using FCM yet)

---

## Step 4: Configure & Build Flutter Web (`app.yourdomain.com`)
- [x] Update `infra/server/docker-compose.server.yml` and `infra/server/Caddyfile` to serve `APP_DOMAIN` and allow its CORS origin
- [x] Add `apps/school_app/Dockerfile.web` so Docker builds and serves Flutter Web automatically with `API_BASE_URL=https://${API_DOMAIN}`

---

## Step 5: Start the Production Stack
- [ ] Run `docker compose -f infra/server/docker-compose.server.yml up -d --build`
- [ ] Confirm `postgres`, `migrate`, `api`, `worker`, `website`, and `caddy` are running/healthy

---

## Step 6: Build Mobile & Desktop Clients (Optional / As Needed)
- [ ] Build Android APK (`flutter build apk --release --dart-define=API_BASE_URL=https://api.yourdomain.com`)
- [ ] Build Windows Desktop (`flutter build windows --release --dart-define=API_BASE_URL=https://api.yourdomain.com`)

---

## Step 7: Verify & Enable Nightly Backups
- [ ] Verify `curl -fsS https://api.yourdomain.com/api/v1/health` returns `Healthy`
- [ ] Verify `https://yourdomain.com` (website) and `https://app.yourdomain.com` (Flutter Web) load over HTTPS
- [ ] Sign in as `SuperAdmin` at `/platform/schools` and onboard your first school
- [ ] Schedule nightly `infra/server/backup.sh` cron job (`0 2 * * *`)
