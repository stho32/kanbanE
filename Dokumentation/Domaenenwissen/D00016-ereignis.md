---
id: D00016
name: Ereignis
status: Aktiv
sprache: de
verwandt: [D00001, D00006, D00015, D00017, D00026, D00045, D00046]
gebiet: Historie
code: [Ereignis, GeschriebenesEreignis, Boardereignis, EreignisNr, board.angelegt]
---

# Ereignis

## Definition

Ein Ereignis ist eine unveränderliche Zeile der Historie, die eine schreibende Aktion mit fachlichem Zeitpunkt, Schreibzeitpunkt, handelndem Benutzer, Art und Bezug festhält.

## ELI14

Ein Ereignis ist eine einzelne Zeile im Tagebuch: wer wann was getan hat.

## Bestandteile

- `Nr` aus der gemeinsamen `SEQUENCE dbo.EreignisNr` (Primärschlüssel, ordnet über alle drei Tabellen)
- `Zeitpunkt` (fachlich, Berichte rechnen damit), `GeschriebenAm` (immer der Zeit-Provider der Anwendung)
- `Nachgetragen`, `BenutzerId` (wer wirklich schrieb), `PersonId` (handelnde Person)
- `Art` (z. B. `board.angelegt`), Bezugs-Ids ohne Fremdschlüssel, bei Änderungen alter und neuer Wert als JSON

## Beziehungen

- gehört zur [Historie](D00015-historie.md)
- betrifft ein [Board](D00001-board.md) oder eine [Aufgabe](D00006-aufgabe.md)
- ein [Spaltenwechsel](D00045-spaltenwechsel.md) ist genau eine Zeile in `dbo.Spaltenwechsel`, kein zweites Aufgabenereignis; ein [Umsortieren](D00046-umsortieren.md) schreibt keine Zeile
- wird nach dem Commit als Ereignisstrom an die Sichten gemeldet

## Wechselwirkungen

- `Nr` ist eine Ordnung, keine Nummer für Menschen; eine Lücke nach einem Rollback ist erlaubt
- `Art` hat eine stabile Bedeutung; eine neue Bedeutung bekommt eine neue Art, nie eine Umdeutung
- [Nachtragen](D00017-nachtragen.md) setzt `Zeitpunkt` zurück und `Nachgetragen = 1`
- gelöschte Gegenstände tragen im Ereignis ihre lesbaren Daten (Slug, Titel, Nummer)

## Vorkommen in Anforderungen

- [R00006 Board anlegen](../../Anforderungen/R00006-board-anlegen.md)

## Notizen / Quellen

- Quelle: `Dokumentation/Auftrag/kanbanE-auftrag.md`, Abschnitt „Historie“; [ADR-0014](../../Dokumentation/ADRs/0014-historie-als-anhaengende-ereignisse-neben-dem-zustand.md); [ADR-0007](../../Dokumentation/ADRs/0007-rechtepruefung-und-ereignisstrom.md) (Ereignisstrom).
- Oberfläche (de): kein eigener Text; mehrere Ereignisse erscheinen als „Verlauf“.
- Nicht verwenden: „Verlauf“ — das ist die Ansicht aus mehreren Ereignissen; „Log“.
- Abgrenzung: Der [Ereignisname im Protokoll](D00026-ereignisname-protokoll.md) ist eine Bezeichnung für die Art eines Betriebsvorgangs, kein Ereignis der Historie ([R00010 Protokoll schreiben](../../Anforderungen/R00010-protokoll-schreiben.md), „Domänenbezug“). Die Strommeldung `aufgabe.umgeordnet` trägt eine `Nr` aus `dbo.EreignisNr`, aber keine Zeile; sie ist deshalb keine Zeile der Historie, sondern nur eine Meldung an die Sichten ([ADR-0022](../../Dokumentation/ADRs/0022-karte-bewegen-platz-zwischen-karten-sperre-je-board-historie-nur-fuer-den-spaltenwechsel-und-ziehen-per-zeiger.md), Punkt 4).
