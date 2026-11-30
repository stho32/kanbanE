---
id: A00084
name: Strom-Anschluss der Oberfläche
code: wwwroot/strom.js
ebene: Komponente
eltern: A00006
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/wwwroot/strom.js
verwandt:
  - A00081
  - A00082
  - A00030
domaene: []
---

# Strom-Anschluss der Oberfläche

## Verantwortung

Der Anschluss verteilt die Ereignisse einer `EventSource` an die Sichten des Boards.

## Schnittstellen

- eingehend: `Strom.oeffne(slug)` und `Strom.schliesse()` aus der Boardsicht ([A00030](A00030-board-sicht-der-oberflaeche.md)); `Strom.beiEreignis(art, rueckruf)` für den Info-Bereich ([A00082](A00082-info-bereich-der-oberflaeche.md)) und später die Karten (I0070)
- ausgehend: `EventSource` auf `GET /api/ereignisse?board=<slug>` ([A00081](A00081-ereignisstrom-endpunkt.md)); nach jedem erneuten `open` ein Ruf `beiWiederverbunden`, damit jede Sicht nachliest (es wird nichts nachgespielt)

## Abhaengigkeiten

- [A00081 Ereignisstrom-Endpunkt](A00081-ereignisstrom-endpunkt.md)
- [A00030 Board-Sicht der Oberfläche](A00030-board-sicht-der-oberflaeche.md)

## Entscheidungen

- [ADR-0007: Rechteprüfung an einer Stelle und Ereignisstrom](../ADRs/0007-rechtepruefung-und-ereignisstrom.md) — Akzeptiert, 2026-11-28
- [ADR-0030: Info-Bereich am Board](../ADRs/0030-info-bereich-am-board-text-je-board-eigener-markdown-renderer-live-ueber-den-gemeinsamen-ereignisstrom-und-lage-je-betrachter.md) — Akzeptiert, 2026-11-30

## Offene Fragen

- Keine; Abriss sichtbar machen („Wieder verbunden“) und Herzschlag überwachen ist I0071.

## Notizen / Quellen

Eine `EventSource` je offene Boardsicht, geschlossen beim Verlassen des Boards und beim Abmelden; ein Ereignis ist ein Weckruf ohne Inhalt — jede Sicht liest über ihre Lese-API nach (ADR-0015, Punkt 12: Strom zuerst verbinden, dann lesen). Ein Browser teilt über `h2` eine Verbindung für alle Ströme.

Erster Test (Browser mit Fake für `EventSource`, verzögert): `open` → ein Strom, ein Ereignis `info.geaendert` → ein Ruf an den Info-Bereich; zweites `open` nach einem Abriss → `beiWiederverbunden`; `schliesse` → keine Rückrufe mehr; Boardwechsel → alter Strom zu, neuer auf, kein Ereignis des alten Boards erreicht die neue Sicht. Ersetzte Provider: `EventSource`, Uhr.

Betrieb: keine Konfiguration; Fehlerpfad — `EventSource` verbindet selbst neu (`retry: 2000`); 401 beim Verbinden führt wie jeder andere Weg zur Anmeldeseite.
