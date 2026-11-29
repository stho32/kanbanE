---
id: D00045
name: Spaltenwechsel
status: Aktiv
sprache: de
verwandt: [D00001, D00003, D00006, D00015, D00016, D00046]
gebiet: Historie
code: [dbo.Spaltenwechsel, VonSpalteId, NachSpalteId, aufgabe.bewegt, WechselAnhaengenAsync]
---

# Spaltenwechsel

## Definition

Ein Spaltenwechsel ist das Historienereignis, das genau dann entsteht, wenn eine Karte von einer Spalte eines Boards in eine andere Spalte desselben Boards wechselt; er hält Aufgabe, Board, Herkunfts- und Zielspalte, Zeitpunkt, Benutzer und Person fest. Der Zugang beim Anlegen einer Aufgabe ist ein Spaltenwechsel ohne Herkunftsspalte.

## ELI14

Ein Spaltenwechsel ist die Zeile im Tagebuch, die entsteht, wenn eine Karte in ein anderes Fach wandert.

## Bestandteile

- genau eine Zeile in `dbo.Spaltenwechsel`: `Nr` aus `dbo.EreignisNr`, `AufgabeId`, `BoardId`, `VonSpalteId` (beim Zugang leer), `NachSpalteId`
- die Kopfspalten der [Historie](D00015-historie.md): `Zeitpunkt`, `GeschriebenAm`, `Nachgetragen`, `BenutzerId`, `PersonId`

## Beziehungen

- gehört zur [Historie](D00015-historie.md) und ist ein [Ereignis](D00016-ereignis.md)
- betrifft genau eine [Aufgabe](D00006-aufgabe.md) auf genau einem [Board](D00001-board.md); die [Karte](D00007-karte.md) ist ihre Darstellung dort
- nennt eine Herkunfts- und eine Ziel-[Spalte](D00003-spalte.md); beim Zugang fehlt die Herkunft
- ist das Gegenstück zum [Umsortieren](D00046-umsortieren.md), das keine Zeile schreibt

## Wechselwirkungen

- entsteht genau einmal je tatsächlichem Wechsel der Spalte; ein [Umsortieren](D00046-umsortieren.md), ein Zug an dieselbe Stelle und ein gescheiterter Zug schreiben keinen
- wird nach dem Commit als `aufgabe.bewegt` mit der `Nr` der Zeile gemeldet; die Sichten lesen die betroffenen Spalten neu
- ist die Grundlage der Board-Berichte (Durchsatz, Durchlaufzeit, kumulativer Fluss), die seine Zeilen ohne Filter zählen
- wird nie geändert oder gelöscht; `UPDATE` und `DELETE` enden mit Fehler 50001
- trägt ab I0062 die [Person](D00040-person.md) des handelnden Benutzers; Zeilen davor behalten `PersonId = NULL`

## Vorkommen in Anforderungen

- [R00009 Aufgabe im Dialog anlegen](../../Anforderungen/R00009-aufgabe-im-dialog-anlegen.md) (der Zugang beim Anlegen)
- [R00014 Karte bewegen](../../Anforderungen/R00014-karte-bewegen.md)

## Notizen / Quellen

- Quelle: `Dokumentation/Auftrag/kanbanE-auftrag.md`, Abschnitt „Historie“, Tabelle der Spaltenwechsel mit Aufgabe, Board, von Spalte, nach Spalte, Zeitpunkt und Person; [ADR-0014](../ADRs/0014-historie-als-anhaengende-ereignisse-neben-dem-zustand.md) (nur anhängende Ereignisse); [ADR-0022](../ADRs/0022-karte-bewegen-platz-zwischen-karten-sperre-je-board-historie-nur-fuer-den-spaltenwechsel-und-ziehen-per-zeiger.md), Entscheidungen 3 und 4; [A00026 Ereignisse](../Architektur/A00026-ereignisse.md), [A00055 Karte bewegen](../Architektur/A00055-karte-bewegen.md); Tabellenspalten belegt aus `Source/KanbanE.BL/Migrationen/0006_aufgabe.sql`.
- Abgrenzung: „Bewegen“ ist der Oberbegriff aus Spaltenwechsel und [Umsortieren](D00046-umsortieren.md); verwende ihn, wenn der Unterschied gleichgültig ist. Eine „Bewegung“ ist selbst keine Einheit der Historie.
- Nicht verwenden: „Zugang“ als Synonym — der Zugang ist ein Spaltenwechsel mit leerer Herkunftsspalte; „Wechsel“ ohne die Spalte — mehrdeutig.
- Oberfläche (de): kein eigener Text; die Ansage nach einem Wechsel nennt Zielspalte und Platz („… liegt jetzt in ‚In Arbeit‘ an Platz 2.“ — Wortlaut bis zur Freigabe von [Dialog D0007 Board](../Wireframes/D0007.dc.html) ein Vorschlag).
