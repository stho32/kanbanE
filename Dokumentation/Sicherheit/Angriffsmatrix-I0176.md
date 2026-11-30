# Angriffsmatrix I0176/I0178 — Info-Bereich am Board: Text je Board lesen und setzen, live über den Ereignisstrom, Markdown im Browser

**Karte**: #176 · **Anforderung**: [R00022](../../Anforderungen/R00022-info-bereich-am-board.md) (I0176 lesen/setzen/anzeigen, I0178 live) · **Grundlage**: [ADR-0030](../ADRs/0030-info-bereich-am-board-text-je-board-eigener-markdown-renderer-live-ueber-den-gemeinsamen-ereignisstrom-und-lage-je-betrachter.md), A00079–A00084, [X00012](../Architektur/Aspekte/X00012-live-ereignisse-und-stroeme.md), [X00013](../Architektur/Aspekte/X00013-darstellung-fremden-textes.md), PO-Entscheidungen #176 · **Vergleich**: ADR-0022/R00014 (404 gleichförmig, Herkunft, 413/415), ADR-0017 (Protokoll ohne Inhalte)
**Stand**: `karte/176` @ `3655201` (vor dem Bau) · **Verfasst**: security-reviewer, Lauf 176-security-reviewer-1, 2026-11-30
**Zweck**: Abnahme für den Bau. Jede Zeile ist ein Test, den der entwickler zuerst baut (Gegeben → Anfrage → Erwartet). Die Zeilen decken die **Klasse** ab; wo eine Zeile „je Variante“ sagt, ist die ganze Liste ein Testfall mit Aufzählung, nicht ein Beispiel.

## Schutzziel

1. **Vertraulichkeit je Board**: Text, Bearbeiter, Version und selbst die Existenz eines Boards erfährt nur, wer es sieht (ab `eingeladen`, Superadmin ohne Zeile) — über `GET …/info`, `PUT …/info`, den Strom und jede Fehlerantwort.
2. **Integrität**: setzen nur ab `bearbeiten`; Bearbeiter ist immer der angemeldete Benutzer (nie aus dem Körper); kein stilles Überschreiben einer Version, die mitgeschickt wurde.
3. **Fremdtext ist nur Text**: ein feindlicher Bearbeiter oder Agent bringt in keinem Betrachter Code zur Ausführung, lädt nichts nach und öffnet nur `http(s)`-Adressen mit Rechner — der Info-Text ist ein **gespeicherter** Weg zu **allen** Betrachtern, auch Administratoren und Superadmin (dieselbe Herkunft: jedes Skript im Bereich handelte mit deren Sitzung, die Herkunftsprüfung hielte es nicht auf).
4. **Verfügbarkeit**: weder Flut noch Ströme noch Fremdtext legen Server, Board-Betrachter oder fremde Schreiber lahm.
5. **Protokoll**: der Text steht nie im Protokoll (Leitplanke 11, ADR-0017).

## Akteure

| Kürzel | Wer | Recht auf „Entwicklung“ |
|---|---|---|
| A0 | ohne Sitzung (kein Cookie, kaputtes Cookie, abgelaufene, abgemeldete oder nach Passwortwechsel gelöschte Sitzung) | — |
| A1 | `ka`, angemeldet — `bearbeiten` auf **„Personal“** (fremdes Board) | keines |
| A2 | `jb`, angemeldet | `eingeladen` |
| A3 | `st`, angemeldet (auch als **feindlicher Bearbeiter**: Quelle des Fremdtexts) | `bearbeiten` |
| A4 | **Agent**: API-Client mit der Sitzung eines Benutzers (heute); mit Key, sobald I0031 gebaut ist | wie sein Benutzer |
| K | `mi` (Administratorin), `sa` (Superadmin ohne Zeile in `BoardRecht`) — Kontrolle | `administrator` / — |
| F | fremde Seite im Browser eines angemeldeten Opfers: **cross-site** (andere Domäne) und **same-site** (anderer Port desselben Rechners, z. B. eine zweite Instanz) | — |

Boards: „Entwicklung“ (Slug `entwicklung`), „Personal“ (`personal`, A1 bearbeitet), `gibtsnicht` (kein Board).

## Linien

- **L1** Einheit/Integration in-process (Interactoren `BoardInfoLesen`/`BoardInfoSetzen` mit SQL Server, `Infotextpruefung`, `Infotakt`, `Stromplaetze`, `Ereignisverteiler`; Renderer in Node).
- **L1b** Browser (Chromium headless, die ganze Belegliste in **einer** Seite, ADR-0029).
- **L2** echtes Programm über Kestrel und die ganze Middleware-Kette (Herkunftsprüfung → Routing → Anmeldepflicht → Endpunkt), API-Treiber der Akzeptanztests; Pfad-, Kopf- und Übertragungsvarianten **nur** hier aussagekräftig.
- **L3** vorgelagerter Proxy: **nicht abgedeckt** — das Projekt betreibt Kestrel direkt über HTTPS (ADR-0030 Festlegung 6 f).

## Spalte „heute“

Die drei Wege gibt es heute nicht. „heute“ ist **aus dem Code begründet, nicht geprobt** (Auftrag: Nachtbetrieb, keine Testläufe): `Herkunftspruefung` (`Source/KanbanE.Web/Anmeldung/Herkunftspruefung.cs`) läuft vor dem Routing für jede Methode außer GET/HEAD/OPTIONS; `Anmeldepflicht` (`Anmeldepflicht.cs`) für alles unter `/api` → 401 ohne Sitzung; mit Sitzung endet jeder unbekannte Weg im Fallback `MapFallback("/api/{**rest}")` → **404 leer** (`weg.unbekannt`, `Webanwendung.cs:90`). Kürzel: **fehlt-401** = ohne Sitzung 401, **fehlt-404** = mit Sitzung 404 Fallback, **403-h** = 403 `herkunft.unzulaessig` (Bestand, bleibt), **—** = Oberfläche fehlt.

## Kontrollpaar (zuerst grün, heute und danach)

| # | Variante | Akteur | Anfrage | erwartet | Linie | heute |
|---|---|---|---|---|---|---|
| K1 | berechtigt setzen | A3 | `PUT /api/boards/entwicklung/info`, `Origin` eigene, `Content-Type: application/json`, `{"text":"# Limits"}` | 200, Version 1, `geaendertVon.kuerzel = "st"`; Lesen liefert genau das | L1, L2 | fehlt-404 |
| K2 | berechtigt lesen | A2 | `GET /api/boards/entwicklung/info` | 200 mit Text von K1 | L1, L2 | fehlt-404 |
| K3 | berechtigt verbinden | K (`mi`) | `GET /api/ereignisse?board=entwicklung` | 200 `text/event-stream`, nach K1 genau ein `info.geaendert` | L2 | fehlt-404 |
| K4 | Admin und Superadmin | K | wie K1 mit `mi` und mit `sa` | 200 | L2 | fehlt-404 |

Eine Probe, die K1–K4 nicht grün hat, misst nichts. Jede Abweisungszeile unten prüft zusätzlich **Zustand unverändert** (Text, Version, Bearbeiter, Zeitpunkt vorher = nachher; kein `MeldenAsync`).

## A — Zugriff auf `GET`/`PUT …/info` (IDOR, Existenz, Rolle, Agent)

| # | Variante | Akteur | Anfrage | erwartet (danach) | Linie | heute |
|---|---|---|---|---|---|---|
| A1 | kein Cookie / kaputtes Cookie / abgelaufene / abgemeldete / nach Passwortwechsel gelöschte Sitzung | A0 | GET und PUT auf `entwicklung` und auf `gibtsnicht` | 401 `anmeldung.erforderlich`, gleicher Rumpf für beide Boards, Text unverändert | L2 | fehlt-401 |
| A2 | fremdes Board lesen (IDOR) | A1 | `GET /api/boards/entwicklung/info` | 404 `board.nicht-gefunden`, Rumpf **Byte für Byte** gleich wie für `gibtsnicht` (Status, Kopfzeilen ohne `Date`, Körper) | L1, L2 | fehlt-404 |
| A3 | fremdes Board setzen (IDOR, auch mit `bearbeiten` auf „Personal“) | A1 | `PUT …/entwicklung/info` mit gültigem Körper | 404 wie A2; Text, Version, Bearbeiter unverändert; **kein** Takteintrag für „Entwicklung“ (danach setzt `st` sofort → 200) | L1, L2 | fehlt-404 |
| A4 | Existenz über die Körperprüfung erkennen | A1 | `PUT …/entwicklung/info` und `PUT …/gibtsnicht/info` je mit ungültigem Körper (kein JSON, 413, `text` fehlt) | je Fall dieselbe Antwort für beide Slugs (400/413/415 kommen vor 404 — Reihenfolge ADR-0030 Festlegung 2) | L2 | fehlt-404 |
| A5 | Existenz über 403/503 erkennen | A1 | 20 × `PUT …/entwicklung/info` in 1 s | 20 × 404, nie 403, nie 503 (Takt erst nach der Rechteprüfung) | L1, L2 | fehlt-404 |
| A6 | eingeladen liest | A2 | GET | 200 | L1, L2 | fehlt-404 |
| A7 | eingeladen setzt | A2 | PUT mit gültigem Körper, mit und ohne `version` | 403 `recht.fehlt`, Text unverändert, kein Ereignis, **kein Takteintrag** (danach `st` sofort → 200) | L1, L2 | fehlt-404 |
| A8 | Massenzuweisung | A3 | `{"text":"x","geaendertVon":{"kuerzel":"mi"},"geaendertAm":"2020-01-01T00:00:00Z","boardId":2,"benutzerId":1,"personId":9}` | 200; Bearbeiter = `st` (bzw. seine Person), Zeitpunkt = Uhr des Servers, gesetzt nur „Entwicklung“ (Pfad entscheidet); unbekannte Felder ohne Wirkung | L1, L2 | fehlt-404 |
| A9 | Agent mit Sitzung eines Bearbeiters | A4 (`st`) | PUT | 200 — der Text ist keine Board-Einstellung (PO #176) | L2 | fehlt-404 |
| A10 | Agent mit Sitzung eines Eingeladenen | A4 (`jb`) | PUT | 403 wie A7 | L2 | fehlt-404 |
| A11 | Recht entfällt zwischen zwei Lesen | A2 → Recht entzogen | GET, Recht entziehen, GET | 200, dann 404 wie A2 — sofort, kein Zwischenspeicher der Rechte | L1, L2 | fehlt-404 |
| A12 | Slug-Varianten | A1, A3 | `/api/boards/Entwicklung/info`, `/api/boards/entwicklung/info/`, `/api/boards/entwicklung//info`, `/api/boards/entwicklung%2Finfo`, `/api/boards/..%2Fentwicklung/info`, `/api/boards/entwicklung/INFO`, `//api/boards/entwicklung/info` | je Variante **dasselbe Ergebnis wie für den kanonischen Weg** derselben Person (A1 404, A3 200 bzw. 404 für alle Nicht-Treffer) oder 404 `weg.unbekannt`; **nie** 200 ohne Rechteprüfung, nie 500, nie 200 ohne Sitzung | L2 | fehlt-404 |
| A13 | Prüfung an einer Stelle | — | Architektur-/Einheitstest | beide Interactoren rufen `RechteRepository.FindeSichtbaresAsync` und `Darf`; Mutant „Prüfung entfernt“ je Interactor → A2/A3/A7 rot | L1 | — |

## B — Herkunft (CSRF), Methode, Inhaltstyp

| # | Variante | Akteur | Anfrage | erwartet (danach) | Linie | heute |
|---|---|---|---|---|---|---|
| B1 | fremde Herkunft | F mit Sitzung von A3 | PUT mit `Origin: https://fremd.example`, `Origin: null`, eigener Rechner mit anderem Port, `http` statt `https` | 403 `herkunft.unzulaessig`, Text unverändert, kein Takteintrag | L2 | 403-h |
| B2 | Herkunft fehlt, Abrufstelle fremd | F mit Sitzung von A3 | PUT ohne `Origin`, `Sec-Fetch-Site: cross-site` bzw. `same-site` | 403 `herkunft.unzulaessig` | L2 | 403-h |
| B3 | Methode überschreiben | F / A3 | `POST …/info` mit `X-HTTP-Method-Override: PUT`, `PATCH …/info`, `DELETE …/info` | kein Setzen (404/405 nach Bestand), Text unverändert; der Weg wertet keinen Überschreibungs-Kopf aus | L2 | fehlt-404 |
| B4 | einfacher Formularversand | F | `POST` als `text/plain` / `application/x-www-form-urlencoded` mit JSON-förmigem Körper | kein Setzen (Herkunft 403, sonst 404/405); und für `PUT` mit diesen Typen 415 `anfrage.kein-json` | L2 | 403-h |
| B5 | Inhaltstyp | A3 | PUT ohne `Content-Type`, `text/plain`, `application/json; charset=utf-16`, `application/jsonx` | 415 `anfrage.kein-json` (Bestand `Jsonanfrage.IstJson`) | L2 | fehlt-404 |
| B6 | lesend mit fremder Herkunft | F mit Sitzung von A2 | `GET …/info` cross-site (`fetch` mit `credentials: "include"`) | Antwort für F **nicht lesbar**: kein `Access-Control-Allow-Origin` in der Antwort (kein CORS); Sitzungscookie `SameSite=Lax` wird cross-site bei `fetch` nicht gesendet → 401 | L2 | fehlt-401 |
| B7 | Zwischenspeicher | A2 | GET | `Cache-Control: no-store` (Bestand Anmeldepflicht) | L2 | ja |

## C — Körper, Form und Größe (`PUT`)

| # | Variante | Akteur | Anfrage | erwartet (danach) | Linie | heute |
|---|---|---|---|---|---|---|
| C1 | Grenze genau | A3 | 10 000 Codepunkte als BMP, als Ersatzpaare (`\ud83d\ude00` × 10 000, rund 120 040 Byte), als `\r\n`-Zeilen | 200; Lesen: 10 000 Codepunkte mit `\n` | L1, L2 | fehlt-404 |
| C2 | eins drüber | A3 | 10 001 Codepunkte (je Schreibweise aus C1) | 400 `info.text-zu-lang`, Text unverändert | L1, L2 | fehlt-404 |
| C3 | verbotene Zeichen | A3 | `\u0000`; einzelnes `\ud83d`; einzelnes `\udc00`; vertauschtes Paar `\ude00\ud83d` | 400 `info.text-ungueltig` | L1, L2 | fehlt-404 |
| C4 | ungültiges UTF-8 im Körper | A3 | rohe Bytes `C0 AF`, `ED A0 80`, `FF` im String | 400 (Körper unlesbar), **nie 500** | L2 | fehlt-404 |
| C5 | falscher Typ | A3 | `text` fehlt, `null`, Zahl, Array, Objekt; Wurzel kein Objekt (`[]`, `"x"`) | 400 `info.text-ungueltig` bzw. Bestandscode für unlesbaren Körper | L1, L2 | fehlt-404 |
| C6 | Version falsch | A3 | `version`: `-1`, `"1"`, `1.5`, `1e3`, `true`, `2147483648`, `1e400`, `{}` | 400 `info.version-ungueltig`, nie 500 | L1, L2 | fehlt-404 |
| C7 | Version `null` | A3 | `{"text":"x","version":null}` | siehe Entscheidung E1 (Empfehlung: 400 `info.version-ungueltig`) | L1, L2 | fehlt-404 |
| C8 | Verschachtelungsbombe | A3 | `{"text":"x","y":[[[[…]]]]}` mit 1 000 Ebenen (unter 128 KiB) | 400, nie 500, kein Stapelüberlauf | L2 | fehlt-404 |
| C9 | Länge im Kopf zu groß | A3 | `Content-Length: 131073` | 413 `anfrage.zu-gross` **vor** dem Lesen | L2 | fehlt-404 |
| C10 | chunked zu groß | A3 | chunked 1 MiB | 413 `anfrage.zu-gross`; gelesen höchstens Grenze + Rahmen; Prozessspeicher wächst nicht um 1 MiB | L2 | fehlt-404 |
| C11 | chunked gültig | A3 | chunked, 120 040 Byte (C1, Ersatzpaare) in Stücken zu 4 KiB | 200 — die Rahmengrenze (`HoechstgroesseMitTransportrahmenInByte`, heute fest 128 KiB für 16 KiB Nutzlast) wird **aus der übergebenen Grenze abgeleitet**, nicht festgehalten | L2 | fehlt-404 |
| C12 | `Content-Length` widersprüchlich | A3 | `Content-Length: 100`, Körper 200 Byte; `Content-Length: 200`, Körper 100 Byte und Verbindung offen | 400 bzw. Abbruch durch Kestrel; kein Setzen mit abgeschnittenem Text | L2 | fehlt-404 |
| C13 | Tröpfeln | A3 | `Content-Length: 120000`, 1 Byte/s | Kestrel bricht ab (Mindestrate); **kein Takteintrag**, kein Setzen; parallel setzt `st` aus zweiter Verbindung → 200 | L2 | fehlt-404 |
| C14 | doppelter Schlüssel | A3 | `{"text":"a","text":"b"}` | siehe Entscheidung E2 (Empfehlung: Bestand — der letzte gilt, wie `JsonElement.TryGetProperty`; dokumentiert) | L1 | fehlt-404 |
| C15 | Steuer- und Richtungszeichen im Text | A3 | U+0001–U+001F (außer `\n`, `\t`), U+202E, U+200B, U+FEFF | 200, gespeichert wie gesendet (nur `\r` normalisiert); Darstellung siehe H | L1 | fehlt-404 |

## D — Wettlauf, Version und Flut beim Setzen

| # | Variante | Akteur | Anfrage | erwartet (danach) | Linie | heute |
|---|---|---|---|---|---|---|
| D1 | verbrauchte Version | A3 zweimal | Version 3 gelesen; `PUT version:3` → 200 (4); 1 s später `PUT version:3` | 409 `info.veraltet` **ohne Text** im Rumpf; Text der ersten Fassung bleibt; kein Ereignis | L1, L2 | fehlt-404 |
| D2 | „nie gesetzt“ erwartet | A3 | `version:0` auf gesetztes Board | 409 | L1, L2 | fehlt-404 |
| D3 | Rennen um die erste Zeile | 20 Schreiber, Repository ohne Takt | 20 × `SchreibeAsync(version:0)` gleichzeitig | genau 1 × gesetzt, 19 × veraltet, genau **eine** Zeile in `dbo.BoardInfo`; **zusätzlich deterministisch**: Doppelschlüssel (`2627`/`2601`) über Testnaht erzwungen → ein Wiederholungsversuch als `UPDATE`, kein 500 | L1 | — |
| D4 | Flut über die API | A3 | 10 verschiedene Texte in 1 s (gestellte Uhr) und 20 gleichzeitig | 1 × 200, Rest 503 `info.zu-schnell` mit `Retry-After: 1`; gelesen der erste Text; genau **ein** `MeldenAsync` | L1, L2 | fehlt-404 |
| D5 | Takt atomar | — | `Infotakt.Reserviere` zweimal zur selben Uhrzeit, und mit Testnaht zwischen Lesen und Schreiben des Eintrags | zweiter Aufruf `false` in **beiden** Fällen; Mutant „lesen, dann schreiben“ → rot (deterministisch, nicht über Threads mit Barrier) | L1 | — |
| D6 | Takt durch Unberechtigte verbrauchen | A0, A1, A2, F | je 50 PUT/s auf „Entwicklung“ | 401/404/403/403-h; danach `st` sofort 200 — **kein** Weg vor der Rechteprüfung reserviert | L1, L2 | fehlt-404 |
| D7 | Takt durch ungültigen Körper verbrauchen | A3 | 400/413/415 in Folge, dann gültig | gültiges Setzen 200 (Körperfehler reservieren nicht) | L1, L2 | fehlt-404 |
| D8 | Takt-Speicher wächst | A1 | 10 000 verschiedene Slugs | Zahl der Takteinträge unverändert (Eintrag nur je sichtbarem Board nach Rechteprüfung) | L1 | — |
| D9 | unveränderter Text | A3 | derselbe Text noch einmal (nach 1 s) | 200 mit altem Stand, Version/Bearbeiter/Zeit gleich, **kein** Ereignis | L1, L2 | fehlt-404 |
| D10 | Lesen nach Weckruf | 100 Sichten | 10 Setzen in 10 s | Zahl der `GET …/info` ≤ 100 × Zahl der Ereignisse + 100 (eins je Sicht und Ereignis, plus Wiederverbinden); Zähler am Lese-Endpunkt, nicht Wanduhr | L1b/L2 | — |

Hingenommen (ADR-0030, nicht Teil der Abnahme): ein Bearbeiter, der jede Sekunde setzt, hält den Takt für alle anderen Schreiber des Boards (503); ein Skript ohne `version` überschreibt still.

## E — Ereignisstrom: Zugriff (`GET /api/ereignisse?board=`)

| # | Variante | Akteur | Anfrage | erwartet (danach) | Linie | heute |
|---|---|---|---|---|---|---|
| E1 | ohne Sitzung (alle Varianten aus A1) | A0 | `?board=entwicklung` | 401, **kein** Strom, kein Platz belegt | L2 | fehlt-401 |
| E2 | Abo eines fremden Boards | A1 | `?board=entwicklung` | 404 `board.nicht-gefunden`, Rumpf Byte für Byte gleich wie `?board=gibtsnicht` und wie A2; kein Platz belegt (danach elf Versuche → elfmal 404, nie 503) | L2 | fehlt-404 |
| E3 | `board` fehlt, leer, doppelt | A3 | ohne `board`; `board=`; `board=entwicklung&board=personal`; `board[]=entwicklung` | 400 (doppelt: 400, **nie** Abo auf eines von beiden nach Zufall) | L2 | fehlt-404 |
| E4 | Slug-Varianten | A1, A3 | `board=Entwicklung`, `board=entwicklung%00`, `board=entwicklung%0d%0aX:1`, `board=../entwicklung`, 8 KiB langer Wert | gleiches Ergebnis wie der kanonische Slug oder 404; nie 200 ohne Rechteprüfung; der Wert erscheint nicht ungekürzt im Protokoll | L2 | fehlt-404 |
| E5 | Recht entzogen | A2 mit offenem Strom | Recht entziehen | Strom endet spätestens beim nächsten Herzschlag (im Test 1 s), `strom.beendet grund=recht`; Platz frei | L2 | fehlt-404 |
| E6 | **Sitzung endet** (fehlt in ADR-0030 → M1) | A2 mit offenem Strom | Abmelden in anderem Tab; Passwortwechsel (löscht Sitzungen); Ablauf; Leerlauf überschritten | Strom endet spätestens beim nächsten Herzschlag, `grund=sitzung`; der Herzschlag **verlängert den Leerlauf nicht** (E3 der Entscheidungen) | L2 | fehlt-404 |
| E7 | Herkunft beim Strom | F (same-site, anderer Port) mit Sitzung von A2 | `new EventSource(url, {withCredentials:true})` | Sollte (Härtung H2): 403 `herkunft.unzulaessig` bei `Sec-Fetch-Site: same-site/cross-site`; mindestens: kein CORS-Kopf, F liest nichts | L2 | fehlt-404 |
| E8 | Superadmin ohne Zeile | K (`sa`) | `?board=entwicklung` | 200 | L2 | fehlt-404 |

## F — Ereignisstrom: Ressourcen

| # | Variante | Akteur | Anfrage | erwartet (danach) | Linie | heute |
|---|---|---|---|---|---|---|
| F1 | elfter Strom | A3 | 10 Ströme offen, elfter | 503 mit `Retry-After`; schließt einer, öffnet der nächste in < 1 s | L2 | fehlt-404 |
| F2 | Platz wird immer frei | A3 | 1 000 × verbinden und sofort abbrechen (TCP-Reset, sauberes Schließen, Abbruch mitten im Kopf); dazu Ausnahme in `Abonniere` über Testnaht | danach 10 Ströme möglich; `Stromplaetze` für `st` = 0 und Abos im Verteiler = 0 nach 1 s; Freigabe im `finally` | L1, L2 | — |
| F3 | Plätze fremder Benutzer | A1 | 10 Ströme auf „Personal“ | `st` öffnet weiter 10 auf „Entwicklung“ — Plätze je Benutzer, nie global geteilt | L2 | fehlt-404 |
| F4 | Leser liest nicht | A3 | Abo, das nie liest; 200 000 Ereignisse | Kanal 32 voll → Abo geschlossen (`grund=ueberlauf`), Platz frei, Speicher wächst nicht proportional | L1 | — |
| F5 | Abriss und Wiederverbinden | A3 | `EventSource` mit `Last-Event-ID: 999999999999`, `Last-Event-ID: abc`, 8 KiB langer Wert | 200, Kopf wird ignoriert (kein Nachspielen, kein 500) | L2 | fehlt-404 |
| F6 | Stopp | Server | 3 offene Ströme, Strg+C | Prozess weg in < 2 s | L2 | — |
| F7 | 503/404/401 lösen keine Schleife aus | Oberfläche | elfter Tab | `EventSource` bleibt geschlossen (Status ≠ 200 beendet nach Spezifikation); `strom.js` verbindet höchstens nach `Retry-After` neu, nie schneller als 1 × je 2 s | L1b | — |
| F8 | HTTP/2 | A3 | Strom über HTTPS | `Request.Protocol = HTTP/2` (sonst blockieren 6 Ströme über HTTP/1.1 alle weiteren Anfragen des Browsers an diesen Rechner) | L2 | — |

## G — Ereignisstrom: Inhalt und Lecks

| # | Variante | Akteur | Anfrage | erwartet (danach) | Linie | heute |
|---|---|---|---|---|---|---|
| G1 | Weckruf ohne Inhalt, **alle Arten** | A3 mit Strom | `info.geaendert` **und** `aufgabe.bewegt`, `aufgabe.umgeordnet`, `aufgabe.angelegt`, `board.angelegt` | `data` hat **genau** die Schlüssel `id`, `art`, `board`, `zeit`; nie Text, Länge, Bearbeiter, `AufgabeId`, Spalten, Titel — `GeschriebenesEreignis` trägt mehr (`AufgabeId`, `Nach`, `Von`), serialisiert wird über eine feste Liste (→ M2) | L1, L2 | — |
| G2 | Trennung der Boards | A1 Strom „Personal“, A3 Strom „Entwicklung“ | Setzen auf „Entwicklung“ | A1 bekommt nichts (in 2 s nur Herzschläge), A3 genau eins | L2 | — |
| G3 | SSE-Rahmen nicht einschleusbar | A3 | Ereignis für ein Board, dessen Slug/Art beliebige Zeichen trüge | `data` ist eine Zeile JSON (kein `\n`/`\r` roh), `event:` nur aus fester Liste der Arten | L1 | — |
| G4 | 409 ohne Text | A3 | D1 | Rumpf `{fehler}` ohne `text`, ohne Version des Gegners nötig | L1, L2 | — |
| G5 | Kein Text in Fehlerrümpfen | A3 | jede Abweisung aus C mit Markenwort `ZEBRA7Q` im Text | Antwort enthält `ZEBRA7Q` nicht | L2 | — |

## H — Darstellung: XSS über Markdown (Renderer und Senke)

Gegeben: A3 setzt den Text über die API; A2 und K öffnen die Board-Sicht und blenden den Bereich ein. **Prüfung je Eingabe in L1b** (eine Seite, alle Eingaben): Ausgabe in den Bereich gesetzt, dann (a) jedes Element in der festen Liste (`p br h2–h6 ul ol li blockquote pre code strong em del hr a table thead tbody tr th td`, `div`-Hülle), (b) jedes Attribut in der Liste je Element (`a`: nur `href`, `target`, `rel`; Hülle: nur `class`), (c) für jedes `a`: `new URL(getAttribute("href"))` gelingt **ohne Basis**, `a.protocol ∈ {http:, https:}`, `a.hostname ≠ ""`, `target="_blank"`, `rel` enthält `noopener`; (d) `window.__x` unverändert, kein Dialog, kein `securitypolicyviolation`/Konsolenfehler, (e) **keine Netzanfrage** außer den Wegen der Seite (Netzwerkmitschnitt). Mutanten: `javascript:` in der Positivliste; Maskierung entfernt; `rel` entfällt; `img` in der Elementliste → je rot.

| # | Klasse | Eingaben (je Variante ein Element der Belegliste) | erwartet | heute |
|---|---|---|---|---|
| H1 | rohes HTML | `<script>window.__x=1</script>`, `<img src=x onerror=…>`, `<svg onload=…>`, `<iframe srcdoc=…>`, `<style>`, `<math><mtext><table><mglyph><style>…`, `<template>`, `<noscript><p title="</noscript><img …>">`, `<!-- -->`, `<![CDATA[`, `<a href="javascript:…">x</a>`, `<base href=…>`, `<meta http-equiv=refresh …>`, `<form action=…><button>` | steht als lesbarer Text; (a)–(e) | — |
| H2 | Entitäten | `&lt;script&gt;`, `&#60;script&#62;`, `&amp;lt;`, `&#x6A;avascript:`, `&colon;` | Text wörtlich, keine Doppel-Dekodierung | — |
| H3 | Schema in Links | `[a](javascript:…)` in Groß/Klein, mit `\t`/`\n`/U+0001/Leerzeichen vorweg und innen (`java\tscript:`), `&#106;avascript:`, `javascript%3A…`, `data:text/html,…`, `data:image/svg+xml,…`, `vbscript:`, `file:///etc/passwd`, `mailto:`, `vscode:`, `blob:`, `ftp://` | kein `a`; Linktext als Text | — |
| H4 | Adressen ohne echten Rechner | `//evil.example`, `\\evil.example`, `https:\\evil.example`, `https:/\evil.example`, `https:/evil.example`, `https:evil.example`, `https:///evil`, `https://`, `/api/boards`, `x.md`, `?a`, `#x` | kein `a` (keine relative oder protokollrelative Auflösung gegen kanbanE) — Prüfung (c) | — |
| H5 | Attributausbruch | `[a](https://e.example/" onmouseover="…)`, mit `'`, `` ` ``, `>`, `<`, Leerzeichen, Zeilenumbruch in der Adresse; Titel `[a](https://e.example "t" onclick=…)` | höchstens `a` mit genau den erlaubten Attributen; kein `title`/`on*` | — |
| H6 | andere Linkformen | Autolink `<javascript:…>`, `<https://e.example>`, Referenzlink `[a][1]` + `[1]: javascript:…`, nackte Adresse `https://e.example`, Link im Code, in Tabellenzelle, in Zitat, in Überschrift, in Liste Ebene 8 | Regeln wie H3–H5 an **jeder** Stelle | — |
| H7 | Bilder (Nachladen, Tracking, IP des Betrachters) | `![x](https://track.example/p.png)`, `![x](data:…)`, `<img>` | kein `img`, **keine** Anfrage an `track.example` (Prüfung (e)) | — |
| H8 | Anmeldedaten und Täuschung in der Adresse | `https://kanbanE@evil.example`, `https://user:pw@e.example` | Entscheidung E5 (Empfehlung: kein `a`, wenn die Adresse `@` vor dem Rechner trägt) | — |
| H9 | Steuer- und Richtungszeichen | U+0000 (vorher entfernt), U+202E im Linktext und in der Adresse, U+200B im Schema (`java\u200Bscript:`), U+2028 | kein Skript; Schema-Prüfung greift; Darstellung ohne Absturz | — |
| H10 | Rechenzeit und Ausgabegröße (→ M3) | je 10 000 Zeichen: `*`, `_`, `` ` ``, `[`, `](`, `<`, `&`, `>` (Zitattiefe), `|` (Tabelle 50 Spalten × 100 Zeilen), `- ` mit wachsender Einrückung (Listen > 8), `*a` × 5000, `[a](` × 2500, Wechsel `**_~~` | Ausgabelänge ≤ 32 × Eingabelänge + 4 KiB (Gate, Zähler); Laufzeit je Eingabe beobachtet und berichtet (Hinweis, kein Gate) — Erwartung < 100 ms in Chromium | — |
| H11 | Linkattribute | `[d](https://example.org/doku)` | genau ein `a` mit `href="https://example.org/doku"`, `target="_blank"`, `rel="noopener"` (Härtung H3: `noopener noreferrer`) | — |
| H12 | Senke eindeutig (→ M4) | Architekturtest über `wwwroot/*.js` | `innerHTML`, `outerHTML`, `insertAdjacentHTML`, `document.write`, `document.writeln`, `createContextualFragment`, `DOMParser`/`parseFromString`, `setHTMLUnsafe`, `srcdoc`, Zuweisung an `location`/`window.open` mit Daten aus Text, `setAttribute("href"`/`.href =` aus Daten — nur in `info-bereich.js` (Renderer-Ausgabe) und der festen SVG-Zeile `board-sicht.js`; Mutant je Form in einer anderen Datei → rot; auch über Zeichenkettenbau (`el["inner"+"HTML"]`) — dann als Review-Punkt | — |
| H13 | Fehler im Renderer | Renderer wirft (Testnaht) | Bereich zeigt den Rohtext per `textContent`, nie halbes HTML | — |

## I — Darstellung: übrige Fremddaten in der Oberfläche

| # | Variante | Akteur | Gegeben | erwartet | Linie | heute |
|---|---|---|---|---|---|---|
| I1 | Bearbeiter-Name/Kürzel | A3 (Person mit Name `<img src=x onerror=window.__x=1>`) | Text gesetzt; Anzeige „zuletzt … von …“, Live-Hinweis „Inzwischen geändert von …“, 409-Meldung | Name als Text (`textContent`), kein Element, `window.__x` unverändert | L1b | — |
| I2 | Gemerkte Lage manipuliert | Betrachter (oder fremdes Skript derselben Herkunft) | `localStorage["kanbanE.info.entwicklung"]` = `{"seite":"mitte"}`, `{"groesse":"100px;background:url(https://x)"}`, `{"groesse":1e309}`, `{"groesse":-5}`, `"kein json"`, `{"__proto__":{"sichtbar":true}}`, 1 MiB Zeichenkette; Privatmodus mit werfendem Speicher | Vorgabe bzw. Klemmung 160 px … 60 % des Fensters; Größe nur als Zahl in `style` gesetzt (`el.style.width = n + "px"`), nie als Zeichenkette aus dem Speicher; keine Netzanfrage; kein Absturz der Board-Sicht | L1b | — |
| I3 | Slug in Schlüssel und Adresse | Betrachter | Board-Slug in Adressleiste mit `%2F..%2F` | `fetch` baut die Adresse mit `encodeURIComponent(slug)`; kein Weg außerhalb `/api/boards/<slug>/info` | L1b | — |

## J — Protokoll und Nebenwege (Leitplanke 11, ADR-0017)

| # | Variante | Akteur | Anfrage | erwartet | Linie | heute |
|---|---|---|---|---|---|---|
| J1 | Markenwort | A3 | Text mit `ZEBRA7Q` gesetzt (200), unverändert (200), 400 `text-zu-lang`, 400 `text-ungueltig`, 409, 503, 413, 415, ungültiges UTF-8 (C4), Verschachtelungsbombe (C8), Ausnahme in `SchreibeAsync` über Testnaht (500) | `ZEBRA7Q` in **keiner** Protokollzeile (Datei und Konsole), auch nicht in Fehlerprotokoll und Ausnahmetext; vorhanden: `board.info-gesetzt boardId benutzerId laenge version` bzw. `board.info-abgewiesen grund` | L2 | — |
| J2 | Strom-Protokoll | A3 | öffnen, Überlauf, Recht entziehen, Stopp | `strom.geoeffnet boardId benutzerId offen`, `strom.beendet boardId grund`; keine Boardadresse, kein Abfragewert ungekürzt | L2 | — |
| J3 | keine Historie | A3 | Setzen | Zeilenzahl `BoardEreignis`, `AufgabeEreignis`, `Spaltenwechsel` gleich (Positivkontrolle: Board anlegen +1); `Board.GeaendertAm` gleich | L1 | — |

## Muss-Kriterien für den Bau, die ADR-0030 nicht oder nicht prüfbar nennt

| # | Muss | Grund | Abnahme |
|---|---|---|---|
| M1 | Der Herzschlag prüft außer der Sichtbarkeit die **Gültigkeit der Sitzung** (gelöscht durch Abmelden/Passwortwechsel, Ablauf, Leerlauf) und **verlängert den Leerlauf nicht** (kein `VermerkeZuletztGesehenAsync` aus dem Herzschlag). | ADR-0030 Festlegung 6 d nennt nur das Recht; die Anmeldepflicht prüft nur beim Verbinden. Ohne M1 bleibt ein Strom nach dem Abmelden oder nach einem Passwortwechsel (Konto übernommen, Passwort geändert) unbegrenzt offen und meldet weiter, wann sich das Board ändert; ein Herzschlag, der vermerkt, hielte jede Sitzung mit offenem Board ewig am Leben (Leerlauf 12 h). | E6; Mutant „Herzschlag prüft nur Recht“ → rot; Zeitpunkt `ZuletztGesehen` nach 3 Herzschlägen unverändert |
| M2 | Der Strom serialisiert **jede** Ereignisart über eine feste Liste `{id, art, board, zeit}`, nicht den Datensatz `GeschriebenesEreignis`. | Der Datensatz trägt `AufgabeId`, `Nach`, `Von`; I0070 fügt Arten hinzu. Ein entzogener Betrachter sieht in den 20 s bis zum Herzschlag sonst mehr als „dass“. | G1 für alle heute vorhandenen Arten; Mutant „ganzes Ereignis serialisiert“ → rot |
| M3 | Renderer-Grenze als Gate: Ausgabelänge ≤ 32 × Eingabe + 4 KiB für die Eingaben aus H10. | ADR-0030 behauptet „linear“, nennt aber keine Probe für bösartige Muster; ein Text legt sonst jede offene Sicht (Wandschirm) lahm. | H10 |
| M4 | Wächter der HTML-Senken um `writeln`, `DOMParser`/`parseFromString`, `setHTMLUnsafe`, `srcdoc` und Adresszuweisungen aus Daten erweitern. | X00013 listet fünf Formen; die übrigen setzen ebenso HTML oder eine `javascript:`-Adresse. | H12 |
| M5 | Prüfung (c) der Belegliste im Browser über die **aufgelöste** Adresse (`a.protocol`, `a.hostname`, absolute Auflösung ohne Basis), nicht über die Zeichenkette. | Browser lesen `\` als `/` und verwerfen Tab/Zeilenumbruch in Adressen; eine reine Zeichenkettenprüfung übersieht H4. | H3, H4 |
| M6 | Rahmengrenze für chunked aus der Grenze des Wegs ableiten (C11) und Lesen/Takt-Reihenfolge so, dass ein langsamer oder ungültiger Körper **keinen** Takt reserviert (C13, D7). | `Jsonanfrage` hält heute 128 KiB Rahmen für 16 KiB Nutzlast fest; mit 128 KiB Nutzlast fiele ein gültiger chunked-Körper durch oder die Grenze würde global angehoben. | C10, C11, C13, D7 |
| M7 | 404 des Stroms Byte für Byte gleich dem 404 von `GET …/info` und dem für unbekannte Boards (Status, Kopfzeilen außer `Date`, Körper) — nicht `text/event-stream` mit Fehler. | Existenz eines Boards ist schutzwürdig (PO #49); der Strom ist ein neuer Weg dorthin. | E2 |

## Entscheidungen (offen, mit Empfehlung)

- **E1 — `version: null`**: wie fehlend (letzter gewinnt) oder 400? **Empfehlung: 400 `info.version-ungueltig`** — die Oberfläche schickt immer eine Zahl; ein `null` aus einem Programmfehler überschriebe sonst still. Skripte lassen das Feld weg. Entscheidet: architekt (Form der API).
- **E2 — doppelte Schlüssel im Körper**: **Empfehlung: Bestand** (der letzte gilt, wie in allen Wegen mit `Jsonanfrage`), im API-Metadatum erwähnt. Kein Angriffsweg ohne vorgelagerten Parser, der anders liest (L3 gibt es nicht). Entscheidet: architekt.
- **E3 — Herzschlag und Leerlauf**: **Empfehlung: Herzschlag prüft, vermerkt nicht** (M1). Das Nachlesen nach einem Weckruf ist eine normale Anfrage und vermerkt wie jede andere — ein Wandschirm mit laufender Automatik bleibt damit angemeldet; das ist gewollt (Zweck der Karte). Entscheidet: architekt; Folge für den PO nur, wenn er den Wandschirm ohne Automatik auch angemeldet halten will.
- **E4 — Strom und fremde Herkunft**: **Empfehlung: Sollte** — `GET /api/ereignisse` weist `Sec-Fetch-Site: same-site/cross-site` mit 403 ab (E7). Weg heute: eine Seite auf demselben Rechner unter anderem Port (gleiche Site, Cookie `SameSite=Lax` wird gesendet) belegt die 10 Plätze des Opfers; Folge nur: dessen Live-Sicht bekommt 503. Kein Lesen, kein Schreiben.
- **E5 — Adressen mit `@` vor dem Rechner** (`https://kanbanE@evil.example`): **Empfehlung: kein Link**, Text bleibt Text — eine Zeile in der Positivliste, nimmt die häufigste Täuschung im LAN; Linktext ≠ Ziel bleibt hingenommen (ADR-0030). Entscheidet: architekt.
- **E6 — `id` im Strom ist die globale `dbo.EreignisNr`**: die Lücken zwischen zwei Nummern verraten jedem Betrachter, wie viele Ereignisse inzwischen **systemweit** geschahen (auf Boards, die er nicht sieht). **Empfehlung: hinnehmen** — nur eine Zahl, kein Board, kein Inhalt; I0070 braucht eine monotone Nummer. Wer es nicht will: Nummer je Board oder Zufallskennung. Entscheidet: architekt.

## Härtung (Sollte, hält den Bau nicht auf)

- **H1 Content-Security-Policy** (`default-src 'self'; script-src 'self'; object-src 'none'; base-uri 'none'; frame-ancestors 'none'; img-src 'self'`) und `X-Content-Type-Options: nosniff` als zweite Schranke hinter dem Renderer (X00013, offene Frage). Begründung: der Info-Text ist gespeicherter Fremdtext für Administratoren und Superadmin; ein Fehler im Renderer wäre ohne CSP sofort Kontoübernahme. Vorher Probe gegen die bestehende Oberfläche (Inline-`style` aus Skript, Schriften).
- **H2** Herkunftsprüfung auch für den Strom (E4).
- **H3** `rel="noopener noreferrer"` an Links bzw. `Referrer-Policy: no-referrer` — der Browser schickt sonst den Ursprung (Rechnername, Port) an das Linkziel; der Pfad mit Slug geht bei der Vorgabe `strict-origin-when-cross-origin` nicht mit.
- **H4** Gesamtgrenze offener Ströme je Instanz (z. B. 200) zusätzlich zu 10 je Benutzer, als Konstante neben der je Benutzer.

## Nicht abgedeckt

- **L3** (Proxy): keiner im Projekt.
- **Key-Weg** (I0031): A4 heute nur mit Sitzung; Prüfpunkt dort: Key eines Bearbeiters → 200, eines Eingeladenen → 403, eines Administrators → 200, widerrufener Key → Strom endet beim Herzschlag (wie M1).
- **Prüfen-dann-Handeln zwischen Rechteprüfung und `UPDATE`** (Recht entfällt im selben Augenblick): Fenster von Millisekunden, Folge ein einzelnes Setzen mit gerade noch gültigem Recht — hingenommen, wie bei `KarteBewegen`.
- **Antwortzeit als Existenzkanal** (404 sichtbar vs. unbekannt): eine Abfrage in beiden Fällen; Messung unter Last nicht aussagekräftig.
- **Clickjacking** des Bearbeiten-Fensters: kein Weg, fremden Text in das Feld zu bringen; `frame-ancestors` gehört zu H1.
- **Täuschung durch Linktext** und Homographen: hingenommen (ADR-0030); die Schranke ist das Schema.
- **Andere Browser als Chromium** für H: die Positivliste ist eine Zeichenkettenregel vor dem DOM; Firefox/WebKit nicht Teil des Gates.

## Quellen

ADR-0030 (Festlegungen 2–10, Durchsetzung, Erprobt), R00022 (Kriterien), A00079–A00084, X00012, X00013, PO #176 und #49 (`AI-Team/po-entscheidungen.md`), ADR-0022 Punkt 5 (Reihenfolge, 413/415), ADR-0017; Code: `Source/KanbanE.Web/Anmeldung/Herkunftspruefung.cs`, `Source/KanbanE.BL/Benutzer/Herkunft/Herkunftsregel.cs`, `Source/KanbanE.Web/Anmeldung/Anmeldepflicht.cs`, `Source/KanbanE.Web/Anmeldung/Sitzungscookie.cs` (`SameSite=Lax`, `HttpOnly`, `Secure`), `Source/KanbanE.BL/Benutzer/Sitzung.cs`, `Sitzungsgueltigkeit.cs`, `Sitzungswert.cs` (Leerlauf 12 h), `Source/KanbanE.Web/Jsonanfrage.cs`, `Source/KanbanE.Web/Start/Webanwendung.cs`, `Source/KanbanE.BL/Ereignisse/EreignisRepository.cs`, `Source/KanbanE.BL/Migrationen/0003_boards.sql` (`dbo.EreignisNr` global); OWASP WSTG 4.5 (Authorization), 4.11 (Client-side: DOM XSS), OWASP XSS Prevention Cheat Sheet, WHATWG URL Standard (Behandlung von `\`, Tab, Zeilenumbruch), HTML Living Standard „Server-sent events“ (Status ≠ 200 beendet ohne Wiederverbindung).
