# Wygoda

[English](README.md) | [Strona moda](https://pikselyt.github.io/silksong-qol/pl/)

Mod do gry Hollow Knight: Silksong. Drobne ułatwienia, każde z osobnym przełącznikiem w menu gry.

![Hornet na ławce po użyciu powrotu do ławki](strona/img/lawka.jpg)

| Menu pauzy | Zestawy narzędzi | Mapa |
|---|---|---|
| ![Powrót do ławki w menu pauzy](strona/img/pauza.jpg) | ![Numery zestawów nad herbem](strona/img/zestawy.jpg) | ![Nitki na skończonych lokacjach i złoty romb przy rzeczy do zebrania](strona/img/mapa.jpg) |

## Co robi

| Opcja | Domyślnie | Co robi |
|---|---|---|
| **Powrót do ławki** | Włączone | Druga pozycja w menu pauzy, zaraz pod „Kontynuuj”. Przenosi na ostatnią ławkę z takim skutkiem jak wyjście do menu i wczytanie gry: postęp się zapisuje, przeciwnicy i rzeczy tymczasowe wracają, jedwab liczy się od zera. Trwa około sekundy zamiast ośmiu. |
| **Powrót skrótem** | Wyłączone | To samo bez otwierania menu: przytrzymaj F4 przez sekundę. |
| **Szybkie dialogi** | Wyłączone | Przytrzymaj przycisk przewijania, żeby przelecieć przez całą rozmowę, puść, żeby się zatrzymać. Mod nigdy nie odpowiada za Ciebie na pytania. |
| **Skończone lokacje na mapie** | Wyłączone | Delikatne jedwabne nitki na lokacjach, w których wszystko jest zebrane, a każde wyjście odkryte. |
| **Rzeczy do zebrania na mapie** | Wyłączone | Złoty romb w miejscu, w którym coś jeszcze leży. |
| **Zestawy narzędzi** | Włączone | Trzy zestawy na każdy zapis gry, z herbem i wszystkimi narzędziami. |
| **Bez osłabienia na początku** | Wyłączone | Pomija sceny w pierwszych lokacjach, w których Hornet może tylko powoli iść. |
| **Sprint od początku** | Wyłączone | Sprint działa, zanim zdobędziesz tę zdolność. |

**Możliwe spoilery:** obie opcje mapy zmieniają odkrywanie świata, dlatego są osobne i domyślnie wyłączone. Romb zdradza kryjówki. Dwie ostatnie opcje zmieniają początek zaplanowany przez twórców, więc przy pierwszym przejściu gry zostaw je wyłączone.

**Jak używać zestawów:** usiądź na ławce i otwórz ekran herbu. Klawisze 1, 2 i 3 zakładają zestaw, a przytrzymane zapisują to, co masz na sobie. Na padzie L3 zakłada następny zestaw, a przytrzymanie R3 zapisuje pod podkreślonym numerem. Po narzędziu, którego już nie masz, zostaje puste miejsce.

**Sprint od początku** widzi tylko Hornet. Zapis, kapliczka i procent ukończenia dalej wiedzą, że nie masz tej zdolności, więc zdobywasz ją normalnie, a po wyłączeniu opcji nic nie zostaje.

## Instalacja

Działa na Windowsie, z grą w wersji GOG albo Steam. Najpierw zamknij grę.

1. Pobierz [SilksongModsHub.exe](https://github.com/PikselYT/silksong-mods-hub/releases/latest/download/SilksongModsHub.exe), wspólny instalator wszystkich [modów PikselYT](https://pikselyt.github.io/silksong-mods-hub/pl/), i uruchom go. Sam znajdzie grę.
2. Windows pokaże niebieskie okno, bo plik nie ma płatnego podpisu: *Więcej informacji*, potem *Uruchom mimo to*.
3. Zaznacz pozycję **Wygoda** i kliknij przycisk.

Tylko ten mod: pobierz `SilksongQol-setup-<wersja>.exe` ze [strony wydania](https://github.com/PikselYT/silksong-qol/releases/latest) i uruchom go. Wolisz widzieć, co uruchamiasz? Pobierz `SilksongQol-<wersja>.zip`, wypakuj i uruchom `Zainstaluj.bat`. To ten sam instalator jako zwykły skrypt.

## Aktualizacja

Otwórz wspólny instalator jeszcze raz albo uruchom `Aktualizuj.bat` w folderze `BepInEx\plugins\SilksongQol` w grze. Ustawienia i zestawy zostają.

## Usuwanie

Odznacz mod we wspólnym instalatorze albo uruchom `Odinstaluj.bat` w folderze `BepInEx\plugins\SilksongQol`. Znikają też ustawienia i zapisane zestawy. Mod nie podmienia plików gry.

## Ustawienia

W grze: **Mody > Wygoda** w menu głównym albo **Opcje > Mody > Wygoda**, także z menu pauzy. Zmiany działają od razu. Pierwsza opcja, **Cały mod**, wyłącza go bez odinstalowywania: gra zachowuje się wtedy tak, jakby moda nie było, a pozostałe ustawienia zostają zapamiętane.

![Opcje moda w grze, tu prawie wszystkie włączone](strona/img/opcje-pl.jpg)

Klawisz skrótu zmienisz w `BepInEx\config\pikselyt.silksong.qol.cfg` (`Klawisz` w sekcji `Lawka`), potem uruchom grę od nowa. Zestawy są w tym samym pliku, a nie w zapisie gry.

Mod dopasowuje się do języka gry, a po polsku działa razem ze [spolszczeniem](https://github.com/PikselYT/silksong-po-polsku).

## Inne mody

Sprawdzony razem ze [spolszczeniem](https://github.com/PikselYT/silksong-po-polsku) i [Statystykami](https://github.com/PikselYT/silksong-stats). Mają wspólną zakładkę „Mody”, a każdy można zainstalować i usunąć osobno. Mody innych autorów nie były sprawdzane. O konflikt najłatwiej z tymi, które zmieniają dialogi, mapę, menu pauzy albo ekran herbu.

## Ograniczenia

* Mapa liczy przedmioty, narzędzia, klucze, fragmenty masek i szpulek, mapy i pchły. Nie liczy paciorków, odłamków, ścian do rozbicia, przeciwników ani nagród od postaci, z zadań i ze sklepów. Nitki znaczą „nic tu już nie leży, a każde wyjście jest odkryte”, a nie „nic więcej się tu nie wydarzy”.
* Oznaczone są tylko lokacje odwiedzone i naniesione na mapę. Lokacja bez nitek i rombów ma nieodkryte wyjście albo mod nie umie tego pewnie ustalić.
* O pustych wnękach ukrytych wewnątrz lokacji mod nie wie.
* Romb nie mówi, co leży w danym miejscu. Może się pojawić poza obrysem narysowanym na mapie.
* Powrót do ławki jest niedostępny wtedy, gdy sama gra nie pozwala wyjść: w trakcie przejścia, rozmowy, scenki albo po śmierci.
* Aktualizacja gry może zepsuć część moda. Części startują osobno, więc pozostałe działają dalej.

## Sprawdzone

31.12.2026, GOG 1.1.33502, BepInEx 5.4.23.6, Windows 11. Zapis po powrocie do ławki porównany pole po polu z zapisem po prawdziwym wyjściu i wczytaniu. Obie sceny początkowe pominięte przy stanie nowej gry. Zestawy zapisane i założone zdarzeniami klawiatury w uruchomionej grze, przy innym herbie i wspólnych narzędziach.

Niesprawdzone: prawdziwy pad, Steam, Linux, tryb stalowej duszy i całe przejście gry ze sprintem od początku.

## Budowanie

Potrzebne są .NET SDK i gra z BepInEx 5: `powershell -ExecutionPolicy Bypass -File build.ps1 -GameDir "folder gry"`. Strona moda jest w `strona/`.

## Autorzy

* **PikselYT:** pomysł, decyzje o wyglądzie i działaniu, sprawdzanie w grze.
* **Claude (AI firmy Anthropic):** kod, napisy w grze i ich tłumaczenia, instalator, strona i automatyczne próby w grze.

## Licencja

Kod jest na [licencji MIT](LICENSE). Składniki innych autorów: [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md). Projekt fanowski, niezwiązany z Team Cherry. Hollow Knight: Silksong jest własnością Team Cherry.
