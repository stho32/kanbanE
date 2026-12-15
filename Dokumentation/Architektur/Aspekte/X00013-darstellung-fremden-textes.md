---
id: X00013
name: Darstellung fremden Textes
art: Aspekt
geltung: Makro
befund: Einheitlich
hausantwort: ""
betrifft:
  - A00006
  - A00030
  - A00082
  - A00083
  - A00100
  - A00138
  - A00158
herkunft: dialog
quellen:
  - Source/KanbanE.Web/wwwroot/
  - Dokumentation/ADRs/0030-info-bereich-am-board-text-je-board-eigener-markdown-renderer-live-ueber-den-gemeinsamen-ereignisstrom-und-lage-je-betrachter.md
---

# Darstellung fremden Textes

## Hausantwort

Keine — der Katalog lässt das je System entscheiden; entschieden ist es in [ADR-0030](../../ADRs/0030-info-bereich-am-board-text-je-board-eigener-markdown-renderer-live-ueber-den-gemeinsamen-ereignisstrom-und-lage-je-betrachter.md): Text von Menschen und Agenten kommt nur als `textContent` oder als Ausgabe des Markdown-Renderers in die Seite; es gibt keine Content-Security-Policy als zweite Schranke.

## Systemantwort

- Fremder Text (Titel, Namen, Info-Text, später Beschreibung und Kommentare) wird mit `textContent` oder `createElement` gesetzt; die Boardsicht tut das heute durchgängig.
- Markdown läuft ausschließlich durch [A00083](../A00083-markdown-renderer.md): erst maskieren, feste Elementliste, feste Attributliste, Adressen nur `http(s)`, nie `img`.
- Die Notiz einer Spalte (I0076, [A00158](../A00158-spalteneinstellungen.md), ADR-0103) ist Fremdtext: Tooltip und Einstellungsseite setzen sie mit `textContent`; die Farbe der Spalte kommt als Palettenname über eine feste Tabelle auf `data-farbe`, nie als Wert in `style`.
- `innerHTML` und seine Verwandten stehen nur an zwei Stellen: in `info-bereich.js` für die Ausgabe des Renderers ([A00082](../A00082-info-bereich-der-oberflaeche.md)) und in der einen festen SVG-Zeile der Boardsicht.
- Ab ADR-0048 ([Aufgabenfenster](../../ADRs/0048-aufgabenfenster-dialog-ueber-dem-board-eine-leseantwort-je-aufgabe-patch-mit-freiwilliger-version-verweise-per-primaerschluessel-und-meldung-je-board.md)) gelangt Renderer-Ausgabe nur über **eine** Senke in die Seite, die Info-Bereich und Aufgabenfenster teilen; der Architekturtest `HtmlSenkenTests` nennt danach diese Stelle statt `info-bereich.js:116`. Beschreibung, Labels, Herkunft und Klassenschlüssel der Aufgabe sind fremder Text.

## Abweichungen

- A00030, `Source/KanbanE.Web/wwwroot/board-sicht.js:263`: `plusDomElement.innerHTML` mit fester SVG-Zeichenkette, ohne Fremdtext — die benannte Ausnahme der Regel, kein Befund.

## Offene Fragen

- Eine Content-Security-Policy (`default-src 'self'`, `object-src 'none'`, `base-uri 'none'`, `frame-ancestors 'none'`) und `Referrer-Policy: no-referrer` wären die zweite Schranke; beides ist nicht Teil von ADR-0030 und braucht eine Probe gegen die bestehende Oberfläche (Schriften, `style` aus dem Skript). Vorschlag an den Director, kein Muss.

## Notizen / Quellen

Durchsetzung (Makro): (a) Wächter als Architekturtest über `wwwroot/*.js` (nächste freie R-Nummer, Quelltext wie R1–R8): `innerHTML`, `outerHTML`, `insertAdjacentHTML`, `document.write`, `createContextualFragment` nur in `info-bereich.js` und der einen SVG-Zeile; Mutant: `innerHTML` in einer anderen Datei → rot; (b) Browser-Test der Belegliste feindlicher Texte (A00083) mit Mutanten; (c) Review-Punkt des security-reviewer bei jeder Änderung an `markdown.js` oder neuer Senke. Probe: ADR-0030, Abschnitt „Erprobt“ (34 Eingaben im Chromium, 0 Verstöße).
