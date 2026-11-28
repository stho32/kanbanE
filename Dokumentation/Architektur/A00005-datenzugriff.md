---
id: A00005
name: Datenzugriff
code: KanbanE.BL/Datenzugriff
ebene: Komponente
eltern: A00004
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Datenzugriff/
verwandt: []
domaene: []
---

# Datenzugriff

## Verantwortung

Das Topic Datenzugriff kapselt die technische SQL-Zugriffsschicht — Verbindung, Transaktion, Parameter — für die Topics der Fachlogik.

## Schnittstellen

- eingehend: `SqlZugriff` (`AbfrageAsync`, `EinzelAsync`, `AusfuehrenAsync`, `InTransaktionAsync`) für die Integrationen und die Repositories der Topics
- eingehend: `SqlVerbindung` und `SqlTransaktion` für das Topic [A00018 Migrationen](A00018-migrationen.md)
- ausgehend: SQL Server über `Microsoft.Data.SqlClient`; Werte immer als Parameter (`Abfrageparameter`)
- ausgehend: Sichtbarkeitsfilter für Abfragen mit Board-Bezug kommen von [A00015 Rechte](A00015-rechte.md), nie aus der Abfrage selbst

## Abhaengigkeiten

- [A00015 Rechte](A00015-rechte.md)

## Entscheidungen

- [ADR-0002: Datenzugriff und Migrationen](../ADRs/0002-datenzugriff-und-migrationen.md) — Akzeptiert, 2026-11-28
- [ADR-0009: Solution nach Hausvorlage, Fachlogik nach Topics](../ADRs/0009-solution-nach-hausvorlage-bl-nach-topics.md) — Akzeptiert, 2026-11-28

## Offene Fragen

- Keine für I0001; das Schema beginnt mit der Journaltabelle und wächst mit den Slots.

## Notizen / Quellen

Topic für die technische Aufgabe Verbindung, Transaktion und Parameter — der einzige Ordner der Fachlogik mit technischem Namen (Lesson `thematische-ordner-statt-technischer-typen.md`, „klare technische Aufgabe"). Er trägt **kein** Repository: Repositories liegen im Topic ihres Fachthemas und bekommen `SqlZugriff` als Provider-Basis. Die Sichtbarkeitsfilter-Regeln stehen dort, wo die Regel geprüft wird — in den Abfragen der Fachthemen, gespeist aus A00015.

SQL von Hand nach `sql-stil` und `~/.claude/app-architectures/Common/snippets/sql-idempotente-migrationen.md`; keine dynamischen Zeichenketten aus Eingaben; explizites Mapping in Datensatz-Typen (kein ORM, kein Dapper). Historientabellen werden nur angehängt (Trigger sperrt `UPDATE`/`DELETE`), sobald die erste angelegt ist. Der Trigger steht in der Migration als `EXEC(N'CREATE TRIGGER …')`, weil `CREATE TRIGGER` allein in einem Batch stehen muss und Migrationsdateien kein `GO` enthalten (Probe, [ADR-0014](../ADRs/0014-historie-als-anhaengende-ereignisse-neben-dem-zustand.md)); Topics reichen die `SqlTransaktion` weiter, nie SQL ([ADR-0013](../ADRs/0013-boards-schluessel-nummernkreis-rechte-und-anlegen.md)).

Umzug nach [ADR-0009](../ADRs/0009-solution-nach-hausvorlage-bl-nach-topics.md): Der Baustein war Komponente des Programms (eigenes Projekt `KanbanE.Datenzugriff`) und ist jetzt Topic der Fachlogik; die ID bleibt, weil der Baustein derselbe ist (SQL-Zugriff der Anwendung). Die Elternänderung ist die in ADR-0009 begründete Ausnahme von Invariante 14 — der Baustein war `Geplant` und hat nie als Projekt bestanden. Repositories und Migrationsdateien sind eigene Bausteine bzw. Topics geworden ([A00018](A00018-migrationen.md)).
