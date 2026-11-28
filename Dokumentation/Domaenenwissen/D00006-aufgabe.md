---
id: D00006
name: Aufgabe
status: Aktiv
sprache: de
verwandt: [D00005, D00007, D00010, D00015]
gebiet: Aufgabe
code: [Aufgabe, dbo.Aufgabe, AufgabeId]
---

# Aufgabe

## Definition

Eine Aufgabe ist das boardunabhängige Arbeitsstück mit GUID, Nummer, Titel und Inhalt; sie weiß nicht, auf welchem Board und in welcher Spalte sie liegt, und kann auf mehreren Boards oder auf keinem liegen.

## ELI14

Eine Aufgabe ist die eigentliche Arbeit, die auf einem oder mehreren Brettern als Karte hängt — oder auch auf keinem.

## Bestandteile

- GUID als ID (ausreichend zufällig für Millionen Aufgaben) und eine Nummer aus einem [Nummernkreis](D00005-nummernkreis.md)
- Titel, Klasse, Zuständige, Labels, Fälligkeit, Herkunft, Signale, Reservierung, geschätzte Zeit
- Preisetikett und Kosteneinträge, Commit-Verweise und Transkript-Einträge, Abhängigkeiten zu anderen Aufgaben
- Beschreibung in Markdown, Teilaufgaben, Zeiten, Kommentare, Durchläufe
- `Archiviert` als Eigenschaft der Aufgabe, die für alle ihre Boards gilt

## Beziehungen

- erscheint als 0–n [Karten](D00007-karte.md), je Board höchstens eine
- hat 0–1 Nummer (ohne Board noch keine)
- hat 0–n Abhängigkeiten zu anderen Aufgaben
- ihre [Rechte](D00010-recht.md) kommen von den Boards, auf denen sie liegt

## Wechselwirkungen

- Anlegen ohne Board lässt die Nummer offen, bis sie zum ersten Mal auf ein Board gelegt wird
- Archivieren gilt für alle Boards und stoppt laufende Timer
- endgültiges Löschen entfernt Plätze, Anhänge und Transkripte in einer Transaktion
- ihr Verlauf wird aus den [Ereignissen](D00016-ereignis.md) gerechnet

## Vorkommen in Anforderungen

- [R00006 Board anlegen](../../Anforderungen/R00006-board-anlegen.md) (im Nutzen und in den Abgrenzungen, nicht in den Kriterien)

## Notizen / Quellen

- Quelle: `Dokumentation/Auftrag/kanbanE-auftrag.md`, Abschnitt „Aufgabe → Grundlagen“; [ADR-0013](../../Dokumentation/ADRs/0013-boards-schluessel-nummernkreis-rechte-und-anlegen.md), Punkt 10 (Eindeutigkeit).
- Abgrenzung: [Karte](D00007-karte.md) ist die Darstellung einer Aufgabe auf einem Board; Aufgabe ist der Datensatz ohne Board.
- Nicht verwenden: „Ticket“, „Issue“, „Task“ — die Quellen sagen durchgängig Aufgabe.
