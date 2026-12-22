# Clinora kurulum paketini oluşturur: uygulamayı .NET gerektirmeyen biçimde yayımlar ve
# Inno Setup ile cikti\Clinora-Setup-<sürüm>.exe dosyasını üretir.
# Çıkan setup.exe DevExpress değerlendirme sürümünü içerir; yalnızca yerelde kullanılır, dağıtılmaz.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$publish = Join-Path $PSScriptRoot 'yayin'

$iscc = @(
    (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe'),
    (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe'),
    (Join-Path $env:ProgramFiles 'Inno Setup 6\ISCC.exe')
) | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $iscc) { throw 'Inno Setup 6 bulunamadı: winget install JRSoftware.InnoSetup' }

if (Test-Path -LiteralPath $publish) { Remove-Item -LiteralPath $publish -Recurse -Force }
dotnet publish (Join-Path $root 'src\Clinora.UI') -c Release -r win-x64 --self-contained true `
    -p:SatelliteResourceLanguages=tr -o $publish -v q -nologo
if ($LASTEXITCODE -ne 0) { throw 'Yayımlama başarısız.' }

# Geliştirme bilgisayarının bağlantı dizesi ve demo parolası pakete girmemeli.
Remove-Item -LiteralPath (Join-Path $publish 'appsettings.Local.json') -Force -ErrorAction SilentlyContinue

& $iscc /Q (Join-Path $PSScriptRoot 'Clinora.iss')
if ($LASTEXITCODE -ne 0) { throw 'Kurulum paketi derlenemedi.' }
Get-ChildItem (Join-Path $PSScriptRoot 'cikti') -Filter *.exe | Select-Object Name, @{ n = 'MB'; e = { [math]::Round($_.Length / 1MB, 1) } }
