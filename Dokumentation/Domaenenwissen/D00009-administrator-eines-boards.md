---
id: D00009
name: Administrator (eines Boards)
status: Aktiv
sprache: de
verwandt: [D00001, D00008, D00010, D00011]
gebiet: Zugang und Rechte
synonyme: [Board-Administrator]
code: [Administrator, Boardstufe, BoardRecht]
---

# Administrator (eines Boards)

## Definition

Ein Administrator eines Boards ist der Benutzer mit der Board-Stufe 3, der das Board einrichten und Rechte darauf vergeben und entziehen darf.

## ELI14

Ein Administrator eines Boards ist der Chef eines einzelnen Bretts: Er darf dessen Spalten und Einstellungen ändern und andere einladen.

## Bestandteile

- eine Zeile in `BoardRecht` mit `Stufe = 3`

## Beziehungen

- ist ein Benutzer mit genau einem [Recht](D00010-recht.md) auf genau einem [Board](D00001-board.md)
- ein Board hat immer mindestens einen Administrator
- ist nicht der [Superadmin](D00008-superadmin.md), der für die ganze Instanz gilt

## Wechselwirkungen

- wer ein Board anlegt, wird sein Administrator
- der letzte Administrator kann sich sein Recht nicht selbst nehmen
- nur ein Administrator richtet Spalten, Klassen, Anwendungsbindungen, Termine, Berichtsfilter und Rechte ein
- ein Agent ändert Board-Einstellungen nie, auch nicht mit dem Key eines Administrators

## Vorkommen in Anforderungen

- [R00006 Board anlegen](../../Anforderungen/R00006-board-anlegen.md)

## Notizen / Quellen

- Quelle: `Dokumentation/Auftrag/kanbanE-auftrag.md`, Abschnitte „Rechte → Rechte auf einem Board“ und „Board → Grundlagen“; [ADR-0013](../../Dokumentation/ADRs/0013-boards-schluessel-nummernkreis-rechte-und-anlegen.md), Entscheidung 3; [A00015](../../Dokumentation/Architektur/A00015-rechte.md).
- Oberfläche (de): „Administrator“.
- Nicht verwenden: „Admin“ — mehrdeutig; „Superadmin“ — das ist die Instanz-Stufe.
