<#
.SYNOPSIS
  Downloads the exact official native Xray-core binaries required to build & run AeroGate VPN v2.0:
  - 2dust/AndroidLibXrayLite (libv2ray.aar v26.12.31)
  - hev-socks5-tunnel.aar (v2.21.0)
  - XTLS/Xray-core Windows amd64 (xray.exe v26.12.31)
#>
$ErrorActionPreference = 'Stop'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$root = Split-Path -Parent $MyInvocation.MyCommand.Path

$androidLibs = Join-Path $root 'android\app\libs'
$pcBin = Join-Path $root 'pc-helper\bin'
New-Item -ItemType Directory -Force -Path $androidLibs, $pcBin | Out-Null

Write-Host '[1/3] Downloading AndroidLibXrayLite (libv2ray.aar v26.12.31)...' -ForegroundColor Cyan
& curl.exe -fL --retry 3 -o (Join-Path $androidLibs 'libv2ray.aar') 'https://github.com/2dust/AndroidLibXrayLite/releases/download/v26.12.31/libv2ray.aar'
if ($LASTEXITCODE -ne 0) { throw 'Failed to download libv2ray.aar' }

Write-Host '[2/3] Downloading hev-socks5-tunnel.aar (v2.21.0)...' -ForegroundColor Cyan
& curl.exe -fL --retry 3 -o (Join-Path $androidLibs 'hev-socks5-tunnel.aar') 'https://github.com/heiher/hev-socks5-tunnel/releases/download/2.21.0/hev-socks5-tunnel.aar'
if ($LASTEXITCODE -ne 0) { throw 'Failed to download hev-socks5-tunnel.aar' }

Write-Host '[3/3] Downloading XTLS/Xray-core Windows 64-bit (v26.12.31)...' -ForegroundColor Cyan
$zipPath = Join-Path $env:TEMP 'Xray-windows-64.zip'
& curl.exe -fL --retry 3 -o $zipPath 'https://github.com/XTLS/Xray-core/releases/download/v26.12.31/Xray-windows-64.zip'
if ($LASTEXITCODE -ne 0) { throw 'Failed to download Xray-windows-64.zip' }
Expand-Archive -Path $zipPath -DestinationPath $pcBin -Force
Remove-Item -Path $zipPath -Force -ErrorAction SilentlyContinue

Write-Host 'Done! All Xray-core native binaries are ready.' -ForegroundColor Green
