@echo off
rem Clinora'yi tek tikla baslatir: Docker Desktop, PostgreSQL ve uygulama.
chcp 65001 >nul
cd /d "%~dp0"

if not exist ".env" goto kurulum
if not exist "src\Clinora.UI\appsettings.Local.json" goto kurulum
goto hazir

:kurulum
rem Bypass yalnızca bu komut için geçerlidir; zip olarak indirilen imzasız betik de çalışır.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Kurulum.ps1"
if errorlevel 1 goto hata

:hazir

docker info >nul 2>&1
if not errorlevel 1 goto docker_hazir
echo Docker Desktop başlatılıyor, lütfen bekleyin...
docker desktop start >nul 2>&1
if errorlevel 1 start "" "%ProgramFiles%\Docker\Docker\Docker Desktop.exe"
rem Docker motoru açılana kadar en fazla iki dakika bekler.
set /a deneme=0
:docker_bekle
ping -n 4 127.0.0.1 >nul
docker info >nul 2>&1
if not errorlevel 1 goto docker_hazir
set /a deneme+=1
if %deneme% lss 40 goto docker_bekle
goto hata

:docker_hazir

echo Veritabanı hazırlanıyor...
docker compose up -d --wait postgres
if errorlevel 1 goto hata

echo Clinora açılıyor...
dotnet run --project src\Clinora.UI
if errorlevel 1 goto hata
exit /b 0

:hata
echo.
echo Başlatılamadı. Docker Desktop'ın açık olduğunu kontrol edip tekrar deneyin.
pause
exit /b 1
