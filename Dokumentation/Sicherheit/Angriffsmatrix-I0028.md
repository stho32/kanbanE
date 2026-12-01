# Angriffsmatrix I0028 — API-Key anlegen (Bearer-Schlüssel statt Sitzung, nur an gekennzeichneten Wegen)

**Karte**: #28 · **Anforderung**: [R00034](../../Anforderungen/R00034-api-key-anlegen.md) · **Grundlage**: [ADR-0042](../ADRs/0042-api-key-anlegen-bearer-schluessel-mit-praefix-nur-sha-256-in-der-datenbank-einmalige-anzeige-key-pflege-und-instanzwege-nur-mit-sitzung-eigener-weg-unter-api-wer-keys.md), [A00091](../Architektur/A00091-api-keys.md), ADR-0010 (Sitzungswert), ADR-0012 (Anmeldepflicht, Herkunft), ADR-0017 (Protokoll), ADR-0018 (Passwort nur mit Sitzung)
**Stand**: `karte/28` @ `af29fa3` (vor dem Bau) · **Verfasst**: security-reviewer, Lauf 28-security-reviewer-1, 2026-12-01
**Zweck**: Abnahme für den Bau, nur API (die Seite B0391 ist #187). Jede Zeile ist ein Test, den der entwickler zuerst baut; „je Variante“ heißt: die ganze Liste ist ein Testfall mit Aufzählung. Maßstab „Zügig bauen“: **Muss** = Sicherheit oder Nutzer bedroht bzw. wörtliches Kriterium; **Sollte** hält nichts auf.

## Schutzziel

1. **Ein Key ist genau ein Ausweis, und nur ein echter**: alles Falsche am Key ist ein 401 wie ohne Ausweis — kein Rückfall aufs Cookie, kein Orakel, keine Sitzung und kein Cookie aus einem Key.
2. **Ein gestohlener Key übernimmt nie den Zugang**: Passwort, Pflege der Keys, Abmelden und alle Instanzwege des Superadmin bleiben der Sitzung vorbehalten — durch Vorgabe, nicht durch Aufzählung.
3. **Der Klartext existiert nur einmal**: in der Antwort des Anlegens; nie in Datenbank, Liste, Protokoll, Konsole, Fehlerantwort.
4. **Jeder sieht und bestimmt nur die eigenen Keys**; Grenzen (Name, 20 Stück) halten auch im Wettlauf.

## Akteure und Linien

| Kürzel | Wer |
|---|---|
| A0 | ohne Ausweis (Netz) — rät Keys, flutet mit Müll |
| D | Dieb mit dem Key von `mi` (aus Skript, Umgebung, Protokoll einer Factory) |
| DS | Dieb mit dem Key des Superadmin |
| X | fremde Seite im Browser von `mi` (Cookie vorhanden, CSRF) |
| J | `jb`, zweiter gewöhnlicher Benutzer mit Sitzung |
| M | `mi` mit Sitzung (Kontrolle) |

**L1** in-process (Unit `Schluesselwert`, Namensregel; Integration `ApiKeyRepository`/`ApiKeyAnlegen`/`Schluesselaufloesung` gegen SQL Server; `Anmeldepflicht` mit Testserver, wo zwei Kopfwerte nötig sind). **L2** echtes Programm über den API-Treiber (`Autorisierung` besteht) bzw. rohe TLS-Verbindung für Kopf-Varianten, die `HttpClient` zusammenfasst. **L3** Proxy: nicht abgedeckt (keiner im Projekt).
**Zähler**: Abfragen an `dbo.ApiKey` und Schreibzugriffe je Anfrage (Fake oder Zähler am Repository) — „DB 0“ heißt: keine Abfrage. **Marke**: der ausgestellte Schlüssel selbst und Name `Marke-Name-28`; Suche über Protokolldatei, Konsole und Antwortkörper, Positivkontrolle (gezielt geschriebene Marke wird gefunden).

## Spalte „heute“

Aus dem Code begründet, nicht geprobt (Auftrag: kein Build, keine Instanz). `Anmeldepflicht.Setze` (Source/KanbanE.Web/Anmeldung/Anmeldepflicht.cs:29, 70–79) liest **nur** das Cookie; `Authorization` wird übergangen. Folge: ohne Cookie ergibt jeder Key 401 (zufällig richtig — Regression), **mit Cookie gilt das Cookie, auch neben einem falschen Key** (heute 200, danach 401). `/api/wer/keys` fällt auf `MapFallback("/api/{**rest}")` (Webanwendung.cs:124) → 404 `weg.unbekannt` bzw. 401. Kein Weg weist einen Key mit 403 ab. Tragend und wiederzuverwenden: Reihenfolge Sperre → `Herkunftspruefung` → Routing → `Anmeldepflicht` (Webanwendung.cs:84–100), `no-store` für alle `/api` (Anmeldepflicht.cs:21), `Jsonanfrage` (16 KiB, 413/415), `Anfragekontext` und `Fehlerprotokoll` schreiben nie Köpfe, Abfrage oder Ausnahmetext (nur `Path`, gekappt, und Ausnahmetyp).

## Kontrollpaar (zuerst grün)

| # | Variante | Akteur | Gegeben → Aufruf | erwartet | Linie | heute |
|---|---|---|---|---|---|---|
| K1 | berechtigter Key | M (sein Key) | `mi` hat „factory“; `GET /api/wer`, `Authorization: Bearer <schluessel>`, ohne Cookie | 200, `mi`, `zugang: "key"`, kein `Set-Cookie`, Zahl der Zeilen in `dbo.Sitzung` gleich | L2 | fehlt (401) |
| K2 | dieselben Sitzungswege mit Sitzung | M | `POST /api/wer/keys`, `GET /api/wer/keys`, `PUT /api/wer/passwort`, `POST /api/boards/{slug}/benutzt`; Superadmin `POST /api/signale` | 201 / 200 / 204 / 2xx / 201 — beweist, dass die 403-Zeilen in B nicht alles sperren | L2 | Keys fehlen (404), Rest trägt |

Jede Abweisungszeile prüft zusätzlich **Zustand unverändert**: Zeilen in `dbo.ApiKey`, `dbo.Sitzung`, Passwort-Hash, Signale; kein `Set-Cookie`.

## A — Der Ausweis (Form, Schema, Kopf, Mischung)

| # | Variante | Akteur | Aufruf an `GET /api/wer` (je Variante eine Probe) | erwartet (danach) | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| A1 | falsche Form | A0 | `Bearer` + je: erfundener Key gültiger Form; Key ohne letztes Zeichen (46); Key + `x` (48); `KBE_…`, `kbe-…`, ohne Präfix; Zeichen `+`, `/`, `=`, `.`, `'`, Leerzeichen, `%41`, U+00A0, U+FF4B (`ｋ`), `\0` im Rest; 8 000 Zeichen; der **Sitzungswert** aus dem Cookie von `mi` als Bearer; Key gefolgt von ` x` | 401 `anmeldung.erforderlich`; Formfehler: DB 0; gültige Form: genau 1 Abfrage, 0 Schreibzugriffe | L1 (Unit Form, Zähler), L2 (erfunden, 46, Sitzungswert) | Muss (= Kriterium 3, NFA Formprüfung) | 401 (zufällig) — Regression |
| A2 | Schema | A0, D | `Basic <base64(mi:passwort)>`, `Token <key>`, `Bearer` ohne Wert, `Bearer ` (Leerzeichen), leerer Kopfwert, `Bearer  <key>` (zwei Leerzeichen), `Bearer\t<key>`; dazu `bearer <key>` und `BEARER <key>` | 401 je; **`bearer`/`BEARER` mit gültigem Key → 200** (Entscheidung E2) | L1, L2 | Muss (Basic = Kriterium); Sollte (Groß/Klein) | 401 (zufällig) |
| A3 | mehrere Köpfe | D | zwei `Authorization`-Zeilen: gültig+gültig (gleich), gültig+erfunden, erfunden+gültig, gültig von `jb`+gültig von `mi`; eine Zeile `Bearer <key>, Bearer <key>` | 401 je, nie 200, nie ein Benutzer aus „dem ersten“ oder „dem letzten“ Wert | L1 (zwei Werte im Kopf), L2 roh (zwei Zeilen) | Muss (Entscheidung E3) | 401 (zufällig) |
| A4 | Mischung mit dem Cookie | D, M | Cookie `mi` + erfundener Key; Cookie `mi` + leerer `Authorization`; Cookie `mi` + `Basic …`; Cookie `jb` + gültiger Key `mi` | 401, 401, 401; letzter: 200 als `mi`, `zugang: "key"` (Kopf ist der einzige Ausweis) | L2 | Muss (= Kriterium 3) | **200 als `mi` bzw. `jb`** (Cookie gilt) — rot |
| A5 | andere Übertragung | D | ohne Kopf: `?key=<key>`, `?access_token=<key>`, Cookie `__Host-kanbanE-sitzung=<key>`, Kopf `X-Api-Key: <key>`, Rumpf `{"schluessel":…}` an `GET /api/wer` | 401 je; `?key=` steht nie im Protokoll | L2 | Muss (`?key=` = Kriterium), Sollte (Rest) | 401 — Regression |
| A6 | ein 401 für alles | A0 | Antworten aus A1–A5 gegen Anfrage ganz ohne Ausweis | Status, Rumpf byte-gleich `{"fehler":"anmeldung.erforderlich"}`, Kopfzeilen gleich (außer `Date`); kein `WWW-Authenticate` nur für Key-Fälle (Entscheidung E5) | L2 | Muss (= NFA) | gleich (heute alle ohne Ausweis) |
| A7 | Key schafft keine Sitzung | D | 10 × K1 | kein `Set-Cookie`, `dbo.Sitzung` unverändert, kein Schreibzugriff je Anfrage (`ZuletztBenutzt` erst I0030, gedrosselt) | L1 (Zähler), L2 | Muss (= Kriterium 3) | fehlt |

## B — Wo der Key gilt (Vorgabe: nur Sitzung)

| # | Variante | Akteur | Aufruf | erwartet | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| B1 | Konto übernehmen | D | Key `mi` an `PUT /api/wer/passwort`, `POST /api/wer/keys`, `GET /api/wer/keys`, `DELETE /api/sitzung`, `POST /api/boards/{slug}/benutzt`; je Rumpf, dessen Lesen auffällt (ungültiges JSON → sonst 400, oder gezählter Strom) | 403 `anmeldung.sitzung-erforderlich`; Rumpf nie gelesen (Mutant „Prüfung im Endpunkt“ → rot); Passwort-Hash, Keys, Sitzungen unverändert | L2, L1 (Zähler am Strom) | Muss (= Kriterium 4) | Key übergangen → 401 ohne Cookie |
| B2 | Instanz übernehmen | DS | Key Superadmin an `POST /api/signale`, `POST /api/benutzer`, Ablage-, Zertifikats- und Einrichtungswege | 403 `anmeldung.sitzung-erforderlich`, nichts angelegt | L2 (Signale, Benutzer) | Muss (= Kriterium 4, PO-Entscheidung 1) | wie B1 |
| B3 | Abtastung über die Routentabelle | D, DS | jeder registrierte `RouteEndpoint` (auch Ereignisstrom, Fallback) | jeder Weg genau eine Art (anonym, nur Sitzung, auch Key); Menge „auch Key“ = genau {`GET /api/wer`} als feste Erwartung; Key an jedem anderen nicht-anonymen Weg → 403, nie 2xx; Positivkontrolle: Abtastung lief über ≥ 20 Wege | L1 über Endpunktliste, L2 Stichprobe | Muss (= Kriterium 4) | fehlt |
| B4 | Pfad- und Methodenvarianten | D | Key an `PUT /API/WER/PASSWORT`, `/api/wer/passwort/`, `//api/wer/passwort`, `/api/wer/./passwort`, `/api/wer/keys/`, `POST /api/wer` mit `X-HTTP-Method-Override: PUT`, `HEAD /api/wer/keys`, `/api/gibt-es-nicht` | nie 2xx und nie ein Zustandswechsel; erlaubt: 403, 404, 405 | L2 | Muss | Key übergangen |
| B5 | Reihenfolge | D, A0 | erfundener Key an `PUT /api/wer/passwort`; gültiger Key dort mit `text/plain` und 20 KiB | 401 vor 403; 403 vor 415/413 | L2 | Muss (ADR-Reihenfolge) | fehlt |

## C — Fremde Seite und Herkunft

| # | Variante | Akteur | Aufruf | erwartet | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| C1 | Key hebelt Herkunft nicht aus | X | `POST /api/wer/keys` mit Cookie `mi`, `Origin: https://boese.example`, dazu gültiger Key `mi`; ebenso nur `Sec-Fetch-Site: cross-site` | 403 `herkunft.unzulaessig`, kein Key angelegt | L2 | Muss | trägt (Herkunft vor Anmeldepflicht) — Regression |
| C2 | CORS bleibt aus | X | `OPTIONS /api/wer` mit `Origin: https://boese.example`, `Access-Control-Request-Headers: authorization`; `GET /api/wer` mit Key und fremdem `Origin` | keine `Access-Control-Allow-*`-Köpfe in beiden Antworten | L2 | Muss (ADR: CORS aus) | trägt — Regression |

## D — Anlegen und Liste

| # | Variante | Akteur | Aufruf | erwartet | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| D1 | Massenzuweisung | M | `{"name":"x","schluessel":"kbe_<selbst gewählt 43>","benutzerId":<jb>,"id":"<guid>","angelegtAm":"2000-01-01"}` | 201; Schlüssel vom Server (≠ gewählter); gewählter Schlüssel → 401 an `GET /api/wer`; Key gehört `mi`; `jb`s Liste leer | L2 | Muss | fehlt |
| D2 | fremde Keys | J | `GET /api/wer/keys` von `jb`, nachdem `mi` drei Keys hat | 200 `{"keys":[]}` | L2 | Muss (= Kriterium 1) | fehlt |
| D3 | Klartext einmal | M | Anlegen „factory“; danach Liste und zweites Anlegen „factory“ | 201 mit `no-store`, ohne `Location`; Liste ohne Schlüssel, ohne Teilzeichenkette ≥ 8 daraus, ohne Hash; zweites Anlegen 409 ohne Schlüssel; DB: `SchluesselHash` = SHA-256 hex (64), Klartext in keiner Spalte; zwei Anlagen ergeben verschiedene Schlüssel | L1 (DB), L2 | Muss (= Kriterium 1) | fehlt |
| D4 | Zufall | — | Unit: `Schluesselwert.StelleAus` mit 31/33 Byte → Ausnahme; Host verdrahtet `Zufall` (CSPRNG), nicht `Random` | Ausnahme; Prüfung im Review der Verdrahtung | L1 | Sollte | `Sitzungswert`-Muster trägt |
| D5 | Name | M | `"  factory  "` (vorhanden) → 409; `""`, `"   "`, 65 Zeichen, `\t`, `\n`, `\r`, `\0`, U+001B, U+007F, U+0085 → 400 `name.ungueltig`; 64 Zeichen → 201; `name` als Zahl, Array, `null`, fehlend, einzelnes Surrogat → 400 `anfrage.ungueltig`; `<img src=x onerror=alert(1)>` → 201, in der Liste als JSON-Text unverändert | 409/400/201 wie genannt, Liste nach jeder Abweisung unverändert | L1 (Unit Namensregel), L2 (vergeben, 65, `\n`) | Muss (= Kriterium 2), Sollte (Typvarianten) | fehlt |
| D6 | Wettlauf | M | 19 vorhanden: Haken zwischen Zählen und Einfügen, dort 20. Key zu Ende fahren; zusätzlich 20 parallel; zwei parallele Anlagen gleichen Namens | genau 20 aktive Keys, nie 21; je genau ein 201, Rest 409 `key.zu-viele` bzw. `key.name-vergeben`; 2627/2601 nie 500 | L1 (Haken, nicht nur Threads) | Muss (= Kriterium 2) | fehlt |
| D7 | Körper | M | `text/plain` → 415; 16 KiB + 1 mit `Content-Length` und `chunked` → 413; `{"name":"a","name":"b"}` | 415, 413 vor dem Lesen; doppeltes Feld 400 oder genau ein Key — nie zwei | L2 | Muss (415/413 Bestand), Sollte (doppelt) | `Jsonanfrage` trägt — Regression |

## E — Protokoll und Fehlerpfade

| # | Variante | Akteur | Ablauf | erwartet | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| E1 | Marke über alle Ausgänge | D, M | Schlüssel an `GET /api/wer` (200), verfälscht (401), Formfehler (401), an `PUT /api/wer/passwort` (403), als `?key=`; Key „Marke-Name-28“ anlegen, doppelt anlegen (409) | Protokolldatei und Konsole ohne Schlüssel, ohne Teilzeichenkette ≥ 8, ohne „Marke-Name-28“, ohne `Bearer`-Kopf; Zeilen mit `zugang=key` und `KeyId` bzw. `key.abgewiesen grund=key.unbekannt|key.form`; Antwortkörper nennen den Grund nie; Positivkontrolle | L2 (echtes Programm mit Protokolldatei) | Muss (= Kriterium 5) | Köpfe und Abfrage nie protokolliert — trägt teilweise |
| E2 | Ausnahme und Datenbank weg | D | Fehlerinjektion: Auflösung wirft (Meldung enthält Marke); Datenbank nicht erreichbar | 500 bzw. 503 ohne Marke in Antwort und Protokoll (nur Ausnahmetyp); nie 200, nie Rückfall aufs Cookie | L1 | Sollte (nur über Injektion erreichbar) | `Fehlerprotokoll` schreibt nur Typ — trägt |
| E3 | Schlüssel im Pfad | D | `GET /api/wer/<schluessel>` (Fehlbedienung eines Skripts) | 404; Protokoll ohne Schlüssel (Entscheidung E4) | L2 | Sollte | **Pfad steht in `anfrage.abgewiesen`** (Anfragekontext.cs, `Pfadfeld.Standard`) — rot |

## F — Last

| # | Variante | Akteur | Ablauf | erwartet | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| F1 | Flut mit Müll | A0 | 1 000 Anfragen mit falscher Form, 1 000 mit erfundenen Keys gültiger Form | Form: DB 0; gültige Form: ≤ 1 Indexabfrage je Anfrage, 0 Schreibzugriffe; kein Hash-Verfahren mit Runden (kein PBKDF2) | L1 (Zähler) | Sollte (Drosselung je Key ist I0047) | fehlt |
| F2 | übergroßer Kopf | A0 | `Authorization` mit 40 KiB | 431 von Kestrel, keine Auflösung | L2 | Sollte | Kestrel-Grenze trägt — Regression |

## Entscheidungen (mit Empfehlung) — an den architekt

- **E1 — Key eines Benutzers mit `MussPasswortAendern` (Frage des planer)**: **Empfehlung: in I0028 nicht prüfen, in I0017 verbindlich.** Heute setzt jede Anlage über `POST /api/benutzer` das Merkmal auf 1 (BenutzerRepository.cs:34), und nichts setzt es zurück — eine Sperre jetzt sperrte `mi` und `jb` und damit jedes Kriterium. Das Risiko ist echt: wer das vergebene Passwort kennt (Übermittlungsweg, Superadmin), legt vor dem Benutzer einen Key an, der dessen spätere Passwortänderung überlebt (ADR-0042: Keys bleiben). Darum Pflichtzeilen für I0017: solange das Merkmal gesetzt ist, `POST /api/wer/keys` → 403 und Auflösung eines Keys dieses Benutzers → 401/403; die Auflösung liest das Merkmal schon jetzt mit (eine Spalte im Join), damit I0017 nur eine Stelle hat. → Karte an den Director: Zeile in die Detailplanung von I0017.
- **E2 — Groß/Klein von `Bearer`**: **Empfehlung: Schema ohne Rücksicht auf Groß/Klein** (RFC 9110 §11.1: Auth-Schemata sind case-insensitive; RFC 6750 §2.1 Form `Bearer 1*SP b64token`), genau ein Leerzeichen, danach genau der Schlüssel, nichts dahinter. Ablehnen kostet nur Fehlbedienung, kein Schutz.
- **E3 — mehrere `Authorization`-Köpfe**: **Empfehlung: Zahl der Werte ≠ 1 ⇒ 401**, auch bei zwei gleichen Werten; ein vorhandener, aber leerer Kopf zählt als Ausweis (401, kein Rückfall aufs Cookie). Grund: Proxys und Bibliotheken wählen sonst unterschiedlich den ersten oder letzten Wert.
- **E4 — Schlüssel im Pfad (Zeile E3)**: **Empfehlung: `Pfadfeld.Kappe` ersetzt `kbe_[A-Za-z0-9_-]{43}` durch `kbe_…`** (eine Zeile, gilt für alle Pfadzeilen); ADR-0042 nennt „Pfad“ in der Marke-Probe, ohne das ist diese Probe am Bestand rot. Sollte.
- **E5 — `WWW-Authenticate`**: **Empfehlung: weiter keiner** (heute nie gesendet); wer ihn einführt, sendet ihn für jedes 401 gleich, sonst unterscheidet er Key-Fälle.
- **E6 — `GET /api/wer` mit Key des Superadmin**: `darfSignalePflegen` meldet heute aus `IstSuperadmin` ein Recht, das der Key nicht hat (B2). **Empfehlung: mit Zugang `key` `false`**. Sollte.

## Nicht abgedeckt

- **Widerrufen, Benutzer gelöscht, offener Ereignisstrom nach Widerruf**: nicht herstellbar ohne I0029/I0021 — dort je eine Zeile „401 byte-gleich“; Strom: `EreignisstromEndpunkt` prüft heute `IdHash` der Sitzung (leer bei Key) — I0031 muss für Keys eine eigene Nachprüfung bringen.
- **Zeitkanal**: Formprüfung ist für den Angreifer ohnehin sichtbar, der Vergleich läuft über den Index auf dem Hash — kein auswertbarer Kanal.
- **Passwortänderung beendet Keys nicht**: bewusst (ADR-0042); Rückweg ist der Widerruf (I0029) und der Notweg (PO-Frage 4).
- **Drosselung je Key**: I0047. **Seite** „Eigene API-Keys“ (Klartext im DOM, Kopieren): #187. **L3 Proxy**: keiner im Projekt.

## Quellen

ADR-0042, R00034, A00091; Bericht 28-architekt-1 (Kandidaten), 28-planer-1 (Fragen); Code auf `karte/28` @ `af29fa3`: `Source/KanbanE.Web/Anmeldung/Anmeldepflicht.cs`, `Anonymitaet.cs`, `Herkunftspruefung.cs`, `Sitzungscookie.cs`, `Passwortendpunkt.cs`, `Source/KanbanE.Web/Start/Webanwendung.cs`, `Source/KanbanE.Web/Protokoll/Anfragekontext.cs`, `Pfadfeld.cs`, `Abweisung.cs`, `Source/KanbanE.Web/Fehlerprotokoll.cs`, `Source/KanbanE.BL/Benutzer/Sitzungswert.cs`, `BenutzerRepository.cs`, `Herkunft/Herkunftsregel.cs`. RFC 9110 §11.1 (Auth-Schema ohne Groß/Klein), RFC 6750 §2.1–2.3 (Bearer nur im Kopf empfohlen, nicht in der URI); OWASP ASVS 4.0.3 V2.10 (Service Authentication), V3.5 (Token-based Session), V4.1 (Access Control), V7.1 (Log Content); CWE-287, CWE-532, CWE-598 (Geheimnis in der Abfrage), CWE-915 (Massenzuweisung).
