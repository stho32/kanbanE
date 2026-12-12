---
id: R00130
status: Neu
datum: 2026-12-12
---

# R00130: „Rechnen ab“ und „Erledigt heißt“ setzen — Berichtsbasis des Boards über die API und im Reiter „Berichte“

## Beschreibung

Ein Administrator eines Boards (oder der Superadmin) legt für sein Board fest, **ab welchem Kalendertag** die Board-Berichte zählen („Rechnen ab“) und **welche Spalte als erledigt zählt** („Erledigt heißt“); beides lässt sich zurücksetzen. Jeder, der das Board sieht, Agenten eingeschlossen, liest dieselbe Berichtsbasis über die API zurück. Eine Spalte, auf die „Erledigt heißt“ zeigt, lässt sich nicht entfernen. Eine Kopie des Boards trägt beides, die Spalte als die entsprechende Spalte der Kopie. Im Reiter „Berichte“ unter „Einrichten“ pflegt der Administrator beides ohne API. Ohne Wahl rechnet jedes Board wie bisher: von Anfang an und bis zur Abschlussspalte.

Wie Burndown, Durchsatz und Fever-Chart mit der Berichtsbasis rechnen, ist nicht Teil dieser Anforderung (I0141, I0148, I0146; PO #80 (4)); hier wird die Basis gesetzt, gelesen, gegen das Entfernen gehalten und kopiert.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 5 („Berichte bis zum Portfolio“: Burndown, Durchsatz und Fever-Chart brauchen einen Beginn und ein „erledigt“) und Zielbild 2 (Board-Einstellungen ändert ein Agent nie). Kein Widerspruch zur Vision.

Nicht Umfang (ADR-0085, PO #80): die Rechnung der Berichte; eine eigene Zielspalte für das Fever-Chart (es liest „Erledigt heißt“, PO #80 (2)); „Erledigt heißt“ für Kumulativen Fluss, Durchlaufzeit und „Wie lange noch“ (sie folgen der Abschlussspalte, PO #80 (3)); „Transkripte erfassen“ im selben Wireframe-Abschnitt (I0082); Berichtsbasis mit API-Key ändern; Berichtsbasis im Boardlesen (`GET /api/boards/{slug}`).

### Domänenbezug
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Spalte](../Dokumentation/Domaenenwissen/D00003-spalte.md)
- [Abschlussspalte](../Dokumentation/Domaenenwissen/D00004-abschlussspalte.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Administrator eines Boards](../Dokumentation/Domaenenwissen/D00009-administrator-eines-boards.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)
- [Entfernt (Spalte)](../Dokumentation/Domaenenwissen/D00058-entfernt-spalte.md)

„Rechnen ab“ und „Erledigt heißt“ haben keinen eigenen Glossareintrag (D00004 nennt „Erledigt heißt“ nur zur Abgrenzung) — Eintrag durch den fachspezialist (WBS, Offene Fragen „Rechnen ab“ und „Erledigt heißt“).

## User Stories

Personen und Daten: Boards „Entwicklung“ (aktiv, Spalten „Bereit“, „Prüfung“, „Erledigt“, keine Karte in „Prüfung“), „Betrieb“ (aktiv, Spalte „Fertig“), „Altprojekt“ (archiviert) und „Geheim“ (nur `mi` sieht es). `mi` Mira Imhof (Administratorin von „Entwicklung“, „Betrieb“ und „Geheim“; hat einen API-Key), `ra` Rafael Adler (zweiter Administrator von „Entwicklung“), `tk` Tom Kraus (bearbeiten auf „Entwicklung“), `jb` Jonas Bauer (eingeladen auf „Entwicklung“), dazu der Superadmin. Heute ist der 12.12.2026.

### US-1

**Berichtsbasis über die API setzen und lesen** (F0095)

Als Administratorin eines Boards möchte ich festlegen, ab welchem Tag die Berichte meines Boards zählen und welche Spalte als erledigt gilt, damit Burndown, Durchsatz und Fever-Chart nach einer Neuplanung frisch beginnen und eine Karte in „Prüfung“ schon als erledigt zählt — für jeden, der das Board sieht, und für jeden Agenten gleich.

**Szenario: Ohne Wahl**
- **Gegeben** „Entwicklung“ ohne Wahl
- **Wenn** `jb` die Berichtsbasis von „Entwicklung“ liest
- **Dann** steht „Rechnen ab“ leer (von Anfang an) und „Erledigt heißt“ auf „Erledigt“, nicht gesetzt

**Szenario: Setzen und zurücklesen**
- **Gegeben** „Entwicklung“ ohne Wahl
- **Wenn** `mi` mit Sitzung „Rechnen ab“ 2026-11-01 und „Erledigt heißt“ „Prüfung“ setzt
- **Dann** antwortet die API jeweils 200 mit dem ganzen Stand
- **Und** das Lesen liefert für `mi`, `tk`, `jb` und mit dem API-Key von `mi` „Rechnen ab“ 2026-11-01 und „Erledigt heißt“ „Prüfung“, gesetzt

**Szenario: Zurücksetzen**
- **Gegeben** „Entwicklung“ mit „Rechnen ab“ 2026-11-01 und „Erledigt heißt“ „Prüfung“
- **Wenn** `mi` beide zurücksetzt
- **Dann** liest jeder wieder „Rechnen ab“ leer und „Erledigt heißt“ „Erledigt“, nicht gesetzt

**Szenario: Spalte mit Verweis bleibt**
- **Gegeben** „Erledigt heißt“ steht auf der leeren Spalte „Prüfung“
- **Wenn** `mi` „Prüfung“ entfernt
- **Dann** antwortet die API 409 `spalte.in-verwendung`, und „Prüfung“ bleibt
- **Und** nachdem `mi` „Erledigt heißt“ zurückgesetzt hat, gelingt das Entfernen

**Szenario: Gesetzte Spalte folgt nicht der Reihenfolge**
- **Gegeben** „Erledigt heißt“ steht auf „Prüfung“
- **Wenn** `mi` „Prüfung“ in „Review“ umbenennt und am Ende die Spalte „Archiv“ anlegt
- **Dann** liest jeder „Erledigt heißt“ „Review“, gesetzt; nach dem Zurücksetzen „Archiv“, nicht gesetzt

**Szenario: Fremde Spalte**
- **Gegeben** „Fertig“ gehört zu „Betrieb“
- **Wenn** `mi` „Erledigt heißt“ von „Entwicklung“ auf die Id von „Fertig“, auf die Id einer entfernten Spalte oder auf eine erfundene Id setzt
- **Dann** antwortet die API jedes Mal dasselbe 404 `spalte.nicht-gefunden`, und die Berichtsbasis bleibt unverändert

**Szenario: Datum in der Zukunft**
- **Gegeben** heute ist der 12.12.2026
- **Wenn** `mi` „Rechnen ab“ 2027-01-01 setzt
- **Dann** antwortet die API 200, und jeder liest 2027-01-01

**Szenario: Kein Recht, kein Key**
- **Gegeben** „Entwicklung“ ohne Wahl
- **Wenn** `tk` „Rechnen ab“ setzt, `mi` mit ihrem API-Key „Erledigt heißt“ setzt oder `tk` die Berichtsbasis von „Geheim“ liest
- **Dann** antwortet die API 403 `recht.fehlt`, 403 `anmeldung.sitzung-erforderlich` bzw. 404 `board.nicht-gefunden`
- **Und** die Berichtsbasis ist unverändert

### US-2

**Kopie trägt die Berichtsbasis** (F0095)

Als Administratorin möchte ich, dass ein dupliziertes Board „Rechnen ab“ und „Erledigt heißt“ seiner Vorlage mitbringt — „Erledigt heißt“ auf seiner eigenen Spalte —, damit eine Projektvorlage auch ihre Berichtsbasis vererbt.

**Szenario: Kopie trägt die Einstellung**
- **Gegeben** „Entwicklung“ mit „Rechnen ab“ 2026-11-01 und „Erledigt heißt“ „Prüfung“, „Betrieb“ ohne Wahl
- **Wenn** `mi` beide dupliziert
- **Dann** liest die Kopie von „Entwicklung“ „Rechnen ab“ 2026-11-01 und „Erledigt heißt“ auf ihrer eigenen Spalte „Prüfung“ (eine andere Spalte als die der Vorlage), gesetzt
- **Und** die Kopie von „Betrieb“ ist ohne Wahl und folgt ihrer Abschlussspalte „Fertig“

### US-3

**Berichtsbasis im Reiter „Berichte“ pflegen** (F0096)

Als Administratorin möchte ich „Rechnen ab“ und „Erledigt heißt“ in „Einrichten“ sehen, setzen und zurücksetzen, damit ich die Berichtsbasis ohne API pflege und sehe, für welche Berichte sie gilt.

**Szenario: Stand ohne Wahl**
- **Gegeben** „Entwicklung“ ohne Wahl
- **Wenn** `mi` „Einrichten · Berichte“ öffnet
- **Dann** steht „Rechnen ab“ leer (von Anfang an), „Erledigt heißt“ folgt der Abschlussspalte „Erledigt“
- **Und** ein Satz nennt, dass die Wahl für Burndown, Durchsatz und Fever-Chart gilt und Kumulativer Fluss, Durchlaufzeit und „Wie lange noch“ bis zur Abschlussspalte rechnen

**Szenario: Setzen**
- **Gegeben** dieselbe Lage
- **Wenn** `mi` „Rechnen ab“ 01.11.2026 und „Erledigt heißt: Prüfung“ speichert
- **Dann** zeigt die Seite nach jeder Antwort den Stand des Servers

**Szenario: Datum in der Zukunft**
- **Gegeben** heute ist der 12.12.2026
- **Wenn** `mi` „Rechnen ab“ 01.01.2027 speichert
- **Dann** sagt die Seite, dass die Berichte vor dem 01.01.2027 keine Tage zeigen

**Szenario: Spalte inzwischen entfernt**
- **Gegeben** `mi` hat „Prüfung“ gewählt, und `ra` hat „Prüfung“ inzwischen entfernt
- **Wenn** `mi` speichert
- **Dann** sagt die Seite, dass es die Spalte nicht mehr gibt, und bietet nur noch „Bereit“, „Erledigt“ und die Abschlussspalte an

**Szenario: Live**
- **Gegeben** `ra` hat „Einrichten · Berichte“ von „Entwicklung“ offen
- **Wenn** `mi` „Erledigt heißt: Prüfung“ setzt
- **Dann** zeigt die Seite von `ra` „Prüfung“ ohne Neuladen

**Szenario: Kein Zugang ohne Administratorrecht**
- **Gegeben** `tk` darf „Entwicklung“ bearbeiten
- **Wenn** `tk` „Einrichten“ öffnet oder die Adresse von „Einrichten · Berichte“ direkt aufruft
- **Dann** sieht er keinen Zugang „Berichte“ bzw. die Meldung „kein Recht“ mit einem Weg zurück zum Board

## Funktionale Anforderungen
- Ein Board hat höchstens eine Berichtsbasis aus „Rechnen ab“ (Kalendertag oder leer) und „Erledigt heißt“ (eine aktive Spalte dieses Boards oder leer).
- „Rechnen ab“ ist der erste Tag, der zählt (einschließlich), zwischen dem 01.01.2000 und dem 31.12.2100; Tage nach heute sind erlaubt; leer heißt „von Anfang an“.
- „Erledigt heißt“ verweist auf die Spalte selbst, nicht auf ihren Namen oder ihre Position; leer heißt „folgt der Abschlussspalte“ (die aktive Spalte mit der höchsten Position).
- Beide Werte werden je für sich gesetzt und zurückgesetzt; nur ein Administrator des Boards oder der Superadmin darf das, nur mit Sitzung, nie mit API-Key.
- Jeder, der das Board sieht, liest beide Werte, bei „Erledigt heißt“ die wirksame Spalte mit Namen und ob sie gesetzt ist — auch Eingeladene und Agenten mit API-Key.
- Eine Spalte, auf die „Erledigt heißt“ zeigt, lässt sich nicht entfernen.
- Eine Kopie des Boards trägt beide Werte, „Erledigt heißt“ auf der entsprechenden Spalte der Kopie; eine Vorlage ohne Wahl ergibt eine Kopie ohne Wahl.
- Jede Änderung ist ein Ereignis im Verlauf des Boards und weckt offene Sichten; eine Handlung ohne neuen Wert ist keines.

## Nicht-funktionale Anforderungen
- Sicherheit: Abweisungsfolge Sitzung → Pfad → Sichtbarkeit (404) → Recht (403) → Format (415) → Größe 1 KiB (413) → Körper und Werte (400) → Spalte (404); keine Abweisung schreibt oder weckt; eine Spalte wird nur im Board des Pfads gefunden, und „gehört zu einem anderen Board“, „entfernt“ und „gibt es nicht“ antworten byte-gleich; der Weckruf trägt weder Datum noch Spalte; Spaltennamen erscheinen in der Oberfläche nur als Text.
- Nebenläufigkeit: „Erledigt heißt“ setzen und dieselbe Spalte entfernen, gleichzeitig, enden in genau einem Erfolg und nie in einem Verweis auf eine entfernte Spalte; nichts verklemmt.
- Performance: das Lesen der Berichtsbasis ist eine Abfrage; das Boardlesen bleibt unverändert.
- Benutzerfreundlichkeit: Reiter bei 360 px ohne waagrechtes Scrollen, hell und dunkel mit Kontrast 4,5:1, per Tastatur bedienbar (auch das Datum).

## Akzeptanzkriterien

### Berichtsbasis über die API setzen und lesen (F0095)
- [ ] Gegeben „Entwicklung“ ohne Wahl, wenn `jb` die Berichtsbasis liest, dann ist „Rechnen ab“ leer und „Erledigt heißt“ „Erledigt“, nicht gesetzt.
- [ ] Gegeben „Entwicklung“ ohne Wahl, wenn `mi` mit Sitzung „Rechnen ab“ 2026-11-01 und „Erledigt heißt“ „Prüfung“ setzt, dann antwortet die API jeweils 200 mit dem ganzen Stand, und `mi`, `tk`, `jb` und der API-Key von `mi` lesen „Rechnen ab“ 2026-11-01 und „Erledigt heißt“ „Prüfung“, gesetzt.
- [ ] Gegeben „Rechnen ab“ 2026-11-01 und „Erledigt heißt“ „Prüfung“, wenn `mi` beide zurücksetzt, dann liest jeder „Rechnen ab“ leer und „Erledigt heißt“ „Erledigt“, nicht gesetzt.
- [ ] Gegeben „Rechnen ab“ 2026-11-01, wenn `mi` erneut 2026-11-01 setzt, dann antwortet die API 200, und es entsteht kein Ereignis und kein Weckruf.
- [ ] Gegeben heute der 12.12.2026, wenn `mi` „Rechnen ab“ 2027-01-01 setzt, dann 200; 2000-01-01 und 2100-12-31 gelten ebenso, 1999-12-31, 2101-01-01, 2026-02-30, `2026-11-01T00:00` und `01.11.2026` werden mit 400 `berichtsbasis.datum-ungueltig` abgewiesen.
- [ ] Gegeben „Entwicklung“ ohne Wahl, wenn `mi` als Spalte `0`, `1.0`, `"7"` oder `true` sendet, dann 400 `berichtsbasis.spalte-ungueltig`; mit einem leeren Körper oder einem zweiten Feld 400 `anfrage.ungueltig`; mit einem Körper über 1 KiB 413 `anfrage.zu-gross`; in keinem Fall ändert sich die Berichtsbasis.
- [ ] Gegeben „Erledigt heißt“ auf der leeren Spalte „Prüfung“, wenn `mi` „Prüfung“ entfernt, dann 409 `spalte.in-verwendung`, und „Prüfung“ bleibt; nach dem Zurücksetzen von „Erledigt heißt“ gelingt das Entfernen.
- [ ] Gegeben „Erledigt heißt“ auf „Prüfung“, wenn `mi` „Prüfung“ in „Review“ umbenennt und am Ende „Archiv“ anlegt, dann liest jeder „Erledigt heißt“ „Review“, gesetzt; ohne Wahl läse er „Archiv“.
- [ ] Gegeben „Erledigt heißt“ setzen und „Prüfung“ entfernen kommen gleichzeitig an, wenn beide fertig sind, dann gilt genau eins von beiden: entweder „Erledigt heißt“ „Prüfung“ und das Entfernen wurde mit 409 abgewiesen, oder „Prüfung“ ist entfernt und das Setzen wurde mit 404 `spalte.nicht-gefunden` abgewiesen — in beiden Reihenfolgen, nie ein Verweis auf eine entfernte Spalte.
- [ ] Gegeben „Fertig“ von „Betrieb“, eine entfernte Spalte von „Entwicklung“ und eine erfundene Id, wenn `mi` „Erledigt heißt“ von „Entwicklung“ auf jede davon setzt, dann antwortet die API dreimal byte-gleich 404 `spalte.nicht-gefunden`, und die Berichtsbasis bleibt unverändert.
- [ ] Gegeben „Entwicklung“ ohne Wahl, wenn `tk` oder `jb` einen der beiden Werte setzt, dann 403 `recht.fehlt`; mit dem API-Key von `mi` 403 `anmeldung.sitzung-erforderlich`, auch bei einem unbekannten Board; in keinem Fall ändert sich etwas.
- [ ] Gegeben „Geheim“, wenn `tk` dessen Berichtsbasis liest oder setzt, dann 404 `board.nicht-gefunden` — dieselbe Antwort wie für ein Board, das es nicht gibt; ebenso für „Altprojekt“ beim Setzen durch `mi` oder den Superadmin.
- [ ] Gegeben der Superadmin ohne Recht auf „Entwicklung“, wenn er „Rechnen ab“ 2026-11-01 setzt, dann 200, und `jb` liest 2026-11-01.
- [ ] Gegeben eine offene Sicht von „Entwicklung“ am Strom, wenn `mi` einen der Werte ändert, dann kommt genau ein Weckruf, der weder das Datum noch die Spalte nennt, und der Verlauf hat genau einen Eintrag mit altem und neuem Wert.

### Kopie trägt die Berichtsbasis (F0095)
- [ ] Gegeben „Entwicklung“ mit „Rechnen ab“ 2026-11-01 und „Erledigt heißt“ „Prüfung“, wenn `mi` es dupliziert, dann liest die Kopie „Rechnen ab“ 2026-11-01 und „Erledigt heißt“ auf ihrer eigenen Spalte „Prüfung“, gesetzt — nicht auf der Spalte der Vorlage und nicht auf ihrer letzten Spalte (Kopie trägt die Einstellung).
- [ ] Gegeben die Kopie von „Entwicklung“, wenn `mi` dort „Erledigt heißt“ zurücksetzt, dann bleibt „Erledigt heißt“ von „Entwicklung“ auf „Prüfung“.
- [ ] Gegeben „Betrieb“ ohne Wahl und ein Board nur mit „Rechnen ab“ 2026-11-01, wenn `mi` beide dupliziert, dann ist die erste Kopie ohne Wahl und die zweite hat nur „Rechnen ab“ 2026-11-01; beide folgen ihrer Abschlussspalte.

### Reiter „Berichte“ in „Einrichten“ (F0096)
- [ ] Gegeben „Entwicklung“ ohne Wahl, wenn `mi` „Einrichten · Berichte“ öffnet, dann sieht sie „Rechnen ab“ leer (von Anfang an), „Erledigt heißt“ der Abschlussspalte „Erledigt“ folgend und den Satz, für welche Berichte die Wahl gilt.
- [ ] Gegeben dieselbe Lage, wenn `mi` „Rechnen ab“ 01.11.2026 und „Erledigt heißt: Prüfung“ speichert, dann zeigt die Seite nach jeder Antwort den Stand des Servers; während eine Antwort aussteht, ändert sich die Anzeige nicht, und ein zweites Speichern sendet nichts.
- [ ] Gegeben heute der 12.12.2026, wenn `mi` 13.12.2026 eingibt, dann sagt die Seite, dass die Berichte vor diesem Tag keine Tage zeigen; bei 12.12.2026 sagt sie es nicht.
- [ ] Gegeben `mi` gibt 31.12.1999, 01.01.2101 oder 30.02.2026 ein, wenn sie speichert, dann steht eine Meldung in Worten beim Datum, und ihre Eingabe bleibt; 01.01.2000 und 31.12.2100 werden gespeichert.
- [ ] Gegeben „Rechnen ab“ und „Erledigt heißt“ sind gesetzt, wenn `mi` je Wert „Zurücksetzen“ wählt, dann zeigt die Seite wieder „von Anfang an“ bzw. „folgt der Abschlussspalte“.
- [ ] Gegeben ein Board mit 50 Spalten, wenn `mi` „Erledigt heißt“ wählt, dann bietet die Seite alle 50 in Board-Reihenfolge und zuerst „Abschlussspalte folgen“ an, und jede Wahl setzt genau ihre Spalte.
- [ ] Gegeben `ra` hat „Prüfung“ entfernt, nachdem `mi` sie gewählt hat, wenn `mi` speichert, dann sagt die Seite, dass es die Spalte nicht mehr gibt, und bietet „Prüfung“ nicht mehr an.
- [ ] Gegeben `ra` hat die Seite offen, wenn `mi` einen Wert setzt oder eine Spalte umbenennt, dann zeigt die Seite von `ra` den neuen Stand ohne Neuladen.
- [ ] Gegeben `tk` (bearbeiten) und `jb` (eingeladen), wenn sie „Einrichten“ öffnen bzw. die Adresse von „Einrichten · Berichte“ direkt aufrufen, dann gibt es keinen Zugang „Berichte“ bzw. „kein Recht“ mit Weg zurück zum Board.
- [ ] Gegeben eine Spalte mit dem Namen `<b>x</b>`, wenn die Seite sie anbietet, dann erscheint der Name als Text.
- [ ] Gegeben 360 px Breite, hell und dunkel, wenn `mi` die Seite per Tastatur bedient, dann ist alles — auch das Datum — ohne waagrechtes Scrollen erreichbar und mit Kontrast 4,5:1 lesbar.

## Betroffene Verzeichnisstruktur
Logik im Themenordner `Source/KanbanE.BL/Boards/Berichtsbasis/` (A00139: je Handlung ein Interactor, Repository als einziger Schreiber von `dbo.BoardBerichtsbasis`, Lesestelle `Boardberichtsbasis`, Wertregeln); Migration in `Source/KanbanE.BL/Migrationen/` (nächste freie Nummer über alle Zweige zum Bauzeitpunkt); Register-Eintrag in `Boards/Spalten/Spaltenverweise` (am Host); Kopierschritt über `Source/KanbanE.BL/Boardkopie/Boardteile.cs`; Web-Adapter in `Source/KanbanE.Web/Boards/`; Oberfläche in `Source/KanbanE.Web/wwwroot/` (`board-berichte.js`/`.css` neben `board-spalten.js`); Tests spiegeln die Themenordner in `KanbanE.BL.Tests`, `KanbanE.BL.IntegrationTests`, `KanbanE.AcceptanceTests`.

## Technische Überlegungen

### Ablauf
1. **Setzen** (ADR-0085 Entscheidungen 2, 3, 5)
   - 1.1 Sitzung (Key → 403 `anmeldung.sitzung-erforderlich` in der Middleware, vor Pfad und Board) → Pfad `slug`
   - 1.2 Sicht und Recht über den `Boardeinstellungszugang` (karte/77; solange nicht auf `main`: `Spaltenzugang`) → 404 / 403
   - 1.3 `application/json` (415), höchstens 1024 Byte vor dem Puffern (413), genau ein Feld (400 `anfrage.ungueltig`), Wert (400 `berichtsbasis.*`)
   - 1.4 Transaktion: Boardzeile `UPDLOCK, ROWLOCK` (im Zugang), Recht und Boardzustand unter der Sperre erneut lesen; Spalte nur mit `BoardId` und aktiv suchen → 404 `spalte.nicht-gefunden`; Zeile einfügen oder ändern; die Boardzeile wird nie geschrieben
   - 1.5 nur bei Änderung ein Ereignis `board.rechnen-ab-gesetzt` bzw. `board.erledigt-heisst-gesetzt` mit `{alt, neu}` (Datum bzw. Ids), Commit, Weckruf `board.berichtsbasis-geaendert` ohne Inhalt, Protokollzeile ohne Wert
2. **Lesen** (Entscheidung 4): `GET /api/boards/{slug}/berichtsbasis` → `Boardberichtsbasis.LiesAsync(boardId)`, eine Anweisung mit `LEFT JOIN` und Auflösung der Vorgabe; für jeden Sehenden, auch mit Key; Antwort `{rechnenAb, erledigtHeisst: {spalteId, name, gesetzt}}`
3. **Entfernen einer Spalte** (Entscheidung 3): Register `Spaltenverweise` zählt `ErledigtSpalteId = @SpalteId` → 409 `spalte.in-verwendung`; das Entfernen nimmt dieselbe Boardsperre zuerst, Setzen und Entfernen laufen nacheinander
4. **Duplizieren** (Entscheidung 6): `Boardteile`-Eintrag, `BerichtsbasisKopierenAsync` nach dem Spaltenschritt als eine `INSERT … SELECT` über die `Spaltenabbildung`
5. **Reiter** (Entscheidung 8): Stand aus dem Lese-Weg, Spalten aus dem Boardlesen, je Feld Speichern und Zurücksetzen, Zustand nach jeder Antwort, Nachladen bei `board.berichtsbasis-geaendert` und `spalte.*`

### Grobentwurf

**Wichtige Einstiegsstellen:** `GET /api/boards/{slug}/berichtsbasis`, `PUT /api/boards/{slug}/rechnen-ab` `{"datum": "yyyy-MM-dd" | null}`, `PUT /api/boards/{slug}/erledigt-heisst` `{"spalteId": n | null}`; Reiter „Berichte“ unter „Einrichten“ (D0008); Strom-Weckruf `board.berichtsbasis-geaendert`; `Spaltenverweise` (Entfernen einer Spalte); `Boardteile` (Duplizieren).

**Vorplanung** (Bubbles der WBS, B1320–B1332 — welche es am Ende werden, entscheidet der entwickler):
- F0095: Migration (B1320) · Wertregeln (B1321) · Lesestelle (B1322) · `RechnenAbSetzen` (B1323) · `ErledigtHeisstSetzen` mit Wettlauf gegen das Entfernen (B1324) · Register-Eintrag `Spaltenverweise` (B1325) · Ereignisse, Weckruf, Protokoll (B1326) · Endpunkte samt Beschreibung und Abweisungsfolge (B1327) · Duplizieren (B1328)
- F0096: Reiter mit Stand (B1329) · Feld „Rechnen ab“ (B1330) · Feld „Erledigt heißt“ (B1331) · Nachladen bei Weckruf (B1332)

Klassen nach A00139:
- `RechnenAbSetzen`, `ErledigtHeisstSetzen` (Interactor je Handlung) — Ergebnis als geschlossene Menge `Gesetzt | Unveraendert | KeinRecht | BoardUnbekannt | WertUngueltig | SpalteUnbekannt`.
- `Boardberichtsbasis` (Lesestelle) — `LiesAsync(boardId)` → `Berichtsbasis` (RechnenAb, wirksame ErledigtSpalteId, Gesetzt, Abschlussspalte); die eine Stelle, die I0141, I0146 und I0148 aufrufen.
- `BoardBerichtsbasisRepository` (Ressourcenzugriff) — einziger Schreiber von `dbo.BoardBerichtsbasis`; `BerichtsbasisKopierenAsync`.
- `Berichtsbasisdatum`, `Erledigtspalte` (Wertregeln) → `Berichtsbasiseingabe` (DTO, immutable); der strenge Datumsparser ist einer im Haus (kein dritter neben `Faelligkeitsregel` und `Termindatum`).

Artboard (Quelle der Darstellung, keine Kriterien): `Dokumentation/Wireframes/D0008.dc.html` — Abschnitt „Einrichten · Berichte“ fehlt; der gestalter zeichnet ihn vor dem Bau von F0096 nach dem Rahmen PO #80 (5), Freigabe product-owner. Vorlage `Dokumentation/Auftrag/Wireframes/BoardEinrichten.html` (Abschnitt „Berichte und Transkripte“, ohne „Transkripte erfassen“).

### Änderungen an bestehenden Klassen
- `Spaltenverweise.Bestand` (Eintrag `dbo.BoardBerichtsbasis`, Art `Einstellung`); `Boardteile` (Eintrag `dbo.BoardBerichtsbasis`); `Strommeldung.ZusatzfelderJeArt` (`board.berichtsbasis-geaendert` ohne Zusatzfelder); `EreignisRepository` (zwei Arten); Leiste „Einrichten“ in der Oberfläche (Eintrag „Berichte“ für Administrator und Superadmin).

## Tests
Nach Skill `test-pyramide`: Modultests für die Wertregeln (Grenzwerte beider Seiten); Integration gegen SQL Server für Migration, Lesestelle (Abfragezähler, Vorgabe folgt der Reihenfolge), Interactors, Register-Eintrag, Duplizieren mit Wächter-Fixture (mittlere Spalte) und den Wettlauf Setzen ∥ Entfernen mit Haken (beide Reihenfolgen, 50 Läufe, Mutanten ohne Boardsperre und ohne `BoardId`); Akzeptanz über den API-Treiber für Wege, Abweisungsfolge, Zugangsgrenze, 413-Grenze (Content-Length und chunked) und Fehlerform; Modultests mit verzögert antwortendem Fake für die beiden Felder; Browser-E2E nur für Darstellung, Recht, Breite, Theme und Live-Nachladen (F0096) — kein Hot Path.

Ebene je Kriterium (Vorschlag planer): F0095 Akzeptanz (API-Treiber) bis auf den Wettlauf (Integration mit Haken) und den Weckruf (Integration am Verteiler); Kopie Integration plus eine Akzeptanzzeile über den Duplizieren-Weg; F0096 Modultest (Treiber in-process) für Senden, Sperre, Grenzwerte, Zukunftshinweis, 404 der Spalte, 50 Spalten; Browser für Stand, Recht, Live, `<b>x</b>`, 360 px, hell/dunkel.

## Abhängigkeiten
- Abhängig von: I0050 Board ansehen (grün), I0084 Board duplizieren (grün), I0075 Spalten einrichten (Register `Spaltenverweise`, `Spaltenzugang`, grün); `Boardeinstellungszugang` aus I0077 (karte/77, noch nicht auf `main`); innerhalb: F0096 braucht F0095.
- Vor dem Bau von F0095: Angriffsmatrix (security-reviewer, Label `sicherheit`) — Eckpunkte unter „Offene Fragen“; ihre Entscheidungen werden Kriterien dieser Anforderung.
- Vor dem Bau von F0096: Artboard D0008 „Einrichten · Berichte“ (gestalter, Freigabe product-owner).
- Blockiert: I0141 Burndown, I0148 Durchsatz, I0146 Projekt-Fever-Chart (je mit der Berichtshälfte des ursprünglichen Kriteriums, PO #80 (4)) — sie lesen `Boardberichtsbasis.LiesAsync`; I0081 Fever-Einstellungen (Heimat im Reiter „Berichte“).

## Offene Fragen
- PO #80 (1)–(5) entschieden (Zukunft erlaubt mit Hinweis, eine Wahl für drei Berichte, Aufteilung der Berichte, Kriterium geteilt, Rahmen des Artboards); die Kriterien folgen ihnen.
- Glossar: „Rechnen ab“, „Erledigt heißt“; D00004 offene Frage „Umsortieren zieht die Abschlussspalte mit“ beantwortet — fachspezialist (Empfehlung in der WBS).
- Eckpunkte für die Angriffsmatrix (security-reviewer, vor dem Bau von F0095), aus ADR-0085: Key an beiden Schreibwegen (403 vor Pfad und Board), Key liest; Eingeladener, Bearbeiter, Superadmin auf fremdem Board; nicht sichtbares, archiviertes, gelöschtes Board (404 ohne Orakel); Spalten-Id eines anderen Boards, einer entfernten Spalte, erfunden und in Randformen (byte-gleich 404); Datum in Randformen; Körper über 1 KiB (Content-Length, chunked); Wettlauf Setzen ∥ Entfernen; Weckruf ohne Datum und Spalte.

## Manuelle Vorbereitungstätigkeiten
- keine

## Manuelle Nachbereitungstätigkeiten
- keine

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute rechnet jeder künftige Board-Bericht zwangsläufig ab dem ersten Ereignis und bis zur letzten Spalte: nach einer Neuplanung schleppt der Burndown die alte Geschichte mit, und ein Team, dessen Arbeit mit „Prüfung“ erledigt ist, sieht im Durchsatz erst die Karten in „Erledigt“. Weil „Rechnen ab“ und „Erledigt heißt“ je Board als eigene Zeile gespeichert, über eine einzige Lesestelle ausgeliefert und von allen drei Berichten gelesen werden, rechnen Burndown, Durchsatz und Fever-Chart mit demselben Beginn und demselben „erledigt“ — zwei Wahrheiten entstehen nicht. Weil „Erledigt heißt“ die Spalte per Id hält und das Register das Entfernen abweist, rechnet kein Bericht ins Leere; weil die Kopie die Spalte abbildet, erbt eine Projektvorlage ihre Berichtsbasis richtig. Weil nur ein Administrator mit Sitzung schreibt, bleibt Zielbild 2 gewahrt. So ist diese Anforderung der Hebel, ohne den I0141, I0146 und I0148 die Hälfte ihres Kriteriums nicht prüfen können — und sie ist ohne diese Berichte abnehmbar.

## Missing-Docs
- Welcher Kalendertag „heute“ für den Zukunftshinweis ist, legt keine Quelle fest; gewählt ist die Ortszeit des Browsers (Leitplanke 5, wie bei „vergangen“ in R00129).

## Notizen

**Verworfene Alternativen** (ADR-0085 Entscheidungen 1–4): Spalten an `dbo.Board` (schreibt die Boardzeile, bricht die Sperrfolge aus ADR-0078); zwei Tabellen (zwei Kopierschritte für einen Zweck); Schlüssel-Wert-Tabelle (Spaltenverweis ohne Fremdschlüssel); in die Berichtsfilter (I0137 braucht I0141, Reihenfolge umgekehrt); ein `PUT` für beide Werte (verlorene Änderung über Felder); `PATCH` (fehlend gegen `null`); Werte im Boardlesen (heißer Pfad); Vorgabe beim Anlegen eintragen statt `NULL` = folgt der Abschlussspalte (Rückfüllen, zweiter Schreiber).

**Schnitt** (planer #80): zwei Slices nach „Schnittstellen“ — F0095 Kern über die API samt Spaltenverweis und Kopie (erfüllt das Fertig-Kriterium von I0080 ohne Oberfläche, für Agenten und Skripte für sich nützlich), F0096 Reiter (Administrator, D0008). „Rechnen ab“ und „Erledigt heißt“ bleiben in einem Slice: sie teilen Tabelle, Lesestelle, Kopierschritt und Weckruf, das Fertig-Kriterium verlangt beide, und „Rechnen ab“ allein wäre unter einer Stunde Unterschied. Verworfen: eigener Slice „Kopie“ bzw. „Spaltenverweis“ (die Wächter aus ADR-0066 und ADR-0078 werden rot, sobald die Tabelle ohne `Boardteile`- bzw. Register-Eintrag entsteht).

Umfang (Zählung aus der WBS): F0095 9 Bubbles (7 mit Aufwand `2`, 2 mit `2-4`), F0096 4 Bubbles (2 mit `2`, 2 mit `2-4`) — 13 Bubbles, gezählt; Bandbreite 26–34 Stunden aus den Bubble-Aufwänden (Richtwert, ungemessen). Nicht enthalten: Artboard D0008, Angriffsmatrix, Reviews.
