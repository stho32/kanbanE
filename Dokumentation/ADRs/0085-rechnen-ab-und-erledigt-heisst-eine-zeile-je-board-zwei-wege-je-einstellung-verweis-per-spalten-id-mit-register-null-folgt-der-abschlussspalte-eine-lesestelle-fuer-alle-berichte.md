# ADR-0085: „Rechnen ab“ und „Erledigt heißt“ — eine Zeile je Board in eigener Tabelle, ein Weg je Einstellung, Verweis per Spalten-Id mit Eintrag im Register, ohne Wahl folgt die Abschlussspalte, eine Lesestelle für alle Berichte

**Status**: Akzeptiert — die Fragen 1 bis 3 unten gelten nach Empfehlung bis zur Antwort des PO
**Datum**: 2026-12-12
**Entscheider**: Claude (autonom, architekt, Auftrag Director, Karte #80 I0080, Lauf 80-architekt-1)
**Kontext-Anforderung**: — (WBS I0080 „Rechnen ab“ und „Erledigt heißt“ setzen, D0008; DoD aus ADR-0066 Entscheidung 4 und ADR-0078 Entscheidung 5; Vision/Auftrag, Abschnitt „Berichte → Grundlagen“)
**Erprobt durch**: nichts gebaut (Auftrag: kein Build); Bestand am Quelltext von `karte/80` (= `main`) gelesen. Vermutung, die der erste Bau-Test belegt: „Erledigt heißt setzen“ und „Spalte entfernen“ gleichzeitig verlieren nichts und verklemmen nicht (Entscheidung 5).
**Ergänzt**: ADR-0013 (Abschlussspalte abgeleitet), ADR-0049 (Verweise per Id), ADR-0064 (nur Sitzung), ADR-0066 (Kopierschritt, Wächter), ADR-0073 (Fehlerform), ADR-0078 (Zugang, Register `Spaltenverweise`, Sperrfolge, Entscheidung 7 „I0080 löst die Kopplung“), ADR-0082/0083/0084 (gleicher Zugangsbaustein `Boardeinstellungszugang`, gleiche Weckruf-Regel, gleicher Bereich „Einrichten“).

## Kontext

Kriterium (WBS I0080): Gegeben ein Board mit den Spalten „Bereit“, „Prüfung“, „Erledigt“, wenn ein Administrator „Rechnen ab 01.11.2026“ und „Erledigt heißt: Prüfung“ setzt, dann beginnen Burndown, Durchsatz und Fever-Chart am 01.11.2026 und zählen eine Karte in „Prüfung“ als erledigt. Eine Kopie des Boards (I0084) trägt beides, die Spalte als die entsprechende Spalte der Kopie. Auftrag: „Rechnen ab“ lässt die Board-Berichte erst an einem Tag beginnen (z. B. nach einer Neuplanung); „Erledigt heißt“ legt je Board die Zielspalte fest, die als erledigt zählt; nur ein Administrator setzt beides, ein Agent nie (I0046).

**Bestand** (`main`, gelesen 2026-12-12):

| Frage | Befund | Fundstelle |
|---|---|---|
| Einstellungen | gibt es nicht: keine Tabelle, kein Weg; die Wörter stehen in Auftrag, WBS, `D00004`, A00113, ADR-0066/0078 und im Wireframe `BoardEinrichten.html` („Berichte und Transkripte“) | `Source/`, `Dokumentation/` |
| Berichte | **keiner gebaut**: Burndown I0141, Durchlaufzeit I0142, Wie lange noch I0143, Fever I0146, CFD I0147, Durchsatz I0148 sind alle `rot`; nur I0141 nennt I0080 unter „Braucht“ | WBS Z. 1315–1322 |
| Abschlussspalte | abgeleitet: aktive Spalte mit höchster Position; Anlegen am Ende, Ordnen an der letzten Stelle und Entfernen der letzten Spalte ändern sie still, auch rückwirkend; ADR-0078 Entscheidung 7 verspricht: „I0080 löst die Kopplung (Verweis per Id, Standard bleibt die letzte Spalte)“ | ADR-0078 Z. 96, D00004 |
| Register | `Spaltenverweise.Bestand` kennt `dbo.Platz` (Art `Karten`); `Verweisart.Einstellung` ist vorbereitet; der Schemawächter verlangt einen Eintrag für jede Tabelle mit `…SpalteId` | `Boards/Spalten/Spaltenverweise.cs`, `Spaltenverweis.cs` |
| Sperrregel | Spaltenschreiber, Kartenbewegungen und Rechte sperren die Boardzeile; **die Boardzeile wird nie geschrieben** (Voraussetzung der Verklemmungsfreiheit in ADR-0078 Entscheidung 5) | ADR-0078 Z. 77–82 |
| Zugang | `Boardeinstellungszugang` (Sitzung → sichtbar 404 → Stufe 403 → Sperre der Boardzeile → Recht unter der Sperre) | ADR-0082 Entscheidung 5 |
| Kopie | `Boardteile`: jede Tabelle mit `BoardId` ist `KopierterBoardteil` oder `NichtKopiert`; `Spaltenabbildung` (alt → neu) liefert der Spaltenschritt an die Folgeschritte | `Boardkopie/Boardteile.cs`, `Spaltenabbildung.cs` |
| Vorgänger | kanbanD rechnet „Erledigt heißt“ als **Ankunft** in der Zielspalte (Weiterzug zählt nicht erneut, Rückzug ist „hinzugekommen“) für Burndown, Durchsatz und Fever; Kumulativer Fluss, Durchlaufzeit und „Wie lange noch“ bleiben bei der Abschlussspalte; ohne Wahl sind alle Zahlen wie vorher | kanbanD `R00166` (AK 1–3, 7, 8) |

**Kräfte / Szenarien (mit Maß)**:
1. **Eine Wahrheit für alle Berichte** — Burndown, Durchsatz, Fever (später Durchlaufzeit, Wie lange noch) lesen dieselbe Stelle; kein Bericht speichert eine Kopie (Probe: Lesestelle liefert nach dem Setzen sofort den neuen Wert; Architekturtest: außerhalb der Lesestelle kein Zugriff auf `dbo.BoardBerichtsbasis`).
2. **Nichts verwaist** — die Spalte, auf die „Erledigt heißt“ zeigt, lässt sich nicht entfernen; Setzen und Entfernen gleichzeitig enden in genau einem Erfolg, 0 Zeilen auf entfernter Spalte, 0 Verklemmungen (Probe: beide Haken-Reihenfolgen, 50 Läufe).
3. **Kein Orakel, keine Fremdeinrichtung** — eine Spalten-Id eines anderen Boards, einer entfernten oder erfundenen Spalte antwortet byte-gleich 404; wer das Board nicht sieht, erfährt nichts; ein Key schreibt nie (Probe: Angriffsmatrix).
4. **Kopie trägt die Einstellung** — das Datum und die Spalte als die **neue** Spalte der Kopie; Änderung an der Kopie lässt das Original unverändert (Probe: Akzeptanzzeile, Wächter).
5. **Ohne Wahl ändert sich nichts** — ein Board ohne Einstellung rechnet wie vorher: ab Beginn, bis zur Abschlussspalte (Probe: Lesestelle für ein neues Board und für ein Bestandsboard ohne Zeile).
6. **Ändern rechnet neu** — nach einer Änderung rechnen alle Berichte beim nächsten Lesen mit dem neuen Wert; gespeicherte Rechenstände (Fever-Punkte je Tag, I0146) werden nicht stillschweigend weiterverwendet (Probe: Weckruf `board.berichtsbasis-geaendert`, Prüfpunkt für I0146).

## Optionen

### Entscheidung 1 — Datenmodell

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Tabelle `dbo.BoardBerichtsbasis (BoardId PK/FK, RechnenAb DATE NULL, ErledigtSpalteId INT NULL FK → dbo.Spalte, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)`, eine Zeile je Board, die Zeile entsteht erst mit dem ersten Setzen.** Gewählt | die Boardzeile bleibt ungeschrieben (Voraussetzung ADR-0078); ein Fremdschlüssel auf `dbo.Spalte` hält die Identität (ADR-0049) und lässt den Schemawächter greifen; beide Werte liest jeder Bericht zusammen, eine Zeile = eine Lesung; ein Boardteil, ein Kopierschritt | eine Migration; die Zeile fehlt für Boards ohne Wahl (Lesen mit `LEFT JOIN`) |
| B | Zwei Spalten an `dbo.Board` | keine neue Tabelle | **schreibt die Boardzeile** (bricht die Sperrfolge „Board → Spalte → Platz, Boardzeile nie geschrieben“ aus ADR-0078 E5: jeder Kartenschreiber hält S darauf); `Board` hat dann einen Fremdschlüssel auf `Spalte`, die einen auf `Board` hat (Ring der Tabellen); `dbo.Board` ist `NichtKopiert`, der Kopierschritt wäre ein Sonderfall im Besitzer des Boards |
| C | Zwei Tabellen (`BoardRechnenAb`, `BoardErledigtHeisst`) | je Einstellung ein Besitzer, ein Wächtereintrag je Wert | zwei Boardteile, zwei Kopierschritte, zwei Lesungen für **einen** Zweck: beide Werte werden nur zusammen gelesen; kein Gewinn |
| D | Schlüssel-Wert-Tabelle `BoardEinstellung (BoardId, Schluessel, Wert)` | beliebig erweiterbar | der Wert „Spalte“ wäre Text ohne Fremdschlüssel (Verweis ohne Identität, bricht ADR-0049, Schemawächter blind); Wertregeln nur im Code; ein Sammelbecken |
| E | in die Tabelle der Berichtsfilter (I0137) legen | „alles für Berichte“ an einem Ort | die Tabelle gibt es nicht; I0137 braucht I0141 und I0141 braucht I0080 — die Reihenfolge ist umgekehrt; Filter ändert jeder Betrachter oft, „Rechnen ab“ nur ein Administrator selten |

**Festlegungen zu A**: Besitzer ist das Board-Topic **`KanbanE.BL/Boards/Berichtsbasis`** (Einstellung des Boards wie `Boards/Termine`, `Boards/Info`). Schreiber der Tabelle ist nur dieses Topic (R4). `RechnenAb` ist ein Kalendertag (`DATE`, ohne Uhrzeit und Zeitzone), Bereich 2000-01-01 bis 2100-12-31 (derselbe wie bei Terminen); „ab“ ist **einschließlich**: der erste Tag, der zählt. `NULL` heißt „von Anfang an“. `ErledigtSpalteId` verweist auf die Spalte per Id; `NULL` heißt **„folgt der Abschlussspalte“** (Entscheidung 3). Die Zeile wird beim ersten Setzen eingefügt (unter der Boardsperre, daher ohne Wettlauf um den Schlüssel); setzt der Administrator beide Werte zurück, **bleibt** die Zeile mit zwei `NULL` stehen (kein Löschen, kein zweiter Zustand „Zeile fehlt“ gegen „Zeile leer“ — beide lesen sich gleich). Migration: nächste freie Nummer zum Bauzeitpunkt **über alle Zweige** (`karte/77` hat `0039`, `karte/79` bringt eine eigene), nur `CREATE TABLE`, **kein Rückfüllen**.

### Entscheidung 2 — Wege

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | Ein `PUT /api/boards/{slug}/berichtsbasis {rechnenAb, erledigtSpalteId}` setzt beide | ein Aufruf je Formular | zwei Administratoren, die **verschiedene** Felder ändern, überschreiben einander mit dem alten Stand des anderen Feldes (verlorene Änderung); mit `version` würde die Abweisung unnötig oft (verschiedene Felder) |
| **B** | **Ein Weg je Einstellung: `PUT /api/boards/{slug}/rechnen-ab {"datum": "yyyy-MM-dd" \| null}` und `PUT /api/boards/{slug}/erledigt-heisst {"spalteId": n \| null}`; beide antworten 200 mit dem ganzen Zustand.** Gewählt | je Handlung ein Weg (Muster ADR-0078/0084); jede Handlung setzt einen **absoluten** Wert, also trifft ein Wettlauf nur dieselbe Einstellung, und dort gilt „letzter Schreiber gewinnt“ mit Ereignis je Änderung (Alt und Neu); die Antwort zeigt, was gilt | zwei Wege statt einem; die Seite sendet bei „Speichern“ höchstens zwei Aufrufe (nur die geänderten) |
| C | `PATCH` mit Teilkörper (fehlend = unverändert) | ein Weg, ein Körper | „fehlend“ und `null` müssen unterscheidbar sein (strenger Lesevorgang gegen Hausregel „unbekannte Felder 400“); die Beschreibung des Weges wird zum Sonderfall |

**Gewählt B.** Körper je Weg ein JSON-Objekt mit **genau einem** Feld (fehlt es oder kommt ein anderes: `400 anfrage.ungueltig`); `datum` als Text `yyyy-MM-dd` **streng** (kein Zeitanteil, kein anderes Format, `null` setzt zurück), `spalteId` als ganze JSON-Zahl 1…2147483647 (`1.0`, Text, `true` → 400; `null` setzt zurück). Eine Handlung, die den Wert nicht ändert (gleiches Datum, gleiche Spalte, `null` auf `null`), schreibt nichts, meldet nichts und antwortet 200. Antwort beider Wege und des Lese-Wegs: `{rechnenAb: "2026-11-01" | null, erledigtHeisst: {spalteId, name, gesetzt}}` (Entscheidung 4).

### Entscheidung 3 — „Erledigt heißt“: Verweis, Vorgabe, Entfernen

- **Verweis per Spalten-Id mit Fremdschlüssel auf `dbo.Spalte`** (ADR-0049; nie per Name — eine Umbenennung von „Prüfung“ in „Review“ lässt die Einstellung gelten). Die Spalte muss **aktiv** (`EntferntAm IS NULL`) und **auf diesem Board** sein; sonst `404 spalte.nicht-gefunden`, **byte-gleich** für „gibt es nicht“, „gehört zu einem anderen Board“, „entfernt“ (kein Orakel). Gesucht wird die Spalte immer **mit `BoardId`**. Ein Fremdschlüssel allein kann „gleiches Board“ nicht sagen; die Prüfung steht in der Integration unter der Sperre (Mutant: Suche ohne `BoardId`).
- **Vorgabe `NULL` = folgt der Abschlussspalte** (die abgeleitete: aktive Spalte mit höchster Position). Warum nicht „beim Anlegen des Boards die letzte Spalte eintragen“: verlangte ein Rückfüllen aller Bestandsboards, einen zweiten Schreiber im Board-Anlegen und Duplizieren, und jede später „vergessene“ Zeile wäre ein stiller Fehler; mit `NULL` bleibt jedes Board ohne Wahl rechnerisch **genau wie vorher** (Szenario 5) und die Kopie eines Boards ohne Wahl bleibt ohne Wahl. Die Lesestelle löst auf (Entscheidung 4) und nennt, **ob** gesetzt wurde (`gesetzt`).
- **Entfernen der Spalte**: der Eintrag `dbo.BoardBerichtsbasis` steht im Register `Spaltenverweise` (Art `Einstellung`, Zählanweisung `SELECT COUNT(*) FROM dbo.BoardBerichtsbasis WITH (READCOMMITTEDLOCK) WHERE ErledigtSpalteId = @SpalteId`); die Spalte, auf die „Erledigt heißt“ zeigt, ist **nicht entfernbar**: `409 spalte.in-verwendung` (ADR-0078, ohne Zusatzfeld). Der Administrator setzt „Erledigt heißt“ zuerst zurück oder um. Die Spalte weich entfernen ist so nie ein Weg zu einem Verweis ins Leere.
- **Ordnen, Anlegen, Umbenennen** ändern „Erledigt heißt“ **nicht**, solange es gesetzt ist; die Abschlussspalte wechselt dann weiter still für alle, die ihr folgen (`gesetzt: false`). Der Hinweis der Spalten-Seite „danach ist X die Abschlussspalte“ (ADR-0078 E7 b) sagt zusätzlich, ob „Erledigt heißt“ ihr folgt oder fest steht (Prüfpunkt A00128; Sollte).
- **Eine Spalte, keine Position**: wer „Prüfung“ wählt, wählt die Spalte; Umordnen verschiebt die Einstellung mit.

### Entscheidung 4 — Lesen

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | Beide Werte im Boardlesen `GET /api/boards/{slug}` | ein Aufruf | der heiße Pfad (jede Boardsicht, auch mit 10 000 Karten) trägt Werte, die nur Einrichten und Berichte brauchen |
| **B** | **Eigener Weg `GET /api/boards/{slug}/berichtsbasis` für jeden, der das Board sieht (auch Eingeladene und Keys) und **eine** Lesestelle `Boardberichtsbasis.LiesAsync(boardId)` in BL, die alle Berichte rufen.** Gewählt | Boardlesen bleibt schlank; Agenten lesen die Basis für eigene Auswertungen; die Berichte (auf dem Server gerechnet) und die Einrichtungsseite lesen **dieselbe** Anweisung; nicht sichtbar, gelöscht, archiviert: `404 board.nicht-gefunden` | ein Aufruf mehr für die Seite |
| C | beides | bequem | zwei Wahrheiten, die auseinanderlaufen |

**Gewählt B.** Die Lesestelle liefert eine Zeile aus **einer** Anweisung (`LEFT JOIN` der Einstellung, Auflösung der Vorgabe in derselben Anweisung): `RechnenAb` (Datum oder leer), `ErledigtSpalteId` (**wirksam**: die gesetzte oder die abgeleitete Abschlussspalte), `Gesetzt` (ja/nein), `Abschlussspalte` (Id der abgeleiteten, für die Berichte, die ihr weiter folgen). Der Weg zeigt zusätzlich den **Namen** der wirksamen Spalte (aufgelöst beim Lesen, nie gespeichert; als Fremdtext nur über `textContent`, X00013). **Regel für alle Leser**: kein Bericht, Cache oder Export speichert `RechnenAb` oder `ErledigtSpalteId` als Schlüssel oder Kopie; Prüfpunkt im Review und Architekturtest (nur das Topic `Berichtsbasis` greift auf die Tabelle zu). Die Kopfleiste jedes Berichts nennt, was zählt („Erledigt heißt: Prüfung“, „Rechnen ab 01.11.2026“) — I0153.

**Rechenvertrag für die Berichte** (aus kanbanD `R00166`, hier festgehalten, **gerechnet** wird in I0141/I0146/I0148, nicht hier): (a) `RechnenAb` ist die **untere Grenze** des Zeitraums eines Board-Berichts, ein später beginnender Zeitraumfilter (I0137) schneidet weiter, nie früher; Ereignisse vor dem Tag zählen weder als Zugang noch als Abgang; (b) mit gesetzter Spalte zählt die **Ankunft** in ihr als „erledigt“, ein Weiterzug zählt nicht erneut, ein Zug zurück ist „hinzugekommen“; (c) Burndown, Durchsatz und Fever-Chart folgen der Einstellung, **Kumulativer Fluss, Durchlaufzeit und „Wie lange noch“ folgen weiter der Abschlussspalte** (Frage 3); (d) die Tageszuordnung der UTC-Zeitpunkte (Zone des Tages) entscheidet der erste Bericht (I0141), nicht diese Einstellung; sie speichert einen Kalendertag.

### Entscheidung 5 — Recht, Zugang, Abweisungsfolge, Nebenläufigkeit

Nur Sitzung, nur Administrator des Boards oder Superadmin; **kein** `.AuchMitKey()` (ADR-0064; I0046: Einstellungen ändert ein Agent nie, ein Key bekommt 403, bevor der Rumpf gelesen wird). Zugang: `Boardeinstellungszugang`; **keine eigene Sperre auf `dbo.Board`**.

Folge: 401 → Key `403 anmeldung.sitzung-erforderlich` (Middleware, vor Pfad und Board; auch für unbekannte Slugs) → Pfad (`slug`, Punktsegmente nach A00129/A00130) → Board nicht sichtbar, gelöscht oder archiviert `404 board.nicht-gefunden` → sichtbar ohne Administrator `403 recht.fehlt` → `415 anfrage.kein-json` → `413 anfrage.zu-gross` → Körper `400 anfrage.ungueltig`, dann Wert `400 berichtsbasis.datum-ungueltig` bzw. `berichtsbasis.spalte-ungueltig` → Spalte nicht auf diesem Board, entfernt oder unbekannt `404 spalte.nicht-gefunden` → Erfolg. **Körper-Grenze** (Projektregel „Body-Grenze vor dem Bau“): **1024 Byte** je Weg, geprüft vor dem Puffern; Grenzprobe fürs Gate: Content-Length und chunked über der Grenze → `413`, nichts geschrieben.

**Sperrfolge**: Boardzeile (`UPDLOCK, ROWLOCK`, im Zugang) → Spalte lesen (aktiv, mit `BoardId`) → Zeile der Einstellung (`INSERT` oder `UPDATE`). Die Boardzeile wird nie geschrieben. Wettlauf mit dem Entfernen: **das Entfernen nimmt dieselbe Boardsperre zuerst** (ADR-0078 E5), beide laufen also nacheinander — kein `HOLDLOCK` auf der Spalte nötig:
- **Fall 1 (Setzen zuerst)**: das Entfernen wartet an der Boardzeile, zählt danach den Verweis → `409 spalte.in-verwendung`.
- **Fall 2 (Entfernen zuerst)**: das Setzen liest nach der Sperre `EntferntAm IS NOT NULL` → `404 spalte.nicht-gefunden`.
- Mutant, der rot werden muss: das Setzen **ohne** Boardsperre (Prüfung und Schreiben getrennt) → die Probe „Setzen ∥ Entfernen“ in **beiden** Haken-Reihenfolgen (Haken im Setzen zwischen Prüfung und Schreiben; Haken im Entfernen nach der Zählung) findet eine Zeile auf entfernter Spalte. **Deterministische Probe mit Haken**, nicht nur Threads (`gemeinsam/gelerntes.md`, Prüfen-dann-Handeln); 50 Läufe, 0 Verklemmungen (1205).

### Entscheidung 6 — Duplizieren (DoD aus ADR-0066)

`Boardteile` bekommt den Eintrag `dbo.BoardBerichtsbasis` → `KopierterBoardteil` (Schritt `BerichtsbasisKopierenAsync`, Besitzer `Boards/Berichtsbasis`; kopiert `RechnenAb`, `ErledigtSpalteId` **über die `Spaltenabbildung`** auf die neue Spalte; ersetzt `BoardId`, Audit durch den Kopierer; eine `INSERT … SELECT`-Anweisung, nur wenn die Vorlage eine Zeile hat, die mindestens einen Wert trägt; der Schritt liegt **nach** dem Spaltenschritt). Eine Vorlage ohne Wahl liefert eine Kopie ohne Wahl (die Kopie folgt ihrer eigenen Abschlussspalte). Zeile im Wächter-Fixture (Vorlage mit gesetzten Werten, `ErledigtSpalteId` auf eine **mittlere** Spalte, damit „neue Spalte“ von „letzte Spalte“ unterscheidbar ist); Akzeptanzzeile „Kopie trägt die Einstellung“ (Kopie hat dasselbe Datum und „Erledigt heißt“ auf **ihre** Spalte „Prüfung“ mit anderer Id; Änderung an der Kopie lässt die Vorlage unverändert; Vorlage ohne Wahl → Kopie ohne Wahl). `BleibtBeimLoeschenWeil`: „Die Einstellung bleibt gespeichert und ist unwirksam; sie hält keine Spalte fest, weil beim Löschen des Boards alle Spalten bleiben.“ Der Schritt prüft die Obergrenzen nicht neu.

### Entscheidung 7 — Ereignisse und Live

`BoardEreignis` bekommt `board.rechnen-ab-gesetzt` (`{alt, neu}` als Datum oder leer) und `board.erledigt-heisst-gesetzt` (`{alt, neu}` als **Spalten-Ids** oder leer, Namen stehen nicht im Verlauf, sie sind Fremdtext und änderbar). Je Handlung genau eine Zeile in derselben Transaktion; eine unveränderte Handlung schreibt nichts. Nach dem Commit meldet der Verteiler `board.berichtsbasis-geaendert` (beide Arten laden dasselbe nach), Rahmen **ohne** Inhalt. Offene Sichten (Einrichten · Berichte, später jeder Bericht) laden die Basis neu; **Prüfpunkt I0146**: Fever-Punkte, die je Tag gespeichert werden, trennen sich von einem Stand, der mit anderer Basis gerechnet wurde (der Weckruf und die Verlaufszeile sind der Anlass; wie neu gerechnet wird, entscheidet I0146). Protokoll: `board.berichtsbasis gesetzt boardId=… art=rechnen-ab|erledigt-heisst` ohne Wert (X00001).

### Entscheidung 8 — Oberfläche

- **Reiter „Berichte“ unter „Einrichten“** (D0008; im Wireframe `BoardEinrichten.html` als Abschnitt „Berichte und Transkripte“ vorgezeichnet, in D0008 **nicht** gezeichnet): „Rechnen ab“ (Datumsfeld mit Tastaturweg, leer = von Anfang an) und „Erledigt heißt“ (Auswahl der aktiven Spalten in Reihenfolge; die erste Option „Abschlussspalte (folgt der letzten Spalte)“ = `null`, mit dem Namen der aktuell letzten Spalte), je Feld ein „Speichern“ und ein „Zurücksetzen“; Zustand nach jedem Senden aus der Antwort (nicht optimistisch); Fehler 400/403/404 in Worten. Der Reiter ist Heimat der künftigen Fever-Einstellungen (I0081) und des Berichtsfilters, ohne dass dies hier entschieden wird. Erreichbar für Administrator und Superadmin.
- Spaltennamen nur über `textContent`; ein Datum in der Zukunft zeigt den Hinweis „Berichte beginnen erst an diesem Tag“ (Frage 1).
- **Regel in zwei Sprachen**: der Datumsbereich 2000–2100 und das strenge Format gelten im Browser und auf dem Server; die Abnahme proben mit dem größten und kleinsten zulässigen Wert **beider** Seiten (`gemeinsam/gelerntes.md`). Der strenge Datumsparser ist **einer** (kein dritter Nachbau neben `Faelligkeitsregel` und `Termindatum`): wer als zweiter baut, zieht ihn heraus.
- **Artboard nötig (gestalter, vor dem Bau der Oberfläche; Freigabe product-owner)**: D0008 „Einrichten · Berichte“ (leer/gesetzt, Auswahl offen, Hinweis Zukunft, sendet, 400-/403-/404-Fälle, Ladefehler; 320 und 1280 px, hell und dunkel).

## Entscheidung (Zusammenfassung)

1. **Tabelle `dbo.BoardBerichtsbasis`**, eine Zeile je Board (entsteht beim ersten Setzen), `RechnenAb DATE NULL`, `ErledigtSpalteId INT NULL` mit Fremdschlüssel; Besitzer das Topic `Boards/Berichtsbasis`; Boardzeile bleibt ungeschrieben.
2. **Ein Weg je Einstellung**: `PUT /api/boards/{slug}/rechnen-ab`, `PUT …/erledigt-heisst`; `null` setzt zurück; unveränderte Handlung schreibt nichts.
3. **`NULL` bei „Erledigt heißt“ = folgt der Abschlussspalte**; die gesetzte Spalte ist per Id verwiesen, im Register `Spaltenverweise` eingetragen, Entfernen → `409 spalte.in-verwendung`; fremde, entfernte, unbekannte Spalte → byte-gleich `404 spalte.nicht-gefunden`.
4. **Eine Lesestelle** `Boardberichtsbasis.LiesAsync` und der Lese-Weg `GET …/berichtsbasis` für jeden, der das Board sieht; kein Bericht speichert eine Kopie; Rechenvertrag für die Berichte.
5. **Nur Administrator oder Superadmin mit Sitzung**, kein Key; Folge 401 → 403 Key → 404 Board → 403 Recht → 415 → 413 (1 KiB) → 400 → 404 Spalte; Sperrfolge Boardzeile → Spalte → Zeile; Wettlauf Setzen ∥ Entfernen mit Haken, beide Reihenfolgen.
6. **Duplizieren** kopiert beides, die Spalte über die `Spaltenabbildung`.
7. **Ereignisse** `board.rechnen-ab-gesetzt`, `board.erledigt-heisst-gesetzt` (Ids), Weckruf `board.berichtsbasis-geaendert` ohne Inhalt.
8. **Oberfläche**: Reiter „Berichte“ unter „Einrichten“, Artboard zuerst.

## Konsequenzen

- Positiv: die Kopplung der Berichte an die letzte Spalte ist gelöst (ADR-0078 E7 c); ein Board ohne Wahl rechnet unverändert; alle Berichte teilen eine Lesestelle; I0081 findet das Muster „Einstellung mit Spaltenverweis“ fertig vor.
- Kosten: eine Migration, eine Tabelle, ein Boardteil, zwei Schreibwege, ein Lese-Weg, ein Eintrag im Register, ein Reiter.
- Nicht gelöst: die Tageszone der Berichte (I0141); das Neurechnen gespeicherter Fever-Punkte (I0146); der Verweis `ErledigtSpalteId` führt nicht über Boards hinweg (Fremdschlüssel allein prüft das nicht, die Integration prüft es).
- Schreibweg mit Zugriffsgrenze und neuer Verweis auf eine fremde Spalten-Id ⇒ **schlanke Angriffsmatrix** (Label `sicherheit`); sichtbare Änderung ⇒ Label `oberflaeche`.
- **Durchsetzung**: Schemawächter (Register `Spaltenverweise` und `Boardteile` kennen die Tabelle), Architekturtest „nur das Topic `Berichtsbasis` greift auf `dbo.BoardBerichtsbasis` zu“, Beschreibungsprobe der Zugangsgrenze (A00063: `PUT` ohne `.AuchMitKey()`, `GET` mit).

## Pre-Mortem

*Es ist drei Monate später und die Einstellungen haben Ärger gemacht, weil …*
- … eine Spalte entfernt wurde, auf die „Erledigt heißt“ zeigte, und der Burndown ins Leere rechnete. Gegenmittel: Register-Eintrag, Wächter, Wettlaufprobe mit Haken (Früh-Indikator: eine Zeile mit `EntferntAm` gesetzt auf der verwiesenen Spalte).
- … zwei Berichte verschiedene Spalten für „erledigt“ nahmen, weil einer die Abschlussspalte selbst ableitete. Gegenmittel: eine Lesestelle, Architekturtest „nur `Berichtsbasis` greift auf die Tabelle zu“, Kopfleiste nennt die Spalte (I0153).
- … die Kopie auf die Spalte der **Vorlage** zeigte. Gegenmittel: Abbildung im Schritt, Fixture mit mittlerer Spalte, Akzeptanzzeile mit anderer Id.
- … Administratoren sich überschrieben, ohne es zu merken. Gegenmittel: je Einstellung ein Weg, Ereignis mit Alt und Neu (der Verlauf zeigt es); echte Gleichzeitigkeit an **einem** Wert ist selten und bleibt „letzter gewinnt“.
- … ein Agent die Basis änderte. Gegenmittel: kein `.AuchMitKey()`, Beschreibungsprobe (A00063).
- … „Rechnen ab“ in der Zukunft leere Berichte machte und niemand wusste warum. Gegenmittel: Hinweis in der Seite und Kopfleiste (I0153).
- … ein Bericht die Basis zwischengespeichert hat und nach einer Änderung weiter alte Zahlen zeigte. Gegenmittel: Regel „keine Kopie“, Weckruf, Prüfpunkt I0146 für gespeicherte Fever-Punkte.

## Fragen an den PO — mit Empfehlung (ohne Antwort gilt die Empfehlung)

1. **Darf „Rechnen ab“ in der Zukunft liegen?** Empfehlung: ja (Neuplanung im Voraus; die Seite und die Kopfleiste nennen, dass die Berichte erst dann beginnen). Alternative: nur bis heute.
2. **Ist „Erledigt heißt“ zugleich die Zielspalte des Fever-Charts?** Empfehlung: ja — **eine Wahl je Board für drei Berichte** (kanbanD `R00166`, AK 5; das Kriterium von I0080 verlangt es: das Fever-Chart „zählt eine Karte in Prüfung als erledigt“). Folge: I0081 speichert **keine eigene Zielspalte**, die Fever-Einstellungen (Puffer, Perzentil, Woche, Zonen, Auflösung, Zieltermin) lesen die Spalte aus I0080; der planer ändert I0081. Alternative: zwei Einstellungen, die der Administrator abgleichen muss (zwei Wahrheiten).
3. **Welche Berichte folgen „Erledigt heißt“?** Empfehlung: Burndown, Durchsatz und Fever-Chart; Kumulativer Fluss, Durchlaufzeit und „Wie lange noch“ folgen weiter der Abschlussspalte (wie kanbanD AK 8). Die WBS nennt bei I0147 „bis zur Zielspalte des Boards“ — der planer klärt das Wort („Zielspalte“ ist hier die Abschlussspalte). „Rechnen ab“ gilt für **alle** Board-Berichte.

## Betroffen für den planer (WBS und Anforderung ändert der planer)

- **Kriterium aufteilen** (Muster I0079): die zweite Hälfte „… dann beginnen Burndown, Durchsatz und Fever-Chart am 01.11.2026 und zählen eine Karte in ‚Prüfung‘ als erledigt“ ist ohne die Berichte (alle `rot`) nicht prüfbar. I0080 wird am **Lese-Weg** abgenommen: „… dann liest die API beide Werte zurück (`GET /api/boards/{slug}/berichtsbasis`: `rechnenAb` `2026-11-01`, `erledigtHeisst` die Spalte „Prüfung“ mit `gesetzt`), das Entfernen von „Prüfung“ wird mit `409 spalte.in-verwendung` abgewiesen, und die Kopie trägt beides mit **ihrer** Spalte.“ Die Berichtshälfte wandert in die Berichte: **I0141 Burndown** (Braucht schon I0080: ein Kriterium „Rechnen ab 01.11. ⇒ erster Tag 01.11., eine Karte, die in ‚Prüfung‘ ankommt, zählt als ‚− erledigt‘“), **I0148 Durchsatz** (heute Braucht nur I0062: I0080 ergänzen) und **I0146 Fever** (Braucht I0081, I0062: I0080 ergänzen); die übrigen Board-Berichte (I0142, I0143, I0147) bekommen „Braucht I0080“ nur für „Rechnen ab“. **Diese Berichts-Interactions können das Kriterium wirklich abnehmen** — der erste gebaute (I0141) trägt die Probe, die anderen übernehmen sie. Ohne Aufteilung blockiert I0080 auf I0141 (Alternative: Rückweg `kriterium_fehlt`; Empfehlung: aufteilen, nicht zurück).
- I0081: keine eigene Zielspalte (Frage 2); der Verweis steht schon in I0080.
- I0080 braucht Bubbles: Migration, Wertregeln (`Berichtsbasisdatum` mit dem einen strengen Datumsparser, `Erledigtspalte`), Repository `Boards/Berichtsbasis` (Setzen beider Werte, Lesen, Kopieren), Interactor je Handlung über `Boardeinstellungszugang`, Endpunkte samt Beschreibung (`.Beschreibe`, `.Fehler`, A00121; 1 KiB), Eintrag im Register `Spaltenverweise` (Art `Einstellung`) und Eintrag in `Boardteile`, Ereignisarten und Weckruf, Seite „Berichte“, Treiber, Testfälle, Wächter; Akzeptanzzeilen „Kopie trägt die Einstellung“ und „Spalte, auf die die Einstellung verweist, lässt sich nicht entfernen: 409 `spalte.in-verwendung`“.

## Quellen / Bezüge

ADR-0013, ADR-0049, ADR-0064, ADR-0066, ADR-0073, ADR-0078, ADR-0082 (Karte #77), ADR-0083 (Karte #78), ADR-0084 (Karte #79); A00113, A00127, A00128, A00129, A00130; D00004; X00001, X00007, X00013; `Dokumentation/Auftrag/kanbanE-auftrag.md` (Berichte → Grundlagen), `Dokumentation/Auftrag/Wireframes/BoardEinrichten.html`, `Bericht.html`; kanbanD `Anforderungen/R00166-erledigt-heisst-je-board-fuer-burndown-durchsatz-und-fever-chart.md`, `R00079`.
