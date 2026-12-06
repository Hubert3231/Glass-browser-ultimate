# Poradnik: własny certyfikat do podpisywania programu

Cel: żeby `GlassBrowserUltimate.exe` i instalator były podpisane (u Ciebie pokaże się zweryfikowany wydawca).
Certyfikat tworzysz **na swoim komputerze** – klucz prywatny nie może pochodzić od nikogo innego.

## Krok po kroku
1. Pobierz plik `scripts/make-certificate.ps1` (jest w repozytorium i w paczce zip).
2. Otwórz **PowerShell** (zwykły, nie jako administrator), przejdź do folderu z plikiem i wpisz:
   `powershell -ExecutionPolicy Bypass -File .\make-certificate.ps1`
3. Gdy skrypt poprosi, wpisz **hasło do pliku PFX** i je zapamiętaj.
4. Windows pokaże okno „Ostrzeżenie zabezpieczeń” o instalacji certyfikatu – kliknij **Tak**.
5. Sekrety w GitHubie:
   - jeśli masz GitHub CLI (`gh auth login`), odpowiedz `t`, a skrypt ustawi wszystko sam;
   - w przeciwnym razie: repozytorium → **Settings → Secrets and variables → Actions → New repository secret**:
     - `SIGN_PFX_BASE64` – wklej zawartość schowka (Ctrl+V; skrypt już ją skopiował),
     - `SIGN_PFX_PASSWORD` – hasło z kroku 3.
6. Uruchom build (nowy commit albo Actions → Run workflow). W logu kroki **„Podpisz program (certyfikat)”** i **„Podpisz instalator (certyfikat)”** powinny być zielone (a nie „skipped”).
7. Sprawdzenie: pobierz plik exe → prawy przycisk → Właściwości → zakładka **Podpisy cyfrowe** (albo w PowerShellu `Get-AuthenticodeSignature .\plik.exe`).

## Inne komputery
Zaimportuj plik `certyfikat.cer` (dwuklik → Zainstaluj certyfikat → „Zaufane główne urzędy certyfikacji”, potem „Zaufani wydawcy”).

## Ważne
- Plik `certyfikat.pfx` przechowuj w bezpiecznym miejscu i **nie wrzucaj go do repozytorium** (jest w `.gitignore`). Kto ma PFX i hasło, może podpisywać programy Twoim imieniem.
- Certyfikat jest samopodpisany i ważny 5 lat. Na cudzych komputerach Windows dalej pokaże „nieznany wydawca”; do tego potrzebny jest płatny certyfikat.
- Ostrzeżenia przy pobieraniu z przeglądarki omijasz dodatkowo skryptem `scripts/install.ps1` (zob. README).
