# Tworzy WLASNY certyfikat do podpisywania programu, na Twoim komputerze.
# Klucz prywatny powstaje u Ciebie i nigdzie indziej - dlatego tego skryptu nie da sie zastapic gotowym plikiem od kogos innego.
# Co robi:
#   1. tworzy certyfikat "Hubert3231 (Glass Browser Ultimate)" waznych 5 lat,
#   2. zapisuje certyfikat.pfx (z haslem, ktore podasz) i certyfikat.cer na pulpicie,
#   3. dodaje go do zaufanych na TYM komputerze (Windows zapyta o potwierdzenie),
#   4. kopiuje PFX w Base64 do schowka i - jesli masz GitHub CLI (gh) - ustawia sekrety repozytorium.
# Uwaga: to certyfikat samopodpisany. Na Twoich komputerach (po zaimportowaniu certyfikat.cer) program pokaze
# zweryfikowanego wydawce. Na cudzych komputerach Windows dalej uzna wydawce za nieznanego.
$ErrorActionPreference = "Stop"
$repo = "Hubert3231/Glass-browser-ultimate"

$cert = New-SelfSignedCertificate -Type CodeSigningCert -Subject "CN=Hubert3231 (Glass Browser Ultimate)" `
    -KeyAlgorithm RSA -KeyLength 3072 -HashAlgorithm SHA256 -KeyExportPolicy Exportable `
    -CertStoreLocation Cert:\CurrentUser\My -NotAfter (Get-Date).AddYears(5)

$dir = Join-Path ([Environment]::GetFolderPath("Desktop")) "GlassBrowserUltimate-certyfikat"
New-Item -ItemType Directory -Force -Path $dir | Out-Null

$secure = Read-Host "Ustaw haslo do pliku PFX (zapamietaj je - bedzie potrzebne jako sekret SIGN_PFX_PASSWORD)" -AsSecureString
Export-PfxCertificate -Cert $cert -FilePath (Join-Path $dir "certyfikat.pfx") -Password $secure | Out-Null
Export-Certificate -Cert $cert -FilePath (Join-Path $dir "certyfikat.cer") | Out-Null

Write-Host "Dodawanie certyfikatu do zaufanych na tym komputerze (zatwierdz okno Windows)..."
Import-Certificate -FilePath (Join-Path $dir "certyfikat.cer") -CertStoreLocation Cert:\CurrentUser\Root | Out-Null
Import-Certificate -FilePath (Join-Path $dir "certyfikat.cer") -CertStoreLocation Cert:\CurrentUser\TrustedPublisher | Out-Null

$b64 = [Convert]::ToBase64String([IO.File]::ReadAllBytes((Join-Path $dir "certyfikat.pfx")))
Set-Clipboard -Value $b64

if (Get-Command gh -ErrorAction SilentlyContinue) {
    $answer = Read-Host "Ustawic sekrety w repozytorium $repo przez GitHub CLI? (t/n)"
    if ($answer -eq "t") {
        $plain = [Runtime.InteropServices.Marshal]::PtrToStringAuto([Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure))
        $b64 | gh secret set SIGN_PFX_BASE64 --repo $repo
        $plain | gh secret set SIGN_PFX_PASSWORD --repo $repo
        Write-Host "Sekrety ustawione."
    }
}
else {
    Write-Host ""
    Write-Host "Dodaj recznie w GitHubie (Settings > Secrets and variables > Actions > New repository secret):"
    Write-Host "  SIGN_PFX_BASE64   = zawartosc schowka (juz skopiowana)"
    Write-Host "  SIGN_PFX_PASSWORD = haslo, ktore przed chwila ustawiles"
}
Write-Host ""
Write-Host "Gotowe. Pliki: $dir"
Write-Host "Kolejny build podpisze program. Plik certyfikat.pfx przechowuj w bezpiecznym miejscu i nie wrzucaj go do repozytorium."
