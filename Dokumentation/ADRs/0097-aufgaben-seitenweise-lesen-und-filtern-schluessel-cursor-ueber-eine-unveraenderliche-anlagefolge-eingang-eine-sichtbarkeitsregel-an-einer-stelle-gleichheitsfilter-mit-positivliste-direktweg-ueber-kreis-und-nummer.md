# ADR-0097: Aufgaben seitenweise lesen und filtern — Schlüssel-Cursor über eine unveränderliche Anlagefolge (`Eingang`), eine Sichtbarkeitsregel an einer Stelle, Gleichheitsfilter mit Positivliste, Direktweg über Kreis und Nummer

**Status**: Akzeptiert — gemessen an einer Wegwerf-Datenbank (siehe „Erprobt“); gebaut ist nichts. Eine Frage an den product-owner (Zuschnitt: drei der neun Filter wohnen bei den Karten, die ihre Daten anlegen), bis zur Antwort gilt die Empfehlung.
**Datum**: 2026-12-14
**Entscheider**: Claude (autonom, architekt, Karte #35, Lauf 35-architekt-1)
**Kontext-Anforderung**: — (WBS I0035 „Aufgaben seitenweise lesen und filtern“, D0006; kein Requirement)
**Erprobt durch**: SQL-Probe auf der lokalen SQL-Server-Instanz, Wegwerf-Datenbank `arch35_probe` (entfernt): 100 000 Aufgaben, 1 000 Boards, 107 100 Plätze, 1 % verwaist; 54 Messungen (3 Benutzer × erste und tiefe Seite × 9 Filterformen), je warm; Skripte und Zusammenfassung in der Ablage des Directors (`gemeinsam/scratchpad/arch-35/`). Der Bau prüft dieselben Formen am echten Programm.
**Ergänzt**: ADR-0015 (Keyset statt Offset, Vokabular `nach`/`limit`/`weiter`), ADR-0048 (Aufgabe über die GUID), ADR-0053 (Abfrageparameter), ADR-0064 (Key-Zugang), ADR-0089 (Wirkung, nicht sichtbar heißt 404), ADR-0090 (Grenzen der Endpunkte-Beschreibung), ADR-0091 (Durchgriff des Superadmin)

## Kontext

Fertig-Kriterium I0035: „Gegeben 250 sichtbare Aufgaben, wenn `GET /api/aufgaben` mit Filter Board, Spalte, Klasse, Signal, Zuständige, Label, Schlüssel, Reservierung oder Archiv gerufen wird, dann kommt eine verpackte Seite mit den passenden Aufgaben und einem Verweis auf die nächste; eine einzelne Aufgabe kommt direkt über ihre GUID oder über Nummernkreis und Nummer.“

Bestand (gelesen, `karte/35` = `main` 336405e0):

- **Lesewege für Aufgaben heute**: `GET /api/aufgaben/{guid}` (A00098, Aufgabenbild) und `GET /api/aufgaben/{guid}/kommentare`. Es gibt **keinen** `GET /api/aufgaben` (nur `POST`) und **keinen** Weg über Kreis und Nummer (Suche in `Source/KanbanE.Web`). Boards liefern Karten nur je Spalte (`GET /api/boards/{slug}/spalten/{id}/karten`, Keyset über `(SpalteId, Position)`).
- **Schema**: `dbo.Aufgabe` hat die GUID als Schlüssel und keine Spalte, die eine Reihenfolge der Anlage trägt (`0006_aufgabe.sql`); `AngelegtAm` kann nachgetragen sein (I0041, Übernahmen). `dbo.Platz` hat `PK (BoardId, SpalteId, Position)` und `UQ (BoardId, AufgabeId)`, **keinen Index auf `AufgabeId`** (`0005_board_ansehen.sql`). Eindeutiger Index `UX_Aufgabe_Nummer (NummernkreisId, Nummer)` besteht. `AufgabeLabel (Faltschluessel, AufgabeId)`, `AufgabeSignal (SignalId, AufgabeId)` und `AufgabeZustaendige (… , AufgabeId)` haben je einen Index in der Richtung des Filters.
- **Sichtbarkeit**: Eine Frage „sieht der Aufrufer die Aufgabe“ — `SichtbarePlaetze.SiehtDieAufgabe` (Platz auf einem aktiven, sichtbaren Board oder für den Superadmin verwaist, d. h. ohne jede Platzzeile; `PlatzRepository.cs:208-238`, ADR-0091). Die Quelle für Boards: `Sichtbarkeitsfilter` und `Boardzustand` (Äquivalenztest, `BoardzustandFilterSqlTests`).
- **Daten, die es heute nicht gibt**: Fremdschlüssel `key` je Board (I0039), Reservierung (I0037), archivierte Aufgabe (I0111) — alle drei `rot`, keine Tabelle, kein Schreiber. Signal, Klasse, Label, Zuständige (per `PersonId`, ADR-0049) und Platz gibt es.
- **Vorgaben**: Vision Leitplanke 12 (API einzelne Objekte p95 < 300 ms, Messbestand 100 000 Aufgaben, Filter und Suche < 1 s); Auftrag „Suche und Filter laufen in der Datenbank“, „Aufgabenliste, Archiv und API-Abfragen liefern seitenweise“, „Ein Objekt kommt direkt, eine Liste verpackt und seitenweise“; ADR-0015 (Keyset 45-mal schneller als Offset bei Tiefe 9 900); ADR-0090 (Kurzform ≤ 24 576 B, Vollform ≤ 49 152 B, Scheibe ≤ 16 384 B, nie anheben).
- **Nachbarn**: I0128 „Aufgabenliste seitenweise“ (Oberfläche, `rot`, braucht I0094, I0099, I0161, I0162) liest diesen Weg; I0061 „Große Spalte abschnittsweise laden“ nutzt den Spaltenweg aus ADR-0015, nicht diesen.

Qualitätsszenarien, die den Schnitt treiben:

1. **Antwortzeit** — 100 000 Aufgaben, 1 000 Boards: jede Seite (erste und tiefe, ohne Filter und mit jedem der sechs Filter, einzeln und kombiniert) in p95 < 300 ms einschließlich der Zusatzabfragen; Arbeit je Seite unabhängig von `limit` und von der Tiefe.
2. **Vollständig und ohne Doppel** — ein Lauf über alle Seiten, während andere Aufgaben anlegen, bewegen und Labels ändern: jede Aufgabe, die beim Start des Laufs vorhanden war und durchgehend passt, kommt genau einmal.
3. **Nur Sichtbares** — die Menge der Liste ist **genau** die Menge der Aufgaben, für die `SiehtDieAufgabe` wahr ist; ohne Recht ist die Antwort Byte für Byte gleich der Antwort ohne diese Aufgaben (ADR-0089), auch bei Filterwerten, die es nur auf unsichtbaren Boards gibt.
4. **Agent ohne Vorwissen** — die Beschreibung nennt die Parameter; ein Tippfehler im Parameternamen liefert nie stillschweigend die ungefilterte Liste; Kurz- und Vollform der Endpunkte bleiben in ihren Grenzen.
5. **Erweiterbar ohne Umbau** — Schlüssel, Reservierung und Archiv kommen mit ihren Daten als weitere Filter, ohne die Seitenform oder die Sichtbarkeitsregel zu ändern.

## Optionen

### Entscheidung 1: Seitenform und Reihenfolge

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | **Offset** (`seite`, `proSeite`, `weiter` als Wahrheitswert) wie `GET /api/boards` | vertraut, springen auf Seite n | doppelte oder fehlende Aufgaben, wenn zwischen zwei Aufrufen eine Aufgabe die Seite wechselt (Szenario 2 verletzt); Kosten wachsen mit der Tiefe (ADR-0015 Q4: 46 ms bei Tiefe 9 900 gegen 1 ms) |
| B | **Keyset über vorhandene Spalten** `(AngelegtAm, Id)` | keine Migration | `AngelegtAm` kann nachgetragen und weit zurückliegend sein: eine nachgetragene Aufgabe landet hinter dem Cursor eines laufenden Laufs (fehlt); GUID als Tie-Break ohne Bedeutung; eigener Index nötig |
| **C** | **Keyset über eine neue, unveränderliche Anlagefolge** `Aufgabe.Eingang` (`BIGINT`, Standardwert aus einer Folge), **neueste zuerst** | jede Anlage bekommt beim Einfügen eine höhere Nummer, auch über jeden Schreibweg und auch nachgetragen; absteigend beginnt der Lauf am Ende und sieht später Angelegtes nicht (stabil); Kosten je Seite flach | eine Migration (Spalte, Folge, Index, Rückfüllung); eine feste Reihenfolge, keine Wahl nach Titel oder Änderung |
| D | Cursor mit Hochwassermarke und gemerktem Schnappschuss | Lauf sieht exakt einen Stand | Zustand auf dem Server je Lauf; Speicher und Aufräumen; nicht nötig, wenn C die Anlage stabil hält |
| E | Auswahl der Sortierung (`sortierung=nummer|geaendert|titel`) | flexibel | `geaendert` ist veränderlich (Doppel/Lücken), `nummer` nur je Kreis eindeutig; je Sortierung ein Index; I0128 nennt keine Sortierwahl |

### Entscheidung 2: Wie wird „sichtbar“ in der Liste entschieden

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | Prädikat im Listen-SQL selbst geschrieben | kein Zusatzbaustein | eine zweite Kopie der Regel; I0128 erweitert sie (Anleger, Zuständige ohne Board): eine Stelle wird vergessen — die Liste zeigt Unsichtbares oder verschweigt Sichtbares |
| **B** | **Ein SQL-Prädikat `Aufgabensichtbarkeit` neben `SichtbarePlaetze`**, aus `Sichtbarkeitsfilter` und `Boardzustand` gebaut, von der Liste benutzt; ein **Äquivalenztest** vergleicht die Menge der Liste mit `SiehtDieAufgabe` je Aufgabe und Benutzer | eine Regel mit zwei Ausdrucksformen und einem Wächter; I0128 ändert beide an derselben Stelle | ein Baustein mehr; der Test braucht eine Welt mit allen Fällen |
| C | Je Aufgabe der Seite `LiesSichtbareDerAufgabeAsync` rufen | keine Kopie | N+1; tiefe Seiten scannen ungefiltert; Wartezeit hängt an der Zahl unsichtbarer Aufgaben |
| D | Tabelle `SichtbareAufgaben` je Benutzer, gepflegt bei jeder Rechteänderung | schnelle Abfrage | zweiter Schreiber; Entzug muss sofort wirken (ADR-0046) — ein Rückstand wäre ein Leck |

### Entscheidung 3: Filter

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Benannte Gleichheitsparameter**, höchstens je einmal, mit **Positivliste** der Namen (ein unbekannter Name ist 400); Verknüpfung und; ein Filterwert nur als Datenbankparameter | maschinenlesbar, jeder Parameter einzeln in der Beschreibung; kein `LIKE`, keine Suchsprache in der Tür; ein Tippfehler wird laut | kein Oder, kein Textsuchfeld |
| B | Filtersprache in einem Parameter (`filter=class:bug label:ui`, wie die Boardsicht I0066) | eine Sprache für Mensch und Agent | Parser mit Freitext in der Tür (X00014), Rangfolge der Abweisungen unscharf; I0066 braucht sie für die Oberfläche, die API braucht sie nicht |
| C | Unbekannte Parameternamen ignorieren (wie `GET /api/endpunkte`, ADR-0090) | ein Zwischenspeicher-Zusatz bricht nichts | `?reserviert=nein` vor dem Bau der Reservierung liefert still **alles** — der Agent hält die Liste für gefiltert |

### Entscheidung 4: Einzelne Aufgabe über Kreis und Nummer

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | `GET /api/aufgaben/{kreis}/{nummer}` — Antwort ist das Aufgabenbild wie beim GUID-Weg | direkt; ein Antwortformat je Aufgabe; Segmente eindeutig | ein Weg mehr (in der Beschreibung) |
| B | `GET /api/aufgaben?kreis=&nummer=` | kein neuer Weg | die Antwort wäre eine Seite mit 0 oder 1 Eintrag — nicht „direkt“ |
| C | Anzeigeform in einem Segment (`/api/aufgaben/entwicklung%2312`) | spiegelt `entwicklung#12` | `#` und `-` müssen kodiert und zerlegt werden; zwei Formen für zwei Arten von Kreisen |
| D | Unter `/api/nummernkreise/{kreis}/aufgaben/{nummer}` | spricht die Domäne aus | der Bestand dort ist Instanz-Weg des Superadmin (A00109) |

### Entscheidung 5: Filter, deren Daten es noch nicht gibt (Schlüssel, Reservierung, Archiv)

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | Alle neun jetzt, Tabellen vorab leer anlegen | Kriterium wörtlich erfüllt | Schema ohne Schreiber (Datenhoheit), geratene Form von Reservierung (Person, Instanz, Beginn, Ablauf) und archivierter Aufgabe; I0037, I0039, I0111 müssten sie nehmen oder umbauen |
| **B** | **Sechs jetzt**, die drei anderen kommen additiv mit der Interaction, die ihre Daten schreibt; **Wertevorrat und Namen sind jetzt festgelegt** | jedes Datum hat seinen Schreiber; Filter und Daten werden zusammen geprüft; Positivliste und Beschreibung wachsen je Karte um eine Zeile | I0035 ist erst grün, wenn alle drei dazugekommen sind (Zuschnitt im WBS) |
| C | Die drei Parameter jetzt annehmen und mit 400 `lesen.filter-ungueltig` ablehnen | Namen sind reserviert | tote Namen in der Beschreibung; der Agent liest einen Parameter, der nichts tut |

Pre-Mortem der Wahl C1 + B2 + A3 + A4 + B5:

1. *Die Liste zeigt Unsichtbares oder verschweigt Sichtbares*, nachdem I0128 die Sichtbarkeit boardloser Aufgaben erweitert hat. Früh: der Äquivalenztest wird rot. Gegenmaßnahme im Entwurf: eine Stelle für beide Ausdrucksformen, der Test steht vor dem Bau (Abnahme 3).
2. *Ein Lauf verliert oder verdoppelt Aufgaben unter Last* (Szenario 2): `Eingang` wird je Schreibweg vergeben, aber ein Aufruf schreibt ihn später (Kopie, Import). Früh: Lauftest mit gleichzeitigem Anlegen und Bewegen zählt Doppel und Fehlende. Gegenmaßnahme: Standardwert der Spalte, **kein** Schreibweg setzt `Eingang`, ein Architekturtest findet jeden `UPDATE`/`INSERT`, der ihn nennt.
3. *Eine Filterkombination ist am Messbestand langsam*, weil der Plan nicht aus dem selektiven Filter heraus treibt (Superadmin und Board 7 mit 10 000 Karten: 120 ms in der Probe, die Grenze ist 300). Früh: die Messreihe dieses ADR am echten Programm. Gegenmaßnahme: der Index auf `Platz (AufgabeId)` ist Teil der Migration; die Abfrage entsteht aus festen Fragmenten je Filter (kleine, begrenzte Zahl von Plänen), nie aus Eingabetext.
4. *Ein Agent hält eine ungefilterte Liste für gefiltert* (Tippfehler). Früh: Test „unbekannter Name → 400“. Gegenmaßnahme: Positivliste (Entscheidung 3 A).

## Entscheidung

**1. Weg und Hülle.** `GET /api/aufgaben` → `200 {aufgaben: [...], weiter: <Text> | null}`. Wirkung `sichtbare` (ADR-0089), `.AuchMitKey()` (ADR-0064 Regel 1–3, die feste Liste im Abtasttest wächst um diesen und den Weg aus Nr. 5), Sitzung oder Key, `Cache-Control: no-store`. **Element** = die Karte der Boardsicht (`Karte`: GUID, Nummer mit Kreis und Anzeige, Titel, Zuständige, Signale, Klasse, Labels, Fälligkeit, Herkunft, Fortschritt) plus `boards: [{slug, titel, spalte: {id, name}}]` — **nur Boards, die der Aufrufer sieht** (wie `AufgabeLesen`); eine verwaiste Aufgabe (nur Superadmin) trägt `boards: []`. Weder Beschreibung noch Kommentare, kein weiterer Freitext. Eine Gesamtzahl gibt es nicht (additiv nachrüstbar, wenn I0128 sie braucht).

**2. Seitenform (Variante C).** Reihenfolge fest: `Eingang` absteigend (neueste Anlage zuerst). `limit` 1–200, Vorgabe 50 (`Ziffernspanne`, A00102); `nach` ist der Cursor, nichts anderes. Der Cursor ist ein Base64Url-Text über `Eingang` der **letzten gelieferten** Zeile (versioniert, höchstens 64 Zeichen, nicht signiert wie in ADR-0015); `weiter` trägt ihn genau dann, wenn nach der Seite noch mindestens eine sichtbare, passende Zeile folgt (Abfrage von `limit + 1` Zeilen), sonst `null`. Ein Cursor enthält **nie** den `Eingang` einer nicht gelieferten Zeile. Die Zahl selbst ist eine globale Folge, Lücken zeigen nur, dass irgendwo eine Aufgabe angelegt wurde: das ist die **achte Zeile der festen Ausnahmeliste** (A00144, PO 2026-12-14, Matrix F5), gebunden an Weg `GET /api/aufgaben` und die Felder `weiter` und `nach`; `Eingang` steht in keinem anderen Feld (nicht im Element, nicht in `boards`, nicht im Direktweg). Unlesbarer oder zu langer Cursor: 400 `lesen.cursor-ungueltig`; `limit` außerhalb: 400 `lesen.limit-ungueltig`. Das Vokabular `nach`/`limit`/`weiter` ist das der Kartenseiten (ADR-0015) und der Kommentarseiten; der Cursor-Typ bleibt je Weg ein eigener (`Kartencursor(SpalteId, Position)`, hier `Aufgabencursor(Eingang)`), eine gemeinsame Hülle erst beim dritten Fall.

**3. Neue Spalte und Index (Migration, Nummer: die nächste freie über `main` und alle `karte/*`; Stand: 0045 vergeben, der Director reserviert).** `dbo.AufgabeEingang` (Folge `BIGINT`, `CACHE 50`, wie `PlatzOben`); `dbo.Aufgabe.Eingang BIGINT NOT NULL DEFAULT NEXT VALUE FOR dbo.AufgabeEingang`, vorher nullable und für den Bestand in der Reihenfolge `(AngelegtAm, Id)` gefüllt, dann `NOT NULL`; `UX_Aufgabe_Eingang (Eingang)` eindeutig. `IX_Platz_Aufgabe (AufgabeId) INCLUDE (BoardId, SpalteId)` in derselben Migration (die Liste und `LiesSichtbareDerAufgabeAsync` fragen nach `AufgabeId`). Der Standardwert gilt für **jeden** Schreibweg (Anlegen, Ausgliedern, später Sammelanlegen, Duplizieren); nach dem Anlegen ändert kein Weg `Eingang` (Architekturtest). Besitzer bleibt das Topic `Aufgaben` (ein Schreiber, A00031); die Liste schreibt nichts.

**4. Eine Sichtbarkeitsregel (Variante B).** `Aufgabensichtbarkeit.IstSichtbar(alias)` neben `SichtbarePlaetze` (Topic `Boards/Platzierung`): die Aufgabe hat einen Platz auf einem aktiven Board, das der Aufrufer sieht (`Sichtbarkeitsfilter`, `Boardzustand.Aktiv`), **oder** der Aufrufer ist Superadmin und sie hat keine Platzzeile. Die Liste, die Zusatzabfragen der Seite und der Direktweg benutzen dieses Prädikat; `SichtbarePlaetze.SiehtDieAufgabe` bleibt die Referenz der Einzelwege. **Äquivalenztest** (Integration, Welt mit Aufgaben auf sichtbarem, unsichtbarem, archiviertem und gelöschtem Board, auf zwei Boards teils sichtbar, verwaist; Benutzer: eingeladen, Bearbeiter, Administrator, ohne Recht, Superadmin): die Vereinigung aller Seiten (`limit` 1, 50, 200) ist gleich `{a | LiesSichtbareDerAufgabeAsync(a).SiehtDieAufgabe}`. `BoardzustandFilterSqlTests` nimmt die neuen Abfragen in seine Abtastung. Wer die Regel erweitert (I0128: Anleger, Zuständige ohne Board), ändert genau diese zwei Stellen und den Test.

**5. Direktweg (Variante A).** `GET /api/aufgaben/{kreis}/{nummer}`: `kreis` ist die Kennung des Kreises, wie die Anzeige sie nennt (Board-Slug `[a-z0-9-]{1,40}` für eigene, Präfix `[A-Z][A-Z0-9]{1,7}` für globale Kreise — die beiden Alphabete überschneiden sich nicht, Vergleich ordinal wie `UQ_Nummernkreis_Art_Kennung`), `nummer` nur ASCII-Ziffern ohne führende Null, 1 bis `long.MaxValue`. Antwort `200` = Aufgabenbild (`AufgabeLesen`, derselbe Interactor, die GUID kommt aus `UX_Aufgabe_Nummer`, im selben Lauf); Wirkung `aufgabe`, `.AuchMitKey()`. Falsche Form: 400 `aufgabe.ungueltig`; unbekannt, unbekannter Kreis, falsche Schreibweise des Kreises und **nicht sichtbar**: dieselbe Antwort `404 aufgabe.nicht-gefunden`, Byte für Byte. **Pfadfeld (Matrix G4):** `Pfadfeld.Standard` bekommt einen Eintrag für diesen Weg, die Vorlage `/api/aufgaben/{kreis}/{nummer}` (ohne Rücksicht auf Groß/Klein, leere Abschnitte und Endschrägstrich, auch wenn keine Route passt); sonst stünden Kreis (oft der Slug eines Boards, den der Aufrufer nie sehen darf) und Nummer der Abfrage im Protokoll jeder Zeile. Wächter: Mutant M13 (Eintrag fehlt). Wörtliche Segmente wie `kommentare` am GUID-Weg haben Vorrang; die Form von `nummer` (Ziffern) macht eine Verwechslung unmöglich.

**6. Filter (Variante A) — jetzt sechs.** Jeder Parameter höchstens einmal (mehrfach: 400 `lesen.filter-ungueltig`), Verknüpfung und, Namen aus der Positivliste (`board`, `spalte`, `klasse`, `signal`, `zustaendige`, `label`, `nach`, `limit`); unbekannter Name: 400 `lesen.filter-ungueltig`.

| Parameter | Wert | Bedeutung | Abweisung |
|---|---|---|---|
| `board` | Slug | Aufgabe hat einen Platz auf diesem Board | unbekannt oder nicht sichtbar: 404 `board.nicht-gefunden`, byte-gleich |
| `spalte` | Spalten-Id | Platz in dieser Spalte; **nur zusammen mit `board`** | ohne `board`: 400 `lesen.filter-ungueltig`; nicht Spalte dieses Boards: 404 `spalte.nicht-gefunden` |
| `klasse` | Schlüssel oder `none` | Aufgabe trägt diese Klasse; `none` = ohne Klasse | Schlüssel weder Instanzvorgabe noch auf einem für den Aufrufer sichtbaren Board vorhanden: 400 `lesen.filter-ungueltig`, byte-gleich mit „gibt es nirgends“ (nicht gegen die ganze `dbo.Klasse`, die auch Klassen verborgener Boards führt; `none` bleibt Sonderwert; PO 2026-12-14, Matrix D6, Mutant M6) |
| `signal` | Schlüssel oder `any` | Aufgabe trägt dieses Signal; `any` = mindestens eines | Schlüssel nicht in `dbo.Signal`: 400 `lesen.filter-ungueltig` |
| `zustaendige` | Kürzel | die Person ist zuständig (aufgelöst zur `PersonId`) | Kürzel unbekannt: 400 `lesen.filter-ungueltig` |
| `label` | Text | Aufgabe trägt dieses Label (Vergleich über denselben Faltschlüssel wie beim Schreiben, höchstens 100 Zeichen) | Form: 400 `lesen.filter-ungueltig`; kein Treffer ist eine leere Seite, nie ein Fehler |

Rangfolge der Abweisungen (X00015): Form aller Parameter in der Reihenfolge der Tabelle, dann `nach`, dann `limit` (alles vor der Datenbank), dann Existenz (`board`, `spalte`, `klasse`, `signal`, `zustaendige`). Die Verzeichnisse für die Klassen-Vorgabe, Signale und Personen sind für jeden Angemeldeten lesbar (feste Ausnahme 3, ADR-0089), ein 400 sagt also nichts über unsichtbare Boards; Klassen, die nur ein Board eingeführt hat, zählen nur als bekannt, wenn der Aufrufer dieses Board sieht; Board und Spalte antworten für „gibt es nicht“ und „sieht der Aufrufer nicht“ gleich. Ein Filterwert, der nur auf unsichtbaren Boards vorkommt (Label, Zuständige, Signal), ergibt dieselbe leere Seite wie einer, den es nirgends gibt.

**7. Filter, die mit ihren Daten kommen (Variante B).** `schluessel=<Text>` (der Fremdschlüssel `key`, je Board eindeutig; ohne `board` trifft er die sichtbaren Aufgaben aller Boards mit diesem Schlüssel) mit I0039; `reserviert=ja|nein` mit I0037; `archiv=nein|ja|alle` (Vorgabe `nein`: nur nicht archivierte; `ja`: nur archivierte; `alle`) mit I0111. Jede dieser Karten nimmt das Kriterium „über `GET /api/aufgaben?…` zu finden“ in ihre Anforderung, ergänzt die Positivliste und die Beschreibung und bringt ihren Filter als Gleichheit gegen ihre eigene Tabelle. Bis dahin ist der Name ein unbekannter Name (400). Nicht Teil dieses ADR: `signal=due` und ein Herkunftsfilter — die Regel „fällig“ steht einmal und gehört der Boardsicht (I0066); hier gilt dann dieselbe Regel, nicht eine zweite.

**8. Wie die Seite entsteht.** Eine Abfrage liefert die Schlüssel der Seite: `SELECT TOP (limit + 1) … FROM dbo.Aufgabe a WHERE a.Eingang < @nach AND <Aufgabensichtbarkeit> AND <Filter> ORDER BY a.Eingang DESC`. Danach höchstens vier Zusatzabfragen für die ausgelieferten Aufgaben (Plätze mit Board und Spalte nur sichtbarer Boards; Zuständige, Labels, Signale, Herkunft, Fortschritt), je **eine** für die ganze Seite. **Feste Zahl, unabhängig von `limit`** (Zähler am Lese-Ort, Abnahme 1). Die Abfrage setzt sich aus festen Fragmenten je Filter zusammen; Werte gehen nur als Parameter hinein, nie als Text.

**9. Beschreibung und Größe.** Beide Wege tragen `Beschreibe(...)` (ein Satz je Weg, `Abfrage(...)` je Parameter, `Fehler(...)`) und stehen in `Wegliste`, `?weg=`-Scheibe und `openapi.json`. Kurzform wächst um rund 2 × 100 B, Vollform um rund 2 × 300 B, die Scheibe von `/api/aufgaben` (sieben Parameter) bleibt unter 3 KB; Grenzen 24 576 / 49 152 / 16 384 B bleiben unverändert (nie anheben). Der entwickler nennt die gemessenen Werte; die letzte Messung auf einem Zweig liegt bei 15 559 / 38 901 B (`karte/89`).

**10. Zuschnitt für die Planung.** Der Zuschnitt von I0035: ein Feature „Seite, Direktweg und sechs Filter“ (diese Entscheidung ohne 7) jetzt; je ein Feature „Filter Schlüssel“, „Filter Reservierung“, „Filter Archiv“ mit `Braucht` I0039, I0037, I0111. I0035 wird grün, wenn alle vier grün sind.

## Konsequenzen

- Neues im Topic `Aufgaben`: Komponente **A00151 Aufgabenliste lesen** (`KanbanE.BL/Aufgaben/Liste`), Interactor `AufgabenSeiteLesen` mit eigenem Lese-Repository (Lesewerte, keine Abhängigkeit zu Schreibkomponenten, ADR-0054); dünne Adapter `Aufgabenlisteendpunkt` und `Aufgabennummerendpunkt` in `KanbanE.Web/Aufgaben/`. `AufgabeLesen` bekommt eine zweite Eingabe (Kreis und Nummer), keine zweite Ausgabe.
- **Datenhoheit unverändert**: ein Schreiber je Bestand; `Eingang` gehört `Aufgaben`. `Platz` bleibt bei `Boards`; der neue Index ist reine Leseunterstützung.
- **Durchsetzung** (Makro, X00002): (a) Äquivalenztest Liste gegen `SiehtDieAufgabe` über die Abtastung der Welt; (b) Sichtbarkeitstest S1–S6 aus A00144 nimmt beide Wege auf, einschließlich der Differenz „mit und ohne eine verborgene Aufgabe: Seite und `weiter` Byte für Byte gleich“; (c) Architekturtest: kein Weg schreibt `Eingang`; jede Abfrage mit `dbo.Aufgabe` und `dbo.Platz` in der Liste trägt `Aufgabensichtbarkeit`; (d) Lauftest über alle Seiten bei gleichzeitigem Anlegen, Bewegen und Label-Ändern (Doppel und Fehlende gezählt, zufällige Reihenfolge, nicht an Wartezeit gebunden); (e) Abtast-Test der Positivliste (jeder Name der Tabelle wirkt, jeder andere ist 400).
- **Betrieb**: Start spielt die Migration ein (idempotent, zweiter Start ohne Wirkung); die Rückfüllung auf 100 000 Aufgaben ist eine Einmal-Aktualisierung; kein neuer Container, keine Konfiguration. Fehlerpfad: Datenbankfehler → 500 mit Protokollzeile (Benutzer, Anzahl, Filternamen, `limit`, Zeilenzahl — nie Filterwerte, Titel, Slug im Wortlaut).
- **Body-Grenze**: nicht anwendbar, beide Wege lesen keinen Anfragekörper. Die Abfragegrenzen sind: `limit` ≤ 200, `label` ≤ 100 Zeichen, Kürzel und Slug nach ihrer Form, Cursor ≤ 64 Zeichen, jeder Name einmal.
- **Oberfläche**: nicht betroffen. I0128 liest `GET /api/aufgaben`; für sie gilt: „Board-Name vor der Nummer“ ist `nummer.anzeige`, das Archiv ist `archiv=ja|alle` (mit I0111), „ihre Aufgabe ohne Board“ ist eine Erweiterung von `Aufgabensichtbarkeit` und `SichtbarePlaetze` (nicht der Liste), die Seitenform ist `nach`/`limit`/`weiter`.
- **Akzeptierte Schwächen**: eine feste Reihenfolge; kein Oder und keine Textsuche (die Boardsicht hat die Suche, I0066); eine Aufgabe, die während eines Laufs hinter dem Cursor ihre Filtereigenschaft erhält, erscheint erst im nächsten Lauf; die Rückfüllung ordnet den Bestand nach `AngelegtAm`, nachgetragene Altfälle stehen entsprechend früh; ein dritter Cursor-Typ verlangt die gemeinsame Hülle.

## Erprobt

Wegwerf-Datenbank (entfernt), vereinfachtes Schema mit den Indizes aus Nr. 3 und den Indizes von Label, Signal und Zuständigen; 1 000 Boards (jedes 50. nicht aktiv), 100 000 Aufgaben, 107 100 Plätze (rund 10 % auf zwei Boards, 1 % verwaist), Board 7 mit einer Spalte von 10 000 Karten. Drei Benutzer: sieht 40 Boards; sieht nur Board 7 (die ältesten 10 000, Worst Case für die absteigende Suche); Superadmin. Neun Filterformen (ohne; Label selten, 50 Treffer; Label häufig, 10 000; Board 7; Spalte 70; Zuständige; Signal; Klasse; drei Filter zusammen), erste Seite und Tiefe ab `Eingang` 50 000, `limit` 50 (51 Zeilen), `OPTION (RECOMPILE)`. Ausführungszeit des zweiten Laufs, Last des Rechners um 6:

- Größte Werte: Superadmin mit Board 7: 120 ms (Anfang) und 108 ms (tief); Superadmin mit drei Filtern 86 ms; Benutzer mit 40 Boards, Signal, tief 82 ms; Board-7-Benutzer mit Spalte 70: 67 ms.
- Median 28,5 ms, Maximum 120 ms über 54 Messungen — alles unter der Grenze von 300 ms. Die Zusatzabfragen je Seite (Plätze, Zuständige, Labels, Signale) sind Schlüsselzugriffe auf höchstens 200 Aufgaben und in der Probe nicht gemessen; der Bau misst die ganze Antwort.
- Grenze der Probe: eine einzelne SQL-Abfrage, kein Programm, keine echten Statistiken eines Betriebsbestands; die Zahl gilt als Obergrenze der Größenordnung, nicht als Zusage. Der Bau wiederholt die Reihe am Messbestand (100 000 Aufgaben) über den echten Weg mit denselben drei Benutzern.

## Offene Fragen

1. **An den product-owner — Zuschnitt (Entscheidung 7 und 10)**: Drei der neun Filter hängen an Daten, die es noch nicht gibt (Schlüssel I0039, Reservierung I0037, Archiv I0111). Empfehlung: sechs Filter jetzt bauen, die drei mit ihren Karten (Variante B), I0035 grün nach allen vieren. Alternative: I0035 wartet, bis I0037, I0039 und I0111 gebaut sind — es bliebe die Liste länger ohne Nutzer (I0128 und die Agenten warten).
2. `signal=due` und ein Herkunftsfilter sind nicht Teil dieser Karte (kanbanD kannte beide; siehe Entscheidung 7). Empfehlung: mit I0066 klären, damit die Regel „fällig“ einmal steht.
