---
id: A00127
name: Spalten einrichten
code: KanbanE.BL/Boards/Spalten
ebene: Komponente
eltern: A00024
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Boards/BoardRepository.cs
  - Source/KanbanE.BL/Boards/Platzierung/PlatzRepository.cs
  - Source/KanbanE.BL/Migrationen/0003_boards.sql
verwandt:
  - A00015
  - A00026
  - A00055
  - A00080
  - A00081
  - A00112
  - A00113
  - A00124
  - A00128
  - A00158
domaene: []
---

# Spalten einrichten

## Verantwortung

Der Baustein legt Spalten eines Boards an, benennt sie um, ordnet sie und entfernt leere unter Recht und Sperre der Boardzeile; die Spalte behält dabei ihre Id, jede Handlung ist ein Ereignis und ein Weckruf.

## Schnittstellen

- eingehend (je Handlung eine Integration über einem gemeinsamen `Spaltenzugang` für Sperre, Recht und Zustand): `SpalteAnlegen` → `Angelegt | NameAbgewiesen | ZuViele | NameVergeben | …`; `SpalteUmbenennen`; `SpalteOrdnen`; `SpalteEntfernen` → `Entfernt | NichtLeer(karten) | Letzte | InVerwendung | SpalteUnbekannt | …`; Wege (alle nur Sitzung, nur Administrator oder Superadmin, 2 KiB): `POST /api/boards/{slug}/spalten` `{name, index?}` (fehlendes `index` = Ende) → 201 `{id, name, index}`; `PUT …/spalten/{id}/name` `{name}` → 200; `PUT …/spalten/{id}/stelle` `{index}` → 200; `DELETE …/spalten/{id}` → 204; Fehler `400 spalte.ungueltig | spalte.name-leer | -zu-lang | -ungueltig | spalte.index-ungueltig (nur ganze JSON-Zahl; `1.0`, `null`, Text → 400; kein Überlauf) | anfrage.ungueltig`, `401`, `403 anmeldung.sitzung-erforderlich` (Key; **vor** Pfad und Board, Middleware) `| recht.fehlt`, `404 board.nicht-gefunden | spalte.nicht-gefunden`, `409 spalte.name-vergeben | spalte.zu-viele | spalte.nicht-leer (karten) | spalte.letzte | spalte.in-verwendung`, `413`, `415` ([ADR-0078](../ADRs/0078-spalten-einrichten-ein-weg-je-handlung-id-bleibt-dichte-position-entfernen-nur-ohne-plaetze-obergrenze-50-nur-administrator-mit-sitzung.md))
- ausgehend: `SpaltenRepository` (einzige Änderungsstelle von `dbo.Spalte` nach dem Anlegen eines Boards; Name, `Position` dicht 1…n in einer mengenorientierten Anweisung, `EntferntAm`), Register `Spaltenverweise` (Zählung je Tabelle mit Spaltenverweis; heute `dbo.Platz`)
- ausgehend: Sperre der Boardzeile `UPDLOCK, ROWLOCK` zuerst ([A00024](A00024-boards.md), Regel aus [ADR-0066](../ADRs/0066-board-duplizieren-struktur-ohne-aufgaben-und-rechte-eigener-kreis-eine-transaktion-unter-sperre-topic-boardkopie-schemawaechter-sehen-genuegt-nur-sitzung.md)); beim Entfernen danach die Spaltenzeile **`XLOCK, ROWLOCK, HOLDLOCK`** (nicht `UPDLOCK`: U verträgt die Lesesperre `HOLDLOCK` der Karten-Schreiber, das Entfernen würde nicht warten und eine Karte in der entfernten Spalte zurücklassen) und die Zählung der Plätze mit `READCOMMITTEDLOCK`; die Boardzeile wird nie geschrieben ([A00055](A00055-karte-bewegen.md), [X00007](Aspekte/X00007-transaktionen-und-nebenlaeufigkeit.md), [A00032](A00032-platzierung.md): `PlatzRepository.LiesAnlageortAsync` ist der Gegenpart)
- ausgehend: `Rechte.FindeSichtbaresAsync`, `Darf(…, Administrator)` ([A00015](A00015-rechte.md)); `Einzeiler.Pruefe` ([A00101](A00101-fremdtext.md)); `EreignisRepository` ([A00026](A00026-ereignisse.md)): Arten `spalte.angelegt`, `spalte.umbenannt`, `spalte.geordnet` (volle Folge der Ids alt und neu), `spalte.entfernt`; nach dem Commit `IEreignisverteiler.MeldenAsync` ([A00080](A00080-ereignisverteiler.md)), Rahmen mit Feld `spalte` ohne Namen ([A00081](A00081-ereignisstrom-endpunkt.md))
- Namensvergleich (Eindeutigkeit) in C#: NFC, getrimmt, `OrdinalIgnoreCase`, in der Sperre; nie Kollation der Datenbank
- Zeit über den Zeit-Provider

## Abhaengigkeiten

- [A00024 Boards](A00024-boards.md), [A00015 Rechte](A00015-rechte.md), [A00026 Ereignisse](A00026-ereignisse.md), [A00005 Datenzugriff](A00005-datenzugriff.md), [A00101 Fremdtext](A00101-fremdtext.md), [A00055 Karte bewegen](A00055-karte-bewegen.md) (Sperrfolge)

## Entscheidungen

- [ADR-0078: Spalten einrichten](../ADRs/0078-spalten-einrichten-ein-weg-je-handlung-id-bleibt-dichte-position-entfernen-nur-ohne-plaetze-obergrenze-50-nur-administrator-mit-sitzung.md) — Akzeptiert, 2026-12-11
- [ADR-0103: Spalteneinstellungen](../ADRs/0103-spalteneinstellungen-fuenf-spalten-der-spaltentabelle-ein-teilweg-je-spalte-fehlendes-feld-bleibt-null-setzt-zurueck-farbe-aus-der-palette-eigentuemer-human-gelesen-mit-dem-boardlesen-nur-administrator-mit-sitzung.md) — Akzeptiert, 2026-12-15

## Offene Fragen

- Fünf Fragen an den PO mit Empfehlung in ADR-0078 (Obergrenze 50, eindeutige Namen, archivierte Karten zählen mit, Hinweis beim Wechsel des Abschlusses, Namenslänge).
- Wettlaufprobe des Entfernens (ADR-0078 Entscheidung 5, revidiert 2026-12-11): am Bau als erster Test, beide Reihenfolgen, mit Mutant; Kommentar über `LiesAnlageortAsync` dabei berichtigen.
- Probe (a) in ADR-0078 Entscheidung 3: ob eine einzige `UPDATE`-Anweisung den Teilindex auf `Position` nicht verletzt; Ersatz zweistufig.
- Wer I0080/I0081 baut, trägt seinen Spaltenverweis im Register `Spaltenverweise` ein (Wächter erzwingt es); I0080: `dbo.BoardBerichtsbasis.ErledigtSpalteId`, Art `Einstellung` ([A00139](A00139-board-berichtsbasis.md), ADR-0085). I0076 braucht keinen Eintrag: die fünf Einstellungen einer Spalte sind Spalten von `dbo.Spalte`, kein Verweis ([A00158](A00158-spalteneinstellungen.md), ADR-0103 Entscheidung 7).
- Spalteneinstellungen (WIP-Grenze, Notiz, Farbe, Eigentümer, Datums-Trenner) sind ein eigener Baustein im selben Topic: [A00158](A00158-spalteneinstellungen.md).

## Notizen / Quellen

**Ist** (`main` 5d04a24f): Spalten entstehen nur mit dem Board (drei Standardspalten, Duplizieren); `Name`, `Position`, `EntferntAm`, Audit sind in `0003_boards.sql` angelegt, alle Leser filtern `EntferntAm IS NULL` und ordnen nach `Position`; die Abschlussspalte ist die mit der höchsten aktiven Position. **Soll**: keine Migration; jede Handlung eine Transaktion in der Folge Boardzeile sperren (404 wenn nicht sichtbar, gelöscht oder archiviert) → Stufe prüfen (403) → Körper → Spalte des Boards suchen (404) → Regeln in der Sperre (409) → schreiben → Ereignis → Commit → Weckruf. Letzter Schreiber gewinnt; gleiche Handlung (Name, Stelle) schreibt nichts.

Erster Test (Integration gegen SQL Server, Uhr und aufzeichnender Verteiler ersetzt): Board mit „Zu erledigen“, „Prüfung“, „Erledigt“, zwei Karten in „Prüfung“ und zwei Spaltenwechseln nach „Prüfung“; Administrator `mi` benennt „Prüfung“ in „Review“ um → 200, `Spalte.Id` gleich, Zeilen in `Spaltenwechsel`, `Platz` und früheren Ereignissen unverändert, ein Lesen der Wechsel über die Id nennt „Review“, genau eine Zeile `spalte.umbenannt` (alt „Prüfung“, neu „Review“), ein Weckruf nach dem Commit ohne Namen; `…/stelle` `{index: 0}` → „Review“ steht an erster Stelle, Positionen 1…3 dicht, eine Zeile `spalte.geordnet` mit beiden Folgen; `DELETE` der Spalte „Review“ → 409 `spalte.nicht-leer` mit `karten: 2`, nichts geschrieben; eine leere vierte Spalte `DELETE` → 204, `EntferntAm` gesetzt, Positionen dicht, Zeile bleibt; Bearbeiter → 403 `recht.fehlt`, Key von `mi` → 403 `anmeldung.sitzung-erforderlich`, fremdes Board → 404; gleichzeitiges Bewegen, Anlegen, Ausgliedern und „als neue Aufgabe“ in die zu entfernende Spalte, **in beiden Haken-Reihenfolgen** (Haken im Karten-Schreiber nach dem Lesen der Spalte; Haken im Entfernen nach der Zählung) → genau eine Handlung wird abgewiesen, 0 Plätze auf entfernten Spalten, 0 Verklemmungen; Mutant `XLOCK` → `UPDLOCK` macht die Probe rot. Ersetzte Provider: Uhr, Verteiler.

Betrieb: kein Start, keine Konfiguration. Fehlerpfad: Datenbankfehler → 500 mit Protokollzeile ([X00004](Aspekte/X00004-fehlerbehandlung.md)); jede Abweisung als `board.spalten-abgewiesen grund=… boardId=…` ohne Name, jede Handlung als `spalte.<art> boardId=… spalteId=…` ([X00001](Aspekte/X00001-logging-und-diagnose.md)); Sperrzeit der Boardzeile über der Schwelle der langen Transaktion mit Dauer.
