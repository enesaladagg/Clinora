# Örnek verileri bugünün tarihine göre yeniden kurar. Önce yedek alır; bir aksilikte eski veriyi geri yükler.
# Son yedeğe dönmek için: refresh-demo-data.ps1 -Restore
param(
    [string]$Database,
    [switch]$Restore,
    # Onay sorusunu atlar.
    [switch]$Yes
)

$ErrorActionPreference = 'Stop'
trap { Write-Host $_.Exception.Message -ForegroundColor Red; exit 1 }
$root = Split-Path $PSScriptRoot -Parent
$container = 'clinora-postgres'
$backups = Join-Path $root 'yedek'
$inContainer = '/tmp/clinora-yedek.dump'

$values = @{}
$envFile = Join-Path $root '.env'
if (-not (Test-Path -LiteralPath $envFile)) { throw 'Kurulum yapılmamış. Önce Clinora-Baslat.cmd çalıştırın.' }
foreach ($line in [System.IO.File]::ReadAllLines($envFile)) {
    $pair = $line.Split('=', 2)
    if ($pair.Length -eq 2) { $values[$pair[0].Trim()] = $pair[1].Trim() }
}

$user = $values.POSTGRES_USER
if (-not $Database) { $Database = $values.POSTGRES_DB }
if ($Database -notmatch '^[a-z][a-z0-9_]*$' -or $Database -in 'postgres', 'template0', 'template1') { throw "Geçersiz veritabanı adı: $Database" }

# Açık pencerede kaydedilmemiş muayene olabilir; kullanıcı kendisi kapatmalı.
if (Get-Process -Name 'Clinora.UI' -ErrorAction SilentlyContinue) { throw 'Clinora açık. Kapatıp yeniden deneyin.' }

cmd /c "docker exec $container pg_isready -U $user >nul 2>&1"
if ($LASTEXITCODE -ne 0) { throw 'Veritabanı çalışmıyor. Clinora-Baslat.cmd ile bir kez açın, Clinora''yı kapatıp yeniden deneyin.' }

function Invoke-Sql([string]$On, [string]$Sql) {
    $result = docker exec $container psql -U $user -d $On -qAt -v ON_ERROR_STOP=1 -c $Sql
    if ($LASTEXITCODE -ne 0) { throw "PostgreSQL komutu başarısız ($On)." }
    $result
}

function Reset-Database {
    Invoke-Sql 'postgres' "drop database if exists $Database with (force)"
    Invoke-Sql 'postgres' "create database $Database"
}

function Backup-Database {
    New-Item -ItemType Directory -Force -Path $backups | Out-Null
    $file = Join-Path $backups "$Database-$(Get-Date -Format 'yyyyMMdd-HHmmss').dump"
    docker exec $container pg_dump -U $user -Fc -f $inContainer $Database
    if ($LASTEXITCODE -ne 0) { throw 'Yedek alınamadı; hiçbir şey değişmedi.' }
    cmd /c "docker exec $container pg_restore -l $inContainer >nul 2>&1"
    if ($LASTEXITCODE -ne 0) { throw 'Yedek okunamadı; hiçbir şey değişmedi.' }
    cmd /c "docker cp ${container}:$inContainer `"$file`" >nul 2>&1"
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $file)) { throw 'Yedek kopyalanamadı; hiçbir şey değişmedi.' }
    $file
}

function Restore-Database([string]$File) {
    cmd /c "docker cp `"$File`" ${container}:$inContainer >nul 2>&1"
    if ($LASTEXITCODE -ne 0) { throw "Yedek okunamadı: $File" }
    Reset-Database
    docker exec $container pg_restore -U $user -d $Database --exit-on-error $inContainer
    if ($LASTEXITCODE -ne 0) { throw "Geri yükleme başarısız. Yedek dosyası duruyor: $File" }
}

function Confirm-Step([string]$Question) {
    if (-not $Yes -and (Read-Host "$Question (E/H)") -notmatch '^[eE]') { Write-Host 'Vazgeçildi, hiçbir şey değişmedi.'; exit 0 }
}

if ($Restore) {
    $last = Get-ChildItem -Path $backups -Filter "$Database-*.dump" -ErrorAction SilentlyContinue | Sort-Object Name -Descending | Select-Object -First 1
    if (-not $last) { throw 'Yedek bulunamadı.' }
    Confirm-Step "$($last.Name) yedeğine dönülecek; şimdiki kayıtlar da ayrıca yedeklenecek. Devam edilsin mi?"
    $current = Backup-Database
    Restore-Database $last.FullName
    Write-Host "Geri yüklendi: $($last.Name). Önceki durumun yedeği: $(Split-Path $current -Leaf)" -ForegroundColor Green
    exit 0
}

$own = [int](Invoke-Sql $Database 'select count(*) from patients where created_by is not null and not is_deleted')
if ($own -gt 0) { Write-Host "DİKKAT: Elle eklenmiş $own hasta var. Yenilemede silinir, yalnızca yedekte kalır." -ForegroundColor Yellow }
Confirm-Step 'Bütün kayıtlar silinip örnek veriler bugüne göre yeniden kurulacak. Devam edilsin mi?'

Write-Host 'Clinora hazırlanıyor...'
$build = dotnet build (Join-Path $root 'src\Clinora.UI') -v q -nologo
if ($LASTEXITCODE -ne 0) { $build | Write-Host; throw 'Derleme başarısız; hiçbir şey değişmedi.' }

$backup = Backup-Database
Write-Host "Yedek alındı: yedek\$(Split-Path $backup -Leaf)"

$setting = 'ConnectionStrings__ClinicDb'
$before = [Environment]::GetEnvironmentVariable($setting, 'Process')
$process = $null
try {
    Reset-Database
    if ($Database -ne $values.POSTGRES_DB) {
        $env:ConnectionStrings__ClinicDb = "Host=127.0.0.1;Port=$($values.POSTGRES_PORT);Database=$Database;Username=$user;Password=$($values.POSTGRES_PASSWORD);Timeout=5"
    }

    # Boş veritabanını uygulamanın kendisi doldurur; örnek veri kuralları tek yerde kalır.
    Write-Host 'Örnek veriler kuruluyor...'
    $process = Start-Process -FilePath (Join-Path $root 'src\Clinora.UI\bin\Debug\net10.0-windows\Clinora.UI.exe') -PassThru
    $filled = $false
    for ($second = 0; $second -lt 90 -and -not $filled -and -not $process.HasExited; $second++) {
        Start-Sleep -Seconds 1
        # Örnek veri tek işlemde kaydedilir: bölüm varsa hepsi vardır.
        if ((Invoke-Sql $Database "select to_regclass('public.departments') is not null") -eq 't') {
            $filled = [int](Invoke-Sql $Database 'select count(*) from departments') -gt 0
        }
    }

    if (-not $filled) { throw 'Örnek veriler kurulamadı.' }
}
catch {
    Write-Host "$($_.Exception.Message) Eski kayıtlar geri yükleniyor..." -ForegroundColor Yellow
    if ($process -and -not $process.HasExited) { $process.Kill(); $process.WaitForExit() }
    Restore-Database $backup
    throw 'Yenileme yapılamadı; eski kayıtlar geri yüklendi.'
}
finally {
    [Environment]::SetEnvironmentVariable($setting, $before, 'Process')
}

# Son beş yedek yeter.
Get-ChildItem -Path $backups -Filter "$Database-*.dump" | Sort-Object Name -Descending | Select-Object -Skip 5 | Remove-Item

$today = Invoke-Sql $Database "select count(*) from appointments where (start_at at time zone 'Europe/Istanbul')::date = (now() at time zone 'Europe/Istanbul')::date"
$next = Invoke-Sql $Database 'select count(*) from appointments where start_at > now()'
Write-Host "Hazır. Bugün $today randevu, ileri tarihli $next randevu var. Clinora açıldı." -ForegroundColor Green
