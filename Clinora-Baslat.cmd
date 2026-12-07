@echo off
rem Clinora'yi tek tikla baslatir: Docker Desktop, PostgreSQL ve uygulama.
chcp 65001 >nul
cd /d "%~dp0"

docker info >nul 2>&1
if errorlevel 1 (
    echo Docker Desktop başlatılıyor, lütfen bekleyin...
    docker desktop start
)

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
