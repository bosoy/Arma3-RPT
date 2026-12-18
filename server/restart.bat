@echo off
cd /d "%~dp0"
net session >nul 2>&1
if errorlevel 1 (echo Run this file as Administrator! & pause & exit /b 1)
schtasks /end /tn "Arma 3 RPT Receiver" >nul 2>&1
powershell -NoProfile -Command "Get-CimInstance Win32_Process -Filter 'Name=''python.exe''' | Where-Object { $_.CommandLine -like '*rpt_server.py*' } | ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }" >nul 2>&1
timeout /t 1 /nobreak >nul
schtasks /run /tn "Arma 3 RPT Receiver"
echo restarted (if the task is missing, run setup.bat again)
pause
