# ADR-0084: Termine des Boards — Tabelle je Termin mit Id, ein Weg je Handlung, nur Administrator mit Sitzung, eigener Lese-Weg für jeden, der das Board sieht, Farbe aus der Palette, Linie und Stärke als festes Wort, Obergrenze 20, Version gegen verlorene Änderung

**Status**: Akzeptiert — die Fragen 1 bis 3 unten gelten nach Empfehlung bis zur Antwort des PO **Teilweise überholt durch ADR-0101**: „nur mit Sitzung“ gilt für Schreiben seit ADR-0101 (I0046) für den Key als eigene Person nicht mehr, ein Agent bleibt gesperrt.
**Datum**: 2026-12-12
**Entscheider**: Claude (autonom, architekt, Auftrag Director, Karte #79 I0079, Lauf 79-architekt-1)
**Kontext-Anforderung**: — (WBS I0079 „Termine setzen“, D0008; DoD aus ADR-0066 Entscheidung 4; Vision/Auftrag: Termine als Linien in „Wie lange noch“)
**Erprobt durch**: nichts gebaut (Auftrag: kein Build); Bestand am Quelltext von `karte/79` (= `main`) gelesen. Vermutung, die der erste Bau-Test belegt: gleichzeitiges Anlegen des 20. und 21. Termins und gleichzeitiges Ändern desselben Termins aus zwei Sitzungen verlieren nichts und verklemmen nicht (Entscheidung 5).
**Ergänzt**: ADR-0049 (Verweise per Id), ADR-0052 (Einzeiler), ADR-0064 (nur Sitzung), ADR-0066 (Kopierschritt, Wächter), ADR-0071 (Board löschen), ADR-0073 (Fehlerform), ADR-0078 (Zugang, Namensregel, Obergrenze, Abweisungsfolge). Parallel: ADR-0082 (Klassen, Karte #77) und ADR-0083 (Anwendungen, Karte #78) — gleicher Zugangsbaustein `Boardeinstellungszugang`, gleiche Weckruf-Regel, gleicher Bereich „Einrichten“.

## Kontext

Kriterium (WBS I0079): Gegeben ein Administrator, wenn er den Termin „Release“ mit Datum, Farbe, Linie und Stärke setzt, dann liest die API ihn zurück, und „Wie lange noch“ zeichnet ihn als Linie. Eine Kopie des Boards (I0084) trägt dieselben Termine. Auftrag: Termine (Name, Datum, Farbe, Linie, Stärke) als Linien im Diagramm, je Spalte die Wahrscheinlichkeit, den Termin zu halten; nur ein Administrator setzt sie; ein Agent ändert sie nie (I0046).

**Bestand** (`main`, gelesen 2026-12-12):

| Frage | Befund | Fundstelle |
|---|---|---|
| Termine | gibt es nicht: keine Tabelle, kein Weg, kein Typ; das Wort steht nur in Vision, WBS und `D00001-board.md` („später“) | `Source/`, `Dokumentation/` |
| „Wie lange noch“ | **nicht gebaut**: weder Prognose noch Diagramm noch Berichtsseite; I0143 (Prognose) ist rot, I0145 „Termine in Wie lange noch“ **braucht I0143 und I0079** | WBS Z. 1317–1319; kein Treffer „Prognose“ in `Source/` |
| Vorlage | `Bericht.html` („Wie lange noch“) hat den Knopf „Termine …“; `BoardEinrichten.html` hat den Eintrag „Termine“ in „Einrichten“; D0008 hat **keinen** Termine-Abschnitt, D0016 hat kein Artboard | `Dokumentation/Auftrag/Wireframes/`, `Dokumentation/Wireframes/` |
| Farbe | `Farbpalette` (16 Namen, auch von `Signalfarbe`); Klassen erlauben zusätzlich `#rrggbb` mit Kontrastprobe gegen die Kartenfläche (A00088) — für eine **Linie auf dem Diagrammgrund** gilt eine andere Probe (Nicht-Text 3:1), und dafür gibt es keinen Wert | `Farbpalette.cs`, A00088 |
| Zugang | `Spaltenzugang`, ab ADR-0082 `Boardeinstellungszugang` (Sitzung → sichtbar 404 → Stufe 403 → Sperre der Boardzeile → Recht unter der Sperre) | ADR-0078 Entscheidung 8, ADR-0082 Entscheidung 5 |
| Kopie | `Boardteile` (Wächter): jede Boardtabelle ist `KopierterBoardteil` oder `NichtKopiert` mit `BleibtBeimLoeschenWeil` | `Boardteile.cs` |
| Namen | `Fremdtext.Einzeiler`, 1–100 Codepunkte, Eindeutigkeit in C# mit `OrdinalIgnoreCase` unter der Boardsperre (Spalten, ADR-0078) | ADR-0078 |

**Kräfte / Szenarien (mit Maß)**:
1. **Nichts geht verloren** — zwei Administratoren ändern denselben Termin aus zwei Sitzungen; der zweite Schreiber mit altem Stand wird mit 409 abgewiesen, keiner überschreibt still (Probe: zwei Sitzungen, beide Reihenfolgen, 0 stille Überschreibungen).
2. **Grenze hält unter Last** — k gleichzeitige Anlegeversuche am Board mit 19 Terminen ergeben genau 20 Zeilen, die übrigen 409 (Probe: Wettlauf, 0 Verklemmungen).
3. **Kein Orakel, keine Fremdeinrichtung** — wer das Board nicht sieht, erfährt weder Termine noch ihr Fehlen noch die Id eines Termins; wer es nur sieht, ändert nichts; ein Agent liest, ändert nie (Probe: Angriffsmatrix).
4. **Kopie trägt die Einstellung** — die Kopie hat dieselben Termine mit eigenen Ids, Änderung an der Kopie berührt das Original nicht (Probe: Akzeptanzzeile „Kopie trägt die Einstellung“, Wächter).
5. **Eine Wahrheit für das Zeichnen** — Einrichtungsseite und „Wie lange noch“ lesen dieselbe Stelle und dieselben Linienstile (Probe: Allquantor über alle Wertkombinationen aus Farbe × Linie × Stärke, keine ohne Darstellung).
6. **Lesbar ohne Farbe** — zwei Termine gleicher Farbe sind im Diagramm an Name und Linienart zu unterscheiden (Probe: Browser-Probe mit Graustufenfilter in I0145; hier: die Wertemenge hat drei Linienarten).

## Optionen

### Entscheidung 1 — Datenmodell

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Tabelle `dbo.BoardTermin (Id IDENTITY PK, BoardId FK, Name, Datum DATE, Farbe, Linie, Staerke, Version, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)`, Index `(BoardId, Datum, Id)`.** Gewählt | mehrere je Board (Vision: „Termine“, je Spalte eine Wahrscheinlichkeit je Termin); eine Zeile je Termin, Wertregeln im Schema (`CHECK` für Linie, Stärke, Farbe); die Id bleibt beim Umbenennen und Verschieben des Datums; eine Zeile gehört genau einem Board, also keine Wahltabelle wie bei Klassen | eine Migration; ein Boardteil mehr |
| B | Eine Textspalte am Board (JSON-Liste) | keine Tabelle, ein Lesen | Wertregeln nur im Code; zwei Administratoren überschreiben einander die ganze Liste (Szenario 1 unlösbar); die Kopie wäre ein Textkopieren, der Wächter sähe nichts |
| C | Termine als Instanz-Vorgabe mit Wahl je Board (Muster Klassen) | ein Termin für mehrere Boards („Release“ gemeinsam) | Termine sind **je Board** (Vision, Kriterium, Kopie „trägt dieselben“); eine Instanzliste schüfe Datenhoheit ohne Bedarf und ein Recht auf Instanzebene |
| D | Termine als Aufgaben mit Fälligkeit | kein neuer Typ | vermischt Arbeit mit Einstellung; Termine zählten in Spalten, Burndown und Prognose mit; Rechtefrage (Bearbeiter) falsch |

**Festlegungen zu A**: Besitzer ist das Board-Topic **`KanbanE.BL/Boards/Termine`** (Einstellung des Boards wie `Boards/Spalten`, `Boards/Info`). `Datum` ist ein Kalendertag (`DATE`, ohne Uhrzeit und Zeitzone); Vergangenes ist erlaubt (Frage 3), Bereich 2000-01-01 bis 2100-12-31, sonst `400 termin.datum-ungueltig`. **Name**: Einzeiler nach `Fremdtext.Einzeiler`, 1–100 Codepunkte, je Board eindeutig nach NFC, getrimmt, `OrdinalIgnoreCase` in C# unter der Boardsperre (nie über die Kollation). **Farbe**: Name aus der 16er-`Farbpalette`, **kein** `#rrggbb` (Frage 2). **Linie**: `durchgezogen | gestrichelt | gepunktet`. **Stärke**: `duenn | mittel | dick` (die Oberfläche bildet sie auf Pixel ab; die API kennt keine Pixel). Migration: nächste freie Nummer zum Bauzeitpunkt **über alle Zweige** (`karte/77` nimmt `0039`; `karte/78` prüfen), nur `CREATE TABLE` mit `CHECK`-Einschränkungen, **kein Rückfüllen**: bestehende Boards haben keine Termine. Entfernen löscht die Zeile (Termine tragen keine Historie, an der Berichte verankern; das Ereignis hält die Id).

### Entscheidung 2 — Wege

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | `PUT /api/boards/{slug}/termine {termine: [...]}` ersetzt die Liste | ein Aufruf je Formular | zwei Administratoren überschreiben einander (Szenario 1); Ereignis je Änderung muss gerechnet werden |
| **B** | **`POST /api/boards/{slug}/termine` legt an, `PUT …/termine/{id}` ändert alle Felder (mit `version`), `DELETE …/termine/{id}` entfernt; je Handlung ein Weg.** Gewählt | Handlungen vertauschen sich (zwei Anlegen am selben Board gehen beide durch); ein Ereignis je Handlung; die Version fängt dieselbe Zeile ab; ein Termin ist ein Ding mit Adresse | drei Wege statt einem |
| C | je Feld ein `PUT` (Datum, Farbe, …) | kleine Körper | fünf Wege und fünf Ereignisarten für ein Formular, das den Termin als Ganzes speichert |

**Gewählt B.** Körper (2 KiB, ein JSON-Objekt, unbekannte Felder `400 anfrage.ungueltig`): `{name, datum, farbe, linie, staerke}`, beim `PUT` zusätzlich `version` (ganze Zahl). `datum` als Text `yyyy-MM-dd` **streng** (kein Zeitanteil, kein anderes Format). Antworten: `POST` → `201` mit dem Termin; `PUT` → `200` mit dem Termin (`version` + 1); `DELETE` → `204`, ohne Körper (nicht leer: `400 anfrage.ungueltig`). Ein `PUT` ohne Änderung der Werte schreibt nichts, zählt `version` nicht hoch und meldet nichts. Zweiter `DELETE` oder fremde Id: `404 termin.nicht-gefunden`. Termin als JSON: `{id, name, datum, farbe, linie, staerke, version}`.

### Entscheidung 3 — Recht, Zugang, Abweisungsfolge

Nur Sitzung, nur Administrator des Boards oder Superadmin; **kein** `.AuchMitKey()` (ADR-0064; I0046 ist der Wortlaut: Termine ändern ist für einen Agenten 403, bevor der Rumpf gelesen wird; handelt derselbe Key als sein Benutzer selbst, gelingt es über die Sitzung). Zugang: `Boardeinstellungszugang` (ADR-0082; ist er beim Bau noch `Spaltenzugang`, ruft I0079 den, nicht eine Kopie). Folge:

401 → Key `403 anmeldung.sitzung-erforderlich` (Middleware, vor Pfad und Board) → Pfad (`slug`; `id` als Text, nur Ziffern, 1–9 Stellen, sonst `400 termin.id-ungueltig` vor jeder Abfrage; Punktsegmente nach A00129/A00130) → Board nicht sichtbar, gelöscht oder archiviert `404 board.nicht-gefunden` → sichtbar ohne Administrator `403 recht.fehlt` → Körper (Größe, JSON, Felder) `400 anfrage.ungueltig` → Werte in fester Reihenfolge Name, Datum, Farbe, Linie, Stärke, Version: `400 termin.name-leer|-zu-lang|-ungueltig`, `termin.datum-ungueltig`, `termin.farbe-ungueltig`, `termin.linie-ungueltig`, `termin.staerke-ungueltig`, `termin.version-ungueltig` → Termin dieses Boards unbekannt `404 termin.nicht-gefunden` → `409 termin.veraltet` → `409 termin.name-vergeben` → `409 termin.zu-viele` (nur `POST`) → Erfolg. Alles nach der Sperre der Boardzeile (`UPDLOCK, ROWLOCK`), das Recht unter der Sperre noch einmal gelesen (ADR-0066 Entscheidung 3). Die Id des Termins wird **mit `BoardId`** gesucht, nie allein: kein Weg zu fremden Zeilen, kein Unterschied zwischen „gibt es auf einem anderen Board“ und „gibt es nicht“.

### Entscheidung 4 — Lesen

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | `termine` im Boardlesen `GET /api/boards/{slug}` (wie Klassen und Anwendungen) | ein Aufruf | der heiße Pfad (jede Boardsicht, auch mit 10 000 Karten) trägt Daten, die nur Einrichten und Berichte brauchen; die Sicht zeigt keinen Termin im Kopf |
| **B** | **Eigener Weg `GET /api/boards/{slug}/termine` → `{termine: [{id, name, datum, farbe, linie, staerke, version}]}`, sortiert nach `datum`, dann `name` binär, für jeden, der das Board sieht — auch mit Key und als Eingeladener.** Gewählt | Boardlesen bleibt schlank; der Agent liest Termine für seine Prognose (Kriterium: „liest die API zurück“); „Einrichten“ und „Wie lange noch“ rufen denselben Weg; nicht sichtbar, gelöscht, archiviert: `404 board.nicht-gefunden` | ein Aufruf mehr für die Einrichtungsseite |
| C | beides | bequem | zwei Wahrheiten, die auseinanderlaufen |

**Gewählt B.** Eine Lesestelle in BL: **`Boardtermine.LiesAsync(boardId)`** (eine Anweisung, `ORDER BY Datum, Name`); sie ist die Stelle, die I0145 für Linien und Wahrscheinlichkeit aufruft (die Prognose rechnet dort, nicht hier). `version` zeigt der Weg auch Nicht-Administratoren: ein Zähler, kein Recht.

### Entscheidung 5 — Nebenläufigkeit

- **Eine Sperrfolge**: Boardzeile (`UPDLOCK, ROWLOCK`) → Termin-Zeile. Kein anderer Besitzer wird gesperrt: Termine verweisen auf **nichts** (weder Spalte noch Anwendung noch Klasse), also **kein** Eintrag in `Spaltenverweise`.
- **Obergrenze unter der Boardsperre**: höchstens **20 Termine je Board**; `COUNT(*)` je `BoardId` läuft in der Sperre, eine tabellenweite Sperre ist nicht nötig (die Grenze gilt je Board). Grund: mehr als etwa acht Linien lassen sich im Diagramm nicht mehr trennen; 20 lässt Raum für Verstrichenes.
- **Version**: `Version INT` zählt je Änderung; `PUT` mit anderem Stand `409 termin.veraltet`; die Seite lädt neu und sagt es (Muster „Bestätigung trägt den gesehenen Stand“ aus #77).
- Erster Test: Integration gegen SQL Server — 19 Termine, zwei gleichzeitige `POST` (Haken nach dem Zählen) → ein 201, ein 409; zwei Sitzungen ändern denselben Termin (beide Reihenfolgen) → genau eine gewinnt, die andere 409; Mutant: Zählen ohne Boardsperre → Probe rot.

### Entscheidung 6 — Duplizieren (DoD aus ADR-0066)

`Boardteile` bekommt den Eintrag `dbo.BoardTermin` → `KopierterBoardteil` (Schritt `TermineKopierenAsync`, Besitzer `Boards/Termine`; kopiert `Name`, `Datum`, `Farbe`, `Linie`, `Staerke`; ersetzt `Id` (neue), `BoardId`, `Version` (= 1), Audit durch den Kopierer; eine `INSERT … SELECT`-Anweisung, **keine Abbildung nötig**, weil Termine auf nichts im Board verweisen); `BleibtBeimLoeschenWeil`: „Die Termine bleiben gespeichert und sind unwirksam; sie halten nichts fest.“ Zeile im Wächter-Fixture mit zwei Terminen (einer in der Vergangenheit); Akzeptanzzeile „Kopie trägt die Einstellung“ (Vorlage mit „Release“ und „Review“, Kopie mit beiden, eigene Ids, Änderung an der Kopie lässt die Vorlage unverändert; Vorlage ohne Termin → Kopie ohne). Die Obergrenze muss für die Kopie nicht neu geprüft werden (höchstens so viele wie die Vorlage). Lesbarkeit für Eingeladene: der Lese-Weg zeigt die Termine (Entscheidung 4).

### Entscheidung 7 — Ereignisse und Live

`BoardEreignis` bekommt die Arten `board.termin-gesetzt` (angelegt), `board.termin-geaendert`, `board.termin-entfernt` (`terminId` im Wert; der Name steht nicht im Verlauf: er ist Fremdtext und änderbar); nach dem Commit meldet der Verteiler dieselbe Art in den Strom des Boards, Rahmen **ohne** Inhalt (`ZusatzfelderJeArt` leer). Offene Sichten (Einrichten · Termine, später „Wie lange noch“) laden die Termine bei dieser Meldung neu. Protokoll: `board.termin angelegt|geaendert|entfernt boardId=… terminId=…` ohne Name ([X00001](../Architektur/Aspekte/X00001-logging-und-diagnose.md)).

### Entscheidung 8 — Oberfläche und „Wie lange noch“

- **Reiter „Termine“ unter „Einrichten“** (in `BoardEinrichten.html` als Eintrag vorhanden, in D0008 **nicht** gezeichnet): Liste der Termine nach Datum (Name als Text, Datum `TT.MM.JJJJ`, Farbfeld **mit** dem Namen der Farbe, Linienprobe, Stärke als Wort), Formular zum Anlegen und Ändern (Name, Datumsfeld mit Tastaturweg, Farbwahl aus den 16 Namen, Linie, Stärke, **Vorschau der Linie** nach den Linienstilen der Diagrammseite), Entfernen mit Bestätigung; nach jedem Senden zeigt sie den Zustand der Antwort (nicht optimistisch); Fehler 400/403/404/409 in Worten, bei `termin.veraltet` lädt die Seite neu und sagt es. Erreichbar für Administrator und Superadmin (Eingeladene und Bearbeiter erreichen den Reiter nicht, wie „Allgemein“).
- **Alles Fremde als Text** ([X00013](../Architektur/Aspekte/X00013-darstellung-fremden-textes.md)): der Name in der Liste und später im Diagramm (SVG-Text) wird mit `textContent` gesetzt, nie mit `innerHTML`; die Farbe fließt nie als freier Wert ins `style`, sondern über den Palettennamen auf ein Token, Linie und Stärke über eine **Tabelle an einem Ort** (`termin-linie.js`: Wort → Strichmuster und Breite), die Einrichtungsseite und I0145 teilen (Szenario 5).
- **„Wie lange noch“ zeichnet den Termin** ist **nicht Teil dieser Interaction**: Seite und Diagramm entstehen mit I0143 und I0145 (I0145 braucht I0079 und I0143). I0079 liefert den Vertrag: `Boardtermine.LiesAsync`, den Lese-Weg, den Weckruf und die geteilte Linientabelle. Das Kriterium der WBS ist aufzuteilen (unten).
- **Artboards nötig (gestalter, vor dem Bau der Oberfläche; Freigabe product-owner)**: D0008 „Einrichten · Termine“ (leer, Liste mit 1, 3 und 20 Terminen, Formular anlegen und ändern, Vorschau der Linie in allen Kombinationen, sendet, 400-/403-/404-/409-Fälle samt `veraltet` und `zu-viele`, lädt, Ladefehler; 320 und 1280 px, hell und dunkel; Farbfelder tragen den Namen, nie nur Farbe). Das Artboard „Wie lange noch“ (D0016) gehört I0143/I0145; die Linienstile dort sind dieselben wie in der Vorschau.

## Entscheidung (Zusammenfassung)

1. **Tabelle `dbo.BoardTermin`** (eine Zeile je Termin, Id, Version), Besitzer das Board-Topic `Boards/Termine`; Datum als Kalendertag; Farbe aus der Palette; Linie `durchgezogen|gestrichelt|gepunktet`; Stärke `duenn|mittel|dick`; Name Einzeiler 1–100, je Board eindeutig; **mehrere je Board, höchstens 20**.
2. **Ein Weg je Handlung**: `POST /api/boards/{slug}/termine`, `PUT|DELETE …/termine/{id}`; `PUT` trägt `version`, 409 `termin.veraltet`.
3. **Nur Administrator oder Superadmin mit Sitzung**, kein Key (I0046); Abweisungsfolge wie ADR-0083, die Id wird immer mit `BoardId` gesucht.
4. **Lesen** über eigenen Weg `GET /api/boards/{slug}/termine` für jeden, der das Board sieht; eine Lesestelle `Boardtermine.LiesAsync`; nicht im Boardlesen.
5. **Sperrfolge** Boardzeile → Termin; Obergrenze und Namenseindeutigkeit unter der Boardsperre.
6. **Duplizieren** kopiert die Termine (ein `Boardteile`-Eintrag, ein Schritt, keine Abbildung).
7. **Ereignisse** `board.termin-gesetzt|-geaendert|-entfernt` per Id, Weckruf ohne Inhalt.
8. **Oberfläche**: Reiter „Termine“ mit Vorschau; **das Zeichnen in „Wie lange noch“ gehört I0145**; geteilte Linientabelle.

## Konsequenzen

- Positiv: Termine sind je Board und kopierbar; die Id trägt künftige Verweise; der heiße Lesepfad bleibt unverändert; I0145 findet eine fertige Lesestelle vor.
- Kosten: eine Migration, eine Tabelle, ein Boardteil, drei Schreibwege, ein Lese-Weg, eine Seite.
- Nicht gelöst: Termine in der Vergangenheit bleiben, bis jemand sie entfernt (kein Aufräumen); wiederkehrende Termine gibt es nicht; ein Termin gilt für das ganze Board, nicht je Spalte.
- Schreibweg mit Zugriffsgrenze ⇒ **Angriffsmatrix nötig** (Label `sicherheit`); sichtbare Änderung ⇒ Label `oberflaeche`.

## Pre-Mortem

*Es ist drei Monate später und die Termine haben Ärger gemacht, weil …*
- … zwei Administratoren einander den Termin überschrieben. Gegenmittel: `version`, 409, Probe mit zwei Sitzungen.
- … der Name als Markup im Diagramm landete. Gegenmittel: `textContent`/SVG-Text, Wächter über `wwwroot` (X00013), Name nie in einem Attribut.
- … zwei „Release“-Linien gleicher Farbe nicht zu trennen waren. Gegenmittel: Name an der Linie, drei Linienarten, Name je Board eindeutig, Browser-Probe in I0145.
- … die Kopie Termine einer anderen Vorlage trug oder sie nicht trug. Gegenmittel: `Boardteile`-Eintrag, Wächter-Fixture, Akzeptanzzeile.
- … ein Agent Termine setzte, weil `.AuchMitKey()` am Weg landete. Gegenmittel: Beschreibungsprobe der Zugangsgrenze (A00063), Abtastung der Wege mit Key; der Lese-Weg ist der einzige mit Key.
- … „Wie lange noch“ einen anderen Termin-Stand zeigte als die Einrichtung. Gegenmittel: eine Lesestelle, Weckruf, geteilte Linientabelle.

## Fragen an den PO — mit Empfehlung (ohne Antwort gilt die Empfehlung)

1. **Wie viele Termine je Board?** Empfehlung: höchstens 20 (mehr als etwa acht Linien lassen sich nicht trennen; Verstrichenes darf bleiben). Alternative: 50 wie bei Spalten.
2. **Farbe frei (`#rrggbb`) oder nur aus der Palette?** Empfehlung: nur die 16 Palettenfarben (jede hat in beiden Themen geprüfte Werte; ein freier Wert bräuchte eine eigene Kontrastprobe für Linien und öffnet das `style`-Attribut). Alternative: frei mit Probe 3:1 gegen den Diagrammgrund in beiden Themen.
3. **Darf ein Termin in der Vergangenheit liegen?** Empfehlung: ja (Rückblick im Diagramm, Kopie einer älteren Vorlage); die Wahrscheinlichkeit „halten“ rechnet I0145 nur für Termine ab heute.

## Betroffen für den planer (WBS und Anforderung ändert der planer)

- **Kriterium aufteilen**: „… und ‚Wie lange noch‘ zeichnet ihn als Linie“ ist ohne I0143 (Prognose und Diagramm, rot) nicht prüfbar und gehört I0145 (Braucht I0143 **und** I0079). I0079 wird am Lese-Weg abgenommen: „… dann liest die API ihn zurück (`GET /api/boards/{slug}/termine`) mit allen fünf Werten“. Ohne Aufteilung blockiert I0079 auf I0143 (Alternative: Rückweg `kriterium_fehlt`; Empfehlung: aufteilen, nicht zurück).
- I0079 braucht Bubbles: Migration, Wertregeln (`Terminname`, `Termindatum`, `Terminfarbe` über `Farbpalette`, `Terminlinie`, `Terminstaerke`), Repository `Boards/Termine` (Anlegen, Ändern, Entfernen, Lesen, Kopieren), Interactor je Handlung über `Boardeinstellungszugang`, Endpunkte samt Beschreibung (`.Beschreibe`, `.Fehler`, A00121) und Pfadwertregel `{id}` in A00130, Eintrag `Boardteile`, Ereignisarten und Weckruf, Seite „Termine“, geteilte Linientabelle, Treiber, Testfälle, Wächter; Akzeptanzzeile „Kopie trägt die Einstellung“.
- Kein Eintrag in `Spaltenverweise` (kein Spaltenbezug).

## Quellen / Bezüge

ADR-0049, ADR-0052, ADR-0064, ADR-0066, ADR-0071, ADR-0073, ADR-0078, ADR-0082 (Karte #77), ADR-0083 (Karte #78); A00113, A00127, A00130; X00012, X00013, X00014; `Dokumentation/Auftrag/Wireframes/Bericht.html`, `BoardEinrichten.html`; Vision/Auftrag (Termine als Linien, I0046).
