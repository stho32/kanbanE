---
id: A00005
name: Datenzugriff
code: KanbanE.Datenzugriff
ebene: Komponente
eltern: A00002
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Datenzugriff/
verwandt: []
domaene: []
---

# Datenzugriff

## Verantwortung

Der Datenzugriff kapselt SQL Server hinter parametrisierten Abfragen, Repositories je Thema, dem Einspielwerk der Migrationen.

## Schnittstellen

- eingehend: `SqlZugriff` (`AbfrageAsync`, `EinzelAsync`, `AusfuehrenAsync`, `InTransaktionAsync`) für den Kern
- eingehend: `Migrationen.EinspielenAsync(verbindung)` beim Start, vor dem Öffnen des Ports
- ausgehend: SQL Server über `Microsoft.Data.SqlClient`; Journal `dbo.Schemamigration`
- ausgehend: Sichtbarkeitsfilter für Abfragen mit Board-Bezug kommen von [A00015 Rechte](A00015-rechte.md), nie aus der Abfrage selbst

## Abhaengigkeiten

- [A00015 Rechte](A00015-rechte.md)

## Entscheidungen

- [ADR-0002: Datenzugriff und Migrationen](../ADRs/0002-datenzugriff-und-migrationen.md) — Akzeptiert, 2026-11-28

## Offene Fragen

- Keine für I0001; das Schema beginnt mit der Journaltabelle und wächst mit den Slots.

## Notizen / Quellen

SQL von Hand nach `sql-stil` und `~/.claude/app-architectures/Common/snippets/sql-idempotente-migrationen.md`; keine dynamischen Zeichenketten aus Eingaben; explizites Mapping in Datensatz-Typen (kein ORM, kein Dapper). Migrationen sind eingebettete Ressourcen `Migrationen/NNNN_name.sql`, jede in einer Transaktion; kein `GO` in einer Datei. Historientabellen werden nur angehängt (Trigger sperrt `UPDATE`/`DELETE`), sobald die erste angelegt ist.
