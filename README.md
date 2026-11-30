# Glass Browser Ultimate

Poboczny projekt: przeglądarka na **C# + WebView2** (Chromium z Windows). Cele: aktualny silnik, działanie wszystkich stron
(w tym Spotify z DRM), szklany wygląd i mało RAM-u.

## Wersja 0.1 (testowa)
- szklane okno (akryl na Windows 11), karty, pasek adresu, wstecz/dalej/odśwież,
- strona startowa ze skrótami (Spotify, YouTube, Messenger, WhatsApp, Discord, Google, GitHub, Test DRM),
- usypianie nieużywanych kart po 5 minutach (oszczędza RAM, nie usypia kart z dźwiękiem),
- skróty: Ctrl+T, Ctrl+W, Ctrl+L / F6, F5 / Ctrl+R, Ctrl+Tab, pełny ekran wideo,
- okna logowania (popup) otwierają się jako karty.

## Jak zbudować
Wrzuć projekt na GitHuba (gałąź `main`). Workflow „Build Glass Browser Ultimate” zbuduje plik
`GlassBrowserUltimate.exe` i opublikuje go w zakładce **Releases**. Plik jest samodzielny (nie wymaga .NET).
Wymagany jest tylko WebView2 Runtime (jest w Windows 11 i w nowszych Windows 10 razem z Edge).

## Lokalnie (opcjonalnie)
Zainstaluj .NET 8 SDK, potem:
`dotnet run --project src/GlassBrowserUltimate`

## Pierwszy test
Otwórz Spotify (kafelek na stronie startowej), zaloguj się i włącz utwór.
