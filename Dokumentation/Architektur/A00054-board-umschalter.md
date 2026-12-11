---
id: A00054
name: Board-Umschalter
code: wwwroot/board-wechsel.js
ebene: Komponente
eltern: A00006
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/wwwroot/board-wechsel.js
  - Source/KanbanE.Web/wwwroot/board-anlegen.js
verwandt:
  - A00053
  - A00028
  - A00030
  - A00117
  - A00118
  - A00132
domaene: []
---

# Board-Umschalter

## Verantwortung

Der Umschalter lässt einen Benutzer im Popover der Kopfzeile aus den zuletzt benutzten oder gesuchten Boards eines auswählen.

## Schnittstellen

- eingehend: Öffnen und Schließen des Popovers (Umschalter in der Kopfzeile, I0049); Eingabe im Suchfeld; Tasten ↓ ↑ Enter Escape Tab
- ausgehend: `GET /api/boards?sortierung=zuletzt&proSeite=10` beim Öffnen, `GET /api/boards?q=<text>&proSeite=20[&seite=]` beim Suchen ([A00003](A00003-host-und-api.md), [A00053](A00053-boardsuche.md), [A00028](A00028-board-ansehen.md)); Adresse `#/board/<slug>` setzen ([A00030](A00030-board-sicht-der-oberflaeche.md)); 401 → Anmeldeseite
- Vertrag mit dem Besitzer des Popovers (heute `board-anlegen.js`, I0049): genau **ein** Besitzer des Zustands offen/geschlossen und aller Schließwege (Tab, Klick daneben, Kontoknopf, Escape); der Umschalter meldet sich dort an (beim Öffnen laden, beim Schließen Laufnummer erhöhen) und schließt nie selbst am Besitzer vorbei

- Soll (I0085, [ADR-0069](../ADRs/0069-board-archivieren-und-zurueckholen-zustand-als-spalte-archiviert-heisst-verborgen-eine-quelle-der-aktivitaet-mit-waechter-nur-administrator-mit-sitzung-eigene-seite-der-archivierten.md)): letzte Zeile „Archivierte Boards (n)“ mit Verweis auf `#/archiv` ([A00117](A00117-archiv-seite-der-oberflaeche.md)), nur wenn `archivierte` in der Antwort von `GET /api/boards?sortierung=zuletzt` größer 0 ist (Zahl der Archivierten, die der Benutzer verwaltet; nie Namen); die Zeile ist **kein** Teil der Combobox-Optionen (Pfeiltasten, `aria-activedescendant`), sondern ein Verweis unter der Liste; archivierte Boards stehen weder in Liste noch Suche
- Soll (Karte #268, [ADR-0081](../ADRs/0081-board-uebersicht-eigener-dialog-d0020-unter-boards-eigener-lese-weg-board-uebersicht-nur-mit-sitzung-eine-zeile-je-board-mit-eigener-rolle-karten-und-letzter-nutzung-aktionen-ueber-die-bestehenden-wege-archivseite-wird-zum-reiter.md)): die letzte Zeile heißt „Alle Boards“ und verweist auf `#/boards` ([A00132](A00132-board-uebersicht-seite-der-oberflaeche.md)); der Zähler der Archivierten wandert in den Reiter dort; Verweis und Regel „kein Teil der Combobox-Optionen“ bleiben

## Abhaengigkeiten

- [A00006 Eingebettete Oberfläche](A00006-eingebettete-oberflaeche.md)
- [A00053 Boardsuche](A00053-boardsuche.md) (Server)
- [A00028 Board ansehen](A00028-board-ansehen.md) (Sammlung der zuletzt benutzten)
- [A00030 Board-Sicht der Oberfläche](A00030-board-sicht-der-oberflaeche.md) (Adressrouter, Fokus nach dem Adresswechsel)

## Entscheidungen

- [ADR-0021: Board wechseln — Suche über sichtbare Boards, Sichtbarkeit als Quelle der Abfrage, Combobox im Popover](../ADRs/0021-board-wechseln-suche-ueber-sichtbare-boards-quelle-der-sichtbarkeit-und-combobox.md) — Akzeptiert, 2026-11-29 (Entscheidung 4)

## Offene Fragen

- Leerer Zustand für Benutzer ohne benutzte Boards: Hinweis „Noch kein Board benutzt. Suche nach einem Namen.“ ohne Auffüllen — Empfehlung; entscheidet der product-owner mit dem Artboard D0007.
- Bei gleichem Titel zweier sichtbarer Boards zeigt die Option die Adresse als Nebenzeile ([A00118](A00118-board-eintrag-der-oberflaeche.md), Karte #265); Zeilenhöhe: Artboard des gestalter.
- Seitengrößen 10 (zuletzt) und 20 (Treffer) sind Anfangswerte; der gestalter prüft sie an 360 px.

## Notizen / Quellen

Combobox: Suchfeld `role="combobox"` mit `aria-activedescendant` auf eine `role="listbox"`; der Fokus bleibt im Suchfeld, Pfeile bewegen nur die aktive Option, nach jedem Zeichnen ist die erste aktiv, Enter öffnet die aktive. Jede Anfrage trägt eine Laufnummer; eine Antwort zeichnet nur, wenn sie die jüngste ist und das Popover seit der Anfrage nicht geschlossen wurde; sie öffnet nie das Popover und setzt nie den Fokus. Titel nur über `textContent`; Adresse nur nach der Slug-Prüfung `^[a-z0-9](?:[a-z0-9-]{0,38}[a-z0-9])?$`. Suchfeld `maxlength=100` (UTF-16-Einheiten, nie großzügiger als der Server mit 100 Codepunkten). Statusregion `role="status"`: „n Treffer“, „Keine Treffer“, „Suche fehlgeschlagen“, nie eine Gesamtzahl. Fehler 5xx und Netzabbruch: Meldung in der Liste mit „Erneut versuchen“, Fokus bleibt im Suchfeld.

Erster Test (Browser, weil Tastatur und Fokus Browser-Eigenes sind; verzögert antwortender Fake): Popover öffnen → der Fokus steht im Suchfeld, die Liste nennt die zuletzt benutzten; „e“ tippen (langsame Antwort), „en“ tippen (schnelle Antwort) → die Liste zeigt die Treffer zu „en“, danach kommt „e“ und ändert nichts; ↓ Enter → Adresse `#/board/<slug>` des zweiten Eintrags. Das Kreuzprodukt Ausgang × Schließweg × Rolle steht in ADR-0021, „Durchsetzung“. Ersetzte Provider: Server (Fake mit einstellbarer Verzögerung je Anfrage), keine Uhr.

Betrieb: keine Konfiguration; Fehlerpfade wie oben; die Zeile im Protokoll des Servers entsteht dort (Länge des Suchtextes, nie der Wortlaut).

Hinweis zur Reihenfolge der Merges: A00028, A00030 liegen auf dem Zweig `karte/50` (I0050) und lösen erst nach dessen Merge auf `main` auf.
