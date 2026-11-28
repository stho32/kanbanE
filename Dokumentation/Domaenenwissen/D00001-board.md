---
id: D00001
name: Board
status: Aktiv
sprache: de
verwandt: [D00002, D00003, D00005, D00010, D00020, D00021]
gebiet: Board
code: [Board, dbo.Board, BoardAnlegen, Boardanlageergebnis]
---

# Board

## Definition

Ein Board ist der benannte Arbeitsbereich, dem seine Spalten in Reihenfolge und je Spalte die Aufgaben in Reihenfolge gehören; Rechte gelten je Board, und dieselbe Aufgabe kann auf mehreren Boards oder auf keinem liegen.

## ELI14

Ein Board ist ein Projektbrett: Es hat Spalten, in denen die Karten hängen, und wer darauf darf, entscheidet eine eigene Rechtezeile.

## Bestandteile

- `Board.Id` als interner Schlüssel, [Slug](D00002-slug.md) als feste, eindeutige Adresse, `Titel` als Anzeigename
- Spalten mit Position ([Spalte](D00003-spalte.md)); die letzte aktive ist die [Abschlussspalte](D00004-abschlussspalte.md)
- genau ein Standard-[Nummernkreis](D00005-nummernkreis.md) (`StandardNummernkreisId`)
- 0–n [Rechte](D00010-recht.md), mindestens eines der Stufe [Administrator](D00009-administrator-eines-boards.md)
- später: Klassen, Anwendungsbindungen, Termine, Berichtsfilter, Fever-Einstellungen, Archiv- und Löschzustand

## Beziehungen

- hat genau einen [Slug](D00002-slug.md)
- hat 1–n [Spalten](D00003-spalte.md)
- hat genau einen Default-[Nummernkreis](D00005-nummernkreis.md)
- trägt 0–n [Aufgaben](D00006-aufgabe.md), je Aufgabe als [Karte](D00007-karte.md) in einer Spalte
- hat 0–n [Rechte](D00010-recht.md)

## Wechselwirkungen

- wird von jedem angemeldeten Benutzer angelegt; wer anlegt, wird sein [Administrator](D00009-administrator-eines-boards.md)
- wird von einem Administrator eingerichtet (Spalten, Klassen, Termine, Rechte)
- filtert Sichtbarkeit: Umschalter, Suche, Berichte, Live-Ereignisse und API zeigen nur Boards, für die ein Recht besteht
- kann beim Start als [zuletzt benutztes Board](D00020-zuletzt-benutztes-board.md) wieder geöffnet werden; seine Karten erscheinen je Spalte in [Board-Reihenfolge](D00021-board-reihenfolge.md)
- wird gelöscht, ohne seine Aufgaben zu löschen; die Aufgaben liegen danach auf einem Board weniger

## Vorkommen in Anforderungen

- [R00006 Board anlegen](../../Anforderungen/R00006-board-anlegen.md)
- [R00007 Board ansehen](../../Anforderungen/R00007-board-ansehen.md)
- [R00003 Superadmin-Passwort festlegen](../../Anforderungen/R00003-superadmin-passwort-festlegen.md) (Abtastung `GET /api/boards`, solange die Einrichtung offen ist)

## Notizen / Quellen

- Quelle: `Dokumentation/Auftrag/kanbanE-auftrag.md`, Abschnitt „Board → Grundlagen“; [ADR-0013](../../Dokumentation/ADRs/0013-boards-schluessel-nummernkreis-rechte-und-anlegen.md), [A00024](../../Dokumentation/Architektur/A00024-boards.md).
- Die Code-Bezeichner stammen aus dem Grobentwurf (R00006) und den ADRs; der Code zu I0049 entsteht nach dieser Planung.
- Nicht verwenden: „Projekt“ — im Portfolio-Fever-Chart meint „Projekt“ genau ein Board, sonst das Vorhaben kanbanE; der Fachbegriff bleibt Board.
- Oberfläche (de): „Board“; in der Kopfzeile der Titel des Boards, angelegt über „Board anlegen“.
