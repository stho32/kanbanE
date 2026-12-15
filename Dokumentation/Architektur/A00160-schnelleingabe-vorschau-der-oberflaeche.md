---
id: A00160
name: Schnelleingabe-Vorschau der Oberfläche
code: wwwroot/aufgabe-neu-vorschau
ebene: Komponente
eltern: A00006
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/wwwroot/
verwandt:
  - A00033
  - A00159
domaene: []
---

# Schnelleingabe-Vorschau der Oberfläche

## Verantwortung

Die Komponente zeigt im Fenster „Neue Aufgabe“, was die Anlage aus dem Titeltext machen wird (Resttitel, Plaketten, Text gebliebene Wörter, Fehler), und kennt dabei kein Schlüsselwort.

## Schnittstellen

- eingehend: Eingabe im Titelfeld des Dialogs ([A00033](A00033-neue-aufgabe-dialog.md)), entprellt (300 ms); die Vorschau wird nur gefragt, wenn sich der Text seit der letzten Antwort geändert hat
- ausgehend: `POST /api/aufgaben/schnelleingabe` mit `{text, board}` ([A00159](A00159-schnelleingabe.md)); eine Anfrage zugleich, veraltete Antworten werden verworfen (Muster `nachlesen-latest-wins`); 401 → Anmeldeseite, andere Fehler und Netz → „Vorschau nicht verfügbar“, das Anlegen bleibt möglich
- ausgehend: der Dialog sendet beim Anlegen `schnelleingabe: true` mit dem Rohtext, unabhängig vom Stand der Vorschau (Strg+Enter wartet nie auf sie)

## Abhaengigkeiten

- [A00033 Neue-Aufgabe-Dialog](A00033-neue-aufgabe-dialog.md), [A00006 Eingebettete Oberfläche](A00006-eingebettete-oberflaeche.md)

## Entscheidungen

- [ADR-0104: Schnelleingabe mit Kürzeln](../ADRs/0104-schnelleingabe-mit-kuerzeln-eine-regel-auf-dem-server-vorschau-als-trockenlauf-desselben-interactors-flag-und-strukturierte-felder-an-der-api-unbekanntes-bleibt-text-folgezeilen-je-feld.md) — Akzeptiert, 2026-12-15 (Entscheidung 6, Punkt 7)

## Offene Fragen

- Aussehen und Zustände (Plaketten, Resttitel, Fehler, Handy): Artboard D0010 vom gestalter ergänzen, bevor gebaut wird.

## Notizen / Quellen

Die Vorschau zeigt Zuständige mit Name, die Klasse mit Bezeichnung und Farbe des Boards, Labels, die Fälligkeit ausgeschrieben mit Wochentag (damit eine Abweichung der Zone auffällt), die Herkunft als `kürzel:verweis`, Wörter, die Text blieben, und Fehler mit Text und Farbe (`role=status`, kein Farbträger allein). Ein Fehler der Vorschau sperrt das Anlegen nicht; der Server entscheidet.

Erster Test (Browser, nur der Hot Path): anmelden → Board → `n` → „Login reparieren @jb class:bug label:ui due:morgen kd:I0007“ tippen → Plaketten erscheinen, der Resttitel ist „Login reparieren“ → Strg+Enter → die Karte steht oben, Zuständige `jb`, Klasse `bug`. Rest gegen das Modul mit verzögert antwortendem Fake (Antwort kommt nach dem nächsten Tastendruck, zweite Antwort vor der ersten, Strg+Enter vor der ersten Antwort).

Betrieb: keine Konfiguration; Fehlerpfad siehe Schnittstellen.
