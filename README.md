# PhotoTag

Aplikacja desktopowa (WPF, .NET 8) do szybkiego uzupełniania współrzędnych GPS zdjęć bez danych lokalizacji. Zdjęcia zapisane z lokalizacją dostają sufiks `_LOCPT` (podwójne kliknięcie w systemie otwiera je w aplikacji obsługującej ten sufiks).

## Funkcje

- Przeglądanie folderu z filtrami `.jpg/.jpeg/.tif/.tiff` — miniaturki, status GPS, data zdjęcia (EXIF `DateTimeOriginal` → `DateTimeDigitized` → data pliku, oznaczona „(plik)").
- **Łatwy start**: przy pierwszym uruchomieniu kreator „Jak zacząć” (też w menu Pomoc); „Otwórz folder…” lub przeciągnięcie folderu na okno; **„+ Dodaj folder…”** dołącza kolejne foldery do jednej listy; opcja **„z podfolderami”** (gdy wybrany folder ma zdjęcia tylko w podfolderach, program pyta, czy je wczytać); pasek postępu wczytywania z przyciskiem „Przerwij”; **„Wyczyść listę”** (też Plik → Wyczyść listę zdjęć) zamyka wszystkie foldery — pliki na dysku bez zmian. Przyciski i pola mają dymki z podpowiedziami. Pasek narzędzi składa się z grup, które przy zwężaniu okna przechodzą do nowej linii w całości; szerokość listy zdjęć zmienia się przeciągnięciem podziału między listą a mapą (zapamiętywana). Poradnik PDF dostępny w menu **Pomoc**.
- **Przewodnik krok po kroku** (Pomoc → Przewodnik krok po kroku…, też przycisk w kreatorze „Jak zacząć”; `MainWindow.Tour.cs`, `GuideWindow`): niemodalne okienko w rogu okna prowadzi przez wczytanie zdjęć → (opcjonalnie) ślad GPS / folder z telefonu → „Uzupełnij automatycznie” (pomijane, gdy nie ma czego uzupełnić) → wybór zdjęcia bez GPS → klik na mapie → zapis, w pętli aż do ostatniego zdjęcia. Właściwy przycisk ma pulsującą pomarańczową ramkę; przewodnik sam przechodzi dalej, gdy krok zostanie wykonany, i nie zabiera klawiatury (`Enter`, `N` działają). Przyciski „← Wstecz”, „Pomiń krok”, „Zakończ przewodnik”.
- **Duplikaty zdjęć** (Plik → Pomijaj duplikaty zdjęć, domyślnie włączone; `MainWindow.Duplicates.cs`): to samo zdjęcie w kilku wczytanych folderach (ta sama nazwa bez `_LOCPT`, ten sam aparat i te same dane obrazu JPEG — EXIF/GPS nie ma znaczenia; dla innych plików ta sama data EXIF lub rozmiar) jest pokazywane raz: zostaje kopia z GPS, a gdy żadna go nie ma — kopia z najwyższego folderu w hierarchii. Kopie z różnymi pozycjami (> 30 m) zostają wszystkie. Liczba pominiętych w pasku stanu.
- **Okno mieści się na ekranie**: rozmiar, położenie i maksymalizacja głównego okna są zapamiętywane; przy starcie dopasowywane do ekranu (odłączony monitor → okno wraca na ekran główny, za duże → docinane do obszaru bez paska zadań, mały ekran / skalowanie 125–150 % → start zmaksymalizowany). Pozostałe okna są docinane do 96 % obszaru roboczego, kreator „Jak zacząć” przewija się w pionie.
- **Filtr listy „Pokaż:”** — wszystkie / z lokalizacją / bez lokalizacji (nie jest zapamiętywany). Nawigacja (`N`, strzałki, duży podgląd, przejście po zapisie) działa w obrębie pokazanych zdjęć; licznik u góry podaje liczbę pokazanych. Mapa pokazuje tylko zdjęcia przepuszczone przez filtr.
- **Czas z numeru zdjęcia** (`Services/SequenceEstimator.cs`): zdjęcie bez GPS bez daty EXIF albo z datą wyraźnie odstającą od sąsiadów w numeracji (np. reset zegara) dostaje orientacyjny czas z sąsiednich numerów (`IMG_1233` → `IMG_1235`) tego samego modelu aparatu — interpolacja do 50 numerów i 12 h, przy sąsiedzie tylko z jednej strony do 5 numerów. Na liście `≈ 2024-05-10 10:10 (szac. z numeru: …)`, w liczniku „czas z numeru: N”, podpowiedź lokalizacji oznaczona „orientacyjnie”. Szacunek służy tylko do kolejności, sesji i podpowiedzi — nie jest zapisywany do pliku (czas ręczny ma pierwszeństwo).
- Sortowanie wg daty; panel pojedynczego zdjęcia z dużym podglądem (miniaturka/podgląd, kliknięcie otwiera powiększenie na cały panel prawy, zamknięcie kliknięciem lub `Esc`). W powiększeniu strzałki `←`/`→` (także `↑`/`↓`, `PgUp`/`PgDn`, spacja) przechodzą do poprzedniego/następnego zdjęcia z listy, `Home`/`End` — pierwsze/ostatnie; u dołu nazwa i numer zdjęcia.
- Mapa OpenStreetMap (Leaflet 1.9.4 w WebView2, lokalny host wirtualny `maphost`):
  - klik / przeciąganie markera = wybór współrzędnych,
  - wyszukiwanie miejsc i adresów (Nominatim, ważone aktualnym obszarem widoku),
  - **wyszukiwanie ulic** (Overpass API) — jeśli geokoder nie rozpozna frazy, rysowane są niebieskie linie odcinków ulic o pasującej nazwie w widocznym obszarze (do 50),
  - przełącznik warstw: mapa OSM / **satelita** (Esri World Imagery),
  - **Street View** (przycisk „Street View” na pasku mapy) — osadzony panel zastępujący mapę; powrót przyciskiem „← Mapa" lub `Esc`.
  - pole wyszukiwania rozpoznaje też współrzędne: `50.06, 19.94`, `50°03'41"N 19°56'12"E`, linki Google Maps (`@lat,lng`, `!3d…!4d…`, `?q=`), OSM (`#map=`), `geo:`,
  - **adres punktu** (reverse geocoding Nominatim) pod mapą i pod przyciskami,
  - **kierunek zdjęcia**: prawy klik = kierunek, w którym patrzył aparat (stożek); zapisywany jako `GPSImgDirection` (północ geograficzna), Street View otwiera się w tym kierunku; „Kierunek ✕” usuwa.
- **Ślad GPS** („Ślad GPS: Wczytaj…”): GPX, KML (`gx:Track`, Placemark z czasem), JSON z historii lokalizacji Google (`Records.json`, `Timeline.json` z telefonu, Semantic Location History). Pozycja = interpolacja między punktami śladu (luka ≤ 2 h) lub najbliższy punkt (≤ 10 min). Ślad rysowany na mapie (czerwona linia) tylko w okolicy dat zdjęć z listy (±12 h wokół każdego skupiska dat — pojedyncze zdjęcie ze złą datą nie wciąga śladu z całych miesięcy); wczytane pliki są pamiętane i wczytywane przy starcie, „Wyczyść” je usuwa.
- **Korekta zegara aparatu** („Zegar aparatu”): przesunięcie per aparat (EXIF `Make`/`Model`), np. `+01:00:00`. Uwzględniana strefa `OffsetTimeOriginal`, a bez niej strefa systemowa. „Kalibruj”:
  - 2 zaznaczone zdjęcia tej samej sceny z różnych aparatów → zrównanie czasu (korygowany aparat zdjęcia bez GPS),
  - 1 zdjęcie + punkt na mapie, gdzie je zrobiono → czas najbliższego punktu śladu GPS.
- **Źródło GPS**: zdjęcia z pozycją zapisaną przez aparat/telefon w chwili zrobienia (są znaczniki `GPSTimeStamp`/`GPSDateStamp`/`GPSAltitude`/`GPSProcessingMethod` itp.) oznaczone „📷 GPS z aparatu” i złotym kolorem na liście i mapie; pozycje dopisane przez PhotoTag (`GPSProcessingMethod = MANUAL` lub plik `_LOCPT`) — „GPS dodany”; same współrzędne bez innych znaczników — „GPS” (źródło nieznane).
- **Zdjęcia z GPS na mapie**: zielone (złote = GPS z aparatu) punkty (miniatura po najechaniu, klik = wybór zdjęcia) i fioletowa trasa w kolejności czasu; warstwy w przełączniku mapy.
- **Foldery referencyjne** (np. zdjęcia z telefonu, z podfolderami): ich zdjęcia z GPS służą tylko jako źródło podpowiedzi i interpolacji (niebieskie punkty), nie trafiają na listę.
- Sugestia lokalizacji przy wyborze zdjęcia bez GPS: ślad GPS → interpolacja między zdjęciami z GPS (Δ ≤ 2 h, także z folderów ref.) → najbliższe zdjęcie z GPS (Δ ≤ 12 h). Wybór zdjęcia (z listy lub klik punktu na mapie) tylko przesuwa mapę — powiększenie pozostaje takie, jak ustawił użytkownik.
- **Przesuwanie na osi czasu** (zdjęcia ze złą datą): przycisk „Ułóż kolejność…” (lub prawy klik na liście) otwiera osobny widok z dużymi miniaturami (3× większymi, bez dat i lokalizacji), ułożonymi wierszami w kolejności czasu. Przeciągnij dowolne zdjęcie na inne — lewa/prawa połowa kafelka decyduje, czy trafi przed, czy po nim; dostaje czas o 1 s przed/po tym zdjęciu (gdy brak miejsca — równomiernie między sąsiadami). „Cofnij” (Ctrl+Z) cofa 4 ostatnie przesunięcia. Na liście głównej: `Alt+↑`/`Alt+↓` przesuwa o jedną pozycję; prawy klik → „Ustaw datę i godzinę…” (grupa zachowuje odstępy) / „Przywróć datę z EXIF”. Czas ręczny (oznaczony „ręcznie”) zastępuje datę EXIF i korektę zegara przy sortowaniu, sesjach, śladzie GPS i interpolacji; jest pamiętany w ustawieniach do zapisu — przy zapisie lokalizacji trafia do pliku. Po przesunięciu (przeciągnięcie w „Ułóż kolejność”, `Alt+↑/↓`, menu) program pyta, czy skopiować pozycję od najbliższego sąsiada z GPS z tego samego dnia — „Tak” = poprzednie, „Nie” = następne zdjęcie (w pytaniu nazwa, godzina, współrzędne i odległość między nimi); zgoda od razu zapisuje pozycję i poprawiony czas do pliku `_LOCPT` (cofanie: `Ctrl+Z`). Pytania nie ma przy zdjęciach z GPS z aparatu, gdy w tym dniu sąsiad nie ma GPS albo gdy zdjęcie już ma jego pozycję.
- **Filmy** (MP4, MOV, M4V, 3GP) są na liście razem ze zdjęciami (znacznik „▶ film”): miniatura i podgląd to klatka z systemowego podglądu Windows (jak w Eksploratorze; bez kodeka, np. HEVC, pokazywana jest ikona). Czas i lokalizacja są czytane z metadanych QuickTime (`mvhd`, `udta/©xyz`, klucze Apple `creationdate` / `location.ISO6709`). Zapis tworzy `film_LOCPT.mp4` z lokalizacją (`©xyz` + klucz Apple, jeśli plik go używa) i czasem z listy (z korektą zegara / czasem ręcznym) w `mvhd`/`tkhd`/`mdhd` i `creationdate`; obraz i dźwięk są kopiowane bez przekodowania. Pofragmentowane MP4 nie są obsługiwane.
- **Sesje**: lista grupowana po przerwie w czasie (domyślnie 30 min); „zaznacz” w nagłówku lub `G` zaznacza całą sesję. Wiele zdjęć: Ctrl/Shift + klik.
- **Miejsca**: ulubione (★ Zapisz) i ostatnio użyte (automatycznie po zapisie); kopiuj/wklej punkt (Ctrl+C / Ctrl+V — współrzędne, link Google Maps/OSM lub adres).
- Zapis GPS:
  - zapis tylko współrzędnych (+ kierunku i znacznika `GPSProcessingMethod = MANUAL`; piksele bez zmian), orientacja EXIF zachowana,
  - zapisywany jest też czas z listy (z korektą zegara / czasem ręcznym) w `DateTimeOriginal`, `CreateDate` i `ModifyDate`, z `Software = PhotoTag` — po ponownym wczytaniu korekta zegara aparatu nie jest doliczana drugi raz (w filmach znacznik `©too`); czas tylko z daty pliku nie jest zapisywany,
  - EXIF poprawiany po zapisie dla telefonów (Android/iOS odrzucają niezgodne pliki): wpisy IFD posortowane wg tagu, `GPSVersionID = 2.3.0.0`, współrzędne jako `st/1 min/1 sek·10000/10000`,
  - nazwa: `foto.jpg` → `foto_LOCPT.jpg`; edycja już oznaczonego pliku `_LOCPT` nadpisuje go po potwierdzeniu,
  - przy istniejącym `foto_LOCPT.jpg` — pytanie o nadpisaniu,
  - zapis przez plik tymczasowy `.tmp` + przeniesienie (atomowościowo bezpieczne),
  - zapis do wszystkich zaznaczonych zdjęć albo (checkbox) wszystkich bez GPS,
  - „Uzupełnij automatycznie” — wszystkie zdjęcia bez GPS ze śladu GPS lub interpolacji,
  - **Cofnij** (Ctrl+Z) — przywraca stan sprzed ostatnich zapisów (kopie w `%TEMP%\PhotoTag\undo`, czyszczone przy starcie),
  - „usuń oryginał po zapisie” (domyślnie wyłączone, niezapamiętywane) — przy zaznaczaniu ostrzeżenie o ryzyku utraty danych z potwierdzeniem (domyślnie „Nie”); oryginał trafia do kopii cofania i da się go przywrócić tylko do zamknięcia programu,
  - po zapisie automatycznie zaznaczane jest kolejne zdjęcie bez GPS.
- **Kopiowanie lokalizacji między zdjęciami**: prawy klik na zdjęciu z GPS → „Kopiuj lokalizację z …” (`Ctrl+Shift+C`), potem zaznacz inne zdjęcia → „Wklej lokalizację … do zaznaczonych” (`Ctrl+Shift+V`). Kopiowany jest punkt i kierunek; po potwierdzeniu zapis od razu (jak `Enter`, z cofaniem). `Ctrl+C`/`Ctrl+V` dalej kopiuje punkt mapy jako tekst przez schowek.
- **Usuwanie**: `Del` lub prawy klik → „Usuń” zmienia nazwę zaznaczonych plików na `…jpg.bak` (np. `IMG_1.jpg.bak`; gdy zajęte — `IMG_1.jpg.2.bak`) i zdejmuje je z listy. Przy pliku `_LOCPT` tak samo zmieniany jest jego oryginał, żeby nie wrócił na listę. Przywrócenie: usuń `.bak` z nazwy i odśwież folder.
- Opis zdjęcia: pole „Opis” nad przyciskami — `Enter` (lub kliknięcie gdzie indziej) zapisuje, `Esc` anuluje. Opisy trafiają do pliku `opisy.json` w folderze ze zdjęciami (`{ "nazwa pliku": "opis" }`); na liście widać je kursywą, w dużym podglądzie u dołu. Opis przechodzi na kopię `_LOCPT` po zapisie lokalizacji.
- Skróty (działają też przy fokusie na mapie): `Enter` zapis, `Del` usuń (→ `.bak`), `N` / `Shift+N` następne/poprzednie bez GPS, `G` sesja, `S` Street View, `Ctrl+C`/`Ctrl+V`, `Ctrl+Shift+C`/`Ctrl+Shift+V` lokalizacja zdjęcia → zaznaczone, `Ctrl+Z`, `Alt+↑`/`Alt+↓` przesunięcie na osi czasu, `Esc`.
- Ustawienia (otwarte foldery, „z podfolderami”, ślady, foldery ref., zegary, miejsca, ręczne czasy zdjęć, pomijanie duplikatów, szerokość listy, położenie okna): `%APPDATA%\PhotoTag\settings.json`.

## Uruchomienie

Gotowy plik exe (self-contained, bez instalacji .NET; wymaga WebView2 Runtime):

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o bin/publish
```

Folder `Assets` musi leżeć obok `PhotoTag.exe`. Uruchomienie ze źródeł:

```powershell
dotnet run
```

Wymaga .NET SDK 8 oraz połączenia z internetem (kafelki mapy, Nominatim, Overpass).

## Architektura

- `Models/PhotoItem.cs` — model zdjęcia (INPC): status i źródło GPS, czas po korekcie zegara (lokalny/UTC), sesja, miniaturka.
- `Services/ExifService.cs` — odczyt/zapis EXIF (`ExifLibNet`): `GeoPoint`, `ReadInfo` (GPS i jego źródło, kierunek, data, strefa, aparat), `WriteGps` (z markerem `GPSProcessingMethod = MANUAL`) i poprawką `TiffFixer`, konwersja stopnie–DMS (clamp ujemnych sekund).
- `Services/TiffFixer.cs` — poprawka zapisanego EXIF w miejscu: sortowanie wpisów IFD, `GPSVersionID`, czytelne wymierne współrzędne.
- `Services/TrackStore.cs` — ślady GPS (GPX/KML/JSON Google), wyszukiwanie pozycji po czasie UTC.
- `Services/SettingsService.cs` — trwałe ustawienia (JSON w `%APPDATA%`).
- `Services/Imaging.cs` — dekodowanie miniatur/podglądów z uwzględnieniem orientacji EXIF; klatki filmów przez `IShellItemImageFactory`.
- `Assets/map.html` — mapa: warstwy, wyszukiwanie, komunikacja z WPF przez `window.chrome.webview.postMessage` / `setView(lat,lng,zoom)`.
- `Services/VideoService.cs` — odczyt i zapis metadanych MP4/MOV (drzewo atomów moov, korekta `stco`/`co64`).
- `Services/SequenceEstimator.cs` — orientacyjny czas zdjęć bez GPS z numeru w nazwie pliku (sąsiedzi tego samego aparatu, wykrywanie odstających dat EXIF).
- `Services/FolderPicker.cs` — systemowe okno wyboru folderu.
- `MainWindow.Folders.cs` — wiele folderów, podfoldery, wczytywanie z postępem i przerwaniem; `MainWindow.Start.cs` + `StartWindow` — kreator „Jak zacząć”.
- `docs/PhotoTag-poradnik.pdf` — poradnik użytkownika (kopiowany obok exe, otwierany z menu Pomoc).
- `MainWindow.Timeline.cs` — ręczny czas zdjęć: wstawianie na osi czasu, cofanie (4 kroki), `Alt+↑/↓`, menu kontekstowe.
- `OrderWindow.xaml(.cs)` — widok „Ułóż kolejność”: siatka dużych miniatur, przeciąganie z linią wstawienia, cofanie.
- `MainWindow.xaml(.cs)` — UI, sugerowanie punktów, zapis zbiorczy, zarządzanie trybami ( mapa / Street View / powiększenie). WebView2 jest natywnym HWND i wypada NAD elementami WPF — nakładki wymagają zwijania panelu mapy (`MapView.Visibility`).

## Ograniczenia

- Street View osadzony przez mapę Google bez klucza API (nawigacja top-level WebView2); przy pierwszym użyciu może pojawić się zgoda cookies Google.
- Rozszerzenia inne niż JPEG/TIFF (np. RAW) nie są obsługiwane.
- HEIC nieobsługiwany.
## Autor i licencja

Autor: Tomasz Kuehn. Wersja programu ustawiana jest w `PhotoTag.csproj` (`<Version>`) i widoczna w tytule okna oraz w menu **Pomoc → O programie…** (razem z pełnym tekstem licencji i listą komponentów zewnętrznych).

Program udostępniany na licencji MIT — zob. plik [LICENSE](LICENSE). Dane map: © współtwórcy OpenStreetMap (ODbL); zdjęcia satelitarne: © Esri.

## Instalator (Windows 10/11 x64)

```powershell
powershell -ExecutionPolicy Bypass -File installer\build-installer.ps1
```

Wynik: `installer\output\PhotoTag-<wersja>-setup.exe` (wersja z `<Version>` w `PhotoTag.csproj`). Wymaga Inno Setup 6 (`winget install JRSoftware.InnoSetup`). Instalator zawiera .NET (nie trzeba go instalować osobno), pozwala wybrać instalację dla wszystkich lub tylko dla siebie i — gdy brak — pobiera Microsoft Edge WebView2 Runtime.
