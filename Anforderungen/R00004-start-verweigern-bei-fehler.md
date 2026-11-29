---
id: R00004
status: Neu
datum: 2026-11-28
---

# R00004: Start verweigern bei Fehler

## Beschreibung

Kann kanbanE beim Start nicht sauber anlaufen — der Port aus der Konfiguration ist belegt, eine Migration scheitert, die Datenbank ist nicht erreichbar oder die Konfiguration ist ungültig —, dann endet es mit einem festen Exit-Code ungleich 0, nennt die Ursache in genau einer Zeile und nimmt keine Anfrage an. Eine gescheiterte Migration hinterlässt nichts in der Datenbank, und ein belegter Port wird erkannt, bevor die Datenbank angefasst wird.

Zahlt ein auf: [Vision](R00000-vision.md) — Leitplanken 2 (eine Instanz je Datenbank, Migrationen beim Start), 7 (jede schreibende Aktion eine Transaktion), 11 (Logging) und 13 (von Hand gestartetes CLI-Programm).

## User Stories

Als Betreiber, der kanbanE auf einem Server im LAN von Hand oder per Skript startet,
möchte ich, dass ein Start, der nicht sauber anlaufen kann, mit einem festen Exit-Code und einer Zeile Ursache endet,
damit ich sofort weiß, was zu tun ist, und die Datenbank nie halb migriert zurückbleibt.

### US-1

**Zweite Instanz auf belegtem Port**

- **Gegeben** eine leere Test-Datenbank und eine Konfiguration mit Adresse `127.0.0.1` und Port 51234, den schon ein anderer Prozess hält
- **Wenn** ich `kanbanE --konfiguration <datei>` starte
- **Dann** endet kanbanE mit Exit-Code 4, auf stderr steht `kanbanE: Start verweigert (4): …` mit 51234, und die Datenbank ist danach so leer wie vorher

### US-2

**Gescheiterte Migration**

- **Gegeben** eine Test-Datenbank, in der schon eine leere Tabelle `dbo.Schemamigration` ohne die Spalte `DauerMs` steht, und ein freier Port
- **Wenn** ich kanbanE starte
- **Dann** endet kanbanE mit Exit-Code 3, auf stderr steht `0001_schemamigration.sql` mit einer Ursache, die Tabelle hat danach 0 Zeilen, und der Port nimmt keine Verbindung an

### US-3

**Datenbank nicht erreichbar**

- **Gegeben** eine Konfiguration, deren Datenbank auf einen Server-Port ohne Dienst zeigt, mit dem Passwort „Marke-XY-42“ in der Verbindungszeichenkette
- **Wenn** ich kanbanE starte
- **Dann** endet kanbanE mit Exit-Code 5 und einer Zeile Ursache, und „Marke-XY-42“ erscheint weder auf stderr noch auf stdout

### US-4

**Ungültige Konfiguration**

- **Gegeben** eine Konfigurationsdatei ohne den Schlüssel `port`
- **Wenn** ich kanbanE starte
- **Dann** endet kanbanE mit Exit-Code 2, die Zeile auf stderr nennt den Schlüssel `port`, und es meldet keine Bereitschaft

## Funktionale Anforderungen

- Jeder verweigerte Start endet mit einem Code aus der festen Liste von ADR-0011: 1 unerwartet, 2 Konfiguration, 3 Migration, 4 Port, 5 Datenbank nicht erreichbar.
- Je verweigertem Start steht genau eine Zeile `kanbanE: Start verweigert (<code>): <text>` auf stderr und eine Logzeile `start.verweigert code=<code>` im Protokoll.
- Der Port aus der Konfiguration wird geprüft, bevor die Datenbank geöffnet wird; kanbanE weicht nie auf einen anderen Port aus (F11).
- Vor der ersten Migration prüft kanbanE alle ausstehenden Migrationen auf eigene Transaktionssteuerung und alle eingespielten auf eine veränderte Prüfsumme; ein Treffer verweigert den Start, ohne dass eine Migration läuft.
- Eine Migration wird ganz oder gar nicht eingespielt; vorher eingespielte Migrationen bleiben stehen.
- Solange ein Schritt vor dem Öffnen des Ports scheitert, öffnet kanbanE keinen Port.

## Nicht-funktionale Anforderungen

- Sicherheit: Meldungszeile und Protokoll enthalten nie die Verbindungszeichenkette oder ein Passwort.
- Betrieb: Exit-Codes werden nie umnummeriert; neue Ursachen kommen am Ende der Liste dazu (ADR-0011).

## Akzeptanzkriterien

Vorgeschlagene Testebene je Kriterium in Klammern; die endgültige Ebene nennt der entwickler im Bericht. „Echtes Programm“ heißt: Akzeptanztest gegen das gestartete Programm auf eigener Test-Datenbank.

### Port

- [ ] Gegeben eine leere Test-Datenbank und eine Konfiguration mit Adresse `127.0.0.1` und Port P, den ein anderer Prozess hält, wenn kanbanE startet, dann endet es mit Exit-Code 4, die Zeile auf stderr nennt P, in der Datenbank steht danach keine Tabelle (keine Migration lief), und die Ausgabe enthält keine Zeile `start.bereit`. (Akzeptanztest, echtes Programm; Port-Vorprobe zusätzlich als Integrationstest)

### Migration

- [ ] Gegeben eine Test-Datenbank, in der vor dem Start eine leere Tabelle `dbo.Schemamigration` ohne die Spalte `DauerMs` steht, und ein freier Port P, wenn kanbanE startet, dann endet es mit Exit-Code 3, die Zeile auf stderr nennt `0001_schemamigration.sql` und eine nicht leere Ursache, die Tabelle hat danach 0 Zeilen, P nimmt danach keine Verbindung an, und die Ausgabe enthält keine Zeile `start.bereit`. (Akzeptanztest, echtes Programm)
- [ ] Gegeben die ausstehenden Migrationen 0901 (legt Tabelle `A` an) und 0902 (legt Tabelle `B` an, das zweite Statement scheitert), wenn sie eingespielt werden, dann scheitert der Lauf mit Code 3 und dem Namen von 0902, `A` und die Journalzeile von 0901 stehen in der Datenbank, `B` und eine Journalzeile von 0902 nicht — für die Fehlerarten Fehler mitten im Batch, `THROW` unter `XACT_ABORT`, Syntaxfehler und Verweis auf eine fehlende Tabelle. (Integrationstest Einspielwerk)
- [ ] Gegeben die ausstehenden Migrationen 0901 (gültig) und 0902 mit `COMMIT` im Text, wenn eingespielt werden soll, dann wird der Start mit Code 3 verweigert, die Ursache nennt 0902 und „Transaktionssteuerung“, und 0901 steht nicht im Journal; dasselbe gilt für `ROLLBACK` und `BEGIN TRAN`, während `COMMIT` nur in einem Kommentar die Migration nicht aufhält. (Integrationstest Einspielwerk; Erkennung zusätzlich als Unit-Test)
- [ ] Gegeben eine Datenbank, deren Journal für `0001_schemamigration.sql` eine andere Prüfsumme trägt als die Datei im Programm, und eine ausstehende Migration 0901, wenn eingespielt werden soll, dann wird der Start mit Code 3 verweigert, die Ursache nennt `0001_schemamigration.sql` und „verändert“, und 0901 steht nicht im Journal. (Integrationstest Einspielwerk; Vergleich zusätzlich als Unit-Test)

### Datenbank

- [ ] Gegeben eine Konfiguration, deren Datenbank auf einen Server-Port ohne Dienst zeigt und deren Verbindungszeichenkette das Passwort „Marke-XY-42“ enthält, wenn kanbanE startet, dann endet es mit Exit-Code 5, auf stderr steht eine Zeile mit nicht leerer Ursache, und weder stderr noch stdout enthalten „Marke-XY-42“ oder die Verbindungszeichenkette. (Akzeptanztest, echtes Programm; Positivkontrolle: die Konfigurationsdatei des Tests enthält „Marke-XY-42“)

### Konfiguration

- [ ] Gegeben eine Konfiguration ohne Schlüssel `port` bzw. mit `port` = `70000`, wenn kanbanE startet, dann endet es mit Exit-Code 2, die Zeile auf stderr nennt den Schlüssel `port`, und die Ausgabe enthält keine Zeile `start.bereit`. (Akzeptanztest für `port` fehlt; beide Varianten und `datenbank` fehlt als Unit-Test)

### Meldung

- [ ] Gegeben die Fehlerlagen der Kriterien Port, Migration (am Programm), Datenbank und Konfiguration, wenn kanbanE jeweils startet, dann steht auf stderr genau eine Zeile der Form `kanbanE: Start verweigert (<code>): <text>` mit dem Exit-Code als `<code>`, und die Ausgabe enthält die Logzeile `start.verweigert code=<code>`. (Akzeptanztest, Abtastung über alle vier Lagen)
- [ ] Gegeben ein Fehler beim Start, der keiner der Ursachen 2 bis 5 zugeordnet ist, wenn kanbanE den Ausgang bildet, dann ist der Exit-Code 1 und die Meldung genau eine Zeile `kanbanE: Start verweigert (1): …` ohne Stapelspur. (Unit-Test der Abbildung)

## Betroffene Verzeichnisstruktur

- Einstieg: `Source/KanbanE.Web/Program.cs` — dünner Adapter (ein `try`, Rückgabe des Exit-Codes, Filter auf `AddressInUseException`).
- Topic `Start`: `Source/KanbanE.BL/Start/` (Startcode, Startverweigerung, Startausgang, Startvoraussetzungen mit Port-Vorprobe), [A00023](../Dokumentation/Architektur/A00023-start.md).
- Geänderte Topics: `Source/KanbanE.BL/Konfiguration/`, `Source/KanbanE.BL/Migrationen/`, `Source/KanbanE.BL/Datenzugriff/`.
- Tests: `Source/KanbanE.BL.Tests/Start/`, `…/Migrationen/`, `…/Konfiguration/`; `Source/KanbanE.BL.IntegrationTests/Start/`, `…/Migrationen/`, `…/Datenzugriff/`; `Source/KanbanE.AcceptanceTests/` (`Testfaelle/`, `Testsprache/`, `Testumgebung/`).

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (B0050–B0060); welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler. Reihenfolge nach ADR-0011, Abschnitt 3.

1. **Programmstart** (`Program.cs`, B0058)
   - 1.1 Konfiguration lesen und prüfen → sonst Code 2 (B0051)
   - 1.2 (Zertifikate sicherstellen → Code 2 — kommt mit I0003, siehe Abhängigkeiten)
   - 1.3 Port-Vorprobe: Endpunkt binden und sofort freigeben → sonst Code 4 (B0052)
   - 1.4 Migrationen einspielen (B0057)
     - 1.4.1 Datenbank öffnen → sonst Code 5 (B0056)
     - 1.4.2 Journal lesen, ausstehende bestimmen (bestehend, B0003)
     - 1.4.3 vorprüfen: Transaktionssteuerung (B0053), Prüfsummen → sonst Code 3 (B0054)
     - 1.4.4 je Migration in einer Transaktion einspielen → jede Ausnahme wird Code 3 mit Migrationsname (B0055)
   - 1.5 Kestrel starten; `IOException` mit `AddressInUseException` → Code 4
   - 1.6 `catch`: `Startausgang` bildet Code und Zeile (B0050) → stderr, Logzeile `start.verweigert`, Rückgabe des Codes
2. **Akzeptanztest** (B0059, B0060)
   - 2.1 Fehlerlage herstellen: Port halten, `dbo.Schemamigration` ohne `DauerMs` vorlegen, unerreichbarer Server mit kurzer Verbindungszeit, Konfiguration ohne `port`
   - 2.2 Programm starten, Prozessende abwarten, Exit-Code und stderr lesen, Journal bzw. Tabellen lesen

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** `Program.cs` (Startreihenfolge, A00003 nach ADR-0011 geändert); `MigrationenEinspielen` (Einspielwerk); Testumgebung des Akzeptanztest-Projekts (A00014).

- `Startcode` (Aufzählung) — feste Liste 0–5 nach ADR-0011.
- `StartVerweigertException` (Ausnahme) — Code und Text; geworfen von Konfiguration, Port-Vorprobe, Datenzugriff und Migrationen.
- `Startausgang` (DTO, immutable) + Abbildung (Operation, pur) — Ausnahme → Code und eine Zeile; Unbekanntes → 1.
  - `static Startausgang Abbilden(Exception ausnahme)`
- `Startvoraussetzungen` (Einstieg) — heute nur die Port-Vorprobe.
  - `void Pruefe(Konfiguration konfiguration)`
- `IPortprobe` (Interface, eine Ableitung über Sockets; Interface nach C03 als API-Klasse) — bindet den Endpunkt und gibt ihn frei.
- `Transaktionssteuerung` (Operation, pur) — findet `BEGIN TRAN`, `COMMIT`, `ROLLBACK`, `SAVE TRAN` außerhalb von Kommentaren.
- `MigrationenVorpruefen` (Operation, pur) — ausstehende und eingespielte Migrationen → frei oder Verweigerung mit Name.

### Änderungen an bestehenden Klassen

- `KonfigurationLeser.Lies` wirft `StartVerweigertException` (Code 2) statt `InvalidOperationException`.
- `MigrationEinspielen.EinspielenAsync` übersetzt jede Ausnahme nach dem Rollback in Code 3 mit Migrationsname und erster Zeile des Fehlers.
- `MigrationenEinspielen.EinspielenAsync` öffnet über eine Stelle, die Code 5 wirft, und ruft die Vorprüfung vor der ersten Migration.
- `Program.cs`: Port-Vorprobe vor den Migrationen, `try`/`catch` mit Rückgabe des Exit-Codes.
- `Programmprozess` (Akzeptanztests): Prozessende abwarten, Exit-Code und stderr lesbar.

Artboard: entfällt — D0001 Betrieb und Start hat keinen Bildschirm.

## Tests

Nach Skill `test-pyramide` und der Regel „Interactor je Interaction, E2E nur für den Hot Path“: der Programmstart ist hier selbst das Verhalten (Exit-Code und stderr gibt es nur am Prozess), deshalb laufen Port, Migration am Programm, Datenbank, Konfiguration und Meldung als Akzeptanztest gegen das echte Programm; „nicht teilweise“, Transaktionssteuerung und Prüfsumme als Integrationstest gegen das Einspielwerk mit synthetischen Migrationen. Kein Browser.

**Kandidaten für Unit Tests (pure Logik nach IOSP):**
- Abbildung Ausnahme → Code und Zeile (je Code, Unbekanntes → 1).
- Erkennung der Transaktionssteuerung (mit Kommentar-Fällen).
- Vorprüfung (Transaktionssteuerung, Prüfsumme) auf gegebenen Listen.
- Konfigurationsprüfung (fehlender Schlüssel, Port außerhalb 1–65535).

**Integration:** Port-Vorprobe mit gehaltenem Port; Datenbank öffnen gegen einen Port ohne Dienst; Einspielwerk mit synthetischen Migrationen gegen eine eigene `kanbanE_Test_`-Datenbank.
**E2E:** die Akzeptanztests am Programm, ohne Haken im Produktionscode (Fehlerlagen entstehen in Datenbank, Port und Konfiguration).

Den Kestrel-Pfad (Port wird zwischen Vorprobe und Binden belegt) erreicht kein deterministischer Akzeptanztest; er ist durch die Probe in ADR-0011 und die kleine Abbildung im Adapter belegt.

## Abhängigkeiten

- Abhängig von: I0001 Gerüst: Programm starten (R00001) — Einspielwerk, Konfiguration, Programmstart und Testumgebung sind gebaut; ADR-0002, ADR-0004, ADR-0011, A00023.
- Parallel: I0003 Nur HTTPS mit eigener Zertifizierungsstelle (R00002) ändert ebenfalls `Program.cs` und wirft Code 2 für Zertifikate; wer als Zweiter nach `main` kommt, setzt den Zertifikatsschritt vor die Port-Vorprobe (ADR-0011, Abschnitt 3) und wirft dort `StartVerweigertException(2)`.
- Blockiert: keine in der WBS (Rückwärtssuche über `Braucht`); die Sonderläufe `--stammzertifikat` (I0005) und `--superadmin-passwort` nutzen dieselbe Exit-Code-Liste.

## Offene Fragen

- Keine an den Betreiber. Für den entwickler (WBS, Offene Fragen): Zeichenkettenliterale in der Erkennung der Transaktionssteuerung — Empfehlung: ausnehmen, wenn es ohne eigenen SQL-Zerleger geht, sonst ablehnen.

## Manuelle Vorbereitungstätigkeiten

- SQL Server `mssql-lokal` auf 127.0.0.1:14330 erreichbar; Zugang aus der Umgebung, nie aus dem Repository.

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser ist der Fehlstart: heute beendet eine unbehandelte Ausnahme das Programm mit einem zufälligen Code, und eine zweite Instanz mit derselben Konfiguration migriert die gemeinsame Datenbank, bevor sie am belegten Port scheitert — gegen Leitplanke 2. Wenn der Port vor der Datenbank geprüft wird, endet dieser häufigste Fehlstart, bevor eine Zeile geschrieben ist. Wenn jede Ausnahme an einer Stelle auf einen festen Code und eine Zeile abgebildet wird, können Betreiber und Skripte die Ursache ohne Protokollsuche unterscheiden. Und weil Migrationen mit eigener Transaktionssteuerung schon vor der ersten Ausführung abgelehnt werden, kann die Transaktion je Migration ihr Versprechen „ganz oder gar nicht“ tatsächlich halten (Probe c, d, e in ADR-0011 zeigt, dass sie es sonst nicht kann). Der Hebel sitzt im Startablauf und im Einspielwerk, weil nur dort alle vier Ursachen zusammenlaufen.

## Missing-Docs

- Verhalten der Port-Vorprobe unter Windows (exklusives Binden, `SO_REUSEADDR`) ist nicht belegt; ADR-0011 hat nur Linux geprüft.

## Notizen

**Verworfene Alternativen** (Umfang des Slice):
- Nur Port und Migration, wie das Fertig-Kriterium sie nennt: verworfen, weil B0002 (Exit 2 der Konfiguration) und B0003 (Prüfsumme) ihren Fehlerpfad ausdrücklich nach I0002 verwiesen haben und eine unerreichbare Datenbank sonst als „Migration gescheitert“ oder Laufzeitabsturz endete.
- Zusätzlich das Fenster zwischen Vorprobe und Binden schließen (Port selbst binden und weiterreichen) und `@@TRANCOUNT` nach jeder Migration prüfen: verworfen nach ADR-0011 (Option C) — unerprobt bzw. ein zweiter Wächter für denselben Fall.

**Gegenbeispiele (Drei Amigos, nach Empfehlung entschieden):**
- `port` = 0, 65535, 65536: Grenzfälle der Konfigurationsprüfung, Unit-Tests des entwicklers; kein eigenes Kriterium.
- Port auf `0.0.0.0` gehalten, Konfiguration `127.0.0.1`: Grenzfall des entwicklers für die Port-Vorprobe.
- Folge von Migrationen als Ganzes atomar: verworfen — „nicht teilweise“ gilt je Migration (ADR-0011, Abschnitt 4); als Kriterium aufgenommen, dass die vorherige stehen bleibt.

**Außerhalb dieses Slices:** Zertifikatsfehler mit Code 2 (I0003, R00002), Protokoll in Datei und Stufen (I0006), Windows-Programm (I0011).

**Umfang:** I0002: 11 Bubbles — 8 Standardmuster (2h), 3 unklar (2–4h): 22–28h, ungemessen (0 von 11 Werten belegt, Richtwerte).
