---
id: A00141
name: Fever-Einstellungen des Boards
code: KanbanE.BL/Boards/Fever
ebene: Komponente
eltern: A00024
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Boardkopie/Boardteile.cs
  - Source/KanbanE.BL/Boards/Spalten/Spaltenverweise.cs
  - Dokumentation/Auftrag/kanbanE-auftrag.md
verwandt:
  - A00015
  - A00026
  - A00113
  - A00127
  - A00139
  - A00140
domaene: []
blackbox: "Board und Teilhandlung rein, Zustand (Puffer, Perzentil, Wochentage, Zonen, Auflösung, Zieltermin, welche Felder der Vorgabe folgen) heraus; lesend für jeden, der das Board sieht, dieselben Werte für Chart, Portfolio und Einrichtung."
---

# Fever-Einstellungen des Boards

## Verantwortung

Der Baustein hält je Board die sieben Werte, mit denen das Projekt-Fever-Chart (I0146) seine Punkte darstellt (Puffer, Perzentil, Wochentage, Zonen Gelb und Rot, Auflösung, Zieltermin), setzt sie je Teilhandlung und ist mit `Boardfever.LiesAsync(boardId)` die eine Stelle, die jedem Leser sagt, was gilt; er rechnet nichts (Pufferverbrauch, Zonen, Punkte rechnet I0146) und kennt weder Zielspalte noch Beginn: beides liefert [A00139](A00139-board-berichtsbasis.md) („Erledigt heißt“, „Rechnen ab“).

## Schnittstellen

- eingehend (eine Handlung, über dem `Boardeinstellungszugang`, [A00127](A00127-spalten-einrichten.md)): `FeverSetzen` aus `PATCH /api/boards/{slug}/fever` mit Teilkörper `{puffer, perzentil, wochentage, gelb: {von, bis}, rot: {von, bis}, aufloesung: tag|woche|monat, zieltermin: yyyy-MM-dd}`, mindestens ein Feld, fehlendes Feld bleibt, `null` setzt zurück ([A00003](A00003-host-und-api.md)); Ausgänge `Gesetzt | Unveraendert | KeinRecht | BoardUnbekannt | OhneSitzung | WertUngueltig`; nur Sitzung, nur Administrator oder Superadmin, 1 KiB; Fehler und Folge nach [ADR-0086](../ADRs/0086-fever-einstellungen-eine-zeile-je-board-in-eigener-tabelle-ein-teilweg-je-board-fehlendes-feld-bleibt-null-ist-vorgabe-zieltermin-als-eigenes-datum-keine-eigene-zielspalte-keine-abbildung-bei-der-kopie.md) Entscheidung 5
- eingehend (lesend): `Boardfever.LiesAsync(boardId)` → Werte mit aufgelösten Vorgaben und Liste `Vorgabe`, eine Anweisung (`LEFT JOIN`); Host-Weg `GET /api/boards/{slug}/fever` für jeden, der das Board sieht (auch mit Key)
- ausgehend: `dbo.BoardFever` über [A00005](A00005-datenzugriff.md), Schreiber nur dieses Topic; Sperrfolge Boardzeile (`UPDLOCK, ROWLOCK`, im Zugang) → Zeile `BoardFever` (lesen mit `UPDLOCK`, mischen, prüfen, `INSERT`/`UPDATE`); die Boardzeile wird nie geschrieben; **kein** Eintrag im Register `Spaltenverweise`, kein Verweis auf eine Id; Recht über `Rechte.Darf(…, Administrator)` ([A00015](A00015-rechte.md)); Ereignis `board.fever-gesetzt` (nur geänderte Felder, Alt und Neu) ([A00026](A00026-ereignisse.md)) und Weckruf `board.fever-geaendert` ([A00080](A00080-ereignisverteiler.md), Rahmen ohne Inhalt)
- ausgehend (Duplizieren, [A00113](A00113-board-duplizieren.md)): `FeverKopierenAsync` — eine `INSERT … SELECT`-Anweisung, ohne Abbildung
- rein: `Feverpuffer` (1…3650), `Feverperzentil` (50/70/85/95), `Feverwochentage` (5/7), `Feverzone` (von/bis 0…1000), `Feveraufloesung` (1/7/30), `Fevertermin` (der eine strenge Datumsparser des Hauses, 2000–2100); Vorgaben in `Feverstandard` (Perzentil 95, Wochentage 5, Gelb 10→70, Rot 30→100, Auflösung Tag)

## Abhaengigkeiten

- [A00024 Boards](A00024-boards.md), [A00015 Rechte](A00015-rechte.md), [A00026 Ereignisse](A00026-ereignisse.md), [A00127 Spalten einrichten](A00127-spalten-einrichten.md) (nur der Zugang), [A00113 Board duplizieren](A00113-board-duplizieren.md) (ruft den Kopierschritt, nie umgekehrt)
- Leser, nicht Abhängigkeit: I0146 Chart und Portfolio lesen `Boardfever.LiesAsync` und `Boardberichtsbasis.LiesAsync` ([A00139](A00139-board-berichtsbasis.md)); Fever kennt `Berichtsbasis` nicht (kein Ring, [ADR-0054](../ADRs/0054-zyklenfreiheit-in-allen-topics-herkunft-im-lesen-als-eigener-lesewert-verweise-nur-ueber-typen-auf-oberster-ebene-vor-adr-0053.md))

## Entscheidungen

- [ADR-0086: Fever-Einstellungen](../ADRs/0086-fever-einstellungen-eine-zeile-je-board-in-eigener-tabelle-ein-teilweg-je-board-fehlendes-feld-bleibt-null-ist-vorgabe-zieltermin-als-eigenes-datum-keine-eigene-zielspalte-keine-abbildung-bei-der-kopie.md) — Akzeptiert, 2026-12-12

## Oberfläche

Abschnitt „Fever-Chart“ im Reiter „Berichte“ ([A00140](A00140-berichte-reiter-der-oberflaeche.md), Entscheidung 8 des ADR): sechs Felder, ein „Speichern“ sendet nur die geänderten, „Zurücksetzen“ je Feld sendet `null`, Zustand aus der Antwort, Weckruf `board.fever-geaendert` lädt nach; Artboard-Erweiterung (gestalter, Freigabe product-owner) vor dem Bau.

## Offene Fragen

- Frage 1 an den PO mit Empfehlung (ADR-0086): Zieltermin als eigenes Datum (Empfehlung) oder als Verweis auf einen Termin ([A00137](A00137-board-termine.md)); die Alternative bindet I0081 an I0079.
- Gespeicherte Fever-Punkte nach einer Änderung: hier nicht nötig, wenn I0146 das Ende je Perzentil und Woche hält (Empfehlung, Entscheidung 4 (c)); entscheidet I0146.
- Erster Test am Bau: zwei gleichzeitige Teilsetzungen verschiedener Felder in beiden Haken-Reihenfolgen, 50 Läufe, kein Feld verloren, 0 Verklemmungen.

## Notizen / Quellen

**Ist** (`main`): keine Tabelle, kein Weg, kein Chart (I0146 rot). **Soll**: Migration mit einer Tabelle, kein Rückfüllen. **Erster Test** (Integration gegen SQL Server): Board „Entwicklung“, Administratorin `mi`, Bearbeiter `tk`, Eingeladener `jb`; `GET …/fever` liefert Vorgaben (`perzentil` 95, `wochentage` 5, Gelb 10→70, Rot 30→100, `aufloesung` `tag`, `puffer` und `zieltermin` leer, `vorgabe` nennt die fünf Felder mit Vorgabe); `mi` `PATCH {puffer: 14, perzentil: 85, gelb: {von: 10, bis: 60}, zieltermin: "2026-12-31"}` → 200 mit dem ganzen Stand, `GET` für `mi`, `tk`, `jb` und mit dem Key von `mi` gleich; `PATCH {perzentil: 70}` lässt Puffer stehen; `PATCH {puffer: null}` → leer; `PATCH {}` → 400 `anfrage.ungueltig`; `gelb: {von: 40, bis: 90}` bei Rot 30→100 → 400 `fever.zonen-ungueltig`; gleicher Stand erneut → 200 ohne Ereigniszeile und Weckruf; genau eine Zeile `board.fever-gesetzt` je wirksamer Handlung mit Alt und Neu; zwei Handlungen `{puffer: 7}` und `{perzentil: 70}` gleichzeitig → beide Werte da, `{puffer: 7}` und `{puffer: 9}` → einer von beiden, `GET` gleich der später bestätigten Antwort; Datum `2026-12-31T10:00`, `1.0`, `"95"`, Puffer 0 und 3651, Zone 1001 → je 400 mit eigenem Code; `tk` → 403 `recht.fehlt`, Key → 403 `anmeldung.sitzung-erforderlich`, Key liest 200, nicht sichtbar → 404; Körper über 1 KiB (Content-Length und chunked) → 413, nichts geschrieben; Kopie von „Entwicklung“ trägt alle Werte, Vorlage ohne Zeile → Kopie ohne. Mutanten: Mischen ohne Boardsperre, fehlendes Feld wie `null`, `.AuchMitKey()` am `PATCH`, Kopie ohne Zeile im Fixture, Zonenprüfung nur am Körper statt am gemischten Stand. **Betrieb**: kein Start, keine Konfiguration; Fehlerpfad sind die Codes und Protokollzeilen `board.fever` mit Feldnamen ohne Werte ([X00001](Aspekte/X00001-logging-und-diagnose.md)). **Prüfpunkte für den security-reviewer**: neuer Schreibweg mit Recht und Teilkörper (Key schreibt, Key liest, Eingeladener, Bearbeiter, nicht sichtbares, archiviertes, gelöschtes Board, Superadmin fremdes Board; Randformen `0`, `-1`, `2147483648`, `1.0`, Text, `null` in jedem Feld, doppelte Schlüssel, unbekannte Felder, leeres Objekt, verschachtelte Zonen mit fehlendem Feld; Datum mit Zeitanteil; Körper über 1 KiB; Wettlauf zweier Teilsetzungen).
