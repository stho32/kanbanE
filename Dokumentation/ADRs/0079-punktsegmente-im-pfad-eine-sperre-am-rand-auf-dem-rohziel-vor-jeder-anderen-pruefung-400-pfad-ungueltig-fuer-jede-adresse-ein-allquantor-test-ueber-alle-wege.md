# ADR-0079: Punkt-Segmente im Pfad — eine Sperre am Rand auf dem Rohziel, vor jeder anderen Prüfung, 400 `pfad.ungueltig` für jede Adresse, ein Allquantor-Test über alle Wege

**Status**: Akzeptiert
**Datum**: 2026-12-11
**Entscheider**: Claude (autonom, architekt, Auftrag Director, Karte #274; Fund des security-reviewer, Karte #75)
**Kontext-Anforderung**: — (Karte #274, Label `sicherheit`; Nachtrag zu [ADR-0073](0073-einheitliche-fehlerform-ein-koerper-fehler-ein-erzeugungsort-keine-framework-bindung-an-wegen-ein-allquantor-test-ueber-alle-wege.md), Abschnitt 5; Matrix-Zeile A4 der Karte #34)
**Erprobt durch**: Rohprobe gegen einen eigenen Kestrel-Host (.NET 10.0.100, HTTP/1.1, Wegwerfprojekt in der Ablage des Architekten, nicht im Repository): 40 Anforderungszeilen, Tabelle unter „Erprobt“

## Kontext

`DELETE /api/boards/entwicklung/spalten/%2e%2e` löschte in der Probe der Karte #75 das Board: Kestrel löst `.` und `..` Segmente **vor der Anwendung** auf, auch kodiert (`%2e`, `%2E`, gemischt), und gibt der Anwendung den **normalisierten** Pfad. Das Routing wählt dann den Weg des Elternobjekts, **mit derselben Methode**. Keine Rechteausweitung (Anmeldung, Herkunft, Recht gelten für den Elternweg wie für jeden Aufruf), aber ein Werkzeug oder Agent, der eine Id aus Fremdtext in den Pfad setzt (`…/spalten/<id>`, `…/zustaendige/<kürzel>`, `…/herkunft/<element>`), kann statt des Kindes den Elternweg treffen. Wirksam für jede Methode, deren Elternweg sie kennt: `DELETE …/spalten/{id}` trifft `DELETE /api/boards/{slug}` (Board löschen, belegt in #75); `DELETE …/rechte/{kürzel}` ebenso (aus dem Quelltext gelesen, nicht geprobt); die Zeile A4 der Karte #34 (`%2e%2e`, `..`) nennt den Fall, sagt aber „400 oder Fangweg“ — falsch erwartet, weil das Routing ihn nie als Kind sieht.

**Bestand** (Quelltext `karte/274` = `main`):

| Frage | Befund |
|---|---|
| Wer sieht den Rohpfad | `IHttpRequestFeature.RawTarget` (Anforderungsziel wie gesendet, mit Abfrage). Einziger Leser heute: `Aufgabenherkunftsendpunkt` (zerlegt `{element}` selbst). `Request.Path` ist **schon normalisiert**; `PathBase` leer. |
| Prüfungen auf dem Pfad vor dem Routing | `Einrichtungssperre` (`StartsWithSegments("/api")`, Liste freier Wege) und `Herkunftspruefung` (Strom-Pfad) lesen den **normalisierten** Pfad; `Anmeldepflicht` läuft nach `UseRouting` am Endpunkt. Ein Rohziel `/x/%2e%2e/api/boards/e` ist für sie ein Weg unter `/api`. |
| Handler-Prüfung der Fremd-Id | `Aufgabenkennung`, Spaltenzahl, Kürzelform u. a. — alle **nach** der Wahl des Wegs. Der Handler des Kindes läuft nie, wenn das Routing den Elternweg wählt. |
| Existierende Tests | Akzeptieren das Verhalten als „Kestrel löst es auf“ und erwarten Folgestatus des Elternwegs (`RechteApiTests` 405 auf PUT) oder prüfen nur „nicht 200 für anderes Objekt“ (A4); an elf Stellen stehen Dot-Pfade ([Folgeaufgaben](#folgeaufgaben-planungsstoff-keine-arbeitsliste-des-architekt)). |
| Fehlerform | ADR-0073: jede Abweisung unter `/api` ist `{fehler}` über `Abweisung.Merke`; außerhalb `/api` 404 ohne Körper. Kestrel-eigene Abweisungen (Nullzeichen, absolute Form mit fremdem Host) antworten 400 ohne Körper — nicht beeinflussbar. |

## Qualitätsziele und Szenarien

1. **Keine Verwechslung von Kind und Eltern** — Ein Aufruf, dessen Rohziel ein Segment `.`, `..` oder eine kodierte Form davon enthält (`%2e` in beliebiger Groß/Klein-Schreibung, gemischt, `.%2E`, `%2e.`), erreicht keinen Weg und ändert keinen Zustand. Maß: über alle Wege × alle Formen × alle Segmentpositionen × jede Methode: 0 Antworten außer 400 `pfad.ungueltig`, Zustand vorher = nachher.
2. **Kein neues Orakel** — Die Abweisung hängt nur an der Anforderungszeile, nie an Anmeldung, Recht, Existenz oder Einrichtungszustand. Maß: gleiche Antwort mit und ohne Anmeldung, mit gültigem und ungültigem Key, vor und nach der Einrichtung.
3. **Kein Überblocken** — Alles, was kein Dot-Segment ist, behält sein Verhalten. Maß: `...`, `.a`, `a..`, `..;`, `%2e%2e%2e`, `%252e%252e`, `%2e%2e%2f`, `a.b`, `%2%65%2e`, `//`, `;`, `\`, `%5c`, `%2F` im Wert: Antwort unverändert (Diff leer gegen `main`).
4. **Ein Ort** — Neue Wege erben den Schutz ohne eigenen Code. Maß: kein Handler enthält eine Dot-Prüfung; neuer Weg ohne Änderung der Sperre → Allquantor-Test erfasst ihn über die Zeilen `api.endpunkt`.

## Optionen

| | A. Sperre am Rand auf `RawTarget` | B. Prüfung der Id im Handler | C. Kestrel so konfigurieren, dass es nicht normalisiert | D. Werkzeuge kodieren, nur dokumentieren | E. Sperre auf `Request.Path` |
|---|---|---|---|---|---|
| Inhalt | eine Middleware vor allen Prüfungen; zerlegt das Rohziel, weist Dot-Segmente mit 400 ab | je Handler: Id auf Form prüfen (`..` ist keine gültige Id) | Schalter am Server | Hinweis in der API-Beschreibung: Ids kodieren | wie A, aber auf dem normalisierten Pfad |
| Stärke | ein Ort, vor dem Routing, gilt auch für Neues, auch außerhalb `/api` | Muster existiert (`Aufgabenkennung`) | kein eigener Code | kein Code | kein `RawTarget` nötig |
| **Benannte Schwäche** | muss mindestens so streng sein wie Kestrels Normalisierung; ändert Kestrel die Dekodierung, entsteht eine Lücke (Gegenmittel: Rohprobe als Test, die dieselben Formen gegen den echten Host schickt) | **wirkungslos**: der Handler des Kindes läuft nie, das Routing hat den Elternweg gewählt | **es gibt keinen Schalter** (belegt: kein Kestrel-Option für Dot-Segmente; die Normalisierung gehört zum Parser der Anforderungszeile) | Kodieren hilft nicht: `.` bleibt bei Prozentkodierung unkodiert, und `%2e` löst Kestrel selbst auf; Fremdtext kann das Segment `..` nicht „sicher“ schreiben | **wirkungslos**: der Pfad enthält das Segment nicht mehr |
| Aufwand | klein (eine Datei, eine Zeile in `Webanwendung`) | groß und ohne Wirkung | — | klein und ohne Wirkung | klein und ohne Wirkung |
| Verworfen? | **gewählt** | ja | ja | ja (nur als Zusatz in der Beschreibung denkbar) | ja |

## Entscheidung

### 1. Ort und Reihenfolge

Eine Middleware `Punktsegmentsperre` im Host ([A00129](../Architektur/A00129-punktsegmentsperre.md)), eingehängt in `Webanwendung.BindeEndpunkteAn` **unmittelbar nach `Fehlerprotokoll.Setze` und vor allen Abweisungsprotokollen, `Einrichtungssperre`, `Herkunftspruefung`, `UseStaticFiles`, `UseRouting` und `Anmeldepflicht`**. Reihenfolge der Abweisungen danach: Kestrel-eigene (400 ohne Körper) → **400 `pfad.ungueltig`** → 409 Einrichtung → 403 Herkunft → 401/403 Anmeldung → Rest. Begründung: die Prüfung kennt nur die Anforderungszeile; kein Zustand, kein Geheimnis, daher kein Orakel, wo sie steht. Vor `Einrichtungssperre`, damit kein Dot-Aufruf einen Zustandsunterschied (409 vor Einrichtung, 400 danach) zeigt.

### 2. Was geprüft wird

- Eingabe: `IHttpRequestFeature.RawTarget`; Abfrage und Fragment ab dem ersten `?` bleiben außen (Kestrel trennt ebenso). Die Zerlegung bei `/` ergibt Segmente; leere Segmente und das Schema/Host einer absoluten Form (`http:`, ``, `host`) sind gewöhnliche Segmente ohne Treffer.
- **Dekodierung je Segment einmalig, von links nach rechts**: ein `%` mit zwei Hexziffern wird zu seinem Zeichen, jedes andere `%` bleibt Zeichen (so macht es Kestrel; `%2%65%2e` ergibt `%2e.`, kein Dot-Segment). Ein zweites Dekodieren gibt es nicht: `%252e%252e` ist kein Treffer.
- **Treffer**: das dekodierte Segment ist genau `.` oder `..`. Das sind alle Formen, die Kestrel auflöst: `.`, `..`, `%2e`, `%2E`, `%2e%2e`, `%2E%2E`, `.%2e`, `%2e.`, `.%2E`, `%2E.`, jede Mischung, an jeder Stelle, auch letztes Segment, auch vor `?`.
- **Kein Treffer, Bestand unverändert** (ausdrückliche Liste, Ziel 3): leere Segmente und `//`; Rückwärtsschrägstrich roh oder `%5c` (Kestrel und Routing trennen daran nicht; Ids mit `\` weisen die Handler nach Form ab, Matrix A4); `;` (`..;` bleibt ein Segment), `%2F`/`%2f` im Wert (bleibt kodiert), Punkte als Teil eines längeren Segments (`...`, `.a`, `a..`, `a.b`), `%00` (weist Kestrel selbst ab), `#` (Kestrel behält es im Pfad). Begründung je Zeile: kein Auflösen durch Kestrel, kein Elternweg; ein Überblocken würde gültige Slugs und Kürzel mit Punkt treffen.

### 3. Status, Code, Körper

- **400**, Körper `{fehler: "pfad.ungueltig"}` über `Abweisung.Merke` (ADR-0073: ein Erzeugungsort, Statusliste unverändert), `Content-Type` JSON, `Cache-Control: no-store` (setzt die vorgelagerte Kopfzeilen-Middleware nach dem normalisierten Pfad; bei Dot-Zielen außerhalb `/api` fehlt der Kopf — unschädlich, nichts Geheimes im Körper).
- Das Protokoll trägt die eine Zeile `anfrage.abgewiesen` mit Grund `pfad.ungueltig` (A00037). In der Zeile steht **nicht** der normalisierte Pfad als Weg (er nennt das Elternobjekt und täuscht); `pfad_laenge` ist die Länge des Rohziels. Ein Wert des Rohziels gelangt nie in eine Zeile (Fremdtext).
- Der Fehlercode steht **nicht** am einzelnen Weg in `.Fehler(400, …)`: er ist eine Eigenschaft des Hosts vor dem Routing, wie `herkunft.unzulaessig`; [A00063](../Architektur/A00063-beschreibungspruefung.md) führt ihn in der Liste der Randcodes, nicht je Weg.

### 4. Geltungsbereich: jedes Rohziel, nicht nur `/api`

Die Sperre gilt für **jedes** Ziel. Gründe: (a) `Request.Path` und Rohziel können verschieden anfangen: `/x/%2e%2e/api/boards/e` liegt für Einrichtungssperre und Routing unter `/api`, ein Präfix-Test auf dem Rohziel ließe es durch; (b) die Oberfläche und statische Dateien haben keinen Anwendungsfall mit Dot-Segmenten (Browser und alle üblichen Clients lösen `.`/`..` vor dem Senden selbst auf), also kein Überblocken; (c) ein Unterschied nach Präfix wäre ein Orakel über die Form des Ziels. Folge für [ADR-0073](0073-einheitliche-fehlerform-ein-koerper-fehler-ein-erzeugungsort-keine-framework-bindung-an-wegen-ein-allquantor-test-ueber-alle-wege.md) Abschnitt 5: außerhalb `/api` bleibt 404 ohne Körper, **mit einer Ausnahme**: ein Dot-Ziel bekommt auch dort 400 `{fehler}`.

### 5. Durchsetzung

- **Allquantor-Test** `Punktsegmentsperre` (Akzeptanz, neben [A00121](../Architektur/A00121-fehlerformpruefung.md), gleiche Wegemenge: Zeilen `api.endpunkt` ohne Fangweg): Menge W = jeder Weg × jede Segmentposition (jedes `{…}` ersetzt; je Weg ein angehängtes Segment; ein vorangestelltes `/x/…/api/…`-Ziel) × Formenmenge F (siehe Matrix unten) × Methoden `GET POST PUT PATCH DELETE`. Je Anfrage: Status 400, `fehler` = `pfad.ungueltig`, **Zustand vor = nach** (Boards, Spalten, Aufgaben, Rechte, Keys über die API gelesen). Anmeldung gültig, ungültig, fehlend, falsche Herkunft: dieselbe Antwort (Ziel 2).
- **Gegenprobe** (Ziel 3): die Liste „kein Treffer“ aus Abschnitt 2 gegen drei Wege; Antwort byte-gleich zum Stand vor der Änderung (aus der Rohprobe festgehalten).
- **Rohprobe** auf einem Socket mit denselben Formen (Beleg, dass der echte Server die Formen so auflöst wie in „Erprobt“; wird der Befund anders, Test rot mit Hinweis auf diese ADR).
- **Mutanten**: (M1) Sperre nicht eingehängt; (M2) nur `..`, nicht `.`; (M3) nur `%2e` klein; (M4) Prüfung auf `Request.Path`; (M5) kein gemischtes `.%2E`; (M6) Sperre nach `Einrichtungssperre`; (M7) Präfix `/api` auf dem Rohziel; (M8) zweites Dekodieren (`%252e%252e` abgewiesen); (M9) Abfrage mitgeprüft (`?x=..` abgewiesen); (M10) ein Handler prüft selbst und die Sperre fehlt. Jeder rot.
- Architekturregel „Reihenfolge der Sperre“ (Quelltext, wie R12; Nummer: nächste freie R-Nummer der Architekturtests): `Punktsegmentsperre.Setze` wird in `Webanwendung.BindeEndpunkteAn` vor `UseRouting` aufgerufen; Mutant: Aufruf nach `UseRouting` → rot.

### 6. Angriffsmatrix (klein, für den security-reviewer vor dem Bau)

| Nr | Angriff | Form | Erwartet | Gewicht |
|---|---|---|---|---|
| P1 | Kind → Eltern, Methode `DELETE` | `…/spalten/%2e%2e`, `…/rechte/%2E%2E`, `…/zustaendige/..` | 400 `pfad.ungueltig`, Board/Rechte/Aufgabe unverändert | Muss |
| P2 | Kodierungen und Mischung | `%2e`, `%2E`, `.%2e`, `%2e.`, `%2E%2e`, an Anfang, Mitte, Ende | wie P1 | Muss |
| P3 | Vorgelagerter Ausstieg | `/x/%2e%2e/api/boards/e`, `/%2e%2e/%2e%2e/api/x`, `/api/a/../../x` | wie P1, auch ohne `/api` im Rohziel | Muss |
| P4 | Orakel | P1 ohne Anmeldung / mit Key / falschem Origin / vor Einrichtung | byte-gleich zu P1 mit Anmeldung | Muss |
| P5 | Überblocken | `...`, `.a`, `a..`, `..;`, `%2e%2e%2e`, `%252e%252e`, `%2e%2e%2f`, `%5c..%5c`, `//`, `%2%65%2e` | Antwort wie vor der Änderung | Muss |
| P6 | Abfrage und Fragment | `…/x?y=..`, `…/x?%2e%2e`, `…/x#..` | kein Treffer | Sollte |
| P7 | HTTP/2 | gleiche Formen über `h2` | wie P1 | Sollte (Vermutung, gleicher Parser; Treiber spricht HTTP/1.1) |

## Konsequenzen

### Testbarkeit und Betrieb

- **Erster Test** (Einheit, ohne Provider): `Punktsegmentsperre.Pruefe(rohziel)` als reine Funktion (Zeichenkette → `bool`) gegen eine Tabelle: je Zeile aus Abschnitt 2 Treffer und Nichttreffer; ein Zeichen Unterschied (`..` gegen `...`) ist ein Fall. Danach die Akzeptanz mit einem Weg × einer Form.
- Start: nichts zu konfigurieren, kein neuer Zustand; Gesundheit unberührt. Fehlerpfad: Treffer → 400 und eine Zeile; keine Ausnahme möglich (reine Funktion auf der Zeichenkette, Länge durch Kestrels Grenzen der Anforderungszeile beschränkt).
- Last: lineare Zerlegung des Rohziels je Anfrage, höchstens die Länge der Anforderungszeile (Kestrel: 8 KiB Standard); kein messbarer Aufwand.

### Pre-Mortem

| Es ist ein Monat später, gescheitert, weil … | Früh-Indikator | Gegenmaßnahme im Entwurf |
|---|---|---|
| ein Kestrel-Update eine weitere Form auflöst (z. B. Unicode-Punkt) | Rohprobe rot | Rohprobe prüft die Formen am echten Host; Regel bleibt „mindestens Kestrels Auflösung“ |
| ein neues Middleware-Glied vor der Sperre eingehängt wird und den Pfad liest | Reihenfolgeregel rot, Mutant M6 | Architekturregel auf die Reihenfolge |
| jemand die Prüfung auf `Request.Path` „vereinfacht“ | M4 rot | Mutant im Test, Kommentar in der Sperre nennt das Warum |
| ein Client sendet `./` und bricht | Beschwerde, 400 `pfad.ungueltig` im Protokoll | Code nennt die Ursache; Browser und Standardclients normalisieren vorher |
| die Sperre wird als Ersatz für Handler-Prüfung verstanden | Review | Sie schützt nur vor der Verwechslung des Wegs; die Form der Id bleibt Sache des Handlers (Matrix A4) |

### Folgeaufgaben (Planungsstoff, keine Arbeitsliste des architekt)

- [ ] `Punktsegmentsperre` (reine Funktion + Middleware) und Einhängen in `Webanwendung`; Randcode in der Beschreibungsprüfung führen
- [ ] Allquantor-Test, Gegenprobe, Rohprobe, Mutanten, Architekturregel
- [ ] Bestehende Tests mit Dot-Segmenten auf die neue Antwort ziehen: `RechteApiTests` (405 → 400), `NummernkreiseApiTests` (`/api/%2e/…`), `ThemaAusweisApiTests`, `BenutzerAuflistenApiTests`, `SuperadminFestlegenTests`, `AblageordnerFestlegenTests`, `KommentareUeberDieApiTests`, `HerkunftAendernTests`, die Pfadproben in `HerkunftImBrowserTests` und `AnwendungskuerzelBrowserTests` — jede prüfen und dort, wo das Kriterium „kein anderes Objekt“ lautet, die Erwartung auf 400 `pfad.ungueltig` schärfen, nicht lockern
- [ ] Matrix-Zeile A4 der Karte #34 (`Angriffsmatrix-I0034`): `%2e%2e` und `..` nennen jetzt 400 `pfad.ungueltig` — Pflege durch den security-reviewer

## Fragen an den product-owner

Keine. Die Entscheidung berührt keine Oberfläche und kein Fachverhalten; das Verhalten für Dot-Ziele außerhalb `/api` (400 mit Körper statt 404 ohne) ist eine technische Folge von Abschnitt 4.

## Erprobt

Rohprobe gegen einen leeren Kestrel-Host, Ziele bestätigt als `RawTarget` → `Path`:

| Rohziel (Ausschnitt nach `/api/boards/e/spalten/`) | Pfad für die Anwendung |
|---|---|
| `%2e%2e`, `%2E%2E`, `.%2e`, `%2e.`, `..` | `/api/boards/e/` — Eltern (Segment und `spalten/` entfallen) |
| `.`, `%2e` | `/api/boards/e/spalten/` |
| `%2E%2e/` | `/api/boards/e/` |
| `%2e%2e/../..` | `/api/` |
| `%2e%2e?x=1` | `/api/boards/e/`, Abfrage `?x=1` |
| `%2e%2e;x`, `..;/x`, `...`, `%2e%2e%2e` | unverändert (`..;x`, `..;/x`, `...`) |
| `%2e%2e%2f`, `%2fx`, `a%2f%2e%2e%2fb` | `%2f` bleibt kodiert, Segment `..%2f` ist kein Dot |
| `%252e%252e` | `%2e%2e` (einmal dekodiert, nicht aufgelöst) |
| `%2%65%2e` | `%2e.` (kein Dot-Segment) |
| `%5c..%5c`, `..%5c`, `\..\x` | `\..\`, `..\`, unverändert — kein Auflösen |
| `%2e%2e%20`, `%20..` | `.. ` und ` ..`, kein Dot |
| `%2e%2e%0a` | `..` + Zeilenende, kein Dot |
| `..#f` | unverändert (`#` bleibt im Pfad) |
| `%2e%2e%00` | 400 von Kestrel, leerer Körper |
| `//`, `e//spalten` | unverändert |
| absolute Form mit fremdem Host | 400 von Kestrel |
| `/..`, `/%2e%2e/%2e%2e/api/x` | `/`, `/api/x` — Aufstieg über die Wurzel wird stumm abgeschnitten |
| `/api/./boards` | `/api/boards` |

Nicht geprobt: HTTP/2 (P7), die Anwendung selbst (kein Bau im Projekt), Wirkung auf die Oberfläche (Browser lösen `.`/`..` vor dem Senden auf; belegt durch Wissen, nicht durch Probe).
