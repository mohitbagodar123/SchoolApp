# Ubuntu VPS Deployment Plan

Status: planning document. Revisit and update when the server and domain details are available.

This plan is for deploying Vidyalaya on an Ubuntu server that will also host the separate Next.js website. The website and Vidyalaya backend are separate services. The website has its own domain; the API will use a public HTTPS hostname. Push notifications will use a new Firebase project. SMS is out of scope for the initial deployment.

## Intended server layout

```text
Internet
  └── Caddy (ports 80/443, TLS and hostname routing)
       ├── Website hostname -> Next.js website service
       └── API hostname     -> Vidyalaya ASP.NET Core API

Vidyalaya private services:
  ├── ASP.NET Core API
  ├── Background worker
  ├── PostgreSQL 16
  └── File storage (persistent; final implementation to be confirmed)
```

The Flutter clients, if deployed, are built separately and configured to call the HTTPS API hostname. This plan does not assume that the Flutter web client will be served. The `apps/web` Next.js project is treated as the separate website.

## Server and network

- Target Ubuntu 24.04 LTS. The existing deploy runbook recommends a minimum of 4 vCPU, 8 GB RAM, and 100 GB NVMe; 16 GB RAM is preferred.
- Use a static public IP and DNS records for the website and API hostnames.
- Install security updates, Docker Engine, and the Docker Compose plugin. Use SSH keys and a non-root deployment account.
- Permit inbound SSH, HTTP, and HTTPS only as needed. Do not expose PostgreSQL or MinIO publicly. Restrict the MinIO console to local or administrative access.
- Configure Caddy with a site block for each hostname. It should route the website hostname to Next.js and the API hostname to the backend. Caddy can obtain and renew HTTPS certificates when DNS and ports 80/443 are correctly configured.

## Repository items to resolve before first production deployment

The production Compose setup now includes the API, worker, PostgreSQL, schema migration runner, static Next.js website, and Caddy host routing. The remaining deployment work is:

1. Create the Firebase project and service account. Put its JSON file outside the repository and set `FIREBASE_SERVICE_ACCOUNT_FILE`; Compose mounts it read-only into the API and worker.
2. Copy `.env.example` to a server-only `.env`; set the purchased website and API domains, passwords, JWT keys, encryption key, fee webhook secret, and SuperAdmin bootstrap values.
3. The Compose migration runner applies the single `0001_initial_schema.sql` migration on a fresh database. It recognizes an existing Vidyalaya schema and records the baseline without replaying it. After the first deployment, future schema changes should be added as new incremental migrations.
4. Choose and configure an off-server backup destination. The included script keeps database and upload archives on the VPS only.
5. Build a release Flutter client with the API HTTPS hostname and Firebase project settings, then verify push delivery on physical devices.

## Deployment sequence

1. **Confirm inputs:** server IP/OS, website hostname, API hostname, SSH access, Firebase project/service account, and backup destination.
2. **Prepare Ubuntu:** patch the OS; configure SSH keys, deployment user, firewall, Docker and Compose; verify persistent disk capacity.
3. **Configure DNS and HTTPS:** point website and API DNS records at the server. Update Caddy host routing and confirm ports 80/443 are reachable.
4. **Prepare secrets:** create a production-only environment file with restrictive permissions. Generate unique database passwords and application secrets. Store Firebase credentials securely. Keep secrets and the data encryption key out of Git and out of ordinary logs.
5. **Initialize the database:** Compose initializes roles/RLS helpers and applies `0001_initial_schema.sql` using the migration owner. Verify schema, extensions, grants, and RLS before application traffic is enabled.
6. **Configure persistent file storage:** Compose mounts the shared `uploads_data` volume into API and worker. Verify upload, download, and deletion behavior.
7. **Build and launch services:** deploy PostgreSQL, the migration runner, API, worker, static Next.js website, and Caddy with Docker Compose. Keep application and database services on a private Compose network; publish only Caddy.
8. **Bootstrap the platform:** verify the SuperAdmin seed succeeded and confirm that the initial account can authenticate. Do not infer success only from containers being healthy.
9. **Verify production flows:** check API health over HTTPS, website routing, login, tenant isolation, push notification delivery, uploads, background jobs, and any separately distributed Flutter clients.
10. **Enable backups and monitoring:** schedule database and file backups, monitor failures and disk use, and perform a restore drill before production use.
11. **Document updates and rollback:** record the deployed Git revision/image, applied migrations, configuration changes, backup timestamp, and rollback procedure for every release.

## Database schema verification

`db/migrations/0001_initial_schema.sql` is the current initial schema for the first deployment. It was generated from the local PostgreSQL 16 database after applying all existing schema changes, then verified by applying it to a clean database. It includes the attendance events, fee counter, push notification, and RLS changes, with SMS/OTP tables and columns removed. Once deployed, preserve this baseline and add a new numbered migration for each later schema change.

## Backup and recovery plan

`infra/server/backup.sh` writes a PostgreSQL custom-format archive and a compressed archive of uploaded files under the deployment user's home directory on the same server. It does not make an off-server copy. It is not sufficient as the only production backup.

Recommended initial setup:

1. Schedule `infra/server/backup.sh` nightly and confirm both the database dump and upload archive are created and non-empty.
2. Choose an off-server backup destination. Encrypt backups before transfer or storage there, and restrict access to the backup account and keys.
3. Encrypt backups client-side and copy them off the VPS to an S3-compatible object-storage bucket or another independent server. Backblaze B2 is one candidate; compare its current pricing and access/retention features with alternatives when selecting a provider.
4. Use separate, limited backup credentials. Where available, configure immutability or object lock so a compromised VPS credential cannot immediately erase all historical backups.
5. Initial retention target: 14 daily, 8 weekly, and 12 monthly recovery points. Revisit this after measuring database and file growth and deciding recovery-point and recovery-time objectives.
6. Restore the database and upload archive together in a separate environment; verify schema, records, attachments, login, and tenant isolation.
7. Protect recovery material separately: backup encryption password, database credentials as needed for restore, Firebase credential, and especially the application data-encryption key. Losing the data-encryption key can make backed-up protected fields unusable.
8. Alert on backup job failure and storage capacity. Periodically check archive integrity and perform restore drills.

A backup stored only on the VPS or its attached disk helps with some operational mistakes but does not protect against loss of the VPS or its storage. Keep at least one encrypted copy outside the server. CISA guidance recommends encrypted backups and regular restore testing. PostgreSQL's documentation describes custom-format archives and `pg_restore` workflows.

## Decisions to fill in later

- Website domain and API hostname.
- Server provider, size, disk layout, and SSH access method.
- Parent PIN onboarding and reset process at each school.
- Firebase project ID and secure credential delivery method.
- Persistent upload-volume sizing and restore procedure.
- Off-server backup provider/bucket, account ownership, retention, and estimated monthly storage cost.
- Recovery objectives: acceptable amount of data loss (RPO) and time to restore (RTO).

## Related repository files

- `infra/server/docker-compose.server.yml`
- `infra/server/Caddyfile`
- `infra/server/.env.example`
- `infra/server/backup.sh`
- `docs/runbooks/deploy.md`
- `docs/runbooks/restore.md`
- `db/migrations/`
- `src/Host.Api/Program.cs`
- `src/Host.Api/Seeding/DatabaseInitializer.cs`
- `src/Modules/Messaging/Messaging.Infrastructure/Services/PushGateway.cs`
