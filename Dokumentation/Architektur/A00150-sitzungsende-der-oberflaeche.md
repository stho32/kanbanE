---
id: A00150
name: Sitzungsende der Oberfläche
code: wwwroot/sitzungsende.js
ebene: Komponente
eltern: A00006
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/wwwroot/anmeldung.js
  - Source/KanbanE.Web/wwwroot/board-sicht.js
  - Source/KanbanE.Web/wwwroot/info-bereich.js
  - Source/KanbanE.Web/wwwroot/info-lage.js
  - Source/KanbanE.Web/wwwroot/spaltenlage.js
  - Source/KanbanE.Web/wwwroot/teilaufgaben-lage.js
  - Source/KanbanE.Web/wwwroot/navigation.js
verwandt:
  - A00030
  - A00082
  - A00084
  - A00125
  - A00148
domaene: []
---

# Sitzungsende der Oberfläche

## Verantwortung

Der Baustein ist das eine Tor, durch das jeder Weg zum Anmeldeformular geht (Abmelden mit 204, Sitzungsablauf, jedes 401 irgendeines Wegs): Er verwirft vor dem Formular allen sitzungsgebundenen Zustand der Oberfläche — Inhalt im DOM (auch versteckt), Zustand in Modulvariablen, boardbezogene Browserspeicher-Schlüssel, offene Ströme. Danach ist die Seite so leer wie nach dem ersten Laden, nur die Adresse bleibt (Rückkehr nach [ADR-0012](../ADRs/0012-anmelden-und-abmelden.md)).

## Schnittstellen

- eingehend: `Sitzungsende.registriere(name, verwirf)` — jedes Modul mit sitzungsgebundenem Zustand meldet beim Laden sein `verwirf` an (statt der Liste von 23 Aufrufen in `anmeldung.js:20–42`); `Sitzungsende.registriereSpeicher(praefix)` — jede Zugriffsstelle auf `localStorage` meldet den Präfix ihrer Schlüssel an (`kanbanE.info.`, `kanbanE.spalten.`, `kanbanE.teilaufgaben.`); Ausnahmen mit Grund (heute nur `kanbanE.anzeige` = Thema, eine Gerätewahl ohne Inhalt). **Präfixe tragen den Punkt** (`kanbanE.info.` trifft `kanbanE.info.personal`, nicht `kanbanE.informationen`); die Gegenliste ist die Sicherheitsleine: ein vergessener Präfix heißt „zu viel gelöscht“ statt „Leck“, ein künftiger bleibender Schlüssel muss in die Ausnahmeliste und bekommt eine eigene Probe
- eingehend (Auslöser): `Sitzungsende.beende()` aus `anmeldung.zeigeAnmeldeseite` (die 27 Dateien mit 49 Aufrufen rufen unverändert diese eine Funktion); **wiederholbar, nicht „zweites ohne Wirkung“**: jedes Mal erhöht es die Epoche, bricht laufende Fragen ab, ruft alle `verwirf` und räumt den Speicher erneut (ein spät eintreffender Rest oder ein Wettlauf wird so beim nächsten Aufruf erwischt); auch als Gürtel beim erfolgreichen Anmelden vor dem ersten Zeichnen
- eingehend (Epoche): `Sitzungsende.epoche()` — Zähler, den jedes `beende()` erhöht; `Sitzungsende.abbruchsignal()` — ein gemeinsamer `AbortSignal` je Epoche. `seite.frage` merkt sich die Epoche beim Start, hängt das Signal an seinen `fetch` und prüft sie **nach** dem Lesen der Antwort: stimmt sie nicht mehr, kehrt `frage` nie zurück (wie beim Passwortpflicht-Haken, `new Promise(function () {})`) — weder `status: 0` (das würde eine Fehlermeldung zeichnen) noch ein Inhalt. Dasselbe gilt für Strom-Rückrufe: Rahmen aus früherer Epoche zeichnen nichts
- eingehend (Abmelden): in `anmeldung.js` gilt für `DELETE /api/sitzung` **204 und 401** als Sitzungsende (Tor, bei 401 mit „Deine Sitzung ist abgelaufen.“); **5xx, Netzfehler und Zeitüberschreitung (`status 0`) verwerfen nicht** — die Sitzung besteht möglicherweise weiter, die Seite bleibt mit Fehlermeldung stehen und Abmelden ist wiederholbar
- ausgehend: ruft jedes angemeldete `verwirf` (Reihenfolge: zuletzt angemeldet zuerst; ein Fehler eines `verwirf` bricht die übrigen nicht ab, wird gezählt und in der Konsole genannt `sitzungsende.verwirf-fehlgeschlagen <name>`), **schließt Ströme und Timer**: jedes `verwirf` eines Moduls mit `EventSource` oder Timer schließt sie (`Strom.schliesse`, `clearTimeout`/`clearInterval`) — Strom der Reiter (`weitere.*` in `strom.js:oeffne`) und Wiederverbinden eingeschlossen; entfernt aus `localStorage` jeden Schlüssel mit angemeldetem Präfix **und zusätzlich jeden Schlüssel unter `kanbanE.` außer der Ausnahmeliste** (Gegenliste, E2) (und leert `sessionStorage`, in dem heute nichts liegt)

## Zustandsorte (Bestand am Quelltext von `karte/301` = `main` 74e1d225)

| Ort | Beispiele | Wer verwirft heute |
|---|---|---|
| DOM der statischen `index.html`, Module binden ihre Knoten beim Laden per `getElementById` | Bahnen und Karten (`bahnen`), Titelzeile, Chips, Umschalter (`board-aktuell`, `board-optionen`), Info (`info-inhalt`, Feld, Editor), Aufgabenfenster, Dialoge | die `verwirf` der Seiten (23 Aufrufe in `zeigeAnmeldeseite`, `anmeldung.js:20–42`) leeren ihre Knoten; **`boardsicht.verberge` setzt nur `hidden`** (`board-sicht.js:70–84`, `zeigeZustand("", [])` leert `bahnen` nicht), **`infoBereich.schliesse` versteckt nur** (`info-bereich.js:93–103`), **Boardwechsel und Board-Anlegen** (`board-wechsel.js`, `board-anlegen.js`) werden gar nicht gerufen |
| Modulvariablen | `gezeigtesBoard`, `boards` und Suchstand im Wechsel, `navigation.board = { slug, recht }` ([A00148](A00148-hauptnavigation-der-oberflaeche.md), bleibt nach Verlassen absichtlich stehen), `letzteAllgemeinAdresse`, `kontoname` | teilweise |
| `localStorage` | `kanbanE.info.<slug>` ([ADR-0030](../ADRs/0030-info-bereich-am-board-text-je-board-eigener-markdown-renderer-live-ueber-den-gemeinsamen-ereignisstrom-und-lage-je-betrachter.md)), `kanbanE.spalten.<slug>` ([ADR-0076](../ADRs/0076-spalte-zusammenklappen-betrachterzustand-je-geraet-und-board-nach-spalten-id-im-browserspeicher-hinter-einer-zugriffsstelle-ein-schalter-im-spaltenkopf-der-streifen-ist-der-aufklapper-kein-ablageziel.md)), `kanbanE.teilaufgaben.ausgeblendet` (Aufgaben-Kennungen); bleibend: `kanbanE.anzeige` (Thema) | niemand — der Slug im Schlüssel verrät einem Nachfolger, dass es das Board gibt |
| `sessionStorage`, Cookies außer dem Sitzungs-Cookie | — | nichts vorhanden |
| offene `EventSource` | Strom des Boards ([A00084](A00084-strom-anschluss-der-oberflaeche.md)) | `Strom.schliesse` über `boardsicht.verberge` |
| Adresse (`#/…`) | zuletzt geöffnete Route | bleibt (ADR-0012); sie trägt Slug oder Kennung, aber nie Inhalt, und der Server entscheidet nach der Anmeldung |

Es gibt im Frontend **kein Modell außerhalb des DOM** (kein Store, kein Framework): was die Seite weiß, steht in Knoten und in Variablen der Module. Darum kann ein Reset nicht „den Store leeren“, er muss jedes Modul fragen.

## Abhaengigkeiten

- [A00006 Eingebettete Oberfläche](A00006-eingebettete-oberflaeche.md)
- [A00030 Board-Sicht der Oberfläche](A00030-board-sicht-der-oberflaeche.md)
- [X00003 Authentifizierung und Sitzung](Aspekte/X00003-authentifizierung-und-sitzung.md)

## Entscheidungen

- [ADR-0095: Sitzungsende der Oberfläche](../ADRs/0095-sitzungsende-der-oberflaeche-ein-tor-mit-anmeldung-der-verwirf-funktionen-und-speicherpraefixe-statt-neuladen-ein-abtasttest-liest-das-ganze-dom-und-den-speicher-mit-fremden-markern.md) — Vorgeschlagen, 2026-12-14

## Offene Fragen

- PO: Lage (zugeklappte Spalten, Info-Lage, ausgeblendete Teilaufgaben) geht bei jedem Abmelden und Ablauf verloren — Empfehlung: ja ([ADR-0095](../ADRs/0095-sitzungsende-der-oberflaeche-ein-tor-mit-anmeldung-der-verwirf-funktionen-und-speicherpraefixe-statt-neuladen-ein-abtasttest-liest-das-ganze-dom-und-den-speicher-mit-fremden-markern.md), Frage 1).
- PO: ein anderer Tab desselben Browsers (anderes Konto angemeldet) — Empfehlung: eigene Karte (Frage 2).

## Notizen / Quellen

Erster Test (Browser, Hot Path): `mi` öffnet Personal mit Info, meldet sich ab; im gesamten DOM (`outerHTML`, alle `value`, alle Attribute, `template.content`) und in `localStorage` steht kein Marker von Personal mehr; `jb` meldet sich ohne Neuladen an, sieht nur Entwicklung mit drei Karten. Positivkontrolle: vor dem Abmelden findet derselbe Scan die Marker. Ersetzte Provider: keine (echter Browser); Modultest mit Fake-Speicher für `registriereSpeicher`.

Betrieb: keine Konfiguration; Fehlerpfad — scheitert ein `verwirf`, läuft das Tor weiter und meldet den Namen in der Konsole; der Abtasttest ist der Wächter.

Belege: `anmeldung.js:20–42,689,722–728`, `board-sicht.js:70–84,1791–1810`, `info-bereich.js:93–103`, `info-lage.js:10–25`, `spaltenlage.js:36–53`, `teilaufgaben-lage.js:4,24`, `navigation.js:45`; Befund UX-Review #90 (`.factory/laeufe/90-ux-reviewer-1.md`) (Muss).
