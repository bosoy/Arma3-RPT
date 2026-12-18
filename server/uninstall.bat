@echo off
cd /d "%~dp0"
net session >nul 2>&1
if errorlevel 1 (echo Run this file as Administrator! & pause & exit /b 1)
schtasks /delete /tn "Arma 3 RPT Receiver" /f >nul 2>&1
powershell -NoProfile -Command "Get-CimInstance Win32_Process -Filter 'Name=''python.exe''' | Where-Object { $_.CommandLine -like '*rpt_server.py*' } | ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }" >nul 2>&1
netsh advfirewall firewall delete rule name="Arma 3 RPT Receiver" >nul 2>&1
echo removed: task "Arma 3 RPT Receiver", firewall rule, receiver process
pause
