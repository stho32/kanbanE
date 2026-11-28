---
id: A00018
name: Migrationen
code: KanbanE.BL/Migrationen
ebene: Komponente
eltern: A00004
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Migrationen/
verwandt: []
domaene: []
---

# Migrationen

## Verantwortung

Das Topic Migrationen spielt die eingebetteten SQL-Dateien in Nummernfolge, jede in genau einer Transaktion, samt Journal `dbo.Schemamigration` in die Datenbank ein.

## Schnittstellen

- eingehend: `MigrationenEinspielen.EinspielenAsync(verbindung)` aus `Program.cs`, **vor** dem Öffnen des Ports
- eingehend: die Migrationsdateien als eingebettete Ressourcen `NNNN_name.sql`
- ausgehend: `SqlVerbindung` und `SqlTransaktion` aus [A00005 Datenzugriff](A00005-datenzugriff.md); Journal `dbo.Schemamigration` mit Prüfsumme
- Ergebnis: `Einspielbericht` oder ein Fehler, den der Start mit Exit-Code 3 und dem Migrationsnamen meldet

## Abhaengigkeiten

- [A00005 Datenzugriff](A00005-datenzugriff.md) (geplant)
- Extern: Microsoft SQL Server

## Entscheidungen

- [ADR-0002: Datenzugriff und Migrationen](../ADRs/0002-datenzugriff-und-migrationen.md) — Akzeptiert, 2026-11-28
- [ADR-0009: Solution nach Hausvorlage, Fachlogik nach Topics](../ADRs/0009-solution-nach-hausvorlage-bl-nach-topics.md) — Akzeptiert, 2026-11-28

## Offene Fragen

- Keine für I0001.

## Notizen / Quellen

Eigener Topic, weil der Läufer eine eigene Aufgabe mit eigenem Lebenszyklus ist (Start, vor der ersten Anfrage) und nicht zu einem Fachthema gehört. Die `.sql`-Dateien sind eingebettete Ressourcen von `KanbanE.BL.csproj` (vorher `KanbanE.Datenzugriff.csproj`); kein `GO` in einer Datei, Reihenfolge nach Nummer, Lücken erlaubt, Doppelungen nicht. Tests in `KanbanE.BL.Tests/Migrationen/` (Auswahl der ausstehenden Dateien) und `KanbanE.BL.IntegrationTests/Migrationen/` (zweiter Lauf ohne Wirkung, fehlerhafte Migration, Prüfsummen-Abweichung).
