# Glass Browser Ultimate 1.0

Przeglądarka na **C# + WebView2** (Chromium z Windows): szklany wygląd, mało RAM-u, bloker reklam i trackerów, grupy kart,
pobieranie, zakładki, rozszerzenia i dużo personalizacji.

## Co potrafi
- **11 motywów**: Kryształ (domyślny, lekko przezroczysty), Szkło ciemne, Matowe szkło, Zmierzch, Ocean, Las, Sakura, Biały, Czarny, Nord, Mocha.
  Własny kolor akcentu, przezroczystość szkła, tło okna (akryl / mika / brak), gęstość paska.
- **Style kart**: okrągłe, półkwadratowe, klasyczne. Szerokość kart, przypinanie, wyciszanie, favicony.
- **Ikony w aplikacji do wyboru**: Fluent, Kolorowe, Minimalne, Pogrubione.
- **Grupowanie kart** (nazwa, kolor, zwijanie), animacje kart i paska ładowania.
- **Bloker reklam i trackerów**: listy domen (wbudowane + EasyList, EasyPrivacy, uBlock, Peter Lowe, polskie reklamy – pobierane
  w Ustawieniach), własne reguły, filtr kosmetyczny, reklamy YouTube, usuwanie parametrów śledzących, sygnał GPC/DNT,
  wyjątki dla stron (ikona tarczy w pasku adresu).
- **Pobieranie**: własny panel (pauza, wznawianie, anulowanie, otwieranie, folder), wybór folderu, pytanie o miejsce zapisu.
- **Zakładki**: pasek zakładek, gwiazdka (Ctrl+D), zmiana nazwy i adresu, import/eksport HTML, menedżer zakładek.
- **Historia**, **karty prywatne** (Ctrl+Shift+N), **przywracanie kart**, **wyszukiwanie na stronie** (Ctrl+F),
  tłumacz strony, zrzut ekranu, narzędzia deweloperskie, usypianie nieużywanych kart.
- **Wyszukiwarka do wyboru**: DuckDuckGo (domyślna), Google, Bing, Brave, Ecosia, Startpage, Qwant, Yahoo lub własna.
- **Rozszerzenia**: rozpakowane rozszerzenia Chromium (Ustawienia → Rozszerzenia). Sklep Chrome nie jest podłączony.
- **Strony wewnętrzne**: `gb://settings`, `gb://bookmarks`, `gb://history`.

## Skróty
Ctrl+T nowa karta · Ctrl+Shift+N prywatna · Ctrl+W zamknij · Ctrl+Shift+T przywróć · Ctrl+L adres · Ctrl+D zakładka ·
Ctrl+F szukaj · Ctrl+J pobieranie · Ctrl+H historia · Ctrl+, ustawienia · Ctrl+1..9 przełącz kartę · F12 narzędzia

## Jak zbudować
Wrzuć projekt na GitHuba (gałąź `main`). Workflow „Build Glass Browser Ultimate” zbuduje `GlassBrowserUltimate.exe`
i opublikuje go w **Releases**. Plik jest samodzielny (nie wymaga .NET), potrzebny jest tylko WebView2 Runtime
(jest w Windows 11 i w nowszych Windows 10 razem z Edge).

Lokalnie: .NET 8 SDK, potem `dotnet run --project src/GlassBrowserUltimate`.

Dane użytkownika leżą w `%LOCALAPPDATA%\GlassBrowserUltimate`.
