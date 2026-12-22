# Kurulan Clinora'nın yerel ayarlarını oluşturur: veritabanı parolası (.env) ve uygulamanın
# bağlantı ayarı (app\appsettings.Local.json). Parolalar yalnızca bu bilgisayarda kalır.
param(
    # Kurulum sihirbazında girilen demo parolasını taşıyan geçici dosya; okunduktan sonra silinir.
    [string]$DemoPasswordFile,
    # Veritabanının portunu başka bir program almışsa sıradaki boş porta geçer; parola ve kayıtlar değişmez.
    [switch]$YeniPort
)

$ErrorActionPreference = 'Stop'
$envFile = Join-Path $PSScriptRoot '.env'
$settingsFile = Join-Path $PSScriptRoot 'app\appsettings.Local.json'
$utf8 = New-Object System.Text.UTF8Encoding($false)

function New-RandomPassword {
    $alphabet = [char[]]'abcdefghijkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789'
    $bytes = New-Object byte[] 24
    $generator = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    try { $generator.GetBytes($bytes) } finally { $generator.Dispose() }
    -join ($bytes | ForEach-Object { $alphabet[$_ % $alphabet.Length] })
}

function Test-DemoPassword([string]$Value) {
    $Value.Length -ge 8 -and $Value.Length -le 100 -and $Value -match '\p{L}' -and $Value -match '\d'
}

# Başka bir PostgreSQL 5432'yi tutuyorsa sıradaki boş port kullanılır.
function Get-FreePort([int]$First) {
    for ($port = $First; $port -lt $First + 20; $port++) {
        $listener = New-Object System.Net.Sockets.TcpListener([System.Net.IPAddress]::Loopback, $port)
        try { $listener.Start(); return $port } catch { } finally { $listener.Stop() }
    }
    throw "Boş port bulunamadı ($First-$($First + 19))."
}

if ($YeniPort) {
    if (-not ((Test-Path -LiteralPath $envFile) -and (Test-Path -LiteralPath $settingsFile))) { exit 1 }
    $port = Get-FreePort 5432
    $text = [System.IO.File]::ReadAllText($envFile) -replace '(?m)^POSTGRES_PORT=\d+', "POSTGRES_PORT=$port"
    [System.IO.File]::WriteAllText($envFile, $text, $utf8)
    $settings = [System.IO.File]::ReadAllText($settingsFile) -replace 'Port=\d+', "Port=$port"
    [System.IO.File]::WriteAllText($settingsFile, $settings, $utf8)
    Write-Host "Port kullanımda; veritabanı $port portuna geçti."
    exit 0
}

$demoPassword = $null
if ($DemoPasswordFile -and (Test-Path -LiteralPath $DemoPasswordFile)) {
    $demoPassword = [System.IO.File]::ReadAllText($DemoPasswordFile).Trim()
    # File.Delete also accepts the short 8.3 path Windows gives for user names with non-ASCII letters.
    [System.IO.File]::Delete($DemoPasswordFile)
}

if (-not (Test-Path -LiteralPath $envFile)) {
    $postgresPort = Get-FreePort 5432
    $lines = @(
        'POSTGRES_DB=clinora'
        'POSTGRES_USER=clinora'
        "POSTGRES_PASSWORD=$(New-RandomPassword)"
        "POSTGRES_PORT=$postgresPort"
    )
    [System.IO.File]::WriteAllText($envFile, ($lines -join "`n") + "`n", $utf8)
}

if (-not (Test-Path -LiteralPath $settingsFile)) {
    $values = @{}
    foreach ($line in [System.IO.File]::ReadAllLines($envFile)) {
        $pair = $line.Split('=', 2)
        if ($pair.Length -eq 2) { $values[$pair[0].Trim()] = $pair[1].Trim() }
    }

    while (-not ($demoPassword -and (Test-DemoPassword $demoPassword))) {
        Write-Host 'Demo hesapları (admin, kabul, dr.aydin ...) için bir parola belirleyin.'
        $demoPassword = Read-Host 'En az 8 karakter, en az bir harf ve bir rakam'
    }

    $settings = [ordered]@{
        ConnectionStrings = [ordered]@{
            ClinicDb = "Host=127.0.0.1;Port=$($values.POSTGRES_PORT);Database=$($values.POSTGRES_DB);Username=$($values.POSTGRES_USER);Password=$($values.POSTGRES_PASSWORD);Timeout=5"
        }
        Seed = [ordered]@{ DemoPassword = $demoPassword }
    }
    [System.IO.File]::WriteAllText($settingsFile, ($settings | ConvertTo-Json -Depth 4), $utf8)
}
