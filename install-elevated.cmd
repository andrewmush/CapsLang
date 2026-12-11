@echo off
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0install-elevated.ps1"
if %errorlevel% neq 0 (
    echo.
    echo Installation failed. Make sure to run this file as Administrator.
)
pause
