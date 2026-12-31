@echo off
title AeroGate VPN - Stop PC Helper
curl.exe -s -X POST --max-time 2 http://127.0.0.1:17890/api/shutdown >nul 2>nul
taskkill /F /IM xray.exe >nul 2>nul
echo [OK] Stopped AeroGate VPN PC Helper and Xray-core.
ping -n 3 127.0.0.1 >nul
exit /b 0
