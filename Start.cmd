@echo off
cd /d "%~dp0"
where dotnet >nul 2>&1
if errorlevel 1 (
 echo Install the .NET 8 SDK and restart this file.
 pause
 exit /b 1
)
dotnet dev-certs https --trust
if errorlevel 1 goto failed
dotnet build TechZone.csproj
if errorlevel 1 goto failed
start "" powershell.exe -NoProfile -Command "for($i=0;$i -lt 90;$i++){try{if((Invoke-WebRequest 'https://localhost:7284' -UseBasicParsing -TimeoutSec 2).StatusCode -eq 200){Start-Process 'https://localhost:7284'; break}}catch{}; Start-Sleep 1}"
dotnet run --project TechZone.csproj --no-build --launch-profile TechZone
:failed
pause
