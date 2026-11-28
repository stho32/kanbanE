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
  - Source/KanbanE.Datenzugriff/
  - Dokumentation/ADRs/0002-datenzugriff-und-migrationen.md
---

# Datenzugriff

## Hausantwort

Zugriff über eine schmale Schnittstelle (`SqlZugriff`, Repositories je Thema), ausschließlich parametrisierte Abfragen, Mapping in eigene Datensatz-Typen; kein ORM, kein Dapper ([ADR-0002](../../ADRs/0002-datenzugriff-und-migrationen.md)).

## Systemantwort

- Ein Projekt [A00005 Datenzugriff](../A00005-datenzugriff.md) hält alles SQL: Abfragen, Transaktionen, Migrationen.
- SQL im Hausstil (`sql-stil`), Schema-Präfix `dbo.`, explizite Spaltenlisten, Zeitpunkte als `datetimeoffset`.
- Keine SQL-Zeichenkette aus Eingaben; Werte immer als Parameter.
- Abfragen mit Board-Bezug bekommen ihren Sichtbarkeitsfilter von [A00015 Rechte](../A00015-rechte.md).
- Migrationen: eingebettete Dateien `NNNN_name.sql`, eine Transaktion je Datei, Journal `dbo.Schemamigration` mit Prüfsumme.

## Abweichungen

Keine — geplant.

## Offene Fragen

- Keine.

## Notizen / Quellen

Durchsetzung (Makro): Architekturtest, dass in `KanbanE.Host` und `KanbanE.Kern` kein `SqlConnection`/`Microsoft.Data.SqlClient` referenziert wird; Integrationstests je Repository gegen echte Datenbank.
