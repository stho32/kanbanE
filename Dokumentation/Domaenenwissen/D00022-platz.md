---
id: D00022
name: Platz
status: Aktiv
sprache: de
verwandt: [D00001, D00003, D00006, D00007, D00021, D00046]
gebiet: Board/Karten
code: [Platz, Platz.Position]
---

# Platz

## Definition

Ein Platz ist die Zuordnung einer Aufgabe zu einer bestimmten Spalte und Position auf einem Board. Eine Aufgabe hat je Board höchstens einen Platz; innerhalb derselben Spalte eines Boards ist jede belegte Position eindeutig.

## ELI14

Der Platz sagt, in welcher Spalte und an welcher Stelle die Karte einer Aufgabe auf diesem Board hängt.

## Bestandteile

- Genau ein Board, eine seiner Spalten, eine Aufgabe und eine Position innerhalb der Spalte.
- `Platz.Position` ist der interne Reihenfolgeschlüssel; seine Werte dürfen Lücken haben. Er ist weder die sichtbare laufende Nummer einer Karte noch ihre Aufgabennummer.

## Beziehungen

- Gehört zu genau einem [Board](D00001-board.md) und genau einer seiner [Spalten](D00003-spalte.md).
- Ordnet genau eine [Aufgabe](D00006-aufgabe.md) dem Board zu; die [Karte](D00007-karte.md) ist ihre Darstellung dort, nicht die Zuordnung selbst.

## Wechselwirkungen

- Die Position eines Platzes bestimmt die Stelle der Karte in der [Board-Reihenfolge](D00021-board-reihenfolge.md). Bewegen ändert den Platz, nicht die Identität der Aufgabe; ein [Umsortieren](D00046-umsortieren.md) ändert nur die Position, ein Spaltenwechsel auch die Spalte.

## Vorkommen in Anforderungen

- [R00007 Board ansehen](../../Anforderungen/R00007-board-ansehen.md), „Spalten, Zahl und Karten in Board-Reihenfolge“ sowie „Betroffene Verzeichnisstruktur“
- [R00014 Karte bewegen](../../Anforderungen/R00014-karte-bewegen.md)

## Notizen / Quellen

- Belegt: [Q01 Auftrag](../Auftrag/kanbanE-auftrag.md#grundlagen), „Board → Grundlagen“ und „Bewegen“, zur boardbezogenen Zuordnung und Reihenfolge.
- Bestätigt: [ADR-0015](../ADRs/0015-board-ansehen-lese-api-zuletzt-benutztes-board-und-adresse.md#entscheidung), Punkte 5 und 6, zur Eindeutigkeit und zum geplanten Tabellenbezeichner `Platz`. Nicht mit der Position der Spalte auf dem Board (`Spalte.Position`) verwechseln. Die Vergabe neuer Positionswerte entscheiden die Bewegen-Slices.
- Technik: Die neuen Positionswerte vergibt die reine `Platzvergabe` ([A00056](../Architektur/A00056-platzvergabe.md)) mit dem `PlatzRepository` ([A00032](../Architektur/A00032-platzierung.md)); beide sind Technik, kein eigener Fachbegriff. „Neuordnung“ heißt dort das Neubelegen aller Positionen einer Spalte, ohne die Reihenfolge zu ändern. Die *Einfügemarke* beim Ziehen ([A00057](../Architektur/A00057-karte-ziehen.md)) zeigt die Stelle, an die die Karte beim Loslassen kommt, und ist ein Oberflächenelement, kein eigener Fachbegriff.
- Oberfläche (de): In der Board-Sicht kein eigenes Label „Platz“ und keine Positionszahl; die Lage der Karte macht den Platz sichtbar ([Dialog D0007 Board](../Wireframes/D0007.dc.html), „Board-Sicht“, Spalten und Karten). Beim Ziehen und in den Ansagen heißt die Stelle „Platz n“, von oben ab 1 gezählt („… liegt jetzt in ‚In Arbeit‘ an Platz 2.“ — Wortlaut bis zur Freigabe des Artboards ein Vorschlag); die API zählt stattdessen einen 0-basierten Index ohne die bewegte Karte ([R00014](../../Anforderungen/R00014-karte-bewegen.md)).
