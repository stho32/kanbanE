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
  - A00064
  - A00150
domaene: []
---

# Eingebettete Oberfläche

## Verantwortung

Die Oberfläche ist die aus kanbanD übernommene JavaScript-Anwendung, die im Browser ausschließlich über REST-Endpunkte beziehungsweise den Ereignisstrom mit dem Programm spricht.

## Schnittstellen

- eingehend: `GET /` und Dateipfade der Oberfläche aus dem Manifest-Dateianbieter ([ADR-0003](../ADRs/0003-oberflaeche-eingebettet.md))
- ausgehend: `fetch` gegen `/api/…` mit Sitzung oder Key; `EventSource` gegen `/api/ereignisse`
- ausgehend (geplant, ADR-0043): Benutzer-Maske [A00093](A00093-benutzer-maske-der-oberflaeche.md) unter `#/instanz/benutzer`
- ausgehend (geplant, ADR-0030): Markdown-Renderer [A00083](A00083-markdown-renderer.md), Info-Bereich [A00082](A00082-info-bereich-der-oberflaeche.md), Strom-Anschluss [A00084](A00084-strom-anschluss-der-oberflaeche.md)
- ausgehend (geplant, ADR-0046): Rechte-Seite [A00097](A00097-rechte-seite-der-oberflaeche.md) unter `#/board/<slug>/rechte`
- ausgehend (geplant, ADR-0044): Personen-Maske [A00095](A00095-personen-maske-der-oberflaeche.md) unter `#/personen`
- intern: Sendesperre der Masken [A00105](A00105-sendesperre-der-masken.md) (`maskenbausteine.sperreBeimSenden`), genutzt von jeder Anlege-, Ändern- und Sendemaske
- ausgehend: nichts anderes — keine direkte Datenbank, keine Server-Renderteile (Leitplanke 3)
- ausgehend (geplant, ADR-0093): Hauptnavigation [A00148](A00148-hauptnavigation-der-oberflaeche.md) — Kopfnavigation, Menü „Mehr“, g-Folgen
- ausgehend (geplant, ADR-0123): Aufgabenliste [A00183](A00183-aufgabenliste-seite-der-oberflaeche.md) — Seite `#/aufgaben` (Dialog D0014), liest `GET /api/aufgaben` ([A00151](A00151-aufgabenliste-lesen.md))
- ausgehend (geplant, ADR-0094): Kürzelhilfe [A00149](A00149-kuerzelhilfe-der-oberflaeche.md) — Dialog mit den Kürzeln des geltenden Orts
- ausgehend (geplant, ADR-0104): Schnelleingabe-Vorschau [A00160](A00160-schnelleingabe-vorschau-der-oberflaeche.md) — zeigt im Fenster „Neue Aufgabe“, was die Anlage aus dem Titeltext macht
- ausgehend (geplant, ADR-0095): Sitzungsende [A00150](A00150-sitzungsende-der-oberflaeche.md) — ein Tor vor dem Anmeldeformular verwirft DOM, Modulzustand und boardbezogene Speicherschlüssel
- ausgehend (geplant, ADR-0048): Aufgabenfenster [A00100](A00100-aufgabenfenster-der-oberflaeche.md) unter `#/board/<slug>/aufgabe/<guid>`

## Abhaengigkeiten

- [A00003 Host und API](A00003-host-und-api.md)
- [A00064 Lizenzhinweise](A00064-lizenzhinweise.md) (geplant) — die erzeugte Datei `LIZENZEN.md` und ihre Antwort

## Entscheidungen

- [ADR-0003: Oberfläche eingebettet, nur REST und Ereignisstrom](../ADRs/0003-oberflaeche-eingebettet.md) — Akzeptiert, 2026-11-28
- [ADR-0015: Board ansehen — Lese-API mit Kartenseiten, zuletzt benutztes Board, Adresse](../ADRs/0015-board-ansehen-lese-api-zuletzt-benutztes-board-und-adresse.md) — Akzeptiert, 2026-11-28 (Adresse `#/board/<slug>`)
- [ADR-0025: Lizenzhinweise mitliefern](../ADRs/0025-lizenzhinweise-mitliefern-erzeugte-datei-im-programm-utf-8-antwort-und-abdeckungspruefung-aus-der-programmbeschreibung.md) — Akzeptiert, 2026-11-30 (`LIZENZEN.md` erzeugt, Antwort `text/plain; charset=utf-8`, Link in der Fußzeile)
- [ADR-0030: Info-Bereich am Board — ein Text je Board ohne Historie, Version statt Sperre, eigener Markdown-Renderer, live über den gemeinsamen Ereignisstrom, Lage je Betrachter](../ADRs/0030-info-bereich-am-board-text-je-board-eigener-markdown-renderer-live-ueber-den-gemeinsamen-ereignisstrom-und-lage-je-betrachter.md) — Akzeptiert, 2026-11-30 (Info-Bereich, Markdown-Renderer `markdown.js`, Strom-Anschluss `strom.js`; Lage je Betrachter im Browser)
- [ADR-0048: Aufgabenfenster — Dialog über dem Board, eine Leseantwort je Aufgabe, PATCH mit freiwilliger Version, Verweise per Primärschlüssel, Meldung je Board](../ADRs/0048-aufgabenfenster-dialog-ueber-dem-board-eine-leseantwort-je-aufgabe-patch-mit-freiwilliger-version-verweise-per-primaerschluessel-und-meldung-je-board.md) — Akzeptiert, 2026-12-02 (Aufgabenfenster als `<dialog>`, Ansichten als Module)

## Offene Fragen

- Keine für I0001; die vorhandenen Dateien werden zunächst unverändert übernommen, der Umbau kommt mit den Oberflächen-Slices.

## Notizen / Quellen

Der Ordner `wwwroot/` bleibt im Host und wird als eingebettete Ressource ausgeliefert ([ADR-0009](../ADRs/0009-solution-nach-hausvorlage-bl-nach-topics.md), Tabelle alt → neu). Vorlage: `~/Projekte/kanbanD/web/` (nur lesen). Wiederverwendbar ohne Umbau sind die reinen Module `sichtzustand.js`, `sperre.js`, `warteschlange.js` (F21). Adressen der Oberfläche liegen hinter `#` (`#/board/<slug>`, später `#/board/<slug>/aufgabe/<guid>`; Router und Boardsicht: [A00030](A00030-board-sicht-der-oberflaeche.md); Dialog „Neue Aufgabe“ [A00033](A00033-neue-aufgabe-dialog.md) und Tastenregister [A00034](A00034-tastenregister.md), [ADR-0016](../ADRs/0016-aufgabe-anlegen-aufgabe-platz-oben-zustaendige-und-dialog.md), `#/boards/…` ist keine Route), erreichen den Server also nicht; deshalb liefert der Host für unbekannte Pfade `index.html`. Gebaut sind bisher `index.html` mit `seite.js` sowie `einrichtung.*` (I0012) und `anmeldung.*` (I0014: Anmeldeseite, Kontomenü, Abmelden); Tokens in `kd-tokens.css`, Grundformen in `kd-base.css`. Lizenz MIT; `LIZENZEN.md` (Schriften, Pakete, Laufzeit) wird erzeugt und ausgeliefert, siehe [A00064](A00064-lizenzhinweise.md) (F39, I0165).
