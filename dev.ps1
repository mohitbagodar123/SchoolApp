<#
.SYNOPSIS
  Developer environment automation script for Vidyalaya.
.DESCRIPTION
  Manages Docker dev containers, database setup, builds, and test runs.
.PARAMETER Action
  The action to perform: up, down, build, test, clean.
#>

[CmdletBinding()]
param(
  [Parameter(Position = 0)]
  [ValidateSet('up', 'down', 'build', 'test', 'clean', 'status')]
  [string]$Action = 'up'
)

$ErrorActionPreference = 'Stop'

switch ($Action) {
  'up' {
    Write-Host "Starting Vidyalaya local development stack (Postgres, Azurite, MailHog)..." -ForegroundColor Cyan
    docker compose up -d
    Write-Host "Local dev stack is running." -ForegroundColor Green
    Write-Host "- Postgres: localhost:5432 (User: postgres, DB: vidyalaya_dev)"
    Write-Host "- Azurite:  localhost:10000"
    Write-Host "- MailHog:  http://localhost:8025"
  }
  'down' {
    Write-Host "Stopping Vidyalaya local development stack..." -ForegroundColor Yellow
    docker compose down
    Write-Host "Stack stopped." -ForegroundColor Green
  }
  'build' {
    Write-Host "Building .NET Solution..." -ForegroundColor Cyan
    dotnet build Vidyalaya.sln
  }
  'test' {
    Write-Host "Running tests..." -ForegroundColor Cyan
    dotnet test Vidyalaya.sln --verbosity normal
  }
  'status' {
    docker compose ps
  }
  'clean' {
    Write-Host "Cleaning build artifacts..." -ForegroundColor Yellow
    Get-ChildItem -Path . -Include bin,obj -Recurse -Directory | Remove-Item -Recurse -Force
    Write-Host "Clean completed." -ForegroundColor Green
  }
}
