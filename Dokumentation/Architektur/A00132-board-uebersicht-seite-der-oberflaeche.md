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
- ausgehend: `GET /api/board-uebersicht` ([A00131](A00131-board-uebersicht.md)); Titel ist Verweis `#/board/<slug>` (aktive Boards); Zeilenmenü: „Einrichten“ → `#/board/<slug>/allgemein` ([A00112](A00112-board-umbenennen.md), Umbenennen), „Duplizieren …“ ([A00113](A00113-board-duplizieren.md), `board-duplizieren.js`, `POST /api/boards/{slug}/kopien`), „Archivieren …“ und „Zurückholen“ ([A00116](A00116-board-archivieren.md), `archiv-dialog.js`), „Löschen …“ ([A00119](A00119-board-loeschen.md), `board-loeschen.js`); „Neues Board“: Formular aus `board-anlegen.js` (herausgelöst, von Popover und Seite genutzt, `POST /api/boards`)
- Anzeige je Zeile: Titel, Adresse (immer, [A00118](A00118-board-eintrag-der-oberflaeche.md)), eigene Rolle (bei `ueberSuperadmin`: „über Superadmin“), Karten, Kennung, zuletzt benutzt; im Reiter „Archiviert“ zusätzlich archiviert am und von
- Rolle → Aktion steht in **einer** Tabelle der Datei: `administrator` (auch der Superadmin, `ueberSuperadmin`) alle (Öffnen, Einrichten, Duplizieren, Archivieren, Löschen), `bearbeiten` und `eingeladen` nur Öffnen als Titellink, kein Zeilenmenü (berichtigt 2026-12-12, PO #84 (1), #268 (9)); der Server entscheidet bei jedem Aufruf (Angebot, keine Durchsetzung)
- Zustände: lädt, Liste, leer („Kein Board gefunden.“, im Reiter „Archiviert“ „Kein archiviertes Board.“), Suche ohne Treffer, je Zeile „wird …“ (Sendesperre [A00105](A00105-sendesperre-der-masken.md)), Fehler 5xx und Netz mit „Erneut versuchen“, 401 → Anmeldeseite

## Abhaengigkeiten

- [A00006 Eingebettete Oberfläche](A00006-eingebettete-oberflaeche.md), [A00131 Board-Übersicht](A00131-board-uebersicht.md) (Server), [A00101 Fremdtext](A00101-fremdtext.md), die Bausteine der Aktionen oben

## Entscheidungen

- [ADR-0081: Boardübersicht](../ADRs/0081-board-uebersicht-eigener-dialog-d0020-unter-boards-eigener-lese-weg-board-uebersicht-nur-mit-sitzung-eine-zeile-je-board-mit-eigener-rolle-karten-und-letzter-nutzung-aktionen-ueber-die-bestehenden-wege-archivseite-wird-zum-reiter.md) — Akzeptiert, 2026-12-11 (Entscheidungen 1, 3, 5)

## Reiter „Archiviert“ (Ergänzung 2026-12-12, Karte #278, I0248)

Soll; der Reiter ist kein eigener Baustein, sondern derselbe Zeilenbau, Lesepfad und Seitenzustand von `boards.js` mit dem Parameter `zustand`.

- **Route entscheidet**: `istRoute()` gilt für `#/boards` (Reiter „Aktiv“, `zustand=aktiv`) und `#/archiv` (Reiter „Archiviert“, `zustand=archiviert`); der Router kennt dafür **ein** Ziel „boards“ (das Ziel „archiv“ in `anmeldung.js` entfällt). Die Reiter sind Verweise mit `aria-current` (Artboard D0020); ein Reiterwechsel ist ein Hashwechsel und lädt neu ab Seite 1 — ohne Zwischenspeicher der anderen Liste (die Listen gehören dem Server, [A00131](A00131-board-uebersicht.md); eine gehaltene Aktiv-Liste wäre nach Zurückholen oder Archivieren veraltet und falsch einsortiert).
- **Eine Quelle**: `GET /api/board-uebersicht?zustand=archiviert` (Suche, Sortierung, „Mehr laden“ wie im Reiter „Aktiv“); der Zeilen-Prüfer verlangt im Reiter „Archiviert“ zusätzlich `archiviertAm` (parsbar) und `archiviertVon.{kuerzel,name}` (Text, nur über `textContent`) — die Prüfung aus `archiv.js` (`istArchiveintrag`) geht dort auf. Der Reiterzähler ist `archivierte` der letzten Antwort (alle verwaltbaren Archivierten, keine Suchtreffer); lokal nur ±1 nach einer bestätigten Aktion, jede Antwort setzt ihn neu.
- **Zeile im Reiter „Archiviert“**: kein Titellink, kein „Öffnen“, kein „Einrichten“ (das Board ist verborgen); Anzeige wie Aktiv plus „Archiviert von <Name> (<Kürzel>) am <Datum> um <Uhrzeit> Uhr“; Aktionen nur für `administrator` (auch `ueberSuperadmin`): **„Zurückholen“ und „Löschen …“**. Die Tabelle Rolle → Aktion (I0250, B1275) bekommt dafür die zweite Achse `zustand` und bleibt **eine** Stelle; der Allquantor-Test gegen den Server läuft auch für `archiviert` (Zurückholen, Löschen: angeboten ⇔ Server nimmt an).
- **Zurückholen**: `DELETE /api/boards/{slug}/archivierung` genau einmal (Sendesperre [A00105](A00105-sendesperre-der-masken.md), „Wird zurückgeholt …“); 200 und 404 entfernen die Zeile (Texte „Board „<Titel>“ ist wieder da.“ mit „Board öffnen“ bzw. „Das Board ist nicht mehr im Archiv.“ wie bisher), `archivierte` −1; 401 → Anmeldeseite; 403 wie „Zugriff verloren“ (I0250, B1279: Liste neu laden); 5xx und Netz → Zeile bleibt, „Erneut versuchen“. Der **eine** Aufruf des `DELETE` bleibt in `archiv.js` (`kanbanE.archiv.holeZurueck(slug)`), weil auch „Rückgängig“ nach dem Archivieren ihn braucht.
- **Löschen …**: `kanbanE.boardLoeschen.oeffne(slug, titel, auslöser, beiErfolg, beiFehler, ersatzfokus)` unverändert; nach Erfolg Zeile fort, `archivierte` −1, Ansage „Board „<Titel>“ gelöscht.“, Fokus auf die nächste, sonst vorherige Zeile, sonst die Überschrift; die Weiterleitung nach `#/` (`archiv.zeigeGeloescht`) bleibt dem Weg aus „Einrichten · Allgemein“.
- **`archiv.js` nach I0248**: verliert Route, Liste, Zeilenbau und Zurückholen in der Liste (`istRoute`, `zeige`, `verwirf` entfallen), behält den Hinweis auf der Startseite (`zeigeArchiviert`, `zeigeGeloescht`, „Rückgängig“, `beendeSitzung`) und `holeZurueck`; es ist danach ein Hinweis-Baustein (Umbenennung erst bei I0249, falls gewünscht). Der Abschnitt `archiv-seite` in `index.html` und der Seitenteil von `archiv.css` entfallen; die Klassen der Dialoge (`archiv-dialog`, `loesch-dialog`) bleiben. Die Archiv-Wege `/api/archivierte-boards` hat danach keinen Aufrufer in `wwwroot` (Voraussetzung von I0249; die Abnahme prüft es am Netzprotokoll des Fakes).
- **Umschalter** ([A00054](A00054-board-umschalter.md)): die Zeile „Archivierte Boards (n)“ und `oeffneArchiv` entfallen, „Alle Boards“ bleibt die letzte Zeile; das Feld `archivierte` in `GET /api/boards` bleibt Vertrag (Härtung, kein Rückbau in I0248). Der Rückfragetext des Archivierens (`archiv-dialog-rueckfrage`) nennt den Rückweg „Boardübersicht → Archiviert“ statt „unter „Archivierte Boards““ (D0020 Notiz, PO #268 (8)).
- **Kein neuer Server-Weg**, kein neues Recht, keine Migration.

Erster Test (Browser, verzögert antwortender Fake): `mi` verwaltet die archivierten „Altsystem“ und „Altakte“, `tk` ist Bearbeiter. `mi` öffnet `#/archiv` → Reiter „Archiviert (2)“ mit `aria-current`, beide Zeilen mit „archiviert von … am …“ und Kartenzahl, ohne Titellink; „Zurückholen“ bei „Altsystem“ → „Wird zurückgeholt …“, zweiter Klick sendet nichts, danach Zeile fort, „Archiviert (1)“, „Board öffnen“; Reiter „Aktiv“ → „Altsystem“ steht in der Liste; „Löschen …“ bei „Altakte“ → Rückfrage → Zeile fort, „Archiviert (0)“, „Kein archiviertes Board.“; `tk` sieht „Archiviert (0)“ und keine Zeile; im Netzprotokoll kein Aufruf von `/api/archivierte-boards`; Umschalter ohne „Archivierte Boards (n)“, letzte Zeile „Alle Boards“. Ersetzte Provider: Server (Fake mit Verzögerung).

## Offene Fragen

- ~~Artboard fehlt: gestalter zeichnet D0020 (Seite, Reiter, Zeile mit Zeilenmenü, leer, lädt, Fehler, Suche ohne Treffer, 360 px, hell/dunkel) und den Umschalter-Eintrag „Alle Boards“ in D0007; Freigabe product-owner. Bis dahin sind die Wortlaute Vorschläge.~~ Erledigt: D0020 von PO #268 (8) freigegeben, Wortlaute bindend; die Frage Menü oder Schaltflächen ist als Zeilenmenü entschieden.
- ~~Zeilenmenü oder sichtbare Schaltflächen je Zeile~~ Entschieden: Zeilenmenü (D0020, PO #268 (8)); Bearbeiter und Eingeladene ohne Menü.

## Umsetzung in zwei Features (Ergänzung 2026-12-12, Karte #277)

Eine Datei `boards.js` mit klar getrennten Teilen; die Features liefern nacheinander, jedes für sich abnehmbar.

1. **Lesend** (nur `GET /api/board-uebersicht`, kein Schreibaufruf): `#/boards` und Reitergerüst, Zeile je Board (Titellink, Adresse, Rolle, Karten gesamt, zuletzt benutzt bzw. „Nie benutzt“, Kennung), Suche und Sortierung, „Mehr laden“, Zustände, Zeile „Alle Boards“ im Umschalter. Ort der Seite: eigener Router wie `archiv.js`; `archiv.js` bleibt unberührt bis I0248.
2. **Aktionen und Anlegen**: Tabelle Rolle → Aktion (eine Stelle), Zeilenmenü (Baustein A00123), „Archivieren …“ über `kanbanE.archivDialog.oeffne(slug, titel, auslöser)`, „Duplizieren …“ über `kanbanE.boardDuplizieren.oeffne`, „Löschen …“ über `kanbanE.boardLoeschen.oeffne`, „Einrichten“ als Verweis `#/board/<slug>/allgemein`; „Neues Board“: das Formular wird aus `board-anlegen.js` in einen eigenen Baustein herausgelöst (Popover und Seite nutzen ihn), danach unverändertes Verhalten des Popovers (Regressionstest zuerst).

Kein neuer Server-Weg: Umbenennen (`PUT …/titel`), Duplizieren (`POST …/kopien`), Archivieren (`PUT …/archivierung`), Löschen und Anlegen (`POST /api/boards`) bestehen.

## Notizen / Quellen

Titel, Kürzel, Namen nur über `textContent`; Adresse im Verweis nur nach der Slug-Prüfung `^[a-z0-9](?:[a-z0-9-]{0,38}[a-z0-9])?$`. `archiv.js` geht in diesem Baustein auf (Zeilenbau, Zurückholen, Hinweis); sein Server-Weg `/api/archivierte-boards` bleibt bis zur Rückbau-Karte.

Erster Test (Browser, verzögert antwortender Fake): `mi` (Administratorin von „Altsystem“, Bearbeiterin von „Bau“) öffnet `#/boards` → zwei Zeilen, „Altsystem“ mit Menü (Einrichten, Duplizieren, Archivieren, Löschen), „Bau“ nur Titellink ohne Menü; „Archivieren …“ → Rückfrage → Zeile fort, Reiter „Archiviert (1)“, Hinweis mit „Rückgängig“; Klick im Reiter „Zurückholen“ → Zeile fort, zweiter Klick sendet nichts. Ersetzte Provider: Server (Fake mit einstellbarer Verzögerung). Betrieb: keine Konfiguration; Fehlerpfade wie oben.
