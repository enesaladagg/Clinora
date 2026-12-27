@echo off
rem Örnek verileri bugünün tarihine göre yeniler; önce yedek alır.
chcp 65001 >nul
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0refresh-demo-data.ps1" %*
echo.
pause
