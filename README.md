# Matika hrou

Jednoduchá farebná hra pre deti na precvičovanie matematiky. Postavená na **Godot 4.8 (.NET)** a **C#**.

![Hra](docs/hra.png)

## Čo hra vie

- **Päť úrovní obtiažnosti**, ktoré určujú rozsah čísel aj typy úloh:

  | Úroveň | Sčítanie a odčítanie | Násobenie a delenie | Geometria | Odpovede |
  |---|---|---|---|---|
  | Ľahké | do 10 | malá násobilka 1 až 5 | názvy útvarov, vrcholy, štvorčeky | 3 na výber |
  | Stredné | do 20 s prechodom cez desiatku | násobilka do 10 | + chýbajúce štvorčeky, uhly | 4 na výber |
  | Ťažké | do 100, chýbajúce číslo | + delenie so zvyškom | obvod, chýbajúci uhol | 4 na výber |
  | Expert | do 1000, dva kroky (a + b − c) | dvojciferné × jednociferné | obvod a obsah | 5 na výber |
  | Mudrc | slovné úlohy, zátvorky, poradie operácií | rovnice s neznámou, kombinácie | útvar v tvare L | písaním |

- Typy úloh: **Sčítanie a odčítanie**, **Násobenie a delenie**, **Geometria** a **Mix** všetkého. K počítaniu sa podľa úrovne primiešavajú aj porovnávanie, číselné rady, zaokrúhľovanie, stovky/desiatky/jednotky, dvojnásobok a polovica, premena jednotiek, peniaze a výpočet času. V geometrii pribudli hodiny s ručičkami.
- Hra si pamätá zobrazené úlohy (aj po vypnutí) a vyberá tie, ktoré sa dlho neukázali, aby sa príklady príliš neopakovali.
- **Zápisník** vedľa úlohy (vo všetkých režimoch): štvorčekový papier na poznámky a medzisúčty. Pero kreslí prstom alebo myšou, nástroj 123 píše čísla do štvorčekov klávesnicou v hre alebo fyzickou klávesnicou. Späť, Vymaž, pri ďalšej úlohe sa vyčistí.
- Farebné odpovede, druhý pokus pri chybe, vysvetlenie správneho riešenia, hviezdičky a konfety.
- Ovládanie myšou alebo klávesmi `1` až `5`, pri úrovni Mudrc `0` až `9`, `Backspace` a `Enter`; `Enter` = ďalej, `Esc` = menu.
- Voľba **Zátvorky ( )** pridá na precvičovanie úlohy so zátvorkami na každej úrovni, s číslami podľa úrovne.
- Hra si pamätá naposledy zvolenú úroveň, počet úloh v kole a voľbu zátvoriek.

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
- Po merge do `main` CI vyexportuje hru pre Windows (ZIP) a Android (testovacie debug APK pre arm64) a vytvorí GitHub Release `vX.Y.Z` s oboma súbormi a poznámkami z changelogu. Ručne cez „Run workflow“ sa dá export spustiť aj na inej vetve, súbory sa vtedy uložia ako artefakty behu. Ponechajú sa len posledné dva releasy (aktuálny + predchádzajúci), staršie sa aj s tagom zmažú.
