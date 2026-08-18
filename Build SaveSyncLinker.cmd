@echo off
set "SCRIPT=%~dp0SaveSyncLinker\build.ps1"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%SCRIPT%"
