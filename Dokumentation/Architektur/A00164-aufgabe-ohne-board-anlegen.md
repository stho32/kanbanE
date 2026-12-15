---
id: A00164
name: Aufgabe ohne Board anlegen
code: KanbanE.BL/Aufgaben/OhneBoard
ebene: Komponente
eltern: A00031
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Aufgaben/
verwandt:
  - A00025
  - A00032
  - A00098
  - A00151
domaene: []
---

# Aufgabe ohne Board anlegen

## Verantwortung

Die Komponente legt eine Aufgabe ohne Platz und ohne Nummer an und gibt der Aufgabe beim ersten Platz ihre Nummer; kein anderer Baustein schreibt eine Nummer in `Aufgabe`.

## Schnittstellen

- eingehend: `AufgabeOhneBoardAnlegen.AusfuehrenAsync(AngemeldeterBenutzer, Aufgabenanfrage{Titel, Zustaendige}, ct)` → `AufgabeAngelegt | TitelAbgelehnt | ZustaendigeAbgelehnt | UnbekannteZustaendige | StillgelegteZustaendige` aus `POST /api/aufgaben/ohne-board` (Wirkung `offen`, Sitzung oder Key; [A00003](A00003-host-und-api.md)); die Antwort ist die von `POST /api/aufgaben` mit `board`, `spalte`, `nummer` gleich `null`
- eingehend (Schreibschritt, `internal` im Topic): `Aufgabenanlegeschritt.LegeOhnePlatzAnAsync(tx, id, benutzer, titel, zustaendigePersonIds, zeit)` (Aufgabe, Zuständige, `aufgabe.angelegt` mit `BoardId NULL`; kein Platz, kein Zugang, kein Zähler, keine Strommeldung) und `NummeriereWennNochKeineAsync(tx, ort, aufgabeId)` (Zeile der Aufgabe `UPDLOCK`; ist `NummernkreisId` gesetzt, bleibt die Nummer; sonst `NaechsteAsync(tx, ort.KreisId, 1)` und Eintragen mit `WHERE Nummer IS NULL`); Aufrufer des zweiten ist ausschließlich das Auflegen auf ein Board (I0129, [A00032](A00032-platzierung.md)), als letzter Schreibvorgang nach dem Platz
- ausgehend: Tabellen `dbo.Aufgabe`, `dbo.AufgabeZustaendige` über das Repository des Topics; `NummernkreisRepository.NaechsteAsync` ([A00025](A00025-nummernkreise.md)); `EreignisRepository.AufgabeAngelegtAnhaengenAsync` ([A00026](A00026-ereignisse.md)); eine Frage an das Topic `Personen` (Kürzel auflösen)
- Zeit und GUID über Provider

## Abhaengigkeiten

- [A00031 Aufgaben](A00031-aufgaben.md) (Eltern, Anlegeschritt), [A00025 Nummernkreise](A00025-nummernkreise.md), [A00026 Ereignisse](A00026-ereignisse.md), [A00052 Personen](A00052-personen.md), [A00005 Datenzugriff](A00005-datenzugriff.md)

## Entscheidungen

- [ADR-0108: Aufgabe ohne Board — eigener Weg ohne Nummer, Nummer beim ersten Platz unter der Sperre der Aufgabenzeile, Zählerzeile bleibt, Sichtbarkeit und Maske gehören I0128](../ADRs/0108-aufgabe-ohne-board-eigener-weg-ohne-nummer-nummer-beim-ersten-platz-unter-der-sperre-der-aufgabenzeile-zaehlerzeile-bleibt-sichtbarkeit-und-maske-gehoeren-i0128.md) — Akzeptiert, 2026-12-15

## Offene Fragen

- Dürfen auch nur Eingeladene und Keys boardlos anlegen (Empfehlung ja), soll I0097 eine boardlose Quelle kopieren (Empfehlung nein), Nummer ausdrücklich unterhalb des Zählerstands setzen (Empfehlung 409): Fragen 1–3 der ADR-0108 an den product-owner.
- Sichtbarkeit der boardlosen Aufgabe für Anleger und Zuständige: nicht hier, sondern I0128 (PO 2026-12-11 #86); bis dahin liest nur der Superadmin sie.

## Notizen / Quellen

Schreibt nie einen Platz und nie `Letzte`; die Zählerzeile gehört [A00025](A00025-nummernkreise.md), der Platz [A00032](A00032-platzierung.md). Sperrfolge: Zeile der Aufgabe → Board-Zeile (nur Bewegen) → Platz → Zähler ([X00007](Aspekte/X00007-transaktionen-und-nebenlaeufigkeit.md)). Eine vorhandene Nummer ist fix, auch nach „Board löschen“ und „Kreis umstellen“.

Erster Test (Einheit, Testrepository mit Zähler 0, GUID, Uhr und Verteiler ersetzt): `AufgabeOhneBoardAnlegen` mit „Login reparieren“ und `["mi"]` → `AufgabeAngelegt`, feste GUID, Nummer und Kreis leer, kein Platz, ein Ereignis `aufgabe.angelegt` ohne Board, keine Meldung, Zähler weiter 0. Integrationstest gegen SQL Server: 10 Anlegen auf einem Board, 5 boardlos, 5 Auflegen gleichzeitig → die 15 mit Nummer tragen `1..15`, kein 1205.

Betrieb: kein Start, keine Konfiguration; Körpergrenze 16 KiB vor dem Lesen (413 `anfrage.zu-gross`); Fehlerpfad Datenbankfehler → 500 mit Protokollzeile `aufgabe.angelegt benutzerId aufgabeId boardId=keines`, nie der Titel ([X00004](Aspekte/X00004-fehlerbehandlung.md)).
