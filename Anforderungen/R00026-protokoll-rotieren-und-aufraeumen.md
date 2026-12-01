---
id: R00026
status: Neu
datum: 2026-12-01
---

# R00026: Protokoll rotieren und aufräumen

## Beschreibung

kanbanE beginnt eine neue Protokolldatei, sobald die aktuelle 50 MB erreicht oder ihr Tag endet, ohne dass dabei eine Zeile verloren geht. Beim Öffnen einer Datei (Start, Tages- oder Größenwechsel) entfernt es eigene Protokolldateien, deren Namensdatum 30 oder mehr Tage zurückliegt; jüngere eigene Dateien und fremde Dateien im Log-Ordner bleiben, gleich wie viele es sind. Einen Log-Ordner, den kanbanE selbst anlegt, legt es unter Linux nur für Besitzer und Gruppe zugänglich an.

Zahlt ein auf: [Vision](R00000-vision.md) — Leitplanke 11 („Rotation täglich und zusätzlich ab 50 MB, Aufbewahrung 30 Tage“).

### Domänenbezug
- [Protokoll](../Dokumentation/Domaenenwissen/D00023-protokoll.md)
- [Protokollzeile](../Dokumentation/Domaenenwissen/D00024-protokollzeile.md)

## User Stories

Als Betreiber, der kanbanE im LAN dauerhaft laufen lässt und im Fehlerfall das Protokoll im Log-Ordner liest,
möchte ich, dass die Protokolldateien handlich bleiben und nach 30 Tagen von selbst verschwinden,
damit der Log-Ordner die Platte nicht füllt, keine Datei still aufhört zu wachsen und ich die Zeilen der letzten Wochen vollständig finde.

„Tag T“ ist der Tag, an dem das Protokoll eine Datei öffnet (Ortszeit der Instanz); das Datum einer Datei ist das Datum in ihrem Namen `kanbanE-<JJJJMMTT>[_<nnn>].json`, nie ihre Schreibzeit.

### US-1

**Neue Datei ab 50 MB, keine Zeile geht verloren**

- **Gegeben** am 2026-12-01 eine Tagesdatei `kanbanE-20261201.json` mit 50 000 000 Byte im Log-Ordner
- **Wenn** kanbanE eine Zeile protokolliert
- **Dann** steht sie in `kanbanE-20261201_001.json`
- **Und** `kanbanE-20261201.json` hat weiter 50 000 000 Byte

### US-2

**Neue Datei je Tag, Altes verschwindet beim Wechsel**

- **Gegeben** die Uhr steht auf 2026-12-01 23:59:00, im Log-Ordner liegen `kanbanE-20261102.json` (29 Tage alt), `kanbanE-20261031.json` (31 Tage alt) und `fremd.json`
- **Wenn** kanbanE um 23:59:00 eine Zeile und um 2026-12-02 00:00:01 eine zweite protokolliert
- **Dann** steht die erste in `kanbanE-20261201.json`, die zweite in `kanbanE-20261202.json`
- **Und** `kanbanE-20261031.json` ist schon nach der ersten Zeile weg, `kanbanE-20261102.json` erst nach der zweiten (dann 30 Tage alt), `fremd.json` bleibt

### US-3

**Log-Ordner nur für Besitzer und Gruppe**

- **Gegeben** unter Linux ein Log-Ordner `<tmp>/log`, den es noch nicht gibt
- **Wenn** kanbanE startet
- **Dann** gibt es `<tmp>/log` mit Modus 750 (`rwxr-x---`)
- **Und** ein schon vorhandener Log-Ordner mit Modus 775 hat danach weiter 775

## Funktionale Anforderungen

- Eine Protokolldatei wird höchstens bis 50 000 000 Byte (50 MB dezimal) begonnen; ist sie so groß, geht die nächste Zeile in `kanbanE-<Tag>_001.json`, dann `_002` usw. Die Zeile, die die Grenze überschreitet, steht noch vollständig in der alten Datei.
- Mit dem ersten Eintrag eines neuen Tages beginnt `kanbanE-<neuer Tag>.json`.
- Beim Öffnen einer Datei werden eigene Dateien mit Namensdatum ≤ Tag T − 30 gelöscht; eine Anzahlgrenze gibt es nicht.
- Gelöscht werden nur Namen der Form `kanbanE-<JJJJMMTT>[_<nnn>].json`.
- Einen fehlenden Log-Ordner legt kanbanE unter Linux mit Modus 750 an; vorhandene Ordner und die Rechte der Dateien (umask) bleiben unverändert.

## Nicht-funktionale Anforderungen

- Betrieb: die Gesamtgröße des Log-Ordners ist nicht begrenzt (30 Tage × beliebig viele 50-MB-Teile); Schutz gegen eine volle Platte ist die Stufe `Information` (Director #7, 2026-12-01, nach Empfehlung des architekt).
- Sicherheit: Leitplanke 11 unverändert — die Zeilen enthalten keine Geheimnisse; Dateien bleiben für die Gruppe lesbar (Betrieb liest Protokolle).

## Akzeptanzkriterien

Vorgeschlagene Testebene je Kriterium in Klammern; die endgültige Ebene nennt der entwickler im Bericht. Kein Browser-E2E: keine Oberfläche, kein Hot Path.

### Wechsel

- [ ] **K1 Grenze 50 MB.** Gegeben am Tag T eine Tagesdatei mit 50 000 000 Byte, wenn eine Zeile protokolliert wird, dann steht sie in `kanbanE-<T>_001.json` und die erste Datei behält 50 000 000 Byte; gegeben stattdessen 49 999 000 Byte, dann steht die Zeile in der ersten Datei und es gibt keine `_001`. (Integration; der Wert im Betrieb, nicht über die Testgrenze)
- [ ] **K2 Keine Zeile verloren.** Gegeben eine Dateigrenze von 2 000 Byte (nur im Test), wenn 40 Zeilen von je über 100 Byte (zusammen über 4 000 Byte) protokolliert werden, dann liegen mindestens drei Dateien `kanbanE-<T>.json`, `_001`, `_002` … im Ordner und enthalten zusammen genau die 40 Zeilen in Schreibreihenfolge, jede gültiges JSON. Rechenbeispiel (Probe planer, Zeilen à rund 148 Byte): 14 + 14 + 12 = 40; eine Datei darf die Grenze um ihre letzte Zeile überschreiten (2 062 Byte). (Integration)
- [ ] **K3 Tageswechsel.** Gegeben die Uhr auf 2026-12-01 23:59:00 und danach auf 2026-12-02 00:00:01, wenn je eine Zeile protokolliert wird, dann steht die erste in `kanbanE-20261201.json` und die zweite in `kanbanE-20261202.json`, und `kanbanE-20261102.json` ist erst nach der zweiten Zeile weg (2026-12-02 − 30 Tage = 2026-11-02). (Integration, Uhr gestellt)

### Aufräumen

- [ ] **K4 Kante 30 Tage, fremde Dateien bleiben.** Gegeben am Tag T = 2026-12-01 die Dateien `kanbanE-20261031.json` (T − 31), `kanbanE-20261101.json` und `kanbanE-20261101_001.json` (T − 30), `kanbanE-20261102.json` (T − 29), `kanbanE-20261126.json` (T − 5), alle mit Schreibzeit heute, dazu `fremd.json`, `kanbanE-x.json`, `kanbanE-20200101.json.bak` und `andere-20200101.json`, wenn kanbanE startet und eine Zeile protokolliert, dann sind die drei Dateien von T − 31 und T − 30 weg und alle übrigen da. (Integration; Daten relativ zu T bilden)
- [ ] **K5 Viele junge Dateien bleiben.** Gegeben am Tag T für jeden der 29 Tage T − 29 bis T − 1 je drei Dateien (`kanbanE-<Tag>.json`, `_001`, `_002`, zusammen 87), wenn kanbanE startet und eine Zeile protokolliert, dann liegen 88 eigene Dateien im Ordner (87 + `kanbanE-<T>.json`). (Integration; Mutanten Anzahlgrenze 31 und 60 machen rot)

### Ordner

- [ ] **K6 Rechte des Log-Ordners.** Gegeben unter Linux ein Log-Ordner, den es noch nicht gibt, wenn kanbanE das Protokoll aufbaut, dann hat der Ordner Modus 750; gegeben ein vorhandener Ordner mit Modus 775, dann hat er danach weiter 775. (Integration, nur Linux; unter Windows übersprungen)

## Betroffene Verzeichnisstruktur

- Logik: `Source/KanbanE.BL/Protokoll/` — `Protokollaufbau` (Senke), `Protokollordner` (Anlegen des Ordners).
- Tests: `Source/KanbanE.BL.IntegrationTests/Protokoll/` — neue Fixture für Rotation und Aufräumen, Testhelfer für die Uhr der Senke.

## Technische Überlegungen

### Ablauf

1. **Protokoll aufbauen** (`Protokollaufbau.Baue(einstellungen)` → interne Überladung mit Dateigrenze `50_000_000`)
   - 1.1 `Protokollordner.Sicherstellen(ordner)` — fehlt der Ordner: unter Linux mit `UnixFileMode` 750 anlegen, sonst wie bisher
   - 1.2 `WriteTo.File(format, muster, rollingInterval: Day, fileSizeLimitBytes: grenze, rollOnFileSizeLimit: true, retainedFileCountLimit: null, retainedFileTimeLimit: 30 Tage)`
2. **Wechsel und Aufräumen** übernimmt die Senke beim Öffnen einer Datei (Start, Tag, Größe); kein eigener Zeitgeber, kein eigener Löschcode, kein eigener Ausdruck für Dateinamen (ADR-0034).

### Grobentwurf

Vorplanung nach WBS (Bubbles B0329–B0332) — welche Bubbles es am Ende werden, entscheidet der entwickler.

- `Protokollaufbau` (Integration, bestehend) — `Logger Baue(Protokolleinstellungen einstellungen)` unverändert öffentlich; neu `internal Logger Baue(Protokolleinstellungen einstellungen, long dateigrenzeInByte)`.
- `Protokollordner` (Operation, bestehend) — `Sicherstellen(string ordner)` legt einen fehlenden Ordner unter Linux mit 750 an.
- Testhelfer `Senkenuhr` (Test, neu) — `Stelle(DateTime zeitpunkt)` per Reflexion auf `Serilog.Sinks.File.Clock.SetTestDateTimeNow(DateTime)`; fehlt Typ oder Methode, scheitert er mit einer Meldung, die den Typnamen nennt.

### Änderungen an bestehenden Klassen

- `Protokollaufbau.Baue` — Parameter der Datei-Senke nach ADR-0034 Festlegung 1; `retainedFileCountLimit: null` **ausdrücklich** (Standard ist 31).
- `Protokollordner.Sicherstellen` — Anlegen mit Modus 750, nur wenn neu.

## Tests

Nach Skill `test-pyramide` und der Regel „Interactor je Interaction, E2E nur für den Hot Path“: alle Kriterien als Integrationstests gegen `Protokollaufbau` mit echtem temporärem Ordner (Fixture `[NonParallelizable]` wie `ProtokollaufbauTests`, Zeilen im Thread der gestellten Uhr). Keine pure Logik neu, daher keine Unit-Tests; kein Akzeptanztest am Programm, kein Browser.

**Bauhinweise für den entwickler:**
- Test zuerst: K5, K4 und K1 sind am heutigen Stand rot (Anzahlgrenze Standard 31, keine Zeitgrenze, 1 GiB) — erst rot zeigen, dann K2, K3, K6.
- Mutanten im Bericht: Anzahlgrenze weggelassen (Standard **31**) → K5 rot; Anzahlgrenze 60 (alter Wert ADR-0006) → K5 rot; `retainedFileTimeLimit` weggelassen → K4 rot; Dateigrenze weggelassen (1 GiB) oder 5 000 000 → K1 rot; Modus weggelassen → K6 rot.
- K1 ohne 50 MB zu schreiben: Tagesdatei mit `FileStream.SetLength` vorbelegen — die Senke zählt die vorhandene Länge mit (Probe planer 2026-12-01: 50 000 000 → `_001`, 49 999 000 → bleibt).
- Uhr über den Testhelfer auf `Serilog.Sinks.File.Clock` (nicht öffentlich, `[ThreadStatic]`); das Aufräumen rechnet mit der gestellten Uhr (Probe planer: Uhr 2025-06-01 23:59 löschte `…0502`, ließ `…0503`, nach 2025-06-02 00:00:01 war `…0503` weg). K4 und K5 brauchen keine Uhr, wenn die Namen relativ zu heute gebildet werden.
- K6: `Directory.CreateDirectory(pfad, UnixFileMode)` setzt den Modus nur am letzten Ordner; mit angelegte Elternordner folgen der umask (Probe planer: 775) — der Test prüft den Log-Ordner selbst.

## Abhängigkeiten

- Abhängig von: R00010 Protokoll schreiben (I0006 — Code auf `main`); ADR-0006, ADR-0017, ADR-0034; Architektur A00036, X00001.
- Blockiert: keine (I0008 Flut und lange Transaktionen protokollieren braucht I0006, nicht I0007).

## Offene Fragen

- Keine. Gesamtgröße entschieden (Director #7, keine Grenze); Auslegung „älter als 30 Tage“, Zeitpunkt und Rechte entschied ADR-0034.

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- Keine. Ein bestehender Log-Ordner mit 775 bleibt; wer ihn enger will, setzt `chmod 750` selbst (ADR-0034, Konsequenzen).

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser: Seit R00010 schreibt kanbanE je Tag eine Datei ohne Größen- und Zeitgrenze; nach Serilog-Standard hört eine Datei bei 1 GiB still auf zu wachsen, und ab dem 32. Teil löscht die Senke auch junge Dateien (Reviews #62, #184, #4, Security-Review #6). Wenn die Senke ab 50 000 000 Byte eine neue Datei beginnt, geht keine Zeile mehr still verloren; wenn sie nur nach dem Namensdatum und ohne Anzahlgrenze aufräumt, bleibt jede Zeile der letzten 29 Tage und alles Ältere verschwindet von selbst. Damit findet der Betreiber im Fehlerfall die Zeilen der letzten Wochen vollständig, ohne den Ordner je von Hand zu leeren. Der Hebel liegt in der Konfiguration der vorhandenen Senke, weil sie Dateinamen, Wechsel und Löschen schon besitzt — ein eigener Löschcode wäre ein zweiter Besitzer derselben Namen (ADR-0034, Option C).

## Missing-Docs

- `Serilog.Sinks.File.Clock` ist nicht öffentlich dokumentiert; Verhalten (Aufräumen und Tageswechsel folgen der gestellten Uhr) nur durch die Proben von architekt und planer am 2026-12-01 mit Serilog.Sinks.File 7.0.0 belegt.

## Notizen

**Verworfene Alternativen** (aus ADR-0034, dort mit Begründung):
- Anzahlgrenze als Plattenschutz (600) — löscht junge Dateien still.
- Rotation von Serilog, Aufräumen selbst — zweiter Besitzer der Dateinamen.
- Eigene Tagesumschaltung mit Uhr — meister eigener Code, verlangt zusätzlich eigenes Aufräumen.

**Außerhalb:** Scheitert das Löschen einer Datei (gesperrt, keine Rechte), meldet die Senke das über `SelfLog` auf stderr (Bestand aus R00010); kein eigenes Kriterium.

**Umfang:** I0007: 4 Bubbles — 3 Standardmuster (2h), 1 unklar (2–4h): 8–10h, ungemessen (0 von 4 Werten belegt, Richtwerte).
