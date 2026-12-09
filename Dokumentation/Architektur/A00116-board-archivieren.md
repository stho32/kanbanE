---
id: A00116
name: Board archivieren und zurückholen
code: KanbanE.BL/Boards/Archivierung
ebene: Komponente
eltern: A00024
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Boards/Archivierung/
  - Source/KanbanE.BL/Boards/Boardzustand.cs
  - Source/KanbanE.BL/Boards/BoardRepository.cs
  - Source/KanbanE.Web/Boards/Archivierungsendpunkt.cs
verwandt:
  - A00015
  - A00026
  - A00053
  - A00054
  - A00080
  - A00081
  - A00112
  - A00113
  - A00117
domaene: []
---

# Board archivieren und zurückholen

## Verantwortung

Der Baustein verbirgt ein Board vor allen Wegen (archiviert) und macht es wieder sichtbar (zurückgeholt), unter Recht und Sperre, hält beides als Ereignis fest und beendet beim Archivieren die offenen Ströme des Boards; keine Aufgabe, kein Recht, kein Platz und keine Nummer wird dabei berührt.

## Schnittstellen

- eingehend: `BoardArchivieren.AusfuehrenAsync(benutzer, slug, ct)` → `Archiviert | Unveraendert | BoardUnbekannt | KeinRecht` aus `PUT /api/boards/{slug}/archivierung` → `200 {slug, titel, archiviertAm}`; `BoardZurueckholen.AusfuehrenAsync(benutzer, slug, ct)` → `Zurueckgeholt | Unveraendert | BoardUnbekannt | KeinRecht` aus `DELETE /api/boards/{slug}/archivierung` → `200 {slug, titel}`; `ArchivierteBoardsLesen.AusfuehrenAsync(benutzer, seite, proSeite, ct)` aus `GET /api/archivierte-boards` → `200 {boards: [{slug, titel, archiviertAm, archiviertVon: {kuerzel, name}, karten}], weiter}`; Antworten und Reihenfolge (401 → 403 `anmeldung.sitzung-erforderlich` → 404 `board.nicht-gefunden` → 403 `recht.fehlt`) nach [ADR-0069](../ADRs/0069-board-archivieren-und-zurueckholen-zustand-als-spalte-archiviert-heisst-verborgen-eine-quelle-der-aktivitaet-mit-waechter-nur-administrator-mit-sitzung-eigene-seite-der-archivierten.md) Entscheidung 4; **kein Körper gelesen**; nur Sitzung (kein `.AuchMitKey()`); Recht: Administrator des Boards oder Superadmin, ein archiviertes Board ist für Nicht-Administratoren 404
- ausgehend: `BoardRepository.ArchivierungSetzenAsync(tx, boardId, benutzerId, jetzt)` und `ArchivierungAufhebenAsync(tx, boardId, benutzerId, jetzt)` ([A00024](A00024-boards.md); die einzigen Schreibstellen von `ArchiviertAm` und `ArchiviertVonBenutzerId`, `GeaendertAm`/`GeaendertVonBenutzerId` mit); `SperreFuerArchivierungAsync(tx, slug)` (`UPDLOCK, ROWLOCK, INDEX(PK_Board)` nach Slug, **ohne** Aktivfilter, liest Zustand und Titel)
- ausgehend: `Boardzustand.Aktiv/Archiviert(alias)` (die eine Quelle der Aktivität, ersetzt `GeloeschtAm IS NULL` an 17 Fundstellen) und `Sichtbarkeitsfilter.QuelleArchivierteVerwaltbar` / `ArchiviertBIstVerwaltbar` ([A00015](A00015-rechte.md))
- ausgehend: `EreignisRepository.BoardArchiviertAnhaengenAsync` / `BoardZurueckgeholtAnhaengenAsync` ([A00026](A00026-ereignisse.md)): Arten `board.archiviert`, `board.zurueckgeholt` ohne Alt- und Neuwert; nach dem Commit `IEreignisverteiler.MeldenAsync` nur für `board.archiviert` ([A00080](A00080-ereignisverteiler.md)); der Strom ([A00081](A00081-ereignisstrom-endpunkt.md)) prüft darauf sofort die Sichtbarkeit und endet mit `zugriff.beendet`
- Zeit über den Zeit-Provider

## Abhaengigkeiten

- [A00024 Boards](A00024-boards.md), [A00015 Rechte](A00015-rechte.md), [A00026 Ereignisse](A00026-ereignisse.md), [A00005 Datenzugriff](A00005-datenzugriff.md), [A00021 Benutzer](A00021-benutzer.md) (Name und Kürzel des Archivierenden)

## Entscheidungen

- [ADR-0069: Board archivieren und zurückholen](../ADRs/0069-board-archivieren-und-zurueckholen-zustand-als-spalte-archiviert-heisst-verborgen-eine-quelle-der-aktivitaet-mit-waechter-nur-administrator-mit-sitzung-eigene-seite-der-archivierten.md) — Akzeptiert, 2026-12-09

## Offene Fragen

Sechs Fragen an den PO mit Empfehlung in ADR-0069: Sicht der Archivierten (nur Administratoren und Superadmin), Nachlesen ohne Zurückholen (nein), archiviertes Board als Vorlage (nein), Key (nein), Grund im Schlussrahmen des Stroms (nein), Wortlaut „archiviert“ für Boards.

## Notizen / Quellen

**Ist** (main 9da94379): `dbo.Board.GeloeschtAm` besteht und wird an 17 Stellen gelesen, nirgends gesetzt; **kein** Wächter für `dbo.Board`; Aufgaben sehen nur über `PlatzRepository.LiesSichtbareDerAufgabeAsync`; Aufgabe anlegen sperrt die Boardzeile nicht. **Soll**: Migration `0035_board_archiviert.sql` (zwei Spalten, `CK_Board_Archiviert_beides_oder_nichts`, kein Index), `Boardzustand` als eine Quelle, `BoardzustandFilterSqlTests` mit Ausnahmeliste mit Grund (verwaiste Boards, Rechte-Sperre beim Löschen eines Benutzers, Nummernkreiszuordnung, Anlegen, die Archivtexte), gemeinsame Sperre (`HOLDLOCK`) im Lesen des Anlageorts.

Ablauf in einer Transaktion: Benutzer prüfen (aktiv), Boardzeile nach Slug sperren und Zustand lesen, Sichtbarkeit und Stufe in der Sperre prüfen (404 für unbekannt, nicht sichtbar und archiviert-ohne-Administrator; 403 für aktiv mit Stufe unter Administrator), gleicher Zustand → `Unveraendert` (nichts geschrieben, kein Ereignis, kein Weckruf), `UPDATE`, Ereignis, Commit, Weckruf (nur Archivieren). Zurückholen ändert nichts an `BoardRecht`, `BoardNutzung`, `Platz`, Aufgaben, Kreis.

Erster Test (Integration gegen SQL Server, Uhr und aufzeichnender Verteiler ersetzt): Board `altsystem`/„Altsystem“ mit 3 Aufgaben (eine auch auf „Bau“), `mi` Administratorin, `tk` bearbeiten, `jb` eingeladen; `mi` archiviert → `Archiviert`, `GET /api/boards?sortierung=zuletzt`, Suche „alt“, `GET /api/boards/altsystem`, `GET /api/aufgaben/<guid>` der nur dort liegenden Aufgabe und der Strom → 404 (für `mi`, `tk`, `jb`, den Superadmin und einen Key von `mi`), die Aufgabe auf „Bau“ bleibt lesbar ohne „Altsystem“ unter „weitere Boards“; `GET /api/archivierte-boards` nennt für `mi` und den Superadmin „Altsystem“ mit `karten: 3`, für `tk` und `jb` leer; genau eine Zeile `board.archiviert` und ein Weckruf nach dem Commit ohne Titel; zweites `PUT` → `Unveraendert`, keine neue Zeile; `mi` holt zurück → alle 3 Aufgaben, die Rechte von `tk` und `jb` und die Nutzung unverändert, Board unter „zuletzt benutzt“, eine Zeile `board.zurueckgeholt`; `tk` archiviert das aktive Board → `KeinRecht`, `tk` holt das archivierte zurück → `BoardUnbekannt`; Key von `mi` → 403 `anmeldung.sitzung-erforderlich`; Sperrenprobe (Haken): Aufgabe anlegen und Archivieren in beiden Reihenfolgen — keine Aufgabe entsteht auf einem Board, dessen Archivierung vorher committet war; Strom: offener Strom auf „Altsystem“ endet in unter 1 s mit `zugriff.beendet`; Wächter: eine zusätzliche Abfrage über `dbo.Board` ohne `Boardzustand` und ohne Ausnahme macht `BoardzustandFilterSqlTests` rot. Ersetzte Provider: Uhr, Verteiler (aufzeichnend), Takt des Herzschlags.

Betrieb: kein Start, keine Konfiguration; Fehlerpfad `500` mit Protokollzeile (nie Titel), Abweisungen als `board.archivieren-abgewiesen grund=…`, Erfolge als `board.archiviert boardId=…` und `board.zurueckgeholt boardId=…`; die Migration `0035` ist additiv (zwei nullbare Spalten, Rückbau: beide entfernen, wenn keine gesetzt ist). Oberfläche: [A00117](A00117-archiv-seite-der-oberflaeche.md).
