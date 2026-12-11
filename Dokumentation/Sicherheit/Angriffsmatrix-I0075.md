# Angriffsmatrix I0075 — Spalten einrichten (`POST /api/boards/{slug}/spalten`, `PUT …/spalten/{id}/name`, `PUT …/spalten/{id}/stelle`, `DELETE …/spalten/{id}`)

**Karte**: #75 · **Anforderung**: [R00117](../../Anforderungen/R00117-spalten-einrichten.md) (US-1–US-4, Kriterien F0078–F0081) · **Grundlage**: ADR-0078, A00127, A00128, ADR-0064 (Zugangsgrenzen), ADR-0065 (Muster Umbenennen), ADR-0073 (Fehlerform), X00004 (Zusatzfelder), X00013 (fremder Text), Angriffsmatrix I0086 (Muster)
**Stand**: `karte/75` @ `be7da5b5` (vor dem Bau) · **Verfasst**: security-reviewer, Lauf 75-security-reviewer-1, 2026-12-11
**Zweck**: Abnahme für den Bau von F0078–F0081 (B1189–B1212). Jede Zeile ist ein Test, den der entwickler zuerst baut (Ebene in Klammern ist Vorschlag). **Muss** = Sicherheitsverletzung oder Nutzerschaden über Oberfläche/API im normalen Betrieb oder wörtlich verletztes Kriterium; **Sollte** hält nichts auf.

## Schutzziel

1. **Nur wer darf, richtet ein**: Administrator des Boards oder Superadmin, **nur mit Sitzung**, nur aus der eigenen Herkunft; jede Abweisung lässt **alle** Tabellen zeilengleich (kein Ereignis, kein Weckruf).
2. **Kein Orakel über Spalten fremder Boards**: Spalten-Ids sind fortlaufend (`IDENTITY`); eine Id eines anderen Boards, eine entfernte und eine nie vergebene Id antworten byte-gleich 404. Ein Bearbeiter erfährt über 403 nichts über die Spalte (auch nicht `karten`).
3. **Keine Karte verliert ihren Ort**: unter Gleichzeitigkeit liegt nie ein `Platz` in einer entfernten Spalte.
4. **Pfad ist die einzige Adresse**: Board und Spalte kommen nur aus dem Pfad, nie aus dem Körper.
5. **Name ist Fremdtext**: Einzeiler, nur als Text dargestellt, nie im Strom, nie im Protokoll.
6. **Eingegrenzt**: Körper ≤ 2 KiB vor dem Puffern, ≤ 50 aktive Spalten, Kosten je Handlung unabhängig von der Spaltenzahl.

## Akteure, Daten, Linien

Personen und Daten wie R00117: Board `entwicklung` „Entwicklung“ (A) mit „Zu erledigen“, „Prüfung“ (2 Karten, 2 Spaltenwechsel), „Erledigt“; zusätzlich Board `bau` „Bau“ (B) mit eigener Spalte `S_B` und Board `archiv` (archiviert) mit Spalte `S_AR`.

| Kürzel | Wer |
|---|---|
| A0 | ohne Ausweis |
| MI | `mi`, Administratorin von A **und** von B, Sitzung (Kontrolle) |
| MK | Key von `mi`, mit und ohne Cookie daneben |
| MA | Administrator nur von A (für die Querzeilen „Spalte von B über A“) |
| TK | `tk`, bearbeiten auf A |
| JB | `jb`, eingeladen auf A |
| AB | `ab`, kein Recht auf A |
| SA / SAK | Superadmin ohne eigenes Recht auf A (Sitzung) bzw. sein Key |
| X | fremde Seite im Browser von `mi` (Cookie vorhanden) |

**L1** Interactor/Repository gegen SQL Server mit Uhr, aufzeichnendem Verteiler und Haken zwischen Schritten. **L2** echtes Programm über den API-Treiber (rohe Köpfe, roher SSE-Leser). **L3** Proxy/Webserver: nicht abgedeckt (keiner im Projekt).
**Referenz 404** = Antwort desselben Weges und Akteurs mit Spalten-Id `2147483647` (nie vergeben) bzw. Slug `gibt-es-nicht`: Status, `Content-Type`, Rumpf und alle Köpfe außer `Date` byte-gleich.
**Zeilen gleich** (bei jeder Abweisung mitprüfen): Zahl der Zeilen **aller** Tabellen (Zählung über `sys.tables`, nicht über eine Liste), Zeilen von `dbo.Spalte` des Boards inkl. `GeaendertAm`/`GeaendertVonBenutzerId`, kein Weckruf im aufzeichnenden Verteiler.

## Spalte „heute“

Die vier Wege fehlen; „heute“ ist für jede Zeile mit Wirkung trivial rot und nicht geprobt (Auftrag: kein großer Build). Bestand, der heute schon trägt, ist mit **trägt** markiert und bleibt als Regression — nach Code: `Anmeldepflicht.cs` (Key auf Weg ohne `.AuchMitKey()` ⇒ 403 `anmeldung.sitzung-erforderlich` **in der Middleware, vor Pfad und Board**), `Herkunftspruefung.cs` (schreibende Methode mit fremdem `Origin`/`Sec-Fetch-Site: cross-site` ⇒ 403 `herkunft.unzulaessig`), `Jsonanfrage.LiesBegrenztAsync` (Grenze über `IHttpMaxRequestBodySizeFeature`, Content-Length und chunked, Mindestrate ⇒ 408), `Einzeiler.Pruefe`/`Zeichenklasse.IstVerboten` (Steuer-, Format- inkl. Richtungszeichen, Zeilentrenner verboten; NFC; Codepunkte), `Boardtitelendpunkt.cs` (Muster Recht vor Körper, `Connection: close` bei Abweisung).
**Geprobt** (SQL Server, `mssql-lokal`, Wegwerf-Datenbank): die Sperrfolge des Entfernens aus ADR-0078 Entscheidung 5 gegen den Anlageort (`PlatzRepository.LiesGewaehlteSpalte`) — siehe D1/D2, **heute rot nach ADR-Plan**.

## Kontrollpaar (zuerst grün — beweist, dass die Abweisungen messen)

| # | Variante | Akteur | Aufruf | danach | Linie | heute |
|---|---|---|---|---|---|---|
| K1 | berechtigtes Umbenennen | MI | `PUT /api/boards/entwicklung/spalten/{Prüfung}/name` `{"name":"Review"}`, Cookie, eigener `Origin` | 200 `{id, name:"Review"}`, Id gleich, 1 `spalte.umbenannt`, 1 Weckruf | L2 | rot (Weg fehlt) |
| K2 | Superadmin ohne Recht | SA | wie K1 | 200 mit Wirkung | L2 | rot |
| K3 | Anlegen, Ordnen, Entfernen leer | MI | `POST …/spalten {"name":"Blockiert"}` → 201; `PUT …/stelle {"index":0}` → 200; `DELETE` → 204 | je ein Ereignis, je ein Weckruf | L2 | rot |
| K4 | Referenz 404 aufnehmen | je Akteur | jeder Weg mit Id `2147483647` und mit Slug `gibt-es-nicht` | Referenz je Weg und Akteur gespeichert | L2 | — |

## A — Zugang: Ausweis, Herkunft, Recht (Reihenfolge 401 → 403 Sitzung → 400 Pfad → 404 Board → 403 Recht)

Jede Zeile gilt für **alle vier** Wege; nach jeder Abweisung „Zeilen gleich“.

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| A1 | ohne Ausweis | A0 | kein Cookie/`Authorization`; abgelaufenes, abgemeldetes, erfundenes Cookie | 401 `anmeldung.erforderlich`, byte-gleich über alle Varianten, auch für Slug `gibt-es-nicht` und Id `abc` (keine Auskunft vor dem Ausweis) | L2 | Muss | trägt (Middleware) |
| A2 | Key statt Sitzung | MK, SAK | Key von `mi` (Administratorin!); Key **plus** gültiges Cookie; Key des Superadmins | 403 `anmeldung.sitzung-erforderlich` — auch für unbekannten Slug, archiviertes Board, Id `abc` (Sitzung vor Pfad und Existenz) | L2 | Muss (Agent zerlegt Board) | trägt, sobald der Weg **ohne** `.AuchMitKey()` gebildet ist |
| A3 | Key bis in den Interactor | MK | `SpalteAnlegen/…Umbenennen/…Ordnen/…Entfernen` direkt mit `Zugangsart.Key` | Abweisung `SitzungErforderlich`, keine Abfrage auf `dbo.Board` (Tiefenverteidigung wie `Boardarchivierung`) | L1 | Sollte | — |
| A4 | Abtastung der Zugangsgrenze | — | Abtastung A00063 über die API-Beschreibung | alle vier Wege `zugangsgrenze=sitzung`; Mutant `.AuchMitKey()` an einem Weg ⇒ rot | L2 | Muss (Kriterium) | — |
| A5 | kein Sichtrecht = unbekannt | AB | Board A aktiv | 404 `board.nicht-gefunden` = Referenz 404 (Slug), unabhängig von Id, Körper, Inhaltstyp | L2 | Muss (Existenzorakel) | rot |
| A6 | archiviertes oder gelöschtes Board | MI, TK, SA | `archiv` mit `S_AR`; gelöschtes Board mit seiner früheren Spalten-Id | 404 = Referenz 404 (Slug) für **jeden**, auch die Administratorin (ADR-0078 E8); nie 403, nie 409 | L2 | Muss | rot |
| A7 | sichtbar, kein Administrator | TK, JB | jeder Weg mit gültiger **und** mit fremder Id, gültigem **und** übergroßem/kaputtem Körper | 403 `recht.fehlt` byte-gleich über alle Varianten (Recht vor Körper und Spalte); **kein** Zusatzfeld `karten`, kein Hinweis auf Name/Existenz der Spalte | L2 | Muss | rot |
| A8 | Superadmin | SA | jeder Weg, ohne Zeile in `BoardRecht` | wie MI (K2) | L2 | Muss (Kriterium) | rot |
| A9 | fremde Herkunft (CSRF) | X | Cookie von `mi` und `Origin: https://boese.example`; `Origin: null`; unlesbarer `Origin`; ohne `Origin` mit `Sec-Fetch-Site: cross-site` bzw. `same-site` | 403 `herkunft.unzulaessig`, Zeilen gleich; Gegenprobe ohne `Origin` und ohne `Sec-Fetch-Site` wirkt | L2 | Muss | trägt (Middleware je schreibender Methode) — Zeile als Regression je Weg |
| A10 | Methode überschreiben | X, TK | `POST …/spalten/{id}` mit `X-HTTP-Method-Override: DELETE`, `?_method=DELETE`; `GET`/`HEAD` auf `…/name`, `…/stelle` | nie Wirkung (405/404) | L2 | Sollte | trägt (kein Override im Projekt) |
| A11 | Recht entzogen im Fenster | TK→MI | Haken nach der Anmeldepflicht, vor der Sperre: `mi` wird herabgestuft bzw. entzogen | 403 bzw. 404, keine Wirkung (Recht wird **unter** der Sperre der Boardzeile gelesen) | L1 Haken | Muss | — |
| A12 | Passwortpflicht | MI mit `MussPasswortAendern` | jeder Weg | 403 der Passwortpflicht, Zeilen gleich | L2 | Sollte | trägt (Middleware) |

## B — Objekt: Spalte gehört zum Board im Pfad

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| B1 | Spalte eines anderen Boards, beide verwaltet | MI | `PUT /api/boards/entwicklung/spalten/{S_B}/name`, `…/stelle`, `DELETE …/spalten/{S_B}` | 404 `spalte.nicht-gefunden` = Referenz 404 (Id); `S_B` und Board B unverändert, **kein** Ereignis an A oder B (sonst Schreiben unter der Sperre des falschen Boards) | L2 | Muss | rot |
| B2 | Spalte eines fremden Boards | MA | wie B1 | 404 = Referenz 404 (Id) byte-gleich; Zeilen gleich | L2 | Muss (Orakel über fortlaufende Ids, Kriterium) | rot |
| B3 | entfernte Spalte | MI | Umbenennen, Ordnen, Entfernen einer entfernten Spalte von A | 404 = Referenz 404 (Id); `Name`/`Position` der entfernten Zeile unverändert (die Historie nennt weiter den alten Namen) | L2 | Muss (Kriterium; Umschreiben der Historie) | rot |
| B4 | Id im Körper | MI | `PUT …/spalten/{eigene}/name {"name":"X","id":{S_B},"spalteId":{S_B},"boardId":{B}}`; `POST …/spalten {"name":"X","boardId":{B},"position":1,"entferntAm":"2020-01-01","id":7}` | nur Pfad wirkt: Spalte im Pfad bzw. neue Spalte auf A, Position nach Regel, `EntferntAm` NULL, Id vom Server; B unverändert | L2 | Muss (Massenzuweisung) | rot |
| B5 | Pfadform der Id | MI, AB | `abc`, `0`, `-1`, `+1`, `01`, `1.0`, `1e3`, ` 1`, `%31`, `２` (Vollbreite), `2147483648`, leer (`…/spalten//name`) | 400 `spalte.ungueltig` vor jeder Abfrage (auch für AB, kein Board-404 davor) **oder** — für `01`, `%31` — dieselbe Antwort wie der Leseweg `…/spalten/{id}/karten` für dieselbe Form; nie 500, nie eine andere Spalte | L2 | Muss für „nie andere Spalte/nie 500“, Sollte für Gleichlauf mit dem Leseweg | — |
| B6 | Pfadvarianten des Slugs | MI, TK | `/api/boards/ENTWICKLUNG/…`, Schrägstrich am Ende, `//api/…`, `%65ntwicklung` | dasselbe Board mit derselben Rechteprüfung oder 404 = Referenz; Antwort je Variante gleich der von `PUT …/titel` | L2 | Sollte | — |

## C — Körper, Name, Index

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| C1 | Grenze 2 KiB | MI | Körper 2048 Byte (gültig, mit Leerraum aufgefüllt) → wirkt; 2049 Byte per `Content-Length` und per `chunked` | 2048: 200/201; 2049: 413 `anfrage.zu-gross`, Zeilen gleich (Grenze als Spanne, Mutanten „zu groß“, „zu klein“, „ignoriert“) | L2 roh | Muss (Kriterium) | trägt (Mechanismus `LiesBegrenztAsync`) |
| C2 | Grenzwert beider Seiten | MI | Name aus 100 Codepunkten außerhalb der BMP, als `😀`-Paare escapt (≈ 1,2 KiB) | 201, gespeichert 100 Codepunkte in `NVARCHAR(200)` | L2 | Muss (größter zulässiger Name passt durch die Körpergrenze) | — |
| C3 | Content-Length gelogen / langsam | A0, TK, MI | `Content-Length: 10000000` ohne Körper; 1 Byte/s tröpfelnd | A0/TK: 401/403 sofort ohne Lesen, `Connection: close`; MI: 413 sofort (CL > Grenze) bzw. 408 nach Mindestrate; kein Puffer > 2049 Byte angelegt | L2 roh | Sollte (Verfügbarkeit, Muster Boardtitel) | trägt nach Code |
| C4 | Inhaltstyp | MI | kein `Content-Type`, `text/plain`, `application/x-www-form-urlencoded`, `multipart/form-data` mit gültigem JSON | 415 `anfrage.kein-json`, Zeilen gleich (schließt auch formularbasiertes CSRF ohne Preflight) | L2 | Muss (Kriterium) | — |
| C5 | Form | MI | kein JSON, Array, `{"name":5}`, `{"name":null}`, `{"name":["a"]}`, `{}` | 400 (`anfrage.ungueltig` bzw. `spalte.name-*`), Zeilen gleich | L2 | Muss | — |
| C6 | Feld doppelt | MI | `{"name":"A","name":"B"}`, `{"index":0,"index":5}` | 400 `anfrage.ungueltig` **oder** fest „erster/letzter gewinnt“ — gleich wie `PUT …/titel`; im Test festgehalten | L2 | Sollte (siehe Entscheidung E3) | — |
| C7 | Namensregel | MI | leer, nur Leerzeichen, `" "`, 101 Codepunkte, Zeilenumbruch, ` `, `‮` (RLO), `⁦`, `\u0000`, einzelnes Surrogat `\uD800`, `﻿` am Rand, `" Review "` | 400 `spalte.name-leer`/`-zu-lang`/`-ungueltig` bzw. gespeichert `"Review"`; Richtungs- und Formatzeichen nie gespeichert | L1 Unit + je Grund L2 | Muss (Fremdtext, Kriterium) | trägt (`Einzeiler`) |
| C8 | Eindeutigkeit: Vergleich gleich auf beiden Seiten | MI | aktiv „Prüfung“, dann „prüfung“ → 409; „Prufung“ → 201; „Prüfung“ (NFD) → 409; `ß`/`SS` → beide erlaubt | Vergleich NFC + `OrdinalIgnoreCase` in C# in der Sperre, **nicht** über die Kollation der Datenbank (sonst ü = u bei akzentunempfindlicher Kollation) | L1 gegen SQL Server | Sollte | — |
| C9 | Index-Form | MI | fehlt (bei `…/stelle`), `-1`, `1.5`, `1.0`, `"1"`, `null`, `true`, `1e2`, `2147483648`, `9e999` | 400 `spalte.index-ungueltig`, Zeilen gleich (siehe Entscheidung E2 für `1.0` und `null` beim Anlegen) | L2 | Muss (Kriterium für −1, 1,5, „1“, fehlt), Sollte für den Rest | — |
| C10 | großer Index | MI | `2147483647` bei `…/stelle` und `POST` | 200/201 „ans Ende“, kein Überlauf (kein `index + 1` in `int`), kein 500 | L1 Unit + L2 | Sollte | — |

## D — Gleichzeitigkeit (je Reihenfolge über Haken, je 50 Wiederholungen, nie `sleep`)

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| D1 | **Entfernen ∥ Karte anlegen, Anlegen liest zuerst** | MI, TK | Haken im Anlegen nach `LiesAnlageortAsync` (Spalte `HOLDLOCK` gelesen), vor `PlatziereObenAsync`; Entfernen läuft bis zur Zählung, dann Haken frei | Entfernen 409 `spalte.nicht-leer` (`karten: 1`), Karte liegt in der aktiven Spalte; **0 Plätze in entfernten Spalten** | L1 Haken | **Muss** (Kriterium US-3; Karte verliert ihren Ort) | **rot nach ADR-Plan, geprobt**: mit Spaltenzeile `UPDLOCK, HOLDLOCK` zählt das Entfernen 0 ohne zu warten (U verträgt S), wartet erst beim `UPDATE` und setzt nach dem Commit des Anlegens `EntferntAm` ⇒ 1 Platz in entfernter Spalte. Mit `XLOCK, HOLDLOCK` wartet das Entfernen schon an der Spaltenzeile, zählt 1 ⇒ 409, 0 Plätze |
| D2 | **Entfernen ∥ Karte anlegen, Haken nach der Zählung** | MI, TK | Haken im Entfernen nach der Zählung (Kriterium R00117); Anlegen läuft durch | Anlegen 400 `spalte.ungueltig` (liest nach dem Commit `EntferntAm IS NOT NULL`), 0 Plätze in entfernten Spalten | L1 Haken | **Muss** | **rot nach ADR-Plan, geprobt**: mit `UPDLOCK` liest das Anlegen die Spalte ungehindert (S verträgt U), fügt den Platz ein und committet ⇒ 1 Platz in entfernter Spalte; mit `XLOCK` wartet das Anlegen und bekommt 400 |
| D3 | Entfernen ∥ Ausgliedern, „als neue Aufgabe“ | MI, TK | wie D1/D2 über die übrigen Wege, die `LiesAnlageortAsync` nutzen | wie D1/D2 | L1 Haken | Muss | rot nach ADR-Plan (gleicher Anlageort) |
| D4 | Entfernen ∥ Karte bewegen | MI, TK | beide Reihenfolgen | genau eine Handlung abgewiesen (409 bzw. 400), 0 Plätze in entfernten Spalten | L1 Haken | Muss (Kriterium) | trägt nach Code (beide nehmen `UPDLOCK` auf der Boardzeile — serialisiert) |
| D5 | Architekturwächter | — | Architekturtest „jede Anweisung, die `dbo.Platz` einfügt oder `SpalteId` ändert, liest vorher `dbo.Spalte` mit `HOLDLOCK`“ **und** „Entfernen sperrt die Spaltenzeile exklusiv vor der Zählung“ | Mutanten: `XLOCK` → `UPDLOCK` im Entfernen ⇒ D1/D2 rot; `HOLDLOCK` am Anlageort entfernt ⇒ D2 rot | L1 Mutant | Muss | — |
| D6 | Anlegen ∥ Anlegen, gleicher Name | MI, SA | „QA“ zweimal; auch „QA“/„qa“ | genau ein 201, ein 409 `spalte.name-vergeben`, eine „QA“ | L1 Haken | Muss (Kriterium) | — |
| D7 | Umbenennen ∥ Umbenennen / Anlegen auf denselben Namen | MI, SA | „X“→„QA“ und „Y“→„QA“; „X“→„QA“ ∥ Anlegen „QA“ | genau eines gelingt, das andere 409 | L1 Haken | Sollte (gleiche Klasse wie D6) | — |
| D8 | Anlegen bei 49 ∥ Anlegen | MI, SA | zwei Anlegen bei 49 aktiven | genau ein 201, ein 409 `spalte.zu-viele`; nie 51 | L1 Haken | Sollte (Lastgrenze) | — |
| D9 | Ordnen ∥ Ordnen / Anlegen mit Index / Entfernen | MI, SA | beide Reihenfolgen | Positionen danach dicht 1…n, kein 2601/500, je Handlung ein Ereignis mit vollständiger Folge | L1 Haken | Sollte | — |
| D10 | zweites `DELETE` | MI | K3, dann noch einmal | 404 = Referenz 404 (Id), kein zweites Ereignis, kein Weckruf, `GeaendertAm` unverändert | L2 | Muss (Kriterium) | — |

## E — Ströme, Ereignisse, Protokoll

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| E1 | Weckruf ohne Namen | MI | Umbenennen in „Markenwort-7Q“, Anlegen „Markenwort-8R“, Ordnen, Entfernen | roher SSE-Rahmen je Art: Felder genau `id, art, board, zeit, spalte` (Id); „Markenwort“ nirgends; Positivkontrolle: Id der Spalte steht drin | L2 roh + L1 Felderliste | Muss (Kriterium) | — |
| E2 | abgewiesene Handlung weckt nicht | A0, MK, TK, AB, X, MI (409/400/413/415) | jede Abweisung aus A–C | kein Rahmen in irgendeinem Strom, nichts im aufzeichnenden Verteiler; „unverändert“ (gleicher Name, gleiche Stelle) ebenso | L1 + L2 | Muss (Kriterium) | — |
| E3 | Weckruf erst nach dem Commit | — | Mutant: Weckruf vor dem Commit | eine Zuhörer-Sicht liest den alten Stand ⇒ Test rot | L1 Mutant | Sollte | — |
| E4 | Name nie im Protokoll | MI, TK | „Markenwort-7Q“: Anlegen, Umbenennen, Abweisungen 400/403/404/409 | Protokolldatei und Konsole auf Debug: `spalte.<art> boardId spalteId` bzw. `board.spalten-abgewiesen grund boardId`; Marke nirgends; Positivkontrolle | L1 Protokoll | Muss (gemeinsame Lehre, A00127) | — |
| E5 | 404 im Protokoll ohne Unterscheidung | AB, MA | 404 Board bzw. Spalte fremd/unbekannt/entfernt | Protokollzeilen der 404-Fälle gleich (keine `spalteId` des fremden Boards) | L1 Protokoll | Sollte | — |
| E6 | Zusatzfeld `karten` nur nach Recht | TK, AB, MA, MI | `DELETE` auf „Prüfung“ (2 Karten) | TK 403 ohne `karten`, AB/MA 404 ohne `karten`; nur MI 409 `{fehler:"spalte.nicht-leer", karten:2}`; `spalte.in-verwendung` ohne Zusatzfeld; Fehlerform ADR-0073 (Allquantor-Test über alle Wege) | L2 | Muss (Auskunft über Kartenzahl inkl. archivierter an Unberechtigte) | — |
| E7 | Nachladen prüft Recht | TK, dann entzogen | offene Sicht von TK; MI entzieht TK das Recht und ordnet dann | der Weckruf führt beim Nachladen zu 404/Ende des Stroms, nie zu Spaltennamen nach dem Entzug | L2 | Sollte | trägt nach Code (Strom prüft Recht) |

## F — Oberfläche ist keine Grenze, Name nur als Text

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| F1 | Name als Text überall | MI, TK | Name `<img src=x onerror="window.__x=1">` bzw. `"><svg onload=window.__x=1>` | Seite „Einrichten · Spalten“, Boardkopf, Spaltenmenü (I0058), Rückfrage „entfernen?“, Meldungen 409, Ansage der Live-Region „<Name> an Stelle n von m“, `title`/`aria-label`: Text, `window.__x` undefiniert | Browser | Muss (Kriterium) | — |
| F2 | Seite ohne Recht | TK | Reiter fehlt **und** direkter API-Aufruf ⇒ A7 | Reiter „Spalten“ fehlt bzw. „kein Recht“; Server weist trotzdem ab | Browser + L2 | Muss | — |
| F3 | Seite sendet Id aus dem Stand | MI | Fake prüft Adressen | Pfad trägt Slug und Spalten-Id der angezeigten Zeile; nie Name als Adresse | Browser/Modultest | Sollte | — |

## Nicht abgedeckt (bewusst)

- **Zeitmessung als Orakel** (404 fremd gegen 404 unbekannt): nur mit zufälliger Reihenfolge und vielen Wiederholungen wertbar, auf dem Rechner unter Last wertlos; die Abfragen unterscheiden sich um eine Bedingung derselben Zeile.
- **L3**: kein Proxy im Projekt.
- **Homoglyphen** („Rеview“ mit kyrillischem е): nur Administratoren vergeben Namen, keine Rechteausweitung — Fachfrage, keine Sicherheitsgrenze.
- **Entfernte Zeilen ohne Grenze** (Anlegen/Entfernen in Schleife durch einen Administrator) und **Nachlade-Verstärkung** (jedes Ordnen lässt jede offene Sicht das Board neu lesen): nur mit Administratorrecht, Ratenbegrenzung gehört I0047 — Härtung (ADR-0078 Schwäche 4).
- **Historie lesen** (`BoardEreignis` `spalte.*` mit Namen): heute kein Leseweg ohne Boardrecht; ein künftiger filtert nach Sichtbarkeit.
- **Archivierte Karten zählen** (`karten` inkl. archivierter): erst mit I0111 herstellbar (Notiz in der WBS).

## Entscheidungen offen (Empfehlung gilt bis zur Antwort)

| # | Frage | Empfehlung | Begründung |
|---|---|---|---|
| E1 | Sperre der Spaltenzeile beim Entfernen (ADR-0078 E5 nennt `UPDLOCK, HOLDLOCK`) | **`XLOCK, ROWLOCK, HOLDLOCK`** auf der Spaltenzeile vor der Zählung — gleichwertig: zuerst `UPDATE … SET EntferntAm`, dann zählen, bei > 0 Rollback | geprobt: U verträgt die S-Sperre (`HOLDLOCK`) des Anlageorts, die Zählung läuft ungehindert vor dem Platz des Anlegens ⇒ verwaiste Karte (D1, D2); X wartet auf jede S-Sperre und schließt beide Reihenfolgen. ADR-0078 E5 „Fall 1“ und der Kommentar in `PlatzRepository.cs:173` („ein gleichzeitiges Entfernen wartet“) gelten nur mit X |
| E2 | `index: 1.0` und `index: null` beim Anlegen | `1.0` → 400 (keine ganze Zahl in Zahlform, wie `"1"`); `null` → 400; nur **fehlendes** Feld heißt „ans Ende“ | ein Typfehler darf nicht still die Abschlussspalte wechseln |
| E3 | doppelte Felder im JSON | wie `PUT …/titel` (Bestand), Verhalten im Test festhalten | gleiche Regel für alle Wege; kein Sicherheitsgewinn durch Abweichung |
| E4 | Reihenfolge der Key-Abweisung | Key ⇒ 403 Sitzung **vor** Pfad und Board (Middleware), auch für unbekannte Slugs; R00117 „Ablauf 1.3“ nennt Sitzung nach dem Board — die Middleware gewinnt | wie I0086 A2; ein Key erfährt nichts über Existenz |

## Mutanten, die rot werden müssen (Zusammenfassung für den Bau)

- `.AuchMitKey()` an einem der vier Wege ⇒ A2/A4 · Zugangsprüfung im Interactor entfernt ⇒ A3
- Recht vor Board-Existenz ⇒ A5 · Archiv-Zweig fehlt ⇒ A6 · Körper vor Recht gelesen ⇒ A7 (413/400 statt 403) · Recht außerhalb der Sperre ⇒ A11
- Spalte ohne `BoardId = @BoardId` gesucht ⇒ B1/B2 · `EntferntAm IS NULL` fehlt beim Suchen ⇒ B3 · Feld aus dem Körper als Id/Board ⇒ B4
- Grenze 2048 → 4096 bzw. 1024 bzw. ignoriert ⇒ C1/C2 · Inhaltstyp nicht geprüft ⇒ C4 · Einzeiler umgangen ⇒ C7 · Vergleich über Datenbank-Kollation ⇒ C8
- Spaltenzeile `UPDLOCK` statt `XLOCK` ⇒ D1/D2 · `HOLDLOCK` am Anlageort entfernt ⇒ D2 · Eindeutigkeit außerhalb der Sperre ⇒ D6 · zweites Entfernen 204 ⇒ D10
- Name in der Strommeldung ⇒ E1 · Weckruf bei Abweisung oder „unverändert“ ⇒ E2 · Name im Protokoll ⇒ E4 · `karten` vor der Rechteprüfung ⇒ E6
- `innerHTML`/`insertAdjacentHTML` mit dem Namen (Seite, Menü, Live-Region) ⇒ F1
