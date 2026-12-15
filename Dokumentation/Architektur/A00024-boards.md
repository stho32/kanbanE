---
id: A00024
name: Boards
code: KanbanE.BL/Boards
ebene: Komponente
eltern: A00004
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Boards/
verwandt:
  - A00015
  - A00025
  - A00026
  - A00028
  - A00029
  - A00032
  - A00055
  - A00109
  - A00112
  - A00113
  - A00116
  - A00119
  - A00127
  - A00158
domaene: []
---

# Boards

## Verantwortung

Das Topic Boards besitzt Board und Spalten samt Adresse, Reihenfolge und Identität; kein anderes Topic schreibt in seine Tabellen.

## Schnittstellen

- eingehend: `BoardAnlegen.Ausfuehren(benutzer, titel)` → `Angelegt | TitelUngueltig | SlugVergeben` aus dem Endpunkt `POST /api/boards` ([A00003](A00003-host-und-api.md)); `Board ansehen` mit I0050 ([A00028](A00028-board-ansehen.md)); `Umbenennen` (mit I0083, [A00112](A00112-board-umbenennen.md): nur der Titel, `PUT /api/boards/{slug}/titel`), `Archivieren` und `Zurückholen` (mit I0085, [A00116](A00116-board-archivieren.md): `PUT`/`DELETE /api/boards/{slug}/archivierung`, nur Administrator mit Sitzung), `Löschen` (mit I0086, [A00119](A00119-board-loeschen.md): `DELETE /api/boards/{slug}`, weich über `GeloeschtAm`, nur Administrator mit Sitzung), `Spalten einrichten` (mit I0075, [A00127](A00127-spalten-einrichten.md): `POST …/spalten`, `PUT …/spalten/{id}/name` und `…/stelle`, `DELETE …/spalten/{id}`, nur Administrator mit Sitzung); `Duplizieren` gehört dem Topic `Boardkopie` ([A00113](A00113-board-duplizieren.md); Recht: nur Administrator der Vorlage und Superadmin, sonst 403 `recht.fehlt`, nicht sichtbar 404) und ruft hier `SpaltenKopierenAsync` und `BoardInfoRepository.KopierenAsync`
- ausgehend (geplant, ADR-0030): Unterordner `Boards/Info/` mit der Tabelle `dbo.BoardInfo` ([A00079 Board-Info](A00079-board-info.md)); eine Zeile je Board erst nach dem ersten Setzen, ohne Historie
- ausgehend: Tabellen `dbo.Board`, `dbo.Spalte`, `dbo.Platz` (mit I0050; Platz einer Aufgabe in einer Spalte, Reihenfolge) und `dbo.BoardNutzung` ([A00029](A00029-boardnutzung.md)) über [A00005 Datenzugriff](A00005-datenzugriff.md) (eigenes Repository im Topic)
- ausgehend: `Nummernkreise.EigenenAnlegen(tx, slug)` ([A00025](A00025-nummernkreise.md)), `Rechte.Gewaehren(tx, board, benutzer, Administrator)` ([A00015](A00015-rechte.md)), `Ereignisse.Anhaengen(tx, …)` ([A00026](A00026-ereignisse.md)); nach dem Commit `IEreignisverteiler.Melden` ([ADR-0007](../ADRs/0007-rechtepruefung-und-ereignisstrom.md))
- Zeit über den Zeit-Provider

## Abhaengigkeiten

- [A00005 Datenzugriff](A00005-datenzugriff.md) (geplant)
- [A00015 Rechte](A00015-rechte.md) (geplant)
- [A00025 Nummernkreise](A00025-nummernkreise.md) (geplant)
- [A00026 Ereignisse](A00026-ereignisse.md) (geplant)
- [A00021 Benutzer](A00021-benutzer.md) (geplant; der angemeldete Benutzer mit Schlüssel)

## Entscheidungen

- [ADR-0078: Spalten einrichten](../ADRs/0078-spalten-einrichten-ein-weg-je-handlung-id-bleibt-dichte-position-entfernen-nur-ohne-plaetze-obergrenze-50-nur-administrator-mit-sitzung.md) — Akzeptiert, 2026-12-11 (ein Weg je Handlung, Spalte behält ihre Id, Entfernen nur ohne Plätze und weich, Obergrenze 50, Name eindeutig; Baustein [A00127](A00127-spalten-einrichten.md))
- [ADR-0103: Spalteneinstellungen](../ADRs/0103-spalteneinstellungen-fuenf-spalten-der-spaltentabelle-ein-teilweg-je-spalte-fehlendes-feld-bleibt-null-setzt-zurueck-farbe-aus-der-palette-eigentuemer-human-gelesen-mit-dem-boardlesen-nur-administrator-mit-sitzung.md) — Akzeptiert, 2026-12-15
- [ADR-0071: Board löschen](../ADRs/0071-board-loeschen-weich-ueber-geloeschtam-aufgaben-ohne-platz-bleiben-ohne-board-slug-und-kreis-bleiben-belegt-ereignisse-bleiben-nur-administrator-mit-sitzung-bestaetigung-in-der-oberflaeche.md) — Akzeptiert, 2026-12-11 (weich über `GeloeschtAm`, Aufgaben ohne Platz bleiben ohne Board; Baustein [A00119](A00119-board-loeschen.md))
- [ADR-0069: Board archivieren und zurückholen](../ADRs/0069-board-archivieren-und-zurueckholen-zustand-als-spalte-archiviert-heisst-verborgen-eine-quelle-der-aktivitaet-mit-waechter-nur-administrator-mit-sitzung-eigene-seite-der-archivierten.md) — Akzeptiert, 2026-12-09 (Zustand „archiviert“ als zwei Spalten am Board, verborgen für alle Wege, eine Quelle der Aktivität `Boardzustand` mit Wächtertest; Baustein [A00116](A00116-board-archivieren.md))
- [ADR-0065: Board umbenennen](../ADRs/0065-board-umbenennen-nur-der-titel-der-slug-bleibt-adresse-und-kennung-des-eigenen-kreises-titel-nicht-eindeutig-sperre-und-letzter-schreiber-gewinnt-ereignis-und-weckruf-ohne-titel-nur-administrator-mit-sitzung-put-an-titel.md) — Akzeptiert, 2026-12-08 (nur der Titel, Slug bleibt Adresse und Kennung; Baustein [A00112](A00112-board-umbenennen.md))
- [ADR-0066: Board duplizieren](../ADRs/0066-board-duplizieren-struktur-ohne-aufgaben-und-rechte-eigener-kreis-eine-transaktion-unter-sperre-topic-boardkopie-schemawaechter-sehen-genuegt-nur-sitzung.md) — Akzeptiert, 2026-12-08 (Topic `Boardkopie`, [A00113](A00113-board-duplizieren.md))
- [ADR-0061: Boardübergreifende Nummernkreise](../ADRs/0061-boarduebergreifende-nummernkreise-praefix-fest-und-nie-wieder-frei-board-zeigt-per-id-auf-den-kreis-umstellen-wirkt-nur-auf-neue-aufgaben-eine-zaehlerzeile-je-kreis-anzeige-nach-art-pflegen-nur-superadmin-mit-sitzung.md) — Akzeptiert, 2026-12-08 (Zuordnung `StandardNummernkreisId` in [A00109](A00109-boarduebergreifende-nummernkreise.md))
- [ADR-0022: Karte bewegen — Platz zwischen zwei Karten, Sperre je Board, Historie nur für den Spaltenwechsel, API mit Index, Ziehen per Zeiger](../ADRs/0022-karte-bewegen-platz-zwischen-karten-sperre-je-board-historie-nur-fuer-den-spaltenwechsel-und-ziehen-per-zeiger.md) — Akzeptiert, 2026-11-29
- [ADR-0013: Boards — Schlüssel und Slug, Spalten, Nummernkreis als Zählerzeile, Rechte je Board, Anlegen als eine Transaktion](../ADRs/0013-boards-schluessel-nummernkreis-rechte-und-anlegen.md) — Akzeptiert, 2026-11-28
- [ADR-0014: Historie — anhängende Ereignistabellen neben dem Zustand](../ADRs/0014-historie-als-anhaengende-ereignisse-neben-dem-zustand.md) — Akzeptiert, 2026-11-28
- [ADR-0015: Board ansehen — Lese-API mit Kartenseiten, zuletzt benutztes Board, Adresse](../ADRs/0015-board-ansehen-lese-api-zuletzt-benutztes-board-und-adresse.md) — Akzeptiert, 2026-11-28
- [ADR-0016: Aufgabe im Dialog anlegen — Aufgabe und Nummer in einer Transaktion, Platz oben ohne Umnummerieren, Zuständige über das Kürzel, Tastenregister der Oberfläche](../ADRs/0016-aufgabe-anlegen-aufgabe-platz-oben-zustaendige-und-dialog.md) — Akzeptiert, 2026-11-28
- [ADR-0009: Solution nach Hausvorlage, Fachlogik nach Topics](../ADRs/0009-solution-nach-hausvorlage-bl-nach-topics.md) — Akzeptiert, 2026-11-28
- [ADR-0030: Info-Bereich am Board — ein Text je Board ohne Historie, Version statt Sperre, eigener Markdown-Renderer, live über den gemeinsamen Ereignisstrom, Lage je Betrachter](../ADRs/0030-info-bereich-am-board-text-je-board-eigener-markdown-renderer-live-ueber-den-gemeinsamen-ereignisstrom-und-lage-je-betrachter.md) — Akzeptiert, 2026-11-30 (Unterordner `Boards/Info`, Tabelle `BoardInfo`, [A00079](A00079-board-info.md))

## Offene Fragen

- 404 oder 403 für ein nicht sichtbares Board: entschieden (PO #49) — 404 für nicht sichtbare, 403 für sichtbare mit zu geringer Stufe; Lesen kennt nur 404 ([ADR-0015](../ADRs/0015-board-ansehen-lese-api-zuletzt-benutztes-board-und-adresse.md)).
- Darf ein Agent ein Board anlegen? Empfehlung ja; entschieden in `Rechte.Zusatzregeln`, nicht im Endpunkt.

## Notizen / Quellen

Schlüssel: `Board.Id INT IDENTITY` (Fremdschlüssel), `Board.Slug` eindeutig und nach dem Anlegen unveränderlich, nie wieder vergeben (F33) — auch beim Umbenennen des Titels ([ADR-0065](../ADRs/0065-board-umbenennen-nur-der-titel-der-slug-bleibt-adresse-und-kennung-des-eigenen-kreises-titel-nicht-eindeutig-sperre-und-letzter-schreiber-gewinnt-ereignis-und-weckruf-ohne-titel-nur-administrator-mit-sitzung-put-an-titel.md)); der Titel ist nicht eindeutig; `Spalte.Id INT IDENTITY` ist die Identität, der Historie und Berichte folgen, der Name ein Attribut; Spalten werden nur als entfernt markiert (Umbenennen, Ordnen und Entfernen: [ADR-0078](../ADRs/0078-spalten-einrichten-ein-weg-je-handlung-id-bleibt-dichte-position-entfernen-nur-ohne-plaetze-obergrenze-50-nur-administrator-mit-sitzung.md); `Position` der aktiven Spalten ist nach jedem Schreiben dicht 1…n). Die Abschlussspalte ist abgeleitet (aktive Spalte mit höchster `Position`). Slug-Ableitung als reine Operation (wie kanbanD `modell::slug`); Titel 1–100 Zeichen. Reihenfolge im Anlegen: Kreis → Board (UNIQUE entscheidet 409) → Spalten → Rechte → Ereignis → Commit → Verteiler.

Erster Test (Einheit, Zeit und Zufall nicht nötig): `Slug.Aus("Käse & Öl!")` → `kaese-oel`; mit Testrepository: `BoardAnlegen` für Benutzer `mi` und Titel „Entwicklung“ → `Angelegt`, Slug `entwicklung`, drei Spalten in der Reihenfolge „Zu erledigen“, „In Arbeit“, „Erledigt“, ein Kreis `eigen`/`entwicklung` mit `Letzte = 0`, `mi` als Administrator, ein Ereignis `board.angelegt`. Ersetzte Provider: Repository (Test-Implementierung), Verteiler (aufzeichnend), Uhr.

Betrieb: kein eigener Start; das Topic hat keine Konfiguration. Fehlerpfad: `SlugVergeben` wird `409`, ein Datenbankfehler `500` mit Protokollzeile ([X00004](Aspekte/X00004-fehlerbehandlung.md)).

`Platz (BoardId, SpalteId, Position BIGINT, AufgabeId)` gehört `Boards` (Schlüssel `(BoardId, SpalteId, Position)`, `UNIQUE (BoardId, AufgabeId)`); die Aufgaben-Interactions rufen `Boards.Platzieren(tx, …)`. Das Lesen der Karten verbindet lesend mit `Aufgabe`; geschrieben wird dort nie. Der Fremdschlüssel auf `Aufgabe` kommt mit I0094 (Migration von [ADR-0016](../ADRs/0016-aufgabe-anlegen-aufgabe-platz-oben-zustaendige-und-dialog.md)); Platz „oben“ vergibt `SEQUENCE dbo.PlatzOben` im Baustein [A00032 Platzierung](A00032-platzierung.md) (Werte ≤ 0, Neuordnung nur > 0).
