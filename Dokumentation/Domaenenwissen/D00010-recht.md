---
id: D00010
name: Recht
status: Aktiv
sprache: de
verwandt: [D00001, D00008, D00009, D00011, D00018, D00019, D00044]
gebiet: Zugang und Rechte
code: [Rechte, BoardRecht, dbo.BoardRecht, Gewaehren, Darf]
---

# Recht

## Definition

Ein Recht im Board-Kontext ist die Erlaubnis eines Benutzers auf genau einem Board in einer von drei Stufen; solche Rechte gibt es je Board, nicht je Spalte oder je Aufgabe.

## ELI14

Ein Recht sagt, was ein Benutzer auf einem bestimmten Brett darf — sehen, bearbeiten oder das Brett verwalten.

## Bestandteile

- `(BoardId, BenutzerId, Stufe)` in `dbo.BoardRecht`; `Stufe` ist 1, 2 oder 3 (siehe [Stufe](D00011-stufe.md))
- Schlüssel `(BoardId, BenutzerId)`, Index `(BenutzerId) INCLUDE (BoardId, Stufe)` für „was sehe ich“

## Beziehungen

- verbindet genau ein [Board](D00001-board.md) mit genau einem Benutzer
- die Stufe 3 ist der [Administrator](D00009-administrator-eines-boards.md)
- der [Superadmin](D00008-superadmin.md) hat keine Zeile und darf alles
- ein [API-Key](D00019-api-key.md) erbt die Rechte seines Benutzers; ein [Agent](D00018-agent.md) unterliegt zusätzlich seinen Regeln
- Ein [Instanzrecht](D00044-instanzrecht.md) wie „Benutzer verwalten“ gilt unabhängig vom Board und seinen Stufen.

## Wechselwirkungen

- Sichtbarkeit von Board, Suche, Berichten, Live-Ereignissen und API hängt am Recht
- ein fehlendes Recht weist mit 403 ab; für ein nicht sichtbares Board ist 404 im Gespräch (offen, I0090)
- Reihenfolge der Abweisungen: 401 vor 403 vor 409
- „mindestens ein Administrator“ prüft die Rechte-Operation innerhalb ihrer Transaktion

## Vorkommen in Anforderungen

- [R00006 Board anlegen](../../Anforderungen/R00006-board-anlegen.md)
- [R00012 Benutzer anlegen](../../Anforderungen/R00012-benutzer-anlegen.md) (Abgrenzung zum Instanzrecht)

## Notizen / Quellen

- Quelle: `Dokumentation/Auftrag/kanbanE-auftrag.md`, Abschnitt „Rechte“; [ADR-0013](../../Dokumentation/ADRs/0013-boards-schluessel-nummernkreis-rechte-und-anlegen.md), Entscheidung 3; [ADR-0007](../../Dokumentation/ADRs/0007-rechtepruefung-und-ereignisstrom.md); [A00015](../../Dokumentation/Architektur/A00015-rechte.md).
- Oberfläche (de): „Rechte“.
- Abgrenzung zum Instanzrecht: [ADR-0020](../ADRs/0020-benutzer-anlegen-person-kuerzel-anmeldename-und-erstpasswort.md), Entscheidung 4.
- Nicht verwenden: „Rolle“ — Rollen und Gruppen gibt es nicht (ADR-0013 hat sie verworfen); „Freigabe“ — es wird nichts freigegeben, sondern eine Stufe vergeben.
