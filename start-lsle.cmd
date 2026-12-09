@echo off
taskkill /IM lsle.exe /F >nul 2>&1
taskkill /IM DeepSeekIsland.exe /F >nul 2>&1
start "" "%~dp0lsle.exe"
