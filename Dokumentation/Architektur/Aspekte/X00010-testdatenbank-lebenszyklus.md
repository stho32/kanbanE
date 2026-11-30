---
id: X00010
name: Testdatenbank-Lebenszyklus
art: Aspekt
geltung: Makro
befund: Uneinheitlich
hausantwort: ""
betrifft:
  - A00009
  - A00014
  - A00074
  - A00075
  - A00076
herkunft: dialog
quellen:
  - Source/KanbanE.AcceptanceTests/Testumgebung/Testdatenbank.cs
  - Source/KanbanE.BL.IntegrationTests/Testhilfen/Testdatenbank.cs
  - Dokumentation/ADRs/0028-testdatenbank-pool-vor-dem-loeschen-leeren-vorlage-per-restore-erst-ab-schwelle-echter-weg-fuer-migrationen-und-start-aufraeumen-je-lauf.md
---

# Testdatenbank-Lebenszyklus

## Hausantwort

Keine — der Katalog lässt das je System entscheiden; entschieden ist es in [ADR-0028](../../ADRs/0028-testdatenbank-pool-vor-dem-loeschen-leeren-vorlage-per-restore-erst-ab-schwelle-echter-weg-fuer-migrationen-und-start-aufraeumen-je-lauf.md).

## Systemantwort

- Jeder Test hat seine eigene Datenbank `kanbanE_Test_<guid>` auf dem echten SQL Server (Leitplanke 10); kein zweiter Anbieter, keine Attrappe.
- Vor `SINGLE_USER … DROP` wird der Verbindungspool der eigenen Datenbank geleert, sonst wartet jedes Löschen mit einer gepoolten Verbindung rund 3 Sekunden.
- Wo ein Test das Schema, das Journal, den Altbestand vor einer Migration oder den Programmstart prüft, legt er die Datenbank **leer** an und geht den echten Weg; jede andere Stelle darf eine migrierte Kopie nehmen — heute gibt es die Kopie noch nicht, weil sie nichts spart (Schwelle in ADR-0028).
- Nach einem Lauf bleibt keine Datenbank des Laufs zurück; Reste früherer, abgebrochener Läufe räumt der nächste Lauf ab, sobald sie älter als sechs Stunden sind.

## Abweichungen

- A00074, `Testdatenbank.LoeschenAsync()` (beide Testprojekte): leert den Pool nicht — Löschen dauert mit gepoolter Verbindung 3 075 ms statt 171 ms.
- A00076: es gibt keinen Aufräumer; ein abgebrochener Lauf lässt Datenbanken stehen.
- A00074, Namensschema: `kanbanE_Test_<guid>` trägt keine Kennung des Laufs, ein Lauf kann seine eigenen Reste nicht von denen eines gleichzeitigen Gates trennen.

## Offene Fragen

- Keine.

## Notizen / Quellen

Durchsetzung (Makro): Architekturtest R8 in `KanbanE.BL.Tests/Architektur/` (Quelltext, wie R1–R7): `LoeschenAsync` ruft `ClearPool` vor `SINGLE_USER` auf; ab dem Bau der Vorlage: `AnlegenLeerAsync` steht nur in Dateien unter `Migrationen/`, `Start/`, `Auslieferung/` und in der Altbestand-Hilfe (Liste mit Grund im Test); `OneTimeTearDown` des Aufräumers macht den Lauf rot, wenn eine Datenbank des Laufs bleibt. Mutanten: ADR-0028, Abschnitt „Konsequenzen“.
