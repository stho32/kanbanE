---
id: A00012
name: Testsprache
code: KanbanE.AcceptanceTests/Testsprache
ebene: Komponente
eltern: A00010
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.AcceptanceTests/Testsprache/
verwandt: []
domaene: []
---

# Testsprache

## Verantwortung

Die Testsprache übersetzt die Testfälle in Bausteine wie `Gegeben eine leere Test-Datenbank`, `Wenn das Programm startet`, `Dann antwortet die Instanz`, ohne Wissen über URLs, Selektoren oder Statuscodes.

## Schnittstellen

- eingehend: Aufrufe aus den Testfällen [A00011](A00011-testfaelle-in-fachsprache.md)
- ausgehend: Aufrufe von genau einem [Treiber](A00013-treiber.md), den der Testfall wählt

## Abhaengigkeiten

- [A00013 Treiber](A00013-treiber.md)

## Entscheidungen

- [ADR-0001: Solution-Schnitt und Test-Framework](../ADRs/0001-solution-schnitt-und-test-framework.md) — teilweise ersetzt durch ADR-0009, 2026-11-28
- [ADR-0009: Solution nach Hausvorlage, Fachlogik nach Topics](../ADRs/0009-solution-nach-hausvorlage-bl-nach-topics.md) — Akzeptiert, 2026-11-28

## Offene Fragen

- Keine.

## Notizen / Quellen

Die Bausteine sprechen von Board, Karte, Person, Instanz — nicht von HTTP. Wo ein Ablauf nur über einen Weg geht (z. B. `GET /api/instanz`), nennt der Testfall ihn ausdrücklich als API-Fall; das ist die Ausnahme, nicht die Regel.
