---
id: D00007
name: Karte
status: Aktiv
sprache: de
verwandt: [D00003, D00006, D00021, D00022]
gebiet: Aufgabe
---

# Karte

## Definition

Eine Karte ist die Darstellung einer Aufgabe auf einem Board: Sie zeigt deren Felder und liegt in genau einer Spalte an einer Position.

## ELI14

Eine Karte ist das Rechteck auf dem Brett, das eine Aufgabe sichtbar macht.

## Bestandteile

- Anzeige von Nummer, Titel, Klasse in Farbe, Zuständigen, Labels, Fälligkeit, Herkunft
- die erste offene Teilaufgabe mit Kästchen, die Gesamtzeit Σ h:mm, das Alter in der Spalte
- geschätzte Zeit und Kosten, Signale, Reservierung als Schloss, „wartet auf“ mit der Nummer der anderen Karte
- Spalte und Position aus dem [Platz](D00022-platz.md) auf einem Board

## Beziehungen

- stellt genau eine [Aufgabe](D00006-aufgabe.md) dar
- dieselbe Aufgabe kann mehrere Karten haben, je Board eine
- erscheint in genau einer [Spalte](D00003-spalte.md) an der Stelle, die ihr Platz in der [Board-Reihenfolge](D00021-board-reihenfolge.md) bestimmt

## Wechselwirkungen

- Bewegen ändert Spalte und Position, nicht die Aufgabe
- Archivieren nimmt die Karte von allen Boards
- eine Reservierung erscheint als Schloss; „wartet auf“ zeigt nur die Nummer einer nicht sichtbaren Aufgabe

## Vorkommen in Anforderungen

- [R00007 Board ansehen](../../Anforderungen/R00007-board-ansehen.md)

## Notizen / Quellen

- Quelle: `Dokumentation/Auftrag/kanbanE-auftrag.md`, Abschnitt „Board → Karte“; [ADR-0014](../../Dokumentation/ADRs/0014-historie-als-anhaengende-ereignisse-neben-dem-zustand.md) (Bewegung als `Spaltenwechsel`).
- Abgrenzung: [Aufgabe](D00006-aufgabe.md) ist der boardunabhängige Datensatz, [Platz](D00022-platz.md) dessen Zuordnung zu Spalte und Position auf einem Board, Karte die Darstellung dort. „Neue Aufgabe“ legt eine Aufgabe an, die auf dem Board als Karte erscheint.
- Oberfläche (de): „Neue Aufgabe“ als Auslöser; in I0050 zeigt der Platzhalter die gekürzte Aufgabenkennung und heißt zugänglich „Karte `<Kürzel>`“. [Dialog D0007 Board](../Wireframes/D0007.dc.html), „Board-Sicht“, Karten; [PO-Entscheidung zu Karte #50](../../AI-Team/po-entscheidungen.md).
