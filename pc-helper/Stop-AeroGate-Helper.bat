@echo off
curl -s -X POST http://127.0.0.1:17890/api/shutdown >nul 2>nul
taskkill /F /IM xray.exe >nul 2>nul
echo Da dung AeroGate VPN PC Helper.
timeout /t 2 >nul
