# docs\diagrams içindeki Mermaid dosyalarını docs\diagrams\img altına PNG olarak çizer.
# Gerekenler: Node.js ve Chrome ya da Edge. Mermaid aracı npx ile geçici olarak alınır; projeye eklenmez.
param(
    # Kurulu bir mmdc varsa yolu; verilmezse npx kullanılır.
    [string]$Mmdc
)

$ErrorActionPreference = 'Stop'
$folder = Join-Path (Split-Path $PSScriptRoot -Parent) 'docs\diagrams'
$browser = @(
    "$env:ProgramFiles\Google\Chrome\Application\chrome.exe",
    "${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe",
    "$env:ProgramFiles\Microsoft\Edge\Application\msedge.exe"
) | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $browser) { throw 'Chrome veya Edge bulunamadı.' }

# Kurulu tarayıcı kullanılır; ayrıca Chromium indirilmez.
$env:PUPPETEER_SKIP_DOWNLOAD = '1'
$settings = Join-Path ([System.IO.Path]::GetTempPath()) 'clinora-mermaid.json'
[System.IO.File]::WriteAllText($settings, (@{ executablePath = $browser } | ConvertTo-Json))
New-Item -ItemType Directory -Force (Join-Path $folder 'img') | Out-Null
try {
    foreach ($file in Get-ChildItem $folder -Filter '*.mmd') {
        $arguments = @('-p', $settings, '-c', (Join-Path $folder 'theme.json'), '-i', $file.FullName,
            '-o', (Join-Path $folder "img\$($file.BaseName).png"), '-s', '2', '-b', 'white', '-q')
        if ($Mmdc) { & $Mmdc @arguments } else { npx --yes '@mermaid-js/mermaid-cli' @arguments }
        if ($LASTEXITCODE -ne 0) { throw "$($file.Name) çizilemedi." }
        Write-Host "$($file.BaseName).png"
    }
}
finally { [System.IO.File]::Delete($settings) }
