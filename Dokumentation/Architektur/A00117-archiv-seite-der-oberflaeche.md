---
id: A00117
name: Archiv-Seite der Oberfläche
code: wwwroot/archiv.js
ebene: Komponente
eltern: A00006
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/wwwroot/archiv.js
  - Source/KanbanE.Web/wwwroot/archiv.css
verwandt:
  - A00030
  - A00054
  - A00112
  - A00116
  - A00131
  - A00132
domaene: []
---

# Archiv-Seite der Oberfläche

## Verantwortung

Die Seite zeigt einem Administrator (und dem Superadmin) die archivierten Boards, die er verwaltet, und lässt ihn je Zeile zurückholen; ihr Einstieg und das Archivieren selbst liegen an Umschalter und „Einrichten · Allgemein“.

## Schnittstellen

- eingehend: Adresse `#/archiv` (Router [A00030](A00030-board-sicht-der-oberflaeche.md), die Regel „`#/boards/…` ist keine Route“ bleibt, `#/archiv` kommt dazu); Einstieg als letzte Zeile des Umschalters „Archivierte Boards (n)“, nur wenn `archivierte` der Antwort von `GET /api/boards?sortierung=zuletzt` größer 0 ist ([A00054](A00054-board-umschalter.md))
- ausgehend: `GET /api/archivierte-boards?seite=&proSeite=20` (seitenweise, „Mehr laden“), `DELETE /api/boards/{slug}/archivierung` je Zeile; auf „Einrichten · Allgemein“ ([A00112](A00112-board-umbenennen.md)) die Zeile „Board archivieren …“ mit Rückfrage und `PUT /api/boards/{slug}/archivierung`; nach 200 Adresse `#/` mit Hinweis „Board „<Titel>“ archiviert.“ und „Rückgängig“ (= `DELETE`)
- Zustände je Zeile: Ruhe, „wird zurückgeholt“ (Sendesperre, genau eine Anfrage), Erfolg (Zeile fort, Hinweis „Board „<Titel>“ ist wieder da.“ mit Verweis `#/board/<slug>`), 404 (Zeile fort, „nicht mehr im Archiv“), 5xx und Netz („Erneut versuchen“); leere Liste „Kein archiviertes Board.“; 401 → Anmeldeseite

## Abhaengigkeiten

- [A00006 Eingebettete Oberfläche](A00006-eingebettete-oberflaeche.md), [A00116 Board archivieren](A00116-board-archivieren.md) (Server), [A00105 Sendesperre der Masken](A00105-sendesperre-der-masken.md)

## Entscheidungen

- [ADR-0069: Board archivieren und zurückholen](../ADRs/0069-board-archivieren-und-zurueckholen-zustand-als-spalte-archiviert-heisst-verborgen-eine-quelle-der-aktivitaet-mit-waechter-nur-administrator-mit-sitzung-eigene-seite-der-archivierten.md) — Akzeptiert, 2026-12-09 (Entscheidung 7)

- [ADR-0081: Boardübersicht](../ADRs/0081-board-uebersicht-eigener-dialog-d0020-unter-boards-eigener-lese-weg-board-uebersicht-nur-mit-sitzung-eine-zeile-je-board-mit-eigener-rolle-karten-und-letzter-nutzung-aktionen-ueber-die-bestehenden-wege-archivseite-wird-zum-reiter.md) — Akzeptiert, 2026-12-11 (Entscheidung 3: die Seite geht als Reiter „Archiviert“ in die Übersicht [A00132](A00132-board-uebersicht-seite-der-oberflaeche.md) auf; `#/archiv` bleibt deren Adresse)

## Offene Fragen

- Artboard fehlt: gestalter zeichnet „Archivierte Boards“ (Seite, Zeile, leer, lädt, Fehler, 360 px, hell/dunkel), die Zeile „Board archivieren …“ mit Rückfrage in D0008 und den Eintrag im Umschalter in D0007; Freigabe product-owner. Bis dahin sind die Wortlaute dieses Bausteins Vorschläge.

## Notizen / Quellen

Titel, Kürzel und Namen nur über `textContent`; Adresse im Verweis nur nach der Slug-Prüfung `^[a-z0-9](?:[a-z0-9-]{0,38}[a-z0-9])?$` (Bestand A00054). Zeilen nur mit Schaltfläche „Zurückholen“ (kein Bearbeiten, kein Öffnen). Erster Test (Browser, weil Fokus und Hinweis Browser-Eigenes sind; verzögert antwortender Fake): `mi` archiviert „Altsystem“ aus „Allgemein“ → Rückfrage → Hinweis mit „Rückgängig“, Umschalter nennt „Altsystem“ nicht; `#/archiv` zeigt die Zeile mit „3 Karten“; „Zurückholen“ → Zeile „wird zurückgeholt“, zweiter Klick sendet nichts, nach 200 verschwindet sie, `#/board/altsystem` zeigt 3 Karten. Ersetzte Provider: Server (Fake mit einstellbarer Verzögerung). Betrieb: keine Konfiguration; Fehlerpfade wie oben.

Ergänzung 2026-12-12 (Karte #278, I0248): Soll — Route, Liste, Zeilenbau und Zurückholen der Liste gehen als Reiter „Archiviert“ in [A00132](A00132-board-uebersicht-seite-der-oberflaeche.md) auf (Quelle `GET /api/board-uebersicht?zustand=archiviert`); `archiv.js` behält den Hinweis auf der Startseite („archiviert“, „gelöscht“, „Rückgängig“) und den einen Aufruf `holeZurueck`. Der Einstieg „Archivierte Boards (n)“ im Umschalter entfällt.
