---
id: D00003
name: Spalte
status: Aktiv
sprache: de
verwandt: [D00001, D00004, D00007, D00015, D00021, D00022, D00045, D00046, D00058]
gebiet: Board
code: [Spalte, dbo.Spalte]
---

# Spalte

## Definition

Eine Spalte ist ein benannter, positionierter Abschnitt eines Boards, in dem Karten in Reihenfolge liegen; sie behält ihre Identität beim Umbenennen, damit Historie und Berichte ihr folgen.

## ELI14

Eine Spalte ist ein Fach auf dem Board, in dem die Karten untereinander hängen, etwa „In Arbeit“.

## Bestandteile

- `Spalte.Id` als Identität, `Name`, `Position`, `EntferntAm`
- optional: WIP-Grenze, Notiz (ⓘ mit Tooltip), Hintergrundfarbe, Eigentümer (z. B. `human`), Datums-Trenner

## Beziehungen

- gehört zu genau einem [Board](D00001-board.md)
- enthält 0–n [Karten](D00007-karte.md) in [Board-Reihenfolge](D00021-board-reihenfolge.md); ihr jeweiliger [Platz](D00022-platz.md) bestimmt die Position in der Spalte
- die aktive Spalte mit der höchsten Position ist die [Abschlussspalte](D00004-abschlussspalte.md)
- jeder Wechsel der Spalte steht als [Spaltenwechsel](D00045-spaltenwechsel.md) in der Historie, der Grundlage der Board-Berichte; ein Umsortieren in derselben Spalte schreibt keine Zeile

## Wechselwirkungen

- Umbenennen ändert nur den Namen, nicht die Identität
- Entfernen ist nur bei leerer Spalte erlaubt und markiert sie als [entfernt](D00058-entfernt-spalte.md); der Name bleibt für Historie und Berichte lesbar
- Eigentümer `human` sperrt Agenten am Herausnehmen (403)
- eine volle Spalte an der WIP-Grenze weist einen Agenten mit 409 ab, einen Menschen nicht
- beim Zusammenklappen wird sie ein Streifen mit gedrehtem Namen und der Zahl der Karten

## Vorkommen in Anforderungen

- [R00006 Board anlegen](../../Anforderungen/R00006-board-anlegen.md)
- [R00007 Board ansehen](../../Anforderungen/R00007-board-ansehen.md)

## Notizen / Quellen

- Quelle: `Dokumentation/Auftrag/kanbanE-auftrag.md`, Abschnitt „Board → Spalten“; [ADR-0013](../../Dokumentation/ADRs/0013-boards-schluessel-nummernkreis-rechte-und-anlegen.md), Punkte 4 und 5; [A00024](../../Dokumentation/Architektur/A00024-boards.md).
- Sprachregel (PO #62, 2026-11-30): **Spalten werden „geordnet“** (ihre Reihenfolge ändern, Einrichten I0075), nie umsortiert; „Umsortieren“ heißt Karten innerhalb einer Spalte ([Umsortieren](D00046-umsortieren.md)). Quelle: [PO-Entscheidung](../../AI-Team/po-entscheidungen.md), #62 I0062, Zeile vom 2026-11-30.
- Nicht verwenden: „Status“ — die Quellen nennen den Ort Spalte; „Erledigt“ ist eine Spalte, kein Zustand der Aufgabe; der einzige Zustand der Aufgabe ist „archiviert“; „Spalten umsortieren“ — Spalten werden geordnet.
- Oberfläche (de): Spaltenkopf mit Name und Zahl aller Karten der Spalte, auch wenn nur ein Teil angezeigt wird; zusammengeklappt ein Streifen mit gedrehtem Namen. [Dialog D0007 Board](../Wireframes/D0007.dc.html), „Board-Sicht“, Spalten.
