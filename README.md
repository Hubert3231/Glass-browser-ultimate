# Glass Browser Ultimate 1.6

Przeglądarka na **C# + WebView2** (Chromium z Windows): szklany wygląd, mało RAM-u, bloker reklam i trackerów, grupy kart,
tłumacz stron, czytnik PDF, rozmowy przez komunikatory i dużo personalizacji.

**Autor:** [Hubert3231](https://github.com/Hubert3231) · stworzone z pomocą **Claude AI** (Anthropic).

## Pobieranie (Releases)
Po każdym wysłaniu kodu na `main` w zakładce **Releases** pojawiają się dwa pliki do wyboru:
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

## Nowości (druga wersja 1.0)
- **Menedżer ciasteczek** (`gb://cookies`): lista według stron, wyszukiwanie, usuwanie pojedynczych, całych stron i wszystkich.
- **Menedżer uprawnień stron** (`gb://permissions`): kamera, mikrofon, lokalizacja, powiadomienia – Zezwól / Zablokuj / Pytaj.
- **Tryb HTTPS** z ostrzeżeniem jak w Chrome: zły certyfikat albo brak HTTPS pokazuje czerwoną stronę z pytaniem, czy wejść.
  Ochrona przed śledzeniem silnika (4 poziomy) i wbudowany SmartScreen dla złośliwych stron.
- **Profile**: osobne ciasteczka i konta w jednym oknie (karty z kolorową kropką).
- **Karty boczne** (jak w Zen i Arc): pionowy panel, zwijany do ikon, przeciąganie kart, grupy.
- **Edytor własnych motywów** z podglądem na żywo, eksportem i importem.
- **Mini odtwarzacz mediów**: okno z okładką, tytułem, postępem i przyciskami (Spotify, YouTube i inne).
- **Automatyczne aktualizacje**: pasek z pytaniem „Pobrać?”, pobieranie z GitHub Releases i instalacja.

## Jak zbudować
Wrzuć projekt na GitHuba (gałąź `main`). Workflow „Build Glass Browser Ultimate” zbuduje instalator i wersję
przenośną i opublikuje je w **Releases**. Pliki są samodzielne (nie wymagają .NET); potrzebny jest tylko WebView2 Runtime
(jest w Windows 11 i w nowszych Windows 10 razem z Edge).

Lokalnie: .NET 8 SDK, potem `dotnet run --project src/GlassBrowserUltimate`.
