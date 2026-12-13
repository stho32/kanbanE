---
id: R00129
status: Neu
datum: 2026-12-12
---

# R00129: Termine setzen — Termine des Boards über die API und im Reiter „Termine“

## Beschreibung

Ein Administrator eines Boards (oder der Superadmin) legt für sein Board benannte Termine an — Kalendertag, Farbe aus der Palette, Linie und Stärke —, ändert und entfernt sie; jeder, der das Board sieht, Agenten eingeschlossen, liest dieselben Termine über die API zurück. Eine Kopie des Boards trägt dieselben Termine. Im Reiter „Termine“ unter „Einrichten“ pflegt der Administrator sie ohne API und sieht die Linie, bevor er speichert. Das Zeichnen der Termine in „Wie lange noch“ ist nicht Teil dieser Anforderung (I0145, PO #79 (4)).

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 5 („Berichte bis zum Portfolio“: „Wie lange noch“ zeigt Termine als Linien) und Zielbild 2 (Board-Einstellungen ändert ein Agent nie; nur ein Administrator setzt Termine). Kein Widerspruch zum Nicht-Ziel „keine Terminplanung“: ein Termin ist eine Markierung im Bericht, keine Planung von Aufgaben oder Kapazität.

Nicht Umfang (ADR-0084, PO #79): Termine mit API-Key ändern; freie Farbe `#rrggbb`; mehr als 20 Termine je Board; Termine je Spalte; wiederkehrende Termine; Aufräumen vergangener Termine; Termine im Boardlesen (`GET /api/boards/{slug}`); das Zeichnen in „Wie lange noch“ und die Wahrscheinlichkeit, einen Termin zu halten (I0143, I0145).

### Domänenbezug
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Administrator eines Boards](../Dokumentation/Domaenenwissen/D00009-administrator-eines-boards.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)

Der Begriff „Termin“ fehlt im Glossar (D00001 und D00009 nennen ihn nur) — Eintrag durch den fachspezialist (WBS, Offene Fragen „Termine setzen“).

## User Stories

Personen und Daten: Boards „Entwicklung“ (aktiv), „Betrieb“ (aktiv), „Altprojekt“ (archiviert) und „Geheim“ (nur `mi` sieht es). `mi` Mira Imhof (Administratorin von „Entwicklung“, „Betrieb“ und „Geheim“; hat einen API-Key), `ra` Rafael Adler (zweiter Administrator von „Entwicklung“), `tk` Tom Kraus (bearbeiten auf „Entwicklung“), `jb` Jonas Bauer (eingeladen auf „Entwicklung“), dazu der Superadmin. Heute ist der 12.12.2026.

### US-1

**Termine über die API setzen, ändern, entfernen und lesen** (F0093)

Als Administratorin eines Boards möchte ich die Termine meines Boards — Release, Review, Jahresende — mit Datum, Farbe, Linie und Stärke festhalten, damit jeder auf dem Board und jeder Agent dieselben Termine liest und „Wie lange noch“ sie später zeichnen kann.

**Szenario: Setzen und zurücklesen**
- **Gegeben** „Entwicklung“ hat keine Termine
- **Wenn** `mi` mit Sitzung „Release“ am 2026-12-15 in `red`, `gestrichelt`, `dick` setzt
- **Dann** antwortet die API 201 mit „Release“, 2026-12-15, `red`, `gestrichelt`, `dick` und `version` 1
- **Und** das Lesen der Termine von „Entwicklung“ liefert für `mi`, `tk`, `jb` und mit dem API-Key von `mi` genau diesen einen Termin mit allen fünf Werten

**Szenario: Reihenfolge**
- **Gegeben** „Entwicklung“ hat „Release“ am 2026-12-15
- **Wenn** `mi` „Jahresende“ am 2026-12-31 und „Abnahme“ am 2026-12-15 setzt
- **Dann** liest jeder die Termine in der Folge „Abnahme“, „Release“ (beide 2026-12-15, nach Name), „Jahresende“

**Szenario: Vergangener Termin**
- **Gegeben** heute ist der 12.12.2026
- **Wenn** `mi` „Review“ am 2026-12-01 setzt
- **Dann** antwortet die API 201, und der Termin steht in der Liste wie jeder andere

**Szenario: Ändern mit gesehenem Stand**
- **Gegeben** „Release“ hat `version` 1
- **Wenn** `mi` ihn mit `version` 1 auf den 2026-12-19 ändert und `ra` danach mit `version` 1 die Farbe auf `blue` ändert
- **Dann** antwortet die API `mi` 200 mit `version` 2 und `ra` 409 `termin.veraltet`
- **Und** „Release“ steht am 2026-12-19 in `red`

**Szenario: Entfernen**
- **Gegeben** „Entwicklung“ hat nur „Release“
- **Wenn** `mi` „Release“ entfernt und ihn danach noch einmal entfernt
- **Dann** antwortet die API zuerst 204, dann 404 `termin.nicht-gefunden`, und die Liste ist leer

**Szenario: Obergrenze 20**
- **Gegeben** „Entwicklung“ hat 20 Termine
- **Wenn** `mi` einen 21. Termin setzt
- **Dann** antwortet die API 409 `termin.zu-viele`, und es bleiben 20 Termine
- **Und** nachdem `mi` einen Termin entfernt hat, gelingt das Setzen wieder

**Szenario: Name je Board einmal**
- **Gegeben** „Entwicklung“ hat „Release“, „Betrieb“ hat keinen Termin
- **Wenn** `mi` auf „Entwicklung“ „release“ setzt und auf „Betrieb“ „Release“
- **Dann** antwortet die API für „Entwicklung“ 409 `termin.name-vergeben` und für „Betrieb“ 201

**Szenario: Ungültige Werte**
- **Gegeben** „Entwicklung“ hat keine Termine
- **Wenn** `mi` einen Termin mit Farbe `#ff0000`, mit Datum `2026-12-15T10:00` oder mit Linie `wellig` setzt
- **Dann** antwortet die API 400 `termin.farbe-ungueltig`, `termin.datum-ungueltig` bzw. `termin.linie-ungueltig`, und „Entwicklung“ hat keine Termine

**Szenario: Kein Recht, kein Key**
- **Gegeben** „Entwicklung“ hat „Release“
- **Wenn** `tk` „Review“ setzt, `mi` mit ihrem API-Key „Review“ setzt oder `tk` auf „Geheim“ einen Termin setzt
- **Dann** antwortet die API 403 `recht.fehlt`, 403 `anmeldung.sitzung-erforderlich` bzw. 404 `board.nicht-gefunden`
- **Und** die Termine beider Boards sind unverändert

**Szenario: Superadmin auf fremdem Board**
- **Gegeben** der Superadmin hat auf „Entwicklung“ kein Recht
- **Wenn** er „Review“ am 2026-12-01 setzt
- **Dann** antwortet die API 201, und `jb` liest „Review“

### US-2

**Kopie trägt die Termine** (F0093)

Als Administratorin möchte ich, dass ein dupliziertes Board die Termine seiner Vorlage mitbringt, damit ich Releases und Reviews nicht für jedes neue Board neu eintragen muss.

**Szenario: Kopie trägt die Einstellung**
- **Gegeben** „Entwicklung“ hat „Release“ (2026-12-15) und „Review“ (2026-12-01), „Betrieb“ hat keinen Termin
- **Wenn** `mi` beide Boards dupliziert
- **Dann** hat die Kopie von „Entwicklung“ „Release“ und „Review“ mit denselben fünf Werten und eigenen Ids, die Kopie von „Betrieb“ keinen Termin
- **Und** ändert `mi` „Release“ in der Kopie, bleibt „Release“ in „Entwicklung“ unverändert

### US-3

**Termine im Reiter „Termine“ pflegen** (F0094)

Als Administratorin möchte ich die Termine meines Boards in „Einrichten“ sehen, anlegen, ändern und entfernen und die Linie vor dem Speichern sehen, damit ich sie ohne API pflegen kann und weiß, wie sie im Bericht aussehen.

**Szenario: Liste**
- **Gegeben** „Entwicklung“ hat „Review“ am 01.12.2026 und „Release“ am 15.12.2026, heute ist der 12.12.2026
- **Wenn** `mi` „Einrichten · Termine“ öffnet
- **Dann** sieht sie „Review“, dann „Release“, je mit Name, Datum im Format 15.12.2026, Farbe mit ihrem Namen, Linienprobe und Stärke
- **Und** „Review“ ist als vergangen markiert, „Release“ nicht

**Szenario: Anlegen mit Vorschau**
- **Gegeben** dieselbe Lage
- **Wenn** `mi` „Jahresende“ am 31.12.2026 in `blue`, `gepunktet`, `mittel` eingibt und speichert
- **Dann** zeigte die Vorschau vor dem Speichern eine blaue, gepunktete, mittelstarke Linie
- **Und** nach der Antwort steht „Jahresende“ als dritter Termin in der Liste

**Szenario: Inzwischen geändert**
- **Gegeben** `mi` hat „Release“ zum Ändern geöffnet, und `ra` hat „Release“ inzwischen auf den 19.12.2026 verschoben
- **Wenn** `mi` ihre Änderung speichert
- **Dann** sagt die Seite, dass der Termin inzwischen geändert wurde, und bietet den neuen Stand an
- **Und** „Release“ steht weiter am 19.12.2026

**Szenario: Obergrenze erreicht**
- **Gegeben** „Entwicklung“ hat 20 Termine
- **Wenn** `mi` „Einrichten · Termine“ öffnet
- **Dann** bietet die Seite kein Anlegen an und sagt, dass höchstens 20 Termine möglich sind

**Szenario: Live**
- **Gegeben** `ra` hat „Einrichten · Termine“ von „Entwicklung“ offen
- **Wenn** `mi` „Jahresende“ anlegt
- **Dann** erscheint „Jahresende“ bei `ra` ohne Neuladen

**Szenario: Kein Zugang ohne Administratorrecht**
- **Gegeben** `tk` darf „Entwicklung“ bearbeiten
- **Wenn** `tk` „Einrichten“ öffnet oder die Adresse von „Einrichten · Termine“ direkt aufruft
- **Dann** sieht er keinen Zugang „Termine“ bzw. die Meldung „kein Recht“ mit einem Weg zurück zum Board

## Funktionale Anforderungen
- Ein Board hat 0 bis 20 Termine; jeder Termin hat Name, Kalendertag, Farbe, Linie und Stärke.
- Der Name ist ein Einzeiler aus 1–100 Zeichen und je Board ohne Rücksicht auf Groß- und Kleinschreibung eindeutig.
- Der Kalendertag liegt zwischen dem 01.01.2000 und dem 31.12.2100; Tage vor heute sind erlaubt.
- Die Farbe ist eine der 16 Palettenfarben; die Linie ist `durchgezogen`, `gestrichelt` oder `gepunktet`; die Stärke ist `duenn`, `mittel` oder `dick`.
- Setzen, Ändern und Entfernen sind je Termin eigene Handlungen; nur ein Administrator des Boards oder der Superadmin darf sie, nur mit Sitzung, nie mit API-Key.
- Eine Änderung gilt nur gegen den zuletzt gesehenen Stand des Termins; ein veralteter Stand wird abgewiesen, nie still überschrieben.
- Jeder, der das Board sieht, liest seine Termine nach Datum, dann Name — auch Eingeladene und Agenten mit API-Key.
- Eine Kopie des Boards trägt dieselben Termine mit eigenen Ids.
- Jedes Setzen, Ändern und Entfernen ist ein Ereignis im Verlauf des Boards und weckt offene Sichten; eine Änderung ohne neue Werte ist keines.

## Nicht-funktionale Anforderungen
- Sicherheit: Abweisungsfolge Sitzung → Pfad → Sichtbarkeit (404) → Recht (403) → Körper → Werte (400) → Termin (404) → Stand, Name, Obergrenze (409), keine Abweisung schreibt oder weckt; ein Termin wird nur im Board des Pfads gefunden (die Id eines Termins von „Betrieb“ ist auf „Entwicklung“ unbekannt); der Weckruf trägt weder Name noch Id des Termins; der Name erscheint in der Oberfläche nur als Text; die Farbe gelangt nie als freier Wert in die Darstellung.
- Nebenläufigkeit: gleichzeitiges Setzen am Board mit 19 Terminen ergibt genau 20; zwei gleichzeitige Änderungen desselben Termins mit demselben Stand ergeben genau eine Änderung und eine Abweisung; nichts verklemmt.
- Performance: das Lesen der Termine eines Boards ist eine Abfrage, unabhängig von der Zahl der Termine (Abfragezähler 1 bei 0, 1, 20 Terminen); das Boardlesen bleibt unverändert.
- Benutzerfreundlichkeit: Reiter bei 360 px ohne waagrechtes Scrollen, hell und dunkel mit Kontrast 4,5:1, per Tastatur bedienbar (auch das Datum); Farbe nie als einziges Unterscheidungsmerkmal (Farbname, Linienart).

## Akzeptanzkriterien

### Termine über die API setzen, ändern, entfernen und lesen (F0093)
- [x] Gegeben „Entwicklung“ ohne Termine, wenn `mi` mit Sitzung „Release“ am 2026-12-15 in `red`, `gestrichelt`, `dick` setzt, dann antwortet die API 201 mit diesen Werten und `version` 1, und das Lesen der Termine liefert für `mi`, `tk`, `jb` und mit dem API-Key von `mi` genau diesen Termin mit allen fünf Werten.
- [x] Gegeben „Release“ am 2026-12-15, wenn `mi` „Jahresende“ (2026-12-31) und „Abnahme“ (2026-12-15) setzt, dann lautet die gelesene Folge „Abnahme“, „Release“, „Jahresende“.
- [x] Gegeben heute der 12.12.2026, wenn `mi` „Review“ am 2026-12-01 setzt, dann antwortet die API 201; 2000-01-01 und 2100-12-31 gelten ebenso, 1999-12-31, 2101-01-01, 2026-02-30, `2026-12-15T10:00` und `15.12.2026` werden mit 400 `termin.datum-ungueltig` abgewiesen.
- [x] Gegeben „Release“ mit `version` 1, wenn `mi` mit `version` 1 auf den 2026-12-19 ändert, dann 200 mit `version` 2; ändert `ra` danach mit `version` 1, dann 409 `termin.veraltet`, und „Release“ bleibt am 2026-12-19 in `red`.
- [x] Gegeben „Release“ mit `version` 2, wenn `mi` ihn mit `version` 2 und denselben fünf Werten ändert, dann 200 mit `version` 2, ohne Ereignis und ohne Weckruf.
- [x] Gegeben „Release“ und „Review“, wenn `mi` „Release“ in „RELEASE“ umbenennt, dann 200; benennt sie ihn in „review“ um, dann 409 `termin.name-vergeben`.
- [x] Gegeben nur „Release“, wenn `mi` ihn entfernt und noch einmal entfernt, dann 204, danach 404 `termin.nicht-gefunden`, und die Liste ist leer.
- [x] Gegeben 20 Termine, wenn `mi` einen 21. setzt, dann 409 `termin.zu-viele`, und es bleiben 20; nach dem Entfernen eines Termins gelingt das Setzen wieder (19 + 1 = 20).
- [x] Gegeben 19 Termine, wenn `mi` und `ra` gleichzeitig je einen Termin setzen, dann antwortet genau einer 201 und einer 409 `termin.zu-viele`, und es sind 20 Termine.
- [x] Gegeben „Release“ mit `version` 1, wenn `mi` und `ra` gleichzeitig mit `version` 1 ändern, dann antwortet genau einer 200 und einer 409 `termin.veraltet`, in beiden Reihenfolgen.
- [x] Gegeben „Release“ auf „Entwicklung“, wenn `mi` auf „Entwicklung“ „release“ und auf „Betrieb“ „Release“ setzt, dann 409 `termin.name-vergeben` bzw. 201.
- [x] Gegeben ein Name aus 100 Zeichen, wenn `mi` ihn setzt, dann 201; mit 101 Zeichen 400 `termin.name-zu-lang`, nur aus Leerzeichen 400 `termin.name-leer`, mit einem Steuerzeichen 400 `termin.name-ungueltig`.
- [x] Gegeben „Entwicklung“ ohne Termine, wenn `mi` Farbe `#ff0000`, Linie `wellig` oder Stärke `fett` sendet, dann 400 `termin.farbe-ungueltig`, `termin.linie-ungueltig` bzw. `termin.staerke-ungueltig`; mit Farbe `#ff0000` und Datum `15.12.2026` zugleich 400 `termin.datum-ungueltig` (Datum wird vor Farbe geprüft); in keinem Fall entsteht ein Termin.
- [x] Gegeben „Entwicklung“ ohne Termine, wenn `mi` einen Körper über 2 KiB, kein JSON oder ein unbekanntes Feld sendet, dann 400 `anfrage.ungueltig`, und es entsteht kein Termin.
- [x] Gegeben „Release“ auf „Entwicklung“, wenn `tk` oder `jb` setzt, ändert oder entfernt, dann 403 `recht.fehlt`; mit dem API-Key von `mi` 403 `anmeldung.sitzung-erforderlich`, auch bei unbekanntem Board; `tk` auf „Geheim“ 404 `board.nicht-gefunden`; in keinem Fall ändert sich ein Termin.
- [x] Gegeben „Altprojekt“ (archiviert) mit „Release“, wenn `mi` oder der Superadmin dort einen Termin setzt, ändert oder entfernt, dann 404 `board.nicht-gefunden`, und „Release“ bleibt.
- [x] Gegeben der Superadmin ohne Recht auf „Entwicklung“, wenn er „Review“ setzt, dann 201, und `jb` liest „Review“.
- [x] Gegeben „Termin A“ auf „Betrieb“, wenn `mi` seine Id auf „Entwicklung“ ändert oder entfernt, dann 404 `termin.nicht-gefunden`, und „Termin A“ bleibt unverändert; eine Id wie `abc` oder mit 10 Ziffern ergibt 400 `termin.id-ungueltig`.
- [x] Gegeben „Geheim“ mit „Release“, wenn `tk` die Termine von „Geheim“ liest, dann 404 `board.nicht-gefunden` — dieselbe Antwort wie für ein Board, das es nicht gibt.
- [x] Gegeben „Release“ wird gesetzt, geändert und entfernt, wenn eine offene Sicht des Boards den Strom liest, dann kommt je Handlung ein Weckruf, der weder „Release“ noch die Id des Termins enthält, und der Verlauf hat je Handlung genau einen Eintrag.

### Kopie trägt die Termine (F0093)
- [x] Gegeben „Entwicklung“ mit „Release“ (2026-12-15) und „Review“ (2026-12-01) und „Betrieb“ ohne Termin, wenn `mi` beide dupliziert, dann trägt die Kopie von „Entwicklung“ beide Termine mit denselben fünf Werten und eigenen Ids, die Kopie von „Betrieb“ keinen (Kopie trägt die Einstellung).
- [x] Gegeben die Kopie von „Entwicklung“, wenn `mi` dort „Release“ ändert oder entfernt, dann ist „Release“ in „Entwicklung“ unverändert.
- [x] Gegeben „Entwicklung“ mit 20 Terminen, wenn `mi` es dupliziert, dann trägt die Kopie 20 Termine.

### Reiter „Termine“ in „Einrichten“ (F0094)
- [x] Gegeben „Review“ (01.12.2026) und „Release“ (15.12.2026) bei heute 12.12.2026, wenn `mi` „Einrichten · Termine“ öffnet, dann sieht sie „Review“, dann „Release“ mit Name, Datum, Farbe mit Namen, Linienprobe und Stärke, „Review“ als vergangen markiert; ein Termin am 12.12.2026 gilt nicht als vergangen.
- [x] Gegeben keine Termine, wenn `mi` die Seite öffnet, dann sagt sie, dass es noch keine Termine gibt, und bietet das Anlegen an.
- [x] Gegeben `mi` gibt „Jahresende“ am 31.12.2026 in `blue`, `gepunktet`, `mittel` ein, wenn sie Farbe, Linie oder Stärke wechselt, dann folgt die Vorschau jedem Wechsel vor dem Speichern; nach dem Speichern steht „Jahresende“ mit dem Stand der Antwort in der Liste.
- [ ] Gegeben jede der 16 × 3 × 3 = 144 Kombinationen aus Farbe, Linie und Stärke, wenn die Vorschau sie zeigt, dann hat jede eine eigene Darstellung, und die Linienarten sind auch ohne Farbe unterscheidbar.
- [ ] Gegeben `mi` speichert, wenn die Antwort noch aussteht, dann ändert sich die Liste nicht, und ein zweites Speichern sendet nichts.
- [x] Gegeben `ra` hat „Release“ inzwischen geändert, wenn `mi` ihre Änderung speichert, dann sagt die Seite das und bietet den neuen Stand an, und „Release“ behält die Werte von `ra`.
- [x] Gegeben ein leerer Name, ein schon vergebener Name oder ein Datum außerhalb 2000–2100, wenn `mi` speichert, dann steht die Meldung in Worten am Feld, und ihre Eingabe bleibt.
- [ ] Gegeben 20 Termine, wenn `mi` die Seite öffnet, dann bietet sie kein Anlegen an und sagt, dass höchstens 20 Termine möglich sind; hat ein anderer Administrator den 20. gerade gesetzt, sagt die Seite es nach dem Speichern und zeigt den neuen Stand.
- [x] Gegeben `mi` entfernt „Review“, wenn sie die Nachfrage abbricht, dann bleibt „Review“; bestätigt sie, verschwindet „Review“ mit der Antwort.
- [x] Gegeben `ra` hat die Seite offen, wenn `mi` einen Termin anlegt, ändert oder entfernt, dann zeigt die Seite von `ra` den neuen Stand ohne Neuladen.
- [x] Gegeben `tk` (bearbeiten) und `jb` (eingeladen), wenn sie „Einrichten“ öffnen bzw. die Adresse von „Einrichten · Termine“ direkt aufrufen, dann gibt es keinen Zugang „Termine“ bzw. „kein Recht“ mit Weg zurück zum Board.
- [x] Gegeben ein Termin mit dem Namen `<b>x</b>`, wenn die Seite ihn zeigt, dann erscheint der Name als Text.
- [ ] Gegeben 360 px Breite, hell und dunkel, wenn `mi` die Seite per Tastatur bedient, dann ist alles — auch das Datum — ohne waagrechtes Scrollen erreichbar und mit Kontrast 4,5:1 lesbar.

## Betroffene Verzeichnisstruktur
Logik im Themenordner `Source/KanbanE.BL/Boards/Termine/` (A00137: je Handlung ein Interactor, Repository als einziger Schreiber von `dbo.BoardTermin`, Lesestelle `Boardtermine`, Wertregeln); Migration in `Source/KanbanE.BL/Migrationen/` (nächste freie Nummer über alle Zweige zum Bauzeitpunkt); Kopierschritt über `Source/KanbanE.BL/Boardkopie/Boardteile.cs`; Web-Adapter in `Source/KanbanE.Web/Boards/`; Oberfläche in `Source/KanbanE.Web/wwwroot/` (`board-termine.js`/`.css` neben `board-spalten.js`, geteilte Tabelle `termin-linie.js`); Tests spiegeln die Themenordner in `KanbanE.BL.Tests`, `KanbanE.BL.IntegrationTests`, `KanbanE.AcceptanceTests`.

## Technische Überlegungen

### Ablauf
1. **Setzen / Ändern / Entfernen** (ADR-0084 Entscheidungen 2, 3, 5)
   - 1.1 Sitzung (Key → 403 `anmeldung.sitzung-erforderlich` in der Middleware, vor Pfad und Board) → Pfad: `slug`, `id` nur Ziffern, 1–9 Stellen (sonst 400 `termin.id-ungueltig` vor jeder Abfrage)
   - 1.2 Sicht und Recht über den `Boardeinstellungszugang` (karte/77; solange nicht auf `main`: `Spaltenzugang`) → 404 / 403
   - 1.3 Körper (2 KiB, ein JSON-Objekt, nur bekannte Felder) → 400 `anfrage.ungueltig`; Werte in fester Folge Name, Datum, Farbe, Linie, Stärke, Version → 400 `termin.*`
   - 1.4 Transaktion: Boardzeile `UPDLOCK, ROWLOCK`, Recht und Boardzustand unter der Sperre erneut lesen; Termin nur mit `BoardId` suchen → 404 `termin.nicht-gefunden`; Version → 409 `termin.veraltet`; Name (NFC, `OrdinalIgnoreCase` in C#, eigener Termin ausgenommen) → 409 `termin.name-vergeben`; beim Setzen `COUNT(*)` je Board → 409 `termin.zu-viele`
   - 1.5 Schreiben; nur bei Änderung ein Ereignis `board.termin-gesetzt|-geaendert|-entfernt` mit `terminId`, Commit, Weckruf ohne Inhalt, Protokollzeile ohne Name
2. **Lesen** (Entscheidung 4): `GET /api/boards/{slug}/termine` → `Boardtermine.LiesAsync(boardId)`, eine Anweisung `ORDER BY Datum, Name`; für jeden Sehenden, auch mit Key
3. **Duplizieren** (Entscheidung 6): `Boardteile`-Eintrag, `TermineKopierenAsync` als eine `INSERT … SELECT`, neue Ids, `version` 1
4. **Reiter** (Entscheidung 8): Liste aus dem Lese-Weg, Formular mit Vorschau über `termin-linie.js`, Zustand nach jeder Antwort, Nachladen bei `board.termin-*`

### Grobentwurf

**Wichtige Einstiegsstellen:** `GET|POST /api/boards/{slug}/termine`, `PUT|DELETE /api/boards/{slug}/termine/{id}`; Reiter „Termine“ unter „Einrichten“ (D0008); Strom-Weckrufe `board.termin-*`; `Boardteile` (Duplizieren).

**Vorplanung** (Bubbles der WBS, B1306–B1319 — welche es am Ende werden, entscheidet der entwickler):
- F0093: Migration (B1306) · Wertregeln (B1307) · Lesestelle (B1308) · `TerminAnlegen` mit Wettlauf an der Obergrenze (B1309) · `TerminAendern` mit Wettlauf an der Version (B1310) · `TerminEntfernen` (B1311) · Ereignisse, Weckruf, Protokoll (B1312) · Endpunkte samt Beschreibung und Abweisungsfolge (B1313) · Duplizieren (B1314)
- F0094: Reiter mit Liste (B1315) · Linientabelle und Vorschau (B1316) · Formular anlegen und ändern (B1317) · Entfernen mit Bestätigung (B1318) · Nachladen bei Weckruf (B1319)

Klassen nach A00137:
- `TerminAnlegen`, `TerminAendern`, `TerminEntfernen` (Interactor je Handlung) — Ergebnis als geschlossene Menge `Angelegt | Geaendert | Unveraendert | Entfernt | KeinRecht | BoardUnbekannt | TerminUnbekannt | WertUngueltig | Veraltet | NameVergeben | ZuViele`.
- `Boardtermine` (Lesestelle) — `LiesAsync(boardId)` → `Terminliste` (benannte Collection).
- `BoardTerminRepository` (Ressourcenzugriff) — einziger Schreiber von `dbo.BoardTermin`; `TermineKopierenAsync`.
- `Terminname`, `Termindatum`, `Terminfarbe`, `Terminlinie`, `Terminstaerke` (Wertregeln) → `Termineingabe` (DTO, immutable).

Artboard (Quelle der Darstellung, keine Kriterien): `Dokumentation/Wireframes/D0008.dc.html` — Abschnitt „Einrichten · Termine“ fehlt (bisher nur deaktivierter Eintrag „Termine“ in der Leiste); der gestalter zeichnet ihn vor dem Bau von F0094 nach dem Rahmen PO #79 (5), Freigabe product-owner. Vorlage `Dokumentation/Auftrag/Wireframes/BoardEinrichten.html` (Reiter „Termine“).

### Änderungen an bestehenden Klassen
- `Boardteile` (Eintrag `dbo.BoardTermin`); `Strommeldung.ZusatzfelderJeArt` (drei Arten ohne Zusatzfelder); Pfadwertregeln A00130 (`{id}` unter `/api/boards/{slug}/termine`); Leiste „Einrichten“ in der Oberfläche (Eintrag „Termine“ aktiv für Administrator und Superadmin).

## Tests
Nach Skill `test-pyramide`: Modultests für die Wertregeln und die Linientabelle (Abtastung aller 144 Kombinationen); Integration gegen SQL Server für Migration, Lesestelle (Abfragezähler), Interactors, Duplizieren mit Wächter und die beiden Wettläufe mit Haken (beide Reihenfolgen, Mutanten ohne Sperre bzw. ohne Versionsprüfung); Akzeptanz über den API-Treiber für Wege, Abweisungsfolge, Zugangsgrenze und Fehlerform (alle Kriterien von F0093); Modultests mit verzögert antwortendem Fake für Formular und Entfernen; Browser-E2E nur für Darstellung, Recht, Breite, Theme und Live-Nachladen (F0094) — kein Hot Path.

Ebene je Kriterium (Vorschlag planer): F0093 Akzeptanz (API-Treiber) bis auf die Wettläufe (Integration mit Haken) und den Weckruf (Integration am Verteiler); F0094 Modultest (Treiber in-process) für Vorschau, Senden, Meldungen, Obergrenze, Entfernen; Browser für Liste und Markierung „vergangen“, Recht, Live, `<b>x</b>`, 360 px, hell/dunkel.

## Abhängigkeiten
- Abhängig von: I0050 Board ansehen (grün), I0084 Board duplizieren (grün), I0075 Spalten einrichten (`Spaltenzugang` auf `main`, grün); `Boardeinstellungszugang` aus I0077 (karte/77, noch nicht auf `main`); innerhalb: F0094 braucht F0093.
- Vor dem Bau von F0093: Angriffsmatrix (security-reviewer, Label `sicherheit`) — Eckpunkte unter „Offene Fragen“; ihre Entscheidungen werden Kriterien dieser Anforderung.
- Vor dem Bau von F0094: Artboard D0008 „Einrichten · Termine“ (gestalter, Freigabe product-owner).
- Blockiert: I0145 Termine in Wie lange noch (braucht zusätzlich I0143, rot) — liest `Boardtermine.LiesAsync` und `termin-linie.js`.

## Offene Fragen
- PO #79 (1)–(4) entschieden (Obergrenze 20, nur Palette, Vergangenheit erlaubt, Kriterium geteilt); die Kriterien folgen ihnen.
- Glossar: „Termin“ — fachspezialist (Empfehlung in der WBS).
- Eckpunkte für die Angriffsmatrix (security-reviewer, vor dem Bau von F0093), aus A00137: Key an allen drei Schreibwegen (403 vor Pfad und Board), Key liest; Eingeladener, Bearbeiter, Superadmin auf fremdem Board; nicht sichtbares, archiviertes, gelöschtes Board (404 ohne Orakel); Id in Pfad-Randformen und Id eines fremden Boards; Name mit Markup und Steuerzeichen; Datum und Farbe in Randformen; 20/21 Termine im Wettlauf; zwei Sitzungen auf einem Termin; Wettlauf Ändern gegen Duplizieren; Weckruf ohne Name und Id.

## Manuelle Vorbereitungstätigkeiten
- keine

## Manuelle Nachbereitungstätigkeiten
- keine

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute kennt kanbanE keine Termine: „Wie lange noch“ kann keine Linie für das Release ziehen, weil nirgends steht, wann das Release ist, und ein Agent, der eine Prognose rechnet, hat keinen Stichtag. Weil der Termin als eigene Zeile je Board mit Id und Version gespeichert und über einen eigenen Lese-Weg für jeden Sehenden ausgeliefert wird, lesen Mensch, Agent und später der Bericht dieselbe Liste, und zwei Administratoren überschreiben einander nicht still. Weil nur ein Administrator mit Sitzung schreiben darf, bleibt das Zielbild „Agenten ändern keine Board-Einstellungen“ gewahrt. Die geteilte Linientabelle sorgt dafür, dass die Vorschau im Reiter genau die Linie zeigt, die I0145 zeichnet — so ist diese Anforderung der Hebel, ohne den I0145 nichts zu zeichnen hätte, und sie ist ohne I0143 abnehmbar.

## Missing-Docs
- Ob die Markierung „vergangen“ den heutigen Kalendertag des Browsers oder des Servers meint, legt keine Quelle fest; gewählt ist die Ortszeit des Browsers (Leitplanke 5: Datumsangaben in Ortszeit) — ein Server in anderer Zeitzone ist im LAN-Betrieb nicht vorgesehen.

## Notizen

**Verworfene Alternativen** (ADR-0084 Entscheidungen 1, 2, 4): JSON-Spalte am Board (verlorene Änderungen zweier Administratoren, Wächter der Kopie blind); Instanz-Vorgabe mit Wahl je Board (Termine sind je Board); Termine als Aufgaben (zählten in Spalten und Prognose mit); Liste ersetzen per `PUT` (verlorene Änderungen); je Feld ein Weg (fünf Ereignisarten für ein Formular); Termine im Boardlesen (heißer Pfad trägt Daten, die nur Einrichten und Berichte brauchen).

**Schnitt** (planer #79): zwei Slices nach „Schnittstellen“ — F0093 Kern über die API samt Kopie (erfüllt das Fertig-Kriterium von I0079 ohne Oberfläche, für Agenten und Skripte für sich nützlich), F0094 Reiter (Administrator, D0008). Ändern und Entfernen bleiben in F0093: ohne sie wäre ein Tippfehler im Datum nur über ein zweites Board heilbar, und der Wettlauf an der Version gehört zur Zusage „nichts geht verloren“. Verworfen: eigener Slice „Kopie“ (der Wächter aus ADR-0066 wird rot, sobald die Tabelle ohne `Boardteile`-Eintrag entsteht).

Umfang (Zählung aus der WBS): F0093 9 Bubbles (6 mit Aufwand `2`, 3 mit `2-4`), F0094 5 Bubbles (3 mit `2`, 2 mit `2-4`) — 14 Bubbles, gezählt; Bandbreite 28–38 Stunden aus den Bubble-Aufwänden (Richtwert, ungemessen). Nicht enthalten: Artboard D0008, Angriffsmatrix, Reviews.
