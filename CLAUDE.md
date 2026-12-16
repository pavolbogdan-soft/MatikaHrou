# MatikaHrou – pravidlá pre Claude

## Git a GitHub
- **Nikdy necommituj ani nepushuj automaticky.** Zmeny iba priprav v pracovnom adresári a ukáž, čo sa zmenilo.
- Commit, push aj otvorenie alebo úprava pull requestu len po výslovnom súhlase vlastníka (Pavol) pre danú zmenu.
- Platí to aj pre opravy padajúceho CI a pripomienky z review: navrhni opravu, počkaj na súhlas.
- Nikdy nepushuj priamo do `main`; zmeny idú cez pull request.

## Komunikácia
- Odpovedaj po slovensky.

## Projekt
- Detská matematická hra v **Godot 4.8 (.NET)** a C#, solution `MatikaHrou.sln`, projekt `MatikaHrou.csproj` (cieli na `net10.0`).
- Herná logika v `Scripts/Logic` nesmie závisieť od Godotu, aby sa dala testovať bez enginu. UI je v `Scripts/UI` a skladá sa v kóde.
- Testy: `dotnet test tests/MatikaHrou.Tests` (xUnit). Nové generátory úloh musia mať testy.
- Texty v hre sú po slovensky, pre deti: krátke, zrozumiteľné, povzbudivé.
- Žiadne externé NuGet balíčky v hre okrem `Godot.NET.Sdk`.
- Každý PR musí zvýšiť `<Version>` v `MatikaHrou.csproj` oproti `main` (štandardne minor) a pridať do `CHANGELOG.md` sekciu `## [X.Y.Z] - RRRR-MM-DD` so zmenami (Pridané / Zmenené / Opravené). Po merge CI vytvorí GitHub Release a ponechá len posledné dva.
