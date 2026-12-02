@echo off
cd /d "%~dp0"
echo Starting NEXUS... (first run downloads packages, internet needed)
dotnet run --project NEXUS -c Release
if errorlevel 1 pause
