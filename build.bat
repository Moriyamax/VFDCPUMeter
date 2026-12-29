@echo off
setlocal
set "ROOT=%~dp0"
set "DOTNET="

where dotnet >nul 2>nul
if not errorlevel 1 set "DOTNET=dotnet"
if not defined DOTNET if exist "%LOCALAPPDATA%\Temp\opencode\dotnet\dotnet.exe" set "DOTNET=%LOCALAPPDATA%\Temp\opencode\dotnet\dotnet.exe"

if not defined DOTNET (
  echo .NET SDK was not found. Install the .NET 10 SDK or add it to PATH.
  pause
  exit /b 1
)

"%DOTNET%" publish "%ROOT%VfdCpuMeter.csproj" -c Release -r win-x64 --self-contained true ^
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true ^
  -p:EnableCompressionInSingleFile=true -p:DebugType=None -p:DebugSymbols=false ^
  -o "%ROOT%publish" --nologo -v minimal
if errorlevel 1 (
  echo Build failed.
  pause
  exit /b 1
)

echo.
echo Build complete: %ROOT%publish\VfdCpuMeter.exe
endlocal
