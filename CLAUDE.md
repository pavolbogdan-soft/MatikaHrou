# MatikaHrou – pravidlá pre Claude

## Git a GitHub
- **Nikdy necommituj ani nepushuj automaticky.** Zmeny iba priprav v pracovnom adresári a ukáž, čo sa zmenilo.
- Commit, push aj otvorenie alebo úprava pull requestu len po výslovnom súhlase vlastníka (Pavol) pre danú zmenu.
- Platí to aj pre opravy padajúceho CI a pripomienky z review: navrhni opravu, počkaj na súhlas.
- Nikdy nepushuj priamo do `main`; zmeny idú cez pull request.
- Commit správy uvádzajú GitHub issue ID (napr. „Refs #14“).
- Popis PR vychádza zo šablóny `.github/pull_request_template.md`. Každé uzatvárané issue má vlastný riadok „Closes #N“ (nie „Closes #14, #15“), aby sa po merge zatvorili všetky a backlog sedel. Epic a issues, ktoré PR len posúva, uvádzaj ako „Refs #N“.
- Workflow `.github/workflows/pr-issues.yml` tieto riadky dopĺňa do popisu PR automaticky z názvu PR, vetvy a commit správ (aj pre PR z GitKrakenu bez šablóny). Preto v commit správach a v názve vetvy uvádzaj číslo issue (napr. `feature/72-medzivypocet`). Ručne sa píše len „Refs #N“ pre issue, ktoré sa zatvoriť nemá.

## Komunikácia
- Odpovedaj po slovensky.

## Postup pri novej funkcii
- Novú funkciu začínaj UI prototypom (klikateľné obrazovky, pokojne s natvrdo zadanými dátami), aby Pavol videl, čo robíme. Logiku a testy dopĺňaj až potom, nie logiku bez UI.
- Pri delení epicu na PR ide UI prototyp ako prvý; k PR pridaj screenshoty.

## Projekt
- Detská matematická hra v **Godot 4.8 (.NET)** a C#, solution `MatikaHrou.sln`, projekt `MatikaHrou.csproj` (cieli na `net10.0`).
- Herná logika v `Scripts/Logic` nesmie závisieť od Godotu, aby sa dala testovať bez enginu. UI je v `Scripts/UI` a skladá sa v kóde.
- Testy: `dotnet test tests/MatikaHrou.Tests` (xUnit). Nové generátory úloh musia mať testy.
- Texty v hre sú po slovensky, pre deti: krátke, zrozumiteľné, povzbudivé.
- Žiadne externé NuGet balíčky v hre okrem `Godot.NET.Sdk`.
## Multiplatforma (Windows a Android)
- Všetko sa vyvíja pre Windows aj Android naraz. Nová funkcia musí fungovať na oboch.
- Ovládanie: všetko musí ísť dotykom. Myš, hover, pravé tlačidlo, tooltip ani klávesnica nesmú byť jediná cesta k funkcii, sú len doplnok. Na zadávanie čísel používaj klávesnicu na obrazovke, nie systémovú.
- Tlačidlo Späť (Android, `NotificationWMGoBackRequest`) rieši `Main`: z obrazovky vráti o krok späť, z menu sa opýta „Chceš naozaj odísť?“ (`ConfirmDialog`). Zatvorenie okna na Windows ide cez tú istú otázku. Nová obrazovka sa do `OnGoBack` musí zapojiť.
- Dotykové ciele aspoň 48 dp. Pri návrhovom rozlíšení 1280×800 a telefóne na šírku to je zhruba 90 px, pri tablete menej, takže hlavné tlačidlá nech majú aspoň 80–90 px na výšku.
- Layout: návrhové rozlíšenie 1280×800, stretch `canvas_items` + `expand`, orientácia na šírku. Nepoužívaj pevné šírky väčšie, ako sa zmestí na 1280 px, kontajnery nech sa prispôsobia aj širokému displeju (20:9). Rátaj s výrezom displeja (safe area).
- Súbory len cez `user://` a `res://` a Godot `FileAccess`/`ConfigFile`/`DirAccess`. Žiadne Windows cesty, `System.IO` s absolútnymi cestami, `Environment.SpecialFolder` ani registre.
- Ukladanie: na Androide nepríde zatvorenie okna. Dáta ukladaj priebežne a pri `NotificationApplicationPaused` / `NotificationApplicationFocusOut`.
- Žiadne natívne knižnice, P/Invoke ani Windows API. Ak je nutná knižnica (napr. SQLite v etape 3), najprv over, že má Android (arm64) build.
- Renderer ostáva `gl_compatibility` (aj pre mobil). Efekty (konfety, pozadie) drž lacné: desiatky objektov, nie tisíce, bez shaderov náročných na GPU.
- Android export: preset „Android“ v `export_presets.cfg`. Kľúče (keystore, heslá) nikdy necommituj, Godot ich drží v `.godot/export_credentials.cfg`. Android C# potrebuje .NET 9+ (projekt cieli na `net10.0`).

## Verzie
- Každý PR musí zvýšiť `<Version>` v `MatikaHrou.csproj` oproti `main` podľa [Semantic Versioning](https://semver.org/lang/cs/) a pridať do `CHANGELOG.md` sekciu `## [X.Y.Z] - RRRR-MM-DD` so zmenami (Pridané / Zmenené / Opravené). Po merge CI vytvorí GitHub Release a ponechá len posledné dva.
  - **Patch** (X.Y.**Z**) je štandard: opravy a drobné zmeny. Check `version` navrhuje patch.
  - **Minor** (X.**Y**.0) pri novej funkcii.
  - **Major** (**X**.0.0) pri breaking change: zmena správania hry alebo ovládania, nekompatibilné uložené dáta či nastavenia, odstránená funkcia. Od 1.0.0 (funkčný prototyp režimov hry) platí naplno.

## Bezpečnosť
- Žiadne heslá, tokeny, kľúče ani pracovné údaje v kóde, commitoch ani v popise PR.
