# Glass Browser Ultimate 1.0

Przeglądarka na **C# + WebView2** (Chromium z Windows): szklany wygląd, mało RAM-u, bloker reklam i trackerów, grupy kart,
tłumacz stron, czytnik PDF, rozmowy przez komunikatory i dużo personalizacji.

## Pobieranie (Releases)
- **GlassBrowserUltimate-Setup-x.y.z.exe** – zwykły instalator (bez uprawnień administratora, skróty w menu Start i na pulpicie).
- **GlassBrowserUltimate-Portable.exe** – wersja przenośna: nic nie instaluje, dane trzyma w folderze
  `GlassBrowserUltimate-Data` obok pliku exe (możesz ją nosić na pendrive).

## Co potrafi
- **11 motywów**, własny kolor akcentu, przezroczystość szkła, tło okna (akryl / mika / brak).
- **Ikony nawigacji w stylu Brave** (cienkie, liniowe) oraz zestawy: Fluent, Kolorowe, Minimalne, Pogrubione.
- **Karty**: okrągłe, półkwadratowe, klasyczne; **przeciąganie i zmiana kolejności**, przypinanie, wyciszanie, ikony stron.
- **Grupy kart jak w Brave**: kolorowa pastylka z nazwą, edytor nazwy i koloru, zwijanie, „nowa karta w grupie”,
  przeciągnij kartę do grupy albo z niej.
- **Bloker reklam i trackerów** (listy filtrów, własne reguły, filtr kosmetyczny, reklamy YouTube, parametry śledzące).
- **Tłumacz stron** (przycisk w pasku adresu, Ctrl+Shift+L, język i tłumaczenie automatyczne w ustawieniach).
- **Czytnik PDF** (wbudowany: drukowanie, zapis, powiększanie); Ctrl+O otwiera plik z dysku.
- **Komunikatory**: Messenger, WhatsApp, Discord, Teams, Meet, Zoom… – kamera, mikrofon i powiadomienia bez pytania
  (do wyłączenia), karty komunikatorów nie są usypiane, bloker ich nie psuje.
- **Zakładki**: ikony stron, foldery, zmiana nazwy i adresu, edytor po kliknięciu gwiazdki, import/eksport HTML.
- **Pobieranie** z własnym panelem, **historia**, karty prywatne, przywracanie kart, wyszukiwanie na stronie.
- **Powitanie** przy pierwszym uruchomieniu i ładne okno „O programie”.
- **Strona startowa**: nazwa przeglądarki (do wyłączenia), zegar, wyszukiwarka, kafelki z ikonami, tapety.
- **Rozszerzenia** (rozpakowane rozszerzenia Chromium).

## Jak zbudować
Wrzuć projekt na GitHuba (gałąź `main`). Workflow „Build Glass Browser Ultimate” zbuduje instalator i wersję
przenośną i opublikuje je w **Releases**. Pliki są samodzielne (nie wymagają .NET); potrzebny jest tylko WebView2 Runtime
(jest w Windows 11 i w nowszych Windows 10 razem z Edge).
 W storzeniu przeglądarki pomógł claude ai

Lokalnie: .NET 8 SDK, potem `dotnet run --project src/GlassBrowserUltimate`.
