# Stop the Cosmos DB Emulator.
#
# Usage:
#   pwsh ./scripts/cosmos-down.ps1             # stop + remove container, keep data volume
#   pwsh ./scripts/cosmos-down.ps1 -Purge      # also remove the data volume

[CmdletBinding()]
param(
    [switch]$Purge
)

$ErrorActionPreference = "Stop"

$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$RepoRoot = Split-Path -Parent $ScriptDir
Set-Location $RepoRoot

# Engine-agnostic: prefer `docker compose`, fall back to `podman compose`.
$Compose = $null
if (Get-Command docker -ErrorAction SilentlyContinue) {
    if (docker compose version 2>$null) { $Compose = "docker compose" }
}
if (-not $Compose -and (Get-Command podman -ErrorAction SilentlyContinue)) {
    if (podman compose version 2>$null) { $Compose = "podman compose" }
}
if (-not $Compose) {
    Write-Error "Neither 'docker compose' nor 'podman compose' is available."
    exit 1
}

if ($Purge) {
    Write-Host "==> Stopping and removing container AND data volume."
    & $Compose down -v --remove-orphans
} else {
    Write-Host "==> Stopping and removing container (data volume retained)."
    & $Compose down --remove-orphans
}
