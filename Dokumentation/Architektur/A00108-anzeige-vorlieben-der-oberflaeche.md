---
id: A00108
name: Anzeige-Vorlieben der Oberfläche
code: wwwroot/thema-start, wwwroot/vorlieben
ebene: Komponente
eltern: A00006
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/wwwroot/kd-tokens.css
  - Source/KanbanE.Web/wwwroot/index.html
verwandt:
  - A00107
  - A00082
domaene: []
---

# Anzeige-Vorlieben der Oberfläche

## Verantwortung

Der Baustein wendet das Thema (und künftige Anzeige-Vorlieben, die erste ist „Signale oben“ in I0069) des angemeldeten Benutzers an, bevor die Seite zum ersten Mal gezeichnet wird, und schreibt Änderungen des Benutzers zum Server zurück.

## Schnittstellen

- `thema-start.js`: synchrones Skript als erstes im `<head>` (ohne `defer`, CSP `script-src 'self'`); liest `localStorage["kanbanE.anzeige"]` (Gerätespiegel, nur `{thema}`), prüft Länge vor `JSON.parse` und den Wert, setzt `documentElement.dataset.theme` auf `light`/`dark` (nur am Wurzelelement, nie an `.klasse-vorschau[data-theme]`); bei `system`, fehlend oder kaputt bleibt das Attribut weg — dann folgt `kd-tokens.css` per `prefers-color-scheme` dem System, **live ohne Skript**
- `vorlieben.js` (`kanbanE.vorlieben`): `anwenden(satz)` nach jedem `GET /api/wer` (Server gewinnt, schreibt den Spiegel, stellt ohne Neuladen um); `setze(feld, wert)` wendet sofort an, schreibt den Spiegel und schickt `PATCH /api/wer/vorlieben`, bei Fehler Rücknahme auf den letzten Serverstand und Meldung „Nicht gespeichert“; `signaleOben()` für die Boardsicht kommt mit I0069 (dort auch der Satz und der Schalter); `storage`-Ereignis folgt dem Spiegel anderer Tabs
- Bedienung: Eintrag „Anzeige“ im Kontomenü (Gestalt: Artboard des gestalter): Thema System/Hell/Dunkel als Auswahl und der Schalter „Tastenkürzel“ (I0254; der Schalter „Signale oben“ folgt mit I0069); Tastatur vollständig, Zustand ohne Farbe lesbar
- `index.html`: `<meta name="color-scheme" content="light dark">`

## Abhaengigkeiten

- [A00107 Vorlieben](A00107-vorlieben.md) (die API)
- [A00006 Eingebettete Oberfläche](A00006-eingebettete-oberflaeche.md): Kontomenü, `data-zustand="laedt"`
- Tokens `kd-tokens.css`: Blöcke `:root`, `@media (prefers-color-scheme:dark)` und `[data-theme="dark"]` tragen dieselben Werte (Driftprobe)

## Entscheidungen

- [ADR-0060](../ADRs/0060-anzeige-vorlieben-je-benutzer-eigene-tabelle-mit-typisierten-spalten-lesen-in-get-api-wer-aendern-per-patch-nur-mit-sitzung-thema-vor-dem-ersten-zeichnen-aus-geraetespiegel-server-gewinnt.md) — Akzeptiert, 2026-12-08; Ergänzungsvermerk 2026-12-08: „Signale oben“ nach I0069
- [ADR-0096: Tastenkürzel ein- und ausschalten](../ADRs/0096-tastenkuerzel-ein-und-ausschalten-spalte-je-benutzer-wirkung-im-register-aus-der-kombination-abgeleitet-patch-mit-mehreren-typisierten-feldern-schalter-in-anzeige-und-kuerzelhilfe.md) — Akzeptiert, 2026-12-14 (Soll: Zustand je Feld, Schalter „Tastenkürzel“)

## Offene Fragen

- Sofortiges Umstellen mit Rücknahme (Empfehlung ja): Frage 4 des ADR; Frage 3 (Anmeldeseite im zuletzt benutzten Thema) ist vom PO entschieden (ja).
- Gestalt des Eintrags „Anzeige“ und des dunklen Themas in allen Zuständen: Artboard des gestalter, bevor gebaut wird.

## Notizen / Quellen

Kontrastnachweis (beide Themen, 4,5:1 für Text, 3:1 für Linien und Zeichen): (1) Einheitstest liest `kd-tokens.css`, löst `var()` und `oklch()` auf und prüft eine Paarliste als Daten für `:root` und `[data-theme="dark"]`, dazu die Driftprobe zwischen den beiden dunklen Blöcken; (2) Browserprobe nach Muster `FeldkontrastImBrowser` in hell, erzwungen dunkel und System mit emuliertem Dunkel, gemessen an Kopfzeile, Board, Aufgabenfenster, Kontomenü, Anmeldeseite. Eine Lücke im Bestand wird in dieser Interaction behoben.

Erster Test (Browser): `mi` wählt „Dunkel“, neuer Browserkontext, Anmeldung → es gilt; „System“ mit Emulation dunkel → hell → dunkel ohne Neuladen; Neuladen mit „Dunkel“ und CPU-Drosselung zeigt nie einen hellen ersten Zug (Mutant: `defer` am Skript → rot). Der Rest als Test des Moduls (Treiber in-process, Speicher wirft im Privatmodus → Darstellung bleibt wirksam).

**Soll (I0254, ADR-0096)**: `vorlieben.js` führt bestätigten Wert, aktuellen Wert, jüngste offene Wahl und Zähler **je Feld** (`thema`, `tastenkuerzel`), je Feld eine Reihe und ein `PATCH` nur mit diesem Feld; Rücknahme und Ereignis `nicht-gespeichert` tragen `feld`; `tastenkuerzel()` ist die eine Quelle für beide Schalter (Gruppe „Tastenkürzel“ in `anzeige.js`, Zeile in `kuerzelhilfe.js`); jede Anzeige und jede Rücknahme setzt auch `tasten.setzeZeichenkuerzel`. Kein Gerätespiegel für den Schalter (`thema-start.js` unberührt); `anwenden(satz)` deutet ein fehlendes Feld als an. Zweiter Tab folgt erst beim nächsten Seitenstart. Erster Test (Modul, verzögerter Fake): Wahl aus → Register aus; 500 → zurück auf an, Register an, `nicht-gespeichert` mit `feld`; zwei Wahlen schnell → die jüngste gewinnt; das Thema bleibt davon unberührt.

Betrieb: keine Konfiguration; Fehlerpfade: 401 → Anmeldeseite (Spiegel bleibt), Netzfehler beim Sichern → Rücknahme mit Meldung. Die Gerätespeicher `kanbanE.info.<slug>` und `kanbanE.teilaufgaben.ausgeblendet` bleiben unberührt.
