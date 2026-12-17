## Čo sa mení

<!-- Krátky popis zmeny. -->

## Uzatvára issues

<!-- Čísla doplní automaticky workflow „PR issues“ z názvu PR, názvu vetvy
     (napr. feature/72-medzivypocet) a commit správ (napr. „Refs #72“).
     Otvorené issue dostane „Closes #N“, epic a už zatvorené issue „Refs #N“ v sekcii nižšie.
     Ručne stačí dopísať, čo v commitoch nie je, každé na samostatnom riadku:
                Closes #14
                Closes #15
     Ak issue nemá zatvoriť, napíš ho ručne ako „Refs #N“. -->

## Súvisí s

<!-- Issues, ktoré PR len posúva, ale neuzatvára (napr. epic): „Refs #13“. -->

## Kontrola

- [ ] `<Version>` v `MatikaHrou.csproj` je vyššia ako na `main` (štandardne patch, nová funkcia = minor, breaking change = major), inak padne check `version`
- [ ] `CHANGELOG.md` má sekciu `## [X.Y.Z] - RRRR-MM-DD`
- [ ] Všetky dotknuté issues sú vyššie uvedené cez `Closes #N`, epic cez `Refs #N` (`Closes #N` len ak je hotový celý)
- [ ] `dotnet test tests/MatikaHrou.Tests` prechádza
- [ ] Funguje na Windows aj Android (dotyk, tlačidlo Späť, layout 1280×800)
- [ ] Žiadne heslá, tokeny, kľúče ani pracovné údaje v kóde, commitoch ani v popise PR
