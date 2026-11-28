---
id: D00017
name: Nachtragen
status: Aktiv
sprache: de
verwandt: [D00009, D00015, D00016]
gebiet: Historie
code: [Nachgetragen, Zeitpunkt, GeschriebenAm]
---

# Nachtragen

## Definition

Nachtragen heißt, beim Anlegen, Bewegen, Kommentieren oder Archivieren über die API einen Zeitpunkt in der Vergangenheit mitzugeben; die Historie trägt dann diesen fachlichen Zeitpunkt, vermerkt den Eintrag als nachgetragen und nennt den wahren Schreibzeitpunkt und Schreiber.

## ELI14

Nachtragen heißt, eine Änderung mit einem früheren Datum einzutragen, als sie wirklich gemacht wurde — etwa bei einer Übernahme.

## Bestandteile

- mitgegebener `Zeitpunkt` (fachlich)
- `GeschriebenAm` aus dem Zeit-Provider der Anwendung
- `Nachgetragen = 1`
- `BenutzerId` des wirklichen Schreibers

## Beziehungen

- betrifft ein [Ereignis](D00016-ereignis.md) der [Historie](D00015-historie.md)
- verlangt das Recht [Administrator](D00009-administrator-eines-boards.md) auf einem Board der Aufgabe
- `board.angelegt` wird nicht nachgetragen

## Wechselwirkungen

- ein Zeitpunkt in der Zukunft wird abgewiesen
- Berichte und Verlauf rechnen mit dem mitgegebenen Zeitpunkt
- die Zeile zeigt daneben immer, wann und von wem sie wirklich geschrieben wurde
- in der Oberfläche gibt es das nicht; nur die API kann es

## Vorkommen in Anforderungen

- keine — der Begriff steht im Auftrag und in ADR-0014; gebaut mit I0041

## Notizen / Quellen

- Quelle: `Dokumentation/Auftrag/kanbanE-auftrag.md`, Abschnitt „Historie → Nachtragen“; [ADR-0014](../../Dokumentation/ADRs/0014-historie-als-anhaengende-ereignisse-neben-dem-zustand.md), Entscheidung 6.
- Nicht verwenden: „Import“ — Nachtragen ist kein Import; kanbanE liest keinen Bestand aus kanbanD.
