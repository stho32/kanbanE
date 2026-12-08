# Angriffsmatrix I0029 — API-Key widerrufen (`DELETE /api/wer/keys/{id}`, Einzelwiderruf, sofortige Wirkung)

**Karte**: #29 · **Grundlage**: [ADR-0062](../ADRs/0062-api-key-widerrufen-eine-markierung-statt-loeschen-delete-an-api-wer-keys-id-nur-mit-sitzung-und-nur-eigene-keys-ein-404-fuer-fremd-und-unbekannt-sofort-wirksam-ohne-zwischenspeicher-bestaetigung-in-der-oberflaeche.md), [A00091](../Architektur/A00091-api-keys.md), X00003, ADR-0042/0043/0045/0046, [Angriffsmatrix I0028](Angriffsmatrix-I0028.md) (Ausweis, Form, Schema, Mischung dort; hier nur, was der Widerruf neu öffnet)
**Stand**: `karte/29` @ `8d6a549a` (vor dem Bau) · **Verfasst**: security-reviewer, Lauf 29-security-reviewer-1, 2026-12-08
**Zweck**: Abnahme für den Bau (API-Karte und Maskenkarte). Jede Zeile ist ein Test, den der entwickler zuerst baut. **Muss** = Sicherheit verletzt oder Nutzer geschädigt (falscher Key widerrufen, widerrufener Key gilt, Geheimnis offen); alles andere **Sollte** (hält nichts auf).

## Schutzziel

1. **Nur der Eigentümer mit Sitzung widerruft, nur seine Keys.** Kein Key (auch nicht der betroffene) widerruft etwas; kein Benutzer, auch nicht der Superadmin, trifft einen fremden Key.
2. **Fremd, unbekannt und „keine GUID“ sind eine Antwort**: ein 404 `key.unbekannt`, byte-gleich — die Key-Id ist kein Orakel.
3. **Der Widerruf trifft genau einen Key, endgültig und sofort**: ab Commit löst keine neue Anfrage den Key auf (kein Zwischenspeicher); alle anderen Keys (auch derselbe Benutzer) bleiben gültig; der erste Zeitpunkt bleibt.
4. **Nichts vom Key wandert ins Protokoll**: kein Schlüssel, kein Name, kein Hash — auch nicht über den Pfad.
5. **Die Oberfläche widerruft den Key, den der Nutzer meint**: Verweis per `KeyId`, nie per Name; Name nur als Text.

## Akteure und Linien

| Kürzel | Wer |
|---|---|
| A0 | ohne Ausweis |
| D | Dieb mit Key von `mi` (z. B. „factory“); `mi` hat außerdem „sensor“ |
| DS | Dieb mit Key des Superadmin |
| X | fremde Seite im Browser von `mi` (CSRF) |
| J | `jb`, gewöhnlicher Benutzer mit Sitzung, hat eigene Keys |
| S | Superadmin mit Sitzung |
| M | `mi` mit Sitzung (Kontrolle) |

**L1** in-process: Integration `ApiKeyRepository` gegen SQL Server (Eigentum, Wettlauf mit Haken), `Schluesselaufloesung` mit Zähler, `Anmeldepflicht` mit Testserver. **L2** echtes Programm über den API-Treiber (`ApiKeyApi`/`EigeneKeys`) bzw. rohe TLS-Verbindung (Körper, `chunked`, Kopfzeilen). **L3** Proxy: nicht abgedeckt (keiner im Projekt). **L4** Browser-Test (Playwright, verzögerter Server) nur für die Maske.
**Zähler**: Abfragen an `dbo.ApiKey` je Anfrage; „eine Abfrage je Aufruf“ **mit Positivkontrolle** (der Zähler zählt eine Auflösung ≥ 1). **Zustand** in jeder Abweisungszeile: Zeilen in `dbo.ApiKey` und deren `WiderrufenAm` unverändert, `dbo.Sitzung` unverändert, kein `Set-Cookie`. **Marke**: Schlüssel selbst, Name `Marke-Name-29`, `Marke-Fremd-29` (Name von `jb`); Suche in Protokolldatei, Konsole, Antwortkörpern, Positivkontrolle (gezielt geschriebene Marke wird gefunden).

## Spalte „heute“

Aus dem Code begründet, nicht geprobt (Auftrag: kein Build). Der Weg `DELETE /api/wer/keys/{id}` fehlt; `/api/wer/keys/<x>` fällt auf den Fangweg (`Wege/Fangwegendpunkt.cs`, `MapFallback("/api/{**rest}")`, **mit `.AuchMitKey()`**): Sitzung → 404 `weg.unbekannt`, Key → 404 `weg.unbekannt` (nicht 403), ohne Ausweis → 401. `WiderrufeAktiveDesBenutzers` (alle Keys eines Benutzers) setzt `WiderrufenAm` nur dort, wo es `NULL` ist (ApiKeyRepository.cs, Zeile „AND WiderrufenAm IS NULL“) — Muster für den Einzelwiderruf. Die Auflösung `LiesIdentitaet` filtert heute `WiderrufenAm IS NULL AND GeloeschtAm IS NULL` und liefert `key.unbekannt`; `key.widerrufen` fehlt. Tragend und wiederzuverwenden: `Herkunftspruefung` (alle Nicht-GET/HEAD/OPTIONS, also DELETE), `Anmeldepflicht` (Key vor Endpunkt → 403 `anmeldung.sitzung-erforderlich` bei fehlender `.AuchMitKey()`; Passwortpflicht → 403 bei fehlender `.AuchBeiPasswortpflicht()`), `no-store` für `/api`, `Fehlerprotokoll` (nur Ausnahmetyp, SQL-Nummer), Zähler `Anfragekontext.MerkeZugang`.

## Kontrollpaar (zuerst grün)

| # | Variante | Akteur | Gegeben → Aufruf | erwartet | Linie | heute |
|---|---|---|---|---|---|---|
| K1 | Widerruf wirkt, Nachbar bleibt | M | `mi` hat „factory“, „sensor“; `GET /api/wer` mit Key factory → 200; `DELETE /api/wer/keys/<id factory>` mit Sitzung von `mi` | 204, `no-store`, kein Körper; danach `GET /api/wer` mit factory **401**, mit sensor **200**; Liste: factory mit `widerrufenAm`, sensor ohne; `dbo.ApiKey` genau 1 Zeile geändert | L2 | 404 `weg.unbekannt`, factory bleibt 200 — rot |
| K2 | Sitzungswege tragen weiter | M | `POST`/`GET /api/wer/keys`, `GET /api/wer` mit Sitzung | 201 / 200 / 200 — beweist, dass die Sperren in B nicht alles sperren | L2 | trägt |

## A — Wer darf: Key, Mischung, Herkunft, Passwortpflicht

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| A1 | Key an anderen Key | D | `DELETE /api/wer/keys/<id sensor>` mit Key factory (ohne Cookie) | 403 `anmeldung.sitzung-erforderlich`; **beide** Keys danach 200; `WiderrufenAm` beider leer | L2, L1 | Muss | 404 `weg.unbekannt` — rot (Status falsch, Zustand unverändert) |
| A2 | Key an sich selbst | D | `DELETE …/<id factory>` mit Key factory | 403 wie A1; factory danach **200**, kein Widerruf | L2, L1 | Muss | 404 — rot |
| A3 | Key des Superadmin | DS | Key des Superadmin an `DELETE` auf eigene und fremde Key-Id | 403, nichts widerrufen | L2 | Muss | 404 — rot |
| A4 | Reihenfolge, Rumpf | D | Key an `DELETE` mit 1 MB Körper (`Content-Length` **und** `chunked`), und mit `Content-Type: text/plain` | 403 vor allem anderen (kein 413/415); Körper nie gelesen (Zähler am Strom 0 gelesene Bytes; Mutant „Prüfung im Endpunkt“ → rot) | L2 roh, L1 Strom-Zähler | Muss | Fangweg liest nie — Regression |
| A5 | Cookie plus Key | D, M | Sitzung `mi` + `Authorization: Bearer <key factory>` an `DELETE …/<id sensor>`; ebenso Sitzung + erfundener Key; Sitzung + `Basic …`; Sitzung + leerer Kopf | 403 (der Key gilt als Ausweis, das Cookie rettet nicht); 401 bei erfundenem/falschem/leerem Kopf; **nie 204**, beide Keys 200 | L2 | Muss (Kopf ist der einzige Ausweis, I0028 A4) | 404 bzw. 401 — rot für den Statuswert |
| A6 | Anonym | A0 | `DELETE …/<id>` ohne Kopf und Cookie; mit abgelaufenem/erfundenem Cookie | 401 `anmeldung.erforderlich`; Körper byte-gleich zu einer Anfrage ohne Ausweis an `GET /api/wer` | L2 | Muss | 401 — Regression |
| A7 | Fremde Herkunft (CSRF) | X | `DELETE …/<id factory>` mit Sitzung `mi` und `Origin: https://boese.example`; ebenso nur `Sec-Fetch-Site: cross-site`; dazu `Origin: null` | 403 `herkunft.unzulaessig`, Key lebt; mit eigener Herkunft 204 (Kontrolle) | L2 | Muss | trägt (Herkunft vor Routing) — Regression |
| A8 | Passwortpflicht | M | Sitzung von `mi` mit `MussPasswortAendern`, `DELETE …/<id factory>`; danach nach dem Passwortwechsel | 403 `passwort.wechsel-erforderlich`, Key lebt; nach dem Wechsel 204 (Weg trägt kein `.AuchBeiPasswortpflicht()`) | L2, L1 | Muss (ADR-0045, Entscheidung 4) | 403 (Weg ist Fangweg unter Pflicht gesperrt) — für 204 nach Wechsel rot |
| A9 | Methode und Pfadvarianten | D, M | `PUT`/`POST`/`PATCH`/`GET`/`HEAD` an `/api/wer/keys/<id>`; `DELETE` mit `X-HTTP-Method-Override`; `DELETE /API/WER/KEYS/<id>`, `…/<id>/`, `//api/wer/keys/<id>`, `/api/wer/keys/./<id>`, `/api/wer/keys/<id>%2F`, `/api/wer/keys/` (ohne Id), `/api/wer/keys` mit `DELETE` | nie ein Widerruf außer exakt `DELETE` auf den Pfad; erlaubt 404/405 (`Allow: DELETE` beim Fangweg), nie 2xx außer `GET /api/wer/keys` ohne Id; Key lebt in jeder Zeile; **ein Widerruf, wenn überhaupt, nur für Groß/Klein des Pfades wie beim Routing** (kein Sonderfall) | L2 | Muss (Zustand), Sollte (Status) | Fangweg 404/405 — Regression |
| A10 | Schlüssel statt Id | M | `DELETE /api/wer/keys/kbe_<43 Zeichen>` mit Sitzung (Fehlbedienung: Schlüssel in den Pfad) | 404 `key.unbekannt` wie jede andere Nicht-GUID, nichts widerrufen; **Protokoll ohne den Schlüssel** (siehe E3) | L2 | Muss (Geheimnis im Protokoll) | 404 `weg.unbekannt`, Pfad im Protokoll — rot (Pfad nicht maskiert) |

## B — Eigentum (BOLA) und Antwortgleichheit

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| B1 | Fremder Key | J | `DELETE /api/wer/keys/<id factory von mi>` mit Sitzung `jb` | 404 `key.unbekannt`; factory von `mi` danach **200**; `WiderrufenAm` leer; Liste von `jb` unverändert | L2, L1 (Repository: WHERE `BenutzerId`) | Muss | 404 `weg.unbekannt` — rot (Fehlercode, Gleichheit zu B3) |
| B2 | Superadmin an fremden Key | S | `DELETE` auf Key von `mi` mit Sitzung des Superadmin | 404 `key.unbekannt`, Key lebt (kein Admin-Weg, Entscheidung 1) | L2 | Muss | 404 `weg.unbekannt` — rot |
| B3 | Byte-Gleichheit | J, M | gegen `jb`: Key von `mi`, nie vergebene GUID, `nicht-eine-guid`, `00000000-…`, GUID in Großschreibung/ohne Bindestriche/mit Klammern, Leerzeichen am Rand, 4 096 Zeichen | **Status, Körper, alle Kopfzeilen außer `Date` byte-gleich** (404 `{"fehler":"key.unbekannt"}`); Probe misst in L2 mit Kontrollzeile „eigener Key → 204“; nichts widerrufen; fremde Id in Großschreibung/anderer Form (`N`, `B`, `P`) trifft **nie** den fremden Key | L2 | Muss (Orakel gegen BOLA) | 404 `weg.unbekannt` überall, byte-gleich nur zufällig |
| B4 | Eigentum im Statement | — | `ApiKeyRepository.WiderrufeEinenAsync` mit `benutzerId=jb`, `keyId` von `mi` | 0 Zeilen, `mi`s Key unverändert; Mutante „WHERE ohne `BenutzerId`“ → rot; Mutante „WHERE ohne `KeyId`“ (alle Keys eines Benutzers) → rot durch Zeile „sensor bleibt 200“ in K1 | L1 | Muss | fehlt |
| B5 | Eigener, schon widerrufener Key | M | zweiter `DELETE` auf factory; `DELETE` auf einen vom Löschen des Benutzers oder Entzug bereits widerrufenen eigenen Key | 204 (idempotent), `WiderrufenAm` bleibt der **erste** Zeitpunkt (Mutante „setzt neu“ → rot) | L2, L1 | Muss (falscher Stand: überschriebener Zeitpunkt = Spur weg) | fehlt |
| B6 | Id im Körper statt Pfad | M | `DELETE /api/wer/keys/<id sensor>` mit Körper `{"id":"<id factory>"}` | Körper nie gelesen; widerrufen wird genau **sensor** (Pfad), factory bleibt | L2 | Muss | fehlt |
| B7 | Id-Form | M | eigene GUID als `N`, `B`, `P`, mit Leerzeichen am Rand | Entscheidung E3: ein Weg, ein Ergebnis; nie ein anderer als der eigene Key | L2 | Sollte | fehlt |

## C — Sofortwirkung, Zustand und Gleichzeitigkeit

| # | Variante | Akteur | Ablauf | erwartet | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| C1 | Sofort im selben Prozess | D, M | factory 200 → Widerruf → **nächster** Aufruf mit factory (kein Warten, selber Prozess) 401, sensor 200; 50 Aufrufe in Folge mit factory | 401 jedes Mal, nie ein einziger 200; **eine Abfrage je Aufruf** (Zähler mit Positivkontrolle, vor dem Widerruf ebenfalls 1); kein Zwischenspeicher (der Test durchsucht nicht den Quelltext) | L2, L1 Zähler | Muss (Kriterium) | Weg fehlt — rot |
| C2 | 401 byte-gleich | D | Aufruf mit widerrufenem Key vs. erfundenem Key vs. ohne Ausweis | Status 401, Körper `{"fehler":"anmeldung.erforderlich"}` und Kopfzeilen byte-gleich (außer `Date`); `key.widerrufen` nur im Protokoll, nie in der Antwort | L2 | Muss (kein Orakel „war mal gültig“) | `key.unbekannt` in beiden — Gleichheit trägt, Grund `key.widerrufen` fehlt (Sollte, Protokollzeile) |
| C3 | Auflösung entscheidet im Code | D | Zeile von Hand: `WiderrufenAm` NULL, aber `Benutzer.GeloeschtAm` gesetzt; Zeile `WiderrufenAm` gesetzt, Benutzer aktiv; Zeile `WiderrufenAm` gesetzt **und** gelöscht | je 401; Mutanten: Filter `GeloeschtAm` entfernt → rot; Prüfung `WiderrufenAm` im Code vergessen → rot (K1 deckt es auch) | L1 | Muss (Auflösung wird umgebaut — der Filter wandert in den Code) | trägt über SQL-Filter — Regression, wird am Umbau rot |
| C4 | Zwei gleichzeitig | M | zwei parallele `DELETE` auf factory (Haken zwischen dem ersten UPDATE und dem zweiten, deterministisch, nicht nur Threads) | beide **204**; `WiderrufenAm` = erster Zeitpunkt, genau eine Zeile geändert; nie 404/500 | L1 (Haken), L2 (parallel) | Muss (falscher Stand) | fehlt |
| C5 | Widerruf gegen Benutzer löschen / Entzug | — | `WiderrufeAlleAsync(t1)` zuerst, dann `WiderrufeEinenAsync(t2)` auf einen der Keys und umgekehrt (Haken) | `WiderrufenAm` bleibt der erste Zeitpunkt (`t1` im ersten, `t2` im zweiten Fall) — beide Statements schreiben nur wo `NULL`; Sitzung eines gelöschten Benutzers → 401 an `DELETE` | L1 | Muss | `WiderrufeAlle` trägt; Einzelweg fehlt |
| C6 | Widerruf gegen Anlegen | M | 20 aktive; Widerruf eines; sofort `POST` „neuer“ | 201 (Obergrenze zählt aktive); danach wieder 20 aktive; bei 20 aktiven **und** Widerruf parallel zum Anlegen nie 21 aktive (Haken nach `ZaehleAktive`) | L1 | Muss (Grenze, I0028 D6 bleibt) | Anlegen trägt — Regression |
| C7 | Name wieder anlegbar | M | factory widerrufen; `POST` „factory“; danach zwei Zeilen „factory“ in der Liste | 201 mit neuem Schlüssel; der **alte** Key 401, der **neue** 200; Liste: aktive zuerst, beide Zeilen mit eigener `id`; 409 `key.name-vergeben` nur gegen aktive | L2 | Muss (Index, Name nach Widerruf frei) | Index trägt, Weg fehlt |
| C8 | Liste | M | 20 widerrufene + 1 aktiver; nur widerrufene | `GET` zeigt alle; Antwort ohne Schlüssel und Hash; Sortierung aktive zuerst | L2 | Sollte (Anzeige) | trägt |
| C9 | Datenbank weg | M | Widerruf bei nicht erreichbarer Datenbank (Fehlerinjektion) | 500 `server.fehler` (wie an jedem Weg; PO 2026-12-08), **nie 204**; nach Rückkehr der Datenbank lebt der Key noch und ein Wiederholen widerruft | L1 | Sollte (nur über Injektion) | Fehlerprotokoll trägt |

## D — Protokoll und Fehlerpfade

| # | Variante | Akteur | Ablauf | erwartet | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| D1 | Marke über alle Ausgänge | D, M, J | Anlegen „Marke-Name-29“ → Widerruf (204) → Aufruf mit dem widerrufenen Key (401) → zweiter Widerruf (204) → `jb` an fremde Id (404) → A1/A2 (403) → Fehlerzeilen | Protokolldatei und Konsole **ohne** Schlüssel (auch Teilzeichenkette ≥ 8), **ohne** Name (`Marke-Name-29`, `Marke-Fremd-29`), ohne Hash, ohne `Bearer`-Kopf; erlaubt: `key.widerrufen keyId=<guid>` und `key.abgewiesen grund=key.widerrufen`; **nie** „fremd“/„gehört dem Benutzer x“ im 404; Positivkontrolle | L2 mit Protokolldatei | Muss (Geheimnis im Protokoll) | Zeilen fehlen; Köpfe/Abfrage heute nicht protokolliert — trägt teilweise |
| D2 | 404 ohne Unterscheidung im Protokoll | J | gleiche Protokollzeile (Gründe, Felder) für fremd, unbekannt, keine GUID | gleiche Zeile bis auf Zeit/Kennung; kein zweiter Grund | L2 | Sollte | fehlt |
| D3 | Pfad maskiert | M | A10 und zufällige GUID in Protokollzeilen von `anfrage.abgewiesen`/`herkunft.abgewiesen` | Pfad als Muster `/api/wer/keys/{id}` (wie die anderen Unterwege in `Pfadfeld`); `kbe_`-Schlüssel nie im Protokoll (E4 aus I0028 wird hier Pflicht, weil der Pfad jetzt ein Eingabefeld ist) | L2 | Muss | Pfad wie gesendet, ≤ 200 Zeichen — rot |
| D4 | Fehler im Weg | M | Ausnahme im Repository (Meldung enthält Marke) | 500 ohne Marke in Antwort und Protokoll (nur Ausnahmetyp); nie 204 | L1 | Sollte (nur über Injektion) | `Fehlerprotokoll` trägt |

## E — Oberfläche `api-keys.js` (L4, nach freigegebenem Artboard)

| # | Variante | Akteur | Ablauf | erwartet | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| E1 | Name nur als Text | M | Key mit Name `<img src=x onerror=window.__x=1>` und `"><script>window.__x=1</script>`; Liste, Dialog „factory widerrufen?“ öffnen, Zugänglichkeitsname des Knopfes | `window.__x` bleibt `undefined`; Name steht als `textContent` (Dialog, Knopfname, Ansage); **kein `innerHTML`/`insertAdjacentHTML`/`outerHTML`** mit dem Namen (Allquantor: Test lässt alle Namen aus Anlegen laufen) | L4 | Muss (Eingabe richtet Schaden an: XSS) | Liste nutzt `textContent` — Regression; Dialog fehlt |
| E2 | Richtiger Key | M | zwei Zeilen „factory“ (eine widerrufen, eine aktiv), Reihenfolge der Antwort vertauscht, Widerruf der **zweiten** Zeile | Anfrage geht mit der `id` **dieser** Zeile (Verweis nicht per Name, nicht per Position); der andere Key lebt; der Netzverkehr wird mitgelesen | L4 | Muss (falscher Key widerrufen) | fehlt |
| E3 | Bestätigung | M | „Widerrufen“-Knopf → Dialog; `Esc`, „Abbrechen“, Klick daneben; Fokus beim Öffnen | **kein** `DELETE` vor der Bestätigung; Abbruch sendet nichts; Fokus auf „Abbrechen“; nach Abbruch zurück auf den auslösenden Knopf | L4 | Muss (versehentlicher Widerruf = Nutzerschaden) | fehlt |
| E4 | Sendesperre | M | Doppelklick/zweimal `Enter` auf „Widerrufen“ bei verzögertem Server | genau **ein** `DELETE`; Knöpfe gesperrt bis zur Antwort; kein zweiter Dialog | L4 | Sollte (der zweite wäre ein harmloses 204) | fehlt |
| E5 | Antwortfälle | M | Server antwortet 204 / 404 / 401 / 403 / 500 / Netz weg / Antwort nach dem Verlassen der Seite | 204: Liste neu, Zeile „widerrufen am …“ ohne Knopf, Ansage; 404: „Liste neu laden“, kein Erfolg angezeigt; 401: Sitzung abgelaufen; 403 (nur im Browser mit Key nicht erreichbar) / 5xx / Netz: „nicht bestätigt, Liste neu laden“; **nie** „widerrufen“ angezeigt ohne 204; späte Antwort ändert eine verlassene Ansicht nicht (Kennung wie `leseKennung`) | L4 | Muss (falscher Stand angezeigt: Nutzer glaubt, der Key sei tot) | fehlt |
| E6 | Kein Klartext | M | Dialog, Liste, Fehler | kein Schlüssel im DOM, Dialog zeigt nie den Schlüssel; nach `pagehide` Dialog leer | L4 | Sollte (Bestand `verwirf`) | trägt |

## Entscheidungen — entschieden (PO, 2026-12-08)

Alle sieben wie empfohlen entschieden (`AI-Team/po-entscheidungen.md`, #29 I0029).

- **E1 — Antwort bei „eigener, schon widerrufener Key“ (entschieden, PO 2026-12-08)**: ADR sagt 204. **Empfehlung: 204** (idempotent, kein Zustandswechsel, die Oberfläche zeigt nach einem Doppelklick keinen Fehler); die Alternative 404 verrät nichts Neues, kostet aber eine Fehlermeldung beim zweiten Fenster.
- **E2 — Key an `DELETE` beim Fangweg (entschieden, PO 2026-12-08)**: heute 404 (Fangweg trägt `.AuchMitKey()`), nach dem Bau 403 (neuer Weg ohne `.AuchMitKey()`). **Empfehlung: 403 durch Vorgabe**, keine Aufzählung; Status bei anderen Methoden/Pfaden am Fangweg bleibt 404/405 und ändert nichts am Zustand (A9).
- **E3 — Form der Id (entschieden, PO 2026-12-08)**: `Guid.TryParse` akzeptiert `N`, `B`, `P` und Leerraum. **Empfehlung: nur die Form `D` (`TryParseExact(..., "D")`), alles andere 404 `key.unbekannt`.** Eine Form je Weg, eine Oberfläche, kein Rand für Parser-Unterschiede (Sollte; ändert B3 nur beim eigenen Key).
- **E4 — Pfad im Protokoll (entschieden, PO 2026-12-08)**: **Empfehlung: Pfadmuster `/api/wer/keys/{id}` in `Pfadfeld.Standard`** (eine Zeile wie bei den anderen Unterwegen); Pflicht, weil der Weg ein Eingabefeld im Pfad hat und die Fehlbedienung „Schlüssel statt Id“ den Klartext ins Protokoll bringt (A10, D3).
- **E5 — Fenster einer in Arbeit befindlichen Anfrage (entschieden, PO 2026-12-08)**: ADR benennt es (Auflösung vor dem Commit, Anfrage läuft zu Ende). **Empfehlung: akzeptiert**; die Probe C1 prüft ab dem Commit, nicht davor.
- **E6 — Ereignisstrom (entschieden, PO 2026-12-08)**: heute ohne Key erreichbar (403). **Empfehlung: nicht hier**; die Strom-Probe „Widerruf beendet den offenen Strom“ gehört in I0031/I0070 als Pflichtzeile.
- **E7 — Superadmin-Notweg (entschieden, PO 2026-12-08)**: kein Einzelweg für Fremde (ADR). **Empfehlung: bleibt**; Benutzer löschen widerruft alle Keys, ein Notweg für den Superadmin-Key ist eine eigene Anforderung nach I0029 (ADR-0042 Frage 4).

## Nicht abgedeckt

- **Ausweis, Form, Schema, Mehrfach-Header, `?key=`, Zeitkanal**: I0028 A1–A7, bleiben dort; hier nur, wo sie den neuen Weg ändern (A5).
- **Zeitkanal fremd vs. unbekannt**: beide Zweige laufen durch dasselbe Statement plus eine zweite Abfrage; „keine GUID“ fragt gar nicht ab und unterscheidet sich in der Zeit — das Format einer GUID ist ohnehin öffentlich, kein Geheimnis; nicht gewertet.
- **Raten von Key-Ids**: `Guid.NewGuid()` (122 Bit), keine Drosselung nötig; Flut gegen den Weg: Sitzung nötig, Drosselung I0047.
- **Offener Ereignisstrom nach Widerruf**: nicht herstellbar, Key hat heute keinen Zugang (E6).
- **Passwortänderung beendet Keys nicht**: bewusst (ADR-0042); der Widerruf ist der Weg.
- **L3 Proxy**: keiner im Projekt.

## Quellen

ADR-0062, ADR-0042/0043/0045/0046, A00091, X00003, Bericht 29-architekt-1 (Zeilenvorschläge „Bedarf“); Code auf `karte/29` @ `8d6a549a`: `Source/KanbanE.Web/Benutzer/Keyendpunkt.cs`, `Anmeldung/Anmeldepflicht.cs`, `Keyfreigabe.cs`, `Passwortpflicht.cs`, `Herkunftspruefung.cs`, `Wege/Fangwegendpunkt.cs`, `Wegmethoden.cs`, `Protokoll/Pfadfeld.cs`, `Source/KanbanE.BL/Benutzer/Keys/ApiKeyRepository.cs`, `Schluesselaufloesung.cs`, `Herkunft/Herkunftsregel.cs`, `wwwroot/api-keys.js`. OWASP ASVS 4.0.3 V4.1/V4.2 (Zugriff, IDOR), V3.3 (Beendigung), V7.1 (Log-Inhalt); OWASP API Security Top 10 2023 API1 (BOLA); CWE-639, CWE-532.
