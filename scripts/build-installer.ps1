# Kurulum paketini tek komutla üretir: uygulamayı .NET gerektirmeyen biçimde yayımlar ve
# Inno Setup ile installer\cikti\Clinora-Setup-<sürüm>.exe dosyasını oluşturur.
# Çıkan setup.exe DevExpress değerlendirme sürümünü içerir; Git'e eklenmez ve dağıtılmaz.
param(
    # Uygulama az önce yayımlandıysa yalnızca paketi yeniden derler.
    [switch]$SkipPublish
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$installer = Join-Path $root 'installer'
$publish = Join-Path $installer 'yayin'
$project = Join-Path $root 'src\Clinora.UI\Clinora.UI.csproj'

$iscc = @(
    (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe'),
    (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe'),
    (Join-Path $env:ProgramFiles 'Inno Setup 6\ISCC.exe')
) | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $iscc) { throw 'Inno Setup 6 bulunamadı. Kurmak için: winget install JRSoftware.InnoSetup' }

# Paketin sürümü uygulamanın sürümüyle aynıdır; tek yerde, proje dosyasında yazılır.
$version = ([xml](Get-Content -LiteralPath $project -Raw)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
if (-not $version) { throw 'Proje dosyasında <Version> bulunamadı.' }
$version = ([version]$version).ToString(2)

if (-not $SkipPublish) {
    if (Test-Path -LiteralPath $publish) { Remove-Item -LiteralPath $publish -Recurse -Force }
    dotnet publish $project -c Release -r win-x64 --self-contained true `
        -p:SatelliteResourceLanguages=tr -p:DebugType=none -o $publish -v q -nologo
    if ($LASTEXITCODE -ne 0) { throw 'Yayımlama başarısız.' }
}

# Geliştirme bilgisayarının bağlantı dizesi ve demo parolası pakete girmemeli.
$local = Join-Path $publish 'appsettings.Local.json'
if (Test-Path -LiteralPath $local) { Remove-Item -LiteralPath $local -Force }
if (-not (Test-Path -LiteralPath (Join-Path $publish 'Clinora.UI.exe'))) { throw 'Yayımlanmış uygulama bulunamadı.' }

& $iscc /Q "/DAppVer=$version" (Join-Path $installer 'ClinoraSetup.iss')
if ($LASTEXITCODE -ne 0) { throw 'Kurulum paketi derlenemedi.' }
Get-Item (Join-Path $installer "cikti\Clinora-Setup-$version.exe") |
    Select-Object Name, @{ n = 'MB'; e = { [math]::Round($_.Length / 1MB, 1) } }
