# Angriffsmatrix I0019–I0021 — Benutzerverwaltung im Browser (Liste nur Superadmin, Suche für jeden Angemeldeten, Anlegen in der Maske; Passwort neu setzen und Löschen vorgemerkt)

**Karten**: #188 (I0185 Benutzer auflisten, I0186 Benutzer suchen, I0187 Benutzer in der Maske anlegen) · vorgemerkt #20 (I0020 Passwort neu setzen, Verlauf) und #21 (I0021 Benutzer löschen = stilllegen) · **Anforderung**: [R00035](../../Anforderungen/R00035-benutzerverwaltung-liste-suche-und-maske.md) · **Grundlage**: ADR-0043, A00092, A00093, PO-Entscheidungen zu #188 (`AI-Team/po-entscheidungen.md` Z. 100–107), ADR-0012 (Anmeldepflicht, Herkunft), ADR-0018 (Passwort ändern nur mit Sitzung und bisherigem Passwort), ADR-0042 (Keys nur an freigegebenen Wegen)
**Stand**: `karte/188` @ `35d9836` (vor dem Bau) · **Verfasst**: security-reviewer, Lauf 188-security-reviewer-1, 2026-12-01
**Zweck**: Abnahme für den Bau. Jede **Muss**-Zeile mit Karte `188` baut der entwickler als Test zuerst (jede war einmal rot); „je Variante“ heißt: die ganze Aufzählung ist ein Testfall. **Sollte** hält nichts auf. Zeilen mit Karte `20`/`21` sind **vorgemerkt**: die Karte aktiviert sie, ohne neu zu denken (Wege, Fehlercodes stehen in ADR-0043). Zeilen mit Zusatz `+28` gelten erst, wenn Karte #28 (API-Keys) auf dem Zweig liegt; wer als Zweiter mergt, schaltet sie ein.

## Schutzziel

1. **Das Verzeichnis aller Anmeldenamen bleibt beim Superadmin.** Liste (voll, mit Anmeldename und Zustand) nur Superadmin mit Sitzung; die Suche (für jeden Angemeldeten, PO-Entscheidung) gibt nie mehr als Kürzel und Name, nie mehr als 20 Treffer, liest nie mehr als 21 Zeilen, hat kein „alle auflisten“ und kein Blättern.
2. **Eine Rechteentscheidung, ein Ort, vor allem anderen**: Recht kommt vor Form, Form vor Datenbank; wer das Recht nicht hat, erfährt über Antwort und Zähler nichts über Form oder Bestand.
3. **Fremder Text ist Text**: Name, Kürzel, Anmeldename und Suchtext erscheinen nie als Markup, nie in einer Abfrage als Syntax (Platzhalter `%`, `_`, `[` wörtlich), nie im Protokoll (Suchtext, Anmeldename, Passwort).
4. **Ein vergebenes Passwort lebt nur im Körper der Anfrage**: nie in Adresse, Speicher des Browsers, Protokoll, Ereignis, Antwort, Fehlertext.
5. **Kein Zugriff übernimmt das Konto**: Cookie-Diebe (auch des Superadmin) und Key-Diebe erreichen nie den Austausch eines Passworts ohne das bisherige oder das Stilllegen (vorgemerkt #20/#21).
6. **Der Superadmin bleibt**: nicht löschbar, nicht über diesen Weg zu ersetzen (vorgemerkt).

## Akteure und Linien

| Kürzel | Wer |
|---|---|
| A0 | ohne Sitzung (Netz) — rät, flutet, probiert Pfade |
| A1 | `mi`, angemeldet, kein Superadmin (Board-Administrator, der einladen will) |
| J | `jb`, zweiter gewöhnlicher Benutzer (Zielobjekt, fremder Benutzer) |
| SA | `sa`, Superadmin mit Sitzung — **Kontrolle**, in der Maske auch Täter ungewollter Wirkung (XSS aus Namen) |
| X | fremde Seite im Browser von `sa` oder `mi` (Cookie vorhanden, CSRF, CORS) |
| DM / DS | Dieb mit dem **Cookie** von `mi` / `sa` |
| K / KS | Dieb mit dem **Key** von `mi` / `sa` (erst `+28`) |

**L1** in-process: Unit (Wertregeln `Benutzerlistenform`, Suchtextregel, Zustand), Integration gegen SQL Server mit **Zählern** (Abfragen je Aufruf, gelesene Zeilen — „Zähler 0“ heißt: keine Abfrage), `Anmeldepflicht` mit Testserver. **L2** echtes Programm über den API-Treiber (Akzeptanztest) bzw. rohe TLS-Verbindung für Kopf-, Pfad- und Übertragungsvarianten, die `HttpClient` zusammenfasst; **B** = Browser-Test (Playwright) gegen die echte Instanz, bei Zeit-/Netzvarianten mit **verzögertem** Server. **L3** Proxy: nicht abgedeckt (keiner im Projekt). Kein Weg mit Produktion oder fremdem System.
**Marken**: Suchtext `Marke-Suche-188`, Anmeldename `marke-login-188`, Passwort `Marke-7f3a-Passwort`, Name `<img src=x onerror="window.__x=1">`. Positivkontrolle bei jeder Marken-Suche: die Marke steht nachweislich im gesendeten Aufruf bzw. in der Datenbank.

## Spalte „heute“

Aus dem Code begründet, nicht geprobt (Auftrag: kein Build, keine Instanz). Auf `karte/188` gibt es **nur** `POST /api/benutzer` (`Benutzerendpunkt.cs`): Recht (403) **vor** Körper (415/413/400) — das bleibt und ist Regression. `GET /api/benutzer` und `GET /api/benutzer-suche` fehlen („fehlt“); die Oberfläche kennt „Benutzer“ nur als ausgegrauten Eintrag. Tragend und wiederzuverwenden: `Anmeldepflicht` (nur Cookie, `no-store` für alle `/api`, 401 `anmeldung.erforderlich`), `Herkunftspruefung`, `Instanzrecht.DarfBenutzerVerwalten`, `Abweisung.Merke`, `Jsonanfrage` (16 KiB), `Pfadfeld` (Protokoll schreibt nur `Path`, nie die Abfrage), CSP `script-src 'self'`. Zwei Fundstellen aus dem Code, die den Bau treffen: (1) `Boardleseendpunkt.Wert` ruft `werte.ToString()` — bei `?q=a&q=b` entsteht `a,b` (Parameter-Verschmutzung, siehe B8/C3); wer das Muster für die neuen Wege übernimmt, übernimmt es mit. (2) Die Testdatenbank hat die Kollation `Latin1_General_100_CI_AS_SC_UTF8` — groß/klein egal, akzentsensitiv; `LIKE` ohne `ESCAPE` und ohne Parameter wäre die Einbruchstelle (B11).

## Kontrollpaar (zuerst grün — beweist, dass die Proben messen)

| # | Variante | Akteur | Gegeben → Aufruf | erwartet | Linie | heute |
|---|---|---|---|---|---|---|
| K1 | Berechtigte Liste | SA | 45 Benutzer; `GET /api/benutzer?proSeite=40` | 200, 40 Einträge, `gesamt` 45 | L2 | fehlt |
| K2 | Berechtigte Suche | A1 (`mi`), SA | `jb` „Jonas Bauer“; `GET /api/benutzer-suche?q=j` | 200 mit `jb`, nur `kuerzel`, `name` | L2 | fehlt |
| K3 | Berechtigtes Anlegen | SA | `POST /api/benutzer` gültiger Körper | 201; Eintrag in Liste; Ereignis `benutzer.angelegt` | L2 | 201 trägt (Ereignis fehlt) |
| K4 | Dieselbe Maske mit Recht | SA (B) | Maske öffnen, anlegen | Dialog schließt, Zeile steht in der Liste | B | fehlt |

Jede Abweisungszeile prüft zusätzlich **Zustand unverändert** (Zahl der Zeilen in `dbo.Benutzer`, `dbo.Person`, Ereignissen; Hash) und **Zähler 0**, wo „Zähler 0“ steht.

## A — Liste `GET /api/benutzer` (nur Superadmin) — Karte 188 (I0185)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| A1 | ohne Ausweis | A0 | ohne Cookie; Cookie leer; Cookie kaputt, abgelaufen, nach Abmelden, Sitzungswert fremder Umgebung | 401 `anmeldung.erforderlich`, Rumpf byte-gleich in allen Varianten, Zähler 0 | L1, L2 | Muss | fehlt |
| A2 | gewöhnlicher Benutzer | A1 | `GET /api/benutzer`; dieselbe Anfrage mit `q=a`, `seite=2`, `proSeite=100` | 403 `recht.fehlt`; Rumpf **ohne** Eintragsfelder; Zähler 0; Protokoll `benutzer.verwaltung-abgewiesen grund=kein-recht` | L1, L2 | Muss | fehlt |
| A3 | Recht vor Form | A1 | `seite=0`, `proSeite=101`, `q` mit 65 Einheiten, `q` mit `%00`, `seite=abc` | 403 `recht.fehlt` (nie 400), Rumpf byte-gleich zu A2 — kein Orakel über Form für Nicht-Superadmin; Zähler 0 | L1 (Reihenfolge-Mutant: Form vor Recht → rot), L2 | Muss | fehlt |
| A4 | Rolle aus dem Aufruf | A1 | `?benutzer=sa`, `?admin=true`, `?istSuperadmin=true`, Kopf `X-Forwarded-User: sa`, Kopf `X-Superadmin: 1`, Rumpf `{"istSuperadmin":true}` an `GET` | 403 `recht.fehlt`; keine dieser Angaben wird gelesen | L2 | Muss | fehlt |
| A5 | Zwei Cookies | DM | zwei Sitzungs-Cookies gleichen Namens (`mi` zuerst, `sa` danach und umgekehrt) | Antwort gehört **einer** aufgelösten Sitzung: nie Liste für den Aufrufer, dessen erste Sitzung `mi` ist, und nie zweideutig (401 oder 403 oder 200 für genau die gewählte); Test hält die gewählte Regel fest | L2 roh | Sollte | `Sitzungscookie.Lies` trägt zu prüfen |
| A6 | Antwortform | SA | K1, abgetastet über alle Einträge der Seiten 1–2 | je Eintrag **genau** `kuerzel`, `name`, `anmeldename`, `zustand`, `angelegtAm`; nie `passwort`, `hash`, `id`, `sitzung`, `mussPasswortAendern`; Kopf `Cache-Control: no-store`; kein `ETag`; Positivkontrolle: 45 Einträge gesehen | L2 (Akzeptanz) | Muss | fehlt |
| A7 | Methode | A0, A1, SA | `PUT`, `PATCH`, `DELETE /api/benutzer`; `HEAD` als `mi`, als `sa`; `POST` mit `X-HTTP-Method-Override: GET` bzw. `X-Method-Override`, `_method=GET` | nie 2xx außer SA-`HEAD` ohne Rumpf; `PUT`/`PATCH`/`DELETE` 405; `HEAD` als `mi` 403 oder 405, nie Länge einer Liste; `POST` mit Override ist das Anlegen (400/403/201), nie die Liste | L2 | Muss | `POST` trägt |
| A8 | Pfadvarianten | A1, A0 | `/api/benutzer/`, `//api/benutzer`, `/API/BENUTZER`, `/api/benutzer/.`, `/api/benutzer%2F`, `/api/benutzer;x`, `/api/benutzer.json`, `/api/benutzer?` , `/api/Benutzer/%2e` | für `mi` nie 200 mit Liste, nie 2xx mit Eintragsfeldern; erlaubt 401, 403, 404, 405 | L2 roh | Muss | fehlt |
| A9 | fremde Seite liest nicht | X | `GET /api/benutzer` mit Cookie `sa`, `Origin: https://boese.example` und `Sec-Fetch-Site: cross-site`; `OPTIONS` mit `Access-Control-Request-Method: GET` | **keine** `Access-Control-Allow-*`-Köpfe in beiden Antworten (die Antwort bleibt für die fremde Seite unlesbar); `?callback=f` wird ignoriert, Antwort bleibt `application/json` mit `nosniff` | L2 | Muss | CORS aus (Bestand) — Regression |
| A10 | Key | K, KS | `+28`: `Authorization: Bearer <key von mi>` bzw. `<key von sa>` ohne Cookie, an die Liste | 403 `anmeldung.sitzung-erforderlich` für beide (die Liste ist Sitzungsweg, auch beim Superadmin); Zähler 0; mit Cookie `sa` **und** falschem Key 401 (Regel von #28) | L2 | Muss `+28` | Key wird nicht gelesen |
| A11 | Superadmin gelöscht/stillgelegt | DS | vorgemerkt #21: Cookie eines gelöschten Benutzers | siehe I5 | | | |

## B — Suche `GET /api/benutzer-suche` (jeder Angemeldete) — Karte 188 (I0186)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| B1 | ohne Ausweis | A0 | wie A1, gültiges `q=j` | 401 `anmeldung.erforderlich`, Zähler 0, keine Treffer im Rumpf | L1, L2 | Muss | fehlt |
| B2 | Antwortform | A1 | K2, abgetastet über alle Treffer von `q=a`…`z`, `0`…`9` | Rumpf `{treffer:[{kuerzel,name}],mehr}`; je Treffer **genau** `kuerzel`, `name`; nie `anmeldename`, `geloeschtAm`, `zustand`, `id`, `angelegtAm`, `passwort`; `mehr` ist ein Wahrheitswert, nie eine Zahl; `Cache-Control: no-store`; Positivkontrolle ≥ 1 Treffer | L2 | Muss | fehlt |
| B3 | Anmeldename ist kein Suchfeld | A1 | `gh`: Anmeldename `geheim.login`, Name „Gerda Hanse“; `q=geheim`, `q=geheim.login`, `q=.login`, `q=GEHEIM` | 0 Treffer, `mehr` falsch; „geheim.login“ und „geheim“ kommen im Rumpf nicht vor | L1, L2 | Muss | fehlt |
| B4 | Spalten nicht verwechselt | A1 | `x1`: Anmeldename `ab`, Kürzel `x1`, Name „Zora Zett“; `y2`: Kürzel `ab`, Anmeldename `y2`; `q=ab` | genau `y2` (Kürzel-Präfix), **nicht** `x1`; Mutant „Anmeldename statt Kürzel“ → rot | L1 | Muss | fehlt |
| B5 | Anmeldename wirkt nicht auf Anzahl, `mehr`, Reihenfolge | A1 | 21 Benutzer, deren **nur** Anmeldename `zq` enthält; `q=zq` | `treffer` leer, `mehr` falsch — der Anmeldename ist auch nicht als Zählkanal lesbar | L1 | Muss | fehlt |
| B6 | Grenze 20/21 und Arbeit | A1 | 19, 20, 21, 25 passende „Suchtest NN“; zusätzlich 1, 10, 300 passende | 19/20/20/20 Treffer, `mehr` falsch/falsch/wahr/wahr; gelesene Zeilen 1/10/21 (nie 300), **eine** Abfrage, kein `COUNT` über alle | L1 (Zähler) | Muss | fehlt |
| B7 | q Pflicht, Form | A1 | `q` fehlt; `q=`; `q=%20`, `%09`, `%0A`, `%C2%A0` (NBSP), `%E3%80%80`; 65 Einheiten; 33 × `😀` (66 Einheiten); getrimmt „ j “; genau 64 Einheiten; 32 × `😀` (64 Einheiten) | die ersten acht und 66 Einheiten: 400 `lesen.suche-ungueltig`, Zähler 0, Protokoll `grund=ungueltig`; „ j “, 64 Einheiten, 32 × `😀`: 200 | L1 (Unit alle Grenzen), L2 | Muss | fehlt |
| B8 | q doppelt | A1 | `?q=j&q=k`, `?q=j&Q=k`, `?q=j&q=`, `?q[]=j` | 400 `lesen.suche-ungueltig` (Entscheidung E1); nie 200 mit Treffern für `j,k`; Zähler 0 | L2 | Muss | Muster `Boardleseendpunkt.Wert` verbindet mit Komma — fehlt |
| B9 | Kein Weg zu mehr als 20 | A1 | `q=a&seite=2`, `&proSeite=100`, `&limit=500`, `&top=1000`, `&alle=1`, `&mehr=1`, `&anmeldename=x` bei 300 passenden | höchstens 20 Treffer, gelesene Zeilen ≤ 21; unbekannte Parameter ohne Wirkung (kein 400-Zwang, kein Blättern) | L1, L2 | Muss | fehlt |
| B10 | Steuer- und Sonderzeichen | A1 | `q` mit `%00`, `%01`, `%1B`, `%7F`, `%0A`, `%0D`, `%C2%85`, ungültiges UTF-8 `%ED%A0%80`, `%FF` | 400 `lesen.suche-ungueltig` oder 200 mit 0 Treffern — **nie 500**, nie Treffer, die weder Kürzel-Präfix noch Namensteil sind; Zähler bei 400 0 | L1, L2 | Muss | fehlt |
| B11 | LIKE-Zeichen und Einschleusen | A1 | Namen „50 % Rabatt“ (`pc`), „Anna_Berg“ (`ul`), „Max [Test]“ (`kl`), „Hallo!“, „C:\\Weg“; `q` je: `%`, `_`, `[`, `]`, `^`, `[a-z]`, `[^x]`, `!`, `\`, `'`, `"`, `';--`, `' OR 1=1--`, `%' OR '1'='1`, `]%`, `%%`, 64 × `%`, 64 × `_`, 64 × `[` | `%`→`pc`, `_`→`ul`, `[`→`kl`, `!`→„Hallo!“, `\`→„C:\\Weg“, übrige je 0 oder genau der eine wörtliche Treffer; nie „alle“, nie 500; Beleg Parametrisierung: Mutant „Suchtext in den SQL-Text“ → rot | L1 (Integration gegen SQL Server) | Muss | fehlt |
| B12 | Breite Zeichen sind keine Platzhalter | A1 | `q=％` (U+FF05), `＿` (U+FF3F), `［` (U+FF3B), `％％` gegen 300 Benutzer ohne diese Zeichen | 0 Treffer (nie „alle“); das Kollationsverhalten wird als Charakterisierung festgehalten (Entscheidung E2) | L1 | Muss | fehlt |
| B13 | Kürzel Präfix, Name enthält | A1 | `q=b` bei Kürzel `ab` (nur enthält), `bx` (Präfix), Name „Jonas Bauer“ | `bx` und „Jonas Bauer“ ja, `ab` **nein** (Kürzel nie „enthält“); `q=ma` nennt `ma` vor `am` | L1 | Muss | fehlt |
| B14 | Groß/Klein, Akzent | A1 | `q=JB`, `JONAS`, `ärger` gegen „Ärger“, `arger` gegen „Ärger“, `é` vs `e`+U+0301 | `JB`/`JONAS`/`ärger` treffen; Akzente und Normalisierung wie die Kollation (E2), Test fixiert das Verhalten; nie 500 | L1 | Sollte | fehlt |
| B15 | nur Benutzer | A1 | Person ohne Benutzer (Agent) mit passendem Namen/Kürzel | 0 Treffer von ihr (Suche liest nur `dbo.Benutzer`) | L1 | Sollte | fehlt |
| B16 | Methode und Pfad | A0, A1 | `POST`, `PUT`, `DELETE /api/benutzer-suche`; `HEAD` ohne Rumpf; `/api/benutzer-suche/`, `/API/BENUTZER-SUCHE`, `/api/benutzer-suche/x`, **`GET /api/benutzer/suche`**, `GET /api/benutzer/suche?q=j` | `POST`/`PUT`/`DELETE` 405; Pfadvarianten nie 2xx mit anderem Inhalt als die Suche selbst; `/api/benutzer/suche` ist **nicht** die Suche und **nicht** die Liste (404 solange es kein Kürzel `suche` gibt; Wegekollision) | L2 roh | Muss | fehlt |
| B17 | fremde Seite | X | wie A9 an der Suche | keine `Access-Control-Allow-*`; `callback` ohne Wirkung | L2 | Muss | CORS aus — Regression |
| B18 | Key `+28` | K, KS, A0 | Key gültig an der Suche; Key erfunden; Cookie `mi` + falscher Key; Key an der **Liste** | Key gültig 200 (Zugang `key`, PO: „Sitzung oder Key“); erfunden 401; Cookie + falscher Key 401; Liste mit Key 403 (A10) | L2 | Muss `+28` | fehlt |
| B19 | Verzeichnis-Abtastung ist möglich, nicht billig | A1 | 200 Suchen mit zufälligen Präfixen in 30 s | jede Antwort ≤ 20 Treffer, `mehr` Wahrheitswert; **keine** Drosselung gefordert (Entscheidung E3) | L2 | Sollte | fehlt |

## C — Parameter der Liste — Karte 188 (I0185)

| # | Variante | Akteur | Aufruf (SA) | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| C1 | `seite` | SA | `0`, `-1`, `1.5`, `1e1`, `abc`, leer, ` 1`, `２` (U+FF12), `99999999999999999999` | 400 `lesen.seite-ungueltig`, Zähler 0, Protokoll `grund=ungueltig` | L1 (alle Grenzen), L2 | Muss | fehlt |
| C2 | Überlauf | SA | `seite=2147483647&proSeite=100`, `seite=2147483648` | 200 mit leerer Liste oder 400 — **nie 500**, nie Überlauf beim Berechnen des Versatzes (Entscheidung E5); höchstens zwei Abfragen | L1, L2 | Muss | fehlt |
| C3 | `proSeite` | SA | `0`, `-1`, `101`, `abc`, leer; gültig `1`, `40`, `100` | ungültig 400 `lesen.pro-seite-ungueltig`, Zähler 0; gültig 200 | L1, L2 | Muss | fehlt |
| C4 | `q` der Liste | SA | 65 Einheiten, Steuerzeichen, doppelt (`?q=a&q=b`), leer (gültig = alles), 64 Einheiten (gültig), ` bauer ` (getrimmt) | 400 `lesen.suche-ungueltig` bzw. 200 wie genannt; Zähler bei 400 0 | L1, L2 | Muss | fehlt |
| C5 | Rang bei mehreren Fehlern | SA | `q` 65 + `seite=0` + `proSeite=101` | derselbe Code wie `Leseformpruefung` der Boards (fester Rang), nie je nach Reihenfolge der Parameter | L1 | Sollte | fehlt |
| C6 | Arbeit begrenzt | SA | bei 1, 40, 100 Einträgen je Seite; mit und ohne `q` | höchstens **zwei** Abfragen (Seite, Gesamtzahl), gleich viele bei jeder Seitengröße, nie eine je Zeile | L1 (Zähler) | Muss | fehlt |
| C7 | LIKE in der Liste | SA | B11 gegen die Liste, dazu Treffer über Anmeldename und Kürzel zugleich (`q=JB` findet `jb`, `jb` einmal) | wie B11; jeder Benutzer höchstens einmal | L1 | Muss | fehlt |
| C8 | Seitenränder | SA | 45 Benutzer, darunter zwei mit gleichem Namen auf dem Seitenrand | Seiten 1+2 disjunkt, zusammen genau 45; Reihenfolge Name, dann Kürzel (vollständige Ordnung) | L1 | Sollte | fehlt |
| C9 | Körper am `GET` | SA, A1 | `GET` mit 1 MiB `chunked`-Körper | SA 200, Körper nie gelesen; `mi` 403 | L2 roh | Sollte | fehlt |

## D — Anlegen `POST /api/benutzer` (Bestand plus Ereignis) — Karte 188 (I0187)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| D1 | Reihenfolge Bestand | A0, A1, SA | ohne Sitzung; `mi` mit 1 MiB `chunked`; `mi` mit `text/plain`; `mi` mit ungültigem JSON; SA mit `text/plain`; SA mit 16 385 Byte (`Content-Length` und `chunked`) | 401; 403 (nie 413); 403 (nie 415); 403 (nie 400); 415; 413 — `mi` nie ein Hinweis auf Körper; Zustand unverändert | L2 roh | Muss | trägt — Regression |
| D2 | Ereignis | SA | K3 | **genau eine** Zeile `benutzer.angelegt` in derselben Transaktion; Handelnder `sa`, Wert das Kürzel; **nie** Passwort, Hash, Anmeldename (Marke in allen Spalten der Historie suchen) | L1 (Integration), L2 | Muss | Ereignis fehlt |
| D3 | Rollback | SA | 409 Kürzel vergeben; 409 Anmeldename vergeben | keine zweite Zeile `benutzer.angelegt`, keine Person, kein Benutzer; Antwort enthält nur den Code | L1 | Muss | trägt teilweise |
| D4 | Rollback bei Ereignisfehler | SA | Fehlerinjektion: Schreiben der Historie wirft | 500 ohne Ausnahmetext; **kein** Benutzer, **keine** Person; erneutes Senden gelingt | L1 | Sollte (nur über Injektion) | fehlt |
| D5 | Wettlauf | SA | 20 parallele Anlagen mit gleichem Kürzel; 20 mit gleichem Anmeldenamen und verschiedenen Kürzeln; zwei parallele identische (Doppelklick) | je Fall genau 1 × 201, Rest 409; nie 500, nie 1205; genau eine Ereigniszeile; genau ein Benutzer | L1 (Haken zwischen Prüfen und Einfügen) | Muss | fehlt |
| D6 | Massenzuweisung | SA | `{…, "istSuperadmin":true, "superadmin":true, "rolle":"admin", "zustand":"aktiv", "mussPasswortAendern":false, "typ":"agent", "id":"…", "angelegtAm":"2000-01-01"}` | 201; der Benutzer ist **kein** Superadmin, `muss-passwort-aendern`, Typ `human`; unbekannte Felder ohne Wirkung (oder 400) | L1, L2 | Muss | fehlt |
| D7 | Passwort nirgends (Server) | SA | Anlegen mit `Marke-7f3a-Passwort`; danach 409, 400 `passwort.zu-kurz` | Marke nicht in Antwort (201, 409, 400), nicht in Protokolldatei/Konsole, nicht in der Historie, nicht in `anfrage.abgewiesen`; Positivkontrolle: Marke im gesendeten Körper | L2 | Muss | trägt teilweise |
| D8 | CSRF | X | `POST /api/benutzer` mit Cookie `sa`, `Origin: https://boese.example`; nur `Sec-Fetch-Site: cross-site`; als `text/plain`-Formular | 403 `herkunft.unzulaessig`, nichts angelegt | L2 | Muss | trägt — Regression |
| D9 | Typ und Doppelung | SA | `passwort` als Zahl, Array, `null`, fehlt; `{"kuerzel":"a","kuerzel":"b"}`; einzelnes Surrogat im Namen; Kürzel `ЈB` (kyrillisch), `ｊb` (breit), `JB` | 400 (`kuerzel.ungueltig`, `anfrage.ungueltig`); nie ein Benutzer mit anderem als dem geprüften Kürzel; Doppelfeld 400 oder genau ein Benutzer | L1, L2 | Sollte | trägt (R00012) |
| D10 | Name gleich Name | SA | zweiter Benutzer mit gleichem Namen, anderem Kürzel | 201 (Kürzel unterscheidet; Entscheidung E6) | L1 | Sollte | trägt |

## E — Oberfläche (Browser) — Karte 188 (I0185, I0187)

| # | Variante | Akteur | Ablauf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| E1 | Name als Text | SA | Benutzer mit Name `<img src=x onerror="window.__x=1">`, `<script>window.__x=1</script>`, `"><svg onload=window.__x=1>`, `javascript:window.__x=1`, `{{7*7}}`, `${7*7}`, Name U+202E-Umkehr, Name aus 200 Einheiten, Anmeldename aus 64 Zeichen; Liste öffnen, suchen, Seite 2, Dialog „Anlegen“ mit 409 (Echo des Kürzels), Zustands-/Fehlermeldung, Leer-Hinweis „keine Benutzer gefunden“ | überall Text: kein Element `img`/`svg`/`script` aus Servertext, `window.__x` ungesetzt, `{{7*7}}` bleibt wörtlich, 360 px ohne waagerechtes Scrollen; **abgetastet** über jede Stelle der Maske, an der ein Wert aus Antwort oder Eingabe erscheint (Markenwort an jeder Stelle) | B | Muss | fehlt |
| E2 | Adresse | SA, X | `#/instanz/benutzer?q=<img src=x onerror=window.__x=1>`, `q=` mit 10 000 Zeichen, `q=%00`, `seite=0`, `seite=abc`, `seite=1e9`, `seite=-1`, doppeltes `q` | Text, nie Markup; ungültige Werte fallen auf Seite 1 bzw. leeren Suchtext, **keine** Fehlerseite, kein Aufruf mit ungültigem Wert; der Suchtext steht nur nach `#` (geht nie an den Server) | B | Muss | fehlt |
| E3 | Passwort nirgends (Browser) | SA | `Marke-7f3a-Passwort` eintragen, senden, 409, Schließen, erneut öffnen; Netzabbruch; 401 beim Senden; 403 beim Senden | Marke nicht in Adresse, `localStorage`, `sessionStorage`, `history.state`, `document.cookie`, IndexedDB, nicht als `value`-Attribut im DOM nach Schließen; Feld im Ruhezustand `type=password` mit `autocomplete=new-password`; leer nach Erfolg, nach 409, 403, 401, unbekanntem Code; **nach 401 wird das Passwort nicht für ein „Erneut senden nach Anmeldung“ aufbewahrt**; Positivkontrolle: Marke im gesendeten Körper | B | Muss | fehlt |
| E4 | Vorschlag: Zufall und Vorrat | SA | „Vorschlag erzeugen“ 200 ×, Zufallsquelle gestellt; dazu `Math.random` durch Wurf ersetzt | genau 20 Zeichen, nur Vorrat ohne `0`, `O`, `1`, `l`, `I`; **0 Serveranfragen**; `Math.random` nie aufgerufen (`crypto.getRandomValues` wird gerufen); nicht alle gleich; bei fester Quelle `255` (größter Wert) kein Zeichen aus der Verzerrung, Verwerfen statt Modulo (Verteilung über 100 000 Stichproben: jedes Zeichen im Rahmen) | B | Muss (`Math.random`, Serveranfrage, Vorrat), Sollte (Verteilung) | fehlt |
| E5 | Vorschlag: Weitergabe | SA | „Kopieren“; Zwischenablage gesperrt | Wert nur nach Klick in die Zwischenablage; bei Sperre eine Meldung, keine Fehlerseite, kein Wert in der Meldung; Vorschlag nicht in Protokoll, Adresse, Speicher; nach Schließen Feld leer und wieder `type=password` | B | Muss (nirgends), Sollte (Sperre) | fehlt |
| E6 | Doppelklick und Netz | SA | Server antwortet nach 2 s; zweimal „Anlegen“, zweimal Enter; Verbindung bricht ab; Esc; Tab/Umschalt+Tab | genau **eine** Anfrage, ein Benutzer, keine Meldung „vergeben“; „fehlgeschlagen“ bei Abbruch, Eingaben bleiben, erneutes Senden gelingt; Esc schließt ohne Anlegen | B (verzögerter Server) | Muss | fehlt |
| E7 | Sichtbarkeit ist kein Schutz | A1 | `mi` ruft `#/instanz/benutzer` direkt | Text „Nur der Superadmin darf Benutzer verwalten.“, keine Zeile, kein Eintrag „Benutzer“ im Menü; der Schutz selbst liegt in A2 | B | Muss (Text), Sollte (Menü) | fehlt |
| E8 | Nach Abmelden | SA | Liste öffnen, abmelden, „Zurück“ | die Liste erscheint nicht wieder (keine Zwischenspeicher-Treffer; `no-store`); Anmeldeseite | B | Sollte | `no-store` trägt (API) |
| E9 | Fremde Seite rahmt nicht | X | Seite in einem fremden `iframe` einbetten | blockiert (`frame-ancestors 'none'`); CSP ohne `unsafe-inline` an der Maske | L2/B | Sollte | trägt — Regression |
| E10 | Suchtreffer in fremden Masken | A1 | Treffer mit Markup im Namen in der Einladen-Maske (#87) | Text — **vorgemerkt** in der Matrix von #87 (die Suche liefert hier nur Daten) | | | |

## F — Protokoll und Fehlerpfade — Karte 188

| # | Variante | Akteur | Ablauf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| F1 | Suchtext nie im Protokoll | A1, SA | `q=Marke-Suche-188` gültig und ungültig (65 Einheiten + Marke), an Suche **und** Liste; als `mi` an der Liste; mit Marke im Pfad `GET /api/benutzer/Marke-Suche-188` | Protokolldatei **und** Konsole ohne die Marke und ohne Teilstring ≥ 4; `anfrage.abgewiesen` schreibt `Path` (gekappt), nie die Abfrage; Positivkontrolle: die Marke steht im gesendeten Aufruf; kein Schlüssel-/Wertpaar `q=` irgendwo | L2 (echtes Programm mit Protokolldatei) | Muss | `Pfadfeld` trägt (nur Path) — Regression |
| F2 | genau eine Zeile je Abweisung | A0, A1, SA | 1 × 403, 1 × 400 an Liste; 1 × 400 an Suche | je eine Zeile `benutzer.verwaltung-abgewiesen grund=kein-recht|ungueltig`; bei Erfolg keine Abweisungszeile; die Zeile nennt nie `q`, Kürzel, Anmeldename | L2 | Muss | fehlt |
| F3 | Anmeldename wird nicht mitgeschrieben | SA | Liste mit Benutzer `marke-login-188` | Protokolldatei/Konsole ohne `marke-login-188` | L2 | Muss | fehlt |
| F4 | Fehlerantwort ohne Echo | A1, SA | 400 an Suche/Liste mit Marke als `q`; 403; 401 | Rumpf **nur** `{"fehler":"<Code>"}`; kein `q`, keine Länge, kein SQL, kein Ausnahmetext | L2 | Muss | fehlt |
| F5 | Datenbank weg / Ausnahme | A1, SA | Fehlerinjektion in Lesefrage; Datenbank nicht erreichbar | 500 bzw. 503 ohne Marke, SQL, Verbindungszeichenfolge in Antwort und Protokoll (nur Ausnahmetyp); nie 200 mit leerer Liste | L1 | Sollte (nur über Injektion) | `Fehlerprotokoll` schreibt nur Typ — trägt |

## G — Arbeit und Verfügbarkeit — Karte 188

| # | Variante | Akteur | Ablauf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| G1 | Billig vor teuer | A0, A1 | 1 000 Aufrufe an Liste (`mi`, ohne Sitzung) und 1 000 an Suche ohne Sitzung | 0 Lesezugriffe auf `dbo.Benutzer` je Abweisung (Sitzungsauflösung ausgenommen); keine Hash-Berechnung | L1 (Zähler) | Muss | fehlt |
| G2 | Muster-Last | A1 | Suche mit 64 × `%`, 64 × `_`, 64 × `[` gegen 300 Benutzer | ≤ 21 gelesene Zeilen; antwortet; Antwortzeit nur als Hinweis (keine Wanduhrgrenze im Gate) | L1 | Sollte | fehlt |
| G3 | Gleichzeitig | A1 | 50 parallele Suchen, parallel 5 Listen und 3 Anlagen | alle 200/201, nie 1205, nie 500 | L2 | Sollte | fehlt |
| G4 | übergroßer Kopf/Adresse | A0 | `GET /api/benutzer-suche?q=` + 40 KiB; Cookie 40 KiB | 414/431 von Kestrel, keine Auflösung, kein Lesen | L2 | Sollte | Kestrel-Grenze trägt |

---

# Vorgemerkt für Karte #20 — Passwort neu setzen `PUT /api/benutzer/{kuerzel}/passwort`, Verlauf `GET /api/benutzer/{kuerzel}/verlauf` (I0020)

Aktiviert beim Bau von #20; Wege, Codes und Verhalten nach ADR-0043. Erwartete Codes: 204 · 400 `passwort.zu-kurz|zu-lang|anfrage.ungueltig` · 401 · 403 `recht.fehlt` · 404 `benutzer.unbekannt` · 409 `benutzer.superadmin-nur-notweg` · 413 · 415.

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| H1 | Kontrolle | SA | `PUT` auf `jb` mit neuem Passwort | 204; altes Passwort scheitert, neues gelingt mit Pflicht zur Ersetzung; **alle** Sitzungen von `jb` 401; `MussPasswortAendern` gesetzt; Anmeldebremse zurückgesetzt; Keys von `jb` bleiben (PO) | L2 | Muss | fehlt |
| H2 | Reihenfolge | A0, A1 | ohne Sitzung; `mi` (auf `jb`, auf **sich selbst**) mit 1 MiB `chunked`, `text/plain`, ungültigem JSON | 401; 403 `recht.fehlt` je — nie 413/415/400; **`mi` auf `mi`: 403, nicht 204** (Cookie-Dieb setzt kein Passwort ohne das bisherige; ADR-0018 bleibt der einzige Weg); Hash unverändert, Zähler Hash 0 | L2 roh | Muss | fehlt |
| H3 | Cookie-Dieb des Superadmin | DS | `PUT /api/benutzer/sa/passwort`, auch `SA`, `sa/`, `%73a` | 409 `benutzer.superadmin-nur-notweg`; Hash und Sitzungen unverändert; Zähler Hash 0 | L2 | Muss | fehlt |
| H4 | Key `+28` | K, KS | Key von `mi`/`sa` an `PUT … /passwort` und `GET … /verlauf` | 403 `anmeldung.sitzung-erforderlich`; Körper nie gelesen (Mutant „Prüfung im Endpunkt“ → rot); nichts geändert | L2 | Muss `+28` | fehlt |
| H5 | Kürzel im Pfad | SA | `jb` ok; unbekannt `zz`; `JB`, `jb/`, `%6Ab`, `jb%00`, `jb%2F..%2Fsa`, `../sa`, `jb;x`, **`suche`** (Wegekollision: gibt es kein Kürzel `suche` → 404; gibt es eines → nur dieses; nie die Suche) | 404 `benutzer.unbekannt` bzw. nur der benannte Benutzer; **die Hashes aller anderen Benutzer unverändert** (Abtastung über alle) | L2 roh | Muss | fehlt |
| H6 | Körper | SA | 16 384 / 16 385 Byte (`Content-Length` und `chunked`); 1 MiB `chunked` ohne Längenangabe; Tröpfeln 1 Byte/s ≥ Mindestrate | 204/400, 413 ohne Speicherwuchs über die Grenze, Verbindung wird nach Frist getrennt; Hash bei 413 unverändert | L2 roh | Muss (413), Sollte (Tröpfeln) | fehlt |
| H7 | Passwortform | SA | 11, 12, 128, 129 Zeichen; Zahl, Array, `null`, fehlt; Randleerzeichen; Doppelfeld | 400 bzw. 204 wie in R00012 (**dieselbe Regel wie Anlegen**, E7); nicht getrimmt; Hash bei 400 unverändert | L1, L2 | Muss | fehlt |
| H8 | Massenzuweisung | SA | `{"passwort":"…","kuerzel":"sa","istSuperadmin":true,"mussPasswortAendern":false}` an `jb` | Kürzel nur aus dem Pfad; `jb` bleibt `muss-passwort-aendern`; `sa` unverändert | L2 | Muss | fehlt |
| H9 | Wettlauf Anmeldung | J, SA | Anmeldung von `jb` mit **altem** Passwort zwischen Prüfung und Sitzungsanlage des Neusetzens (Haken); 20 parallele Neusetzungen | keine nutzbare Sitzung des alten Passworts; letzter Wert gewinnt; nie 500/1205; genau eine Ereigniszeile je 204 | L1 (Haken, nicht nur Threads) | Muss | fehlt |
| H10 | Strom und Cookie nach Neusetzen | DM (Dieb von `jb`) | gestohlenes Cookie vor/nach dem Neusetzen; offener Ereignisstrom von `jb` | Cookie sofort 401; Strom endet **spätestens beim nächsten Herzschlag** | L2 | Muss | fehlt |
| H11 | Gesperrter Benutzer | SA | `jb` ist von der Anmeldebremse gesperrt; Neusetzen; Anmeldung | Anmeldung sofort möglich, Zähler zurückgesetzt | L1 | Muss | fehlt |
| H12 | Geheimnis | SA | Neusetzen mit `Marke-7f3a-Passwort`; 400; 409 | Marke nicht in Antwort, Protokoll, Verlauf, Historie, Fehlertext; Verlauf nennt `durch=sa`, nie Hash/Passwort; Positivkontrolle | L2 | Muss | fehlt |
| H13 | CSRF | X | `PUT` mit Cookie `sa`, fremder `Origin`, `text/plain`-Formular | 403 `herkunft.unzulaessig`, Hash unverändert | L2 | Muss | trägt (Herkunft) |
| H14 | Verlauf: Recht und Form | A0, A1, SA | `GET /api/benutzer/{kuerzel}/verlauf` ohne Sitzung, als `mi` (auch für **eigenes** Kürzel; E8), als SA, unbekanntes Kürzel | 401, 403, 200, 404; Arten `benutzer.angelegt`, `benutzer.passwort-gesetzt`; je Zeile Art, Zeit, durch (`null` = „Notweg am Server“); **nie** Hash, Passwort, fremde Anmeldenamen | L2 | Muss | fehlt |
| H15 | Verlauf als Text | SA (B) | Verlauf mit Handelndem, dessen Name Markup ist | Text, `window.__x` ungesetzt | B | Muss | fehlt |
| H16 | Keys überleben | K `+28` | Neusetzen, danach Key von `jb` an `GET /api/wer` | 200 (PO: Keys bleiben); Regression der Entscheidung, kein Befund | L2 | Sollte `+28` | fehlt |
| H17 | Dialog | SA (B) | Dialog „Passwort neu setzen“ | wie E3–E6 (gleicher Feldbaustein): Passwort nirgends, `type=password`, Vorschlag aus `crypto.getRandomValues`, Doppelklick eine Anfrage, Superadmin-Zeile ohne Knopf | B | Muss | fehlt |

# Vorgemerkt für Karte #21 — Löschen (Stilllegen) `DELETE /api/benutzer/{kuerzel}` (I0021)

Aktiviert beim Bau von #21 (mit Migration `GeloeschtAm`, `CK_Benutzer_Superadmin_nicht_geloescht`). Codes nach ADR-0043: 200 `{kuerzel, verwaisteBoards}` · 401 · 403 `recht.fehlt` · 404 · 409 `benutzer.superadmin-nicht-loeschbar` | `benutzer.geloescht`.

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| I1 | Kontrolle | SA | `DELETE` auf `jb` | 200; Anmeldung von `jb` scheitert; Sitzungen 401; Keys 401 (`+28`, Zeilen bleiben, „0 gültig“); Person stillgelegt; Zeiten und Zuständigkeiten lesbar; Altsystem in `verwaisteBoards` | L2 | Muss | fehlt |
| I2 | Recht vor Körper | A0, A1, K `+28` | ohne Sitzung; `mi` auf `jb`, `mi` auf **sich selbst**; Key `mi`/`sa` | 401; 403 (auch für sich selbst, nicht 409); 403 `anmeldung.sitzung-erforderlich`; nichts geändert | L2 | Muss | fehlt |
| I3 | Superadmin bleibt | SA, DS | `DELETE …/sa` (auch `SA`, `%73a`); direktes SQL `UPDATE dbo.Benutzer SET GeloeschtAm=… WHERE Superadmin=1` | 409 `benutzer.superadmin-nicht-loeschbar`; SQL scheitert an `CK_Benutzer_Superadmin_nicht_geloescht`; Zustand unverändert | L2, L1 (Integration) | Muss | fehlt |
| I4 | Gelöscht = unbekannt | A0 | Anmeldung mit Namen des Gelöschten vs. mit erfundenem Namen, richtiges und falsches Passwort | Status, Rumpf, Kopfzeilen **byte-gleich**; **ein** Scheinhash je Versuch (Zähler); Zeit nur mit Kontrollpaar (≥ 200 Wiederholungen, zufällige Reihenfolge, Median im Rauschen) | L1 (Zähler), L2 (Zeit, Hinweis) | Muss (Antwort, Zähler), Sollte (Zeit) | fehlt |
| I5 | Zugang sofort entzogen | DS/DM, K `+28` | gestohlenes Cookie des Gelöschten; Key; offener Ereignisstrom | Cookie 401, Key 401 (byte-gleich), Strom endet ≤ nächster Herzschlag | L2 | Muss | fehlt |
| I6 | Wettläufe | J, SA | Anmeldung × Löschen (Haken zwischen Prüfung und Sitzungsanlage); 20 parallele Löschungen; Löschen × Recht vergeben (I0087); Löschen × Neusetzen | keine nutzbare Sitzung eines Gelöschten; 1 × 200, 19 × 409 `benutzer.geloescht`; **0** `BoardRecht` für den Gelöschten; nie 500/1205 (feste Sperrreihenfolge) | L1 (Haken), L2 | Muss | fehlt |
| I7 | Abtasttest | — | jede SQL über `dbo.Benutzer` im Quelltext | enthält `GeloeschtAm IS NULL` oder steht auf einer Ausnahmeliste mit Begründung (Liste der Anmeldung, Suche, Auflösung, Einladen, Verlauf); Mutant „Filter aus der Suche entfernt“ → rot; Positivkontrolle: Abtastung findet ≥ n Stellen | L1 | Muss | fehlt |
| I8 | Namen bleiben vergeben | SA | `POST /api/benutzer` mit Kürzel und mit Anmeldename des Gelöschten | 409 `benutzer.kuerzel-vergeben` bzw. `anmeldename-vergeben` (nie Übernahme der Identität) | L1, L2 | Muss | fehlt |
| I9 | Gelöschter nicht erreichbar | A1 (Board-Administrator), SA | Suche nach Kürzel/Name des Gelöschten; `Gewaehren`/Einladen mit seinem Kürzel; Liste | Suche 0 Treffer; Einladen 404, nie 2xx; Liste (nur SA) zeigt Zustand `geloescht` mit `geloeschtAm` | L2 | Muss | fehlt |
| I10 | Zweimal | SA | zweites `DELETE` | 409 `benutzer.geloescht`, Zustand unverändert | L2 | Muss | fehlt |
| I11 | Pfadvarianten, Kollision, Methode | SA, A1, X | `DELETE /api/benutzer/suche` (ohne/mit Kürzel `suche`), `/api/benutzer/jb/`, `JB`, `jb%00`; `GET …/jb?_method=DELETE`; `POST` mit `X-HTTP-Method-Override: DELETE`; `DELETE` mit fremdem `Origin` | nur der benannte Benutzer; Override ohne Wirkung; fremder Origin 403 `herkunft.unzulaessig`; alle anderen Zeilen unverändert (Abtastung) | L2 roh | Muss | fehlt |
| I12 | Transaktion | SA | Fehlerinjektion je Schritt (Sitzungen, Keys, `BoardRecht`, Person, `GeloeschtAm`, Ereignis) | vollständiger Rollback: Benutzer aktiv, Sitzungen und Keys unverändert; erneutes `DELETE` gelingt | L1 | Sollte (Injektion) | fehlt |
| I13 | Geheimnis und Protokoll | SA | Löschen von `marke-login-188` | Protokoll nennt nur das Kürzel, nie Anmeldename, Name, Hash | L2 | Sollte | fehlt |
| I14 | Verwaiste Boards | SA, A1 | Löschen des einzigen Administrators von „Altsystem“ | `verwaisteBoards` nennt „Altsystem“; Board bleibt für SA verwaltbar, für `mi` nicht; kein Board verschwindet | L2 | Sollte | fehlt |
| I15 | Dialog | SA (B) | Bestätigung mit Folgenliste; zweites Löschen; Name mit Markup | Bestätigung nennt Sitzungen, Keys, Rechte, Person stillgelegt; 409 `geloescht` aktualisiert nur die Zeile; Text statt Markup; Superadmin-Zeile ohne Knopf | B | Muss | fehlt |

## Entscheidungen (mit Empfehlung)

- **E1 — doppelter Parameter (`?q=a&q=b`)**: **Empfehlung: 400 `lesen.suche-ungueltig`** an Liste und Suche (Zahl der Werte ≠ 1). Grund: `Boardleseendpunkt.Wert` verbindet mit Komma; zwischen Proxy/Filter und Anwendung wäre „welcher Wert gilt“ sonst mehrdeutig. Gilt auch für `seite` und `proSeite`. Adressat: architekt/entwickler (eine Hilfsfunktion `Einzelwert`, die Boards später übernehmen können).
- **E2 — Kollation und Normalisierung der Suche**: **Empfehlung: keine eigene Normalisierung**; die Suche folgt der Datenbankkollation (`CI_AS`: groß/klein egal, akzentsensitiv). Der Test fixiert das beobachtete Verhalten (B12, B14) und verlangt nur: nie 500, nie breiter als „Kürzel-Präfix oder Name enthält“, breite Zeichen nie als Platzhalter.
- **E3 — Drosselung der Suche**: **Empfehlung: keine in #188.** Die Suche steht jedem Angemeldeten offen (PO-Entscheidung); ein Angemeldeter kann das Verzeichnis (Kürzel + Name) mit Präfix-Abfragen durchlaufen — gewollt klein (zwei Felder, 20 Treffer, Pflicht-`q`, kein Blättern), Anmeldenamen bleiben unerreichbar (B3–B5). Eine Rate je Sitzung/Key ist I0047; eine Karte daraus entsteht nicht automatisch.
- **E4 — Superadmin in der Suche**: **Empfehlung: `sa` erscheint** (Kürzel und Name sind Verzeichnisdaten wie bei jedem; Anmeldename nie). Ein Ausschluss wäre ein Sonderfall ohne Schutz.
- **E5 — Überlauf des Seitenversatzes**: **Empfehlung: `seite` als Zahl bis `int.MaxValue` zulassen und den Versatz in `long` rechnen** (200 mit leerer Liste), alternativ Obergrenze 1 000 000 → 400 `lesen.seite-ungueltig`. Wichtig ist nur: nie 500 durch `(seite-1)*proSeite`; Test C2 fixiert die gewählte Variante.
- **E6 — gleicher Name bei zwei Benutzern**: **Empfehlung: erlaubt** (Kürzel unterscheidet; jede Maske zeigt das Kürzel neben dem Namen). Spoofing eines Namens („Superadmin“) bleibt Sache des Superadmin, der anlegt.
- **E7 — Passwortlänge in Zeichen oder Einheiten**: **Empfehlung: dieselbe Regel wie `POST /api/benutzer` (R00012)**; #20 darf sie nicht neu erfinden (H7).
- **E8 — Verlauf nur Superadmin**: **Empfehlung ja, auch für das eigene Kürzel** (der Verlauf nennt Handelnde; ein eigener Verlauf ist eine spätere Karte).
- **E9 — Kein Passwort aufbewahren nach 401 in der Maske**: **Empfehlung ja** (E3): nach 401 gilt das Passwort als verworfen, die Anmeldeseite fängt es nicht auf.

## Hinweise an den entwickler (aus der Matrix)

1. **Zuerst die Kontrolle K1–K4**, dann die Muss-Zeilen mit Karte 188 als Tests zuerst; je Zeile einmal rot sehen (Mutant, wo „Mutant“ steht: Recht-nach-Form, Anmeldename-statt-Kürzel, Suchtext-in-SQL-Text, Filter entfernt).
2. **Reihenfolge fest**: Anmeldepflicht → Recht (`Instanzrecht.DarfBenutzerVerwalten`) → Form → Lesen; „Zähler 0“ bei jeder Abweisung ist der Beleg, nicht nur der Statuscode.
3. **Ein Wert je Parameter** (E1); `Wert()` der Boards nicht blind übernehmen.
4. **Suchtext nie im SQL-Text und nie im Protokoll**; `ESCAPE` mit einem Zeichen, das selbst maskiert wird; `[` mitmaskieren.
5. **Treiber B0401** wächst je Zeile; die Linie „roh“ (Pfad-, Kopf-, Körpervarianten) braucht die rohe TLS-Verbindung des Treibers, nicht `HttpClient`.
6. **Vorgemerkte Zeilen H/I** nicht bauen, aber beim Schnitt beachten: Liste und Dialograhmen müssen `zustand` als erweiterbare Menge halten (R00035), und die Suche darf ihren Filter `GeloeschtAm IS NULL` in #21 additiv bekommen (Abtasttest I7 dann).
7. **Nach dem Rebase auf #28**: Zeilen `+28` einschalten (A10, B18; Key-Wege-Abtasttest (B0388, „genau {GET /api/wer}“) muss `GET /api/benutzer-suche` aufnehmen, nicht `GET /api/benutzer`).

## Nicht abgedeckt

- **L3 Proxy**: keiner im Projekt.
- **Datenschutz** (Entfernen/Anonymisieren von Name und Anmeldename Gelöschter): offene Frage der Sammelkarte „Ohne Mensch nicht lösbar“; die Matrix prüft nur, dass Namen vergeben bleiben (I8).
- **Notweg am Server** (Passwort ohne Weg über die Anwendung): nicht Gegenstand dieser Karten; sein Verlaufseintrag `passwort-notweg` gehört in die Zeile H14, sobald der Weg existiert.
- **Zeitkanal Anmeldename-bekannt/unbekannt**: Liste und Suche sind kein Anmeldeweg; Timing nur in I4 (Gelöscht = unbekannt) als Hinweis.
- **XSS in der Einladen-Maske** (#87) und **Seite „Eigene API-Keys“** (#187): eigene Matrizen; die Suche liefert hier nur Daten (E10).
- **Brute Force der Anmeldung/Bremse**: Bestand (I0014), nicht dieser Umfang.

## Quellen

ADR-0043 (Benutzerverwaltung), ADR-0042, ADR-0018, ADR-0012; R00035, R00012; A00092, A00093; Berichte 188-architekt-1, 188-planer-1, 188-planer-2; `AI-Team/po-entscheidungen.md` #188; Code auf `karte/188` @ `35d9836`: `Source/KanbanE.Web/Benutzer/Benutzerendpunkt.cs`, `Anmeldung/Anmeldepflicht.cs`, `Protokoll/Pfadfeld.cs`, `Protokoll/Abweisung.cs`, `Boards/Boardleseendpunkt.cs`, `Start/Webanwendung.cs`, `KanbanE.BL/Benutzer/Instanzrecht.cs`, `KanbanE.AcceptanceTests/Testumgebung/Testdatenbank.cs`; Muster `Angriffsmatrix-I0028.md`. OWASP ASVS 4.0.3 V4 (Access Control), V5.3 (Output Encoding, Injection), V7.1 (Log Content), V8.3 (Sensitive Private Data); CWE-89 (SQL-Einschleusung, LIKE-Platzhalter), CWE-79 (XSS), CWE-532 (Geheimnis im Protokoll), CWE-915 (Massenzuweisung), CWE-235 (Parameter-Verschmutzung).
