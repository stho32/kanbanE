---
id: D00022
name: Platz
status: Aktiv
sprache: de
verwandt: [D00001, D00003, D00006, D00007, D00021]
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

- Die Position eines Platzes bestimmt die Stelle der Karte in der [Board-Reihenfolge](D00021-board-reihenfolge.md). Bewegen ändert den Platz, nicht die Identität der Aufgabe.

## Vorkommen in Anforderungen

- [R00007 Board ansehen](../../Anforderungen/R00007-board-ansehen.md), „Spalten, Zahl und Karten in Board-Reihenfolge“ sowie „Betroffene Verzeichnisstruktur“

## Notizen / Quellen

- Belegt: [Q01 Auftrag](../Auftrag/kanbanE-auftrag.md#grundlagen), „Board → Grundlagen“ und „Bewegen“, zur boardbezogenen Zuordnung und Reihenfolge.
- Bestätigt: [ADR-0015](../ADRs/0015-board-ansehen-lese-api-zuletzt-benutztes-board-und-adresse.md#entscheidung), Punkte 5 und 6, zur Eindeutigkeit und zum geplanten Tabellenbezeichner `Platz`. Nicht mit der Position der Spalte auf dem Board (`Spalte.Position`) verwechseln. Die Vergabe neuer Positionswerte entscheiden die Bewegen-Slices.
- Oberfläche (de): Kein eigenes Label „Platz“ und keine Positionszahl; die Lage der Karte macht den Platz sichtbar. [Dialog D0007 Board](../Wireframes/D0007.dc.html), „Board-Sicht“, Spalten und Karten.
