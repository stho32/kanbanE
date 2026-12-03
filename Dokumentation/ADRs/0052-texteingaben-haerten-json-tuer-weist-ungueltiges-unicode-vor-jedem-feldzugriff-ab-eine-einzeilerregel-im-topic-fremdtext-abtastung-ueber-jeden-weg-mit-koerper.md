# ADR-0052: Texteingaben härten — JSON-Tür weist ungültiges Unicode vor jedem Feldzugriff ab, eine Einzeilerregel im Topic Fremdtext, Abtastung über jeden Weg mit Körper

**Status**: Akzeptiert (Fragen 1–4 an den product-owner gelten nach Empfehlung bis zur Antwort)
**Datum**: 2026-12-03
**Entscheider**: Claude (autonom, architekt, Auftrag Director, Karten #208, #207, #193)
**Kontext-Anforderung**: — (Karten #208, #207, #193; PO-Entscheidung #189 I0133 „Namen ohne Cf“; Angriffsmatrizen I0101, I0176, I0028, I0190, I0019–I0021)
**Erprobt durch**: Bibliotheksprobe des architekt mit .NET SDK 10.0.100 (`dotnet run` einer Probedatei, System.Text.Json des Frameworks, kein Programmstart); Ergebnis unter „Erprobt“

## Kontext

Drei Karten beschreiben dieselbe Lücke von zwei Seiten:

- **#208** (Security-Review #201, Code-Review #102): Ein JSON-Text mit einzelnem Ersatzzeichen (Surrogat) antwortet 500 `server.fehler` statt 400 — am echten Programm geprobt mit `POST /api/aufgaben` und `"zustaendige":["\ud800"]`. Ursache: `JsonElement.GetString()` (`Aufgaben/Aufgabenendpunkt.cs:104`), `JsonProperty.Name`, `NameEquals`, `TryGetProperty` (wirft, sobald die Suche über einen Namen mit Surrogat läuft) und `JsonSerializer.Serialize` werfen `InvalidOperationException`. Gefangen wird heute je Fundstelle: `Jsonanfrage.Textfeld` (`Jsonanfrage.cs:94`) fängt nur den Wert, nicht die Suche; `Aenderungsanfrageleser.LiesName` (#102) fängt den Namen nur im PATCH-Weg; `Stufeneingabe` fängt im eigenen `Utf8JsonReader`; `Keyendpunkt.LiesName` (`feld.Name`, `NameEquals`) und `Aufgabenendpunkt.LiesZustaendige` fangen nichts.
- **#207** (Angriffsmatrix I0101): Titel lässt U+2028/2029 zu, Klassenbezeichnung Bidi-Steuerzeichen. Der Titel-Teil ist auf `main` schon erledigt (`f2b4e2a`, `Einzeilertext` verbietet `LineSeparator`/`ParagraphSeparator`); offen ist die Klassenbezeichnung (`Klassenvorgabe/Klassenwerte.cs:36`: nur `char.IsControl` und U+2028/2029).
- **#193** (PO #189 I0133, ADR-0044): Namen von Personen und Benutzern ohne Zeichen der Kategorie Cf — heute prüft `Personenname.GueltigerAnzeigename` nur `char.IsControl` (`Personen/Personenname.cs:10`).

Bestand der Zeichenprüfung für einzeilige Fremdtexte (`main` 4408caf, Abtastung aller `IsControl`-, `u2028`-, `GetUnicodeCategory`-Fundstellen in `KanbanE.BL`):

| Feld (Weg) | Prüfung heute | Steuer | U+2028/9 | Bidi-Steuer | übrige Cf | Surrogat | NFC | Zählung | Spalte |
|---|---|---|---|---|---|---|---|---|---|
| Aufgabe `titel` (POST/PATCH) | `Einzeilertext` über `Titelregel` | nein | nein | nein | **ja** (U+200B, U+FEFF, U+00AD, LRM/RLM bewusst) | nein | ja | 200 Codepunkte | 400 |
| Aufgabe `labels` (PATCH) | `Einzeilertext` + eigene `char`-Prüfung (`Labelregel.cs:43`) | nein | nein | nein | **ja** | nein | ja | 50 Codepunkte | 100 |
| Board `titel` (POST) | `Boardtitelpruefung` — **keine Zeichenprüfung** | **ja** | **ja** | **ja** | **ja** | fällt auf | ja | 100 Codepunkte | 200 |
| Klassen `bezeichnung` | `Klassenbezeichnung` je `char` | nein | nein | **ja** | **ja** | nein | nein | 60 UTF-16 | 60 |
| Signal `bezeichnung` | `Signalbezeichnung` je `char` | nein | nein | **ja** | **ja** | nein | nein | 60 UTF-16 | 60 |
| Anwendung `name`, `repository` | `Anwendungszeichen` je `char` (`Wertregeln.cs:75`) | nein | nein | **ja** | **ja** | nein | nein | 60/500 Codepunkte | 120/1000 |
| Person/Benutzer `name` | `Personenname` je `char` | nein | **ja** | **ja** | **ja** | nein | nein | 200 UTF-16 | 200 |
| Key `name` | `Keyname` je `char` | nein | **ja** | **ja** | **ja** | nein | nein | 64 UTF-16 | 64 |
| Ablage `pfad` | `Ablagepfad` je `Rune` mit Status | nein | nein | nein | nein | nein | — | 1000 UTF-16 | — |

„ja“ = wird angenommen. Fünf Fassungen derselben Regel, zwei davon je `char` statt je `Rune` (Lehre aus #105: ein Surrogatpaar sind zwei `char`; ein einzelnes Surrogat ergibt bei `EnumerateRunes` still U+FFFD — die Probe zeigt `"a\ud800".EnumerateRunes()` = `61,FFFD`). Offene Zweige bringen weitere Fassungen: `karte/108` `Aufgabenherkunftspruefung.cs:60` (Control und Format).

Fehlercodes für ein einzelnes Surrogat sind heute uneinheitlich: Matrix I0101 C4 verlangt den Feldcode (`titel.ungueltig` …), I0176 C3 `info.text-ungueltig`, I0028 D5 und I0190 F3 `anfrage.ungueltig`; #208 verlangt `anfrage.ungueltig`.

Zwänge: Leitplanke 6 (Agenten schreiben über dieselbe API — abgeschnittene Emoji und fremde Bibliotheken sind erwartbar), Leitplanke 7 (jede schreibende Aktion eine Transaktion; Abweisung vor jedem Schreiben), Leitplanke 11 (abgewiesene Anfragen nur mit Ursache, nie mit Inhalt), Leitplanke 12 (API p95 < 300 ms). Grenzregel und Fehlerform: [X00004](../Architektur/Aspekte/X00004-fehlerbehandlung.md). Kein bestehender Name wird umgeschrieben (PO #189).

## Qualitätsziele und Szenarien

1. **Kein 500 aus Fremdtext** — Schickt ein Aufrufer an irgendeinen Weg mit JSON-Körper ein einzelnes Surrogat (escaped `\ud800`, `\udc00`, vertauschtes Paar, roh als UTF-8-Bytes `ED A0 80`, überlanges UTF-8 `C0 AF`) im Wert **oder** im Feldnamen, antwortet kanbanE 400 `anfrage.ungueltig`, schreibt nichts und protokolliert `anfrage.abgewiesen` ohne den Text. Maß: 0 Antworten 5xx über alle Wege der Beispieltabelle × alle Varianten.
2. **Eine Zeichenregel** — Ein Name, Titel oder eine Bezeichnung mit Steuerzeichen, Zeilen-/Absatztrenner, Bidi-Steuerzeichen oder unsichtbarem Formatzeichen wird in jedem einzeiligen Feld mit 400 und dem Code des Felds abgewiesen; ändert sich die Regel, ändert sich genau eine Datei. Maß: Fundstellen eigener Zeichenprüfung außerhalb des Topics `Fremdtext` = 0 (Architekturtest).
3. **Neue Wege fallen auf** — Ein neuer Endpunkt, der den Körper ohne die Tür liest, oder ein neues Textfeld ohne die Regel macht das Gate rot, bevor die Karte Erledigt erreicht. Maß: Mutanten unter „Konsequenzen“ werden rot.
4. **Bestand bleibt lesbar** — Ein gespeicherter Altwert mit einem jetzt verbotenen Zeichen wird unverändert angezeigt und ausgeliefert; nichts wird migriert.

## Optionen

### Teil 1 — JSON lesen

#### Option 1A: Tür in `Jsonanfrage` — ein Prüfdurchlauf über alle Zeichenketten vor jedem Feldzugriff
`Jsonanfrage.LiesObjekt` (und eine Schwester für Leser, die selbst mit `Utf8JsonReader` arbeiten) prüft nach dem Parsen jede Zeichenkette und jeden Feldnamen einmal durch Transkodieren; scheitert eines, ist der Körper kein Text → `null` → 400 `anfrage.ungueltig`. Danach können `GetString`, `Name`, `NameEquals`, `TryGetProperty` nicht mehr werfen.
- Vorteile: ein Ort; jeder heutige Weg über `LiesObjekt` ist ohne Änderung geschützt, auch Feldnamen und Felder, die der Weg gar nicht liest; deckt escaped und rohes ungültiges UTF-8 gleich ab; entspricht I-JSON (RFC 7493 §2.1: Zeichenketten mit Surrogaten ohne Partner sind keine gültige Nachricht); Abweisung vor jeder Fachlogik, also vor jedem Schreiben.
- Nachteile: Feldcodes für Surrogate entfallen (I0101 C4, I0176 C3 ändern sich); ein zweiter Durchlauf über höchstens 16 KiB (Info 128 KiB) je Anfrage; wirkt nur für Leser, die durch die Tür gehen — braucht Durchsetzung.

#### Option 1B: Sichere Lesefunktionen je Zugriff, Roh-API verboten
Kleine Lesefunktionen (`Jsonfeld.Text`, `Jsonfeld.Name`, `Jsonfeld.Suche`) fangen die Ausnahme je Zugriff und liefern „kein Text“; der Weg entscheidet den Code. Ein Architekturtest verbietet `GetString`/`Name`/`TryGetProperty` am `JsonElement` außerhalb dieser Funktionen.
- Vorteile: Feldcodes bleiben möglich (`titel.ungueltig`), die Matrizen I0101/I0176 bleiben gültig; kein zweiter Durchlauf.
- Nachteile: jede Suche ist gefährdet, sobald **irgendein** Feldname ein Surrogat trägt — also braucht jeder Zugriff die Hülle, auch für Zahlen- und Wahrheitsfelder; der Architekturtest muss `SqlDataReader.GetString` von `JsonElement.GetString` textlich unterscheiden (fehleranfällig); das ist genau die Lage vor #208, nur mit Verbot.

#### Option 1C: Ausnahme an der Systemgrenze übersetzen
Die Fehler-Middleware übersetzt `InvalidOperationException` aus `System.Text.Json` in 400 `anfrage.ungueltig`.
- Vorteile: eine Zeile, deckt jeden heutigen und künftigen Leser ab, auch `JsonSerializer`.
- Nachteile: `InvalidOperationException` ist mehrdeutig — echte Programmfehler würden zu 400 und verschwänden aus der 500-Statistik (Verstoß gegen „kein stiller Ersatzwert“, X00004); die Ausnahme kann **nach** einem Teil der Fachlogik fliegen (`JsonSerializer.Serialize` im Ereignis-Schreibweg), Bestandsschutz hinge an der Transaktion statt an der Tür.

#### Option 1D: Typisierte Anfragen über `JsonSerializer` mit eigenem Zeichenketten-Konverter
Jeder Weg deserialisiert in ein Anfrage-Record; ein Konverter weist ungültige Zeichenketten ab.
- Vorteile: üblicher ASP.NET-Weg, wenig Handcode je Feld.
- Nachteile: der Bestand unterscheidet bewusst „fehlt“, `null`, falscher Typ und Doppelfeld (`Aenderungsanfrageleser`, Matrizen I0101/I0102 C1, E2); Feldnamen mit Surrogat erreicht kein Wertkonverter; Umbau aller Endpunkte.

### Teil 2 — Zeichenregel für einzeilige Fremdtexte

#### Option 2A: Ein Topic `Fremdtext` mit genau einer Einzeilerregel; Feldregeln delegieren
`KanbanE.BL/Fremdtext/Einzeiler` nimmt Rohtext und liefert gültigen Text (NFC, getrimmt) oder „ungültig“: Prüfung je `Rune` über `Rune.DecodeFromUtf16` mit Status, Zeichenklassen unten, mindestens ein sichtbares Zeichen. Länge, Eindeutigkeit und Code bleiben in der Feldregel.
- Vorteile: eine Datei für die Klassen; Feldregeln werden kürzer; neue Felder bekommen die Regel durch einen Aufruf; Topic-Abhängigkeit nur nach innen (wie `Farben`).
- Nachteile: alle Feldregeln werden einmal angefasst; NFC wird für Klassen-, Signal-, Anwendungs-, Personen- und Keynamen neu (Speicherform ändert sich für neu geschriebene Werte).

#### Option 2B: Nur eine gemeinsame Zeichenklassen-Tabelle; Ablauf je Feld bleibt
Ein Prädikat `IstVerboten(Rune)`; Trim, NFC, Surrogatbehandlung und Sichtbarkeit bleiben je Feld.
- Vorteile: kleinster Eingriff, Speicherform unverändert.
- Nachteile: genau der Teil, der heute auseinanderläuft (je `char` statt je `Rune`, NFC ja/nein, Sichtbarkeit), bleibt verteilt — #207 ist so entstanden.

#### Option 2C: Pauschal an der Tür — jeder JSON-Wert ist einzeilig, außer benannten Mehrzeilern
Die JSON-Tür prüft jeden Zeichenkettenwert gegen die Einzeilerregel, ausgenommen eine Liste mehrzeiliger oder geheimer Felder (`beschreibung`, `text`, `passwort`, `bisheriges`, `neues`).
- Vorteile: Allquantor ohne Arbeit je Feld; ein neues Feld ist automatisch geschützt.
- Nachteile: Code ist immer `anfrage.ungueltig` — #193 verlangt `name.ungueltig`, die Oberfläche könnte den Fehler keinem Feld zuordnen; die Ausnahmeliste ist eine zweite Wahrheit über Feldarten neben der Feldregel; Passwörter und Pfade brauchen Sonderwege.

## Entscheidung

**Gewählt: 1A (Tür in `Jsonanfrage`) und 2A (Topic `Fremdtext`), durchgesetzt durch zwei Architekturtests und eine Abtastung über die Beispieltabelle der Beschreibungsprüfung.**

1A, weil nur die Tür auch Feldnamen und ungelesene Felder schützt und vor jeder Fachlogik abweist (Bestand unverändert ohne Rückgriff auf die Transaktion); die Probe zeigt, dass ein Durchlauf mit `Utf8JsonReader` und Transkodieren jede Variante (escaped, roh, überlang, im Namen) abweist und gültige Paare durchlässt. 2A, weil die Abweichungen im Bestand genau im Ablauf liegen (je `char`, NFC, Sichtbarkeit), nicht nur in der Tabelle. **Bewusst in Kauf genommen**: Feldcodes für Surrogate entfallen (Frage 1), ein zweiter Durchlauf über den Körper, NFC als neue Speicherform für einige Felder, und ein lateinischer Name mit ZWJ in der Mitte („Al‍pha“) bleibt möglich (Ausnahme unten, Frage 2).

### 1. Die Tür

- `Jsonanfrage.LiesObjekt(byte[])` liefert nur noch ein Dokument, dessen sämtliche Zeichenketten und Feldnamen gültiges Unicode sind; sonst `null` (heutiger Vertrag: `null` → 400 `anfrage.ungueltig`). Gleiche `JsonReaderOptions` wie `JsonDocument.Parse` (Vorgabe, Tiefe 64).
- Für Leser mit eigenem `Utf8JsonReader` (heute `Boards/Rechte/Verwaltung/Stufeneingabe.cs`) gibt es eine Schwester `Jsonanfrage.IstTextgueltig(ReadOnlySpan<byte>)`, die der Endpunkt vor der Übergabe aufruft.
- `Jsonanfrage.Textfeld` behält seinen Vertrag; der `catch` bleibt als zweite Schranke, wird aber durch die Tür unerreichbar (kein Test darf ihn als Schutz zählen).
- Code: **immer `400 anfrage.ungueltig`** — der Körper ist kein Text, so wie unlesbares JSON. Ausnahmen: keine.
- **Nichtzeichen gehen durch (Abweichung von I-JSON)**: Die Tür weist ungültiges Unicode (einzelne Ersatzzeichen, ungültiges UTF-8) ab, nicht Nichtzeichen. Nichtzeichen (U+FFFE, U+FFFF, U+FDD0–U+FDEF, U+nFFFE/U+nFFFF) sind gültige Skalarwerte und laufen ohne Ausnahme durch .NET und SQL; die Tür weicht hier bewusst von RFC 7493 I-JSON §2.1 ab, das sie ebenfalls ausschließt. Begründung (product-owner 2026-12-03, Matrix I0207 E1): sie lösen keinen Fehler aus und täuschen weder Richtung noch Unsichtbarkeit vor; ein Verbot bräuchte eine Sonderliste außerhalb der Kategorien, die die Einzeilerregel (Teil 2) bewusst vermeidet. Ob ein Feld sie verbietet, entscheidet allein seine Feldregel (R00061: erlaubt).
- Ein Surrogat in einem `GET`-Parameter oder Pfad erreicht kanbanE nicht als `char`: ASP.NET dekodiert ungültiges UTF-8 in der Adresse zu U+FFFD (Vermutung aus der Dokumentation, Probe als Matrix-Kandidat M7).

### 2. Die Einzeilerregel (Topic `Fremdtext`, Baustein [A00101](../Architektur/A00101-fremdtext.md))

Ablauf: Rohtext → je `Rune` mit `Rune.DecodeFromUtf16` (Status ≠ `Done` → ungültig; nie `EnumerateRunes`, das liefert still U+FFFD) → NFC → Trim → verbotene Klassen → Ausnahmen → mindestens ein sichtbares Zeichen → gültiger Text. Länge (Einheit und Grenze), Eindeutigkeit und Fehlercode bleiben in der Feldregel.

Verboten:

| Klasse | Unicode | Beispiele |
|---|---|---|
| Steuerzeichen | `Cc` | U+0000–U+001F, U+007F–U+009F (Tab, NEL U+0085) |
| Zeilen- und Absatztrenner | `Zl`, `Zp` | U+2028, U+2029 |
| Formatzeichen (unsichtbar, Bidi) | `Cf` | U+200B, U+200E/F (LRM/RLM), U+061C (ALM), U+202A–U+202E, U+2066–U+2069, U+2060–U+2064, U+FEFF, U+00AD, U+FFF9–U+FFFB, U+E0001, U+E0020–U+E007F |
| Ersatzzeichen ohne Partner | `Cs` / Status `InvalidData` | `\ud800`, `\udc00`, vertauschtes Paar |

Benannte Ausnahme (die einzige): **U+200C ZWNJ und U+200D ZWJ**, wenn unmittelbar davor und danach ein Zeichen steht, das weder Leerzeichen noch selbst verboten noch ZWJ/ZWNJ ist — für Emoji-Folgen (👨‍👩‍👧, ❤️‍🔥) und Schriften, die sie zum Schreiben brauchen (Persisch, Indische Schriften). Erlaubt bleiben `Mn`/`Me` (Variationsselektor U+FE0F, Akzente), `Co` (private Nutzung) und `Cn` (noch nicht zugewiesen — sonst lehnte ein älteres Laufzeit-Unicode neue Emoji ab).

Sichtbar = Kategorie `L*`, `N*`, `P*`, `S*` (wie `Einzeilertext.IstSichtbar` heute).

Felder und Codes nach der Umstellung:

| Feld | Regel | Code bei Verstoß | ändert sich |
|---|---|---|---|
| Aufgabe `titel` | Einzeiler + 200 Codepunkte | `titel.ungueltig` | nur U+200B, U+FEFF, U+00AD, LRM/RLM/ALM, Tags → jetzt 400 (Frage 3) |
| Aufgabe `labels` | Einzeiler + 50 Codepunkte (eigene `char`-Prüfung entfällt) | `labels.ungueltig` | wie Titel |
| Board `titel` | Einzeiler + 100 Codepunkte | **neu `board.titel-ungueltig`** | Cc, Zl/Zp, Cf → 400 (heute 201) |
| Klassen `bezeichnung` (#207) | Einzeiler + 60 UTF-16 | `klasse.bezeichnung-ungueltig` | Bidi, Cf → 400; NFC neu |
| Signal `bezeichnung` | Einzeiler + 60 UTF-16 | `signal.bezeichnung-ungueltig` | wie Klasse |
| Anwendung `name` | Einzeiler + 60 Codepunkte | `anwendung.name-ungueltig` | Bidi, Cf → 400; NFC neu |
| Anwendung `repository` | Einzeichenprüfung ohne NFC/Trim (Verweis, nicht Anzeige) | `anwendung.repository-ungueltig` | Bidi, Cf → 400 |
| Person/Benutzer `name` (#193) | Einzeiler + 200 UTF-16 | `name.ungueltig` | U+2028/9, Bidi, Cf → 400; NFC neu |
| Key `name` | Einzeiler + 64 UTF-16 | `name.ungueltig` | U+2028/9, Bidi, Cf → 400; NFC neu |
| Ablage `pfad` | bleibt eigene Regel (Pfad, kein Trim, kein NFC), nutzt aber die Klassentabelle aus `Fremdtext` | `ablage.pfad-ungueltig` (Bestand) | nichts |
| Kürzel, Schlüssel, Anmeldename, Farbe, Art, Stufe, Fälligkeit | ASCII-Form oder Liste | Bestand | nichts |
| `beschreibung`, Info `text` | mehrzeilig, eigene Regel (ADR-0030, #102) | Bestand | nur Surrogat → `anfrage.ungueltig` (Tür) |
| `passwort`, `bisheriges`, `neues` | Geheimnis, jedes Zeichen erlaubt | Bestand | nur Surrogat → `anfrage.ungueltig` (Tür) |

Längeneinheit: Diese Entscheidung ändert keine Grenze und keine Spalte. Felder mit UTF-16-breiten Spalten (`NVARCHAR(60)` Klasse/Signal, `NVARCHAR(200)` Person, `NVARCHAR(64)` Key) zählen weiter UTF-16-Einheiten; das Vereinheitlichen auf Codepunkte verlangt eine Schemaverbreiterung und ist eine eigene Folgeentscheidung.

### 3. Rückwärtsverträglichkeit

- **Gespeicherte Altwerte** werden weder umgeschrieben noch beim Lesen geprüft; Anzeige und API liefern sie unverändert (PO #189). Die Darstellung bleibt nach [X00013](../Architektur/Aspekte/X00013-darstellung-fremden-textes.md) Text, nie Markup.
- **Erneutes Senden eines Altwerts** (PUT von Klasse, Signal, Anwendung; PATCH `labels` sendet die ganze Liste) wird wie ein neuer Wert geprüft: 400 mit Feldcode, die Oberfläche zeigt den Fehler am Feld, der Nutzer korrigiert. Kein Durchlass für unverändert gesendete Werte (Frage 4).
- **Zählprobe vor dem Merge der Regelkarte**: Eine nur lesende Abfrage auf der Demo-Datenbank zählt je Tabelle und Spalte Werte mit jetzt verbotenen Zeichen; bei Treffern entscheidet der product-owner vor dem Merge.
- **Eindeutigkeit**: Mit NFC beim Schreiben fallen kanonisch gleiche Schreibweisen (`é` als U+00E9 und als `e`+U+0301) zusammen; die Spalten mit `Latin1_General_100_CI_AS_SC` vergleichen sie schon heute gleich — Probe als Matrix-Kandidat M9.
- **API-Verträge**: Die Codes `titel.ungueltig` (I0101 C4) und `info.text-ungueltig` (I0176 C3) für Surrogate werden `anfrage.ungueltig`; die Matrizen und ihre Tests werden in der Tür-Karte angepasst. Neu ist nur `board.titel-ungueltig`.

## Konsequenzen

### Durchsetzung (Makro, Aspekt [X00014](../Architektur/Aspekte/X00014-texteingaben-an-der-grenze.md))

- **R10 — JSON nur durch die Tür** (Architekturtest, `KanbanE.BL.Tests/Architektur`, Quelltext wie R1–R6): In `KanbanE.Web` und `KanbanE.BL` stehen `JsonDocument.Parse`, `new Utf8JsonReader`, `JsonNode.Parse`, `JsonSerializer.Deserialize` und `ReadFromJsonAsync` nur in `Jsonanfrage.cs` und in einer Liste benannter Leser eigener Dokumente mit Grund (`ApiBeschreibung.cs`, `Api/Beschreibungsseite.cs`, `Api/Wegliste.cs` — eigenes OpenAPI-Dokument; `Aufgaben/Lesen/Feldjson.cs`, `Benutzerverwaltung/Verlauf/Verlaufszusatz.cs` — JSON aus der eigenen Datenbank; `Stufeneingabe.cs` — nur nach `Jsonanfrage.IstTextgueltig`). Mutant: ein Endpunkt parst seinen Körper selbst → rot.
- **R11 — Zeichenklassen nur im Topic `Fremdtext`**: `char.IsControl`, `GetUnicodeCategory`, `' '`/`' '` und Bereichsprüfungen auf U+202A/U+2066 stehen in `KanbanE.BL` nur unter `Fremdtext/` (benannte Ausnahmen mit Grund: Suchtextregeln für `GET`-Parameter, `Startausgang` für eigene Ausgaben). Mutant: `Personenname` prüft wieder selbst `char.IsControl` → rot.
- **Abtastung über jeden Weg mit Körper** (Akzeptanztest, `KanbanE.AcceptanceTests/Testfaelle/Api`, nutzt die Beispieltabelle der Beschreibungsprüfung [A00063](../Architektur/A00063-beschreibungspruefung.md), die schon „genau einen Beispielkörper je Weg mit Körper“ erzwingt): je Weg (a) zusätzliches Feld `"\ud800":1`, (b) jeder Zeichenkettenwert einzeln durch `"\ud800"` ersetzt (auch in Listen), (c) erster Zeichenkettenwert mit rohen Bytes `ED A0 80` → jeweils 400 `anfrage.ungueltig`; (d) je Feld, das die Tabelle als **einzeilig** markiert, `"Al‮pha"`, `"Alpha​"`, `"Al pha"`, `"Al\u0007pha"` → 400 mit einem Code `*.ungueltig` des Felds, nie 2xx, nie 5xx. Die Tabelle bekommt je Zeichenkettenfeld eine Art (`einzeilig | mehrzeilig | geheim | form`); ein Feld ohne Art lässt den Test scheitern. Mutanten: Tür abgeschaltet → (a)–(c) rot; `Keyname` ohne Einzeiler → (d) rot.
- **Review-Punkt** des security-reviewer: jede neue Feldregel für Fremdtext nennt den Einzeiler oder begründet die Abweichung in der Feldart der Tabelle.

### Testbarkeit und Betrieb

- Erster Test der Tür (Einheit, ohne Provider): `Jsonanfrage.LiesObjekt` mit `{"\ud83d":"a","x":1}` → `null`; mit `{"t":"😀"}` → Dokument.
- Erster Test der Regel (Einheit, ohne Provider): `Einzeiler.Pruefe("Alpha​")` → ungültig; `"👨‍👩"` → gültig; `"‍Alpha"` → ungültig; `"a\ud800"` → ungültig, ohne Wurf.
- Betrieb: keine Konfiguration, kein Start, kein Port. Fehlerpfad: 400 mit Code, Protokollzeile `anfrage.abgewiesen` mit Ursache, nie mit dem Text (Leitplanke 11). Last: ein Durchlauf über höchstens 16 KiB (Info 128 KiB) — Arbeit ≤ k × Körpergröße, begrenzt durch die schon geltende Körpergrenze vor dem Puffern.

### Pre-Mortem

| Es ist ein Monat später, gescheitert, weil … | Früh-Indikator | Gegenmaßnahme im Entwurf |
|---|---|---|
| ein neuer Weg liest den Körper mit eigenem Leser oder `ReadFromJsonAsync` und wirft wieder 500 | 500 `server.fehler` mit `InvalidOperationException` im Protokoll | R10; Abtastung (a)–(c) über die Beispieltabelle |
| die Tür prüft mit anderen Leseoptionen als das Parsen (Kommentare, Tiefe) und lässt eine Zeichenkette ungeprüft | Abtastvariante mit Kommentar oder tiefer Schachtelung grün, Feldzugriff wirft | Tür im selben Durchlauf wie das Parsen bzw. mit denselben `JsonReaderOptions`; Matrix-Kandidat M4 |
| Nutzer mit persischen Namen oder Emoji-Folgen werden abgewiesen, oder ein Angreifer legt „Al‍pha“ neben „Alpha“ an | Supportmeldung; zwei optisch gleiche Namen in der Personenliste | ZWJ/ZWNJ-Ausnahme nur zwischen sichtbaren Zeichen; Frage 2; Matrix-Kandidat M8 (Eindeutigkeit) |

### Folgeaufgaben (Planungsstoff, keine Arbeitsliste des architekt)

- [ ] Tür, R10, Abtastung (a)–(c), Anpassung der Matrizen I0101 C4 und I0176 C3 (Karte #208)
- [ ] Topic `Fremdtext`, Umstellung der Feldregeln der Tabelle, R11, Abtastung (d), Zählprobe auf der Demo-Datenbank (Karten #193 und #207)
- [ ] offene Zweige mit eigener Zeichenprüfung (`karte/108` `Aufgabenherkunftspruefung`) beim Rebase auf den Einzeiler umstellen
- [ ] später, eigene Entscheidung: Länge einheitlich in Codepunkten mit Schemaverbreiterung

## Fragen an den product-owner (gelten nach Empfehlung bis zur Antwort)

1. Ein einzelnes Surrogat in jedem Feld ergibt einheitlich `400 anfrage.ungueltig` (statt Feldcode wie in I0101 C4 und I0176 C3)? **Empfehlung: ja** — der Körper ist kein gültiger Text (I-JSON), kein Mensch erzeugt das über die Oberfläche, und nur die Tür schützt auch Feldnamen.
2. ZWJ/ZWNJ zwischen zwei sichtbaren Zeichen in Namen erlauben, obwohl #189 „Cf ablehnen“ sagt? **Empfehlung: ja** — sonst sind persische Namen und Emoji-Folgen in Titeln unmöglich; am Rand und doppelt bleiben sie verboten.
3. LRM/RLM/ALM künftig auch in Titel und Labels ablehnen (heute dort bewusst erlaubt, I0101)? **Empfehlung: ja** — eine Regel für alle einzeiligen Felder; die Oberfläche setzt die Richtung selbst.
4. Altwerte mit jetzt verbotenen Zeichen: kein Durchlass beim erneuten Senden, Korrektur durch den Nutzer, Zählprobe vor dem Merge? **Empfehlung: ja** — ein Durchlass bräuchte einen Vergleich mit dem Speicherstand in jedem Schreibweg; die Probe zeigt, ob es den Fall überhaupt gibt.

## Erprobt

Probe des architekt (`dotnet run`, SDK 10.0.100, Bibliothek ohne Programm), Ablage `gemeinsam/scratchpad/arch-208/probe/` der Factory (nicht im Projekt):

| Fall | Ergebnis |
|---|---|
| `JsonDocument.Parse` mit `"\ud800"`, rohem `ED A0 80`, überlangem `C0 AF` | parst ohne Fehler |
| `GetString` auf diese Werte | `InvalidOperationException` |
| `TryGetProperty("titel")` bei `{"\ud83d":"a","x":1}` (titel fehlt) | `InvalidOperationException` |
| `TryGetProperty("titel")` bei `{"titel":"t","\ud83d":"a"}` | `InvalidOperationException` (Suche läuft von hinten) |
| `JsonProperty.Name`, `NameEquals`, `Utf8JsonReader.ValueTextEquals` bei Surrogat-Namen | `InvalidOperationException` |
| `EnumerateObject().Count()` bei Surrogat-Namen | 2, kein Wurf (heute in `Personenendpunkt`, `Klassenendpunkt` harmlos) |
| `JsonSerializer.Serialize(new { titel = "\ud800" })`, `JsonSerializer.Deserialize` | `InvalidOperationException` |
| Tür-Entwurf (`Utf8JsonReader`, `GetString` je String- und Namens-Token): lone, Name, roh, überlang, roher Name | alle abgewiesen |
| Tür-Entwurf: `"😀 Ä"` escaped, `"😀"` roh | durch |
| `Rune.GetUnicodeCategory`: U+200B/C/D/E/F, U+202E, U+2066, U+00AD, U+FEFF, U+061C, U+2060, U+E0067, U+180E, U+2062, U+FFF9 | `Format` |
| U+FE0F, U+034F | `NonSpacingMark` (bleibt erlaubt) |
| `"a\ud800".EnumerateRunes()` | `61, FFFD` — still ersetzt, daher `DecodeFromUtf16` mit Status |
| `"a\ud800".Normalize()` | `ArgumentException` |
