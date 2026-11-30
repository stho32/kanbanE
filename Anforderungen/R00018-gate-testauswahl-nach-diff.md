---
id: R00018
status: Neu
datum: 2026-11-30
---

# R00018: Gate höchstens 30 Minuten — Testauswahl nach Diff

## Beschreibung

Das Gate einer Karte fährt nicht mehr alle Tests, sondern eine Auswahl, die ein Werkzeug aus dem Diff der Karte bildet: immer den festen Kern, jede Klasse, deren Testdatei die Karte ändert, und nach Rang so viele weitere zugeordnete Klassen, dass die Schätzung höchstens 30 Minuten Wanduhr einschließlich Bau ergibt. Was dafür zurückgestellt wird, nennt das Werkzeug mit Dauer und Grund; nichts fällt still weg, und ein Filter, der nichts trifft, gilt nicht als grün. Der vollständige Testlauf bleibt ein eigener Lauf am Ende der Gesamtentwicklung (I0174, Karte #174) und ist nicht Teil dieser Anforderung.

Zahlt ein auf: [Vision](R00000-vision.md) — Leitplanke 10 (ATDD mit eigenem Akzeptanztest-Projekt, jeder Test gegen das echte Programm). Die Anforderung ist Entwicklungs-Infrastruktur und zahlt auf keinen Zielbild-Punkt ein; sie hält die Leitplanke bezahlbar, indem das Gate trotz wachsender Akzeptanz-Suite in 30 Minuten endet. Auftrag des Betreibers (2026-11-30, wörtlich): „Es kann einen vollständigen Testlauf geben, aber das Gate sollte nur max. 30 Minuten laufen. Die Tests dafür sollten klug gewählt werden je nach Änderung.“

Hinweis zum Domänenwissen: Das Glossar beschreibt das Produkt; „Gate“, „Testauswahl“, „Kern“, „Muss-Menge“ und „zurückgestellt“ stehen nicht darin (Offene Fragen). In dieser Anforderung heißt **Kern** die feste Menge aus ADR-0026 Entscheidung 3, **Muss-Menge** der Kern und jede Klasse mit geänderter Testdatei (Rang 0), **zurückgestellt** eine Klasse, die das Budget nicht mehr fasst.

## User Stories

### US-1

**Der Director fährt das Gate einer kleinen Karte in Minuten**

Als Director der Software-Factory, der das Gate einer Karte im Worktree fährt, möchte ich nur die Tests laufen lassen, die die Änderung betreffen, damit die Karte nach Minuten statt nach 87 Minuten weiterziehen kann.

**Szenario: nur Dokumente geändert**
- **Gegeben** ein Worktree, dessen Diff gegen `main` nur Dateien unter `Dokumentation/` und `Anforderungen/` ändert
- **Wenn** der Director `waehle --basis $(git merge-base HEAD main)` fährt und danach `dotnet test` mit dem erzeugten Filter
- **Dann** laufen genau die Klassen von `KanbanE.BL.Tests` und `GeruestProgrammStartenTests`, der Ausgang von `waehle` ist 0
- **Und** `abgleichen` schreibt eine Zeile `Gate: <n> Klassen / <m> Tests · Soll <x> min · Ist <y> min (Bau <b> min) · zurückgestellt 0 Klassen (0 min), Liste: auswahl.md` mit Soll unter 5 min

**Szenario: eine Datei der Oberfläche geändert**
- **Gegeben** ein Diff, der nur `Source/KanbanE.Web/wwwroot/board-wechsel.js` ändert
- **Wenn** der Director `waehle` fährt
- **Dann** stehen `BoardWechselnImBrowserTests` (Grund `direkt`) und die Integrationsklassen des Themas Boards in der Auswahl, und keine Integrations- oder Akzeptanzklasse des Themas Benutzer

### US-2

**Der Director sieht, was eine große Karte nicht geprüft hat**

Als Director, der das Gate einer Karte mit vielen Änderungen fährt, möchte ich jede zurückgestellte Klasse mit Dauer und Grund sehen, damit ich sie im Kartenkommentar nennen kann und niemand eine gekappte Auswahl für den vollständigen Lauf hält.

**Szenario: Kappung**
- **Gegeben** der Diff von `main..karte/62` (47 Dateien, Themen Boards und Aufgaben)
- **Wenn** der Director `waehle` fährt
- **Dann** endet es mit Ausgang 10, und `auswahl.md` listet jede zurückgestellte Klasse mit Dauer in Sekunden und dem Grund `budget`
- **Und** die neuen Testklassen `KarteZiehenTests` und `KarteBewegenProtokollTests` stehen auf Rang 0 in der Auswahl

**Szenario: Muss-Menge allein über dem Budget**
- **Gegeben** der Diff der Karte #51, der vier Browser-Testklassen mit zusammen 1 698 s ändert
- **Wenn** der Director `waehle` fährt
- **Dann** endet es mit Ausgang 11, alle vier Klassen stehen in der Auswahl, und die Kurzfassung nennt „Muss-Menge allein über Budget“ mit Soll 31,3 min

### US-3

**Der entwickler erfährt vor dem Merge, dass sein neuer Ordner keine Tests zieht**

Als entwickler der Factory, der ein neues Thema `Kommentare` in der Fachlogik anlegt, möchte ich, dass das Gate rot wird, solange das Thema keiner Zuordnung folgt, damit seine Tests nicht unbemerkt aus jeder künftigen Auswahl fallen.

**Szenario: neuer Ordner ohne Zuordnung**
- **Gegeben** ein Worktree mit dem neuen Ordner `Source/KanbanE.BL/Kommentare/` und einer Datei darin, ohne Eintrag in `zuordnung.toml` und ohne Testordner gleichen Namens
- **Wenn** `pruefen` läuft
- **Dann** endet es mit Ausgang 1 und nennt `Source/KanbanE.BL/Kommentare/`
- **Und** nach dem Eintrag als Thema endet es mit Ausgang 0

## Funktionale Anforderungen

- Das Werkzeug liegt unter `Werkzeuge/Testauswahl/` (Python 3.11 oder neuer, nur Standardbibliothek) und hat vier Befehle: `waehle`, `pruefen`, `abgleichen`, `lernen` (ADR-0026, Entscheidung 1).
- `waehle` liest die geänderten Pfade aus `git diff --name-only --no-renames <basis> HEAD`; die Basis gibt der Aufrufer vor (im Worktree `git merge-base HEAD main`, auf `main` die Marke `refs/gate/gruen`, die der Director nach jedem grünen Gate setzt). Eine unbekannte Basis ist Ausgang 2, ein Rückfall auf `HEAD~1` gibt es nicht.
- Die Zuordnung folgt dem Ordner (Thema), Ausnahmen stehen in `zuordnung.toml`; Rang und Auffüllen folgen ADR-0026, Entscheidung 4 (Rang 0 bis 5, je Rang billigste zuerst, Muss-Menge nie gekappt).
- Ausgänge von `waehle`: 0 im Budget, 10 gekappt, 11 Muss-Menge allein über Budget, 2 Aufruf- oder Zuordnungsfehler; 10 und 11 sind Meldungen, kein Rot. Mit `--ohne-kappung` wird nichts zurückgestellt; der Ausgang ist dann 0 (bzw. 11), und eine Soll-Zeit über dem Budget steht als Warnung in Kurzfassung und `auswahl.md`.
- `waehle` nennt Zusatzbefehle außerhalb von `dotnet test` und führt sie nie aus: `bash Auslieferung/Tests/vertrag.sh` bei Änderungen unter `Auslieferung/` oder `.github/workflows/`, bei Workflows zusätzlich `actionlint` (Image `rhysd/actionlint:1.7.12`).
- `pruefen` ist rot (Ausgang 1) für einen obersten Ordner der Fachlogik, des Hosts oder eines Testprojekts ohne bekanntes Thema, Alias oder Hilfsordner, für eine Datei in `wwwroot/` ohne ausdrückliche Regel und für eine Leitklasse oder ein `direkt`-Muster ohne Treffer; alles andere ist Hinweis.
- `abgleichen` ist rot (Ausgang 1), wenn eine gewählte Klasse kein Ergebnis hat oder ein Test nicht bestanden hat; es schreibt die Gate-Zeile für den Kartenkommentar.
- `lernen` schreibt Sekunden und Testzahl je gelaufener Klasse, den Faktor je Testprojekt und den gemessenen Aufschlag für Bau und Start in `laufzeiten.json`.

## Nicht-funktionale Anforderungen

- Performance: Das Gate endet nach höchstens 30 Minuten Wanduhr einschließlich Bau, gesichert über die Schätzung (Summe der gewählten Klassen je Testprojekt ≤ Budget − Aufschlag), nicht über einen Abbruch. Ausnahme: Ausgang 11, den der Director meldet und hinnimmt (Director 2026-11-30). `waehle` selbst braucht wenige Sekunden.
- Wiederholbarkeit: gleicher Diff, gleiche Regeln, gleiche Laufzeitdaten → dieselben Bytes in allen drei Ausgabedateien.
- Sicherheit: Das Werkzeug liest Git und Dateien, startet keinen Dienst und schreibt außer bei `lernen` nur in den Ausgabeordner. Keine neue Abhängigkeit.

## Akzeptanzkriterien

In Klammern die vorgeschlagene Testebene; die endgültige nennt der entwickler im Bericht. Einen Interactor in `KanbanE.BL` gibt es nicht: keine Fachlogik, das Werkzeug liegt außerhalb der Solution (ADR-0026, Entscheidung 3). Die Kriterien laufen als `unittest` gegen die Funktionen des Werkzeugs (Einheit) bzw. mit Wegwerf-Git-Repository oder Kopie des Baums (Integration) und als Probe am Befehl. **Laufzeit-Vorlage** heißt: eine feste Laufzeitdatei der Tests mit dem Anfangsstand aus den TRX der Gates #51 und #11 — nicht die lebende `laufzeiten.json`, damit `lernen` keinen Fall kippt. Budget 1 800 s, Aufschlag 180 s, Faktor 1,0; die drei Testprojekte laufen gleichzeitig, das Gate ist das größte Projekt plus Aufschlag.

### Auswahl

- [ ] Gegeben der Diff „nur `Dokumentation/…` und `Anforderungen/…`“, wenn `waehle` läuft, dann enthält die Auswahl genau alle Klassen von `KanbanE.BL.Tests` und `GeruestProgrammStartenTests`, sonst nichts, und der Ausgang ist 0. Mutante „Rang 0 für `Dokumentation/` statt Kern“ → rot. (Einheit, Fallbuch)
- [ ] Gegeben die Fälle des Fallbuchs `tests/faelle.toml` — `wwwroot/board-wechsel.js` (erwartet `BoardWechselnImBrowserTests`, nicht erwartet `EigenesPasswortImBehaelterBrowserTests` des Themas Benutzer), `BL/Datenzugriff/SqlZugriff.cs` (erwartet alle Integrationsklassen und die Leitklassen aller Themen), `Treiber/Boardsicht.cs` (Boards, Browser), `Auslieferung/pruefen.sh` (Zusatz `vertrag.sh`), `.github/workflows/release.yml` (Zusätze `vertrag.sh` und `actionlint`) —, wenn das Fallbuch läuft, dann ist jeder Fall grün. Mutanten, jeder muss mindestens einen Fall rot machen: `board-*` auf Aufgaben statt Boards; `Datenzugriff` als `thema` statt `breit`; Kante Boards → Aufgaben gelöscht. Heute rot: es gibt kein Werkzeug. (Einheit, Fallbuch)
- [ ] Gegeben die Pfadlisten der Karten #51 und #11 (aus ihren Commits auf `main`) im Fallbuch, wenn `waehle` mit der Laufzeit-Vorlage läuft, dann steht jede Klasse, deren Testdatei der Diff ändert, auf Rang 0 in der Auswahl — für #51 `AufgabeAnlegenImBrowserTests`, `BoardAnsehenImBrowserTests`, `BoardWechselnApiTests`, `BoardWechselnImBrowserTests`, `BoardsucheTests`, für #11 `AuslieferungTests`, `AuslieferungStartTests`, `ProgrammquelleTests`, `NurHttpsTests`, `MigrationenEinspielenTests` —, `GeruestProgrammStartenTests` steht im Kern, und die Ausgänge sind #51 → 11 (Soll 1 698 s + 180 s = 1 878 s = 31,3 min) und #11 → 0 (Soll = Integration 780 s + 180 s = 960 s = 16,0 min). (Einheit, Fallbuch)

### Budget und Kappung

- [ ] Gegeben im Akzeptanzprojekt die Muss-Menge 600 s, auf Rang 2 die Klassen A 500 s, B 400 s, C 300 s, auf Rang 5 L 90 s, in den anderen Projekten nur der Kern, wenn `waehle` auffüllt, dann wählt es C (900 s), B (1 300 s), stellt A zurück (1 800 s > 1 620 s), wählt L (1 390 s) und endet mit Ausgang 10; Soll = 1 390 s + 180 s = 1 570 s = 26,2 min, `auswahl.md` nennt A mit 500 s und Grund `budget`, die Kurzfassung „zurückgestellt 1 Klasse (8,3 min)“. Mit `--ohne-kappung` stehen A, B, C und L in der Auswahl, nichts ist zurückgestellt, Ausgang 0, Soll 2 070 s = 34,5 min mit der Warnung „über Budget 30 min“. Mutante „zurückgestellte Klassen nicht ausgegeben“ → rot. (Einheit)
- [ ] Gegeben eine Muss-Menge von 1 698 s im Akzeptanzprojekt (vier geänderte Testdateien), wenn `waehle` läuft, dann stehen alle vier in der Auswahl, keine weitere Akzeptanzklasse, der Ausgang ist 11, und Kurzfassung wie `auswahl.md` nennen „Muss-Menge allein über Budget“ mit Soll 31,3 min. Grenzwert: Muss-Menge genau 1 620 s → Ausgang 0 bzw. 10, nicht 11. Mutante „Kappung ignoriert die Muss-Menge“ → rot. (Einheit)
- [ ] Gegeben derselbe Diff und dieselben Daten, wenn `waehle` zweimal läuft, dann sind `auswahl.json`, `auswahl.filter` und `auswahl.md` byte-gleich; `auswahl.filter` ist eine Zeile aus `FullyQualifiedName~<Namensraum.Klasse>.` je gewählter Klasse, mit `|` verbunden, und die Soll-Zeit ist die Summe genau der Klassen in `auswahl.json`. Mutante „Filter ohne Punkt am Ende“ → rot (Treffer auf `BoardWechselnImBrowserTestsX`). (Einheit)

### Basis

- [ ] Gegeben ein Wegwerf-Repository ohne die Marke `refs/gate/gruen`, wenn `waehle --basis refs/gate/gruen` läuft, dann endet es mit Ausgang 2, die Meldung nennt `refs/gate/gruen`, und der Ausgabeordner bleibt leer; mit vorhandener Marke und einer Umbenennung `Testfaelle/Boards/A.cs` → `Testfaelle/Aufgaben/A.cs` stehen beide Pfade im Diff und beide Themen in der Auswahl. Mutanten „stilles `HEAD~1`“ und „Umbenennung nur als neue Datei“ → rot. (Integration, Wegwerf-Git-Repository)

### Aktualität

- [ ] Gegeben der echte Baum, wenn `pruefen` läuft, dann ist der Ausgang 0 (Positivkontrolle); in einer Kopie mit dem neuen Ordner `Source/KanbanE.BL/Kommentare/` ohne Eintrag, mit der neuen Datei `wwwroot/kommentar-liste.js` ohne ausdrückliche Regel bzw. mit einer Leitklasse, die keine Klasse trifft, ist der Ausgang je 1, und die Meldung nennt Ordner, Datei bzw. Leitklasse. Geprüft wird über alle obersten Ordner und alle Dateien in `wwwroot/`, nicht an Beispielen. Mutante „neues Thema ohne Eintrag bleibt grün“ → rot. (Integration, `unittest` gegen den echten Baum und eine Kopie)

### Abgleich nach dem Lauf

- [ ] Gegeben eine Auswahl mit drei Klassen und eine TRX, in der eine davon kein Ergebnis hat, wenn `abgleichen` läuft, dann endet es mit Ausgang 1 und nennt die Klasse; ebenso bei einem nicht bestandenen Test. Haben alle drei Ergebnisse und alle bestanden, ist der Ausgang 0, und die Gate-Zeile steht genau in der Form `Gate: 3 Klassen / <m> Tests · Soll <x> min · Ist <y> min (Bau <b> min) · zurückgestellt <k> Klassen (<z> min), Liste: auswahl.md`. Ist über 30 min oder um mehr als 50 % über Soll ist ein Hinweis („über 30 min“, „Laufzeitdaten veraltet“), kein Ausgang 1. Mutante „Klasse ohne Ergebnis akzeptiert“ → rot. (Einheit, TRX-Vorlagen)

### Laufzeitdaten und Nachrechnung

- [ ] Gegeben die TRX eines Gate-Laufs mit Bau von 140 s, wenn `lernen --trx <ordner> --build-sekunden 140` läuft, dann stehen je gelaufener Klasse Sekunden und Testzahl, je Testprojekt der Faktor (Wanduhr ÷ Summe der Testdauern; heute 1,0) und der Aufschlag 140 s in `laufzeiten.json`, nicht gelaufene Klassen bleiben unverändert, eine Klasse je Zeile, Schlüssel sortiert, und ein zweiter Lauf mit derselben TRX ändert kein Byte. (Einheit) Dazu Probe des entwickler, kein Dauertest: ein echter Gate-Lauf einer errechneten Auswahl mit Bau ergibt Ist ≤ Soll × 1,3, der gemessene Aufschlag für Bau und Start ersetzt die Vorgabe 180 s in `laufzeiten.json`, und `waehle` für `main..karte/62` endet mit Ausgang 10 und `KarteZiehenTests`, `KarteBewegenProtokollTests` auf Rang 0 (Index von `karte/62`); die Zahlen stehen im Bericht. (Probe)

## Betroffene Verzeichnisstruktur

- `Werkzeuge/Testauswahl/` im Wurzelordner (neben `Auslieferung/`): `testauswahl.py`, `zuordnung.toml` (von Hand gepflegt), `laufzeiten.json` (vom Werkzeug geschrieben), `tests/` mit `unittest`-Tests und Fallbuch `faelle.toml`, TRX- und Laufzeit-Vorlagen der Tests.
- Keine Änderung unter `Source/`; die Testklassen behalten Ordner und Namen.
- `AI-Team/factory.md` (Gate-Befehle, Coverage-Absatz, Marke `refs/gate/gruen`) ändert der Director, nicht diese Anforderung.

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (B0239–B0252). Welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler.

1. **Test zuerst**: Fallbuch mit den Fällen und den Pfadlisten von #51 und #11, rot (B0239)
2. **`waehle`**
   - 2.1 Geänderte Pfade aus Git, Umbenennung als alt und neu, unbekannte Basis als Fehler (B0240)
   - 2.2 Index der Testklassen aus dem Quelltext (B0241)
   - 2.3 Zuordnung lesen; Anfangsbelegung aus ADR-0026 mit Leitklassen und Kanten (B0242)
   - 2.4 Pfad → Wirkung (B0243)
   - 2.5 Kandidaten mit Rang und Grund (B0244)
   - 2.6 Dauer schätzen, 90-Perzentil für Unbekannte (B0245)
   - 2.7 Budget und Kappung (B0246)
   - 2.8 Auswahl schreiben, deterministisch (B0247)
   - 2.9 Befehl mit Ausgängen 0/10/11/2 (B0248)
3. **`pruefen`** über den ganzen Baum (B0249)
4. **`abgleichen`** mit TRX und Gate-Zeile (B0250)
5. **`lernen`** und Anfangsstand der Laufzeitdaten (B0251)
6. **Nachrechnung** am echten Lauf, Aufschlag messen und nachstellen (B0252)

Kein Artboard: D0019 hat keinen Bildschirm.

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

Die Entscheidungen und ihre Varianten stehen in [ADR-0026](../Dokumentation/ADRs/0026-gate-hoechstens-30-minuten-testauswahl-nach-diff-themenzuordnung-fester-kern-zeitbudget-und-python-werkzeug.md); die Bausteine sind [A00067 Testauswahl](../Dokumentation/Architektur/A00067-testauswahl.md), [A00068 Zuordnung](../Dokumentation/Architektur/A00068-zuordnung.md) und [A00069 Laufzeitdaten](../Dokumentation/Architektur/A00069-laufzeitdaten.md); der Aspekt ist [X00008](../Dokumentation/Architektur/Aspekte/X00008-gate-zeit-und-testauswahl.md).

**Wichtige Einstiegsstellen:** die vier Befehle von `testauswahl.py`; das Gate des Directors ruft sie in der Reihenfolge `pruefen` → `waehle` → Bau → `dotnet test --filter` → Zusatzbefehle → `abgleichen` → bei Hinweis `lernen` (ADR-0026, Entscheidung 5).

- Diff (Operation, Ressource Git): Basis → geänderte Pfade.
- Klassenindex (Operation, Ressource Dateisystem): Testprojekte → Testklassen (Projekt, Ebene, Thema, `FullyQualifiedName`, Kategorien).
- Regelwerk (Operation): `zuordnung.toml` → Regeln, Themen, Kern, Budget.
- Wirkung (Operation, pur): Pfade + Regelwerk → Wirkungen je Pfad.
- Rang (Operation, pur): Wirkungen + Klassen → Kandidaten mit Rang und Grund.
- Schätzung und Kappung (Operation, pur): Kandidaten + Laufzeitdaten + Budget → gewählt, zurückgestellt, Lage.
- Ausgabe (Operation): Auswahl → `auswahl.json`, `auswahl.filter`, `auswahl.md`, Kurzfassung.
- TRX-Leser (Operation): TRX-Ordner → Ergebnisse je Klasse, Dauern, Wanduhr.
- Befehle `waehle`, `pruefen`, `abgleichen`, `lernen` (Integration, dünn).
- Die Datensätze dazwischen sind unveränderlich; Namen entscheidet der entwickler.

### Änderungen an bestehenden Klassen

- Keine. Das Werkzeug liest den Quelltext der Testprojekte, ändert ihn nicht.

## Tests

Nach dem Skill `test-pyramide`, mit der Ausnahme aus ADR-0026: die Regel „Interactor je Interaction“ greift nicht, weil es keine Fachlogik in der Solution gibt.

**Kandidaten für Unit Tests (pure Logik nach IOSP):** Wirkung, Rang, Schätzung und Kappung, Ausgabe, Regelwerk, TRX-Leser mit Vorlagen — `unittest`, ohne Git und ohne Netz.
**Integration:** Diff gegen ein Wegwerf-Git-Repository; Klassenindex und `pruefen` gegen den echten Baum und eine Kopie im temporären Ordner.
**E2E:** keine. Die Nachrechnung am echten `dotnet test` ist eine Probe des entwickler (B0252), kein Dauertest — Wanduhr ist Lastbeobachtung.

Der Testlauf `python3 -m unittest discover -s Werkzeuge/Testauswahl/tests` gehört zum Kern des Gates (ADR-0026, Entscheidung 3).

## Abhängigkeiten

- Abhängig von: keiner Interaction über `Braucht`. Es braucht die Testprojekte und ihre Ordnerkonvention (ADR-0009, Architekturtest R5) und die TRX der Gates #51 und #11 für den Anfangsstand (Ablage des architekt, `gemeinsam/scratchpad/arch-173/`, und `scratchpad/gate51`, `gate11` des Directors).
- Blockiert: keine Interaction über `Braucht`. #170 (Testklassen parallel), #171 (Vorlagen-Datenbank) und #172 (Browser-Varianten ausdünnen) wirken über die Laufzeitdaten bzw. machen `pruefen` rot, wenn eine Leitklasse verschwindet; I0174 (vollständiger Lauf, #174) fährt alles, was hier zurückgestellt wird.

## Offene Fragen

- **Ort des Aufschlags** (architekt): A00068 nennt `budget` und `aufschlag` in `zuordnung.toml`; der Director will den gemessenen Aufschlag in `laufzeiten.json` nachstellen. Empfehlung: Budget bleibt Vorgabe in `zuordnung.toml`, der Aufschlag ist Messwert in `laufzeiten.json` (schreibt `lernen`); A00068 und A00069 berichtigt der architekt. Vorläufig gilt die Empfehlung.
- **Wanduhr in `abgleichen`** (Director): Der architekt schlug vor, Ist über 30 min ohne gemeldete Kappung rot zu machen. Empfehlung: Hinweis statt Rot — die Grenze hält die Schätzung über die gewählten Klassen, eine Wanduhr unter Last wäre ein Wackel-Gate (gemeinsames Gelerntes „Grenzen, die Arbeit begrenzen“). Vorläufig gilt die Empfehlung.
- **Leitklassen** (entwickler): Vorschlag des architekt übernommen (ADR-0026, Entscheidung 2); der entwickler weicht mit Beleg ab, wenn eine Leitklasse über 90 s liegt oder die Stichprobe über 600 s.
- **Fall #62 im Fallbuch** (entwickler): `karte/62` ist nicht auf `main`; seine neuen Testklassen fehlen im Index von `main`. Empfehlung: #62 als Probe (B0252), ins Fallbuch erst, wenn #62 auf `main` liegt.
- **Begriffe** (fachspezialist): „Gate“, „Testauswahl“, „Kern“, „Muss-Menge“, „zurückgestellt“ fehlen; Empfehlung: Einträge nur, wenn das Glossar Entwicklungsbegriffe aufnehmen soll, sonst bleibt die Erklärung in dieser Anforderung.

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- Director: Gate-Befehle in `AI-Team/factory.md` nach ADR-0026 Entscheidung 5 umschreiben, Coverage-Absatz anpassen (Coverage im Gate für den eigenen Diff), Marke `refs/gate/gruen` einführen und nach jedem grünen Gate auf `main` setzen, die Zeile „Bis #173 erledigt ist, gilt das volle Gate“ streichen.

## Warum löst diese Anforderung das Problem? (Pflicht)

Das Gate dauert heute 87 Minuten Wanduhr, davon 70 % Akzeptanztests im Browser, und es läuft bei jeder Karte zweimal (Worktree und `main`); eine Karte, die nur ein Dokument ändert, wartet genauso lange wie eine, die den Datenzugriff umbaut. Wählt das Werkzeug die Tests nach den Ordnern, die der Diff berührt, laufen für eine kleine Karte nur Kern und Thema (4 bis 16 Minuten in der Nachrechnung), und die Zeit wird für die Tests frei, die die Änderung treffen kann. Weil die Muss-Menge nie gekappt wird, läuft die Spezifikation der Karte immer; weil jede zurückgestellte Klasse mit Dauer im Kommentar steht und `abgleichen` leere Filter rot macht, wird aus der kürzeren Prüfung keine stille. `pruefen` hält die Zuordnung aktuell, sobald ein Ordner dazukommt — ohne diesen Wächter würde die Auswahl mit jeder Karte blinder. Der Hebel ist die Ordnerkonvention, die der Architekturtest schon erzwingt; Kategorien oder Abdeckungsdaten sehen gerade die teuren Browser-Tests nicht (ADR-0026, Entscheidung 1). Was trotzdem durchrutscht, findet der vollständige Lauf (#174).

## Missing-Docs

- Verhalten von `dotnet test --filter` bei sehr langen Filtern (über 100 Klassen) ist nur unter Linux belegt (ADR-0026, Pre-Mortem 5).
- Klassennamen parametrisierter Tests in der TRX (VSTest 18.0.1) sind nicht dokumentiert, nur an Beispielen gesehen.

## Notizen

**Verworfene Alternativen** (Umfang; die technischen Varianten stehen in ADR-0026):
- Je Befehl ein eigener Slice (`waehle`, `pruefen`, `abgleichen`): verworfen — ohne `abgleichen` gilt ein Filter ohne Treffer als grün, ohne `pruefen` fällt Neues still heraus; getrennt wären es Schichten eines Werkzeugs.
- `/anforderung refactoring` als Weg: verworfen — es ändert kein bestehendes Verhalten in Mikroschritten, sondern bringt ein neues Werkzeug mit eigenen Kriterien.
- Nur warnen statt kappen (Wortlaut des ersten Kartenvorschlags): verworfen vom Director (2026-11-30) — #51 läge ohne Kappung bei 57, #62 bei 109 Minuten.
- Wanduhr-Kriterium „Ist ≤ Soll × 1,2“ als Dauertest: verworfen; Probe mit Abstand 30 % (Zeitkriterien: ≥ 30 % Abstand zum Messwert).

**Außerhalb dieser Anforderung:** der vollständige Lauf (#174), parallele Testklassen (#170), Vorlagen-Datenbank (#171), Ausdünnen der Browser-Varianten (#172), die Gate-Befehle des Directors.

**Umfang:** Gate höchstens 30 Minuten: Testauswahl nach Diff (I0173) = 14 Bubbles: 9 Standard (~2h), 5 unklar (2–4h). Rest: 18h klar + 10–20h unklar · Richtwerte (ungemessen).
