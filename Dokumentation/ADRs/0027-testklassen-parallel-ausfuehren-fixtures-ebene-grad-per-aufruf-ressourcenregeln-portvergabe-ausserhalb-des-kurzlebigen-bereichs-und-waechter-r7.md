# ADR-0027: Testklassen parallel ausführen — Fixtures-Ebene, Grad je Betrieb per Aufruf, Ressourcenregeln, Portvergabe außerhalb des kurzlebigen Bereichs und Wächter R7

**Status**: Akzeptiert
**Datum**: 2026-11-30
**Entscheider**: Claude (autonom, architekt, Auftrag Betreiber)
**Kontext-Anforderung**: — (Karte #170; Betreiber 2026-11-30 zur Frage, warum die Akzeptanztests so lange dauern: „1, 2 und 3“, darunter die Testklassen parallel; ergänzt ADR-0026 „Gate höchstens 30 Minuten“, Entscheidungen 4 und 6)
**Erprobt durch**: Proben unter `gemeinsam/scratchpad/arch-170/` der Factory-Ablage (Kopie von `main` f9df8d6, .NET 10.0.100, NUnit 4.3.2, Adapter 5.0.0, eigenes Ziel `target-170-arch`, `nice -n 10`): vier Browser-Klassen plus die nicht parallele Klasse mit 3 Workern, die ganze Integrationsstufe mit 3 Workern (allein und gleichzeitig mit der Akzeptanzprobe), Überschreiben der Vorgabe im Code durch den Aufruf (Abschnitt „Erprobt“). Nicht erprobt: der volle Akzeptanzlauf mit Parallelität (Wanduhr und Wackler über 700 Tests), die Portkollisionsrate, die Wirkung auf die Vorlagen-Datenbank (#171).

## Kontext

Belege:

- **Die Akzeptanz kostet 87 Minuten, strikt seriell.** TRX des Gate-Laufs von #51: 701 Tests, Summe der Testdauern 5 142 s, Wanduhr 5 145 s; Integration 229 Tests, Wanduhr 792 s (ADR-0026). Im Quelltext kommt `[Parallelizable]` nirgends vor; `[NonParallelizable]` steht an `ProgrammquelleTests` (Klasse) und `ZertifikatsablageTests` (eine Methode). `NUnit.NumberOfTestWorkers=2` im Nachtbetrieb wirkt deshalb nicht.
- **Die Isolation je Test ist schon da.** Jeder Akzeptanztest legt eine Datenbank `kanbanE_Test_<guid>` an, schreibt die Konfiguration in einen eigenen Temp-Ordner (`Directory.CreateTempSubdirectory`), startet `KanbanE.Web.dll` als Kindprozess und, wenn nötig, einen eigenen Chromium (`Playwright.CreateAsync` je Aufruf). Kein Testfall-Typ hat Instanzfelder oder `[SetUp]`; Felder gibt es nur in `Testumgebung/`, `Treiber/` und `Testsprache/`, die je Test neu gebaut werden (Suche über alle Dateien der drei Testprojekte; Ausnahmen nur in den Integrationstests, unten). Statisch Veränderliches gibt es in den Testprojekten nicht (nur `static readonly` mit unveränderlichem Inhalt).
- **Die Last liegt in wenigen großen Klassen.** 30 Akzeptanzklassen; die drei größten: `EigenesPasswortImBehaelterBrowserTests` 987 s, `BoardWechselnImBrowserTests` 724 s, `AufgabeAnlegenImBrowserTests` 603 s (zusammen 45 %). Die Integrationsklassen sind klein (größte 85 s von 792 s). Quelle: `scratchpad/arch-170/klassen51.txt`, `integration51.txt`.
- **Prozessweite Zustände, die Tests heute verändern** (gefunden durch Suche nach `Environment.Set…`, `Console.Set…`, `umask`, `SelfLog`, `Directory.Set…`, `Log.Logger`, `CultureInfo.*`):
  - `ProgrammquelleTests` setzt `KANBANE_PROGRAMM` — jeder Programmstart eines anderen Tests liest sie (`Programmpfad.Veroeffentlicht`); Klasse ist `[NonParallelizable]`.
  - `ZertifikatsablageTests` (Integration) setzt `umask` für den Prozess; Methode ist `[NonParallelizable]`.
  - `ProtokollaufbauTests` (Integration, 12 Tests) setzt `Console.SetOut`/`SetError` und `SelfLog` — **nicht** geschützt.
  - `Browserpfad.StelleSicher` setzt `PLAYWRIGHT_BROWSERS_PATH` (idempotent, immer derselbe Wert; Lesen und Setzen nicht atomar, aber gleicher Wert).
- **Portvergabe mit Lücke.** `FreierPort.Ermittle()` bindet Port 0, gibt ihn frei und gibt die Nummer zurück; das Programm bindet sie erst nach Datenbankanlage und Migration (Sekunden). Auf diesem Rechner liegt der kurzlebige Bereich bei `32768–60999` (`/proc/sys/net/ipv4/ip_local_port_range`), also dort, wo auch jede ausgehende Verbindung (HttpClient, Chromium) ihre Quellports bekommt. Im ersten Vollauf von #51 gab es serial schon eine Portkollision (ADR-0026, Kontext); mit drei Workern verdreifacht sich die Zahl der Vergaben im Fenster.
- **Zeitempfindliche Tests existieren**: `BoardAnsehenTests` verlangt, dass höchstens die erste, kalte Antwort als `anfrage.langsam` (ab 1 s) auffällt; `AufgabeAnlegenTests` (Integration) liest p95 der Antwortzeiten während Schreiblast. Beide hängen an der Last des Rechners, nicht an der Reihenfolge.
- **Geteilte Betriebsmittel**: ein SQL Server (Container `mssql-lokal`, 2 CPUs, 3 GB), 8 Kerne, 31 GB, Swap des Rechners zu 99 % belegt (Messung 13:10). Die Last des Rechners ist ≤ 6,0 zu halten (`AI-Team/factory.md`, „Rechnerlast“); Tagbetrieb Test-Worker „Standard“, Nachtbetrieb 2.
- Das Gate nach ADR-0026 rechnet die Wanduhr eines Testprojekts als `faktor × Σ Klassendauern` mit `faktor = 1,0` (belegt für seriell). Bei Parallelität stimmt das nicht mehr: eine Auswahl aus einer einzigen großen Klasse läuft nicht schneller, wenn man Worker dazugibt.

Qualitätsszenarien:

1. **Wanduhr** — Der Director fährt das volle Akzeptanz-Gate am Tag. Die Akzeptanz endet nach höchstens 45 Minuten (Ausgangswert 87), die Integration nach höchstens 6 Minuten (Ausgangswert 13–15).
2. **Keine neue Wackelei** — Zwei aufeinanderfolgende volle Läufe sind grün; ein Test, der nur parallel rot wird, gilt als Befund der Parallelität (Vergleich mit den Wacklern aus #168), nicht als „flaky“.
3. **Rechnerlast** — Im Tagbetrieb bleibt die Last des Rechners im Stationärbereich ≤ 6,0 (Karte), die CPU-Auslastung unter 75 %; im Nachtbetrieb läuft die Suite mit 2 Workern.
4. **Umschaltbar ohne Code** — Der Grad ist je Aufruf wählbar (Tag 3, Nacht 2, ein einzelner Entwickler-Lauf 1); ohne Angabe läuft die Suite mit einer sicheren Vorgabe, nie mit „Anzahl der Kerne“.
5. **Neue Klassen gefährden nichts still** — Eine neue Testklasse mit veränderlichem statischem Zustand oder prozessweiten Aufrufen macht das Gate rot, bevor sie mit anderen parallel läuft.
6. **Schätzbar** — Das Gate (ADR-0026, #173) kann die Wanduhr einer gewählten Menge für jeden Grad vor dem Lauf mit gemessener Güte schätzen.

## Optionen

### Entscheidung 1: Auf welcher Ebene läuft die Suite parallel?

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| **A** **Fixtures**: `[assembly: Parallelizable(ParallelScope.Fixtures)]` in `KanbanE.AcceptanceTests` und `KanbanE.BL.IntegrationTests`; Tests innerhalb einer Klasse laufen nacheinander | Eine Zeile je Projekt; Instanzfelder, `[SetUp]` und `[TestCaseSource]` bleiben wie bisher sicher; die Akzeptanz kennt keinen Zustand je Klasse | Die Wanduhr hängt an der Reihenfolge der Klassen und an der größten Klasse (987 s): Modell bei 3 Workern 32,6 min in NUnit-Reihenfolge (alphabetisch), 28,6 min bei idealer Reihenfolge (LPT), 2 Worker 46,6 bzw. 42,9 min | Probe 1 und 2 (Wanduhr, Überlappung, grün); Modell `scratchpad/arch-170/` (Rechnung unten) |
| B `ParallelScope.All`/`Children`: auch die Tests einer Klasse parallel | Beste Verteilung (≈ Σ ÷ Worker, auch bei 987 s in einer Klasse); Reihenfolge egal | Alle Instanzfelder und `[SetUp]`-Zustände werden gemeinsam benutzt: `ProtokollaufbauTests` und `ProtokollordnerTests` (Felder `_wurzel`, `_konsole`) wären sofort falsch; der Nutzen über A hinaus zeigt sich erst ab 5–6 Workern (Modell: A bei idealer Reihenfolge ≈ B bei 3–4 Workern) — mehr erlaubt die Last nicht | Mutante: `ProtokollaufbauTests` unter `Children` → Felder überschrieben |
| C Prozess-Sharding: mehrere `dotnet test --no-build --filter …`-Aufrufe nebeneinander, die Klassenmenge nach LPT verteilt (vom Auswahlwerkzeug) | Prozessweiter Zustand (Umgebung, `umask`, Konsole, `SelfLog`) ist **von Haus aus isoliert**; LPT-Verteilung unter eigener Kontrolle; keine NUnit-Eigenheiten | Ein Orchestrator (Aufrufe, TRX zusammenführen, Exit-Codes, Abbruch) in `Werkzeuge/Testauswahl/` — ADR-0026 baut den Filter dort, #173 ist noch ungebaut; je Shard ein eigener Testhost-Start (≈ 2–3 s) und Coverage-Zusammenführung; zwei Stellen entscheiden über die Reihenfolge | Gegenprobe erst nach #173; Mutante: Shard ohne `ProgrammquelleTests` → fehlende Klasse (`abgleichen` fängt das) |
| D Projekte teilen: `KanbanE.AcceptanceTests` in `…Api` und `…Browser` (Assembly-Ebene), `dotnet test sln` startet sie ohnehin gleichzeitig | Keine NUnit-Parallelität; Prozessisolation gratis | Ungleich (Browser 70 %: 3 638 s, API 1 557 s) — Wanduhr ≥ 60 min, die zwei größten Klassen liegen beide im Browser; Projektschnitt nach technischem Merkmal statt nach Thema (ADR-0009); Umzug von 30 Klassen | Rechnung: Wanduhr = 3 638 s |
| E Nichts parallelisieren, nur Tests kürzer machen (#171, #172) | Kein neues Risiko | Löst die Ausgangsfrage nicht: auch nach #171/#172 bleibt die Summe ein Vielfaches der Wanduhr, die das Gate verträgt | — |

### Entscheidung 2: Wie viele Worker, und wie schaltet man um?

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| **A** **Sichere Vorgabe im Code** `[assembly: LevelOfParallelism(2)]` in beiden Testprojekten, **Überschreiben im Gate-Aufruf** mit `-- NUnit.NumberOfTestWorkers=<n>` (Tag 3, Nacht: keine Angabe oder 2, einzelner Lauf 1) | Ohne Angabe nie „Kerne“ (NUnit-Vorgabe wäre 8); eine Zeichenkette im Befehl, in `AI-Team/factory.md` sichtbar; `dotnet test` auf der Sprache des Hauses, nichts Neues zu pflegen | Zwei Stellen nennen eine Zahl (Code-Vorgabe, Befehl); der Aufruf muss den Parameter bei jedem Lauf wiederholen | Probe 3: mit Vorgabe 2 und Aufruf 3 laufen höchstens 3 Tests gleichzeitig; ohne Aufruf 2 |
| B Runsettings-Dateien im Repository je Betrieb (`Tag.runsettings`, `Nacht.runsettings`), `dotnet test --settings …` | Versioniert und im Review sichtbar | Zwei Dateien für eine Zahl; `--settings` gilt für alle Projekte (hier unschädlich); ein dritter Ort neben Code und Befehl | Mutante: falsche Datei gewählt |
| C Zahl fest im Code je Betrieb | Einfach | Umschalten braucht Code-Änderung und Neubau — gegen das Ziel der Karte | — |
| D Umgebungsvariable `KANBANE_WORKER`, in `Directory.Build.props` auf `RunSettingsFilePath` abgebildet | Ein Name für alles | Eigene Abbildung in MSBuild, die niemand kennt; Fehlerbild bei Tippfehler: stille Vorgabe | Mutante: Variable falsch geschrieben → Vorgabe |

### Entscheidung 3: Wie behandeln wir Ressourcen, die der Test-Prozess teilt?

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| **A** **Je Ressource das Billigste**: wo der Test die Ressource nicht teilen muss, wird sie je Test eigen (Port, Pfade, Datenbank, Browser, Zertifikatsordner — schon so); wo ein Test den **ganzen Prozess** verändert (Umgebungsvariable, `umask`, Konsole, `SelfLog`, Arbeitsverzeichnis), trägt die Klasse (oder die Methode) `[NonParallelizable]` mit einem Satz Grund; NUnit führt solche Tests **allein nach dem parallelen Teil** aus | Kein Umbau von Tests, die ausdrücklich den Prozess prüfen; NUnit setzt den Ausschluss durch; kostet nur ihre Laufzeit (heute ≈ 0 s) | Die Summe der nicht parallelen Tests wirkt seriell am Ende; wächst sie, verfehlt die Wanduhr das Ziel; die Regel „trägt `[NonParallelizable]`“ ist an Text gebunden, nicht am Verhalten (Entscheidung 5 wacht) | Probe 1: `ProgrammquelleTests` lief als letzter, allein; Probe 2: die `umask`-Methode lief mit 0 Überschneidungen |
| B Alles prozessweit Veränderliche aus den Tests entfernen (Umgebungsvariable als Parameter, Konsole als Parameter, Maske in Kindprozess) | Alle Klassen parallel, kein serieller Rest | Umbau von Tests, die gerade den prozessweiten Weg prüfen (`KANBANE_PROGRAMM`, Maske des Prozesses, Konsolen-Senke); für 0 s Laufzeit | Mutante: `KANBANE_PROGRAMM` als Parameter → der Test prüft nicht mehr die Umgebungsvariable |
| C Prozess-Sharding (siehe 1 C) | Isolation gratis | Orchestrator, siehe oben | — |
| D Eine Sperre im Test (`lock`, Semaphor) um die Stelle | Klein | Sperrt nur, wen man daran erinnert; die Leser der Ressource (hier jeder Programmstart) kennen sie nicht — genau der Fehler, den es zu verhindern gilt | Mutante: ein Programmstart ohne die Sperre liest die falsche Programmdatei |

Bestandsaufnahme und Entscheidung je Ressource (belegt durch Quelltext, nicht angenommen):

| Ressource | Befund | Behandlung |
|---|---|---|
| Port | bind-und-freigeben mit Lücke, im kurzlebigen Bereich | Entscheidung 4 |
| Datenbank | je Test `kanbanE_Test_<guid>`; Anlage und Löschen über `master` | je Test eigen; Grenze ist der Server (2 CPUs) — Grad 3 gemessen, Grad ≥ 4 nicht |
| Zertifikatsablage | je Test unter dem Temp-Ordner der Konfiguration (`Testkonfiguration.Zertifikatsordner`); Integration: je Test `CreateTempSubdirectory` | je Test eigen; keine Änderung |
| Dateiablagen, Log-Ordner | je Test unter dem Temp-Ordner | je Test eigen |
| Umgebungsvariable `KANBANE_PROGRAMM` | gesetzt in `ProgrammquelleTests` | A: Klasse bleibt `[NonParallelizable]`, Grund als Kommentar ergänzen |
| Umgebungsvariable `PLAYWRIGHT_BROWSERS_PATH` | gesetzt in `Browserpfad.StelleSicher` je Aufruf, immer derselbe Wert | einmal vor dem ersten Test setzen (`[ModuleInitializer]` im Testprojekt) statt je Aufruf; so bleibt R7 ohne Ausnahmeliste |
| `umask` | `ZertifikatsablageTests` (Methode) | A: bleibt, Grund ergänzen; Probe zeigt exklusiven Lauf |
| Konsole, `SelfLog` | `ProtokollaufbauTests` (Klasse, 12 Tests, 0 s) | A: `[NonParallelizable]` an die Klasse (heute ungeschützt; Probe 2: 24 Überschneidungen mit fremden Tests, grün nur durch Zufall) |
| Arbeitsverzeichnis, Kultur, `Log.Logger`, `AppContext`-Schalter | keine Treffer in den Testprojekten | R7 hält es so |
| Statische veränderliche Felder | keine Treffer (`static readonly` mit unveränderlichem Inhalt: Beginn-Zeiten, Pfade) | R7 hält es so |
| Playwright-Start, Chromium | je Test `Playwright.CreateAsync` (Node-Prozess) und eigener Browser, eigener Kontext; kein gemeinsames Profil (nicht persistent) | je Test eigen; Probe 1: 59/59 grün mit 3 gleichzeitigen Browsern; Last je Browser-Worker rund +1,7 |
| Kindprozess-Suche | `Prozessliste.Kindprozesse(instanz.ProzessId)` und `LauschendePorts` fragen nur den eigenen Programmprozess | unschädlich |
| Rechneradressen, TLS | liest nur; Handler je Test | unschädlich |
| Zeitempfindliche Erwartungen | `anfrage.langsam` ab 1 s, p95 unter Schreiblast | kein vorsorgliches `[NonParallelizable]`; erst messen (Szenario 2), dann **an der Ursache** reparieren (gemeinsames Gelerntes: Timing und Flakes) |

### Entscheidung 4: Wie wird der Port vergeben?

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| A Bestand: bind(0), freigeben, später vom Programm binden | Nichts zu bauen | Das Fenster liegt im Bereich der ausgehenden Quellports; jede Verbindung der anderen Tests kann die Nummer treffen; Kollisionen wachsen mit der Zahl gleichzeitiger Tests (seriell schon einmal in 700 Tests) | Zählen: Exit-Code 4 („Port belegt“) im parallelen Vollauf muss 0 sein |
| **B** **Port aus einem Bereich außerhalb der kurzlebigen Ports** (z. B. 20000–29999, gegen `ip_local_port_range` geprüft), zufällig gewählt, vor der Vergabe per bind geprüft, in einer **prozessweiten Reservierung** festgehalten, bis der Test endet | Beseitigt die Hauptquelle (ausgehende Verbindungen nehmen diesen Bereich nicht); doppelte Vergabe im Prozess unmöglich; klein, nur Testumgebung | Fremde Listener im Bereich (auf diesem Rechner schon 25281, 27036) werden durch die bind-Prüfung gefunden, ein fremder Prozess, der im selben Moment bindet, bleibt möglich (Wahrscheinlichkeit rund 1 : 10 000 je Vergabe) | Proben: 1 000 gleichzeitige Vergaben ohne Doppelte, alle außerhalb des kurzlebigen Bereichs; Mutante: Bereich überlappt → Test rot |
| C Port 0 in der Konfiguration, das Programm meldet den gebundenen Port | Keine Lücke | Produktänderung (Konfigurationsprüfung, Startzeile, Zertifikate); Tests mit festem Port in der Datei (`…EineKonfigurationsdateiMitPort`) bleiben; teurer als der Nutzen | Probe: `KonfigurationLeser.LiesPort` verlangt 1–65535, `0` wird abgewiesen (Quelltext) |
| D Startwiederholung: bei Exit 4 mit neuem Port neu starten (höchstens 3) | Fängt jede Ursache, auch fremde Prozesse | Schreibt Konfiguration um; versteckt Kollisionen statt sie zu verhindern; Tests, die den Port in der Datei prüfen, brauchen eine Ausnahme | Mutante: Wiederholung ohne neue Datei → gleicher Port |
| E Fester Bereich je Worker (`WorkerId`) | Deterministisch | Kollidiert mit gleichzeitig laufenden Gates anderer Worktrees; Bereich je Worker wäre Absprache | Zwei Gates gleichzeitig → doppelte Ports |

### Entscheidung 5: Wie bleibt die Suite parallel-sicher?

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| **A** **Architekturtest R7** in `KanbanE.BL.Tests/Architektur/` (Quelltext-Regeln wie R1–R6, Allquantor über alle Dateien beider Testprojekte): (a) beide Projekte tragen `[assembly: Parallelizable(ParallelScope.Fixtures)]` und `[assembly: LevelOfParallelism(`; (b) kein `static`-Feld ohne `readonly`/`const`, keine `static`-Eigenschaft mit `set`, kein `static readonly` mit veränderlichem Typ (`List<`, `Dictionary<`, `HashSet<`, `Queue<`, `Concurrent…`, `Random`); (c) prozessweite Aufrufe (`Environment.SetEnvironmentVariable`, `Console.SetOut/SetError/SetIn`, `Directory.SetCurrentDirectory`, `Environment.CurrentDirectory =`, `umask(`, `SelfLog.Enable`, `Log.Logger =`, `CultureInfo.DefaultThread…`, `CultureInfo.Current… =`, `AppContext.SetSwitch`) stehen nur in Dateien, die `[NonParallelizable]` tragen | Läuft im Kern jedes Gates (Einheitstest, Sekunden); trifft jede neue Datei sofort; gleiche Kultur und gleiche Werkzeuge wie R1–R6; kein neuer Baustein | Text, nicht Bedeutung: ein Aufruf über eine Hilfsmethode in einer anderen Datei bleibt unsichtbar, `[NonParallelizable]` irgendwo in der Datei genügt (grob); Entwickler können mit Reflexion oder Zwischenklassen umgehen | Mutanten (a) Attribut gelöscht, (b) `static List<string>` in einer Testklasse, (c) `ProgrammquelleTests` ohne `[NonParallelizable]` → R7 rot |
| B Roslyn-Analyzer im Testprojekt | Versteht Aufrufe über Dateien | Neue Abhängigkeit, eigener Analyzer zu pflegen, Fehler als Build-Warnungen (Hausregel: Warnungen sind Fehler) | Analyzer-Paket versionieren — Aufwand ≫ Nutzen |
| C Laufzeitwächter: `ITestAction`/`SetUpFixture` vergleicht vor und nach jeder Klasse Umgebungsvariablen, Konsole, Arbeitsverzeichnis, `umask` | Findet auch Umwege über Hilfsmethoden | Sieht nur, was der Lauf durchläuft; im parallelen Lauf lässt sich die Veränderung nicht der Klasse zurechnen | Mutante: Veränderung nach dem Wächter |
| D Review-Punkt für `code-reviewer` | Kein Code | Wunsch statt Durchsetzung | — |

### Entscheidung 6: Wie schätzt das Gate (#173) die Wanduhr bei Parallelität?

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| A `faktor × Σ` (ADR-0026) mit `faktor` je Testprojekt aus der Messung | Schon entschieden, einfach | Falsch bei kleinen Auswahlen: Eine Auswahl aus einer Klasse von 987 s läuft nicht dreimal schneller; `faktor` hinge von der Auswahl ab (volle Suite 0,39, eine Klasse 1,0) | Rechnung: 4 Klassen, `Σ` 417 s, Wanduhr 162 s (0,39); nur `EigenesPasswortImBehaelter…` 987 s → 1,0 |
| **B** **LPT-Makespan × Kontention**: `Wanduhr = kontention(Testprojekt, n) × Makespan_LPT(Klassendauern der Auswahl, n)`; `kontention` = gemessene Wanduhr ÷ Makespan der **seriell gemessenen** Klassendauern; für `n = 1` ist `kontention = 1,0` und `Makespan = Σ` — also dasselbe wie ADR-0026 | Stimmt für große und kleine Auswahlen; eine Zahl je (Projekt, Worker) in `laufzeiten.json`; rückwärtsverträglich | NUnit verteilt nicht nach LPT (Reihenfolge alphabetisch): die Zahl fängt das mit ein (Abstand 4 Minuten bei 3 Workern); neue Klassendauern verändern sich mit Last (Σ stieg in Probe 1 um 10 %) | `abgleichen` meldet Abweichung > 20 % von Soll gegen Ist |
| C Nur Wanduhr messen, nicht schätzen | Keine Datenpflege | Keine Kappung vor dem Lauf möglich (ADR-0026 Entscheidung 4) | — |
| D `Σ ÷ n` | Trivial | Ignoriert die größte Klasse; zu optimistisch bei kleinen Auswahlen | Rechnung wie A |

### Entscheidung 7: Wie wird gemessen — Wanduhr, Gleichzeitigkeit, Last?

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| **A** **Kleines Messwerkzeug im Repository** (`Werkzeuge/Testlauf/messen.py`, Python 3, nur Standardbibliothek, `unittest`): liest die TRX und gibt je Testprojekt Wanduhr, Σ, größte Gleichzeitigkeit (Überlappung der Testzeiten), Anzahl Ergebnisse, nicht bestandene Tests, die Reihenfolge der Klassen; liest eine Lastdatei (`/proc/loadavg` und die CPU-Auslastung aus `/proc/stat`, alle 5 s von einem Begleitskript geschrieben) und gibt Maximum, 95. Perzentil und Stationärwert aus; Vergleich mit dem Ausgangswert (`--vorher`) | Belegt die Abnahme (Wanduhr gegen Ausgangswert, Last ≤ 6,0, Gleichzeitigkeit = Grad) reproduzierbar; unabhängig von #173 (eigenes Verzeichnis, keine Berührung der Dateien von `Werkzeuge/Testauswahl/`) | Zweites Werkzeug neben #173; die Funktionen wandern später in `abgleichen`/`lernen` (Duplikat als Übergang) | Mutanten: Überlappung falsch gezählt (Ende vor Anfang), Σ ohne Wiederholungen; Positivkontrolle: Probe-TRX dieser ADR (Gleichzeitigkeit 3, Wanduhr 162 s) |
| B Nur `uptime` und Uhr von Hand (heutige Praxis) | Nichts zu bauen | Stichprobe statt Verlauf; Spitzen und Stationärlast unsichtbar; Gleichzeitigkeit nie belegt (der Fehler „läuft doch seriell“ bliebe unentdeckt, wie vor dieser Karte) | Probe: 1-Minuten-Mittel läuft einem kurzen Lauf nach (A3b: 5,9 nach 2,5 Minuten, noch steigend) |
| C `sar`, `pidstat`, Prometheus | Gut | Nicht installiert; Zustand außerhalb des Repositories | — |
| D Nur im Auswahlwerkzeug (#173) | Ein Werkzeug | #173 ist noch nicht gebaut; die Karten sollen nicht aufeinander warten (ADR-0026, Entscheidung 7) | — |

## Entscheidung

**Gewählt: 1 A, 2 A, 3 A, 4 B, 5 A, 6 B, 7 A.**

1. **Ebene (1 A).** In `KanbanE.AcceptanceTests` und `KanbanE.BL.IntegrationTests` je ein `[assembly: Parallelizable(ParallelScope.Fixtures)]` in der `GlobalUsings.cs`. `KanbanE.BL.Tests` bleibt seriell (11 s). Kein Test erhält `Children`. **Auslöser für eine Nachbesserung, nicht für jetzt:** misst der volle Lauf mit 3 Workern mehr als 45 Minuten Akzeptanz, bekommen genau die Klassen mit mehr als 25 % der Σ je Worker (heute die drei größten) `[Parallelizable(ParallelScope.Children)]`, nachdem geprüft ist, dass die Klasse keinen Zustand je Klasse hat (heute zutreffend für alle Akzeptanzklassen); Modell: das bringt NUnit-Reihenfolge von 32,6 auf rund 28,6 Minuten bei 3 Workern, 46,6 auf 42,9 bei 2.
2. **Grad (2 A).** `[assembly: LevelOfParallelism(2)]` in beiden Projekten als sichere Vorgabe. Der Gate-Aufruf hängt `-- NUnit.NumberOfTestWorkers=<n>` an: Tagbetrieb 3, Nachtbetrieb 2 (die Vorgabe genügt, die Angabe bleibt der Deutlichkeit halber), ein einzelner Lauf zum Eingrenzen 1. Ein Aufruf ohne Angabe läuft nie mit mehr als der Vorgabe. Der Grad gilt je **Testprojekt**: `dotnet test` auf der Solution fährt Integration und Akzeptanz gleichzeitig, also bis zu `2 × n` Worker in den ersten fünf Minuten (Probe 2b: Last bis 5,9, Integration leichter als Akzeptanz). **Last-Auslöser:** liegt die Stationärlast des vollen Laufs bei Grundlast ≤ 2,0 über 6,0 oder die CPU-Auslastung über 75 %, wird der Tagbetrieb auf 2 gesenkt — eine Zahl in `AI-Team/factory.md`, kein Code (Szenario 3). Ein Einzelaufruf der Akzeptanz allein (`dotnet test Source/KanbanE.AcceptanceTests`) läuft ebenso mit Vorgabe und Aufruf.
3. **Ressourcen (3 A).** Nach der Tabelle: `ProtokollaufbauTests` erhält `[NonParallelizable]` an der Klasse; `ProgrammquelleTests` und die `umask`-Methode behalten ihr Attribut, alle drei einen Kommentar mit dem Grund in einem Satz; `Browserpfad.StelleSicher` setzt die Variable einmal in einem `[ModuleInitializer]` des Testprojekts. Die nicht parallelen Tests laufen NUnit-seitig allein nach dem parallelen Teil (Probe 1: `ProgrammquelleTests` als letzter, Überlappung 0). **Grenze:** Σ der nicht parallelen Klassen höchstens 5 % der Σ des Projekts (heute 0,2 %); steigt sie darüber, ist das ein Befund und wird isoliert oder umgebaut.
4. **Portvergabe (4 B).** `FreierPort.Ermittle()` wird zu einer Vergabe aus 20000–29999 (Grenzen gegen `/proc/sys/net/ipv4/ip_local_port_range` geprüft, nie im kurzlebigen Bereich), zufällig gewählt, per bind geprüft, in einem prozessweiten `ConcurrentDictionary` reserviert, bis die zugehörige Testinstanz (`Geruest`, `NurHttps`, …) endet. Die Nummern 46767 und 46780 sind ausgeschlossen. Tests, die absichtlich einen belegten Port brauchen (`Testport`), bleiben. **Nachbesserung bei Messung:** zeigt der volle parallele Lauf Exit-Code 4 aus der Testumgebung, kommt Variante D (höchstens drei Neustarts mit neuer Konfigurationsdatei) dazu; sie ist keine Voraussetzung.
5. **Wächter (5 A).** Architekturtest R7 nach der Tabelle in `KanbanE.BL.Tests/Architektur/` (neue Klasse `ParallelitaetTests`, die vorhandene `Quelltext`-Hilfe liest die Dateien beider Testprojekte); jede Ausnahme steht mit Grund in einer Liste im Test, nicht im Kommentar der Datei. R7 ist Teil des Kerns von ADR-0026.
6. **Schätzung (6 B), Schnittstelle zu #173.** `laufzeiten.json` führt je Testprojekt und Worker-Zahl `kontention` (Zahl, 1,0 für `n = 1`): `"kontention": {"akzeptanz": {"1": 1.0, "3": 1.12}, "integration": {"1": 1.0, "3": 1.03}}`. Das Auswahlwerkzeug bekommt `--worker <n>` (Vorgabe 2, wie die Vorgabe im Code) und rechnet `Wanduhr = kontention × Makespan_LPT`; fehlt der Wert für `n`, nimmt es den für das nächstkleinere `n` und markiert „geschätzt“ — zu hoch, nie zu niedrig; `lernen` schreibt `kontention(n)` aus dem ersten Lauf mit diesem `n`. Heute (Messung dieser ADR): Akzeptanz `n = 3`: 1,12; Integration `n = 3`: 1,03 (Probe 2). **Wer es umsetzt:** #173 beim Bau des Werkzeugs, falls #170 zuerst landet, als Anpassung am Entwurf `A00069`; landet #173 zuerst, ändert #170 das Werkzeug an genau diesen Stellen. Die Karten bleiben unabhängig, weil `messen.py` (7 A) eigenständig ist. Die Nachrechnung der Karten #51/#62 in ADR-0026 gilt mit den neuen Zahlen: das Budget lässt rund das 2,6-fache an Klassenzeit zu (Akzeptanz, `n = 3`).
7. **Messung (7 A).** `Werkzeuge/Testlauf/messen.py` mit Selbsttests (`unittest`) und ein Begleitskript `lastprobe.sh` (schreibt alle 5 s `loadavg` und CPU-Auslastung in eine Datei, endet mit dem Lauf). Das Gate ruft es auf; der Entwickler legt die Zahlen aus zwei aufeinanderfolgenden vollen Läufen in den Bericht.
8. **Schnittstelle zu #171 (Vorlagen-Datenbank).** Die Anlage der Test-Datenbank bleibt hinter `Testdatenbank.AnlegenAsync()`; eine Vorlage, die einmal je Testlauf gebaut und je Test kopiert wird, muss **vor** dem ersten Test fertig sein (`[SetUpFixture]` im Namensraum des Projekts, nicht in der ersten Testklasse — die Reihenfolge ist parallel nicht festgelegt) und wird je Test **kopiert, nie geteilt** (`RESTORE` oder `CREATE DATABASE … AS COPY`). Sie senkt die Last auf dem Server und damit `kontention`; die Grenze des Servers (2 CPUs) bleibt der Deckel für den Grad. Ein Grad über 3 ist erst nach #171 zu messen.

Bewusst in Kauf genommen:

- **Die Wanduhr bei 3 Workern liegt in NUnit-Reihenfolge nahe 36 Minuten** (32,6 Minuten Modell × 1,12), bei 2 Workern (Nacht) nahe 52 Minuten; nur der Tag erreicht das Ziel der Karte (≤ 45 Minuten). Mit `Children` an den großen Klassen (Auslöser oben) 32 bzw. 48 Minuten.
- **Die Stationärlast mit 3 Akzeptanz-Workern liegt nach 1-Minuten-Mittel um 6,5–7,3** bei Grundlast um 2 (Probe 1) und damit über 6,0, während die CPU-Auslastung bei 47 % lag (50 % im Leerlauf, `top`-Momentaufnahme): Die Karte misst mit `loadavg`, das Haus verlangt „etwa 75 % Systemlast“; die Auswertung nennt beides. Hält der volle Lauf die 6,0 nicht, wirkt der Last-Auslöser (Grad 2) — dann geht das Ziel von 45 Minuten nur mit `Children`.
- **R7 ist Quelltext, nicht Bedeutung**; ein Hilfsaufruf in einer anderen Datei bleibt ungesehen. Die Gegenmaßnahme ist die Messung am vollen Lauf (Szenario 2), nicht mehr Regeln.
- **Parallel läuft jede Klasse nur nach vorheriger Prüfung ihres Zustands**; `Children` erfordert eine eigene Prüfung je Klasse.
- **Die Portvergabe ist außerhalb des Prozesses nicht gesichert** (Wahrscheinlichkeit rund 1 : 10 000 je Vergabe bei einem fremden Binder im selben Moment).
- **Swap des Rechners ist voll** (Messung 13:10: 8 122 von 8 192 MiB); drei Chromium zusätzlich zu den Rollen des Tagbetriebs stehen auf der Kippe, der Arbeitsspeicher selbst reicht (18 GB frei). Kein Gegenstand dieser ADR, aber ein Wert für den Last-Auslöser.

## Erprobt

Alle Läufe: Kopie von `main` (`git archive`, Änderungsdatum erneuert), `--warnaserror`-Bau, eigenes Ziel `target-170-arch`, `nice -n 10`, SQL Server `mssql-lokal`, Chromium aus dem gemeinsamen `pw-browser`; in der Kopie `[assembly: Parallelizable(ParallelScope.Fixtures)]` in `GlobalUsings.cs` beider Projekte; Auswertung der TRX (`conc.py`, `scratchpad/arch-170/`).

| Probe | Lauf | Ergebnis |
|---|---|---|
| 1 Akzeptanz, 4 Browserklassen + `ProgrammquelleTests`, `-- NUnit.NumberOfTestWorkers=3` | 59 Tests | 59/59 bestanden; Wanduhr 162 s (Probe 1b gleichzeitig mit der Integration: 154 s); Σ der Testdauern 459 s; größte Gleichzeitigkeit 3. Seriell wäre die Σ der gleichen Klassen 417 s (TRX #51); LPT-Makespan der seriellen Dauern auf 3 Workern 145 s → `kontention` 1,12, Beschleunigung 2,6. `ProgrammquelleTests` lief als **letzter**, allein (Start 161 s, nach Ende der anderen) |
| 2 Integration, alle Klassen, 3 Worker | 229 Tests | 229/229 bestanden; Wanduhr 273 s (seriell 792 s, Beschleunigung 2,9); Σ 773 s; Gleichzeitigkeit 3; die `umask`-Methode (`[NonParallelizable]`) lief mit **0** Überschneidungen; `ProtokollaufbauTests` (Konsole umgeleitet) überschnitt sich mit 24 Testläufen anderer Klassen und blieb grün — Zufall, kein Schutz. Probe 2b (gleichzeitig mit Probe 1b): Wanduhr 287 s, Σ 814 s |
| Last | `/proc/loadavg` alle 5 s | Integration allein: Maximum 2,7; beide gleichzeitig (3 + 3 Worker): Maximum 5,9 nach 2,5 Minuten, noch steigend; Akzeptanz allein, 3 Worker: 1-Minuten-Mittel 6,4–7,3 (Grundlast 2, Bau in der ersten Minute); `top`-Momentaufnahme mitten im Lauf: 47 % CPU belegt, 50 % im Leerlauf, `sqlservr` 109 % von 200 %; Container 48 % |
| 3 Vorgabe und Aufruf | `LevelOfParallelism(2)` im Code, 5 API-Klassen (52 Tests) | ohne Angabe: größte Gleichzeitigkeit **2**, Wanduhr 158 s, Σ 282 s; mit `-- NUnit.NumberOfTestWorkers=3`: Gleichzeitigkeit **3**, Wanduhr 116 s, Σ 309 s (+10 % je Test unter Last); beide 52/52 bestanden — der Aufruf überschreibt die Vorgabe im Code, ohne Angabe gilt sie |

Modell der Wanduhr aus den seriellen Klassendauern (Σ 5 142 s, größte Klasse 987 s), Verteilung durch den Zeitplaner (FIFO in alphabetischer Reihenfolge) und ideal (LPT):

| Worker | Σ ÷ n | NUnit-Reihenfolge | LPT | mit `kontention` 1,12: NUnit / LPT |
|---|---|---|---|---|
| 2 | 42,9 min | 46,6 min | 42,9 min | 52,2 / 48,0 min |
| 3 | 28,6 min | 32,6 min | 28,6 min | 36,5 / 32,0 min |
| 4 | 21,4 min | 27,8 min | 21,6 min | 31,1 / 24,2 min |

Aufgeräumt: kein Prozess und keine Datenbank der Proben bleibt (Tests räumen ihre `kanbanE_Test_`-Datenbanken selbst ab); Probedateien nur in `scratchpad/arch-170/` (Ablage, nicht im Projekt).

## Konsequenzen

- Neue Bausteine: [A00070 Testparallelität](../Architektur/A00070-testparallelitaet.md), [A00071 Parallelitätswächter](../Architektur/A00071-parallelitaetswaechter.md), [A00072 Laufmessung](../Architektur/A00072-laufmessung.md), [A00073 Portvergabe](../Architektur/A00073-portvergabe.md); Aspekt [X00009 Parallele Testausführung](../Architektur/Aspekte/X00009-parallele-testausfuehrung.md) (Makro). A00007, A00009, A00010, A00014, A00067, A00069 und X00008 verweisen darauf.
- **Durchsetzung** (sonst ein Wunsch): R7 im Kern des Gates (Entscheidung 5); `messen.py` im Gate zeigt Gleichzeitigkeit = Grad (ein Lauf, der trotz `-- NUnit.NumberOfTestWorkers=3` höchstens 1 Test gleichzeitig zeigt, ist rot — das ist der Fehler „der Parameter wirkt nicht“, an dem diese Karte begann); `abgleichen` (#173) vergleicht die Schätzung mit der Messung.
- Mutanten, jeder muss einen Test rot machen: (a) `[assembly: Parallelizable]` aus einem Projekt entfernt (R7a und die Gleichzeitigkeit); (b) `static readonly List<string>` in einer Testklasse (R7b); (c) `[NonParallelizable]` von `ProgrammquelleTests` entfernt (R7c); (d) `FreierPort` mit Bereich 32768–60999 (Vergabetest); (e) `FreierPort` ohne Reservierung (1 000 gleichzeitige Vergaben liefern Doppelte); (f) `messen.py` zählt die Überlappung falsch (Probe-TRX dieser ADR als Positivkontrolle: Gleichzeitigkeit 3); (g) `LevelOfParallelism` fehlt → Vorgabe 8 (R7a); (h) Aufruf ohne `--worker` im Auswahlwerkzeug nimmt 1 statt 2 (Selbsttest).
- **Prüfen-dann-Handeln** (gelernt): Portvergabe ist Prüfen (bind) und Handeln (Programmstart) mit Lücke; die Abnahme verlangt eine deterministische Probe der Reservierung — Vergaben aus mehreren Threads, die die Zwischenstufe (Vergabe ohne Freigabe) direkt aufrufen —, nicht nur einen Vollauf, der die Lücke zufällig trifft.
- **Allquantor** (gelernt): R7 prüft alle Dateien beider Testprojekte, nicht Beispiele.
- **Grenzen, die Arbeit begrenzen** (gelernt): Messen und Rechnen in einer Funktion — `messen.py` und das Auswahlwerkzeug rechnen den Makespan mit derselben Funktion (`#173` importiert sie oder kopiert sie mit Test); Abnahme: `Soll(n)` gegen `Ist(n)` ≤ 20 % über alle Auswahlen des Fallbuchs.
- **Auftrag an die Umgebung** (Director, `AI-Team/factory.md`): Gate-Befehl der Akzeptanz und der Solution um `-- NUnit.NumberOfTestWorkers=<n>` ergänzen (Tag 3, Nacht 2); „Test-Worker“ in der Tabelle „Rechnerlast“ von „Standard“ auf 3 (Tag) setzen; den Last-Auslöser (Entscheidung 2) als Regel aufnehmen; Hinweis „Akzeptanz ≈ 36 min bei 3 Workern, vorher 87“ in den Absatz „Gate höchstens 30 Minuten“.
- Neue Abhängigkeit: keine (NUnit-Attribute, Python 3 Standardbibliothek).
- Nicht angefasst: kanbanD, Board, Demo, `kanbanE_Demo`, `main`.

## Pre-Mortem

Es ist ein Monat nach der Einführung. Es ging schief, weil …

1. **… Tests nur parallel rot wurden und niemand es einer Ursache zuordnete.** Früh-Indikator: ein roter Test, der einzeln grün ist, nach dem ersten vollen Lauf. Gegenmaßnahme: jeder solche Fall wird als Befund der Parallelität geführt (nicht „flaky“), an der Ursache behoben oder mit Grund nicht parallel gestellt; `messen.py` zeigt, welche Tests sich überlappten.
2. **… der Parameter nicht wirkte und das Gate wieder seriell lief, ohne dass es jemand merkte** (genau der Anlass dieser Karte). Früh-Indikator: Gleichzeitigkeit 1 trotz Aufruf. Gegenmaßnahme: Gleichzeitigkeit im Gate-Bericht, rot bei Abweichung.
3. **… ein neuer Test eine Umgebungsvariable, die Konsole oder den Arbeitsordner veränderte** und ein Fremdtest daran scheiterte. Früh-Indikator: `ParallelitaetTests` rot im Kern. Gegenmaßnahme: R7; die Ausnahmeliste wird im Review gelesen.
4. **… die Last des Tagbetriebs die Rollen des Directors verdrängte** (Swap voll, drei Browser). Früh-Indikator: Stationärlast > 6,0 im Bericht von `messen.py`; Rollen mit „Wartet auf Systemressourcen“. Gegenmaßnahme: Grad 2 im Tag (eine Zahl).
5. **… die Datenbank-Anlage zum Flaschenhals wurde** (2 CPUs des Containers, Anlage und Migration je Test). Früh-Indikator: `kontention` steigt mit `n`; Wanduhr verbessert sich von 3 auf 4 Worker nicht. Gegenmaßnahme: #171 vor dem Anheben des Grades.
6. **… die Port-Kollision trotz Bereichswechsel auftrat.** Früh-Indikator: Exit-Code 4 im Programmstart der Testumgebung. Gegenmaßnahme: Variante D als Nachbesserung.

## Offene Fragen (mit Empfehlung)

1. **Soll das Gate im Tagbetrieb mit 3 Workern laufen, obwohl die Stationärlast um 6,5–7 liegen kann?** (Frage an den **Director**, bei Dissens an den **Betreiber**.) Empfehlung: ja, mit dem Last-Auslöser (Grad 2, wenn die Messung des vollen Laufs über 6,0 oder 75 % CPU liegt); die CPU-Auslastung lag bei 47 %, und die Karte nennt 3 ausdrücklich.
2. **Wird `Children` an den drei größten Klassen gleich mit eingeführt?** (Frage an den **entwickler**.) Empfehlung: nein, erst messen; Auslöser steht in Entscheidung 1.
3. **Zählt die Karte die 45 Minuten für Akzeptanz allein oder für das Gate?** (Frage an den **Director**.) Empfehlung: Akzeptanz allein; das Gate (≤ 30 Minuten) erreicht erst #173 zusammen mit dieser Karte.
4. **Reicht die Portvergabe aus 20000–29999?** (Frage an den **entwickler**.) Empfehlung: ja; die Messung entscheidet über Variante D.
5. **Soll `kontention` je Betrieb (Tag/Nacht) statt je Worker-Zahl geführt werden?** (Frage an den **planer**/#173.) Empfehlung: je Worker-Zahl; Betriebe sind Zeiten, der Grad ist die Ursache.

## Quellen / Bezüge

- Karte #170 samt Beschreibung, ADR-0026 (Entscheidungen 4, 6, 7; Kontext 87 min), ADR-0009, A00007, A00009, A00010, A00014, A00067–A00069, X00008; `AI-Team/factory.md` („Umgebung“, „Rechnerlast“); Skill `test-pyramide`.
- Quelltext: `KanbanE.AcceptanceTests/Testumgebung/{FreierPort,Testport,Programmpfad,Programmprozess,Testkonfiguration,Testdatenbank}.cs`, `Testsprache/{Geruest,Testinstanz}.cs`, `Treiber/{BrowserTreiber,Browserpfad}.cs`, `Testfaelle/Auslieferung/ProgrammquelleTests.cs`; `KanbanE.BL.IntegrationTests/Zertifikate/ZertifikatsablageTests.cs`, `Protokoll/{ProtokollaufbauTests,ProtokollordnerTests}.cs`; `KanbanE.BL.Tests/Architektur/{ArchitekturTests,Quelltext}.cs`.
- TRX des Gate-Laufs von #51 (`scratchpad/entw1-51/gate`); Proben `scratchpad/arch-170/res/{A3,A3b,I3,I3b,O0,O3}`.
- NUnit-Verhalten (nicht parallele Klassen laufen nach dem parallelen Teil, Parameter `NUnit.NumberOfTestWorkers` aus dem Aufruf) ist an NUnit 4.3.2 mit Adapter 5.0.0 belegt, nicht für andere Versionen.
