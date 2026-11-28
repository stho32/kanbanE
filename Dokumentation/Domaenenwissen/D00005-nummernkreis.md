---
id: D00005
name: Nummernkreis
status: Aktiv
sprache: de
verwandt: [D00001, D00006, D00008]
gebiet: Board
synonyme: [Kreis]
code: [Nummernkreis, dbo.Nummernkreis, StandardNummernkreisId, EigenenAnlegen, Naechste]
---

# Nummernkreis

## Definition

Ein Nummernkreis ist eine Zählerzeile, aus der Aufgaben ihre Nummer bekommen — je Board ein eigener Kreis ohne Präfix (`#12`) oder ein vom Superadmin angelegter boardübergreifender Kreis mit Präfix (`NUM-1234`).

## ELI14

Ein Nummernkreis ist der Zähler, der jedem neuen Zettel auf dem Brett die nächste freie Nummer gibt.

## Bestandteile

- `Id`, `Art` (`eigen` | `global`), `Kennung` (bei `eigen` der Slug des Boards, bei `global` das Präfix), `Letzte`
- die vergebene Nummer und, bei einem globalen Kreis, das Präfix

## Beziehungen

- jedes [Board](D00001-board.md) zeigt mit `StandardNummernkreisId` auf genau einen Default-Kreis
- eine [Aufgabe](D00006-aufgabe.md) hat genau eine Nummer aus einem Kreis; eindeutig über alle Boards ist `(NummernkreisId, Nummer)`
- boardübergreifende Kreise legt der [Superadmin](D00008-superadmin.md) an und stellt sie als Default für ein oder mehrere Boards ein

## Wechselwirkungen

- Nummern werden atomar vergeben: nie doppelt, nie wiederverwendet, auch nicht nach dem Löschen
- ein neues Board beginnt bei 1; das Umstellen eines Boards lässt vorhandene Nummern stehen, nur neue kommen aus dem neuen Kreis
- eine Aufgabe ohne Board hat noch keine Nummer; sie bekommt sie, wenn sie zum ersten Mal auf ein Board gelegt wird
- das Präfix eines globalen Kreises ist eindeutig und ändert sich nie

## Vorkommen in Anforderungen

- [R00006 Board anlegen](../../Anforderungen/R00006-board-anlegen.md)

## Notizen / Quellen

- Quelle: `Dokumentation/Auftrag/kanbanE-auftrag.md`, Abschnitt „Aufgabe → Nummernkreise“; [ADR-0013](../../Dokumentation/ADRs/0013-boards-schluessel-nummernkreis-rechte-und-anlegen.md), Entscheidung 2; [A00025](../../Dokumentation/Architektur/A00025-nummernkreise.md).
- Oberfläche (de): ohne Präfix `#12`; wo Aufgaben verschiedener Kreise zusammenstehen `entwicklung#12`; global `NUM-1234`.
- Nicht verwenden: „ID“ — die ID der Aufgabe ist die GUID; „Sequenz“ — das ist eine verworfene Umsetzung (ADR-0013, Option 2B), kein Fachbegriff.
