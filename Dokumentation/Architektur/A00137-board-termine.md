---
id: A00137
name: Termine des Boards
code: KanbanE.BL/Boards/Termine
ebene: Komponente
eltern: A00024
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Boardkopie/Boardteile.cs
  - Source/KanbanE.BL/Farben/Farbpalette.cs
  - Source/KanbanE.BL/Boards/Spalten/
verwandt:
  - A00015
  - A00026
  - A00113
  - A00127
  - A00130
  - A00138
domaene:
  - D00008
blackbox: "Board und Handlung rein, Zustand der Termine (Id, Name, Datum, Farbe, Linie, Stärke, Version) heraus; lesend für jeden, der das Board sieht, dieselbe Liste nach Datum."
---

# Termine des Boards

## Verantwortung

Der Baustein hält je Board die Termine (Name, Kalendertag, Farbe, Linie, Stärke), legt sie an, ändert und entfernt sie je Handlung und ist mit `Boardtermine.LiesAsync(boardId)` die eine Stelle, die sagt, welche Termine ein Board hat; er rechnet nichts (die Wahrscheinlichkeit, einen Termin zu halten, rechnet „Wie lange noch“, I0145).

## Schnittstellen

- eingehend (je Handlung ein Einstieg über dem `Boardeinstellungszugang`, [A00127](A00127-spalten-einrichten.md)): `TerminAnlegen`, `TerminAendern`, `TerminEntfernen` aus `POST /api/boards/{slug}/termine`, `PUT …/termine/{id}` (Stand im Körper) und `DELETE …/termine/{id}?version=n` (Stand in der Adresse, Pflicht; veraltet ⇒ 409 `termin.veraltet`, Befund Muss: kein Entfernen eines inzwischen geänderten Termins) ([A00003](A00003-host-und-api.md)); Ausgänge `Angelegt | Geaendert | Unveraendert | Entfernt | KeinRecht | BoardUnbekannt | OhneSitzung | TerminUnbekannt | WertUngueltig | Veraltet | NameVergeben | ZuViele`; nur Sitzung, nur Administrator oder Superadmin, 2 KiB; Fehler und Folge nach [ADR-0084](../ADRs/0084-termine-des-boards-tabelle-je-termin-mit-id-ein-weg-je-handlung-nur-administrator-mit-sitzung-eigener-lese-weg-farbe-aus-der-palette-obergrenze-20-version-gegen-verlorene-aenderung.md) Entscheidung 3
- eingehend (lesend): `Boardtermine.LiesAsync(boardId)` → Liste (`id`, `name`, `datum`, `farbe`, `linie`, `staerke`, `version`) nach Datum, dann Name, eine Anweisung; Host-Weg `GET /api/boards/{slug}/termine` für jeden, der das Board sieht (auch mit Key); später I0145 (Linien und Wahrscheinlichkeit)
- ausgehend: `dbo.BoardTermin` über [A00005](A00005-datenzugriff.md), Schreiber nur dieses Topic; Sperrfolge Boardzeile (`UPDLOCK, ROWLOCK`) → Terminzeile, Zählen der Obergrenze und Namensvergleich in der Sperre; Recht über `Rechte.Darf(…, Administrator)` ([A00015](A00015-rechte.md)); Ereignisse `board.termin-gesetzt|-geaendert|-entfernt` per Id ([A00026](A00026-ereignisse.md)) und Weckruf ([A00080](A00080-ereignisverteiler.md), Rahmen ohne Inhalt)
- ausgehend (Duplizieren, [A00113](A00113-board-duplizieren.md)): `TermineKopierenAsync` — eine `INSERT … SELECT`-Anweisung, neue Ids, Version 1
- rein: `Terminname` (Einzeiler nach [A00101](A00101-fremdtext.md), 1–100), `Termindatum` (strenges `yyyy-MM-dd`, 2000–2100), `Terminfarbe` (über `Farbpalette`), `Terminlinie`, `Terminstaerke`

## Abhaengigkeiten

- [A00024 Boards](A00024-boards.md), [A00015 Rechte](A00015-rechte.md), [A00026 Ereignisse](A00026-ereignisse.md), [A00101 Fremdtext](A00101-fremdtext.md), [A00113 Board duplizieren](A00113-board-duplizieren.md) (ruft den Kopierschritt, nie umgekehrt); kein Verweis auf Spalten, Klassen oder Anwendungen, also kein Eintrag in `Spaltenverweise`
- Ring-Vorsicht ([ADR-0054](../ADRs/0054-zyklenfreiheit-in-allen-topics-herkunft-im-lesen-als-eigener-lesewert-verweise-nur-ueber-typen-auf-oberster-ebene-vor-adr-0053.md)): zeigt R6 einen Ring über den Zugang, wird er am Host eingespeist

## Entscheidungen

- [ADR-0084: Termine des Boards](../ADRs/0084-termine-des-boards-tabelle-je-termin-mit-id-ein-weg-je-handlung-nur-administrator-mit-sitzung-eigener-lese-weg-farbe-aus-der-palette-obergrenze-20-version-gegen-verlorene-aenderung.md) — Akzeptiert, 2026-12-12

## Offene Fragen

- Drei Fragen an den PO mit Empfehlung in ADR-0084: Obergrenze 20 je Board, Farbe nur aus der Palette, Termine in der Vergangenheit erlaubt.
- Erster Test am Bau: 19 Termine, zwei gleichzeitige Anlegeversuche → genau einer gewinnt; zwei Sitzungen ändern denselben Termin → genau eine gewinnt, die andere 409 `termin.veraltet`; 0 Verklemmungen; Mutant: Zählen ohne Boardsperre.

## Notizen / Quellen

**Ist** (`main`): keine Termine; `Farbpalette`, `Fremdtext.Einzeiler`, `Boardteile` und der Zugang der Spalten bestehen; „Wie lange noch“ ist nicht gebaut (I0143 rot). **Soll**: Migration mit einer Tabelle, kein Rückfüllen. **Erster Test** (Integration gegen SQL Server): `mi` (Administrator) legt „Release“ (`2026-12-15`, `red`, `gestrichelt`, `dick`) an → `201`, `GET …/termine` liefert genau diesen mit `version: 1`, eine Zeile `board.termin-gesetzt` mit Id, ein Weckruf; `PUT` mit `version: 1` und anderem Datum → `200`, `version: 2`; erneut `PUT` mit `version: 1` → `409 termin.veraltet`; zweites „release“ → `409 termin.name-vergeben`; 21. Termin → `409 termin.zu-viele`; `farbe: "#ff0000"` → `400 termin.farbe-ungueltig`; `datum: "2026-12-15T10:00"` → `400 termin.datum-ungueltig`; Bearbeiter → `403 recht.fehlt`, Key → `403 anmeldung.sitzung-erforderlich`, Key liest `200`, nicht sichtbar → `404`; Id eines Termins vom Board B auf Board A → `404 termin.nicht-gefunden`; Kopie von „Entwicklung“ trägt beide Termine mit eigenen Ids. Mutanten: Kopie ohne Termine, Id ohne `BoardId` gesucht, `.AuchMitKey()` am Schreibweg, Version nicht geprüft, Zählen ohne Sperre, Farbe frei ins `style`. **Betrieb**: kein Start, keine Konfiguration; Fehlerpfad sind die Codes und Protokollzeilen `board.termin` ohne Name ([X00001](Aspekte/X00001-logging-und-diagnose.md)). **Prüfpunkte für den security-reviewer**: neuer Schreibweg mit Recht (Angriffsmatrix: Key schreibt, Key liest, Eingeladener, Bearbeiter, nicht sichtbares, archiviertes, gelöschtes Board, Id in Pfad-Randformen und fremde Id, Superadmin fremdes Board, Name mit Markup und Steuerzeichen, Datum und Farbe in Randformen, 20/21 Termine im Wettlauf, zwei Sitzungen auf einem Termin, Wettlauf Ändern gegen Duplizieren).
