---
id: X00007
name: Transaktionen und Nebenläufigkeit
art: Aspekt
geltung: Makro
befund: Einheitlich
hausantwort: ""
betrifft:
  - A00004
  - A00005
  - A00015
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Datenzugriff/
  - Dokumentation/ADRs/0002-datenzugriff-und-migrationen.md
---

# Transaktionen und Nebenläufigkeit

## Hausantwort

Keine — der Katalog lässt das je System entscheiden; entschieden ist es in [ADR-0002](../../ADRs/0002-datenzugriff-und-migrationen.md).

## Systemantwort

- Eine schreibende Aktion ist genau eine Transaktion; zusammengesetzte Aktionen (Sammeländerungen bis 5000 Einträge, „alle Karten einer Spalte archivieren", mehrere Aufgaben aus einer Liste) laufen in derselben Transaktion.
- Scheitert ein Teil, bleibt nichts liegen (I0036, I0096, I0064).
- Nummernkreise werden atomar vergeben (`UPDATE … OUTPUT` bzw. Sperre auf der Zählerzeile); zwei Aufgaben bekommen nie dieselbe Nummer (I0098).
- Historientabellen (`aufgabe_ereignis`, `board_ereignis`, `spaltenwechsel`) sind nur anhängend; ein Trigger sperrt `UPDATE`/`DELETE` (Leitplanke 7, „die Historie wird nie geändert").
- Ereignisse an den Live-Strom verlassen den Prozess erst **nach** dem Commit ([ADR-0007](../../ADRs/0007-rechtepruefung-und-ereignisstrom.md)).
- Lange Transaktionen über der Schwelle (Vorgabe 1000 ms) werden mit Dauer protokolliert (I0008).

## Abweichungen

Keine — geplant.

## Offene Fragen

- Keine.

## Notizen / Quellen

Durchsetzung (Makro): Integrationstest „dritte von drei Änderungen ungültig → keine geändert, kein Historieneintrag"; Test „zwei gleichzeitige Anlegeaufrufe → zwei verschiedene Nummern"; Test „UPDATE auf Historientabelle wird abgewiesen".
