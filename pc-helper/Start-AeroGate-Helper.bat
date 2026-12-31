@echo off
title AeroGate VPN PC Helper (Xray-core)
cd /d "%~dp0"

set "NODE_EXE=node"
where node >nul 2>nul
if errorlevel 1 (
    if exist "C:\App\nodde.js\node.exe" (
        set "NODE_EXE=C:\App\nodde.js\node.exe"
    ) else if exist "%ProgramFiles%\nodejs\node.exe" (
        set "NODE_EXE=%ProgramFiles%\nodejs\node.exe"
    ) else (
        echo [Loi] Khong tim thay Node.js. Vui long cai Node.js 18+!
        pause
        exit /b 1
    )
)

echo ========================================================
echo   AeroGate VPN v2.0 - Windows Xray-core Helper
echo   API: http://127.0.0.1:17890
echo   SOCKS5: 127.0.0.1:10808  ^|  HTTP: 127.0.0.1:10809
echo ========================================================
echo.
"%NODE_EXE%" server.mjs
pause
