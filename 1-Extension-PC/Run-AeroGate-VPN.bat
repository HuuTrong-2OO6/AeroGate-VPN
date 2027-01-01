@echo off
title AeroGate VPN - Extension Helper
cd /d "%~dp0"

REM Optional silent CLI flag: Run-AeroGate-VPN.bat --stop
if /I "%~1"=="--stop" goto :do_stop

REM 1. Check if Helper is already running (and auto-restart if the folder was moved)
curl.exe -s --max-time 1 http://127.0.0.1:17890/api/status | findstr /C:"\"ok\":true" >nul 2>nul
if %errorlevel%==0 (
    powershell -NoProfile -ExecutionPolicy Bypass -Command "try { $st = Invoke-RestMethod 'http://127.0.0.1:17890/api/status' -TimeoutSec 2; $cur = (Resolve-Path '%~dp0core').Path.TrimEnd('\').ToLower(); $run = ([string]$st.baseDir).TrimEnd('\').ToLower(); if ($run -eq $cur -and (Test-Path (Join-Path $cur 'bin\xray.exe'))) { exit 0 } else { exit 2 } } catch { exit 2 }"
    if errorlevel 2 (
        echo [Info] Folder location changed - restarting AeroGate VPN Helper from this folder...
        curl.exe -s -X POST --max-time 2 http://127.0.0.1:17890/api/shutdown >nul 2>nul
        taskkill /F /IM xray.exe >nul 2>nul
        ping -n 2 127.0.0.1 >nul
        goto :start_fresh
    )
    echo ========================================================
    echo   [RUNNING] AeroGate VPN Helper is already active!
    echo   API: http://127.0.0.1:17890  ^(Xray-core^)
    echo ========================================================
    echo.
    if /I "%~1"=="--start" exit /b 0
    set "choice="
    set /p "choice=Press [S] + Enter to STOP Helper, or just Enter to keep running: "
    if /I "%choice%"=="S" goto :do_stop
    echo Keeping AeroGate VPN Helper running in the background.
    ping -n 2 127.0.0.1 >nul
    exit /b 0
)

:start_fresh

REM 2. Locate Node.js
set "NODE_EXE="
where node.exe >nul 2>nul
if %errorlevel%==0 (
    for /f "delims=" %%N in ('where node.exe') do (
        if not defined NODE_EXE set "NODE_EXE=%%N"
    )
)
if not defined NODE_EXE if exist "C:\App\nodde.js\node.exe" set "NODE_EXE=C:\App\nodde.js\node.exe"
if not defined NODE_EXE if exist "%ProgramFiles%\nodejs\node.exe" set "NODE_EXE=%ProgramFiles%\nodejs\node.exe"
if not defined NODE_EXE if exist "%ProgramFiles(x86)%\nodejs\node.exe" set "NODE_EXE=%ProgramFiles(x86)%\nodejs\node.exe"

if not defined NODE_EXE (
    echo [Error] Node.js 18+ is required to run the AeroGate VPN Extension Helper.
    echo Download and install Node.js LTS from: https://nodejs.org/
    pause
    exit /b 1
)

REM 3. Auto-download official Xray-core binary if missing (e.g. fresh git clone)
if not exist "%~dp0core\bin\xray.exe" (
    echo [Setup] First run detected - downloading official Xray-core v26.12.31...
    if not exist "%~dp0core\bin" mkdir "%~dp0core\bin"
    curl.exe -fL --retry 3 -o "%TEMP%\Xray-windows-64.zip" "https://github.com/XTLS/Xray-core/releases/download/v26.12.31/Xray-windows-64.zip"
    if errorlevel 1 (
        echo [Error] Failed to download Xray-core. Check your internet connection and try again.
        pause
        exit /b 1
    )
    powershell -NoProfile -ExecutionPolicy Bypass -Command "Expand-Archive -Path '%TEMP%\Xray-windows-64.zip' -DestinationPath '%~dp0core\bin' -Force; Remove-Item '%TEMP%\Xray-windows-64.zip' -Force -ErrorAction SilentlyContinue"
    del /q "%~dp0core\bin\xray_no_window.*" >nul 2>nul
)

REM 4. Start Helper silently in the background (no console window left open)
echo Starting AeroGate VPN Helper ^(Xray-core^) in the background...
powershell -NoProfile -ExecutionPolicy Bypass -Command "Start-Process -FilePath '%NODE_EXE%' -ArgumentList 'server.mjs' -WorkingDirectory '%~dp0core' -WindowStyle Hidden"

set /a tries=0
:wait_loop
set /a tries+=1
ping -n 2 127.0.0.1 >nul
curl.exe -s --max-time 1 http://127.0.0.1:17890/api/status | findstr /C:"\"ok\":true" >nul 2>nul
if %errorlevel%==0 goto :ready
if %tries% lss 8 goto :wait_loop

echo [Error] AeroGate VPN Helper failed to start. Make sure port 17890 is free and Node.js 18+ is installed.
pause
exit /b 1

:ready
echo.
echo [OK] AeroGate VPN is READY! ^(Xray-core on 127.0.0.1:17890^)
echo Open the AeroGate VPN extension in Chrome or Edge to connect.
echo ^(Double-click Run-AeroGate-VPN.bat again anytime to stop it.^)
ping -n 3 127.0.0.1 >nul
exit /b 0

:do_stop
curl.exe -s -X POST --max-time 2 http://127.0.0.1:17890/api/shutdown >nul 2>nul
taskkill /F /IM xray.exe >nul 2>nul
echo [OK] AeroGate VPN Helper stopped.
ping -n 2 127.0.0.1 >nul
exit /b 0
