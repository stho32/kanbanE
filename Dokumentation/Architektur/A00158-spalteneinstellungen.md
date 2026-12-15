---
id: A00158
name: Spalteneinstellungen
code: KanbanE.BL/Boards/Spalten (SpalteEinstellen, Spalteneinstellung)
ebene: Komponente
eltern: A00024
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Migrationen/0003_boards.sql
  - Source/KanbanE.BL/Boards/Spalten/SpaltenRepository.cs
  - Source/KanbanE.BL/Boards/Spalten/Spaltenzugang.cs
  - Source/KanbanE.BL/Boards/Ansicht/BoardleseRepository.cs
  - Source/KanbanE.BL/Boardkopie/Boardteile.cs
  - Source/KanbanE.Web/Boards/Spaltenendpunkt.cs
  - Source/KanbanE.Web/Boards/Boardsichtantwort.cs
verwandt:
  - A00015
  - A00026
  - A00028
  - A00030
  - A00080
  - A00087
  - A00088
  - A00124
  - A00127
  - A00128
  - A00143
  - A00144
domaene:
  - D00003
  - D00018
---

# Spalteneinstellungen

## Verantwortung

Der Baustein setzt die fünf Einstellungen einer Spalte (WIP-Grenze, Notiz, Hintergrundfarbe, Eigentümer, Datums-Trenner) in einer Handlung unter der Sperre der Boardzeile.

## Schnittstellen

- eingehend: Integration `SpalteEinstellen` im Topic `Boards/Spalten` über dem vorhandenen `Spaltenzugang` (Sitzung, Sichtbarkeit, Recht, Sperre der Boardzeile) → `Eingestellt | Unveraendert | WipAbgewiesen | NotizAbgewiesen | FarbeAbgewiesen | EigentuemerAbgewiesen | DatumstrennerAbgewiesen | SpalteUnbekannt | KeinRecht | SitzungErforderlich | BoardUnbekannt`; Weg `PATCH /api/boards/{slug}/spalten/{id}/einstellungen`, Wirkung `BoardAdministrator`, nur Administrator oder Superadmin, mit Sitzung oder mit Key als eigene Person (ADR-0101, ADR-0103 Entscheidung 4; der Agent nie), Körper höchstens 4096 Byte; Teilkörper `{wipGrenze?, notiz?, farbe?, eigentuemer?, datumstrenner?}`, mindestens ein Feld, fehlendes Feld bleibt, `null` setzt zurück (nicht `datumstrenner`: nur `true | false`); Antwort 200 `{id, einstellungen}` mit dem ganzen Stand nach der Handlung; Fehler `400 anfrage.ungueltig | spalte.ungueltig | spalte.wip-ungueltig | spalte.notiz-leer | spalte.notiz-zu-lang | spalte.notiz-ungueltig | spalte.farbe-ungueltig | spalte.eigentuemer-ungueltig | spalte.datumstrenner-ungueltig`, `401`, `403 anmeldung.sitzung-erforderlich | recht.fehlt`, `404 board.nicht-gefunden | spalte.nicht-gefunden`, `413`, `415`; kein `409`
- lesend (jeder, der das Board sieht, auch Key und Eingeladene): `GET /api/boards/{slug}` trägt je Spalte `einstellungen: {wipGrenze, notiz, farbe, eigentuemer, datumstrenner}` (immer vorhanden, Vorgabe `null, null, null, null, false`) aus derselben einen Abfrage wie Name und Zahl; die Regeln der Agenten (I0044, I0045) lesen dieselben Spaltenwerte in ihrer ohnehin gesperrten Lesung der Spaltenzeile, nie in einer zweiten Abfrage
- ausgehend: `SpaltenRepository` (einzige Änderungsstelle von `dbo.Spalte` nach dem Anlegen; neu: Lesen der Spaltenzeile mit `UPDLOCK, ROWLOCK` und ein `UPDATE`, das nur die gesendeten Spalten setzt); fünf neue Spalten der Tabelle `dbo.Spalte` (`WipGrenze`, `Notiz`, `Farbe`, `Eigentuemer`, `Datumstrenner`), ohne neue Tabelle und ohne Eintrag im Register `Spaltenverweise`
- ausgehend: `Einzeiler.Pruefe` ([A00101](A00101-fremdtext.md)) für die Notiz, `Farbpalette` ([A00087](A00087-signale.md), [A00088](A00088-klassen-vorgabe.md)) für die Farbe; `EreignisRepository` ([A00026](A00026-ereignisse.md)): Art `spalte.eingestellt` mit den geänderten Feldern (Notiz nur als Marke, nie im Wortlaut); nach dem Commit `IEreignisverteiler.MeldenAsync` ([A00080](A00080-ereignisverteiler.md)), Rahmen mit Feld `spalte` ohne Inhalt
- ausgehend: Kopie des Boards ([A00024](A00024-boards.md), ADR-0066): `Boardteile` führt die fünf Spalten als „kopiert“, der Kopierschritt der Spalten (`KopiereAktiveSpalten`) nimmt sie mit
- Zeit über den Zeit-Provider

## Abhaengigkeiten

- [A00127 Spalten einrichten](A00127-spalten-einrichten.md) (Zugang, Sperrfolge, Wege), [A00024 Boards](A00024-boards.md), [A00015 Rechte](A00015-rechte.md), [A00026 Ereignisse](A00026-ereignisse.md), [A00028 Board ansehen](A00028-board-ansehen.md), [A00101 Fremdtext](A00101-fremdtext.md); Oberfläche [A00128 Spalten-Seite](A00128-spalten-seite-der-oberflaeche.md) (Felder je Spalte) und [A00030 Board-Sicht](A00030-board-sicht-der-oberflaeche.md) (Anzeige, Interaction I0059)

## Entscheidungen

- [ADR-0103: Spalteneinstellungen](../ADRs/0103-spalteneinstellungen-fuenf-spalten-der-spaltentabelle-ein-teilweg-je-spalte-fehlendes-feld-bleibt-null-setzt-zurueck-farbe-aus-der-palette-eigentuemer-human-gelesen-mit-dem-boardlesen-nur-administrator-mit-sitzung.md) — Akzeptiert, 2026-12-15

## Offene Fragen

- Fünf Fragen an den PO mit Empfehlung in ADR-0103 (Entfall der Zeile „in Verwendung“ der WBS, Lesart „das Board zeigt sie“, Notiz 200 Codepunkte, WIP 1 bis 9999, Öffnung für den Key als eigene Person); keine hält den Bau auf.
- Artboard D0008 „Einrichten · Spalten“ trägt noch keine Felder für die Einstellungen (Zustände siehe ADR-0103, Entscheidung 8); Zeichenauftrag an den gestalter vor dem Bau der Oberfläche.
- Quelle des Datums je Karte für den Datums-Trenner (Ankunft in der Spalte aus `dbo.Spaltenwechsel`) und die Naht beim Nachladen entscheidet I0059; Vorgabe in ADR-0103 Entscheidung 9.

## Notizen / Quellen

**Ist** (`main` 77e730e6): `dbo.Spalte` trägt `Id`, `BoardId`, `Name`, `Position`, Audit und `EntferntAm`; der Kopf der Spalte zeigt Name und Zahl, die Seite „Einrichten · Spalten“ (`board-spalten.js`) benennt um, ordnet und entfernt; das Token `--kd-spalte-anteil` steht in `kd-tokens.css` ohne Nutzung. **Soll**: fünf nullbare Spalten, ein Weg, eine Lesestelle, ein Ereignis; Anzeige im Board ist I0059.

Erster Test (Integration gegen SQL Server, Uhr und aufzeichnender Verteiler ersetzt): Board „Entwicklung“ mit „In Arbeit“ und drei Karten, Administratorin `mi` mit Sitzung sendet `PATCH …/spalten/{In Arbeit}/einstellungen` mit `{"wipGrenze":3,"notiz":"nur Fertiges","farbe":"green","eigentuemer":"human","datumstrenner":true}` → 200 mit genau diesen Werten, `GET /api/boards/entwicklung` nennt sie an „In Arbeit“ und die Vorgabe an den anderen Spalten, genau eine Zeile `spalte.eingestellt` (ohne Notiztext), ein Weckruf nach dem Commit; ein zweites `PATCH` `{"notiz":null}` lässt die übrigen vier Werte stehen; dasselbe `PATCH` noch einmal schreibt nichts (keine Ereigniszeile, `GeaendertAm` gleich); WIP 0 und 10000 → 400 `spalte.wip-ungueltig`, 1 und 9999 gelingen; Bearbeiter `tk` → 403 `recht.fehlt`, Key von `mi` → 200 und das Ereignis nennt `mi` (ADR-0101), der Agent (Kopf `X-KanbanE-Wer`) → 403 `agent.einstellung-gesperrt` (ADR-0101); Kopie von „Entwicklung“ trägt die fünf Werte; eine Spalte mit Einstellungen und ohne Karten lässt sich entfernen (204).

Betrieb: kein Start, keine Konfiguration. Migration: nur `ALTER TABLE dbo.Spalte ADD …` (nullbar bzw. `DEFAULT 0`), kein Rückfüllen, rückwärts verträglich für einen Release-Schritt (eine ältere Version legt Spalten ohne die neuen Felder an). Fehlerpfad: Datenbankfehler → 500 mit Protokollzeile ([X00004](Aspekte/X00004-fehlerbehandlung.md)); jede Abweisung als `board.spalten-abgewiesen grund=… boardId=…`, jede Handlung als `spalte.eingestellt boardId=… spalteId=… benutzerId=… felder=wipGrenze,farbe` mit Feldnamen, nie mit Werten ([X00001](Aspekte/X00001-logging-und-diagnose.md)).
