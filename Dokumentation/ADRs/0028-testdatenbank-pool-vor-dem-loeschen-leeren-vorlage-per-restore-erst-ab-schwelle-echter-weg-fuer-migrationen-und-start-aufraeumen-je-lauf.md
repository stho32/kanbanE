# ADR-0028: Testdatenbank — Pool vor dem Löschen leeren, Vorlage per Restore erst ab Schwelle, echter Weg für Migrationen und Start, Aufräumen je Lauf

**Status**: Akzeptiert
**Datum**: 2026-11-30
**Entscheider**: Claude (autonom, architekt, Auftrag Betreiber)
**Kontext-Anforderung**: — (Karte #171 „Vorlagen-Datenbank statt Migrationen je Test“; Betreiber 2026-11-30 zur Frage, warum die Akzeptanztests so lange dauern: „1, 2 und 3“; Vorgabe: kein zweiter Datenbank-Anbieter, alles auf dem echten SQL Server, kürzere Testzeit ohne Ehrlichkeitsverlust; baut auf ADR-0026 und ADR-0027 Entscheidung 8 auf)
**Erprobt durch**: Proben unter `gemeinsam/scratchpad/arch-171/` der Factory-Ablage (Stand `karte/171` 38ae522, .NET 10.0.100, SQL Server 2025 RTM-CU11 Developer auf `mssql-lokal`, eigenes Ziel `target-171-arch`, `nice -n 10`): Zeit je Kopierverfahren gegen „anlegen + Migrationen“ (`probe/Program.cs`, 10–15 Wiederholungen), drei gleichzeitige Worker, und je Verfahren echte Testklassen beider Testprojekte vor und nach dem Eingriff (Kopie des Stands in der Ablage, TRX unter `res/`). Nicht erprobt: der volle Lauf aller 930 Tests mit dem Pool-Fix, ein Pool-freier Verbindungsstring, tmpfs für den Datenordner des Servers, `DBCC CLONEDATABASE` mit nachgetragenem Journal.

## Kontext

Belege:

- **Die Karte schätzt die Migrationen auf 1–2 s je Test.** Gemessen sind es **0,63 s**: Anlegen 374 ms, Migrationen 255 ms (Median, n = 15, Last ≈ 2; mit Last ≈ 6,5: 412 + 307 = 722 ms). Die Untergrenze jedes Verfahrens, das Dateien anlegt, ist `CREATE DATABASE` mit festen Dateigrößen: 336 ms (n = 10). Von den 255 ms Migrationen bleibt für eine Vorlage höchstens das, was über diese Untergrenze hinausgeht.
- **Das Löschen dauert 3,1 s.** `Testdatenbank.LoeschenAsync()` (zwei gleiche Kopien: `KanbanE.AcceptanceTests/Testumgebung/Testdatenbank.cs`, `KanbanE.BL.IntegrationTests/Testhilfen/Testdatenbank.cs`) führt `ALTER DATABASE … SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE` aus. Hat der Test-Prozess zuvor eine Verbindung auf diese Datenbank benutzt, liegt sie im Verbindungspool; dann braucht das Löschen **3 075 ms** (n = 6, Spanne 3 060–3 108), mit vorher geleertem Pool **171 ms**, mit geleertem Pool und einfachem `DROP DATABASE` 138 ms. Ohne Verbindung (reines `sqlcmd`) 270 ms einschließlich des `docker exec`. Die Zeit ist konstant, also ein Warten, keine Rechnung. Die Ursache im Treiber oder Server ist nicht geklärt (Frage 3); belegt ist der Zusammenhang „gepoolte Verbindung → 3 s“ und seine Aufhebung durch `ClearPool`.
- **Das passt zu den Klassenzeiten.** Integration: 229 Tests, 792 s, im Mittel 3,5 s; kleine Klassen wie `Migrationen.BoardsMigrationTests` 3 Tests, 12 s (4 s je Test). Akzeptanz (API-Treiber): `AnmeldenUndAbmeldenTests` 22 Tests, 135 s (6,1 s). Quelle: `scratchpad/arch-170/integration51.txt`, `klassen51.txt` (TRX des Gate-Laufs von #51).
- **Jeder Test hat seine Datenbank, und die Anlage steht an zwei Orten.** Integration: 64 Aufrufer von `BenutzerRepositoryTests.LeereDatenbankAsync()` (anlegen, `MigrationenEinspielen`) plus 10 Klassen, die Migrationen selbst einspielen. Akzeptanz: der Test legt die leere Datenbank an, das Programm (Kindprozess) spielt die Migrationen beim Start ein (`Program.cs`: `new MigrationenEinspielen().EinspielenAsync(...)`). Das Journal `dbo.Schemamigration` enthält je Migration Nummer, Name und **SHA-256 der Datei** (`MigrationenAusRessourcen`); `MigrationenVorpruefen` bricht bei Abweichung ab.
- **Der echte Weg wird gebraucht.** `GeruestProgrammStartenTests` und `AuslieferungTests` gehen von „leerer Testdatenbank“ aus und lesen das Journal; `StartVerweigernTests` prüft die Migrationsverweigerung; `Altbestand` baut Stände vor einer bestimmten Migration (`_person.sql`, `_board_ansehen.sql`) und startet das Programm darauf; neun Klassen in `Integration/Migrationen/` prüfen die Migrationen selbst. Die Aufgaben-Historie hat einen Trigger, der `DELETE` abweist (`0006_aufgabe.sql`, Fehler 50001).
- **CI.** `release.yml` fährt im Linux-Job nur `Auslieferung/pruefen.sh` (zwei Tests mit leerer Datenbank gegen das **gepackte** Programm, ein Test ohne Datenbank) und die Einheitstests ohne Datenbank; Integration und Akzeptanz laufen dort nicht. Der Dienst-Container (`mssql/server:2025-latest`, Developer) kennt `BACKUP` und `RESTORE`; ein Dateizugriff von außen geht nur über `docker exec`. Der Windows-Job hat keinen SQL-Dienst.
- **Heute gibt es keinen Aufräumer.** Ein abgebrochener Lauf lässt `kanbanE_Test_<guid>` stehen; der Name trägt keine Kennung des Laufs. Mehrere Gates teilen den Server (Messung 14:20 Uhr: sechs Test-Datenbanken fremder Läufe gleichzeitig). `create_date` des Servers steht in UTC.
- **Parallelität** (ADR-0027, Entscheidung 8): die Vorlage müsste vor dem ersten Test fertig sein (`[SetUpFixture]`), je Test kopiert, nie geteilt; der Server hat 2 CPUs.

Qualitätsszenarien:

1. **Zeit je Test** — Der Median eines Integrationstests sinkt von 4,0 s auf höchstens 1,5 s, der eines API-Akzeptanztests um mindestens 1,5 s; gemessen auf demselben Server, Wiederholung abwechselnd.
2. **Ehrlichkeit** — Jede Prüfung, die das Schema, das Journal, den Altbestand oder den Programmstart betrifft, läuft über den echten Weg (leere Datenbank, Migrationen im Programm); nichts wird durch eine Kopie ersetzt, die anders aussieht als der echte Weg.
3. **Keine Reste** — Nach einem Lauf stehen keine Datenbanken dieses Laufs mehr auf dem Server; nach einem Abbruch räumt der nächste Lauf nach spätestens sechs Stunden auf; `kanbanE_Demo` und Datenbanken eines gleichzeitigen Laufs bleiben unberührt.
4. **Parallel sicher** — Mit 3 Workern (ADR-0027) kein gemeinsamer Zustand außer der Vorlage, falls es sie gibt; ihr Bau läuft genau einmal je Lauf.
5. **Veraltet nie still** — Eine Vorlage, die zu den Migrationen im Prüfling nicht passt, kann nicht benutzt werden.

## Optionen

### Entscheidung 1: Wo gewinnen wir die Zeit — und womit fangen wir an?

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| **A** **Verbindungspool der eigenen Datenbank vor dem Löschen leeren** (`SqlConnection.ClearPool` mit der Verbindungszeichenfolge des Tests, vor `SINGLE_USER`), in beiden `Testdatenbank`-Klassen | Behebt den größten Posten (≈ 2,9 s je Test) mit wenigen Zeilen je Datei; trifft nur die Datenbank dieses Tests, weil die Verbindungszeichenfolge den Datenbanknamen trägt (ein Pool je Datenbank); keine Änderung an der Isolation | Die Ursache der 3 s ist nicht erklärt; eine andere SqlClient- oder Server-Version könnte anders reagieren; ein Test, der nach dem Löschen noch eine Verbindung braucht, öffnet eine neue (kostet Millisekunden) | Probe: Löschen n = 6: 3 075 ms → 171 ms; echte Tests: Integration (42 Tests) Σ 175 s → 48 s (Last ≈ 3), im zweiten, belasteten Lauf 78 s (Last bis 9); Akzeptanz (32 Tests) Σ 178 s → 139 s (belastet); gepaart je Test: Integration Median −2,6 s, Akzeptanz −1,9 s |
| B `Pooling=false` in den Verbindungszeichenfolgen der Tests | Kein Pool, kein Warten, kein Aufruf vor dem Löschen | Jede Abfrage meldet sich neu an (Millisekunden, aber 64 Aufrufer × viele Abfragen); die Zeichenfolge, die der Test dem **Programm** mitgibt, ist dieselbe — das Programm liefe ebenfalls ohne Pool und prüfte nicht mehr, wie es sich im Betrieb verhält; nicht gemessen | — (Probe fehlt) |
| C Löschen ohne `SINGLE_USER` (einfaches `DROP DATABASE`) oder `SET OFFLINE` vorher | Kürzer im Text | Ohne Pool-Leeren bleibt „Datenbank in Benutzung“ (Fehler 3702), `OFFLINE` dauert wie `SINGLE_USER` 3 114 ms und das `DROP` einer Offline-Datenbank **löscht die Dateien nicht** (belegt: 14 `.mdf`/`.ldf`-Dateien blieben stehen) | Probe: `offline-dann-drop` 3 114 ms; Reste auf dem Datenträger |
| D Löschen aufschieben: alle Test-Datenbanken am Ende des Laufs in einem Zug | Nimmt die Wartezeit aus dem Test | Der Server arbeitet gleich viel; Datenbanken sammeln sich während des Laufs (Platz, Cache); ein Abbruch lässt sie alle stehen; bleibt ein Test-Fehler beim Löschen unsichtbar | — |
| E Nichts tun, nur die Vorlage bauen (Wortlaut der Karte) | Folgt dem Auftrag | Spart höchstens 0,4 s (Entscheidung 2) und lässt die 3 s stehen | Entscheidung 2 |

### Entscheidung 2: Welches Kopierverfahren, und lohnt eine Vorlage heute?

Zeiten auf `mssql-lokal`, Median, n = 10 (Last ≈ 2), jeweils für **eine** Datenbank mit dem migrierten Schema:

| Variante | Zeit | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|---|
| **Heute**: anlegen + Migrationen | 374 + 255 = **628 ms** | echter Weg, keine Zusatzteile | — | — |
| **A** **Backup/Restore** der Vorlage (`BACKUP … COPY_ONLY`, `RESTORE … WITH MOVE`) | **652 ms** (komprimiert 665); Vorlage einmal bauen 600 ms, Sicherung einmal 154 ms | Läuft überall, wo der Server `BACKUP` kann (lokal, Dienst-Container der CI); kein Dateizugriff von außen; Journal ist in der Kopie (6 Zeilen); beliebig viele Kopien aus einer Datei | **Spart nichts**: ein Restore legt dieselben Dateien an wie `CREATE DATABASE` (Untergrenze 336 ms) und liest die Seiten dazu; Sicherungsdatei von 4,7 MB im Serverordner, die liegen bleibt, wenn der Lauf abbricht | In-situ abwechselnd (Last 6,5–7,6): Integration Median 1,49 → 1,62 s und 1,44 → 1,60 s, Σ 59,0 → 59,1 s und 48,0 → 54,7 s; Akzeptanz Median 4,49 → 4,35 s, Σ 94,7 → 97,3 s: **keine Besserung**; gleichzeitig 3 Worker × 6: Latenz je Anlage 847 ms heute gegen 791 ms |
| B `CREATE DATABASE … AS SNAPSHOT OF` | 147 ms | schnell | **Nur lesbar**: der erste Schreibzugriff scheitert mit Fehler 3906; ein Snapshot kann nicht als Testdatenbank dienen; nur Enterprise/Developer; Löschen nur mit einfachem `DROP` | Probe: `INSERT` auf den Snapshot → 3906 |
| C `RESTORE … FROM DATABASE_SNAPSHOT` (eine Datenbank je Worker zurücksetzen statt kopieren) | 521 ms je Zurücksetzen (n = 10) | Kein Löschen, keine Anlage | Keine Datenbank je Test mehr (Leitplanke 10: „eigene Test-Datenbank“), der Zustand eines früheren Tests kann bleiben, Worker brauchen exklusiven Zugriff; **nicht schneller** als anlegen + Migrationen | Probe: Personen nach dem Zurücksetzen 0; Zeit 521 ms |
| D `DBCC CLONEDATABASE` | 1 291 ms | Eingebaut | **Langsamer**; Klon enthält **keine Daten**: Journal 0 Zeilen (Vorlage 6) — das Programm spielte alle Migrationen neu ein; Klon ist nur lesbar, `READ_WRITE` ist nicht unterstützt (es ging, aber ohne Zusage) | Probe: Journalzeilen im Klon 0 |
| E Detach/Offline-Kopie der Dateien und `CREATE DATABASE … FOR ATTACH` | **248 ms** (kopieren 75 + anhängen 174) | Das einzige schnellere Verfahren: spart 0,38 s | Braucht Dateizugriff **im** Server-Dateisystem — hier nur über `docker exec mssql-lokal cp`; auf einem fremden Server, einem Windows-Server oder ohne Docker-Rechte unmöglich; Vorlage muss offline stehen; das Löschen einer Offline-Datenbank lässt Dateien zurück | Probe: Journal 6 Zeilen, Zeit 248 ms; Reste nach `DROP` einer Offline-Datenbank |
| F Schema-Skript einmal erzeugt (alle Migrationen als Skript, kein Journal, keine Transaktion) | 729 ms (anlegen + 6 Dateien) | Kein `MigrationenEinspielen` im Test | Spart nichts, ersetzt den echten Weg durch eine Nachbildung und lässt das Journal weg | Probe: 729 ms |
| G `CREATE DATABASE … AS COPY OF` (wie in der Karte genannt) | — | — | Gibt es nur in Azure SQL: Syntaxfehler 102 auf dem lokalen Server | Probe: Fehler 102 |
| H Zurücksetzen durch `DELETE` aller Tabellen | — | Billig | Die Aufgaben-Historie weist `DELETE` ab (Trigger, Fehler 50001); ohne den Trigger abzuschalten unmöglich, und das wäre eine andere Datenbank als die echte | Probe: Fehler 50001 beim ersten Reset |
| I `DELAYED_DURABILITY = FORCED` je Datenbank (Randnotiz, nicht entschieden) | 849 ms gegen 722 ms heute (gleiche Last 6,2–6,6) | Weniger Wartezeit auf das Log | Kein Gewinn, `ALTER` kostet dazu; tmpfs für den Datenordner des Servers ist **nicht** gemessen | Probe: 849 gegen 722 ms |

**Gewählt (falls eine Vorlage gebaut wird): A.** Es ist das einzige Verfahren, das ohne Dateizugriff von außen auf jedem Server funktioniert, den die Tests benutzen dürfen. **Gebaut wird sie jetzt nicht**: A spart 0 s, E spart 0,38 s und ist nicht tragbar. Eine Vorlage lohnt, sobald `anlegen + Migrationen` deutlich über den Restore (≈ 0,65 s) steigt:

- **Schwelle:** Median von `anlegen + Migrationen` ≥ 1,2 s auf `mssql-lokal` (dann spart A ≥ 0,5 s je Test). Als Frühanzeige: rund 20 Migrationsdateien (heute 6; ≈ 40 ms je Datei, abgeleitet aus 255 ms/6 — Schätzung) oder die erste Migration, die Daten füllt.
- **Messung:** die Probe `probe/Program.cs` (Modus `heute`) als wiederholbare Messung in den Integrationstests (`[Explicit]`, Kategorie `Messung`, gibt Anlegen, Migrationen, Löschen als Zeile aus); der Director fährt sie, wenn eine Migrations-Karte die Schwelle der Frühanzeige überschreitet.

### Entscheidung 3: Wie erkennt man ein geändertes Schema (nur wenn die Vorlage gebaut wird)?

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| A Hash der Migrationen im Namen der Vorlage, Vorlage über Läufe wiederverwendet | Spart den Bau (0,75 s) in jedem Folgelauf | Zwei Prozesse (zwei Gates) bauen gleichzeitig denselben Namen — braucht `sp_getapplock`; Sicherungsdatei mit festem Namen lesen und schreiben sich in die Quere; Vorlagen sammeln sich je Schemastand | Mutante: zwei Prozesse bauen gleichzeitig → beschädigte Sicherung |
| **B** **Vorlage je Lauf neu**, Name mit Lauf-Kennung, gebaut aus den eingebetteten Migrationen des Prüflings (dieselbe Quelle wie der echte Weg), erst bei der ersten Anforderung (`Lazy`); dazu ein **Wächter-Test**: Journal der Vorlage = `MigrationenAusRessourcen.Lesen()` (Nummer, Name, Prüfsumme) und ein Gesamt-Hash `SHA-256` über die Zeilen `Nummer:Name:Prüfsumme` in der Meldung | Kein veralteter Stand möglich; kein Rennen zwischen Läufen; die Prüfsumme je Datei gibt es schon | Jeder Lauf zahlt 0,75 s, auch ein Lauf mit wenigen Tests (wegen `Lazy` nur, wenn eine Kopie angefordert wird) | Mutante: eine Migrationsdatei im Prüfling ändern → Wächter rot; Mutante: Vorlage aus festem Namen → Wächter rot |
| C Journal der Vorlage abgleichen und fehlende Migrationen nachspielen (inkrementell) | Spart Bau bei kleinen Änderungen | Eine nachgespielte Vorlage ist nicht das Ergebnis des echten Weges auf leerer Datenbank; ändert sich eine alte Datei, bleibt der alte Stand — `MigrationenVorpruefen` bricht ab, der Test stirbt am Abgleich statt am Fehler | Mutante: Migration 3 geändert, Vorlage aus Stand davor |
| D Git-Stand oder Dateizeit des Ordners `Migrationen/` als Schlüssel | Billig | Ein Prüfling ohne Git (Archiv der prüfenden Rolle) hat keinen Stand; Dateizeiten lügen nach `touch` (Regel der Factory) | Mutante: `touch` auf die Dateien |

**Gewählt: B.** Die Vorlage lebt genau einen Lauf; der Hash ist Kontrolle und Meldung, nicht Zugriffsschlüssel. A rechnet sich erst, wenn der Bau mehr als einige Sekunden kostet.

### Entscheidung 4: Welche Tests behalten den echten Weg?

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| A Ein Schalter am Test (`[Category("EchterWeg")]`) | Sichtbar am Test | Wer ihn vergisst, bekommt die Kopie und prüft still etwas anderes; keine Durchsetzung | Mutante: Migrationstest ohne Attribut |
| **B** **Zwei Fabrikmethoden mit sprechendem Namen** (`AnlegenLeerAsync()` = echter Weg, `AnlegenMigriertAsync()` = Kopie); die alte Methode `AnlegenAsync()` entfällt, so dass jede Stelle wählen muss; Wächter **R8** im Architekturtest (Quelltext wie R1–R7): `AnlegenLeerAsync` steht nur in Dateien unter `Migrationen/`, `Start/`, `Auslieferung/` und in `Testumgebung/Altbestand.cs` samt seinen Aufrufern (Liste mit Grund im Test), jede andere Datei nutzt die Kopie; dazu ein **Ehrlichkeitstest**: eine Kopie hat denselben Schemainhalt wie der echte Weg (Tabellen, Spalten, Indizes, Trigger aus `sys.*`, Journalzeilen) | Der Name sagt, was geprüft wird; Verstoß ist ein roter Test; der Vergleich der Kopie gegen den echten Weg macht „Kopie = echter Weg“ prüfbar | R8 ist Quelltext, nicht Bedeutung (wie R7); der Schemavergleich fängt Unterschiede der Struktur, nicht der Daten (die Vorlage hat keine) | Mutanten: `AnlegenLeerAsync` in einer Fachlogik-Klasse → R8 rot; Vorlage ohne Trigger → Ehrlichkeitstest rot |
| C Alles echt lassen | Keine Gefahr | Das ist heute — keine Zeit gespart | — |
| D Alles Kopie, Migrationstests über eine zweite Datenbank | Nur ein Weg | Doppelter Aufwand, Journal-Tests laufen dennoch echt | — |

**Gewählt: B**, gilt **ab dem Bau der Vorlage**. Der echte Weg gilt für: alle Klassen unter `Integration/Migrationen/` (neun Dateien, 163 s im Lauf von #51), `GeruestProgrammStartenTests`, `StartVerweigernTests`, `AuslieferungTests` und `AuslieferungStartTests` (beide gegen das gepackte Programm), `ProtokollSchreibenTests`, solange das Kriterium „Programm meldet `migration.eingespielt`“ lautet (zu prüfen beim Bau), und jede Fabrik, die über `Altbestand` einen Stand **vor** einer Migration herstellt. Alle anderen (Fachlogik, API, Browser) nehmen die Kopie. Das Programm spielt dann bei jedem Start weiter `MigrationenEinspielen` aus — es findet nichts Ausstehendes, die Stelle bleibt durchlaufen.

### Entscheidung 5: Lebensdauer der Vorlage und Aufräumen — auch nach Abbruch

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| A Nur `OneTimeTearDown` (`SetUpFixture`) | Einfach | Ein getöteter Testhost (`kill -9`, Absturz, Strg-C) lässt Datenbanken und `.bak` zurück | Mutante: Prozess nach dem ersten Test beenden |
| **B** **Kennung des Laufs im Namen** (`kanbanE_Test_<lauf>_<guid>`, `<lauf>` = 8 Hexzeichen je Testhost-Prozess), `OneTimeTearDown` (Aufräumer A00076): alle Datenbanken **dieses** Laufs löschen und den Lauf **rot** machen, wenn nach den Tests noch eine stand; `OneTimeSetUp`: Datenbanken mit Präfix `kanbanE_Test_`, deren `create_date` (Serverzeit, UTC) älter als **6 Stunden** ist, löschen; nie `kanbanE_Demo`, nie ein anderer Name | Ein Lauf trennt seine Reste von denen gleichzeitiger Gates; ein verlorener Test wird sichtbar; abgebrochene Läufe räumt der nächste Lauf nach 6 h ab; Präfix schützt die Demo | Reste bleiben bis zu 6 h stehen (Platz: je Datenbank 16 MB); ein Lauf länger als 6 h verlöre seine Datenbanken (der volle Lauf von #174 liegt nach ADR-0027 unter 2 h) | Grenzproben: Datenbank 7 h alt → weg; 1 h alt → bleibt; `kanbanE_Demo` → bleibt; Mutante: Test löscht seine Datenbank nicht → Lauf rot |
| C Aufräumer außerhalb (Skript des Directors, `cron`) | Unabhängig von Tests | Ein weiteres Ding, das jemand starten muss; läuft nicht in der CI | — |
| D Datenbank als `kanbanE_Test_<pid>`, Aufräumer prüft, ob der Prozess lebt | Genau | Server und Testhost laufen in Docker und auf dem Host — PID-Räume verschieden; Windows-Server | — |

**Gewählt: B**, unabhängig von der Vorlage (der Pool-Fix und der Aufräumer sind eigene Posten). Für die Vorlage, falls gebaut: Datenbank `kanbanE_Test_<lauf>_vorlage` und Sicherung `<InstanceDefaultBackupPath>/<name>.bak` — der Pfad wird mit `Path.Combine`-Logik für `/` und `\` zusammengesetzt, **nicht** durch Verketten: `InstanceDefaultBackupPath` kommt auf dem lokalen Server ohne abschließenden Schrägstrich zurück (belegt: der Prototyp schrieb versehentlich nach `/var/opt/mssql/datakanbanE_Test_….bak`, drei Dateien, 4,7 MB je Datei, entfernt); der Teardown löscht die Sicherung mit `xp_delete_files` (undokumentiert, beim Bau neu zu prüfen; Rückfall: Sicherung mit festem Namen je Lauf überschreiben), die Aufräumer-Reste mit demselben Weg, soweit die Datei zu einer Datenbank mit dem Präfix passt.

### Entscheidung 6: Parallelität und CI

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| **A** **Pool-Fix gilt je Test, ohne gemeinsamen Zustand**; eine Vorlage (falls gebaut) in einem `[SetUpFixture]` je Testprojekt, im Namensraum-Wurzelordner, vor dem ersten Test (ADR-0027, Entscheidung 8); alle Worker lesen dieselbe Sicherung gleichzeitig (nur Lesen) | Pool-Fix ist von Haus aus parallel sicher; die Sicherung wird nur gelesen | Der Server hat 2 CPUs: 3 gleichzeitige Restores sind kaum schneller als 3 gleichzeitige Anlagen (791 gegen 847 ms) | Probe: 3 Worker × 6 Anlagen+Löschen; Mutante: Sicherung wird während des Restores überschrieben → nur bei Variante A der Entscheidung 3 möglich, deshalb verworfen |
| B Vorlage je Worker | Keine gemeinsame Datei | Mehrfach bauen, mehrfach Reste | — |
| C Vorlage durch das Gate vor `dotnet test` bauen | Ein Bau | Einzelaufruf einer Klasse ohne Gate hätte keine Vorlage; Gate und Test kennen sich | — |

**Gewählt: A.** Für die CI gilt: nichts ändern. Der Linux-Job fährt `pruefen.sh` mit zwei Tests, die den echten Weg brauchen (leere Datenbank, **gepacktes** Programm); Einheitstests ohne Datenbank; Integration und Akzeptanz laufen dort nicht. Der Pool-Fix wirkt dort, wo diese zwei Tests löschen (je ≈ 3 s). Eine Vorlage per `BACKUP` ginge im Dienst-Container (Pfade gelten dort); sie sparte dort nichts.

## Entscheidung

**Gewählt: 1 A; 2 A nur bei Erreichen der Schwelle (heute nicht gebaut); 3 B (nur bei Bau); 4 B (nur bei Bau); 5 B; 6 A.**

1. **Pool leeren (1 A) — jetzt.** In beiden `Testdatenbank.LoeschenAsync()` vor `ALTER DATABASE … SET SINGLE_USER`: `SqlConnection.ClearPool` für die Verbindungszeichenfolge dieser Datenbank. Eine zusätzliche Probe je Projekt, die eine Verbindung öffnet und schließt und danach `LoeschenAsync()` misst, hält es fest. **Erwartete Wirkung** (gemessen, noch nicht über die volle Suite): Integration Median 3,97 s → 0,88 s (erster, wenig belasteter Lauf), im belasteten Lauf 1,77 s; Akzeptanz (API) Median 6,34 s → 4,06 s (belastet). Hochrechnung über die ganze Suite, **nicht gemessen**: Integration 229 Tests × (2,3–2,6 s) ≈ 530–600 s von 792 s; Akzeptanz 701 Tests × (1,2–1,9 s) ≈ 840–1 330 s von 5 142 s.
2. **Keine Vorlage heute (2).** Restore spart nichts (652 gegen 628 ms), die schnellere Offline-Kopie (248 ms) setzt Dateizugriff im Server voraus, Snapshot und Klon sind nicht beschreibbar bzw. ohne Daten. Wird sie gebraucht (Schwelle: `anlegen + Migrationen` ≥ 1,2 s), gilt A (Backup/Restore) mit Entscheidungen 3, 4, 5, 6. **Die Karte #171 erreicht ihr Ziel „kürzere Testzeit ohne Ehrlichkeitsverlust“ mit Punkt 1 und 5; die Vorlage mit Hash der Migrationen entfällt bis zur Schwelle.**
3. **Hash (3 B) — nur bei Bau:** Vorlage je Lauf, Wächter vergleicht ihr Journal mit den eingebetteten Migrationen (Nummer, Name, Prüfsumme) und bildet den Gesamt-Hash zur Kontrolle.
4. **Echter Weg (4 B) — nur bei Bau:** `AnlegenLeerAsync()` und `AnlegenMigriertAsync()`, Wächter R8, Ehrlichkeitstest Kopie = echter Weg. Die Liste der echten Wege steht oben (Entscheidung 4).
5. **Aufräumen (5 B) — jetzt:** Kennung des Laufs im Namen `kanbanE_Test_<lauf>_<guid>`, `[SetUpFixture]` je Testprojekt (A00076) räumt Reste älter als 6 h vor dem Lauf, prüft nach dem Lauf die eigenen und macht den Lauf bei Resten rot. Das Namensschema ersetzt `Praefix + GUID`; `Startverweigerung` (`Treiber/`) nutzt dasselbe Präfix und wird mitgenommen.
6. **Parallelität und CI (6 A):** keine Änderung an der CI; die `SetUpFixture`-Reihenfolge nach ADR-0027, Entscheidung 8.

Bewusst in Kauf genommen:

- **Der Pool-Fix beruht auf einer Beobachtung, nicht auf einer Erklärung.** Ändert eine neue SqlClient- oder Server-Version das Verhalten, fällt es durch die Probe (Median Löschen ≤ 1,0 s) auf, nicht durch eine Vermutung.
- **Der Pool-Fix macht die Tests CPU-lastiger.** Die 3 s waren Leerlauf; fehlt er, überlappen sich Tests unter Parallelität (ADR-0027) auf dem Server, mit ihm nicht mehr. Die Messung `kontention` aus ADR-0027 (1,12 für Akzeptanz bei 3 Workern) ist **vor** dem Eingriff erhoben und muss danach neu gemessen werden; die Last der 2 CPUs des Servers wird der Deckel für den Grad.
- **Die Klassendauern in `laufzeiten.json` (ADR-0026) sinken um 30–70 %**; `abgleichen` meldet „veraltet“ bei mehr als 50 % Abweichung, bis `lernen` die neuen Zeiten schreibt.
- **Die Karte hat ihren Titel nicht erfüllt**: eine Vorlagen-Datenbank gibt es nach dieser ADR nicht, weil sie auf diesem Server nichts spart; das ist eine Gegenentscheidung zur Erwartung der Karte und braucht die Freigabe des Betreibers (Frage 1).
- **Reste bis zu 6 h** nach einem Abbruch; der Teardown prüft nur den eigenen Lauf.

## Erprobt

Alle Zahlen: Median; Server `mssql-lokal` (2025 RTM-CU11, Developer, Datenordner auf einem Docker-Volume des NVMe-Laufwerks, 2 CPUs); Verbindungsprobe `probe/` (Release, ein Prozess); Last = 1-Minuten-Mittel des Rechners. Rohdaten: `scratchpad/arch-171/{heute,drop,vorlage,parallel3,reset,heute-unter-last}.txt`, `res/*/`.

| Probe | Last | Ergebnis |
|---|---|---|
| heute, 15 Anlagen | ≈ 2 | anlegen 374 ms, Migrationen 255 ms, anlegen+Migrationen 628 ms, Löschen **3 103 ms** |
| Löschen, 6 je Variante | ≈ 3 | wie heute 3 075 ms; Pool leeren, dann wie heute **171 ms**; Pool leeren, dann `DROP` 138 ms; offline, dann `DROP` 3 114 ms |
| Kopierverfahren, je 10 | ≈ 2 | siehe Tabelle Entscheidung 2: Restore 652 ms (komprimiert 665), Snapshot 147 ms (nur lesbar), Klon 1 291 ms (Journal 0), Offline-Kopie + Attach 248 ms, Skript 729 ms, feste Dateien 336 ms, Snapshot-Revert 521 ms |
| 3 Worker × 6 Anlagen, `heute` gegen Restore | ≈ 2 | Latenz je Anlage 847 ms gegen 791 ms (Wanduhr 24,1 s gegen 5,6 s: dort schlägt das 3-s-Löschen durch, nicht das Anlegen) |
| `DELAYED_DURABILITY` | 6,2–6,6 | anlegen + `ALTER` + Migrationen 849 ms gegen heute 722 ms (gleiche Last) |
| Reset durch `DELETE` | ≈ 7 | Fehler 50001 (Aufgaben-Historie nur ergänzbar) |
| Echte Tests, Stand heute (42 Integration, 32 Akzeptanz-API) | ≈ 3 | Integration Σ 175,4 s, Median 3,97 s je Test; Akzeptanz Σ 178,3 s, Median 6,34 s |
| Echte Tests mit Pool-Fix | erster Lauf ≈ 3; zweiter 6–9 (fremde Läufe auf demselben Server) | Integration Σ **47,5 s** (Median 0,88 s) im ersten Lauf (später überschrieben, nur in dieser Zeile festgehalten), 77,9 s (Median 1,77 s) im zweiten; Akzeptanz Σ 138,7 s (Median 4,06 s); gepaart je Test: Integration Median −2,6 s, Akzeptanz Median −1,9 s |
| Echte Tests mit Restore-Vorlage gegen anschließend ohne, abwechselnd (33 Integration × 2 Paare, 21 Akzeptanz × 1 Paar) | 6,3–8,0 | Integration Median 1,49 → 1,62 s und 1,44 → 1,60 s; Akzeptanz Median 4,49 → 4,35 s, Σ 94,7 → 97,3 s — keine messbare Besserung |

Die Last lag in den abwechselnden Läufen über 6,0 durch die gleichzeitigen Läufe anderer Rollen auf demselben Rechner und Server; deshalb wurden die Varianten **abwechselnd** gefahren und ihre Zahlen nur gegeneinander gelesen. Die Probe überschritt die Zeitvorgabe (rund 45 Minuten Wanduhr, davon rund 15 für einen abgebrochenen Lauf der Kopie). Aufgeräumt: keine `arch171`-Datenbank, keine Sicherungsdateien des Prototyps (drei, 14,1 MB, entfernt); `kanbanE_Demo` nicht berührt.

## Konsequenzen

- Neue Bausteine: [A00074 Testdatenbank](../Architektur/A00074-testdatenbank.md) (Bestand, mit Soll), [A00075 Datenbankvorlage](../Architektur/A00075-datenbankvorlage.md) (Entwurf, nicht gebaut), [A00076 Datenbankaufräumer](../Architektur/A00076-datenbankaufraeumer.md); Aspekt [X00010 Testdatenbank-Lebenszyklus](../Architektur/Aspekte/X00010-testdatenbank-lebenszyklus.md) (Makro). A00007, A00009, A00014 und X00008 verweisen darauf.
- **Durchsetzung** (sonst ein Wunsch): Architekturtest R8a — `LoeschenAsync` in beiden Dateien ruft `ClearPool` vor `SINGLE_USER` auf (Quelltext, Mutante: Zeile entfernt → rot); die Probe „Löschen mit gepoolter Verbindung ≤ 1,0 s“ je Testprojekt; `OneTimeTearDown` des Aufräumers macht den Lauf rot, wenn eine Datenbank des Laufs bleibt. R8b (`AnlegenLeerAsync` nur an erlaubten Stellen) und der Ehrlichkeitstest Kopie = echter Weg gelten ab dem Bau der Vorlage.
- Mutanten, jeder muss einen Test rot machen: (a) `ClearPool` aus einer der beiden Dateien entfernt (R8a und Zeitprobe); (b) Test legt eine Datenbank an und löscht sie nicht (Aufräumer); (c) Datenbank mit `create_date` von vor 7 h bleibt stehen (Aufräumer-Grenzprobe), eine von vor 1 h und `kanbanE_Demo` werden gelöscht (muss rot werden); (d) bei Bau: Vorlage mit geänderter Migration (Wächter); (e) bei Bau: Vorlage ohne Trigger (Ehrlichkeitstest); (f) bei Bau: `AnlegenLeerAsync` in einer Fachlogik-Klasse (R8b).
- **Allquantor** (gelernt): R8 prüft alle Dateien beider Testprojekte; die Zeitprobe nimmt mehrere Datenbanken (10) und drei gleichzeitige Löschungen.
- **Prüfen-dann-Handeln** (gelernt): Löschen ist „Pool leeren“ (Prüfung/Vorbereitung) und `DROP` (Handlung); die Reihenfolge ist durch den Quelltext-Wächter R8a bestimmt, nicht durch die Zeitprobe allein.
- **Messen vor dem Bauen**: die Karte schätzte die Migrationen auf 1–2 s; gemessen sind es 0,25 s, und der größte Posten (3 s) lag an einer anderen Stelle. Eine Annahme „Anlegen kostet viel“ wird mit der Probe `heute` geprüft, bevor eine Vorlage geplant wird.
- **Auftrag an die Umgebung** (Director, `AI-Team/factory.md`): „Test-Datenbanken“ in „Umgebung“ ergänzen: Namensschema `kanbanE_Test_<lauf>_<guid>`; Aufräumen löscht nur Datenbanken mit dem Präfix, älter als 6 h oder mit der Kennung des eigenen Laufs; `kanbanE_Demo` bleibt (Text steht schon dort). Die Zeitprobe als Teil des Kerns der Testauswahl ist nicht nötig, sie ist ein Integrationstest.
- **Reihenfolge mit #170** (Testklassen parallel): der Pool-Fix ändert die Last des Servers; die `kontention` aus ADR-0027 ist nach #171 neu zu messen (`messen.py`, Gleichzeitigkeit = Grad), und `lernen` (ADR-0026) schreibt die neuen Klassendauern.
- Neue Abhängigkeit: keine.
- Nicht angefasst: kanbanD, Board, Demo, `kanbanE_Demo`, `main`.

## Pre-Mortem

Es ist ein Monat nach der Einführung. Es ging schief, weil …

1. **… der Pool-Fix nach einem Treiber-Update nicht mehr wirkte.** Früh-Indikator: Zeitprobe „Löschen ≤ 1,0 s“ rot. Gegenmaßnahme: Probe und R8a stehen im Kern des Gates; Variante B (`Pooling=false` nur für Test-eigene Verbindungen) als Rückfall.
2. **… der Aufräumer eine Datenbank eines laufenden Gates löschte.** Früh-Indikator: ein Test meldet „Datenbank nicht gefunden“. Gegenmaßnahme: Mindestalter 6 h aus der Serverzeit, Name mit Präfix; der volle Lauf (#174) liegt unter 2 h.
3. **… die Vorlage trotz der Schwelle gebaut wurde und Tests still gegen eine veraltete Kopie liefen.** Früh-Indikator: Wächter „Journal = eingebettete Migrationen“ rot. Gegenmaßnahme: Vorlage je Lauf neu (Entscheidung 3 B), kein Wiederverwenden.
4. **… die Last auf dem Server nach dem Fix die 3 Worker aus ADR-0027 ausbremste.** Früh-Indikator: `kontention` über 1,3 bei `n = 3`. Gegenmaßnahme: Grad 2; die 2 CPUs des Servers anheben oder Datenordner auf tmpfs prüfen (nicht entschieden).
5. **… der Pool-Fix den Lauf eines Tests störte, der nach `LoeschenAsync()` noch auf dieselbe Datenbank zugriff.** Früh-Indikator: Fehler 4060 (Anmeldung an gelöschter Datenbank) im Teardown. Gegenmaßnahme: Löschen ist der letzte Schritt des Tests (`DisposeAsync`); ein Test, der es früher ruft, ist ein Befund.

## Offene Fragen (mit Empfehlung)

1. **Soll #171 ohne Vorlagen-Datenbank abgeschlossen werden?** (Frage an den **Betreiber**.) Empfehlung: ja — die Messung gibt der Vorlage keinen Gewinn (Restore 652 gegen 628 ms, in echten Tests keine Besserung), der Pool-Fix bringt rund 2 s je Test. Die Vorlage steht als Entwurf bereit, falls die Migrationen wachsen.
2. **Fertig-Kriterien der Karte anpassen?** (Frage an den **Director**.) Empfehlung: „Vorlage wird bei geändertem Schema sicher neu erzeugt (Hash)“ entfällt bis zur Schwelle; neu: Zeit je Test vorher/nachher, Löschen ≤ 1,0 s, keine verwaisten Datenbanken, Aufräumer; „parallel sicher“ gilt für den Aufräumer.
3. **Ursache der 3 s klären?** (Frage an den **entwickler**, optional.) Empfehlung: nein, die Probe genügt; die Frage ist beantwortet, sobald die Zeitprobe rot werden kann.
4. **Reichen sechs Stunden für Reste?** (Frage an den **entwickler**.) Empfehlung: ja; ein Lauf dauert unter 2 h, ein Gate unter 30 min.
5. **tmpfs oder `DELAYED_DURABILITY` für den lokalen Test-SQL-Server?** (Frage an den **Betreiber**, nur benannt.) Empfehlung: erst messen, wenn nach dem Pool-Fix die Anlegezeit (0,37 s + Löschen 0,17 s) der größte Posten bleibt; `DELAYED_DURABILITY` brachte keinen Gewinn, tmpfs ist nicht gemessen.

## Quellen / Bezüge

- Karte #171 samt Beschreibung; ADR-0002 (Datenzugriff und Migrationen), ADR-0009, ADR-0026 (Klassendauern, Gate), ADR-0027 (liegt auf `karte/170`: Entscheidungen 3 und 8, `kontention`); A00007, A00009, A00014, A00018, A00067–A00069, X00005, X00008; `AI-Team/factory.md` („Umgebung“).
- Quelltext: `KanbanE.AcceptanceTests/Testumgebung/{Testdatenbank,SqlServerZugang,Altbestand,Journalleser}.cs`, `Testsprache/{Geruest,Benutzer/AnmeldenUndAbmelden}.cs`, `Testfaelle/{GeruestProgrammStartenTests,Start/StartVerweigernTests,Auslieferung/*}.cs`; `KanbanE.BL.IntegrationTests/Testhilfen/Testdatenbank.cs`, `Benutzer/BenutzerRepositoryTests.cs` (`LeereDatenbankAsync`), `Migrationen/*`; `KanbanE.BL/Migrationen/{MigrationenAusRessourcen,MigrationenEinspielen,Journal,0006_aufgabe.sql}`; `KanbanE.Web/Program.cs`; `.github/workflows/release.yml`, `Auslieferung/pruefen.sh`.
- Belege der Zeiten: `scratchpad/arch-171/` (Probe, TRX), `scratchpad/arch-170/{klassen51,integration51}.txt`.
- SQL-Server-Verhalten (Snapshot nur lesbar, `CLONEDATABASE` ohne Daten, Offline-`DROP` lässt Dateien, `AS COPY OF` nur Azure) ist an 2025 RTM-CU11 belegt, nicht für andere Versionen.
