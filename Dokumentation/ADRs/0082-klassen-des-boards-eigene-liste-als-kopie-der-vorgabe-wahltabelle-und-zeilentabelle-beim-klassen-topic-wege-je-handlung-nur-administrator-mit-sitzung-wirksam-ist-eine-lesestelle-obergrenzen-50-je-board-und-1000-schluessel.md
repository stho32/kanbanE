# ADR-0082: Klassen des Boards — eigene Liste als Kopie der Vorgabe, Wahltabelle und Zeilentabelle beim Klassen-Topic, ein Weg je Handlung, nur Administrator mit Sitzung, eine Lesestelle „wirksam“, Obergrenzen 50 je Board und 1000 Schlüssel

**Status**: Akzeptiert — die Fragen 1–3 unten gelten nach Empfehlung bis zur Antwort des PO
**Datum**: 2026-12-11
**Entscheider**: Claude (autonom, architekt, Auftrag Director, Karte #77 I0077, Lauf 77-architekt-1)
**Kontext-Anforderung**: — (WBS I0077 „Klassen des Boards“, D0008; DoD aus ADR-0066 Entscheidung 4; Vision Leitplanken 3, 4, 12)
**Erprobt durch**: nichts gebaut (Auftrag: keine Builds; Bestand am Quelltext von `karte/77` = `main` 5c17af60 gelesen). Vermutung, die der erste Bau-Test belegt: die eine Anweisung „Quelle und Zeilen“ (Entscheidung 3) liefert unter RCSI nie `vorgabe` mit eigenen Zeilen.
**Ergänzt**: ADR-0039 (Vorgabe bleibt, gilt für Boards ohne eigene Liste), ADR-0048 Festlegung 5 (Klasse ist die Identität `dbo.Klasse`), ADR-0049, ADR-0064 (nur Sitzung), ADR-0066 (Kopierschritt, Wächter, Regel für Schreiber), ADR-0073 (Fehlerform), ADR-0078 (Abweisungsfolge und Zugang)

## Kontext

Kriterium (WBS I0077): Gegeben die Vorgabe `bug`, `feature`, wenn ein Administrator für „Entwicklung“ eigene Klassen wählt, dann beginnen sie als Kopie der Vorgabe und nur sie gelten; eine Karte mit fremder Klasse `risiko` zeigt `risiko` als Text ohne Farbe und behält den Schlüssel, und „keine Klassen“ bietet keine Klasse an. Eine Kopie des Boards trägt dieselben eigenen Klassen; eine Kopie eines Boards ohne eigene Klassen hat ebenfalls keine und folgt der Vorgabe.

**Bestand (`main` 5c17af60, gelesen 2026-12-11)**:

| Frage | Befund | Fundstelle |
|---|---|---|
| Klassen heute | nur die Vorgabe der Instanz: `dbo.Klasse (Id, Schluessel)` = Identität, `dbo.Klassenvorgabe (KlasseId PK, Bezeichnung, Farbe, Position IDENTITY, Audit)`; leer in neuer Instanz, keine eingebauten `bug`/`feature` (ADR-0039) | `Migrationen/0020_klasse_faellig_labels.sql`, `Klassenvorgabe/KlassenRepository.cs` |
| Schlüssel, Farbe | Schlüssel `[a-z]([a-z0-9-]{0,22}[a-z0-9])?`, nicht `none` (kein Punkt: schon Pfadwert-sicher); Farbe Palettenname oder `#rrggbb` mit Kontrastprobe in beiden Themen; Bezeichnung 1 Zeile ≤ 60, eindeutig (CI) | `Klassenwerte.cs`, `UX_Klassenvorgabe_Bezeichnung` |
| An der Karte | `Aufgabe.KlasseId` → `dbo.Klasse` (Identität, Schlüssel bleibt auch nach Entfernen aus der Vorgabe); Karten- und Seitenantwort nennen den **Schlüssel**; Farbe und Bezeichnung löst die Oberfläche gegen `board.klassen` auf, fremde Schlüssel als Text ohne Farbe (`karte-klasse-fremd`) | `BoardleseRepository.cs:58`, `board-sicht.js:690–713` |
| Lesestelle | `KlassenAuskunft.WirksamFuerBoardAsync(boardId)` ignoriert `boardId` und liefert die Vorgabe; `GET /api/boards/{slug}` trägt sie als `klassen`; `GET /api/klassen` ist die Vorgabe selbst | `KlassenAuskunft.cs`, `Boardleseendpunkt.cs:92` |
| Zwei weitere Leser mit fester Vorgabe | die Klassenprüfung beim Ändern einer Karte (`KlasseFuerBoardsAsync`, Boards der Aufgabe = sichtbare) und die wählbaren Klassen im Aufgabenfenster (`LiesFelder`); beide tragen den Kommentar „ab I0077 die Klassen dieser Boards“ (Angriffsmatrix I0101 KL3, KL4) | `KlassenwahlRepository.cs`, `AufgabenleseRepository.cs:66–90` |
| Schreiben | nur Superadmin, nur Sitzung, `POST/PUT/DELETE /api/klassen[/{schluessel}]`; `KlassenRepository` ist einziger Schreiber von `dbo.Klasse` und `dbo.Klassenvorgabe`; Obergrenze 50 unter `UPDLOCK, HOLDLOCK` | `KlassenvorgabePflegen.cs`, A00088 |
| Einrichten (D0008) | Seite „Einrichten · Allgemein“ gebaut (`board-allgemein.js`), Reiter „Klassen“ im Artboard **deaktiviert** (`<span aria-disabled>`), kein Artboard für Inhalt; „Spalten“ kommt mit #75 | `D0008.dc.html:300` |
| Duplizieren | `Boardteile` (Schemawächter, Spaltenwächter, Kopierprobe) mit je Eintrag `BleibtBeimLoeschenWeil` (Board löschen, ADR-0071); ADR-0066 hat die Regel für Klassen schon festgelegt: eigene Zeilen kopieren, keine eigenen → keine, nie die Vorgabe ausschreiben | `Boardteile.cs`, ADR-0066 Entscheidung 1 |
| Zugang | Wege ohne `.AuchMitKey()` weist die Middleware mit 403 `anmeldung.sitzung-erforderlich` vor Pfad und Board ab — das ist die Sperre für Agenten (I0046); Zugangs- und Abweisungsfolge der Board-Einstellungen: `Spaltenzugang` (Sitzung → sichtbar 404 → Stufe 403 → unter `UPDLOCK` der Boardzeile noch einmal) | `Spaltenzugang.cs`, ADR-0078 Entscheidung 8 |
| Fehlerform | ADR-0073: ein Körper `{fehler: code}`; ein Allquantor-Test über alle Wege (A00121) — jeder neue Weg ist ohne Zutun in der Prüfmenge, wenn er beschrieben ist (`.Beschreibe`, `.Fehler`) | A00121, A00062 |

**Kräfte / Szenarien (mit Maß)**:
1. **Eine Wahrheit „wirksam“** — für ein Board gibt es genau eine Lesestelle; Karte, Board-Antwort, Prüfung beim Ändern und Aufgabenfenster liefern für dasselbe Board nie verschiedene Listen (Probe: Allquantor über Boards mit und ohne eigene Liste, vier Leser).
2. **Kopie beim Wählen** — später geänderte Vorgabe berührt eine eigene Liste nie (Probe: Vorgabe ändern, eigene Liste bleibt byte-gleich).
3. **Nichts zerrissen** — ein gleichzeitiges Wählen/Zurücksetzen und Lesen liefert nie „folgt der Vorgabe“ mit Zeilen oder „eigene“ mit halber Liste; ein Duplizieren während der Pflege kopiert den Stand vor oder nach der Handlung ganz.
4. **Wachstum begrenzt** — ein Administrator (jeder Benutzer kann Boards anlegen und wird dort Administrator) darf die Identitätstabelle `dbo.Klasse` nicht unbegrenzt füllen: nach k Anlegeversuchen stehen höchstens 1000 Zeilen dort (gezählt am einzigen Schreibort).
5. **Kein Orakel** — Klassen eines nicht sichtbaren Boards sind für Fremde weder lesbar noch aus Fehlern ableitbar.

## Optionen

### Entscheidung 1 — Datenmodell

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Wahltabelle `dbo.BoardKlassenwahl (BoardId PK)` + Zeilentabelle `dbo.BoardKlasse (BoardId, KlasseId, Bezeichnung, Farbe, Position, Audit)`; Zeile in der Wahl = „eigene Liste gilt“ (auch leer = „keine Klassen“), keine Zeile = folgt der Vorgabe.** Gewählt | die drei Zustände sind ohne Sonderzeichen unterscheidbar; „keine Klassen“ ist echt leer; `BoardKlasse` zeigt per Fremdschlüssel auf die Wahl, Zeilen ohne Wahl sind unmöglich; beide Tabellen gehören einem Besitzer | zwei Tabellen; eine Leseanweisung muss beides zugleich sehen (Entscheidung 3) |
| B | Nur `BoardKlasse`; leere Liste = folgt Vorgabe | eine Tabelle | „keine Klassen“ nicht ausdrückbar (Kriterium verletzt) oder per Platzhalterzeile (Sonderwert, der überall ausgeblendet werden muss) |
| C | Spalte `Board.KlassenEigen BIT` + `BoardKlasse` | eine Tabelle weniger | zwei Schreiber über einen Zustand (`Boards` schreibt das Bit, `Klassenvorgabe` die Zeilen): Datenhoheit gebrochen, ein Fehler dazwischen lässt Bit und Zeilen auseinanderlaufen |
| D | Delta zur Vorgabe (ausblenden/überschreiben einzelner Klassen, Rest folgt live) | wenig Pflege bei kleinen Abweichungen | widerspricht dem Kriterium („beginnen als Kopie … und nur sie gelten“); halb live, halb Kopie — niemand kann sagen, was für ein Board gilt; „keine Klassen“ = alle ausblenden |
| E | Pro Board ein JSON-Dokument | eine Zeile | `KlasseId` als Fremdschlüssel nicht möglich (ADR-0049 verlangt Verweise per Primärschlüssel); Obergrenze und Eindeutigkeit im Code statt im Schema |

**Festlegungen zu A**: `BoardKlasse`: `PK (BoardId, KlasseId)`, `FK (BoardId) → BoardKlassenwahl`, `FK (KlasseId) → dbo.Klasse`, `UX (BoardId, Bezeichnung)` (Kollation wie bei der Vorgabe), `UX (BoardId, Position)`; `Position` ist die Anlegereihenfolge (kein Ordnen in I0077, Frage 2); `BoardKlassenwahl` trägt `GesetztAm`, `GesetztVonBenutzerId`. **Besitzer beider Tabellen ist das Topic `Klassenvorgabe`** (Unterordner `Boardklassen`), weil nur es `dbo.Klasse` schreiben darf (neuer Schlüssel = neue Identität); ein zweites Topic müsste für jede neue Klasse in fremde Hoheit greifen. Bezeichnung, Farbe, Schlüssel unterliegen **denselben Regeln** wie bei der Vorgabe (`Klassenschluessel`, `Klassenbezeichnung`, `Klassenfarbe` mit Kontrastprobe) — eine Regel, ein Ort. Migration: nächste freie Nummer (heute 0038), nur `CREATE TABLE`, **kein Rückfüllen**: jedes bestehende Board hat keine Wahlzeile und folgt der Vorgabe wie bisher (Bestand unverändert, kein Datenumbau).

### Entscheidung 2 — Was „wählen“ heißt und die vier Zustandswechsel

`PUT /api/boards/{slug}/klassenquelle {"quelle": "vorgabe" | "eigene" | "keine"}` — **eine Ressource „Quelle der Klassen“** statt drei Handlungswege; Ergebnis immer der Zustand danach (`200 {quelle, klassen[]}`), gleiche Handlung schreibt nichts (kein Ereignis, kein Weckruf).

| von → nach | Wirkung (alles in einer Transaktion unter der Sperre der Boardzeile) |
|---|---|
| vorgabe → eigene | Wahlzeile anlegen, **eine** Anweisung `INSERT … SELECT` kopiert die Vorgabe (Schlüsselidentität, Bezeichnung, Farbe, Position); leere Vorgabe → leere eigene Liste |
| vorgabe → keine | Wahlzeile anlegen, keine Zeilen |
| eigene → keine | Zeilen löschen, Wahlzeile bleibt (Karten behalten ihre Identität) |
| keine → eigene | Vorgabe erneut kopieren („beginnt als Kopie“) |
| eigene → eigene, keine → keine, vorgabe → vorgabe | nichts (eine nicht leere eigene Liste wird nie überschrieben) |
| eigene/keine → vorgabe | Zeilen und Wahlzeile löschen (**eigene Bezeichnungen und Farben gehen verloren**; die Oberfläche fragt vorher) |

Verworfen: drei Wege `…/klassenquelle/eigene` usw. (mehr Wege, gleiche Zustandsmaschine); `POST` „Kopie der Vorgabe“ ohne Rückweg (kein Weg zurück ohne Löschen aller Zeilen und der Wahl). Keine **Live-Bindung** an die Vorgabe nach dem Wählen: wer der Vorgabe folgen will, wählt „vorgabe“.

### Entscheidung 3 — Eine Lesestelle „wirksam“ (Szenario 1 und 3)

`KlassenAuskunft.WirksamFuerBoardAsync(boardId)` bleibt **die** Lesestelle und liefert `Klassenliste` mit `Quelle` (`Vorgabe` | `Eigene`). Intern **eine** SQL-Anweisung: Zeilen der Board-Liste, wenn eine Wahlzeile besteht, sonst die der Vorgabe, plus die Quelle (Anker auf die Wahlzeile per `LEFT JOIN`, damit auch die leere eigene Liste ihre Quelle meldet); unter RCSI ist eine Anweisung in sich gleich alt (ADR-0031), mehrere nicht. Der SQL-Baustein „wirksame Klassen von Board(s)“ liegt **einmal** im Topic (eine Konstante, kein View — das Haus hat keine Views, Fachlogik bleibt in C#) und wird von den **drei** weiteren Lesern benutzt statt eigener Joins:

| Leser | heute | nach I0077 |
|---|---|---|
| `GET /api/boards/{slug}` (`klassen`, neu `klassenquelle`) | Vorgabe | Liste und Quelle des Boards |
| Klassenprüfung beim Ändern (`KlasseFuerBoardsAsync`) | Vorgabe | Schlüssel steht in der wirksamen Liste **mindestens eines** der sichtbaren Boards der Aufgabe (nie ein Board, das der Aufrufer nicht sieht — KL3); sonst `klasse.unbekannt` |
| wählbare Klassen im Aufgabenfenster (`LiesFelder`) | Vorgabe | Vereinigung nach Schlüssel über die sichtbaren Boards der Aufgabe, Reihenfolge: Boards in der Reihenfolge der Leseantwort, je Board in seiner Reihenfolge; bei gleichem Schlüssel gewinnt das erste Board (Bezeichnung und Farbe) |

Die Klasse **der Aufgabe** im Fenster (Bezeichnung, Farbe) kommt nach derselben Regel: erstes sichtbares Board, das den Schlüssel führt; führt keines ihn, steht der Schlüssel als Text ohne Farbe. Das beantwortet die offene WBS-Frage „Klassenwahl und Prüfung“ (Frage an den architekt) mit der dort empfohlenen Lesart; Frage 1 unten gibt sie dem PO zur Kenntnis. `GET /api/klassen` bleibt die Vorgabe der Instanz.

### Entscheidung 4 — Fremde Klasse an einer Karte (Kriterium 2)

Keine neue Regel nötig: die Karte trägt die **Identität**; das Board löst nur Anzeige auf. Führt das Board den Schlüssel nicht (eigene Liste ohne ihn, „keine Klassen“, später entfernt), zeigt die Karte den Schlüssel als Text ohne Farbe und der Schlüssel bleibt in Antwort, Verlauf und Fenster (Bestand: `karte-klasse-fremd`). **Entfernen einer Klasse aus der Liste eines Boards prüft keine Verwendung** und ändert keine Karte (wie die Vorgabe, ADR-0039). Eine Karte mit fremder Klasse darf unverändert gespeichert werden (ADR-0048 Festlegung 3: unverändert mitgeschickter Schlüssel wird nicht geprüft); sie neu zu setzen verlangt einen Schlüssel der wirksamen Listen (Entscheidung 3).

### Entscheidung 5 — Schreibwege, Recht, Zugang

Wege (alle nur Sitzung, nur Administrator des Boards oder Superadmin, Körper höchstens **2 KiB** vor dem Puffern, 413 `anfrage.zu-gross` bei `Content-Length` und `chunked` über der Grenze, `DELETE` ohne Körper):

| Weg | Körper | Erfolg |
|---|---|---|
| `PUT /api/boards/{slug}/klassenquelle` | `{quelle}` | 200 `{quelle, klassen[]}` |
| `POST /api/boards/{slug}/klassen` | `{schluessel, bezeichnung, farbe}` | 201 `Klasse` |
| `PUT /api/boards/{slug}/klassen/{schluessel}` | `{bezeichnung, farbe}` | 200 `Klasse` |
| `DELETE /api/boards/{slug}/klassen/{schluessel}` | — | 204 |

Lesen: kein neuer Weg — `GET /api/boards/{slug}` gilt für jeden, der das Board sieht (Eingeladene lesen die wirksame Liste und die Quelle; Abnahme-Zeile „Lesbarkeit für Eingeladene“).

**Abweisungsfolge** (Muster ADR-0078 Entscheidung 8): 401 → Key statt Sitzung 403 `anmeldung.sitzung-erforderlich` (Middleware, vor Pfad und Board) → Pfad (`slug`; `schluessel` nach `Klassenschluessel`, sonst 400 `klasse.schluessel-ungueltig | -reserviert`, vor jeder Abfrage) → Board nicht sichtbar, gelöscht oder archiviert 404 `board.nicht-gefunden` → sichtbar ohne Administrator 403 `recht.fehlt` → 415 → 413 → 400 (`anfrage.ungueltig`, `klasse.bezeichnung-ungueltig`, `klasse.farbe-ungueltig`, `klasse.farbe-kontrast`, `klasse.quelle-ungueltig`) → 404 `klasse.unbekannt` (Schlüssel nicht in der Liste dieses Boards) → 409 `klasse.schluessel-vergeben | klasse.bezeichnung-vergeben | klasse.zu-viele | klasse.schluessel-erschoepft | klasse.vorgabe-gilt` (Anlegen, Ändern, Entfernen, solange das Board der Vorgabe folgt: erst `PUT …/klassenquelle`) → Erfolg. Alle Prüfungen nach der Sperre der Boardzeile (`UPDLOCK, ROWLOCK`), das Recht unter der Sperre noch einmal gelesen — **dieselbe Regel wie jeder Schreiber von Spalten** (ADR-0066 Entscheidung 3: Klassen sind zwar keine Spaltenverweise, aber ein Duplizieren muss Wahlzeile und Zeilen aus einem Guss lesen). Die Sperrfolge ist Boardzeile → `dbo.Klasse` (Schlüsselbereich) → `BoardKlasse`; der Superadmin-Schreiber der Vorgabe nimmt nie die Boardzeile, die Kopie liest die Vorgabe ohne Sperre in **einer** Anweisung — kein Wartekreis.

**Zugang nach ADR-0064** (drei Bedingungen für `.AuchMitKey()`): (1) Boardrecht — ja; (2) ein Agent braucht den Weg für die Arbeit an Karten — nein (I0046: Klassen eines Boards ändern ist die Handlung, die ihm verwehrt ist; ein Agent setzt die Klasse einer Karte, das genügt); (3) Schaden eines gestohlenen Keys: ein Board verlöre seine Farbsprache. Ergebnis: **kein** `.AuchMitKey()`; I0046 ist für diesen Weg damit durch die Zugangsvorgabe erfüllt und braucht nur die Abtastung der Wege (A00063).

**Zugangsbaustein**: der Zugang der Spalten (`Spaltenzugang`: Sitzung, Sichtbarkeit, Stufe, Sperre der Boardzeile, Recht unter der Sperre) wird **nicht kopiert**, sondern in einen `Boardeinstellungszugang` verallgemeinert, den Spalten und Klassen (und später I0079–I0081) gemeinsam benutzen; der erste Test dort bleibt der von #75. Zeigt der Ring-Test R6 (ADR-0054) einen Ring (`Klassenvorgabe` → `Boards`, und `Aufgaben` → `Klassenvorgabe`), wird der Zugang an der Naht des Hosts eingespeist, nicht der Ring geduldet.

### Entscheidung 6 — Grenzen

- **50 Klassen je Board** (gleich der Vorgabe), gezählt in der Sperre der Boardzeile im selben Schritt, der einfügt (Messen und Buchen in einer Funktion); beim Kopieren der Vorgabe ist die Grenze ohnehin eingehalten (Vorgabe ≤ 50).
- **1000 Schlüssel in `dbo.Klasse` für die ganze Instanz.** Identitäten werden nie gelöscht (ADR-0048); seit I0077 kann jeder Administrator eines selbst angelegten Boards neue Schlüssel einführen — ohne Grenze wüchse die Tabelle durch ständiges Anlegen und Entfernen unbegrenzt (Szenario 4). Gezählt wird nur, wenn der Schlüssel **neu** ist (Wiederverwendung kostet nichts), unter derselben `UPDLOCK, HOLDLOCK`-Sperre, die die Identität anlegt; Ergebnis 409 `klasse.schluessel-erschoepft`. Gleicher Schutz für die Pflege der Vorgabe (derselbe Schreibort). Zahl nach Empfehlung (Frage 3).
- **Schlüsselregel**: dieselbe wie die Vorgabe, die schon **keinen Punkt** zulässt (`[a-z0-9-]`): kein `.`/`..` als Pfadsegment. Der neue Pfadparameter `{schluessel}` unter `/api/boards/{slug}/klassen` kommt in die Tabelle von A00130 (Pfadwertregeln, Karte #276) und teilt ihren Wächter; wer #77 nach #276 baut, ergänzt die Zeile, wer davor, stößt beim Zusammenführen auf sie.
- Nicht begrenzt: Zahl der Boards mit eigener Liste (Boards begrenzt I0047).

### Entscheidung 7 — Duplizieren (DoD aus ADR-0066)

`Boardteile` bekommt zwei Einträge, Besitzer `Klassenvorgabe`: `dbo.BoardKlassenwahl` → `KopierterBoardteil` (Schritt `KlassenwahlKopierenAsync`, kopiert: —, ersetzt: alle Spalten) und `dbo.BoardKlasse` → `KopierterBoardteil` (Schritt `KlassenKopierenAsync`, kopiert `KlasseId, Bezeichnung, Farbe, Position`, ersetzt `BoardId` und Audit); je **eine** mengenorientierte Anweisung, Reihenfolge Wahl vor Zeilen. Eine Vorlage ohne Wahlzeile erzeugt in der Kopie keine (sie folgt der Vorgabe, ADR-0066). Die Kopie zeigt auf **dieselben** `KlasseId` (Identität instanzweit, keine Abbildung nötig, anders als bei Spalten). `BleibtBeimLoeschenWeil` (Board löschen, ADR-0071): „Die eigene Liste bleibt erhalten und ist unwirksam; die Karten behalten ihre Klassen.“ Zeile im Wächter-Fixture mit nicht leeren Zeilen in beiden Tabellen; Akzeptanzzeile „Kopie trägt die Einstellung“ in drei Varianten (eigene Liste, „keine Klassen“, Vorgabe folgen).

### Entscheidung 8 — Ereignisse und Live

`BoardEreignis` bekommt die Arten `klassen.quelle-gesetzt {von, nach}`, `klasse.angelegt`, `klasse.geaendert`, `klasse.entfernt` (Werte per `klasseId`, Bezeichnung und Farbe als Wert im Verlauf wie bei anderen Einstellungen); nach dem Commit meldet der Verteiler dieselbe Art in den Strom des Boards (Rahmen **ohne** Inhalt, `ZusatzfelderJeArt` leer — keine Bezeichnung im Strom, Benutzereingabe). Offene Sichten laden bei jeder dieser Meldungen das Board neu (Farben an den Karten, Chips, Filter); ohne den Weckruf zeigte eine zweite Sicht nach dem Wechsel auf „eigene“ weiter die alte Farbsprache. Eine Änderung der **Vorgabe** weckt weiterhin niemanden (Bestand, nicht Teil von I0077).

### Entscheidung 9 — Oberfläche

Reiter **„Klassen“ in „Einrichten“** (im Artboard D0008 schon als deaktivierter Reiter vorgesehen): oben die Wahl der Quelle als Optionsgruppe („Vorgabe der Instanz folgen“ · „Eigene Klassen“ · „Keine Klassen“); darunter bei „Vorgabe“ die Liste der Vorgabe nur lesend, bei „eigene“ die Liste mit Anlegen, Ändern (Bezeichnung, Farbe mit Palette und freiem Hex, Kontrastmeldung), Entfernen. Der Wechsel zu „Vorgabe“ und zu „Keine Klassen“ aus einer nicht leeren eigenen Liste fragt vorher und nennt die Folge („n eigene Klassen gehen verloren; Karten behalten ihre Klasse als Text ohne Farbe“); keine Vorab-Obergrenzen im Client (der Server meldet 409). Eingeladene und Bearbeiter erreichen die Seite nicht (wie „Allgemein“); sie sehen die Wirkung an den Karten. **Artboard nötig** (gestalter): Abschnitt „Klassen“ in D0008 mit den Zuständen Vorgabe, eigene (Liste, leer), keine, Anlegen/Ändern/Entfernen, Bestätigung des Wechsels, sendet, Fehler 400 Form und Kontrast, 403, 404 (Board weg), 409 (vergeben, zu viele, `vorgabe-gilt`, `schluessel-erschoepft`); die Bausteine für Farbe und Liste stehen im Abschnitt „Klassen-Vorgabe“ von D0004 und werden wiederverwendet.

## Entscheidung (Zusammenfassung)

1. Eigene Liste = Wahltabelle + Zeilentabelle beim Topic `Klassenvorgabe`; keine Wahlzeile = folgt der Vorgabe, Wahlzeile ohne Zeilen = „keine Klassen“; Kopie der Vorgabe beim Wählen, keine Live-Bindung danach (Entscheidungen 1, 2).
2. Genau eine Lesestelle „wirksam“ in einer Anweisung; die Prüfung beim Ändern und die Wahl im Aufgabenfenster lesen sie über die sichtbaren Boards der Aufgabe (Entscheidung 3).
3. Fremde Klasse an der Karte: Identität bleibt, Anzeige Text ohne Farbe — Bestand (Entscheidung 4).
4. Ein Weg zum Wechsel der Quelle, drei für die Klassen; nur Administrator mit Sitzung; kein Key (Entscheidung 5).
5. 50 je Board, 1000 Schlüssel je Instanz; Schlüsselregel der Vorgabe (Entscheidung 6).
6. Kopierschritte und Wächterzeilen beim Duplizieren (Entscheidung 7); Ereignisse und Weckruf je Handlung (Entscheidung 8); Reiter „Klassen“ in „Einrichten“ (Entscheidung 9).

## Konsequenzen

- **Neu**: Migration (zwei Tabellen), Unterordner `Klassenvorgabe/Boardklassen` (Interactors je Handlung), `Boardeinstellungszugang`, vier Wege, Reiter. **Geändert**: `KlassenAuskunft` (Quelle), `KlassenwahlRepository`, `AufgabenleseRepository.LiesFelder`, `Boardsichtantwort` (`klassenquelle`), `Boardteile`, Beschreibung der Wege.
- **Durchsetzung**: (a) Allquantor-Probe „vier Leser, ein Ergebnis“ über Boards mit eigener Liste, mit „keine“ und ohne; (b) Schema- und Spaltenwächter von ADR-0066 für beide Tabellen; (c) Zählprobe der Obergrenzen am Schreibort (1, 10, 50 Klassen; 999/1000/1001 Schlüssel); (d) Abtastung der Zugangsgrenze (A00063): Key an den vier Wegen → 403 vor dem Board.
- **Akzeptierte Schwäche**: eigene Listen folgen der Vorgabe nie wieder, auch nicht für eine neu hinzugekommene Klasse — wer sie will, trägt sie ein oder wählt „Vorgabe“. Dieselbe Karte kann auf zwei Boards in zwei Farben erscheinen (zwei Boards, zwei Farbsprachen); das Fenster zeigt die des ersten sichtbaren Boards. Berichte nach Klasse (I0151) zählen nach Identität und nennen die Bezeichnung des jeweiligen Boards.
- **Bleibt offen für später**: Ordnen der Liste, Klassen für mehrere Karten (I0064), Filter nach Klasse (I0066/I0067) lesen die wirksame Liste über dieselbe Stelle.

## Pre-Mortem

| Wie scheitert es | Vorsorge |
|---|---|
| Ein fünfter Leser baut sich wieder einen Join auf die Vorgabe und widerspricht den anderen | Allquantor-Probe (a); der SQL-Baustein liegt einmal; Review-Punkt „kein `dbo.Klassenvorgabe` außerhalb des Topics und des einen Bausteins“ |
| Ein Administrator wählt „eigene“, die Boardzeile wird beim Duplizieren gelesen, während die Quelle zurückspringt | Regel „Schreiber sperren die Boardzeile“; Kopierprobe mit Haken zwischen Prüfung und Handlung |
| Karten mit Klasse, die kein Board mehr führt, sind für Bearbeiter verwirrend | gewollt (Text ohne Farbe, Schlüssel bleibt); die Meldung beim Wechsel nennt die Folge |
| `dbo.Klasse` wächst durch Anlegen und Entfernen | Obergrenze 1000 am Schreibort, Zählprobe |
| Zweite Sicht zeigt nach dem Wechsel alte Farben | Weckruf je Handlung; Browser-Test mit zwei Sichten (verzögerter Fake) |
| Ein Agent ändert Klassen mit dem Key des Administrators | kein `.AuchMitKey()`; Abtastung A00063 |
| Pfadwert `..` als Klasse | Schlüsselregel ohne Punkt, Zeile in A00130 |

## Fragen an den PO — mit Empfehlung (ohne Antwort gilt die Empfehlung)

1. **Welche Klassen darf eine Aufgabe auf mehreren Boards wählen?** Empfehlung: die Vereinigung der Listen aller Boards, die der Bearbeiter sieht (Entscheidung 3). Alternative: nur die des Boards, aus dem das Fenster geöffnet ist — strenger, braucht aber einen Boardbezug an `GET /api/aufgaben/{guid}` und ändert, was `PATCH` prüft.
2. **Darf die Liste eines Boards geordnet werden?** Empfehlung: nein in I0077 (Anlegereihenfolge wie die Vorgabe); eine eigene Interaction, wenn gewünscht.
3. **Obergrenzen?** Empfehlung: 50 Klassen je Board, 1000 Schlüssel je Instanz.

## Quellen / Bezüge

- `Source/KanbanE.BL/Klassenvorgabe/` (`KlassenAuskunft.cs`, `KlassenRepository.cs`, `KlassenwahlRepository.cs`, `Klassenwerte.cs`), `Migrationen/0011_klassenvorgabe.sql`, `0020_klasse_faellig_labels.sql`
- `Source/KanbanE.BL/Aufgaben/Lesen/AufgabenleseRepository.cs`, `Aufgaben/Aendern/AufgabenaenderungTransaktion.cs`, `Boards/Ansicht/BoardleseRepository.cs`, `Boards/Spalten/Spaltenzugang.cs`, `Boardkopie/Boardteile.cs`
- `Source/KanbanE.Web/Boards/Boardleseendpunkt.cs`, `Boardsichtantwort.cs`, `Klassenvorgabe/Klassenendpunkt.cs`, `wwwroot/board-sicht.js`, `wwwroot/board-allgemein.js`
- `Dokumentation/Wireframes/D0008.dc.html` (Reiter „Klassen“ deaktiviert), `D0004.dc.html` (Abschnitt Klassen-Vorgabe)
- ADR-0013, 0031, 0039, 0048, 0049, 0054, 0064, 0066, 0071, 0073, 0078; A00088, A00113, A00127, A00130 (`karte/276`)
