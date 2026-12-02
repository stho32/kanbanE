---
id: A00083
name: Markdown-Renderer
code: wwwroot/markdown.js
ebene: Komponente
eltern: A00006
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/wwwroot/markdown.js
verwandt:
  - A00082
  - A00064
domaene: []
---

# Markdown-Renderer

## Verantwortung

Der Renderer wandelt fremden Text in eine feste Liste harmloser HTML-Elemente.

## Schnittstellen

- eingehend: `markdownHtml(md, stufe = 2)` für Blöcke, `markdownInline(text)` und `markdownOhneMarken(text)` für eine Zeile; reine Zeichenketten, kein DOM-Zugriff, keine Abhängigkeit; `window` als Ziel der Exporte
- ausgehend: nichts — die Ausgabe setzt allein [A00082](A00082-info-bereich-der-oberflaeche.md) in `innerHTML`; später die Beschreibung der Aufgabe (I0102)
- ausgehend (geplant, ADR-0048): die Ausgabe gelangt nur über **eine** Senke in die Seite (eine Funktion in einer Datei), die Info-Bereich und [A00100 Aufgabenfenster](A00100-aufgabenfenster-der-oberflaeche.md) teilen; Beschreibung (I0102/I0103), später Kommentare (I0105) und Teilaufgaben (I0104, inline)

## Abhaengigkeiten

- Keine; übernommen aus kanbanD `web/markdown.js` (Stand `254a9610`, MIT) — Lizenzzeile unter „Übernommene Gestaltung“ in [A00064 Lizenzhinweise](A00064-lizenzhinweise.md)

## Entscheidungen

- [ADR-0030: Info-Bereich am Board](../ADRs/0030-info-bereich-am-board-text-je-board-eigener-markdown-renderer-live-ueber-den-gemeinsamen-ereignisstrom-und-lage-je-betrachter.md) — Akzeptiert, 2026-11-30
- [ADR-0048: Aufgabenfenster — Dialog über dem Board, eine Leseantwort je Aufgabe, PATCH mit freiwilliger Version, Verweise per Primärschlüssel, Meldung je Board](../ADRs/0048-aufgabenfenster-dialog-ueber-dem-board-eine-leseantwort-je-aufgabe-patch-mit-freiwilliger-version-verweise-per-primaerschluessel-und-meldung-je-board.md) — Akzeptiert, 2026-12-02 (Beschreibung über denselben Renderer, eine Senke)

## Offene Fragen

- Keine.

## Notizen / Quellen

Regeln (kanbanD-ADR-0030, hier unverändert bis auf Adressen): erst maskieren, dann formatieren (U+0000 vorher entfernt); feste Elementliste `p br h2`–`h6 ul ol li blockquote pre code strong em del hr a table thead tbody tr th td` samt `div`-Hülle der Tabelle, **nie `img`**; aus dem Text stammt nur der `href`; `target="_blank" rel="noopener"` an jedem Link; Geschütztes wird nicht formatiert; Unterstrich nur an Wortgrenzen; Ausgabe in der Größenordnung der Eingabe (50 Spalten, 5000 Zellen, 8 Listenebenen). **Änderungen gegenüber kanbanD**: Adressen nur `http://` und `https://` mit Rechner (kein `mailto`, `vscode`, relativ, `//host`); der Zweig `pfade` (R00242, Laufansicht) entfällt.

Probe (ADR-0030): mit der Verengung 524 von 547 kanbanD-Tests grün, 21 rot — alle Fixturen mit `mailto`, `vscode` oder relativen Adressen; 34 feindliche Eingaben im Chromium: 0 Verstöße, kein Skript.

Erster Test (Browser, DOM-Sicherheit, eine Seite für die ganze Belegliste): die 34 Eingaben der Probe und die Adressen aus kanbanDs `markdown-adressen.test.js` → je Ausgabe nur Elemente und Attribute der Liste, jeder `href` `https?://rechner`, kein Skript, kein Dialog; Mutanten: `javascript:` in der Positivliste, Maskierung entfernt, `rel` entfällt → rot. Der feste Vergleich „vorher = nachher“ wird mit den 21 geänderten Paaren neu festgelegt (im Commit genannt). Ersetzte Provider: keine.

Betrieb: kein Start; ein Fehler im Renderer zeigt den Rohtext (`textContent`), nie ein halbes HTML.
