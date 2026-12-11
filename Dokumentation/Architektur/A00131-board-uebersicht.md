---
id: A00131
name: Board-Übersicht
code: KanbanE.BL/Boards/Uebersicht
ebene: Komponente
eltern: A00024
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Boards/Uebersicht/
  - Source/KanbanE.Web/Boards/Uebersichtsendpunkt.cs
verwandt:
  - A00015
  - A00028
  - A00029
  - A00053
  - A00116
  - A00109
  - A00132
domaene: []
---

# Board-Übersicht

## Verantwortung

Die Komponente liefert einem angemeldeten Benutzer seine Boards als Verwaltungsliste — eine Zeile je Board mit eigener Rolle, Kartenzahl, Nummernkreiskennung und eigener letzter Nutzung — getrennt nach aktiv und archiviert, seitenweise, sortiert und durchsuchbar; sie schreibt nichts.

## Schnittstellen

- eingehend: `BoardUebersichtLesen.AusfuehrenAsync(benutzer, zustand, sortierung, seite, proSeite, suchtext, ct)` → `Gefunden(zeilen, weiter, archivierte) | FalscheLeseform` aus `GET /api/board-uebersicht` ([A00003](A00003-host-und-api.md)); **nur Sitzung** (kein `.AuchMitKey()`, Key → 403 `anmeldung.sitzung-erforderlich`); Parameter `zustand` (`aktiv` Standard | `archiviert`), `sortierung` (`zuletzt` Standard | `titel`), `q`, `seite`, `proSeite` (Standard 25, höchstens 50); Prüfung über `Leseformpruefung` ([A00028](A00028-board-ansehen.md), [ADR-0053](../ADRs/0053-leseform-der-abfrageparameter-neutrales-topic-abfragen-suchtext-nach-der-einzeilerregel-ziffernspanne-ohne-fuehrende-null-zyklenprobe-transitiv.md)), neuer Grund `lesen.zustand-ungueltig`
- Antwort: `{ boards: [{ slug, titel, rolle, ueberSuperadmin, karten, kennung, zuletztBenutztAm, archiviertAm?, archiviertVon?: {kuerzel, name} }], weiter, archivierte }`; `rolle` = `eingeladen | bearbeiten | administrator`; keine Gesamtzahl
- ausgehend: Lese-Repository im Topic `Boards` ([A00005](A00005-datenzugriff.md)): Quellen `Sichtbarkeitsfilter.QuelleMitBoardrecht`/`QuelleFuerSuperadmin` (aktiv) und `QuelleArchivierteVerwaltbar` (archiviert) ([A00015](A00015-rechte.md)), `BoardNutzung` ([A00029](A00029-boardnutzung.md)), `Platz` (Zählung), `Nummernkreis` ([A00109](A00109-boarduebergreifende-nummernkreise.md)); Zählung erst nach dem Fenster (`CROSS APPLY` nur für die Zeilen der Seite); Suchprädikat und Reihenfolge der Treffer aus [A00053](A00053-boardsuche.md) geteilt

## Abhaengigkeiten

- [A00024 Boards](A00024-boards.md), [A00015 Rechte](A00015-rechte.md), [A00029 Boardnutzung](A00029-boardnutzung.md), [A00053 Boardsuche](A00053-boardsuche.md), [A00116 Board archivieren](A00116-board-archivieren.md) (Zähler der Archivierten, Zustand), [A00109 Nummernkreise](A00109-boarduebergreifende-nummernkreise.md) (Kennung)

## Entscheidungen

- [ADR-0081: Boardübersicht](../ADRs/0081-board-uebersicht-eigener-dialog-d0020-unter-boards-eigener-lese-weg-board-uebersicht-nur-mit-sitzung-eine-zeile-je-board-mit-eigener-rolle-karten-und-letzter-nutzung-aktionen-ueber-die-bestehenden-wege-archivseite-wird-zum-reiter.md) — Akzeptiert, 2026-12-11 (Entscheidungen 2, 4)

## Offene Fragen

- Messprobe vor der Oberfläche: p95 < 300 ms für 1000 Boards (Seite 25), 10 000 Boards (Titel, Seite 50) und 50 Boards mit je 5 Boards zu 10 000 Karten; reißt die dritte, `proSeite` auf 25 senken.
- Angriffsmatrix (neuer Weg): Auskunft über Unsichtbares, Suche, Archivrecht, Key, Parametergrenzen, Antwortgröße, Zeitkanal der Zählung.
- Sechs PO-Fragen mit Empfehlung in ADR-0081.

## Notizen / Quellen

Superadmin: Quelle alle aktiven bzw. alle archivierten; `ueberSuperadmin` = kein eigenes `BoardRecht`. Eigene Nutzung nie die anderer. Kennung nur als Text, nie Mitglieder des Kreises. Protokollzeile `boards.uebersicht benutzerId zustand seite proSeite zeilen suche_laenge`, nie Titel.

Erster Test (Integration gegen SQL Server, 1000 Boards, `mi` sieht 40 und verwaltet 3, `tk` ist nur Bearbeiter, Superadmin ohne Recht): `mi` Standardabfrage → nur die 40 in der Reihenfolge zuletzt benutzt, dann Titel, je Zeile Rolle, `karten` wie `COUNT(*)` auf `Platz`, Kennung; `q` mit jedem Titel und Slug der 960 anderen → leer, Byte für Byte gleich einer Suche ohne Treffer; `zustand=archiviert` für `tk` → leer, für `mi` die archivierten der 3; Superadmin → alle, `ueberSuperadmin` wahr ohne eigenes Recht; `proSeite=51` → 400; Key → 403. Ersetzte Provider: keine (Uhr nur für `zuletztBenutztAm`, über den Zeit-Provider im Test gesetzt); Sichtbarkeit über die echte Rechtetabelle.

Betrieb: kein Start, keine Konfiguration; Fehlerpfad Datenbankfehler → 500 mit Protokollzeile ([X00004](Aspekte/X00004-fehlerbehandlung.md)).
