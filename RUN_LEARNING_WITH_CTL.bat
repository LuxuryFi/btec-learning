@echo off
chcp 65001 >nul
setlocal
cd /d "%~dp0DigitalAccessibilityResearch1"
where dotnet >nul 2>&1
if errorlevel 1 (
  echo [ERROR] .NET SDK is not installed. Install the .NET 10 SDK from https://dotnet.microsoft.com/download/dotnet/10.0
  pause
  exit /b 1
)
dotnet --list-sdks | findstr /R "^10\." >nul
if errorlevel 1 (
  echo [ERROR] .NET 10 SDK is required.
  pause
  exit /b 1
)
echo [1/3] Restoring NuGet packages...
dotnet restore
if errorlevel 1 goto fail
echo [2/3] Building project...
dotnet build --no-restore
if errorlevel 1 goto fail
echo [3/3] Starting Learning with CTL at http://localhost:5253
echo Register a regular User account at /Account/Register
dotnet run --no-build --launch-profile http
if errorlevel 1 goto fail
exit /b 0
:fail
echo.
echo [ERROR] The previous step failed. Copy the FIRST error shown above.
pause
exit /b 1
