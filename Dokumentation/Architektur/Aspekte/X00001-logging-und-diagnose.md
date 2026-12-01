---
id: X00001
name: Logging und Diagnose
art: Aspekt
geltung: Makro
befund: Einheitlich
hausantwort: "Serilog mit eigenem JSON-Zeilenformatierer, tägliche und größenbegrenzte Dateirotation (ADR-0006)"
betrifft:
  - A00002
  - A00003
  - A00005
  - A00036
  - A00037
herkunft: dialog
quellen:
  - Source/KanbanE.Web/Protokoll/
  - Dokumentation/ADRs/0006-logging-mit-serilog.md
  - Dokumentation/ADRs/0017-protokollzeile-ereignisname-abweisung-und-geheimnisse.md
---

# Logging und Diagnose

## Hausantwort

Eine zentrale Protokollquelle für das ganze Programm, hier Serilog mit eigener Zeilenform ([ADR-0006](../../ADRs/0006-logging-mit-serilog.md)). Keine Protokollzeile entsteht in der Fachlogik aus einer eigenen Datei oder Konsole; alle gehen durch die eine Senke.

## Systemantwort

- Konfiguration: `log-ordner` und `log-stufe` aus der Konfiguration der Instanz ([ADR-0004](../../ADRs/0004-konfiguration.md)).
- Eine Middleware im Host setzt je Anfrage die Felder `anfrage` (aus `HttpContext.TraceIdentifier`), nach der Auflösung `person` und `benutzer`; die Zeile nennt `zeit` mit Versatz, `stufe`, `ereignis`, `nachricht` und die Felder der Anfrage.
- Abgewiesene Anfragen nennen nur `status`, `grund`, `methode`, `pfad` (ADR-0017); Rumpf, Passwörter und Keys erscheinen nie (Leitplanke 11).
- Rotation täglich und ab 50 MB, 30 Tage Aufbewahrung nach Namensdatum, keine Anzahlgrenze ([ADR-0034](../../ADRs/0034-protokoll-rotieren-und-aufraeumen-serilog-mittel-mit-wert-fuer-die-anzahl-aus-dem-namen-datierte-aufbewahrung-ordnerrechte-beim-anlegen-und-uhr-ueber-die-testklappe-der-senke.md)).
- Fluten werden als Episode zusammengefasst, lange Transaktionen über der Schwelle mit Dauer gemeldet (I0008).
- `GET /api/instanz` meldet zusätzlich den Zustand von Datenbank und Ablageordner (I0009).

## Abweichungen

Ist: Konsole mit Textformat, 20 Zeilen mit Ereignisnamen als Vorlagentext, keine Datei, keine Kennung, keine Zeile für die 401 (Stand `main`). Soll: [ADR-0017](../../ADRs/0017-protokollzeile-ereignisname-abweisung-und-geheimnisse.md) konkretisiert ADR-0006 — Ereignisname ist das erste Wort der Vorlage, eine Middleware schreibt `anfrage.abgewiesen`, Geheimnisse bleiben durch Bauart draußen ([A00036](../A00036-protokollzeile.md), [A00037](../A00037-abweisungsprotokoll.md)); I0006 baut das.

## Offene Fragen

- Keine.

## Notizen / Quellen

Probe: `~/.cache/software-factory/kanbanE/target-1-arch/probe-serilog/` (Rotation, Felder, `Enrich.FromLogContext()` als Pflicht). Durchsetzung: Der Entwickler baut I0006 als Test zuerst — eine 401-Anfrage mit Marke im Rumpf und Key im Kopf, danach im Log nach beidem suchen.
