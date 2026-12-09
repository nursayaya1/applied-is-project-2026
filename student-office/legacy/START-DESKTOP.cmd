@echo off
cd /d "%~dp0"
if not exist bin\StudentOffice.exe powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build.ps1
start "Qadam" bin\StudentOffice.exe
