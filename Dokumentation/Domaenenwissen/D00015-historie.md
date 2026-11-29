---
id: D00015
name: Historie
status: Aktiv
sprache: de
verwandt: [D00001, D00006, D00016, D00017, D00023, D00045, D00046]
gebiet: Historie
code: [Ereignisse, dbo.BoardEreignis, dbo.AufgabeEreignis, dbo.Spaltenwechsel, Anhaengen, GeschriebenesEreignis]
---

# Historie

## Definition

Die Historie ist das vollständige, unveränderliche Archiv der Ereignisse zu schreibenden Aktionen in eigenen, nur anhängenden Ereignistabellen neben dem Zustand; Verlauf und Berichte werden aus ihr gerechnet, nicht aus einem Abgleich alter Stände. Was ein Ereignis ist, bestimmt die Fachlichkeit: ein [Umsortieren](D00046-umsortieren.md) innerhalb einer Spalte ändert den Platz, schreibt aber kein Ereignis.

## ELI14

Die Historie ist das unabänderliche Tagebuch, in dem jeder Spaltenwechsel und jedes Aufgabenereignis mit Person und Zeitpunkt steht.

## Bestandteile

- `dbo.BoardEreignis`, `dbo.AufgabeEreignis`, `dbo.Spaltenwechsel`
- gemeinsame Kopfspalten jeder Zeile: `Nr`, `Zeitpunkt`, `GeschriebenAm`, `Nachgetragen`, `BenutzerId`, `PersonId`, `Art`
- Audit-Spalten am Zustand (angelegt/geändert, je Zeitpunkt und Benutzer), die nur der Anzeige dienen

## Beziehungen

- besteht aus 0–n [Ereignissen](D00016-ereignis.md), darunter 0–n [Spaltenwechsel](D00045-spaltenwechsel.md)
- ist Quelle des Verlaufs einer Aufgabe und der Board-Berichte
- steht neben dem Zustand ([Board](D00001-board.md), [Spalte](D00003-spalte.md), [Aufgabe](D00006-aufgabe.md)); beide schreibt dieselbe Transaktion

## Wechselwirkungen

- Einträge werden nie geändert oder gelöscht; `UPDATE` und `DELETE` enden mit Fehler 50001
- eine gescheiterte Aktion hinterlässt kein Ereignis
- ein [Umsortieren](D00046-umsortieren.md) und ein Zug an dieselbe Stelle ändern den Zustand, hinterlassen aber kein Ereignis; archiviert wird nur der [Spaltenwechsel](D00045-spaltenwechsel.md)
- [Nachtragen](D00017-nachtragen.md) verändert den fachlichen Zeitpunkt rückwirkend
- endgültig gelöschte Aufgaben und Boards bleiben in der Historie nachvollziehbar
- Berichte rechnen nie aus gespeicherten Zwischenständen über den Schreibzeitpunkt hinaus

## Vorkommen in Anforderungen

- [R00006 Board anlegen](../../Anforderungen/R00006-board-anlegen.md) (Ereignis `board.angelegt`)
- [R00014 Karte bewegen](../../Anforderungen/R00014-karte-bewegen.md)

## Notizen / Quellen

- Quelle: `Dokumentation/Auftrag/kanbanE-auftrag.md`, Abschnitt „Historie“; [ADR-0014](../../Dokumentation/ADRs/0014-historie-als-anhaengende-ereignisse-neben-dem-zustand.md); [A00026](../../Dokumentation/Architektur/A00026-ereignisse.md).
- Präzisiert nach [R00014](../../Anforderungen/R00014-karte-bewegen.md) mit [ADR-0022](../../Dokumentation/ADRs/0022-karte-bewegen-platz-zwischen-karten-sperre-je-board-historie-nur-fuer-den-spaltenwechsel-und-ziehen-per-zeiger.md), Entscheidung 3: „vollständiges Archiv“ heißt alle Ereignisse, nicht jede Änderung des Zustands; das Umsortieren einer Karte ist bewusst kein Ereignis.
- Oberfläche (de): „Verlauf“ (die Ansicht einer Aufgabe).
- Nicht verwenden: „Archiv“ — das ist die Menge der archivierten Aufgaben („Archiv und Löschen“); „Protokoll“/„Log“ — das [Protokoll](D00023-protokoll.md) ist die Betriebsausgabe, nicht die Grundlage für Verlauf und Berichte.
