@echo off
cd /d "%~dp0"
net session >nul 2>&1
if errorlevel 1 (
  echo Requesting administrator rights / Запрос прав администратора...
  powershell -NoProfile -Command "Start-Process -FilePath '%~f0' -Verb RunAs"
  exit /b
)
set "PY="
for /f "delims=" %%i in ('where python 2^>nul') do if not defined PY set "PY=%%i"
if not defined PY for %%p in ("C:\Program Files\Python312\python.exe" "C:\Program Files\Python311\python.exe" "C:\Program Files\Python310\python.exe" "C:\Program Files\Python39\python.exe" "C:\Program Files\Python38\python.exe") do if not defined PY if exist %%p set "PY=%%~p"
if not defined PY for /d %%u in ("C:\Users\*") do if not defined PY for /d %%d in ("%%u\AppData\Local\Programs\Python\Python3*") do if not defined PY if exist "%%d\python.exe" set "PY=%%d\python.exe"
if not defined PY (
  echo.
  echo Python 3 not found. Install it from https://www.python.org/downloads/ ^(check "Add python.exe to PATH"^)
  echo Python 3 не найден. Установи с https://www.python.org/downloads/ ^(галочка "Add python.exe to PATH"^)
  echo.
  pause
  exit /b 1
)
echo Python: %PY%
"%PY%" "%~dp0rpt_setup.py" %*
echo.
pause
