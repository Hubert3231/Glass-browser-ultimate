# Podpisywanie aplikacji – co jest możliwe

**Darmowy certyfikat, któremu ufa każdy komputer, nie istnieje.** Zaufanie Windows wymaga, żeby urząd certyfikacji
sprawdził tożsamość wydawcy. Własny (samopodpisany) certyfikat działa tylko na komputerach, na których go zaimportujesz
(skrypt `scripts/make-certificate.ps1`).

## Realne opcje (od najlepszej dla tego projektu)

### 1. SignPath Foundation – za darmo dla projektów open source
- Podpisuje programy certyfikatem organizacji, więc działa na każdym komputerze i buduje reputację w SmartScreen.
- Wymaga: publicznego repozytorium z licencją open source (w repo jest plik `LICENSE`, MIT), budowania w GitHub Actions
  oraz zgłoszenia projektu na https://signpath.org/foundation (akceptacja trwa zwykle od kilku dni do kilku tygodni).
- Po akceptacji do workflow dodaje się krok `signpath/github-action-submit-signing-request`.

### 2. winget – za darmo, bez certyfikatu
- Aplikację publikuje się w repozytorium https://github.com/microsoft/winget-pkgs (manifest z adresem pliku i sumą SHA-256).
- Użytkownik instaluje poleceniem `winget install Hubert3231.GlassBrowserUltimate`; pobranie z winget nie wywołuje ostrzeżenia
  przeglądarki ani SmartScreen „Mark of the Web”.

### 3. Microsoft Store (MSIX)
- Microsoft podpisuje paczkę za ciebie; konto programisty jest jednorazowo płatne (ok. 19 USD).
- Najprostsza droga do zera ostrzeżeń, ale wymaga przygotowania paczki MSIX.

### 4. Płatny certyfikat lub Azure Trusted Signing
- Certyfikat OV/EV od urzędu (ok. 200–500 EUR rocznie) albo usługa Azure Trusted Signing (ok. 10 USD miesięcznie, dostępność zależy od kraju).
- Podpis działa wszędzie od razu (EV natychmiast zdejmuje ostrzeżenie SmartScreen).

## Co jest już w projekcie
- Workflow `build.yml` podpisuje pliki automatycznie, gdy w repozytorium są sekrety `SIGN_PFX_BASE64` i `SIGN_PFX_PASSWORD`.
- Skrypt `scripts/make-certificate.ps1` tworzy certyfikat do użytku na własnych komputerach.
- Skrypt `scripts/install.ps1` instaluje program bez znacznika pobrania z internetu.

Klucza prywatnego nie wolno wrzucać do repozytorium ani przekazywać innym osobom.
