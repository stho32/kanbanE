# Angriffsmatrix I0102 / I0103 — Beschreibung als Markdown lesen und über `PATCH /api/aufgaben/{guid}` ändern (neue Senke für Fremdtext, neuer schreibender Weg mit Recht „bearbeiten auf mindestens einem Board“, Körpergrenze, Stand, Historie, Meldung je Board)

**Karte**: #102 (I0102 Lesen; I0103 mit F0003 API und F0004 Fenster) · **Anforderung**: [R00043](../../Anforderungen/R00043-beschreibung-lesen-und-bearbeiten.md) · **Grundlage**: ADR-0048 (Entscheidungen 3, 4, 6, 7, 8; Festlegungen 3, 4, 6, 7, 8), ADR-0030 (Renderer, Belegliste, Schreibabstand Nr. 7, Reihenfolge Nr. 2), A00083, X00013, A00099, A00100, WBS B0485–B0503, Berichte `102-planer-1` (G3–G7, G9–G11), `102-product-owner-1`; Muster `Angriffsmatrix-I0099.md`
**Stand**: `karte/102` @ `67c6977` (vor dem Bau) · **Verfasst**: security-reviewer, Lauf 102-security-reviewer-1, 2026-12-02
**Zweck**: Abnahme für den Bau. Jede **Muss**-Zeile baut der entwickler als Test zuerst (jede war einmal rot); „je Variante“ heißt: die ganze Aufzählung ist ein Testfall. **Sollte** hält nichts auf. Muss ist nur, was eine Zugriffsgrenze umgeht, durch fremden Text Code ausführt oder Fremdes lädt, Inhalt ins Protokoll bringt, einen Stand still überschreibt, wo die Anforderung es verbietet, oder Last ohne Grenze bindet. Eine Spalte „heute“ entfällt (nichts gebaut); wo der Bestand eine Zeile schon trägt, steht **Regression** und der Beleg.

## Schutzziel

1. **Fremder Text ist Text**: Die Beschreibung (jeder mit `bearbeiten`, Agenten mit Sitzung, später mit Key) führt im Fenster nie Skript aus, setzt nie ein Attribut außer `href`/`target`/`rel` der festen Liste, lädt nichts nach (kein `img`, keine fremde Anfrage) und erzeugt nur Elemente aus der Liste von A00083. Unsichtbares gibt es nicht: HTML-Kommentare erscheinen als Text (PO 2026-12-02).
2. **Eine Senke**: Renderer-Ausgabe gelangt nur über **eine** Funktion in **einer** Datei in die Seite, die Info-Bereich und Fenster teilen; sie nimmt **Rohtext**, nie HTML.
3. **Links nur nach `http(s)://rechner`** mit `target="_blank"` und `rel="noopener"`; jede andere Adresse ist Text.
4. **Ändern nur mit Recht**: `bearbeiten` (Stufe ≥ Bearbeiten) auf mindestens einem **nicht gelöschten** Board der Aufgabe oder Superadmin. Nicht sichtbar = unbekannt (404, byte-gleich, in **jeder** Körpervariante), sichtbar ohne Recht = 403. Die GUID ist kein Recht; `darfBearbeiten` in der Leseantwort ist **Anzeige**, nie Grenze.
5. **Ein Ausweis ist kein Recht an diesem Weg**: ohne Sitzung 401, Key 403 `anmeldung.sitzung-erforderlich` (bis I0031), Passwortpflicht 403, fremde Herkunft 403 — alle vor Körper und Datenbank.
6. **Körper begrenzt**: höchstens 256 KiB gelesen (Content-Length und chunked), nie mehr gepuffert; Form, Typ, unbekannte und doppelte Felder sind 400; Text höchstens 20 000 Codepunkte, kein U+0000, keine unpaarigen Ersatzzeichen — dieselbe Zählung in Browser und Server.
7. **Kein stilles Überschreiben gegen die Regel**: mit `version` gewinnt nie ein veralteter Stand, auch nicht im Wettlauf; Abweisungen schreiben nichts.
8. **Inhalt bleibt aus Protokoll, Meldung und Speicher**: nie der Text im Protokoll (nur Aufgabe, Feld, Stand, Länge), die Meldung trägt nur die Kennung, Historie verweist per Primärschlüssel; ein Entwurf liegt nie im Browserspeicher.
9. **Verfügbarkeit**: ein Weg ohne Konto bindet weder Datenbank noch Speicher; die Darstellung jeder zulässigen Beschreibung braucht Rechenzeit und Elemente linear in der Eingabe.

## Akteure und Linien

| Kürzel | Wer |
|---|---|
| A0 | ohne Ausweis (Netz) |
| MI | `mi`, `bearbeiten` auf „Entwicklung“, kein Recht auf „Personal“ — Hauptakteur |
| JB | `jb`, auf „Entwicklung“ nur `eingeladen`, auf „Personal“ kein Recht |
| AD | `ad`, `Administrator` nur auf „Personal“ (Testumgebung) — Kontrolle für „Stufe ≥ Bearbeiten“ |
| SA | `sa`, Superadmin — Kontrolle |
| PW | Benutzer unter Passwortpflicht |
| K / KS | Besitzer oder Dieb eines Keys von `mi` / `sa` |
| X | fremde Seite im Browser von `mi` (Cookie vorhanden; Cookie ist `SameSite=Lax`, `HttpOnly`, `Secure`) |
| AG | Agent oder Mensch, der eine **feindliche Beschreibung** schreibt (hat `bearbeiten`) |

**Testwelt** (wie R00043/Angriffsmatrix-I0099): Boards „Entwicklung“, „Personal“, „Archiv“ (danach gelöscht). **T1** `entwicklung#1` nur auf „Entwicklung“; **T2** auf „Entwicklung“ **und** „Personal“; **T3** „Gehalt prüfen“ nur auf „Personal“; **T4** nur auf gelöschtem „Archiv“ (`mi` hatte dort `bearbeiten`); **T5** ohne Platz; **U** Kennung, die es nicht gibt. Zweitplatzierungen stellt die Testumgebung her (I0129 fehlt).
**L1** in-process: Unit (`Beschreibungspruefung`, Zähler im Browser-Modul unter Node, Renderer unter Node), Integration gegen SQL Server mit **Zählern** (Abfragen je Aufruf, gelesene Körperbytes am Lesestrom, `MeldenAsync` am aufzeichnenden Verteiler) und **Haken** zwischen zwei Schritten; Architekturtest `HtmlSenkenTests`. **L2** echtes Programm über den API-Treiber, für Pfad-, Kopf- und Übertragungsvarianten die **rohe** TLS-Verbindung (`HttpClient` fasst chunked, doppelte Köpfe und Tröpfeln zusammen). **B** Browser (Playwright, headless) gegen die echte Instanz; Beobachtungen: `window.__x`, Zähler `ApiAnfragen`, Anfragen an fremde Ursprünge (`page.on('request')`), Elementzählung je Typ, `dialog`-Zuhörer. **L3** Proxy: nicht abgedeckt (keiner im Projekt). Kein Weg gegen Produktion oder fremde Systeme.
**Marken**: Beschreibung `Marke-Beschreibung-102`, Markup `<img src=x onerror="window.__x=1">`. Positivkontrolle bei jeder Marken-Suche: die Marke steht nachweislich im gesendeten bzw. gelesenen Wert.

## Bestand, auf dem die Matrix steht (am Code begründet bzw. geprobt)

- **Renderer** `markdown.js` (geprobt unter Node 2026-12-02 an `67c6977`, Probe nicht committet): die Fremdzeilen aus K2 sowie `"`/`'`-Ausbruch im `href`, `user@`-Rechner, `\`, U+202E in der Adresse, `https://a.example/<script>`, verschachtelte Links und Markup in Tabellenzellen ergeben nur Text oder `a href="https://…" target="_blank" rel="noopener"`; 21 pathologische Eingaben mit 20 000 UTF-16-Einheiten (Sterne, Unterstriche, `[`, `[a](`, Backticks, Zitate, Überschriften, Zäune, wechselnde Listen, 2 000 Listenzeilen mit Einrückung bis 30, Tabellenköpfe ohne Trennzeile) je unter 20 ms, Elemente ≤ Eingabezeichen, Ausgabe ≤ 12,5 × Eingabe; Verdopplung 20 000 → 40 000 kostet Faktor 1,1–2,2 (linear). **Tabelle 50 Spalten × 100 Zeilen** (plus Kopf = 5 050 Zellen) überschreitet `MAX_ZELLEN = 5000` und bleibt **ganz als Text** — siehe Entscheidung E7.
- **CSP** setzt jede Antwort: `default-src 'self'; script-src 'self'; object-src 'none'; base-uri 'none'; frame-ancestors 'none'; img-src 'self'` und `nosniff` (`Webanwendung.cs:88–94`) — die zweite Schranke, die X00013 noch als „offen“ führt, ist da (X00013 nachziehen, architekt).
- **Senkenwächter** `HtmlSenkenTests.R9` (Regex über `wwwroot/*.js`: `innerHTML`, `outerHTML`, `insertAdjacentHTML`, `createContextualFragment`, `DOMParser`, `parseFromString`, `setHTMLUnsafe`, `srcdoc`, `document.write`, `location =`, `.href =`, `window.open(`, `setAttribute('href')`); heute einzige Renderer-Zeile `info-bereich.js:116`.
- **Herkunftsprüfung** ist globale Middleware vor der Anmeldepflicht (`Webanwendung.cs:99`): jede nicht lesende Methode mit fremdem `Origin` oder `Sec-Fetch-Site: same-site|cross-site` → 403 `herkunft.unzulaessig`; `PATCH` ist damit **ohne eigenen Code** geschützt.
- **Anmeldepflicht**: ein neuer Weg ist ohne `.AuchMitKey()`/`.AuchBeiPasswortpflicht()` für Key und Pflicht standardmäßig zu.
- **Körperlesen** `Jsonanfrage.LiesBegrenztAsync(anfrage, ct, grenze)`: Content-Length > Grenze → `null` ohne Lesen; chunked liest höchstens Grenze + 1 Byte; `MaxRequestBodySize` je Anfrage; Vorbild `BoardInfoEndpunkt` (128 KiB, 408 bei Mindestrate, `Connection: close` bei 408/413).
- **Falle im Bestand**: `Jsonanfrage.Textfeld` liefert `null` für „fehlt“, „kein Text“ **und** „einzelnes Ersatzzeichen“ — wer es für `beschreibung` nimmt, macht aus `5`, `null`, `[]` und `"\ud83d"` ein „bleibt“ (200 ohne Änderung) statt 400 (Zeilen C6, D2).
- **Strom**: `EreignisstromEndpunkt.BildeMeldung` reicht nur eine feste Liste von Arten durch und schreibt `{id, art, board, zeit}` — `aufgabe.geaendert` fehlt dort und die Kennung der Aufgabe auch (Zeile F4).
- **Historie**: `dbo.AufgabeEreignis.NeuerWert NVARCHAR(MAX)`, `BenutzerId`, `PersonId` als Zahl — trägt 80 000 Byte ohne Abschneiden.

## Kontrollpaar (zuerst grün — beweist, dass die Proben messen)

| # | Variante | Akteur | Aufruf | erwartet | Linie |
|---|---|---|---|---|---|
| K1 | Berechtigtes Ändern | MI | `PATCH /api/aufgaben/<T1>` `{"beschreibung":"## Plan","version":1}`, Sitzung, `Content-Type: application/json`, ohne `Origin` | 200, Leseantwort mit `beschreibung` „## Plan“, `version` 2, `darfBearbeiten: true`; eine Historienzeile; eine Meldung an „Entwicklung“ | L1, L2 |
| K2 | Recht über ein Board von zweien | MI | `PATCH <T2>` (zusätzlich auf „Personal“) | 200; je eine Meldung an „Entwicklung“ **und** „Personal“ | L1, L2 |
| K3 | Administrator zählt als Bearbeiter | AD | `PATCH <T2>` | 200 (Stufe `Administrator` ≥ `Bearbeiten`) | L2 |
| K4 | Superadmin | SA | `PATCH <T3>`, `PATCH <T5>` (ohne Board) | 200; bei T5 **keine** Meldung (kein Board) | L1, L2 |
| K5 | Fenster zeigt gerendert | MI (B) | T1 mit K1-Beschreibung aus R00043 öffnen | `h3`/`table`/`ul>li>ul`/`pre>code`/`strong`/`a[href="https://example.org/"]`; Positivkontrolle für alle B-Zeilen: Elementzählung findet sie | B |
| K6 | Gleich lange Zeichenketten zählen gleich | MI | 20 000 × „😀“ im Feld und als `😀` im Körper | Zähler „20 000 von 20 000“, Speichern frei, Server 200 | L1, B |

Jede Abweisungszeile prüft zusätzlich **Zustand unverändert** (`dbo.Aufgabe.Version`, `GeaendertAm`, `dbo.AufgabeBeschreibung`, Zeilenzahl `dbo.AufgabeEreignis`) und **Meldungen 0** am aufzeichnenden Verteiler; „Zähler 0“ heißt zusätzlich keine Abfrage auf `Aufgabe`/`Platz`/`Board`.

## A — Ausweis, Herkunft, Reihenfolge, Methode, Pfad — F0003 (G5)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S |
|---|---|---|---|---|---|---|
| A1 | ohne Ausweis | A0 | `PATCH` mit gültigem Körper an `<T1>`, `U`, `abc`: kein Cookie, leer, kaputt, abgelaufen, nach Abmelden | 401 `anmeldung.erforderlich`, Rumpf und Köpfe byte-gleich in allen Varianten, Zähler 0, kein Byte des Körpers gelesen (Lesestrom-Zähler) — **Regression** (Kette) | L1, L2 | Muss |
| A2 | Key an diesem Weg (bis I0031) | K, KS | `Authorization: Bearer <key mi>` bzw. `<key sa>`, ohne Cookie, an `<T1>`, `<T3>`, `U`, `abc`, mit gültigem und mit 1-MiB-Körper | 403 `anmeldung.sitzung-erforderlich`, byte-gleich in allen, Zähler 0, Körper ungelesen; der Weg trägt **nicht** `.AuchMitKey()` (Abtasttest „Key-Wege“; Mutant → rot). Mit I0031: Rechte des Key-Benutzers, B-Zeilen neu fahren | L1, L2 | Muss |
| A3 | Key + Cookie gemischt | K | Cookie `jb` + Key von `sa`; Cookie `mi` + falscher Key | nie 200 für `jb` über den Key von `sa`; nie Rückfall auf das Cookie bei falschem Key (401/403 wie A2) — **Regression** | L2 | Muss |
| A4 | Passwortpflicht | PW | `PATCH <T1>` mit Sitzung | 403 `passwort.wechsel-erforderlich`, Zähler 0, Körper ungelesen; kein `.AuchBeiPasswortpflicht()` (Mutant → rot) — **Regression** | L1, L2 | Muss |
| A5 | Fremde Herkunft (G5) | X, MI | Sitzung `mi` + je: `Origin: https://boese.example`; `Origin: null`; `Origin` mit anderem Port; `Origin: http://<eigener Host>` (Schema falsch); `Origin: https://<eigener Host>.boese.example`; ohne `Origin` + `Sec-Fetch-Site: cross-site`; ohne `Origin` + `same-site` | 403 `herkunft.unzulaessig` in allen, **vor** Anmeldung und Körper (auch ohne Cookie 403, nicht 401), nichts geschrieben; Kontrollpaar: ohne `Origin` und ohne/mit `Sec-Fetch-Site: same-origin`/`none` → 200 (Skript des Nutzers, US-2) — **Regression** (globale Middleware) | L2 | Muss |
| A6 | Einfache Anfrage ohne Preflight | X | `POST`/`PATCH` mit `Content-Type: text/plain` bzw. `application/x-www-form-urlencoded`, Körper `{"beschreibung":"x"}` | 415 `anfrage.kein-json` (bzw. 403 Herkunft vorher) — nie 200; kein `Access-Control-Allow-*` an `OPTIONS /api/aufgaben/<T1>` | L2 | Muss |
| A7 | Reihenfolge fest | A0, K, PW, MI | jeweils mit `abc` als Kennung und 1-MiB-Körper | ohne Ausweis 401, Key 403, PW 403 — nie 400/413/415 vor dem Ausweis; erst mit Sitzung: `abc` → 400 `aufgabe.ungueltig` **ohne** den Körper zu lesen; Mutant „Körper vor Kennung“ → rot | L1, L2 | Muss |
| A8 | Methode und Überschreiben | MI | `PUT`, `DELETE`, `POST` an `/api/aufgaben/<T1>`; `POST` mit `X-HTTP-Method-Override: PATCH`, `X-Method-Override`, `?_method=PATCH`; `GET` mit Körper | 405 (bzw. Bestand), **nichts geschrieben**; Override ohne Wirkung; `GET` bleibt Lesen (Körper ungelesen) | L2 roh | Muss |
| A9 | Pfadvarianten | A0, MI | die Liste aus Angriffsmatrix-I0099 A7 (`//api/…`, `/API/AUFGABEN/…`, `…/<T1>/`, `…/<T1>.json`, `…/<T1>%2f`, `…/<T1>%00`, `/api/./aufgaben/…`, `/api/boards/x/../../aufgaben/<T1>`) mit `PATCH` | ohne Ausweis nie 2xx, nie Schreiben (Zähler 0); mit Ausweis an `<T3>`: nie Schreiben, jede auflösende Variante = die 404 aus B1 | L2 roh | Muss |
| A10 | Antwortköpfe | MI | 200, 400, 403, 404, 409, 413 | `Cache-Control: no-store`, `Content-Type: application/json`, `nosniff`; kein `ETag`/`Last-Modified`; Rumpf der Fehler nur `{"fehler":"<code>"}` ohne Echo von Text, Länge oder Kennung | L2 | Muss |

## B — Recht und IDOR über die GUID — F0003, I0102 (G3)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S |
|---|---|---|---|---|---|---|
| B1 | Nicht sichtbar = unbekannt, in jeder Körpervariante | MI | `PATCH <T3>`, `PATCH U`, `PATCH <T4>` (nur gelöschtes Board, auf dem `mi` `bearbeiten` hatte), `PATCH <T5>`, `<T3>` in Großbuchstaben — je mit (a) gültigem Körper, (b) 20 001 Zeichen, (c) `version: 99`, (d) unbekanntem Feld, (e) `beschreibung: 5`, (f) leerem Objekt `{}`, (g) Text gleich dem gespeicherten von T3 | **Für jede Körpervariante** ist die Antwort an `<T3>`, `<T4>`, `<T5>` byte-gleich zur Antwort an `U` (gleicher Status, gleiche Köpfe außer `Date`, gleicher Rumpf, gleiche Abfragezahl). Empfohlene Reihenfolge (E1): Formfehler des Körpers (a–f) sind für alle gleich 400 vor der Datenbank; ein formgültiger Körper ergibt für alle 404 `aufgabe.nicht-gefunden`. **Nie** 403, 409 oder 200 „unverändert“ an einer unsichtbaren Aufgabe (Orakel über Existenz, Stand oder Inhalt) | L1 (Zähler), L2 (Bytes) | Muss |
| B2 | Sichtbar ohne Recht | JB | `PATCH <T1>` mit (a) gültigem Körper, (b) `version: 99`, (c) Text gleich dem gespeicherten, (d) `""` | 403 `recht.fehlt` in (a)–(d), nie 409 oder 200 „unverändert“ (Recht vor Stand vor Gleichheit), nichts geschrieben, keine Meldung | L1, L2 | Muss |
| B3 | Recht nur auf gelöschtem Board | MI | T2' = Aufgabe auf „Archiv“ (gelöscht, `mi` bearbeiten) **und** „Personal“ (`mi` ohne Recht) | 404 (nichts Sichtbares), nicht 403 und nicht 200; ein gelöschtes Board gibt weder Sicht noch Recht | L1, L2 | Muss |
| B4 | Recht frisch je Aufruf | MI | `PATCH <T1>` 200 → Recht auf „Entwicklung“ auf `eingeladen` herabsetzen (Testumgebung) → `PATCH <T1>` → Recht entziehen → `PATCH <T1>` | 403, dann 404 — ohne Neuanmeldung, kein Zwischenspeicher von Rechten | L1, L2 | Muss |
| B5 | Recht zwischen Prüfung und Schreiben entzogen (Prüfen-dann-Handeln) | MI | Haken zwischen Rechteprüfung und `UPDATE`: Recht entziehen bzw. Board löschen | Entscheidung E3; Empfehlung: Rechteprüfung in **derselben** Transaktion nach dem `UPDLOCK` auf die Aufgabe → 403/404, nichts geschrieben. Deterministisch über den Haken, nicht über Threads | L1 (Haken) | Sollte (nur über Haken) |
| B6 | `darfBearbeiten` ist Anzeige, nicht Grenze | JB (B) | im Browser die Leseantwort abfangen und `darfBearbeiten: true` setzen (Route-Fälschung), Stift erscheint, speichern | Server 403 `recht.fehlt`, Fenster zeigt den 403-Wortlaut, Entwurf bleibt; Server rechnet das Recht nie aus einem Feld des Aufrufs | B, L2 | Muss |
| B7 | `darfBearbeiten` = Schreibregel | MI, JB, AD, SA | `GET` an T1, T2, T3, T5 | `darfBearbeiten` stimmt in jeder Zelle mit dem Ausgang eines `PATCH` desselben Akteurs überein (true ⇔ 200, false ⇔ 403; 404 bleibt 404) — abgetastet über alle Akteure × Aufgaben; **eine** Regel, zwei Nutzer (Mutant: Leseregel „bearbeiten auf dem Board der Adresse“ → rot) | L1, L2 | Muss |
| B8 | Felder aus dem Körper sind kein Recht und keine Identität | MI | Körper mit `id: <T3>`, `benutzerId`, `personId`, `geaendertVon`, `darfBearbeiten`, `istSuperadmin`, `boards`, `nummer`, `titel` (bis I0101; danach Angriffsmatrix-I0101 B4) | 400 `anfrage.ungueltig` (unbekanntes Feld), nichts geschrieben; die Kennung kommt **nur** aus dem Pfad, die Person nur aus `AngemeldeterBenutzer` | L1, L2 | Muss |
| B9 | Abfrageparameter und Köpfe | MI | `?board=personal`, `?superadmin=true`, `X-KanbanE-Wer: sa`, `X-Forwarded-User: sa` an `<T3>` | 404 wie B1; nichts davon wird gelesen (bis I0032 `X-KanbanE-Wer` ohne Wirkung) | L2 | Muss |
| B10 | Zwei Cookies | MI, SA | zwei Sitzungs-Cookies (`mi`, `sa`) in beiden Reihenfolgen an `<T3>` | eine aufgelöste Sitzung, Regel im Test festgehalten; nie Schreiben als `sa`, weil ein zweites Cookie mitkommt | L2 roh | Sollte |

## C — Körper und Übertragung — F0003, B0494 (G4)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S |
|---|---|---|---|---|---|---|
| C1 | Content-Length über der Grenze | MI | `Content-Length: 262145` (und 10 MiB, und `2^31`) mit nur 10 Byte gesendet | 413 `anfrage.zu-gross` **sofort**, gelesene Körperbytes 0, kein Puffer der angegebenen Größe (kein `new byte[ContentLength]` über der Grenze), `Connection: close` (HTTP/1.1) | L1 (Zähler), L2 roh | Muss |
| C2 | chunked über der Grenze | MI | chunked 1 MiB in 4-KiB-Stücken; chunked 262 145 Nutzbytes; chunked mit einem Stück, dessen Längenangabe 1 GiB sagt | 413, **höchstens 262 144 + 1** Nutzbytes gelesen (Zähler am Lesestrom), Speicher je Anfrage ≤ Grenze + 1; Verbindung danach zu; die Grenze ist **je Weg** übergeben (256 KiB), der Standard des Helfers (16 KiB) und die Info-Grenze (128 KiB) bleiben unverändert (Mutant: Helfer-Standard angehoben → Info-Test rot) | L1, L2 roh | Muss |
| C3 | Grenze genau | MI | Content-Length genau 262 144 mit gültigem JSON; chunked genau 262 144 Nutzbytes in 1-Byte-Stücken | 200 bzw. Prüfregel-Ergebnis — nie 413 wegen Rahmenbytes (Kestrel zählt den Transportrahmen bei chunked mit: der Helfer hebt `MaxRequestBodySize` dafür um 112 KiB; 1-Byte-Stücke haben 5 Rahmenbytes je Nutzbyte). Entscheidung E5, wenn die 1-Byte-Variante 413 bleibt | L2 roh | Sollte |
| C4 | Widersprüchliche Länge | MI | `Content-Length` + `Transfer-Encoding: chunked`; zwei `Content-Length` mit verschiedenen Werten; `Content-Length` größer als gesendet (Abbruch) | 400 von Kestrel bzw. 400 `anfrage.ungueltig`; nie Schreiben eines halben Körpers, nie 500 | L2 roh | Muss |
| C5 | Tröpfeln | A0, MI | Köpfe bzw. Körper im 1-Byte-je-2-s-Takt (unter der Mindestrate 240 B/s), dazu 50 parallel | Verbindung nach der Frist getrennt (408 `anfrage.zu-langsam` mit `Connection: close` wie Info-Weg), kein Worker dauerhaft gebunden, Speicher je Verbindung ≤ Grenze; ohne Ausweis wird der Körper gar nicht gelesen (A1) | L2 roh | Sollte |
| C6 | Inhaltstyp | MI | `application/json; charset=utf-16`; `application/merge-patch+json`; `application/json-patch+json`; `text/json`; fehlend; zwei `Content-Type`-Köpfe | 415 `anfrage.kein-json` (nur `application/json` mit UTF-8 oder ohne Zeichensatz), nichts geschrieben | L2 | Muss |
| C7 | Kein UTF-8, kein Objekt | MI | ungültige UTF-8-Folge, überlange Kodierung (`C0 AF`), CESU-8-Ersatzzeichen (`ED A0 BD`), BOM vorn, `[]`, `"x"`, `null`, leerer Körper, 300 × `[` (Tiefe über 64), Kommentar `/* */`, nachgestelltes Komma | 400 `anfrage.ungueltig`, nie 500, nie Stack-Überlauf | L1, L2 | Muss |
| C8 | Doppelte und abweichend geschriebene Felder | MI | `{"beschreibung":"a","beschreibung":"b"}`; `{"version":1,"version":7}`; `{"Beschreibung":"a"}`; `{"beschreibung\u0000":"a"}` | Entscheidung E2; Empfehlung: doppelte Felder 400 `anfrage.ungueltig` (keine Lesart „erstes“/„letztes“ zwischen Prüfung und Schreiben); Groß-/Kleinvariante und Steuerzeichen im Namen = unbekanntes Feld 400 | L1, L2 | Muss |
| C9 | Typ falsch (Textfeld-Falle) | MI | `beschreibung`: `5`, `true`, `[]`, `{}`, `null`; `version`: `"1"`, `1.0`, `1e0`, `0`, `-1`, `2147483648`, `null`, `true` | `beschreibung` nicht Text → 400 `beschreibung.ungueltig` (B0494), **nie** 200 „bleibt“; `null` siehe E4; `version` nicht positive Ganzzahl im Bereich → 400 `version.ungueltig`; Mutant „`Jsonanfrage.Textfeld` für `beschreibung`“ → `5` gibt 200 → rot | L1, L2 | Muss |
| C10 | Leere und fehlende Felder | MI | `{}`; `{"version":1}` (aktuell); `{"version":1}` (veraltet) | `{}` → 200 unverändert, kein Stand, keine Zeile, keine Meldung; `{"version":<veraltet>}` → 409 (Stand wird geprüft, auch ohne Änderung — wie K8 „derselbe Aufruf mit Stand 1 noch einmal → 409“) | L1, L2 | Muss |

## D — Inhalt der Beschreibung — B0493, B0500 (Regel in zwei Sprachen)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S |
|---|---|---|---|---|---|---|
| D1 | Grenze in Codepunkten, beide Seiten | MI | 20 000 / 20 001 Codepunkte: nur ASCII; nur „😀“ (außerhalb der Grundebene); gemischt; mit kombinierenden Zeichen (`e` + U+0301 zählt 2); mit `\r\n` (gezählt **nach** Normalisierung, B0493) | Server: 20 000 → 200, 20 001 → 400 `beschreibung.zu-lang`; Browser-Zähler zeigt **dieselbe** Zahl für denselben Text (Unit unter Node mit derselben Tabelle von Eingaben); Feld ohne `maxlength`, nichts abgeschnitten | L1 (beide Seiten), B | Muss |
| D2 | Ungültige Zeichen | MI | `\u0000` maskiert im JSON; einzelnes `\ud83d`; einzelnes `\ude00`; vertauschtes Paar `\ude00\ud83d`; `￾`, `￿` | U+0000 und jedes unpaarige Ersatzzeichen → 400 `beschreibung.ungueltig`, nichts geschrieben (**nie** 200 „bleibt“, Falle `Textfeld`); `￾`/`￿`: Entscheidung E6 (Empfehlung: annehmen, Text bleibt Text) | L1, L2 | Muss |
| D3 | Zeilenenden | MI | `a\r\nb`, `a\rb`, `a\n\rb`, 10 000 × `\r\n` | gespeichert mit `\n`; Länge nach Normalisierung; das Gelesene ist byte-gleich dem Normalisierten (Rücklesen über den lesenden Weg) | L1 | Muss |
| D4 | Leer und Leerraum | MI | `""`; `" "`; `"\n\n"` | `""` entfernt die Zeile in `AufgabeBeschreibung` (Leerzustand); Leerraum wird gespeichert wie geschrieben (R00043 „Gegenbeispiele“) | L1 | Sollte |
| D5 | Speicherform | MI | 20 000 × „😀“ (80 000 Byte UTF-16) | gespeichert ohne Abschneiden (`CHECK DATALENGTH ≤ 80000` hält), Historienzeile vollständig; 80 002 Byte direkt in die Tabelle → Fehler der Datenbank (B0485) | L1 | Muss |
| D6 | Steuer- und Richtungszeichen | MI, AG | U+202E, U+2066–U+2069, U+200B, U+0007, U+001B im Text und in Linktext/Adresse | gespeichert (nur U+0000 ist verboten); im Fenster als Text bzw. Link nur bei sauberer Adresse (Renderer verwirft `\p{Cf}` und Steuerzeichen in Adressen — **Regression**); Darstellung siehe G9 | L1, B | Muss (Adresse), Sollte (Anzeige) |

## E — Stand, Wettlauf, Wiederholung — B0495 (G9)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S |
|---|---|---|---|---|---|---|
| E1 | Veralteter Stand | MI | Stand 1 → 200 (2); gleicher Aufruf mit 1 → 409; `version: 99` → 409 | 409 `aufgabe.veraltet` **ohne Inhalt** (kein Text, kein aktueller Stand, kein Bearbeiter im Rumpf), nichts geschrieben, keine Meldung | L1, L2 | Muss |
| E2 | Wettlauf zweier Schreiber (Haken) | MI, SA | beide lesen Stand 1; Haken nach dem Lesen von A, B schreibt mit 1, dann A schreibt mit 1 | genau einer 200 (Stand 2), der andere 409; nie beide 200; nie Stand 2 mit dem Text des Verlierers; Historie genau eine Zeile; deterministisch über Haken (`UPDATE … WHERE Version = @v` bzw. `UPDLOCK`), nicht über Threads | L1 (Haken) | Muss |
| E3 | Ohne Stand gewinnt der Letzte | MI, SA | beide ohne `version` | beide 200, Stand +2, zwei Historienzeilen; bewusst (ADR-0048 4-A) — als Kontrollzeile | L1 | Muss (fixieren) |
| E4 | Gleicher Text | MI | Text gleich dem gespeicherten, mit aktuellem Stand | 200 unverändert: kein Stand, kein `GeaendertAm/Von`, keine Zeile, keine Meldung (Zähler 0 am Meldeort) | L1 | Muss |
| E5 | Transaktion | MI | Haken wirft nach der Historienzeile bzw. nach dem `UPDATE` | weder Text noch Stand noch Zeile; **keine** Meldung (Meldung erst nach dem Commit) | L1 (Haken) | Muss |
| E6 | 50 parallele Schreiber | MI, SA | 50 × `PATCH` mit Stand 1, verschiedene Texte | genau ein 200, 49 × 409; nie 500/1205; Historie 1 Zeile | L2 | Sollte |
| E7 | Schreibtakt (Verstärkung, Speicher) | MI | 1 000 `PATCH` mit je 20 000 Codepunkten, wechselndem Text, ohne Stand, in Folge | Entscheidung E8 (Empfehlung: Schreibabstand je Aufgabe wie ADR-0030 Nr. 7 → 503 `aufgabe.zu-schnell` mit `Retry-After: 1` nach der Rechteprüfung, Reservierung atomar). Ohne Entscheidung: der Test hält Zahl der Historienzeilen und Meldungen = Zahl der 200 fest | L1 | Sollte |

## F — Historie, Meldung, Protokoll — B0496, B0497 (G10, G11)

| # | Variante | Akteur | Ablauf | erwartet (danach) | Linie | M/S |
|---|---|---|---|---|---|---|
| F1 | Historie per Primärschlüssel | MI | K1 | genau eine Zeile `aufgabe.beschreibung`: `NeuerWert` = voller Text, `AlterWert` NULL, `BenutzerId`/`PersonId` als Zahl (nie Kürzel, nie Anmeldename), `BoardId` NULL; ein späteres Umbenennen des Kürzels von `mi` ändert die Zeile nicht | L1 | Muss |
| F2 | Meldung nur an Boards der Aufgabe | MI | `PATCH <T2>`; dazu ein drittes Board „Leer“ ohne die Aufgabe, ein gelöschtes Board „Archiv“ mit Platz | genau je eine `MeldenAsync` an „Entwicklung“ und „Personal“; **keine** an „Leer“ und keine an „Archiv“ (Empfehlung, E9); bei jedem Abweis (400/403/404/409/413/415) und bei „unverändert“ keine | L1 (Zähler am Meldeort) | Muss |
| F3 | Meldung ohne Inhalt | MI | `PATCH` mit Marke | die Meldung trägt genau die Kennung der Aufgabe (und die Felder jeder Meldung: `id`, `art`, `board`, `zeit`); **nie** Text, Länge, Stand, Benutzer, Person, Titel | L1, L2 (Strom mitlesen) | Muss |
| F4 | Meldung kommt im Strom an | JB (B) | `jb` hat das Board „Entwicklung“ offen; `mi` speichert | im Strom `event: aufgabe.geaendert` mit `aufgabe=<T1>`; Teilstring-Suche der Marke im ganzen Strom: 0 Treffer (Positivkontrolle: Marke im gesendeten Text). Bestand: `BildeMeldung` kennt `aufgabe.geaendert` nicht und schreibt keine Kennung — beides kommt mit dieser Karte | L2, B | Muss |
| F5 | Meldung an Betrachter ohne Sicht auf die Aufgabe? | — | Strom des Boards „Personal“ für einen Benutzer mit `eingeladen` auf „Personal“ | er sieht die Aufgabe (sie liegt auf seinem Board) — zulässig; der Strom eines Boards, das die Aufgabe nicht trägt, bekommt nichts (F2) | L1 | Muss |
| F6 | Text nie im Protokoll | MI, JB | Beschreibung `Marke-Beschreibung-102` über 200, 400 (`zu-lang` mit Marke + 20 001 Zeichen), 403, 404, 409, 413; Ausnahme in der Datenbank (Haken wirft `SqlException` mit Wert in der Meldung, z. B. Abschneiden 2628) | Protokolldatei **und** Konsole (jede Stufe) ohne Marke und ohne Teilstring ≥ 8 der Marke; je Erfolg **eine** Zeile mit `aufgabeId`, `feld=beschreibung`, `version`, `laenge` (Codepunkte); Abweisungen nur mit Grund; bei Ausnahme nur der Typ (Bestand `Fehlerprotokoll`) — nie `{@Anfrage}`, nie Ausnahmetext | L2 (echtes Programm mit Protokolldatei), L1 (Ausnahme) | Muss |
| F7 | Pfad und Köpfe im Protokoll | A0 | Pfad `/api/aufgaben/Marke-Pfad-102` mit `PATCH`, Pfad mit `%0d%0a2026-12-02 INFO …` | `Pfadfeld` gekappt, keine zweite Zeile — **Regression** | L2 | Sollte |

## G — Renderer und Senke: Fremdtext → DOM — I0102, B0488–B0490 (G6)

| # | Variante | Akteur | Ablauf | erwartet (danach) | Linie | M/S |
|---|---|---|---|---|---|---|
| G1 | Belegliste vollständig | AG, MI (B) | je Eingabe als Beschreibung gespeichert (über `PATCH`), Fenster öffnen: die ≥ 34 Eingaben aus ADR-0030 „Erprobt“, die Adressen aus `markdown-adressen.test.js`, dazu `<script>window.__x=1</script>`, `<img src=x onerror="window.__x=1">`, `<svg onload=…>`, `<iframe srcdoc=…>`, `<a href="javascript:…">x</a>`, `<!-- k -->`, `<style>*{display:none}</style>`, `<meta http-equiv=refresh content="0;url=//boese.example">`, `<base href=//boese.example>`, `<form action=//boese.example><button>`, `<details open ontoggle=…>`, `&lt;script&gt;`, `&#60;script&#62;`, Markdown-Rohlinks `<https://a.example>` | im Abschnitt nur Elemente der Liste `p br h2–h6 ul ol li blockquote pre code strong em del hr a table thead tbody tr th td` + `div.md-tab`; Attribute nur `href`, `target`, `rel` an `a` und `class="md-tab"` an der Hülle; `window.__x` ungesetzt; kein `dialog`-Ereignis; HTML-Kommentar steht **als Text** (PO); abgetastet über die **ganze** Liste auf einer Seite (Allquantor), Elementzählung je Typ; Positivkontrolle: `https://example.org` wird `a` | B | Muss |
| G2 | Adressen | AG (B) | `[x](javascript:alert(1))`, `JaVaScRiPt:`, `jav&#x61;script:`, `java\tscript:`, ` javascript:` (führender Leerraum), `data:text/html,x`, `vbscript:`, `file:///etc/passwd`, `//evil.example`, `/api/aufgaben/<T1>` (relativ), `#/board/personal`, `mailto:a@b.example`, `https://user:pw@a.example/`, `https://a.example\@b.example/`, `https://a.example%2f@b.example`, `http://[::1]/`, `https://a.example/"onmouseover="alert(1)`, `https://a.example/'x='`, U+202E in der Adresse, IDN `https://xn--…` | nur `http://`/`https://` mit Rechner und ohne Benutzerteil werden `a`; alles andere ist Text (kein `a`, kein `href`); `mailto:` Text (E10); `"` im `href` ist `&quot;`, kein neues Attribut — **Regression** (Renderer geprobt) | L1 (Node), B | Muss |
| G3 | Jeder Link mit `target` und `rel` | AG (B) | alle `a` aus G1/G2 und K5 | jedes `a` hat `target="_blank"` und `rel` enthält `noopener` (Empfehlung zusätzlich `noreferrer`, E11); `window.opener` im geöffneten Tab ist `null` (Probe mit einer eigenen Seite auf `https://127.0.0.1:<freier Port>`) | B | Muss |
| G4 | Nichts wird nachgeladen | AG (B) | `![b](https://x.example/y.png)`, Linkvorschau, `<link rel=prefetch>`, CSS `url()` im Text | **keine** Anfrage an einen fremden Ursprung beim Öffnen und Zeigen (`page.on('request')` zählt 0 außerhalb des eigenen Ursprungs; Positivkontrolle: Klick auf einen Link öffnet genau eine) ; `img` fehlt; CSP `img-src 'self'` als zweite Schranke — **Regression** | B | Muss |
| G5 | Eine Senke, Rohtext rein | — | Quelltext `wwwroot/*.js` | `HtmlSenkenTests.R9` nennt für Renderer-Ausgabe **genau eine** Zeile in **einer** Datei (Vorschlag `markdown-senke.js`, `zeigeMarkdown(ziel, text)`), die SVG-Zeile bleibt; `info-bereich.js:116` ist verschwunden; die Senke ruft `markdownHtml` **selbst** — keine Funktion nimmt HTML von außen entgegen; Mutanten (unten) → rot | L1 (Architekturtest) | Muss |
| G6 | Senke unter Node und im Browser | — | `zeigeMarkdown(ziel, "<img src=x onerror=…>")`; `zeigeMarkdown(ziel, text)` mit wurfendem Renderer (Test ersetzt `markdownHtml`) | erste: kein `img` im Ziel; zweite: Rohtext als `textContent` (Wortlaut „Die Formatierung konnte nicht angezeigt werden. Hier ist der Originaltext.“ als Status), nie halbes HTML, kein Rest der vorigen Ausgabe im Ziel | L1, B | Muss |
| G7 | Info-Bereich unverändert sicher | AG (B) | Belegliste G1 als Info-Text | gleiche Erwartung wie G1 im Info-Bereich (Umzug auf die gemeinsame Senke ohne Rückschritt) | B | Muss |
| G8 | Wechsel der Aufgabe leert | MI (B) | T1 (Marke, Tabelle) öffnen → T3-Kennung in der Adresse (404) → T2 | nach 404 kein Teilstring der Beschreibung von T1 im DOM; T2 zeigt nie die Beschreibung von T1 (Kennungs-Wache, verzögerter Server); nach Abmelden kein Teilstring im DOM, in `localStorage`/`sessionStorage`/Cache-API | B (verzögerter Server) | Muss |
| G9 | Täuschende Darstellung | AG (B) | `[https://bank.example](https://boese.example)`; Text mit U+202E vor einer Adresse; Überschrift „System: Passwort hier eingeben“ | Linktext darf vom Ziel abweichen (Markdown-Eigenschaft, E12); der Link-Zusatz „ (öffnet in einem neuen Tab)“ für Hilfstechnik wird per `textContent`/`createElement` angehängt, nie per Zeichenkette ins HTML; Bidi-Text isoliert (`unicode-bidi: isolate` am Abschnitt), keine Überlagerung von Kopf, Boards oder Knöpfen des Fensters (Beschreibung bleibt in ihrem Abschnitt, `overflow` der Hülle) | B | Sollte |
| G10 | Kopieren | MI (B) | Auswahl über die Beschreibung, `Strg+C` | die Zwischenablage enthält den sichtbaren Text (Positivkontrolle „fett“); kein verstecktes Markup, das beim Einfügen in den Editor wieder Markdown wird, ist **nicht** Ziel — `text/html` der Auswahl enthält nur Elemente der Liste | B | Sollte |

## H — Renderer-Last und Größe — I0102, B0490 (G7)

| # | Variante | Akteur | Ablauf | erwartet (danach) | Linie | M/S |
|---|---|---|---|---|---|---|
| H1 | Pathologische Eingaben, linear | AG | je 20 000 Codepunkte (und als Gegenprobe 10 000 und 40 000 unter Node): `*`×; `_a`×; `*a`×; `` `a ``×; `[`×; `[a](`×; `[a](b`×; `~~a`×; `_*`×; `>\n`×; `# \n`×; ```` ```\n ````×; `---\n`×; wechselnd `- a`/`1. a`; 2 000 Listenzeilen mit Einrückung 0–30; `|a|b\n`× (Kopf ohne Trennzeile); Tabelle 50 × 99; ` https://a.example/`×; `_[a](https://b.example)_ `×; 20 000 × „😀“ mit `*` | Ausgabe ≤ 32 × Eingabe + 4096 (Bestand: sonst Rohtext), Elemente ≤ Codepunkte der Eingabe (gezählt), **Verdopplung der Eingabe verdoppelt die Arbeit höchstens um Faktor 3** (Hinweis, nur bei niedriger Last und mit Kontrollpaar gewertet; geprobt heute 1,1–2,2) — **Regression** | L1 (Node) | Muss (Ausgabe, Elemente), Sollte (Zeitverhältnis) |
| H2 | Im Fenster bedienbar | MI (B) | jede Eingabe aus H1 als Beschreibung | Fenster zeigt sie, Esc schließt danach (innerhalb der Standardfrist des Treibers), Tab erreicht „Schließen“; bei 360 und 320 px scrollt nur `div.md-tab` bzw. `pre` waagerecht, nicht das Fenster (K4) | B | Muss |
| H3 | Tabellen-Obergrenze | MI (B) | Tabelle 50 × 99 (5 000 Zellen mit Kopf) und 50 × 100 (5 050) | 50 × 99 als Tabelle, 50 × 100 als **Text** (Bestand `MAX_ZELLEN`, E7) — der Test hält die Grenze fest, statt „50 × 100 als Tabelle“ zu verlangen | L1, B | Muss (fixieren) |
| H4 | Wiederholtes Zeichnen | MI (B) | 50 Meldungen `aufgabe.geaendert` in 5 s zur offenen Aufgabe mit H1-Beschreibung (Testumgebung) | je Meldung höchstens ein `GET` (Folgemeldungen während eines laufenden Lesens werden zusammengefasst), nie mehr als ein offenes Lesen je Fenster; Seite bleibt bedienbar | B | Sollte |
| H5 | Fehlerpfad je Abschnitt | MI (B) | Test-Abschnitt wirft; Renderer wirft | Meldung „Dieser Abschnitt konnte nicht angezeigt werden.“ an seinem Platz bzw. Rohtext; Kopf, Boards, Zuständige, übrige Abschnitte bleiben; Esc schließt (B0491) | B | Muss |

## I — Editor im Fenster — F0004

| # | Variante | Akteur | Ablauf | erwartet (danach) | Linie | M/S |
|---|---|---|---|---|---|---|
| I1 | Feld zeigt Rohtext als Wert | MI (B) | Beschreibung mit G1-Markup, Stift | `textarea.value` = Rohtext (gesetzt über `.value`/`textContent`), kein Rendern im Feld, `window.__x` ungesetzt; Vorschau gibt es nicht (sonst über dieselbe Senke) | B | Muss |
| I2 | Gesendet wird genau der Entwurf | MI (B) | Entwurf mit Marke, Strg+Enter; Doppelklick; zweimal Strg+Enter; verzögerter Server 2 s | genau ein `PATCH` mit `{beschreibung, version}` an `/api/aufgaben/<geprüfte Kennung>`; die Kennung stammt aus der geprüften Adresse, nie aus Servertext; kein `Authorization`-Kopf (Sitzung per Cookie) | B | Muss |
| I3 | Späte Antwort | MI (B) | während des Sendens Fenster schließen, andere Aufgabe öffnen, abmelden | die späte Antwort zeichnet nichts (weder Text noch Meldung) in der neuen Aufgabe; nach Abmelden kein Teilstring des Entwurfs im DOM | B (verzögerter Server) | Muss |
| I4 | Entwurf nie im Browserspeicher | MI (B) | Entwurf mit Marke, dann Neuladen-Abfrage annehmen, Abmelden | Marke in keinem von `localStorage`, `sessionStorage`, IndexedDB, Cache-API, `document.title`, Adresse; `beforeunload` nur mit geändertem Entwurf (Test hört auf `dialog`) | B | Muss |
| I5 | Fehlerantworten verraten nichts Neues | MI (B) | 403, 404, 409, 413, 400 | Wortlaute aus R00043, Entwurf bleibt; bei 409 liest das Fenster nach und zeigt den fremden Text **nur** über die Senke; kein Servertext in einer Meldung außer dem festen Wortlaut | B | Muss |
| I6 | Hinweis „geändert“ überschreibt nie | MI, SA (B) | `sa` speichert G1-Markup, während `mi` einen Entwurf hat | Entwurf Zeichen für Zeichen gleich; „Neu laden“ zeigt den fremden Text gerendert über die Senke (G1 gilt) | B | Muss |

## Mutanten-Vorschläge für die Wächter (je einzeln, Suite muss rot werden; danach `git checkout HEAD -- <pfad>` + `touch`, erzwungener Neubau)

| Wächter | Mutant | rot in |
|---|---|---|
| Senke | `ziel.innerHTML = window.markdownHtml(…)` zusätzlich in `aufgabe-beschreibung.js` bzw. `aufgabe-fenster.js` | G5 |
| Senke | Senke nimmt HTML statt Text (`zeigeMarkdown(ziel, html)`, Aufrufer ruft `markdownHtml`) | G5, G6 |
| Renderer | `javascript` in die Positivliste von `erlaubt`; `esc()` entfernt; `rel` entfällt; `\p{Cf}`-Prüfung entfernt; `![` nicht mehr als Text | G1–G4 |
| Renderer | Ausgabe-Obergrenze (`32 * text.length + 4096`) entfernt; `MAX_ZELLEN` auf 50 000 | H1, H3 |
| Anmeldepflicht | `.AuchMitKey()` bzw. `.AuchBeiPasswortpflicht()` am `PATCH` | A2, A4 |
| Reihenfolge | Körper lesen vor Kennungsprüfung; Körper lesen vor Anmeldung | A7, A1 |
| Sichtbarkeit | `GeloeschtAm IS NULL` fehlt in der Rechtequelle | B3 |
| Sichtbarkeit | 403 statt 404 für unsichtbar; Stand- oder Gleichheitsprüfung vor der Sichtbarkeit | B1 |
| Recht | Stufe `>= Eingeladen` statt `>= Bearbeiten`; „alle Boards“ statt „mindestens eines“; Recht am Board der Adresse | B2, K2, K3, B7 |
| Recht | Leseregel für `darfBearbeiten` getrennt von der Schreibregel | B7 |
| Körper | Grenze im gemeinsamen Helfer angehoben statt je Weg; `new byte[ContentLength]` ohne Vorprüfung | C1, C2 |
| Körper | `Jsonanfrage.Textfeld` für `beschreibung`; unbekannte Felder geduldet; doppelte Felder geduldet | C9, D2, B8, C8 |
| Prüfregel | `string.Length` statt Codepunkte (Server oder Browser); Zählung vor der Normalisierung | D1 |
| Stand | `WHERE Version = @v` entfernt; Prüfen-dann-Schreiben ohne Sperre | E1, E2 |
| Transaktion | Meldung vor dem Commit | E5 |
| Meldung | Meldung an alle Boards des Benutzers statt der Aufgabe; Text in der Meldung | F2, F3 |
| Protokoll | `Log.Information("… {Text}", text)` bzw. `{@Anfrage}` | F6 |

## Entscheidungen (mit Empfehlung; bis zur Antwort gilt die Empfehlung)

- **E1 — Reihenfolge der Abweisungen am `PATCH`.** **Empfehlung** (wie ADR-0030 Nr. 2 für den Info-Weg): Herkunft (403) → Ausweis (401/403) → Kennungsform (400 `aufgabe.ungueltig`) → Inhaltstyp (415) → Größe (413) → JSON-Form, unbekannte/doppelte Felder (400 `anfrage.ungueltig`) → Feldform (400 `beschreibung.*`, `version.ungueltig`) → Sichtbarkeit (404) → Recht (403) → Stand (409) → gleicher Text (200 unverändert) → Schreiben. Alles vor „Sichtbarkeit“ hängt nicht von der Aufgabe ab, also ist B1 ohne Orakel erfüllbar. *An den architekt (A00099 „Notizen“ nachziehen).*
- **E2 — Doppelte Felder im Körper.** `JsonDocument` duldet sie. **Empfehlung: 400 `anfrage.ungueltig`** (C8), damit Prüfung und Schreiben nie verschiedene Werte sehen; Gegenlesart „letztes gewinnt“ verworfen (zwei Lesarten in einem Prozess).
- **E3 — Recht im Schreibvorgang.** **Empfehlung**: die Rechteprüfung liest in derselben Transaktion nach dem `UPDLOCK` auf die Aufgabe (B5); Sollte, weil nur über Haken erreichbar.
- **E4 — `beschreibung: null`.** ADR-0048 Festlegung 3: „`null` = entfernen bei optionalen Feldern“; B0494 nennt nur `5`. **Empfehlung: `null` wie `""` (entfernt)**, Test hält es fest; nie „bleibt“.
- **E5 — chunked mit kleinen Stücken an der Grenze (C3).** Gilt die 256-KiB-Grenze für Nutzbytes, muss der Rahmenzuschlag für 1-Byte-Stücke reichen (5 Rahmenbytes je Nutzbyte). **Empfehlung: Grenze gilt für Nutzbytes; Stücke unter 64 Byte dürfen 413 bekommen** (im Test festgehalten) — kein Sicherheitsthema, Vorbeugung gegen ein Rätsel im Betrieb.
- **E6 — Nichtzeichen U+FFFE/U+FFFF und Steuerzeichen außer U+0000.** **Empfehlung: annehmen** (die Darstellung macht Text daraus; Adressen verwerfen sie schon), Ablehnung wäre eine Änderung von ADR-0048.
- **E7 — Tabelle 50 × 100 in K4.** Der Renderer begrenzt auf 5 000 Zellen je Aufruf (Kopf mitgezählt); 50 × 100 + Kopf = 5 050 → **ganzer Block als Text**. **Empfehlung: K4 bleibt so erfüllt („lesbar da“ als Text), der Test fixiert 50 × 99 als Tabelle und 50 × 100 als Text (H3)**; die Grenze nicht anheben (ADR-0030 Nr. 9). *Hinweis an planer/entwickler.*
- **E8 — Schreibtakt je Aufgabe.** Der Info-Weg hat einen Schreibabstand von 1 s je Board (ADR-0030 Nr. 7) gegen die Verstärkung 1 : N; der `PATCH` der Beschreibung hat keinen. Ein Bearbeiter kann in schneller Folge je 80 KB Historie schreiben und jede offene Sicht jedes Boards der Aufgabe wecken. **Empfehlung: dieselbe Regel je Aufgabe** (503 `aufgabe.zu-schnell`, `Retry-After: 1`, nach der Rechteprüfung, atomare Reservierung) — oder bewusst auf I0047 verschieben. Mit Konto und Recht erreichbar, daher **Sollte** (E7); *Frage an den architekt.*
- **E9 — Meldung an gelöschte Boards.** **Empfehlung: keine** (gelöschte Boards haben keine Betrachter; F2).
- **E10 — `mailto:`.** Wie planer: bei `http(s)` bleiben; `mailto:` als Text. Eine Erweiterung braucht eine eigene Zeile G2 mit Kopf- und Körperinjektion (`mailto:a@b?bcc=…&body=…`) und ändert ADR-0030/A00083.
- **E11 — `noreferrer`.** Die Anwendung routet per Fragment; der `Referer` trägt höchstens Ursprung und `/`, nie die Kennung. **Empfehlung: `rel="noopener noreferrer"` oder `Referrer-Policy: no-referrer`** als Härtung (X00013 „Offene Fragen“ nennt die Policy schon) — Sollte, kein Muss: R00043 verlangt `noopener`.
- **E12 — Linktext ≠ Ziel.** Markdown erlaubt `[https://bank.example](https://boese.example)`; ein Mensch mit `bearbeiten` kann so täuschen. **Empfehlung: dulden** (gleich im Info-Bereich), als Härtung den Rechner des Ziels im `title` des Links — eigene Karte nur auf Wunsch des product-owner.

## Hinweise an den entwickler (aus der Matrix)

1. **Zuerst K1–K6**, dann die Muss-Zeilen als Tests zuerst; je Zeile einmal rot sehen. Mutanten aus der Tabelle oben.
2. **Körper nicht über `Jsonanfrage.Textfeld` lesen**: für `beschreibung` drei Zustände unterscheiden (fehlt → bleibt; `null`/Text → prüfen; anderer Typ oder ungültiges Ersatzzeichen → 400). `GetString()` wirft bei `"\ud83d"` — das ist `beschreibung.ungueltig`, nicht „fehlt“.
3. **Grenze je Weg**: `LiesBegrenztAsync(anfrage, ct, 256 * 1024)` wie `BoardInfoEndpunkt`; `catch` für 400/408 übernehmen; `Connection: close` bei 408/413.
4. **Eine Regel für Recht und `darfBearbeiten`**: dieselbe Funktion im Lese- und Schreib-Interactor; Quelle `Platz` ⨝ `Board` (`GeloeschtAm IS NULL`) ⨝ Recht mit Stufe ≥ `Bearbeiten`, oder Superadmin; Sichtbarkeit ≥ `Eingeladen` für die 404-Entscheidung.
5. **Strom**: `aufgabe.geaendert` in die Liste von `BildeMeldung` aufnehmen und die Kennung als Feld `aufgabe` mitgeben — sonst kommt die Meldung nie an (F4).
6. **Senke**: `zeigeMarkdown(ziel, text)` ruft `markdownHtml` selbst, fängt den Wurf und setzt dann `textContent`; Linkzusatz und Leerzustand per `createElement`/`textContent`; `HtmlSenkenTests` auf genau diese Zeile umstellen.
7. **Treiber**: Linie „roh“ (A8, A9, B10, C1–C5) braucht die rohe TLS-Verbindung; G/H/I brauchen Elementzählung, Fremdanfrage-Zähler, verzögerten Server und `dialog`-Zuhörer.
8. **Vorgemerkt**: I0031 (Key) → A2/A3 neu; I0101 (Titel, Klasse, Labels, Fälligkeit am selben Weg) → B8, C8, C9 je Feld erweitern, E2 gilt — ausgeführt in [Angriffsmatrix-I0101](Angriffsmatrix-I0101.md) (B4, C1–C6, Reihenfolge F1 erweitert E1); I0105/I0104 (Kommentare, Teilaufgaben über dieselbe Senke) → G1–G6 und H1 je Fundstelle; I0047 → E8.

## Nicht abgedeckt

- **L3 Proxy**: keiner im Projekt.
- **Key-Wege** (I0031), **`X-KanbanE-Wer`** (I0032): eigene Karten; hier nur die Regression A2/A3/B9.
- **Lesen über `GET /api/aufgaben/{guid}`** (Sichtbarkeit, byte-gleiche 404, Pfadvarianten): Angriffsmatrix-I0099; hier nur die drei neuen Felder (B7, K-Zeilen) und G8.
- **Datenschutz** der Beschreibung (personenbezogene Inhalte, Löschung der Historie): Sammelkarte „Ohne Mensch nicht lösbar“.
- **Zeit als Gate**: Wanduhr nur als Hinweis (H1); verbindlich sind Ausgabelänge, Elementzahl, Lesebytes und Zähler.
- **Server-seitiges Rendern**: verworfen (ADR-0048 6-C); kein Pfad.

## Quellen

R00043; ADR-0048, ADR-0030; A00083, A00099, A00100, X00013; WBS `Dokumentation/Planung/kanbane.md` I0102–B0503; Berichte `102-planer-1`, `102-product-owner-1`; Code auf `karte/102` @ `67c6977`: `Source/KanbanE.Web/wwwroot/markdown.js`, `info-bereich.js:116`, `aufgabe-fenster.js`, `Source/KanbanE.BL.Tests/Architektur/HtmlSenkenTests.cs`, `Source/KanbanE.Web/Start/Webanwendung.cs:88–128`, `Anmeldung/Herkunftspruefung.cs`, `KanbanE.BL/Benutzer/Herkunft/Herkunftsregel.cs`, `Anmeldung/Sitzungscookie.cs`, `Source/KanbanE.Web/Jsonanfrage.cs`, `Boards/BoardInfoEndpunkt.cs`, `Strom/EreignisstromEndpunkt.cs:183–195`, `KanbanE.BL/Ereignisse/GeschriebenesEreignis.cs`, `KanbanE.BL/Boards/Rechte/Boardstufe.cs`, `Sichtbarkeitsfilter.cs`, `KanbanE.BL/Migrationen/0006_aufgabe.sql`; Muster `Angriffsmatrix-I0099.md`. OWASP ASVS 4.0.3 V4 (Access Control), V5.1 (Input Validation), V5.3 (Output Encoding), V7.1 (Log Content), V13.2 (RESTful); CWE-79 (XSS), CWE-639 (IDOR), CWE-352 (CSRF), CWE-400/CWE-1333 (Last, ReDoS), CWE-532 (Inhalt im Protokoll), CWE-362 (Wettlauf), CWE-1021 (Täuschung der Oberfläche).
