---
id: A00079
name: Board-Info
code: KanbanE.BL/Boards/Info
ebene: Komponente
eltern: A00024
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Boards/Info/
verwandt:
  - A00015
  - A00026
  - A00029
  - A00082
domaene: []
---

# Board-Info

## Verantwortung

Der Baustein besitzt den einen überschreibbaren Markdown-Text eines Boards samt Version, letztem Bearbeiter, Zeitpunkt.

## Schnittstellen

- eingehend: `BoardInfoLesen.Ausfuehren(benutzer, slug)` → `Gelesen | NichtGefunden` aus `GET /api/boards/{slug}/info`; ohne Zeile antwortet er `{text: "", version: 0, geaendertAm: null, geaendertVon: null}`
- eingehend: `BoardInfoSetzen.Ausfuehren(benutzer, slug, roh)` → `Gesetzt | Unveraendert | UngueltigeForm | NichtSichtbar | OhneBearbeitungsrecht | ZuSchnell | Veraltet` aus `PUT /api/boards/{slug}/info` `{text, version?}`; eine Transaktion mit `UPDATE … WHERE Version = @v` oder `INSERT` bei erster Zeile
- ausgehend: `dbo.BoardInfo (BoardId, Text, Version, GeaendertAm, GeaendertVonBenutzerId, GeaendertVonPersonId)` über [A00005 Datenzugriff](A00005-datenzugriff.md) (eigenes Repository im Topic); Zeit über den Zeit-Provider
- ausgehend: `Rechte.FindeSichtbaresAsync` und `Darf` (Lesen ab `eingeladen`, Setzen ab `bearbeiten`) an [A00015 Rechte](A00015-rechte.md)
- ausgehend: nach dem Commit `IEreignisverteiler.MeldenAsync` mit Art `info.geaendert` ohne Inhalt an [A00080 Ereignisverteiler](A00080-ereignisverteiler.md); **keine** Zeile in einer Historientabelle

## Abhaengigkeiten

- [A00024 Boards](A00024-boards.md)
- [A00015 Rechte](A00015-rechte.md)
- [A00026 Ereignisse](A00026-ereignisse.md) (Schnittstelle des Verteilers, `dbo.EreignisNr`)
- [A00005 Datenzugriff](A00005-datenzugriff.md)
- [A00021 Benutzer](A00021-benutzer.md) (Schlüssel und Person des angemeldeten Benutzers)

## Entscheidungen

- [ADR-0030: Info-Bereich am Board](../ADRs/0030-info-bereich-am-board-text-je-board-eigener-markdown-renderer-live-ueber-den-gemeinsamen-ereignisstrom-und-lage-je-betrachter.md) — Akzeptiert, 2026-11-30

## Offene Fragen

- Darf ein Agent den Text setzen (Empfehlung ja, kein Board-Einstellungs-Recht) und reicht `bearbeiten` (Empfehlung ja)? Entscheidet der product-owner (ADR-0030, Offene Fragen 2 und 3).
- Soll ein unveränderter Text den Zeitstempel behalten (Empfehlung ja)? Entscheidet der product-owner (Offene Frage 4).

## Notizen / Quellen

Eine Zeile je Board, erst nach dem ersten Setzen; `Text` höchstens 10 000 Unicode-Codepunkte (`CHECK (DATALENGTH(Text) <= 40000)`), `\r\n` zu `\n`, kein U+0000, keine unpaarigen Ersatzzeichen; leerer Text ist erlaubt, nicht getrimmt. Körper des Wegs höchstens 128 KiB (`413 anfrage.zu-gross`), je Weg übergeben, nicht im Helfer `Jsonanfrage` angehoben. Schreibabstand: höchstens ein Setzen je Sekunde und Board (`503 info.zu-schnell`, `Retry-After: 1`), der Takt (`Infoschreibtakt`, Speicher, `TimeProvider`) prüft und reserviert atomar. Gleicher Text wie gespeichert: `200`, keine Version, kein Ereignis. Der Text ist keine Board-Einstellung und fällt nicht unter „Agent ändert Einstellungen nie“.

Erster Test (Integration gegen SQL Server, Uhr als Eingabe): ohne Zeile `GET` → Version 0; `mi` (bearbeiten) setzt `# Limits` → 200, Version 1, Bearbeiter `mi`, Zeitpunkt der Uhr; ein zweites Setzen mit `version: 1` → Version 2; ein weiteres mit `version: 1` → `Veraltet`, Text unverändert; Eingeladener → `OhneBearbeitungsrecht`; Board ohne Recht → `NichtSichtbar` (kein Eintrag im Takt); aufzeichnender Verteiler sieht die Zeile beim Aufruf und zählt je geändertem Text genau einen Aufruf; die drei Historientabellen haben dieselbe Zeilenzahl wie vorher. Ersetzte Provider: Uhr, Verteiler.

Betrieb: keine Konfiguration (Grenzen als benannte Konstanten, I0047 macht Einstellungen daraus); Fehlerpfad `500` mit Protokollzeile `board.info-abgewiesen` ohne Text, die Oberfläche behält den Entwurf. Protokoll nur mit Länge, Version, Board-Id, Benutzer-Id, nie mit dem Text.
