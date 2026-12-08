<#
.SYNOPSIS
    Starts Vidyalaya (Postgres, Host.Api, Flutter Web) and exposes both API and Web via Cloudflare Quick Tunnels.
.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\scripts\start-demo.ps1
#>

$ErrorActionPreference = "Stop"
$RepoRoot = Split-Path -Parent $PSScriptRoot
$LogDir = Join-Path $RepoRoot ".demo-logs"
New-Item -ItemType Directory -Force -Path $LogDir | Out-Null

$StartedProcs = @()

function Stop-DemoProcesses {
    Write-Host "`nStopping demo processes..." -ForegroundColor Yellow
    foreach ($p in $StartedProcs) {
        if ($p -and -not $p.HasExited) {
            try { Stop-Process -Id $p.Id -Force -ErrorAction SilentlyContinue } catch {}
        }
    }
    Write-Host "Cleanup complete." -ForegroundColor Green
}

function Wait-ForTunnelUrl {
    param(
        [string]$LogPath,
        [int]$TimeoutSeconds = 30
    )
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        if (Test-Path $LogPath) {
            $content = Get-Content $LogPath -Raw -ErrorAction SilentlyContinue
            $urlMatches = [regex]::Matches($content, 'https://[a-z0-9-]+\.trycloudflare\.com')
            if ($urlMatches.Count -gt 0) {
                $url = $urlMatches[$urlMatches.Count - 1].Value
                $hostName = ([System.Uri]$url).Host
                for ($r = 0; $r -lt 10; $r++) {
                    try {
                        [System.Net.Dns]::GetHostAddresses($hostName) | Out-Null
                        return $url
                    } catch {
                        Start-Sleep -Seconds 1
                    }
                }
                return $url
            }
        }
        Start-Sleep -Milliseconds 500
    }
    throw "Timed out waiting for Cloudflare Tunnel URL in $LogPath"
}

function Test-PortListening {
    param([int]$Port)
    $hits = netstat -ano | Select-String ":$Port\s+.*LISTENING"
    return ($null -ne $hits -and $hits.Count -gt 0)
}

try {
    Set-Location $RepoRoot

    # 0. Pre-flight checks
    if (-not (Get-Command cloudflared -ErrorAction SilentlyContinue)) {
        throw "cloudflared is not installed. Run: winget install Cloudflare.cloudflared"
    }
    if (-not (Get-Command npx.cmd -ErrorAction SilentlyContinue)) {
        throw "Node.js (npx.cmd) is required to serve Flutter Web on port 8080."
    }

    # 1. Start Docker Postgres / Infra
    Write-Host "[1/6] Starting Docker services..." -ForegroundColor Cyan
    $pgStatus = docker ps --filter "name=vidyalaya-postgres" --format "{{.Status}}" 2>$null
    if ($pgStatus -match "^Up") {
        Write-Host "      vidyalaya-postgres is already running." -ForegroundColor Green
    } else {
        docker compose up -d
        if ($LASTEXITCODE -ne 0) {
            throw "docker compose up -d failed. If you see 'mkdir /run/desktop/mnt/host/c: file exists', restart Docker Desktop from the system tray and try again."
        }
    }

    # 2. Ensure Host.Api is running on port 5000
    if (Test-PortListening -Port 5000) {
        Write-Host "[2/6] Host.Api is already running on port 5000." -ForegroundColor Green
    } else {
        Write-Host "[2/6] Starting Host.Api on port 5000..." -ForegroundColor Cyan
        $apiOut = Join-Path $LogDir "api.stdout.log"
        $apiErr = Join-Path $LogDir "api.stderr.log"
        $env:ASPNETCORE_ENVIRONMENT = "Development"
        $env:ASPNETCORE_URLS = "http://localhost:5000"
        $apiProc = Start-Process -FilePath "dotnet" `
            -ArgumentList "run --project src/Host.Api/Host.Api.csproj --no-launch-profile" `
            -WorkingDirectory $RepoRoot `
            -RedirectStandardOutput $apiOut `
            -RedirectStandardError $apiErr `
            -PassThru -WindowStyle Hidden
        $StartedProcs += $apiProc

        $deadline = (Get-Date).AddSeconds(60)
        while (-not (Test-PortListening -Port 5000)) {
            if ((Get-Date) -gt $deadline) { throw "Host.Api failed to listen on port 5000. Check $apiErr" }
            Start-Sleep -Seconds 1
        }
        Write-Host "      Host.Api is listening on port 5000." -ForegroundColor Green
    }

    $RunId = Get-Date -Format "yyyyMMdd-HHmmss"

    # 3. Start Cloudflare Tunnel for API (:5000)
    Write-Host "[3/6] Starting Cloudflare Tunnel for API (:5000)..." -ForegroundColor Cyan
    $apiTunnelLog = Join-Path $LogDir "tunnel-api-$RunId.log"
    $apiTunnelProc = Start-Process -FilePath "cloudflared" `
        -ArgumentList "tunnel --url http://localhost:5000 --logfile `"$apiTunnelLog`"" `
        -PassThru -WindowStyle Hidden
    $StartedProcs += $apiTunnelProc
    $apiUrl = Wait-ForTunnelUrl -LogPath $apiTunnelLog
    Write-Host "      API Tunnel: $apiUrl" -ForegroundColor Green

    # 4. Build Flutter Web pointing to API Tunnel URL
    Write-Host "[4/6] Building Flutter Web with API_BASE_URL=$apiUrl ..." -ForegroundColor Cyan
    Push-Location (Join-Path $RepoRoot "apps\school_app")
    try {
        flutter build web --dart-define="API_BASE_URL=$apiUrl"
        if ($LASTEXITCODE -ne 0) { throw "flutter build web failed." }
    } finally {
        Pop-Location
    }

    # 5. Serve Flutter Web on port 8080
    if (Test-PortListening -Port 8080) {
        Write-Host "[5/6] Port 8080 is already in use; assuming web server is running." -ForegroundColor Yellow
    } else {
        Write-Host "[5/6] Serving Flutter Web on port 8080..." -ForegroundColor Cyan
        $webOut = Join-Path $LogDir "web-server.log"
        $webErr = Join-Path $LogDir "web-server.err.log"
        $webProc = Start-Process -FilePath "npx.cmd" `
            -ArgumentList "--yes serve apps/school_app/build/web -l 8080 -s" `
            -WorkingDirectory $RepoRoot `
            -RedirectStandardOutput $webOut `
            -RedirectStandardError $webErr `
            -PassThru -WindowStyle Hidden
        $StartedProcs += $webProc
        Start-Sleep -Seconds 2
    }

    # 6. Start Cloudflare Tunnel for Web (:8080)
    Write-Host "[6/6] Starting Cloudflare Tunnel for Web (:8080)..." -ForegroundColor Cyan
    $webTunnelLog = Join-Path $LogDir "tunnel-web-$RunId.log"
    $webTunnelProc = Start-Process -FilePath "cloudflared" `
        -ArgumentList "tunnel --url http://localhost:8080 --logfile `"$webTunnelLog`"" `
        -PassThru -WindowStyle Hidden
    $StartedProcs += $webTunnelProc
    $webUrl = Wait-ForTunnelUrl -LogPath $webTunnelLog

    Write-Host ""
    Write-Host "=================================================================" -ForegroundColor Green
    Write-Host "  VIDYALAYA LIVE DEMO IS READY" -ForegroundColor Green
    Write-Host "=================================================================" -ForegroundColor Green
    Write-Host "  Shareable App URL : $webUrl" -ForegroundColor White
    Write-Host "  API Tunnel URL    : $apiUrl" -ForegroundColor Gray
    Write-Host "  Principal Login   : principal@dpsbokaro.com / Vidyalaya@2026" -ForegroundColor Gray
    Write-Host "  Teacher Login     : sunita.sharma@dpsbokaro.com / Teacher@2026" -ForegroundColor Gray
    Write-Host "  Parent OTP Mobile : 8789484610 (OTP printed in API log)" -ForegroundColor Gray
    Write-Host "  API Logs          : $LogDir\api.stdout.log" -ForegroundColor Gray
    Write-Host "=================================================================" -ForegroundColor Green
    Write-Host ""
    Read-Host "Press ENTER (or Ctrl+C) to stop the demo tunnels and servers"
}
finally {
    Stop-DemoProcesses
}
