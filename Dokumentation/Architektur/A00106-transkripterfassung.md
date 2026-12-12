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
  - A00142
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
- eingehend (geplant, I0082, [ADR-0087](../ADRs/0087-transkripte-erfassen-je-board-put-und-delete-an-der-adresse-des-lesewegs-wert-ist-eine-zeile-ohne-migration-nur-administrator-mit-sitzung-eigener-reiter-transkripte.md)): je Handlung eine Integration über dem `Boardeinstellungszugang` (A00133 (Zugang aus `karte/77`)): `BoardTranskriptSetzen` (`erfassen` → Zeile anlegen oder ändern) und `BoardTranskriptZuruecksetzen` (Zeile löschen) aus `PUT` und `DELETE /api/boards/{slug}/transkripte` (nur Sitzung, nur Administrator oder Superadmin, kein Key; `PUT` 1 KiB, `DELETE` ohne Körper); Ausgänge `Gesetzt | Unveraendert | KeinRecht | BoardUnbekannt | OhneSitzung | WertUngueltig`; Antwort wie `GET`: `{erfassen, quelle, vorgabe}` (neu additiv `vorgabe`); Sperrfolge Boardzeile (`UPDLOCK, ROWLOCK`, im Zugang) → Wertzeile (lesen mit `UPDLOCK`) → `UPDATE`/`INSERT`/`DELETE`; Ereignis `board.transkripte-gesetzt` `{alt, neu}` (`an|aus|vorgabe`), Weckruf `board.transkripte-geaendert` ([A00026](A00026-ereignisse.md), [A00080](A00080-ereignisverteiler.md))
- rein: `Transkripterfassung.Wirksam(vorgabe, boardwert?)` → `(Erfasst, Quelle)`, `boardwert ?? vorgabe`
- ausgehend: `dbo.Transkriptvorgabe` (eine Zeile `Id = 1`), `dbo.BoardTranskriptwert` (`BoardId` PK, FK `dbo.Board` kaskadierend; Zeile fehlt = ungesetzt) über [A00005 Datenzugriff](A00005-datenzugriff.md); `Instanzrecht.DarfTranskriptvorgabeSetzen` aus [A00021](A00021-benutzer.md); Zeit über `TimeProvider`; Protokollzeilen `transkripte.*` ([X00001](Aspekte/X00001-logging-und-diagnose.md))

## Abhaengigkeiten

- [A00021 Benutzer](A00021-benutzer.md) (Recht, Fremdschlüssel)
- [A00005 Datenzugriff](A00005-datenzugriff.md)
- [A00024 Boards](A00024-boards.md) nur über den Fremdschlüssel `BoardId`; Boards schreibt die Tabelle nie
- Oberfläche: Bereich „Transkripte erfassen“ in D0004 nach A00105 (Sendesperre); Reiter „Transkripte“ je Board in D0008: [A00142](A00142-transkripte-reiter-der-oberflaeche.md)
- A00133 Boardklassen (`karte/77`, noch nicht auf `main`) nur über den `Boardeinstellungszugang` (`karte/77`), den I0082 braucht; Ring-Vorsicht nach [ADR-0054](../ADRs/0054-zyklenfreiheit-in-allen-topics-herkunft-im-lesen-als-eigener-lesewert-verweise-nur-ueber-typen-auf-oberster-ebene-vor-adr-0053.md)

## Entscheidungen

- [ADR-0059: Vorgabe „Transkripte erfassen“](../ADRs/0059-vorgabe-transkripte-erfassen-eigene-tabellen-fuer-instanzvorgabe-und-board-wert-eine-aufloesung-im-topic-nur-superadmin-mit-sitzung-setzt-wirkt-sofort-und-nicht-rueckwirkend.md) — Akzeptiert, 2026-12-08
- [ADR-0087: „Transkripte erfassen“ je Board](../ADRs/0087-transkripte-erfassen-je-board-put-und-delete-an-der-adresse-des-lesewegs-wert-ist-eine-zeile-ohne-migration-nur-administrator-mit-sitzung-eigener-reiter-transkripte.md) — Akzeptiert, 2026-12-12 (Schreibweg je Board, keine Migration, Reiter „Transkripte“)

## Offene Fragen

- Anfangswert „an“? Empfehlung: ja (ADR-0059, Frage 1 an den PO).
- Anzeige „n Boards mit eigenem Wert“? Empfehlung: nicht in I0082 (der Reiter gehört dem Board, die Zahl der Vorgabe-Seite); entscheidet, wer sie braucht.
- Zwei Fragen an den PO mit Empfehlung (ADR-0087): eigener Reiter „Transkripte“; `vorgabe` in der Antwort.

## Notizen / Quellen

Datenhoheit: nur dieses Topic schreibt beide Tabellen. Ist-Stand: Transkripte gibt es im Code nicht; I0026 liefert Vorgabe, Tabellen, Auflösung, Leseweg und Oberfläche, die Wirkung kommt mit I0125 (Braucht I0082 → I0026). Erster Test (Einheit, rein): `Wirksam` über alle sechs Kombinationen (Vorgabe an/aus × Board an/aus/ungesetzt) mit Quelle; danach Integration gegen SQL Server: Migration ergibt Vorgabe „an“ ohne Setzer, Setzen auf „aus“ → Board ohne Zeile „aus/vorgabe“, Board mit Zeile „an“ bleibt „an/board“, gleichzeitig zwei Setzer ohne Zwischenzustand, Board löschen entfernt seine Zeile. Akzeptanz: Kriterium von I0026 über `PUT /api/transkripte/vorgabe` und `GET /api/boards/{slug}/transkripte`; Key und fremder `Origin` beim Setzen 403, `"true"` und `1` 400. Betrieb: kein Start, keine Konfiguration; Fehlerpfad sind die Codes und Protokollzeilen. Keine neue Fremdtext-Senke, keine neue Dateigrenze; Prüfpunkte für den security-reviewer: Recht (Sitzung, Key, `Origin`), strenger Boolean, Körpergrenze.


**Soll I0082** (ADR-0087, ungebaut): keine Migration, `dbo.BoardTranskriptwert` bleibt; `Boardteile` und `WertKopierenAsync` bleiben (I0084). **Erster Test** (Integration gegen SQL Server): Vorgabe an, „Entwicklung“ ohne Zeile, Administratorin `mi`: `PUT {erfassen:false}` → 200 `{erfassen:false, quelle:"board", vorgabe:true}`, `GET` gleich, Zeile mit `mi` und Zeit, genau eine Zeile `board.transkripte-gesetzt` `{alt:"vorgabe", neu:"aus"}`; gleicher Wert erneut → 200 ohne Zeile und Weckruf; `DELETE` → `quelle:"vorgabe"`, Zeile weg, danach Vorgabe auf aus → „Entwicklung“ `erfassen:false, quelle:"vorgabe"` ohne Schreiben am Board; `"true"`, `1`, `null`, `{}`, zwei Felder → je 400; Bearbeiter `tk` und Eingeladener `jb` → 403 `recht.fehlt`; Key → 403 `anmeldung.sitzung-erforderlich` (auch für unbekannten Slug), Key liest 200; nicht sichtbar oder unbekannt → 404 mit gleichem Körper; Körper 1025 Byte (Content-Length und chunked) → 413, nichts geschrieben; zwei gleichzeitige Handlungen mit Haken in beiden Reihenfolgen, 50 Läufe, keine Doppelzeile, kein 500, Alt-Wert des Ereignisses passt zur Handlung; Kopie mit über den Weg gesetztem abweichendem Wert trägt ihn. Mutanten: Lesen ohne Boardsperre, `.AuchMitKey()` am Schreibweg, `DELETE` schreibt den Vorgabewert. **Betrieb**: kein Start, keine Konfiguration; Fehlerpfad sind die Codes und Protokollzeilen `board.transkripte` mit Wörtern, nie Anfragetext ([X00001](Aspekte/X00001-logging-und-diagnose.md)). **Prüfpunkte für den security-reviewer**: neuer Schreibweg mit Recht (Key, Eingeladener, Bearbeiter, nicht sichtbares, archiviertes, gelöschtes Board, Superadmin fremdes Board, fremder `Origin`), strenger Boolean, Körpergrenze, Wettlauf zweier Setzer, Kopie.