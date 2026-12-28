@echo off
rem Builds the game and runs it, then prints the address to open on your phone.
cd /d "%~dp0"
where dotnet >nul 2>nul || (echo The .NET 10 SDK is missing. Get it from https://dotnet.microsoft.com/download/dotnet/10.0 & exit /b 1)
where npm >nul 2>nul || (echo Node.js 22 or newer is missing. Get it from https://nodejs.org & exit /b 1)
echo Building the game. The first time takes a minute or two.
if not exist web\node_modules (
  call npm --prefix web ci --no-audit --no-fund --loglevel=error || exit /b 1
)
call npm --prefix web run build --silent -- --logLevel warn || exit /b 1
dotnet run --project src/Game.Api -c Release -v quiet -- --webroot web/dist %*
