# ADR-0082: Klassen des Boards — eigene Liste als Kopie der Vorgabe, Wahltabelle und Zeilentabelle beim Klassen-Topic, ein Weg je Handlung, nur Administrator mit Sitzung, eine Lesestelle „wirksam“, Obergrenzen 50 je Board und 1000 Schlüssel

**Status**: Akzeptiert — die Fragen 1–3 unten gelten nach Empfehlung bis zur Antwort des PO **Teilweise überholt durch ADR-0101**: „nur mit Sitzung“ gilt seit ADR-0101 (I0046) für den Key als eigene Person nicht mehr, ein Agent bleibt gesperrt.
**Datum**: 2026-12-11
**Entscheider**: Claude (autonom, architekt, Auftrag Director, Karte #77 I0077, Lauf 77-architekt-1)
**Kontext-Anforderung**: — (WBS I0077 „Klassen des Boards“, D0008; DoD aus ADR-0066 Entscheidung 4; Vision Leitplanken 3, 4, 12)
**Erprobt durch**: nichts gebaut (Auftrag: keine Builds; Bestand am Quelltext von `karte/77` = `main` 5c17af60 gelesen). Vermutung, die der erste Bau-Test belegt: die eine Anweisung „Quelle und Zeilen“ (Entscheidung 3) liefert unter RCSI nie `vorgabe` mit eigenen Zeilen.
**Nachtrag**: Detailplanung 2026-12-11 (Lauf 77-architekt-2) — Quelle als Spalte (N1) und Grenze neu eingeführter Identitäten je Benutzer (N2); Abschnitt „Nachtrag Detailplanung“ unten ersetzt, wo er widerspricht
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
| **A** | **Wahltabelle `dbo.BoardKlassenwahl (BoardId PK)` + Zeilentabelle `dbo.BoardKlasse (BoardId, KlasseId, Bezeichnung, Farbe, Position, Audit)`; Zeile in der Wahl = „eigene Liste gilt“ (auch leer = „keine Klassen“), keine Zeile = folgt der Vorgabe.** *(ersetzt durch N1: die Quelle steht als Spalte in der Wahlzeile, nie aus der Zeilenzahl abgeleitet)* Gewählt | die drei Zustände sind ohne Sonderzeichen unterscheidbar; „keine Klassen“ ist echt leer; `BoardKlasse` zeigt per Fremdschlüssel auf die Wahl, Zeilen ohne Wahl sind unmöglich; beide Tabellen gehören einem Besitzer | zwei Tabellen; eine Leseanweisung muss beides zugleich sehen (Entscheidung 3) |
| B | Nur `BoardKlasse`; leere Liste = folgt Vorgabe | eine Tabelle | „keine Klassen“ nicht ausdrückbar (Kriterium verletzt) oder per Platzhalterzeile (Sonderwert, der überall ausgeblendet werden muss) |
| C | Spalte `Board.KlassenEigen BIT` + `BoardKlasse` | eine Tabelle weniger | zwei Schreiber über einen Zustand (`Boards` schreibt das Bit, `Klassenvorgabe` die Zeilen): Datenhoheit gebrochen, ein Fehler dazwischen lässt Bit und Zeilen auseinanderlaufen |
| D | Delta zur Vorgabe (ausblenden/überschreiben einzelner Klassen, Rest folgt live) | wenig Pflege bei kleinen Abweichungen | widerspricht dem Kriterium („beginnen als Kopie … und nur sie gelten“); halb live, halb Kopie — niemand kann sagen, was für ein Board gilt; „keine Klassen“ = alle ausblenden |
| E | Pro Board ein JSON-Dokument | eine Zeile | `KlasseId` als Fremdschlüssel nicht möglich (ADR-0049 verlangt Verweise per Primärschlüssel); Obergrenze und Eindeutigkeit im Code statt im Schema |

**Festlegungen zu A**: `BoardKlasse`: `PK (BoardId, KlasseId)`, `FK (BoardId) → BoardKlassenwahl`, `FK (KlasseId) → dbo.Klasse`, `UX (BoardId, Bezeichnung)` (Kollation wie bei der Vorgabe), `UX (BoardId, Position)`; `Position` ist die Anlegereihenfolge (kein Ordnen in I0077, Frage 2); `BoardKlassenwahl` trägt `Quelle` (`eigene` | `keine`, N1), `GesetztAm`, `GesetztVonBenutzerId`. **Besitzer beider Tabellen ist das Topic `Klassenvorgabe`** (Unterordner `Boardklassen`), weil nur es `dbo.Klasse` schreiben darf (neuer Schlüssel = neue Identität); ein zweites Topic müsste für jede neue Klasse in fremde Hoheit greifen. Bezeichnung, Farbe, Schlüssel unterliegen **denselben Regeln** wie bei der Vorgabe (`Klassenschluessel`, `Klassenbezeichnung`, `Klassenfarbe` mit Kontrastprobe) — eine Regel, ein Ort. Migration: nächste freie Nummer (heute 0038), nur `CREATE TABLE`, **kein Rückfüllen**: jedes bestehende Board hat keine Wahlzeile und folgt der Vorgabe wie bisher (Bestand unverändert, kein Datenumbau).

### Entscheidung 2 — Was „wählen“ heißt und die vier Zustandswechsel

`PUT /api/boards/{slug}/klassenquelle {"quelle": "vorgabe" | "eigene" | "keine"}` — **eine Ressource „Quelle der Klassen“** statt drei Handlungswege; Ergebnis immer der Zustand danach (`200 {quelle, klassen[]}`), gleiche Handlung schreibt nichts (kein Ereignis, kein Weckruf).

| von → nach | Wirkung (alles in einer Transaktion unter der Sperre der Boardzeile) |
|---|---|
| vorgabe → eigene | Wahlzeile mit `Quelle = eigene` anlegen, **eine** Anweisung `INSERT … SELECT` kopiert die Vorgabe (Schlüsselidentität, Bezeichnung, Farbe, Position); leere Vorgabe → leere eigene Liste |
| vorgabe → keine | Wahlzeile mit `Quelle = keine` anlegen, keine Zeilen |
| eigene → keine | Zeilen löschen, `Quelle` der Wahlzeile auf `keine` (Karten behalten ihre Identität; N1) |
| keine → eigene | `Quelle` auf `eigene`, Vorgabe erneut kopieren („beginnt als Kopie“; N1) |
| eigene → eigene, keine → keine, vorgabe → vorgabe | nichts (eine nicht leere eigene Liste wird nie überschrieben) |
| eigene/keine → vorgabe | Zeilen und Wahlzeile löschen (**eigene Bezeichnungen und Farben gehen verloren**; die Oberfläche fragt vorher) |

Verworfen: drei Wege `…/klassenquelle/eigene` usw. (mehr Wege, gleiche Zustandsmaschine); `POST` „Kopie der Vorgabe“ ohne Rückweg (kein Weg zurück ohne Löschen aller Zeilen und der Wahl). Keine **Live-Bindung** an die Vorgabe nach dem Wählen: wer der Vorgabe folgen will, wählt „vorgabe“.

### Entscheidung 3 — Eine Lesestelle „wirksam“ (Szenario 1 und 3)

`KlassenAuskunft.WirksamFuerBoardAsync(boardId)` bleibt **die** Lesestelle und liefert `Klassenliste` mit `Quelle` (`Vorgabe` | `Eigene`). Intern **eine** SQL-Anweisung: Zeilen der Board-Liste, wenn eine Wahlzeile besteht, sonst die der Vorgabe, plus die Quelle **aus der Spalte `Quelle` der Wahlzeile** (Anker per `LEFT JOIN`; ohne Wahlzeile `Vorgabe`; nie aus der Zeilenzahl, N1); unter RCSI ist eine Anweisung in sich gleich alt (ADR-0031), mehrere nicht. Der SQL-Baustein „wirksame Klassen von Board(s)“ liegt **einmal** im Topic (eine Konstante, kein View — das Haus hat keine Views, Fachlogik bleibt in C#) und wird von den **drei** weiteren Lesern benutzt statt eigener Joins:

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
- **1000 Schlüssel in `dbo.Klasse` für die ganze Instanz** *(ergänzt durch N2: Grenze neu eingeführter Identitäten je Benutzer, Reserve für die Vorgabe)*. Identitäten werden nie gelöscht (ADR-0048); seit I0077 kann jeder Administrator eines selbst angelegten Boards neue Schlüssel einführen — ohne Grenze wüchse die Tabelle durch ständiges Anlegen und Entfernen unbegrenzt (Szenario 4). Gezählt wird nur, wenn der Schlüssel **neu** ist (Wiederverwendung kostet nichts), unter derselben `UPDLOCK, HOLDLOCK`-Sperre, die die Identität anlegt; Ergebnis 409 `klasse.schluessel-erschoepft`. Gleicher Schutz für die Pflege der Vorgabe (derselbe Schreibort). Zahl nach Empfehlung (Frage 3).
- **Schlüsselregel**: dieselbe wie die Vorgabe, die schon **keinen Punkt** zulässt (`[a-z0-9-]`): kein `.`/`..` als Pfadsegment. Der neue Pfadparameter `{schluessel}` unter `/api/boards/{slug}/klassen` kommt in die Tabelle von A00130 (Pfadwertregeln, Karte #276) und teilt ihren Wächter; wer #77 nach #276 baut, ergänzt die Zeile, wer davor, stößt beim Zusammenführen auf sie.
- Nicht begrenzt: Zahl der Boards mit eigener Liste (Boards begrenzt I0047).

### Entscheidung 7 — Duplizieren (DoD aus ADR-0066)

`Boardteile` bekommt zwei Einträge, Besitzer `Klassenvorgabe`: `dbo.BoardKlassenwahl` → `KopierterBoardteil` (Schritt `KlassenwahlKopierenAsync`, kopiert: `Quelle`, ersetzt: `BoardId`, `GesetztAm`, `GesetztVonBenutzerId`; N1) und `dbo.BoardKlasse` → `KopierterBoardteil` (Schritt `KlassenKopierenAsync`, kopiert `KlasseId, Bezeichnung, Farbe, Position`, ersetzt `BoardId` und Audit); je **eine** mengenorientierte Anweisung, Reihenfolge Wahl vor Zeilen. Eine Vorlage ohne Wahlzeile erzeugt in der Kopie keine (sie folgt der Vorgabe, ADR-0066). Die Kopie zeigt auf **dieselben** `KlasseId` (Identität instanzweit, keine Abbildung nötig, anders als bei Spalten). `BleibtBeimLoeschenWeil` (Board löschen, ADR-0071): „Die eigene Liste bleibt erhalten und ist unwirksam; die Karten behalten ihre Klassen.“ Zeile im Wächter-Fixture mit nicht leeren Zeilen in beiden Tabellen; Akzeptanzzeile „Kopie trägt die Einstellung“ in drei Varianten (eigene Liste, „keine Klassen“, Vorgabe folgen).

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
4. **(Nachtrag N2)** **Wie viele neue Klassenschlüssel darf ein einzelner Benutzer einführen?** Empfehlung: 100 je Benutzer über alle seine Boards, Board-Wege zusammen höchstens 900 (100 bleiben der Pflege der Vorgabe). Alternative: 50 oder 200; Grenzwert im Rahmen, nicht richtungsweisend.

## Nachtrag Detailplanung (2026-12-11, Lauf 77-architekt-2)

Zwei Befunde der Detailplanung; beide ändern das Modell, keine Entscheidung 1–9 fällt. Wo sie widersprechen, gilt dieser Nachtrag (an den Stellen oben verwiesen).

### N1 — Quelle als Spalte, nicht aus der Zeilenzahl (Befund gestalter, Muss)

**Befund**: Entscheidung 1 Variante A sagt „Wahlzeile ohne Zeilen = keine Klassen“, Entscheidung 2 lässt `vorgabe → eigene` bei **leerer Vorgabe** eine leere eigene Liste anlegen. Beides ist dieselbe gespeicherte Form (Wahlzeile, 0 Zeilen); die Lesestelle kann `eigene` (leer) und `keine` nicht unterscheiden — R00123 verlangt unterscheidbare Quellen. Probe (heute rot): bei leerer Vorgabe Board A „Eigene Klassen“, Board B „Keine Klassen“, Neuladen → beide Listen leer, A muss `eigene`, B `keine` melden.

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **a** | **Spalte `Quelle` in `dbo.BoardKlassenwahl` (`CHECK (Quelle IN ('eigene','keine'))`); Lesestelle liest sie, die Zeilenzahl ist nie Quelle der Wahrheit.** Gewählt | ein Zustand, ein Ort, eine Anweisung (Entscheidung 3 unverändert); `eigene` (leer) und `keine` getrennt gespeichert; Wechsel bleiben UPDATE statt Löschen/Anlegen der Wahlzeile; kein Sonderwert in der Liste | „keine ⇒ 0 Zeilen“ ist eine Invariante, die das Schema allein nicht trägt (siehe Festlegung) |
| b | „eigene“ mit leerer Liste unzulässig (`vorgabe → eigene` bei leerer Vorgabe → 409, letzte Klasse nicht entfernbar) | kein neuer Zustand | Kriterium „eigene beginnen als Kopie der Vorgabe“ bricht bei leerer Vorgabe (heute der Normalfall einer neuen Instanz, ADR-0039: keine eingebauten Klassen); Entfernen der letzten Klasse wird verboten oder wechselt still auf `keine` — der Benutzer sieht eine Wahl, die er nicht getroffen hat |
| c | Platzhalterzeile in `BoardKlasse` für „keine“ | keine Spalte | Sonderwert, der in jedem Leser ausgeblendet werden muss (schon in Entscheidung 1 B verworfen) |
| d | `eigene` immer mit mindestens einer Zeile, `keine` = Wahlzeile ohne Zeilen | keine Spalte | `eigene` (leer) entsteht trotzdem (leere Vorgabe, letzte Klasse entfernt) — dasselbe Problem |

**Festlegung zu a**:
- `BoardKlassenwahl (BoardId PK, Quelle, GesetztAm, GesetztVonBenutzerId)`, `UX (BoardId, Quelle)`; `BoardKlasse` trägt `Quelle AS CAST('eigene' AS varchar(6)) PERSISTED` und `FK (BoardId, Quelle) → BoardKlassenwahl (BoardId, Quelle)`: Zeilen unter `keine` sind **im Schema** unmöglich (die Wahl kann ohne Löschen der Zeilen nicht auf `keine` springen). *Vermutung, die der Bau von B1249 belegt*: SQL Server erlaubt den zusammengesetzten Fremdschlüssel auf die persistierte Konstante; sonst Fallback: Invariante im Interactor unter der Boardzeilensperre plus Wächtertest (Fixture „Wahl `keine` mit Zeile“ muss rot sein).
- Lesestelle: `Quelle` kommt aus der Spalte (Entscheidung 3); die Liste ist die der Wahl, nie aus Zeilenzahl abgeleitet. Die Antwort `klassenquelle` bleibt `vorgabe | eigene | keine`.
- Die **neun Paare** (ADR-0082 E2, nun mit leerer Liste unterschieden): `vorgabe→eigene` Wahlzeile `eigene` + Kopie der Vorgabe (leere Vorgabe ⇒ `eigene` mit 0 Zeilen, **Quelle `eigene`**); `vorgabe→keine` Wahlzeile `keine`; `eigene→keine` Zeilen löschen, `Quelle := keine`; `keine→eigene` `Quelle := eigene`, Vorgabe kopieren; `eigene/keine→vorgabe` Zeilen und Wahlzeile löschen; die drei Gleichpaare ändern nichts (auch `eigene` (leer) → `eigene` überschreibt nicht und kopiert nicht erneut; Ereignis und Weckruf nur bei einer Änderung). `klassen.quelle-gesetzt {von, nach}` trägt `von` aus der Spalte.
- Duplizieren (Entscheidung 7): `KlassenwahlKopierenAsync` kopiert `Quelle` mit; die Kopie einer leeren `eigene` ist `eigene` (leer), die einer `keine` ist `keine`, die einer ohne Wahlzeile hat keine.
- Akzeptierte Schwäche: eine eigene, leere Liste folgt einer später gefüllten Vorgabe nicht (wie jede eigene Liste, siehe Konsequenzen); wer sie will, wählt „Vorgabe“.
- Mutanten: Quelle aus Zeilenzahl abgeleitet (`COUNT = 0 ⇒ keine`) ⇒ Probe oben rot; `eigene→keine` löscht Zeilen, aber lässt `Quelle` stehen; Duplizieren kopiert `Quelle` nicht (Kopie von `keine` wird `eigene`); zwei Boards mit leerer Vorgabe, eines `eigene`, eines `keine`, im Allquantor-Test der Lesestellen.

### N2 — Grenze neu eingeführter Identitäten je Benutzer (Befund security-reviewer F10, Muss)

**Befund**: Identitäten werden nie gelöscht (ADR-0048). Jeder Benutzer kann Boards anlegen und wird dort Administrator; 20 Runden „50 neue Schlüssel anlegen, entfernen“ verbrauchen die 1000 allein, danach kann niemand — auch der Superadmin über die Vorgabe nicht — einen neuen Schlüssel einführen. Folge: Denial of Service für alle plus Orakel „bekannt gelingt, neu 409“ über alle je vergebenen Schlüssel (F11).

**Beleg gegen die Empfehlung des Berichts „je Board“**: Die Angriffsmatrix (E1) nimmt an, I0047 begrenze die Boards je Benutzer; I0047 „Flut begrenzen“ (WBS Zeile 505) begrenzt Anfragen je Sekunde und offene Ströme, **nicht** die Zahl der Boards. Ein Konto legt beliebig viele Boards an (jedes mit frischem Zähler) und löscht sie — die Identitäten bleiben. Eine Grenze je Board verschiebt den Angriff von „20 Runden“ auf „10 Boards“; eine Grenze je Benutzer nicht, weil Benutzer nur ein Administrator anlegt (A00051).

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | nur global 1000 (Entwurf) | nichts zu bauen | F10 und F11 offen; ein Konto sperrt alle |
| B | Grenze je Board über `ErstmalsFuerBoardId` (Empfehlung des Berichts, ~100) | einfache Zählung | umgehbar: Boards anlegen und löschen setzt den Zähler zurück; 10 Boards = 1000; Löschen des Boards verwaist die Zählung |
| **C** | **Grenze je Benutzer über `dbo.Klasse.ErstmalsVonBenutzerId` (NULL bei Vorgabe und Bestand): ≤ 100 neu eingeführte Identitäten je Benutzer, die Board-Wege zusammen ≤ 900 (100 Plätze bleiben der Pflege der Vorgabe); gezählt unter derselben Sperre, die die Identität anlegt.** Gewählt | der Verursacher ist das knappe Gut (Benutzer legt nur ein Administrator an), nicht das beliebig vermehrbare Board; der Superadmin kann über die Vorgabe immer einführen, solange 100 Plätze frei sind; eine Regel, ein Zählort | Absprache mehrerer Konten (9 Konten × 100) füllt die 900 — braucht Mittäter mit Konten, die ein Administrator vergeben hat, und trifft nur die Board-Wege; die Vorgabe bleibt pflegbar; Orakel F11 bleibt hinter dem eigenen Deckel (siehe unten) |
| D | Grenze nur für Nicht-Superadmin | Superadmin nie blockiert | zwei Regeln; ein Superadmin-Konto mit Board-Wegen sperrt trotzdem; in C schon erreicht, weil die Pflege der Vorgabe nie auf den Konten-Deckel zählt |
| E | Identitäten ohne Kartenverweis wiederverwenden oder aufräumen | `dbo.Klasse` schrumpft | bricht ADR-0048 (Identität bleibt, Verlauf zeigt per `klasseId` auf sie — Verlaufswerte sind kein Fremdschlüssel, „ohne Kartenverweis“ ist nicht „ohne Verweis“); Wettlauf Aufräumen ∥ Setzen der Klasse; Umbenennen einer Identität lässt den Verlauf lügen; ein neuer Aufräum-Job ohne Szenario |

**Festlegung zu C**:
- Spalte `dbo.Klasse.ErstmalsVonBenutzerId int NULL` (kein Fremdschlüssel, reine Zählspalte; B1249 prüft, wie Benutzer gelöscht werden, und entscheidet FK ja/nein), Index `IX_Klasse_ErstmalsVon (ErstmalsVonBenutzerId)`; der einzige Schreiber der Identität setzt sie beim Anlegen über die **Board-Wege** (`BoardklasseAnlegen`), bei der Pflege der Vorgabe bleibt sie `NULL`. Kein Rückfüllen (Bestand `NULL`).
- Zählen: beim Einführen eines **neuen** Schlüssels (Wiederverwendung kostet nichts, prüft nur Existenz) unter `UPDLOCK, HOLDLOCK` über `dbo.Klasse`: (1) alle ≤ 1000 (Entscheidung 6), (2) Identitäten mit `ErstmalsVonBenutzerId = Aufrufer` < 100, (3) Identitäten mit `ErstmalsVonBenutzerId IS NOT NULL` < 900 — nur für Board-Wege; die Vorgabe prüft nur (1). Die Zählung ist tabellenweit serialisiert (Einführer sind selten, ≤ 1000 Zeilen, kein Heißpfad); ohne diese Breite zählten zwei Boards desselben Benutzers parallel beide 99. Sperrfolge unverändert: Boardzeile → `dbo.Klasse` → `BoardKlasse`.
- Fehler: alle drei Grenzen 409 `klasse.schluessel-erschoepft` (kein neuer Code, ein Wortlaut „Neue Schlüssel sind nicht mehr möglich; bekannte gehen“; kein Hinweis, welche Grenze — weder Zähler noch fremde Konten werden verraten). Die Grenzwerte sind Konstanten, keine Konfiguration.
- Bestand über der Grenze (F9): bekannte Schlüssel bleiben nutzbar, kein Migrationsfehler.
- Orakel F11 bleibt, schwächer: ein Benutzer kann es nur hinter seinem eigenen Deckel (100 Einführungen) und nur über Schlüssel herstellen, die er selbst als „bekannt“ probt; kein Dritter kann es ihm herstellen. Schlüssel sind Sicht der Aufgaben, kein Geheimnis (Matrix F11 Sollte) — akzeptiert.
- Mutanten: Zählung je Benutzer nur je Board; Zählung ohne tabellenweite Sperre (zwei Boards, ein Benutzer, 99 + 99 ⇒ 101); Wiederverwendung eines bekannten Schlüssels zählt mit; die Vorgabe-Pflege zählt auf den Deckel eines Benutzers oder wird von der Reserve ausgeschlossen; `ErstmalsVonBenutzerId` bei der Vorgabe gesetzt; Aufräumen/Löschen von Identitäten.

### Frage an den PO (Nachtrag, ohne Antwort gilt die Empfehlung)

4. **Wie viele neue Klassenschlüssel darf ein einzelner Benutzer einführen?** Empfehlung: 100 je Benutzer über alle seine Boards; die Board-Wege zusammen höchstens 900, damit die Pflege der Vorgabe nie ausgesperrt wird. Hintergrund: Ohne Deckel kann ein einzelner Board-Administrator die 1000 Schlüssel der Instanz in wenigen Minuten allein verbrauchen; danach kann niemand mehr eine neue Klasse einführen. Im Alltag erreicht niemand 100 (die Vorgabe hat typisch ≤ 10). Alternativen: 50 oder 200 — Grenzwert im Rahmen, nicht richtungsweisend.

### Betroffen für den planer (WBS und R00123 ändert der planer)

| Stelle | Änderung |
|---|---|
| B1249 Migration | `BoardKlassenwahl.Quelle` mit CHECK und `UX (BoardId, Quelle)`; `BoardKlasse.Quelle` persistiert + zusammengesetzter FK; `dbo.Klasse.ErstmalsVonBenutzerId` + Index; Prüfung der Benutzerlöschung für FK-Entscheidung |
| B1251 Lesestelle | `Quelle` aus der Spalte; Probe: leere Vorgabe, Board A `eigene` (leer) gegen Board B `keine` unterscheidbar |
| B1252 `KlassenquelleSetzen` | neun Paare mit UPDATE der Spalte (`eigene→keine`, `keine→eigene`), leere eigene Liste und `eigene (leer) → eigene` ohne Wirkung; `von` im Ereignis aus der Spalte |
| B1253, B1254 | Allquantor-Fixture um {eigene leer} und {keine} bei leerer Vorgabe; beide melden verschieden |
| B1255 Duplizieren | `KlassenwahlKopierenAsync` kopiert `Quelle`; Kopie von `eigene (leer)` und `keine` unterscheidbar |
| B1256 | Antwort `quelle` aus der Spalte; Wechsel auf `eigene` bei leerer Vorgabe meldet `eigene` |
| B1258 | der einzige Schreiber setzt `ErstmalsVonBenutzerId` über die Board-Wege, nicht über die Vorgabe |
| B1259 Zählprobe | zusätzlich 99/100/101 je Benutzer, 899/900 für Board-Wege, Reserve für die Vorgabe, zwei Boards desselben Benutzers parallel (99 + 99), Wiederverwendung zählt nicht, 20 Runden Anlegen/Entfernen bleiben bei ≤ 100 |
| B1260 | Abweisung `klasse.schluessel-erschoepft` auch bei Benutzergrenze; Erfolg nach Löschen eines Boards bleibt gezählt |
| R00123 | Kriterium „Quelle `eigene` mit leerer Liste unterscheidbar von `keine`“ (neu); Kriterium zu `klasse.schluessel-erschoepft` um die Benutzergrenze erweitern (Zeile „Instanz kennt 1000 Schlüssel“ bleibt); Szenario „ein Benutzer kann den Schlüsselvorrat nicht allein verbrauchen, der Superadmin führt danach über die Vorgabe weiter ein“ |
| Angriffsmatrix F10 (security-reviewer) | Soll-Zustand nach N2 konkretisiert: je Benutzer 100, Board-Wege 900, Vorgabe-Reserve; Zeilen für zwei Boards ∥ ein Benutzer und Reserve |

## Quellen / Bezüge

- `Source/KanbanE.BL/Klassenvorgabe/` (`KlassenAuskunft.cs`, `KlassenRepository.cs`, `KlassenwahlRepository.cs`, `Klassenwerte.cs`), `Migrationen/0011_klassenvorgabe.sql`, `0020_klasse_faellig_labels.sql`
- `Source/KanbanE.BL/Aufgaben/Lesen/AufgabenleseRepository.cs`, `Aufgaben/Aendern/AufgabenaenderungTransaktion.cs`, `Boards/Ansicht/BoardleseRepository.cs`, `Boards/Spalten/Spaltenzugang.cs`, `Boardkopie/Boardteile.cs`
- `Source/KanbanE.Web/Boards/Boardleseendpunkt.cs`, `Boardsichtantwort.cs`, `Klassenvorgabe/Klassenendpunkt.cs`, `wwwroot/board-sicht.js`, `wwwroot/board-allgemein.js`
- `Dokumentation/Wireframes/D0008.dc.html` (Reiter „Klassen“ deaktiviert), `D0004.dc.html` (Abschnitt Klassen-Vorgabe)
- ADR-0013, 0031, 0039, 0048, 0049, 0054, 0064, 0066, 0071, 0073, 0078; A00088, A00113, A00127, A00130 (`karte/276`)
