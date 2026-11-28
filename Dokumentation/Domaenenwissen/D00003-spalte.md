---
id: D00003
name: Spalte
status: Aktiv
sprache: de
verwandt: [D00001, D00004, D00007, D00015]
gebiet: Board
code: [Spalte, dbo.Spalte, Spaltenwechsel]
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
- enthält 0–n [Karten](D00007-karte.md) in einer Reihenfolge (Platz mit Position)
- die aktive Spalte mit der höchsten Position ist die [Abschlussspalte](D00004-abschlussspalte.md)
- jede Bewegung einer Karte steht als Zeile in `Spaltenwechsel`, der Grundlage der Board-Berichte

## Wechselwirkungen

- Umbenennen ändert nur den Namen, nicht die Identität
- Entfernen ist nur bei leerer Spalte erlaubt und markiert sie als entfernt; der Name bleibt für Historie und Berichte lesbar
- Eigentümer `human` sperrt Agenten am Herausnehmen (403)
- eine volle Spalte an der WIP-Grenze weist einen Agenten mit 409 ab, einen Menschen nicht
- beim Zusammenklappen wird sie ein Streifen mit gedrehtem Namen und der Zahl der Karten

## Vorkommen in Anforderungen

- [R00006 Board anlegen](../../Anforderungen/R00006-board-anlegen.md)

## Notizen / Quellen

- Quelle: `Dokumentation/Auftrag/kanbanE-auftrag.md`, Abschnitt „Board → Spalten“; [ADR-0013](../../Dokumentation/ADRs/0013-boards-schluessel-nummernkreis-rechte-und-anlegen.md), Punkte 4 und 5; [A00024](../../Dokumentation/Architektur/A00024-boards.md).
- Nicht verwenden: „Status“ — die Quellen nennen den Ort Spalte; „Erledigt“ ist eine Spalte, kein Zustand der Aufgabe; der einzige Zustand der Aufgabe ist „archiviert“.
- Oberfläche (de): Spaltenkopf mit Name und Zahl der Karten; zusammengeklappt ein Streifen mit gedrehtem Namen.
