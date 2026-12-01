@echo off
chcp 65001 >nul
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0SETUP_MONGODB.ps1"
if errorlevel 1 echo Configuration failed - see error above.
pause
