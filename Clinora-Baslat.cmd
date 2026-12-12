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

rem Uygulama zaten açıksa ikinci kopyayı başlatmaz (derleme de açık dosyayı değiştiremez).
tasklist /fi "imagename eq Clinora.UI.exe" | find /i "Clinora.UI.exe" >nul
if not errorlevel 1 goto zaten_acik

echo Clinora hazırlanıyor...
dotnet build src\Clinora.UI -v q -nologo
if errorlevel 1 goto hata

rem Uygulama kendi penceresinde açılır; bu pencere kapanır ve terminale bağlı kalmaz.
echo Clinora açılıyor...
start "" "%~dp0src\Clinora.UI\bin\Debug\net10.0-windows\Clinora.UI.exe"
exit /b 0

:zaten_acik
echo Clinora zaten açık.
ping -n 3 127.0.0.1 >nul
exit /b 0

:hata
echo.
echo Başlatılamadı. Docker Desktop'ın açık olduğunu kontrol edip tekrar deneyin.
pause
exit /b 1
