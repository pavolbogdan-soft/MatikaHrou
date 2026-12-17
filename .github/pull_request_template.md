## Čo sa mení

<!-- Krátky popis zmeny. -->

## Uzatvára issues

<!-- Každé issue na samostatnom riadku s vlastným kľúčovým slovom, inak GitHub zatvorí len prvé.
     Správne:   Closes #14
                Closes #15
     Nesprávne: Closes #14, #15 -->

Closes #

## Súvisí s

<!-- Issues, ktoré PR len posúva, ale neuzatvára (napr. epic): „Refs #13“. -->

## Kontrola

- [ ] `<Version>` v `MatikaHrou.csproj` je vyššia ako na `main` (funkcia = minor, oprava = patch), inak padne check `version`
- [ ] `CHANGELOG.md` má sekciu `## [X.Y.Z] - RRRR-MM-DD`
- [ ] Všetky dotknuté issues sú vyššie uvedené cez `Closes #N`, epic cez `Refs #N` (`Closes #N` len ak je hotový celý)
- [ ] `dotnet test tests/MatikaHrou.Tests` prechádza
- [ ] Funguje na Windows aj Android (dotyk, tlačidlo Späť, layout 1280×800)
- [ ] Žiadne heslá, tokeny, kľúče ani pracovné údaje v kóde, commitoch ani v popise PR
