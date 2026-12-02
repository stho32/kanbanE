---
id: A00097
name: Rechte-Seite der Oberfläche
code: wwwroot/board-rechte
ebene: Komponente
eltern: A00006
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/wwwroot/board-rechte.js
  - Source/KanbanE.Web/wwwroot/board-rechte.css
  - Source/KanbanE.Web/wwwroot/index.html
verwandt:
  - A00096
  - A00030
  - A00084
  - A00093
domaene: []
---

# Rechte-Seite der Oberfläche

## Verantwortung

Die Seite zeigt einem Administrator unter `#/board/<slug>/rechte` die Berechtigten des Boards und bietet Suchen, Vergeben, Stufe ändern und Entziehen; sie enthält keine Fachregel, nur Aufrufe der Wege aus [A00096](A00096-rechte-verwalten.md) und der Benutzersuche.

## Schnittstellen

- eingehend: Route `#/board/<slug>/rechte`; Eintrag „Rechte“ in der Kopfzeile der Boardsicht ([A00030](A00030-board-sicht-der-oberflaeche.md)), nur wenn das Board `recht = administrator` liefert (Superadmin: wirksames Recht `administrator`)
- ausgehend: `GET`/`PUT`/`DELETE` unter `/api/boards/{slug}/rechte`; `GET /api/benutzer-suche?q=` mit Laufnummer (spätere Antworten gewinnen, Muster der Boardsuche); jedes 401 → Anmeldeseite (ADR-0012); 404 → Boardmeldung; 403 `recht.fehlt` → „Du darfst die Rechte dieses Boards nicht mehr ändern.“
- ausgehend: `Strom.beiEreignis("recht.gewaehrt"|"recht.geaendert"|"recht.entzogen", …)` zum Nachlesen der Liste, `Strom.beiEreignis("zugriff.beendet", …)` ([A00084](A00084-strom-anschluss-der-oberflaeche.md)) für die Meldung „Du hast keinen Zugriff mehr auf dieses Board.“ in Boardsicht und Rechte-Seite
- Zustände: lädt, Ladefehler, Liste, nur du (Hinweis), Suche (leer, lädt, Treffer, keine Treffer, mehr als 20), Vergabe (sendet, Fehler je Code), Stufenwechsel (sendet, Fehler), Entziehen (eigene Zeile mit Bestätigung), letzter Administrator (Zeile gesperrt, Hinweis), Zugriff verloren; hell, dunkel, 360 px (Artboard D0009, Freigabe PO vor dem Bau)

## Abhaengigkeiten

- [A00096 Rechte verwalten](A00096-rechte-verwalten.md); [A00006 Eingebettete Oberfläche](A00006-eingebettete-oberflaeche.md); Tastenregister ([A00034](A00034-tastenregister.md)); Bausteine der Masken (`maske-bausteine.js`)

## Entscheidungen

- [ADR-0046](../ADRs/0046-rechte-vergeben-und-entziehen-ein-weg-je-berechtigtem-nur-mit-sitzung-letzter-administrator-unter-der-boardsperre-ereignisse-recht-und-strom-endet-sofort-eigenes-artboard-d0009.md) — Akzeptiert, 2026-12-02 (Entscheidung 6)

## Offene Fragen

- Navigation „Einrichten“ der Vorlage: bis D0008 gebaut ist, zeigt die Seite die übrigen Einträge nicht verlinkt (wie die ausgegrauten Einträge der Instanz-Einstellungen); entscheidet der gestalter mit dem Artboard.

## Notizen / Quellen

Fremder Text (Name, Kürzel) nur als Text (X00013); kein Anmeldename im DOM, weil die Antworten keinen tragen. Stufenwahl als Gruppe von Optionen mit Tastatur (Pfeiltasten, Fokus bleibt auf der Zeile nach dem Wechsel), Vorgabe beim Einladen `eingeladen`; ein Auslöser je Aktion (Doppelklick sendet einmal). Nach dem Entziehen der eigenen Zeile Wechsel zur Startseite mit Hinweis. Die Seite liest bei `recht.*` nach und nennt es („Die Liste wurde aktualisiert.“), ohne eine laufende Eingabe zu verlieren.

Erster Test (Browser mit verzögertem Fake der Wege, ADR-0029-Raster): Suche „j“ → drei Treffer, Wahl, Stufe `bearbeiten`, „Recht geben“ → Zeile erscheint mit Stufe und Datum; zweite schnelle Eingabe ändert die Trefferliste nicht rückwirkend; 409 `recht.letzter-administrator` → Meldung, Zeile bleibt; Neuladen an jeder Position. Ersetzte Provider: Wege (Fake mit Verzögerung), `EventSource`, Uhr.

Betrieb: keine Konfiguration; Fehlerpfad: 5xx und Netzfehler → Meldung mit „Erneut versuchen“, Eingaben bleiben.
