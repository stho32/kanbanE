# ADR-0026: Gate höchstens 30 Minuten — Testauswahl nach Diff über Themenzuordnung, fester Kern, Zeitbudget mit sichtbarer Kappung, Werkzeug in Python

**Status**: Akzeptiert
**Datum**: 2026-11-30
**Entscheider**: Claude (autonom, architekt, Auftrag Betreiber)
**Kontext-Anforderung**: — (Karte #173; Betreiber 2026-11-30 wörtlich: „Es kann einen vollständigen Testlauf geben, aber das Gate sollte nur max. 30 Minuten laufen. Die Tests dafür sollten klug gewählt werden je nach Änderung.“ und „Der vollständige Testlauf sollte am Ende der Gesamtentwicklung laufen. Also als eigene Aufgabe“ — das ist Karte #174 und nicht Gegenstand dieser ADR; SQLite als zweiter Anbieter ist verworfen, alles bleibt auf dem echten SQL Server)
**Erprobt durch**: Proben unter `gemeinsam/scratchpad/arch-173/` der Factory-Ablage (Stand `karte/173` 311c3ee, .NET 10.0.100): Filter-Probe gegen die gebauten Testprojekte, Nachrechnung der Diffs von #51, #11 und #62 mit einem Wegwerf-Prototyp (`proto.py`, kein Produktcode) gegen die TRX der Gate-Läufe, ein echter Lauf einer errechneten Auswahl (Abschnitt „Erprobt“). Nicht erprobt: das Werkzeug selbst (ungebaut), die Genauigkeit der Schätzung bei hoher Rechnerlast, die Wirkung von #170/#171/#172.

## Kontext

Belege:

- **Das Gate kostet heute rund 100 Minuten Testzeit, 87 Minuten Wanduhr.** Gate-Läufe der Karten #51 (2026-11-29) und #11 (2026-11-30), TRX des Directors: Einheitstests 444 Tests, 11 s; Integrationstests 229 Tests, 781 s; Akzeptanztests 707 Tests, 5 197 s (Summe der Testdauern gleich der Wanduhr je Projekt: 5 235 s zu 5 235 s). `dotnet test Source/kanbanE.sln` startet die drei Projekte gleichzeitig (Startzeiten im TRX auf 10 s gleich), die Wanduhr ist das Maximum, nicht die Summe. Innerhalb eines Projekts laufen Klassen und Tests nacheinander (`[Parallelizable]` kommt nirgends vor; `[NonParallelizable]` an zwei Klassen).
- **Die Zeit steckt in der Akzeptanz und darin im Browser**: 33 Akzeptanzklassen, 5 195 s; davon 3 638 s (70 %) in Klassen mit Browser, 1 557 s API. Je Thema (alle Klassen): Benutzer 2 087 s, Boards 1 864 s, Aufgaben 1 089 s; die zwei teuersten Klassen allein: `EigenesPasswortImBehaelterBrowserTests` 958 s (120 Tests), `BoardWechselnImBrowserTests` 758 s (85 Tests). **Ein einziges Thema im Browser ist also schon so lang wie das ganze Gate sein darf.**
- **Die Themen sind im Baum schon gleich benannt.** Fachlogik (`KanbanE.BL/<Thema>/`), Host (`KanbanE.Web/<Thema>/`), Einheits- und Integrationstests (`<Testprojekt>/<Thema>/`) und Akzeptanzfälle (`Testfaelle/<Thema>/`, `Testsprache/<Thema>/`) tragen dieselben Ordnernamen (ADR-0009; Architekturtest `R5` erzwingt für die ersten beiden Testprojekte, dass jeder oberste Testordner ein BL-Thema spiegelt). Ausnahmen, alle belegt: `Web/Anmeldung` und `Web/Einrichtung` gehören zum Thema Benutzer; `wwwroot/` ist flach (`board-*.js`, `aufgabe-neu.js`, `anmeldung.js`, `seite.js`, `tasten.js`, `kd-*.css`, `index.html`); der Namensraum weicht an fünf Klassen vom Ordner ab (`Einspielwerk` statt `Migrationen`).
- **Kategorien tragen nicht**: Von 14 Akzeptanzklassen mit „Browser“ im Namen tragen 9 `[Category("Browser")]`; die zwei teuersten (958 s und 758 s) und `EigenesPasswortBrowserTests` tragen sie nicht. `TastenregisterTests` hat `Browser`, aber nicht `Akzeptanz`; der schnelle Lauf `TestCategory!=Akzeptanz` aus der Umgebung nimmt sie deshalb mit. Themenkategorien gibt es nicht (Kategorien heute: `Akzeptanz`, `Browser`, `Auslieferung`, `AuslieferungStart`, `Zeitprobe`, `I0002`, `I0006`).
- **Abdeckungsdaten sehen die Akzeptanz nicht**: „Coverlet erfasst im Abschlusslauf weder den separat gestarteten Webhost noch JavaScript“ (Bericht #51, Entwickler 1). Die Akzeptanztests starten `KanbanE.Web.dll` als Kindprozess ohne Assembly-Verweis (`ReferenceOutputAssembly="false"`, A00010) — auch ein Abhängigkeitsgraph der Assemblies reißt genau an der Grenze, hinter der 84 % der Zeit liegen. JavaScript, CSS und SQL-Migrationen sind für beide unsichtbar.
- **Die roten Tests früherer Karten** (Berichte `.factory/laeufe/{51,62,11}-*.md`, TRX): #51 — im Abschlusslauf rot `GeruestProgrammStartenTests.Wenn_ein_browser_die_oberflaeche_oeffnet…` (Wettlauf im `BrowserTreiber`, `Collection was modified`); im ersten Vollauf deckten vier veraltete Fokusprüfungen, ein Wettlauf der Testvorbereitung und eine Portkollision auf; #11 — rot `AufgabeAnlegenTests.Wenn_ein_Mebibyte_gestueckelt_kommt…` (RSS-Wackler, im Einzellauf grün, ohne Bezug zum Diff); #62 — rot unter Last `BoardWechselnImBrowserTests` (Fokus, auch auf `main` rot), `AufgabeAnlegenTests` (RSS), `BoardAnlegenImBrowserTests(TitelUngueltig, Escape, superadmin)`, daneben die Abnahme-Proben `KarteZiehenTests`/`KarteBewegenProtokollTests`. **Viele der roten Tests sind Wackler ohne Bezug zum Diff**; eine Auswahl nach Diff verringert die Fläche, auf der sie auftreten.
- Vorgabe der Umgebung: Gate mit `--no-build` und `--logger trx`, Ausgabe nie so filtern, dass die Namen roter Tests verloren gehen; Coverage im selben Lauf wie das Gate.
- Technik, die schon im Repository liegt: `Auslieferung/Tests/*.py` und `vertrag.sh` (Python 3 und Bash, 0,1 s Laufzeit), `pwsh` ist nicht installiert, die Release-Pipeline (`release.yml`) fährt Bau, Einheitstests und `vertrag.sh` auf `ubuntu-latest`, den Windows-Läufer nur zum Paketieren; das Gate läuft auf dem Rechner des Directors (Linux).

Qualitätsszenarien:

1. **Gate-Zeit** — Der Director fährt das Gate einer Karte. Es endet nach höchstens 30 Minuten Wanduhr einschließlich Bau; überschreitet die gewählte Menge die Grenze, steht das im Bericht mit Zahl und Namen.
2. **Trefferquote** — Ein Test, der durch den Diff **verursacht** rot wird, liegt in der Auswahl (Maß: in der Nachrechnung von #51, #11, #62 jeder diffverursachte rote Test; Wackler zählen nicht).
3. **Keine stille Kürzung** — Was nicht läuft, steht mit Grund und Dauer in einer Liste, die der Director in den Kartenkommentar übernimmt; ein Filter, der nichts trifft, wird nicht für Erfolg gehalten.
4. **Wartbarkeit** — Ein neuer Ordner oder eine neue Klasse, die niemand zugeordnet hat, macht das Gate rot, bevor sie unbemerkt aus der Auswahl fällt.
5. **Wiederholbar** — Gleicher Diff, gleiche Laufzeitdaten, gleiche Auswahl (Byte für Byte).

## Optionen

### Entscheidung 1: Wie ordnet das Gate eine Änderung Tests zu?

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| **A** **Themenzuordnung nach Pfad**: Thema der Quelldatei = erster Ordner unter `KanbanE.BL/` und `KanbanE.Web/` (mit Alias), `wwwroot/`, Hilfsordner und Projektdateien über eine Regeldatei im Repository; Thema der Testklasse = erster Ordner im Testprojekt; dazu je Thema Leitklassen und „zieht“-Kanten | Nutzt die Ordnerkonvention, die der Architekturtest schon erzwingt; sieht JavaScript, CSS, SQL und die Akzeptanz; keine Pflege je Testklasse; lesbar im Review | Kennt keine echten Abhängigkeiten: eine Änderung im Thema X, die einen Test im Thema Y bricht, bleibt unsichtbar, wenn Y nicht gezogen und nicht Leitklasse ist | Nachrechnung #51/#62 (unten); jeder Fund außerhalb der Auswahl wird als Kante nachgetragen (Fallbuch des Werkzeugs) |
| B NUnit-Kategorie je Thema (`[Category("Boards")]`) und `--filter TestCategory=…` | Standardmittel, Filter ohne eigenes Werkzeug | Doppelte Wahrheit zum Ordner; 99 Klassen anfassen; die Kategorien sind heute schon lückenhaft (9 von 14, die teuersten fehlen) — ohne Wächter driftet das wieder | Mutante: Kategorie an einer Klasse weglassen → fehlt still in der Auswahl |
| C Abdeckungskarte „Test → Datei“ aus einem früheren Lauf | Echte Abhängigkeiten, auch themenübergreifend | Nur je Test messbar, wenn jeder Test einzeln läuft; sieht den Webhost-Kindprozess und JavaScript nicht (Bericht #51) — also nicht die Akzeptanz, 84 % der Zeit; Karte veraltet mit jedem Lauf | Probe: `board-wechsel.js` hätte keinen zugeordneten Test |
| D Abhängigkeitsgraph aus dem Quelltext (Roslyn, `using`, Projektverweise) | Findet Fremdnutzer eines geänderten Typs | Reißt an der Prozessgrenze zum Web (kein Assembly-Verweis); JS/CSS/SQL unsichtbar; braucht Bau und eine Roslyn-Abhängigkeit | Probe: Akzeptanz ist von `KanbanE.Web` nur über einen Pfad verbunden |
| E Nur geänderte Testdateien plus Kern | Trivial, schnell | Ein Fix im Produktcode ohne Testdatei läuft ohne seinen Test | Mutante: Änderung in `BL/Boards/…` ohne Teständerung → kein Boards-Test |

### Entscheidung 2: Was läuft immer, was zieht eine breite Auswahl?

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| **A** **Kern fest und klein** (Bau `--warnaserror`, alle Einheitstests samt Architekturtests, ein Rauchtest `GeruestProgrammStartenTests`, die Selbsttests des Werkzeugs); darüber drei Wirkungen: `thema`, `stichprobe` (die Leitklassen aller Themen), `breit` (alle Integrationstests plus Stichprobe) | Kern 51 s; jede Wirkung hat eine Obergrenze (Stichprobe rund 6 Minuten, breit rund 16 Minuten); Infrastruktur zieht mehr, aber nicht alles | Die Stichprobe kann einen Fehler in einem nicht gewählten Thema verfehlen — dafür ist der volle Lauf #174 | Mutante „Datenzugriff ändern“ → Auswahl enthält alle Integrationsklassen |
| B Kern plus alle Integrationstests | Echte Datenbank immer geprüft | 13 Minuten Fixkosten für jede Karte, auch für eine Textänderung | Nachrechnung: „nur Doku“ 13 min statt 3 min |
| C Nur Bau und Einheitstests als Kern, Infrastruktur ignorieren | Am kürzesten | Ein Fehler in Datenzugriff, Migration, Host oder Treiber bliebe bis #174 unbemerkt; das Gate hätte keinen Rauchtest mehr | Mutante: kaputte Migration → Gate grün |
| D Jede Änderung an Infrastruktur → voller Lauf | Sicher | 87 Minuten; das Gate dürfte dann gar nicht 30 Minuten halten | Nachrechnung: `Directory.Build.props` → 87 min |

### Entscheidung 3: Welches Werkzeug?

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| **A** **Python 3, nur Standardbibliothek** (`Werkzeuge/Testauswahl/testauswahl.py`, Regeln in TOML, Tests mit `unittest`) | Läuft vor dem Bau und unabhängig von dessen Zustand; Python und Bash sind im Repository schon belegt (`Auslieferung/Tests`); Regeln, Rang und Budget sind Daten und Logik, die in Python lesbar bleiben; Linux (Gate) genügt, Windows spielt für das Gate keine Rolle | Eine zweite Sprache neben C# in der Suite; Namensraum-/Klassensuche per Regulärem Ausdruck statt Compiler | Mutantentest des Werkzeugs; Probe: der Index trifft alle 99 Testdateien (Prototyp) |
| B Bash mit `git diff` und `grep` | Nichts zu installieren | Regeln mit Rang, Budget und TOML/JSON sind in Bash nicht prüfbar; nicht selbst testbar im Stil des Hauses | Probe: Rangliste mit Kappung in Bash — nicht vertretbar |
| C Unterbefehl in `KanbanE.Tools` (C#, NUnit-getestet) | Eine Sprache, Coverage, Tests im Gate | Läuft erst nach erfolgreichem Bau — ein Übersetzungsfehler an anderer Stelle nähme dem Director die Auswahl; `KanbanE.Tools` ist Bauerzeug für Playwright (A00020), kein Testprojekt hat einen Verweis darauf; bei jedem Aufruf `dotnet run` (Sekunden) | Mutante: Compilerfehler in `KanbanE.Web` → keine Auswahl |
| D `.runsettings`/NUnit `--where` je Karte von Hand | Einfach | Das ist die heutige Arbeit des Directors und genau das, was der Betreiber nicht will („klug gewählt“) | — |

Kein Windows-Pfad nötig: `release.yml` fährt auf dem Windows-Läufer nur Paketierung, nie das Gate; würde die Pipeline später das Gate fahren, braucht sie ohnehin `python3` (ubuntu-latest hat es).

### Entscheidung 4: Wie hält die Grenze von 30 Minuten?

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| **A** **Zeitbudget mit Rang und sichtbarer Kappung**: die Muss-Menge (Kern, geänderte Testklassen) läuft immer; der Rest wird nach Rang aufgefüllt, bis die Schätzung das Budget erreicht; Zurückgestelltes steht in einer Liste mit Dauer, Exit-Code 10 meldet „gekappt“, 11 „Muss-Menge allein über Budget“ | Die Grenze hält fast immer; nichts fällt still weg; der Director meldet, was fehlt | Das Werkzeug entscheidet, was zurückgestellt wird (nach Rang, billigste zuerst): die teuerste Klasse eines Themas fliegt zuerst raus | Mutante „Kappung ignoriert Muss-Menge“; Mutante „zurückgestellt nicht ausgegeben“ |
| B Nur Warnung, keine Kappung (Wortlaut des Kartenvorschlags) | Das Werkzeug kürzt nie | Die Auswahl eines großen Diffs ist 50–110 Minuten lang (Nachrechnung); die Warnung käme bei jeder dritten Karte, das Gate hielte nichts ein | Nachrechnung: #51 ohne Kappung 57 min, #62 108 min |
| C Hartes Abbrechen nach 30 Minuten (`timeout 1800`) | Wanduhr garantiert | Verwirft einen halb gelaufenen Lauf; welche Klassen nicht gelaufen sind, entscheidet der Zufall der Reihenfolge; TRX unvollständig | Probe: Abbruch mitten in einer Klasse — Ergebnis nicht auswertbar |
| D Nur eine Warnung ab 30 Minuten, Kappung auf Wunsch (`--ohne-kappung`/`--kappen`) | Beide Welten | Standard muss trotzdem eine der beiden sein | — (als Schalter `--ohne-kappung` zusätzlich zu A) |

### Entscheidung 5: Welche Basis hat der Diff?

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| **A** Im Worktree `git merge-base HEAD main`; auf `main` die Marke `refs/gate/gruen` (lokale Referenz, die der Director nach jedem grünen Gate auf `main` auf den geprüften Commit setzt); Parameter `--basis` immer möglich | Auf `main` deckt jeder Lauf alles, was seit dem letzten grünen Gate hinzukam (auch Karten, die ohne Gate durchgingen, und Nacharbeit nach einem roten Gate) | Die Marke ist Zustand des Directors; fehlt sie, bricht das Werkzeug mit Meldung ab und fällt nicht still auf `HEAD~1` zurück | Probe: Marke gelöscht → Exit 2 mit Meldung |
| B `HEAD~1` auf `main` | Kein Zustand | Ein ausgelassenes Gate oder eine Karte aus mehreren Merges verschwindet aus dem Diff | Mutante: zwei Merges hintereinander, nur der zweite wird geprüft |
| C `origin/main` | Üblich im Team | `origin` (GitNAS) wird nur von Hand gepusht, GitHub-`main` hinkt; die Basis ist beliebig alt | — |

### Entscheidung 6: Wie wird die Zeit gemessen, gemeldet und aktuell gehalten?

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| **A** **Laufzeitdaten im Repository** (`laufzeiten.json`: Sekunden und Testzahl je Klasse, Parallelitätsfaktor je Testprojekt = Wanduhr ÷ Summe der Testdauern), Schätzung vor dem Lauf, `abgleichen` nach dem Lauf (Soll/Ist, jede gewählte Klasse hat ≥ 1 Ergebnis), `lernen` schreibt die Daten fort | Reproduzierbar und im Review sichtbar; #170/#171/#172 ändern nur die Daten, nicht das Werkzeug; leerer Filter fällt auf | Daten veralten (neue Klassen, Umbauten); Merge-Konflikte in einer Datei, die oft angefasst wird | `abgleichen` meldet „Klasse fehlt“ und „Abweichung > 50 %“; unbekannte Klassen werden mit dem 90-Perzentil des Projekts geschätzt (zu hoch, nie zu niedrig) |
| B Nur Ist messen (Uhr um den Lauf) | Kein Datenbestand | Das Budget lässt sich vor dem Lauf nicht erzwingen; also keine Kappung | — |
| C Schätzung nach Testzahl | Einfach | Testdauern streuen um den Faktor 100 (0,01 s bis 8 s je Test) | Probe: `AufgabeAnlegenTests` 32 Tests = 250 s, `ProtokollzeilenformatTests` 17 Tests = 0 s |
| D Daten außerhalb des Repositories (Ablage des Directors) | Kein Commit-Rauschen | Nicht reproduzierbar, nicht testbar, für Rollen unsichtbar | — |

### Entscheidung 7: Wie bleibt die Zuordnung aktuell?

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| **A** `pruefen` im Werkzeug, vom Gate und von einem `unittest` gegen den echten Baum ausgeführt: jeder oberste Ordner der BL, des Hosts und der Testprojekte ist ein bekanntes Thema (oder Alias/Hilfsordner); jede Datei in `wwwroot/` trifft eine ausdrückliche Regel; Leitklassen und `direkt`-Muster treffen ≥ 1 Klasse; rot, sonst nur Hinweise | Einer interpretiert die Regeln (kein Abgleich zweier Sprachen); trifft neue Ordner und Dateien sofort; Teil des Kerns | Läuft nur, wo Python läuft; wer nur `dotnet test` fährt, sieht es erst im Gate | Mutante: neuer Ordner `Source/KanbanE.BL/Kommentare/` ohne Eintrag → `pruefen` rot |
| B Architekturtest `R7` in C# (liest die Regeldatei) | Läuft in jedem `dotnet test`, gleiche Kultur wie R1–R6 | Die Regeln würden in zwei Sprachen ausgelegt (Glob, Rang) — das gemeinsame Gelernte „Regel in zwei Sprachen“ rät davon ab | Mutante: Glob-Auslegung weicht ab |
| C Review-Punkt | Kein Code | Ein Wunsch ohne Durchsetzung | — |

## Entscheidung

**Gewählt: 1 A, 2 A, 3 A, 4 A (mit `--ohne-kappung`), 5 A, 6 A, 7 A.**

1. **Ort und Befehle.** `Werkzeuge/Testauswahl/` im Wurzelordner des Repositories (neben `Auslieferung/`): `testauswahl.py`, `zuordnung.toml` (von Hand gepflegt, Kommentare erlaubt), `laufzeiten.json` (vom Werkzeug geschrieben, Schlüssel sortiert, eine Klasse je Zeile), `tests/` (`unittest`; Fallbuch `faelle.toml`). Python 3.11 oder neuer, nur Standardbibliothek (`tomllib`). Vier Befehle:
   - `waehle --basis <rev> [--budget 1800] [--ohne-kappung] --ausgabe <ordner>` liest `git diff --name-only --no-renames <basis> HEAD` (Umbenennungen zählen als alt und neu), baut den Index der Testklassen aus dem Quelltext (Projekt, Ebene, Ordner, Namensraum und Klassenname → `FullyQualifiedName`, Kategorien) und schreibt `auswahl.json`, `auswahl.filter` (eine Zeile, `FullyQualifiedName~<Namensraum.Klasse>.` je Klasse, mit `|` verbunden; der Punkt am Ende vermeidet Treffer auf Klassen mit gleichem Namensanfang), `auswahl.md` (begründete Liste) und auf die Standardausgabe eine Kurzfassung. Ausgang 0 = im Budget, 10 = gekappt, 11 = Muss-Menge allein über Budget, 2 = Aufruf- oder Zuordnungsfehler (u. a. fehlende Basis). 10 und 11 sind **Meldungen, kein Rot**.
   - `abgleichen --auswahl <auswahl.json> --trx <ordner> --sekunden <Gesamt> [--build-sekunden <n>]` prüft nach dem Lauf: jede gewählte Klasse hat ≥ 1 Ergebnis (ein Filter, der nichts trifft, endet in `dotnet test` mit Exit 0 — Probe), keine Klasse mit Nicht-bestanden, Ist gegen Soll und gegen 30 Minuten; Ausgang 1 bei Verstoß; Hinweis „Laufzeitdaten veraltet“, wenn Klassen fehlen oder > 50 % abweichen.
   - `lernen --trx <ordner>` schreibt Sekunden und Testzahl je gelaufener Klasse und den Faktor je Testprojekt fort (Wanduhr aus den Zeiten im TRX ÷ Summe der Testdauern).
   - `pruefen` prüft die Zuordnung gegen den Baum (Entscheidung 7) und gibt Hinweise (tote Regeln, Leitklassen > 90 s, Stichprobe > 600 s, Klassen ohne Laufzeitdaten).
2. **Zuordnung.** Das Thema einer **Testklasse** ist der erste Ordner unter dem Testprojekt (bei den Akzeptanztests unter `Testfaelle/`; Klassen unmittelbar in `Testfaelle/` haben das Thema `Geruest`); das Thema einer **Quelldatei** der erste Ordner unter `KanbanE.BL/` bzw. `KanbanE.Web/`, `Anmeldung` und `Einrichtung` als Alias für `Benutzer`. Der Rest steht in `zuordnung.toml` als geordnete Regeln, die erste passende gewinnt, je Regel `muster` (Glob), `wirkung` (`kern`, `thema`, `stichprobe`, `breit`), bei `thema` die `flaeche` (`browser` oder `api`; `wwwroot` ist Browser, C# ist API), optional `direkt` (Klassenmuster, die diese Regel sicher zieht, z. B. `BoardWechseln*` für `board-wechsel.*`), `ebenen` (Einschränkung von `breit`) und `zusatz` (Befehle außerhalb von `dotnet test`). Je Thema: `leit` (höchstens eine API- und eine Browser-Klasse, möglichst billig, Sollwert ≤ 90 s) und `zieht` (andere Themen, deren Integrationstests und Leitklassen mitlaufen). Anfangsbelegung (zu prüfen vom entwickler, die Klassennamen sind belegt): Aufgaben `leit` = `AufgabeAnlegenNachlesenImBrowserTests`, `AufgabeAnlegenProtokollTests`; Benutzer `BenutzerAnlegenTests`, `EigenesPasswortBrowserTests`; Boards `BoardWechselnApiTests`, `zieht` Aufgaben (Beleg #51: der Umschalter machte Fokusprüfungen im Aufgabendialog ungültig); Protokoll `ProtokollSchreibenTests`, `zieht` Aufgaben; Start `StartVerweigernTests`; Zertifikate `NurHttpsTests`; Auslieferung alle drei Klassen (zusammen 10 s); Oberfläche `TastenregisterTests`; Ereignisse und Nummernkreise `zieht` Boards und Aufgaben; Personen `zieht` Benutzer. Regeln für Dateien außerhalb der Themen: `wwwroot/board-*`, `karte-*` → Boards (Browser); `aufgabe-*` → Aufgaben; `anmeldung.*`, `einrichtung.*`, `passwort-*` → Benutzer; `tasten.js` → Oberfläche; **`seite.js`, `kd-*.css`, `index.html`, `fonts/`, `LIZENZEN.md`, `Startseite.cs` → `stichprobe`**; `KanbanE.BL/Datenzugriff/`, `KanbanE.BL/Migrationen/` (auch die `.sql`), Dateien unmittelbar in `KanbanE.Web/` (`Program.cs`, `ApiWege.cs`, …), `*.csproj`, `Directory.Build.props`, `*.sln`, `Directory.Packages.props` → `breit`; Testprojekte: `Testumgebung/`, `Testsprache/Testinstanz.cs`, `Treiber/` allgemein → `breit` mit `ebenen = ["akzeptanz"]` bzw. `stichprobe`, `Treiber/Board*` → Boards (Browser), `Treiber/Aufgabe*` → Aufgaben, `Testsprache/<Thema>/` → Thema, `KanbanE.BL.IntegrationTests/Testhilfen/` → `breit` mit `ebenen = ["integration"]`; `Auslieferung/` und `.github/workflows/` → Thema Auslieferung mit `zusatz`: `bash Auslieferung/Tests/vertrag.sh`, bei Workflows zusätzlich `docker run --rm -v "$PWD:/repo" -w /repo rhysd/actionlint:1.7.12 .github/workflows/release.yml` (Empfehlung aus #11; das Werkzeug **führt sie nicht aus**, es listet sie, das Gate fährt sie); `Dokumentation/`, `Anforderungen/`, `AI-Team/` → `kern`. Eine Datei unter `Source/`, die keine Regel trifft, ist `breit` mit Warnung (und macht `pruefen` rot).
3. **Fester Kern.** Bau mit `--warnaserror`; alle Klassen von `KanbanE.BL.Tests` (Einheits- und Architekturtests, 14 s); der Rauchtest `GeruestProgrammStartenTests` (Start, Oberfläche, `GET /api/instanz`; 37 s); `pruefen` und `python3 -m unittest discover -s Werkzeuge/Testauswahl/tests` (rund 3 s). Kern ≈ 1 Minute Test plus Bau; eine Karte nur mit Dokumenten kostet das und nichts weiter.
4. **Rang und Auffüllen.** Je Testprojekt (die drei laufen gleichzeitig) füllt das Werkzeug bis `budget − aufschlag` (Vorgabe 1 800 s − 180 s für Bau, Start und Abgleich) auf, gerechnet als `faktor × Σ Sekunden der Klassen`. Rang 0 (Muss, nie gekappt): Kern; jede Klasse, deren Testdatei im Diff liegt (neu oder geändert — sie ist die Spezifikation der Karte). Rang 1: `direkt`-Klassen und alle Integrationsklassen des Themas. Rang 2: Akzeptanzklassen des Themas auf der Fläche der Änderung und die Leitklassen. Rang 3: Akzeptanzklassen des Themas auf der anderen Fläche. Rang 4: Integrationsklassen und Leitklassen der gezogenen Themen. Rang 5: Stichprobe (die Leitklassen aller Themen; bei `breit` zusätzlich alle Integrationsklassen auf Rang 1). Innerhalb eines Rangs billigste zuerst, bei gleicher Dauer nach Name; passt eine Klasse nicht mehr, wird sie zurückgestellt und die nächste (billigere) versucht. `waehle` gibt Soll je Ebene, die gewählten Klassen mit Rang und Grund, die zurückgestellten mit Dauer und Grund (`budget`) aus. Unbekannte Klassen schätzt es mit dem 90-Perzentil der Klassendauern ihres Projekts und markiert sie `(geschätzt)`.
5. **Gate-Ablauf.** (a) `pruefen`; (b) `waehle`; (c) Bau `--warnaserror`; (d) `dotnet test Source/kanbanE.sln --no-build --filter "$(cat auswahl.filter)" --logger trx …` (bei Ausgang 11 oder `--ohne-kappung` ebenso — die Dauer wird gemeldet, nicht verschwiegen); (e) die `zusatz`-Befehle; (f) `abgleichen`; (g) bei Hinweis „Laufzeitdaten veraltet“ `lernen` und Commit `[I…] Laufzeitdaten` im Worktree. **Meldung im Kartenkommentar (Pflicht, eine Zeile):** `Gate: <n> Klassen / <m> Tests · Soll <x> min · Ist <y> min (Bau <b> min) · zurückgestellt <k> Klassen (<z> min), Liste: auswahl.md`. Der volle Lauf (`dotnet test` ohne Filter) bleibt ein eigener Befehl und ist Gegenstand von #174.
6. **Coverage.** Sie wird im Gate-Lauf der Auswahl miterhoben (`--collect`), gilt aber für den **eigenen Diff**, nicht mehr als Gesamtzahl der Suite; die Gesamtzahl über alle Ebenen kommt aus dem vollen Lauf (#174). Der Absatz „Coverage“ der Umgebung ist entsprechend anzupassen (Hinweis an den Director).
7. **Schnittstellen zu #170, #171, #172.** #170 (Testklassen parallel) ändert die Wanduhr, nicht die Klassendauern: das Werkzeug lernt den Faktor < 1 aus dem ersten Lauf danach und füllt dann mehr Klassen ein; heute ist er 1,0 (belegt). #171 (Vorlagen-Datenbank) senkt die Dauern je Test; sie erscheinen mit `lernen` in den Daten. #172 (Browser-Varianten ausdünnen) ändert Klassen und Testzahlen; Leitklassen und `direkt`-Muster, die verschwinden, macht `pruefen` rot. Alle drei ändern `Testumgebung/`, `Treiber/` oder `Testhilfen/` und lösen damit selbst `breit` bzw. `stichprobe` aus; das ist gewollt (≈ 16 Minuten). Keine der drei Karten muss auf #173 warten oder umgekehrt; je später sie landen, desto öfter meldet das Werkzeug „gekappt“.

Bewusst in Kauf genommen:

- **Die Zuordnung kennt nur Ordner, Regeln und Kanten, keine echten Abhängigkeiten.** Ein Test eines nicht gewählten Themas, den eine Änderung bricht, wird erst vom vollen Lauf (#174) gefunden. Gegenmaßnahme: jeder solche Fund wird ein Fall im Fallbuch `tests/faelle.toml` (Datei → erwartete Klasse) und, wenn nötig, eine Kante oder ein `direkt` in `zuordnung.toml`; ein Mutant „Kante gelöscht“ macht den Fall rot.
- **Karten mit mehreren schweren Browserklassen im eigenen Diff überschreiten 30 Minuten**, weil die Muss-Menge nie gekappt wird: #51 ≈ 31 Minuten (vier geänderte Browserklassen allein 27 Minuten). Das meldet Ausgang 11. Die Hebel sind #170 und #172, nicht die Auswahl.
- **Die Kappung zieht die teure Klasse zuerst ab** (billigste zuerst). `direkt` schützt, wen die Regeln kennen; sonst entscheidet der Preis.
- **Wackler außerhalb der Auswahl fallen weg** — gewollt; sie bleiben im vollen Lauf sichtbar.
- **Coverage-Gesamtzahl entfällt im Gate.**
- **Die Marke `refs/gate/gruen` ist Zustand des Directors.**

## Nachrechnung an den Diffs

Quelle der Dauern: TRX der Gate-Läufe von #51 und #11 (`scratchpad/gate51`, `gate11`; bei doppelten Klassen der neuere). Auswahl: Prototyp mit der Anfangsbelegung oben (ohne `direkt`). Schätzung = `max` je Projekt + 180 s. Diffs: Commits der Karte auf `main` (`#51`: 34 Dateien außerhalb der Dokumentation, `#11`: 26) bzw. `main..karte/62` (`#62`: 47, Stand noch nicht auf `main`, **ohne TRX**, neue Klassen mit dem 90-Perzentil geschätzt — grob).

| Karte | Einheit | Integration | Akzeptanz gewählt (davon Muss) | zurückgestellt | Schätzung Gate | ohne Kappung | Altes Gate |
|---|---|---|---|---|---|---|---|
| #51 Boardsuche | 11 s | 228 s | 5 Klassen, 1 698 s (1 698 s) | 17 Klassen, 1 536 s | **31,3 min** (Ausgang 11) | 57 min | 87 min |
| #11 Release | 11 s | 780 s | 13 Klassen, 407 s (67 s) | 0 | **16,0 min** | 16 min | 87 min |
| #62 Karte bewegen (grob) | 14 s | 839 s | 15 Klassen, 1 619 s (1 178 s) | 18 Klassen, 4 708 s | ≈ **30,0 min** (Ausgang 10) | 109 min | — |
| nur Dokumente | 11 s | 0 | 1 Klasse, 37 s | 0 | **≈ 4 min** | — | — |
| `BL/Personen/…` (eine Datei) | 11 s | 391 s | 3 Klassen, 163 s | 0 | ≈ 9 min | — | — |
| `Directory.Build.props` / `BL/Datenzugriff/…` | 11 s | 780 s | 13 Klassen, 407 s | 0 | ≈ 16 min | — | — |

Wären die roten Tests getroffen worden?

| Karte | Roter Test | Ursache | In der Auswahl? |
|---|---|---|---|
| #51 | `GeruestProgrammStartenTests.Wenn_ein_browser_die_oberflaeche_oeffnet…` (Abschlusslauf) | Wettlauf im Treiber, ohne Bezug zum Diff | **ja** — Kern |
| #51 | veraltete Fokusprüfungen im ersten Vollauf (Aufgabendialog, Board-Sicht) | verursacht durch den Diff | **ja** — der Diff änderte `AufgabeAnlegenImBrowserTests` und `BoardAnsehenImBrowserTests`, Rang 0 |
| #11 | `AufgabeAnlegenTests` (Akzeptanz, Mebibyte/RSS) | Wackler ohne Bezug zum Diff | **nein** — die Klasse (250 s) ist nicht Leitklasse; die gleichnamige Integrationsklasse läuft über `breit`. Der Diff hat sie nicht verursacht; sie fällt als Wackler weg |
| #11 | die Abnahme-Proben des Reviews (Meldung zum SQL-Server-Zertifikat, Anleitung) | verursacht | **ja** — `MigrationenEinspielenTests`, `AuslieferungskonfigurationTests`, `Auslieferung*` sind geänderte Testdateien, Rang 0 |
| #62 | `KarteZiehenTests`, `KarteBewegenProtokollTests` (Abnahme-Proben) | verursacht | **ja** — neue Testdateien, Rang 0 (mit dem Index von `karte/62` geprüft) |
| #62 | `BoardWechselnImBrowserTests` (Fokus, auch auf `main` rot), `BoardAnlegenImBrowserTests(…superadmin)` | Wackler, Boards-Thema | **zurückgestellt** (teure Klassen des eigenen Themas); mit `direkt = BoardWechseln*` an `board-sicht.*`/`karte-ziehen.*` wäre `BoardWechselnImBrowserTests` auf Rang 1, passte aber nicht mehr ins Budget — ein Fall für #170/#172 |
| #62 | `AufgabeAnlegenTests` (RSS) | Wackler | zurückgestellt |

Lesart: **alle durch den Diff verursachten roten Tests lagen in der Auswahl**; von den Wacklern mit Bezug zum Thema nicht alle — das Kriterium der Karte („jeder tatsächlich rote Test“) gilt wörtlich nur für #51; für #11 und #62 wird es verfehlt, und zwar bei Tests, die der Diff nicht verursacht hat. Das ist die ehrliche Lesart der Karte; der Entscheider (Director/Betreiber) kann Leitklassen erweitern (kostet Zeit je Klasse).

## Erprobt

| Probe | Befehl (Kern) | Ergebnis |
|---|---|---|
| Filter über Namensraum | `dotnet test Source/kanbanE.sln --no-build --filter "FullyQualifiedName~KanbanE.BL.Tests.Einspielwerk.AusstehendeMigrationenBestimmenTests.\|FullyQualifiedName~KanbanE.BL.Tests.Zertifikate.SanListeBildenTests.\|FullyQualifiedName~KanbanE.BL.IntegrationTests.Einspielwerk.MigrationEinspielenTests.\|FullyQualifiedName~KanbanE.AcceptanceTests.Testfaelle.GibtEsNicht."` | Einheit 13 Tests (3 + 10) bestanden, Integration 1 Test (4 s) bestanden, **Akzeptanz keine Zeile, Exit 0**: ein Filter ohne Treffer ist still grün — deshalb `abgleichen`. Namensraum `Einspielwerk` (Ordner `Migrationen`) wird getroffen; der Punkt am Ende trennt Klassen mit gleichem Anfang. |
| `--list-tests` | `… --list-tests --filter …` | zeigt **alle** 1 380 Tests, ignoriert den Filter — als Vorprüfung ungeeignet; Vorprüfung ist der Index des Werkzeugs und `abgleichen`. |
| Wanduhr gegen Summe | TRX #51/#11 | Summe der Testdauern gleich Wanduhr je Projekt (13,9 s / 797,8 s / 5 234,9 s); Startzeiten der drei Projekte innerhalb von 10 s — Faktor 1,0, Projekte gleichzeitig. |
| Index des Quelltexts | Prototyp, `^namespace`, `class`, `[Test]` über die drei Testprojekte | 99 Testdateien, alle mit Namensraum und Klasse; Thema aus dem Ordner; 5 Namensräume ≠ Ordner (`Einspielwerk`). |
| `vertrag.sh` | `bash Auslieferung/Tests/vertrag.sh` | Exit 0 in 0,1 s; Image `rhysd/actionlint:1.7.12` ist lokal vorhanden. |
| Lauf einer errechneten Auswahl | Prototyp für „`BL/Personen/Kuerzelregel.cs` geändert“: 49 Klassen (alle Einheitsklassen, 12 Integrationsklassen, `GeruestProgrammStartenTests`, `BenutzerAnlegenTests`, `EigenesPasswortBrowserTests`) in eigenem Ziel `target-173-arch`, Wegwerf-Datenbank vom Test, `nice -n 10` | Exit 0, 557 Tests bestanden (Einheit 444 in 10 s, Integration 85 in 6 min 27 s, Akzeptanz 28 in 2 min 43 s), Wanduhr 390 s bei Last 2–3. **Schätzung aus den TRX: Integration 391 s, Akzeptanz 163 s, Wanduhr = Maximum = 391 s — Ist 387 s, 163 s, 390 s.** Gleichzeitiger Lauf der Projekte und Faktor 1,0 bestätigt (bei Tagbetrieb, ohne Instrumentierung). Bau und Start (Aufschlag) sind hier nicht enthalten. |

Aufgeräumt: Prototyp und Daten liegen in `gemeinsam/scratchpad/arch-173/` (Ablage, nicht im Projekt); Testdatenbanken räumen die Tests selbst ab; kein Dienst läuft.

## Konsequenzen

- Neue Bausteine: [A00067 Testauswahl](../Architektur/A00067-testauswahl.md) (Werkzeug), [A00068 Zuordnung](../Architektur/A00068-zuordnung.md) (`zuordnung.toml`), [A00069 Laufzeitdaten](../Architektur/A00069-laufzeitdaten.md) (`laufzeiten.json`); Aspekt [X00008 Gate-Zeit und Testauswahl](../Architektur/Aspekte/X00008-gate-zeit-und-testauswahl.md) (Makro). A00007 (Test-Suite) bekommt die Kinder.
- **Durchsetzung** (sonst ein Wunsch): `pruefen` (Entscheidung 7) im Kern und als `unittest` gegen den echten Baum; `abgleichen` nach jedem Lauf (jede gewählte Klasse lief, Zeit gegen Budget). Mutanten des Werkzeugs, jeder muss einen Test rot machen: (a) Regel `board-*` auf Aufgaben statt Boards („falsche Zuordnung“, Wortlaut der Karte); (b) Regel `Datenzugriff` auf `thema` statt `breit`; (c) Kante `Boards → Aufgaben` gelöscht; (d) Kappung ignoriert die Muss-Menge; (e) zurückgestellte Klassen werden nicht ausgegeben; (f) Filter ohne den Punkt am Ende (Präfix-Treffer); (g) `abgleichen` akzeptiert eine Klasse ohne Ergebnis; (h) Basis fehlt → stilles `HEAD~1`; (i) Umbenennung zählt nur als neue Datei; (j) Rang 0 für `Dokumentation/` statt `kern`; (k) neues Thema ohne Eintrag, ohne dass `pruefen` rot wird.
- **Fallbuch** `tests/faelle.toml`: mindestens je Fall (Datei im Diff → erwartete Klassen, nicht erwartete Klassen) die Diffs von #51, #11 und #62 (aus der Nachrechnung), dazu `wwwroot/board-wechsel.js`, `Datenzugriff/SqlZugriff.cs`, `Dokumentation/…`, `Auslieferung/pruefen.sh` (Zusatz `vertrag.sh`), `.github/workflows/release.yml` (Zusatz `actionlint`), `Treiber/Boardsicht.cs`.
- **Allquantor** (gelernt): „jede Datei in `wwwroot/` ist zugeordnet“ und „jedes Thema ist bekannt“ prüft `pruefen` über die ganze Menge im Baum, nicht an Beispielen.
- **Grenzen, die Arbeit begrenzen** (gelernt): Messen und Buchen in einer Funktion — Die Schätzung summiert genau die Klassen, die der Filter enthält (`auswahl.json` ist die Quelle von Filter und Summe); Abnahme: Σ(gewählt) ≤ Budget für jedes Eingabemuster des Fallbuchs, außer Ausgang 11.
- **Auftrag an die Umgebung** (Director, `AI-Team/factory.md`, Abschnitt „Umgebung“): Gate-Befehle nach Entscheidung 5 umschreiben, den Absatz „Coverage“ (Entscheidung 6) anpassen, die Marke `refs/gate/gruen` für `main` einführen, `TestCategory!=Akzeptanz` als „schneller Lauf“ durch `waehle` ersetzen oder streichen, die Zeile „Bis #173 erledigt ist, gilt das volle Gate“ nach #173 streichen.
- Neue Abhängigkeit: keine (Python 3 und Git sind vorhanden; `tomllib` gehört zu Python ab 3.11).
- Nicht angefasst: kanbanD, Board, Demo, `kanbanE_Demo`; das Werkzeug liest nur Git und Dateien und startet keinen Dienst.

## Pre-Mortem

Es ist ein Monat nach der Einführung. Es ging schief, weil …

1. **… die Auswahl einen Fehler in einem Fremdthema nicht sah und er erst im vollen Lauf (#174) auftauchte.** Früh-Indikator: ein roter Test im vollen Lauf, der nicht in der Auswahl seiner Verursacherkarte lag. Gegenmaßnahme: Fall ins Fallbuch, Kante in `zuordnung.toml`, Mutant; der Fund wird in der Karte genannt, nicht still behoben.
2. **… die Laufzeitdaten veralteten und die Schätzung zu niedrig war.** Früh-Indikator: `abgleichen` meldet Ist > Soll um mehr als 20 %. Gegenmaßnahme: `lernen` nach jedem Gate mit Hinweis; unbekannte Klassen werden hoch geschätzt (90-Perzentil).
3. **… niemand die Zuordnung pflegte, weil `pruefen` zu oft rot war.** Früh-Indikator: Karten mit dem Satz „Zuordnung ergänzt“ ohne Inhalt. Gegenmaßnahme: `pruefen` ist rot nur für Ordner, Dateien in `wwwroot/` und Regeln ohne Ziel; alles andere ist Hinweis.
4. **… der Director die Kappung als Freibrief nahm und `zurückgestellt` nie las.** Früh-Indikator: die Zeile `Gate: …` fehlt im Kartenkommentar oder nennt `zurückgestellt 0` bei Ausgang 10. Gegenmaßnahme: `abgleichen` schreibt die Zeile fertig; der code-reviewer prüft ihre Gegenwart.
5. **… `dotnet test --filter` bei sehr langer Auswahl an Grenzen stieß.** Früh-Indikator: Aufrufe über 100 Klassen. Gegenmaßnahme: Filter aus Datei (`"$(cat …)"`), auf Linux 2 MB Grenze, die Auswahl hat < 20 KB; sollte ein Aufrufer Windows brauchen, wird der Filter je Projekt gesplittet — ein Wert im Werkzeug.

## Offene Fragen (mit Empfehlung)

1. **Soll das Werkzeug kappen (A) oder nur warnen (B, Wortlaut der Karte)?** (Frage an den **Director**, bei Dissens an den **Betreiber**.) Empfehlung: A mit `--ohne-kappung`; B hielte die 30 Minuten bei großen Diffs nie (57 und 109 Minuten).
2. **Karten wie #51 liegen auch ohne Kappung bei 31 Minuten, solange #170/#172 fehlen.** (Frage an den **Director**.) Empfehlung: Ausgang 11 melden, 31 Minuten hinnehmen, die Karten #170 und #172 vor weiteren Browser-lastigen Karten bauen.
3. **Wo liegt die Marke `refs/gate/gruen`, wer setzt sie?** (Frage an den **Director**.) Empfehlung: lokale Referenz im Hauptordner, vom Director nach jedem grünen Gate auf `main` gesetzt.
4. **Leitklassen bestätigen.** (Frage an den **planer**/**entwickler**.) Empfehlung: die Anfangsbelegung oben; Sollwert ≤ 90 s je Klasse, Stichprobe zusammen ≤ 600 s; `AufgabeAnlegenTests` (Akzeptanz, 250 s) bleibt draußen.
5. **Aufschlag 180 s.** (Frage an den **entwickler**.) Empfehlung: messen (`abgleichen --build-sekunden`) und nach zehn Läufen nachstellen.

## Quellen / Bezüge

- Vision R00000 (Leitplanke 10: Testpyramide, echte Infrastruktur), Karte #173 samt Kommentaren, ADR-0001, ADR-0009, A00007, A00010, A00014, A00020, A00061; Architekturtest `Source/KanbanE.BL.Tests/Architektur/ArchitekturTests.cs` (`R5`).
- TRX der Gate-Läufe `scratchpad/gate51` und `gate11`; Berichte `.factory/laeufe/{51,62,11}-*.md`; `AI-Team/factory.md`, Abschnitt „Umgebung“.
- Eigene Proben und der Prototyp (oben); die Aussage „`dotnet test` mit Filter ohne Treffer endet mit Exit 0“ ist an dieser Solution (VSTest 18.0.1, .NET 10.0.100) belegt, nicht für andere Versionen.
