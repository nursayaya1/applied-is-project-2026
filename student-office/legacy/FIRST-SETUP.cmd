@echo off
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build.ps1
if errorlevel 1 goto failed
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\check-connection.ps1
if errorlevel 1 goto failed
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\migrate.ps1 -Backup
if errorlevel 1 goto failed
echo Ready. Open START-WEB.cmd or START-DESKTOP.cmd.
pause
exit /b 0
:failed
echo Setup failed. Read the error above.
pause
exit /b 1
