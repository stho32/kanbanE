---
id: A00006
name: Eingebettete Oberfläche
code: wwwroot
ebene: Komponente
eltern: A00002
repo: kanbanE
status: Aktiv
herkunft: dialog
quellen:
  - Source/KanbanE.Web/wwwroot/
verwandt:
  - A00030
domaene: []
---

# Eingebettete Oberfläche

## Verantwortung

Die Oberfläche ist die aus kanbanD übernommene JavaScript-Anwendung, die im Browser ausschließlich über REST-Endpunkte beziehungsweise den Ereignisstrom mit dem Programm spricht.

## Schnittstellen

- eingehend: `GET /` und Dateipfade der Oberfläche aus dem Manifest-Dateianbieter ([ADR-0003](../ADRs/0003-oberflaeche-eingebettet.md))
- ausgehend: `fetch` gegen `/api/…` mit Sitzung oder Key; `EventSource` gegen `/api/ereignisse`
- ausgehend: nichts anderes — keine direkte Datenbank, keine Server-Renderteile (Leitplanke 3)

## Abhaengigkeiten

- [A00003 Host und API](A00003-host-und-api.md)

## Entscheidungen

- [ADR-0003: Oberfläche eingebettet, nur REST und Ereignisstrom](../ADRs/0003-oberflaeche-eingebettet.md) — Akzeptiert, 2026-11-28
- [ADR-0015: Board ansehen — Lese-API mit Kartenseiten, zuletzt benutztes Board, Adresse](../ADRs/0015-board-ansehen-lese-api-zuletzt-benutztes-board-und-adresse.md) — Akzeptiert, 2026-11-28 (Adresse `#/board/<slug>`)

## Offene Fragen

- Keine für I0001; die vorhandenen Dateien werden zunächst unverändert übernommen, der Umbau kommt mit den Oberflächen-Slices.

## Notizen / Quellen

Der Ordner `wwwroot/` bleibt im Host und wird als eingebettete Ressource ausgeliefert ([ADR-0009](../ADRs/0009-solution-nach-hausvorlage-bl-nach-topics.md), Tabelle alt → neu). Vorlage: `~/Projekte/kanbanD/web/` (nur lesen). Wiederverwendbar ohne Umbau sind die reinen Module `sichtzustand.js`, `sperre.js`, `warteschlange.js` (F21). Adressen der Oberfläche liegen hinter `#` (`#/board/<slug>`, später `#/board/<slug>/aufgabe/<guid>`; Router und Boardsicht: [A00030](A00030-board-sicht-der-oberflaeche.md); Dialog „Neue Aufgabe“ [A00033](A00033-neue-aufgabe-dialog.md) und Tastenregister [A00034](A00034-tastenregister.md), [ADR-0016](../ADRs/0016-aufgabe-anlegen-aufgabe-platz-oben-zustaendige-und-dialog.md), `#/boards/…` ist keine Route), erreichen den Server also nicht; deshalb liefert der Host für unbekannte Pfade `index.html`. Gebaut sind bisher `index.html` mit `seite.js` sowie `einrichtung.*` (I0012) und `anmeldung.*` (I0014: Anmeldeseite, Kontomenü, Abmelden); Tokens in `kd-tokens.css`, Grundformen in `kd-base.css`. Lizenz MIT, `LIZENZEN.md` der Schriften geht mit (F39, I0165).
