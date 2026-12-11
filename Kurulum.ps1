# Clinora yerel ayarlarını oluşturur. Parolalar yalnızca bu bilgisayarda kalır:
# ".env" ve "src\Clinora.UI\appsettings.Local.json" dosyaları Git'e eklenmez.
param(
    # Demo hesaplarının parolası; verilmezse sorulur.
    [string]$DemoPassword
)

$ErrorActionPreference = 'Stop'
$envFile = Join-Path $PSScriptRoot '.env'
$settingsFile = Join-Path $PSScriptRoot 'src\Clinora.UI\appsettings.Local.json'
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

# A PostgreSQL already installed on the machine usually holds 5432; the container then takes the next free port.
function Get-FreePort([int]$First) {
    for ($port = $First; $port -lt $First + 20; $port++) {
        $listener = New-Object System.Net.Sockets.TcpListener([System.Net.IPAddress]::Loopback, $port)
        try { $listener.Start(); return $port } catch { } finally { $listener.Stop() }
    }
    throw "Boş port bulunamadı ($First-$($First + 19))."
}

if (-not (Test-Path -LiteralPath $envFile)) {
    $postgresPort = Get-FreePort 5432
    if ($postgresPort -ne 5432) { Write-Host "5432 portu kullanımda; veritabanı $postgresPort portunu kullanacak." }
    $lines = @(
        'POSTGRES_DB=clinora'
        'POSTGRES_USER=clinora'
        "POSTGRES_PASSWORD=$(New-RandomPassword)"
        "POSTGRES_PORT=$postgresPort"
        'PGADMIN_EMAIL=admin@clinora.dev'
        "PGADMIN_PASSWORD=$(New-RandomPassword)"
        'PGADMIN_PORT=5050'
    )
    [System.IO.File]::WriteAllText($envFile, ($lines -join "`n") + "`n", $utf8)
    Write-Host 'Veritabanı için rastgele bir parola üretildi (.env).'
}

if (-not (Test-Path -LiteralPath $settingsFile)) {
    $values = @{}
    foreach ($line in [System.IO.File]::ReadAllLines($envFile)) {
        $pair = $line.Split('=', 2)
        if ($pair.Length -eq 2) { $values[$pair[0].Trim()] = $pair[1].Trim() }
    }

    while (-not ($DemoPassword -and (Test-DemoPassword $DemoPassword))) {
        Write-Host 'Demo hesapları (admin, kabul, dr.aydin ...) için bir parola belirleyin.'
        $DemoPassword = Read-Host 'En az 8 karakter, en az bir harf ve bir rakam'
    }

    $settings = [ordered]@{
        ConnectionStrings = [ordered]@{
            ClinicDb = "Host=127.0.0.1;Port=$($values.POSTGRES_PORT);Database=$($values.POSTGRES_DB);Username=$($values.POSTGRES_USER);Password=$($values.POSTGRES_PASSWORD);Timeout=5"
        }
        Seed = [ordered]@{ DemoPassword = $DemoPassword }
    }
    [System.IO.File]::WriteAllText($settingsFile, ($settings | ConvertTo-Json -Depth 4), $utf8)
    Write-Host 'Uygulama ayarı oluşturuldu (src\Clinora.UI\appsettings.Local.json).'
}
