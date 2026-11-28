---
id: A00029
name: Boardnutzung
code: KanbanE.BL/Boards/Nutzung
ebene: Komponente
eltern: A00004
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Boards/Nutzung/
verwandt:
  - A00024
  - A00028
domaene: []
---

# Boardnutzung

## Verantwortung

Die Komponente merkt je Benutzer, welche Boards er wann zuletzt benutzt hat; sie ist Bedienzustand, kein Fachereignis, und die Tabelle `BoardNutzung` schreibt kein anderer Baustein.

## Schnittstellen

- eingehend: `BoardAlsBenutztMerken.Ausfuehren(benutzer, slug)` → `Gemerkt | NichtGefunden` aus `POST /api/boards/{slug}/benutzt` (204, ohne Körper); eine Transaktion mit Upsert unter `UPDLOCK, SERIALIZABLE`; nur für die Sitzung eines Benutzers, ein Key bekommt 403 (Prüfpunkt in I0028)
- ausgehend: `dbo.BoardNutzung (BenutzerId, BoardId, ZuletztAm)` über [A00005 Datenzugriff](A00005-datenzugriff.md); Zeit über den Zeit-Provider
- ausgehend: Lesen für [A00028](A00028-board-ansehen.md) (Sortierung `zuletzt`) und später den Umschalter (I0051)

## Abhaengigkeiten

- [A00024 Boards](A00024-boards.md)
- [A00015 Rechte](A00015-rechte.md) (Sichtbarkeit vor dem Schreiben)
- [A00021 Benutzer](A00021-benutzer.md) (Schlüssel des angemeldeten Benutzers)

## Entscheidungen

- [ADR-0015: Board ansehen — Lese-API mit Kartenseiten, zuletzt benutztes Board, Adresse](../ADRs/0015-board-ansehen-lese-api-zuletzt-benutztes-board-und-adresse.md) — Akzeptiert, 2026-11-28

## Offene Fragen

- Keine; später kommen Anzeige-Vorlieben je Benutzer (F20) dazu — Ort und Form entscheidet die Karte, die sie baut; sie nutzen dieselbe Ausnahme „Bedienzustand ohne Ereignis“.

## Notizen / Quellen

Eine Zeile je Benutzer und Board, Index `(BenutzerId, ZuletztAm DESC) INCLUDE (BoardId)`. Kein Eintrag in `BoardEreignis` und kein Strom-Ereignis; ein zweites Fenster desselben Benutzers sieht die neue Reihenfolge beim Öffnen des Umschalters.

Erster Test (Integration gegen SQL Server): `mi` merkt A, dann B → die Sammlung nennt B zuerst; 20 parallele Aufrufe für dieselbe Zeile → eine Zeile, 20 × `Gemerkt`; ein Board ohne Recht → `NichtGefunden`, keine Zeile. Ersetzte Provider: Uhr (feste Zeiten für die Reihenfolge).

Betrieb: kein Start, keine Konfiguration; Fehlerpfad `500` mit Protokollzeile, die Oberfläche ignoriert den Fehler und zeigt weiter das Board.
