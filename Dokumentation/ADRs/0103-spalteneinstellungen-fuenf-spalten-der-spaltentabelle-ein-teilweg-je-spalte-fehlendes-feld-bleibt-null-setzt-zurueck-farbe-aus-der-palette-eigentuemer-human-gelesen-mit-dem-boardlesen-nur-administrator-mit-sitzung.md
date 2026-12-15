# ADR-0103: Spalteneinstellungen — fünf Spalten der Spaltentabelle, ein Teilweg je Spalte (fehlendes Feld bleibt, `null` setzt zurück), Farbe aus der Palette, Eigentümer `human`, gelesen mit dem Boardlesen, nur Administrator mit Sitzung

**Status**: Akzeptiert — getragen vom Bestand am Quelltext von `karte/76` (= `main` 77e730e6) und von ADR-0078, ADR-0084, ADR-0086; gebaut und gemessen ist nichts. Die Fragen 1 bis 5 unten gelten nach Empfehlung bis zur Antwort des product-owner; keine hält den Bau auf.
**Datum**: 2026-12-15
**Entscheider**: Claude (autonom, architekt, Karte #76, Lauf 76-architekt-1)
**Kontext-Anforderung**: — (WBS I0076 „Spalteneinstellungen setzen“, D0008, kein Requirement; DoD aus ADR-0066 Entscheidung 4 und ADR-0078 Entscheidung 5; Vision/Auftrag, Abschnitt „Spalten“ und „Regeln für Agenten“)
**Erprobt durch**: —
**Ergänzt**: ADR-0066 (Kopie, Wächter), ADR-0078 (Zugang, Sperrfolge; Entscheidung 6: der Weckruf `spalte.eingestellt` löst wie die vier Spaltenarten das Nachladen der Spaltenstruktur aus), ADR-0084 und ADR-0086 (Muster Einstellung, Palette, Teilweg), ADR-0088 und ADR-0089 (Wirkung jedes Wegs), ADR-0090 (Beschreibung der Wege), ADR-0101 (Agentensperre, auf `karte/46`, noch nicht auf `main`), ADR-0102 (Nachladen, auf `karte/61`, noch nicht auf `main`)

## Kontext

Kriterium (WBS I0076): Gegeben die Spalte „In Arbeit“, wenn ein Administrator WIP-Grenze 3, Notiz, Hintergrundfarbe, Eigentümer `human` und Datums-Trenner setzt, dann liest die API genau diese Werte zurück, und das Board zeigt sie nach dem nächsten Laden. Eine Kopie des Boards (I0084) trägt die Werte an der entsprechenden Spalte der Kopie. Die Werte lesen später I0044 (WIP-Grenze für Agenten), I0045 (Eigentümer Mensch) und I0059 (Spaltenkopf und Datums-Trenner zeigen); alle drei „Braucht I0076“ (WBS Z. 576, 577, 730).

**Bestand** (`main` 77e730e6, gelesen 2026-12-15):

| Frage | Befund | Fundstelle |
|---|---|---|
| Schema | `dbo.Spalte`: `Id`, `BoardId`, `Name` (`NVARCHAR(200)`), `Position`, Audit, `EntferntAm`; keine Einstellung | `Migrationen/0003_boards.sql:36` |
| Schreiben | vier Wege (`POST …/spalten`, `PUT …/name`, `PUT …/stelle`, `DELETE …/spalten/{id}`), Wirkung `BoardAdministrator`, nur Sitzung, 2 KiB | `Spaltenendpunkt.cs` |
| Lesen | `GET /api/boards/{slug}` liefert je Spalte `{id, name, istAbschluss, anzahl, karten, weiter}` aus **einer** Abfrage; Tests halten `Abfragen == 1` und `GelieferteZeilen ≤ Spalten × (Seite + 1)` | `Boardsichtantwort.cs`, `BoardleseRepository.cs`, `KartenmetadatenLeseaufwandTests.cs:30` |
| Oberfläche | der Spaltenkopf zeigt Name und Zahl (`baueKopf`); die Seite „Einrichten · Spalten“ (`board-spalten.js`) benennt um, ordnet, entfernt — ohne Einstellungen; das Token `--kd-spalte-anteil` steht in drei Themenblöcken und wird nirgends benutzt | `board-sicht.js:792`, `kd-tokens.css:53`, `:99`, `:137` |
| Kopie | `Boardteile`: `dbo.Spalte` kopiert `Name`, `Position`; der Wächter verlangt, dass jede Spalte einer Boardtabelle als kopiert oder ersetzt benannt ist | `Boardteile.cs`, `BoardRepository.cs` (`KopiereAktiveSpalten`) |
| Entfernen | Register `Spaltenverweise` zählt `dbo.Platz` (Karten) und `dbo.BoardBerichtsbasis` (Einstellung, 409 `spalte.in-verwendung`); `dbo.Spaltenwechsel` hängt nur an | `Spaltenverweise.cs` |
| Palette | `Farbpalette.Namen` (16) mit Tokens `--kd-c-<name>` je Thema; Signale, Termine und Klassen benutzen sie | `Farbpalette.cs`, `kd-tokens.css:29` |
| Zugang | `Boardeinstellungszugang` (Sitzung, Sicht 404, Recht 403, Sperre der Boardzeile, Recht unter der Sperre erneut), `Spaltenzugang` bildet ihn ab | `Spaltenzugang.cs` |
| Sperren der Karten | Bewegen nimmt zuerst die Boardzeile (`UPDLOCK`), dann die Zielspalte `HOLDLOCK`; Anlegen nimmt die Boardzeile nicht, liest die Spalte aber `HOLDLOCK` | `PlatzRepository.cs:55`, X00007 |

**Kräfte / Szenarien (mit Maß)**:

1. **Nichts geht verloren** — zwei Administratoren setzen gleichzeitig verschiedene Felder derselben Spalte (zwei Sitzungen, beide Reihenfolgen): beide Werte stehen danach, 0 verlorene Felder; setzen sie dasselbe Feld, zeigt die Kette der Ereignisse `alt` des zweiten gleich `neu` des ersten.
2. **Kein Orakel, keine Fremdeinrichtung** — wer das Board nicht sieht, bekommt dieselbe 404 wie für ein unbekanntes Board; wer es nur sieht, ändert nichts (403, nichts geschrieben); ein Agent ändert nie (ADR-0101), liest aber.
3. **Boardlesen bleibt schlank** — das Öffnen eines Boards bleibt eine Abfrage und `GelieferteZeilen ≤ Spalten × (Seite + 1)`; die Antwort wächst je Spalte um fünf kleine Felder (Notiz höchstens 200 Codepunkte).
4. **Kopie trägt die Einstellung** — die Kopie hat die fünf Werte an der entsprechenden Spalte; ändert man sie dort, bleibt die Vorlage gleich.
5. **Lesbar in beiden Themen** — für jede der 16 Farben und jedes Thema hält jede Textfarbe des Spaltenkopfs mindestens 4,5:1 auf dem Spaltengrund.
6. **Eine Wahrheit je Regel** — Server und Browser kennen dieselben Grenzen (WIP 1 bis 9999, Notiz 200 Codepunkte, 16 Farben): beide Seiten werden mit dem größten und dem kleinsten zulässigen Wert und dem ersten unzulässigen gegengeprobt.
7. **Eine Spalte mit Einstellungen bleibt entfernbar** — eine leere Spalte mit Notiz und Farbe lässt sich entfernen (204); keine Einstellung hält eine Spalte fest.

## Optionen

### Entscheidung 1 — Datenmodell

| | Variante | Stärke | Benannte Schwäche |
|---|---|---|---|
| **A** | **Fünf Spalten in `dbo.Spalte`** (`WipGrenze`, `Notiz`, `Farbe`, `Eigentuemer`, `Datumstrenner`). Gewählt | die Werte sind Eigenschaften der Spalte, nicht ein Verweis auf sie: kein Eintrag im Register, nichts hält das Entfernen fest (Szenario 7); das Boardlesen liest die Zeile ohnehin (Szenario 3, eine Abfrage); I0044 und I0045 lesen die Werte in der Lesung der Spaltenzeile, die die Karten-Schreiber schon sperren; die Kopie nimmt sie mit in ihre eine `INSERT … SELECT`-Anweisung; die Domäne nennt sie Bestandteile der Spalte (D00003) | die Tabelle wird breiter (fünf Spalten, nur `Notiz` ist groß); die Notiz wiederholt sich im Lesen je Kartenzeile der Spalte (siehe Konsequenzen, Schwäche 2) |
| B | eine Tabelle `dbo.SpalteEinstellung` (1:1, Zeile erst beim ersten Setzen, wie `BoardBerichtsbasis`) | Spaltentabelle bleibt schmal; Muster ADR-0085 | die Tabelle zeigt auf die Spalte: Eintrag im Register, und eine Spalte mit Notiz wäre 409 `spalte.in-verwendung` — der Mensch müsste vor dem Entfernen jede Einstellung einzeln leeren; das Lesen braucht einen `LEFT JOIN` im heißen Pfad und bricht `Abfragen == 1` nicht, kostet aber je Spalte einen Zugriff; ein zweiter Ort, an dem „die Zeile der Spalte“ gelesen und gesperrt wird (I0044 müsste zwei Zeilen sperren) |
| C | ein Dokument `Einstellungen NVARCHAR(MAX)` (JSON) in `dbo.Spalte` | eine Spalte, jedes weitere Feld ohne Migration | die Datenbank kann weder Grenzen noch Farbmenge prüfen (der letzte Riegel fehlt); I0044 und I0045 müssten JSON in der Sperre lesen; die Kopie und der Wächter sehen nur ein Feld |

**Gewählt A.** Besitzer ist das Topic **`KanbanE.BL/Boards/Spalten`**; einziger Schreiber der fünf Spalten ist `SpaltenRepository` (neben dem Anlegen eines Boards und dem Kopieren in `BoardRepository`, die die Vorgabe `NULL`/`0` setzen). Spalten (Migration **nächste freie Nummer zum Bauzeitpunkt über `main` und alle `karte/*`**; 0049 ist für #39 geplant, die Nummer nennt der Bau):

- `WipGrenze INT NULL`, `CHECK (WipGrenze IS NULL OR WipGrenze BETWEEN 1 AND 9999)`.
- `Notiz NVARCHAR(400) NULL` (200 Codepunkte, auch außerhalb der BMP je zwei Einheiten), `CHECK (Notiz IS NULL OR LEN(Notiz) > 0)`.
- `Farbe VARCHAR(16) NULL`, `CHECK` mit binärem Vergleich und Längenprobe über die 16 Namen (Muster `CK_BoardTermin_Farbe`).
- `Eigentuemer VARCHAR(16) NULL`, `CHECK` binär auf `'human'` (Wertemenge heute einelementig; ein weiterer Wert ist eine Migration und eine Zeile in der Wertemenge).
- `Datumstrenner BIT NOT NULL CONSTRAINT DF_Spalte_Datumstrenner DEFAULT 0`.

Kein Rückfüllen, kein Index. Die Datenbank ist der letzte Riegel; die Wertregeln stehen zuerst in C#.

### Entscheidung 2 — Weg

| | Variante | Stärke | Benannte Schwäche |
|---|---|---|---|
| **A** | **`PATCH /api/boards/{slug}/spalten/{id}/einstellungen`** mit Teilkörper: ein fehlendes Feld bleibt, `null` setzt zurück. Gewählt | eine Handlung „Einstellung ändern“ mit einem Recht, einer Regel, einem Ereignis; zwei Änderungen **verschiedener** Felder verlieren einander nie (Szenario 1), auch ohne Sorgfalt des Aufrufers; die Felder hängen nicht voneinander ab, ein Teilerfolg ist ausgeschlossen (eine Transaktion); gleiche Form wie ADR-0086 (Fever) und ADR-0096 (Vorlieben); die Tabelle der Seite („eine Zeile, fünf Felder“) sendet nur geänderte Felder | der Server muss „fehlt“ von `null` unterscheiden (strenger Leser); die Beschreibung des Wegs nennt die Teilsemantik |
| B | ein `PUT` je Feld (`…/wip`, `…/notiz`, `…/farbe`, `…/eigentuemer`, `…/datumstrenner`) | Muster `…/name`, `…/stelle`, absolute Werte | fünf Wege, fünf Beschreibungen, fünf Ereignisarten, fünf Einträge in der Liste der Key-Wege für **eine** Zeile der Seite; die Seite müsste fünf Anfragen ordnen; der Kurzform-Zuwachs der Beschreibung ist fünfmal so groß |
| C | `PUT …/einstellungen` mit allen fünf Feldern und `version` (If-Match-Stil, wie Termine) | ein Aufruf, kein stilles Überschreiben desselben Felds | jede zweite schnelle Änderung derselben Spalte wird mit 409 abgewiesen (Seite und Agent müssten neu lesen), obwohl die Felder unabhängig sind; eine Version je Spalte müsste die Spaltentabelle tragen und jeder andere Schreiber der Zeile (Umbenennen, Ordnen) sie zählen |
| D | ein `PUT …/spalten` mit allen Spalten und allen Einstellungen (Seite „Speichern“) | eine Anfrage richtet ein Board ein | ADR-0078 hat es für die Handlungen verworfen (veralteter Stand überschreibt fremde Änderungen); gleiche Schwäche hier |

**Gewählt A. Keine Version, kein If-Match**: die Felder sind unabhängig, der letzte Schreiber gewinnt je Feld, und die Kette der Ereignisse (`alt` → `neu`) hält jede Änderung fest. Körper höchstens **4096 Byte** (Entscheidung 4), ein JSON-Objekt, **mindestens ein** bekanntes Feld, unbekannte oder doppelte Felder → `400 anfrage.ungueltig`. Antwort 200 mit `{id, einstellungen}` und dem **ganzen** Stand nach der Handlung (nie der gesendete Wunsch). Eine Handlung, die den Stand nicht ändert, antwortet 200, schreibt nichts, meldet nichts und lässt `GeaendertAm` stehen.

### Entscheidung 3 — Werte, Farbe, Fehlercodes

Die Wertregeln, alle in C# vor der Datenbank, in dieser Reihenfolge geprüft:

| Feld | Wert | `null` | Fehler |
|---|---|---|---|
| `wipGrenze` | **ganze JSON-Zahl** 1 bis 9999 (nicht `3.0`, `"3"`, `true`, `3e0`, `+3`, `03`, `0`, `-1`, `10000`; gleiche Leseform wie `index` in ADR-0078 Entscheidung 3) | keine Grenze | `400 spalte.wip-ungueltig` |
| `notiz` | `Einzeiler` ([X00014](../Architektur/Aspekte/X00014-texteingaben-an-der-grenze.md)): NFC, getrimmt, 1 bis 200 Codepunkte, eine Zeile, keine Steuer-, Trenn- oder Bidi-Zeichen | keine Notiz; der **leere** Text ist kein „leeren“: `400 spalte.notiz-leer` (die Seite sendet `null`, wenn das Feld leer ist) | `400 spalte.notiz-leer`, `spalte.notiz-zu-lang`, `spalte.notiz-ungueltig` (Muster der Namen) |
| `farbe` | einer der **16 Namen** der `Farbpalette`, binär verglichen (`green`, nicht `Green`, nicht `#00aa00`) | keine Farbe | `400 spalte.farbe-ungueltig` |
| `eigentuemer` | `"human"` | kein Eigentümer | `400 spalte.eigentuemer-ungueltig` |
| `datumstrenner` | `true` oder `false`, streng (nicht `"true"`, nicht `1`) | nicht erlaubt: `400` (Vorgabe ist `false`) | `400 spalte.datumstrenner-ungueltig` |

Eine WIP-Grenze **unter** der heutigen Kartenzahl ist erlaubt (kein 409): sie wirkt nur auf das, was danach hineinkommt; ein Mensch darf überziehen (Vision), und die Seite zeigt „über der Grenze“ als Zustand (Entscheidung 9). 9999 liegt über dem Messbestand (10 000 Karten in einer Abschlussspalte, ohne dass dort eine Grenze Sinn hätte) und passt in das Eingabefeld des Auftrags-Wireframes (56 px).

**Farbe — drei Varianten:**

| | Variante | Stärke | Benannte Schwäche |
|---|---|---|---|
| **A** | **nur die 16 Palettennamen** (gewählt; PO #22 für Signale, ADR-0084 Frage 2 für Termine) | der Kontrast ist **eine Eigenschaft der Tokens**, nicht des Servers: der Name wird im Browser auf `--kd-c-<name>` abgebildet, das für beide Themen gepflegt ist; der Server rechnet nichts; eine Menge, ein `CHECK`, ein Allquantor-Test | keine freie Wahl der Markenfarbe |
| B | freie `#rrggbb` mit Kontrastprobe wie die Klassen (A00088) | beliebige Farbe | die Fläche der **ganzen Spalte** trägt Name, Zahl, Grenze und ⓘ; die Probe müsste mindestens drei Textfarben in zwei Themen und die Mischung mit `--kd-spalte-anteil` rechnen; ein freier Wert im Browser fließt in `style` (Fremdtext-Regel X00013 braucht dafür eine eigene Senke); neuer Umfang |
| C | Palette plus freie Farbe | beides | die Schwächen von B bleiben |

**Gewählt A.** Die Oberfläche bildet den Namen über eine **feste Tabelle** auf eine Klasse oder ein Attribut ab (`data-farbe="green"` mit 16 CSS-Regeln), nie den Wert in `style`. Die Kontrastprobe ist ein Test über die Tokens (wie die Klassenprobe, A00088): `--kd-text` und `--kd-muted` gegen die aus `--kd-c-<name>`, `--kd-surface` und `--kd-spalte-anteil` gemischte Fläche, je Thema, alle 32 Paare je Textfarbe ≥ 4,5:1 (Szenario 5); fällt ein Paar durch, ist das ein Befund an den Tokens, nicht an der API.

### Entscheidung 4 — Recht, Zugang, Abweisungsfolge, Körpergrenze, Agentensperre

Nur Administrator des Boards oder Superadmin, **nur mit Sitzung** (Stand heute; Öffnung für den Key als eigene Person unten). Wirkung `Wirkungen.BoardAdministrator` (Pflicht, sonst startet das Programm nicht, ADR-0088). Zugang: `Spaltenzugang` über `Boardeinstellungszugang` — **kein** neuer Zugang, keine eigene Sperre der Boardzeile.

Folge: 401 → Key `403 anmeldung.sitzung-erforderlich` (Middleware, vor Pfad und Board) → Pfad (`slug` nach A00129/A00130; `id` als Text, `400 spalte.ungueltig` vor jeder Abfrage) → Board nicht sichtbar, gelöscht oder archiviert `404 board.nicht-gefunden` → sichtbar ohne Administrator `403 recht.fehlt` → `415 anfrage.kein-json` → `413 anfrage.zu-gross` → Körper (Form, mindestens ein Feld, unbekannt, doppelt) `400 anfrage.ungueltig` → Werte in der Reihenfolge `wipGrenze`, `notiz`, `farbe`, `eigentuemer`, `datumstrenner` (`400 spalte.…`) → Spalte dieses Boards, aktiv: sonst `404 spalte.nicht-gefunden` (byte-gleich für „gibt es nicht“, „anderes Board“, „entfernt“) → Erfolg. **Kein `409`**: keine Eindeutigkeit, keine Obergrenze, kein Verweis.

**Körper-Grenze** (Projektregel „Body-Grenze vor dem Bau“): **4096 Byte**, geprüft vor dem Puffern (`Jsonanfrage.LiesBegrenztAsync`). Herleitung: die Notiz aus 200 Codepunkten außerhalb der BMP als `😀`-Paare sind 2400 Byte, dazu höchstens etwa 250 Byte Rahmen; 2048 (die Grenze der übrigen Spaltenwege) genügt hier nicht. Ablehnung `413 anfrage.zu-gross`; Grenzprobe fürs Gate: Content-Length **und** `chunked` bei 4096 (gültig, mit Leerraum aufgefüllt, wirkt) und 4097 (413, nichts geschrieben).

**Berührung mit der Agentensperre (ADR-0101, `karte/46`)**: (1) Die Wirkung `BoardAdministrator` macht den Weg **ohne weitere Zeile** zu einem Einstellungsweg: ein Agent mit dem Kopf `X-KanbanE-Wer` bekommt `403 agent.einstellung-gesperrt` vor dem Körper; der Allquantor-Test der Sperre (über alle Wege mit Wirkung `board`, Mindeststufe `administrator`, nicht lesend) nimmt den Weg von selbst auf. Das ist der Zweck: **WIP-Grenze und Eigentümer sind genau die Werte, die ein Agent nie ändern darf** (ein Agent, der seine eigene Grenze aufhöbe, machte I0044 wertlos). (2) ADR-0101 öffnet in Entscheidung 5 dreizehn bestimmte Wege für den Key als eigene Person; dieser Weg ist nicht darunter. Er wird **zunächst nur mit Sitzung** gebaut (jeder Key bekommt 403 `anmeldung.sitzung-erforderlich`) — das ist bei jeder Reihenfolge der Merges sicher. (3) **Empfehlung (Frage 5)**: den Weg als 14. der Gruppe „Spalten“ öffnen, sobald ADR-0101 auf `main` steht — eine Zeile `.AuchMitKey()` am Weg und ein Eintrag in der Liste `FalscheMethode.Keys.cs`, `zugangsgrenze` wechselt in der Beschreibung von `sitzung` zu `auch-key` (+ 13 Byte). Grund: das Kriterium von I0046 nennt „Spalten“ als Gruppe, und ein Administrator, der mit seinem Key als er selbst arbeitet, soll die Spalten seines Boards einrichten können. Die Schwäche ist die von ADR-0101 (ein gestohlener Administrator-Key kann es dann auch). Steht ADR-0101 beim Bau noch nicht auf `main`, bleibt der Weg Sitzung-only und die Öffnung ist eine Zeile der Karte, die später kommt.

### Entscheidung 5 — Lesen

| | Variante | Stärke | Benannte Schwäche |
|---|---|---|---|
| **A** | **`einstellungen` je Spalte im Boardlesen `GET /api/boards/{slug}`** (immer vorhanden, Vorgabe `{wipGrenze: null, notiz: null, farbe: null, eigentuemer: null, datumstrenner: false}`). Gewählt | die Sicht braucht die Werte beim Öffnen (Kopf, Grund, Trenner), ein Aufruf; Agenten lesen die Grenze und den Eigentümer mit dem Board; „liest die API genau diese Werte zurück“ ist dieselbe Antwort wie die des `PATCH` (gleiche Form); `Abfragen == 1` bleibt | die Notiz wandert mit jeder Lesung der ganzen Spaltenstruktur (Weckruf, Öffnen), klein und je Spalte einmal im JSON |
| B | eigener Weg `GET …/spalten/{id}/einstellungen` oder `GET …/einstellungen` für das Board | Boardlesen unverändert | die Sicht braucht beim Öffnen einen zweiten Aufruf, bevor sie zeichnen kann; zwei Wahrheiten, die auseinanderlaufen; anders als Termine (nur Einrichten und Berichte brauchen sie) gehören diese Werte zum heißen Pfad |
| C | beides | bequem | zwei Lesestellen |

**Gewählt A.** Gelesen werden die fünf Werte in **derselben Abfrage** wie Name und Zahl (`BoardleseRepository.LiesSpaltenMitErsterSeite`, Spalten der Tabelle `s`); die Folgeseiten `…/spalten/{id}/karten` bleiben unverändert (sie tragen keine Einstellung; I0059 liest für die Trenner, was es braucht, Entscheidung 9). Wer das Board sieht, sieht die Werte (auch Eingeladene und Keys): sie sind keine Geheimnisse; die Notiz ist Text von Administratoren und für Agenten Daten wie ein Titel.

### Entscheidung 6 — Nebenläufigkeit

- **Sperrfolge**: Boardzeile `UPDLOCK, ROWLOCK` (im Zugang) → Spaltenzeile `UPDLOCK, ROWLOCK` (aktiv, mit `BoardId`) lesen → `UPDATE` der gesendeten Spalten (nur diese) samt `GeaendertAm`, `GeaendertVonBenutzerId` → Ereignis → Commit → Weckruf. Keine Sperre auf `dbo.Platz`, kein weiterer Besitzer: die Folge Board → Spalte → Platz (X00007) bleibt.
- **Warum `UPDLOCK` und nicht `XLOCK`**: die Einstellung hat keinen Zusammenhang mit den Karten der Spalte, der gegen einen laufenden Karten-Schreiber (Haken `HOLDLOCK`) gesichert werden müsste — anders als das Entfernen (ADR-0078 Entscheidung 5). Das `UPDATE` wartet kurz auf Leser mit `HOLDLOCK`, nie umgekehrt auf etwas, das dieser Weg hält.
- **Grund der Sperre vor dem Lesen**: das Ereignis nennt `alt` und `neu`; ohne die Sperre würden zwei gleichzeitige Setzungen desselben Felds zweimal denselben `alt` melden (Szenario 1).
- **Mutanten, die rot werden müssen** (deterministische Probe mit Haken zwischen Lesen und `UPDATE`, nicht nur Threads, `gemeinsam/gelerntes.md` „Prüfen-dann-Handeln“): (1) Lesen **ohne** Sperre → zwei Setzungen von `wipGrenze` (null→3, null→5) schreiben `alt = null` zweimal; (2) ein fehlendes Feld wie `null` behandelt → eine Setzung von `farbe` löscht die Notiz; (3) die Grenzen weggelassen oder auf `1…10000` verschoben → die Spannenprobe (0, 1, 9999, 10000) wird rot (`gemeinsam/gelerntes.md` „Wert aus einer Einstellung als Spanne prüfen“).

### Entscheidung 7 — Duplizieren und Entfernen (DoD aus ADR-0066 und ADR-0078)

- **Duplizieren**: `Boardteile` führt `dbo.Spalte` mit den kopierten Spalten `Name`, `Position` **und** `WipGrenze`, `Notiz`, `Farbe`, `Eigentuemer`, `Datumstrenner`; `KopiereAktiveSpalten` im `BoardRepository` nimmt sie in dieselbe `INSERT … SELECT`-Anweisung (die Abbildung Vorlagen-Spalte → Kopier-Spalte über die Position besteht schon). Zeile im Wächter-Fixture (Vorlage mit fünf gesetzten Werten an einer Spalte); Akzeptanzzeile „Kopie trägt die Einstellung“ (Kopie hat die Werte an der entsprechenden Spalte, Änderung an der Kopie lässt die Vorlage gleich; eine Vorlage ohne Einstellung gibt eine Kopie ohne). Der Wächter wird mit der Migration **rot** und ist damit der Rot-Beleg.
- **Entfernen**: **kein Eintrag im Register `Spaltenverweise`**, keine Zeile 409 `spalte.in-verwendung` für diese Werte: die Werte zeigen nicht auf die Spalte, sie sind ihre Eigenschaften. Das weicht vom Wortlaut der DoD-Zeile in der WBS ab (Frage 1). Die Werte einer entfernten Spalte bleiben mit der weichen Zeile stehen und sind unwirksam. Der Schemawächter B1202 bleibt grün, weil keine Tabelle mit einer Spalte `…SpalteId` entsteht.

### Entscheidung 8 — Ereignisse und Live

- Eine Art in `BoardEreignis`: **`spalte.eingestellt`**, Wert als JSON mit Ids (ADR-0049): `{"spalteId":12,"geaendert":{"wipGrenze":[null,3],"farbe":[null,"green"],"eigentuemer":[null,"human"],"datumstrenner":[false,true],"notiz":true}}` — nur die tatsächlich geänderten Felder, Zahlen, Palettenname, Eigentümer und Wahrheitswert als Paar `[alt, neu]`; die **Notiz nur als Marke** (`true`), nie im Wortlaut: sie ist frei und lang, die Historie ist nur anhängend (Trigger), und ein Text ließe sich dort nie berichtigen (ADR-0084 Entscheidung 7 hält den Terminnamen aus demselben Grund heraus). Je Handlung genau eine Zeile in derselben Transaktion; eine unveränderte Handlung schreibt nichts.
- **Weckruf nach dem Commit**: Rahmen mit den Grundfeldern und dem Feld `spalte` (Id), `ZusatzfelderJeArt` wie die vier Spaltenarten; **die offene Sicht lädt bei `spalte.eingestellt` die Spaltenstruktur neu** (Ergänzung zu ADR-0078 Entscheidung 6, dort „Kein anderer Weckruf löst dieses Nachladen aus“): WIP, Farbe, Notiz und Trenner erscheinen ohne Neuladen. Die Seite „Einrichten · Spalten“ lädt ebenso.
- Protokoll: `spalte.eingestellt boardId=… spalteId=… benutzerId=… felder=wipGrenze,farbe` — Feldnamen, nie Werte (X00001; ein Markenwort in der Notiz darf im Log nicht auftauchen).

### Entscheidung 9 — Oberfläche, Anzeige im Board und Nachladen

**Dieser Karte gehört** die Einstellung auf der Seite „Einrichten · Spalten“ (`board-spalten.js`, A00128): je Spalte die fünf Felder nach dem Auftrags-Wireframe `BoardEinrichten.html` (WIP-Grenze als Zahlenfeld, Notiz als einzeiliges Feld, Farbe als Wahl aus 16 Namen **mit** Namen und Farbfeld, Eigentümer als Wahl „–“ / „human“, Datums-Trenner als Schalter), Senden nur geänderter Felder, Zustand der Antwort statt des Wunsches, Meldungen zu 400/403/404 in Worten, bei 404 (Spalte inzwischen entfernt) Neuladen der Struktur. **Artboard D0008 `#spalten` nötig (gestalter, zuerst; Freigabe product-owner)**; nicht gezeichnet sind: Felder je Spalte (leer, gesetzt), Farbwahl mit 16 Namen, Fehler je Feld (WIP, Notiz zu lang), sendet, 403 (Seite wird zur Meldung), 404, Live-Änderung durch Weckruf mit Entwurf in Arbeit, 360 px und breit, hell und dunkel. Gegenprobe der Grenzen im Browser: das Notizfeld zählt **Codepunkte**, kein UTF-16-`maxlength`; das Zahlenfeld kennt 1 und 9999 aus **einer** Konstante der Seite, die ein Test gegen den Server abtastet (Szenario 6).

**Anzeige im Board** (Kopf mit ⓘ und Grenze, Grund, Trenner) ist **I0059** (WBS: „Braucht I0076“) und braucht ein eigenes Artboard; hier gilt als **Vorgabe**:

1. **WIP gegen `anzahl`**: der Kopf zeigt „Grenze n“ und die Zahl der Spalte aus der Antwort des Servers (`anzahl`, nie die Zahl der geladenen Karten, ADR-0102 Entscheidung 1 und 9); „an der Grenze“ ab `anzahl ≥ wipGrenze`, „über der Grenze“ ab `anzahl > wipGrenze`, beides als **Wort** und nicht nur als Farbe. Gefiltert oder gesucht (I0066/I0067): `anzahl` ist dann die Zahl der Treffer, die Grenze vergleicht dann mit der Zahl des Servers ohne Filter — I0059 entscheidet, welche Zahl neben der Grenze steht.
2. **Farbe**: `data-farbe` an der Spalte, Grund aus `--kd-c-<name>` mit `--kd-spalte-anteil` (das Token ist für genau diesen Zweck angelegt und ungenutzt); der Wert wird nie in `style` geschrieben.
3. **Notiz**: ⓘ mit Tooltip, Text per `textContent`, auch bei Tastaturfokus und langem Druck (Kriterium I0059).
4. **Datums-Trenner an der Naht**: ein Trenner ist eine **reine Funktion** der beiden benachbarten Karten (Tag der Karte ≠ Tag der Vorgängerkarte, oder erste Karte) und **kein Element der Kartenliste** (er ist weder `.ka` noch Teil von `spalte.karten`, `weiter` und Zähler bleiben unberührt; die Zähler des Gates von ADR-0102 zählen weiter genau `.ka`). Beim Nachladen (Anhängen) und an der Naht von `fuegeKopfEin` (ADR-0102 Entscheidung 4 und 5) werden die Trenner **nur an der Nahtstelle** neu bestimmt: letzte alte gegen erste neue Karte; die Reihenfolge der Karten ist die des Boards (`Position`), nicht die der Daten — wechselt der Tag mehrfach, steht mehrfach ein Trenner. Der Tag wird in der Ortszeit des Betrachters gebildet („Heute“, „Gestern“, sonst `TT.MM.JJJJ`).
5. **Datum der Karte**: Vorschlag für I0059 — der Zeitpunkt der **letzten Ankunft in dieser Spalte** (jüngster `dbo.Spaltenwechsel` der Aufgabe mit `NachSpalteId` = Spalte; jede Karte hat mindestens den Wechsel ihrer Anlage), nur für Spalten mit `datumstrenner = 1` je Karte der gelesenen Seite per `OUTER APPLY` über `IX_Spaltenwechsel_Aufgabe` (Arbeit ≤ Seitengröße, nicht ≤ Spaltengröße); ein Feld `seit` der Karte in Boardlesen und Folgeseiten. Entscheidung und Messung gehören I0059.
6. **Live**: der Weckruf `spalte.eingestellt` lädt die Spaltenstruktur (Entscheidung 8); ein Entwurf auf der Einrichten-Seite bleibt erhalten (Muster „Weckruf, dann Nachlesen“).

### Entscheidung 10 — Nachbarn

- **I0044 (WIP für Agenten)**: liest `WipGrenze` in der **gesperrten Lesung der Zielspalte**, die Bewegen und Anlegen ohnehin machen, nie in einer zweiten Abfrage. **Hinweis für den Entwurf**: beide lesen die Spalte mit `HOLDLOCK` (geteilte Sperre): zwei gleichzeitige Karten in dieselbe Spalte zählen beide „2 von 3“ und legen beide hinein. Prüfen-dann-Handeln verlangt dort `UPDLOCK` auf der Spaltenzeile **vor** der Zählung (Muster `atomar-pruefen-und-schreiben`), und das Anlegen nimmt die Boardzeile nicht — die Spaltenzeile ist der gemeinsame Ort. Dieser Weg schreibt dieselbe Zeile unter `UPDLOCK`, sie serialisieren also.
- **I0045 (Eigentümer Mensch)**: liest `Eigentuemer` aus derselben Lesung der **Herkunftsspalte**; kein neuer Eingang hier.
- **I0046 (Agentensperre)**: Entscheidung 4.
- **I0061 (Nachladen, ADR-0102)**: Entscheidung 9, Punkte 1 und 4.
- **I0084 (Kopie)**: Entscheidung 7.

## Entscheidung

**Gewählt: 1 A, 2 A, Farbe A, 5 A.**

1. Fünf Spalten in `dbo.Spalte`, Besitzer das Topic `Boards/Spalten`, kein Register-Eintrag, keine zweite Tabelle (Entscheidung 1).
2. `PATCH /api/boards/{slug}/spalten/{id}/einstellungen`, Teilkörper, `null` setzt zurück, 200 mit dem ganzen Stand, keine Version (Entscheidung 2).
3. Wertregeln und Codes nach der Tabelle in Entscheidung 3; Farbe nur aus der Palette; WIP 1 bis 9999 und auch unter der Kartenzahl erlaubt.
4. Nur Administrator mit Sitzung über `Spaltenzugang`, Wirkung `BoardAdministrator`, Körper 4096 Byte; Öffnung für den Key als eigene Person erst mit ADR-0101 auf `main` (Entscheidung 4).
5. Gelesen mit dem Boardlesen aus derselben Abfrage (Entscheidung 5).
6. Sperrfolge Boardzeile → Spaltenzeile (`UPDLOCK`) → `UPDATE` der gesendeten Spalten (Entscheidung 6).
7. Kopie nimmt die Werte mit, Entfernen bleibt unberührt (Entscheidung 7).
8. Ereignis `spalte.eingestellt` ohne Notiztext, Weckruf lädt die Struktur nach (Entscheidung 8).
9. Einrichten-Seite hier, Anzeige im Board als Vorgabe an I0059 (Entscheidung 9).

### Test zuerst (je einmal rot gewesen)

Erster Test: siehe A00158 (Integration gegen SQL Server, Uhr und aufzeichnender Verteiler ersetzt; Eingabe der fünf Werte an „In Arbeit“, Ausgabe: 200 mit denselben Werten, Boardlesen mit denselben Werten, eine Ereigniszeile ohne Notiztext, ein Weckruf). Außerdem je einmal rot: der Wächter `Boardteile` nach der Migration (Rot-Beleg); die Spannenprobe WIP 0, 1, 9999, 10000 mit den Mutanten „zu groß“, „zu klein“, „fest“; die Mutanten aus Entscheidung 6; der Allquantor über 16 Farbnamen (Token, CSS-Regel, Wahl der Seite, `CHECK` und C#-Menge stimmen überein, der 17. Name wird an allen abgewiesen); die Kontrastprobe der Tokens (Mutant: Anteil 100 % in beiden Themen lässt ein Paar durchfallen); `Abfragen == 1` und `GelieferteZeilen` des Boardlesens unverändert; die Grenzprobe 4096/4097 mit Content-Length und `chunked`; die Abtastung der Zugangsgrenze (A00063) und der Wirkung (A00143) nimmt den Weg ohne Zutun auf; **Spalte mit Einstellungen und ohne Karten wird entfernt (204)**.

### Betrieb

Kein Start, keine Konfiguration, kein neuer Dienst. Migration: nur `ALTER TABLE dbo.Spalte ADD …` und `CHECK`s, einmal im Journal, rückwärts verträglich für einen Release-Schritt. Fehlerpfad und Protokoll in Entscheidung 8; Beobachtbar: `spalte.eingestellt` und `board.spalten-abgewiesen` mit Grund, Dauer langer Transaktionen wie bei den vier Spaltenwegen. Der Zuwachs der Endpunkte-Beschreibung ist **ein** Weg: eine Zeile der Kurzform (vier Pflicht- und drei Wirkungsfelder) und die Einzelheiten; Kurzform ≤ 24 576 B und Vollform ≤ 49 152 B werden **nie angehoben** — der Bau misst vorher/nachher gegen die Schwelle 22 118 B, steht das Maß darüber, löst das die Karte „Kurzform kompakter“ aus (R00134), nie eine Anhebung.

## Konsequenzen

- **Akzeptierte Schwäche 1**: eine einzige, breitere Tabelle trägt Eigenschaften, die nur einige Spalten haben; sie sind meist `NULL`. Rückweg, wenn eine Eigenschaft zu viele Felder bekommt: eine 1:1-Tabelle (Variante B) mit eigener ADR — der Weg und das Lesen ändern sich dann nicht.
- **Akzeptierte Schwäche 2**: die Abfrage des Boardlesens liefert eine Zeile je Karte der ersten Seite, die Spaltenwerte wiederholen sich darin; bei 50 Spalten mit je 51 Karten und 200 Codepunkten Notiz sind das bis etwa 1 MB Datenbank-zu-Server-Verkehr je Lesung der ganzen Struktur (JSON: einmal je Spalte). Typische Boards (6 Spalten, wenige kurze Notizen) liegen um zwei Größenordnungen darunter. **Rückweg**: die Notiz nur in der ersten Zeile je Spalte lesen (`ROW_NUMBER`), ohne den Weg zu ändern. Der Bau misst die Bytes der Lesung mit 50 Spalten zu 200 Codepunkten (Beobachtung, kein Gate).
- **Akzeptierte Schwäche 3**: der letzte Schreiber gewinnt je Feld, ohne Version; wer eine Notiz auf Grund eines alten Standes schreibt, überschreibt die neuere Notiz eines anderen still (die Kette der Ereignisse nennt nur die Marke). Gleich der Wahl bei den Namen der Spalten; die Seite zeigt nach jeder Antwort den Stand des Servers.
- **Akzeptierte Schwäche 4**: bis ADR-0101 auf `main` steht, kann ein Key als eigene Person die Einstellungen nicht setzen (nur die Sitzung); die Öffnung ist eine Zeile (Entscheidung 4).
- **Pre-Mortem (ein Monat nach dem Bau, Entscheidung gescheitert, weil …)**: (1) *ein Agent die WIP-Grenze seiner Spalte aufhob*, weil der Weg für Keys offen und die Agentensperre nicht greift: Früh-Indikator der Allquantor-Test der Sperre listet den Weg nicht oder `zugangsgrenze=auch-key` ohne Eintrag in der festen Liste; Gegenmittel die Wirkung als Pflicht (Startprüfung) und der Test über **alle** Wege mit Wirkung `board`/`administrator`. (2) *I0044 über eine zweite, ungesperrte Lesung der Grenze entscheidet* und die Grenze überschritten wird, obwohl sie gesetzt ist: Früh-Indikator ein Wettlauftest „zwei Agenten, Grenze 3, 2 Karten“ mit Haken zwischen Zählen und Einfügen, der zwei Treffer zeigt; Gegenmittel Entscheidung 10 (UPDLOCK auf die Spaltenzeile vor der Zählung) steht in der Anforderung von I0044 als Kriterium. (3) *die Kopie ein später hinzugekommenes Feld von `dbo.Spalte` nicht mitnimmt*, weil der Wächter es nicht bemerkt: Früh-Indikator der Wächter `Boardteile` bleibt grün, obwohl eine Spalte der Tabelle weder als kopiert noch als ersetzt genannt ist; Gegenmittel der Wächter prüft im Bestand **jede** Spalte der Tabelle gegen `DeklarierteSpalten` (`BoardteileTests`), nicht eine Liste.
- **Durchsetzung** (Makro, X00002 und X00007): (a) Startprüfung der Wirkungen (Bestand); (b) Allquantor `Agentensperre` (ADR-0101) und Abtastung der Zugangsgrenze; (c) Wächter `Boardteile` und `SpaltenSperrenTests`/`EinstellungszugangTests` — ein Architekturtest: außer `SpaltenRepository` und `BoardRepository` schreibt niemand in die fünf Spalten; (d) der Allquantor über die Farben.
- **Angriffsmatrix nicht nötig vor dem Bau**: kein neuer Zugang und keine neue Grenze — derselbe `Spaltenzugang`, dieselbe Abweisungsfolge wie die vier Wege der Angriffsmatrix I0075 (Zeilen A1–A12 Zugang, B1–B6 Pfad und Id, C1–C10 Körper, D Nebenläufigkeit); die Zeilen übertragen sich Wort für Wort auf den neuen Weg, ihre Allquantor-Tests (Zugangsgrenze, Wirkung, Sichtbarkeit) nehmen ihn ohne Zutun auf. **Label `sicherheit` vorgeschlagen**, damit der `security-reviewer` nach dem Bau läuft: neuer Weg mit Körper (Teilkörper, Fremdtext, Palettenname, Körpergrenze 4096) und Berührung der Agentensperre; sein Prüfauftrag ist „Zeilen von I0075 gegen den neuen Weg, dazu `eigentuemer`/`wipGrenze` als Agent“. Label `oberflaeche` für die Einrichten-Seite.
- **Oberfläche betroffen, Artboard nötig** (Entscheidung 9); Material 3 für Felder, Auswahl und Schalter; die Anzeige im Board braucht ein eigenes Artboard in I0059 (D0007).
- **Datenhoheit**: `dbo.Spalte` schreibt `SpaltenRepository` (Handlungen) und `BoardRepository` (Anlegen des Boards, Kopieren) — wie heute; die Werte lesen Boardlesen, I0044, I0045, I0059; Kopieren ist Schreiben mit Vorgabe oder Abbild.
- **Kernprobleme der Karte**: Prüfen-dann-Handeln der WIP-Grenze (Muster `atomar-pruefen-und-schreiben`, Hinweis in Entscheidung 10), eine Regel in zwei Laufzeiten (Grenzen und Palette in `CHECK`, C#, Seite und CSS: Muster `eine-regel-zwei-laufzeiten`), Weckruf dann Nachlesen (Muster `weckruf-dann-nachlesen`); **ohne Muster**: abgeleitete Zwischenelemente (Datums-Trenner) in einer seitenweise nachgeladenen, an der Naht zusammengesetzten Liste.

## Fragen an den PO — mit Empfehlung (ohne Antwort gilt die Empfehlung; keine hält den Bau auf)

1. **Zeile „in Verwendung“ der WBS entfällt?** Die DoD-Notiz von I0076 verlangt einen Eintrag im Register `Spaltenverweise` und die Akzeptanzzeile „eine Spalte, auf die die Einstellung verweist, lässt sich nicht entfernen: 409 `spalte.in-verwendung`“. Mit Variante A gibt es keinen Verweis; Empfehlung: **entfällt**, ersetzt durch „eine Spalte mit Einstellungen und ohne Karten lässt sich entfernen“ (Szenario 7). Eine Spalte mit Notiz sperren zu lassen, bis man sie leert, wäre für den Menschen ein Hindernis ohne Schutzwert.
2. **Lesart „das Board zeigt sie nach dem nächsten Laden“**: Empfehlung **ja**, so geschnitten: I0076 liefert die Werte im Boardlesen und auf der Einrichten-Seite; das Zeichnen im Spaltenkopf (Farbe, ⓘ, Grenze, Trenner) ist I0059 (braucht I0076, eigenes Artboard). Wörtlich gelesen müsste I0076 die ganze Anzeige tragen und überschnitte sich mit I0059.
3. **Notiz: eine Zeile, 1 bis 200 Codepunkte, leer = `null`?** Empfehlung **ja** (Tooltip, nicht Beschreibung; gleiche Zeichenregel wie Namen).
4. **WIP-Grenze 1 bis 9999 und auch unter der heutigen Kartenzahl erlaubt?** Empfehlung **ja** (ein Mensch darf überziehen; die Seite zeigt „über der Grenze“).
5. **Weg für den Key als eigene Person öffnen, sobald ADR-0101 auf `main` steht?** Empfehlung **ja**, als 14. Weg der Gruppe „Spalten“ (Entscheidung 4); „nein“ lässt nur die Sitzung zu, und eine Zeile des Kriteriums von I0046 liest sich dann enger.

## Betroffen für den planer (WBS und Anforderung ändert der planer)

- **Schnitt** (Vorschlag, höchstens etwa zehn Kriterien): **F-a „Spalteneinstellungen über die API setzen und lesen“** (Migration, Wertetypen, `SpalteEinstellen`, Weg mit Beschreibung, Boardlesen, Ereignis und Weckruf, Kopie und Wächter, Wirkung; erster Test aus A00158; Angriffsmatrix entfällt, `security-reviewer` nach dem Bau; etwa 8 Bubbles); **F-b „Einstellungen auf der Seite Einrichten · Spalten“** (Artboard zuerst, Felder je Spalte, Live-Nachladen; Browser-E2E nur für Darstellung, Tastatur, zweites Fenster; etwa 5 Bubbles); **F-c „Key als eigene Person“** (eine Zeile und ein Listeneintrag, nur wenn ADR-0101 vorher auf `main` steht; 1 Bubble).
- **WBS I0076**: die DoD-Zeile „Spaltenverweis/409 in-verwendung“ entfällt nach Frage 1; das Kriterium „das Board zeigt sie“ nach Frage 2 lesen; Bubbles B1202 (Register) bleibt unberührt.
- **I0059**: Entscheidung 9 als Vorgabe (Trenner als reine Funktion, nicht in der Kartenliste, Naht; `seit`; WIP gegen `anzahl`; `data-farbe`).
- **I0044 und I0045**: Entscheidung 10 als Kriterium der Anforderung (UPDLOCK auf die Spaltenzeile vor der Zählung; Zählprobe mit Haken).

## Quellen / Bezüge

- Code (`main` 77e730e6): `Migrationen/0003_boards.sql`, `0040_board_berichtsbasis.sql`, `0041_board_termin.sql`; `Boards/Spalten/*` (`SpaltenRepository`, `Spaltenzugang`, `Spaltenverweise`, `SpalteUmbenennen`); `Boards/Einstellungen/*`; `Boards/Ansicht/BoardleseRepository.cs`, `Spaltenbildung.cs`; `Boards/Platzierung/PlatzRepository.cs`; `Boardkopie/Boardteile.cs`; `Farben/Farbpalette.cs`; `KanbanE.Web/Boards/Spaltenendpunkt.cs`, `Boardsichtantwort.cs`; `wwwroot/board-sicht.js`, `board-spalten.js`, `kd-tokens.css`; `KanbanE.BL.IntegrationTests/Boards/KartenmetadatenLeseaufwandTests.cs`.
- Planung und Vorlagen: WBS `Dokumentation/Planung/kanbane.md` (I0044, I0045, I0059, I0075, I0076, I0253); `Dokumentation/Auftrag/kanbanE-auftrag.md` (Abschnitte „Spalten“, „Regeln für Agenten“); `Dokumentation/Auftrag/Wireframes/BoardEinrichten.html` (Zeilen der Spalten), `Board.html` (Kopf, Trenner); Domänenwissen D00003 Spalte, D00018 Agent.
- Entscheidungen: ADR-0049, ADR-0064, ADR-0066 (Entscheidungen 3 und 4), ADR-0078, ADR-0084, ADR-0085, ADR-0086, ADR-0088, ADR-0089, ADR-0090, ADR-0096; auf anderen Zweigen: ADR-0101 (`karte/46`), ADR-0102 (`karte/61`); `AI-Team/po-entscheidungen.md` (#22 Farben der Signale nur Palette, #75 Entscheidungen zu Spalten); Angriffsmatrix I0075.
- Aspekte: X00001, X00002, X00004, X00007, X00012, X00013, X00014.
