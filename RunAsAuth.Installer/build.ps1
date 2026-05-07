# RunAsAuth — Full Release Build Script
# Usage: .\build.ps1 [-CertThumbprint <thumb>] [-Version 1.0.0]
# Requires: .NET 8 SDK, NSIS (makensis on PATH), IntuneWinAppUtil.exe on PATH
param(
    [string]$Version = "1.0.0",
    [string]$CertThumbprint = "",       # Authenticode cert thumbprint (optional for dev builds)
    [string]$TimestampUrl = "http://timestamp.digicert.com"
)

$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $PSScriptRoot

function Publish-Project($project, $outputDir) {
    Write-Host "Publishing $project..." -ForegroundColor Cyan
    dotnet publish "$Root\$project\$project.csproj" `
        -c Release `
        -r win-x64 `
        --self-contained true `
        -o "$Root\$project\bin\Release\net8.0-windows\win-x64\publish"
    if ($LASTEXITCODE -ne 0) { throw "Publish failed for $project" }
}

function Sign-File($path) {
    if (-not $CertThumbprint) {
        Write-Warning "No cert thumbprint provided — skipping signing for $path (SmartScreen warning expected)"
        return
    }
    Write-Host "Signing $path..." -ForegroundColor Cyan
    signtool sign /fd SHA256 /sha1 $CertThumbprint /tr $TimestampUrl /td SHA256 $path
    if ($LASTEXITCODE -ne 0) { throw "Signing failed for $path" }
}

# 1. Publish all projects
Publish-Project "RunAsAuth.Service"
Publish-Project "RunAsAuth.AuthUI"
Publish-Project "RunAsAuth.AdminConsole"

# 2. Sign all executables
$binDirs = @(
    "$Root\RunAsAuth.Service\bin\Release\net8.0-windows\win-x64\publish",
    "$Root\RunAsAuth.AuthUI\bin\Release\net8.0-windows\win-x64\publish",
    "$Root\RunAsAuth.AdminConsole\bin\Release\net8.0-windows\win-x64\publish"
)
foreach ($dir in $binDirs) {
    Get-ChildItem $dir -Filter "*.exe" | ForEach-Object { Sign-File $_.FullName }
}

# 3. Build installer with NSIS
Write-Host "Building installer..." -ForegroundColor Cyan
Push-Location $PSScriptRoot
makensis installer.nsi
if ($LASTEXITCODE -ne 0) { throw "NSIS build failed" }
Pop-Location

# 4. Sign the installer
Sign-File "$PSScriptRoot\RunAsAuthSetup.exe"

# 5. Package with IntuneWinAppUtil
Write-Host "Packaging for Intune..." -ForegroundColor Cyan
$intuneOut = "$PSScriptRoot\IntunePackage"
New-Item -ItemType Directory -Force -Path $intuneOut | Out-Null

IntuneWinAppUtil.exe `
    -c $PSScriptRoot `
    -s RunAsAuthSetup.exe `
    -o $intuneOut `
    -q

if ($LASTEXITCODE -ne 0) { throw "IntuneWinAppUtil packaging failed" }

Write-Host ""
Write-Host "Build complete!" -ForegroundColor Green
Write-Host "  Installer: $PSScriptRoot\RunAsAuthSetup.exe"
Write-Host "  Intune pkg: $intuneOut\RunAsAuthSetup.intunewin"
Write-Host ""
Write-Host "Intune deployment settings:" -ForegroundColor Yellow
Write-Host "  Install:   RunAsAuthSetup.exe /S /TenantId=<TENANT_ID> /ClientId=<CLIENT_ID>"
Write-Host "  Uninstall: RunAsAuthSetup.exe /uninstall /S"
Write-Host "  Detection: File exists at C:\Program Files\RunAsAuth\RunAsAuthService.exe"
