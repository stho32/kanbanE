---
id: R00019
status: Neu
datum: 2026-11-30
---

# R00019: Akzeptanztests parallel ausführen — Testklassen statt seriell

## Beschreibung

Integrations- und Akzeptanztests laufen klassenweise gleichzeitig statt nacheinander. Die Zahl der Worker wählt der Aufruf (Tag 3, Nacht 2, ohne Angabe 2). Ein Messwerkzeug belegt je Lauf Wanduhr, Gleichzeitigkeit und Rechnerlast, und ein Wächter im Kern des Gates hält neue Testklassen parallel-sicher. Das Auswahlwerkzeug des Gates (R00018) schätzt die Wanduhr einer Auswahl je Worker-Zahl. Danach endet die Akzeptanz nach höchstens 45 Minuten statt nach 87.

Zahlt ein auf: [Vision](R00000-vision.md) — Leitplanke 10 (ATDD mit eigenem Akzeptanztest-Projekt, jeder Test gegen das echte Programm auf eigener Test-Datenbank). Die Anforderung ist Entwicklungs-Infrastruktur und zahlt auf keinen Zielbild-Punkt ein. Sie hält die Leitplanke bezahlbar und nutzt deren Isolation je Test (eigene Datenbank, eigenes Programm, eigener Browser) für Parallelität. Auftrag des Betreibers (2026-11-30) zur Frage, warum die Akzeptanztests so lange dauern: „1, 2 und 3“, darunter die Testklassen parallel.

Begriffe, die das Glossar nicht führt (Offene Fragen):
- **Worker**: ein Ausführungsstrang von NUnit, der je eine Testklasse fährt.
- **Grad**: die Zahl der Worker eines Laufs.
- **Gleichzeitigkeit**: die größte Zahl von Tests, deren Laufzeiten sich in der TRX überdecken. Ende gleich Anfang zählt nicht.
- **Überschneidung** einer Klasse: die Zahl der Paare aus eigenem und fremdem Test mit gemeinsamer Laufzeit.
- **Makespan nach LPT**: die Wanduhr, wenn die Klassen von der längsten an jeweils dem am wenigsten belegten Worker zugeteilt werden.
- **Kontention**: gemessene Wanduhr ÷ Makespan nach LPT der Klassendauern desselben Laufs, die danach gespeichert werden, je Testprojekt und Worker-Zahl.
- **Stationärwert**: der Median der 1-Minuten-Werte von `loadavg` zwischen 20 % und 80 % der Zeitspanne der Lastdatei.
- **Grundlast**: die erste Probe der Lastdatei.

## User Stories

### US-1

**Der Director fährt die volle Akzeptanz in einer Dreiviertelstunde und sieht, dass sie parallel lief**

Als Director der Software-Factory, der am Tag das volle Gate einer Karte fährt, möchte ich, dass die Akzeptanztests mit 3 Workern laufen und der Messbericht die Gleichzeitigkeit zeigt. So zieht die Karte nach höchstens 45 Minuten Akzeptanz weiter, und ein still serieller Lauf fällt sofort auf.

**Szenario: Tagbetrieb**
- **Gegeben** der Stand der Karte und eine Grundlast von höchstens 2,0
- **Wenn** der Director `dotnet test Source/KanbanE.AcceptanceTests --logger trx … -- NUnit.NumberOfTestWorkers=3` neben `lastprobe.sh` fährt und danach `messen.py --trx <ordner> --last <datei> --vorher <TRX #51> --grad 3`
- **Dann** endet `messen.py` mit Ausgang 0 und nennt für `KanbanE.AcceptanceTests` die Gleichzeitigkeit 3, eine Wanduhr von höchstens 45 min gegen vorher 85,8 min (5 145 s) und den Stationärwert der Last

**Szenario: der Parameter wirkt nicht**
- **Gegeben** eine Kopie des Standes, in der `[assembly: Parallelizable(ParallelScope.Fixtures)]` im Akzeptanzprojekt fehlt (so wie heute auf `main`)
- **Wenn** der Director fünf API-Klassen der Akzeptanz mit `-- NUnit.NumberOfTestWorkers=3` fährt und `messen.py --grad 3` aufruft
- **Dann** endet `messen.py` mit Ausgang 1 und der Meldung „Gleichzeitigkeit 1 bei Grad 3“

### US-2

**Der Director senkt den Grad ohne Code, wenn der Rechner zu voll ist**

Als Director, der den Rechner mit dem Betreiber und den Rollen der Factory teilt, möchte ich den Grad je Aufruf wählen und aus der Messung erfahren, wann der Tag mit 2 Workern laufen muss. So bleibt die Rechnerlast bei höchstens 6,0, ohne dass jemand Code ändert.

**Szenario: Nachtbetrieb ohne Angabe**
- **Gegeben** der Stand der Karte
- **Wenn** der Director fünf API-Klassen der Akzeptanz ohne `NUnit.NumberOfTestWorkers` fährt
- **Dann** nennt `messen.py` für diesen Lauf die Gleichzeitigkeit 2

**Szenario: Last über der Grenze**
- **Gegeben** eine Lastdatei, deren Stationärwert 6,1 bei einem CPU-Mittel von 74 % ist
- **Wenn** der Director `messen.py --trx <ordner> --last <datei>` aufruft
- **Dann** nennt der Bericht „Grad-Empfehlung: 2 (Stationärwert 6,1 > 6,0)“, und der Ausgang bleibt 0

### US-3

**Der entwickler erfährt vor dem ersten parallelen Lauf, dass seine neue Testklasse den Prozess verändert**

Als entwickler der Factory, der eine neue Akzeptanzklasse schreibt, die eine Umgebungsvariable setzt, möchte ich, dass der Kern des Gates rot wird, solange die Klasse nicht von der Parallelität ausgenommen ist. Sonst scheitern fremde Tests zufällig, während sie mitläuft.

**Szenario: prozessweiter Aufruf ohne Ausschluss**
- **Gegeben** eine neue Datei `Testfaelle/Auslieferung/StartpfadTests.cs` mit `Environment.SetEnvironmentVariable("KANBANE_PROGRAMM", …)` und ohne `[NonParallelizable]`
- **Wenn** der entwickler `dotnet test Source/KanbanE.BL.Tests` fährt
- **Dann** ist `ParallelitaetTests` rot und nennt die Datei und die Regel R7c
- **Und** mit `[NonParallelizable]` und einem Satz Grund an der Klasse ist er grün

### US-4

**Der Director bekommt eine Gate-Schätzung, die zum Grad passt**

Als Director, der das Gate nach Diff (R00018) mit 3 Workern fährt, möchte ich, dass das Auswahlwerkzeug die Wanduhr für 3 Worker schätzt. Sonst stellt es Klassen zurück, die in die 30 Minuten passen würden.

**Szenario: drei Worker**
- **Gegeben** Laufzeitdaten mit `kontention` 1,12 für die Akzeptanz bei 3 Workern und ein Diff, der vier Akzeptanzklassen mit 600, 500, 400 und 300 s auf Rang 0 bringt
- **Wenn** der Director `waehle --basis <rev> --ausgabe <ordner> --worker 3` fährt
- **Dann** nennt `auswahl.md` für die Akzeptanz das Soll 784 s (Makespan 700 s × 1,12) statt 1 800 s

## Funktionale Anforderungen

- `KanbanE.AcceptanceTests` und `KanbanE.BL.IntegrationTests` tragen `[assembly: Parallelizable(ParallelScope.Fixtures)]` und `[assembly: LevelOfParallelism(2)]`. `KanbanE.BL.Tests` bleibt seriell (ADR-0027, Entscheidungen 1 und 2).
- Der Grad kommt aus dem Aufruf `-- NUnit.NumberOfTestWorkers=<n>`. Ohne Angabe gilt 2, nie die Zahl der Kerne.
- Tests, die den ganzen Prozess verändern (Umgebungsvariable, `umask`, Konsole, `SelfLog`, Arbeitsordner), tragen `[NonParallelizable]` mit einem Satz Grund. Ihre Summe bleibt bei höchstens 5 % der Summe des Projekts.
- Der Port eines Akzeptanztests kommt aus 20000–29999, nie aus dem kurzlebigen Bereich nach `/proc/sys/net/ipv4/ip_local_port_range`. Er wird per bind geprüft und im Prozess reserviert, bis die Testinstanz endet. Überlappt der kurzlebige Bereich den eigenen, bricht die Vergabe mit einer Meldung ab.
- Architekturtest R7 (`ParallelitaetTests`) prüft alle Dateien beider parallelen Testprojekte. R7a verlangt die Assembly-Attribute, R7b verbietet veränderlichen statischen Zustand, R7c lässt prozessweite Aufrufe nur in Dateien mit `[NonParallelizable]` oder aus der Ausnahmeliste im Test (mit Grund) zu.
- `Werkzeuge/Testlauf/messen.py` (Python 3, nur Standardbibliothek) liest TRX und Lastdatei. Je Testprojekt berichtet es Wanduhr, Summe, Gleichzeitigkeit, Überschneidungen je Klasse, Ergebnisse, nicht bestandene Tests und die Reihenfolge der Klassen. Zur Last nennt es Grundlast, Maximum, 95. Perzentil, Stationärwert, CPU-Mittel und die Grad-Empfehlung. Mit `--vorher` vergleicht es mit einem Ausgangslauf.
- Ausgänge von `messen.py`:
  - 0: Normalfall.
  - 1: `--grad` größer als 1, mindestens zwei Klassen gelaufen und Gleichzeitigkeit 1 (der Parameter wirkt nicht). Eine Gleichzeitigkeit zwischen 2 und dem Grad ist nur ein Hinweis.
  - 2: Aufruffehler, leerer TRX-Ordner oder fehlende Datei.
- `lastprobe.sh <datei> <pid>` schreibt alle 5 s Zeit, den 1-Minuten-Wert von `/proc/loadavg` und die CPU-Zähler aus `/proc/stat`. Es endet, wenn der Prozess endet.
- Grad-Empfehlung 2 gibt `messen.py` genau dann, wenn der Stationärwert über 6,0 oder das CPU-Mittel im selben Fenster über 75 % liegt (Director 2026-11-30). Liegen weniger als 3 Proben im Fenster, heißt es „Last nicht auswertbar“. Bei einer Grundlast über 2,0 kommt der Hinweis „Grundlast über 2,0“. Last ist Beobachtung, nie Ausgang 1.
- Das Auswahlwerkzeug (`Werkzeuge/Testauswahl/`, R00018) bekommt `--worker <n>` (Vorgabe 2). Es schätzt je Testprojekt `kontention(n) × Makespan_LPT(Klassendauern, n)` und kappt danach. Fehlt `n`, nimmt es den Wert des nächstkleineren `n` und markiert „geschätzt“. Fehlt das Projekt ganz, gilt 1,0, ebenfalls „geschätzt“ (ADR-0027, Entscheidung 6).
- `lernen --worker <n>` schreibt `kontention` je Testprojekt und Worker-Zahl. Es rechnet gegen die Klassendauern desselben Laufs und schreibt genau diese Dauern; so passen gespeicherte Dauern und Kontention zusammen. Ein bisheriger `faktor` wird `kontention` für `n = 1`.

## Nicht-funktionale Anforderungen

- Performance:
  - Die Akzeptanz allein endet mit 3 Workern nach höchstens 45 Minuten Wanduhr (vorher 87; Director 2026-11-30: „die 45 min gelten für die Akzeptanz allein“). Die Integration endet nach höchstens 6 Minuten (vorher 13–15).
  - Beides ist eine Probe am vollen Lauf, kein Dauertest. Wanduhr unter Last ist Beobachtung (gemeinsames Gelerntes „Grenzen, die Arbeit begrenzen“).
  - Die 45 Minuten liegen 23 % über dem Modell von ADR-0027 (36,5 Minuten). Den Wert setzt der Betreiber als Ziel; er ist keine Testgrenze aus einem Messwert.
- Rechnerlast: Im Tagbetrieb gilt höchstens 6,0 (`AI-Team/factory.md`, „Rechnerlast“). Überschreitet der volle Lauf das, läuft der Tag mit 2 Workern (Last-Auslöser, Director 2026-11-30).
- Wiederholbarkeit: Gleiche TRX und gleiche Lastdatei ergeben denselben Bericht von `messen.py`. Gleiche TRX ergibt dieselben Bytes in `laufzeiten.json`.
- Sicherheit: keine neue Abhängigkeit (NUnit-Attribute, Python-Standardbibliothek). Die Werkzeuge starten keinen Dienst. Die Ports 46767 und 46780 liegen außerhalb des Bereichs.

## Akzeptanzkriterien

In Klammern die vorgeschlagene Testebene; die endgültige nennt der entwickler im Bericht. Einen Interactor in `KanbanE.BL` gibt es nicht: Das ist Test-Infrastruktur ohne Fachlogik. Die Kriterien laufen deshalb auf diesen Ebenen:
- als Architekturtest im Kern;
- als Integrationstest der Testumgebung gegen echte Sockets;
- als `unittest` der Werkzeuge mit TRX- und Lastvorlagen;
- als Probe des entwicklers am echten Lauf.

E2E entfällt.

### Messen

- [ ] **Lauf aus der TRX auswerten** (Einheit, TRX-Vorlage)
  - Gegeben eine TRX-Vorlage mit den Tests A1 0–100 s und A2 100–160 s (Klasse A), B1 10–90 s, C1 20–150 s und D1 160–162 s.
  - Wenn `messen.py` sie liest, dann ergibt sich:
    - Wanduhr 162 s, Summe 372 s, Gleichzeitigkeit 3;
    - Überschneidungen A 3, B 2, C 3, D 0, weil Ende gleich Anfang nicht zählt.
  - Positivkontrolle ist die Probe-TRX aus ADR-0027 (Gleichzeitigkeit 3, Wanduhr 162 s).
  - Ausgänge:
    - `--grad 3` mit dieser Vorlage → 0;
    - eine Vorlage mit denselben Klassen nacheinander und `--grad 3` → 1, „Gleichzeitigkeit 1 bei Grad 3“;
    - nur Klasse A mit `--grad 3` → 0 mit Hinweis;
    - leerer Ordner → 2 mit dem Pfad.
  - Mutante „Ende gleich Anfang zählt“ → rot (D bekäme 1).
- [ ] **Lastdatei auswerten** (Einheit, Lastvorlage)
  - Gegeben eine Lastdatei mit 11 Proben im Abstand von 10 s: 2,0 · 3,0 · 5,0 · 5,8 · 6,0 · 6,2 · 5,9 · 6,1 · 6,0 · 4,0 · 2,5, CPU-Mittel im Fenster 74 %.
  - Wenn `messen.py --last` sie auswertet, dann:
    - Grundlast 2,0, Maximum 6,2;
    - Stationärwert 6,0 (Median der 7 Proben zwischen 20 und 80 s: 5,0 5,8 5,9 6,0 6,0 6,1 6,2);
    - keine Grad-Empfehlung.
  - Grenzen und Varianten:
    - alle Werte im Fenster um 0,1 höher → Stationärwert 6,1, Grad-Empfehlung 2;
    - CPU-Mittel 75 % → keine Empfehlung, 76 % → 2;
    - eine Lastdatei mit 3 Proben über 10 s → „Last nicht auswertbar“, keine Empfehlung;
    - erste Probe 2,5 → Hinweis „Grundlast über 2,0“;
    - in jedem Fall Ausgang 0.

### Grad

- [ ] **Grad am echten Lauf** (Integration, Probe mit `messen.py`)
  - Gegeben der Stand der Karte und fünf API-Klassen der Akzeptanz.
  - Wenn sie ohne Angabe, mit `-- NUnit.NumberOfTestWorkers=3` und mit `=1` laufen, dann nennt `messen.py` die Gleichzeitigkeit 2, 3 bzw. 1, und alle Tests sind bestanden.
  - Heute auf `main` ist sie in allen drei Fällen 1 (kein `[Parallelizable]` im Quelltext).

### Wächter

- [ ] **Wächter R7** (Einheit, Architekturtest `ParallelitaetTests` im Kern)
  - Gegeben der echte Baum, wenn `KanbanE.BL.Tests` läuft, dann ist R7 grün. Geprüft werden alle Dateien beider parallelen Testprojekte, nicht Beispiele.
  - Jeder dieser Mutanten macht R7 rot und nennt Datei und Regel:
    - `[assembly: Parallelizable]` aus einem Projekt gelöscht (R7a);
    - `LevelOfParallelism` gelöscht (R7a);
    - `static readonly List<string>` in einer Testklasse (R7b);
    - `[NonParallelizable]` an `ProgrammquelleTests` entfernt (R7c);
    - `[NonParallelizable]` an `ProtokollaufbauTests` entfernt (R7c);
    - eine neue Klasse mit `Environment.SetEnvironmentVariable` ohne Ausschluss (R7c).
  - Heute rot: Es gibt weder die Attribute noch den Test.

### Portvergabe

- [ ] **Port aus eigenem Bereich vergeben** (Integration, Testumgebung gegen echte Sockets)
  - Gegeben der kurzlebige Bereich 32768–60999.
  - Wenn 1 000 Vergaben aus 16 Threads ohne Freigabe laufen, dann sind alle 1 000 Ports verschieden und liegen in 20000–29999.
  - Gegeben die Kandidatenfolge 25000, 25001 und ein fremder Listener auf 25000 → die Vergabe liefert 25001.
  - Ein freigegebener Port ist wieder vergebbar.
  - Gegeben der kurzlebige Bereich 10000–60999 → die Vergabe bricht ab, und die Meldung nennt beide Bereiche.
  - Mutanten, je rot: „Bereich 32768–60999“ und „ohne Reservierung“.

### Schätzung im Auswahlwerkzeug

- [ ] **Schätzung mit Makespan und Kontention** (Einheit, im Werkzeug von R00018)
  - Gegeben die Akzeptanzklassen 600, 500, 400 und 300 s und `kontention` Akzeptanz {„1“: 1,0, „3“: 1,12}:
    - `--worker 3` → Makespan 700 s (600 | 500 | 400 + 300), Soll 784 s;
    - `--worker 1` → Soll 1 800 s (Summe, wie R00018);
    - `--worker 2` → Wert für 1, Makespan 900 s, Soll 900 s, markiert „geschätzt“;
    - `--worker 4` → 1,12 × 600 = 672 s, „geschätzt“;
    - ohne `--worker` gilt 2;
    - `--worker 0` → Ausgang 2.
  - Kappung, gegeben Muss-Menge 600 und 500 s, Rang 2 mit 300, 400 und 1 500 s, Budget 1 800 s, Aufschlag 180 s:
    - `--worker 3` wählt 300 und 400 und stellt 1 500 s zurück (Makespan 1 500 × 1,12 = 1 680 > 1 620). Ausgang 10, Soll 784 + 180 = 964 s = 16,1 min.
    - `--worker 1` stellt 400 und 1 500 s zurück (1 800 > 1 620). Soll 1 400 + 180 = 1 580 s = 26,3 min.
  - Das Fallbuch von R00018 bleibt mit `--worker 1` unverändert grün.
  - Mutante „Summe statt Makespan bei n > 1“ → rot.
- [ ] **`lernen` schreibt Kontention** (Einheit)
  - Gegeben gespeicherte Dauern 600, 500, 400 und 300 s und eine TRX eines Laufs mit `--worker 3`: Akzeptanz-Wanduhr 784 s, Klassendauern 660, 550, 440 und 330 s.
  - Wenn `lernen --trx <ordner> --worker 3` läuft, dann:
    - `kontention` Akzeptanz „3“ ist 784 ÷ 770 = 1,018 (Makespan der Dauern des Laufs; die gespeicherten Dauern vorher gehen nicht ein);
    - die Schätzung für diese Klassen mit 3 Workern ergibt danach wieder 784 s;
    - „1“ bleibt unverändert, die Dauern sind danach 660 bis 330 s;
    - ein zweiter Lauf mit derselben TRX ändert kein Byte;
    - eine Datei mit `faktoren` {Akzeptanz: 1,03} wird gelesen und als `kontention` Akzeptanz „1“ = 1,03 geschrieben.
  - Mutante „Summe statt Makespan“ → rot (0,44).

### Voller Lauf

- [ ] **Voller paralleler Lauf** (Probe des entwicklers, kein Dauertest)
  - Gegeben der Stand der Karte und eine Grundlast von höchstens 2,0.
  - Wenn der entwickler das volle Gate mit `-- NUnit.NumberOfTestWorkers=3`, `lastprobe.sh` und `messen.py --vorher <TRX #51> --grad 3` fährt, dann:
    - sind alle Tests bestanden. Ein Test aus #168 zählt nicht als neuer Befund, wird aber einzeln nachgefahren und genannt.
    - endet die Akzeptanz nach höchstens 45 min (vorher 5 145 s) und die Integration nach höchstens 6 min (vorher 792 s);
    - ist die Gleichzeitigkeit je parallelem Projekt 3;
    - überschneiden sich `ProgrammquelleTests`, `ProtokollaufbauTests` und die `umask`-Methode mit 0 fremden Tests, und ihre Summe liegt bei höchstens 5 % der Projektsumme;
    - endet kein Programmstart der Testumgebung mit Exit-Code 4;
    - stehen Stationärwert, CPU-Mittel und Grad-Empfehlung im Bericht.
  - Jeder Test, der nur parallel rot wird, ist ein Befund der Parallelität. Er wird an der Ursache behoben oder mit Grund ausgenommen, nicht „flaky“ genannt.
  - Über 45 min oder Exit-Code 4: Die Nachbesserungen nach ADR-0027 (`Children`, Neustart) entscheidet der entwickler, bevor die Karte weiterzieht.
- [ ] **Gezielte Wiederholung und Nachrechnung** (Probe des entwicklers)
  - Gegeben die verdächtigen Klassen. Dazu gehört mindestens:
    - jede Klasse mit einem im vollen Lauf roten Test;
    - die zeitempfindlichen `BoardAnsehenTests` und `AufgabeAnlegenProtokollTests` (Akzeptanz) sowie `AufgabeAnlegenTests` und `AnmeldungMitBremseTests` (Integration);
    - die portabhängigen `GeruestProgrammStartenTests` und `NurHttpsTests`.
  - Wenn sie dreimal mit 3 Workern laufen (Akzeptanz und Integration gleichzeitig gestartet), dann sind alle drei Läufe grün.
  - Nach `lernen --worker 3` aus dem vollen Lauf liegt die Schätzfunktion des Auswahlwerkzeugs für genau diese Klassen je Lauf und Projekt höchstens 20 % neben der Testlaufzeit aus `messen.py`.
  - Die Zahlen stehen im Bericht.

## Betroffene Verzeichnisstruktur

- `Source/KanbanE.AcceptanceTests/GlobalUsings.cs` und `Source/KanbanE.BL.IntegrationTests/GlobalUsings.cs`: Assembly-Attribute.
- `Source/KanbanE.AcceptanceTests/Testumgebung/`: Portvergabe (`FreierPort`) und ihre Tests im Themenordner der Testumgebung.
- `Source/KanbanE.AcceptanceTests/Treiber/Browserpfad.cs`: Variable einmal vor dem ersten Test.
- `Source/KanbanE.BL.IntegrationTests/Protokoll/ProtokollaufbauTests.cs`, `Zertifikate/ZertifikatsablageTests.cs`, `Source/KanbanE.AcceptanceTests/Testfaelle/Auslieferung/ProgrammquelleTests.cs`: Ausschluss und Grund.
- `Source/KanbanE.BL.Tests/Architektur/ParallelitaetTests.cs`: Wächter R7 neben R1–R6.
- `Werkzeuge/Testlauf/` im Wurzelordner: `messen.py`, `lastprobe.sh`, `tests/` mit TRX- und Lastvorlagen.
- `Werkzeuge/Testauswahl/` (aus R00018): Schätzung, Kappung, `lernen`, `laufzeiten.json`.
- `AI-Team/factory.md` (Gate-Befehl, Tabelle „Rechnerlast“) ändert der Director, nicht diese Anforderung.

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (B0253–B0266). Welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler.

1. **Messen** (zuerst, damit jeder weitere Schritt belegbar ist)
   - 1.1 Lauf aus der TRX auswerten, Test zuerst mit Vorlage und Probe-TRX (B0253)
   - 1.2 Lastdatei auswerten (B0254)
   - 1.3 `lastprobe.sh` (B0255)
   - 1.4 Befehl `messen.py` mit Ausgängen 0/1/2 (B0256)
2. **Wächter**, rot vor dem Einschalten
   - 2.1 R7a und R7b (B0257)
   - 2.2 R7c mit Ausnahmeliste (B0258)
3. **Prozessweites einhegen**: `ProtokollaufbauTests`, Gründe, `Browserpfad` (B0259)
4. **Portvergabe**
   - 4.1 Vergabe aus 20000–29999 mit Reservierung (B0260)
   - 4.2 Anlegen und Freigeben in jeder Testinstanz (B0261)
5. **Parallelität einschalten**: Assembly-Attribute, Probe des Grads (B0262)
6. **Schätzung im Auswahlwerkzeug**
   - 6.1 Makespan × Kontention, `--worker`, Kappung (B0263)
   - 6.2 `lernen` schreibt Kontention (B0264)
7. **Voller paralleler Lauf**: Befunde der Parallelität an der Ursache (B0265)
8. **Gezielte Wiederholung** der verdächtigen Klassen, Nachrechnung der Schätzung (B0266)

Kein Artboard: D0019 hat keinen Bildschirm.

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

Die Entscheidungen und ihre Varianten stehen in [ADR-0027](../Dokumentation/ADRs/0027-testklassen-parallel-ausfuehren-fixtures-ebene-grad-per-aufruf-ressourcenregeln-portvergabe-ausserhalb-des-kurzlebigen-bereichs-und-waechter-r7.md). Die Bausteine sind:
- [A00070 Testparallelität](../Dokumentation/Architektur/A00070-testparallelitaet.md)
- [A00071 Parallelitätswächter](../Dokumentation/Architektur/A00071-parallelitaetswaechter.md)
- [A00072 Laufmessung](../Dokumentation/Architektur/A00072-laufmessung.md)
- [A00073 Portvergabe](../Dokumentation/Architektur/A00073-portvergabe.md)
- [A00069 Laufzeitdaten](../Dokumentation/Architektur/A00069-laufzeitdaten.md)

Der Aspekt ist [X00009](../Dokumentation/Architektur/Aspekte/X00009-parallele-testausfuehrung.md).

**Wichtige Einstiegsstellen:**
- der Gate-Aufruf `dotnet test … -- NUnit.NumberOfTestWorkers=<n>`;
- `messen.py` nach dem Lauf;
- `waehle --worker <n>` und `lernen --worker <n>` im Auswahlwerkzeug;
- `FreierPort` in der Testumgebung;
- `ParallelitaetTests` im Kern.

Bausteine nach Art:
- TRX-Auswertung (Operation, pur nach dem Lesen): TRX → Testläufe mit Anfang, Ende, Klasse, Ergebnis → Kennzahlen je Projekt.
- Lastauswertung (Operation, pur): Lastproben → Grundlast, Stationärwert, CPU-Mittel, Grad-Empfehlung.
- Makespan nach LPT (Operation, pur): Klassendauern + Worker-Zahl → Sekunden. Dieselbe Funktion nutzen `messen.py` und das Auswahlwerkzeug, als Import oder als Kopie mit Test.
- Befehl `messen.py` (Integration, dünn).
- Portvergabe (Operation, Ressource Sockets): Bereich + kurzlebiger Bereich + Kandidatenfolge → reservierter Port; Freigabe. Die Kandidatenfolge ist einspeisbar, damit der Test deterministisch ist.
- Wächter R7 (Operation über die `Quelltext`-Hilfe): Dateien → Verstöße mit Datei und Regel.
- Die Datensätze dazwischen sind unveränderlich; Namen entscheidet der entwickler.

### Änderungen an bestehenden Klassen

- `FreierPort.Ermittle()`: Vergabe aus dem eigenen Bereich mit Reservierung. Dazu kommt eine Freigabe. `IstErreichbar` bleibt.
- Aufrufer von `FreierPort.Ermittle()` (heute 25 Stellen, u. a. `Geruest`, `NurHttps`): Freigabe, wenn die Testinstanz endet.
- `Browserpfad.StelleSicher`: Die Variable wird einmal in einem `[ModuleInitializer]` gesetzt.
- `ProtokollaufbauTests`: `[NonParallelizable]` mit Grund. `ProgrammquelleTests` und `ZertifikatsablageTests` (`umask`-Methode): Grund ergänzt.
- `GlobalUsings.cs` beider parallelen Projekte: Assembly-Attribute.
- `Werkzeuge/Testauswahl/` (R00018):
  - `kappen` schätzt nach Makespan und Kontention.
  - Das Lesen der Laufzeitdaten nimmt `kontention` und den Altbestand `faktoren`.
  - `lernen` und `waehle` bekommen `--worker`.

## Tests

Nach dem Skill `test-pyramide`, mit der Ausnahme aus ADR-0026/0027: Die Regel „Interactor je Interaction“ greift nicht, weil es keine Fachlogik gibt.

**Kandidaten für Unit Tests (pure Logik nach IOSP):** TRX-Auswertung, Lastauswertung, Makespan nach LPT, Schätzung und Kappung, `lernen` — `unittest` mit Vorlagen, ohne Netz. Dazu der Architekturtest R7.
**Integration:** Portvergabe gegen echte Sockets in der Testumgebung; der Grad am echten Lauf mit fünf API-Klassen.
**E2E:** keine. Der volle Lauf und die gezielte Wiederholung sind Proben des entwicklers (B0265, B0266), kein Dauertest.

`python3 -m unittest discover -s Werkzeuge/Testlauf/tests` gehört zum Kern des Gates wie die Tests von `Werkzeuge/Testauswahl/`.

## Abhängigkeiten

- Abhängig von: I0173 Gate höchstens 30 Minuten (R00018, Status `rot`). Das Werkzeug `Werkzeuge/Testauswahl/` liegt auf `karte/173` und kommt vor dieser Karte auf `main`. Dazu die TRX des Gates #51 als Ausgangswert und die Proben-TRX aus ADR-0027 (Ablage des architekt, `gemeinsam/scratchpad/arch-170/`).
- Blockiert: keine Interaction über `Braucht`. #171 (Vorlagen-Datenbank) senkt danach Last und Kontention, ein Grad über 3 wird erst nach #171 gemessen. #172 (Browser-Varianten ausdünnen) senkt die Klassendauern.

## Offene Fragen

- **Zwei volle Gates oder eines plus gezielte Wiederholung** (Director): Die Karte nennt zwei aufeinanderfolgende grüne volle Gates. Empfehlung: ein voller Lauf im Worktree und dreimal die verdächtigen Klassen (Kriterien „Voller Lauf“). Begründung in den Notizen. Vorläufig gilt die Empfehlung.
- **Merge-Gate von #170 voll** (Director): Nach R00018 fährt das Gate auf `main` eine Auswahl. Empfehlung: für diese Karte ohne Kappung über alle Klassen, weil es der zweite volle Lauf ist und die Änderung die Testumgebung jeder Klasse betrifft.
- **45 Minuten bei Grad 2** (Director, bei Dissens Betreiber): Greift der Last-Auslöser, läuft der Tag mit 2 Workern. Das Modell ergibt dann 48–52 Minuten, mit `Children` 48. Empfehlung: Das Kriterium misst 3 Worker; den Tagesgrad setzt der Director als Betriebsregel, #171 senkt Last und Wanduhr danach.
- **Gleichzeitigkeit unter dem Grad** (architekt): A00072 nennt Ausgang 1, sobald die Gleichzeitigkeit unter `--grad` liegt. Eine Auswahl aus zwei Klassen erreicht bei Grad 3 aber nie 3. Empfehlung: rot nur bei Gleichzeitigkeit 1 mit mindestens zwei gelaufenen Klassen, sonst Hinweis. Vorläufig gilt die Empfehlung; A00072 berichtigt der architekt.
- **Stationärwert** (architekt): ADR-0027 nennt ihn ohne Rechenregel. Empfehlung: Median zwischen 20 % und 80 % der Zeitspanne, CPU-Mittel im selben Fenster. Vorläufig gilt die Empfehlung.
- **Kontention aus einem parallelen Lauf** (architekt): ADR-0027 rechnet gegen seriell gemessene Dauern; nach dieser Karte laufen alle Gates parallel. Empfehlung war, gegen die Dauern vor dem Überschreiben zu rechnen; das zählte die Kontention doppelt (Code-Review, Nacharbeit 1). Es gilt: gegen die Dauern des Laufs rechnen und genau diese Dauern speichern.
- **Begriffe** (fachspezialist): „Worker“, „Grad“, „Gleichzeitigkeit“, „Kontention“, „Stationärwert“ fehlen im Glossar, das nur Produktbegriffe führt. Empfehlung: Die Erklärung bleibt in dieser Anforderung.

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- Director, in `AI-Team/factory.md` (ADR-0027, „Konsequenzen“):
  - Gate-Befehle der Akzeptanz und der Solution um `-- NUnit.NumberOfTestWorkers=<n>` ergänzen (Tag 3, Nacht 2) und `--worker` an `waehle` und `lernen`.
  - In der Tabelle „Rechnerlast“ die Test-Worker im Tag auf 3 setzen.
  - Den Last-Auslöser (Grad 2 bei Stationärwert > 6,0 oder CPU > 75 %) als Regel aufnehmen und `lastprobe.sh`/`messen.py` ins Gate nehmen.
- Director: das Merge-Gate dieser Karte auf `main` ohne Kappung über alle Klassen fahren (Offene Fragen).

## Warum löst diese Anforderung das Problem? (Pflicht)

Die Akzeptanz dauert 87 Minuten, weil NUnit ohne `[Parallelizable]` jede Klasse nacheinander fährt. `NumberOfTestWorkers=2` wirkt deshalb still nicht, obwohl jeder Test schon eigene Datenbank, eigenes Programm und eigenen Browser hat. Schaltet man die Parallelität auf Klassenebene ein, laufen 3 Klassen gleichzeitig, und die Wanduhr fällt nach Modell und Probe auf rund 36 Minuten (Beschleunigung 2,6 in der Probe).

Drei Dinge machen den Gewinn haltbar:
- Was den ganzen Prozess verändert, läuft danach allein, und R7 hält neue Klassen davon ab, es unbemerkt zu tun.
- Der Port kommt aus einem Bereich, den ausgehende Verbindungen nicht benutzen. So wird der Portwettlauf aus #168 mit drei Workern nicht dreimal häufiger.
- `messen.py` macht die Gleichzeitigkeit zur Zahl im Bericht. Ein Lauf, der wieder seriell wird, fällt am ersten Gate auf und nicht erst nach Wochen wie heute.

Die Schätzung je Worker-Zahl gehört dazu. Ohne sie hielte das Gate aus R00018 eine parallele Auswahl für dreimal so teuer und stellte Klassen zurück, die in die 30 Minuten passen.

## Missing-Docs

- Das Verhalten von NUnit 4.3.2 mit Adapter 5.0.0 ist an Proben belegt, nicht für andere Versionen (ADR-0027, Quellen): Nicht parallele Klassen laufen nach dem parallelen Teil, `NumberOfTestWorkers` aus dem Aufruf überschreibt `LevelOfParallelism`.
- Ob die TRX von VSTest 18 Anfang und Ende je Test in Ortszeit oder UTC schreibt, ist nicht dokumentiert. Die Auswertung rechnet nur mit Differenzen.

## Notizen

**Verworfene Alternativen** (Umfang; die technischen Varianten stehen in ADR-0027):
- **Zwei volle Gates im Worktree als Kriterium** (Kartentext): verworfen zugunsten eines vollen Laufs und dreier gezielter Wiederholungen der verdächtigen Klassen.
  - Ein voller Lauf kostet rund 40 Minuten. Die verdächtige Auswahl kostet rund 6 Minuten je Lauf (Makespan nach LPT der Klassendauern auf 3 Workern: `BoardAnsehenTests` 325 s × 1,12).
  - Eine Wackelei mit 1 Rot in 4 Läufen (#168) sieht ein zweiter voller Lauf mit 25 %, drei gezielte Läufe mit 58 % (1 − 0,75³). Das gilt genau an den Klassen, die Zeit, Last oder Port abhängig machen.
  - Den zweiten vollen Lauf über alle Klassen liefert das Merge-Gate auf `main` ohnehin.
- **Zwei Slices**, „Parallel ausführen“ und „Schätzung je Worker-Zahl“: verworfen. Die Parallelität allein ließe das Gate von R00018 eine parallele Auswahl rund dreimal zu teuer schätzen und zu viel kappen. Die Schätzung allein hätte kein `n > 1` zu messen.
- **Wanduhr als Dauertest im Gate**: verworfen. Wanduhr unter Last ist Beobachtung; die 45 Minuten sind eine Probe am vollen Lauf.

**Außerhalb dieser Anforderung:** `Children` an den großen Klassen und der Neustart bei Exit-Code 4 (Nachbesserungen nach Messung, entscheidet der entwickler), Grad über 3 (nach #171), Vorlagen-Datenbank (#171), Browser-Varianten (#172), der vollständige Lauf (#174), die Gate-Befehle des Directors.

**Umfang:** Akzeptanztests parallel ausführen: Testklassen statt seriell (I0170) = 14 Bubbles: 10 Standard (~2h), 4 unklar (2–4h). Rest: 20h klar + 8–16h unklar · Richtwerte (ungemessen).
