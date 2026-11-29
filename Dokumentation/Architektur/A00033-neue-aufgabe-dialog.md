---
id: A00033
name: Neue-Aufgabe-Dialog der Oberfläche
code: wwwroot/aufgabe-neu
ebene: Komponente
eltern: A00006
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/wwwroot/
verwandt:
  - A00030
  - A00034
  - A00031
domaene: []
---

# Neue-Aufgabe-Dialog der Oberfläche

## Verantwortung

Die Komponente ist das Fenster „Neue Aufgabe“ über dem Board: Titel eingeben, mit Strg+Enter anlegen, mit Umschalt+Strg+Enter für die nächste offen lassen; sie schreibt nur über die API.

## Schnittstellen

- eingehend: Tastenregister-Eintrag `n` im Ort „Board“, „+“ im Spaltenkopf, „+ Neue Aufgabe“; Strg+Enter und Umschalt+Strg+Enter im Fenster ([A00034](A00034-tastenregister.md))
- ausgehend: `POST /api/aufgaben` mit `{titel, board, zustaendige: [kuerzel], spalte?}`; `GET /api/wer` für das Kürzel der Vorbelegung ([A00003](A00003-host-und-api.md))
- ausgehend: nach `201` die Spalte neu lesen (`boardsicht.aktualisiereSpalte`) und, wenn das Fenster über ein Spalten-„+“ geöffnet wurde, den Fokus an den neuen Knopf derselben Spalte geben (`boardsicht.fokussierePlus`), weil das Nachlesen den alten Knopf ersetzt ([A00030](A00030-board-sicht-der-oberflaeche.md))

## Abhaengigkeiten

- [A00006 Eingebettete Oberfläche](A00006-eingebettete-oberflaeche.md), [A00030 Board-Sicht](A00030-board-sicht-der-oberflaeche.md), [A00034 Tastenregister](A00034-tastenregister.md)

## Entscheidungen

- [ADR-0016: Aufgabe im Dialog anlegen — Aufgabe und Nummer in einer Transaktion, Platz oben ohne Umnummerieren, Zuständige über das Kürzel, Tastenregister der Oberfläche](../ADRs/0016-aufgabe-anlegen-aufgabe-platz-oben-zustaendige-und-dialog.md) — Akzeptiert, 2026-11-28

## Offene Fragen

- Aussehen und Zustände des Fensters (Fehler, Senden, Handy): Artboard von D0010 durch den gestalter; hier nur das Verhalten.

## Notizen / Quellen

Natives `<dialog>` mit `showModal()` (Fokusführung, Esc vom Browser). Während der Anfrage ist Senden gesperrt, `event.repeat` wird ignoriert; bei Fehler bleibt das Fenster mit dem Titel offen und zeigt die Meldung des Servers (`titel.ungueltig`, `recht.fehlt`, …). Umschalt+Strg+Enter leert den Titel und setzt den Fokus zurück. Das `close`-Ereignis kommt nach `close()` als eigene Aufgabe: ist das Fenster inzwischen wieder offen (schnelles Wiederöffnen), trägt es den Ort im Tastenregister nicht aus. Lange Titel in der Bestätigung brechen um (`overflow-wrap:anywhere` am Fenster). Die Vorbelegung `zustaendige: [<eigenes Kürzel>]` sendet das Fenster ausdrücklich (F19); die API setzt keine Zuständigen von selbst.

Erster Test (Browser, Hot Path): anmelden → Board → `n` → „Login reparieren“ → Strg+Enter → die Karte steht oben in der ersten Spalte, Zuständiger `mi`, Nummer `#1`; Umschalt+Strg+Enter lässt das Fenster offen; `n` in einem Eingabefeld öffnet nichts; gehaltenes Strg+Enter legt eine Aufgabe an. Der Rest als Test gegen das Modul mit verzögert antwortendem Fake.

Betrieb: keine Konfiguration; Fehlerpfad: 401 → Anmeldeseite, 4xx → Meldung im Fenster, 5xx/Netz → Meldung mit „Erneut versuchen“, Titel bleibt.
