---
id: R00021
status: Neu
datum: 2026-11-30
---

# R00021: Browser-Varianten ausdünnen, die tiefere Tests schon decken

## Beschreibung

Die drei teuersten Browser-Klassen der Akzeptanz (`EigenesPasswortImBehaelterBrowserTests`, `BoardWechselnImBrowserTests`, `AufgabeAnlegenImBrowserTests`) erzeugen ihre Kreuzprodukte nicht mehr über jede Kombination, sondern über **Äquivalenzklassen** der Oberfläche: Jeder Weg × jeder Behälter × jede Ausgangsklasse bleibt, gleichwertige Ausgänge und die zweite Rolle bekommen eigene, wenige Fälle. Aus 275 Fällen werden 147. Kein Akzeptanzkriterium verliert seine Probe: eine Belegliste führt je Kriterium den Test vorher und nachher, und für jede zusammengelegte Variante gibt es einen Mutanten, der nachher rot wird.

Zahlt ein auf: [Vision](R00000-vision.md) — Leitplanke 10 (ATDD mit eigenem Akzeptanztest-Projekt, jeder Test gegen das echte Programm). Die Anforderung ist Entwicklungs-Infrastruktur und zahlt auf keinen Zielbild-Punkt ein. Sie hält die Browser-Probe der Leitplanke bezahlbar. Auftrag des Betreibers (2026-11-30) zur Frage, warum die Akzeptanztests so lange dauern: „1, 2 und 3“. Die Projektregel „Formular in einem flüchtigen Behälter“ (`AI-Team/entwickler.md`) hat der Betreiber dafür am 2026-11-30 gelockert.

### Domänenbezug
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md) — die zweite sichtbare Rolle neben `mi`

Begriffe, die das Glossar nicht führt (es führt nur Produktbegriffe; Offene Fragen):
- **Achse**: eine Aufzählung, aus der die Fälle einer Browser-Klasse entstehen: Behälter (Kontomenü, Board-Popover), Weg (wie der Behälter geschlossen wird), Ausgang (Antwort des Servers oder des Netzes), Rolle (`mi`, Superadmin).
- **Ausgangsklasse**: Ausgänge, die im Oberflächen-Code denselben Zweig und denselben sichtbaren Zustand erzeugen (Netzabbruch und Serverfehler beim Passwort). Der erste Wert in der Reihenfolge der Aufzählung ist der **Vertreter**, die übrigen sind **Mitglieder**.
- **Vertreterfall**: ein Fall je Behälter × Weg × Ausgangsklasse für `mi`.
- **Mitgliedsfall**: ein Fall je weiterem Mitglied einer Klasse, mit demselben Prüfkörper wie der Vertreter.
- **Spiegelfall**: ein Fall für den Superadmin. Die Spiegelfälle decken zusammen jedes Paar Rolle × Weg, Rolle × Ausgangsklasse und Rolle × Behälter.
- **Belegliste**: das Dokument `Dokumentation/Tests/Belegliste-172.md`. Es führt je Akzeptanzkriterium den Test vorher und nachher, den Mutanten und den Test, an dem er nachher rot wird.

## User Stories

### US-1

**Der entwickler bekommt nur Fälle, die etwas Eigenes prüfen**

Als entwickler, der eine der drei Browser-Klassen ändert, möchte ich, dass die Fälle aus den Aufzählungen über Ausgangsklassen entstehen, damit ich je Gate nicht 128 Fälle mit je rund 8 s bezahle, die denselben Zweig der Oberfläche wiederholen, und ein neuer Ausgang trotzdem rot ist, bis er eingeordnet ist.

**Szenario: die Passwort-Klasse nach dem Umbau**
- **Gegeben** der Stand der Karte mit zwei Behältern, fünf Wegen, sechs Passwort-Ausgängen in fünf Klassen und den Rollen `mi` und Superadmin
- **Wenn** der entwickler die Fälle von `EigenesPasswortImBehaelterBrowserTests` auflistet
- **Dann** sind es 56 Fälle: 2 × 5 × 5 = 50 Vertreterfälle, 1 Mitgliedsfall (Serverfehler) und 5 Spiegelfälle (die größere Zahl von 5 Wegen und 5 Klassen); vorher waren es 2 × 2 × 5 × 6 = 120

**Szenario: ein neuer Ausgang ohne Klasse**
- **Gegeben** eine Kopie des Standes, in der `Passwortausgang` einen siebten Wert bekommt, der keiner Klasse zugeordnet ist
- **Wenn** der entwickler das Akzeptanzprojekt baut und die Fälle erzeugt
- **Dann** bricht der Bau oder die Erzeugung ab und nennt den neuen Wert

### US-2

**Der code-reviewer sieht, dass kein Kriterium seine Probe verliert**

Als code-reviewer, der den Umbau prüft, möchte ich je Akzeptanzkriterium den Test vorher und nachher und einen Mutanten mit seinem roten Test sehen, damit ich das Ausdünnen am Beleg abnehme und nicht an der Vermutung, dass zwei Fälle gleich seien.

**Szenario: Mutant einer zusammengelegten Klasse**
- **Gegeben** eine Kopie des Standes der Karte, in der `passwort-aendern.js` den Zweig „Änderung hat nicht geklappt“ verloren hat
- **Wenn** der code-reviewer `EigenesPasswortImBehaelterBrowserTests` fährt
- **Dann** sind der Vertreterfall Netzabbruch und der Mitgliedsfall Serverfehler rot
- **Und** die Belegliste nennt genau diesen Mutanten mit diesen beiden Tests

### US-3

**Der Director sieht die Ersparnis gemessen**

Als Director, der das Gate je Karte fährt, möchte ich die Laufzeit der drei Klassen vorher und nachher unter gleichen Bedingungen gemessen sehen, damit ich über die Folgeklassen nach Zahlen entscheide.

**Szenario: gepaarte Messung**
- **Gegeben** der Stand vor dem Umbau und der Stand der Karte, beide nach I0170 mit derselben Zahl von Workern auf demselben Rechner
- **Wenn** der entwickler die drei Klassen abwechselnd an beiden Ständen fährt
- **Dann** nennt sein Bericht je Lauf die Summe der drei Klassen und die Rechnerlast
- **Und** die Summe nachher ist höchstens 0,70 × der Summe vorher

## Funktionale Anforderungen

- Ein Variantenraster (A00077) erzeugt die Kreuzprodukt-Fälle der drei Klassen aus den Aufzählungen in drei Fallarten: Vertreter, Mitglied, Spiegel (ADR-0029, Entscheidung 1 Festlegung 2).
- Die Zuordnung Ausgang → Ausgangsklasse steht je Aufzählung an einer Stelle im Treiber; ein Wert ohne Klasse bricht Bau oder Erzeugung.
- Weg und Behälter werden nie zusammengelegt (Grenze G4); die Einzeltests außerhalb der Kreuzprodukte (13 im Boardwechsel, 14 in der Aufgabenklasse) bleiben unverändert (G3).
- Klassen dieser Karte (je Aufzählung Vertreter zuerst):
  - Passwort: {Netzabbruch, Serverfehler}; Geändert, Bisheriges falsch, Regelverstoß am Server und Sitzung abgelaufen je eine eigene Klasse.
  - Boardwechsel: {Serverfehler, Netzabbruch}; Treffer, keine Treffer, ältere Antwort und Antwort nach dem Schließen je eine eigene Klasse.
  - Aufgabe: {Zuständige unbekannt, Zuständige ungültig}, {Netzabbruch, Fristablauf}; Angelegt, Titel ungültig und Serverfehler je eine eigene Klasse.
- Die Belegliste `Dokumentation/Tests/Belegliste-172.md` schreibt der entwickler mit dem Umbau, je Klasse ein Commit in der Reihenfolge Passwort → Boardwechsel → Aufgabe (ADR-0029, Entscheidung 4 A).
- Nach dem Umbau schreibt `testauswahl.py lernen` die neuen Klassendauern in `Werkzeuge/Testauswahl/laufzeiten.json`.

## Nicht-funktionale Anforderungen

- Performance: Summe der drei Klassen gepaart gemessen nachher ≤ 0,70 × vorher (erwartet 147 ÷ 275 ≈ 0,53, weil die Kosten am Fall hängen: 7,8–8,5 s je Fall im TRX von #11). Die Schätzung des architekt (2 260 s → ≈ 1 219 s, Σ ÷ 3 der Akzeptanz 28,0 → ≈ 22,3 Minuten) steht im Bericht als Beobachtung, nicht als Gate.
- Wiederholbar: gleiche Aufzählungen ergeben dieselben Fälle in derselben Reihenfolge mit denselben Namen.
- Sicherheit: keine neue Abhängigkeit; Board (46767) und Demo (46780) bleiben unberührt.

## Akzeptanzkriterien

In Klammern die vorgeschlagene Testebene; die endgültige nennt der entwickler im Bericht. Einen Interactor in `KanbanE.BL` gibt es nicht (Test-Infrastruktur ohne Fachlogik). Mutanten laufen nur auf committetem Stand in einer eigenen Kopie (gemeinsame Regeln).

### Fälle

- [ ] **K1 Fallzahlen** (Einheit ohne Browser im Akzeptanzprojekt; Auflistung der Tests als Probe)
  - Gegeben der Stand der Karte, wenn die Fälle erzeugt werden, dann hat `EigenesPasswortImBehaelterBrowserTests` 56 Fälle, `BoardWechselnImBrowserTests` 50 (37 aus dem Raster und 13 Einzeltests) und `AufgabeAnlegenImBrowserTests` 41 (27 und 14).
  - Rechenbeispiel Boardwechsel: 5 Klassen × 6 Wege = 30 Vertreter + 1 Mitglied (Netzabbruch) + 6 Spiegel (die größere Zahl von 6 Wegen und 5 Klassen) = 37. Aufgabe: 5 × 4 = 20 + 2 Mitglieder + 5 Spiegel (die größere Zahl von 4 Versuchen und 5 Klassen) = 27.
  - Die Namen der 27 Einzeltests sind vorher und nachher gleich.
  - Heute rot: 120, 85, 70.
- [ ] **K2 Abdeckung des Rasters** (Einheit ohne Browser, unter 1 s)
  - Gegeben die Achsen der drei Klassen, wenn das Raster sie erzeugt, dann kommt jeder Wert jeder Achse in mindestens einem Fall vor. Jedes Tripel Behälter × Weg × Ausgangsklasse kommt für `mi` genau einmal vor, jedes Paar Rolle × Weg, Rolle × Ausgangsklasse und Rolle × Behälter mindestens einmal, und jedes weitere Mitglied einer Klasse mindestens einmal. Geprüft wird die ganze Menge, nicht ein Beispiel.
  - Zweimal erzeugt ergeben dieselben Namen in derselben Reihenfolge; jeder Name zeigt Klasse, Mitglied, Rolle und Art.
  - Mutanten, je rot: Spiegelfälle ohne Wechsel des Behälters; ein Mitgliedsfall fehlt.
  - Heute rot: Raster und Test fehlen.
- [ ] **K3 Neuer Ausgang ohne Klasse** (Einheit bzw. Bau)
  - Gegeben eine Kopie, in der `Passwortausgang` einen Wert ohne Klasse bekommt, wenn das Akzeptanzprojekt gebaut und die Fälle erzeugt werden, dann bricht eines von beiden mit dem Namen des Werts ab.
  - Gegeben eine Kopie mit einem neuen Wert in `Behaelterweg`, dann steigt die Zahl der Passwort-Vertreter um 2 × 5 = 10, ohne weitere Änderung.

### Belege

- [ ] **K4 Mutanten der Oberfläche** (Browser-Akzeptanz in einer Kopie, Probe des entwicklers, gegengefahren vom code-reviewer)
  - Gegeben der Stand der Karte und je ein Mutant, wenn die betroffene Klasse läuft, dann sind Vertreter **und** Mitgliedsfall rot:
    - `passwort-aendern.js` ohne den Zweig „nicht geklappt“ → Netzabbruch und Serverfehler;
    - `zeigeSuchfehler` in `board-wechsel.js` leer → Serverfehler und Netzabbruch;
    - `status === 0` in `aufgabe-neu.js` entfernt → Netzabbruch und Fristablauf.
  - `setzeAusgangsfokus` holt den Fokus immer in den Ausgang → mindestens die Fälle der Wege rot, die den Fokus im Kopf lassen.
  - Fokus nach einem Fehlschlag im Aufgabendialog fehlt → mindestens ein Fall rot.
- [ ] **K5 Rollen-Mutante** (Browser-Akzeptanz in einer Kopie)
  - Gegeben je Klasse eine Kopie, in der ein Zweig der Oberfläche den Superadmin erkennt und den Fokus anders setzt, wenn die Klasse läuft, dann ist mindestens ein Spiegelfall rot.
  - Wertet ein Zweig in `wwwroot/*.js` die Rolle wirklich aus, wird die Rolle für diese Klasse wieder volle Achse (G5); das steht dann in der Belegliste.
- [ ] **K6 Unterschied unten geprüft** (Integration bzw. API-Akzeptanz ohne Browser)
  - Gegeben eine Kopie, in der der Server bei 21 Zuständigen `zustaendige.unbekannt` statt `zustaendige.ungueltig` antwortet, wenn `AufgabeAnlegenTests` läuft, dann ist dort ein Test rot.
  - Für jede andere zusammengelegte Klasse steht in der Belegliste der tiefere Test, der den Unterschied prüft, oder „kein Unterschied unten (beide Antworten im Browser gefälscht)“.
- [ ] **K7 Belegliste vollständig** (Review-Punkt, Probe am TRX)
  - Gegeben die Belegliste im Commit, wenn der code-reviewer sie gegen die Anforderungen R00008, R00009 und R00013 liest, dann hat jedes Kriterium, das eine der drei Klassen am Vorher-Stand probt, eine Zeile mit Test vorher (voller Name, Ebene), Test nachher, Art, Mutant und dem Test, an dem der Mutant rot wurde.
  - Jeder Name der Spalte „nachher“ steht im TRX des Gate-Laufs der Karte und ist bestanden.
  - Positivkontrolle: Die Probe meldet einen erfundenen Namen als fehlend.

### Wirkung

- [ ] **K8 Laufzeit gepaart** (Probe des entwicklers, kein Dauertest)
  - Gegeben der Stand vor dem Umbau und der Stand der Karte, beide nach I0170, wenn die drei Klassen an beiden Ständen abwechselnd mit derselben Zahl von Workern laufen und die Last je Lauf genannt ist, dann ist die Summe nachher ≤ 0,70 × vorher.
  - Rechenbeispiel: vorher 2 260 s, nachher 1 219 s → 0,54 ≤ 0,70, grün. Nachher 1 650 s → 0,73, rot.
  - Der Bericht nennt die Summen und die Σ ÷ 3 der Akzeptanz als Beobachtung.
- [ ] **K9 Gate-Werkzeuge stimmig** (Probe am Befehl)
  - Gegeben der Stand der Karte nach `testauswahl.py lernen` mit dem TRX der Messung, wenn `testauswahl.py pruefen` läuft, dann endet es mit Ausgang 0.
  - In `laufzeiten.json` stehen für die drei Klassen 56, 50 und 41 Tests.
  - `git diff` zum Vorher-Stand zeigt keine Änderung an `Werkzeuge/Testauswahl/zuordnung.toml`.
  - Heute: `pruefen` Ausgang 0 (geprüft am 2026-11-30 auf `ea04a71`), `laufzeiten.json` 120, 85, 70.

## Betroffene Verzeichnisstruktur

- `Source/KanbanE.AcceptanceTests/Testsprache/`: Variantenraster (A00077).
- `Source/KanbanE.AcceptanceTests/Treiber/`: Zuordnung Ausgang → Klasse neben `Passwortausgang` (`Anmeldeseite.Passwort.cs`), `Suchausgang` (`Suchausgang.cs`) und `Aufgabenausgang` (`Aufgabendialog.cs`).
- `Source/KanbanE.AcceptanceTests/Testfaelle/{Benutzer,Boards,Aufgaben}/`: die drei Klassen nutzen das Raster in `[TestCaseSource]`.
- Der Test des Rasters liegt in einem Ordner, den `zuordnung.toml` schon kennt (sonst wird `pruefen` rot, K9).
- `Dokumentation/Tests/Belegliste-172.md` (neuer Ordner, A00078).
- `Werkzeuge/Testauswahl/laufzeiten.json`: neue Dauern über `lernen`.

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (B0281–B0288). Welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler.

1. **Raster**
   - 1.1 Rastertest zuerst, rot am heutigen Stand (B0281)
   - 1.2 Variantenraster erzeugen (B0282)
   - 1.3 Ausgangsklassen im Treiber (B0283)
2. **Belegliste vorher** am Stand vor dem Umbau (B0284)
3. **Umbau je Klasse**, je ein Commit mit Belegliste-Zeilen und Mutanten
   - 3.1 Passwort (B0285)
   - 3.2 Boardwechsel (B0286)
   - 3.3 Aufgabe (B0287)
4. **Messen**: gepaarte Laufzeit, `lernen`, `pruefen` (B0288)

Kein Artboard: D0019 hat keinen Bildschirm.

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

Entscheidungen und Varianten: [ADR-0029](../Dokumentation/ADRs/0029-browser-varianten-ausduennen-aequivalenzklassen-mit-mitgliedsfaellen-spiegelfaelle-je-rolle-belegliste-mit-mutant-reihenfolge-nach-ersparnis-und-grenze.md), Entscheidungen 1 A bis 4 A mit den Grenzen G1–G5. Bausteine: [A00077 Variantenraster](../Dokumentation/Architektur/A00077-variantenraster.md), [A00078 Belegliste](../Dokumentation/Architektur/A00078-belegliste.md); Aspekt [X00011 Browser-Varianten und Beleglage](../Dokumentation/Architektur/Aspekte/X00011-browser-varianten-und-beleglage.md).

**Wichtige Einstiegsstellen:** die `[TestCaseSource]`-Methoden der drei Klassen (heute verschachtelte Schleifen über `Enum.GetValues`); die Aufzählungen im Treiber.

Bausteine nach Art (Namen entscheidet der entwickler):
- Variantenraster (Operation, pur): Achsen und Klassenabbildung → Fälle mit Namen und Art.
- Klassenabbildung je Ausgang (Operation, pur): `switch` ohne Rückfall auf einen Standardwert.
- Prüfkörper je Klasse: Vertreter und Mitglied rufen denselben Prüfkörper, sodass ein Auseinanderlaufen den Mitgliedsfall rot macht (ADR-0029, Szenario 4).

### Änderungen an bestehenden Klassen

- `EigenesPasswortImBehaelterBrowserTests`, `BoardWechselnImBrowserTests`, `AufgabeAnlegenImBrowserTests`: Fallquelle über das Raster; Prüfkörper und Einzeltests bleiben.
- `Anmeldeseite.Passwort.cs`, `Suchausgang.cs`, `Aufgabendialog.cs`: Klassenabbildung neben der Aufzählung.

## Tests

Nach dem Skill `test-pyramide`. „Interactor je Interaction“ greift nicht, weil es keine Fachlogik gibt.

**Kandidaten für Unit Tests (pure Logik nach IOSP):** Variantenraster und Klassenabbildung (K1, K2, K3), im Akzeptanzprojekt ohne Browser.
**Integration:** der tiefere Beleg des Unterschieds (K6) mit vorhandenen Tests.
**E2E:** die drei Browser-Klassen selbst (Browser-Eigenes: Fokus, Ansage, Verdeckung); K4 und K5 als Mutantenproben in einer Kopie. K7 bis K9 sind Proben am Commit und am Befehl.

## Abhängigkeiten

- Abhängig von: I0170 Akzeptanztests parallel ausführen (R00019, Status `rot`, liegt auf `karte/170`): Die gepaarte Messung (K8) und die Dauern in `laufzeiten.json` gelten für den parallelen Lauf (Director 2026-11-30). ADR-0029 und die Bausteine liegen auf `karte/172`.
- Blockiert: keine Interaction über `Braucht`. Nach der Messung entscheidet der Director über die Folgeklassen (`BoardAnlegenImBrowserTests`, Kreuzprodukte in `KarteZiehenTests`) als eigene Karte.

## Offene Fragen

- **Laufzeitgrenze** (Director): Der architekt schlägt „≤ 1 300 s, Σ ÷ 3 ≤ 23 Minuten“ vor. Die 1 219 s sind aus seriellen Dauern geschätzt, nach I0170 laufen die Klassen parallel mit Kontention, und 1 300 s lägen nur 7 % über der Schätzung. Empfehlung: gepaarte Senkung (K8) mit ≥ 30 % Abstand zu beiden Seiten; die absoluten Zahlen nur als Beobachtung. Vorläufig gilt die Empfehlung.
- **Allquantor in R00013** (Director): Das Kriterium „Für jeden Ausgang …, jeden Schließweg … und für `mi` wie den Superadmin gilt …“ wird jetzt über Äquivalenzklassen abgenommen (jeder Wert, jedes Paar mit der Rolle, nicht jedes Tripel). Empfehlung: R00013 bleibt unverändert, die Lesart steht hier und in der Belegliste; Grundlage ist die Lockerung der Projektregel durch den Betreiber. Vorläufig gilt die Empfehlung.
- **Ersteller der Belegliste in A00078** (architekt): A00078 nennt den testability-consultant, der Director hat den entwickler bestimmt. Empfehlung: Berichtigung beim Modellabgleich nach dem Merge.
- **Begriffe Achse, Ausgangsklasse, Vertreter, Mitgliedsfall, Spiegelfall, Belegliste** (fachspezialist): fehlen im Glossar. Empfehlung: Erklärung bleibt in dieser Anforderung wie bei R00018 bis R00020.

## Manuelle Vorbereitungstätigkeiten

- Keine. Die Projektregel ist auf `main` gelockert (2493d73); der Bau beginnt nach dem Merge von I0170 und holt `main`.

## Manuelle Nachbereitungstätigkeiten

- architekt, nach dem Merge: ADR-0029 auf `Akzeptiert` setzen, A00077/A00078 auf den gebauten Stand bringen (Director 2026-11-30).
- Director: über die Folgeklassen nach der Messung entscheiden.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser war die Frage des Betreibers, warum die Akzeptanztests so lange dauern. Die drei Klassen kosten 2 260 s, 45 % der Akzeptanz, und jeder Fall kostet rund 8 s unabhängig vom Inhalt, weil er Datenbank, Programm und Chromium neu anlegt. Der Hebel ist deshalb die Zahl der Fälle. Die Vermutung der Karte, die Fälle doppelten tiefere Tests, stimmt nur zum Teil: Die Antworten sind im Browser gefälscht, geprüft werden Fokus, Ansage und Verdeckung. Die Wiederholung liegt innerhalb des Browsers: Ausgänge, die denselben Zweig nehmen, und eine Rolle, die der Browser-Code nicht auswertet. Legt das Raster diese Fälle zu Klassen mit Vertreter, Mitglied und Spiegel zusammen, sinkt die Zahl von 275 auf 147. Damit sinkt die Klassenzeit um rund die Hälfte, und die Passwort-Klasse setzt nicht mehr allein die untere Schranke der Wanduhr. Die Belegliste mit Mutanten zeigt, dass die Ersparnis keine Probe kostet. Der Fehler in der Klassenabbildung macht einen neuen Ausgang rot, so bleibt der Zweck der alten Projektregel erhalten.

## Missing-Docs

- Ob NUnit `[TestCaseSource]` die Reihenfolge der erzeugten Fälle in jeder Ausführung beibehält, ist für K2 („gleiche Namen in gleicher Reihenfolge“) nur am Raster selbst prüfbar, nicht an der Ausführung; die Prüfung gilt deshalb dem Raster.

## Notizen

**Verworfene Alternativen** (Umfang; die technischen Varianten stehen in ADR-0029):
- **Nach Kosten streichen** (teuerste Fälle, jede dritte Zeile): streicht zufällig auch einzigartige Belege.
- **Nur Doppelprüfungen zur tieferen Ebene streichen**: im Kreuzprodukt gibt es fast keine; das Hauptvolumen bliebe.
- **Vollprodukt in den Nachtlauf (#174)**: verworfen, bleibt aber Rückfall, falls eine Mutante zeigt, dass eine Klasse nicht gleichwertig ist.
- **Je Klasse eine eigene Interaction**: nicht geschnitten. Jede braucht Raster, Klassenabbildung und Belegliste zuerst, und K7 bis K9 gelten über alle drei; die Klassen bleiben eigene Commits (ADR-0029, Entscheidung 4 A).
- **Absolute Laufzeitgrenze 1 300 s**: verworfen zugunsten der gepaarten Senkung (K8), siehe Offene Fragen.

**Außerhalb dieser Anforderung:** `PruefeGueltigesPasswortAsync` bleibt ohne Messung unverändert (Director 2026-11-30); Folgeklassen `BoardAnlegenImBrowserTests` und `KarteZiehenTests`; Hot-Path-Liste in `AI-Team/factory.md` (Director: nicht nötig); eine maschinelle Prüfung der Belegliste im Gate.

**Umfang:** Browser-Varianten ausdünnen, die tiefere Tests schon decken (I0172) = 8 Bubbles: 3 Standard (~2h), 5 unklar (2–4h). Rest: 6h klar + 10–20h unklar · Richtwerte (ungemessen).
