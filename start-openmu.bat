@echo off
setlocal
title OpenMU Server
cd /d "%~dp0out\Server" || (
  echo [ERROR] "%~dp0out\Server" was not found. Run publish-openmu.bat first.
  pause
  exit /b 1
)
if not exist "MUnique.OpenMU.Startup.dll" (
  echo [ERROR] OpenMU startup DLL not found. Run publish-openmu.bat first.
  pause
  exit /b 1
)
if not defined DB_ADMIN_USER (
  echo [ERROR] DB_ADMIN_USER is not configured.
  echo Set the permanent Windows environment variables, then open a new window.
  pause
  exit /b 1
)
if not defined DB_ADMIN_PW (
  echo [ERROR] DB_ADMIN_PW is not configured.
  echo Set the permanent Windows environment variables, then open a new window.
  pause
  exit /b 1
)
echo ========================================
echo           Starting OpenMU
echo ========================================
echo.
dotnet MUnique.OpenMU.Startup.dll -autostart
echo.
echo [INFO] OpenMU has stopped. Exit code: %errorlevel%
pause
endlocal
