# Vidyalaya Proxmox VE Deployment Guide

This guide walks through creating and running the Vidyalaya platform on a **Proxmox Virtual Environment (PVE)** server.

---

## 1. Recommended Proxmox Virtual Machine (VM) Specs

In Proxmox VE Web UI:
1. Click **Create VM**:
   - **General**: VM ID (e.g. `150`), Name: `vidyalaya-server`. Start at boot: Checked.
   - **OS**: Linux kernel 6.x / 2.6, ISO: **Debian 12 (Bookworm)** or **Ubuntu 24.04 LTS Server**.
   - **System**:
     - Qemu Agent: **Enabled** (Important for clean backups).
     - SCSI Controller: **VirtIO SCSI Single**.
   - **Disks**:
     - Bus/Device: **SCSI**.
     - Storage: Your ZFS or LVM-thin pool (`local-zfs`).
     - Disk size: **60 GB to 100 GB**.
     - Discard (TRIM): **Checked** (Prevents disk bloat on thin pools).
   - **CPU**:
     - Cores: **4 cores**.
     - Type: **host** (Passes through native hardware AES-NI instructions for faster encryption and JWT verification).
   - **Memory**:
     - Memory: **6144 MB (6 GB)** to **8192 MB (8 GB)**.
     - Ballooning: Enabled (Min: 4096 MB).
   - **Network**:
     - Bridge: `vmbr0`.
     - Model: **VirtIO (paravirtualized)**.

---

## 2. Setting Up the VM

Once the OS is installed and you SSH into the VM:

1. **Run the bootstrap script**:
   ```bash
   curl -fsSL https://raw.githubusercontent.com/your-repo/vidyalaya/main/infra/proxmox/setup-pve-guest.sh | sudo bash
   ```
   *(Or copy `infra/proxmox/setup-pve-guest.sh` to the machine and run `chmod +x setup-pve-guest.sh && ./setup-pve-guest.sh`)*

2. **Clone the repository**:
   ```bash
   git clone <repo-url> /opt/vidyalaya
   cd /opt/vidyalaya/infra/server
   ```

3. **Configure Environment Secrets**:
   ```bash
   cp .env.example .env
   nano .env
   ```

4. **Launch the Stack**:
   ```bash
   docker compose -f docker-compose.server.yml up -d --build
   ```

---

## 3. Automated Proxmox Backups (Disaster Recovery)

Configure native Proxmox backup for the VM:
1. In Proxmox VE, navigate to **Datacenter** -> **Backup** -> **Add**.
2. **Selection Mode**: Selected VMs (Choose VM `150 - vidyalaya-server`).
3. **Schedule**: Daily at `03:00` AM.
4. **Mode**: `Snapshot` (Zero downtime, freezes filesystem briefly via QEMU Guest Agent).
5. **Compression**: `ZSTD` (Fast and high compression).
6. **Retention**: Keep last 7 daily, 4 weekly.

This provides full VM recovery in under 3 minutes if hardware fails.

---

## 4. External Parent Access Options

- **Option A: Cloudflare Tunnel (Recommended for Schools)**:
  - Install `cloudflared` on the guest VM.
  - Exposes the Caddy reverse proxy to your public domain (e.g. `parent.myschool.edu.in`) with zero router port forwarding and automated DDoS protection.
- **Option B: Router Port Forwarding**:
  - Forward WAN Port 80 & 443 to the VM's static IP. Caddy automatically requests Let's Encrypt certificates.

---

## 5. Future Cloud Migration Path

When ready to scale to the cloud:
1. The entire platform runs in standard OCI containers (`vidyalaya-app`, `postgres:16`, `minio`).
2. Migration is as simple as running `pg_dump` on Proxmox, transferring the database dump to AWS/Azure/GCP, and running `docker compose up` on the cloud host.
3. Zero application code or database schema changes are required.
