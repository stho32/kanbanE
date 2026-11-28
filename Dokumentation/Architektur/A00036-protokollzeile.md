---
id: A00036
name: Protokollzeile
code: KanbanE.Web/Protokoll
ebene: Komponente
eltern: A00003
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/Protokoll/
  - Source/KanbanE.Web/Program.cs
verwandt:
  - A00017
  - A00037
domaene: []
---

# Protokollzeile

## Verantwortung

Die Komponente baut aus Konfiguration (`log-ordner`, `log-stufe`) den Serilog-Logger mit Konsolen- und Dateisenke und schreibt jeden Eintrag als eine JSON-Zeile mit `zeit` samt Versatz, `stufe`, `ereignis`, `nachricht` und den flachen, kleingeschriebenen Feldern.

## Schnittstellen

- eingehend: `Program.cs` — Start-Logger (nur Konsole), nach der Konfiguration der volle Logger (`Protokollaufbau.Baue(konfiguration)`)
- eingehend: `Log.*` von überall im Host mit Vorlagen, deren erstes Wort der Ereignisname ist ([ADR-0017](../ADRs/0017-protokollzeile-ereignisname-abweisung-und-geheimnisse.md))
- ausgehend: Konsole und Datei `<log-ordner>/kanbanE-<yyyyMMdd>.json`; Rotation und Aufbewahrung gehören I0007

## Abhaengigkeiten

- [A00017 Konfiguration](A00017-konfiguration.md) — `log-ordner`, `log-stufe`
- Serilog 4.4.0, Serilog.Sinks.Console 6.1.1, Serilog.Sinks.File 7.0.0

## Entscheidungen

- [ADR-0006: Logging mit Serilog](../ADRs/0006-logging-mit-serilog.md) — Akzeptiert
- [ADR-0017: Protokollzeile bauen](../ADRs/0017-protokollzeile-ereignisname-abweisung-und-geheimnisse.md) — Akzeptiert, 2026-11-28

## Offene Fragen

- Keine.

## Notizen / Quellen

Der Formatierer ist eine Klasse (etwa 50 Zeilen, Vorlage in der Probe von ADR-0006); Konsole und Datei teilen ihn. Stufen: `Debug`, `Information`, `Warning`, `Error`. Die Zeile trägt nie Rumpf, Kopf oder Passwort (Leitplanke 11) — Durchsetzung im Test der Abweisung ([A00037](A00037-abweisungsprotokoll.md)).
