---
id: A00139
name: Berichtsbasis des Boards
code: KanbanE.BL/Boards/Berichtsbasis
ebene: Komponente
eltern: A00024
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Boardkopie/Boardteile.cs
  - Source/KanbanE.BL/Boards/Spaltenabbildung.cs
  - Source/KanbanE.BL/Boards/Spalten/Spaltenverweise.cs
  - Dokumentation/Auftrag/kanbanE-auftrag.md
verwandt:
  - A00015
  - A00026
  - A00113
  - A00127
  - A00129
  - A00130
  - A00137
  - A00140
domaene:
  - D00004
blackbox: "Board und Handlung rein, Zustand (Rechnen ab, Erledigt heißt mit Spalte, ob gesetzt) heraus; lesend für jeden, der das Board sieht, dieselbe Auflösung für alle Berichte."
---

# Berichtsbasis des Boards

## Verantwortung

Der Baustein hält je Board „Rechnen ab“ (ein Kalendertag) und „Erledigt heißt“ (eine Spalte per Id), setzt sie je Handlung und ist mit `Boardberichtsbasis.LiesAsync(boardId)` die eine Stelle, die jedem Board-Bericht sagt, ab wann gerechnet wird und welche Spalte als erledigt zählt; er rechnet nichts (Burndown, Durchsatz, Fever rechnen in I0141, I0148, I0146).

## Schnittstellen

- eingehend (je Handlung ein Einstieg über dem `Boardeinstellungszugang`, [A00127](A00127-spalten-einrichten.md)): `RechnenAbSetzen`, `ErledigtHeisstSetzen` aus `PUT /api/boards/{slug}/rechnen-ab` `{datum: "yyyy-MM-dd" | null}` und `PUT …/erledigt-heisst` `{spalteId: n | null}` ([A00003](A00003-host-und-api.md)); Ausgänge `Gesetzt | Unveraendert | KeinRecht | BoardUnbekannt | OhneSitzung | WertUngueltig | SpalteUnbekannt`; nur Sitzung, nur Administrator oder Superadmin, 1 KiB; Fehler und Folge nach [ADR-0085](../ADRs/0085-rechnen-ab-und-erledigt-heisst-eine-zeile-je-board-zwei-wege-je-einstellung-verweis-per-spalten-id-mit-register-null-folgt-der-abschlussspalte-eine-lesestelle-fuer-alle-berichte.md) Entscheidung 5
- eingehend (lesend): `Boardberichtsbasis.LiesAsync(boardId)` → `RechnenAb`, wirksame `ErledigtSpalteId`, `Gesetzt`, `Abschlussspalte`, eine Anweisung (`LEFT JOIN`, Vorgabe = abgeleitete Abschlussspalte); Host-Weg `GET /api/boards/{slug}/berichtsbasis` für jeden, der das Board sieht (auch mit Key), Antwort `{rechnenAb, erledigtHeisst: {spalteId, name, gesetzt}}`
- ausgehend: `dbo.BoardBerichtsbasis` über [A00005](A00005-datenzugriff.md), Schreiber nur dieses Topic; Sperrfolge Boardzeile (`UPDLOCK, ROWLOCK`, im Zugang) → Spaltenzeile lesen (mit `BoardId`, aktiv) → Zeile der Einstellung; die Boardzeile wird nie geschrieben; Recht über `Rechte.Darf(…, Administrator)` ([A00015](A00015-rechte.md)); Ereignisse `board.rechnen-ab-gesetzt`, `board.erledigt-heisst-gesetzt` (Alt und Neu, Ids) ([A00026](A00026-ereignisse.md)) und Weckruf `board.berichtsbasis-geaendert` ([A00080](A00080-ereignisverteiler.md), Rahmen ohne Inhalt)
- ausgehend (Spaltenverweis, [A00127](A00127-spalten-einrichten.md)): Eintrag in `Spaltenverweise.Bestand` (Art `Einstellung`, Zählung von `ErledigtSpalteId = @SpalteId`); das Entfernen der verwiesenen Spalte ist `409 spalte.in-verwendung`
- ausgehend (Duplizieren, [A00113](A00113-board-duplizieren.md)): `BerichtsbasisKopierenAsync` — eine `INSERT … SELECT`-Anweisung nach dem Spaltenschritt, `ErledigtSpalteId` über die `Spaltenabbildung`
- rein: `Berichtsbasisdatum` (strenges `yyyy-MM-dd`, 2000–2100, der eine Datumsparser des Hauses), `Erledigtspalte` (ganze Zahl, Spalte dieses Boards, aktiv)

## Abhaengigkeiten

- [A00024 Boards](A00024-boards.md), [A00015 Rechte](A00015-rechte.md), [A00026 Ereignisse](A00026-ereignisse.md), [A00127 Spalten einrichten](A00127-spalten-einrichten.md) (Register, Zugang), [A00113 Board duplizieren](A00113-board-duplizieren.md) (ruft den Kopierschritt, nie umgekehrt)
- Ring-Vorsicht ([ADR-0054](../ADRs/0054-zyklenfreiheit-in-allen-topics-herkunft-im-lesen-als-eigener-lesewert-verweise-nur-ueber-typen-auf-oberster-ebene-vor-adr-0053.md)): das Register steht im Topic `Spalten` und kennt die Einstellung nur als Anweisungstext; trägt `Berichtsbasis` seinen Eintrag am Host ein, entsteht kein Ring

## Entscheidungen

- [ADR-0085: „Rechnen ab“ und „Erledigt heißt“](../ADRs/0085-rechnen-ab-und-erledigt-heisst-eine-zeile-je-board-zwei-wege-je-einstellung-verweis-per-spalten-id-mit-register-null-folgt-der-abschlussspalte-eine-lesestelle-fuer-alle-berichte.md) — Akzeptiert, 2026-12-12

## Offene Fragen

- Drei Fragen an den PO mit Empfehlung in ADR-0085: „Rechnen ab“ in der Zukunft erlaubt; „Erledigt heißt“ ist zugleich die Zielspalte des Fever-Charts (I0081 speichert keine eigene); Kumulativer Fluss, Durchlaufzeit und „Wie lange noch“ folgen der Abschlussspalte.
- Tageszone der Berichte (UTC-Zeitpunkte → Kalendertag): entscheidet I0141, nicht dieser Baustein.
- Gespeicherte Fever-Punkte nach einer Änderung (I0146): Prüfpunkt, nicht hier entschieden.
- Erster Test am Bau: Setzen ∥ Entfernen der Spalte in beiden Haken-Reihenfolgen, 50 Läufe, 0 Verklemmungen.

## Notizen / Quellen

**Ist** (`main`): keine Tabelle, kein Weg; Register `Spaltenverweise` kennt nur `dbo.Platz`; Berichte sind nicht gebaut (I0141–I0149 rot); die Abschlussspalte ist abgeleitet. **Soll**: Migration mit einer Tabelle, kein Rückfüllen. **Erster Test** (Integration gegen SQL Server): Board „Entwicklung“ mit „Bereit“, „Prüfung“, „Erledigt“; `mi` (Administrator) setzt `rechnen-ab` `2026-11-01` → 200, `erledigt-heisst` `{spalteId: <Prüfung>}` → 200; `GET …/berichtsbasis` liefert beide mit `gesetzt: true`; genau je eine Zeile `board.rechnen-ab-gesetzt` und `board.erledigt-heisst-gesetzt` mit Ids, ein Weckruf je Handlung; gleicher Wert erneut → 200 ohne Zeile und Weckruf; `DELETE` der Spalte „Prüfung“ → 409 `spalte.in-verwendung`; „Prüfung“ in „Review“ umbenennen → `GET` nennt „Review“, `gesetzt` bleibt; `spalteId: null` → `gesetzt: false`, wirksam „Erledigt“; `datum: "2026-11-01T10:00"` → 400 `berichtsbasis.datum-ungueltig`; Spalte eines anderen Boards, entfernte und erfundene Spalte → byte-gleich 404 `spalte.nicht-gefunden`; Bearbeiter → 403 `recht.fehlt`, Key → 403 `anmeldung.sitzung-erforderlich`, Key liest 200, nicht sichtbar → 404; Kopie von „Entwicklung“ trägt `2026-11-01` und „Erledigt heißt“ auf **ihre** „Prüfung“ (andere Id), Vorlage ohne Wahl → Kopie ohne Wahl. Mutanten: Setzen ohne Boardsperre, Spalte ohne `BoardId` gesucht, Eintrag im Register fehlt, Kopie mit Spalte der Vorlage, `.AuchMitKey()` am Schreibweg, `NULL` als „erste“ statt „letzte“ Spalte aufgelöst. **Betrieb**: kein Start, keine Konfiguration; Fehlerpfad sind die Codes und Protokollzeilen `board.berichtsbasis` ohne Wert ([X00001](Aspekte/X00001-logging-und-diagnose.md)). **Prüfpunkte für den security-reviewer**: neuer Schreibweg mit Recht und Verweis auf eine fremde Id im Körper (Angriffsmatrix: Key schreibt, Key liest, Eingeladener, Bearbeiter, nicht sichtbares, archiviertes, gelöschtes Board, Spalten-Id aus anderem Board in Randformen `0`, `-1`, `2147483648`, `1.0`, Text, Datum in Randformen und mit Zeitanteil, Körper über 1 KiB mit Content-Length und chunked, Wettlauf Setzen gegen Entfernen, Superadmin fremdes Board).
