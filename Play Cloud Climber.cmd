@echo off
if not exist "%~dp0Builds\Windows\CloudClimber.exe" (
  echo The Windows build is missing. In Unity, choose Cloud Climber then Build Windows.
  pause
  exit /b 1
)
start "" "%~dp0Builds\Windows\CloudClimber.exe"
