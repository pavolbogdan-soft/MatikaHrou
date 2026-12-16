# Changelog

Všetky podstatné zmeny v projekte Matika hrou. Formát vychádza z [Keep a Changelog](https://keepachangelog.com/sk/1.1.0/), verzie sa riadia [Semantic Versioning](https://semver.org/lang/cs/).

Každý PR pridá na začiatok novú sekciu `## [X.Y.Z] - RRRR-MM-DD` s rovnakou verziou ako `<Version>` v `MatikaHrou.csproj`. Kontroluje to CI job `version`.

## [0.1.0] - 2026-12-16

### Pridané
- Hra v Godot 4.8 (.NET) a C# s hlavným menu, hernou obrazovkou a obrazovkou s výsledkami.
- Režimy Sčítanie a odčítanie (do 10, 20, 50 alebo 100), Násobenie a delenie (činitele 0 až 4, nastaviteľné od 2 do 10), Geometria a Mix.
- Geometrické úlohy: obvod štvorca, obdĺžnika a trojuholníka, dĺžka lomenej čiary, počet vrcholov a strán, názvy útvarov, druhy uhlov, chýbajúci uhol v trojuholníku, skladanie obrazcov zo štvorčekov.
- Štyri farebné odpovede, druhý pokus pri chybe, vysvetlenie riešenia, hviezdičky, konfety a hodnotenie kola.
- Ovládanie klávesmi `1` až `4`, `Enter` a `Esc`.
- Nastavenia v menu: rozsah počtov, najväčší činiteľ a počet úloh v kole.
- Unit testy generátora úloh (xUnit).
- Spúšťacie profily Hra a Editor pre Rider.
- CI: kontrola verzie, build s testami a po merge do `main` release hry pre Windows.
