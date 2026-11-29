---
id: A00053
name: Boardsuche
code: KanbanE.BL/Boards/Suche
ebene: Komponente
eltern: A00004
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Boards/Suche/
verwandt:
  - A00024
  - A00028
  - A00029
  - A00015
domaene: []
---

# Boardsuche

## Verantwortung

Die Komponente liefert zu einem Suchtext die passenden Boards aus der Menge, die ein Benutzer sehen darf.

## Schnittstellen

- eingehend: `BoardsSuchen.Ausfuehren(benutzer, suchtext, seite, proSeite)` → `Treffer(boards, weiter, gelieferteZeilen)`; aufgerufen von `SichtbareBoardsLesen` ([A00028](A00028-board-ansehen.md)), wenn `GET /api/boards?q=` einen Suchtext trägt ([A00003](A00003-host-und-api.md)); Suchtext, `sortierung`, `seite`, `proSeite` prüft `Leseformpruefung` (A00028) vor jedem Datenbankzugriff: ungültig → `lesen.suche-ungueltig` bzw. `lesen.sortierung-mit-suche` (400)
- ausgehend: Lese-Repository im Topic `Boards` über [A00005 Datenzugriff](A00005-datenzugriff.md): `Board` mit der Quelle der Sichtbarkeit aus [A00015 Rechte](A00015-rechte.md) (`BoardRecht` für Benutzer, `Board` für den Superadmin); schreibt nichts

## Abhaengigkeiten

- [A00024 Boards](A00024-boards.md) (Tabelle `Board`)
- [A00015 Rechte](A00015-rechte.md) (`Sichtbarkeitsfilter`: Prädikat und Quelle in einer Datei, Äquivalenztest)
- [A00005 Datenzugriff](A00005-datenzugriff.md)
- [A00028 Board ansehen](A00028-board-ansehen.md) (ruft die Suche; Antwortform `{slug, titel}` und `weiter`)

## Entscheidungen

- [ADR-0021: Board wechseln — Suche über sichtbare Boards, Sichtbarkeit als Quelle der Abfrage, Combobox im Popover](../ADRs/0021-board-wechseln-suche-ueber-sichtbare-boards-quelle-der-sichtbarkeit-und-combobox.md) — Akzeptiert, 2026-11-29
- [ADR-0015: Board ansehen — Lese-API mit Kartenseiten, zuletzt benutztes Board, Adresse](../ADRs/0015-board-ansehen-lese-api-zuletzt-benutztes-board-und-adresse.md) — Akzeptiert, 2026-11-28

## Offene Fragen

- Treffer im Titel hervorheben? Empfehlung ja, wenn billig; entscheiden gestalter und ux-reviewer.
- Ab welcher Boardzahl lohnt ein Zwischenspeicher oder normalisierter Titel? Empfehlung: erst bei p95 > 100 ms am Messbestand des Superadmins (heute 58 ms bei 10 000 Boards).

## Notizen / Quellen

Treffer: Suchtext im Titel **oder** im Slug (`CHARINDEX` mit `Latin1_General_100_CI_AI_SC` im Ausdruck); Suchtext getrimmt, 1–100 Codepunkte, leer heißt keine Suche (dann gilt die Sammlung „zuletzt benutzt“ aus A00029); Reihenfolge: Anfang von Titel oder Slug zuerst, dann Titel, dann `Id`; `weiter` aus einer Zeile mehr als `proSeite`, keine Gesamtzahl. Der Suchtext geht nur als Parameter `NVARCHAR(100)` in die Abfrage und ins Protokoll nur als Länge (`suche_laenge`). Keine Migration, kein Index.

Erster Test (Integration gegen SQL Server, Bestand 1000 Boards, `mi` sieht 40): Suchtext „ent“ → die sichtbaren Treffer in der Reihenfolge Anfang, Titel, `Id`, höchstens `proSeite` + 1 gelieferte Zeilen; jeder Titel und jeder Slug der 960 unsichtbaren Boards → leere Antwort, Byte für Byte gleich einem Suchtext ohne Treffer; derselbe Suchtext für den Superadmin findet sie (Positivkontrolle). Ersetzte Provider: keine (Uhr nicht beteiligt); Sichtbarkeit über die echte Rechtetabelle.

Betrieb: kein Start, keine Konfiguration; Fehlerpfad Datenbankfehler → `500` mit Protokollzeile ([X00004](Aspekte/X00004-fehlerbehandlung.md)); die Zeile nennt Benutzer, Seitenform, `suche_laenge` und Zeilenzahl, nie den Suchtext.

Hinweis zur Reihenfolge der Merges: A00028, A00029 und ADR-0015 liegen auf dem Zweig `karte/50` (I0050) und lösen erst nach dessen Merge auf `main` auf.
