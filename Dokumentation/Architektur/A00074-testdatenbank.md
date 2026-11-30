---
id: A00074
name: Testdatenbank
code: Testdatenbank
ebene: Komponente
eltern: A00007
repo: kanbanE
status: Aktiv
herkunft: code
quellen:
  - Source/KanbanE.AcceptanceTests/Testumgebung/Testdatenbank.cs
  - Source/KanbanE.BL.IntegrationTests/Testhilfen/Testdatenbank.cs
verwandt:
  - A00009
  - A00014
  - A00018
domaene: []
---

# Testdatenbank

## Verantwortung

Die Testdatenbank stellt jedem Test eine eigene, benannte Datenbank auf dem echten SQL Server bereit.

## Schnittstellen

- eingehend: `Testdatenbank.AnlegenAsync()` (leere Datenbank `kanbanE_Test_<guid>`, Sortierung `Latin1_General_100_CI_AS_SC_UTF8`), `LoeschenAsync()` und `DisposeAsync()` aus dem Test; im Integrationsprojekt zusätzlich `BenutzerRepositoryTests.LeereDatenbankAsync()` (anlegen und alle Migrationen einspielen, 64 Aufrufer)
- ausgehend: SQL Server über `master` (`CREATE DATABASE`, `ALTER DATABASE … SET SINGLE_USER WITH ROLLBACK IMMEDIATE`, `DROP DATABASE`); Zugang aus `SqlServerZugang`
- Soll (ADR-0028): `LoeschenAsync()` leert zuerst den Verbindungspool der eigenen Datenbank (`SqlConnection.ClearPool`); der Name wird `kanbanE_Test_<lauf>_<guid>`. Erst beim Bau der Vorlage: `AnlegenAsync()` heißt `AnlegenLeerAsync()` (echter Weg), die Kopie `AnlegenMigriertAsync()` ([A00075](A00075-datenbankvorlage.md))

## Abhaengigkeiten

- Extern: SQL Server (`mssql-lokal`, 2025 RTM-CU11, Developer Edition), `Microsoft.Data.SqlClient`
- [A00076 Datenbankaufräumer](A00076-datenbankaufraeumer.md) (geplant)

## Entscheidungen

- [ADR-0028: Testdatenbank — Pool vor dem Löschen leeren, Vorlage per Restore erst ab Schwelle, echter Weg für Migrationen und Start, Aufräumen je Lauf](../ADRs/0028-testdatenbank-pool-vor-dem-loeschen-leeren-vorlage-per-restore-erst-ab-schwelle-echter-weg-fuer-migrationen-und-start-aufraeumen-je-lauf.md) — Akzeptiert, 2026-11-30

## Offene Fragen

- Keine; die Fragen 1–4 der ADR gehören dem Betreiber, dem Director und dem entwickler.

## Notizen / Quellen

Zwei Kopien der Klasse (je Testprojekt, kein Projektverweis zwischen Testprojekten, ADR-0009). Gemessen auf `mssql-lokal` (ADR-0028, „Erprobt“): Anlegen 374 ms, Migrationen 255 ms, Löschen 3 075 ms mit einer gepoolten Verbindung des Tests (171 ms nach `ClearPool`). `kanbanE_Demo` trägt das Präfix nicht und wird nie berührt.
