---
id: X00005
name: Datenzugriff
art: Aspekt
geltung: Makro
befund: Uneinheitlich
hausantwort: "Provider/Repository hinter Interface, parametrisierte Abfragen, explizites Mapping (`dotnet-cli-tool`; ADR-0002)"
betrifft:
  - A00005
  - A00031
  - A00088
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
- **Verweise nur per Surrogat-Primärschlüssel** (Betreiber 2026-12-02, [ADR-0048](../../ADRs/0048-aufgabenfenster-dialog-ueber-dem-board-eine-leseantwort-je-aufgabe-patch-mit-freiwilliger-version-verweise-per-primaerschluessel-und-meldung-je-board.md), Entscheidung 5): Fremdschlüssel, Verknüpfungstabellen und gespeicherte Ereigniswerte zeigen auf die `Id`; Kürzel, Schlüssel und Slug sind eindeutige, änderbare Attribute. Werte ohne Gegenstand (Labels) bleiben Text.

## Abweichungen

- A00031, `Source/KanbanE.BL/Migrationen/0006_aufgabe.sql` (`FK_AufgabeZustaendige_Person`): Fremdschlüssel auf `Person.Kuerzel` statt auf `Person.Id`; der Ereigniswert von `aufgabe.angelegt` trägt Kürzel (`Ereignisse/EreignisRepository.cs:47`). Umbaukarte vorgeschlagen (ADR-0048, Folgeaufgaben).
- A00088, `0011_klassenvorgabe.sql` (ebenso `0010_signal.sql`, `0013_anwendung.sql`): fachlicher Schlüssel als Primärschlüssel; noch zeigt kein Fremdschlüssel darauf — die erste verweisende Karte (I0101, I0108, I0110) legt den Surrogatschlüssel an.

## Offene Fragen

- Keine.

## Notizen / Quellen

Durchsetzung (Makro): Architekturtest R2 und R4 (A00008) — `KanbanE.Web` referenziert kein `Microsoft.Data.SqlClient`, und in der Fachlogik verwendet nur das Topic `Datenzugriff`, das Topic `Migrationen` oder ein `Repository`-Typ eines Fachthemas den SQL-Client; Integrationstests je Repository gegen echte Datenbank.
Durchsetzung der Primärschlüssel-Regel (ADR-0048, Konsequenzen a): Architekturtest gegen die migrierte Test-Datenbank — jeder Fremdschlüssel in `sys.foreign_keys` zeigt auf den Primärschlüssel der Zieltabelle (`referenced_object_id` + Schlüsselspalten gleich `sys.key_constraints` Typ `PK`); bekannte Abweichungen stehen als Liste im Test und werden mit ihrer Umbaukarte entfernt; Mutant „neuer Fremdschlüssel auf `Person.Kuerzel`“ → rot.
