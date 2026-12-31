# Spis rzeczy na mapę

Z plików gry powstaje `src/MapItems.txt`: w której lokacji leży coś do zebrania i skąd wiadomo, że już to masz. Trzeba go odświeżyć tylko wtedy, gdy aktualizacja gry doda nowe lokacje albo rzeczy. Wyniki pośrednie zawierają dane z gry, więc nie trafiają do repozytorium.

Potrzebny Python z `UnityPy`. `AA` to `Hollow Knight Silksong_Data/StreamingAssets/aa/StandaloneWindows64` w folderze gry, `PlayerData.cs` to klasa z `Assembly-CSharp.dll` odczytana np. programem ILSpy.

    python skan.py AA/scenes_scenes_scenes 9999 wszystko.json
    python nazwy.py wszystko.json AA nazwy.json
    python tabela.py wszystko.json nazwy.json pola-zapisu.json PlayerData.cs ../../src/MapItems.txt
    python warunki.py AA/scenes_scenes_scenes ../../src/MapItems.txt   (wypisuje rzeczy zależne od zadań i wydarzeń, trafiają do GONE w tabela.py)
    python pozycje.py AA/scenes_scenes_scenes pozycje.json
    python miejsca.py wszystko.json nazwy.json pozycje.json ../../src/MapItems.txt
    python wyjscia.py AA/scenes_scenes_scenes wyjscia.json
    python przejscia.py wyjscia.json ../../src/MapExits.txt

`pola-zapisu.json` jest pisany ręcznie: mapy i klucze, które gra zapisuje jako osobne pole, a nie jako przedmiot.

Wiersz listy: lokacja, posiadanie (`T:` narzędzie, `R:` relikt, `B:` pole zapisu, `Q:` ukończone zadanie, po którym gra usuwa rzecz, po średniku kolejne możliwości), wpis w stanie lokacji, `1` gdy rzecz na pewno tam jest, miejsce w lokacji jako ułamek jej szerokości i wysokości od lewego dolnego rogu.

`MapExits.txt`: lokacja i miejsca, do których prowadzą jej wyjścia. Lokacja jest skończona dopiero wtedy, gdy gracz był w każdym z nich.
