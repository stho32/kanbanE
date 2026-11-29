---
id: D00046
name: Umsortieren
status: Aktiv
sprache: de
verwandt: [D00007, D00015, D00021, D00022, D00045]
gebiet: Board/Karten
code: [aufgabe.umgeordnet, UmgeordnetMeldenAsync]
---

# Umsortieren

## Definition

Umsortieren ist das Bewegen einer Karte an eine andere Stelle derselben Spalte eines Boards; die Zahl der Karten in der Spalte bleibt gleich, und es entsteht keine Zeile in der [Historie](D00015-historie.md).

## ELI14

Umsortieren heißt, eine Karte innerhalb ihres Fachs nach oben oder unten zu schieben, ohne das Fach zu wechseln.

## Bestandteile

- eine [Karte](D00007-karte.md), ihre [Spalte](D00003-spalte.md) und die neue Stelle darin, im Aufruf als Index angegeben
- der geänderte [Platz](D00022-platz.md) der Karte; die Plätze der anderen Karten behalten ihre Reihenfolge

## Beziehungen

- ist die eine Hälfte einer Bewegung, das Gegenstück ist der [Spaltenwechsel](D00045-spaltenwechsel.md)
- ändert die [Board-Reihenfolge](D00021-board-reihenfolge.md) innerhalb der Spalte
- steht bewusst außerhalb der [Historie](D00015-historie.md)

## Wechselwirkungen

- ändert nur die Stelle der bewegten Karte; alle anderen Karten behalten ihre Reihenfolge
- schreibt keine Zeile in `dbo.Spaltenwechsel` und kein `AufgabeEreignis`
- meldet nach dem Commit `aufgabe.umgeordnet` mit einer `Nr` aus `dbo.EreignisNr` ohne Zeile (eine Lücke in `Nr` ist erlaubt); der Zug an dieselbe Stelle meldet nichts
- kann die Neuordnung der Platzvergabe auslösen, wenn zwischen den Nachbarn kein Platz mehr frei ist; die Reihenfolge bleibt dabei dieselbe

## Vorkommen in Anforderungen

- [R00014 Karte bewegen](../../Anforderungen/R00014-karte-bewegen.md)

## Notizen / Quellen

- Quelle: [ADR-0022](../ADRs/0022-karte-bewegen-platz-zwischen-karten-sperre-je-board-historie-nur-fuer-den-spaltenwechsel-und-ziehen-per-zeiger.md), Entscheidungen 3 und 4; [A00055 Karte bewegen](../Architektur/A00055-karte-bewegen.md), [A00056 Platzvergabe](../Architektur/A00056-platzvergabe.md); [R00014](../../Anforderungen/R00014-karte-bewegen.md), „Funktionale Anforderungen“.
- Abgrenzung: Die **Neuordnung** der [Platzvergabe](../Architektur/A00056-platzvergabe.md) vergibt alle Positionen einer Spalte neu, ohne die Reihenfolge zu ändern — sie ist Technik, kein Umsortieren. Das Ändern der Reihenfolge der **Spalten** eines Boards — die [Abschlussspalte](D00004-abschlussspalte.md) kann dabei wechseln; Einrichten I0075 — ist das **Ordnen** der Spalten, nicht Umsortieren; es ändert die Reihenfolge der Spalten, nicht der Karten. Ein Zug an die Stelle, an der die Karte schon liegt, ist kein Umsortieren; er ändert nichts.
- Sprachregel (PO #62, 2026-11-30): **„Umsortieren“ heißt Karten innerhalb einer Spalte; Spalten werden „geordnet“.** Der Auftragswortlaut „umsortieren“ für Spalten (Zeile 234) ist älter und wird beim nächsten Anfassen der betroffenen Texte ersetzt ([PO-Entscheidung](../../AI-Team/po-entscheidungen.md), #62 I0062, Zeile vom 2026-11-30).
- Nicht verwenden: „Neuordnung“ für das Umsortieren — das ist der technische Vorgang der Platzvergabe; „Umordnung“ ohne Objekt — mehrdeutig zwischen Karten und Spalten; „Umsortieren der Spalten“ oder „Spalten umsortieren“ — Spalten werden **geordnet** (Sprachregel PO #62).
- Oberfläche (de): kein eigenes Wort; die Ansage nennt wie bei jedem Zug Zielspalte und Platz. Der Ereignisstrom meldet `aufgabe.umgeordnet`.
