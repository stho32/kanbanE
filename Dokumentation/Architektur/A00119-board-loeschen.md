---
id: A00119
name: Board löschen
code: KanbanE.BL/Boards/Loeschung
ebene: Komponente
eltern: A00024
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Boards/Loeschung/
  - Source/KanbanE.BL/Boards/BoardRepository.cs
  - Source/KanbanE.BL.IntegrationTests/Boardkopie/BoardteileTests.cs
  - Source/KanbanE.BL.Tests/Architektur/BoardzustandFilterSqlTests.cs
  - Source/KanbanE.Web/Boards/Loeschendpunkt.cs
verwandt:
  - A00015
  - A00024
  - A00026
  - A00031
  - A00032
  - A00081
  - A00098
  - A00109
  - A00113
  - A00116
  - A00117
domaene: []
---

# Board löschen

## Verantwortung

Der Baustein macht ein Board für alle Wege unauffindbar (gelöscht, weich), unter Recht und Sperre, hält es als Ereignis des Boards und als Ereignis je betroffener Aufgabe fest und beendet die offenen Ströme des Boards; keine Aufgabe, kein Platz, kein Recht, keine Spalte und kein Kreis wird verändert oder entfernt.

## Schnittstellen

- eingehend: `BoardLoeschen.AusfuehrenAsync(benutzer, slug, ct)` → `Geloescht{karten, nurHier} | BoardUnbekannt | KeinRecht` aus `DELETE /api/boards/{slug}` → `200 {slug, titel, karten, nurHier}`; `LoeschfolgenLesen.AusfuehrenAsync(benutzer, slug, ct)` aus `GET /api/boards/{slug}/loeschfolgen` → `200 {karten, nurHier}`; Antworten und Reihenfolge (401 → 403 `anmeldung.sitzung-erforderlich` → 404 `board.nicht-gefunden` → 403 `recht.fehlt`) nach [ADR-0071](../ADRs/0071-board-loeschen-weich-ueber-geloeschtam-aufgaben-ohne-platz-bleiben-ohne-board-slug-und-kreis-bleiben-belegt-ereignisse-bleiben-nur-administrator-mit-sitzung-bestaetigung-in-der-oberflaeche.md) Entscheidung 3; **kein Körper gelesen**; nur Sitzung (kein `.AuchMitKey()`); Recht: Administrator des Boards oder Superadmin; ein gelöschtes Board ist für alle 404, ein archiviertes für Nicht-Administratoren
- ausgehend: `BoardRepository.LoeschungSetzenAsync(tx, boardId, benutzerId, jetzt)` (die **einzige** Schreibstelle von `GeloeschtAm`; `GeaendertAm`/`GeaendertVonBenutzerId` mit; `ArchiviertAm` bleibt); Sperre über `SperreFuerArchivierungAsync` (Boardzeile `UPDLOCK, ROWLOCK`, ohne Aktivfilter, liest Zustand und Titel)
- ausgehend: `PlatzRepository.ZaehleLoeschfolgenAsync(tx, boardId)` (`karten` = Plätze des Boards, `nurHier` = Aufgaben, deren einziger Platz dieser ist) — Zählung, kein Schreiben ([A00032](A00032-platzierung.md))
- ausgehend: `EreignisRepository.BoardGeloeschtAnhaengenAsync` (`board.geloescht`, `AlterWert {slug, titel, archiviert}`, `NeuerWert {karten, nurHier}`) und `AufgabeBoardEntferntAnhaengenAsync` (`aufgabe.board-entfernt`, eine `INSERT … SELECT`-Anweisung über die Plätze des Boards, `NeuerWert {verbleibend}`) ([A00026](A00026-ereignisse.md)); nach dem Commit `IEreignisverteiler.MeldenAsync` für `board.geloescht` ([A00080](A00080-ereignisverteiler.md)); der Strom ([A00081](A00081-ereignisstrom-endpunkt.md)) prüft darauf sofort die Sichtbarkeit und endet mit `zugriff.beendet`; Empfehlung: ein Weckruf je betroffenem Rest-Board für das Neuladen „weitere Boards“
- ausgehend: `Boardzustand` (eine Quelle der Aktivität, kennt „gelöscht“ schon, [A00116](A00116-board-archivieren.md)) — der Baustein ändert sie nicht
- Zeit über den Zeit-Provider

## Abhaengigkeiten

- [A00024 Boards](A00024-boards.md), [A00015 Rechte](A00015-rechte.md), [A00026 Ereignisse](A00026-ereignisse.md), [A00032 Platzierung](A00032-platzierung.md), [A00005 Datenzugriff](A00005-datenzugriff.md), [A00021 Benutzer](A00021-benutzer.md)
- Richtung nur `Boards/Loeschung` → `Platzierung` (Zählen) und `Ereignisse`; kein Topic ruft den Baustein, nur der Host (R6, [ADR-0054](../ADRs/0054-zyklenfreiheit-in-allen-topics-herkunft-im-lesen-als-eigener-lesewert-verweise-nur-ueber-typen-auf-oberster-ebene-vor-adr-0053.md))

## Entscheidungen

- [ADR-0071: Board löschen](../ADRs/0071-board-loeschen-weich-ueber-geloeschtam-aufgaben-ohne-platz-bleiben-ohne-board-slug-und-kreis-bleiben-belegt-ereignisse-bleiben-nur-administrator-mit-sitzung-bestaetigung-in-der-oberflaeche.md) — Akzeptiert, 2026-12-11

## Offene Fragen

Fünf Fragen an den PO mit Empfehlung in ADR-0071: nur-hier-Aufgaben ohne Board lassen (Empfehlung) statt Zielboard, Sicht der Zuständigen auf Aufgaben ohne Board (gehört I0128) — entschieden: nur Anleger und Superadmin, und eine Aufgabe nur auf dem gelöschten Board zählt als „ohne Board“ (ADR-0123, Nachtrag 2026-12-16), aktives Board direkt löschbar, nicht zurückholbar in der Oberfläche, Wortlaut „löschen“.

## Notizen / Quellen

**Ist** (main 9fa3b3b1): `GeloeschtAm` besteht, wird nirgends gesetzt, 17 Fundstellen lesen es über `Boardzustand`; Fremdschlüssel auf `dbo.Board` tragen `Spalte`, `BoardRecht`, `BoardInfo`, `BoardTranskriptwert`, `Platz`, `BoardNutzung`; `BoardEreignis`, `AufgabeEreignis`, `Spaltenwechsel` tragen `BoardId` ohne Fremdschlüssel (anhängend, Trigger); `dbo.Aufgabe` hat keine `BoardId`; `dbo.ApiKey` hat keinen Boardbezug. **Soll**: keine Migration; die Schreibstelle, die Zählung, die zwei Ereignisarten, der Endpunkt, `loeschfolgen`, der Wächter.

**Datenhoheit je Bestand** (nichts wird beim Löschen geschrieben außer der Boardzeile und den Ereignissen):

| Bestand | Besitzer | beim Löschen |
|---|---|---|
| `Board` | Boards | `GeloeschtAm`, Audit |
| `Spalte`, `BoardInfo`, `BoardTranskriptwert`, `BoardRecht`, `BoardNutzung` | Boards, Rechte | bleibt, wirkungslos (Quelle der Aktivität) |
| `Platz` | Boards (Platzierung) | bleibt; Lesungen laufen über das Board |
| `Aufgabe`, Zuständige, Kommentare, Signale, Fortschritt, künftig Zeiten und Reservierungen | Aufgaben | unberührt |
| `Nummernkreis` (eigen/Slug), Aufgabennummern | Nummernkreise | bleibt; `slug#nr` gültig, Slug bleibt belegt |
| `ApiKey` | Benutzer | unberührt (kein Boardbezug) |
| `BoardEreignis`, `AufgabeEreignis`, `Spaltenwechsel` | Ereignisse | bleiben; neu `board.geloescht` und je Platz `aufgabe.board-entfernt` |

**Erster Test** (Integration gegen SQL Server, Uhr und aufzeichnender Verteiler ersetzt): Board `altsystem` mit drei Aufgaben (zwei nur dort, eine auch auf `bau`), `mi` Administratorin, `tk` bearbeiten, `jb` eingeladen; `mi` ruft `GET …/loeschfolgen` → `karten: 3, nurHier: 2`, nichts geschrieben; `mi` löscht → `Geloescht{3, 2}`; `GET /api/boards`, Suche, `GET /api/boards/altsystem`, Strom, Umschalter, Archivliste → ohne `altsystem`/404 (für `mi`, `tk`, `jb`, Superadmin, Key von `mi`); `GET /api/aufgaben/<guid>` der Aufgabe auf `bau` nennt nur `bau`; die beiden anderen liest der Superadmin mit `boards: []`, Nummern unverändert; in der Datenbank: `GeloeschtAm` gesetzt, **alle** Zeilen von `Platz`, `BoardRecht`, `Spalte` unverändert, Zeilen von `BoardEreignis` bis dahin unverändert plus genau ein `board.geloescht`, drei `aufgabe.board-entfernt` (`verbleibend`: 0, 0, 1); zweites `DELETE` → 404 ohne neue Zeile; `tk` → 403 `recht.fehlt` ohne neue Zeile, `jb` auf ein nicht sichtbares Board → 404; Key von `mi` → 403 `anmeldung.sitzung-erforderlich`; `POST /api/boards {"titel":"Altsystem"}` → 409; offener Strom endet in unter 1 s mit `zugriff.beendet`; Sperrenprobe: Aufgabe anlegen und Löschen in beiden Reihenfolgen; 10 000 Plätze: Löschen unter 2 s. Wächter: `SpaltenverweisProbe` macht `BoardteileTests` rot; eine `SELECT … FROM dbo.Platz` ohne Board-Join macht `BoardzustandFilterSqlTests` rot. Ersetzte Provider: Uhr, Verteiler (aufzeichnend), Takt des Herzschlags.

Betrieb: kein Start, keine Konfiguration; Fehlerpfad `500` mit Protokollzeile (nie Titel), Abweisungen als `board.loeschen-abgewiesen grund=…`, Erfolg als `board.geloescht boardId=… karten=… nurHier=…`; keine Migration, kein Rückbau nötig (Zurückholen durch den Betreiber: `GeloeschtAm = NULL`).

**Oberfläche** (Artboard nötig): Gefahrenzone unter „Board archivieren …“ in „Einrichten · Allgemein“ ([A00112](A00112-board-umbenennen.md)) und „Löschen …“ je Zeile der Archivseite ([A00117](A00117-archiv-seite-der-oberflaeche.md)); eine Maske mit Titel, Adresse, `karten`, `nurHier`, Eintippen der Adresse, Sendesperre ([A00105](A00105-sendesperre-der-masken.md)); danach `#/` mit Hinweis ohne „Rückgängig“. Das Löschen aus der Boardübersicht (#268) ist nicht Teil dieses Bausteins.
