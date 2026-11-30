---
id: A00076
name: Datenbankaufräumer
code: ""
ebene: Komponente
eltern: A00007
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.AcceptanceTests/Testumgebung/
  - Source/KanbanE.BL.IntegrationTests/Testhilfen/
verwandt:
  - A00074
domaene: []
blackbox: "Zwei kleine Handgriffe je Testprojekt (Lauf-Präfix prüfen, alte Reste räumen); kein eigener Dienst."
---

# Datenbankaufräumer

## Verantwortung

Der Datenbankaufräumer sorgt dafür, dass nach Testlauf oder Abbruch keine Test-Datenbank des Laufs auf dem SQL Server zurückbleibt.

## Schnittstellen

- eingehend: `[SetUpFixture]` je Testprojekt — `OneTimeSetUp` räumt Reste früherer Läufe (Präfix `kanbanE_Test_`, `create_date` älter als 6 Stunden), `OneTimeTearDown` prüft die Datenbanken des eigenen Laufs (Namensteil `<lauf>`) und lässt den Lauf rot werden, wenn eine übrig ist
- ausgehend: `sys.databases`, `DROP DATABASE`; nie `kanbanE_Demo` und nie ein Name ohne das Präfix

## Abhaengigkeiten

- [A00074 Testdatenbank](A00074-testdatenbank.md)

## Entscheidungen

- [ADR-0028: Testdatenbank — Pool vor dem Löschen leeren, Vorlage per Restore erst ab Schwelle, echter Weg für Migrationen und Start, Aufräumen je Lauf](../ADRs/0028-testdatenbank-pool-vor-dem-loeschen-leeren-vorlage-per-restore-erst-ab-schwelle-echter-weg-fuer-migrationen-und-start-aufraeumen-je-lauf.md) — Akzeptiert, 2026-11-30 (Entscheidung 5)

## Offene Fragen

- Keine.

## Notizen / Quellen

Heute gibt es keinen Aufräumer: ein abgebrochener Lauf lässt `kanbanE_Test_<guid>` stehen (Beleg: `Testdatenbank.cs` löscht nur im eigenen Teardown). Gleichzeitige Gates anderer Worktrees teilen den Server — deshalb prüft der Teardown nur den eigenen Lauf, und der Aufräumer am Anfang fasst nur Datenbanken an, die älter sind als der längste vorgesehene Lauf.
