---
id: A00009
name: Integrationstests
code: KanbanE.BL.IntegrationTests
ebene: Komponente
eltern: A00007
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL.IntegrationTests/
  - Source/KanbanE.BL.IntegrationTests/Testhilfen/
verwandt: []
domaene: []
---

# Integrationstests

## Verantwortung

Die Integrationstests prüfen den Datenzugriff samt Migrationen gegen eine eigene, wieder gelöschte SQL-Server-Datenbank.

## Schnittstellen

- eingehend: `dotnet test Source/KanbanE.BL.IntegrationTests --filter TestCategory=Integration`
- ausgehend: lokaler SQL Server (`127.0.0.1:14330`, Zugang aus `~/.config/mssql-lokal/sa.env`); je Test eine Datenbank `kanbanE_Test_<guid>`, im Teardown gelöscht
- ausgehend: die gemeinsamen Testhilfen in `Testhilfen/` (Datenbank anlegen und löschen, Journal lesen)

## Abhaengigkeiten

- [A00005 Datenzugriff](A00005-datenzugriff.md)
- [A00018 Migrationen](A00018-migrationen.md)
- [A00004 Anwendung und Domäne](A00004-anwendung-und-domaene.md)

## Entscheidungen

- [ADR-0001: Solution-Schnitt und Test-Framework](../ADRs/0001-solution-schnitt-und-test-framework.md) — teilweise ersetzt durch ADR-0009, 2026-11-28
- [ADR-0002: Datenzugriff und Migrationen](../ADRs/0002-datenzugriff-und-migrationen.md) — Akzeptiert, 2026-11-28
- [ADR-0009: Solution nach Hausvorlage, Fachlogik nach Topics](../ADRs/0009-solution-nach-hausvorlage-bl-nach-topics.md) — Akzeptiert, 2026-11-28
- [ADR-0027: Testklassen parallel ausführen](../ADRs/0027-testklassen-parallel-ausfuehren-fixtures-ebene-grad-per-aufruf-ressourcenregeln-portvergabe-ausserhalb-des-kurzlebigen-bereichs-und-waechter-r7.md) — Akzeptiert, 2026-11-30 (Entscheidungen 1–3, 5)
- [ADR-0028: Testdatenbank — Pool vor dem Löschen leeren, Vorlage per Restore erst ab Schwelle, echter Weg für Migrationen und Start, Aufräumen je Lauf](../ADRs/0028-testdatenbank-pool-vor-dem-loeschen-leeren-vorlage-per-restore-erst-ab-schwelle-echter-weg-fuer-migrationen-und-start-aufraeumen-je-lauf.md) — Akzeptiert, 2026-11-30

## Offene Fragen

- Keine.

## Notizen / Quellen

Erste Pflichttests der Ebene: Migrationen zweimal einspielen (zweiter Lauf ohne Wirkung), absichtlich fehlerhafte Migration lässt nichts halb zurück, Prüfsummen-Abweichung bricht ab. `kanbanE_Demo` wird nie angefasst.

Die gemeinsamen Testhelfer liegen als Ordner `Testhilfen/` **in diesem Projekt** (vorher `Source/Testgemeinsam/`, per `<Compile Include>` verlinkt). Akzeptanztests nutzen ihre eigene Testumgebung; es gibt keinen Projektverweis zwischen Testprojekten ([ADR-0009](../ADRs/0009-solution-nach-hausvorlage-bl-nach-topics.md)). Ordner je Topic (`Migrationen/`, `Datenzugriff/`, `Zertifikate/` …).

Parallel (ADR-0027): `[assembly: Parallelizable(ParallelScope.Fixtures)]` und Vorgabe `LevelOfParallelism(2)` in `GlobalUsings.cs`, Details in [A00070](A00070-testparallelitaet.md); veränderlicher statischer Zustand und prozessweite Aufrufe ohne `[NonParallelizable]` sind verboten ([A00071](A00071-parallelitaetswaechter.md)).
