#!/usr/bin/env bash
# ==============================================================================
# setup-pve-guest.sh
# Bootstrap script for a Debian 12 / Ubuntu 24.04 VM or LXC on Proxmox VE
# ==============================================================================
set -euo pipefail

echo "=========================================================="
echo " Starting Vidyalaya Host Setup for Proxmox VE Guest"
echo "=========================================================="

# 1. Update OS Packages
apt-get update && apt-get upgrade -y

# 2. Install QEMU Guest Agent (critical for Proxmox snapshot coordination & stats)
apt-get install -y qemu-guest-agent curl git ufw ca-certificates gnupg lsb-release
systemctl enable --now qemu-guest-agent || true

# 3. Install Docker CE & Docker Compose Plugin (Official Docker Repository)
install -m 0755 -d /etc/apt/keyrings
if [ ! -f /etc/apt/keyrings/docker.gpg ]; then
    curl -fsSL https://download.docker.com/linux/$(. /etc/os-release && echo "$ID")/gpg | gpg --dearmor -o /etc/apt/keyrings/docker.gpg
    chmod a+r /etc/apt/keyrings/docker.gpg
fi

echo \
  "deb [arch=$(dpkg --print-architecture) signed-by=/etc/apt/keyrings/docker.gpg] https://download.docker.com/linux/$(. /etc/os-release && echo "$ID") \
  $(. /etc/os-release && echo "$VERSION_CODENAME") stable" | tee /etc/apt/sources.list.d/docker.list > /dev/null

apt-get update
apt-get install -y docker-ce docker-ce-cli containerd.io docker-buildx-plugin docker-compose-plugin

systemctl enable --now docker

# 4. Configure Firewall (UFW)
ufw default deny incoming
ufw default allow outgoing
ufw allow 22/tcp comment 'SSH'
ufw allow 80/tcp comment 'HTTP Caddy'
ufw allow 443/tcp comment 'HTTPS Caddy'
ufw allow 9001/tcp comment 'MinIO Console LAN'
ufw --force enable

echo "=========================================================="
echo " Setup complete! Docker and QEMU Guest Agent installed."
echo " Next steps:"
echo " 1. cd /opt/vidyalaya/infra/server"
echo " 2. cp .env.example .env && nano .env"
echo " 3. docker compose -f docker-compose.server.yml up -d --build"
echo "=========================================================="
