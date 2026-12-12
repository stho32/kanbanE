# Angriffsmatrix I0080 — „Rechnen ab“ und „Erledigt heißt“ setzen (`GET /api/boards/{slug}/berichtsbasis`, `PUT /api/boards/{slug}/rechnen-ab`, `PUT /api/boards/{slug}/erledigt-heisst`, Spaltenverweis, Kopierschritt, Reiter „Berichte“ unter „Einrichten“)

**Karte**: #80 · **Anforderung**: [R00130](../../Anforderungen/R00130-rechnen-ab-und-erledigt-heisst-setzen.md) (F0095 API, F0096 Reiter) · **Grundlage**: ADR-0085, A00139, A00140, PO #80 (1)–(5); **Vorlage**: `Dokumentation/Sicherheit/Angriffsmatrix-I0079.md` (`karte/79`, gleiche Bauart: Zeilen **A1, A2, A4, A9, A10, B1, B2, C1, C8–C10, E6, H1–H3, H5, H6** gelten **unverändert mit den neuen Wegen** und werden unten nur als Übernahme geführt)
**Stand**: `karte/80` @ `a3cbacf1` (vor dem Bau) · **Verfasst**: security-reviewer, Lauf 80-security-reviewer-1 (2026-12-12), schlank
**Zweck**: Abnahme für den Bau von F0095/F0096 (B1320–B1332). Jede Zeile ist ein Test, den der entwickler zuerst baut. **Muss** = Sicherheitsverletzung oder Nutzerschaden (Projektschwelle 2026-11-15/2026-12-06); **Sollte** hält nichts auf und wird keine Karte.

## Schutzziele

1. **Nur wer darf, ändert die Berichtsbasis**: Administrator des Boards oder Superadmin, **nur mit Sitzung**; jeder Key bekommt 403 `anmeldung.sitzung-erforderlich` vor Pfad, Board und Körper. Jede Abweisung und jede unveränderte Handlung lässt **alle** Tabellen zeilengleich und weckt niemanden.
2. **Kein Orakel über fremde Boards und Spalten (neu gegenüber I0079)**: die Spalten-Id im Körper ist der erste Eingabewert dieser Reihe, der auf **Daten anderer Boards** zeigt. Eine Id, die zu einem anderen Board, einem entfernten, archivierten, gelöschten, nicht sichtbaren Board oder zu nichts gehört, antwortet **byte-gleich** 404 `spalte.nicht-gefunden` (Status, `Content-Type`, Rumpf, alle Köpfe außer `Date`; der Rumpf **nennt die gesendete Id nicht**). Die **Form** der Id wird vor jeder Abfrage geprüft und hängt nur vom Text ab (400), die Suche geschieht **nur** mit `BoardId` des Pfads. Wer das Board nicht sieht, erfährt weder Basis noch Spalte (404 Board vor allem).
3. **Nie ein Verweis ins Leere oder über Boards**: `ErledigtSpalteId` zeigt in jedem Zustand auf eine aktive Spalte **desselben** Boards; Setzen ∥ Entfernen endet in genau einem von zwei gültigen Ausgängen, nie in einer Zeile auf entfernter Spalte, nie in 500 (547, 2627, 1205).
4. **Nichts geht verloren**: zwei Handlungen auf **verschiedenen** Einstellungen (Datum, Spalte) überschreiben einander nie; die Zeile entsteht genau einmal.
5. **Kopie bringt nur das Eigene**: die Kopie trägt die Werte **ihrer** Vorlage, „Erledigt heißt“ auf **ihrer** Spalte (nie eine Spalte der Vorlage oder eines dritten Boards, nie deren Name im Lesen der Kopie).
6. **Fremdtext bleibt Text, nichts Inhaltliches im Strom**: Spaltenname erscheint nur als Text (`textContent`); der Weckruf trägt weder Datum noch Spalte noch Id; Protokoll ohne Wert.
7. **Kein Weg ohne Konto bindet Betriebsmittel; kein Körper unter einer Sperre**: A0 erreicht weder Datenbank noch Puffer; Körper (1 KiB) und Werte werden **vor** der Sperre der Boardzeile geprüft.

## Akteure, Daten, Linien

Daten wie R00130: Boards „Entwicklung“ (Spalten Backlog **SB**, Prüfung **SP**, Erledigt **SE** = letzte; entfernte Spalte „Alt“ **SX**), „Betrieb“ (Fertig **SF**, leer von Wahl), **„Geheim“** (nur `mi` und der Superadmin sehen es; Spalte Intern **SG**; **mit gesetzter Berichtsbasis**, damit jede Abweisung gegen echte Werte probiert wird), „Altprojekt“ (archiviert, Spalte **SA**), „Weg“ (gelöscht, Spalte **SW**); erfundene Id **S0** (z. B. `999999`, nirgends vorhanden). Standard: „Entwicklung“ ohne Wahl.

| Kürzel | Wer |
|---|---|
| A0 | ohne Ausweis |
| MI | `mi`, Administratorin von „Entwicklung“, „Betrieb“, „Geheim“, mit Sitzung (Kontrolle) |
| MK | Key von `mi` (mit und ohne Cookie daneben) |
| RA | `ra`, zweiter Administrator von „Entwicklung“, eigene Sitzung |
| MA | Administrator nur von „Betrieb“ (fremd auf „Entwicklung“, „Geheim“) |
| TK / TKK | `tk`, bearbeiten auf „Entwicklung“, kein Recht auf „Geheim“ / sein Key |
| JB | `jb`, eingeladen auf „Entwicklung“ |
| AB | `ab`, kein Recht |
| SA / SAK | Superadmin ohne eigenes Recht (Sitzung) / sein Key |
| X | fremde Seite im Browser von `mi` (Cookie vorhanden) |

**L1** Interactor/Repository gegen SQL Server (RCSI an) mit Uhr, aufzeichnendem Verteiler und Haken zwischen Schritten. **L2** echtes Programm über den API-Treiber (rohe Köpfe, **rohe Pfade ohne Normalisierung** — `curl --path-as-is` bzw. Socket —, roher SSE-Leser). **L3** nicht abgedeckt (kein Proxy im Projekt). **L4** Modultest der Oberfläche (Treiber in-process, verzögert antwortender Fake).
**Referenz 404 Board** = Antwort desselben Weges und Akteurs mit Slug `gibt-es-nicht`. **Referenz 404 Spalte** = Antwort desselben Weges und Akteurs mit **S0**; alle Spalten-Varianten (SF, SG, SX, SA, SW, `2147483647` …) sind Status, `Content-Type`, Rumpf, Köpfe außer `Date` **byte-gleich** dazu.
**Zeilen gleich** (bei jeder Abweisung und jeder unveränderten Handlung): Zahl der Zeilen **aller** Tabellen (`sys.tables`), `dbo.BoardBerichtsbasis` byte-gleich (alle Spalten inkl. `GeaendertAm`, `GeaendertVonBenutzerId`), `dbo.BoardEreignis` nicht gewachsen, kein Weckruf im Verteiler, `dbo.Spalte` unverändert.

**„heute“**: Wege, Tabelle, Lesestelle, Ereignisarten, Register- und Wächtereintrag fehlen — für jede Zeile mit Wirkung **rot, nicht geprobt** (Auftrag: kein Build). `trägt` = Bestand trägt nach Code und bleibt als Regression.

## Übernahme aus Angriffsmatrix-I0079 (gilt für `rechnen-ab` **und** `erledigt-heisst`, je Zeile mit der Ersetzung)

| Zeile I0079 | Gilt hier als | Ersetzung | Muss/Sollte |
|---|---|---|---|
| A1 ohne Ausweis | A1 | beide `PUT`, `GET`; Slug `gibt-es-nicht`, 3-KiB-Körper: 401 byte-gleich, kein Körper gelesen | Muss |
| A2 Key statt Sitzung | A2 | **beide** `PUT` mit MK, SAK, TKK, Key **plus** Cookie, für „Geheim“, „Altprojekt“, „Weg“, `gibt-es-nicht`, 3-KiB-Körper: 403 `anmeldung.sitzung-erforderlich` byte-gleich **vor** Pfad, Board, Körper | **Muss** (I0046) |
| A4 Abtastung Zugangsgrenze | A4 | `PUT rechnen-ab`, `PUT erledigt-heisst` = `sitzung`; **nur** `GET berichtsbasis` = `sitzung+key`; Mutant `.AuchMitKey()` am Schreibweg ⇒ rot | Muss |
| A9 fremde Herkunft (CSRF) | A9 | `Origin` fremd/`null`, `Sec-Fetch-Site`, Formular mit `_method=PUT`, `text/plain`: 403 `herkunft.unzulaessig` bzw. 400/404/405/415, Zeilen gleich | Muss |
| A10 Methode/Sammelweg | A10 + B1 unten | siehe B1–B3 | Muss |
| C8 Tröpfeln, Sperre frei | C8 | MI tröpfelt `PUT erledigt-heisst` (`Content-Length: 1000`, 1 Byte/s); parallel antworten `RA` `PUT rechnen-ab`, `PUT …/titel`, `POST …/spalten`, `DELETE …/spalten/{SX2}`, Kartenverschieben **ohne Wartezeit**: der trödelnde Aufruf hält **nie** eine Sperre (Boardzeile, Spalte, Zeile) | **Muss** (Programm nicht bedienbar) |
| C9 Tröpfeln ohne Konto/Recht | C9 | A0 401 sofort; MK 403 sofort; TK 403 sofort (Recht vor Körper) | **Muss** (Verfügbarkeit ohne Konto) |
| C10 `Content-Length` gelogen | C10 | A0/TK/MK ohne Lesen; MI 400/413 sofort; nie 500 | Sollte |
| E6 `GET` ändert nichts | F4 unten | | Muss |
| H1–H3, H5, H6 | J1–J5 unten | | Muss |

## Kontrollpaar (zuerst grün — beweist, dass die Abweisungen messen)

| # | Variante | Akteur | Aufruf | danach | Linie | Bubble | heute |
|---|---|---|---|---|---|---|---|
| K1 | Datum setzen | MI | `PUT /api/boards/entwicklung/rechnen-ab`, Cookie, eigener `Origin`, `{"datum":"2026-11-01"}` | 200 `{rechnenAb:"2026-11-01", erledigtHeisst:{spalteId:SE, name:"Erledigt", gesetzt:false}}`; 1 Zeile `BoardBerichtsbasis`; 1 Ereignis `board.rechnen-ab-gesetzt` (`alt` leer, `neu` Datum); 1 Weckruf | L2 | B1323, B1327 | rot |
| K2 | Spalte setzen | MI | `PUT …/erledigt-heisst` `{"spalteId":SP}` | 200 mit `name:"Prüfung"`, `gesetzt:true`; 1 Ereignis `board.erledigt-heisst-gesetzt` (`alt` leer, `neu` = SP als Id); 1 Weckruf | L2 | B1324, B1327 | rot |
| K3 | Lesen, alle Sehenden | MI, TK, JB, MK (Key von `mi`) | `GET /api/boards/entwicklung/berichtsbasis` | je 200, **genau** die Felder `rechnenAb`, `erledigtHeisst{spalteId,name,gesetzt}`; gleiche Antwort für alle; Key liest | L2 | B1322, B1327 | rot |
| K4 | Zurücksetzen | MI | beide `PUT` mit `null` | 200, `rechnenAb:null`, `erledigtHeisst` = SE, `gesetzt:false`; je 1 Ereignis (`neu` leer); danach Entfernen von SP gelingt | L2 | B1323, B1324 | rot |
| K5 | Superadmin ohne Recht | SA | K1, K2 auf „Entwicklung“; `jb` liest | 200; `GeaendertVonBenutzerId` = Superadmin | L2 | B1327 | rot |
| K6 | Zweiter Administrator | RA | K2 mit SB, die `mi` gesetzt hat | 200 (Recht ist das Board) | L2 | B1324 | rot |
| K7 | Referenzen aufnehmen | je Akteur | alle drei Wege mit Slug `gibt-es-nicht`, `PUT erledigt-heisst` mit S0 | Referenzen je Weg und Akteur gespeichert | L2 | B1327 | — |

## A — Zugang (Folge 401 → 403 Sitzung → 400 Pfad → 404 Board → 403 Recht → 415 → 413 → 400 Körper → 400 Wert → 404 Spalte → Erfolg)

Jede Zeile gilt für **beide** Schreibwege; nach jeder Abweisung „Zeilen gleich“.

| # | Variante | Akteur | Aufruf | erwartet | Linie | Muss/Sollte | Bubble | heute |
|---|---|---|---|---|---|---|---|---|
| A5 | kein Sichtrecht = unbekannt | AB, TK, MA auf „Geheim“ | beide `PUT` **und** `GET` auf „Geheim“ (trägt gesetzte Basis); Körper gültig, ungültig, mit SG, mit S0, 3 KiB | 404 `board.nicht-gefunden` = Referenz 404 Board, unabhängig von Körper und Spalten-Id (**nie** 403, **nie** `spalte.*`, **nie** `berichtsbasis.*`) | L2 | **Muss** (Existenzorakel) | B1327 | rot |
| A6 | archiviert oder gelöscht | MI, TK, SA | `PUT` beide und `GET` auf „Altprojekt“ (Spalte SA), „Weg“ (SW) | 404 = Referenz 404 Board für **jeden**, auch Administratorin und Superadmin; Basis unverändert; Lesen **auch** 404 (ADR-0085 Entscheidung 4) | L2 | **Muss** | B1327 | rot |
| A7 | sichtbar, nicht Administrator | TK, JB | beide `PUT` auf „Entwicklung“ mit gültigem Körper, SP, S0, leer, kaputt, 3 KiB, falsches Datum | 403 `recht.fehlt` byte-gleich über **alle** Körper (Recht vor 415/413/400/404; kein Hinweis, ob Spalte existiert) | L2 | **Muss** (Spaltenorakel für Nichtadministratoren) | B1327 | rot |
| A8 | Superadmin ohne Boardrecht | SA | beide `PUT` auf „Entwicklung“, „Betrieb“, „Geheim“; Lesen | wie MI (K5); **aber** Spalte eines dritten Boards (SG auf „Entwicklung“) ⇒ 404 `spalte.nicht-gefunden` (E8) | L2 | Muss | B1327 | rot |
| A11 | Recht entzogen im Fenster | MI→TK | Haken nach Anmeldepflicht, vor der Sperre: `mi` herabgestuft | 403 bzw. 404, keine Wirkung (Recht unter der Sperre erneut gelesen) | L1 Haken | Muss | B1323, B1324 | — |
| A12 | Board archiviert/gelöscht im Fenster | MI | Haken vor der Sperre: Board wird archiviert/gelöscht | 404, nichts geschrieben (Boardzustand unter der Sperre erneut) | L1 Haken | Muss | B1323, B1324 | — |
| A13 | Folge der Abweisungen | TK, MI | TK: 3-KiB-Körper **und** SG; MI: `Content-Type: text/plain` **und** 3 KiB; MI: 1025 B **und** kaputtes JSON; MI: ungültiges Datum **und** … ; MI: `spalteId` 0 **und** SG | TK 403; MI 415 vor 413 vor 400 (Körper) vor 400 (Wert) vor 404 (Spalte): `spalteId:0` ⇒ 400 `berichtsbasis.spalte-ungueltig` (nicht 404) | L2 | Muss (Orakelfolge) / Sollte (Rest) | B1327 | rot |
| A14 | Superadmin ändert nichts Fremdes | SA | K1/K2 auf „Entwicklung“ | nur `BoardBerichtsbasis` von „Entwicklung“ und dessen Ereignis ändern sich; andere Boards, Rechte, Spalten unverändert | L1 | Muss | B1323, B1324 | — |
| A15 | Passwortpflicht | MI mit `MussPasswortAendern` | alle Wege | 403 der Passwortpflicht, Zeilen gleich | L2 | Sollte | B1327 | trägt (Middleware) |

## B — Pfad und Methode (neue feste Segmente, kein `{id}`)

| # | Variante | Akteur | Aufruf | erwartet | Linie | Muss/Sollte | Bubble | heute |
|---|---|---|---|---|---|---|---|---|
| B1 | Punktsegmente | MI | `PUT|DELETE /api/boards/entwicklung/rechnen-ab/..`, `/erledigt-heisst/..`, `…/berichtsbasis/..`, `%2e%2e`, `%2E%2E`, `.%2e`, `%252e%252e`, `/rechnen-ab/..%2f..`; `DELETE /api/boards/entwicklung/erledigt-heisst/../..` | **nie** wirkt ein anderer Weg: „Entwicklung“ bleibt (`GeloeschtAm` NULL, Spalten, Basis gleich); 400 `pfad.ungueltig` (Sperre A00129/A00130 greift für die neuen Wege); **roh**, ohne Normalisierung durch den Client | L2 roh | **Muss** (Board löschen liegt eine Normalisierung neben den Wegen) | B1327 | trägt nach Muster (A00129); neue Wege fehlen |
| B2 | Pfadwert-Wächter | — | Allquantor-Test A00130 über alle Routen: keine neue Route mit `{param}`; der Test kennt die drei neuen festen Segmente | rot, wenn jemand einen `{param}` ohne Regel einführt (z. B. `…/erledigt-heisst/{spalteId}`) | L1 | Muss (Rückschrittsschutz) | B1327 | rot (Zeile fehlt) |
| B3 | Methode und Sammelweg | X, TK, MI | `POST|PATCH|DELETE|HEAD|OPTIONS` auf `rechnen-ab`/`erledigt-heisst`; **`PUT …/berichtsbasis`**, `POST …/berichtsbasis` (der Lese-Weg schreibt nie, ADR-0085 Entscheidung 2); `GET …/rechnen-ab`, `GET …/erledigt-heisst`; `POST` mit `X-HTTP-Method-Override: PUT`/`?_method=PUT` | nie Wirkung: 404/405; **`DELETE` setzt nicht zurück** (Zurücksetzen nur `PUT null`); kein Override | L2 | Muss | B1327 | — |
| B4 | Slug-Varianten | MI, TK | `/api/boards/ENTWICKLUNG/rechnen-ab`, Schrägstrich am Ende, `//api/…`, `%65ntwicklung`, `entwicklung%00` | dasselbe Board mit derselben Rechteprüfung oder 404 = Referenz 404 Board; nie zwei Boards zugleich | L2 roh | Sollte | B1327 | — |
| B5 | Spalten-Id über Query | MI | `PUT …/erledigt-heisst?spalteId=SP` ohne Körper; `?spalteId=SP` plus Körper `{"spalteId":null}` | 400 `anfrage.ungueltig`; Query wird nie gelesen | L2 | Sollte | B1327 | — |

## C — Körper und Übertragung (1 KiB, ein JSON-Objekt, **genau ein** Feld)

Gemeinsames aus I0079 C8–C10 steht oben. Hier die eigenen Zeilen (je Weg).

| # | Variante | Akteur | Aufruf | erwartet | Linie | Muss/Sollte | Bubble | heute |
|---|---|---|---|---|---|---|---|---|
| C1 | Grenze 1 KiB | MI | `PUT rechnen-ab` mit **1024 B** (gültig, mit Leerraum aufgefüllt), **1025 B**, 1 MiB, Längenangabe 1 GiB ohne Körper; je `Content-Length` **und** `chunked` (Endchunk, über der Grenze) | 1024 ⇒ 200; ab 1025 ⇒ 413 `anfrage.zu-gross` (Fehlerwort wie `Passwortendpunkt`), **vor** dem Puffern (kein Puffer > 1 KiB + 1 gelesen), nichts geschrieben, nie 500; gleiche Grenze am zweiten Weg | L2 roh | **Muss** (Speicher, Absturz) | B1327 | rot |
| C2 | Inhaltstyp | MI | `application/json; charset=utf-8` (ok), `text/plain`, `multipart/form-data`, `application/x-www-form-urlencoded`, fehlend, `application/vnd.api+json` | 200 bzw. 415 `anfrage.kein-json` **vor** 413 und 400; nie Wirkung bei Formular-Typen | L2 | Muss (Formular-CSRF) / Sollte (Rest) | B1327 | rot |
| C3 | kein JSON / Form | MI | leer, `x`, `{`, `{"datum":null,}`, `// c`, `[]`, `null`, `"x"`, `{}` | 400 `anfrage.ungueltig`; kein Reset durch `{}` oder `null`-Körper | L2 | **Muss** (leerer Körper darf nicht „zurücksetzen“) | B1327 | rot |
| C4 | Felder | MI | **zweites Feld** `{"datum":"2026-11-01","spalteId":SP}`; falscher Feldname am Weg (`{"spalteId":SP}` an `rechnen-ab`, `{"datum":…}` an `erledigt-heisst`); `"Datum"`/`"DATUM"`; doppelter Schlüssel `{"datum":"…","datum":"…"}`; `"boardId"`, `"gesetzt":true`, `"name":"x"`, `"__proto__"` | 400 `anfrage.ungueltig` (nie „der letzte gewinnt“, nie eine zweite Einstellung durch einen Weg, nie 500); nichts geschrieben | L2 | **Muss** (Massenzuweisung, zweite Einstellung am falschen Weg) | B1321, B1327 | rot |
| C5 | Zeichenkodierung | MI | UTF-8-BOM, UTF-16, ungültiges UTF-8 (`\xC3\x28`), `\u0000`, `"datum":"2026-11-01\u0000"` | 400 (`anfrage.ungueltig` bzw. `berichtsbasis.datum-ungueltig`), **nie 500**, nichts gespeichert | L2 | Muss (Absturz) | B1321, B1327 | rot |
| C6 | Abweisung schreibt nichts | MI | jede 400/403/404/413/415 aus A–E | `BoardBerichtsbasis`, `BoardEreignis` byte-gleich, kein Weckruf, `IDENT_CURRENT`/Ereignis-Id nicht gewachsen | L1 | Muss | B1323–B1327 | — |

## D — Datum („Rechnen ab“: `yyyy-MM-dd`, streng, 2000-01-01 … 2100-12-31, `null` = zurück)

Beide Seiten (Server und Reiter) proben den **kleinsten und größten** zulässigen Wert und je ein Wert außerhalb (`gemeinsam/gelerntes.md`).

| # | Variante | Akteur | Aufruf | erwartet | Linie | Muss/Sollte | Bubble | heute |
|---|---|---|---|---|---|---|---|---|
| D1 | Grenzen | MI | `2000-01-01`, `2100-12-31`, `2028-02-29` (Schaltjahr) | je 200, zurückgelesen unverändert, **ohne Zeitzonenverschiebung** (kein `2099-12-31`/`2000-01-02` durch Serverzone) | L2 | Muss (falscher Stand) | B1321, B1323 | rot |
| D2 | außerhalb | MI | `1999-12-31`, `2101-01-01`, `0001-01-01`, `9999-12-31`, `2026-02-30`, `2027-02-29`, `2026-13-01`, `2026-00-10`, `2026-11-00` | je 400 `berichtsbasis.datum-ungueltig`, nichts geschrieben | L2 + L1 | Muss | B1321 | rot |
| D3 | Zeitanteil, Form, Kodierung | MI | `2026-11-01T00:00`, `2026-11-01T00:00:00Z`, `2026-11-01 `, ` 2026-11-01`, `2026-11-01\n`, `01.11.2026`, `11/01/2026`, `2026-1-1`, `+2026-11-01`, `20261101`, `2026-W44-1`, **Vollbreite** `２０２６-１１-０１`, **arabisch-indisch** `٢٠٢٦-١١-٠١`, `2026‑11‑01` (U+2011), `2026-11-01` mit Nullbreiten-Zeichen | je 400 (Muster **ASCII**, Länge exakt 10; **nicht** `\d`, nicht `DateTime.Parse`, nicht `TryParse` mit Kultur); in der Antwort nie ein umgeschriebenes Datum | L2 + L1 | **Muss** (Kultur ⇒ falscher Stand, `\d` ⇒ Unicode) | B1321 | rot |
| D4 | JSON-Typ | MI | `20261101`, `["2026-11-01"]`, `{"a":1}`, `true`, `1.5`, `""`, `" "`, `"null"` (Text) | `""`, `" "`, `"null"`, Text mit falscher Form ⇒ 400 `berichtsbasis.datum-ungueltig`; falscher JSON-Typ ⇒ 400 `anfrage.ungueltig` (E4); **nur** JSON-`null` setzt zurück; `""` setzt **nicht** zurück | L2 | **Muss** (versehentliches Zurücksetzen ist falscher Stand) | B1321 | rot |
| D5 | Vergangenheit/Zukunft | MI | uhrunabhängig: gesetzte Uhr 2026-12-12; `2027-01-01` (Zukunft), `2000-01-01` | 200 (PO #80 (1)); Serverantwort trägt **keinen** Hinweis, der Hinweis ist Sache der Oberfläche | L2 | Muss (Kriterium) | B1321 | rot |
| D6 | unverändert | MI | zweimal 2026-11-01; `null` auf Board **ohne Zeile**; `null` bei gesetztem Datum danach nochmals | 200, **kein** Ereignis, **kein** Weckruf, `GeaendertAm`/Zeile unverändert, **keine Zeile angelegt** für `null` auf Board ohne Zeile | L1 + L2 | Muss (Kriterium) | B1323, B1326 | rot |

## E — Spalten-Id („Erledigt heißt“) — der neue Orakel-Weg (Schwerpunkt)

Erwartung durchgehend **Referenz 404 Spalte**, wo „404“ steht; „400“ ist `berichtsbasis.spalte-ungueltig`. Jede Zeile mit MI auf „Entwicklung“ (Basis steht vorher auf SP, damit „unverändert“ prüfbar ist), danach „Zeilen gleich“.

| # | Variante | Akteur | Aufruf | erwartet | Linie | Muss/Sollte | Bubble | heute |
|---|---|---|---|---|---|---|---|---|
| E1 | Spalte eines anderen Boards (sichtbar, Administratorin beider) | MI | `{"spalteId":SF}` (Betrieb) | 404 = Referenz 404 Spalte; Basis unverändert; **kein** Name `Fertig`, kein Board im Rumpf | L2 | **Muss** (Daten fremder Boards, Verweis über Boards) | B1324 | rot |
| E2 | Spalte eines **unsichtbaren** Boards | MA, TK | MA (Administrator nur von „Betrieb“): `PUT /api/boards/betrieb/erledigt-heisst` mit SG (Spalte von „Geheim“, existiert, MA darf sie nicht sehen), mit S0; TK (Administrator von „Entwicklung“ gedacht): SG; Gegenprobe SA mit SG auf „Entwicklung“ | alle 404 = Referenz 404 Spalte; **gleiche Bytes** für SG (existiert, fremd, unsichtbar) wie für S0 (existiert nirgends) | L2 | **Muss** (Existenzorakel über Spalten-Ids) | B1324 | rot |
| E3 | entfernte Spalte desselben Boards | MI | `{"spalteId":SX}` | 404 = Referenz; Basis unverändert; Antwort verrät nicht „entfernt“ | L2 | Muss | B1324 | rot |
| E4 | Spalte eines archivierten/gelöschten Boards | MI, SA | SA, SW (Weg), SA (Altprojekt) | 404 = Referenz; Spalten weicher gelöschter Boards bleiben unsichtbar | L2 | **Muss** | B1324 | rot |
| E5 | erfunden und Randform der Zahl | MI | `S0`; `2147483647` (größte zulässige Form, nirgends vorhanden); `1` (kleinste, wenn keine Spalte 1 auf diesem Board) | 404 = Referenz (Form gültig ⇒ Suche ⇒ 404); `2147483647` **nie** 500 | L2 | **Muss** | B1321, B1324 | rot |
| E6 | Randformen außerhalb der Form | MI | `0`, `-1`, `-0`, `2147483648`, `4294967297`, `99999999999999999999`, `1.0`, `1.5`, `1e0`, `1E0`, `7.0`, `0x7`, `"7"`, `"SP"`, `""`, `true`, `false`, `[7]`, `{"id":7}`, `NaN`, `Infinity` | **400 `berichtsbasis.spalte-ungueltig`** (ganze JSON-Zahl 1…2147483647, **nie** Text/Fließkomma/Exponent), **vor** jeder Abfrage, nichts geschrieben; `0`/`-1` ⇒ 400, **nicht** 404 (Form hängt nicht vom Board ab, E3); nie 500 durch `int`-Überlauf | L2 + L1 | **Muss** (Absturz, Id-Orakel durch Formunterschied) | B1321 | rot |
| E7 | Form entscheidet vor Recht? nein | TK, JB, AB | `{"spalteId":0}`, `{"spalteId":SF}`, `{"spalteId":S0}` | alle 403 `recht.fehlt` byte-gleich (Recht **vor** Körper und Wert); AB auf „Geheim“ ⇒ 404 Board | L2 | **Muss** | B1327 | rot |
| E8 | Antwort gleich, auch im Zeitverlauf | MI | E1, E3, E5 je 200 Mal in zufälliger Reihenfolge, **mit Kontrolle** | Bytes gleich; Zahl der Datenbankanweisungen gleich (eine Abfrage mit `BoardId` + `EntferntAm IS NULL`); Zeit nur als Hinweis (nicht wertbar unter Last) | L1 Zählprobe + L2 | Muss (Anweisungszahl) / Sollte (Zeit) | B1324 | — |
| E9 | Spalte desselben Boards (Gegenprobe) | MI | SB, SP, SE (letzte = Abschlussspalte) | 200; `SE` gesetzt ⇒ `gesetzt:true`, ein Ereignis, die Spalte folgt künftig **nicht** der Reihenfolge (E7 in Entscheidungen) | L2 | Muss (Kontrolle) | B1324 | rot |
| E10 | Id im Pfad statt Körper | MI | `PUT …/erledigt-heisst/{SP}` | 404/405 (kein Weg mit Id, B2); nie Wirkung | L2 | Sollte | B1327 | — |
| E11 | Mutanten | — | Suche **ohne** `BoardId`; Suche **ohne** `EntferntAm IS NULL`; Form erst nach Abfrage; zwei verschiedene Fehlerwörter (`spalte.fremd`/`spalte.entfernt`); Rumpf echot die Id | je mindestens eine Zeile aus E1–E6 **rot** | L1 Mutant | Muss | B1324 | — |

## F — Lesen (`GET /api/boards/{slug}/berichtsbasis`)

| # | Variante | Akteur | Aufruf | erwartet | Linie | Muss/Sollte | Bubble | heute |
|---|---|---|---|---|---|---|---|---|
| F1 | genau diese Felder | JB, TK, MI, MK | „Entwicklung“ mit gesetzten Werten und ohne | **ausschließlich** `rechnenAb` und `erledigtHeisst{spalteId,name,gesetzt}`; kein `boardId`, `geaendertVonBenutzerId`, `angelegtAm`, Benutzerkürzel, **keine** `abschlussspalte` als zweite Spalte (Allquantor: Schlüsselmenge je Antwort) | L2 | **Muss** (Datenschutz: wer änderte wann) | B1322, B1327 | rot |
| F2 | Vorgabe folgt | JB | ohne Wahl; Abschlussspalte wechseln (Spalte ordnen/anlegen); mit Wahl dasselbe | ohne Wahl: `spalteId`/`name` der **letzten** Spalte, `gesetzt:false`; mit Wahl: unverändert SP (auch nach Umbenennen: neuer `name`); eine Anweisung (Zählprobe 0/1/50 Spalten) | L1 + L2 | Muss (Kriterium) | B1322 | rot |
| F3 | Sicht entscheidet | TK, AB, A0, MA | „Geheim“, „Altprojekt“, „Weg“ | 404 = Referenz 404 Board (auch für Key); A0 401; **kein** Feld der Basis in Boardlesen, Boardliste, Suche, Übersicht | L2 | **Muss** | B1322, B1327 | rot / Boardlesen trägt |
| F4 | `GET` ändert nichts, kein gemeinsamer Cache | JB | 100 × `GET`; Antworten von MI und TK im selben Cache | keine Ereignisse, keine Weckrufe, keine Schreibzugriffe; `Cache-Control: no-store` oder `private` | L1 + L2 | Muss (Cache zwischen Nutzern = Leck) | B1327 | — |
| F5 | Boardlesen unverändert | JB | `GET /api/boards/entwicklung` | Schlüsselmenge **gleich** wie vor der Karte; Mutant „Boardlesen trägt die Basis“ ⇒ rot | L2 | Muss (heißer Pfad, Leck an Karten-Leser ohne Sicht) | B1322 | trägt |
| F6 | gelöschtes Board erbt nichts | MI | „Weg“ löschen, **neues** Board mit gleichem Titel anlegen | das neue Board hat **keine** Basis; die Zeile des alten Boards bleibt unwirksam und nie lesbar | L2 | **Muss** (Erbschaft über Slug) | B1320, B1322 | — |
| F7 | Name der Spalte ist Fremdtext | JB | Spalte `<b>x</b>`/`"><img src=x onerror=…>` umbenannt (soweit Namensregeln erlauben), dann lesen | Rumpf JSON, `Content-Type: application/json`, Name unverändert Text | L2 | Muss | B1322 | — |

## G — Gleichzeitigkeit (je Reihenfolge über Haken, je 50 Läufe, nie `sleep`; 0 Verklemmungen)

| # | Variante | Akteur | Aufruf | erwartet | Linie | Muss/Sollte | Bubble | heute |
|---|---|---|---|---|---|---|---|---|
| G1 | Setzen ∥ Entfernen, **Haken im Setzen** zwischen Spaltenprüfung und Schreiben | MI, RA | `PUT erledigt-heisst` SP ∥ `DELETE …/spalten/SP` | genau eins: Setzen 200 und Entfernen 409 `spalte.in-verwendung` (SP bleibt), **oder** Entfernen 204 und Setzen 404 `spalte.nicht-gefunden` (byte-gleich Referenz); **nie** eine Zeile mit `ErledigtSpalteId` auf entfernter Spalte; nie 500, nie 547; Mutant „Setzen ohne Boardsperre“ ⇒ rot | L1 Haken | **Muss** (Verweis ins Leere = falscher Stand) | B1324, B1325 | — |
| G2 | **Haken im Entfernen** nach der Zählung der Verweise | MI, RA | wie G1, andere Reihenfolge | wie G1; Mutant „Entfernen zählt vor der Boardsperre“ ⇒ rot | L1 Haken | **Muss** | B1324, B1325 | — |
| G3 | Setzen ∥ Setzen auf **verschiedenen** Einstellungen, Board ohne Zeile | MI, RA | `PUT rechnen-ab` ∥ `PUT erledigt-heisst` (Haken vor dem `INSERT`, beide Reihenfolgen) | beide 200; Endstand trägt **beide** Werte; **eine** Zeile; **kein** 2627/500; keine Überschreibung des anderen Wertes mit NULL (`UPDATE` setzt nur die eigene Spalte); zwei Ereignisse | L1 Haken | **Muss** (Datenverlust, 500) | B1323, B1324 | — |
| G4 | Setzen ∥ Setzen derselben Einstellung | MI, RA | zwei `PUT rechnen-ab` verschiedener Werte (beide Reihenfolgen) | letzter unter der Sperre gewinnt, Endzustand = **ein** Wert ganz; Ereigniskette `alt`→`neu` lückenlos (`alt` des zweiten = `neu` des ersten); keine Mischung | L1 Haken | Muss | B1323, B1326 | — |
| G5 | Setzen ∥ Umbenennen/Ordnen/Anlegen | MI, RA | `PUT erledigt-heisst` SP ∥ `PUT …/spalten/SP` Name; ∥ Spalte ordnen; ∥ Anlegen am Ende | Antwort trägt den Namen des Stands **nach** der Handlung oder davor, nie einen halben; Basis bleibt SP; keine Verklemmung | L1 Haken | Muss / Sollte (Name) | B1324 | — |
| G6 | Setzen ∥ Board archivieren/löschen | MI | Haken im Setzen nach der Sperre; im Archivieren/Löschen vor der Sperre | Schreiber sieht den Zustand **unter** der Sperre (A12); keine Zeile auf archiviertem/gelöschtem Board geändert; kein 500 | L1 Haken | Muss | B1323, B1324 | — |
| G7 | Setzen ∥ Duplizieren der Vorlage | MI | `PUT` beide ∥ Duplizieren von „Entwicklung“ (Haken im Kopierschritt, beide Reihenfolgen) | Kopie trägt den Stand **vor oder nach** der Handlung **ganz** (nie Datum neu, Spalte alt), `ErledigtSpalteId` der Kopie zeigt auf **ihre** Spalte; kein 1205 | L1 Haken | **Muss** (falscher Stand) | B1328 | — |
| G8 | Entfernen einer **anderen** Spalte ∥ Setzen | MI, RA | `DELETE …/spalten/SB` ∥ `PUT erledigt-heisst` SP | beide gelingen (kein Verweis auf SB); keine künstliche 409 | L1 Haken | Sollte | B1325 | — |
| G9 | Verklemmung | MI, RA, SA | Abtastung über alle Pfade, die `dbo.Board`, `dbo.Spalte`, `dbo.BoardBerichtsbasis` sperren (Setzen, Entfernen, Ordnen, Umbenennen, Anlegen, Duplizieren, Archivieren, Löschen) | eine Reihenfolge Boardzeile → Spalte → Zeile der Basis; Mutante „Zeile der Basis vor Spalte“ ⇒ rot; **kein 1205** in 50 Läufen je Paar; die Boardzeile wird **nie** geschrieben | L1 | Muss | B1323–B1328 | — |
| G10 | Mutanten der Sperre | — | Boardzeile ohne Sperre; Recht nicht unter der Sperre; Spaltenprüfung ohne `BoardId`; Zeile der Basis ohne `WHERE BoardId`; `INSERT` ohne Prüfung auf vorhandene Zeile | je Mutant mindestens eine Zeile aus A11, A12, E1, G1–G3 rot | L1 Mutant | Muss | B1323, B1324 | — |

## H — Spaltenverweis (Register `Spaltenverweise`, Art `Einstellung`)

| # | Variante | Akteur | Aufruf | erwartet | Linie | Muss/Sollte | Bubble | heute |
|---|---|---|---|---|---|---|---|---|
| H1 | Entfernen blockiert | MI | `DELETE /api/boards/entwicklung/spalten/SP` bei gesetzter Basis auf SP (Spalte **leer**, ohne Karten) | 409 `spalte.in-verwendung` (ohne Zusatzfeld), SP bleibt; **nach** Zurücksetzen 204 | L2 | **Muss** (Verweis ins Leere) | B1325 | rot |
| H2 | Spalte mit Karten und Verweis | MI | Entfernen von SP mit Karten **und** Verweis | dasselbe 409 (Wort wie bei Karten, Bestand ADR-0078); nie ein zweites Wort, das den Verweis verrät, wo er nicht sichtbar sein soll | L2 | Sollte | B1325 | — |
| H3 | Wächter | — | Schemawächter: Tabelle mit `…SpalteId` ohne Register-Eintrag ⇒ rot, **mit** Eintrag `dbo.BoardBerichtsbasis` grün; Mutant „Zählanweisung ohne `READCOMMITTEDLOCK`“ ⇒ Wettlauf G2 rot | rot ohne Eintrag, grün mit | L1 | Muss (Rückschrittsschutz) | B1325 | rot (Zeile fehlt) |
| H4 | Verweis auf Spalte eines anderen Boards unmöglich auch auf Datenbankebene | — | direkter `INSERT` in der Testdatenbank mit SF auf „Entwicklung“ | der Fremdschlüssel allein lässt es zu (ADR-0085 „nicht gelöst“): Test beweist, dass **jeder** Schreibweg es verhindert (Zeilen E1, G1); optional `CHECK`/Trigger — nicht gefordert | L1 | Sollte (Härtung) | B1320 | — |
| H5 | Entfernen eines **anderen** Boards, gleiche Id nicht adressierbar | MA | `DELETE /api/boards/betrieb/spalten/SP` | 404 `spalte.nicht-gefunden`; SP bleibt; Basis unverändert | L2 | Muss | B1325 | trägt (Bestand) |

## I — Kopie (Duplizieren)

| # | Variante | Akteur | Aufruf | erwartet | Linie | Muss/Sollte | Bubble | heute |
|---|---|---|---|---|---|---|---|---|
| I1 | Kopie trägt die Einstellung | MI | „Entwicklung“ (Datum 2026-11-01, SP = **mittlere** Spalte) und „Betrieb“ (keine Wahl) duplizieren | Kopie 1: **dasselbe Datum**, `erledigtHeisst.spalteId` = **neue** Spalte „Prüfung“ (≠ SP, ≠ letzte Spalte der Kopie), `gesetzt:true`; Kopie 2: **keine Zeile**, folgt ihrer Abschlussspalte; Originale byte-gleich | L2 + L1 | Muss (Kriterium) | B1328 | rot |
| I2 | Kopie nur ihrer Vorlage | MI | „Geheim“ und „Betrieb“ tragen Basen; `mi` dupliziert „Entwicklung“ | Kopie trägt nur die Werte von „Entwicklung“; **kein** Name, keine Id aus „Geheim“/„Betrieb“; Mutant `INSERT … SELECT` ohne `WHERE BoardId = @Vorlage` ⇒ rot; Mutant „`ErledigtSpalteId` der Vorlage statt über die `Spaltenabbildung`“ ⇒ rot (Kopie liest Name der Vorlage-Spalte) | L1 + L2 | **Muss** (Daten fremder Boards, Verweis über Boards) | B1328 | rot |
| I3 | Wächter | — | Architekturtest `Boardteile` mit Fixture (Vorlage mit **beiden** Werten, `ErledigtSpalteId` auf mittlere Spalte); Mutanten „Eintrag fehlt“, „Schritt vor dem Spaltenschritt“, „kopiert Id der Vorlage“ | rot ohne Eintrag, grün mit; `BleibtBeimLoeschenWeil` benannt | L1 | Muss (DoD ADR-0066) | B1328 | rot |
| I4 | nur ein Wert | MI | Vorlage nur mit Datum; nur mit Spalte; **beide zurückgesetzt** (Zeile mit zwei NULL, falls sie bleibt) | nur Datum ⇒ Kopie nur Datum, **ohne Absturz** bei NULL-Spalte; nur Spalte ⇒ Kopie nur Spalte; zwei NULL ⇒ **keine** Zeile in der Kopie; nie 500 | L1 + L2 | Muss (Absturz, Kriterium) | B1328 | rot |
| I5 | Kopie ändern berührt das Original nicht | MI | in der Kopie zurücksetzen; in der Vorlage SP entfernen versuchen | Original bleibt SP; Entfernen von SP in der Vorlage 409, in der Kopie die Spalte der Kopie ebenso nach Setzen | L2 | Muss (Kriterium) | B1328 | rot |
| I6 | Vorlage nicht sichtbar / archiviert / gelöscht, Key | AB, MI, TK, MK | Duplizieren „Geheim“ (AB), „Altprojekt“, „Weg“; MK `POST …/duplizieren` | wie I0084: 404 = Referenz bzw. 403 `anmeldung.sitzung-erforderlich`; keine Kopie, keine Basis irgendwo | L2 | Muss (Regression) | B1328 | trägt (Bestand) |
| I7 | Atomarität | MI | Fehlerinjektion nach dem Kopierschritt, vor Commit | **keine** Kopie (nicht „Kopie ohne Basis“); keine Zeile mit der neuen `BoardId` | L1 | Muss (falscher Stand) | B1328 | — |
| I8 | Audit der Kopie | MI | Kopie von „Entwicklung“ | `AngelegtVon…`/`GeaendertVonBenutzerId` = Kopierer (nie Benutzer-Id der Vorlage), `GeaendertAm` neu | L1 | Sollte | B1328 | — |

## J — Weckruf, Verlauf, Protokoll

| # | Variante | Akteur | Aufruf | erwartet | Linie | Muss/Sollte | Bubble | heute |
|---|---|---|---|---|---|---|---|---|
| J1 | Weckruf ohne Inhalt | MI | K1, K2, K4 mit Spaltenname „Markenwort-7Q“ und Datum 2026-11-01 | roher SSE-Rahmen `board.berichtsbasis-geaendert`: Felder genau `id, art, board, zeit` (**ohne** Datum, Spalten-Id, Name, `von/nach`); „Markenwort-7Q“, `2026-11-01`, SP-Id kommen im Rohstrom nie vor | L2 | **Muss** (Kriterium) | B1326 | rot |
| J2 | Abweisung und Unverändert weckt nicht | A0, MK, TK, AB, X, MI | jede Abweisung aus A–E; D6 | kein Rahmen in irgendeinem Strom, nichts im Verteiler, **kein Ereignis**, keine Protokollzeile mit Erfolg | L1 + L2 | **Muss** (Kriterium) | B1326 | — |
| J3 | Strom nur für Sichtberechtigte | TK, AB, A0 | offener Strom von „Entwicklung“ (TK) und „Geheim“ (AB); `mi` setzt auf „Geheim“ | Rahmen nur im Strom des geänderten Boards und nur für Berechtigte; AB/TK erfahren nichts über „Geheim“ | L2 | **Muss** | B1326 | trägt nach Code |
| J4 | genau ein Ereignis je wirksame Handlung | MI | K1, K1 erneut, K2, K2 mit SB, K4 | Verlauf: `board.rechnen-ab-gesetzt` mit `{alt,neu}` als Datum bzw. leer; `board.erledigt-heisst-gesetzt` mit `{alt,neu}` als **Spalten-Ids** oder leer, **keine Namen**; je wirksame Änderung **eine** Zeile in derselben Transaktion; Leser des Verlaufs nur Sichtberechtigte des Boards; kein Eintrag im Aufgabenverlauf | L1 + L2 | Muss (Kriterium) | B1326 | rot |
| J5 | Weckruf erst nach Commit | — | Mutant: Weckruf vor Commit; bei Rollback | zuhörende Sicht liest den alten Stand ⇒ rot; bei Rollback **kein** Weckruf | L1 Mutant | Sollte | B1326 | — |
| J6 | Protokoll ohne Wert | MI, TK, SA | Setzen, Zurücksetzen, Abweisungen (400/403/404/413/415), Spaltenname mit Steuerzeichen/Markenwort | Protokollzeile `board.berichtsbasis geaendert boardId=… art=rechnen-ab|erledigt-heisst` bzw. `….abgewiesen grund=…`; **kein** Datum, keine Spalten-Id, kein Name; **keine Einschleusung** einer zweiten Zeile; Positivkontrolle `boardId` steht drin | L1 Protokoll | Muss (Fälschung/Datenschutz) / Sollte (Rest) | B1326 | — |
| J7 | Weckruf trägt keine Lücke | MI | 100 Handlungen, ein Zuhörer | jede Änderung ein Rahmen; der Zuhörer lädt je Rahmen nach | L2 | Sollte | B1326, B1332 | — |

## K — Oberfläche (Reiter „Berichte“ unter „Einrichten“, F0096)

| # | Variante | Akteur | Aufruf | erwartet | Linie | Muss/Sollte | Bubble | heute |
|---|---|---|---|---|---|---|---|---|
| K1 | Zugang nur Administrator | TK, JB, AB, A0 | „Einrichten“ öffnen und die Adresse „Einrichten · Berichte“ **direkt** aufrufen | kein Reiter „Berichte“; direkte Adresse: „kein Recht“ mit Weg zurück zum Board (Server entscheidet, A7); AB auf „Geheim“ ⇒ „gibt es nicht“ ohne Hinweis; Daten nie vorab geladen (kein `GET` der Basis ohne Recht für diese Seite) | L4 + L2 | Muss | B1329 | rot |
| K2 | Spaltenname und Datum als Text | MI | Spalte `<b>x</b>`, `"><img src=x onerror=alert(1)>` (soweit Namensregel), Datum im Feld, Fehlermeldung des Servers | alle Werte nur über `textContent`/Attribute von Hand gesetzt, nie `innerHTML`; `<option>`: Anzeige `textContent`, Wert nur die Id | L4 | **Muss** (gespeichertes XSS durch Fremdtext, X00013) | B1329, B1331 | rot |
| K3 | Anzeige = Antwort des Servers | MI | verzögert antwortender Fake: Speichern, Zweitklick, Enter doppelt; Antwort 400/403/404/409/500 | während die Antwort aussteht ändert sich die Anzeige nicht; zweites Speichern sendet nichts (genau **ein** `PUT` je Klick); Stand nach **jeder** Antwort vom Server; Fehler in Worten am Feld, **Eingabe bleibt** | L4 | Muss (Kriterium; Doppelsendung) | B1330, B1331 | rot |
| K4 | Datum beide Seiten | MI | 01.01.2000 und 31.12.2100 (speichern), 31.12.1999, 01.01.2101, 30.02.2026, `1.1.26`, leer | Browser lehnt wie Server (D1–D3); Meldung in Worten beim Datum; gesendet wird `yyyy-MM-dd` **ohne Zeitzonen-Umweg** (kein `new Date("yyyy-MM-dd")`, kein `toISOString`) | L4 | Muss (falscher Stand durch Zone) | B1330 | rot |
| K5 | Zukunftshinweis | MI | Uhr 2026-12-12; 13.12.2026 und 12.12.2026 | Hinweis „Berichte beginnen erst an diesem Tag“ nur bei Zukunft; Speichern **nicht** gesperrt | L4 | Sollte (Kriterium) | B1330 | rot |
| K6 | Spalte verschwindet unter der Seite | MI, RA | `ra` entfernt SP, nachdem `mi` sie wählte; `mi` speichert | 404-Meldung „gibt es nicht mehr“ in Worten; SP nicht mehr angeboten; Eingabe bleibt; kein Absturz | L4 + L2 | Muss (Kriterium) / Sollte (Wortlaut) | B1331, B1332 | rot |
| K7 | 50 Spalten, Auswahl | MI | Board mit 50 Spalten | alle 50 in Reihenfolge, zuerst „Abschlussspalte folgen“ (`null`); jede Wahl sendet genau ihre Id; „Abschlussspalte folgen“ sendet `null` (nicht `0`, nicht `""`) | L4 | Muss (falsche Wahl = falscher Stand) | B1331 | rot |
| K8 | Nachladen bei Weckruf | RA | offene Seite von `ra`; `mi` setzt/benennt um | neuer Stand ohne Neuladen; **ungespeicherte Eingabe von `ra` wird nicht überschrieben** (Sollte); Recht entzogen ⇒ Nachladen 404/403, Seite zeigt „kein Recht“ | L4 + L2 | Sollte (Datenverlust nur an ungespeicherter Eingabe) | B1332 | rot |
| K9 | Kein Zwischenspeicher der Wahl | MI | Reiter öffnen, anderes Konto anmelden im selben Browser | keine Basis in `localStorage`/`sessionStorage`/Cache; `Cache-Control` der Seitendaten wie F4 | L4 | Sollte | B1329 | — |

## L — Schema, Verfügbarkeit, Wachstum

| # | Variante | Akteur | Aufruf | erwartet | Linie | Muss/Sollte | Bubble | heute |
|---|---|---|---|---|---|---|---|---|
| L1 | Schemariegel | — | (a) `INSERT` mit nicht vorhandener `BoardId`; (b) `ErledigtSpalteId` auf nicht vorhandene Spalte; (c) `RechnenAb` 1999-12-31 / 2101-01-01; (d) Zeile doppelt für ein Board (PK); (e) Board weich gelöscht lässt Zeilen stehen | (a)–(d) von der Datenbank abgewiesen (547/2627/`CHECK`), nie Kaskade, nie stilles Abschneiden; (e) kein Verlust, Zeile unwirksam und nie lesbar (F6) | L1 | Muss (Absturz/falscher Stand) / Sollte | B1320 | — |
| L2 | Benutzer-Audit | SA | Benutzer, der die Basis gesetzt hat, stilllegen | definierter Ausgang (kein 547 als 500); Basis bleibt lesbar | L1 | Sollte | B1320 | — |
| L3 | Wachstum | MI | 1000 × `PUT` im Wechsel A/B | **eine** Zeile je Board; **eine** Ereigniszeile je wirksame Änderung (nie je Wiederholung); Ratenbegrenzung (I0047) gleich wie bei `PUT …/titel` | L2 | Sollte (gleiche Klasse wie jede Einstellung mit Konto) | B1323, B1326 | — |
| L4 | Weg ohne Konto öffnet nichts | A0 | A1, F3 | 401 sofort, kein Körper gelesen, kein Datenbankzugriff vor der Anmeldung | L2 | Muss (Verfügbarkeit ohne Konto) | B1327 | trägt |
| L5 | Migration | — | auf Instanz mit Bestand, doppelt gestartet; nächste freie Nummer über **alle Zweige** | `CREATE TABLE` mit `CHECK`s und Fremdschlüsseln, **kein Rückfüllen**, wiederholbar; Nummer kollidiert nicht mit `karte/77`, `78`, `79` | L1 | Sollte (Betriebsfehler beim Merge) | B1320 | — |
| L6 | Lesen wächst nicht mit Spalten | TK | 1000 × `GET`; Board mit 50 Spalten | Zahl der Anweisungen konstant (1); kein Lesen anderer Boards | L1 | Sollte | B1322 | — |

## Nicht abgedeckt (bewusst)

- **Zeitmessung als Orakel** (404 Spalte fremd gegen unbekannt): nur als Hinweis mit Zufallsfolge, vielen Wiederholungen und Kontrollpaar (E8); unter Last nicht wertbar. Die Abfrage unterscheidet sich nicht in der Zahl der Anweisungen, die Probe ist die Zählprobe.
- **L3**: kein Proxy im Projekt.
- **Berichtsbasis mit API-Key ändern**: ausgeschlossen (PO #80, I0046), geprüft in A2/A4; **Lesen** mit Key ist erlaubt (K3).
- **Rechnung der Berichte** (Burndown, Durchsatz, Fever; I0141, I0146, I0148) und **„Erledigt heißt“ für CFD, Durchlaufzeit, „Wie lange noch“**: eigene Karten/Matrizen; hier nur: **eine** Lesestelle, kein Bericht speichert Datum oder Spalte (Prüfpunkt I0146).
- **Tageszone der Berichte**: I0141; die Basis speichert einen Kalendertag ohne Zone (D1, K4).
- **Barrierefreiheit im Einzelnen, Texte, Wortlaut der Hinweise**: Gestalter/Review, Sollte.
- **Eigene Zielspalte für das Fever-Chart**: nicht Umfang (PO #80 (2)); A00139 beweist das Fehlen (keine zweite Spaltenverweis-Zeile).
- **Datenschutz nach Boardlöschung** (Zeilen bleiben unwirksam): Löschkonzept (ADR-0071), hier nur „unwirksam und nicht lesbar“ (F6, L1).

## Entscheidungen offen (Empfehlung gilt bis zur Antwort; echte Produktfragen an den product-owner: keine)

| # | Frage | Empfehlung | Begründung |
|---|---|---|---|
| E1 | Wohin gehört die Prüfung von Körper und Werten gegenüber der **Sperre der Boardzeile**? ADR-0085 Entscheidung 5 stellt 415/413/400 vor die Spalte (404), „Sperrfolge Boardzeile → Spalte → Zeile“ nennt die Sperre im Zugang. | **Form, Körper und Werte vor der Sperre** (nach einem ersten Lesen von Sicht und Recht ohne Sperre); danach Sperre, Recht, Boardzustand, Spalte (mit `BoardId`, aktiv) und Zeile **unter** der Sperre; **kein Lesen eines Körpers unter einer Sperre** (C8). | Ein tröpfelnder Administrator hielte sonst die Boardzeile, auf der alle Kartenschreiber warten (Muss: „Programm nicht mehr bedienbar“). Gleiche Entscheidung wie I0078/I0079 E1; ADR-0085 sagt es nicht ausdrücklich. |
| E2 | Spalte eines **unsichtbaren** Boards | MA, TK | MA (Administrator nur von „Betrieb“): `PUT /api/boards/betrieb/erledigt-heisst` mit SG (Spalte von „Geheim“, existiert, MA darf sie nicht sehen), mit S0; TK (Administrator von „Entwicklung“ gedacht): SG; Gegenprobe SA mit SG auf „Entwicklung“ | alle 404 = Referenz 404 Spalte; **gleiche Bytes** für SG (existiert, fremd, unsichtbar) wie für S0 (existiert nirgends) | L2 | **Muss** (Existenzorakel über Spalten-Ids) | B1324 | rot |
| E3 | Form der Spalten-Id und Reihenfolge `400` gegen `404`: ist `0`/`-1`/`2147483648` 400 oder 404? | **400 `berichtsbasis.spalte-ungueltig`** für alles außerhalb „ganze JSON-Zahl 1…2147483647“, **vor** jeder Abfrage; **404** nur für Formgültiges, das auf diesem Board nicht aktiv existiert (auch `2147483647`). | Die Form hängt nur vom Text ab, verrät nichts über Boards; die Unterscheidung 400/404 ist dadurch kein Orakel. Entspricht dem Kriterium (`0`, `1.0`, `"7"`, `true` ⇒ 400). |
| E4 | JSON-Typ falsch (`20261101`, `["…"]`, `true` bei `datum`) oder Feld fehlt: `anfrage.ungueltig` oder `berichtsbasis.*-ungueltig`? | **Form des Körpers** (fehlendes/zweites/doppeltes/unbekanntes Feld, falscher JSON-Typ) ⇒ `anfrage.ungueltig`; **richtiger Typ, unzulässiger Wert** ⇒ `berichtsbasis.*-ungueltig`. **Ausnahme laut Kriterium**: `spalteId` mit `0`, `1.0`, `"7"`, `true` ⇒ `berichtsbasis.spalte-ungueltig`. | Gleichlauf mit I0079 E5; die Ausnahme ist die Wortlaut-Vorgabe von R00130. Reiter zeigt nur die zweite Art am Feld. |
| E5 | `null` auf einem Board **ohne** Zeile, und beide Werte zurückgesetzt: Zeile anlegen/behalten? | **Kein Anlegen** durch `null` auf einem Board ohne Zeile (200, kein Ereignis); nach dem Zurücksetzen **beider** Werte darf die Zeile mit zwei NULL **bleiben** oder gelöscht werden — beobachtbar gleich (Lesen, Kopie ohne Zeile, kein Ereignis zu viel). | Ein Zustand „Zeile ohne Wert“ darf nirgends sichtbar sein (I4, K4); Löschen würde eine zweite Schreibart einführen. |
| E6 | Darf der Rumpf von 404 `spalte.nicht-gefunden` die gesendete Id nennen? | **Nein**, ein fester Text ohne Id, ohne Boardname, ohne Zusatzfeld. | Das Kriterium verlangt byte-gleich für drei **verschiedene** Ids. |
| E7 | Setzen von „Erledigt heißt“ **auf die aktuelle Abschlussspalte** (SE, `gesetzt:false` ⇒ `true`): wirksame Änderung? | **Ja**: Zeile geschrieben, ein Ereignis (`alt` leer, `neu` SE), Weckruf; die Spalte folgt dann **nicht** mehr der Reihenfolge (Szenario „Gesetzte Spalte folgt nicht der Reihenfolge“) und ist nicht entfernbar. | Bedeutung ändert sich (fest statt folgend); „unverändert“ gilt nur für gleiches **Gesetzt**-Ergebnis. |
| E8 | Superadmin setzt auf „Entwicklung“ eine Spalte eines **dritten Boards** (SG)? | **404 `spalte.nicht-gefunden`** wie für jeden (Suche immer mit `BoardId` des Pfads, kein Superadmin-Zweig dort). | Superadmin darf das **Board**, nicht Boardgrenzen der Spalte aufheben; ein Zweig für ihn wäre ein Verweis über Boards. |
| E9 | Verlauf trägt Datum und Spalten-Ids (`{alt,neu}`) — wer liest ihn? | **Nur Sichtberechtigte des Boards** (Bestand); Spalten-Namen stehen nie im Verlauf. | Kein neues Leserkonzept; Namen sind änderbarer Fremdtext. |
| E10 | Wettlauf der beiden Wege auf einem Board **ohne Zeile**: wer legt sie an? | **Beide unter der Boardsperre** (nacheinander); `INSERT` nur wenn die Zeile fehlt, `UPDATE` setzt **nur die eigene Spalte**; nie `MERGE` ohne Sperre, nie „zuerst lesen, dann `INSERT`“ außerhalb der Sperre. | Verhindert 2627/500 und das Überschreiben des anderen Wertes mit NULL (G3). |

## Mutanten, die rot werden müssen (Zusammenfassung für den Bau)

- `.AuchMitKey()` an einem Schreibweg ⇒ A2/A4 · Lese-Weg ohne Key ⇒ A4/F1 · Zugangsprüfung im Interactor entfernt ⇒ A2 (Interactor-Ebene, Sollte) · Superadmin-Zweig fehlt ⇒ A8/K5
- Recht vor Board-Existenz ⇒ A5 · Archiv-/Löschzweig fehlt ⇒ A6/F3 · Körper vor Recht gelesen ⇒ A7/E7 · **Körper unter Sperre** ⇒ C8 · Recht oder Boardzustand außerhalb der Sperre ⇒ A11/A12
- Spaltensuche **ohne `BoardId`** ⇒ E1/E2/E4/E11 · Spaltensuche ohne `EntferntAm IS NULL` ⇒ E3 · Form erst nach Abfrage ⇒ E6 · zweites Fehlerwort für fremd/entfernt ⇒ E1–E3 · Rumpf echot die Id ⇒ E1–E3 · Superadmin-Sonderzweig in der Spaltensuche ⇒ A8/E8
- `int.Parse`/`TryGetInt32` mit Fließkomma/Exponent/Text ⇒ E6 · `\d`/`DateTime.Parse`/Kultur für das Datum ⇒ D3 · `""` oder `{}` setzt zurück ⇒ C3/D4 · zweites Feld wirkt ⇒ C4 · `DELETE` setzt zurück ⇒ B3 · `{param}` am neuen Weg ⇒ B2
- Setzen ohne Boardsperre ⇒ G1 · Entfernen zählt vor der Sperre ⇒ G2 · Register-Eintrag fehlt ⇒ H3/H1 · `INSERT` ohne Prüfung auf Zeile / `UPDATE` setzt beide Spalten ⇒ G3 · Zeile der Basis vor Spalte ⇒ G9
- Kopie ohne `Boardteile`-Eintrag ⇒ I3 · `INSERT … SELECT` ohne `WHERE BoardId` ⇒ I2 · `ErledigtSpalteId` der Vorlage ⇒ I1/I2 · Kopie bei NULL-Spalte stürzt ab ⇒ I4 · Kopie ohne Transaktion ⇒ I7
- Weckruf mit Datum/Spalte ⇒ J1 · Weckruf bei Abweisung/Unverändert ⇒ J2 · Weckruf vor Commit ⇒ J5 · Datum oder Id im Protokoll ⇒ J6 · Boardlesen trägt die Basis ⇒ F5 · Lese-Weg gibt Audit-Spalten aus ⇒ F1
- Name per `innerHTML` ⇒ K2 · `new Date("yyyy-MM-dd")`/`toISOString` in der Oberfläche ⇒ K4 · optimistische Anzeige ⇒ K3 · Zweitklick sendet zweimal ⇒ K3 · „Abschlussspalte folgen“ sendet `0` statt `null` ⇒ K7
