---
id: A00009
name: Integrationstests
code: KanbanE.Integrationstests
ebene: Komponente
eltern: A00007
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Integrationstests/
verwandt: []
domaene: []
---

# Integrationstests

## Verantwortung

Die Integrationstests prüfen den Datenzugriff samt Migrationen gegen eine eigene, wieder gelöschte SQL-Server-Datenbank.

## Schnittstellen

- eingehend: `dotnet test Source/KanbanE.Integrationstests --filter TestCategory=Integration`
- ausgehend: lokaler SQL Server (`127.0.0.1:14330`, Zugang aus `~/.config/mssql-lokal/sa.env`); je Test eine Datenbank `kanbanE_Test_<guid>`, im Teardown gelöscht

## Abhaengigkeiten

- [A00005 Datenzugriff](A00005-datenzugriff.md)

## Entscheidungen

- [ADR-0002: Datenzugriff und Migrationen](../ADRs/0002-datenzugriff-und-migrationen.md) — Akzeptiert, 2026-11-28

## Offene Fragen

- Keine.

## Notizen / Quellen

Erste Pflichttests der Ebene: Migrationen zweimal einspielen (zweiter Lauf ohne Wirkung), absichtlich fehlerhafte Migration lässt nichts halb zurück, Prüfsummen-Abweichung bricht ab. `kanbanE_Demo` wird nie angefasst.
