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
- eingehend: vor der ersten Ausführung prüft `MigrationenEinspielen` alle ausstehenden Dateien auf Transaktionssteuerung (`BEGIN TRAN`, `COMMIT`, `ROLLBACK`, `SAVE TRAN`) und gegen das Journal auf geänderte Prüfsummen
- eingehend: vor dem Lesen des Journals, außerhalb jeder Transaktion, stellt der Läufer `READ_COMMITTED_SNAPSHOT` der Datenbank sicher (`ALTER DATABASE CURRENT … ON WITH ROLLBACK IMMEDIATE`, nur wenn aus); fehlendes Recht → Code 3 mit der Einstellung im Text ([ADR-0031](../ADRs/0031-lesen-ohne-sperren-read-committed-snapshot-vom-laeufer-gesetzt-schreibende-lesezugriffe-behalten-ihre-sperren.md))
- Ergebnis: `Einspielbericht` oder `StartVerweigertException` mit Code 3 und dem Migrationsnamen (gescheitert, abgelehnt, verändert), bei nicht erreichbarer Datenbank mit Code 5 ([A00023 Start](A00023-start.md))

## Abhaengigkeiten

- [A00005 Datenzugriff](A00005-datenzugriff.md) (geplant)
- [A00023 Start](A00023-start.md) (geplant) — Exit-Codes 3 und 5
- Extern: Microsoft SQL Server

## Entscheidungen

- [ADR-0002: Datenzugriff und Migrationen](../ADRs/0002-datenzugriff-und-migrationen.md) — Akzeptiert, 2026-11-28
- [ADR-0009: Solution nach Hausvorlage, Fachlogik nach Topics](../ADRs/0009-solution-nach-hausvorlage-bl-nach-topics.md) — Akzeptiert, 2026-11-28
- [ADR-0031: Lesen ohne Sperren — `READ_COMMITTED_SNAPSHOT` vom Läufer gesetzt, Lesezugriffe schreibender Transaktionen behalten ihre Sperren](../ADRs/0031-lesen-ohne-sperren-read-committed-snapshot-vom-laeufer-gesetzt-schreibende-lesezugriffe-behalten-ihre-sperren.md) — Akzeptiert, 2026-12-01
- [ADR-0011: Start verweigern — Exit-Codes als feste Liste, Port vor Migrationen, Migrationen ohne eigene Transaktionssteuerung](../ADRs/0011-start-verweigern-exit-codes-und-reihenfolge.md) — Akzeptiert, 2026-11-28
- [ADR-0049: Verweise per Primärschlüssel — Zuständige per PersonId, Anwendung mit Surrogat-Id, Ereignisse neu per Id (Altform bleibt), Schemaregel als Architekturtest](../ADRs/0049-verweise-per-primaerschluessel-zustaendige-per-person-id-anwendung-mit-surrogat-id-ereignisse-neu-per-id-altform-bleibt-schemaregel-als-architekturtest.md) — Akzeptiert, 2026-12-02

## Offene Fragen

- Keine für I0001.

## Notizen / Quellen

Eigener Topic, weil der Läufer eine eigene Aufgabe mit eigenem Lebenszyklus ist (Start, vor der ersten Anfrage) und nicht zu einem Fachthema gehört. Die `.sql`-Dateien sind eingebettete Ressourcen von `KanbanE.BL.csproj` (vorher `KanbanE.Datenzugriff.csproj`); kein `GO` und keine eigene Transaktionssteuerung in einer Datei (Probe in ADR-0011: ein `COMMIT` oder `ROLLBACK` im Skript lässt Reste ohne Journalzeile zurück), Reihenfolge nach Nummer, Lücken erlaubt, Doppelungen nicht. Tests in `KanbanE.BL.Tests/Migrationen/` (Auswahl der ausstehenden Dateien) und `KanbanE.BL.IntegrationTests/Migrationen/` (zweiter Lauf ohne Wirkung, fehlerhafte Migration mit zwei Statements ohne Rest, Ablehnung vor der ersten Ausführung, Prüfsummen-Abweichung).

Nummern offener Zweige (Stand 2026-12-02): `0015` #197 (Ablage), `0016` #21 (Benutzer löschen), `0017` #201 (Verweise per Primärschlüssel, ADR-0049); die drei berühren verschiedene Tabellen, eine abweichende Reihenfolge beim Einspielen ist gleichgültig. Eine Datenübernahme bricht bei unauflösbarem Bestand mit `THROW` ab (Start verweigert, Ausgangsstand bleibt), statt Zeilen zu verwerfen.
