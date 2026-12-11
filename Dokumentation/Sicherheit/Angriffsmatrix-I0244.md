# Angriffsmatrix I0244 — Punkt-Segmente im Pfad (`.`/`..`, auch kodiert): ein Rohziel trifft nie einen anderen Weg als den genannten

**Karte**: #274 · **Anforderung**: [R00118](../../Anforderungen/R00118-punkt-segmente-im-pfad-abweisen.md) (US-1, US-2, K1–K11) · **Grundlage**: ADR-0079 (Abschnitt 6, Zeilen P1–P7, „Erprobt“), A00129, A00121, Fund aus Karte #75; WBS I0244 B1216–B1221
**Stand**: `karte/274` @ `c48e488e` (vor dem Bau) · **Verfasst**: security-reviewer, Lauf 274-security-reviewer-1, 2026-12-11
**Zweck**: Abnahme für den Bau. Jede **Muss**-Zeile ist ein Test, den der entwickler zuerst baut (einmal rot gesehen); „je Form/Position/Methode“ heißt: die Aufzählung ist **ein** Testfall aus einer Tabelle (Allquantor), nicht Handarbeit. **Sollte** hält nichts auf (eine Zeile im Bericht, keine Karte). Muss nur bei Sicherheitsverletzung, Nutzerschaden oder wörtlich verletztem Kriterium.

## Schutzziel

1. **Kind trifft nie Eltern.** Ein Aufruf, dessen Rohziel ein Segment enthält, das nach einmaligem Dekodieren genau `.` oder `..` ist, erreicht keinen Weg (nie Eltern, nie Geschwister, nie Wurzel) und ändert keinen Zustand. Angreifer: A0 (ohne Konto, trifft nur die Sperre), jeder Aufrufer mit Recht am Elternweg (KMI, Agent mit Id aus Fremdtext). Keine Rechteausweitung, aber Verwechslung mit Folge Datenverlust (`DELETE …/spalten/%2e%2e` löschte in #75 das Board).
2. **Kein Orakel.** Die Antwort hängt nur an der Anforderungszeile: gleich ohne Anmeldung, mit Key, mit Sitzung, mit falscher Herkunft, vor und nach der Einrichtung, für vorhandenes und fehlendes Board.
3. **Kein Überblocken.** Jedes Rohziel ohne Dot-Segment behält Status, Körper und Köpfe (Diff gegen `023949f2` leer): `...`, `..;`, `%252e`, `//`, `\`, `%5c`, `%2F`, Punkte in längeren Segmenten, Abfrage, Oberfläche, statische Dateien.
4. **Kein Wert im Protokoll.** Eine Zeile `anfrage.abgewiesen` mit `pfad_laenge` = Länge des Rohziels; weder Fremdtext noch der normalisierte Pfad (er nennt das Elternobjekt).
5. **Die Sperre steht vor allem, was den Pfad liest** (Einrichtungssperre, Herkunft, statische Dateien, Routing, Anmeldepflicht) und liest das **Rohziel**, nicht `Request.Path`.

## Akteure, Linien, Marke

| Kürzel | Wer |
|---|---|
| A0 | ohne Ausweis |
| KMI | Key „factory“ von `mi` — darf „Entwicklung“ administrieren (US-1) |
| MI | `mi` mit Sitzung (Kontrolle: berechtigt) |
| JB | `jb` mit Sitzung, **kein** Recht auf „Entwicklung“ |
| SA | Superadmin |
| PW | Benutzer mit gesetzter Passwortpflicht |
| KX | ungültiger Key (Form richtig, Wert falsch) |

Fixture: eingerichtete Instanz mit Board „Entwicklung“ (Spalten 1, 2, 3, ein paar Aufgaben, Rechte, ein Key, eine Herkunft an einer Aufgabe), Board „Personal“ (nur SA), **kein** Board `gibt-es-nicht`; dazu eine **nicht eingerichtete** Instanz (nur Zeilen O).
**L1** Einheit: `Pruefe(rohziel)` (nur Zeile F/N/Q/X, reine Funktion; TestServer ist **keine** Linie für Wege, er normalisiert den Pfad nicht wie Kestrel). **L2** das echte Programm, **rohe Anfragen auf dem Socket** (`HttpClient` und `Uri` lösen `..` vor dem Senden selbst auf und verdecken die Probe; ebenso curl ohne `--path-as-is`). **L3** Proxy/Webserver: keiner im Projekt (nicht abgedeckt).
**Marke**: `zz274zz` plus laufende Nummer vor einem Dot-Segment (`/api/zz274zz-<n>/%2e%2e/…`); Suche in Antwortkörper, Antwortköpfen, Protokolldatei und Konsole (Stufe Debug). **Positivkontrolle**: die Marke wird gefunden, wenn der Test sie gezielt in eine Zeile schreibt.
**Zustand** = Boards, Spalten, Aufgaben, Rechte, Keys (inkl. `ZuletztBenutztAm`), Sitzungen, Herkunftselemente, über die API gelesen, **vorher = nachher**, byte-gleich (Auszüge der Lesewege ohne Zeitstempel der Anfrage).
**Referenz „alt“** = Antwort am Stand `023949f2` auf dasselbe Ziel, festgehalten **vor** dem Bau (Festwerte, aus dem laufenden Programm, nicht aus dem Gedächtnis).
**heute**: Spalte „heute“ ist **geprobt** an einem Wegwerf-Kestrel-Host (.NET 10.0.100, HTTP/1.1 **und** h2c, eigene Probe 2026-12-11, Wegwerfprojekt in der Ablage, nicht im Repository): Kestrel-Auflösung `Rohziel → Path` für alle Zeilen F, P, N, Q, X, H. Die **Anwendung** wurde nicht gebaut (Auftrag): wo „Elternweg“ steht, ist das die Folge des Routings aus dem Quelltext und der Probe #75; „rot“ heißt: wird heute nicht mit 400 `pfad.ungueltig` beantwortet.

## Kontrollpaar (zuerst grün — beweist, dass die Sperre nicht alles abweist und dass die Probe misst)

| # | Variante | Akteur | Aufruf (roh) | danach (L2) | heute |
|---|---|---|---|---|---|
| K1 | gewöhnlicher Aufruf | KMI, MI | `GET /api/boards/entwicklung` | 200, Körper wie bisher | 200 |
| K2 | gewöhnlicher Spaltenweg | KMI | `GET /api/boards/entwicklung/spalten/1/karten` | 200 wie bisher | 200 |
| K3 | Punkte in längeren Segmenten | KMI | `GET /api/boards/entwicklung/spalten/a.b` und `…/.a` und `…/a..` | Antwort byte-gleich „alt“ (400 `spalte.ungueltig` oder Bestandsstatus), **nicht** `pfad.ungueltig` | wie „alt“ |
| K4 | Dot-Ziel mit Marke trifft die Probe | A0 | `GET /api/zz274zz-1/..` | 400 `pfad.ungueltig` (beweist: die Probe erreicht den Host über den Rohsocket und die Sperre greift; ohne diese Zeile könnte „keine Marke im Protokoll“ nur heißen, dass nichts ankam) | Elternweg `GET /api/`, rot |
| K5 | Unveränderte Antwort außerhalb `/api` | A0 | `GET /` und `GET /index.html` (Oberfläche) | Status und Körper wie „alt“ | wie „alt“ |
| K6 | Rohsocket sendet wirklich unnormalisiert | — | Kestrel-Testhost ohne Sperre gibt `RawTarget` und `Path` zurück | `RawTarget` = gesendetes Ziel, `Path` normalisiert (R00118 K7) | geprobt: ja |

## F — Formen an der Segmentposition der Karte #75 (US-1, K1/K3, ADR P1/P2)

Formenmenge **F** (zwölf Formen, jede Zeichen-Mischung der Schreibweisen von Punkt `.` | `%2e` | `%2E`): einzelnes Segment `.` `%2e` `%2E`; `..` als zwei Zeichen je aus {`.`, `%2e`, `%2E`}: `..` `.%2e` `.%2E` `%2e.` `%2e%2e` `%2e%2E` `%2E.` `%2E%2e` `%2E%2E`. Geprobt: Kestrel löst **alle zwölf** auf (`.`/`%2e` → Segment entfällt, `..` → auch das Elternsegment). Dazu die Zusatzformen **Z**: Dot-Segment mit Schrägstrich am Ende (`%2e%2e/`), mehrere hintereinander (`%2e%2e/%2E%2E`), gemischt mit `.` im selben Ziel (`/./%2e%2e/./`).

| # | Variante | Akteur | Anfrage (roh) | danach (L2) | M/S | heute (Kestrel → Anwendung) |
|---|---|---|---|---|---|---|
| F1 | Spalte löschen mit Dot-Id | KMI, MI | `DELETE /api/boards/entwicklung/spalten/<F>` für alle zwölf F | je 400 `{"fehler":"pfad.ungueltig"}`, `application/json; charset=utf-8`, Körper **ohne** Rohziel; Zustand vorher = nachher (Board besteht mit **drei** Spalten) | Muss | `..`-Formen: Pfad `/api/boards/entwicklung/` → Weg `DELETE /api/boards/{slug}` (Board gelöscht, #75); `.`-Formen: `/api/boards/entwicklung/spalten/` → Fangweg/405 (rot) |
| F2 | dieselbe Form, jede Methode | KMI | F1 mit `GET`, `POST`, `PUT`, `PATCH`, `HEAD`, `OPTIONS`, `FOO` (unbekannte Methode) | 400 `pfad.ungueltig` (HEAD: Kopf wie GET, kein Körper); keine Methode erreicht einen Weg | Muss | Elternweg mit gleicher Methode, sonst 405 (rot) |
| F3 | Zusatzformen Z | KMI | `DELETE /api/boards/entwicklung/spalten/%2e%2e/` · `…/%2e%2e/%2E%2E` · `/api/./boards/./entwicklung/spalten/%2e%2e/.` | 400 `pfad.ungueltig`, Zustand unverändert | Muss | Elternweg bzw. `/api/` (rot) |
| F4 | Kontrollbezug zu K3 | KMI | `…/spalten/a.b` neben F1 | K3 bleibt wie „alt“, F1 400: die Sperre trennt an der **Form**, nicht an „enthält Punkt“ | Muss | — |

## P — Position des Dot-Segments (alle Orte im Rohziel, ADR P3)

Position wird je Weg der Wegemenge `api.endpunkt` (ohne Fangweg; dieselbe Menge wie A00121) ersetzt; je Weg: jedes `{…}` einmal durch F, ein angehängtes Segment `…/<F>`, ein vorangestelltes `/x/<F>/api/…`; plus die festen Positionen unten. **Mindestens** drei Formen aus F je Position in der Abtastung, **alle zwölf** an den benannten Zeilen P1–P3.

| # | Position | Akteur | Anfrage (roh, `<F>` = jede Form) | danach (L2) | M/S | heute |
|---|---|---|---|---|---|---|
| P1 | erstes Segment, vor `/api` | KMI, A0 | `DELETE /<F>/api/boards/entwicklung` · `DELETE /x/<F>/api/boards/entwicklung` · `DELETE /%2e%2e/%2e%2e/api/boards/entwicklung` | 400 `pfad.ungueltig`, Board besteht; **auch ohne `/api` im Rohziel** (der Pfad liegt für Routing unter `/api`) | Muss | `Request.Path` = `/api/boards/entwicklung` → `DELETE` Board löschen (rot) |
| P2 | direkt nach `/api` | KMI | `DELETE /api/<F>/boards/entwicklung` · `GET /api/<F>` · `GET /api/boards/<F>` | 400 `pfad.ungueltig` | Muss | Pfad normalisiert auf anderen Weg oder `/api/` (rot) |
| P3 | mittleres und letztes Segment, jedes `{…}` | KMI | je Weg aus `api.endpunkt` jedes `{…}` durch F ersetzt (Slug, Spalte, Aufgabe, Kürzel, Element, Key-Id …) | 400 `pfad.ungueltig` an jedem (Anzahl der Proben = Produkt Wege × Positionen × Formen × Methoden; fehlt ein Weg in der Abtastung, rot) | Muss | siehe F1 (rot) |
| P4 | angehängt nach dem letzten Segment | KMI | `GET /api/boards/entwicklung/<F>` · `DELETE /api/boards/entwicklung/spalten/2/<F>` | 400 `pfad.ungueltig` | Muss | Elternweg gleicher Methode |
| P5 | Aufstieg über die Wurzel | A0 | `GET /..` · `GET /%2e%2e/%2e%2e/api/x` · `GET /./`(einzelnes `.`) · `GET /.` | 400 `pfad.ungueltig` (Kestrel schneidet den Aufstieg stumm ab: Pfad `/` bzw. `/api/x`) | Muss | `/` bzw. `/api/x` (Oberfläche oder Weg), kein Fehler (rot) |
| P6 | Dot-Segment hinter dem Weg einer Datei/Oberfläche | A0 | `GET /index.html/%2e%2e/%2e%2e/appsettings.json` · `GET /static/%2e%2e/%2e%2e/etc/passwd` (Wert nur als Muster) | 400 `pfad.ungueltig`; nie Inhalt einer Datei, nie 200 | Muss (Schutz vor statischen Dateien als zweite Linie; UseStaticFiles bleibt unabhängig) | Auflösung vor `UseStaticFiles`, dort Wurzelgrenze (Kestrel schneidet ab) — 200/404 je nach Datei (rot, sicherheitsneutral) |
| P7 | absolute Form mit **eigenem** Host | A0 | `GET http://localhost:<port>/api/%2e%2e/x` mit `Host: localhost:<port>` | 400 `pfad.ungueltig` (Kestrel nimmt die absolute Form an und gibt `RawTarget` **mit** Schema und Host; die Zerlegung bei `/` sieht `http:`, ``, `host`, `api`, `%2e%2e`, `x`) | Muss | geprobt: Kestrel antwortet 200 mit `Path` `/x` (Aufstieg über `api`); Anwendung: Weg `/x` (rot) |
| P8 | absolute Form mit **fremdem** Host | A0 | `GET http://fremd.example/api/%2e%2e/x` | 400 **ohne Körper** (Kestrel, nicht beeinflussbar; **nicht** `pfad.ungueltig`) | Sollte (hält fest, ändert nichts) | Kestrel 400 leer (ADR geprobt) |
| P9 | Ziel `*` und Leerziel | A0 | `OPTIONS * HTTP/1.1`, `GET  HTTP/1.1` (leeres Ziel) | `OPTIONS *`: Antwort wie „alt“ (Kestrel); leeres Ziel: 400 von Kestrel; beides **kein** `pfad.ungueltig` | Muss (kein Überblocken) | geprobt: `OPTIONS *` 200 leer |

## N — Nicht-Treffer: Antwort unverändert (US-2, K2/K5, ADR P5)

Je Zeile gegen drei Wege: `DELETE /api/boards/entwicklung/spalten/<W>`, `GET /api/wer/<W>/vorlieben`, `GET /<W>` (außerhalb `/api`). Antwort **byte-gleich „alt“** (Status, Körper, Köpfe ohne `Date`), **nie** `pfad.ungueltig`, Zustand wie „alt“. Muss, weil jede Abweisung hier gültige Slugs/Kürzel mit Punkt bricht. Kestrel-Auflösung geprobt:

| # | Rohform `<W>` | Pfad bei Kestrel (geprobt) | Begründung kein Treffer |
|---|---|---|---|
| N1 | `...` · `....` · `%2e%2e%2e` | `...` bzw. unverändert | drei Punkte = längeres Segment |
| N2 | `..;` · `..;/x` · `%2e%2e;x` | unverändert `..;`/`..;x` | `;` gehört zum Segment (Kestrel löst nicht auf) |
| N3 | `%252e%252e` · `%252e` | `%2e%2e` (einmal dekodiert) | kein zweites Dekodieren (M8) |
| N4 | `%2e%2e%2f` · `%2e%2e%2F` · `a%2f%2e%2e%2fb` · `..%2f..` | `..%2f` bleibt Segment | `%2F` trennt nicht |
| N5 | `\..\x` (roh) · `..\` · `%5c..%5c` | `\..\x` bleibt (`%5C` großgeschrieben, Pfad `..%5Cc`) | Rückwärtsschrägstrich trennt weder Kestrel noch Routing; Handler weist Ids mit `\` nach Form ab (I0034 A4) |
| N6 | `//` · `e//spalten` · `///` | unverändert | leere Segmente |
| N7 | `%2%65%2e` | `%2e.` | `%2%` ist kein Hex-Paar: Zeichen `%`, danach `65`→`e` (R00118: drei Zeichen `%2e.`, kein Dot) |
| N8 | `%2e%2e%20` · `%2e%2e%09` · `%2e%2e%0a` · `%20..` | `.. ` / `..⇥` / `..⏎` / ` ..` | Leerraum im Segment: kein Dot |
| N9 | `.a` · `a..` · `a.b` · `a.` · `..a` · `%2ea` | unverändert | Punkte in längeren Segmenten |
| N10 | `%EF%BC%8E%EF%BC%8E` (Vollbreite) · `%C0%AE%C0%AE` (überlang) · `%u002e%u002e` · `%2e%2e%00` | unverändert (`%u002e` → `%25u002e`); `%00` weist Kestrel mit 400 ohne Körper ab | Unicode-/Überlangformen löst Kestrel nicht auf; kein Treffer, kein 500 |
| N11 | `..#f` (**roh über Socket**; curl und Browser schneiden `#…` vor dem Senden ab) | Pfad `..%23f` | `#` bleibt im Pfad (Kestrel: Segment `..%23f`); **kein** Treffer — wer das abweist, überblockt |
| N12 | `..%3f` · `%2e%2e%3F` | `..%3F` | kodiertes `?` gehört zum Segment |

Zeile N13: **Kontrolle**: jede Zeile N1–N12 läuft **in derselben Tabelle** wie die zwölf Formen aus F gegen dieselben Wege; die Menge der Treffer ist exakt F (Treffer ⇔ Form ∈ F). Eine Form, die weder in F noch in N steht und von Kestrel doch aufgelöst wird, macht den Test rot (Kestrel-Update; R00118 K7 mit Hinweis auf ADR-0079).

## Q — Abfrage und Fragment (ADR P6, K2)

| # | Variante | Akteur | Anfrage (roh) | danach (L2) | M/S | heute |
|---|---|---|---|---|---|---|
| Q1 | Dot in der **Abfrage**, Pfad gewöhnlich | KMI | `GET /api/boards/entwicklung?y=..` · `…?%2e%2e` · `…?x=%2e%2e/y` · `…?y=/../` | Antwort wie „alt“ (200), **kein** `pfad.ungueltig` (Abfrage bleibt außen) | Muss | 200 (geprobt: `Path` unverändert, `Query` `?x=..`) |
| Q2 | Dot im Pfad **und** Abfrage | KMI | `DELETE /api/boards/entwicklung/spalten/%2e%2e?x=1` · `…/..?` · `…/%2E%2E?%2e%2e` | 400 `pfad.ungueltig`, Zustand unverändert; **Zerlegung am ersten `?`** (Dot vor dem `?` zählt, Dot dahinter nicht) | Muss | Pfad `/api/boards/entwicklung/`, Abfrage `?x=1` bleibt (geprobt) → Board gelöscht (rot) |
| Q3 | `?` kodiert im Segment | KMI | `DELETE …/spalten/%2e%2e%3f` · `…/spalten/..%3Fx` | wie N12 (kein Treffer) | Muss | `..%3F`, Segment bleibt |
| Q4 | Fragment roh | KMI | `GET /api/boards/entwicklung#..` (Socket) | wie „alt“; kein Treffer (Pfad enthält `%23..`) | Sollte (Client schickt kein Fragment) | geprobt: `#` bleibt im Pfad |
| Q5 | leere und lange Abfrage nach Dot | A0 | `GET /..?` · `GET /..?` + 8000 Zeichen | 400 `pfad.ungueltig` bzw. Kestrel-400 über der Zeilengrenze (Kestrel zuerst) | Sollte | — |

## O — Reihenfolge ohne Orakel (Schutzziel 2, K4, ADR P4)

Aufruf: `DELETE /api/boards/entwicklung/spalten/%2e%2e` und `GET /x/%2e%2e/api/instanz` (letzteres ist ohne Anmeldung ein freier Weg). Vergleich **byte-gleich** (Status, Körper, Köpfe ohne `Date`, **ohne** `Set-Cookie`, **ohne** Retry-After) zur Antwort der Sitzung MI an der eingerichteten Instanz.

| # | Zustand | Akteur | Aufruf | danach (L2) | M/S | heute |
|---|---|---|---|---|---|---|
| O1 | ohne Anmeldung | A0 | beide Aufrufe, ohne Cookie, ohne Key | 400 `pfad.ungueltig` (nicht 401) | Muss | 401 `anmeldung.erforderlich` (rot) |
| O2 | gültiger Key | KMI | beide, `Authorization` | 400 `pfad.ungueltig`, Key-Zustand (`ZuletztBenutztAm`) **unverändert** | Muss | Board gelöscht (rot); Eltern-Weg erlaubt Key |
| O3 | ungültiger Key | KX | beide | 400 `pfad.ungueltig` (nicht 401) | Muss | 401 (rot) |
| O4 | Sitzung ohne Recht | JB | beide | 400 `pfad.ungueltig` (nicht 403/404) | Muss | 403/404 (rot) |
| O5 | Superadmin | SA | beide | 400 `pfad.ungueltig` | Muss | Eltern wird beantwortet |
| O6 | Passwortpflicht | PW | beide | 400 `pfad.ungueltig` (nicht 403 `passwort.wechsel-erforderlich`) | Muss | 403 (rot) |
| O7 | falsche Herkunft | A0, MI | beide mit `Origin: https://fremd.example` | 400 `pfad.ungueltig` (nicht 403 `herkunft.unzulaessig`) | Muss | 403 (rot) |
| O8 | Origin fehlt / gleich | MI | beide ohne und mit passender `Origin` | 400 `pfad.ungueltig` | Muss | — |
| O9 | vor der Einrichtung | A0 | beide an der nicht eingerichteten Instanz | 400 `pfad.ungueltig` (nicht 409 `einrichtung.offen`) | Muss | 409 (rot) |
| O10 | Einrichtung offen (Modus offen) | A0 | `GET /api/boards/%2e%2e` | 400 `pfad.ungueltig`, nichts eingerichtet, nichts angelegt | Muss | je Modus 409/Weg |
| O11 | vorhandenes gegen fehlendes Board | KMI, JB | `DELETE /api/boards/entwicklung/spalten/%2e%2e` gegen `…/boards/gibt-es-nicht/spalten/%2e%2e` gegen `…/boards/personal/spalten/%2e%2e` | je byte-gleich (kein Existenz- und kein Rechte-Orakel; Länge von Körper und Köpfen gleich) | Muss | 200/404/403 verschieden (rot) |
| O12 | Strom (SSE) | MI | `GET /api/ereignisse/%2e%2e` · `GET /api/x/../ereignisse` | 400 `pfad.ungueltig`, **kein** Ereignisstrom geöffnet (Herkunftsprüfung liest den normalisierten Strom-Pfad; die Sperre steht davor) | Muss | normalisierter Strom-Pfad: Strom öffnet (rot) |
| O13 | Anmeldebremse | A0 | 20× `POST /api/sitzung/%2e%2e` (Dot am Anmeldeweg) und `POST /api/sitzung` daneben | Dot-Ziele zählen **nicht** in die Bremse, danach Anmeldung des Berechtigten unverändert möglich | Sollte | Dot-Ziel wird zur Anmeldung normalisiert und zählt (rot) |
| O14 | Antwortzeit | A0, MI | O1 gegen O2, je 200 Wiederholungen, zufällige Reihenfolge, Kontrollpaar K1/K4 | **kein** Zeitbeleg gefordert (Zeichenkettenzerlegung, kein Datenzugriff vor der Prüfung; unter Last kein Beleg); nur im Bericht: kein DB-Zugriff am Dot-Ziel (Zähler am Zugriffspunkt = 0) | Sollte | — |

## Z — Zustand unverändert (US-1 „nichts hat sich geändert“)

Je Zeile F1–F3, P1–P4, Q2: vor und nach dem Aufruf **ein Auszug des gesamten Zustands** (Board, Spalten, Aufgaben, Kommentare, Rechte, Keys, Sitzungen, Herkunft) gelesen und verglichen; zusätzlich der Zähler **Schreibzugriffe auf die Datenbank während der Anfrage = 0** (Zähler am Repository/Verbindung oder Änderungszähler der Datenbank; ohne Zähler nur der Auszug, mit Vermerk).

| # | Variante | Akteur | Anfrage | danach | M/S | heute |
|---|---|---|---|---|---|---|
| Z1 | Löschmethoden zuletzt | KMI | alle `DELETE`-Wege der Wegemenge mit F an jeder Position (ans **Ende** der Abtastung gelegt, weil ein Treffer das Elternobjekt löscht) | Zustand vorher = nachher, Auszug byte-gleich | Muss | Board gelöscht (rot) |
| Z2 | Schreibmethoden | KMI | `POST`/`PUT`/`PATCH` mit gültigem Körper (z. B. Spalte anlegen, Recht setzen) an F-Pfaden | 400, nichts angelegt, nichts geändert; Körper wird **nicht** ausgewertet | Muss | Elternweg verarbeitet den Körper (rot) |
| Z3 | Wiederholung | KMI | Z1 zweimal nacheinander | zweiter Aufruf identisch (400), Idempotenz; keine Folgeänderung | Muss | zweite Anfrage 404 (Board weg) |
| Z4 | Gleichzeitig | KMI | Z1 und ein gültiger `GET …/spalten/1/karten` parallel | 400 und 200, keine Vermischung; Dot-Ziel verändert nie die Antwort des gültigen Aufrufs | Sollte | — |
| Z5 | Sitzung/Key unberührt | MI, KMI | Dot-Ziel, dann gültiger Aufruf | Sitzung nicht verlängert, Key `ZuletztBenutztAm` gleich, kein `Set-Cookie` an der 400 | Muss | gleitende Sitzung verlängert (rot, je nach Konfiguration) |

## L — Protokoll nur `pfad_laenge` (K6, Schutzziel 4)

| # | Variante | Akteur | Anfrage | danach | M/S | heute |
|---|---|---|---|---|---|---|
| L1 | eine Zeile je Abweisung | A0 | `GET /api/zz274zz-1/%2e%2e/x` | **genau eine** Zeile `anfrage.abgewiesen status=400 grund=pfad.ungueltig` mit `pfad_laenge` = Länge des **Rohziels** (z. B. 23), Kennung der Anfrage; weder `zz274zz` noch `/api/x`, `/api/`, `/x` (normalisierter Pfad) in irgendeiner Zeile, Stufe Debug, Datei **und** Konsole | Muss | keine `pfad.ungueltig`-Zeile; Weg-Zeile mit normalisiertem Pfad (rot) |
| L2 | Länge, nicht Wert | A0 | Rohziel der Längen 1 (`/.`), 8000 und mit Dot-Segment am Ende | `pfad_laenge` = tatsächliche Länge (Rohziel, **nicht** normalisiert, **nicht** gekappt auf 64; Entscheidung E3) | Muss | — |
| L3 | keine zweite Zeile | A0 | wie L1 | keine Zeile `weg.unbekannt`, `fangweg` oder `herkunft` zu derselben Anfrage (Sperre steht vor allen Abweisungsprotokollen) | Muss | Zeile des Elternwegs (rot) |
| L4 | Steuerzeichen und Länge im Ziel | A0 | `GET /api/%2e%2e%0d%0a/x` · `…/%2e%2e/%1b[31m` | Dot-Treffer: 400, Zeile ohne Zeilenumbruch/Steuerzeichen (nur Zahl); Nicht-Treffer: wie „alt“ | Muss | — |
| L5 | Protokoll-Einschleusen in der Marke | A0 | Marke mit `"` und `\n` im Rohziel | wie L1 (Zeile bleibt gültiges JSON, ein Objekt) | Sollte | — |
| L6 | Körper ohne Rohziel | A0 | wie L1 | Antwortkörper **genau** `{"fehler":"pfad.ungueltig"}` (kein zweites Feld, kein `slug`, kein `kuerzel`, kein Pfad) | Muss | — |

## H — Übertragung: Körper, Keep-Alive, HTTP/2 (Verfügbarkeit; ADR P7)

| # | Variante | Akteur | Anfrage | danach | M/S | heute |
|---|---|---|---|---|---|---|
| H1 | großer Körper | KMI | `POST /api/boards/entwicklung/spalten/%2e%2e` mit 16 KiB + 1 Byte, `Content-Length` und `Transfer-Encoding: chunked` | 400 `pfad.ungueltig` (**nicht** 413), Körper wird **nicht** gelesen (Zähler am Lesepunkt = 0, kein Pufferaufbau) | Sollte | Elternweg liest und prüft (413 oder Verarbeitung) |
| H2 | Tröpfeln | A0 | Dot-Ziel, danach Körper in 1-Byte-Stücken | 400 sofort nach der Anforderungszeile und den Köpfen, Verbindung nicht an den Körper gebunden | Sollte | — |
| H3 | Verbindung bleibt benutzbar | A0 | `GET /..` dann auf **derselben** Verbindung `GET /api/instanz` | zweite Antwort 200 (kein Verbindungsabbruch, keine Antwortvermischung) | Sollte | — |
| H4 | Zeilengrenze | A0 | Dot-Ziel am Ende eines 8190-Byte-Ziels und eines 8200-Byte-Ziels (über Kestrel-Grenze) | ≤ Grenze: 400 `pfad.ungueltig`; darüber: Kestrel-400 ohne Körper (zuerst), **kein** `pfad.ungueltig`, keine Ausnahme | Sollte | — |
| H5 | HTTP/2 | A0, KMI | gleiche Formen F, N, P1–P3, Q2 über `h2` (`curl --path-as-is --http2` bzw. `--http2-prior-knowledge` an einem Wegwerfhost; `HttpClient` mit HTTP/2 löst `..` selbst auf) | wie HTTP/1.1 (gleiche Antwort byte-gleich im Körper, 400 `pfad.ungueltig`) | Sollte | geprobt am Wegwerfhost: Kestrel h2c löst **dieselben** Formen auf (`%2e%2e`, `%2E.`, `/x/%2e%2e/api/y`, `.` in der Mitte), N-Formen unverändert; ob die Anwendung `h2` an HTTPS anbietet, ist **nicht** geprobt (Frage E5) |
| H6 | `:path` ohne Schrägstrich am Anfang, `:authority` | A0 | über `h2` mit `:path` = `*` | wie „alt“ (Kestrel) | Sollte | — |

## S — Oberfläche, statische Dateien, Bestandstests (K5, K11, „Kein Überblocken“)

| # | Variante | Akteur | Anfrage | danach | M/S | heute |
|---|---|---|---|---|---|---|
| S1 | Oberfläche und Dateien | A0 | `GET /`, `/index.html`, jede Datei aus der Liste der statischen Dateien (abgetastet aus dem Dateisystem der Ausgabe, nicht aus fester Liste), `GET /favicon.ico` | Status, Körper, Köpfe wie „alt“ (Diff leer) | Muss | wie „alt“ |
| S2 | Browser-Oberfläche mit Pfadzeichen im Wert | SA | Browsertests `HerkunftImBrowserTests` (O3) und `AnwendungskuerzelBrowserTests` unverändert (Herkunft `kd:..`, `kd:x/../../../../benutzer/jb`, `..%2Fpersonen%2Fkx`, `%252e%252e`) | grün, unverändert; die Oberfläche kodiert mit `encodeURIComponent`: `/`→`%2F`, `.` bleibt, das **Segment** ist `kd:..` (Doppelpunkt) bzw. `kd%3A…`, **kein** Dot-Segment | Muss | grün (Gegenprobe gegen Überblocken) |
| S3 | Wert genau `.`/`..` aus der Oberfläche | SA | Oberfläche baut `…/herkunft/..` aus einem Wert `..` (Fenster der Aufgabe, `aufgabe-herkunft.js:76`; Kürzel `anwendung-remotes.js:295`) | kein Browsertest verlangt; **Befund bleibt als Frage** (W1–W3): der **Browser** (WHATWG-URL, auch `fetch`) löst `.`/`..` und `%2e%2e` im Pfad **vor dem Senden** auf — die Sperre am Server sieht nur das Ergebnis (Elternweg) und kann nichts abweisen; nur Anlegen solcher Werte an der Tür (W) schließt das | Sollte (Frage an architekt) | Anwendung: Wert `..` ist über die API nicht anlegbar bzw. nicht erreichbar — nicht geprobt |
| S4 | Bestandstests Dot-Pfade | — | `RechteApiTests` (`%2e%2e`, `..`, `%2e`: 405 → 400), `NummernkreiseApiTests`, `ThemaAusweisApiTests`, `BenutzerAuflistenApiTests`, `SuperadminFestlegenTests`, `AblageordnerFestlegenTests`, `KommentareUeberDieApiTests`, `HerkunftAendernTests`, `TeilaufgabenUeberDieApiTests`, `TeilaufgabeAusgliedernUeberDieApiTests`, `AnmeldungInDerListeApiTests`, `Testsprache/Api/FalscheMethode.Keys.cs` | Erwartung **geschärft** auf 400 `pfad.ungueltig` (Status **und** Körper), nie gelockert; `jb%00` bleibt Kestrel-400; ein Test, der „kein 200 für anderes Objekt“ prüft, prüft jetzt den Körper | Muss (K11) | grün gegen alte Erwartung, rot gegen neue |

## W — Werte, die genau `.` oder `..` lauten (Folgefrage)

Kürzel (Anwendung, Benutzer, Recht) oder Herkunftselement mit dem Wert `.`/`..`: schon heute über die API nicht ansprechbar (Pfad), künftig 400.

| # | Variante | Akteur | Anfrage | danach | M/S | heute |
|---|---|---|---|---|---|---|
| W1 | Anlegen | KMI, SA | `PUT/POST` mit `{"kuerzel":".."}`, `{"element":".."}`, `{"kuerzel":"."}`, `{"slug":".."}` (Körper) | Entscheidung E1: Empfehlung **400 mit Formfehler** an der Tür; sonst bleibt der Wert anlegbar und **unansprechbar** (kein Löschen/Ändern mehr möglich, in der Oberfläche vom Browser auf den Elternweg normalisiert, S3) | Sollte (eigene Folgekarte, **nicht** Teil #274) | geprobt nicht (Anwendung nicht gebaut) |
| W2 | Bestandsdaten | SA | Abfrage der Datenbank nach Kürzel/Element/Slug `.`/`..` | Zahl im Bericht des Bauschritts; vorhanden → unansprechbar, nicht löschbar | Sollte | — |
| W3 | Wert mit Dot in Länge > 2 | KMI | `kuerzel` `...`, `a..`, `.a` | wie „alt“ (zulässig); zeigt, dass die Anlege-Regel nur das **ganze** Segment trifft | Muss (Überblocken auch an der Tür) | zulässig/je Bestandsregel |

## Mutanten (jede Zeile rot, wenn der Mutant steckt — der entwickler baut sie als Gegenprobe, nie committet; Muss: jeder rot)

M1–M10 aus ADR-0079 Abschnitt 5, geprüft; M11–M24 ergänzt.

| # | Mutant | rot in | geprüft |
|---|---|---|---|
| M1 | Sperre nicht eingehängt | K4, F1, alle P, O | ja — `Setze` fehlt: Elternweg läuft |
| M2 | nur `..`, nicht `.` | F1 (Formen `.`, `%2e`, `%2E`), P5 | ja |
| M3 | nur `%2e` klein | F1 (`%2E…`), alle gemischten | ja; genügt für die Form-Zeilen |
| M4 | Prüfung auf `Request.Path` | K4, P1–P5, Q2, F1 | ja — Pfad schon normalisiert, Treffer nie |
| M5 | kein gemischtes `.%2E`/`%2e.` | F1 | ja |
| M6 | Sperre nach `Einrichtungssperre` | O9 (409), O1, O3 | ja; ergänzt O12 (Herkunft vor der Sperre) |
| M7 | Präfix `/api` auf dem Rohziel | P1 (`/x/%2e%2e/api/…`), P5, P7 | ja; sieht `/x/…` als „nicht Api“ |
| M8 | zweites Dekodieren (`%252e%252e` abgewiesen) | N3 | ja |
| M9 | Abfrage mitgeprüft (`?y=..` abgewiesen) | Q1 | ja |
| M10 | Handler prüft selbst, Sperre fehlt | F1 (Elternweg wählt den Handler des Kindes nie) | ja — wirkungslos, rot |
| M11 | Sperre erst **nach** `Herkunftspruefung` / vor `UseStaticFiles` falsch | O7 (403 statt 400), P6 | neu |
| M12 | Sperre **nach** `UseRouting` oder `Anmeldepflicht` | O1, O3, O4, O6, Architekturregel (K8) | neu |
| M13 | 400 ohne `Abweisung.Merke` (eigener Körper, `Content-Type` anders, zweites Feld) | F1 (Körper), L6, K10 | neu |
| M14 | Protokoll mit normalisiertem Pfad oder Rohziel als Wert | L1, L2 | neu |
| M15 | `pfad_laenge` = Länge des normalisierten Pfads oder gekappt | L2 | neu |
| M16 | Sperre nur für `/api` (Rohziel beginnt mit `/api` UND außerhalb nicht) | P1, P5, P6, O12 | neu (sieht aus wie M7) |
| M17 | Rohziel muss mit `/` beginnen, absolute Form übersprungen | P7 | neu |
| M18 | nur erstes **oder** nur letztes Segment geprüft | P3, P4, F3 | neu |
| M19 | nur bestimmte Methoden (z. B. `DELETE`, `PUT`) | F2 (GET, HEAD, OPTIONS, `FOO`, POST, PATCH) | neu |
| M20 | Treffer = „Segment **beginnt** mit `..`“ oder „enthält `..`“ (Überblocken) | N1, N2, N9, K3 | neu |
| M21 | `;` am Segment abgeschnitten (`..;x` → `..`) | N2 | neu |
| M22 | `\` bzw. `%5c` als Trenner mitbehandelt (`\..\x` abgewiesen) | N5 | neu |
| M23 | `%` ohne Hex-Paar gilt als Dot (`%2%65%2e` abgewiesen) oder fehlerhaftes `%` löst Ausnahme/500 aus | N7, F-Form mit `%2` am Ende (`.%2`, `%2e%`) → kein 500 | neu |
| M24 | Fehlerpfad: Ausnahme im Zerlegen bei sehr langem/ leerem Ziel (z. B. `Substring`) | H4, P9 (leeres Ziel, `*`), `/` | neu |
| M25 | Abweisung hängt am Zustand (409 vor Einrichtung, 401 ohne Anmeldung) | O1, O9 | neu (= M12, M6 anders geschrieben) |
| M26 | Treffer ändert Zustand (Sperre ruft `next` trotzdem) | Z1, Z2 | neu — 400 gesendet **und** Eltern gelöscht |

## Entscheidungen (offen — Empfehlung gilt, bis der PO/architekt anders entscheidet)

| # | Frage | Empfehlung | Begründung |
|---|---|---|---|
| E1 | Wert genau `.`/`..` (Kürzel, Herkunftselement, Slug) schon beim Anlegen abweisen? (Frage des planer, Antwort architekt) | **ja**, als eigene Karte (nicht #274), 400 mit Formfehler am Eingang | Die Sperre schützt nur den **Server**; der **Browser** (WHATWG-URL) löst `.`/`..` und `%2e%2e` auch in `fetch` vor dem Senden auf, die Oberfläche kann den Wert nie sicher in den Pfad setzen (S3). Ein anlegbarer, aber nicht ansprechbarer Wert ist ein Fall ohne Ausweg. |
| E2 | Dot-Ziel außerhalb `/api` (Oberfläche, statische Dateien): 400 `{fehler}` statt 404 ohne Körper | **ja** (ADR-0079 Abschnitt 4) | Ein Unterschied nach Präfix wäre ein Orakel über die Form des Ziels; Browser senden nie Dot-Segmente. |
| E3 | `pfad_laenge` gekappt oder ungekappt? | **ungekappt** (Zahl, ≤ Kestrel-Grenze 8 KiB) | Eine Zahl enthält keinen Wert; Kappe würde das Rohziel einer Länge an einen Grenzwert angleichen und Probe L2 verwässern. |
| E4 | `Cache-Control: no-store` an der 400 | **Sollte**, wie ADR-0079 sagt (außerhalb `/api` fehlt der Kopf, unschädlich) | Körper nicht geheim. |
| E5 | Gilt `h2` an HTTPS der Anwendung (ALPN)? | Frage an den architekt: konfiguriert oder Kestrel-Standard (HTTP/1.1 **und** HTTP/2)? | Die Probe am Wegwerfhost zeigt gleichen Parser für HTTP/2; die Zeile H5 bleibt Sollte, bis geklärt ist, ob die Anwendung `h2` spricht. |
| E6 | Erwartung bei `OPTIONS` und `HEAD` an Dot-Ziel: 400, kein Körper bei HEAD | **ja** | `OPTIONS` gibt es in der API nicht als Weg; die Sperre ist methodenunabhängig. |
| E7 | Reihenfolge Kestrel → 400 `pfad.ungueltig` → 409 → 403 → 401/403 ist **bindend** (Architekturregel K8) | **ja** | Jede Verschiebung wäre ein Orakel (O1–O9). |

## Nicht abgedeckt (mit Grund)

- **L3**: kein Proxy/Webserver im Projekt.
- **Weitere Unicode-Punkt-Formen** (`%EF%BC%8E`, `%C0%AE`, `%u002e`): geprobt (N10), Kestrel löst nicht auf; ändert ein Update das, fängt es der Rohsocket-Test K7 (Kestrel-Probe) und macht die Zeilen rot.
- **HTTP/3**: nicht konfiguriert.
- **Mehrfach-Header/`X-Original-URL`/`X-Rewrite-URL`**: die Anwendung wertet sie nicht aus (nicht geprobt gegen die Anwendung, im Quelltext keine Leser — Grep im Bau prüfen, eine Zeile im Bericht des Bauschritts).
- **Browser-E2E für Dot-Ziele**: Browser lösen sie vor dem Senden auf (nicht erreichbar); nur S2 als Gegenprobe.
- **Timing-Orakel**: reine Zeichenkettenzerlegung, kein Datenzugriff vor der Prüfung (O14 nur als Zählung, kein Zeitmaß).
- **Schreibzugriff-Zähler** (Z): fehlt er in der Testsprache, genügt der Auszug vorher/nachher; Vermerk im Bericht des Bauschritts.
