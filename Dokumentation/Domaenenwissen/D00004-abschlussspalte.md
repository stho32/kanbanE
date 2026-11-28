---
id: D00004
name: Abschlussspalte
status: Aktiv
sprache: de
verwandt: [D00001, D00003]
gebiet: Board
code: [Spalte.Position, EntferntAm]
---

# Abschlussspalte

## Definition

Die Abschlussspalte ist die aktive Spalte eines Boards mit der höchsten Position; sie wird aus der Reihenfolge abgeleitet und ist kein eigenes Merkmal der Spalte.

## ELI14

Die Abschlussspalte ist die letzte Spalte auf dem Board, bei einem neuen Board die Spalte „Erledigt“.

## Bestandteile

- keine eigenen Daten; sie ergibt sich aus `Spalte.Position` und `EntferntAm`
- bei einem neuen Board die dritte Standardspalte „Erledigt“

## Beziehungen

- ist genau eine [Spalte](D00003-spalte.md) des [Boards](D00001-board.md)
- unterscheidet sich von „Erledigt heißt“ (der Zielspalte für Berichte) und von der Zielspalte des Fever-Charts; beide sind Einstellungen, kein Ort

## Wechselwirkungen

- Umsortieren der Spalten kann die Abschlussspalte wechseln, weil sie abgeleitet ist
- eine Abschlussspalte mit vielen Karten lädt abschnittsweise beim Blättern; die Zahl im Kopf nennt alle

## Vorkommen in Anforderungen

- [R00006 Board anlegen](../../Anforderungen/R00006-board-anlegen.md)

## Notizen / Quellen

- Quelle: `Dokumentation/Auftrag/kanbanE-auftrag.md`, Abschnitte „Board → Grundlagen“ und „Mengengerüst“; [ADR-0013](../../Dokumentation/ADRs/0013-boards-schluessel-nummernkreis-rechte-und-anlegen.md), Punkt 4.
- Nicht verwenden: „Zielspalte“ — das ist „Erledigt heißt“ für die Board-Berichte bzw. die Zielspalte des Projekt-Fever-Charts.
- Offene Frage für den Architekten: Dass Umsortieren die Abschlussspalte mitzieht, folgt aus der Ableitung; ob das beim Einrichten (I0075) so gewollt ist, ist nirgends entschieden.
