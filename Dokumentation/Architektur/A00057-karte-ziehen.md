---
id: A00057
name: Karte ziehen
code: wwwroot/karte-ziehen.js
ebene: Komponente
eltern: A00006
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/wwwroot/karte-ziehen.js
verwandt:
  - A00030
  - A00034
  - A00055
domaene: []
---

# Karte ziehen

## Verantwortung

Das Modul übersetzt eine Zeigerbewegung (Maus, Stift, Touch) von einer Karte zu einer Einfügestelle in einer Spalte in den Aufruf `bewegeKarte(aufgabe, spalte, index)`.

## Schnittstellen

- eingehend: `pointerdown`/`pointermove`/`pointerup`/`pointercancel` und `Escape` auf den Karten der Board-Sicht ([A00030](A00030-board-sicht-der-oberflaeche.md)); der Beginn nach 5 px Bewegung (Maus, Stift) bzw. nach 350 ms Halten ohne 8 px Bewegung (Touch)
- ausgehend: `POST /api/boards/{slug}/bewegen` mit `{aufgabe, spalte, index?}` ([A00055](A00055-karte-bewegen.md), [A00003](A00003-host-und-api.md)); danach `GET …/spalten/{id}/karten` für Herkunfts- und Zielspalte ([A00028](A00028-board-ansehen.md))
- ausgehend: Ansagezone (`aria-live`) der Sicht — jeder Zug und jeder Abbruch wird gesprochen; dieselbe Aktion kommt ohne Ziehen aus der Tastatur (I0063, über das Tastenregister [A00034](A00034-tastenregister.md)) und dem Kontextmenü (I0057)
- Vertrag mit der Sicht: die Sicht sendet die Züge eines Boards **nacheinander** (eine Kette), zeichnet die Karte sofort an der neuen Stelle, setzt sie bei Fehler zurück und lässt nur die jüngste Lesung einer Spalte zeichnen

## Abhaengigkeiten

- [A00006 Eingebettete Oberfläche](A00006-eingebettete-oberflaeche.md)
- [A00030 Board-Sicht der Oberfläche](A00030-board-sicht-der-oberflaeche.md) (Spalten, Karten, Lesungen, Ansagezone)
- [A00055 Karte bewegen](A00055-karte-bewegen.md) (Server)

## Entscheidungen

- [ADR-0022: Karte bewegen — Platz zwischen zwei Karten, Sperre je Board, Historie nur für den Spaltenwechsel, API mit Index, Ziehen per Zeiger](../ADRs/0022-karte-bewegen-platz-zwischen-karten-sperre-je-board-historie-nur-fuer-den-spaltenwechsel-und-ziehen-per-zeiger.md) — Akzeptiert, 2026-11-29 (Entscheidung 5)

## Offene Fragen

- Trägt Zeiger-Ziehen auf Touch (Halten 350 ms, Scrollen der Spalte bleibt)? Der Spike im Browser (Maus und Touch-Nachahmung bei 320 px) ist die erste Bubble; misslingt Touch, gilt für Touch das native Ziehen und für Maus der Zeiger — das Modul ist ersetzbar, die API ändert sich nicht.
- Marke der Einfügestelle, Farbe, Bewegung und Handy-Sicht: Artboard D0007 des gestalters (Material 3, `prefers-reduced-motion`).

## Notizen / Quellen

Das Modul kennt Karte, Spalte und Stelle, nie die Position. Der Index zählt die Karten der Zielspalte **ohne die bewegte Karte**; die geladenen Seiten einer Spalte sind immer ein Anfang, der Index der sichtbaren Lücke ist darum der Index auf dem Server. Abbruch ohne Senden: Escape, `pointercancel`, Loslassen außerhalb einer Spalte. Selbst-Scrollen am Rand (PO #62, R00014): hält der Zeiger die gegriffene Karte an den Rand der Bahnen oder einer Spalte, scrollt die Sicht dort von selbst, solange er hält — die Bahnen waagerecht, die Spalte senkrecht; Randzone von der Zielgröße `--kd-ziel`, gleichmäßige Geschwindigkeit, ohne Animation, auch bei `prefers-reduced-motion`; Zone und Geschwindigkeit entscheiden gestalter und entwickler. Es ist nötig, weil beim Ziehen mit dem Finger das Wischen der Bahnen durch die Geste besetzt ist: ohne Randscrollen wäre bei 360 px nur die angeschnittene Nachbarspalte erreichbar. Titel nur über `textContent`. WCAG 2.2 SC 2.5.7: jedes Ziehen hat einen Weg ohne Ziehen. Vorlage: natives Ziehen in `kanbanD` `web/app.js` (nur gelesen).

Erster Test (Browser, Zeigerereignisse; verzögert antwortender Fake): Karte X aus „Zu erledigen“ über die zweite Lücke von „In Arbeit“ (A, B, C) loslassen → Aufruf mit `index: 1`, Reihenfolge A, X, B, C sofort, nach der Antwort gelesen; Escape mitten im Ziehen → kein Aufruf, X an der alten Stelle; Antwort 403 → X zurück, Ansage nennt den Grund; zwei schnelle Züge → zwei Aufrufe nacheinander, am Ende der Stand des zweiten. Das Kreuzprodukt Ausgang × Abbruchweg × Eingabeart steht in ADR-0022, „Durchsetzung“. Ersetzte Provider: Server (Fake mit einstellbarer Verzögerung je Anfrage).

Betrieb: keine Konfiguration. Fehlerpfade und Wortlaute (freigegeben, PO #62, `AI-Team/po-entscheidungen.md`; Ansagen in der Ansagezone, Meldungen als `role="alert"`, Titel nur als Text):

| Ausgang | Karte | Meldung | Ansage | Spalten |
|---|---|---|---|---|
| 200 `bewegt: true` | bleibt an der neuen Stelle | keine | „„<Titel>“ liegt jetzt in „<Spalte>“ an Platz <n>.“ | beide neu gelesen |
| 200 `bewegt: false` | bleibt | keine | „„<Titel>“ bleibt in „<Spalte>“ an Platz <n>.“ | beide neu gelesen |
| 403 `recht.fehlt` | zurück | „Du darfst auf diesem Board keine Karten bewegen.“ | „Bewegen abgewiesen: <Meldung>“ | nicht neu gelesen |
| 404 `aufgabe.nicht-gefunden` und `board.nicht-gefunden` | zurück | „Diese Karte gibt es auf dem Board nicht mehr.“ (ein Text für beide, verrät nichts über ein unsichtbares Board) | „Bewegen abgewiesen: <Meldung>“ | nicht neu gelesen |
| 400 `spalte.ungueltig` | zurück | „Diese Spalte gibt es nicht mehr.“ | „Bewegen abgewiesen: <Meldung>“ | nicht neu gelesen |
| 500 und jeder andere Fehlerstatus mit Antwort (400 mit anderem Code, 413, 415, 429, 503) | zurück | „Die Karte konnte nicht bewegt werden.“ | „Bewegen fehlgeschlagen: <Meldung>“ | nicht neu gelesen (PO nennt 500 ausdrücklich; die übrigen wie 500) |
| Netzabbruch oder keine Antwort nach 15 s (I0072) | zurück, dann zeigt die Neulesung den Stand des Servers | „Die Bewegung konnte nicht bestätigt werden.“ (gedämpfte Fläche, ohne Zusatz, ohne Wiederholungsknopf) | „Die Bewegung konnte nicht bestätigt werden. Die Spalten werden neu gelesen.“ | beide sofort neu gelesen |
| 401 | — | keine, Anmeldeseite (ADR-0012) | — | — |
| Abbruch (Escape, Loslassen außerhalb, `pointercancel`) | zurück, nichts gesendet | keine | „Bewegen abgebrochen.“ | — |

Der unbestätigte Zug darf nicht „nichts geändert“ behaupten: er kann auf dem Server gelungen sein, und die Historie ist die Wahrheit (Vision, Zielbild 4). Ein Wiederholen schadet nicht (`bewegt: false`, ADR-0022), darum braucht es keinen Zusatz und keinen Knopf; das Neulesen beantwortet die Frage. Eine inzwischen entfernte Karte oder Spalte zeigt erst I0070 (live) von selbst, bis dahin das Neuladen. Die Ansagen bei Greifen („Gegriffen: „<Titel>“. Der Platz bleibt frei.“) und Einfügestelle („Einfügestelle: oben in „<Spalte>“.“ bzw. „Einfügestelle: Platz <n> in „<Spalte>“.“) spricht das Modul nur, wenn die Stelle wechselt.
