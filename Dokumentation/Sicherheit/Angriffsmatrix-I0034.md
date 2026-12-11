# Angriffsmatrix I0034 — Einheitliche Fehlerform (jede Abweisung unter `/api` ist `{fehler}`; Spalte im Pfad als Formfehler; Wächter; Beweis über alle Wege)

**Karte**: #34 · **Anforderung**: [R00112](../../Anforderungen/R00112-einheitliche-fehlerform.md) (US-1–US-4, K1–K14) · **Grundlage**: ADR-0073, A00121 (Allquantor-Test), X00004, ADR-0052; WBS I0034 F0067 B1128–B1130, F0068 B1131–B1133, F0069 B1134–B1139
**Stand**: `karte/34` @ `0b563f47` (vor dem Bau) · **Verfasst**: security-reviewer, Lauf 34-security-reviewer-1, 2026-12-11
**Zweck**: Abnahme für den Bau. Jede **Muss**-Zeile ist ein Test, den der entwickler zuerst baut (einmal rot gesehen); „je Variante“ heißt: die ganze Aufzählung ist **ein** Testfall aus einer Tabelle. **Sollte** hält nichts auf (eine Zeile im Bericht, keine Karte). Muss = Sicherheit/Nutzerschaden oder wörtlich verletztes Kriterium; was nur über künstliche Fehlerinjektion erreichbar ist, ist Sollte.

## Schutzziel

1. **Der Fehlerkörper verrät nichts, was der Aufrufer nicht schon hat**: kein eingesandter Wert (außer den zwei benannten Zusatzfeldern `slug`, `kuerzel`), kein Ausnahmetext oder -art, kein Stapel, kein Pfad der Platte, kein SQL, kein Rahmen-Text von Kestrel — in `Production` **und** bei gesetztem `ASPNETCORE_ENVIRONMENT=Development`.
2. **Kein Existenz- oder Rechte-Orakel durch die neue Formprüfung**: ein Formfehler hängt **nur am Wert**; gleicher Wert, gleiche Antwort (Status, Körper, Köpfe ohne `Date`) für sichtbares, unsichtbares und fehlendes Board, für jeden Akteur mit Ausweis.
3. **Reihenfolge der Abweisungen bleibt, der Formfehler kommt erst nach dem Ausweis**: Herkunft 403 → Einrichtung 409 → Ausweis 401 → Sitzungs-/Passwortpflicht 403 → **Pfadform 400** → Abfragewerte 400 → Sichtbarkeit 404. Ohne Ausweis lernt niemand etwas über Pfadformen; die 401/404 von heute bleiben byte-gleich.
4. **Der Wächter und die Prüfung lassen die Form nicht still brechen** (Mutanten unten): getypter Parameter, fremde Fehlerform, Fangweg ohne Körper, 422, Ausnahmetext.
5. **Das Fehlerprotokoll schreibt keine Eingabewerte** (nur Vorlage, Länge, Art).

## Akteure, Linien, Marke

| Kürzel | Wer |
|---|---|
| A0 | ohne Ausweis |
| MI | `mi` (Sitzung) und **KMI** der Key „factory“ von `mi`: darf „Entwicklung“ bearbeiten, **kein** Recht auf „Personal“ |
| JB | `jb`: kein Recht auf „Entwicklung“ |
| SA | Superadmin (sieht „Personal“) — Kontrolle für „Formfehler hängt nicht am Recht“ |
| PW | Benutzer mit gesetzter Passwortpflicht |

Fixture: eingerichtete Instanz mit Boards „Entwicklung“ (Spalte 1, 2), „Personal“ (nur SA), **kein** Board `gibt-es-nicht`; dazu eine **nicht eingerichtete** Instanz (nur für F, Zeilen mit 409/503).
**L1** Einheit/Integration (Wächter, Invarianten-Prüfer, Spaltennummer, Builder). **L2** das echte Programm über den API-Treiber (**rohe** Anfragen: unkodierte Bytes, doppelte Köpfe, Rohsocket für Kestrel). **L3** Proxy/Webserver: nicht abgedeckt (keiner im Projekt).
**Marke**: eine eindeutige, nie sonst vorkommende Zeichenfolge je Provokation (`MARKE-<n>-…`, ≥ 12 Zeichen, ohne Zeichen, die der Pfad kodiert), die in Pfad, Abfrage, Kopf **und** Körper der Anfrage stehen kann. Suche in Antwortkörper **und** Antwortköpfen **und** (Zeile H) in Protokolldatei **und** Konsole auf Stufe Debug. **Positivkontrolle**: die Marke wird gefunden, wenn der Test sie gezielt in einen Körper schreibt (sonst misst die Suche nichts).
**Referenz** = Antwort auf dieselbe Anfrage mit der gültigen Zahl `1` bzw. auf das Pendant ohne Formfehler.
„heute“ = aus dem Code gelesen (`karte/34` = `main`-Stand plus Planung), **nicht geprobt** (Auftrag: kein Build): `Boardleseendpunkt.cs:41` Muster `/{slug}/spalten/{id:int}/karten`; `Webanwendung.cs:127–151` Reihenfolge `Fehlerprotokoll` → `Einrichtungssperre` → `Herkunftspruefung` → `UseRouting` → `Anmeldepflicht`; `Fangwegendpunkt.cs` (`.AuchMitKey()`, 404 `weg.unbekannt`/405); `Fehlerprotokoll.cs:34–43`; `Pfadfeld.cs:99` (`Kappe(pfad)`).

## Kontrollpaar (zuerst grün — beweist, dass die Formprüfung nicht alles abweist)

| # | Variante | Akteur | Aufruf | danach (L1+L2) | heute |
|---|---|---|---|---|---|
| K1 | gültige Zahl | KMI, MI | `GET /api/boards/entwicklung/spalten/1/karten` | 200, Kartenseite wie bisher (Diff der Bestandstests leer) | 200 |
| K2 | `2147483647` gültig, nicht vorhanden | KMI | `…/spalten/2147483647/karten` | 404 `board.nicht-gefunden` | 404 |
| K3 | Form gültig, Spalte fehlt | KMI | `…/spalten/999/karten` | 404 `board.nicht-gefunden` wie bisher (K4 der Anforderung) | 404 |
| K4 | Wächter lässt `string` frei | — | Handler `(HttpContext k, string slug) =>` | Start ok | — |

## A — Pfadform der Spalte: der ganze Wertebereich (F0067, K1/K2) — Allquantor

| # | Variante | Akteur | Anfrage `GET /api/boards/entwicklung/spalten/<W>/karten` | danach | Muss/Sollte | heute (Code) |
|---|---|---|---|---|---|---|
| A1 | Nicht-Zahlen | KMI, MI | `<W>` ∈ `abc` · `a1` · `1a` · `1.0` · `1,0` · `1e0` · `0x1` · `1_000` · `NaN` · `null` · `true` · `%00` · `1%00` · `MARKE-1-abc` | je 400 `{"fehler":"spalte.ungueltig"}`, `application/json; charset=utf-8`; Körper **ohne** `<W>` und ohne Marke; **genau eine** Zeile `anfrage.abgewiesen grund=spalte.ungueltig`; Zustand der Datenbank unverändert (auch `ZuletztBenutztAm` des Keys nur wie bei jedem Zugriff) | Muss | 404 `weg.unbekannt` (rot) |
| A2 | Zahlen in falscher Schreibweise (Alias-Klasse) | KMI | `<W>` ∈ `0` · `01` · `007` · `-1` · `+1` · `%2B1` · `%201` · `1%20` · `%09 1` · `１` (Vollbreite) · `١` (arabisch-indisch) · `1` mit Kombinationszeichen · `%31` kodiert | `0`, `01`, `007`, `-1`, `+1`, `%2B1`, Leerraum-Varianten, Vollbreite, arabisch, Kombinationszeichen: je 400 `spalte.ungueltig` (**nur ASCII-Ziffern, kein Vorzeichen, keine führende Null, kein Leerraum**); `%31`: Antwort = Referenz `1` (Pfad wird vor der Prüfung dekodiert, kein Umweg an der Prüfung vorbei) | Muss (jede zweite Schreibweise wäre ein zweiter Zugang zur selben Spalte — Cache-/Protokoll-Verwirrung, Umgehung von Sperren nach Pfadtext) | `+1`, `-1`, ` 1`, `01`, `007` heute **Zahl** (IntRouteConstraint: `NumberStyles.Integer`), `0` 404; Vollbreite/arabisch 404 (rot für alle) |
| A3 | Grenzen | KMI | `<W>` ∈ `2147483647` · `2147483648` · `4294967296` · `99999999999999999999` · 300 Ziffern · 5000 Ziffern (Pfad sehr lang, noch unter der Zeilengrenze) · `1` + 8100 Zeichen (Zeilengrenze Kestrel) | `2147483647` = K2 (404); die übrigen 400 `spalte.ungueltig` ohne Überlauf, ohne 500, ohne Zeitauffälligkeit (kein `int.Parse` ohne Prüfung, kein `checked`); über der Zeilengrenze: Zeile H (Kestrel) | Muss | `2147483648` und länger: 404 `weg.unbekannt` (rot) |
| A4 | Kodierungen im Pfadsegment | KMI | `%2F` im Wert (`1%2F2`), `%5C`, `%252e`, `;`, `?`/`#` im Wert, `//` vor/nach der Spalte, `/spalten/1/karten/` (Schrägstrich am Ende), `/SPALTEN/1/KARTEN`, `/spalten/1/KARTEN`; die Dot-Segmente `%2e%2e` und `..` (jede Form von `.`/`..`) stehen in A4a | gültige Zahl mit Umweg (Endschrägstrich, Groß/Klein, `//`) = Antwort wie die Route sie heute ergibt (Bestandsverhalten **unverändert**, Diff leer); Werte mit `%2F`, `%5C`, `;`, `%252e` im Segment: 400 `spalte.ungueltig` oder (wenn das Segment den Pfad teilt) der Bestandsstatus des Fangwegs — **nie 200 für eine andere Spalte oder ein anderes Board, nie 500, nie Pfad der Platte** | Muss (kein Umgehen der Prüfung) | Bestand: Fangweg 404 |
| A4a | Dot-Segmente im Pfad (nachgetragen mit Karte #274, I0244) | KMI | `…/spalten/%2e%2e`, `…/spalten/..`, jede Form von `.`/`..`, an jeder Segmentposition, auch `/x/%2e%2e/api/…` | **400 `{"fehler":"pfad.ungueltig"}`** (früher hier „400 `spalte.ungueltig` oder Fangweg“, falsch erwartet): die Punktsegmentsperre ([A00129](../Architektur/A00129-punktsegmentsperre.md), ADR-0079) weist das Rohziel **vor** Einrichtungssperre, Herkunft, Routing und Anmeldepflicht ab, also auch vor der Spaltenprüfung; Zustand unverändert, mit und ohne Anmeldung dieselbe Antwort. Grund: Kestrel löst das Segment vor der Anwendung auf, das Routing wählt den Elternweg (`DELETE /api/boards/{slug}`), der Handler des Kindes und damit die Spaltenprüfung läuft nie. Vollständige Zeilen: [Angriffsmatrix-I0244](Angriffsmatrix-I0244.md) | Muss | vor #274: Elternweg mit derselben Methode (`DELETE` löschte das Board, Probe #75) — weder `spalte.ungueltig` noch Fangweg 404 |
| A5 | Kopf und Abfrage vergiften den Pfadwert nicht | KMI | `…/spalten/1/karten` mit `X-Original-URL: /…/abc`, `X-Rewrite-URL`, `X-HTTP-Method-Override: DELETE`, doppelter `Authorization`; Abfrage `?id=abc`, `?spalte=abc` | Antwort = K1 (Spalte kommt **nur** aus dem Pfad); Überschreibungskopf wirkt nicht (200, nicht 405) | Sollte | trägt |
| A6 | Wert in anderem Weg derselben Klasse | KMI | `GET /api/boards/entwicklung/spalten/abc` (kein Weg) · `/api/boards/entwicklung/spalten/abc/karten/1` | Fangweg 404 `weg.unbekannt` wie bisher (kein Formfehler für Wege, die es nicht gibt; kein neues Orakel für Wegnamen) | Sollte | trägt |

## B — Kein Orakel: Format vor Sichtbarkeit, Antwort hängt nur am Wert (K3)

| # | Variante | Akteur | Anfrage | danach | Muss/Sollte | heute (Code) |
|---|---|---|---|---|---|---|
| B1 | Dreierprobe | KMI | `…/entwicklung/spalten/abc/karten` · `…/personal/spalten/abc/karten` · `…/gibt-es-nicht/spalten/abc/karten` | **byte-gleich** (Status, Körper, alle Köpfe außer `Date`) — auch die Länge und die Reihenfolge der Köpfe; **je** Wert aus der Tabelle A1/A2/A3 (Allquantor über `<W>`) | Muss | 404 `weg.unbekannt` für alle drei (rot, aber zufällig gleich) |
| B2 | Gleiche Probe mit jedem Akteur | MI, JB, SA | B1 mit Sitzung `mi`, `jb`, `sa` und mit dem Key von `mi` | Antwort in **jeder** Zelle gleich, auch für SA, der „Personal“ sieht (der Formfehler hängt nicht am Recht) | Muss | — |
| B3 | Gegenprobe: gültige Form wird weiter unterschieden **wie bisher** | KMI, JB | `…/entwicklung/spalten/1/karten` · `…/personal/spalten/1/karten` · `…/gibt-es-nicht/spalten/1/karten` · `…/entwicklung/spalten/999/karten` | 200 / 404 / 404 / 404; die drei 404 byte-gleich (`board.nicht-gefunden`) — **kein** neuer Code `spalte.nicht-gefunden`, keine neue Zeit-/Längenstufe (Bestand, K4) | Muss | trägt |
| B4 | Slug-Formfehler gegen Spaltenformfehler | KMI | `…/<slug-ungültig: %00, 300 Zeichen, Großbuchstaben, Leerraum>/spalten/abc/karten` | Antwort = B1 (400 `spalte.ungueltig`; der Slug wird **nicht** vor der Spalte auf Form geprüft — sonst zwei Formfehler-Antworten, die verraten, welcher Teil gilt) **oder** Bestandsverhalten des Slugs unverändert; **eine** Entscheidung, in der Anforderung festgehalten | Sollte | Entscheidung E2 |
| B5 | Abfragewerte erst nach der Pfadform | KMI | `…/spalten/abc/karten?limit=0` · `?limit=abc` · `?nach=x` · `?limit=1&limit=2` · `?nach=<gültiger Cursor einer anderen Spalte>` | je 400 **`spalte.ungueltig`** (nicht `lesen.limit-ungueltig` / `lesen.cursor-ungueltig`); mit gültiger Form `…/spalten/1/karten?limit=0` bleibt 400 `lesen.limit-ungueltig` (Format vor Sichtbarkeit, Bestand); `…/personal/spalten/1/karten?limit=0` = dasselbe 400 (kein Recht nötig); Mutant „Abfrage zuerst“ ⇒ rot | Muss (K4) | trägt (Cursor-/Limitform vor Sichtbarkeit in `KartenSeiteLesen`) |

## C — Reihenfolge: Ausweis, Pflichten, Zustand der Instanz vor dem Formfehler

| # | Variante | Akteur | Anfrage | danach | Muss/Sollte | heute (Code) |
|---|---|---|---|---|---|---|
| C1 | Ohne Ausweis: Form unsichtbar | A0 | `…/entwicklung/spalten/abc/karten` · `…/spalten/1/karten` · `…/personal/spalten/abc/karten` · `…/gibt-es-nicht/spalten/abc/karten` · Wert aus Zeile A2/A3 | alle 401 `anmeldung.erforderlich`, `WWW-Authenticate` gleich, byte-gleich zur Referenz 401 (`GET /api/boards`); kein Unterschied zwischen Formfehler und gültiger Form ohne Konto | Muss | trägt (Fangweg hinter `Anmeldepflicht`; `Anmeldepflicht` läuft für `/api` vor dem Handler) |
| C2 | Ungültiger/fremder Ausweis | A0 | Zeilen aus I0031 (erfundener Key, widerrufen, `Basic`, doppelter Kopf) mit `…/spalten/abc/karten` | 401 byte-gleich zur Referenz; Formfehler nie vor dem Ausweis | Muss | trägt |
| C3 | Key ohne Freigabe am Weg | KMI | Weg ohne `.AuchMitKey()` mit `abc` (z. B. `POST /api/boards/entwicklung/benutzt` mit Key) | 403 `anmeldung.sitzung-erforderlich` (nicht 400) — der Formfehler gehört dem berechtigten Ausweis | Sollte | trägt |
| C4 | Passwortpflicht vor Form | PW | `…/spalten/abc/karten` und `…/spalten/1/karten` | beide 403 `passwort.wechsel-erforderlich` byte-gleich | Muss | trägt |
| C5 | Fremde Herkunft vor Form | MI | Sitzung `mi` mit `Origin: https://boese.example` bzw. `Sec-Fetch-Site: cross-site` (nur für Schreibwege/Strom; Lesewege bleiben nach Bestand) | Bestandsverhalten unverändert; ein Formfehler ersetzt nie ein 403 `herkunft.unzulaessig` | Sollte | trägt |
| C6 | Nicht eingerichtete Instanz | A0 | beliebige Wege unter `/api` mit `abc` | 409 `einrichtung.offen` byte-gleich zu gültiger Form (`Einrichtungssperre` vor dem Routing; kein Formfehler verrät etwas über eine nicht eingerichtete Instanz) | Muss | trägt |
| C7 | Methode vor Form | KMI | `POST`, `PUT`, `DELETE`, `PATCH`, `OPTIONS` auf `…/spalten/abc/karten` und `…/spalten/1/karten` | je 405 `methode.nicht-erlaubt` mit `Allow: GET` (K5); **gleich** für `abc`, `1`, `personal`, `gibt-es-nicht`; `HEAD` mit `abc`: 400 ohne Körper, Köpfe wie GET | Muss (K5) | `abc`: 404 (rot), `1`: 405 |

## D — Fehlerkörper verraten nichts (Schutzziel 1; Allquantor-Test A00121, Invarianten I1–I6)

| # | Variante | Akteur | Anfrage | danach | Muss/Sollte | heute (Code) |
|---|---|---|---|---|---|---|
| D1 | Marke in allen Eingaben | KMI | je Weg der Prüfmenge: Marke im Pfadwert, im Abfragewert (einfach, doppelt), im Kopf (`X-…`, `User-Agent`, `Referer`), im Körper (`{"titel":"MARKE…"}`, falscher Feldtyp, `"MARKE…"` als JSON-Text, unbekanntes Feld `MARKE`) | I5: **Marke nirgends** in Körper und Antwortköpfen (außer im Zusatzfeld `slug`/`kuerzel` von D6) | Muss (Schutzziel 1) | — |
| D2 | Körper kaputt | KMI | `{`, `[]`, `"x"`, `123`, `null`, leer, `{"a":}`, `\xEF\xBB\xBF{`, ungültiges UTF-8 `\xFF`, Tiefe 10 000 (`[[[[…`), Zahl `1e999999`, Feld doppelt, `Content-Type: text/plain`/fehlend | je 400/413/415 JSON `{fehler}` aus dem Bestandscode (`anfrage.ungueltig`, `anfrage.kein-json`, `anfrage.zu-gross`, Feldcode); Körper **ohne** `JsonException`-Text (`LineNumber`, `BytePositionInLine`, `Path: $.`), ohne Typname (`System.Text.Json`), ohne den Wert | Muss | trägt (`Jsonanfrage`, `Fehlerprotokoll` fängt `Koerperlesefehler`) |
| D3 | Rahmenfehler des Frameworks | KMI | Minimal-API-Bindung, die das Framework selbst beantwortet: getypter Parameter (Mutant M1), `[FromBody]`, `[FromQuery]`-Datensatz | **gibt es nach dem Bau nicht** — der Wächter verweigert den Start (F); Mutant ⇒ rot | Muss | Wächter fehlt (rot, nur als Mutant sichtbar) |
| D4 | 500 durch unerwartete Ausnahme | — (Mutant) | Handler wirft `InvalidOperationException("MARKE… C:\\x\\y.cs SELECT * FROM …")`; eigene `SqlException`-Hülle mit Server- und Datenbankname | 500 `{"fehler":"server.fehler"}` und **nichts sonst** (kein `Message`, `Source`, `StackTrace`, Typ, Pfad, SQL, Servername); Protokoll: Zeile `anfrage.fehlgeschlagen` mit Art (`ausnahme=…`), `sql_nummer`, Vorlage und Länge — **nicht** `Message`/Marke; Positivkontrolle in beiden Suchen | Muss (K11: `ex.Message` im Körper macht die Prüfung rot) | trägt (Code `Fehlerprotokoll.cs:34–43`; nur Fehlerinjektion ⇒ Sicherheitsfolge Sollte, Test Muss) |
| D5 | 500 nach begonnener Antwort | — (Mutant) | Ausnahme **nach** dem ersten Byte (Strom, große Liste) | kein zweiter Körper hinter dem ersten, kein Anhängen von `server.fehler` an halbe JSON; Verbindung wird beendet | Sollte | trägt (`!Response.HasStarted`) |
| D6 | Zusatzfelder: was verraten sie wem | je Zeile | siehe Tabelle „Zusatzfelder“ unten; Allquantor über die sechs Codes | nur die sechs Felder, je **an ihren Code** gebunden (K14), Wert nur aus fester Menge: `wartezeitSekunden` Zahl, `slug` aus dem **eigenen** Titel, `anwendungen`/`aufgaben` ganze Zahl, `kuerzel` nur eingesandte, **formgeprüfte** Kürzel, `meldung` Festtext; Mutant „Zusatzfeld mit Eingabetext“ (`details`, `meldung` mit Eingabewert) ⇒ rot | Muss (K14) | trägt |
| D7 | Antwortköpfe | KMI | jede Zeile aus D1–D4 | kein `Server`-Kopf mit Version über Bestand hinaus, kein `X-Powered-By`, kein `X-AspNet…`, keine `Location` mit Eingabe; **`Content-Type: application/json; charset=utf-8`** an jedem Fehler (nicht `text/plain`, `text/html`, `application/problem+json`, nie `text/event-stream`); `X-Content-Type-Options: nosniff` und `Content-Security-Policy` an jedem Fehler, den die Anwendung schreibt (auch 401/403/404/405/413/415/500) | Muss (Content-Type, I2), Sollte (restliche Köpfe) | trägt (Kopfmiddleware vor `Fehlerprotokoll`) |
| D8 | `Cache-Control` an Fehlern | A0, KMI | 403 `herkunft.unzulaessig`, 409 `einrichtung.offen`, 401, 404, 500 | Fehlerantworten nie cachefähig: `no-store` (heute setzt es erst `Anmeldepflicht`, d. h. **nicht** an 403-Herkunft, 409-Einrichtung, 500 vor/ohne Routing) | Sollte | 403/409/500: Kopf fehlt |
| D9 | Wiederholung | KMI | jede Provokation zweimal, nacheinander | Status, Körper, Köpfe (ohne `Date`) gleich (I6); keine Bremse, kein Zustand | Muss (K10) | — |

### Zusatzfelder — wer erfährt was (Befund: bestehendes Verhalten, nicht neu; Zeilen sind Regression)

| Feld | Code | Wert stammt aus | verrät wem | Probe |
|---|---|---|---|---|
| `wartezeitSekunden` | `*.warten` (429) | Bremse, ganze Zahl ≥ 1 | jedem, der gebremst wird: nur Zeit | Zahl; **nie** Hinweis, ob das Konto existiert (gleiche Zahl bei unbekanntem Anmeldenamen) |
| `slug` | `board.adresse-vergeben` (409) | Slug des **eigenen** Titels | Anleger: dass die Adresse vergeben ist — das sagt schon der Code; **nicht** mehr | Anlegen **und** Kopieren: `slug` = der **angeforderte** Slug, nie der des Quellboards, nie der eines fremden/unsichtbaren Boards; Titel mit Marke ⇒ im `slug` höchstens die Slug-Form |
| `anwendungen` | `remote.verwendet` (409) | Zahl der Anwendungen, die das Remote tragen | Verwalter von Remotes: Zahl über alle Anwendungen | ganze Zahl, kein Name/Kürzel; nur mit dem Verwalterrecht (`recht.fehlt` vor 409) |
| `aufgaben` | `anwendung.verwendet` (409) | Zahl der Aufgaben **aller** Boards, die die Anwendung als Herkunft haben (PO #108) | Verwalter von Anwendungen: Zahl über Boards, die er evtl. nicht sieht — bewusst entschieden | ganze Zahl; kein Titel/ID/Board; nur nach Verwalterrecht |
| `kuerzel` | `zustaendige.stillgelegt` (400) | die **gesendeten**, formgeprüften Kürzel | Aufgaben-Anleger: welches seiner Kürzel stillgelegt ist (Anlegen setzt „bearbeiten“ voraus) | nur Kürzel aus der Anfrage, Eingabereihenfolge, nie ein Name/Zustand fremder Personen; **nicht** gesendetes Kürzel nie im Körper; unbekanntes Kürzel nicht unterscheidbar von nie vergebenem (Bestand) |
| `meldung` | `remote.basis-zugangsdaten` (400) | **Festtext** (`Basisabweisung.ZugangsdatenMeldung`) | Verwalter: Hinweis auf die Regel | Text enthält weder die gesendete Adresse noch Passwort/Token (Marke in der Basis-Adresse mit `user:pass@` ⇒ Marke nicht im Körper) |

## E — Wächter und Architekturregel (F0068, K6/K7/K8)

| # | Variante | Linie | Probe | danach | Muss/Sollte |
|---|---|---|---|---|---|
| E1 | Handlerform | L1 + L2 (Mutant im echten Programm) | Handler `(HttpContext k, int seite)`, `Guid`, `long`, `bool`, `DateTime`, Datensatz, `[FromBody]`, `[FromQuery]`, `[FromRoute]`, `[AsParameters]`, `CancellationToken`, `IFormFile`, `HttpRequest`, `string?`, Lambda mit Closure und mit Methodengruppe, `Func<…, Task<IResult>>` | `HttpContext`, `string`, `string?` frei; jeder andere Typ **und** jede Bindungsangabe ⇒ Exit-Code 1, **eine** Zeile mit Methode und Muster, **vor** der ersten angenommenen Anfrage (Port nicht offen); die Zeile enthält keinen Inhalt der Umgebung (keine Adresse, keine Konfiguration) | Muss |
| E2 | Kein Weg am Wächter vorbei | L1 | Wege außerhalb `/api` (`MapGet("/", …)`), Wege mit `MapFallback`, `MapGroup`, `Map(…)` mit mehreren Methoden, Wege über `RequestDelegate`, Endpunkte aus `MapOpenApi` | Wächter liest **alle** Endpunkte des Hosts (`EndpointDataSource`), nicht nur die Liste der eigenen Wege; ein Weg mit unlesbarer Signatur ⇒ Start verweigert (fail-closed), nicht „frei“ | Muss (ein Weg am Wächter vorbei) |
| E3 | Fail-closed bei Unlesbarkeit | L1 | Endpunkt ohne `MethodInfo` in den Metadaten | Start verweigert mit benannter Zeile, nicht „keine Prüfung“ | Muss |
| E4 | Architekturregel R13 | L1 (Probetexte) | je Probetext in einem Endpunkt: `Results.Problem`, `ValidationProblem`, `UnprocessableEntity`, `Results.StatusCode(`, `TypedResults.`, `ProblemDetails`, `AddProblemDetails`, `UseExceptionHandler`, `UseStatusCodePages`, `UseDeveloperExceptionPage`, `new Fehlerantwort(`, **zusätzlich** `Results.Json(new { fehler = … })`, `Results.BadRequest(new { …` (anonyme Fehlerform), `Results.Text(`, `Results.Content(`, `WriteAsync(` mit Fehlertext, `Response.StatusCode = 4xx` ohne `Abweisung.Merke` im Quelltext des Endpunkts | jeder Treffer mit Datei und Zeile; Treffer in Kommentaren/Zeichenketten und in `Protokoll/Abweisung.cs`, `Fehlerprotokoll.cs` nicht; **Positivkontrolle**: der Bestand wird gelesen (Zahl der geprüften Dateien > 0, Zahl in der Meldung) — eine Regel, die nie eine Datei sieht, ist grün und wertlos | Muss (die letzten fünf Muster: Sollte) |
| E5 | Umgebung | L1 Integration + L2 | `ASPNETCORE_ENVIRONMENT` ∈ `Development` · `Staging` · `development` · `Development ` (Leerzeichen) · leer; `DOTNET_ENVIRONMENT=Development`; beide; `ASPNETCORE_DETAILEDERRORS=true`; `ASPNETCORE_PREVENTHOSTINGSTARTUP`; Konfigurationsdatei/Umgebung `KANBANE_…` mit `Environment=Development` | `IWebHostEnvironment.EnvironmentName == "Production"` in **jeder** Zeile (`IsDevelopment()` false); `POST /api/aufgaben` mit Körper `{` ⇒ 400 JSON `{fehler}` (**kein** HTML, keine Entwicklerseite, kein `Cookie`/`Header`-Dump); `GET /api/aufgaben/abc` ⇒ 400 `aufgabe.ungueltig`; Mutant „Umgebung nach dem Builder gesetzt“ ⇒ rot | Muss (K8, kein Orakel nötig: der Betreiber setzt die Variable — die Probe schützt vor dem Versehen) |
| E6 | Entwicklerseite auch unter Production unerreichbar | L2 | Ausnahme in der Kopfmiddleware (vor `Fehlerprotokoll`: `Anfragekontext`, Kopfmiddleware) | 500 `server.fehler` oder Verbindung beendet — nie HTML mit Stapel; die Mutantenzeile zeigt, dass kein Handler **vor** `Fehlerprotokoll` ungefangen wirft | Sollte (Fehlerinjektion) |

## F — Beweis über alle Wege (F0069, K9–K14)

| # | Variante | Linie | Probe | danach | Muss/Sollte |
|---|---|---|---|---|---|
| F1 | Prüfmenge vollständig | L1 | Zeilen `api.endpunkt` ohne Fangweg; je Weg Zahl der Provokationen | Zahl der Wege = Zeilen − 1; ein Weg weniger ⇒ rot; je Weg **alle** Provokationen aus ADR-0073 (Pfadwert `abc`/leer/300 Zeichen/Nil-GUID/`%FF`; Körper `[]`, `"x"`, `123`, `null`, `{`, leer, Feld falschen Typs je Feld der Beispieltabelle, falscher Inhaltstyp, 16 KiB+1; Abfrage doppelt/`abc`; Methode ohne Weg; ohne Anmeldung; Key an Sitzungsweg) | Muss |
| F2 | Invariantenprüfer erkennt jede Verletzung | L1 | gebaute Antworten: 422 · Klartext · HTML · leer · `application/problem+json` · Feld `details` · `fehler` ohne Zeile `anfrage.abgewiesen` · Marke im Körper · Ausnahmetext im Körper · Unterschied bei Wiederholung · `fehler` mit Großbuchstaben/Leerzeichen · `fehler` leer · Array statt Objekt · zwei `fehler` | je **rot** mit benannter Invariante; `HEAD` ohne Körper und 429 mit `wartezeitSekunden` **grün** | Muss |
| F3 | Allquantor am echten Programm | L2 | jeder Weg × jede Provokation; Mutanten: Fangweg ohne Körper · `Results.StatusCode(422)` · `ex.Message` im Körper · `Results.Json(new Fehlerantwort(…))` ohne `Abweisung.Merke` · neuer Weg mit `int`-Parameter (schon E1) · `Results.Text("Fehler", statusCode: 400)` | je Mutant rot (jeder Mutant einmal gesehen) | Muss |
| F4 | Pflichtstatus zählen (Positivkontrolle) | L2 | eingerichtete und nicht eingerichtete Instanz; elfter Strom | `400 401 403 404 405 409 413 415 503` je ≥ 1; fehlt einer ⇒ rot mit **diesem** Status (Mutant: Provokation 413 gestrichen ⇒ rot); `503 strom.zu-viele` echt, nicht gestellt | Muss |
| F5 | Provokation ohne Seiteneffekt | L2 | Prüflauf endet | **nichts Bleibendes**: keine Aufgabe, kein Board, keine Sitzung, kein Key-Vermerk jenseits `ZuletztBenutztAm`; Prüfung gegen die Datenbank vor/nach (Zeilenzahlen aller Tabellen) — die Provokation „Körper mit gültigem Feld“ darf **nichts anlegen** | Muss (sonst legt der Gate Daten an) |
| F6 | Prüfung ohne Last | L2 | 16 KiB + 1 je Weg, 11 Ströme gleichzeitig | Prüflauf im Gate begrenzt (|Wege| × |Provokationen| Anfragen, ≤ 16 KiB + 1 je Anfrage), keine Dauerverbindungen übrig (`/api/ereignisse`-Ströme geschlossen); der Gate fällt nicht um, weil elf Ströme offen blieben | Sollte |
| F7 | Reihenfolge Strom | L2 | `GET /api/ereignisse` mit: ohne Ausweis · `board` fehlt · `board` doppelt · Board unbekannt · elfter Strom · fremde Herkunft · falsche Methode (POST) | jede Abweisung **vor dem ersten Rahmen**: Status ≥ 400, `application/json; charset=utf-8`, `{fehler}`; **nie** `200 text/event-stream` gefolgt von einem Fehlertext im Rahmen; **kein** `retry:`-Rahmen, kein `:`-Kommentar vor der Abweisung (Köpfe werden erst nach der letzten Prüfung gesendet) | Muss (Ereignisstrom vor dem ersten Rahmen) |
| F8 | Strom nach dem ersten Rahmen | L2 | Fehler **nach** Beginn (Widerruf, Recht entzogen) | Bestand: `zugriff.beendet`/Ende — **keine** Form `{fehler}` im Rahmen (Rahmen tragen keinen Fehlertext); die Prüfmenge nimmt den Strom nur für die Zeilen aus F7 | Sollte |

## G — Kestrel-Rohantworten (K13): festhalten, nicht zusichern

| # | Variante | Linie | Rohanfrage (ein Socket, ohne Client-Bibliothek) | danach | Muss/Sollte |
|---|---|---|---|---|---|
| G1 | ungültige Anforderungszeile | L2 roh | `GXT /api\r\n\r\n` · `GET /api/aufgaben/MARKE HTTP/9.9\r\n` · Nullbyte in der Zeile · `GET \xFF HTTP/1.1` | Status und **Länge des Körpers festgehalten** (erwartet 400, Körper leer); **kein** Byte der Marke, kein Ausnahmetext, kein `BadHttpRequestException` im Körper; keine Zeile `anfrage.abgewiesen` (nicht in der Anwendung); Folgeanfrage 200 | Muss (K13: festhalten); Marke im Körper ⇒ Muss (Informationsabfluss) |
| G2 | zu lange Anforderungszeile | L2 roh | Pfad mit 8 193 · 20 000 · 1 000 000 Zeichen | 414 oder 400 mit leerem Körper; Server trägt keinen Speicher (kein Wachsen über Grenze); Folgeanfrage 200 | Muss |
| G3 | Kopfsumme über der Grenze | L2 roh | 101 Köpfe · ein Kopf mit 33 000 Zeichen · Summe > 32 KiB | 431 (oder 400) mit leerem Körper; kein Kopfwert im Körper | Muss |
| G4 | Protokollversion | L2 roh | `HTTP/0.9`, `HTTP/1.2`, `HTTP/2.0` in Zeile 1.1, `PRI * HTTP/2.0` ohne Vorspann | 505 oder 400, leerer Körper; Verbindung wird beendet | Sollte |
| G5 | `Host` | L2 roh | kein `Host` bei 1.1 · zwei `Host` · `Host: MARKE…` · `Host: a b` · `Host: a/b` · `Host:` leer · `Host` mit Zugangsdaten `u:p@h` | 400, leerer Körper; **keine Spiegelung des Hosts** im Körper oder `Location`; bei gültigem, aber fremdem `Host` (`evil.example`): Antwort wie bisher (Bestand; Herkunftsprüfung entscheidet nach `Host`), **kein** Absoluter Link in Fehlern | Muss (Spiegelung); Sollte (Host fremd) |
| G6 | `Content-Length` widersprüchlich/Übertragung | L2 roh | doppelt `Content-Length` · `Content-Length: -1` · `Content-Length: 1, 2` · `Transfer-Encoding: chunked` + `Content-Length` · `Transfer-Encoding: x` · Chunk-Größe `FFFFFFFFF` · Körper kürzer als angekündigt, dann Abbruch | 400/501 leer oder 400/408/413 JSON `{fehler}` (wenn die Anwendung schon im Handler ist); **kein** Request-Smuggling (die Folgeanfrage auf demselben Socket bekommt **eine** Antwort, nicht zwei); Verbindung endet | Muss |
| G7 | langsames Tröpfeln | L2 roh | Körper 1 Byte je 5 s, Kopf 1 Byte je 5 s | 408 `anfrage.zu-langsam` (Körper) bzw. Verbindung endet (Kopf, Kestrel-Frist); Worker frei | Sollte (Bestand, X00004) |
| G8 | Kennzeichnung | L2 roh | alle G-Antworten | `Server`-Kopf höchstens `Kestrel` (kein Version), kein `X-…`; ob `Content-Type` fehlt: festgehalten, nicht verlangt | Sollte |
| G9 | Zustand danach | L2 | nach G1–G7 | `GET /api/instanz` 200; Protokolldateien nehmen keine unkontrollierte Größe an (je Probe ≤ 1 Zeile) | Muss |

## H — Fehlerprotokoll schreibt keine Eingabewerte (Schutzziel 5)

| # | Variante | Linie | Probe | danach | Muss/Sollte | heute (Code) |
|---|---|---|---|---|---|---|
| H1 | Marke in jeder Eingabe | L2, Stufe Debug | Marke in Pfadsegment, Abfragewert, Kopf, Körper bei 400/401/403/404/405/413/415 und bei D4 (500) | Marke steht in **keiner** Zeile in Datei und Konsole — **außer** im Pfad, wo eine Vorlage gilt; Positivkontrolle gefunden | Muss für Körper, Abfrage, Kopf, 500; Sollte für Pfad (H2) | Pfad s. H2 |
| H2 | Pfadwert in `anfrage.abgewiesen`/`anfrage.beantwortet` | L2 | `…/boards/MARKE-slug/spalten/MARKE-abc/karten` (400) und `…/personal/spalten/999/karten` (404) | **Vorlage** `/api/boards/{slug}/spalten/{id}/karten` in der Zeile (wie `Aufgabenfortschrittsendpunkt.Pfad`, `Pfadfeld.Standard`), `pfad_laenge` = wahre Länge; **nicht** Slug und Spaltenwert (der Slug einer fremden/unsichtbaren Karte, ein versehentlich eingefügtes Geheimnis `kbe_…`/Passwort im Segment) | Sollte (bestehende Entscheidung: `Pfadfeld.Standard` fällt für Boardwege ohne Vorlage auf `Kappe(pfad)`, gekappt 200 Zeichen, `kbe_`-Schlüssel maskiert — K1 verlangt „genau eine Zeile `anfrage.abgewiesen grund=spalte.ungueltig`“, **nicht** den Wert) | Kartenseite heute: Fangweg ⇒ rohe Pfad in der Zeile |
| H3 | Zeilenform | L2 | Wert mit `\n`, `\r`, `"` , `\u2028`, ANSI-Escape, 10 000 Zeichen | Zeilen bleiben **ein** JSON-Objekt je Zeile (Bestand `Protokollzeilenformat`), Länge begrenzt, kein Zusatzzeile durch Eingabe | Muss | trägt (JSON-Schreiber) |
| H4 | Fehlerzeile 500 | L2 | D4 | Zeile `anfrage.fehlgeschlagen`: `ausnahme` = Typname, `sql_nummer`, `pfad` = Vorlage; **kein** `fehler.Message`, kein `StackTrace`, kein `Data`, keine `InnerException`-Meldung | Muss (Test), Sollte (Sicherheit — nur Injektion) | trägt |
| H5 | `anfrage.abgewiesen` zu jeder Antwort mit `fehler` | L2 | F3 | jede Antwort mit `fehler` hat **genau eine** Zeile mit demselben `grund` (I4, Orakel des Tests); eine Antwort ≥ 400 ohne diese Zeile ⇒ rot — außer 5xx ohne gemerkten Grund | Muss |

## Mutanten (jede Zeile rot, wenn der Mutant steckt — der entwickler baut sie als Gegenprobe, nie committet)

| # | Mutant | rot in |
|---|---|---|
| M1 | Handler der Kartenseite wieder mit `int id` und Muster `{id:int}` | E1, A1 |
| M2 | Spaltenprüfung **nach** `FindeSichtbaresAsync` (Format nach Sichtbarkeit) | B1, B2 |
| M3 | Spaltenprüfung nach der Abfragewertprüfung (`limit`, `nach`) | B5 |
| M4 | `int.Parse`/`int.TryParse` mit `NumberStyles.Integer`/aktueller Kultur statt reiner ASCII-Ziffernprüfung | A2 |
| M5 | `long`/`checked` statt Prüfung von `2147483648` | A3 |
| M6 | `Fangweg` antwortet 404 ohne Körper | F3, D |
| M7 | `Results.StatusCode(422)` in einem Weg | E4, F2, F3 |
| M8 | `ex.Message` im 500-Körper | D4, F3 |
| M9 | `Results.Json(new Fehlerantwort(…))` ohne `Abweisung.Merke` | H5, F3 |
| M10 | Marke im Körper (z. B. `"fehler":"spalte.ungueltig: " + wert`) | D1 |
| M11 | `UseDeveloperExceptionPage` unter `Development`, Umgebung nicht fest | E5 |
| M12 | Umgebung per `builder.Environment.EnvironmentName =` **nach** `Build()` | E5 |
| M13 | Wächter überspringt Endpunkte außerhalb `/api` oder Gruppen | E2 |
| M14 | Wächter fängt Fehler beim Lesen der Signatur und startet trotzdem | E3 |
| M15 | Positivkontrolle des Pflichtstatus entfernt (keine Provokation für 413) | F4 |
| M16 | Provokation „Körper mit gültigem Feld“ legt eine Aufgabe an | F5 |
| M17 | `Results.Json(new { fehler = grund, details = ex.GetType().Name })` | D6, F2 |
| M18 | Abweisung des Stroms nach dem ersten Rahmen (`retry:` zuerst) | F7 |

## Entscheidungen (offen — Empfehlung gilt, bis der PO anders entscheidet)

| # | Frage | Empfehlung | Begründung |
|---|---|---|---|
| E1 | Bleibt 401 vor 400 (Ausweis vor Form)? | **ja** | Ein Formfehler ohne Ausweis wäre ein zweites Antwortmuster für Anonyme; heute und danach lernt Anonymer nichts außer „anmelden“. Herkunft 403 und Einrichtung 409 stehen **davor** (Bestand), und die Instanz-Zustände sind schon über `/api/instanz` öffentlich. |
| E2 | Wird der **Slug** vor der Spalte auf Form geprüft (B4)? | **nein** — Slug-Form bleibt Bestand (404 `board.nicht-gefunden` für jede Form), Spaltenform zuerst | Zwei Formfehler-Orte verrieten, welche Hälfte des Pfads gilt; Bestand ist byte-gleich und trägt. |
| E3 | Alias-Schreibweisen der Zahl (`+1`, `01`, Leerraum, Vollbreite) | **400** (A2) — nur ASCII-Ziffern | Ein Weg, eine Schreibweise; ändert den Zahlfall nur für Werte, die die Oberfläche nie sendet. `01`/`+1` sind **heute Zahl**; das ist die einzige Verhaltensänderung neben `abc`, in K2 benannt. |
| E4 | `Pfadfeld.Standard` nimmt die Kartenseite als Vorlage auf (H2) | **ja**, klein, als Sollte | Verhindert, dass Slug und (neu) beliebiger Spaltenwert auf Stufe Information im Protokoll stehen; trägt dieselbe Linie wie `Aufgabenfortschrittsendpunkt.Pfad`. |
| E5 | `Cache-Control: no-store` an jedem Fehler (D8) | **ja**, Sollte | Heute fehlt der Kopf an 403-Herkunft, 409-Einrichtung, 500; Fehlerkörper sind nicht geheim, aber ein cachefähiger 409 hielte einen alten Zustand fest. |
| E6 | Kestrel-Rohantworten: kein Körper, kein neuer Kopf, `Server: Kestrel` bleibt | **ja** (K13 belegt nur) | Nicht zusicherbar (Framework); die Probe hält fest und meldet nur Informationsabfluss (G1, G5). |
| E7 | `aufgaben`/`anwendungen` als Zahl über Boards, die der Verwalter nicht sieht | **bestehend lassen** | PO #108; keine Namen, keine IDs; nur nach Recht; nicht neu durch diese Karte. |

## Nicht abgedeckt (mit Grund)

- **Vollständige Wiederholung der Matrizen I0029/I0031/I0238** (Widerruf, Key an Daten-Wegen, Strom mit Key): eigene Karten; hier nur die Reihenfolge-Zeilen C1/C2/F7.
- **L3**: kein Proxy/Webserver im Projekt.
- **HTTP/2, HTTP/3** über Kestrel: kein Browserweg ohne TLS-ALPN-Probe; G1–G6 nur HTTP/1.1.
- **Datenbank nicht erreichbar** (500 statt 503, Frage 3 an PO): `D4` deckt die Form; kein eigener 503 für die Datenbank.
- **Sonderfälle der Oberfläche** (kein Browser-E2E laut Anforderung): die Oberfläche liest nur `fehler`, sendet Spalten nur als Zahl.
- **Timing-Orakel** der Formprüfung: Format ist reine Zeichenfolge, kein Datenzugriff vor der Prüfung — nur Zeile A3 (kein Überlauf); eine Zeitmessung unter Last wäre kein Beleg.
