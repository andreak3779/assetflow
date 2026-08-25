# Bring up the Cosmos DB Emulator and wait for the readiness probe.
# Reference: https://learn.microsoft.com/en-us/azure/cosmos-db/emulator-linux
#
# Usage:
#   pwsh ./scripts/cosmos-up.ps1                # start (or restart if already running)
#   pwsh ./scripts/cosmos-up.ps1 -Recreate      # destroy the data volume first

[CmdletBinding()]
param(
    [switch]$Recreate,
    [int]$ReadyTimeoutSeconds = 300,
    [string]$ReadyUrl = "http://localhost:8080/ready"
)

$ErrorActionPreference = "Stop"

$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$RepoRoot = Split-Path -Parent $ScriptDir
Set-Location $RepoRoot

$hasDocker = [bool](Get-Command docker -ErrorAction SilentlyContinue)
$hasPodman = [bool](Get-Command podman -ErrorAction SilentlyContinue)
if (-not $hasDocker -and -not $hasPodman) {
    Write-Error "Neither docker nor podman is installed or on PATH."
    exit 1
}

# Engine-agnostic: prefer `docker compose`, fall back to `podman compose` (Podman Desktop's
# bundled Compose engine, enabled via Settings -> Resources -> Compose -> Setup).
$Compose = $null
if ($hasDocker -and (docker compose version 2>$null)) {
    $Compose = "docker compose"
} elseif ($hasPodman -and (podman compose version 2>$null)) {
    $Compose = "podman compose"
} else {
    Write-Error "Neither 'docker compose' nor 'podman compose' is available."
    exit 1
}

if ($Recreate) {
    Write-Host "==> Recreating: stopping and removing the data volume."
    & $Compose down -v --remove-orphans
}

Write-Host "==> Starting Cosmos DB Emulator (image: mcr.microsoft.com/cosmosdb/linux/azure-cosmos-emulator:vnext-latest) via '$Compose'."
& $Compose up -d cosmos

Write-Host "==> Waiting for readiness at $ReadyUrl (timeout ${ReadyTimeoutSeconds}s)."

$start = Get-Date
$attempt = 0
while ($true) {
    $attempt++
    # -SkipCertificateCheck because the readiness endpoint is served over HTTPS with a self-signed cert.
    try {
        $response = Invoke-WebRequest -Uri $ReadyUrl -UseBasicParsing -SkipCertificateCheck -TimeoutSec 5
        $code = [int]$response.StatusCode
    } catch {
        $code = 0
    }

    if ($code -eq 200) {
        $elapsed = (Get-Date) - $start
        Write-Host "==> Ready after $($elapsed.TotalSeconds.ToString('0'))s (attempt $attempt)."
        Write-Host "    SQL API gateway : https://localhost:8081/"
        Write-Host "    Data Explorer   : http://localhost:1234/"
        Write-Host "    Health probe    : $ReadyUrl"
        Write-Host "    Well-known key  : C2y6yDjf5/R+ob0N8A7Cgv30VRDJIWEHLM+4QDU5DE2nQ9nDuVTqobD4b8mGGyPMbIZnqyMsEcaGQy67XIw/Jw=="
        exit 0
    }

    $elapsed = (Get-Date) - $start
    if ($elapsed.TotalSeconds -ge $ReadyTimeoutSeconds) {
        Write-Error "Emulator did not become ready within ${ReadyTimeoutSeconds}s. Last code: $code. Inspect with: docker logs assetflow-cosmos (or: podman logs assetflow-cosmos)"
        exit 1
    }

    Start-Sleep -Seconds 2
}
