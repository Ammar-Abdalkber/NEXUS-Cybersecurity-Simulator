@echo off
cd /d "%~dp0"
echo ============================================
echo   Building NEXUS as a normal Windows app
echo   (first time needs internet, takes 1-3 min)
echo ============================================
dotnet publish NEXUS\NEXUS.csproj -c Release -r win-x64 --self-contained true -o "%~dp0NEXUS_App"
if errorlevel 1 (
  echo.
  echo BUILD FAILED. Copy the error text above and send it.
  pause
  exit /b 1
)
echo.
echo DONE. Double-click NEXUS.exe inside the NEXUS_App folder.
echo You can copy the whole NEXUS_App folder to any Windows PC. No .NET needed.
explorer "%~dp0NEXUS_App"
pause
