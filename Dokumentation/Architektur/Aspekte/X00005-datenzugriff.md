---
id: X00005
name: Datenzugriff
art: Aspekt
geltung: Makro
befund: Einheitlich
hausantwort: "Provider/Repository hinter Interface, parametrisierte Abfragen, explizites Mapping (`dotnet-cli-tool`; ADR-0002)"
betrifft:
  - A00005
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Datenzugriff/
  - Source/KanbanE.BL/Migrationen/
  - Dokumentation/ADRs/0002-datenzugriff-und-migrationen.md
---

# Datenzugriff

## Hausantwort

Zugriff über eine schmale Schnittstelle (`SqlZugriff`, Repositories je Thema), ausschließlich parametrisierte Abfragen, Mapping in eigene Datensatz-Typen; kein ORM, kein Dapper ([ADR-0002](../../ADRs/0002-datenzugriff-und-migrationen.md)).

## Systemantwort

- Das Topic [A00005 Datenzugriff](../A00005-datenzugriff.md) hält Verbindung, Transaktion und Parameter; sein SQL-Zugriff ist die Provider-Basis für die Repositories der Fachthemen, die im Topic ihres Themas liegen. Die Migrationsdateien liegen im Topic [A00018 Migrationen](../A00018-migrationen.md).
- SQL im Hausstil (`sql-stil`), Schema-Präfix `dbo.`, explizite Spaltenlisten, Zeitpunkte als `datetimeoffset`.
- Keine SQL-Zeichenkette aus Eingaben; Werte immer als Parameter.
- Abfragen mit Board-Bezug bekommen ihren Sichtbarkeitsfilter von [A00015 Rechte](../A00015-rechte.md).
- Migrationen: eingebettete Dateien `NNNN_name.sql` in `KanbanE.BL/Migrationen/`, eine Transaktion je Datei, Journal `dbo.Schemamigration` mit Prüfsumme.

## Abweichungen

Keine — geplant.

## Offene Fragen

- Keine.

## Notizen / Quellen

Durchsetzung (Makro): Architekturtest R2 und R4 (A00008) — `KanbanE.Web` referenziert kein `Microsoft.Data.SqlClient`, und in der Fachlogik verwendet nur das Topic `Datenzugriff`, das Topic `Migrationen` oder ein `Repository`-Typ eines Fachthemas den SQL-Client; Integrationstests je Repository gegen echte Datenbank.
