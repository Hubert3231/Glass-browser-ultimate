# Pobiera najnowsza wersje Glass Browser Ultimate z GitHub Releases i uruchamia ja.
# Plik pobrany w ten sposob nie dostaje znacznika "pobrane z internetu", wiec Windows (SmartScreen) nie ostrzega.
#   Instalator:      irm https://raw.githubusercontent.com/Hubert3231/Glass-browser-ultimate/main/scripts/install.ps1 | iex
#   Wersja Portable: & ([scriptblock]::Create((irm https://raw.githubusercontent.com/Hubert3231/Glass-browser-ultimate/main/scripts/install.ps1))) -Portable
param([switch]$Portable, [string]$Repo = "Hubert3231/Glass-browser-ultimate")
$ErrorActionPreference = "Stop"
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$headers = @{ "User-Agent" = "gbu-install" }
$rel = Invoke-RestMethod "https://api.github.com/repos/$Repo/releases/latest" -Headers $headers
$pattern = if ($Portable) { "*Portable*.exe" } else { "*Setup*.exe" }
$asset = $rel.assets | Where-Object { $_.name -like $pattern } | Select-Object -First 1
if (-not $asset) { throw "Nie znaleziono pliku ($pattern) w wydaniu $($rel.tag_name). Sprawdz zakladke Releases." }
$dir = if ($Portable) { Join-Path ([Environment]::GetFolderPath("Desktop")) "GlassBrowserUltimate" } else { $env:TEMP }
New-Item -ItemType Directory -Force -Path $dir | Out-Null
$file = Join-Path $dir $asset.name
Write-Host "Pobieranie $($asset.name) ($($rel.tag_name))..."
Invoke-WebRequest $asset.browser_download_url -OutFile $file -Headers $headers
Unblock-File $file
Write-Host "Uruchamianie: $file"
Start-Process $file
