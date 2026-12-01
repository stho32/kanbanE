# ADR-0002: Datenzugriff und Migrationen

**Status**: Akzeptiert
**Datum**: 2026-11-28
**Entscheider**: Claude (autonom, architekt, Auftrag Betreiber)
**Kontext-Anforderung**: — (Vision Leitplanken 2 und 7; WBS I0001, I0002)
**Erprobt durch**: —
**Ergänzt durch ADR-0031**: Isolationsstufe der Datenbank ist `READ_COMMITTED_SNAPSHOT` (vom Läufer gesetzt); die Entscheidung selbst gilt unverändert
**Pfade nach ADR-0009**: die Migrationsdateien liegen in `Source/KanbanE.BL/Migrationen/NNNN_name.sql`, der SQL-Zugriff in `Source/KanbanE.BL/Datenzugriff/`; die Entscheidung selbst — eigener Läufer, handgeschriebenes SQL, Journal — gilt unverändert
**Ergänzt durch ADR-0011**: Exit-Codes als feste Liste (3 und 5), Vorprüfung der Migrationsdateien auf Transaktionssteuerung und Prüfsumme vor der ersten Ausführung; die Entscheidung selbst gilt unverändert

## Kontext

Speicher ist eine Microsoft-SQL-Server-Datenbank; auf einer Datenbank läuft genau eine Instanz (Vision Leitplanke 2). Das Schema entsteht aus SQL-Migrationen und wird beim Start eingespielt, **bevor** die erste Anfrage angenommen wird; eine gescheiterte Migration beendet den Start mit Exit-Code ungleich 0 (Auftrag „Migrationen", WBS I0001/I0002). Jede schreibende Aktion ist eine Transaktion, die Historie wird nie geändert (Leitplanke 7). Es gibt noch keinen Code.

## Optionen

### Option A: Eigenes Einspielwerk auf `Microsoft.Data.SqlClient`, handgeschriebenes SQL
Migrationsdateien `NNNN_name.sql` als eingebettete Ressourcen, eine Journaltabelle `dbo.Schemamigration` (Id, Name, SHA-256, AppliedAt, Dauer), jede Datei in **einer** Transaktion.

- Vorteile: kein Fremdverhalten zu lernen; SQL bleibt SQL nach Hausstil (`sql-stil`, `sql-idempotente-migrationen`); Journal, Reihenfolge, Prüfsumme und Fehlerpfad sind eigene, testbare Operationen; der Datenzugriff ist ohnehin handgeschrieben.
- Nachteile: rund 200 Zeilen eigener Code samt Tests; `GO`-Trenner müsste selbst zerlegt werden (deshalb: keine `GO` in Migrationsdateien).

### Option B: DbUp
Fertiges Einspielwerk mit Journaltabelle und eingebetteten Skripten.

- Vorteile: bewährt, wenig eigener Code, Transaktion je Skript konfigurierbar.
- Nachteile: zusätzliche Abhängigkeit mit eigener Meinung zu Ordnern, Journal und Transaktionsgrenzen; ihr Verhalten müsste erst eine Probe belegen (Skill `dependency-probe`); der Fehlerpfad „nennt die Migration mit ihrem Fehler" wäre über ihr Ergebnisobjekt zu übersetzen.

### Option C: EF Core mit Migrations
Code-first-Modell, `Database.Migrate()` beim Start.

- Vorteile: Modell und Schema an einer Stelle, Werkzeuge für Änderungen.
- Nachteile: ORM und Modell prägen den Datenzugriff weit über die Migration hinaus; das Schema entstünde aus C#, nicht aus SQL; Berichte und Sammelabfragen wollen rohes SQL; die Bindung ist teuer zu lösen.

## Entscheidung

**Gewählt: Option A.**

SQL Server kann DDL in Transaktionen; damit ist „jede Migration ganz oder gar nicht" ohne Fremdwerkzeug erreichbar. Das Haus schreibt SQL von Hand (`sql-stil`), die Zeilen sind wenige, und der Fehlerpfad aus I0002 (Migration mit Namen und Fehler nennen, nichts halb eingespielt) ist eine eigene Operation, die ich testen will — nicht die Zutat eines Fremdwerkzeugs. DbUp bleibt die nächstliegende Alternative, falls der eigene Läufer mehr Pflege kostet als gedacht.

Bewusst in Kauf genommen: eigener Läufercode mit eigenen Fehlern; Migrationsdateien dürfen kein `GO` enthalten (jede Datei ist ein Batch).

## Konsequenzen

**Positiv:**
- Ein Fehler in einer Migration rollt sie vollständig zurück; der Start endet vor dem Öffnen des Ports.
- Journal und Ablauf sind mit Integrationstests prüfbar (zweiter Lauf ohne Wirkung, absichtlich fehlerhafte Migration, Prüfsummen-Abweichung).

**Negativ / Inkauf zu nehmen:**
- Pflege des Läufers; ausgelieferte Migrationen werden nie geändert (nur neue Dateien), sonst schlägt die Prüfsumme an.

**Festlegungen, die dazugehören:**
- Dateien: `Source/KanbanE.Datenzugriff/Migrationen/NNNN_name.sql`, eingebettete Ressource. Reihenfolge nach Nummer, Lücken sind erlaubt, Doppelungen nicht.
- Journal: `dbo.Schemamigration (Id INT PRIMARY KEY, Name NVARCHAR(200) NOT NULL UNIQUE, Pruefsumme CHAR(64) NOT NULL, EingespieltAm DATETIMEOFFSET NOT NULL, DauerMs INT NOT NULL)`. Ein bereits eingespieltes Skript mit anderer Prüfsumme bricht den Start ab.
- Start: Migrationen laufen in `Program.cs` **vor** `app.Run()`; scheitert eine, schreibt das Programm eine Zeile mit Migrationsnamen und Fehler nach stderr, gibt Exit-Code 3 und öffnet keinen Port (I0002).
- Zugriff: eine Klasse `SqlZugriff` mit `AbfrageAsync<T>`, `EinzelAsync<T>`, `AusfuehrenAsync` und `InTransaktionAsync` (parametrisierte Abfragen, explizites Mapping in Datensatz-Typen, keine dynamischen SQL-Zeichenketten aus Eingaben). Kein ORM, kein Dapper.
- Eine schreibende Aktion ist genau eine Transaktion; zusammengesetzte Aktionen (Sammelanfragen, „alle Karten der Spalte archivieren") laufen in derselben Transaktion.
- Historientabellen (`aufgabe_ereignis`, `board_ereignis`, `spaltenwechsel`) sind nur anhängend: `INSERT`-Rechte für den Anwendungslogin, `UPDATE`/`DELETE` zusätzlich durch einen Trigger `INSTEAD OF UPDATE, DELETE` mit `THROW` gesperrt. Anlegen mit der ersten Historientabelle (nicht in I0001).
- Namen und Kollation: Datenbank-Kollation `Latin1_General_100_CI_AS_SC_UTF8` (deutsche Umlaute und Groß-/Kleinschreibung); Zeitpunkte als `datetimeoffset`.
- Testdatenbanken: Präfix `kanbanE_Test_`, je Lauf eine GUID, nach dem Lauf gelöscht; `kanbanE_Demo` nie.

## Quellen / Bezuege

- Vision Leitplanken 2 und 7; Auftrag `Dokumentation/Auftrag/kanbanE-auftrag.md`, Abschnitte „SQL Server", „Migrationen", „Historie", „Nebenläufigkeit"
- WBS `Dokumentation/Planung/kanbane.md`, I0001, I0002, I0036, I0098
- `~/.claude/app-architectures/Common/snippets/sql-idempotente-migrationen.md` (Idempotenz, drei Schritte für NOT NULL)
- `~/.claude/app-architectures/dotnet-cli-tool/ARCHITECTURE.md` (Repository/`IDatabaseAccessor`, `Microsoft.Data.SqlClient`)
- Verwandt: [ADR-0001](0001-solution-schnitt-und-test-framework.md), [ADR-0007](0007-rechtepruefung-und-ereignisstrom.md)
