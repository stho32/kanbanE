---
id: D00021
name: Board-Reihenfolge
status: Aktiv
sprache: de
verwandt: [D00001, D00003, D00007, D00022]
gebiet: Board/Karten
---

# Board-Reihenfolge

## Definition

Die Board-Reihenfolge ist die auf dem Board gespeicherte Abfolge der Karten innerhalb einer Spalte. Sie ergibt sich aus den aufsteigenden Positionen der Karten in dieser Spalte.

## ELI14

Die Board-Reihenfolge sagt, welche Karte in einer Spalte oben, darunter und ganz unten liegt.

## Bestandteile

- Je [Spalte](D00003-spalte.md) null bis viele [Karten](D00007-karte.md), geordnet nach `Position` ihres [Platzes](D00022-platz.md).

## Beziehungen

- Gehört zur Struktur des [Boards](D00001-board.md); die Reihenfolge der Spalten nebeneinander ist davon getrennt.

## Wechselwirkungen

- Bewegen einer Karte kann die Board-Reihenfolge ändern. Eine reine Anzeigesortierung wie „Signale oben“ ändert sie nicht.
- `BoardAnsehen` und `KartenSeiteLesen` liefern `karten` in Board-Reihenfolge, auch abschnittsweise. `Position` ist kein Antwortfeld; `anzahl` zählt alle Karten der Spalte, nicht nur die gelieferten.

## Vorkommen in Anforderungen

- [R00007 Board ansehen](../../Anforderungen/R00007-board-ansehen.md), „Spalten, Zahl und Karten in Board-Reihenfolge“

## Notizen / Quellen

- Belegt: [Q01 Auftrag](../Auftrag/kanbanE-auftrag.md#grundlagen), „Board → Grundlagen“; „Signale“ zur reinen Anzeigesortierung, ergänzend [Q03 Vorgängerentwurf](../Vorgaenger/kanband/anforderungen-entwurf.md), „Signale“.
- Bestätigt: R00007, „Funktionale Anforderungen“; technische Zuordnung nach [ADR-0015](../ADRs/0015-board-ansehen-lese-api-zuletzt-benutztes-board-und-adresse.md#entscheidung), Punkte 3–6, und [A00028 Board ansehen](../Architektur/A00028-board-ansehen.md). `Position` bezeichnet den Schlüssel eines einzelnen Platzes, nicht die gesamte Board-Reihenfolge. `Kartenseite` und `Kartencursor` sind technische Namen für einen gelesenen Abschnitt bzw. dessen Fortsetzung (`weiter`), keine Fachbegriffe.
- Oberfläche (de): Kein eigenes Label; die Karten stehen von oben nach unten in der gelieferten Reihenfolge. Bei Fortsetzung steht im Spaltenfuß „`<geladen>` von `<anzahl>` angezeigt“. [Dialog D0007 Board](../Wireframes/D0007.dc.html), „Board-Sicht“, Karten und Fortsetzung.
