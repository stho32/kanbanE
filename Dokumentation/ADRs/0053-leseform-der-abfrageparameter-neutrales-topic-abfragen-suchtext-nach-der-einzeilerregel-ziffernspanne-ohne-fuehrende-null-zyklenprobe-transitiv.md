# ADR-0053: Leseform der Abfrageparameter — ein neutrales Topic `Abfragen` (Abfragewert, Suchtext, Ziffernspanne), Suchtext nach der Einzeilerregel, Zahlen ohne führende Null, Zyklenprobe transitiv

**Status**: Akzeptiert
**Datum**: 2026-12-03
**Entscheider**: Claude (autonom, architekt, Auftrag Director, Karte #196)
**Kontext-Anforderung**: R00035 (Benutzerverwaltung: Liste, Suche, Maske), R00038 (Personen im Browser), R00013 (Board wechseln), R00049 (Kommentieren, Zweig `karte/105`); Code-Review #189 S1–S3 (`.factory/laeufe/189-code-reviewer-1.md`)
**Erprobt durch**: Probe „Zyklen transitiv“ (Nachbau von `Quelltext.Topicverweise` mit Tarjan-SCC, Stand `main` ec3d4d2): Topics ohne Zyklus; Komponenten von `Boards` und `Benutzer` ohne Zyklus; `Aufgaben` mit Zyklus `Aendern`–`Aufgabenherkunft`–`Lesen`, `Benutzerverwaltung` mit Scheinzyklus `Loeschen`↔`Verlauf` (gleich benannte geschachtelte Fälle `OhneVerwaltungsrecht`, `Unbekannt`)
**Ergänzt**: ADR-0052 „Texteingaben härten“ (Zweig `karte/208`; dort R11 mit der benannten Ausnahme „Suchtextregeln für `GET`-Parameter“ — diese Ausnahme entfällt hier), [ADR-0043](0043-benutzerverwaltung-im-browser-liste-und-suche-getrennt-passwort-neu-setzen-loeschen-als-stilllegen-eigenes-topic-benutzerverwaltung.md), [ADR-0044](0044-personen-im-browser-liste-und-suche-fuer-jeden-angemeldeten-als-zwei-wege-im-topic-personen-maske-plus-person-auf-der-seite-personen.md), [ADR-0021](0021-board-wechseln-suche-ueber-sichtbare-boards-quelle-der-sichtbarkeit-und-combobox.md)

## Kontext

Die Regeln, mit denen kanbanE Abfrageparameter (`q`, `seite`, `proSeite`, `limit`, Cursor) in eine Leseform bringt, liegen heute fünfmal im Code, und sie driften schon (Code-Review #189, S1):

| Ort (Stand `main` ec3d4d2, `karte/105`) | Wert-Hülle | Suchtext | Zahlen |
|---|---|---|---|
| `KanbanE.BL/Benutzerverwaltung/Abfragewert.cs`, `Suchtextregel.cs`, `Benutzerlistenpruefung.cs`, `Benutzersuchpruefung.cs` | `Abfragewert(Text, KommtMehrfach)` | erst `Trim`, dann `char.IsControl` → 400, 0–64 bzw. 1–64 UTF-16 | `LiesZahlInSpanne` privat: Seite 1–`int.MaxValue`, proSeite 1–100 |
| `KanbanE.BL/Benutzerverwaltung/Verlauf/Verlaufsgrenze.cs` | `Abfragewert` | — | eigene Kopie: `limit` 1–100 |
| `KanbanE.BL/Personen/Verzeichnis/Lesewert.cs`, `Personensuchtext.cs`, `Personenlistenpruefung.cs`, `Personensuche.cs` | `Lesewert` (gleicher Inhalt, anderer Name — Zyklus vermieden) | erst Steuerzeichen außer Tab → 400, dann `Trim`, Tab im Inneren 400, 0–64 bzw. 1–64 UTF-16 | eigene Kopie: Seite 1–**1000**, proSeite 1–100 |
| `KanbanE.BL/Boards/Ansicht/Leseformpruefung.cs` (Board, Kartenseite, Board-Auswahl) mit `Boardleseendpunkt.Wert` | `string?` — mehrere Werte werden mit Komma **verbunden** (`StringValues.ToString()`) | nur `Trim`, **keine** Zeichenprüfung, 0–100 **Runes** | eigene Kopie: Seite 1–`int.MaxValue`, proSeite 1–100, kartenProSpalte 0–200, limit 1–200 |
| `KanbanE.Web/Aufgaben/Kommentarabfrageleser.cs` (`karte/105`, noch nicht auf `main`) | eigene, im Adapter | — | eigene Kopie im Web-Adapter: nur ASCII-Ziffern **ohne führende Null**, `limit` 1–200, `frueher` 1–2⁶³−1, Code `anfrage.ungueltig` |

Gemessene Abweichungen (aus dem Code gelesen; Fälle aus den Tests und dem Review #189 belegt):

| Eingabe | Benutzer-Liste | Benutzersuche | Personen-Liste | Personensuche | Board-Auswahl | Kommentare |
|---|---|---|---|---|---|---|
| `q=%0A` (nur Zeilenwechsel) | 200, alle | 400 | **400** | 400 | 200, alle | — |
| `q=%20%20` (nur Leerzeichen) | 200, alle | 400 | 200, alle | 400 | 200, alle | — |
| `q=` leer | 200, alle | 400 | 200, alle | 400 | 200, alle; mit `sortierung` **400** `lesen.sortierung-mit-suche` | — |
| `q=%09jonas` (Tab am Rand) | 200, „jonas“ | 200 | 200, „jonas“ | 200 | 200, „jonas“ | — |
| `q=a%09b` (Tab innen) | 400 | 400 | 400 | 400 | **200**, sucht „a\tb“ | — |
| `q=a%07b`, `q=a%E2%80%8Bb` (Cc, Cf) | 400, 200 | 400, 200 | 400, 200 | 400, 200 | **200, 200** | — |
| `q=a&q=b` | 400 | 400 | 400 | 400 | **200, sucht „a,b“** | — |
| Länge | 64 UTF-16 | 64 UTF-16 | 64 UTF-16 | 64 UTF-16 | **100 Runes** (Eingabefeld `maxlength=100` zählt UTF-16) | — |
| `seite=1001` | 200 | — | **400** | — | 200 | — |
| `seite=01` | 200 (Seite 1) | — | 200 | — | 200 | `limit=01` **400** |
| Rangfolge der 400er | Seite, proSeite, Suche | — | Suche, Art, Seite, proSeite | — | Sortierung, Seite, proSeite, Suche | Namen, limit, Cursor |
| Vergleich (SQL) | `CI_AS` | `CI_AS` | `CI_AS` | `CI_AS`, Kürzel `BIN2` klein | **`CI_AI`** (R00013: Akzente unerheblich) | — |
| Adresse im Browser (`#/…?q=&seite=`) | Seite ≤ 9 Ziffern, `q` ≤ 64 vor dem Trim, `\p{Cc}` → leer | — | Seite ≤ 1000, sonst wie Benutzer | — | Seite nicht in der Adresse | — |

Weitere Zwänge:

- Die Topics `Benutzerverwaltung` → `Personen` hängen in dieser Richtung voneinander ab; `Personen` durfte `Abfragewert` darum nicht aus `Benutzerverwaltung` nehmen (Zyklus, R6) — daher die Kopie `Lesewert` (Review #189: „das Fernhalten von Benutzer-Typen [ist] richtig“).
- R6 (`KanbanE.BL.Tests/Architektur/ArchitekturTests.cs:254`) findet nur **gegenseitige** Verweise (`A <-> B`), keinen Ring über drei Topics; der Komponenten-Fall läuft nur für `Boards` und `Benutzer`.
- ADR-0052 (Zweig `karte/208`, Akzeptiert) legt die **eine** Zeichenregel für einzeiligen Fremdtext ins Topic `Fremdtext` (A00101, Zweig `karte/208`): Rune je Rune dekodieren → NFC → `Trim` → verboten `Cc`, `Zl`, `Zp`, `Cf`, ungültige Surrogate, Ausnahme ZWJ/ZWNJ zwischen sichtbaren Zeichen. R11 verbietet `char.IsControl` & Co. in `KanbanE.BL` außerhalb von `Fremdtext/` — mit der benannten Ausnahme „Suchtextregeln für `GET`-Parameter“. Gebaut wird `Fremdtext` mit den Karten #193/#207/#208.
- Ein Suchtext wird **nie gespeichert und nie angezeigt**; er wird mit gespeichertem Fremdtext verglichen, der ab ADR-0052 in NFC vorliegt.
- PO-Entscheidungen 2026-12-01 (#188, #189): ungültige Werte **in der Adresse** fallen im Browser auf die Vorgabe zurück, keine Fehlerseite; die API antwortet mit 400 `lesen.*`.

Qualitätsszenarien, die den Schnitt treiben:

1. **Gleichförmigkeit** — Dieselbe Eingabe für `q`, `seite` oder `proSeite` gibt an jedem Listen- und Suchweg dieselbe Antwortklasse (200 mit gleicher Lesart bzw. 400 mit gleichem Code). Maß: eine Beispieltabelle über alle Wege, 0 Abweichungen.
2. **Änderbarkeit** — Eine neue Liste (etwa die Aufgabenliste) liest ihre Parameter ohne neue Kopie einer Zeichen- oder Zahlenprüfung. Maß: 0 Treffer der Lesemuster (`NumberStyles.None`, `KommtMehrfach`-Hülle, Zeichenklassen) außerhalb von `Abfragen/` und `Fremdtext/` (Architekturtest).
3. **Zyklenfreiheit** — Kein Topic der BL erreicht sich selbst über eine Kette von Verweisen. Maß: Architekturtest über die stark zusammenhängenden Komponenten, Mutant „`Abfragen` verweist auf `Personen`“ → rot.
4. **Kein stiller Ersatzwert an der API** (X00004) — ein mehrdeutiger Parameter (`q` zweimal) wird abgewiesen, nicht verbunden.
5. **Eine Regel in zwei Sprachen** — Server (C#) und Adresslesen im Browser (JS) nehmen denselben Wertebereich an; Grenzwerte beider Seiten geprobt (`gemeinsam/gelerntes.md`, „Regel in zwei Sprachen“).

## Optionen

### Entscheidung 1: Wo die Leseform liegt

#### Option 1A: Neutrales Topic `KanbanE.BL/Abfragen/` mit drei Bausteinen, jede Liste behält ihre eigene Prüfung

`Abfragewert` (eine Hülle), `Suchtext` (eine Lesart), `Ziffernspanne` (eine Zahlregel); `Benutzerlistenpruefung`, `Personenlistenpruefung`, `Leseformpruefung`, `Verlaufsgrenze`, später `Kommentarseitenwahl` setzen ihre Form daraus zusammen (Vorgaben, Grenzen, Reihenfolge, eigener Grund).

- Vorteile: kleine, tiefe Bausteine ohne Fachbegriff; jede Liste behält ihre Zusatzparameter (`art`, `sortierung`, Cursor) und ihren Grund-Typ; Blatt-Topic ohne Abhängigkeit (außer `Fremdtext`), also kein Zyklus möglich; leicht per Architekturtest einzuzäunen.
- Nachteile: die **Reihenfolge** der Abweisungen und die Vorgaben bleiben je Liste geschrieben — Gleichförmigkeit dort hängt am Vertragstest, nicht am Compiler.

#### Option 1B: Eine gemeinsame Listenabfrage `Listenabfrage.Pruefe(q, seite, proSeite, grenzen)` mit gemeinsamem Ergebnis und Grund

- Vorteile: Reihenfolge, Codes und Vorgaben an genau einer Stelle; neue Liste ist eine Zeile.
- Nachteile: jede Liste hat Zusatzparameter mit eigener Rangfolge (Boards: `sortierung` schließt `q` aus; Personen: `art`) — die Abfrage braucht Haken oder Konfiguration für sie und wird zum Sammelbecken (Muster-Katalog: Durchreicher, „Common“); Kartenseite und Kommentare (Cursor statt Seite) passen nicht hinein; der gemeinsame Grund-Typ zwingt alle Endpunkte auf dieselbe Abbildung, auch wo Codes schon veröffentlicht sind (`anfrage.ungueltig` bei Kommentaren).

#### Option 1C: Kopien behalten, nur ein Vertragstest über alle Wege

- Vorteile: kein Umbau, keine neue Abhängigkeit; die Drift fällt trotzdem auf.
- Nachteile: jede neue Liste kopiert wieder (heute fünf Kopien); R11 bräuchte je Kopie eine benannte Ausnahme; die Prüfung derselben Regel steht fünfmal in Einheitstests.

#### Option 1D: Leseform im Web-Adapter (`KanbanE.Web/Abfragen/`), wie `Kommentarabfrageleser`

- Vorteile: Abfrageparameter sind ein HTTP-Begriff; `IQueryCollection` ist dort zu Hause; die BL bekäme nur fertige Formen.
- Nachteile: widerspricht „Endpunkte, Oberfläche und Programmstart sind dünne Adapter ohne Logik“ (Interactor je Interaction); die Akzeptanzkriterien zur Leseform liefen nicht mehr gegen den Interactor; die heutigen BL-Tests zu Grenzen und Rangfolge (Review #189, M5, M8–M11) müssten in Web-Tests wandern.

### Entscheidung 2: Suchtext und Fremdtext

#### Option 2A: Suchtext liest wie ein Einzeiler, mit eigenem Schluss — Zeichenklasse aus `Fremdtext`

`Suchtext` dekodiert, normalisiert (NFC) und kürzt den Rand wie `Einzeiler`, prüft die Zeichen mit der Zeichenfolgen-Prüfung aus `Fremdtext` (A00101, zweite Schnittstelle: „ohne NFC und Trim, für Felder mit eigener Form“), verlangt aber **kein** sichtbares Zeichen: leer heißt „kein Filter“, und ob das erlaubt ist, entscheidet der Weg.

- Vorteile: **eine** Wahrheit über verbotene Zeichen; die Suche liest den Text genau so, wie er gespeichert wurde (NFC, gleiche Ränder) — ein zerlegtes „Ä“ findet das gespeicherte; R11 braucht keine Ausnahme mehr.
- Nachteile: `Abfragen` hängt an `Fremdtext` (Reihenfolge der Karten); Suchtexte mit `Cf` (U+200B) werden 400, die heute bei Benutzern und Personen 200 sind — Altwerte mit solchen Zeichen sind damit nicht mehr gezielt suchbar.

#### Option 2B: Klar getrennt — Suchtext behält eine eigene, schmale Regel (`Cc` → 400, Trim), benannte Ausnahme in R11

- Vorteile: unabhängig vom Bau von `Fremdtext`; tolerant beim Lesen (Postel), ein nie gespeicherter Text muss nicht so streng sein wie ein gespeicherter; heute so von ADR-0052 vorgesehen.
- Nachteile: zwei Definitionen von „unzulässigem Zeichen“ — sie driften wie heute Benutzer und Personen; kein NFC, also findet ein zerlegt getipptes „Ä“ das gespeicherte NFC-„Ä“ nur, wenn die Kollation beides gleich wertet (nicht geprobt).

#### Option 2C: Suchtext ist ein Einzeiler (`Einzeiler.Pruefe`)

- Vorteile: kein eigener Ablauf, alles in `Fremdtext`.
- Nachteile: `Einzeiler` verlangt ein sichtbares Zeichen und kennt nur „gültig/ungültig“ — leeres `q` („alle“) und unzulässiges `q` (400) wären nicht zu unterscheiden; die Länge in Runes oder UTF-16 gehört nach ADR-0052 dem Feld, also doch eigener Code.

### Entscheidung 3: Zyklenprobe

#### Option 3A: R6 sucht stark zusammenhängende Komponenten (Ringe beliebiger Länge) auf Topic-Ebene und in den bisher geprüften Topics; Aufgaben als eigene Karte

- Vorteile: heute grün (Probe), fängt den Ring über drei Topics, den `A <-> B` übersieht; billiger Algorithmus (Tarjan) im Test.
- Nachteile: der Ring in `Aufgaben` bleibt bis zu seiner Karte ungeprüft.

#### Option 3B: Ringe in **allen** Topics und Komponenten sofort

- Vorteile: vollständig.
- Nachteile: heute rot — `Aufgaben` (`Aendern`, `Aufgabenherkunft`, `Lesen`) echt, `Benutzerverwaltung` (`Loeschen`↔`Verlauf`) nur wegen gleich benannter geschachtelter Fälle (die Textheuristik erkennt `OhneVerwaltungsrecht` als Typ beider Komponenten); #196 würde zur Umbaukarte für `Aufgaben`.

#### Option 3C: Nur `Abfragen` darf auf nichts verweisen (Blattregel), R6 unverändert

- Vorteile: genau das Risiko dieser Karte, minimal.
- Nachteile: der Kartenauftrag („R6 um transitive Zyklen erweitern“) bliebe offen; Ringe ohne `Abfragen` blieben unsichtbar.

## Entscheidung

**Gewählt: 1A, 2A, 3A** — dazu die Blattregel aus 3C als eigener Fall.

1A, weil nur sie Zusatzparameter, Cursor und veröffentlichte Codes je Weg lässt und trotzdem jede Zeichen- und Zahlenregel genau einmal hält; die Gleichförmigkeit der Reihenfolge sichert ein Vertragstest über alle Wege. 2A, weil ein Suchtext mit gespeichertem Text verglichen wird und darum dieselbe Lesart braucht (NFC, Ränder, verbotene Zeichen) — zwei Zeichenregeln sind genau die Drift, die diese Karte beseitigen soll. 3A, weil sie heute grün ist und den Ring findet, den R6 übersieht. **Bewusst in Kauf genommen**: (a) die Reihenfolge der Abweisungen bleibt je Liste geschrieben und wird nur getestet; (b) Suchtexte mit `Cf`-Zeichen werden 400, auch wenn ein Altwert solche Zeichen trägt; (c) der Ring in `Aufgaben` bleibt bis zu seiner eigenen Karte; (d) `Abfragen` wartet für die Zeichenprüfung auf `Fremdtext` (siehe Reihenfolge).

### Bausteine des Topics `Abfragen` ([A00102](../Architektur/A00102-abfragen.md))

- **`Abfragewert`** — `record Abfragewert(string? Text, bool KommtMehrfach)` mit `Aus(IReadOnlyList<string?>)`; ersetzt `Benutzerverwaltung.Abfragewert` und `Personen.Verzeichnis.Lesewert`. Alle Endpunkte reichen Abfrageparameter nur so weiter; `Boardleseendpunkt.Wert` (Komma-Verbindung) entfällt.
- **`Ziffernspanne.Lies(Abfragewert wert, long vorgabe, long kleinste, long groesste)`** → Zahl oder ungültig. Regel: fehlt → Vorgabe; mehrfach → ungültig; sonst nur ASCII-Ziffern `0–9`, **keine führende Null** (außer der Zahl `0` selbst, wo die Spanne sie zulässt — `kartenProSpalte`), keine Vorzeichen, kein Leerraum, im Bereich von `long`, dann in der Spanne. Begründung der führenden Null: ein Wert hat genau eine Schreibweise (so schon `karte/105`, Angriffsmatrix I0105 E3); das Adresslesen im Browser verwirft sie heute schon.
- **`Suchtext.Lies(Abfragewert q, int hoechsteLaenge)`** → `Fehlt | Leer | Text(wert, laenge) | Ungueltig`. Ablauf: mehrfach → ungültig; fehlt → Fehlt; Rune je Rune dekodieren (einzelnes Surrogat → ungültig) → NFC → Rand-Leerraum kürzen (wie `Einzeiler`) → Zeichenprüfung über `Fremdtext` (verboten `Cc`, `Zl`, `Zp`, `Cf`, Ausnahme ZWJ/ZWNJ zwischen sichtbaren Zeichen) → leer → Leer → Länge in **UTF-16-Einheiten nach NFC** (gleiche Einheit wie `maxlength` im Eingabefeld und `NVARCHAR`) über `hoechsteLaenge` → ungültig. Die Grenze gibt der Weg (64 Benutzer/Personen, 100 Boards); `Fehlt` und `Leer` behandelt jede Liste als „kein Filter“, jeder Suchweg mit Pflicht-`q` als 400.

`Abfragen` enthält **nur** diese drei Bausteine und ihre Ergebnistypen — keine Seitenform, keine Codes, kein SQL, keinen Fachbegriff. Codes (`lesen.suche-ungueltig`, `lesen.seite-ungueltig`, `lesen.pro-seite-ungueltig`, `lesen.limit-ungueltig`; bei Kommentaren `anfrage.ungueltig`, R00049) und Vorgaben bleiben beim Weg.

### Einheitliches Verhalten (Soll für alle Listen und Suchwege)

| Fall | Liste (`q` frei) | Suchweg (`q` Pflicht) |
|---|---|---|
| `q` fehlt, `q=`, `q=%20%20` | 200, kein Filter | 400 `lesen.suche-ungueltig` |
| `q=%0A`, `q=%09`, `q=%20%0A%20` (nur Rand-Leerraum) | 200, kein Filter — **Frage 1** | 400 |
| `q=%09jonas%20` | sucht „jonas“ | sucht „jonas“ |
| `q=a%09b`, `q=a%0Ab`, `q=a%07b`, `q=a%E2%80%8Bb`, `q=%E2%80%AEabc` | 400 | 400 |
| `q=a&q=b` | 400 | 400 |
| `q` mit zerlegtem „A + U+0308“ | sucht „Ä“ (NFC) | sucht „Ä“ |
| `q` länger als die Grenze nach NFC in UTF-16 | 400 | 400 |
| `seite`/`proSeite` fehlt | Vorgabe 1 / 40 | — |
| `seite=0`, `01`, `+1`, `%201`, `1.0`, `1e3`, `١` (arabische Ziffer), `seite=1&seite=2` | 400 | — |
| `seite` über der Obergrenze | 400 — Obergrenze: **Frage 2** | — |
| `seite` hinter der letzten Seite | 200, leere Seite mit `gesamt`; die Oberfläche zeigt den Hinweis „Seite hinter der letzten“ (wie Benutzer) | — |
| `proSeite` 1–100 | sonst 400 | — |
| Rangfolge der 400er | `q` → Filter der Liste (`art`, `sortierung`, `sortierung` mit `q`) → `seite` → `proSeite` | — |
| `sortierung=zuletzt&q=` (leeres `q`) | 200, wie ohne `q` (leer zählt als „kein Filter“) | — |
| Vergleich | Groß/Klein unerheblich; Akzente — **Frage 3** | gleich |

Im Browser fallen dieselben Werte **in der Adresse** auf die Vorgabe zurück (PO 2026-12-01); das Adresslesen nutzt dieselben Spannen wie der Server aus **einer** Hilfe in `maske-bausteine.js`.

### Fragen an den product-owner (bis zur Antwort gilt die Empfehlung)

1. **Suchtext nur aus Rand-Leerraum mit Zeilenwechsel** (`q=%0A`): Liste „alle“ (wie Benutzer und Boards heute) oder 400 (wie Personen heute)? **Empfehlung: „alle“** — der Rand wird gelesen wie bei jedem gespeicherten Einzeiler (ADR-0052: erst `Trim`, dann Zeichen), ein Mensch kann im einzeiligen Suchfeld keinen Zeilenwechsel tippen, und eine leere Suche ist keine Fehleingabe; Zeilenwechsel **im Inneren** bleibt 400. Folge: Personen-Liste ändert sich von 400 auf 200.
2. **Obergrenze der Seitennummer**: einheitlich `2 147 483 647` (Benutzer, Boards heute) oder 1000 (Personen heute)? **Empfehlung: 2 147 483 647** — eine Seite hinter dem Ende ist ohnehin ein 200 mit Hinweis, eine feste 1000 würde bei Listen mit mehr als 40 000 Einträgen (Aufgaben, Boards bei `proSeite=1`) echte Seiten abweisen; die Rechnung läuft schon in `long` (`Benutzerlistenform.cs:5`, `Personenlistenform.cs:5`, `BoardsuchRepository.cs:38`). Folge: Personen-Liste lockert (bisher 400, jetzt 200), das Adresslesen im Browser nimmt dieselbe Spanne an (heute 9 bzw. 4 Ziffern).
3. **Akzente in der Suche**: Boards finden „Käse“ mit „kase“ (R00013, `CI_AI`), Benutzer und Personen nicht (`CI_AS`). **Empfehlung: überall akzentunabhängig** — Agenten und Tastaturen ohne Umlaute finden „Müller“ mit „muller“; die Suche liefert ohnehin höchstens 20 bzw. eine Seite, ein Treffer mehr schadet nicht. Folge: Repository-Ausdrücke von Benutzer- und Personensuche wechseln die Kollation; die Kürzel-Rangfolge (`BIN2`, klein) bleibt.
4. **Abweisung eines Suchtextes mit unsichtbaren Formatzeichen** (`Cf`, etwa U+200B) — heute bei Benutzern und Personen 200 ohne Treffer, künftig 400: **Empfehlung: 400 hinnehmen** — keine Oberfläche erzeugt sie, und ab ADR-0052 kann kein neuer Name sie enthalten.

## Konsequenzen

**Positiv:**
- Eine Regel je Begriff: Hülle, Zahl, Suchtext; eine neue Liste schreibt nur Vorgaben, Grenzen und ihre Rangfolge.
- `Lesewert` und die Kopien von `LiesZahlInSpanne` verschwinden; `Personen` braucht nichts mehr aus `Benutzerverwaltung`, und `Benutzerverwaltung` nichts Eigenes.
- R11 aus ADR-0052 verliert die Ausnahme „Suchtextregeln“: Zeichenklassen stehen nur in `Fremdtext/`.
- Board-Auswahl verliert drei stille Lesarten (verbundene Mehrfachwerte, Steuerzeichen, Runes statt UTF-16).

**Negativ / Inkauf zu nehmen:**
- Verhaltensänderungen an der API, die ein Client bemerken kann: Board-Auswahl `q=a&q=b` und `q` mit Steuer- oder Formatzeichen 200 → 400; `seite=01`/`proSeite=040` 200 → 400 auf allen Listen; Rangfolge der 400er bei der Board-Auswahl (`q` vor `seite`); Personen `seite=1001` 400 → 200 und `q=%0A` 400 → 200 (Fragen 1–2). Keine Oberfläche sendet diese Formen; Agenten über die API könnten.
- `Abfragen` hängt an `Fremdtext`; bis `Fremdtext` gebaut ist, kann Schritt 3 (Zeichenprüfung) nicht umziehen.
- Die Textheuristik von R6 meldet gleich benannte geschachtelte Typen als Verweis — beim Ausdehnen auf weitere Topics ist sie zuerst zu schärfen.

**Durchsetzung (Makro, [X00015](../Architektur/Aspekte/X00015-abfrageparameter-lesen.md)):**
- **R6 transitiv**: die beiden R6-Tests prüfen stark zusammenhängende Komponenten (Ringe beliebiger Länge) statt Paaren; die Meldung nennt den Ring. Mutant: ein Testbaum mit drei Topics `A → B → C → A` (wie der Ordnertest R3 mit eigenem Wurzelordner) → rot; derselbe Baum ohne die Kante `C → A` → grün.
- **R6 Blatt**: `Abfragen` verweist auf kein Topic außer `Fremdtext`. Mutant: `Suchtext` nennt `Personenart` → rot.
- **R12 — Leseform nur in `Abfragen`**: in `KanbanE.BL` und `KanbanE.Web` stehen `NumberStyles.None`/`NumberStyles.Integer` mit `TryParse` auf Abfragewerten, `Request.Query[` außerhalb von `Abfragewert.Aus(…)`, `StringValues.ToString()` auf Abfrageparametern und eigene Hüllen mit `KommtMehrfach` nur unter `Abfragen/` (benannte Ausnahmen mit Grund: Ereignisstrom `board`, Kommentar-Namensprüfung „abgewandelte Namen“ aus I0105). Mutant: `Verlaufsgrenze` behält `int.TryParse` → rot.
- **Vertragstest über alle Wege** (Akzeptanzebene, Allquantor): die Beispieltabelle oben läuft je Weg (`GET /api/benutzer`, `/api/benutzer-suche`, `/api/personen`, `/api/personen-suche`, `/api/boards`, `/api/benutzer/{k}/verlauf`, Kommentare nach Merge von #105); die Liste der Wege kommt aus der Wegliste der Anwendung (wie der Abtasttest der Key-Wege), ein neuer Weg mit `q` oder `seite` ohne Zeile lässt den Test scheitern.
- **Grenzwerte in zwei Sprachen**: Einheitstest der JS-Hilfe und Browser-Probe mit `seite=2147483647`, `2147483648`, `01`, `q` mit 64/65 UTF-16-Einheiten, Tab am Rand — Adresse und Server nehmen dieselben Werte an.

**Folgeentscheidungen / Aufgaben:**
- [ ] Schritt 1 (ohne `Fremdtext`): Topic `Abfragen` mit `Abfragewert` und `Ziffernspanne`; Benutzer, Personen, Board-Ansicht, Verlauf umstellen; Mehrfachwerte und führende Null einheitlich; Rangfolge; R6 transitiv und Blatt; R12; Vertragstest (Zahlen, Mehrfachwerte, Rangfolge)
- [ ] Schritt 2: `Suchtext` mit der heutigen Zeichenprüfung (`char.IsControl`, Tab am Rand gekürzt) als einzige Stelle; Board-Auswahl prüft Zeichen; Länge UTF-16; Antworten der PO-Fragen 1–2; Hinweis „Seite hinter der letzten“ und Test „veraltete Antwort“ bei Personen (Review #189 S2/S3); Adresslesen im Browser aus einer Hilfe
- [ ] Schritt 3 (braucht `Fremdtext` auf `main`): `Suchtext` prüft über `Fremdtext` (NFC, `Cf`, Surrogate); R11-Ausnahme „Suchtextregeln“ streichen; PO-Frage 4
- [ ] Schritt 4 (PO-Frage 3): Kollation der Benutzer- und Personensuche
- [ ] Schritt 5 (nach Merge von #105): `Kommentarabfrageleser` nutzt `Abfragewert` und `Ziffernspanne` aus der BL, der Adapter behält nur die Namensprüfung
- [ ] Eigene Karte: Ring in `Aufgaben` (`Lesen` ↔ `Aufgabenherkunft`, über `Aendern`) auflösen, Heuristik der Verweise für geschachtelte Typen schärfen, dann R6 auf alle Topics ausdehnen

## Pre-Mortem

| Scheitern | Früh-Indikator | Gegenmaßnahme im Entwurf |
|---|---|---|
| `Abfragen` wird zum Sammelordner („Common“) | neue Datei mit Fachbegriff oder Codes in `Abfragen/`; mehr als ~8 Dateien | Verantwortung in einem Satz, Blattregel R6, Review-Punkt des architektur-reviewer |
| Ein Agent bricht an der strengeren API (Mehrfachwert, führende Null, Steuerzeichen) | Anstieg `board.lesen-abgewiesen grund=…` bzw. `lesen.*` im Protokoll nach dem Merge | Änderungen als Liste in der Anforderung und im Kartenkommentar; Vertragstest nennt jede Änderung als eigene Zeile |
| Browser und Server deuten wieder verschieden | Adresse mit gültigem Wert fällt im Browser auf Vorgabe zurück (oder umgekehrt 400 nach Neuladen) | eine JS-Hilfe für Adresswerte, Grenzwertprobe beider Seiten im Gate |

## Quellen / Bezuege

- Code `main` ec3d4d2: `Source/KanbanE.BL/Benutzerverwaltung/{Abfragewert,Suchtextregel,Benutzerlistenpruefung,Benutzersuchpruefung}.cs`, `Benutzerverwaltung/Verlauf/Verlaufsgrenze.cs`, `Personen/Verzeichnis/{Lesewert,Personensuchtext,Personenlistenpruefung,Personensuche}.cs`, `Boards/Ansicht/Leseformpruefung.cs`, `KanbanE.Web/Boards/Boardleseendpunkt.cs:195`, `wwwroot/benutzer.js:112–125`, `wwwroot/personen.js:135–160`, `wwwroot/index.html` (`maxlength`), Repositories `BenutzerverzeichnisRepository.cs`, `PersonenverzeichnisRepository.cs`, `BoardsuchRepository.cs`; `KanbanE.BL.Tests/Architektur/ArchitekturTests.cs:254`, `Quelltext.cs:78`
- Zweig `karte/105`: `Source/KanbanE.Web/Aufgaben/Kommentarabfrageleser.cs`
- Zweig `karte/208`: ADR-0052, A00101 Fremdtext, X00014 Texteingaben an der Grenze
- Code-Review #189 (`.factory/laeufe/189-code-reviewer-1.md`, S1–S3); PO-Entscheidungen 2026-12-01 (#188, #189: Adresse, Suche für jeden Angemeldeten)
