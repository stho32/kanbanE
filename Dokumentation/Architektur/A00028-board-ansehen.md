---
id: A00028
name: Board ansehen
code: KanbanE.BL/Boards/Ansicht
ebene: Komponente
eltern: A00004
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Boards/Ansicht/
verwandt:
  - A00102
  - A00024
  - A00015
  - A00029
  - A00088
  - A00177
domaene: []
---

# Board ansehen

## Verantwortung

Die Komponente liest ein Board mit Spalten, Kartenzahl und Kartenseiten in Board-Reihenfolge, nach den Rechten des Benutzers und ohne etwas zu schreiben.

## Schnittstellen

- eingehend: `BoardAnsehen.Ausfuehren(benutzer, slug, kartenProSpalte)` → `Gefunden(board) | NichtGefunden | Ungueltig` aus `GET /api/boards/{slug}` ([A00003](A00003-host-und-api.md))
- eingehend: `KartenSeiteLesen.Ausfuehren(benutzer, slug, spalteId, nach, limit)` → `Gefunden(seite) | NichtGefunden | Ungueltig` aus `GET /api/boards/{slug}/spalten/{id}/karten`
- eingehend: `SichtbareBoardsLesen.Ausfuehren(benutzer, sortierung, seite, proSeite)` aus `GET /api/boards` (I0051 ergänzt `q`)
- ausgehend: Lese-Repository im Topic `Boards` über [A00005 Datenzugriff](A00005-datenzugriff.md): `Board`, `Spalte`, `Platz`, `BoardNutzung`; ab I0094 zusätzlich lesender Join auf `Aufgabe`
- ausgehend (I0023, [ADR-0039](../ADRs/0039-klassen-vorgabe-der-instanz-pflegen-eigene-tabelle-freie-farbe-als-hex-mit-kontrastprobe-gegen-die-abgeleitete-kartenflaeche-vorgabe-gilt-live-fuer-boards-ohne-eigene-klassen-und-entfernen-laesst-karten-unberuehrt.md)): `KlassenAuskunft.WirksamFuerBoardAsync(boardId)` aus [A00088 Klassen-Vorgabe](A00088-klassen-vorgabe.md) für das Feld `klassen` der Antwort von `GET /api/boards/{slug}` (heute die Vorgabe der Instanz; I0077 setzt eigene Klassen des Boards davor); die Auswahl liegt in der Lesestelle, nicht im Endpunkt
- ausgehend: Sichtbarkeitsfilter und `Darf` aus [A00015 Rechte](A00015-rechte.md)
- Soll (I0074, [ADR-0119](../ADRs/0119-reservierungen-sehen-und-freigeben-schloss-an-der-karte-aus-demselben-lesen-liste-je-board-als-eigener-leseweg-freigeben-nur-bedingt-auf-die-gesehene-reservierung.md)): `Karte` trägt `Reservierungsbild?` (`reservierung`, null bei abgelaufener oder fehlender Zeile) aus `LEFT JOIN dbo.AufgabeReservierung … FORCESEEK` und dem Personenjoin mit `Reservierungssicht.Lebend`; `BoardAnsehen` und `KartenSeiteLesen` bekommen `TimeProvider`; kein zusätzlicher Datenbankaufruf ([A00177](A00177-board-reservierungen.md))

## Abhaengigkeiten

- [A00024 Boards](A00024-boards.md) (Tabellen `Board`, `Spalte`, `Platz`)
- [A00029 Boardnutzung](A00029-boardnutzung.md) (Reihenfolge „zuletzt benutzt“)
- [A00015 Rechte](A00015-rechte.md)
- [A00005 Datenzugriff](A00005-datenzugriff.md)

## Entscheidungen

- [ADR-0119: Reservierungen sehen und freigeben](../ADRs/0119-reservierungen-sehen-und-freigeben-schloss-an-der-karte-aus-demselben-lesen-liste-je-board-als-eigener-leseweg-freigeben-nur-bedingt-auf-die-gesehene-reservierung.md) — Akzeptiert, 2026-12-15 (Schloss an der Karte)
- [ADR-0053: Leseform der Abfrageparameter — neutrales Topic `Abfragen`, Suchtext nach der Einzeilerregel, Zahlen ohne führende Null, Zyklenprobe transitiv](../ADRs/0053-leseform-der-abfrageparameter-neutrales-topic-abfragen-suchtext-nach-der-einzeilerregel-ziffernspanne-ohne-fuehrende-null-zyklenprobe-transitiv.md) — Akzeptiert, 2026-12-03
- [ADR-0031: Lesen ohne Sperren — `READ_COMMITTED_SNAPSHOT` vom Läufer gesetzt, Lesezugriffe schreibender Transaktionen behalten ihre Sperren](../ADRs/0031-lesen-ohne-sperren-read-committed-snapshot-vom-laeufer-gesetzt-schreibende-lesezugriffe-behalten-ihre-sperren.md) — Akzeptiert, 2026-12-01
- [ADR-0016: Aufgabe im Dialog anlegen — Aufgabe und Nummer in einer Transaktion, Platz oben ohne Umnummerieren, Zuständige über das Kürzel, Tastenregister der Oberfläche](../ADRs/0016-aufgabe-anlegen-aufgabe-platz-oben-zustaendige-und-dialog.md) — Akzeptiert, 2026-11-28
- [ADR-0015: Board ansehen — Lese-API mit Kartenseiten, zuletzt benutztes Board, Adresse](../ADRs/0015-board-ansehen-lese-api-zuletzt-benutztes-board-und-adresse.md) — Akzeptiert, 2026-11-28
- [ADR-0013: Boards — Schlüssel und Slug, Spalten, Nummernkreis als Zählerzeile, Rechte je Board, Anlegen als eine Transaktion](../ADRs/0013-boards-schluessel-nummernkreis-rechte-und-anlegen.md) — Akzeptiert, 2026-11-28

## Offene Fragen

- Erledigt mit Karte #184: Die Datenbank liest mit `READ_COMMITTED_SNAPSHOT` ([ADR-0031](../ADRs/0031-lesen-ohne-sperren-read-committed-snapshot-vom-laeufer-gesetzt-schreibende-lesezugriffe-behalten-ihre-sperren.md)); die Boardsicht wartet nicht auf offene Einfügungen und verklemmt nicht mit dem Anlegen (vorher `SqlException 1205` → 500). Ob Board-p95 < 300 ms unter dem Lastprofil hält, zeigt die Lastprobe der Karte.
- Karten je Spalte beim Öffnen: 50 als Vorgabe; der Wert für die Handy-Sicht (I0073) ergibt sich aus dem ersten Messen im Browser.

## Notizen / Quellen

Lesen heißt (ohne Sperren, auf der letzten bestätigten Version, ADR-0031; eine Karte, deren Anlegen noch läuft, fehlt in der Sicht): `COUNT` je Spalte über den Index `(BoardId, SpalteId, Position)`, erste Seite je Spalte per `CROSS APPLY TOP (limit+1)`, Folgeseiten per Keyset `Position > nach`. Das `+1` verrät, ob es weitergeht (`weiter`), ohne die Gesamtzahl zu kennen. `Position` verlässt nie die Schicht (BIGINT, JavaScript trägt nur 2^53); der Cursor ist Text. Ein nicht sichtbares und ein nicht vorhandenes Board liefern dieselbe 404. Die Antwort wächst nur um Felder; heute ist `karten` leer und `anzahl` 0.

Erster Test (Integration gegen SQL Server): Board mit 10 000 von Hand eingefügten Plätzen in der Abschlussspalte → `anzahl` 10 000, erste Seite 50 Karten und ein Cursor, die Folge aller Cursor liefert jede Karte genau einmal; Zähler der gelieferten Zeilen je Aufruf ≤ `limit` + 1. Ersetzte Provider: keine (Uhr nicht beteiligt); Sichtbarkeit über die echte Rechtetabelle.

Betrieb: kein Start, keine Konfiguration. Fehlerpfad: Datenbankfehler → `500` mit Protokollzeile ([X00004](Aspekte/X00004-fehlerbehandlung.md)); jede Lese-Antwort protokolliert Board, Seitenform und Zeilenzahl, nie Titel.
