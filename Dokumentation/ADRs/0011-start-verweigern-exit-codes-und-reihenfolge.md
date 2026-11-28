# ADR-0011: Start verweigern — Exit-Codes als feste Liste, Port vor Migrationen, Migrationen ohne eigene Transaktionssteuerung

**Status**: Akzeptiert
**Datum**: 2026-11-28
**Entscheider**: Claude (autonom, architekt, Auftrag Betreiber, Karte #2)
**Kontext-Anforderung**: — (Vision Leitplanken 7 und 11; WBS I0002; R00001 „Start“, R00002 Exit-Code 2)
**Erprobt durch**: Probe 2026-11-28, .NET 10.0.100, `Microsoft.Data.SqlClient` 6.0.2 (Version der BL), lokaler SQL Server, Wegwerf-Datenbank `kanbanE_Test_<Guid>`; Probeprogramm nicht im Repository, Ergebnisse unten

## Kontext

I0002 verlangt: scheitert eine Migration oder ist der Port aus der Konfiguration belegt, endet `kanbanE` mit Exit-Code ungleich 0, ohne eine Anfrage anzunehmen; die Meldung nennt die Migration mit ihrem Fehler bzw. den Port; die gescheiterte Migration ist nicht teilweise eingespielt.

Schon entschieden: Exit 2 für ungültige Konfiguration und Zertifikatsfehler (ADR-0004, ADR-0008, R00002), Exit 3 für eine gescheiterte Migration (ADR-0002), Exit 4 für einen belegten Port (ADR-0004), je Migration eine Transaktion mit Journalzeile (ADR-0002). Offen sind drei Dinge, die dort nicht stehen und die mehr als I0002 prägen (jeder spätere Sonderlauf und jeder Start hängt daran):

1. **Die Liste ist nicht vollständig.** Eine unerreichbare Datenbank und jede unerwartete Ausnahme haben keinen Code; ein unbehandelter Fehler beendet das Programm mit einem Wert, den die Laufzeit wählt, nicht das Haus.
2. **Reihenfolge Port ↔ Migrationen.** A00003 nennt „Migrationen → Port öffnen“. Kestrel meldet einen belegten Port erst beim Binden (Probe unten), also nach den Migrationen. Das häufigste Muster eines belegten Ports ist die zweite Instanz mit derselben Konfiguration; sie würde zuerst die gemeinsame Datenbank migrieren (Leitplanke 2: eine Instanz je Datenbank), mit einer neueren Programmversion sogar unter der laufenden älteren.
3. **Reicht „je Migration eine Transaktion“ für „nicht teilweise eingespielt“?** Das hängt vom Inhalt der Datei ab (Probe unten: nein, wenn die Datei die Transaktion selbst steuert).

## Probe (Belege)

Der Läufer wurde nachgebaut wie `SqlVerbindung.InTransaktionAsync` (BeginTransaction, Batch, Commit, bei Ausnahme Rollback) und mit neun Migrationsinhalten gefahren; „Reste“ zählt die Tabellen, die nach dem Lauf in der Datenbank stehen.

| Inhalt der Migration | Ergebnis | Reste |
|---|---|---|
| a) `CREATE TABLE`, dann `INSERT … 1/0`, dann zweites `CREATE TABLE` (Fehler mitten im Batch, ohne `XACT_ABORT`) | `SqlException` | 0 |
| b) `SET XACT_ABORT ON`, `CREATE TABLE`, `THROW` | `SqlException` | 0 |
| g) Syntaxfehler im zweiten Statement | `SqlException` | 0 |
| h) Verweis auf fehlende Tabelle | `SqlException` | 0 |
| i) `CREATE DATABASE` in der Transaktion | `SqlException` (nicht erlaubt) | 0 |
| c) eigenes `COMMIT` im Skript | **`InvalidOperationException`** (Transaktion beendet) | **2** — teilweise eingespielt, kein Journal |
| e) eigenes `ROLLBACK` im Skript | **`InvalidOperationException`** | **1** — Rest nach dem Rollback eingespielt, kein Journal |
| d) `BEGIN TRAN` ohne `COMMIT` | **kein Fehler** gemeldet; nach Schließen der Verbindung nichts eingespielt, auch kein Journal | 0, aber der Läufer hielt es für gelungen |
| f) `TRY/CATCH`, das den Fehler schluckt | kein Fehler, Rest steht | 1 — Absicht des Autors, nicht des Läufers |

Konfliktobjekt für den Prozesstest: eine Tabelle `dbo.Schemamigration` mit allen Spalten außer `DauerMs`, leer — `0001_schemamigration.sql` überspringt das `CREATE TABLE`, der Journaleintrag scheitert mit „Invalid column name 'DauerMs'“, nichts bleibt zurück (0 Journalzeilen). Damit lässt sich der Fehlerpfad am echten Programm erzeugen, ohne einen Haken in der Produktion.

Kestrel, belegter Port (`app.RunAsync("http://127.0.0.1:<port>")`, Port von einem `TcpListener` gehalten): `System.IO.IOException: Failed to bind to address http://127.0.0.1:<port>: address already in use.` mit `InnerException` `Microsoft.AspNetCore.Connections.AddressInUseException`; `ApplicationStarted` wird nicht ausgelöst. Eine Vorprobe, die denselben Endpunkt mit `TcpListener` bindet und gleich wieder freigibt: belegt → `SocketException AddressAlreadyInUse`; frei → Kestrel bindet unmittelbar danach (läuft). Nur Linux geprüft.

## Optionen

### Reihenfolge Port ↔ Migrationen

**A: Port erst beim Binden von Kestrel (nach den Migrationen); nur den Fehler abfangen.**
- Stärke: kein zweiter Prüfpunkt, kein Rennen zwischen Prüfung und Binden.
- Schwäche: eine zweite Instanz auf derselben Datenbank migriert, bevor sie am Port scheitert.

**B: Vorprobe (binden und freigeben) vor den Migrationen; den Kestrel-Fehler zusätzlich abfangen.** Gewählt.
- Stärke: der häufige Fall (Instanz läuft schon) endet, bevor die Datenbank angefasst wird; billig (Probe: Sockets, Millisekunden); beide Wege enden mit Exit 4.
- Schwäche: zwischen Vorprobe und Binden liegt ein Fenster — dort ist der Kestrel-Fehler die maßgebliche Stelle, und dann sind die Migrationen schon gelaufen; Windows-Verhalten der Vorprobe ist nicht geprüft.

**C: Den Port selbst binden und die Verbindung an Kestrel weiterreichen (kein Fenster).**
- Stärke: Prüfung und Binden sind derselbe Akt.
- Schwäche: nicht erprobt; Übergabe eines Handles, TLS (ADR-0005) und Windows-Verhalten sind offen; für einen Randfall zu viel Neuland.

### „Nicht teilweise eingespielt“

**A: Nur die Transaktion je Migration (ADR-0002).**
- Stärke: nichts Neues zu bauen; deckt a, b, g, h, i.
- Schwäche: c, d, e (Probe) brechen die Klammer; d meldet sogar Erfolg.

**B: Dazu eine Vorprüfung aller ausstehenden Migrationen, bevor die erste läuft.** Gewählt.
- Stärke: Transaktionssteuerung (`BEGIN TRAN`, `COMMIT`, `ROLLBACK`, `SAVE TRAN`) im Skript wird abgelehnt, bevor irgendeine Migration (auch eine vorhergehende, gültige) ausgeführt wird; dieselbe Stufe prüft die Prüfsumme gegen das Journal (ADR-0002) — beides ist „Start verweigert, Datenbank unverändert“.
- Schwäche: eine Textprüfung sieht dynamisches SQL (`EXEC('COMMIT')`) nicht.

**C: B und zusätzlich nach jeder Migration `@@TRANCOUNT = 1` prüfen, sonst Fehler.**
- Stärke: fängt auch das dynamische SQL.
- Schwäche: ein zweiter Wächter für denselben Fall; erst nötig, wenn jemand dynamisches SQL mit Transaktionssteuerung schreibt — dann nachrüsten.

### Exit-Codes

**A: 0 und 1.** Stärke: einfach. Schwäche: Skripte und Tests unterscheiden Port, Datenbank und Migration nicht; ADR-0002/0004 haben schon 2–4 festgelegt.

**B: Feste, nummerierte Liste in einem Typ, nie umnummeriert.** Gewählt. Stärke: ein Ort, den Test und Skript lesen; Erweiterung nur am Ende. Schwäche: jede neue Ursache braucht eine Entscheidung (gewollt).

**C: Freie Codes je Fundstelle.** Stärke: keine Abstimmung. Schwäche: Drift, doppelte Nummern (R00002 und ADR-0004 haben die 2 bereits unabhängig benannt).

## Entscheidung

**Gewählt: B / B / B.**

**1. Exit-Codes** (Typ `Startcode` im Topic `Start` der BL; Werte nie ändern, neue am Ende; Sonderläufe `--stammzertifikat` und `--superadmin-passwort` nutzen dieselbe Liste):

| Code | Ursache | Quelle |
|---|---|---|
| 0 | normales Ende | — |
| 1 | unerwarteter Fehler beim Start (alles, was kein eigener Code ist) | neu |
| 2 | Konfiguration ungültig oder Zertifikate nicht anlegbar/ladbar | ADR-0004, ADR-0008, R00002 |
| 3 | Migration gescheitert, abgelehnt oder verändert (Prüfsumme) | ADR-0002 |
| 4 | Port belegt | ADR-0004 |
| 5 | Datenbank nicht erreichbar (Verbindung, Anmeldung) | neu |

„Datenbank-Verbindung vorhanden“ in ADR-0004 heißt: der Schlüssel ist gesetzt (Code 2); ob sie trägt, entscheidet erst der Läufer (Code 5).

**2. Meldung.** Je Startfehler genau eine Zeile auf stderr: `kanbanE: Start verweigert (<code>): <text>`; dazu eine Logzeile `start.verweigert code=<n>` (Leitplanke 11). Der Text enthält nie die Verbindungszeichenkette oder ein Passwort. Texte: `Migration 0007_boards.sql gescheitert: <erste Zeile der Fehlermeldung>` · `Migration 0003_x.sql abgelehnt: enthält Transaktionssteuerung (COMMIT)` · `Migration 0001_schemamigration.sql verändert: Prüfsumme weicht vom Journal ab` · `Port 51234 auf 127.0.0.1 ist belegt` · `Datenbank nicht erreichbar: <erste Zeile der Fehlermeldung>`. Tests prüfen Migrationsname, Portnummer und „Ursache nicht leer“, nie den Wortlaut einer Serverfehlermeldung (Sprache des Servers).

**3. Reihenfolge beim Start**: Konfiguration lesen und prüfen (2) → Zertifikate sicherstellen (2) → **Port-Vorprobe (4)** → Datenbank öffnen (5) → Migrationen vorprüfen (3) → Migrationen einspielen (3) → Kestrel starten; dort `IOException` mit `AddressInUseException` → ebenfalls 4 → `start.bereit`. Kein Port wird geöffnet, solange ein früherer Schritt scheitert. Jede Ausnahme im Läufer, nicht nur `SqlException`, wird zu „Migration <name> gescheitert“ (Probe c, e: `InvalidOperationException`).

**4. Nicht teilweise.** Je Migration eine Transaktion bleibt (ADR-0002). Zusätzlich: **Migrationsdateien enthalten keine Transaktionssteuerung** (neben „kein `GO`“), und der Läufer prüft **vor der ersten Ausführung** alle ausstehenden Dateien auf Transaktionssteuerung (Wortgrenze, Zeilen- und Blockkommentare ausgenommen) und gegen das Journal auf geänderte Prüfsummen; ein Treffer verweigert den Start (3), ohne dass eine Migration lief. Eine Folge von Migrationen ist nicht als Ganzes atomar: Migration 7 bleibt eingespielt, wenn Migration 8 scheitert — „nicht teilweise“ gilt je Migration.

Bewusst in Kauf genommen: das Fenster zwischen Vorprobe und Binden (der Kestrel-Fehler fängt es mit demselben Code, aber nach den Migrationen); dynamisches SQL mit Transaktionssteuerung entgeht der Vorprüfung (Option C wäre der Ausbau); die Vorprobe ist nur unter Linux belegt; der Kestrel-Pfad lässt sich nicht deterministisch im Akzeptanztest erzeugen (das Fenster ist zufällig), er ist durch die Probe und eine kleine Abbildung belegt.

## Konsequenzen

**Positiv:**
- Eine zweite Instanz mit derselben Konfiguration endet mit Exit 4, bevor sie die Datenbank anfasst — am Prozess prüfbar: Journal unverändert.
- Skripte und Tests unterscheiden jede Startursache am Exit-Code; die Liste steht an einem Ort.
- Eine gescheiterte Migration lässt nichts zurück, und Dateien, die das verhindern könnten, kommen gar nicht erst zur Ausführung.

**Negativ / Inkauf zu nehmen:**
- Eine weitere Autorenregel für Migrationen (keine eigene Transaktionssteuerung) und ein weiterer Baustein (Topic `Start`).
- A00003 ändert den Ablauf: Port-Vorprobe vor den Migrationen.

**Festlegungen, die dazugehören:**
- Topic `Start` in `KanbanE.BL` ([A00023](../Architektur/A00023-start.md)): `Startcode`, `StartVerweigertException` (Code, Zeile), `Startausgang` (reine Abbildung Ausnahme → Code und Zeile; alles Unbekannte → 1), Einstieg `Startvoraussetzungen` mit der Port-Vorprobe als API-Klasse mit Interface (C03). `Program.cs` bleibt Adapter: ein `try`, ein `catch` auf `StartVerweigertException` und eines auf alles Übrige, die Rückgabe ist der Exit-Code; die einzige Webkenntnis ist der Filter auf `AddressInUseException`.
- `KonfigurationLeser`, Zertifikate und der Läufer werfen `StartVerweigertException` mit ihrem Code statt `InvalidOperationException`.
- Tests (je einmal rot gewesen): Unit — Abbildung je Code und Zeile, Vorprüfung auf Transaktionssteuerung (mit `COMMIT` im Kommentar ohne Treffer); Integration — synthetische Migration mit zwei Statements, das zweite scheitert: Tabelle des ersten fehlt und Journal leer (Varianten a, b, g, h, i der Probe); Skript mit `COMMIT`, `ROLLBACK`, `BEGIN TRAN` wird abgelehnt, **bevor** eine vorangehende gültige Migration läuft; Akzeptanz am Programm — belegter Port (der Test hält ihn) auf leerer Datenbank: Exit 4, stderr nennt den Port, Journal leer; Journaltabelle ohne `DauerMs` (Probe): Exit 3, stderr nennt `0001_schemamigration.sql`, kein Port geöffnet; unerreichbare Datenbank: Exit 5.

## Quellen / Bezuege

- Vision Leitplanken 2, 7, 11; WBS I0002; R00001 (Außerhalb: I0002), R00002 (Exit 2)
- [ADR-0002](0002-datenzugriff-und-migrationen.md), [ADR-0004](0004-konfiguration.md), [ADR-0005](0005-https-mit-eigener-ca.md), [ADR-0008](0008-zertifikatsablage-san-liste-und-treiberpruefung.md), [ADR-0009](0009-solution-nach-hausvorlage-bl-nach-topics.md)
- `Source/KanbanE.BL/Datenzugriff/SqlVerbindung.cs` (`InTransaktionAsync`), `Source/KanbanE.BL/Migrationen/`, `Source/KanbanE.Web/Program.cs`
