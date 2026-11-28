---
id: D00020
name: Zuletzt benutztes Board
status: Aktiv
sprache: de
verwandt: [D00001, D00010, D00013]
gebiet: Board
code: [BoardNutzung, BoardAlsBenutztMerken]
---

# Zuletzt benutztes Board

## Definition

Das zuletzt benutzte Board ist das für einen Benutzer derzeit sichtbare Board, für das die jüngste erfolgreiche Anzeige gemerkt wurde. Gibt es keine gemerkte Nutzung eines sichtbaren Boards, gibt es für diesen Benutzer kein zuletzt benutztes Board.

## ELI14

Beim Start öffnet sich das Board, das du zuletzt gesehen hast und noch sehen darfst.

## Bestandteile

- Je Benutzer und benutztem Board genau eine gemerkte Nutzung mit dem Zeitpunkt der letzten gemerkten Anzeige (`BoardNutzung.ZuletztAm`).
- `BoardNutzung` bezeichnet den einzelnen Merkeintrag, nicht das ausgewählte Board und nicht eine Liste aller Besuche.

## Beziehungen

- Bestimmt je Benutzer null oder ein [Board](D00001-board.md) unter den sichtbaren Boards (siehe [Recht](D00010-recht.md)).
- Bleibt über das Ende einer [Sitzung](D00013-sitzung.md) und einen Browserwechsel hinweg erhalten.

## Wechselwirkungen

- Eine erfolgreiche Anzeige kann die gemerkte Nutzung aktualisieren; bloßes Lesen über die API merkt nichts. Das Merken ist Bedienzustand und erscheint nicht in der Historie.
- Beim Aufruf der Startadresse öffnet sich das zuletzt benutzte sichtbare Board. Fällt das jüngste gemerkte Board aus der sichtbaren Auswahl, rückt das nächste sichtbare mit gemerkter Nutzung nach.

## Vorkommen in Anforderungen

- [R00007 Board ansehen](../../Anforderungen/R00007-board-ansehen.md), „Funktionale Anforderungen“ und „Öffnen und Wiederaufnahme“

## Notizen / Quellen

- Belegt: [Q01 Auftrag](../Auftrag/kanbanE-auftrag.md#grundlagen), „Board → Grundlagen“, je Benutzer gemerkt; [Q03 Vorgängerfragen](../Vorgaenger/kanband/offene-fragen.md), F20, bestätigt die Abgrenzung zum Browserzustand.
- Bestätigt: R00007, „Funktionale Anforderungen“; Wiederaufnahme und geplante Code-Bezeichner nach [ADR-0015](../ADRs/0015-board-ansehen-lese-api-zuletzt-benutztes-board-und-adresse.md#entscheidung), Punkte 1, 2 und 10, und [A00029 Boardnutzung](../Architektur/A00029-boardnutzung.md).
- Nicht verwenden: „zuletzt geöffnete Adresse“ — eine konkrete Adresse kann beim Anmelden erhalten bleiben, auch wenn sie kein sichtbares Board bezeichnet; die gemerkte Boardnutzung entscheidet an der Startadresse.
- Oberfläche (de): Der Board-Umschalter nennt den Titel des geöffneten Boards, sonst „Kein Board“; keine eigene Beschriftung „Zuletzt benutztes Board“ und kein Nutzungszeitpunkt im Slice. [Dialog D0007 Board](../Wireframes/D0007.dc.html), „Board-Sicht“, Umschalter.
