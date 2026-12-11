---
id: A00132
name: Board-Übersicht-Seite der Oberfläche
code: wwwroot/boards.js
ebene: Komponente
eltern: A00006
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/wwwroot/boards.js
  - Source/KanbanE.Web/wwwroot/boards.css
verwandt:
  - A00030
  - A00054
  - A00112
  - A00113
  - A00116
  - A00117
  - A00118
  - A00119
  - A00131
domaene: []
---

# Board-Übersicht-Seite der Oberfläche

## Verantwortung

Die Seite zeigt die Boards des Benutzers als Verwaltungsliste (Dialog D0020) mit den Reitern „Aktiv“ und „Archiviert (n)“, Suche, Sortierung, „Mehr laden“ und „Neues Board“, und bietet je Zeile nach eigener Rolle die Aktionen an, die die bestehenden Bausteine ausführen; sie schreibt selbst nichts.

## Schnittstellen

- eingehend: Adresse `#/boards` (Reiter „Aktiv“) und `#/archiv` (Reiter „Archiviert“); Router [A00030](A00030-board-sicht-der-oberflaeche.md) (`#/boards/…` bleibt keine Route); Einstiege: letzte Zeile des Umschalters „Alle Boards“ ([A00054](A00054-board-umschalter.md)), Menü „Mehr“ der Hauptnavigation und `g b` (I0161)
- ausgehend: `GET /api/board-uebersicht` ([A00131](A00131-board-uebersicht.md)); Titel ist Verweis `#/board/<slug>` (aktive Boards); Zeilenmenü: „Einrichten“ → `#/board/<slug>/allgemein` ([A00112](A00112-board-umbenennen.md), Umbenennen), „Duplizieren …“ ([A00113](A00113-board-duplizieren.md), `board-duplizieren.js`), „Archivieren …“ und „Zurückholen“ ([A00116](A00116-board-archivieren.md), `archiv-dialog.js`), „Löschen …“ ([A00119](A00119-board-loeschen.md), `board-loeschen.js`); „Neues Board“: Formular aus `board-anlegen.js` (herausgelöst, von Popover und Seite genutzt, `POST /api/boards`)
- Anzeige je Zeile: Titel, Adresse (immer, [A00118](A00118-board-eintrag-der-oberflaeche.md)), eigene Rolle (bei `ueberSuperadmin`: „über Superadmin“), Karten, Kennung, zuletzt benutzt; im Reiter „Archiviert“ zusätzlich archiviert am und von
- Rolle → Aktion steht in **einer** Tabelle der Datei: `administrator` alle, `bearbeiten` und `eingeladen` nur Öffnen und Duplizieren; der Server entscheidet bei jedem Aufruf (Angebot, keine Durchsetzung)
- Zustände: lädt, Liste, leer („Kein Board gefunden.“, im Reiter „Archiviert“ „Kein archiviertes Board.“), Suche ohne Treffer, je Zeile „wird …“ (Sendesperre [A00105](A00105-sendesperre-der-masken.md)), Fehler 5xx und Netz mit „Erneut versuchen“, 401 → Anmeldeseite

## Abhaengigkeiten

- [A00006 Eingebettete Oberfläche](A00006-eingebettete-oberflaeche.md), [A00131 Board-Übersicht](A00131-board-uebersicht.md) (Server), [A00101 Fremdtext](A00101-fremdtext.md), die Bausteine der Aktionen oben

## Entscheidungen

- [ADR-0081: Boardübersicht](../ADRs/0081-board-uebersicht-eigener-dialog-d0020-unter-boards-eigener-lese-weg-board-uebersicht-nur-mit-sitzung-eine-zeile-je-board-mit-eigener-rolle-karten-und-letzter-nutzung-aktionen-ueber-die-bestehenden-wege-archivseite-wird-zum-reiter.md) — Akzeptiert, 2026-12-11 (Entscheidungen 1, 3, 5)

## Offene Fragen

- Artboard fehlt: gestalter zeichnet D0020 (Seite, Reiter, Zeile mit Zeilenmenü, leer, lädt, Fehler, Suche ohne Treffer, 360 px, hell/dunkel) und den Umschalter-Eintrag „Alle Boards“ in D0007; Freigabe product-owner. Bis dahin sind die Wortlaute Vorschläge.
- Zeilenmenü oder sichtbare Schaltflächen je Zeile: Entscheidung des gestalter (Menü-Baustein A00123 vorhanden).

## Notizen / Quellen

Titel, Kürzel, Namen nur über `textContent`; Adresse im Verweis nur nach der Slug-Prüfung `^[a-z0-9](?:[a-z0-9-]{0,38}[a-z0-9])?$`. `archiv.js` geht in diesem Baustein auf (Zeilenbau, Zurückholen, Hinweis); sein Server-Weg `/api/archivierte-boards` bleibt bis zur Rückbau-Karte.

Erster Test (Browser, verzögert antwortender Fake): `mi` (Administratorin von „Altsystem“, Bearbeiterin von „Bau“) öffnet `#/boards` → zwei Zeilen, „Altsystem“ mit Menü (Einrichten, Duplizieren, Archivieren, Löschen), „Bau“ nur Duplizieren; „Archivieren …“ → Rückfrage → Zeile fort, Reiter „Archiviert (1)“, Hinweis mit „Rückgängig“; Klick im Reiter „Zurückholen“ → Zeile fort, zweiter Klick sendet nichts. Ersetzte Provider: Server (Fake mit einstellbarer Verzögerung). Betrieb: keine Konfiguration; Fehlerpfade wie oben.
