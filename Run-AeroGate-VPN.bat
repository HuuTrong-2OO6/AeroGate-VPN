@echo off
title AeroGate VPN - Start PC Helper
cd /d "%~dp0"

REM Check if Helper is already running
curl.exe -s --max-time 1 http://127.0.0.1:17890/api/status | findstr /C:"\"ok\":true" >nul 2>nul
if %errorlevel%==0 (
    echo [OK] AeroGate VPN PC Helper is already running at http://127.0.0.1:17890
    echo Open the AeroGate VPN extension in Chrome or Edge to connect!
    ping -n 3 127.0.0.1 >nul
    exit /b 0
)

REM Auto-download Xray-core binaries if missing (e.g. fresh git clone)
if not exist "%~dp0pc-helper\bin\xray.exe" (
    echo [Info] xray.exe not found, downloading official Xray-core binaries...
    powershell -ExecutionPolicy Bypass -File "%~dp0setup-cores.ps1"
    if errorlevel 1 (
        echo [Error] Failed to download Xray-core. Check your network and try again!
        pause
        exit /b 1
    )
)

echo Starting AeroGate VPN PC Helper in the background...
start "" wscript.exe "%~dp0pc-helper\Start-AeroGate-Background.vbs"

set /a tries=0
:wait_loop
set /a tries+=1
ping -n 2 127.0.0.1 >nul
curl.exe -s --max-time 1 http://127.0.0.1:17890/api/status | findstr /C:"\"ok\":true" >nul 2>nul
if %errorlevel%==0 goto :ready
if %tries% lss 8 goto :wait_loop

echo [Error] Could not start PC Helper. Check Node.js or run pc-helper\Start-AeroGate-Helper.bat to inspect logs.
pause
exit /b 1

:ready
echo [OK] AeroGate VPN is ready! (Xray-core 127.0.0.1:17890)
echo Open the AeroGate VPN extension in Chrome or Edge to connect.
ping -n 3 127.0.0.1 >nul
exit /b 0
