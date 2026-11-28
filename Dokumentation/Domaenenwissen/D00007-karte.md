---
id: D00007
name: Karte
status: Aktiv
sprache: de
verwandt: [D00003, D00006]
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
- Spalte und Position (Platz) auf einem Board

## Beziehungen

- stellt genau eine [Aufgabe](D00006-aufgabe.md) dar
- dieselbe Aufgabe kann mehrere Karten haben, je Board eine
- gehört zu genau einer [Spalte](D00003-spalte.md)

## Wechselwirkungen

- Bewegen ändert Spalte und Position, nicht die Aufgabe
- Archivieren nimmt die Karte von allen Boards
- eine Reservierung erscheint als Schloss; „wartet auf“ zeigt nur die Nummer einer nicht sichtbaren Aufgabe

## Vorkommen in Anforderungen

- keine — der Begriff steht im Auftrag und in den ADRs, in R00001–R00006 nicht wörtlich

## Notizen / Quellen

- Quelle: `Dokumentation/Auftrag/kanbanE-auftrag.md`, Abschnitt „Board → Karte“; [ADR-0014](../../Dokumentation/ADRs/0014-historie-als-anhaengende-ereignisse-neben-dem-zustand.md) (Bewegung als `Spaltenwechsel`).
- Abgrenzung: [Aufgabe](D00006-aufgabe.md) ist der boardunabhängige Datensatz, Karte sein Platz auf einem Board.
- Offene Frage: Der Auftrag verwendet „Karte“ auch für die Aufgabe selbst („Die Karte zeigt …“, „eine Karte mit Signal“). Empfehlung: Karte nur für Darstellung und Platz, Aufgabe für den Datensatz; der Dialog „Neue Aufgabe“ legt eine Aufgabe an, die als Karte erscheint.
- Oberfläche (de): „Neue Aufgabe“ als Auslöser; die Karte selbst trägt keine Beschriftung.
