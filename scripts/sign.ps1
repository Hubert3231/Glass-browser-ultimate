# Podpisuje pliki certyfikatem z sekretów GitHuba (SIGN_PFX_BASE64, SIGN_PFX_PASSWORD).
param([Parameter(Mandatory = $true)][string[]]$Files)
$pfx = Join-Path $env:RUNNER_TEMP "cert.pfx"
[IO.File]::WriteAllBytes($pfx, [Convert]::FromBase64String($env:PFX_BASE64))
$tool = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin" -Recurse -Filter signtool.exe -ErrorAction SilentlyContinue |
    Where-Object { $_.FullName -match '\\x64\\' } | Sort-Object FullName -Descending | Select-Object -First 1
if (-not $tool) { throw "Nie znaleziono signtool.exe" }
foreach ($f in $Files) {
    & $tool.FullName sign /f $pfx /p $env:PFX_PASSWORD /fd sha256 /tr http://timestamp.digicert.com /td sha256 /d "Glass Browser Ultimate" $f
    if ($LASTEXITCODE -ne 0) { throw "Podpisywanie nie powiodlo sie: $f" }
}
Remove-Item $pfx -Force
