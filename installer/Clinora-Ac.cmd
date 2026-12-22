@echo off
rem Kurulan Clinora'yi acar: Docker Desktop, veritabani ve uygulama.
chcp 65001 >nul
cd /d "%~dp0"
title Clinora

rem Uygulama zaten açıksa ikinci kopyayı başlatmaz.
tasklist /fi "imagename eq Clinora.UI.exe" | find /i "Clinora.UI.exe" >nul
if not errorlevel 1 goto zaten_acik

if exist ".env" if exist "app\appsettings.Local.json" goto hazir
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Ayarla.ps1"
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
goto docker_yok

:docker_hazir
echo Veritabanı hazırlanıyor (ilk açılışta birkaç dakika sürebilir)...
docker compose -f "%~dp0docker-compose.yml" up -d --wait postgres
if not errorlevel 1 goto ac
rem Portu baska bir program almis olabilir: bos bir porta gecip bir kez daha dener.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Ayarla.ps1" -YeniPort
if errorlevel 1 goto hata
docker compose -f "%~dp0docker-compose.yml" up -d --wait postgres
if errorlevel 1 goto hata

:ac

echo Clinora açılıyor...
start "" "%~dp0app\Clinora.UI.exe"
exit /b 0

:zaten_acik
echo Clinora zaten açık.
ping -n 3 127.0.0.1 >nul
exit /b 0

:docker_yok
echo.
echo Docker Desktop açılamadı. Docker Desktop kurulu değilse https://www.docker.com/products/docker-desktop/
echo adresinden kurun, açın ve Clinora'yı yeniden başlatın.
pause
exit /b 1

:hata
echo.
echo Clinora başlatılamadı. Docker Desktop'ın açık olduğunu kontrol edip tekrar deneyin.
pause
exit /b 1
