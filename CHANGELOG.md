# Changelog

Všetky podstatné zmeny v projekte Matika hrou. Formát vychádza z [Keep a Changelog](https://keepachangelog.com/sk/1.1.0/), verzie sa riadia [Semantic Versioning](https://semver.org/lang/cs/).

Každý PR pridá na začiatok novú sekciu `## [X.Y.Z] - RRRR-MM-DD` s rovnakou verziou ako `<Version>` v `MatikaHrou.csproj`. Kontroluje to CI job `version`.

## [3.6.0] - 2026-12-18

### Pridané
- Zápisník (#53, #56), zatiaľ UI prototyp. Tlačidlo „Zápisník“ v hre otvorí vedľa úlohy štvorčekový papier na poznámky a medzisúčty. Nástroj **Pero** kreslí prstom alebo myšou. Nástroj **123** píše čísla a znamienka + − = do štvorčekov ako v zošite: ťuk na štvorček a klávesnica v zápisníku, alebo rovno fyzická klávesnica (číslo sa zapíše na ďalší voľný riadok). Tlačidlá Späť (posledný krok) a Vymaž, zatvorenie krížikom, tlačidlom Späť na Androide alebo klávesom `Esc`. Zápisník je dostupný vo všetkých režimoch, aj v Testovaní, a pri ďalšej úlohe sa vyčistí. Zadanie úlohy ostáva viditeľné, klávesnica úrovne Mudrc sa pri otvorenom zápisníku zúži, aby sa zmestila do 1280 px.
- Nastavenia počas hry (#94): v hornej lište je malé tlačidlo s ozubeným kolieskom „Nastavenia“. Ponuka nápovedy (zapnúť/vypnúť, po koľkých sekundách) sa dá zmeniť aj počas kola, zmena sa hneď uloží a prejaví. Tlačidlo Nastavenia v menu má tiež koliesko.

### Zmenené
- V menu sú režimy zoradené od najľahšieho: Učenie, Skúšanie s učením, Testovanie.

### Opravené
- Obsah úlohy sa už neschová za okraj okna. Keď sa po zobrazení nápovedy, pri otvorenom zápisníku alebo v menšom okne úloha nezmestí na výšku či šírku, hra po krokoch zmenší písmo zadania, odpovedí a obrázka, až kým sa všetko zmestí. Pri ďalšej úlohe alebo zmene okna začne znova od plnej veľkosti.
- Do repozitára pridané chýbajúce súbory `.cs.uid`, ktoré Godot vytvoril k skriptom z posledných verzií.

## [3.5.0] - 2026-12-17

### Pridané
- Android APK v GitHub Release (prvá časť #82, súvisí #68). Po merge do `main` CI okrem Windows zipu zostaví aj testovací (debug) `MatikaHrou-X.Y.Z-android.apk` pre arm64 a priloží ho k releasu, takže sa hra dá stiahnuť a vyskúšať priamo v mobile. Kľúč na podpis sa generuje v CI a drží sa v cache Actions, v repozitári nie je.
- Export pre Windows aj Android sa dá spustiť ručne cez „Run workflow“ na ľubovoľnej vetve, súbory sa uložia ako artefakty behu.

### Zmenené
- Zapnutý import textúr ETC2/ASTC, ktorý Android export vyžaduje.
- Verzia APK (`version/name`, `version/code`) sa v CI berie z `<Version>`, takže novšie APK sa dá nainštalovať cez staršie.

## [3.4.0] - 2026-12-17

### Pridané
- Hodnotenie kola podľa režimu (#24): celá hviezdička za úlohu bez pomoci, polovička s nápovedou alebo po chybe, žiadna po ukázaní riešenia. V hre sa ukazujú aj polovičky (napr. 7½), výsledky v Skúšaní s učením a Učení ukážu, koľko úloh dieťa zvládlo samo, s pomocou a s ukázaným riešením.
- Testovanie (#17): na konci prehľad všetkých úloh so správnou odpoveďou a pri chybe aj s odpoveďou dieťaťa. Zoznam sa dá posúvať prstom.
- Učenie (#23): postup v okne „Ako na to?“ sa odkrýva po krokoch tlačidlom „Ďalší krok“, výsledok sa ukáže až na konci.

### Zmenené
- Výsledok kola počíta nová logika `RoundResult` mimo UI, s testami.

## [3.3.0] - 2026-12-17

### Pridané
- Vlastná horná lišta okna na Windows v štýle hry (#84). Okno je bez systémového rámu, lišta má fialový názov „Matika hrou“ tučným písmom a farebné tlačidlá minimalizovať, maximalizovať/obnoviť a zavrieť v rovnakom štýle ako tlačidlá v hre. Ťahaním lišty sa okno presúva, dvojklik ho maximalizuje, okraje okna menia jeho veľkosť. Zavrieť sa pýta „Chceš naozaj odísť?“. Na Androide sa lišta nezobrazuje.

### Zmenené
- Obrázok pri geometrických úlohách má menšiu najmenšiu výšku, aby sa úloha zmestila pod lištu okna.

## [3.2.0] - 2026-12-17

### Pridané
- Nastavenia v hlavnom menu (#83): prepínač „Ponúkať nápovedu“ (Áno/Nie) a čas, po ktorom sa hra spýta na nápovedu, od 3 do 60 sekúnd (tlačidlá −5, −1, +1, +5). Nastavenie sa ukladá a okno zatvorí aj tlačidlo Späť.

### Opravené
- Výzva „Chceš si pomôcť nápovedou?“ sa zobrazovala príliš skoro (#83). Predvolený čas je teraz 15 s namiesto 7 s a po „Nie“ sa hra spýta znova po rovnakom čase, nie už po 5 s.

## [3.1.0] - 2026-12-17

### Pridané
- Postup riešenia krok za krokom pre každú úlohu (#16). Sčítanie a odčítanie cez desiatku sa rozkladá (8 + 5 → 8 + 2 = 10, 10 + 3 = 13), násobilka sa počíta od známeho suseda alebo opakovaným sčítaním. Obrazovka „Ako na to?“ ukazuje tieto kroky.
- Stupne nápovedy (#15): tip, prvý krok a celý postup s „?“ namiesto výsledku. Nápoveda neprezradí výsledok ani pri porovnávaní, delení so zvyškom či chýbajúcom čísle.
- Časovač nečinnosti (#19) ako samostatná logika: 7 s, po „Nie“ 5 s, dotyk ho vynuluje. Ponúka nápovedu v Skúšaní s učením aj v Učení.
- Pravidlá režimov a počítanie pokusov (`PlayModeRules`, `TaskAttempt`) mimo UI, s unit testami (#26).

### Zmenené
- Hra používa novú logiku namiesto zjednodušených nápoved z prototypu.

Pravidlá verzií: **patch** pre opravy a drobné zmeny, **minor** pre novú funkciu, **major** pre breaking change (zmena správania alebo ovládania, nekompatibilné uložené dáta či nastavenia, odstránená funkcia). Verzie do 2.3.2 boli spätne prečíslované podľa týchto pravidiel, pôvodné čísla (a tagy na GitHube `v0.x.y`) sú uvedené pri každej sekcii.
## [3.0.0] - 2026-12-17

Breaking change: správanie hry sa mení podľa zvoleného režimu (napr. v Testovaní bez nápovedy a bez okamžitej spätnej väzby).

### Pridané
- Režimy hry v samotnej hre (#13): Testovanie (1 pokus, bez nápovedy, správne odpovede až vo výsledkoch), Skúšanie s učením (3 pokusy) a Učenie (neobmedzene pokusov).
- Tlačidlo „Nápoveda“ s postupnými stupňami nápovedy; výsledok je v nápovede skrytý za „?“.
- Otázka „Chceš si pomôcť nápovedou?“ po 7 s nečinnosti, po „Nie“ znova o 5 s; každý dotyk čakanie vynuluje (#20).
- Po 3. chybe otázka „Chceš vidieť celú správnu odpoveď?“ (#21).
- Obrazovka vysvetlenia „Ako na to?“ s postupom krok za krokom a poznámkou pre rodičov (#22) a tlačidlom „Zapísať iný postup“ (#25, zatiaľ ukážka).
- Výsledky Testovania ukážu úlohy s chybou, tvoju odpoveď a správnu odpoveď.

### Zmenené
- Hra si pamätá zvolený typ úloh a režim.
- Tlačidlo Späť v hre najprv zatvorí otvorenú otázku alebo vysvetlenie.
- Verzovanie podľa Semantic Versioning: štandardne patch, nová funkcia minor, breaking change major; check `version` navrhuje patch.

## [2.3.3] - 2026-12-17

### Zmenené
- Spätné prečíslovanie histórie verzií podľa Semantic Versioning: hra má od prvého hrateľného vydania verziu 1.0.0, zmena ovládania pri zavedení úrovní je major (2.0.0), nové funkcie sú minor, opravy a úpravy dokumentácie patch.
- Zdvojená sekcia pôvodnej verzie 0.4.0 je opravená, popisuje len to, čo naozaj pribudlo.

## [2.3.2] - 2026-12-17 (pôvodne 0.6.1, PR #78)

### Zmenené
- Šablóna PR: pri verzii pripomína pravidlo funkcia = minor, oprava = patch, pribudla kontrola uvedených issues a kontrola, že v kóde ani v popise PR nie sú heslá, tokeny ani kľúče.
- `CLAUDE.md`: nová sekcia Bezpečnosť.

## [2.3.1] - 2026-12-17 (pôvodne 0.5.2, PR #77)

### Pridané
- Workflow `.github/workflows/pr-issues.yml`: popis PR sa dopĺňa automaticky. Čísla issues zozbiera z názvu PR, názvu vetvy a commit správ, otvorené issue zapíše ako „Closes #N“ (každé na samostatnom riadku), epic a už zatvorené issue ako „Refs #N“. PR otvorený bez šablóny (napr. z GitKrakenu) dostane šablónu doplnenú.

### Zmenené
- Šablóna PR a `CLAUDE.md` popisujú automatické dopĺňanie issues.

## [2.3.0] - 2026-12-17 (pôvodne 0.6.0, PR #76)

### Pridané
- Výber herného režimu v menu: Testovanie, Skúšanie s učením a Učenie, každý s vlastnou farbou.

### Zmenené
- Nové usporiadanie hlavného menu v krokoch: 1. Čo chceš trénovať?, 2. Aká ťažká má byť hra?, 3. Ako chceš hrať?
- `QuitDialog` je teraz univerzálny `ConfirmDialog` pre všetky potvrdzovacie otázky.

## [2.2.2] - 2026-12-17 (pôvodne 0.5.1, PR #75)

### Opravené
- Hlavné okno sa na Windows opäť dá zavrieť krížikom. Zatvorenie okna znova zobrazí otázku „Chceš naozaj odísť?“ (chyba z verzie 2.2.0, #74).

## [2.2.1] - 2026-12-17 (pôvodne 0.5.0, PR #73)

### Pridané
- Šablóna pull requestu `.github/pull_request_template.md`: každé uzatvárané issue na samostatnom riadku „Closes #N“, epic ako „Refs #N“, kontrola verzie, changelogu, testov a Androidu.

### Zmenené
- `CLAUDE.md`: commit správy uvádzajú issue ID a popis PR vychádza zo šablóny.

## [2.2.0] - 2026-12-17 (pôvodne 0.4.0, PR #71)

### Pridané
- Pred ukončením hry sa zobrazí otázka „Chceš naozaj odísť?“ s tlačidlami Áno a Nie (tlačidlo Späť v menu na Androide aj zatvorenie okna na Windows).

## [2.1.0] - 2026-12-17 (pôvodne 0.3.0, PR #70)

### Pridané
- Príprava na Android (#63): export preset „Android“ (arm64, APK) v `export_presets.cfg`.
- Tlačidlo Späť na Androide vráti z hry a z výsledkov do menu, z menu hru ukončí.
- Pravidlá pre multiplatformový vývoj (Windows a Android) v `CLAUDE.md`.

### Zmenené
- Hra sa na mobile zobrazuje na šírku a otáča sa podľa senzora.

### Opravené
- História úloh sa ukladá aj pri pozastavení hry (prepnutie do inej aplikácie na mobile), nielen pri zatvorení okna.

## [2.0.0] - 2026-12-16 (pôvodne 0.2.0, PR #64)

Breaking change: ručné nastavenia rozsahu počtov a najväčšieho činiteľa nahradil výber úrovne a zmenilo sa ovládanie klávesmi.

### Pridané
- Päť úrovní obtiažnosti: Ľahké, Stredné, Ťažké, Expert a Mudrc. Úroveň sa vyberá v menu farebnými tlačidlami a hra si ju zapamätá.
- Úroveň určuje rozsah čísel, typy úloh aj počet ponúkaných odpovedí (3 pri Ľahkom, 4 pri Strednom a Ťažkom, 5 pri Expertovi).
- Stredné: sčítanie a odčítanie do 20 s prechodom cez desiatku, celá násobilka.
- Ťažké: počty do 100 s chýbajúcim číslom, delenie so zvyškom, obvod útvarov.
- Expert: počty do 1000, príklady na dva kroky (a + b − c), dvojciferné číslo krát jednociferné, obsah obdĺžnika, strana štvorca z obvodu.
- Mudrc: slovné úlohy, zátvorky a poradie operácií, rovnice s neznámou, kombinácie, obvod a obsah útvaru v tvare L. Číselné odpovede sa píšu na klávesnici na obrazovke alebo klávesmi.
- Každá úroveň má spodnú hranicu čísel, aby vyššie úrovne nedávali príliš ľahké príklady: Stredné od 2, Ťažké od 10 (dvojciferné), Expert od 50. Násobilka na Strednom začína od 2, na Ťažkom od 3, na Expertovi od 4 (bez × 0 a × 1).
- Pestrejšie úlohy na každej úrovni: chýbajúce číslo už aj na Ľahkom, príklady na dva kroky už aj na Ťažkom.
- Nové typy úloh primiešané k počítaniu podľa úrovne: porovnávanie so znamienkami <, > a = (Ľahké, Stredné), číselné rady (všetky úrovne, pri Mudrcovi aj dvojnásobky a rastúce rozdiely), zaokrúhľovanie na desiatky a stovky (Ťažké, Expert), stovky, desiatky a jednotky (Stredné až Expert), dvojnásobok a polovica (Ľahké až Ťažké), premena jednotiek dĺžky, hmotnosti a času (Expert, pri Mudrcovi aj zložené ako 3 m 25 cm).
- História zobrazených úloh: hra si pamätá posledných 3000 úloh aj po vypnutí (súbor `task_history.txt` v priečinku hry) a prednostne vyberá úlohy, ktoré sa dlho neukázali alebo sa ukázali najmenej.
- Voľba „Zátvorky ( )“ v menu: na precvičovanie pridá na každej úrovni úlohy so zátvorkami s číslami primeranými úrovni, napr. 7 − (2 + 3) na Ľahkom. Na Ľahkom len sčítanie a odčítanie, od Stredného aj (a + b) × c. Voľba sa ukladá.
- Peniaze (#7): súčet mincí, výdavok v eurách a centoch, premena eur na centy, nákup viacerých kusov, na úrovni Mudrc nákup dvoch vecí s výdavkom z 2 €.
- Hodiny a čas (#7): ciferník s ručičkami v geometrii (Ľahké celé hodiny, Stredné štvrťhodiny, Ťažké po 5 minútach) a výpočet, koľko minút niečo trvalo (Expert, Mudrc).
- Unit testy pre všetky úrovne a nové typy úloh, vrátane kontroly spodných hraníc, pestrosti úloh, histórie, zátvoriek, peňazí a hodín.

### Zmenené
- Ručné nastavenia rozsahu počtov a najväčšieho činiteľa v menu nahradil výber úrovne. Počet úloh v kole ostal.
- Ovládanie klávesmi `1` až `5` podľa počtu odpovedí, pri písaní `0` až `9`, `Backspace` a `Enter`.
- Zvolená úroveň má v menu biely rámik a zelenú fajku, ostatné úrovne sú bledšie. Počas hry je úroveň stále viditeľná ako farebný štítok v hornej lište.

### Opravené
- Správny tvar slova v texte „Obrazec má 3 štvorčeky“.

## [1.0.0] - 2026-12-16 (pôvodne 0.1.0, PR #1)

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
