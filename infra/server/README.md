# Vidyalaya Local Server Deployment Guide

This directory contains the production stack for running Vidyalaya on an on-premise local server or private Linux host using Docker Compose.

---

## Architecture on the Server

```text
[ Browser / Windows App / Android Phone ]
                 │
                 ▼
          Port 80 / 443 (HTTP/HTTPS)
                 │
           ┌─────┴─────┐
           │   Caddy   │ (Reverse Proxy & TLS)
           └─────┬─────┘
                 │
      ┌──────────┴──────────┐
      │                     │
      ▼                     ▼
┌───────────┐         ┌───────────┐
│ Host.Api  │         │Host.Worker│ (Hangfire Background Jobs)
└─────┬─────┘         └─────┬─────┘
      │                     │
      └──────────┬──────────┘
                 │
        ┌────────┴────────┐
        ▼                 ▼
 ┌─────────────┐   ┌─────────────┐
 │ PostgreSQL  │   │    MinIO    │
 │ (Data + RLS)│   │(PDFs/Photos)│
 └─────────────┘   └─────────────┘
```

---

## 1. Quick Start on the Server

1. **Clone the repository onto your server**:
   ```bash
   git clone <repo-url> /opt/vidyalaya
   cd /opt/vidyalaya/infra/server
   ```

2. **Create your environment configuration**:
   ```bash
   cp .env.example .env
   # Edit .env with your desired database passwords and JWT signing key
   nano .env
   ```

3. **Start the stack**:
   ```bash
   docker compose -f docker-compose.server.yml up -d --build
   ```

4. **Verify Health**:
   ```bash
   curl http://localhost/api/v1/health
   # Response: {"status":"Healthy","timestamp":"..."}
   ```

---

## 2. Daily Automated Backups

To set up automatic daily backups at 02:00 AM, add this entry to crontab:
```bash
crontab -e
```
Add:
```cron
0 2 * * * /opt/vidyalaya/infra/server/backup.sh >> /var/log/vidyalaya-backup.log 2>&1
```
Backups are compressed and stored in `~/vidyalaya-backups` with a rolling 30-day retention.
