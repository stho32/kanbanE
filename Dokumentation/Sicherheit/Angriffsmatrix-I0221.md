# Angriffsmatrix I0221 — Zu langsamer oder kaputter Körper ergibt 408 bzw. 400 an jedem Weg, nie 500 und nie eine Error-Zeile

**Karte**: #218 (I0221, B0760–B0765) · **Anforderung**: [R00075](../../Anforderungen/R00075-zu-langsamer-koerper-ergibt-408-an-jedem-weg.md) (K1–K6) · **Grundlage**: Bericht `218-planer-1` (Option 3, Probe `plan-218`), Angriffsmatrix-I0207 (JSON-Tür, R10), Angriffsmatrix-I0213 (`karte/195`, Reihenfolge Ausweis vor Weg), 195-security-reviewer-1 (Herkunft des Befunds), 208-security-reviewer-2 (R10, M16/M16b), 208-code-reviewer-1 (toter Fang)
**Stand**: `karte/218` @ `0df7dc2` (vor dem Bau) · **Verfasst**: security-reviewer, Lauf 218-security-reviewer-1, 2026-12-03
**Zweck**: Abnahme für den Bau. Jede **Muss**-Zeile baut der entwickler als Test zuerst. Sie ist einmal rot, oder sie steht als Regression mit einem Mutanten aus Abschnitt M, wo „heute“ schon richtig ist. „Je Variante“ heißt: Die ganze Aufzählung ist **ein** Testfall aus einer Tabelle (Allquantor). **Sollte** hält nichts auf. Muss ist, was ein Aufrufer über die API im normalen Betrieb erreicht, besonders ohne Konto. Muss ist auch, was ein Kriterium oder eine funktionale Anforderung von R00075 wörtlich verletzt.

## Schutzziel

1. **Aussagekraft des Protokolls und Verfügbarkeit**: Kein Aufrufer erzeugt mit der Lieferung des Körpers (Tempo, Rahmen, Abbruch, Protokollversion) eine 500 oder eine Zeile der Stufe Error. Das gilt besonders für anonyme Aufrufer an `POST /api/sitzung` und `POST /api/einrichtung/superadmin`. Heute erzeugen 50 gleichzeitige anonyme Tröpfelproben 50 Error-Zeilen (geprobt). Eine 500 im Protokoll heißt danach wieder: Programmfehler.
2. **Eine Regel an einer Stelle**: 408 `anfrage.zu-langsam` bei Unterschreiten der Mindestrate, 400 `anfrage.ungueltig` bei kaputtem Rahmen. Ein Abbruch durch den Client bleibt still. Das gilt an jedem Weg, der den Körper liest, auch an einem künftigen.
3. **Kein Orakel, keine Arbeit vor dem Recht**: Die Reihenfolge bleibt Herkunft (403) → Einrichtungssperre (409) → Ausweis (401/403) → Weg. Ein Weg, der heute vor dem Lesen das Board prüft (Rechte), antwortet für unbekannte und fremde Boards weiter sofort und gleich. Ein Weg, der heute zuerst liest (Info, Boards), antwortet für jedes Ziel gleich. Die Abbildung ändert die Reihenfolge an keinem Weg.
4. **Nichts geschrieben**: Eine 408 oder 400 aus dem Transport lässt den Bestand unverändert, denn jeder Weg liest den Körper vor dem Schreiben.
5. **Protokollgrund ohne Fremdtext** (Leitplanke 11): Der Grund ist eines von zwei festen Literalen. Nie stehen Ausnahmetext, Körper, Chunk-Kopf oder Kopfzeile in einer Zeile.
6. **Keine eigene Betriebsgrenze** (Leitplanke 12): Kestrels Vorgaben (240 B/s nach 5 s Schonfrist, keine Verbindungsgrenze) bleiben unverändert. Die Karte setzt weder Mindestrate noch Schonfrist.
7. **R10 fasst die Tür eng**: Jede zweite Leseform in `Jsonanfrage.cs` und die drei bisher übersehenen Formen in jeder Datei machen R10 rot.

## Akteure, Linien, Stand

| Kürzel | Wer |
|---|---|
| A0 | ohne Sitzung und ohne Key. Erreicht anonym `POST /api/sitzung` (nach der Einrichtung) und `POST /api/einrichtung/superadmin` (nur bei offener Einrichtung) |
| MI | `mi` mit Sitzung bzw. Key (`entw`), Recht `bearbeiten` auf „Entwicklung“, Administrator eines eigenen Boards, kein Recht auf „Personal“ |
| SA | Superadmin mit Sitzung (Kontrolle) |
| X | fremde Herkunft (`Origin: https://boese.example`, `Sec-Fetch-Site: cross-site`) |

- **L1 Einheit**: `JsonleserTests` (R10), `StufeneingabeTests`.
- **L2 Instanz**: das echte Programm über TLS mit dem API-Treiber. **„L2 roh“** heißt: eine eigene TLS-Verbindung, Kopf und Körper byteweise mit Rate, Chunk-Rahmen wörtlich, Abbruch als `close`, RST (`SO_LINGER 0`), TLS-`close_notify` oder Halbschluss (FIN). `HttpClient` normalisiert Rahmen und Abbruch selbst, darum mäße die Probe sonst den Client. **„L2 h2“** heißt: HTTP/2 über ALPN. Kestrel bietet `h2` an (geprobt mit `curl --http2`).
- **L3 Proxy**: nicht abgedeckt, das Projekt hat keinen.
- **heute** heißt: am 2026-12-03 an einer eigenen Kopie von `0df7dc2` geprobt (eigener Build `target-218-srev`, eigene Test-Datenbank auf `mssql-lokal`, freier Port, gelöscht; nie `kanbanE_Demo`). „begründet“ heißt: aus dem Code geschlossen, nicht geprobt. „planer“ heißt: Probe 218-planer-1.
- **Budget statt Wanduhr**: Ein Test wartet höchstens 60 s auf die Antwort. „Sofort“ heißt: die Antwort kommt, bevor der Test das zweite Byte des Körpers gesendet hat. Das ist kein Zeitwert. Die Zeit bis zur 408 legt Kestrel fest (geprobt 5,2–6,0 s).

## Bestand, auf dem die Matrix steht (geprobt)

- Reihenfolge der Kette (`Start/Webanwendung.cs:94–124`): `Anfragekontext` (Zeile `anfrage.abgewiesen`, `anfrage.langsam`) → Kopfzeilen → `Fehlerprotokoll` (fängt alles Übrige → 500 + Error, `Fehlerprotokoll.cs:26`) → Ablage-Hüllen → `Einrichtungssperre` → `Herkunftspruefung` → Routing → `Anmeldepflicht` → Weg.
- **Es gibt genau eine Lesestelle**: `Jsonanfrage.LiesBegrenztAsync` (`Body.ReadAtLeastAsync`, `Jsonanfrage.cs:47`). Alle 20 lesenden Endpunkte rufen sie auf, auch der Rechte-Weg über `Rohkoerper` im Interactor.
- Was heute in der App ankommt, je nach Lieferung:

| Lieferung | Ausnahme in der App (heute) | Antwort heute |
|---|---|---|
| CL, 5 B/s (HTTP/1.1) | `BadHttpRequestException` 408 | 500 + Error |
| Chunk-Länge `zz`, Chunk ohne CRLF, CL+TE mit kaputtem Chunk | `BadHttpRequestException` 400 | 500 + Error |
| **Chunk-Länge mit Überlauf** (`ffffffffffffffffffff`) | **`IOException`** (keine `BadHttpRequestException`) | 500 + Error, auch anonym an `/api/sitzung` und am Rechte-Weg |
| Abbruch `close` ohne `close_notify`, RST | `ConnectionResetException` | Error |
| Abbruch `close_notify`, Halbschluss (FIN) | `BadHttpRequestException` (Körper unvollständig) | Error |
| HTTP/2, 5 B/s | keine sichtbare (Kestrel bricht die Verbindung ab, `OperationCanceledException` still) | keine Antwort; Protokoll `anfrage.beantwortet status=200` + `anfrage.langsam status=200` |
| **HTTP/2, Abbruch mitten im Upload** | **`IOException`** | Error, Status 500 im Protokoll |
| `Transfer-Encoding: gzip`, CL doppelt | — (Kestrel antwortet vor der App) | 400 von Kestrel, keine Zeile |

- **Folge für den Bau**: Eine Abbildung, die nur `BadHttpRequestException` nach `StatusCode` sortiert (Bauhinweis 2.1/2.2 der R00075), lässt die beiden fett gedruckten Zeilen bei 500 + Error. Eine Abbildung, die jede `IOException` still nimmt oder zu 400 macht, verschluckt echte Ein- und Ausgabefehler der Fachlogik (Ablage, Zertifikate). Die Matrix verlangt darum beides: B7/B13 und P5 (siehe Entscheidung E1).
- **Platzierung**: Eine Middleware, die *vor* `Fehlerprotokoll.Setze` registriert wird (also „zwischen `Anfragekontext` und `Fehlerprotokoll`“ in der Reihenfolge der Aufrufe), liegt **außen**. Sie sieht die Ausnahme nie, denn `Fehlerprotokoll` hat sie schon zu 500 gemacht. Die Abbildung gehört in `Fehlerprotokoll` vor den allgemeinen Fang oder in eine Stelle, die *nach* `Fehlerprotokoll.Setze` registriert wird (Mutant M2).
- Ohne Ausweis liest kein anmeldepflichtiger Weg den Körper: `POST /api/boards` bzw. `POST /api/einrichtung/superadmin` nach Abschluss ergeben sofort 401. Fremde Herkunft ergibt sofort 403, offene Einrichtung sofort 409. Ein Weg ohne Körperlesen (`GET /api/instanz` mit angekündigtem Körper) antwortet sofort 200. Kestrel leert danach etwa 7 s lang und setzt die Verbindung zurück, ohne Zeile.
- Rechte (`PUT /api/boards/{slug}/rechte/{kürzel}`): Ein unbekanntes Board ergibt sofort 404 (Recht vor Körper). Am eigenen Board kommt 408 aus der eigenen Abbildung (CL ≤ 1 024). Info (`PUT /api/boards/{slug}/info`) liest zuerst und antwortet für unbekannte wie eigene Boards 408.
- Nach 50 Tröpfelproben an `/api/sitzung` meldet sich der Superadmin sofort an (200), ohne Fehlversuch und ohne Sperre. Die Tröpfelprobe belegt keinen Prüfplatz, weil das Lesen vor der Anmeldung liegt.
- Kestrel-Grenzen sind nirgends gesetzt (`grep MinRequestBodyDataRate|Limits.` in `KanbanE.Web`: 0 Treffer).

## Kontrollpaar (zuerst grün — beweist, dass die Proben messen)

| # | Variante | Akteur | Aufruf | erwartet heute **und** danach | Linie | heute |
|---|---|---|---|---|---|---|
| C1 | Zügig über der Mindestrate (K1, zweites Szenario) | MI | `POST /api/boards`, 8 000 Leerzeichen + `{"titel":"Getröpfelt"}`, CL 8 023, 1 000 B/s | 201, Boardzahl +1 | L2 roh | 201 (planer, begründet); an der Einrichtung mit kaputtem Körper 400 nach 4,7 s, kein 408 (geprobt) |
| C2 | Echter Programmfehler | SA | Bestandstest `SuperadminFestlegenTests.Wenn_beim_festlegen_etwas_unerwartetes_scheitert_…` | 500 `server.fehler` + Error `anfrage.fehlgeschlagen` | L2 | grün |
| C3 | Anmeldung nach der Flut | A0→SA | nach R1: `POST /api/sitzung` mit gültigem Passwort | 200 sofort | L2 | 200 (geprobt) |

## B — Lieferung des Körpers (Klasse: zu langsam, kaputter Rahmen, Abbruch, Protokollversion)

Im Protokoll heißt jede 408 bzw. 400 genau eine Zeile `anfrage.abgewiesen` mit dem Grund aus Spalte „danach“ (P1). Nie entsteht eine Error-Zeile oder `anfrage.fehlgeschlagen`.

| # | Variante | Akteur | Aufruf (L2 roh, wenn nicht anders genannt) | erwartet danach | heute | Muss/Sollte |
|---|---|---|---|---|---|---|
| B1 | CL, 5 B/s, anonym an der Einrichtung | A0 | `POST /api/einrichtung/superadmin` (offen), CL 4 096, `{"passwort":"` + 1 Byte je 0,2 s | 408 `{"fehler":"anfrage.zu-langsam"}`, `Connection: close`, Einrichtung bleibt offen | 500 + Error (geprobt) | Muss |
| B2 | CL, 5 B/s, anonym an der Anmeldung | A0 | `POST /api/sitzung` (Einrichtung abgeschlossen), CL 4 096; je Variante mit und ohne kaputten `Authorization: Bearer x` | 408 `anfrage.zu-langsam`; keine Zeile `anmeldung.fehlgeschlagen` | 500 + Error (geprobt, beide) | Muss |
| B3 | K1 | MI | `POST /api/boards`, 8 000 Leerzeichen + `{"titel":"Getröpfelt"}`, 5 B/s | 408, Boardzahl gleich | 500 + Error (geprobt) | Muss |
| B4 | Chunked, gültige Chunks getröpfelt | A0 | `POST /api/sitzung`, `Transfer-Encoding: chunked`, je Chunk 1 Byte, 5 B/s | 408 `anfrage.zu-langsam` | 500 (begründet: dieselbe Ausnahme wie B1) | Muss |
| B5 | `Expect: 100-continue`, dann tröpfeln | A0 | wie B1 mit `Expect: 100-continue`; nach `100 Continue` 5 B/s | `100 Continue`, dann 408 | 100, dann 500 + Error (geprobt) | Muss |
| B6 | Chunk-Länge `zz` (K3) | A0, MI | je Weg: `POST /api/einrichtung/superadmin` (offen), `POST /api/sitzung`, `POST /api/boards` (MI) | 400 `anfrage.ungueltig`, nichts angelegt, Einrichtung offen | 500 + Error (geprobt, alle drei) | Muss |
| B7 | **Chunk-Länge mit Überlauf** | A0, MI | `ffffffffffffffffffff\r\n` an `POST /api/sitzung` und `PUT /api/boards/<eigenes>/rechte/niemand` | 400 `anfrage.ungueltig` | **500 + Error `IOException`** (geprobt, beide) | Muss |
| B8 | Kaputter Chunk-Rahmen, weitere Formen | A0 | je Variante an `/api/sitzung`: Daten länger als angekündigt (`2\r\n{}XX`), CL und `Transfer-Encoding: chunked` zugleich mit kaputtem Chunk, Chunk-Erweiterung `;x=` über 4 KiB | 400 `anfrage.ungueltig` (oder 413 `anfrage.zu-gross`, wo Kestrel den Rahmen zählt), nie 5xx | 500 + Error (geprobt: erste zwei) | Muss |
| B9 | Rahmen, den Kestrel selbst abweist | A0 | `Transfer-Encoding: gzip` ohne `chunked`; zwei widersprüchliche `Content-Length` | 400 von Kestrel, keine Zeile der App (Regression) | 400 (geprobt) | Sollte |
| B10 | Abbruch mitten im Körper (K3) | A0 | CL 100, 6 Bytes, dann je Variante `close` ohne `close_notify`, RST, `close_notify`, Halbschluss (FIN) — an `/api/einrichtung/superadmin` und `/api/sitzung` | keine Error-Zeile, kein `anfrage.fehlgeschlagen`, kein 500 im Protokoll. Bei RST und `close`: keine Zeile `anfrage.abgewiesen` (still). Bei `close_notify`/FIN darf 400 `anfrage.ungueltig` stehen (E2) | Error `ConnectionResetException` (2×) bzw. `BadHttpRequestException` (2×) (geprobt) | Muss (Error); Sollte (still) |
| B11 | HTTP/2, 5 B/s | A0 | L2 h2: `POST /api/einrichtung/superadmin`, 4 096 Bytes, `--limit-rate 5` | keine Error-Zeile, kein 500; Kestrel bricht die Verbindung ab (408 nicht verlangt) | grün, aber Protokoll `status=200` und `anfrage.langsam status=200` (geprobt) | Muss (Regression); Sollte: nicht `status=200` |
| B12 | **HTTP/2, Abbruch mitten im Upload** | A0 | L2 h2: wie B11 mit 50 B/s, Client bricht nach 2 s ab | keine Error-Zeile, kein 500 im Protokoll | **Error `IOException`, Status 500** (geprobt) | Muss |
| B13 | Echter Lesefehler bleibt einer | — | E1: nur Ausnahmen aus der Lesestelle werden abgebildet | siehe P5 | — | Muss |
| B14 | Größe bleibt 413 | A0 | `/api/sitzung` chunked 20 KB; CL 20 000 | 413 `anfrage.zu-gross` (Regression, `Jsonanfrage` fängt 413 weiter selbst) | 413 (geprobt) | Muss |
| B15 | Weg ohne Körperlesen | A0, MI | `GET /api/instanz` mit CL 4 096, getröpfelt; `POST /api/boards/{slug}/benutzt` mit Körper | sofort 200 bzw. 413 ungelesen, keine Error-Zeile (Regression) | 200 sofort (geprobt); 413 (begründet, R00075) | Sollte |
| B16 | Kein Desync nach kaputtem Rahmen | A0 | Keep-Alive (ohne `Connection: close`): `zz`-Chunk + direkt dahinter `GET /api/instanz HTTP/1.1` auf derselben Verbindung | genau **eine** Antwort (400), danach schließt die Verbindung; die angehängte Anfrage wird nie beantwortet | eine Antwort (500), Verbindung zu (geprobt) | Muss |
| B17 | Verbindung nach 408 zu | A0 | wie B1 mit Keep-Alive | `Connection: close` in der 408, danach keine zweite Anfrage auf derselben Verbindung | `Connection: close` an der 500 (geprobt) | Muss |

## K — Allquantor über jeden Weg (K2) und Beschreibung (K5)

| # | Variante | Erwartet danach | heute | Muss/Sollte |
|---|---|---|---|---|
| K2a | Alle Wege mit `requestBody` in `openapi.json` plus die beiden Herkunftswege, gleichzeitig, im Zustand ihres Beispielkörpers, Anfang des Beispiels mit 5 B/s, CL 4 096 (Rechte: CL ≤ 1 024, sonst sofort 413) | je 408 `anfrage.zu-langsam`, nie 5xx; 0 Error-Zeilen in der ganzen Probe | 18 Wege 500 (planer, gezählt); 2 einzeln geprobt (B1, B3) | Muss |
| K2b | Positivkontrolle | Zahl der Proben = Zahl der Wege mit `requestBody` + 2. Ein neuer Weg ohne Probe → rot | — | Muss |
| K2c | Je Weg chunked mit Überlauf-Länge (B7) | je 400 `anfrage.ungueltig`, nie 5xx — dieselbe Tabelle, zweite Spalte | 500 (geprobt an 2 Wegen) | Sollte (B7 an zwei Wegen ist Muss) |
| K5 | Beschreibungsprüfung | Jeder Weg aus K2a nennt 408 `anfrage.zu-langsam` neben 400, 413, 415 | 6 von 24 (planer, gezählt) | Muss |

## O — Reihenfolge und Orakel (Regression; die Abbildung darf nichts davon verschieben)

| # | Variante | Akteur | Aufruf, Körper getröpfelt mit 5 B/s | erwartet heute **und** danach | heute | Muss/Sollte |
|---|---|---|---|---|---|---|
| O1 | Ausweis vor Körper | A0 | `POST /api/boards`, `POST /api/gibt-es-nicht`, `POST /api/einrichtung/superadmin` (abgeschlossen) | sofort 401 `anmeldung.erforderlich`, **byte-gleich** für alle drei (außer `Date`, Kennung), kein 408 | 401 sofort (geprobt an der Einrichtung) | Muss |
| O2 | Herkunft vor Körper | X | `POST /api/einrichtung/superadmin` (offen), `POST /api/boards` mit Sitzung von MI | sofort 403 `herkunft.unzulaessig` | 403 sofort (geprobt) | Muss |
| O3 | Einrichtungssperre vor Körper | A0 | bei offener Einrichtung `POST /api/sitzung`, `POST /api/boards` | sofort 409 `einrichtung.offen` | 409 sofort (geprobt) | Sollte |
| O4 | Recht vor Körper (Rechte-Weg) | MI | `PUT /api/boards/<unbekannt>/rechte/x` und `PUT /api/boards/personal/rechte/x` (Board ohne Recht) | sofort 404 `board.nicht-gefunden`, byte-gleich für unbekannt und fremd, **kein 408**, Zeile `recht.abgewiesen grund=board-unbekannt` ohne `boardId` | 404 sofort (geprobt: unbekannt; fremd begründet) | Muss |
| O5 | Eigenes Board am Rechte-Weg | MI | `PUT /api/boards/<eigenes>/rechte/niemand`, CL 200 | 408 `anfrage.zu-langsam`, Zeile `recht.abgewiesen grund=zu-langsam boardId=…` bleibt (eigene Abbildung über `Rohkoerper`) | 408 (geprobt) | Muss |
| O6 | Lesen vor Board (Info, Boards) | MI | `PUT /api/boards/<unbekannt>/info`, `…/personal/info`, `…/<eigenes>/info` | je 408, gleich für alle drei | 408 (geprobt: unbekannt, eigenes) | Muss |
| O7 | Nichts geschrieben | MI | nach B3, B6, K2a: Boardzahl, Aufgabenzahl, Rechte, Info-Version | vorher = nachher | — | Muss |

## R — Ressourcen (Leitplanke 12)

| # | Variante | Erwartet danach | heute | Muss/Sollte |
|---|---|---|---|---|
| R1 | 50 gleichzeitige anonyme Tröpfelproben an `/api/sitzung` (5 B/s, CL 4 096); währenddessen `GET /api/instanz`; danach C3 | 50 × 408, **0** Error-Zeilen, `GET /api/instanz` beantwortet, bevor die Proben enden, C3 200 | 50 × 500, **50 Error-Zeilen**; Instanz 200 nach 0,01 s; RSS 323 → 325 MB (geprobt) | Muss (Error-Zahl); Sollte (Rest) |
| R2 | Keine eigene Mindestrate, keine Schonfrist, keine Verbindungsgrenze | `grep -rn "MinRequestBodyDataRate\|MinResponseDataRate\|MaxConcurrent\|Limits\." Source/KanbanE.Web` → 0 Treffer | 0 (geprobt) | Muss |
| R3 | Die Abbildung hält nichts fest | Die 408 bzw. 400 wird geschrieben, sobald Kestrel wirft. Kein Warten, kein Wiederholen, kein Nachlesen des Rests | begründet | Sollte |

## P — Protokoll

| # | Variante | Erwartet danach | heute | Muss/Sollte |
|---|---|---|---|---|
| P1 | Zeilen je Abweisung (K4) | B1/B3: genau eine `anfrage.abgewiesen status=408 grund=anfrage.zu-langsam`; B6/B7: genau eine `… status=400 grund=anfrage.ungueltig`; 0 Error, 0 `anfrage.fehlgeschlagen`. Markenwort `Getröpfelt` im Körper: in keiner Zeile (Positivkontrolle: das Wort steht im gesendeten Körper) | Error `anfrage.fehlgeschlagen` (geprobt); Körpertext 0× im Log (geprobt) | Muss |
| P2 | Grund nur aus fester Menge | `grund` ∈ {`anfrage.zu-langsam`, `anfrage.ungueltig`}, nie `Exception.Message`, kein Chunk-Kopf, keine Kopfzeile; Probe: Chunk-Länge `Marke218zz` → kein `Marke218` im Log | begründet | Muss |
| P3 | `anfrage.langsam` bei 408 | wie heute (Warning mit `status=408`), bis E3 entschieden ist | Warning `anfrage.langsam status=500` (geprobt) | Sollte |
| P4 | Echter Programmfehler | C2 bleibt grün | grün | Muss |
| P5 | **Echte `IOException` außerhalb der Lesestelle** | Eine `IOException` aus der Fachlogik nach dem Lesen (Testdoppel, z. B. `BoardAnlegen` bzw. Ablage wirft `IOException` ohne Abbruch durch den Client) → 500 `server.fehler` + Error `anfrage.fehlgeschlagen ausnahme=IOException` | 500 + Error (begründet) | Muss (R00075: „ein echter Programmfehler bleibt 500 mit Error-Zeile“) |

## J — R10 fasst die Tür eng (K6) und toter Fang (B0765)

| # | Variante | Erwartet danach | heute | Muss/Sollte |
|---|---|---|---|---|
| J1 | M16: neue Hilfsmethode in `Jsonanfrage.cs` mit `JsonDocument.Parse(inhalt)` | R10 rot mit `KanbanE.Web/Jsonanfrage.cs:<zeile>` | grün (Datei ganz ausgenommen, 208-security-reviewer-2) | Muss |
| J2 | M16b: `Utf8JsonReader leser = new(inhalt);` in `Jsonanfrage.cs` | R10 rot mit Datei und Zeile | grün (begründet: Muster `\bnew\s+Utf8JsonReader\b` trifft zieltypisiertes `new(` nicht) | Muss |
| J3 | Zweite **gleichlautende** Lesezeile `anfrage.Body.ReadAtLeastAsync(…)` in einer anderen Methode von `Jsonanfrage.cs` | R10 rot. Die Ausnahme zählt Fundstellen (genau 1), sie vergleicht nicht den Zeilentext | grün (begründet) | Muss |
| J4 | Drei Formen in jeder Datei (Testfälle in `R10_die_Pruefung_erkennt_einen_eigenen_Koerperleser`) | `Utf8JsonReader x = new(bytes);`, `new System.Text.Json.Utf8JsonReader(bytes)`, `JsonObject.Parse(text)` → erkannt | nicht erkannt (begründet am Muster) | Muss |
| J5 | Klasse über K6 hinaus | `JsonArray.Parse(…)`, `JsonValue.Parse(…)`, `var strom = anfrage.Body;` (Body ohne `Request.`), `Features.Get<IRequestBodyPipeFeature>()`, `using L = System.Text.Json.Utf8JsonReader;` → erkannt | nicht erkannt (begründet) | Sollte |
| J6 | Benannte Leser mit ganzer Datei (`Stufeneingabe.cs`, `Jsonkoerper.cs`) | Ausnahme je Datei mit fester Zahl der Fundstellen. Eine zusätzliche Leseform dort → rot | grün (begründet) | Sollte |
| J7 | Bestand | R10-Tests und `R10_jeder_benannte_Leser_hat_noch_eine_Fundstelle` grün, Tür-Tests grün | grün | Muss |
| J8 | B0765 | `Stufeneingabe.Lies` mit `{"stufe":"\ud800"}` → `anfrage.ungueltig` ohne `catch`; Mutant „ohne Textprüfung“ → Wurf, rot. `Jsonanfrage.Textfeld` ohne `catch (InvalidOperationException)`: Jeder der 29 Aufrufe bekommt ein Dokument aus `Jsonanfrage.LiesObjekt` (grep-Probe im Test oder im Review) | — | Muss (Unit); Sollte (grep) |

## M — Mutanten (je einer, Suite muss rot werden; zurück mit `git checkout HEAD -- <pfad>` + `touch` + erzwungenem Neubau)

| # | Mutant | wird rot |
|---|---|---|
| M1 | Abbildung entfernt | B1–B7, B10, B12, K2a (genau die 18 Wege ohne eigenen Fang), R1, P1 |
| M2 | Abbildung als Middleware **vor** `Fehlerprotokoll.Setze` registriert (außen) | B1, B3, B6 (500) |
| M3 | jede `BadHttpRequestException` → 408 | B6, B8 (408 statt 400) |
| M4 | jede `BadHttpRequestException` → 400 | B1, B3, K2a (400 statt 408) |
| M5 | jede `IOException` still bzw. → 400 | P5 |
| M6 | nur `BadHttpRequestException` abgebildet, `IOException` nicht | B7, B12 |
| M7 | Grund aus `fehler.Message` bzw. Ausnahmetyp | P2 |
| M8 | Abbildung ohne `!Response.HasStarted` | Sollte: Test mit Antwort, die schon begonnen hat, und Lesefehler danach (künstlich) |
| M9 | `.Fehler(408, …)` an einem Weg entfernt | K5 |
| M10 | ein Weg aus der Probenliste der Abtastung entfernt | K2b |
| M11 | R10-Ausnahme wieder je Datei | J1, J2, J3 |
| M12 | Rechte ohne eigene 408-Abbildung | O5 (Zeile `recht.abgewiesen … boardId` fehlt) |

## Entscheidungen (offen → Empfehlung)

- **E1 Woran erkennt die Kette einen Lesefehler?** Empfehlung: an der **einen Lesestelle**. `Jsonanfrage.LiesBegrenztAsync` übersetzt jede Ausnahme aus `Body.ReadAtLeastAsync` außer 413: `BadHttpRequestException` 408 → zu langsam; `BadHttpRequestException` 400 und `IOException` bei lebender Verbindung (Überlauf) → ungültig; `ConnectionResetException`, `ConnectionAbortedException` und `IOException` bei gesetztem `RequestAborted` → Abbruch. Die Übersetzung geht in eine eigene interne Ausnahme bzw. eine Marke im `HttpContext` (z. B. ein Ausnahmefilter `when (Merke(…))`, der `false` liefert). Die Kette bildet nur das ab. So wird B7/B12 grün, ohne P5 zu brechen. Verworfen sind „`IOException` allgemein“ (bricht P5) und „nur `BadHttpRequestException`“ (B7, B12 bleiben 500). Die Regel steht weiter an einer Stelle, weil es nur eine Lesestelle gibt.
- **E2 Abbruch mit `close_notify` oder Halbschluss**: Kestrel meldet ihn als unvollständigen Körper (400) und kann ihn nicht von einem kurzen Körper unterscheiden. Empfehlung: Dort ist 400 `anfrage.ungueltig` mit Information-Zeile zulässig. Muss ist nur „keine Error-Zeile, kein 500“. RST und `close` bleiben still.
- **E3 `anfrage.langsam` bei 408** (Warning, Signal für langsamen *Server*): Eine anonyme Flut erzeugt heute und danach je Probe eine Warning. Empfehlung: unverändert lassen. Die Frage gehört dem observability-reviewer.
- **E4 HTTP/2**: Kestrel bricht bei Unterschreiten der Rate die ganze Verbindung ab, eine 408 ist dort nicht möglich. Empfehlung: Für h2 gilt nur „keine Error-Zeile, kein 500“ (B11, B12). Die Protokollzeile `status=200` ist Sollte.

## Nicht abgedeckt

- L3 Proxy: Das Projekt hat keinen vorgelagerten Server.
- Tröpfeln der **Kopfzeilen** (Slowloris): Das regelt Kestrel (`RequestHeadersTimeout`), bevor die App etwas sieht. Die Karte berührt es nicht.
- Speicher je Verbindung: Der Puffer ist so groß wie `Content-Length`, höchstens 16 KiB anonym und 256 KiB mit Konto an Kommentar und Aufgabenänderung. Er wird sofort angelegt und hält sich bei 241 B/s bis etwa 18 min. Das ist Bestand und eine Betriebsfrage nach Leitplanke 12, nicht Teil dieser Karte (siehe Bericht, Anmerkung).
- Antwortrate (`MinResponseDataRate`): Die Körper der Antworten sind klein, kein Weg der Karte schreibt große Antworten.
