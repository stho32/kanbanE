# ADR-0111: Spaltenwechsel lesen — ein Weg je Board, zeitliche Folge mit Ereignisnummer als Tie-Break, Cursor aus Zeitpunkt und Nummer, Auflösung je Besitzer; Board-Ereignisse und Oberfläche als eigene Schritte

**Status**: Akzeptiert — gemessen an einer Wegwerf-Datenbank (siehe „Erprobt“); gebaut ist nichts. Zwei Fragen an den product-owner (Ausnahme 9 der Sichtbarkeitsliste, Zuschnitt der weiteren Ereignisse), bis zur Antwort gilt die Empfehlung.
**Datum**: 2026-12-15
**Entscheider**: Claude (autonom, architekt, Karte #43, Lauf 43-architekt-1)
**Kontext-Anforderung**: — (WBS I0043 „Spaltenwechsel und Ereignisse lesen“, D0006; kein Requirement)
**Erprobt durch**: SQL-Probe auf der lokalen SQL-Server-Instanz, Wegwerf-Datenbank `arch43_probe` (entfernt): 600 000 Spaltenwechsel, 1 000 Boards, ein Board mit 300 000 Zeilen und einer Gruppe von 20 000 Zeilen mit gleichem Zeitpunkt; Skripte und Ausgabe in der Ablage des Directors (`gemeinsam/scratchpad/arch-43/`). Der Bau prüft dieselben Formen am echten Programm.
**Ergänzt**: ADR-0014 (Historie als anhängende Tabellen), ADR-0015 (Keyset, Vokabular `nach`/`limit`/`weiter`), ADR-0022 (Spaltenwechsel), ADR-0049 (Verweise per Primärschlüssel), ADR-0064 (Key-Zugang), ADR-0074 (Nachtragen), ADR-0089 (nicht sichtbar heißt 404), ADR-0090 (Grenzen der Endpunkte-Beschreibung), ADR-0097 (Aufgaben seitenweise lesen)

## Kontext

Fertig-Kriterium I0043: „Gegeben drei Bewegungen von #1 auf ‚Entwicklung‘, wenn ein Agent die Spaltenwechsel des Boards seitenweise liest, dann bekommt er je Wechsel Aufgabe, von, nach, Zeitpunkt und Person in zeitlicher Folge; Ereignisse von Boards, die der Benutzer des Keys nicht sieht, fehlen.“ Dazu (Karte #41): ein nachgetragener Wechsel trägt `zeitpunkt` (fachlich), `geschriebenAm`, `nachgetragen: true`, Benutzer und Person und steht in der zeitlichen Folge an seinem fachlichen Platz.

Bestand (gelesen, `karte/43` = `main` 77e730e6):

- **Tabelle** `dbo.Spaltenwechsel` (`0006_aufgabe.sql:77-97`): `Nr` (Folge `EreignisNr`, Primärschlüssel, gruppiert), `Zeitpunkt` (fachlich), `GeschriebenAm`, `Nachgetragen`, `BenutzerId`, `PersonId` (`NULL` nur vor I0062), `AufgabeId`, `BoardId`, `VonSpalteId` (`NULL` = Zugang auf das Board), `NachSpalteId`; Index `IX_Spaltenwechsel_Board_Zeitpunkt (BoardId, Zeitpunkt) INCLUDE (AufgabeId, VonSpalteId, NachSpalteId)`; `INSTEAD OF`-Trigger gegen Ändern und Löschen. Ein Zug auf einem Board schreibt eine Zeile **für dieses Board**; eine Aufgabe auf zwei Boards hat je Board eigene Zeilen. Es gibt **keinen Leser** (`EreignisRepository` schreibt, `VerlaufsgrenzeRepository` liest nur das letzte Datum).
- **Namen sind nicht in der Zeile**: Spalten per Id (`dbo.Spalte` hat `EntferntAm`, die Zeile bleibt; `Spaltenverweise.Anhaengend` verlangt: „der Name wird beim Lesen aufgelöst“), Person per `PersonId`, Aufgabe per GUID (ADR-0049). Personen und Benutzer werden nie gelöscht, nur stillgelegt (`0016`); ein Agent handelt über den Key eines Menschen (`PersonId` = Agent, `BenutzerId` = Mensch, ADR-0072); Kommentare tragen dafür `person` und `ueber` (`Kommentarantwort`).
- **Sichtbarkeit**: Boards über `RechteRepository.FindeSichtbaresAsync` (aktiv und sichtbar, Superadmin ADR-0091); die Aufgabe über das Prädikat `Aufgabensichtbarkeit` bzw. die Mengenabfrage `PlatzRepository.LiesSichtbareDerAufgabenAsync` (#35, gebaut). Feste Liste der bewussten Ausnahmen in A00144: acht Zeilen, jede Erweiterung braucht eine PO-Zeile.
- **Vorbild Seitenform**: ADR-0015 und ADR-0097 (`nach`, `limit` 1–200 Vorgabe 50, `weiter` über `limit + 1`, Positivliste, jeder Name einmal, Rangfolge Form → `nach` → `limit` → Existenz, X00015).
- **Nachbarn**: #38 Ziehen (`karte/38`) schreibt weiter über `WechselAnhaengen`, nichts an der Tabelle; I0113 „Verlauf der Karte“ (Oberfläche, rot) liest Aufgabenereignisse **und** Wechsel einer Aufgabe; I0141 Burndown (rot) rechnet aus `Spaltenwechsel (BoardId, Zeitpunkt)` im Server, nicht über diesen Weg; I0081 Fever liest nichts davon.
- **Der Titel** der Karte sagt „und Ereignisse“, das Kriterium nur Spaltenwechsel. Die Ereignisse stehen in zwei weiteren Tabellen mit anderer Natur: `BoardEreignis` (`board.*`, `spalte.*`, `klasse.*`, `recht.*` mit Alt- und Neuform, ADR-0046/0049, Werte als JSON) und `AufgabeEreignis` (`aufgabe.*`, `BoardId` kann `NULL` sein). Der Kartenkommentar vom 2026-12-02 (Entwicklertest #87) verlangt, dass ein Board-Administrator `recht.gewaehrt|geaendert|entzogen` sieht.

Qualitätsszenarien, die den Schnitt treiben:

1. **Antwortzeit** — 300 000 Wechsel auf einem Board: jede Seite (erste, tiefe, mitten in einer Gruppe gleicher Zeitpunkte, mit jedem Filter) in p95 < 300 ms einschließlich der Auflösungen; Arbeit je Seite unabhängig von `limit` und Tiefe.
2. **Vollständig, ohne Doppel, in Folge** — ein Lauf über alle Seiten gibt jeden Wechsel, der beim Start vorhanden war, genau einmal und in der Folge (Zeitpunkt, dann Schreibfolge), auch wenn 20 000 Zeilen denselben Zeitpunkt tragen (Massenübernahme).
3. **Nur Sichtbares** — wer das Board nicht sieht, bekommt Byte für Byte die Antwort für ein Board, das es nicht gibt; Titel und Nummer einer Aufgabe nennt die Antwort nur, wenn der Aufrufer die Aufgabe sieht; nie ein Anmeldename.
4. **Nachgetragen steht am fachlichen Platz**, und der Leser sagt, dass er nachgetragen ist (Kriterium aus #41).
5. **Agent ohne Vorwissen** — die Beschreibung nennt Parameter und Fehler; ein Tippfehler im Parameternamen liefert nie still die ungefilterte Liste; Kurz- und Vollform bleiben in ihren Grenzen.
6. **Erweiterbar ohne Umbau** — die weiteren Ereignisse (Board, Aufgabe) und die Oberfläche kommen als eigene Schritte, ohne diesen Weg zu ändern.

## Optionen

### Entscheidung 1: Reichweite und Adresse

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **`GET /api/boards/{slug}/spaltenwechsel`** — ein Board je Aufruf | die Zeilen tragen `BoardId` und der Index sortiert danach; Sichtbarkeit wird **einmal** entschieden (404 byte-gleich), kein Prädikat je Zeile; „Ereignis eines unsichtbaren Boards fehlt“ gilt von Bauart, auch für eine Aufgabe auf zwei Boards (jede Zeile gehört genau einem Board); Muster der übrigen Boardwege (`termine`, `fever`) | wer alle Boards lesen will, ruft je Board (die Liste der Boards ist bekannt) |
| B | `GET /api/spaltenwechsel?board=…` über alle sichtbaren Boards | ein Aufruf für alles | ein Sichtbarkeitsprädikat je Zeile auf bis zu 600 000 Zeilen, ein Cursor über Boards, Abfragefolge ohne Index; kein Verbraucher (Berichte rechnen im Server) |
| C | `GET /api/aufgaben/{guid}/spaltenwechsel` — je Aufgabe | spricht den Verlauf einer Karte an | trifft das Kriterium nicht („die Spaltenwechsel des Boards“); gehört zu I0113 (Verlauf mit den Aufgabenereignissen) |
| D | ein gemeinsames `GET /api/boards/{slug}/ereignisse` über alle drei Tabellen | ein Weg für alles | drei Folgen (fachliche Zeit gegen Schreibfolge), drei Wertformen (Alt/Neu), `recht.*` nur für Administratoren — ein Cursor und eine Regel für alles ist keine; baut Karte #43 zur Anforderung mit zwanzig Kriterien aus |

### Entscheidung 2: Folge und Seitenform

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | Schreibfolge `Nr` | der Cursor ist stabil: ein späterer Nachtrag landet immer hinter ihm | verletzt das Kriterium („an seinem fachlichen Platz“) und Szenario 4 |
| **B** | **`(Zeitpunkt, Nr)` aufsteigend**, Cursor `Wechselcursor(Zeitpunkt, Nr)` der letzten gelieferten Zeile | Folge nach fachlicher Zeit, jeder Gleichstand durch `Nr` entschieden (Szenario 2), der vorhandene Index trägt die Folge ohne Sortierung | ein **Nachtrag mit Zeitpunkt vor dem Cursor, der während eines Laufs geschrieben wird, fehlt in diesem Lauf** und kommt beim nächsten (nur Administratoren dürfen nachtragen, ADR-0074) |
| C | wie B, neueste zuerst | der Agent liest zuerst, was neu ist | „zeitliche Folge“ verlangt die Lesefolge der Zeit; ein Lauf, der vor der Mitte endet, liest die Ereignisse rückwärts |
| D | Offset | vertraut | Doppel und Lücken bei gleichzeitiger Bewegung (ADR-0015: 45-mal langsamer bei Tiefe 9 900) |
| E | Cursor aus `(Zeitpunkt, Anzahl schon gelieferter Zeilen mit diesem Zeitpunkt)` — ohne `Nr` im Cursor | keine neue Ausnahme der Sichtbarkeitsliste | in einer Gruppe von 20 000 gleichen Zeitpunkten wird je Seite übersprungen statt gesucht; ein Nachtrag in die Gruppe verschiebt alles |

Entscheidung: **B**. Der Cursor ist Base64Url über `1.<UTC-Ticks>.<Nr>` (versioniert, höchstens 64 Zeichen, nicht signiert, kanonische Ganzzahlen, keine Überläufe — Form des `Aufgabencursor`); der Zeitpunkt zählt als **Augenblick in UTC** (Versatz irrelevant), die Abfrage lautet `Zeitpunkt >= @z AND (Zeitpunkt > @z OR Nr > @nr)` (die Form ohne ODER am Anfang; Messung: Erprobt). `weiter` trägt den Cursor genau dann, wenn nach der Seite noch mindestens eine passende Zeile folgt (`limit + 1` gelesen), sonst `null`; der Cursor enthält nie die Werte einer nicht gelieferten Zeile. Unlesbarer oder zu langer Cursor: 400 `lesen.cursor-ungueltig`; `limit` außerhalb 1–200: 400 `lesen.limit-ungueltig`; Vorgabe 50.

Für den Agenten, der nur Neues will: der Strom meldet jeden Wechsel mit derselben Nummer (`aufgabe.bewegt`, `data.id`), und `ab` liest ab einem Zeitpunkt. Eine zweite Folge nach `Nr` (Schreibfolge, „alles seit Nummer n“) braucht den Index `(BoardId, Nr)` und einen Verbraucher; sie wird erst gebaut, wenn ein Verbraucher sie verlangt.

### Entscheidung 3: Filter

Positivliste der Namen (jeder höchstens einmal, unbekannter Name 400 `lesen.filter-ungueltig`, ein Tippfehler wird laut):

| Parameter | Wert | Bedeutung | Abweisung |
|---|---|---|---|
| `aufgabe` | GUID (Form `D`) | nur Wechsel dieser Aufgabe **auf diesem Board** | Form: 400; eine Aufgabe, die es nicht gibt, die nur auf anderen Boards liegt oder nicht sichtbar ist: **leere Seite**, byte-gleich |
| `ab` | Zeitpunkt mit Versatz | `Zeitpunkt >= ab` (einschließlich) | Form: 400 `lesen.filter-ungueltig` |
| `bis` | Zeitpunkt mit Versatz | `Zeitpunkt < bis` (ausschließlich) | Form: 400; `bis <= ab`: 400 |
| `nachSpalte` | Spalten-Id | nur Wechsel, die in diese Spalte führen (auch eine inzwischen entfernte) | Form (Ziffernspanne ab 1, ohne führende Null): 400; eine Id, die nicht Spalte dieses Boards ist: **leere Seite** |

Der Zeitpunkt ist ISO 8601 mit `Z` oder `±hh:mm` (ohne Versatz 400 — die Zone wird nie geraten), höchstens 40 Zeichen. Kein Filter erzeugt ein 404 außer dem des Boards; ein Filterwert, den es nur auf einem unsichtbaren Board gibt, ist von „gibt es nirgends“ nicht zu unterscheiden. Nicht gebaut: `vonSpalte` (kein Verbraucher), `person` (kein Verbraucher), Textsuche (nicht vorhanden). Rangfolge der Abweisungen (X00015, 401 zuerst): Form aller Parameter in der Reihenfolge der Tabelle → `nach` → `limit` → Board (404). Die Namen `nach`/`limit`/`weiter` tragen dieselbe Bedeutung wie an den Kartenseiten; die Spaltenfilter heißen `nachSpalte`, damit sie `nach` (Cursor) nie berühren.

### Entscheidung 4: Elemente und was sie nennen dürfen

```
{ "wechsel": [ { "nr": 812, "aufgabe": {"id": "…", "nummer": {…wie die Karte der Boardsicht…}, "titel": "…"},
                 "von": {"id": 3, "name": "Offen", "entfernt": false} | null,
                 "nach": {"id": 4, "name": "Entwicklung", "entfernt": false},
                 "zeitpunkt": "…", "geschriebenAm": "…", "nachgetragen": false,
                 "person": {"kuerzel": "entw", "name": "…"}, "ueber": {"kuerzel": "st", "name": "…"} | null } ],
  "weiter": "…" | null }
```

- **Aufgabe**: `id` immer. `nummer` und `titel` **nur wenn der Aufrufer die Aufgabe jetzt sieht** (`Aufgabensichtbarkeit`); sonst steht nur `id`. Grund: eine Aufgabe kann das Board verlassen haben und auf einem Board liegen, das der Aufrufer nicht sieht; ihr heutiger Titel und ihr Kreis (bei Board-eigenen Kreisen der Slug jenes Boards) sind dann nicht seine. Eine gelöschte Aufgabe gilt als nicht sichtbar. Das ist **eine** Regel; sie ersetzt keinen Weg zur Aufgabe, der Agent ruft dort `GET /api/aufgaben/{guid}` mit demselben Ergebnis.
- **`von: null`** = Zugang auf das Board (Anlegen, Hinzufügen); die Darstellung eines Zugangs gegen „angelegt“ ist Sache der Anzeige (A00026, Offene Fragen: **eine** Zeile).
- **Spalten**: Name aus `dbo.Spalte` desselben Boards, auch eine entfernte (`entfernt: true`), nie ein Name einer Spalte eines anderen Boards (eine Zeile trägt nur Spalten ihres Boards).
- **Person** = die handelnde Person (`PersonId`; bei Zeilen vor I0062 die Person des Benutzers, `PersonId NULL`); `ueber` = die Person des Benutzers, wenn sie von `person` abweicht (Agent über den Key eines Menschen), sonst `null` — dieselbe Form wie bei Kommentaren. **Nie** ein Anmeldename, nie `BenutzerId`; stillgelegte Personen stehen mit ihrem Namen da (ADR-0049, ein Kürzel ist änderbar und wird beim Lesen aufgelöst).
- **Zeiten** wie bei Kommentaren (`Zeitpunkt` fachlich, `GeschriebenAm`, `Nachgetragen`); `nr` ist die Ereignisnummer, dieselbe Zahl wie `data.id` des Weckrufs `aufgabe.bewegt`.
- Frage 1 an den product-owner (Ausnahme 9, siehe unten).

### Entscheidung 5: Wie die Antwort entsteht

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | ein SQL über `Spaltenwechsel`, `Spalte`, `Platz`, `Board`, `Aufgabe`, `Person`, `Benutzer` | eine Abfrage | liest `Platz` und `Board` außerhalb des Topics Boards (Architekturtest R4), eine zweite Kopie der Sichtbarkeitsregel; ein Plan für alles |
| **B** | **Seite aus der eigenen Tabelle, danach je Besitzer eine Mengenabfrage für die ganze Seite**: Boardsichtbarkeit (Boards, vorhanden), Spaltennamen des Boards (Boards, eine Abfrage, höchstens 50 Zeilen plus entfernte), Köpfe und Sichtbarkeit der Aufgaben der Seite (Aufgaben/Boards, `Aufgabensichtbarkeit` über `OPENJSON` der GUID-Liste wie `LiesSichtbareDerAufgabenAsync`), Personen (Personen, eine Abfrage für die Id-Menge) | jede Tabelle wird nur von ihrem Besitzer gelesen; **feste Zahl** Abfragen, unabhängig von `limit`; die Regel „sichtbar“ steht einmal | fünf Abfragen statt einer; die Zusammensetzung ist ein Interactor mit vier schmalen Eingängen |
| C | Namen in die Zeile kopieren (Migration) | schnellste Abfrage | alte Namen in einer anhängenden Tabelle, die nie geändert wird; widerspricht ADR-0049 (per Id verweisen, Name beim Lesen) |

Entscheidung: **B**. Komponente **A00167 Spaltenwechsel lesen** im Topic Ereignisse (`KanbanE.BL/Ereignisse/Wechsel/`), Eltern A00026; der Interactor liest `dbo.Spaltenwechsel` selbst und nimmt die anderen Daten über je einen Port des besitzenden Topics (die Namen und Orte der Ports legt der entwickler nach ADR-0054 fest; die Dateien aus Boards, Aufgaben und Personen werden dort ergänzt, nicht hier gelesen). **Zähler am Lese-Ort**: die Zahl der Abfragen je Seite ist bei `limit` 1, 50 und 200 gleich (Abnahme). Dünner Adapter `Spaltenwechselendpunkt` in `KanbanE.Web/Boards/`, Wirkung `board` (`Wirkungen.BoardLesen`), `.AuchMitKey()` (ADR-0064 Regel 1: Lesen; die feste Liste der Key-Wege im Abtasttest `FalscheMethode.Keys.cs` wächst um diesen Weg), `Cache-Control: no-store`.

### Entscheidung 6: Wie weit geht diese Karte

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Karte #43 baut Spaltenwechsel (Weg und Beschreibung). Weitere Board-Ereignisse (`BoardEreignis`, `AufgabeEreignis`) und die Anzeige in der Oberfläche sind je eine eigene Karte mit eigenem Kriterium** | jede Karte erfüllt ein Kriterium in einer Folge; die Ereignisse haben eine andere Folge, eine andere Wertform und eine eigene Stufenfrage (`recht.*` nur für Administratoren) | der Titel „Spaltenwechsel und Ereignisse“ verspricht mehr: der planer teilt die WBS (siehe Vorschläge) |
| B | alles in #43 | eine Karte | drei Datenquellen, zwei Folgen, zwei Lesestufen und eine Maske in einer Anforderung; über der Grenze von zehn Kriterien und über einer Sitzung |
| C | nur Spaltenwechsel, Rest später ohne Karte | schnell | genau der Fehler, den „vertagte Maske ⇒ Karte“ verbietet |

Entscheidung: **A**. Die Zusage dafür steht hier: die Ereignis-Leser (Board und Aufgabe) lesen mit **derselben Hülle** wie dieser Weg (Cursor-Text, Seitenform, Personen- und Spaltenauflösung, Sichtbarkeit zuerst), ihre Folge ist die Schreibfolge `Nr` (ein Audit-Verlauf, keine fachliche Zeit), ihre Wertform ist „Alt- und Neuform gleich gelesen“ (ADR-0049), `recht.*` ist nur für Administratoren des Boards (und Superadmin) sichtbar — für Nicht-Administratoren **fehlen** diese Zeilen, es gibt kein 403 (Stufe je Art, nicht je Weg). Der Cursor-Text ist ab dem zweiten Leser mit Ganzzahlfeldern ein dritter Fall (Kartencursor, Aufgabencursor, Wechselcursor): **der Bau zieht die Hülle** (`Cursortext`: Version, Base64Url, Länge, kanonische Ganzzahlen, Klammerung) aus `Aufgabencursor` in das Topic Abfragen (A00102); `Aufgabencursor` und `Wechselcursor` nutzen sie, der `Kartencursor` bei seiner nächsten Berührung.

Pre-Mortem der Wahl A1 + B2 + A3 + B5 + A6:

1. *Ein Wechsel fehlt oder erscheint doppelt* (Szenario 2): der Cursor nimmt den Zeitpunkt in einer anderen Genauigkeit oder einem anderen Versatz als die Datenbank. Früh: Rücklese-Test (Zeitpunkt mit allen Nachkommastellen und beiden Versätzen durch den Cursor und zurück) und ein Lauftest über 20 000 gleiche Zeitpunkte mit `limit` 1, 50, 200. Gegenmaßnahme im Entwurf: UTC-Ticks im Cursor, `DATETIMEOFFSET(7)` gleich 100 ns, Gleichstand nur über `Nr`.
2. *Der Weg verrät ein verborgenes Board* (Szenario 3): Titel oder Kreis einer Aufgabe, die inzwischen anderswo liegt; Spalten-Ids eines anderen Boards; ein Filterwert, der ein 404 statt einer leeren Seite auslöst. Früh: Differenztest „mit und ohne eine verborgene Aufgabe: Seite und `weiter` Byte für Byte gleich“ (A00144, S1–S6) und Gegenprobe je Filter. Gegenmaßnahme: Titel und Nummer nur bei sichtbarer Aufgabe, jeder Filterwert endet in einer leeren Seite.
3. *Die tiefe Seite ist langsam*, weil der Plan über `Nr` statt über den Index treibt (Szenario 1). Früh: die Messreihe dieses ADR am echten Programm. Gegenmaßnahme: die Abfrage nutzt die Form `Zeitpunkt >= @z AND (Zeitpunkt > @z OR Nr > @nr)` und feste Fragmente je Filter, Werte nur als Parameter.
4. *Ein Agent liest einen Lauf und verpasst einen Nachtrag* (Entscheidung 2 B, akzeptierte Schwäche). Früh: Rückmeldung eines Verbrauchers. Gegenmaßnahme: die Vollform der Beschreibung sagt es in einem Satz; `geschriebenAm` und `nachgetragen` stehen am Element; die Schreibfolge-Variante bleibt benannt.

## Entscheidung

1. **Weg**: `GET /api/boards/{slug}/spaltenwechsel` → `200 {wechsel: [...], weiter: <Text> | null}`; Sitzung oder Key; ein Board, das es nicht gibt, nicht sichtbar, archiviert oder gelöscht ist: 404 `board.nicht-gefunden`, Byte für Byte gleich (ADR-0089); Superadmin wie an den anderen Boardwegen (ADR-0091).
2. **Folge und Seite**: `(Zeitpunkt, Nr)` aufsteigend; `limit` 1–200 (Vorgabe 50); `nach` ist der Cursor (Base64Url über `1.<UTC-Ticks>.<Nr>`, höchstens 64 Zeichen, nicht signiert); `weiter` über `limit + 1`.
3. **Filter**: `aufgabe`, `ab`, `bis`, `nachSpalte` (Tabelle oben), jeder Wert nur als Datenbankparameter, jeder Filterwert eines unsichtbaren Bestands ergibt eine leere Seite.
4. **Element**: `nr`, `aufgabe {id, nummer?, titel?}`, `von`, `nach`, `zeitpunkt`, `geschriebenAm`, `nachgetragen`, `person`, `ueber`; Nummer und Titel nur bei sichtbarer Aufgabe; nie Anmeldename oder Benutzer-Id.
5. **Aufbau**: Seite aus der eigenen Tabelle, danach je Besitzer eine Mengenabfrage; Zahl der Abfragen unabhängig von `limit`.
6. **Beschreibung und Größe**: der Weg trägt `Beschreibe(...)`, `Abfrage(...)` je Parameter, `Fehler(...)` (400 `lesen.filter-ungueltig | lesen.cursor-ungueltig | lesen.limit-ungueltig`, 401, 404 `board.nicht-gefunden`); er steht in `Wegliste`, in der Scheibe `?weg=` und in `openapi.json`. Kurzform wächst um rund 120 B, Vollform um rund 400 B; die Grenzen 24 576 / 49 152 / 16 384 B bleiben **unverändert** (nie anheben); der entwickler nennt die gemessenen Werte (letzter bekannter Stand auf einem Zweig: 15 559 / 38 901 B).
7. **Ausnahme 9 der Sichtbarkeitsliste (A00144)**: `nr`, `weiter` und `nach` dieses Wegs tragen die globale Ereignisnummer — wie Zeile 1 (Strom) und Zeile 8 (`Eingang`); eine Lücke zeigt nur, dass irgendwo ein Ereignis geschrieben wurde. Gebunden an Weg **und** Felder; `nr` steht in keinem anderen Feld und keinem anderen Lese-Weg; der Differenztest nimmt genau diese drei Felder aus. Gilt erst mit der PO-Zeile (Frage 1); bis dahin steht die Zeile in A00144 als Soll.
8. **Zuschnitt** (Entscheidung 6 A): #43 baut genau dies; Board- und Aufgabenereignisse und die Oberfläche folgen als eigene Karten, im selben Schnitt der Hülle (siehe Vorschläge im Bericht).

## Konsequenzen

- Neu: Komponente **A00167 Spaltenwechsel lesen** (Eltern A00026, Topic Ereignisse), Interactor `SpaltenwechselLesen`, Cursor `Wechselcursor`, dünner Adapter `Spaltenwechselendpunkt`; je ein kleiner Lesezugang in Boards (Spaltennamen), Aufgaben (Köpfe der Seite) und Personen (Namen); keine Migration (der Index `IX_Spaltenwechsel_Board_Zeitpunkt` besteht, die Zeilen nennen alles Nötige).
- **Datenhoheit unverändert**: `Spaltenwechsel` schreibt weiter nur das Topic Ereignisse (`WechselAnhaengen`); der Leser schreibt nichts.
- **Durchsetzung** (Makro, X00002/X00015): (a) Differenztest und Sichtbarkeitstest S1–S6 aus A00144 nehmen den Weg auf (Markerscan, „mit und ohne verborgene Aufgabe“, Entzug des Rechts); (b) Abtasttest der Positivliste (jeder Name wirkt, jeder andere ist 400) und der Rangfolge der Abweisungen; (c) Lauftest über alle Seiten bei `limit` 1/50/200 mit 20 000 gleichen Zeitpunkten und einem Nachtrag während des Laufs (Erwartung: kein Doppel, keine Lücke außer dem Nachtrag hinter dem Cursor); (d) Zähler der Abfragen je Seite gleich bei `limit` 1, 50, 200; (e) Rücklese-Test des Cursors mit beiden Versätzen und sieben Nachkommastellen; (f) Architekturtest R4: dieser Interactor liest nur `dbo.Spaltenwechsel`; (g) Eintrag in die Key-Liste (`FalscheMethode.Keys.cs`) und in die Pfadfeld-Vorlagen (`Pfadfeld.Standard`), damit `aufgabe`, `ab`, `bis` nie als Wert im Protokoll stehen.
- **Betrieb**: kein Start, keine Konfiguration, keine Migration; Fehlerpfad: Datenbankfehler → 500 mit Protokollzeile (Benutzer, Zahl der Zeilen, Namen der Filter, `limit` — nie Filterwerte, Titel, Slug im Wortlaut). Zeit: alle Zeiten mit Versatz, die Zone wird nie geraten.
- **Body-Grenze**: nicht anwendbar, der Weg liest keinen Anfragekörper; die Abfragegrenzen sind `limit` ≤ 200, Cursor ≤ 64 Zeichen, Zeitangaben ≤ 40 Zeichen, GUID und Spalten-Id nach Form, jeder Name einmal.
- **Oberfläche**: **nicht betroffen** in dieser Karte. Die Anzeige (Reiter „Verlauf“ des Boards mit Spaltenwechseln, später den Board-Ereignissen einschließlich `recht.*` für Administratoren; I0113 für die Karte) ist eine eigene Karte mit Artboard (gestalter, Freigabe product-owner).
- **Sicherheit**: der Weg öffnet eine **neue Lesegrenze** (Verlauf eines Boards, Personen, Zeitpunkte). Angriffsmatrix vor dem Bau, klein; Label `sicherheit` an der Karte (Vorschlag).
- **Akzeptierte Schwächen**: eine feste Folge und kein Oder; ein Nachtrag hinter dem Cursor fehlt im laufenden Lauf; kein Weg über alle Boards; die Zusammensetzung kostet fünf Abfragen statt einer; Titel und Nummer einer Aufgabe, die das Board verlassen hat, fehlen (nur `id`).

## Erprobt

Wegwerf-Datenbank (entfernt, `sys.databases` ohne `arch43_probe`), Tabelle und Indizes wie `0006_aufgabe.sql` (Primärschlüssel `Nr` gruppiert, `IX_Spaltenwechsel_Board_Zeitpunkt`, `IX_Spaltenwechsel_Aufgabe`, ohne Trigger); 600 000 Zeilen auf 1 000 Boards, Board 1 mit 300 000 Zeilen, davon 20 001 mit demselben Zeitpunkt (Massenübernahme), Versätze `+01:00` und `+02:00` gemischt. Messung mit `SET STATISTICS IO, TIME`, `OPTION (RECOMPILE)`, ein Lauf je Form, Last des Rechners unter 6; Seite 51 bzw. 201 Zeilen (`limit + 1`). Die Spalten der Seite stehen in der Abfrage (auch `PersonId`, `BenutzerId`, `GeschriebenAm`, `Nachgetragen`, die der Index nicht enthält: Schlüsselzugriff je Zeile).

| Form | logische Lesevorgänge | Ausführung |
|---|---|---|
| erste Seite Board 1 | 258 | 4 ms CPU, 1 ms |
| tiefe Seite (Zeile 150 000 als Cursor), `Zeitpunkt > @z OR (Zeitpunkt = @z AND Nr > @nr)` | 851, 2 Suchvorgänge | 3 ms CPU, 49 ms (erster Lauf, teils kalt) |
| tiefe Seite, `Zeitpunkt >= @z AND (Zeitpunkt > @z OR Nr > @nr)` | 638, 1 Suchvorgang | 1 ms |
| Cursor auf der 10 000. Zeile der Gruppe gleicher Zeitpunkte, Form wie zuvor | 1 270 | 11 ms CPU, 16 ms |
| Filter `nachSpalte` ab der Mitte | 14 | 2 ms CPU, 5 ms |
| Filter `aufgabe` (Aufgabe liegt nur auf anderem Board) | 4 | 1 ms |
| Zeitraum `ab`/`bis` (ein Tag) | 3 | 0 ms |

- Beide Cursorformen tragen die Folge ohne Sortierung aus dem Index (`Nr` ist als Zeilenverweis Teil jedes nicht eindeutigen Index); die Form mit `>=` am Anfang braucht einen Suchvorgang statt zwei und weniger Lesevorgänge, deshalb ist sie die Entscheidung. Die Kosten innerhalb einer Gruppe gleicher Zeitpunkte wachsen mit der Stellung im Gleichstand (1 270 Lesevorgänge bei 10 000 übersprungenen Index-Zeilen, davon der Großteil die 201 Schlüsselzugriffe) — bei 20 000 Zeilen Gleichstand die Größenordnung 10 ms; eine Gruppe von mehreren Millionen gleichen Zeitpunkten wäre ein anderes System.
- Gleichheit und Ordnung von `DATETIMEOFFSET` sind die des Augenblicks: eine Zeile mit `09:00 +01:00` traf das Literal `08:00 +00:00`. Der Cursor führt deshalb UTC-Ticks, der Versatz der Zeile ist für die Folge ohne Belang; `DATETIMEOFFSET(7)` und .NET-Ticks sind beide 100 ns. Der Rücklese-Test im Bau beweist das über beide Versätze.
- Eine einmalige Übersetzungszeit von 1,2 s (373 ms CPU) im ersten Lauf mit `nachSpalte` ist die automatische Statistik auf `NachSpalteId` (600 000 Zeilen gelesen), nicht die Ausführung; ob der Filter vor einem lebenden Bestand Statistiken braucht, bleibt dem Betrieb überlassen (kein Index für `nachSpalte`: der Filter wirkt innerhalb des Boards und der Seite, nicht als Suche).
- Grenze der Probe: eine einzelne Abfrage, kein Programm, keine Auflösungsabfragen (Spaltennamen, Aufgabenköpfe, Personen: Schlüsselzugriffe auf höchstens 200 Aufgaben, höchstens 50 Spalten und die Personen der Seite, nicht gemessen); die Zahlen sind eine Obergrenze der Größenordnung, nicht eine Zusage. Der Bau misst die ganze Antwort am Programm mit demselben Bestand und drei Benutzern (Zielgrenze p95 < 300 ms, nur Zähler im Gate).

## Offene Fragen

1. **An den product-owner — Ausnahme 9** (Entscheidung 7): `nr`, `weiter` und `nach` von `GET /api/boards/{slug}/spaltenwechsel` tragen die globale Ereignisnummer. Empfehlung: ja, wie Zeile 1 und 8 (gebunden an Weg und Felder, Differenztest nimmt genau sie aus). Alternative: `nr` weglassen — der Cursor braucht die Nummer trotzdem für den Gleichstand (Variante 2 E würde das vermeiden, kostet aber Übersprungsarbeit und Stabilität in einer Gruppe gleicher Zeitpunkte).
2. **An den product-owner — Zuschnitt** (Entscheidung 6): Board- und Aufgabenereignisse und die Oberfläche als eigene Karten; I0043 behält das Kriterium der Spaltenwechsel. Empfehlung: A. Alternative: alles in #43 (Variante B) — nicht empfohlen.
3. Keine weitere: die Darstellung eines Zugangs (`von: null`) gegen „angelegt“ ist Sache der Anzeige und steht bei A00026.
