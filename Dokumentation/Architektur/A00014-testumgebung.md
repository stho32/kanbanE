---
id: A00014
name: Testumgebung
code: KanbanE.AcceptanceTests/Testumgebung
ebene: Komponente
eltern: A00010
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.AcceptanceTests/Testumgebung/
verwandt: []
domaene: []
---

# Testumgebung

## Verantwortung

Die Testumgebung legt für jeden Akzeptanztest eine eigene Test-Datenbank an, startet das Programm auf einem freien Port, räumt beides wieder ab.

## Schnittstellen

- eingehend: Aufruf aus dem Testfixture eines Testfalls
- ausgehend: freier Port (nie der Standard- oder Produktiv-Port, Skill `freier-port`), Konfigurationsdatei in einem temporären Ordner, Kindprozess `dotnet <pfad>/KanbanE.Web.dll --konfiguration <datei>`
- ausgehend: SQL Server — Datenbank `kanbanE_Test_<guid>` anlegen über `master`, im Teardown `ALTER DATABASE … SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE`
- ausgehend: Warten auf `GET /api/instanz` (Startbereitschaft), Beenden des Prozesses im Teardown

## Abhaengigkeiten

- [A00002 kanbanE-Programm](A00002-kanbane-programm.md)
- [A00073 Portvergabe](A00073-portvergabe.md) (geplant) — Port je Test aus einem Bereich außerhalb der kurzlebigen Ports

## Entscheidungen

- [ADR-0001: Solution-Schnitt und Test-Framework](../ADRs/0001-solution-schnitt-und-test-framework.md) — teilweise ersetzt durch ADR-0009, 2026-11-28
- [ADR-0009: Solution nach Hausvorlage, Fachlogik nach Topics](../ADRs/0009-solution-nach-hausvorlage-bl-nach-topics.md) — Akzeptiert, 2026-11-28
- [ADR-0027: Testklassen parallel ausführen](../ADRs/0027-testklassen-parallel-ausfuehren-fixtures-ebene-grad-per-aufruf-ressourcenregeln-portvergabe-ausserhalb-des-kurzlebigen-bereichs-und-waechter-r7.md) — Akzeptiert, 2026-11-30 (Entscheidung 4)
- [ADR-0028: Testdatenbank — Pool vor dem Löschen leeren, Vorlage per Restore erst ab Schwelle, echter Weg für Migrationen und Start, Aufräumen je Lauf](../ADRs/0028-testdatenbank-pool-vor-dem-loeschen-leeren-vorlage-per-restore-erst-ab-schwelle-echter-weg-fuer-migrationen-und-start-aufraeumen-je-lauf.md) — Akzeptiert, 2026-11-30

## Offene Fragen

- Keine.

## Notizen / Quellen

Kein `WebApplicationFactory` — der Test prüft Start, Migrationen und Konfiguration mit. Verbindungsdaten für den SQL Server kommen aus der Umgebung (`MSSQL_PORT`, `MSSQL_SA_PASSWORD` aus `~/.config/mssql-lokal/sa.env`), nie aus dem Repository. Aufräumen löscht nur Datenbanken mit dem Präfix `kanbanE_Test_`. Beim Warten auf `GET /api/instanz` liest sie im ersten TLS-Handschlag das Blatt-Zertifikat und gibt dessen Schlüssel-Fingerabdruck an den Browser-Treiber weiter ([ADR-0008](../ADRs/0008-zertifikatsablage-san-liste-und-treiberpruefung.md)).

Parallel (ADR-0027): Die Testumgebung ist je Test eigen (Datenbank, Temp-Ordner, Prozess, Port); `Programmprozess` liest `KANBANE_PROGRAMM` aus der Umgebung des Testprozesses — nur `ProgrammquelleTests` setzt sie und läuft deshalb allein.
