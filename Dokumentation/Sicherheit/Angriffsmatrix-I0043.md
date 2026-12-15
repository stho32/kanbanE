# Angriffsmatrix I0043 — Spaltenwechsel eines Boards lesen (`GET /api/boards/{slug}/spaltenwechsel`)

**Karte**: #43 · **Grundlage**: ADR-0111, A00167, A00144 (Sichtbarkeit der Lesewege, Ausnahme 9), R00157 (B1627–B1636), ADR-0089/0090/0091/0097, Vorbild `Angriffsmatrix-I0035.md` · **Kandidaten**: Planer (43-planer-1), Architekt (43-architekt-1)
**Stand**: `karte/43` @ `d2ea6bdb` (= `main` @ 77e730e6 plus Planung, vor dem Bau) · **Verfasst**: security-reviewer, Lauf 43-security-reviewer-1, 2026-12-15
**Zweck**: Abnahme für den Bau; jede **Muss**-Zeile ist ein Test, den der entwickler zuerst baut (einmal rot gesehen). „je Variante“ = eine Tabelle, **ein** Testfall. **Sollte** hält nichts auf (eine Zeile im Bericht, keine Karte, wird aber als Kriterium von R00157 ohnehin gebaut, wo „Kriterium“ steht). Muss nur: Zugriffsgrenze umgangen, Geheimnis offen, Eingabe richtet Schaden an, Datenverlust/falscher Stand.

## Schutzziel

1. **Nur Sichtbares**: ein Board, das der Aufrufer nicht sieht (unbekannt, unsichtbar, archiviert, gelöscht), antwortet Byte für Byte wie ein Board, das es nicht gibt (404 `board.nicht-gefunden`); für ein sichtbares Board ist die Antwort mit und ohne Wechsel auf unsichtbaren Boards byte-gleich bis auf genau `nr`, `weiter`, `nach` (Ausnahme 9).
2. **Kein Orakel**: kein Filterwert, kein Cursor, keine Eingabeform unterscheidet „gibt es nicht“ von „sehe ich nicht“.
3. **Aufgabe nur mit Kennung**, wenn der Aufrufer sie heute nicht sieht (`Aufgabensichtbarkeit`, einmal, ohne zweite Regel).
4. **Nie Anmeldename, nie Benutzer-Id** (auch `PersonId`, `BoardId`); `person`/`ueber` nur `{kuerzel, name}`.
5. **Der Cursor trägt nichts Fremdes** und schaltet nichts frei; jede Seite wird neu gegen die Sichtbarkeit gelesen; Rechteentzug wirkt beim nächsten Aufruf.
6. **Nur Parameter, nie SQL aus Eingabetext**; Filterwerte nie im Protokoll.

## Akteure, Linien, Marke

| Kürzel | Wer |
|---|---|
| A0 | ohne Ausweis |
| SA | Superadmin (Sitzung) |
| AD | Administrator von „Entwicklung“ (E), ohne Recht auf „Personal“ (P) |
| BE / EI | Bearbeiter / Eingeladener von E |
| KE | angemeldet, ohne jedes Boardrecht |
| FR | Benutzer mit Recht nur auf P (zweiter „Mandant“; sieht E nicht) |
| K(x) | Key des Benutzers x (Rechte des Eigentümers, ADR-0064); K(x)+Wer = Key mit `X-KanbanE-Wer: <agent>` |
| PW | Benutzer mit gesetzter Passwortpflicht |

**Fixture „Welt“** (jedes Textfeld mit Marke `MARKE-<n>-…`, ≥ 12 Zeichen, URL-sicher; Anmeldenamen tragen die eigene Marke `ANMELDE-…`; Benutzer-Id, Personen-Id und Board-Id **verschieden** gewählt, damit ein Id-Leck an der Zahl erkennbar ist):
- Boards: **E** Entwicklung (Spalten E1–E3, eine davon entfernt `E-alt`), **P** Personal (P1–P3), **AR** archiviert, **GL** gelöscht, **gibt-es-nicht**.
- Menschen mit Benutzer: `ei`, `ad`, `fr`, `ke`, `bz`; Agent `ag` (arbeitet über den Key von `bz`); eine stillgelegte Person `still` mit Wechseln; ein Wechsel mit `PersonId NULL` (Zeile vor I0062, per SQL-Einfügen in der Wegwerf-Datenbank; der Trigger sperrt nur UPDATE/DELETE).
- Aufgaben: `a1` auf E mit vier Wechseln (Zugang `von: null`, dann E1→E2 durch `ag` über `bz`, E2→E3, E3→`E-alt`), `a3` zog von E weg und liegt **nur** auf P (Platz per SQL umhängen; Wechsel auf E bleiben), `aEP` auf E **und** P, `aAR` nur auf AR, `aGL` nur auf GL, `aV` verwaist (kein Platz), `a2` nur P. Je Aufgabe Wechsel auf E; auf P und AR **eigene** Wechsel mit Marke; ein Nachtrag mit Zeitpunkt vor allen anderen; Gruppen mit gleichem Zeitpunkt (120 Zeilen, dazu 20 000).
- Zeitpunkte mit Versatz `+01:00` und `+02:00` gemischt, 7 Nachkommastellen.

**Linien**: **L1** Interactor/Repository gegen echte Test-Datenbank (Äquivalenz, Zähler, Differenz). **L2** das echte Programm über den Einstieg mit **rohen** Anfragen (unkodierte Bytes, doppelte Namen/Köpfe, Rohsocket, HTTPS). **L3** Proxy/Webserver: keiner im Projekt, nicht abgedeckt.
**Referenzantwort** = Antwort derselben Anfrage in einer Welt **ohne** die verborgenen Wechsel/Boards/Aufgaben bzw. auf den Wert „gibt es nirgends“. „Byte-gleich“ = Status, Körper, Köpfe außer `Date` und Anfragekennung, Länge.
**Markerscan**: Marke in Antwortkörper **und** -köpfen **und** (Zeile G1) Protokolldatei **und** Konsole; **Positivkontrolle**: die Marke wird gefunden, wenn der Test sie gezielt in einen sichtbaren Titel schreibt.

**„heute“**: geprobt gegen eine echte Instanz (eigener Build von `karte/43` @ d2ea6bdb, Wegwerf-Datenbank, freier Port, HTTPS, alle Konten und Keys der Probe). **F** = der Weg fehlt: **401** `anmeldung.erforderlich` ohne Ausweis, mit Ausweis der Fangweg **404 `weg.unbekannt`** für **alle** Methoden und jedes Board (rot, geprobt für EI, `personal`, `gibt-es-nicht`, `?lmit=1`). „Muster trägt“ = am Bestandsweg `GET /api/boards/{slug}/termine`, `…/spalten/{id}/karten` bzw. `GET /api/aufgaben` mit demselben Verhalten geprobt (Beleg in der Zelle).

## Kontrollpaar (zuerst grün — beweist, dass die Proben nicht alles abweisen)

| # | Variante | Akteur | Aufruf | danach (L1 + L2) | heute |
|---|---|---|---|---|---|
| K1 | Lesen sichtbar | EI | `GET /api/boards/entwicklung/spaltenwechsel` | 200, die vier Wechsel von `a1` + Wechsel der anderen Aufgaben von E in Folge `(Zeitpunkt, Nr)`, der erste mit `von: null`; `Cache-Control: no-store` | F (404 `weg.unbekannt`) rot |
| K2 | Key liest wie Eigentümer | K(bz) und K(bz)+Wer `ag` | K1 mit `Authorization: Bearer …` | 200, dieselbe Menge wie bz mit Sitzung (Rechte beim Eigentümer, `Wer` ändert sie nicht) | F; Muster trägt (K(bz)+Wer `ag` → 200 an `termine`) |
| K3 | Superadmin | SA | K1 | 200; sieht auch P | F |
| K4 | Administrator | AD | K1 | 200 (Mindeststufe `eingeladen`; keine Zeilen mehr als EI, kein `recht.*`) | F |
| K5 | Zweiter Mandant | FR | `…/boards/personal/spaltenwechsel` | 200 mit den Wechseln von P | F |

## A — Zugang und Methoden

| # | Variante | Akteur | Anfrage | danach | Muss/Sollte | heute |
|---|---|---|---|---|---|---|
| A1 | Kein/kaputter Ausweis | A0 | gültiger und formfehlerhafter Aufruf: kein Kopf · leer · `Bearer` ohne Wert · erfundener/widerrufener/gelöschter Key · `Basic` · doppelter `Authorization` · abgelaufene/gefälschte Sitzung | je 401 `anmeldung.erforderlich`, byte-gleich der Referenz `GET /api/boards/entwicklung/termine`; Anmeldepflicht **vor** Routing, Form und Board | Muss | 401 trägt (geprobt: kein Ausweis, erfundener Key, Basic) |
| A2 | Passwortpflicht | PW (Sitzung **und** Key) | gültig und mit Formfehler | 403 `passwort.wechsel-erforderlich`, byte-gleich über alle Varianten | Muss | Muster trägt (geprobt an `termine`, Sitzung und Key) |
| A3 | Methoden | EI, K(EI) | `HEAD`, `OPTIONS`, `POST`, `PUT`, `PATCH`, `DELETE`; `X-HTTP-Method-Override: DELETE` am GET | alle 405 `methode.nicht-erlaubt`, `Allow: GET` (HEAD: leerer Körper); **gleiche** Antwort für sichtbares, unsichtbares und unbekanntes Board (Methodenprüfung am Weg, nicht am Board); Override wirkt nicht (200 wie K1) | Muss (kein Schreibweg, kein Orakel über die Methode) | F (404 für alle Methoden, rot); Muster trägt (`karten`: 405 `Allow: GET`, gleich für `gibt-es-nicht`; Override wirkt nicht) |
| A4 | `X-KanbanE-Wer` am Key | K(bz) | `Wer: ag` (aktiver Agent) · `Wer: bz` (eigene Person) · `Wer: ei` (anderer Mensch) · unbekannt · stillgelegt · doppelt · groß geschrieben | `ag`/`bz`: 200 wie K2; `ei`: 403 `wer.keine-vertretung`, übrige `wer.*` wie Bestand, **vor** Board und Form; Sichtbarkeit unverändert die des Eigentümers (K(KE)+Wer `ag` auf E: 404) | Muss (Rechteerweiterung über Wer) | F; Muster trägt (`wer`-Fälle Bestand) |
| A5 | Herkunft, Körper, Köpfe | EI | `Origin` fremd, `Sec-Fetch-Site: cross-site`, GET mit Körper `{"board":"personal"}`, `X-Original-URL`, `X-Forwarded-For` | Antwort = K1; Körper und Köpfe wirken nie als Filter oder Board | Sollte | Muster trägt (`karten`: 200, Körper ungelesen) |

## B — Board, Rechte, Mandant (Schutzziel 1)

Rangfolge der Abweisungen: **401 → 403 (Passwortpflicht, Wer) → 400 Form aller Parameter → 400 `nach` → 400 `limit` → 404 Board**; die Form hängt **nur am Wert**, nie an Recht oder Sichtbarkeit.

| # | Variante | Akteur | Anfrage | danach | Muss/Sollte | heute |
|---|---|---|---|---|---|---|
| B1 | **Vier Fälle, eine Antwort** | EI (und KE, FR) | `…/boards/<slug>/spaltenwechsel` mit `personal` (unsichtbar, existiert) · `gibt-es-nicht` · `archivboard` (AR) · `loeschboard` (GL) | alle **404 `board.nicht-gefunden`, byte-gleich** (33 Byte, Köpfe, `Cache-Control: no-store`); auch für SA bei AR und GL; auch K(x) | Muss | F; Muster trägt (`termine`: alle vier byte-gleich geprobt, SA auf AR/GL ebenso 404) |
| B2 | Schreibweise und Kodierung des Slugs | EI | `PERSONAL` · `%70ersonal` · `personal%20` · `ENTWICKLUNG` · `%65ntwicklung` · `entwicklung%2Fspaltenwechsel` · `entwicklung/spaltenwechsel/` · `//entwicklung//` · Segment `.`/`..`/`%2e%2e` · 41 Zeichen · Marke | `PERSONAL`, `personal%20`, 41 Zeichen, Marke: 404 wie B1 (ordinal, kein Groß/Klein-Zugang zum Board eines anderen); `%70ersonal` ≡ `personal` (404 für EI); `%65ntwicklung` ≡ `entwicklung` (200); `ENTWICKLUNG`: 404 (ordinal, wie Bestand); Endschrägstrich: 200 wie Bestand; Punktsegmente 400 `pfad.ungueltig`; nie 500, nie 200 für ein anderes Board | Muss | F; Muster trägt (`termine`: genau diese Antworten geprobt) |
| B3 | **Rechte-Matrix** (je Zelle ein Aufruf, L1 und L2) | SA · AD · BE · EI · KE · FR · K(x) | Weg für E und Weg für P | SA: E 200, P 200 · AD/BE/EI: E 200, P **404** · KE: E 404, P 404 · FR: E **404**, P 200 · K(x) wie x · K(KE): beide 404 (nie 403, nie leere Seite) | Muss | F |
| B4 | **Differenztest** (Schutzziel 1) | EI, KE, FR | Welt mit und ohne jede der Fälle einzeln: Wechsel auf P · Wechsel auf AR/GL · Wechsel der `aEP` auf P · `a3` weggezogen · eine ganze Aufgabe auf P · weitere Boards | Antwort für E **byte-gleich** bis auf genau `nr`, `weiter`, `nach` (Ausnahme 9); an jeder Seitenkante (verborgene Wechsel vor, in, nach der Seite, bei `limit` 1/50/200); Gegenprobe: dieselbe Abweichung in einem anderen Feld (`zeitpunkt`, `aufgabe`, `person`, Elementzahl) macht den Test rot | Muss | — |
| B5 | **Rechteentzug mitten im Lauf** | EI | Seite 1 holen, dann Recht auf E entziehen (auch: Key löschen, Benutzer sperren, Board archivieren, Board löschen), Seite 2 mit `weiter` von Seite 1 | 404 `board.nicht-gefunden` (nie leere 200, nie ein Wechsel), bei gelöschtem Key/gesperrtem Benutzer 401; `Cache-Control: no-store` an 200 und an jedem Fehler; Gegenprobe: Recht **hinzu** wirkt beim nächsten Aufruf | Muss | F; Muster trägt (`termine`/`karten`: 404 sofort nach Entzug, 200 sofort nach Zurückgeben, geprobt) |
| B6 | Superadmin-Durchgriff | SA | Weg für E, P, AR, GL, `gibt-es-nicht`; Wächter ADR-0091 | E, P 200; AR, GL, unbekannt 404 (A00098: auch der Superadmin); nur lesend; **kein** neuer Durchgriffsort außer dieser Zeile (`LesewegeDesSuperadminTests` nimmt den Weg auf, +1 in der Liste) | Muss | F; Muster trägt (`termine`: SA auf AR/GL 404) |
| B7 | Zwei Mandanten, alle IDs der Gegenseite | FR gegen EI | E-Werte (`aufgabe` von `a1`, `nachSpalte` E1) auf `…/personal/…` und umgekehrt; `nach` aus der Seite des anderen | wie D1/D2/E2: nie ein Treffer des anderen Boards, nie ein Fehler, der die Herkunft verrät | Muss | F |

## C — Aufgabe, Titel und Nummer (Schutzziel 3)

| # | Variante | Akteur | Anfrage | danach | Muss/Sollte | heute |
|---|---|---|---|---|---|---|
| C1 | **Aufgabe hat das Board verlassen** | EI, BE, AD | E-Wechsel von `a3` (liegt nur auf P) | `aufgabe` hat **genau den Schlüssel `id`** (kein `nummer`, kein `titel`, auch nicht `null`); Differenz zu einer sichtbaren Aufgabe ist nur diese Feldmenge; für FR (sieht P): auf **E** dieselbe Antwort (FR sieht E nicht → 404) | Muss | F; Muster trägt (`GET /api/aufgaben/<a3>` für EI: 404) |
| C2 | Alle „heute nicht sichtbar“-Fälle | EI, AD, SA | `a3` (nur P) · `aAR` (nur AR) · `aGL` (nur GL) · `aV` (verwaist) mit Wechsel auf E; `aEP` (auf E und P) | EI/AD: `a3`, `aAR`, `aGL`, `aV` nur `id`; `aEP` mit `nummer` + `titel`; **SA**: `aV` mit Nummer und Titel (Superadmin sieht Verwaiste), `aAR`/`aGL` nur `id` (A00098); Gleichheit mit `GET /api/aufgaben/<guid>`: wo dieser 404 antwortet, nur `id` (eine Regel) | Muss | F; Muster trägt (`GET /api/aufgaben/<a3>`: 404 für EI) |
| C3 | Form von `nummer` | EI | `aEP` auf E, deren Nummer im Kreis von P steht | `nummer` hat **genau** die Form der Karte der Boardsicht (`art`, `kreis`, `nummer`, `anzeige`); nie mehr Felder als dort; **Bestand**: der Kreis einer gemeinsamen Aufgabe nennt den Slug des anderen Boards (`personal#1`) — siehe Entscheidung 2, nicht dieses Paket | Sollte | Bestand (`GET /api/aufgaben/<aEP>` und `karten` für EI zeigen `kreis: personal`, geprobt) |
| C4 | Markerscan der Aufgabentexte | EI, KE | Marken in Titel, Beschreibung, Labels, Kommentaren, Teilaufgaben, Boardtitel und Spaltennamen von P/AR; `aEP` mit Marke in jedem Feld | Antwort, Köpfe, Protokoll enthalten keine Marke von P/AR/`a3`/`aV` (nur die der sichtbaren Titel); **kein** Feld außer `nummer`/`titel` kommt aus der Aufgabe (keine Beschreibung, keine Labels, kein Board) | Muss | — |
| C5 | Spaltennamen nur des Boards | EI | Zeile, deren `NachSpalteId` auf eine Spalte von P zeigt (Fixture per SQL, **nicht** erreichbar über die API, Datenfehler) · entfernte Spalte `E-alt` | der Name der P-Spalte steht **nie** in der Antwort (Auflösung mit `BoardId`); `E-alt`: `{id, name, entfernt: true}` mit Namen | Sollte (latent) / Muss für `E-alt` | — |
| C6 | Fremdtext | EI | Titel/Spalten-/Personenname mit `<script>`, `"`, `\`, `\u0000`, Steuerzeichen, `</script>`, Emoji | JSON-Zeichenketten, `Content-Type: application/json; charset=utf-8`, `X-Content-Type-Options: nosniff`, kein Markup | Sollte | Muster trägt (Bestandswege) |

## D — Filter als Orakel (Schutzziel 2)

Kernregel: **Antwort(Filter mit verborgenem Wert) = Antwort(Filter mit Wert, den es nirgends gibt)** = `200 {"wechsel":[],"weiter":null}`, je Akteur ohne Recht.

| # | Variante | Akteur | Anfrage `…/entwicklung/spaltenwechsel?…` | danach | Muss/Sollte | heute |
|---|---|---|---|---|---|---|
| D1 | `aufgabe` | EI, AD, FR(P-Seite) | GUID von `a2` (nur P) · `a3` (weggezogen: **Treffer mit nur `id`**, E-Wechsel) · `aAR` · `aGL` · `aV` · eine GUID, die es nirgends gibt · GUID in Großschreibung/ohne Bindestriche/mit Klammern/37 Zeichen/leer/doppelt | verborgen oder nirgends: **200 leere Seite, byte-gleich**; `a3`/`aV`: die E-Wechsel mit nur `id`; formfremde GUID: 400 `lesen.filter-ungueltig` (nie 404, nie 500); Kontrolle `a1`: genau ihre vier Wechsel | Muss | F |
| D2 | **`nachSpalte` als Orakel** | EI, FR, BE | Id einer Spalte von P · einer Spalte von AR/GL · Id, die es nirgends gibt (999) · Spalte eines **anderen sichtbaren** Boards (FR: Spalte von E auf `…/personal`) · `E-alt` (entfernt, eigenes Board) · `0`, `-1`, `01`, `+1`, `1.0`, ` 1`, `0x1`, Vollbreite, `2147483648`, Überlauf, 300 Ziffern, leer | die ersten vier: **200 leere Seite, byte-gleich**; `E-alt`: Treffer mit `entfernt: true`; Formfehler (alles ab `0`): 400 `lesen.filter-ungueltig` (Form vor Board, Ziffernspanne ab 1 ohne führende Null); **Kontrast zum Bestand**: `GET /api/aufgaben?board=entwicklung&spalte=<P-Spalte>` antwortet dort 404 `spalte.nicht-gefunden` — **nicht übernehmen** (Entscheidung 1) | Muss | F; Bestand `GET /api/aufgaben` 404 geprobt |
| D3 | Zeitfilter `ab`/`bis` | EI | `ab=2026-12-02T00:00:00+01:00`, `bis=…` (Treffer) · ohne Versatz (`2026-12-01T08:00`, nur Datum, `…T08:00:00`) · `+0100`, `+01`, `z` klein, Leerraum, Unix-Zahl, Kultur (`12/1/2026`, `1 Dec 2026`), > 7 Nachkommastellen, 41 Zeichen, `bis <= ab`, `ab` = `bis` · Ränder `0001-01-01T00:00:00+14:00`, `9999-12-31T23:59:59-14:00`, `23:59:60` | Treffer: genau die Wechsel im Fenster (`ab` einschließlich, `bis` ausschließlich; Versatz irrelevant: `09:00+01:00` = `08:00Z`); alles Formfremde: 400 `lesen.filter-ungueltig`, **nie** die Zone raten, **nie** Kultur; Ränder: nie 500 (UTC-Umrechnung kann überlaufen) | Sollte (Kriterium R00157; „nie 500“ als Sollte, kein Schaden) | F |
| D4 | **SQL-Einschleusung** | EI | je Parameter (`aufgabe`, `ab`, `bis`, `nachSpalte`, `nach`, `limit`) und im Slug: `' OR 1=1 --`, `'; WAITFOR DELAY '0:0:5'--`, `%' OR '%'='`, `]`, `[`, `^`, `\`, `_`, `%` | 400 (Form), nie SQL erreicht; **keine** Verzögerung > 2 s, nie 500, Menge nie größer als ohne Filter; Wächter: Architekturtest „kein `string.Format`/`+`/`$"` mit Eingabetext in SQL“ über die Abfragen unter `Ereignisse/Wechsel` (feste Fragmente je Filter, Werte nur als Parameter) | Muss | F |
| D5 | Kombination | EI | `aufgabe=<a2>&nachSpalte=<E1>` · `aufgabe=<a1>&nachSpalte=<P-Spalte>` · alle vier Filter | Und-Verknüpfung, Ergebnis nie größer als die sichtbare Menge, verborgener Wert + gültiger Wert = leere Seite | Muss | — |
| D6 | Treffer-Schnitt und `weiter` | EI | Filter, deren Treffer nur zum Teil zum Board gehören (`aufgabe=<aEP>`: Wechsel auf E und auf P) | nur die E-Wechsel; `weiter` nur, wenn weitere **E**-Treffer folgen | Muss | — |
| D7 | Namen, Kodierung, Doppelt | EI | `?lmit=5` · `?Aufgabe=…` · `?LIMIT=5` · `?vonSpalte=1` · `?person=…` · `?board=…` · `?q=x` · `?limit[]=5` · `?limit.x=1` · `?limit%00=1` · `?%6cimit=5` · `?limit=5&limit=5` · `?aufgabe=<g>&aufgabe=<g>` · `?limit=` · `?aufgabe=` · `?ab=` · `?nach=` · `?=x` · `?&` · `?` | unbekannte/groß-klein/doppelte/Array/Nullbyte-Namen: 400 `lesen.filter-ungueltig` (auch bei gleichem Wert); `%6cimit=5` wirkt wie `limit`; leerer Wert: 400 (`limit=` → `lesen.limit-ungueltig`, `nach=` → `lesen.cursor-ungueltig`, sonst `lesen.filter-ungueltig`); `?` und `?&`: 200 wie ohne Parameter; **nie** still die ungefilterte Liste, nie 500; Namen **ordinal** dekodiert (nicht `Request.Query`) | Sollte (Kriterium R00157) | F; Muster trägt (`GET /api/aufgaben`: alle Fälle geprobt) |
| D8 | `limit` | EI | `1`, `200` · `0`, `201`, `-1`, `01`, `+5`, ` 5`, `5 `, `1e2`, `0x10`, Vollbreite, `99999999999999999999`, 300 Ziffern, `abc` | `1`/`200`: 200, höchstens `limit` Elemente, `weiter` nach `limit + 1`; Vorgabe 50; alles übrige 400 `lesen.limit-ungueltig` | Sollte (Kriterium) | F; Muster trägt (geprobt `0`, `201`, `01`, `+5`, leer) |
| D9 | **Rangfolge ist kein Orakel** | EI | `…/personal/spaltenwechsel?limit=0` · `…/gibt-es-nicht/…?limit=0` · `…/entwicklung/…?limit=0` · dasselbe mit `?nach=!!!` und `?lmit=1` und `?ab=x` | **dieselbe** 400 für unsichtbares, unbekanntes und sichtbares Board (Form → `nach` → `limit` → Board); gültige Form + unsichtbar = 404 | Muss (sonst unterscheidet 400/404 das Board) | F; Muster trägt (`GET /api/aufgaben?board=personal&limit=0` → 400) |

## E — Cursor (Schutzziel 5)

Cursor = Base64Url über `1.<UTC-Ticks>.<Nr>` der **letzten gelieferten** Zeile, ≤ 64 Zeichen, **nicht signiert**; trägt weder Filter noch Benutzer noch Board.

| # | Variante | Akteur | Anfrage | danach | Muss/Sollte | heute |
|---|---|---|---|---|---|---|
| E1 | Cursor einer verborgenen Zeile | EI | `nach=<Cursor aus Zeitpunkt/Nr eines Wechsels auf P>` (selbst gebaut oder aus der Antwort von FR) | 200: nur E-Wechsel **ab** dieser Stelle; kein Feld von P; Antwort = Welt ohne P bei gleicher Stelle (byte-gleich bis auf Ausnahme 9) | Muss | F |
| E2 | Cursor eines anderen Benutzers/Boards/Filters | KE, EI, FR | Cursor aus der Seite von SA, von FR (`…/personal`), mit anderem Filter auf E; auf P als EI | nur Position: nur Sichtbares des **Aufrufers**; KE/EI auf P: 404 (Board zuerst nach Form); Filter und Benutzer nie aus dem Cursor | Muss | F |
| E3 | Rechtewechsel zwischen zwei Cursorn | EI | Siehe B5 (Seite 1 → Entzug → Seite 2) | 404, kein Wechsel | Muss | F |
| E4 | **Form und Grenzen** | EI | `nach` ∈ leer · kaputtes Base64 · Standard-Base64 (`+`, `/`, `=`) · Leerraum · 64 Zeichen (gültig) · 65 · Nicht-ASCII · `%00` · Version `2` · fehlendes Feld · drei Felder + Rest · führende Null, `+`, `-0` · `Nr` 0/negativ/`long.MaxValue`/Überlauf · Ticks 0/negativ/`DateTime.MaxValue.Ticks`/Überlauf · Zahl mit Text hinten · Cursor einer anderen Art (`1.5` des Aufgaben-/Kartencursors) | falsche Form: 400 `lesen.cursor-ungueltig`; **gültige Form, beliebiger Wert**: 200 (leere oder letzte Seite), nie 500, kein Überlauf (Ticks und `Nr` begrenzen wie `Aufgabencursor`); Cursor wird nie gegen Zeilen geprüft (kein „unbekannte Zeile“-Fehler) | Sollte (Absturz einer Anfrage, kein Schaden) | F; Muster trägt (`karten?nach=`: `!!!`, leer, `1.5`, 20 `x` → 400) |
| E5 | Rücklese-Test (Folge) | Test | Zeitpunkt mit 7 Nachkommastellen und beiden Versätzen durch den Cursor und zurück; Zeile `09:00+01:00` trifft `08:00Z` | gleiche Folge, kein Doppel, keine Lücke | Sollte | — |
| E6 | **Lauf über alle Seiten** | EI | 120 Wechsel und eine Gruppe von 20 000 mit gleichem Zeitpunkt, `limit` 1/50/200, `weiter` folgen; dazu: andere Boards schreiben mitten im Lauf | jede Nummer genau einmal in der Folge; 120 bei `limit=50`: 50+50+20, `weiter` auf der dritten `null`; **`weiter` nur, wenn nach der Seite noch ein E-Wechsel folgt** (nie wegen Zeilen anderer Boards oder verborgener Filtertreffer), Cursor = letzte **gelieferte** Zeile (nie `limit + 1`) | Sollte (Lesefehler, kein Datenverlust) | — |
| E7 | Nachtrag während des Laufs | Test | Nachtrag mit Zeitpunkt vor dem Cursor, mitten im Lauf | **kein** Fehler; der Wechsel fehlt in diesem Lauf, kommt im nächsten (akzeptierte Schwäche ADR-0111, die Vollform der Beschreibung sagt es in einem Satz) | Sollte | — |
| E8 | **Ausnahme 9 genau gebunden** | Test | Differenztest B4 plus: Feldliste aller Lesewege | `nr`, `weiter`, `nach` an **diesem** Weg tragen die globale Ereignisnummer; **kein anderes Feld** dieses Wegs (nicht in `aufgabe`, `von`, `nach`-Objekt, `person`) und **kein anderer Lesweg** trägt `Nr`; der Differenztest nimmt genau diese drei Felder aus, sonst nichts; Gegenprobe (wie Zeile 6 und 8): Abweichung in einem anderen Feld/Weg → rot, Frage neu an den product-owner | Muss (A00144-Bedingung, Mechanismus der Sichtbarkeitsliste) | — |

## F — Personen und Zugangsdaten (Schutzziel 4)

| # | Variante | Akteur | Anfrage | danach | Muss/Sollte | heute |
|---|---|---|---|---|---|---|
| F1 | **Feldmenge festgeschrieben** | EI, K(bz), SA | K1, alle Elemente | Element hat **genau** `nr, aufgabe, von, nach, zeitpunkt, geschriebenAm, nachgetragen, person, ueber`; `person`/`ueber` genau `{kuerzel, name}`; `von`/`nach` genau `{id, name, entfernt}`; `aufgabe` genau `{id[, nummer, titel]}`; **kein** `anmeldename`, `benutzerId`, `personId`, `boardId`, `art`, `mitBenutzer`, `zustand`; Marke `ANMELDE-…` und die Zahl der Benutzer-Id nirgends; neues Feld ⇒ rot | Muss (Geheimnis) | F; Muster trägt (Kommentarweg: `person{kuerzel,name}`, `ueber{kuerzel,name}`, kein Anmeldename, geprobt) |
| F2 | `person` und `ueber` | EI | Wechsel durch: Mensch direkt · Agent `ag` über Key von `bz` · Mensch mit Key ohne `Wer` · Zeile mit `PersonId NULL` · stillgelegte Person | Mensch direkt: `ueber: null` · Agent über Key: `person` `ag`, `ueber` `bz` · Key ohne `Wer`: `person` `bz`, `ueber: null` · `PersonId NULL`: `person` = Person des Benutzers, `ueber: null`, **nie** Anmeldename, nie 500 · stillgelegt: Name steht | Muss (Anmeldename als Rückfall = Geheimnis) | F; Muster trägt (Kommentar: `person` `ag`, `ueber` `bz`) |
| F3 | `ueber` nennt keinen Fremden | BE, EI | `bz` verliert das Recht auf E, `ag` hat Wechsel über `bz`; `bz` hat Recht auf P | `ueber` bleibt `{kuerzel, name}` ohne Rechte, Boards oder `art`; Namen stehen im offenen Personenverzeichnis (Ausnahme 3: `GET /api/personen` für jeden Angemeldeten, geprobt mit KE) — kein neues Wissen; **Entscheidung 4** | Sollte | Bestand (Verzeichnis offen, geprobt) |
| F4 | Kürzel geändert | EI | Kürzel einer Person nach dem Wechsel geändert/Person umbenannt | aktuelles Kürzel und Name (Auflösung beim Lesen, ADR-0049), nie das alte | Sollte | — |

## G — Protokoll, Antwort, Beschreibung, Key-Liste

| # | Variante | Akteur | Anfrage | danach | Muss/Sollte | heute |
|---|---|---|---|---|---|---|
| G1 | **Filterwerte nie im Protokoll** | EI, K(EI) | je Parameter (`aufgabe`, `ab`, `bis`, `nachSpalte`, `nach`, `limit`), unbekannter Name und Wert, Pfad-Slug: Marke `MARKE-LOG-…` | Protokolldatei **und** Konsole (Stufe Debug) enthalten die Marke **nicht** im Wert der Abfrage; eigene Zeile je Aufruf nennt nur `benutzerId`, Zahl der Zeilen, **Namen** der gesetzten Filter, `limit`; `anfrage.abgewiesen` nennt nur den Grund; 500-Pfad: Fehlerart, kein Wert; **Positivkontrolle**: die Marke im Pfad wird gefunden | Muss (Leitplanke 11) | Query: trägt (4 Marker in Query: 0 Treffer in Datei und Konsole, geprobt); Pfad-Slug steht im Protokoll (Entscheidung 3) |
| G2 | Slug im Protokoll | EI | Marke als Slug (`/api/boards/MARKE-SLUG/spaltenwechsel`) | Pfad steht als **Vorlage** (`Pfadfeld`: `/api/boards/{slug}/spaltenwechsel`) wie `bewegen`, `info`, `rechte`; ohne Vorlage steht der Slug im Wortlaut in jeder Zeile (geprobt: 2 Treffer je Marke an `termine`, `karten`, neuem Weg) | Sollte (Entscheidung 3) | Bestand: Slug im Wortlaut; `bewegen`/`info`/`rechte` mit Vorlage |
| G3 | Fehlerform | EI | alle 400/401/403/404/405 | Körper `{"fehler":"<code>"}` aus der Positivliste (`lesen.filter-ungueltig`, `lesen.cursor-ungueltig`, `lesen.limit-ungueltig`, `board.nicht-gefunden`, `anmeldung.erforderlich`, `passwort.wechsel-erforderlich`, `methode.nicht-erlaubt`, `pfad.ungueltig`, `wer.*`), ohne eingesandten Wert, kein Rahmentext, kein 422; `Cache-Control: no-store` auch an Fehlern; 500: ohne Text | Sollte | Muster trägt |
| G4 | Beschreibung | EI, A0 | `GET /api/endpunkte`, `?weg=GET /api/boards/{slug}/spaltenwechsel`, `?format=voll`, `openapi.json` | `wirkung` `board`, `mindeststufe` `eingeladen`, Zugang `auch-key`; Parameternamen **genau** die Positivliste; jeder Fehlercode; keine Fremdwerte; Kurzform ≤ 24 576, Voll ≤ 49 152, Scheibe ≤ 16 384 Byte (gemessen, Grenzen nie anheben); Weg in `FalscheMethode.Keys.cs` | Sollte (Start verweigert ohne `wirkung`: automatisch) | F |
| G5 | Testauswahl als Wächter | Test | `Source/KanbanE.Web/Boards/Spaltenwechsel*.cs` allein geändert | `NurSichtbaresTests`, `FalscheMethodeTests`, `Lesewege-`/`SchreibwegeDesSuperadminTests`, `ApiKeyAnlegenTests`, `BeschreibungspruefungTests` laufen (Muster in `zuordnung.toml`, B1636) | Muss (ohne Wächter schützt der Sichtbarkeitstest nichts) | planer: nur `ApiKeyAnlegenTests` fängt den Endpunkt auf Rang 0 |

## H — Verfügbarkeit (mit Konto; kein Weg ohne Konto)

| # | Variante | Akteur | Anfrage | danach | Muss/Sollte | heute |
|---|---|---|---|---|---|---|
| H1 | **Abfragezahl konstant** | EI | Seite mit `limit` 1, 50, 200, mit 1/50/200 verschiedenen Aufgaben, Spalten, Personen | `Abfragenzaehler` am Lese-Ort: gleiche Zahl (Seite + je Besitzer eine Mengenabfrage: Spaltennamen, Aufgabenköpfe + Sichtbarkeit, Personen); nicht je Zeile (N+1); die 404-Fälle (B1) lesen **nichts** außer der Boardsichtbarkeit | Sollte (Kriterium) | — |
| H2 | **Seltener Filter, Bereichsscan** (gemessen) | EI | Board mit 300 000 Wechseln: `nachSpalte` ohne Treffer · `ab`/`bis` über alles + `nachSpalte` ohne Treffer · `aufgabe` ohne Treffer · `ab` in der Zukunft | Messung der Form `BoardId = @b AND NachSpalteId = @s ORDER BY Zeitpunkt, Nr` (Wegwerf-Tabelle gleicher Form und Indizes, Last ≈ 6): **2 482 Lesevorgänge, ≈ 130 ms CPU** je Aufruf (kein Treffer, durchläuft das ganze Board); `aufgabe` ohne Treffer 3 Lesevorgänge (Index auf `(AufgabeId, Nr)`); `ab` Zukunft 3; erste Seite ohne Filter 756 Lesevorgänge. Ein angemeldeter Leser kann damit ≈ 8 Aufrufe/s einen Kern binden. Kein Index für `nachSpalte` (ADR); Vorschlag: Hinweis in der Vollform, Messung am Programm, kein hartes Zeitkriterium im Gate (Factory `zeitkriterien.md`) | Sollte (Verfügbarkeit mit Konto, begrenzt auf ein Board) | Messung hier |
| H3 | Parallelität | EI | 32 gleichzeitige Seiten `limit=200` | kein 500, kein Verbindungspool-Stau über den Bestand hinaus, Antworten gleich | Sollte | — |
| H4 | Überlange Eingaben | EI | Abfragezeile 8 KB · 5000× `a=1` · 4000 unbekannte Namen · Zeitwert 41 Zeichen · Cursor 65 Zeichen · Slug 5000 Zeichen | 400 (oder Kestrel-Bestandsantwort) vor der Datenbank in kurzer Zeit, nie 500, kein Aufbau von Verbindungen | Sollte | Muster trägt (Bestand `GET /api/aufgaben`: Form vor Datenbank) |

## Mutanten (jede Zeile: Mutant einbauen, Suite muss rot werden — einmal gesehen; danach mit `git checkout` + `touch` zurück und Neubau)

| M | Mutant | rot in |
|---|---|---|
| M1 | Boardsichtbarkeit weglassen/nach dem Lesen der Seite prüfen/archivierte und gelöschte Boards nicht ausschließen/Superadmin auch auf AR, GL | B1, B3, B6 |
| M2 | `aufgabe.nummer`/`titel` für **alle** Aufgaben des Boards lesen (Kopfabfrage ohne `Aufgabensichtbarkeit`) | C1, C2, C4 |
| M3 | Aufgabensichtbarkeit ohne Benutzerbezug (Superadmin-Regel für alle, verwaist für Nicht-SA zeigen) | C2 |
| M4 | `nachSpalte`/`aufgabe` unbekannt oder fremd → 404 (Bestandsform von `spalte=`) oder 400 | D1, D2 |
| M5 | Seitenabfrage ohne `BoardId` (nur Filter) / Spaltennamen ohne `BoardId` | B4, D5, D6, C5 |
| M6 | `weiter` aus der `limit + 1`-Zeile statt der letzten gelieferten, oder aus Zeilen eines anderen Boards | E6 |
| M7 | `person` fällt auf Anmeldenamen zurück/`BenutzerId` serialisiert | F1, F2 |
| M8 | `ueber` immer gesetzt (auch wenn Person gleich) oder aus der Person statt dem Benutzer | F2 |
| M9 | `Request.Query` statt ordinaler Dekodierung (`LIMIT` wirkt, Namen zusammengeführt) | D7 |
| M10 | Filterwert als Text ins SQL | D4 |
| M11 | `DateTimeOffset.Parse` (Kultur, ohne Versatz geraten) statt streng | D3 |
| M12 | Cursor ohne Begrenzung von Ticks und `Nr` (Überlauf → 500) / ohne Längengrenze | E4 |
| M13 | Logzeile mit Filterwert oder Roh-Query | G1 |
| M14 | `Cache-Control: no-store` fehlt (200 oder Fehler) / Rechte zwischen Seiten zwischengespeichert | B5, G3 |
| M15 | Weg ohne `.AuchMitKey()`, ohne Eintrag in der Key-Liste oder mit falscher `wirkung` | K2, A4, G4 |
| M16 | `nr` auch in `aufgabe` oder an einem anderen Lesweg; Differenztest nimmt mehr Felder aus | E8 |
| M17 | Auflösung je Zeile (N+1) | H1 |
| M18 | `X-KanbanE-Wer` ändert die Sichtbarkeit (Rechte des Agenten statt des Eigentümers) | A4 |
| M19 | Form erst **nach** der Boardprüfung (400 nur für sichtbare Boards) | D9 |
| M20 | Testauswahl ohne Muster `Spaltenwechsel*.cs` | G5 |

## Entscheidungen (offen, mit Empfehlung)

1. **`nachSpalte` und `aufgabe` eines anderen Bestands: leere Seite, nicht 404.** ADR-0111 verlangt es; der Bestand an `GET /api/aufgaben` antwortet bei `spalte=` einer fremden Spalte 404 `spalte.nicht-gefunden`, nicht-existent und fremd sind dort gleich. → **Empfehlung**: ADR beibehalten (kein Filter erzeugt ein 404 außer dem des Boards), Zeile D2 bindet byte-gleich über „P-Spalte“, „nirgends“ und „Spalte eines anderen sichtbaren Boards“. Wer 404 baut, gibt keine Information preis, bricht aber Kriterium R00157 (Filter) — Sollte, kein Muss.
2. **Slug des Kreises bei gemeinsamer Aufgabe** (C3, Bestand): `nummer.kreis` einer Aufgabe auf E **und** P nennt den Slug von P (`personal#1`) an `GET /api/aufgaben/<guid>` und `karten`, geprobt. Das ist kein Befund dieses Pakets (der neue Weg zeigt die Karte-Form, nicht mehr). → **Empfehlung**: Anmerkung; die Ausnahmeliste A00144 deckt nur den *globalen* Kreis (Zeile 2), nicht den Kreis eines unsichtbaren Boards; PO entscheidet bei Gelegenheit (Zeile 10 oder Kreis neutralisieren).
3. **Slug im Protokoll** (G2): der ADR nennt „Pfadfeld-Vorlagen damit `aufgabe`, `ab`, `bis` nie im Protokoll stehen“ — Abfragewerte stehen nie im Pfad und nie im Protokoll (geprobt, 0 Treffer); wirksam ist die Vorlage nur für den **Slug**. → **Empfehlung**: eine Zeile in `Pfadfeld.Standard` wie `bewegen`/`info` (`/api/boards/{slug}/spaltenwechsel`), Sollte; ADR-Satz in der Konsequenz berichtigen.
4. **`ueber` ohne Recht des Menschen** (F3): der Key-Eigentümer kann das Recht auf E verloren haben und steht trotzdem als `ueber`. → **Empfehlung**: ja (Namen sind im offenen Personenverzeichnis, Ausnahme 3; die Zeile gehört dem Board, nicht dem Aufrufer); nur `{kuerzel, name}`, nie Rechte oder `art`.
5. **Rechteentzug zwischen zwei Seiten = 404 `board.nicht-gefunden`**, nicht leere Seite: nach ADR-0089 „nicht sichtbar heißt 404“; ein Cursor ist kein Recht. → **Empfehlung**: ja.
6. **Form vor Board** (D9): jede formfalsche Anfrage antwortet 400, auch für unsichtbare Boards — Entscheidung des ADR (X00015), hier nur als Muss-Zeile gebunden, weil die Gegenform (Board zuerst) 400 und 404 zum Orakel macht.

## Nicht abgedeckt

- **L3 Proxy/Webserver**: keiner im Projekt.
- **Board-Ereignisse (`BoardEreignis`, `AufgabeEreignis`, `recht.*`)**: I0258 mit eigener Matrix (Stufe je Art, Folge `Nr`); I0113 Verlauf der Karte.
- **Oberfläche**: I0259; keine Browserprobe in dieser Karte.
- **Schreibweg**: Anlegen, Bewegen, Nachtragen unverändert (kein Körper an diesem Weg); die Zeilen der Tabelle entstehen über `WechselAnhaengen`.
- **Zeitorakel** (Antwortzeit unsichtbar/unbekannt): nur über den Zähler (H1, B1), Zeit nur als Hinweis bei ruhigem Rechner mit Kontrollpaar.
- **Lasttest**: nie nachts; H2/H3 als Messung am Programm auf Ansage.
