@echo off
setlocal
set "EXE=%~dp0publish\VfdCpuMeter.exe"
if not exist "%EXE%" (
  echo VfdCpuMeter.exe was not found. Run build.bat first.
  pause
  exit /b 1
)
start "" "%EXE%"
endlocal
