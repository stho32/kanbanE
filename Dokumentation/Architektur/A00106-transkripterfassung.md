---
id: A00106
name: Transkripterfassung
code: KanbanE.BL/Transkripterfassung
ebene: Komponente
eltern: A00004
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Transkripterfassung/
  - Source/KanbanE.Web/Transkripterfassung/
verwandt:
  - A00021
  - A00024
  - A00086
  - A00105
domaene:
  - D00008
---

# Transkripterfassung

## Verantwortung

Das Topic besitzt die Vorgabe „Transkripte erfassen“ der Instanz und den dreiwertigen Wert je Board (an, aus, ungesetzt) und entscheidet an genau einer Stelle, welcher Wert für ein Board gilt. Es speichert und legt keine Transkripte ab (das ist I0125, Dateieintrag im Ablageordner nach [A00086](A00086-ablageordner.md)).

## Schnittstellen

- eingehend: `TranskriptvorgabeLesen.LiesAsync()` aus `GET /api/transkripte/vorgabe` (jeder Angemeldete); `TranskriptvorgabeSetzen.SetzeAsync(benutzer, erfassen)` aus `PUT /api/transkripte/vorgabe` (nur Superadmin mit Sitzung, kein Key); Ausgänge: `Gesetzt | Unveraendert | KeinRecht | WertUngueltig`
- eingehend: `TranskriptAuskunft.WirksamFuerBoardsAsync(boardIds)` → je Board `(Erfasst, Quelle)`; für [A00024 Boards](A00024-boards.md)-Leseweg `GET /api/boards/{slug}/transkripte` (Leserecht auf dem Board) und für I0082
- eingehend (geplant, I0125): `TranskriptAuskunft.ErfasstFuerAlleAsync(boardIds)` — an nur bei nichtleerer Menge, alle an; sonst die Boards mit „aus“
- eingehend (geplant, I0082): `BoardTranskriptwertSetzen` / `…Zuruecksetzen` (Administrator des Boards; Zeile anlegen/ändern bzw. löschen)
- rein: `Transkripterfassung.Wirksam(vorgabe, boardwert?)` → `(Erfasst, Quelle)`, `boardwert ?? vorgabe`
- ausgehend: `dbo.Transkriptvorgabe` (eine Zeile `Id = 1`), `dbo.BoardTranskriptwert` (`BoardId` PK, FK `dbo.Board` kaskadierend; Zeile fehlt = ungesetzt) über [A00005 Datenzugriff](A00005-datenzugriff.md); `Instanzrecht.DarfTranskriptvorgabeSetzen` aus [A00021](A00021-benutzer.md); Zeit über `TimeProvider`; Protokollzeilen `transkripte.*` ([X00001](Aspekte/X00001-logging-und-diagnose.md))

## Abhaengigkeiten

- [A00021 Benutzer](A00021-benutzer.md) (Recht, Fremdschlüssel)
- [A00005 Datenzugriff](A00005-datenzugriff.md)
- [A00024 Boards](A00024-boards.md) nur über den Fremdschlüssel `BoardId`; Boards schreibt die Tabelle nie
- Oberfläche: Bereich „Transkripte erfassen“ in D0004 nach A00105 (Sendesperre)

## Entscheidungen

- [ADR-0059: Vorgabe „Transkripte erfassen“](../ADRs/0059-vorgabe-transkripte-erfassen-eigene-tabellen-fuer-instanzvorgabe-und-board-wert-eine-aufloesung-im-topic-nur-superadmin-mit-sitzung-setzt-wirkt-sofort-und-nicht-rueckwirkend.md) — Akzeptiert, 2026-12-08

## Offene Fragen

- Anfangswert „an“? Empfehlung: ja (ADR-0059, Frage 1 an den PO).
- Anzeige „n Boards mit eigenem Wert“? Empfehlung: erst mit I0082.

## Notizen / Quellen

Datenhoheit: nur dieses Topic schreibt beide Tabellen. Ist-Stand: Transkripte gibt es im Code nicht; I0026 liefert Vorgabe, Tabellen, Auflösung, Leseweg und Oberfläche, die Wirkung kommt mit I0125 (Braucht I0082 → I0026). Erster Test (Einheit, rein): `Wirksam` über alle sechs Kombinationen (Vorgabe an/aus × Board an/aus/ungesetzt) mit Quelle; danach Integration gegen SQL Server: Migration ergibt Vorgabe „an“ ohne Setzer, Setzen auf „aus“ → Board ohne Zeile „aus/vorgabe“, Board mit Zeile „an“ bleibt „an/board“, gleichzeitig zwei Setzer ohne Zwischenzustand, Board löschen entfernt seine Zeile. Akzeptanz: Kriterium von I0026 über `PUT /api/transkripte/vorgabe` und `GET /api/boards/{slug}/transkripte`; Key und fremder `Origin` beim Setzen 403, `"true"` und `1` 400. Betrieb: kein Start, keine Konfiguration; Fehlerpfad sind die Codes und Protokollzeilen. Keine neue Fremdtext-Senke, keine neue Dateigrenze; Prüfpunkte für den security-reviewer: Recht (Sitzung, Key, `Origin`), strenger Boolean, Körpergrenze.
