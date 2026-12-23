# Glass Browser Ultimate 3.5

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

## Nowości w 1.7
- **Wiele okien** (Ctrl+N), nowe okno prywatne (Ctrl+Shift+N), „Przenieś do nowego okna” w menu karty.
- **Import zakładek** z Chrome, Edge, Brave, Vivaldi i Opery (razem z folderami) oraz z pliku HTML (np. z Firefoksa).
- **Podpowiedzi w pasku adresu** (zakładki, historia, szybkie wyszukiwanie; strzałki + Enter).
- **Pasek zakładek**: zawsze / tylko na stronie startowej / nigdy (Ustawienia, menu ⋯ albo Ctrl+Shift+B).
- **Pobieranie i mini odtwarzacz** otwierają się jako panele z prawej strony okna i zmieniają kolory razem z motywem.
- Pewniejszy **mini odtwarzacz** (wykrywa odtwarzanie i pauzę z samej strony).
- Zmiana nazwy zakładki wprost z menu prawego przycisku.

## Podpisywanie programu (opcjonalne)
Bez podpisu Windows (SmartScreen) może ostrzegać przy pobieraniu i instalacji. Workflow podpisze plik exe i instalator
automatycznie, jeśli dodasz sekrety w repozytorium (Settings → Secrets and variables → Actions):
- `SIGN_PFX_BASE64` – certyfikat kodu w formacie PFX zakodowany w Base64 (w PowerShellu: `[Convert]::ToBase64String([IO.File]::ReadAllBytes("cert.pfx"))`),
- `SIGN_PFX_PASSWORD` – hasło do pliku PFX.

Certyfikat trzeba zdobyć u wystawcy (płatny certyfikat OV/EV albo usługi typu Azure Trusted Signing czy SignPath dla projektów open source).
Reputacja SmartScreen narasta z czasem, nawet po podpisaniu.

## Nowości w 1.8
- **Kafelki na stronie startowej** (jak w Vivaldi): pogoda, notatki, zadania, kalendarz, statystyki blokera i zakładki.
  „Dostosuj kafelki” na stronie startowej: dodawanie, usuwanie i przeciąganie. Pogoda korzysta z open-meteo.com (bez klucza).
- **Nowy wygląd list wyboru** w Ustawieniach (własne rozwijane listy, wyszukiwarki jako karty z ikonami).
- **Okno zakładki i grupy kart** jako zwykłe okna: nazwę da się zmienić, folder wybierasz z listy.
- **Aktualizacje**: sprawdzanie wszystkich wydań (nie tylko „latest”) i komunikat, gdy brakuje pliku dla Twojej wersji.
- Workflow przerywa się, jeśli w wydaniu zabraknie instalatora albo wersji Portable.

## Nowości w 1.9
- **Nowe menu ⋯**: krótki, przewijany panel z prawej strony. Na górze skróty (nowa karta, okno, okno prywatne), potem najczęstsze
  pozycje, a reszta jest w zwijanych sekcjach (Strona, Zakładki i dane, Profile i karty prywatne).
- **Dwa nowe motywy**: „Szyba” (prawie całkiem przezroczysty) i „Matowy szron” (lekko matowy, jasny).
- **Pobieranie bez ostrzeżenia Windows** (dla własnego użytku): zob. niżej.

## Pobieranie bez ostrzeżenia SmartScreen
Ostrzeżenie pojawia się, bo plik jest niepodpisany i pobrany przeglądarką (dostaje znacznik „z internetu”). Obejścia na własnym komputerze:
- **PowerShell (najprościej)** – pobiera i uruchamia najnowszy instalator bez tego znacznika:
  `irm https://raw.githubusercontent.com/Hubert3231/Glass-browser-ultimate/main/scripts/install.ps1 | iex`
  Wersja Portable: `& ([scriptblock]::Create((irm https://raw.githubusercontent.com/Hubert3231/Glass-browser-ultimate/main/scripts/install.ps1))) -Portable`
- **Odblokowanie pliku**: prawy przycisk na pobranym pliku → Właściwości → zaznacz „Odblokuj” → OK (albo `Unblock-File plik.exe`).
- **Aktualizacje z poziomu programu** pobierają pliki bez tego znacznika, więc po pierwszej instalacji ostrzeżeń już nie będzie.

## Nowości w 2.0
- **Prawdziwe szkło**: Ustawienia → Wygląd → „Tło okna (szkło)”: akryl, mika, rozmycie, **całkowicie przezroczyste** lub jednolite,
  plus suwak **przyciemnienia szkła**. Rozmycie i przezroczystość działają też w **Windows 10** (od wersji 1803 akryl, wcześniej rozmycie).
  Motyw „Szyba” sam włącza tryb całkowicie przezroczysty.
- **Panele (menu ⋯, pobieranie, mini odtwarzacz)** zawsze przy prawej krawędzi okna, także w Windows 10.
- **Tapeta strony startowej**: galeria gotowych tapet oraz **własny obraz z dysku** z regulowanym przyciemnieniem.
- **Zgodność z logowaniem Google** (włączona domyślnie): przeglądarka przedstawia się jak zwykły Edge.

## Nowości w 2.1
- **Przezroczyste okno w każdym motywie** (przełącznik w Ustawienia → Wygląd). Motywy jednolite też robią się półprzezroczyste.
- Naprawione puste „kratki” zamiast napisów w panelach przy prawej krawędzi (menu ⋯, pobieranie, odtwarzacz).
- Pewniejsze ponowne włączanie efektu szkła po zmianie motywu.
- Skrypt `scripts/make-certificate.ps1`: tworzy własny certyfikat do podpisywania programu i ustawia sekrety.

## Własny certyfikat (podpis programu na Twoich komputerach)
Uruchom w PowerShellu `scripts/make-certificate.ps1`. Skrypt tworzy certyfikat u Ciebie (klucz prywatny nie opuszcza komputera),
dodaje go do zaufanych i ustawia sekrety `SIGN_PFX_BASE64` oraz `SIGN_PFX_PASSWORD` (przez GitHub CLI lub ręcznie). Od następnego buildu
exe i instalator są podpisane. Jest to certyfikat samopodpisany: u Ciebie pokaże zweryfikowanego wydawcę, na cudzych komputerach
Windows nadal uzna wydawcę za nieznanego (do tego potrzebny jest płatny certyfikat).

## Nowości w 2.2
- Diagnostyka szkła w Ustawieniach (linia „Stan szkła”), bezpieczniejsze domyślne ustawienia w Windows 10 i poprawione ponowne włączanie efektu.
- Poradnik certyfikatu: `PORADNIK-CERTYFIKAT.md`.

## Nowości w 2.3
- **Prawdziwy pełny ekran** (YouTube i inne): sam film na całym monitorze, bez pasków, ramki i paska zadań. F11 przełącza pełny ekran okna.
- **Styl Air** (Ustawienia → Wygląd → Styl interfejsu): spokojny, pastelowy wygląd inspirowany Operą Air – motywy „Air – dzień/noc”,
  karty z boku, pływający pasek adresu, miękkie zaokrąglenia oraz kafelki: **Oddech**, **Dźwięki relaksu**, **Skupienie** (25/5 min).
- Karty w tle przechodzą w tryb oszczędzania pamięci (mniej RAM-u).

## Nowości w 2.4
- **Styl Air odnowiony** (wzorowany na Operze Air): szklany, półprzezroczysty pasek z pastelowym odcieniem, cienki pasek narzędzi,
  pływający pionowy pasek ikon po lewej, duża centralna wyszukiwarka z ikoną silnika i spokojna tapeta-pejzaż
  (Zielone wzgórza, Fioletowy zmierzch, Spokojne morze – dostępne w galerii tapet).
- **Kafelki**: nowy kalkulator, stoper (z okrążeniami) i minutnik na dowolny czas; spójne ikony; płynne przeciąganie z animacją.
- **Zakładki**: przeciąganie, by zmienić kolejność na pasku i na stronie `gb://bookmarks`.

## Nowości w 2.5
- **Pasek zakładek**: przeciągaj folderami i zakładkami w dowolną kolejność (wspólna kolejność, znacznik miejsca, „duch” przeciąganego elementu);
  upuść zakładkę na środek folderu, by ją tam schować, lub przeciągnij ją z menu folderu z powrotem na pasek.
- **Karty**: płynniejsza animacja przesuwania (sąsiednie karty ustępują, upuszczona karta łagodnie osiada).
- **Kafelki**: zmiana rozmiaru myszą (uchwyt w rogu: wąskie, szerokie, wysokie), płynne przeciąganie, nowe kafelki
  **Przypomnienia / budzik** (powiadomienie z dźwiękiem, także po zamknięciu karty; powtarzanie codziennie) i **Moje zakładki**
  (wybrane zakładki jako kafelki oraz foldery).
- **Strona startowa**: wybór położenia wyszukiwarki i zegara (środek, góra, dół, lewo, prawo) oraz delikatne animacje wyszukiwarki.
- **Pasek narzędzi**: własny układ przycisków (np. pobieranie po lewej, odśwież po prawej) – Ustawienia → Pasek narzędzi.
- **Panel boczny jak w Zen**: zakładki i foldery nad listą kart, przycisk „+” do dodawania bieżącej strony.
- Animacja pola adresu przy kliknięciu.

## Nowości w 2.6
- **Panele** (menu, pobieranie, mini odtwarzacz) otwierają się przy własnym przycisku i po jego stronie okna – także po przeniesieniu przycisku na lewo.
- **Podpowiedzi**: prostsza lista w pasku adresu (ikona, tytuł, domena) oraz podpowiedzi pod polem wyszukiwania na stronie startowej (także gdy wyszukiwarka jest na dole – lista otwiera się w górę).
- **Kafelki ulubionych stron** na stronie startowej można przeciągać (kolejność jest zapamiętywana).
- **Komunikatory**: linki klikane w Messengerze, WhatsAppie itd. otwierają się w nowej karcie (opcja w Ustawieniach); linki l.facebook.com są odpakowywane.
- **Pasek narzędzi**: edytor z ikonami, podglądem układu, strzałkami ◀ ▶ i ukrywaniem; nowe przyciski (Pełny ekran, Nowa karta); regulowana szerokość paska adresu.
- **Dźwięk w tle**: karty z dźwiękiem (i przez 10 min po jego zakończeniu) nie są usypiane ani oszczędzane; opcjonalne wyłączenie spowalniania kart w tle.

## Nowości w 2.7
- **Menu i inne panele po prawej stronie**: pozycja liczona z rzeczywistego rozmiaru okna panelu – koniec z przesunięciem w lewo (także przy skalowaniu ekranu na laptopie).
- **Okno „Dodaj kafelek”** przewija się (kółkiem i paskiem), więc można wybrać każdy kafelek.
- **10 nowych kafelków**: Zegar światowy, Zegar analogowy, Odliczanie do daty, Postęp roku, Myśl dnia, Kursy walut (NBP), Licznik, Losowanie, Konwerter jednostek, Generator haseł.
- Listy rozwijane i pola daty na stronach przeglądarki dopasowują się do jasnego/ciemnego motywu.

## Nowości w 2.8
- **Animowane tło strony startowej**: zorza, bąbelki, gwiazdy, śnieg, deszcz, fale, świetliki (Ustawienia → Strona startowa).
- **Własne strony zamiast „ulubionych”**: dodajesz, zmieniasz nazwę i adres (✎), usuwasz i przeciągasz kafelki stron.
- **Profile na pasku narzędzi**: przycisk z awatarem profilu karty i menu „Nowa karta w profilu…” (Ustawienia → Pasek narzędzi).
- **Panel boczny**: szerokość zmieniasz przeciągając krawędź (dwuklik zwija/rozwija), ładniejsze karty, przycisk zamknięcia po najechaniu.
- **Kafelki**: wybór rozmiaru z listy (mały, szeroki, wysoki, duży, panorama…) i płynny uchwyt z podglądem docelowego rozmiaru.
- **Ikony**: usunięte zestawy czcionkowe; zostały wektorowe style: Liniowe, Cienkie, Grube, Dwukolorowe, Akcentowe. Przyciski okna nie dublują się.
- **Ikona aplikacji** (okno i pasek zadań): 7 wariantów.
- **Kształty kart**: pigułka, bąbel, kwadratowe, mini, liść, wysokie (oprócz okrągłych, półkwadratowych i klasycznych).
- **Własne motywy**: dodatkowe kolory tekstu, pasków, pól, kart i menu.
- Upuszczenie linku na „+” otwiera go w nowej karcie.

## Nowości w 2.9
- **Szkło w Windows 11**: domyślnie ta sama sprawdzona metoda co w Windows 10; Akryl i Mika (systemowe) tylko na życzenie, z automatycznym zapasem. Czytelne nazwy rodzajów szkła; ostrzeżenie, gdy w Windows wyłączone są efekty przezroczystości.
- **Ikona aplikacji**: ta sama grafika w innych kolorach (niebieska, turkusowa, zielona, żółta, pomarańczowa, czerwona, różowa, fioletowa, czarno-biała).
- **Ikona profilu** na pasku: sylwetka z kolorową kropką profilu.
- **Brak internetu**: własna strona z komunikatem i podpowiedziami; po powrocie sieci strona otwiera się sama.
- **Płynność**: animowane otwieranie paneli, płynne podświetlenia, płynne przejścia na stronach wewnętrznych, włączone płynne przewijanie i rasteryzacja GPU, respektowanie ustawienia Windows „ogranicz animacje”.
- **Wydania**: w wydaniu zostają tylko dwa pliki – Portable i Setup (usunięty zbędny trzeci plik exe).

## Nowości w 3.0
- **Szkło**: efekt jest od razu odświeżany po każdej zmianie ustawień i ponownie stosowany po pokazaniu okna; w Windows 11 „Automatycznie” używa Miki, a Akryl i rozmycie są do wyboru. Przycisk „Zastosuj szkło ponownie”.
- **Przyciski okna**: usunięty styl systemowy, który w Windows 11 rysował drugi komplet przycisków (minimalizacja, maksymalizacja, zamknięcie).
- **Ikona aplikacji**: kolory tworzone z oryginalnego logo wczytywanego prosto z zasobów programu.
- **Bezpieczeństwo**: nowa sekcja „Bezpieczeństwo” (przegląd ustawień z przyciskiem „Napraw wszystko”), ostrzeżenie przed pobraniem programów i skryptów, blokada wyskakujących okien bez kliknięcia, weryfikacja sumy SHA-256 i adresu pobieranych aktualizacji.

## Nowości w 3.1
- **Sklep rozszerzeń** (`gb://store`, menu → „Sklep rozszerzeń”): tapety, motywy kolorystyczne, gotowe układy panelu i dodatkowe funkcje (style i skrypty stron).
  Pliki pochodzą z repozytorium https://github.com/Hubert3231/Glass-store i są sprawdzane sumą SHA-256; skrypty wymagają zgody.
- **Styl Lumen** (zamiast Air): jasny, czysty wygląd z wyśrodkowanym polem adresu, nowe motywy „Lumen – jasny/ciemny”.
- **Lista czytelnicza**, **widok czytnika**, **raport prywatności** i **menu udostępniania** (przyciski do dodania na pasku narzędzi).
- Subtelna krawędź szkła wokół okna, dopracowane kafelki i karty na stronie startowej.
- Dokumentacja podpisywania aplikacji: `docs/PODPISYWANIE.md`; dodane pliki `LICENSE` i `SECURITY.md`.

## Nowości w 3.2
- **Styl Lumen dopracowany**: pasek narzędzi na górze, a pod nim pasek kart (pojawia się, gdy masz więcej niż jedną kartę), przyciski okna w pasku narzędzi,
  wyśrodkowane pole adresu pokazujące samą domenę (po kliknięciu rozszerza się i pokazuje pełny adres), postęp ładowania jako wypełnienie pola adresu,
  płaskie karty o równej szerokości z przyciskiem zamknięcia po najechaniu, jasny i ciemny motyw w neutralnych szarościach.
- **Przegląd kart** (Ctrl+Shift+A albo przycisk na pasku): siatka miniatur wszystkich kart z płynną animacją.
- **Przycisk panelu bocznego** na pasku narzędzi (przełącza karty u góry i z boku).
- **Strona startowa Lumen**: sekcje „Ulubione”, „Raport prywatności” i „Lista czytelnicza”.
- **Sklep**: nowy rodzaj rozszerzeń „Ulubione” (paczki stron dodawane do kafelków startowych); układ „Styl Lumen” do szybkiego przełączania.

## Nowości w 3.3
- **Lumen**: szerszy pasek adresu (do 960 px, przy kliknięciu rozszerza się jeszcze bardziej), panel boczny równo z krawędziami okna i paska narzędzi.
- **Kształt paska wyszukiwania** (Ustawienia → Pasek narzędzi): kapsuła, zaokrąglony, łagodny, prosty – dotyczy paska adresu, podpowiedzi i pola na stronie startowej.
- **Podpowiedzi** wyrównane dokładnie do paska adresu (ta sama szerokość i krawędzie, także po rozszerzeniu paska).
- **Strona startowa Lumen jest edytowalna**: przycisk „Dostosuj stronę” – widoczność i kolejność sekcji (Ulubione, Raport prywatności, Lista czytelnicza, Kafelki),
  pole wyszukiwania (włącz/wyłącz, położenie, kształt), zegar, tytuł i animowane tło. W Lumen pole wyszukiwania jest domyślnie włączone.
- **Sklep**: widać, które rozszerzenia są włączone lub w użyciu (znaczniki „Włączone”, „W użyciu”, „Dodane”, pasek „Aktywne teraz”).

## Nowości w 3.4
- **Paleta poleceń** (Ctrl+Shift+P lub Ctrl+K, także przycisk na pasku): jedno pole do szukania kart, zakładek, historii, listy czytelniczej i poleceń (ustawienia, sklep, kolekcje, zrzut, tryb skupienia…).
- **Tryb skupienia**: na zadany czas przeglądarka blokuje wybrane strony (lista w Ustawieniach), z odliczaniem i powiadomieniem na koniec.
- **Kolekcje kart**: zapisuj zestawy otwartych kart i otwieraj je jednym kliknięciem (`gb://collections`).
- **Zrzut ekranu strony** (zapis do Obrazów i do schowka) oraz **obraz w obrazie** dla wideo.
- **Zoom zapamiętywany osobno dla każdej strony.**
- **Motyw stron internetowych**: wymuś jasny lub ciemny wygląd stron, które to obsługują.
- **Kopia ustawień**: eksport i import wszystkich ustawień do pliku.
- Nowe przyciski na pasku narzędzi: paleta poleceń, zrzut ekranu, obraz w obrazie, tryb skupienia.

## Nowości w 3.5
- **Własne skróty klawiszowe** (Ustawienia → Skróty klawiszowe): zmieniaj, wyłączaj i przywracaj skróty ponad 30 poleceń; działają też, gdy kursor jest na stronie.
- **Nowy styl „Prisma”** (obok klasycznego i Lumen): kolorowe szkło, pływające paski, pigułkowe karty, animowane tło i efektowna strona startowa; motywy „Prisma – świt” i „Prisma – noc”.
- **Ustawienia uporządkowane**: sekcje pogrupowane (Wygląd, Strona startowa, Prywatność, Przeglądanie, System), podświetlenie aktualnej sekcji po lewej,
  **wyszukiwarka ustawień** (klawisz „/”), ustawienia przeniesione na właściwe miejsca (np. hasła i autouzupełnianie do prywatności).
- Edytory przeciągania (pasek narzędzi) w tym samym wyglądzie co reszta interfejsu.
- **Zapisz stronę jako PDF**, przywracanie zamkniętych kart w palecie poleceń.
- Usunięto zmianę koloru ikony aplikacji.
