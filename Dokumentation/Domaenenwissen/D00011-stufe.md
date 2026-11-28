---
id: D00011
name: Stufe
status: Aktiv
sprache: de
verwandt: [D00009, D00010, D00025]
gebiet: Zugang und Rechte
code: [Stufe, Boardstufe, BoardRecht.Stufe]
---

# Stufe

## Definition

Die Stufe ist der Wert eines Board-Rechts und sagt, was sein Benutzer auf dem Board darf: 1 eingeladen (sehen), 2 bearbeiten, 3 Administrator (Board einrichten).

## ELI14

Die Stufe ist die Zahl am Recht, die sagt, wie viel jemand auf einem Brett darf.

## Bestandteile

- `TINYINT` 1–3 mit `CHECK (Stufe BETWEEN 1 AND 3)`
- 1 eingeladen: sieht Board und Ressourcen
- 2 bearbeiten: alle normalen Rechte zur Arbeit (Aufgaben, Timer, Kommentare, Anhänge)
- 3 Administrator: zusätzlich Board einrichten und Rechte vergeben

## Beziehungen

- gehört zu genau einem [Recht](D00010-recht.md)
- die höchste Stufe ist der [Administrator](D00009-administrator-eines-boards.md)

## Wechselwirkungen

- eine höhere Stufe schließt die niedrigeren ein; 2 und 3 sehen das Board
- eine Vergabe setzt oder ändert die Zeile, ein Entzug löscht sie
- der letzte Administrator kann nicht unter 3 fallen

## Vorkommen in Anforderungen

- [R00006 Board anlegen](../../Anforderungen/R00006-board-anlegen.md) (Recht `administrator`)

## Notizen / Quellen

- Quelle: `Dokumentation/Auftrag/kanbanE-auftrag.md`, Abschnitt „Rechte → Rechte auf einem Board“; [ADR-0013](../../Dokumentation/ADRs/0013-boards-schluessel-nummernkreis-rechte-und-anlegen.md), Punkt 3.
- Oberfläche (de): die drei Namen „Eingeladen“, „Bearbeiten“, „Administrator“, nicht die Zahl.
- Abgrenzung: [Recht](D00010-recht.md) ist die Zeile, Stufe ihr Wert.
- Abgrenzung: Die [Protokollstufe](D00025-protokollstufe.md) steuert die Betriebsausgabe und vergibt keine Board-Rechte ([R00010 Protokoll schreiben](../../Anforderungen/R00010-protokoll-schreiben.md), „Domänenbezug“).
