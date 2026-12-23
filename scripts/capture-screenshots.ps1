# Belgelerdeki ekran görüntülerini gerçek uygulamadan yeniden üretir.
# Kendi örnek veritabanını (clinora_ekran) kurar ve sonunda siler; clinora veritabanına dokunmaz.
param([string]$Folder)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
if (-not $Folder) { $Folder = Join-Path $root 'docs\screenshots' }
$database = 'clinora_ekran'
$container = 'clinora-postgres'

$line = Get-Content -LiteralPath (Join-Path $root '.env') -Encoding UTF8 | Where-Object { $_ -like 'POSTGRES_PASSWORD=*' } | Select-Object -First 1
if (-not $line) { throw '.env içinde POSTGRES_PASSWORD yok. Önce Clinora-Baslat.cmd çalıştırın.' }

# Kendi klasörüne derlenir; açık duran Clinora penceresi çekimi engellemez.
$output = Join-Path $root 'src\Clinora.UI\bin\Ekran'
dotnet build (Join-Path $root 'src\Clinora.UI\Clinora.UI.csproj') -o $output -v q -nologo -clp:ErrorsOnly
if ($LASTEXITCODE -ne 0) { throw 'Derleme başarısız.' }

function Invoke-Sql([string]$Sql) {
    docker exec $container psql -U clinora -d postgres -q -v ON_ERROR_STOP=1 -c $Sql
    if ($LASTEXITCODE -ne 0) { throw 'PostgreSQL komutu başarısız. Docker çalışıyor mu?' }
}

$names = 'ConnectionStrings__ClinicDb', 'Seed__DemoPassword', 'Ai__Gemini__ApiKey', 'Ai__Groq__ApiKey'
$before = @{}
foreach ($name in $names) { $before[$name] = [Environment]::GetEnvironmentVariable($name, 'Process') }

Write-Host 'Ekran görüntüleri alınıyor, yaklaşık bir dakika fareye ve klavyeye dokunmayın.' -ForegroundColor Yellow
try {
    Invoke-Sql "drop database if exists $database with (force)"
    Invoke-Sql "create database $database"
    $env:ConnectionStrings__ClinicDb = "Host=127.0.0.1;Port=5432;Database=$database;Username=clinora;Password=$($line.Substring(18))"
    $env:Seed__DemoPassword = 'Ornek-' + [guid]::NewGuid().ToString('N').Substring(0, 10) + '1'
    # Anahtar verilmez: görüntüler her bilgisayarda aynı çıkar ve dışarıya istek gitmez.
    $env:Ai__Gemini__ApiKey = ' '
    $env:Ai__Groq__ApiKey = ' '

    # Adı değişen bir ekranın eski görüntüsü kalmasın; yalnızca bu betiğin numaralı dosyaları silinir.
    if (Test-Path -LiteralPath $Folder) {
        Get-ChildItem -LiteralPath $Folder -File | Where-Object { $_.Name -match "^\d\d-.+\.png$" } | Remove-Item
    }

    $app = Join-Path $output 'Clinora.UI.exe'
    $errors = [System.IO.Path]::GetTempFileName()
    $process = Start-Process -FilePath $app -ArgumentList "--capture-screenshots=`"$Folder`"" -PassThru -RedirectStandardError $errors
    $null = $process.Handle
    if (-not $process.WaitForExit(100000)) { $process.Kill(); throw 'Çekim 100 saniyede bitmedi.' }
    if ($process.ExitCode -ne 0) { throw "Çekim yarıda kaldı:`n$(Get-Content -LiteralPath $errors -Raw -Encoding UTF8)" }
}
finally {
    foreach ($name in $names) { [Environment]::SetEnvironmentVariable($name, $before[$name], 'Process') }
    Invoke-Sql "drop database if exists $database with (force)"
}

Write-Host "Hazır: $((Get-ChildItem -LiteralPath $Folder -Filter *.png).Count) görüntü, $Folder" -ForegroundColor Green
