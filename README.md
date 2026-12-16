# Matika hrou

Jednoduchá farebná hra pre deti na precvičovanie matematiky. Postavená na **Godot 4.8 (.NET)** a **C#**.

![Hra](docs/hra.png)

## Čo hra vie

- **Sčítanie a odčítanie** do 100 (dá sa prepnúť na 10, 20 alebo 50), aj úlohy typu `5 + ? = 12`.
- **Násobenie a delenie** s činiteľmi 0 až 4 (v menu sa dá zmeniť od 2 do 10).
- **Geometria**: obvod štvorca, obdĺžnika a trojuholníka, dĺžka lomenej čiary, počet vrcholov a strán, názvy útvarov, druhy uhlov, chýbajúci uhol v trojuholníku, skladanie obrazcov zo štvorčekov.
- **Mix** všetkého.
- Štyri farebné odpovede, druhý pokus pri chybe, vysvetlenie správneho riešenia, hviezdičky a konfety.
- Ovládanie myšou alebo klávesmi `1` až `4`, `Enter` = ďalej, `Esc` = menu.

![Výsledky](docs/vysledky.png)

## Spustenie

1. Nainštaluj [.NET 10 SDK](https://dotnet.microsoft.com/download) (Godot 4.8 cieli na `net10.0`).
2. Stiahni **Godot 4.8 – verziu .NET** z [godotengine.org](https://godotengine.org/download).
3. V Godote otvor `project.godot` a stlač **F5**.

Kód sa dá upravovať v Rideri alebo Visual Studiu cez `MatikaHrou.sln`.

## Štruktúra

```
Scenes/Main.tscn          hlavná scéna
Scripts/Main.cs           prepínanie obrazoviek
Scripts/Logic/            generovanie úloh (nezávislé od Godotu)
Scripts/UI/               menu, hra, výsledky, kreslenie útvarov, štýly
tests/MatikaHrou.Tests/   unit testy generátora (xUnit)
```

Testy: `dotnet test tests/MatikaHrou.Tests`

## Verzie a releasy

- Verzia je v `<Version>` v `MatikaHrou.csproj`.
- Každý PR musí verziu zvýšiť oproti `main` (štandardne minor: 0.1.0 → 0.2.0). Zmeny každej verzie sa zapisujú do [CHANGELOG.md](CHANGELOG.md). Oboje kontroluje CI job `version` (`tools/check-version.ps1`).
- CI job `build` zbuildí solution a spustí testy.
- Po merge do `main` CI vyexportuje hru pre Windows a vytvorí GitHub Release `vX.Y.Z` so ZIPom a poznámkami z changelogu. Ponechajú sa len posledné dva releasy (aktuálny + predchádzajúci), staršie sa aj s tagom zmažú.
