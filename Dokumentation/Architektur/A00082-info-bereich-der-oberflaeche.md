---
id: A00082
name: Info-Bereich der Oberfläche
code: wwwroot/info-bereich
ebene: Komponente
eltern: A00006
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/wwwroot/info-bereich.js
  - Source/KanbanE.Web/wwwroot/info-bereich.css
verwandt:
  - A00030
  - A00079
  - A00083
  - A00084
domaene: []
---

# Info-Bereich der Oberfläche

## Verantwortung

Der Info-Bereich ist die einblendbare Fläche der Boardsicht, in der der Text eines Boards gerendert steht oder bearbeitet wird.

## Schnittstellen

- eingehend: der Knopf „Info“ in der Kopfzeile der Boardsicht ([A00030](A00030-board-sicht-der-oberflaeche.md)) blendet ein und aus; `info.geaendert` aus dem Strom-Anschluss ([A00084](A00084-strom-anschluss-der-oberflaeche.md)) löst genau ein Nachlesen aus (Laufnummer, höchstens ein Lesen je Sicht, danach höchstens ein weiteres)
- ausgehend: `GET` und `PUT /api/boards/{slug}/info` ([A00079](A00079-board-info.md)); `PUT` schickt immer die beim Öffnen von „Bearbeiten“ gelesene `version`
- ausgehend: `markdownHtml` aus [A00083](A00083-markdown-renderer.md) — der Info-Bereich ist die einzige Stelle, die dessen Ausgabe in `innerHTML` setzt ([X00013](Aspekte/X00013-darstellung-fremden-textes.md))
- ausgehend: `localStorage` (`kanbanE.info.<slug>`: sichtbar, Seite oben/unten/links/rechts, Größe) hinter `Infolage.lade/speichere`, gelesen mit Prüfung und Klemmung (160 px bis 60 % des Fensters), Vorgabe ausgeblendet, rechts, 320 px

## Abhaengigkeiten

- [A00030 Board-Sicht der Oberfläche](A00030-board-sicht-der-oberflaeche.md)
- [A00083 Markdown-Renderer](A00083-markdown-renderer.md)
- [A00084 Strom-Anschluss der Oberfläche](A00084-strom-anschluss-der-oberflaeche.md)
- [A00079 Board-Info](A00079-board-info.md) (die API)

## Entscheidungen

- [ADR-0030: Info-Bereich am Board](../ADRs/0030-info-bereich-am-board-text-je-board-eigener-markdown-renderer-live-ueber-den-gemeinsamen-ereignisstrom-und-lage-je-betrachter.md) — Akzeptiert, 2026-11-30

## Offene Fragen

- Gilt F20 (Vorlieben je Benutzer in der Datenbank) auch für Lage und Größe? Entschieden mit [ADR-0060](../ADRs/0060-anzeige-vorlieben-je-benutzer-eigene-tabelle-mit-typisierten-spalten-lesen-in-get-api-wer-aendern-per-patch-nur-mit-sitzung-thema-vor-dem-ersten-zeichnen-aus-geraetespiegel-server-gewinnt.md) Entscheidung 5: Lage und Größe bleiben je Gerät hinter `Infolage` (Bestätigung durch den product-owner steht aus, Frage 1 des ADR).
- Vorgabe ausgeblendet oder, bei vorhandenem Text, eingeblendet (Empfehlung: ausgeblendet mit Hinweis am Knopf)? Entscheidet der product-owner mit dem Artboard (Offene Frage 6).
- Gestalt aller Zustände (vier Seiten, leer, gesetzt, Bearbeiten, Konflikt, Handy 360 px): Artboard D0007 des gestalter, bevor gebaut wird.

## Notizen / Quellen

Zustände: ausgeblendet, leer („Noch keine Info.“), gesetzt mit „Zuletzt geändert von <Name> am <TT.MM.JJJJ hh:mm>“ (Ortszeit), Bearbeiten (Textfeld ohne `maxlength`, Zähler in Codepunkten, Speichern, Abbrechen), Konflikt (409: Entwurf bleibt, „Meine Fassung speichern“, „Neuen Text laden“), zu schnell (503: „Bitte gleich noch einmal“, Entwurf bleibt), Ladefehler. Ein Ereignis überschreibt nie einen offenen Entwurf (Hinweis „Geändert von … um …“). „Bearbeiten“ erscheint nur mit Stufe `bearbeiten` (das Recht kommt mit der Board-Antwort). Größe am Griff mit Zeiger und Tastatur (Pfeile); auf dem Handy nur oben und unten; Fokus bleibt nach dem Speichern auf dem Knopf. Überschriften des Textes laufen eine Stufe unter der `h2` „Info“.

Erster Test (Browser, Hot Path): zwei Sichten auf dasselbe Board, ein Agent setzt den Text über die API → beide zeigen ihn in unter 1 s, das Ausblenden und Einblenden und Neuladen behalten Seite und Größe; der Rest als Test gegen die Module (Treiber in-process); verzögert antwortender Fake für Lesen und Speichern (Gelerntes „UI-Tests mit verzögert antwortendem Fake“).

Betrieb: keine Konfiguration; Fehlerpfade: 401 → Anmeldeseite (Adresse merken), 404 → Bereich fehlt mit der Boardmeldung, 5xx und Netzfehler → Meldung mit „Erneut versuchen“, Entwurf bleibt.
