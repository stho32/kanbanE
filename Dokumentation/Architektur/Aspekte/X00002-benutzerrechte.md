---
id: X00002
name: Benutzerrechte
art: Aspekt
geltung: Makro
befund: Einheitlich
hausantwort: "Berechtigungskontext hinter einem Interface, geprüft in der Integration an der Systemgrenze (Muster aus `_aspekte.md`; ADR-0007)"
betrifft:
  - A00003
  - A00004
  - A00006
  - A00015
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Boards/Rechte/
  - Dokumentation/ADRs/0007-rechtepruefung-und-ereignisstrom.md
---

# Benutzerrechte

## Hausantwort

Ein benannter Berechtigungskontext, kein verstreutes `if (benutzer.IstAdmin)`; geprüft wird an der Systemgrenze in der Integration ([ADR-0007](../../ADRs/0007-rechtepruefung-und-ereignisstrom.md), `_aspekte.md` Grenzregel).

## Systemantwort

- Genau eine Komponente entscheidet: [A00015 Rechte](../A00015-rechte.md) mit `Darf`, `SichtbareBoards`, `Zusatzregeln(agent)`.
- Jede Integration der Fachlogik fragt sie innerhalb ihrer Transaktion; Endpunkte prüfen nicht selbst, sie lösen nur den Aufrufer auf.
- Sichtbarkeit von Abfragen kommt aus demselben Helfer; der Ereignisstrom filtert beim Senden damit.
- Die Oberfläche bietet nur an, was `GET /api/wer` und die Board-Rechte erlauben („nicht Erlaubtes wird nicht angeboten").
- Agentenregeln (WIP, Menschen-Spalten, gesperrte Einstellungen) liegen neben den Benutzerrechten an derselben Stelle; Reihenfolge 401 vor 403 vor 409.

## Abweichungen

Keine — geplant.

## Offene Fragen

- Keine.

## Notizen / Quellen

Durchsetzung (Makro): Architekturtest, dass `KanbanE.Web` kein SQL und keine Rechteabfrage enthält (R2, R4 in A00008); Test je Route mit Board-Bezug, dass der Sichtbarkeitshelfer benutzt wird; Review-Punkt bei jeder neuen Route. Eine zweite Linie in der Datenbank (Row-Level Security) ist in ADR-0007 als Rückfallebene genannt, nicht gebaut.
