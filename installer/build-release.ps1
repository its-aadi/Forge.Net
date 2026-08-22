@echo off
setlocal
cd /d "%~dp0.."

echo Building Forge.NET Release artifacts...
dotnet test --configuration Release || exit /b 1
dotnet publish src/Forge.Net.App/Forge.Net.App.csproj --configuration Release -r win-x64 --self-contained false -o artifacts/app || exit /b 1
dotnet pack src/Forge.Net.Cli/Forge.Net.Cli.csproj --configuration Release --output artifacts/cli || exit /b 1

if exist "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" (
  "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" installer\forge-setup.iss
) else (
  echo Inno Setup not found. Skipping installer compile.
)

echo Done. App: artifacts\app  CLI package: artifacts\cli
