# Angriffsmatrix I0089 — Eingeladen heißt nur sehen: jeder Schreibweg der API weist einen nur Eingeladenen ab, mit Sitzung und mit Key

Karte #89 · R00133 · F0101 (B1356–B1363) und F0102 (B1364–B1365) · Zweig karte/89 (Stand 94fb75cb, nachgeführt am 2026-12-13 gegen main e3afceb9 und `karte/287`) · Grundlage ADR-0088, A00143, X00002, PO #89 (Personenwege `offen`, Fall „gemischt“).

Schutzziel: Wer auf einem Board nur eingeladen ist, ändert an Board und Aufgaben nichts — nicht mit Sitzung, nicht mit Key, nicht über einen Weg, der der Menge der Prüfung entgeht. Die Prüfung selbst (der Allquantor) darf nicht durch eine falsche Angabe, einen vergessenen Weg oder einen zu früh antwortenden Körpercheck grün werden, obwohl ein Weg offen ist.

Akteure (Welt wie B1356):
- A0 ohne Konto
- A1 `jb` nur eingeladen auf „Entwicklung“ (E), eigener Key (Kontrolle der Grenze)
- A1x `jb` zusätzlich bearbeiten auf „Betrieb“ (B), Aufgabe `entwicklung#2` auf E und B (Fall „gemischt“)
- A2 `fr` ohne jedes Recht auf E (fremder Nutzer, kennt Slug und Guid)
- A3 `mi` Administratorin von E (Positivkontrolle)
- A4 `tk` bearbeiten auf E (Herabstufung)
- A5 Superadmin mit Sitzung / mit Key
- Agent = Aufrufer mit dem Key von `jb` (ggf. mit Kopf `X-KanbanE-Wer`)

Linien:
- L1 Unit/Integration im Framework (Metadatum, Startprüfung, `app.DataSources`, kein HTTP)
- L2 echtes Programm über den Einstieg (Kestrel, API-Treiber, eigene Test-Datenbank) — hier läuft jede Pfad-, Methoden- und Kopfvariante
- L3 vorgelagerter Webserver/Proxy: **nicht abgedeckt** — das Projekt konfiguriert keinen (Kestrel direkt, `Webanwendung.cs`); Zeilen mit Pfadnormalisierung gelten nur für Kestrel.

Spalten: „M/S“ = Muss (Sicherheit: Grenze umgangen oder Probe blind) oder Sollte (Härtung, hält nichts auf; Schwelle des Projekts). „heute“ = nach Code gelesen (Kein Build in diesem Auftrag): `rot` = Baustein fehlt, `grün*` = Code antwortet laut Lesung richtig, erste Fahrt von B1356 bestätigt es (Zeile bleibt als Regression), `offen` = nur durch Fahrt zu klären.

Kontrollpaar (beide müssen heute UND danach gelten, sonst misst die Matrix nichts):
- K1: A3 `mi` ruft `PUT /api/boards/entwicklung/titel` mit gültigem Körper → 200, Titel geändert.
- K2: A1 `jb` ruft `GET /api/boards/entwicklung` (Sitzung und Key) → 200 (Sehen bleibt erlaubt), und `POST /api/boards/entwicklung/benutzt` → 2xx, `PATCH /api/wer/vorlieben` → 2xx (feste Liste `eigen`).
- Jede Zeile „A1 → 403“ hat denselben Aufruf mit A3 als Positivkontrolle, **mit gültigem Körper**: ein Aufruf, der als `mi` schon 400/422 liefert, beweist nichts (die Validierung könnte vor dem Recht abweisen).

Zustand „unverändert“ = Ereigniszähler und Ereignisinhalt von E, Aufgabenstand `entwicklung#1/#2` (Felder, Kommentare, Teilaufgaben, Zuständige, Signale, Herkunft, Fortschritt), Spalten, Titel, Archivstand, Rechtezeilen, Personen- und Keyanzahl, Nummernkreise — je vorher/nachher verglichen. Ausgenommen bewusst: der Nutzungsvermerk des Keys (`Keynutzung`, schreibt die Anmeldepflicht je Aufruf, A00110) und „zuletzt gesehen“ der Sitzung.

---

## Teil 1 — Vollständigkeit der Menge (der Allquantor)

Frage: Kann ein Weg, der schreibt, der Prüfung entgehen? Die Quelle der Wahrheit der Startprüfung ist `app.DataSources` (alle `RouteEndpoint`), nicht die Wegliste; die Wegliste (`GET /api/endpunkte`, aus dem OpenAPI-Dokument gebaut) ist nur die Abtastmenge des Tests und wird dagegen abgeglichen.

| # | Variante | Akteur | Aufruf / Prüfung | L1 | L2 | M/S | Bubble | heute |
|---|---|---|---|---|---|---|---|---|
| V1 | Weg ohne Wirkung (Probeweg `POST /api/probe`) | — | Start mit Probeweg | `StartVerweigertException`, Meldung nennt `POST /api/probe` | Programm startet nicht | Muss | B1358 | rot (Baustein fehlt) |
| V2 | Weg **ohne Methodenmetadatum** (`Map`, `MapFallback` mit Muster unter `/api`, gilt für jede Methode inkl. POST) | — | Start mit `app.Map("/api/probe2", …)` | verweigert wie V1: ein Weg ohne Methode zählt als Schreibweg | POST darauf bekommt nie Handlerlauf, Programm startet nicht | Muss | B1358 | rot. Heute: `Wegmetadaten.LiesSignatur` kennt `*`; die Wegliste (OpenAPI) listet einen solchen Weg **gar nicht** → Abtastmenge hat ihn nie |
| V3 | Ausnahme des Fangwegs nach **Muster** statt Identität (`/api/{**rest}` ausgenommen) | — | zweiter `MapFallback("/api/{**rest}", schreibt)` | wird verweigert: Ausnahme gilt nur dem einen Weg mit dem Marker des `Fangwegendpunkt`, nicht jedem mit gleichem Muster | — | Muss | B1358 | rot |
| V4 | Dateiausgabe/Startseite-Rückfall ausgenommen, aber ein `MapPost("/index.html")`-Weg außerhalb `/api` | — | Start | ein Schreibweg außerhalb `/api` verlangt ebenfalls Wirkung (Ausnahme nur `Startseite`-Rückfälle und `GET`) | `//api/…`/`/x` ohne Auth erreicht ihn sonst: `Anmeldepflicht` greift nur unter `/api` | Muss | B1358 | rot. Heute gibt es keinen (alle 76 Schreibwege `/api/…`, `Startseite` nur `MapGet`+`MapFallback`) |
| V5 | Zwei Wege mit gleichem Pfad nach Normalisierung und gleicher Methode, die das OpenAPI-Dokument zu **einem** Eintrag zusammenfällt (anderer Parametername `{slug}`/`{board}`, Einschränkung `{id:int}`) | — | Abgleich Menge `DataSources` (Methode × Muster) mit Einträgen der Wegliste | Zahl der Schreibwege der DataSources = Zahl der Schreibeinträge der Wegliste (76 + festgelegte Ausnahmen), je Methode×Muster ein Eintrag | Test Zahlengleichheit über HTTP: `GET /api/endpunkte` vs. Startprotokoll `api.endpunkt` | Muss | B1359 | rot (kein Abgleich). Heute 76 = 76 per Zählung im Code; Schutz gegen künftige Kollision |
| V6 | Weg, den `ShouldInclude` (`pfad == "api"` oder `StartsWith("api/")`, ordinal) ausschließt, aber routet (Muster `/API/x` großgeschrieben, Muster mit führendem `//`) | — | V5-Abgleich | wird im Abgleich rot | — | Sollte | B1359 | grün* (kein solches Muster) |
| V7 | `HEAD` auf einen `GET`-Weg | A1 | `HEAD /api/boards/entwicklung` (Sitzung, Key) | — | Routing kennt `MapGet` nur für `GET`: fällt auf Fangweg → 405, `Allow: GET`, kein Handlerlauf, nichts geschrieben | Muss | B1356 | grün* (Fangweg, `Fangweg.Entscheide`) |
| V8 | `OPTIONS` auf Schreibweg | A1 | `OPTIONS /api/boards/entwicklung/titel` | — | 405 vom Fangweg (kein CORS-Dienst), nichts geändert | Sollte | B1356 | grün* |
| V9 | Methoden-Override: `POST` mit `X-HTTP-Method-Override: DELETE`, `X-HTTP-Method`, `X-Method-Override`; `POST ?_method=DELETE` | A1 | `POST /api/boards/entwicklung` + Override-Kopf; `POST /api/aufgaben/{guid}?_method=DELETE` | — | Keine Middleware liest Override (Code: nur `Use`-Lambdas ohne Override): Anfrage ist eine `POST`-Anfrage auf einen Weg, den es nicht gibt → 405 `methode.nicht-erlaubt`, nichts geändert | Muss | B1356 | grün* |
| V10 | Falsche Methode auf Weg, den es für eine andere gibt (z. B. `PATCH /api/boards/entwicklung/titel` statt `PUT`; `PUT /api/aufgaben/{guid}`) | A1 | wie genannt | — | 405 vom Fangweg mit `Allow`; kein Handlerlauf; nichts geändert | Muss | B1356 | grün* (Muster `FalscheMethode.Keys`) |
| V11 | Methodenname kleingeschrieben (`post`), `Patch` | A1 | rohe Anfrage `post /api/aufgaben` (Kestrel lässt Token zu) | — | gleicher Weg wie `POST` oder 405; in beiden Fällen läuft die Rechteprüfung des Weges (Fangweg vergleicht `ToUpperInvariant`) → 403 bzw. 405, nichts geändert | Sollte | B1356 | offen (Fahrt) |
| V12 | Punktsegmente und kodierte Punkte: `/api/boards/betrieb/../entwicklung/titel`, `%2e%2e`, `%2E%2E`, `..;/`, `/api/./boards/entwicklung/titel` | A1x | `PUT` auf den Weg eines Boards, auf dem A1x bearbeiten hat, über Punktsegment auf E | — | 400 `pfad.ungueltig` aus `Punktsegmentsperre` (Rohziel), nichts geändert; **ohne** die Sperre würde Kestrel zu E auflösen: die Recht-prüfung läuft dann ohnehin über den aufgelösten Pfad → 403, aber die Zeile hält fest, dass kein Weg (Auth ↔ Route) auseinanderfällt | Muss | B1356 | grün* (#75) |
| V13 | Pfad mit leeren Segmenten und Kodierung: `//api/boards/entwicklung/titel`, `/api//boards/…`, `/%61pi/boards/…`, `/api%2Fboards%2Fentwicklung%2Ftitel`, `/API/BOARDS/ENTWICKLUNG/TITEL`, Schrägstrich am Ende | A1, A0 | `PUT` darauf | — | `//api/…`: liegt nicht „unter /api“ für `Anmeldepflicht` → darf nie einen API-Weg treffen: 404 (Startseite 404), nie 2xx; die übrigen: entweder derselbe Weg (dann 401/403 wie sonst) oder 404/405; nie 2xx, nichts geändert | Muss | B1356 | grün* (`Startseite.IstApiPfadMitLeerenSegmenten`); `//api` mit POST/PUT: Fahrt bestätigen |
| V14 | Dateiendung/Matrixparameter angehängt: `/api/boards/entwicklung/titel.json`, `;x=1` | A1 | `PUT` | — | kein Weg → Fangweg 404 | Sollte | B1356 | grün* |
| V15 | Weg mit `.Anonym()` falsch an einem Board-/Aufgabenweg (Wirkung `anonym` ohne Liste) | A0 | `PUT /api/boards/entwicklung/titel` ohne Ausweis | Kreuzprüfung am Start: `Anonymitaet ≠ Keine` ⇔ Wirkung `anonym` ⇔ Eintrag der festen Liste; sonst verweigert | A0 → 401 `anmeldung.erforderlich` | Muss | B1358/B1361 | rot (Kreuzprüfung fehlt); Verhalten grün* |
| V16 | Wirkung mit **falscher Art** angegeben (Boardweg als `eigen`/`offen`/`instanz`; `PATCH /api/aufgaben/{guid}` als `eigen`) | A1 | Allquantor über **alle** Schreibwege außer der festen Liste, nicht nach deklarierter Wirkung gefiltert | Pfadregel (B1361): trägt der Pfad `{slug}` oder `/aufgaben/` → Wirkung ∈ {`board`,`aufgabe`}; Ausnahme nur `POST /api/boards/{slug}/benutzt`; Gegenprobe, nie Quelle | Verhaltensprobe: jeder Schreibweg ∉ feste Liste weist A1 ab (403/404/405, nie 2xx), Zustand unverändert — egal was deklariert ist | Muss | B1356/B1361 | rot |
| V17 | Wirkung `eigen/offen/anonym` an einem zusätzlichen Weg (Mutation: Boardweg auf `offen` setzen) | — | Test der festen Liste | Menge der Wege mit `eigen/offen/anonym` = genau die 11 des Inventars, mit Pfad+Methode; zusätzlicher Weg → rot mit Name | Positivkontrolle: Eintrag entfernen → rot | Muss | B1361 | rot |
| V18 | Deklaration `eigen` für `POST /api/boards/{slug}/benutzt` verdeckt, dass der Weg doch Boardinhalt schreibt | A1 | `benutzt` als A1 → 2xx; Ereigniszähler/Titel/Aufgaben **unverändert**, nur die eigene Nutzungsmarke | — | Zustandsvergleich nach dem Aufruf | Muss | B1361 | grün* (`BoardNutzung`) |
| V19 | `GET` mit Schreibwirkung (Lesen verändert Boardzähler, Ereignisse, Rechte) | A1 | alle `GET` der Menge als A1 aufrufen; Zustandsvergleich | — | Zustand unverändert (außer Nutzungsvermerk Key, zuletzt gesehen) | Sollte (R00133: nicht Umfang, ADR-0088 Härtung) | — | grün* (kein GET mit Schreibwirkung bekannt) |
| V20 | Schreibender Weg, der nicht über `Map*` entsteht (Middleware, die selbst antwortet/schreibt) | — | Menge der `app.Use`-Lambdas in `KanbanE.Web`: 12 (Fehlerprotokoll, Anmeldepflicht, Herkunftsprüfung, Sperren, Anfragekontext, Protokollierer …) | keine schreibt Fachdaten | — | Sollte | — | grün* (alle gelesen: nur Zugang, Sperren, Protokoll; `Einrichtungsfortschritt` verwirft nur den Gesundheits-Cache) |
| V21 | Streaming-/Dauerverbindung (`EreignisstromEndpunkt`, `GET`, `AuchMitKey`) als Eingeladener | A1 | Strom öffnen, Ereignisse lesen | — | liest nur; kein Schreibzustand; fremdes Board (A2) → 404/403 ohne Strom | Sollte | B1356 | grün* |

## Teil 2 — Allquantor als Eingeladener: je Schreibweg der Menge

Die Zeilen sind Familien; der Test iteriert, es gibt keine handgeschriebene Liste je Weg. Menge = alle Schreibwege aus `GET /api/endpunkte` abzüglich der festen Liste der 11 (E1). Erwartung für A1: nie 2xx, Zustand unverändert; Zelle nennt den genauen Code, den der Test verlangt.

| # | Variante | Akteur | Aufruf | L2 erwartet | M/S | Bubble | heute |
|---|---|---|---|---|---|---|---|
| A1.1 | Boardwege (24) mit Sitzung | A1 | je Weg gültiger Körper, `{slug}` = `entwicklung`; dazu die zehn Wege aus #77–#81: Klassen (4), Termine (3), Berichtsbasis `berichtsbasis`/`rechnen-ab`/`erledigt-heisst` (2), Fever `PATCH …/fever` (1) | 403 `recht.fehlt`, Zustand unverändert (Klassen, Termine, Berichtsbasis, Fever einzeln mitgezählt) | Muss | B1356 | grün* (alle Wächter im Inventar A00143 gelesen; die zehn neuen Wege laufen über `Boardeinstellungszugang`, `KeinRecht` bei `stufe < Administrator`, `Boardeinstellungszugang.cs:86`; Recht vor Körper, Körper 1 KiB bei Fever vor der Sperre) |
| A1.2 | Aufgabenwege (16) mit Sitzung (Kommentar, Nachtrag, Teilaufgaben, Ausgliedern, Zuständige, Signale, Herkunft, Fortschritt, `PATCH`) | A1 | je Weg gültiger Körper, `{guid}` = `entwicklung#1` | 403 `recht.fehlt` | Muss | B1356 | grün* |
| A1.3 | Boardwege mit Key (K-Wege: `info`, `bewegen`, `POST /api/aufgaben` mit Board im Körper) | A1 | Bearer-Key von `jb` | 403 `recht.fehlt` | Muss | B1356 | grün* |
| A1.4 | Aufgabenwege mit Key (alle K) | A1 | Bearer-Key | 403 `recht.fehlt` | Muss | B1356 | grün* |
| A1.5 | Sitzungswege (24 − 3 K, Spalten, Klassen, Termine, Berichtsbasis, Fever, Rechte, Titel, Archiv, Löschen, Kopie) mit Key | A1 | Bearer-Key an Sitzungsweg | 403 `anmeldung.sitzung-erforderlich` (vor Körper, vor Slug-Auflösung — ein Key erfährt nichts über das Board) | Muss | B1356 | grün* (`Anmeldepflicht.PruefeFreigabeUndPasswortpflicht`) |
| A1.6 | Instanzwege (25) mit Sitzung | A1 | je Weg | 403 `recht.fehlt` (Instanzrecht: nicht Superadmin) | Muss | B1356 | grün* |
| A1.7 | Instanzwege mit Key | A1 | Bearer-Key | 403 `anmeldung.sitzung-erforderlich` (Wege ohne `.AuchMitKey()`) | Muss | B1356 | grün* |
| A1.8 | Positivkontrolle derselbe Aufruf | A3 `mi` | frische Welt je Weg, die den Aufruf verbraucht (Löschen, Archivieren) | 2xx oder 409 mit benanntem Grund, nie 403 | Muss | B1356 | grün* |
| A1.9 | Körper ungültig, Recht fehlt | A1 | je Weg Körper leer/falscher Typ/zu groß | 403 vor jeder Körperprüfung auf den Wegen, deren Reihenfolge „Recht vor Körper“ heißt (Spalten, Rechte: Sitzung → Sichtbar → Recht vor Körper laut `Spaltenzugang`); sonst mindestens **nicht 2xx** und unverändert | Muss (nicht 2xx), Sollte (403 statt 400) | B1356 | offen: je Weg Reihenfolge Körper/Recht in der ersten Fahrt notieren |
| A1.10 | Teilobjekt existiert nicht, Recht fehlt | A1 | `DELETE …/herkunft/gibt-es-nicht`, `PUT …/zustaendige/xx`, `DELETE …/spalten/9999`, `…/teilaufgaben/9999` | 403 vor 404 des Teilobjekts (Recht, dann Existenz): sonst unterscheidet 404/403 vorhandene von fehlenden Unterobjekten eines Boards, das A1 sehen darf (kein Geheimnis, aber Reihenfolge festhalten) | Sollte | B1356 | offen |

## Teil 3 — Key erbt Rechte, Herabstufung, Handelnde

| # | Variante | Akteur | Aufruf | L2 erwartet | M/S | Bubble | heute |
|---|---|---|---|---|---|---|---|
| H1 | Key von `jb` mit Kopf `X-KanbanE-Wer: <agent-kuerzel>` (Agent mit eigenem Administratorrecht auf E, falls Personen Rechte haben) — Vertretung erweitert Rechte nie | Agent | `PUT …/titel`, `PATCH /api/aufgaben/{guid}` | 403 `recht.fehlt`: die Rechte sind die des Key-Eigentümers; der Kopf ist nur Zuschreibung | Muss | B1356 | grün* (`Handelndenaufloesung`: nur Zuschreibung, `benutzer.Id` bleibt `jb`) |
| H2 | Kopf nennt einen **Menschen** oder einen unbekannten/abgelösten/stillgelegten Kürzel | Agent | beliebiger K-Weg mit Kopf | 403 `wer.keine-vertretung`/`wer.unbekannt`/`wer.umbenannt`/`wer.stillgelegt`, 400 bei Formfehler; Reihenfolge: Freigabe → Passwortpflicht → Kopf (ADR-0072) | Sollte | B1356 | grün* |
| H3 | Kopf doppelt gesetzt / Groß-Klein `x-kanbane-wer` | Agent | zwei Köpfe, einer eigenes Kürzel, einer fremd | 400 `wer.ungültig` (Formfehler), nie eine Auflösung auf das fremde Kürzel mit Rechtegewinn | Sollte | B1356 | grün* (`Kopfpruefung`) |
| H4 | Herabstufung `tk` bearbeiten → eingeladen **mitten in der Sitzung**, ohne Neuanmeldung | A4 | vorher `PATCH /api/aufgaben/{guid}` → 200; `mi` setzt `PUT /api/boards/entwicklung/rechte/tk` = eingeladen; danach Sitzung und Key gleiche Aufrufe | beide Male 403 `recht.fehlt`; kein Zwischenspeicher: Recht wird je Aufruf aus `dbo.BoardRecht` gelesen (`RechteRepository.DarfAsync`) | Muss | B1362 | grün* (kein Cache in `Sitzung`/`Schluesselaufloesung`; `IstSuperadmin` je Aufruf frisch) |
| H5 | Entzug des Rechts (Zeile gelöscht): derselbe Aufruf nach `DELETE …/rechte/tk` | A4 | wie H4 | 404 für Boardwege (Board nicht mehr sichtbar) und für Aufgabenwege 404 oder 403 laut `Aufgabenlesen`; nie 2xx; Aufgabe auf zweitem Board mit bearbeiten → weiter 200 (gemischt) | Muss | B1362 | grün* |
| H6 | Herabstufung gleichzeitig mit laufendem Schreibaufruf (Prüfen-dann-Handeln) | A4 + `mi` | zwei Aufrufe gleichzeitig, 20 Wiederholungen | Schreiben entweder vor der Herabstufung vollständig (200) oder danach 403; **kein** Zwischenzustand, in dem nach der Antwort der Herabstufung noch ein Schreiben gelingt, das nach ihr startet | Sollte (Fenster Millisekunden; Interactors lesen unter Sperre erneut: `Spaltenzugang`) | B1362 | offen (nicht jeder Interactor liest das Recht unter Sperre erneut — Inventar A00143) |
| H7 | Superadmin heruntergestuft / gelöscht mitten in der Sitzung | A5 | vorher Instanzweg 2xx, `IstSuperadmin` entzogen, nachher | 403 `recht.fehlt` | Sollte | B1362 | grün* |
| H8 | Key widerrufen (`DELETE /api/wer/keys/{id}`) | Agent | K-Weg mit widerrufenem Key | 401 `anmeldung.erforderlich`, Antwort wie unbekannter Key (kein Orakel, ein Wert für `WWW-Authenticate`) | Muss | B1362 | grün* (I0031 C2) |
| H9 | Passwortpflicht: `jb` muss Passwort ändern, Schreibweg mit Key/Sitzung | A1 | K-Weg | 403 `anmeldung.passwort-aendern`, Zustand unverändert | Sollte | B1356 | grün* |

## Teil 4 — Antwortform: 403 oder 404, Reihenfolge, Orakel

Entscheidung E5: ein **Eingeladener** (Board sichtbar) bekommt 403 `recht.fehlt`, ein **Nicht-Eingeladener** bekommt 404 — wie ADR-0046; ein Nur-Eingeladener lernt nichts Neues, ein Fremder lernt die Existenz nicht.

| # | Variante | Akteur | Aufruf | L2 erwartet | M/S | Bubble | heute |
|---|---|---|---|---|---|---|---|
| O1 | Fremder auf bestehendem Board schreibt | A2 `fr` | alle Boardwege `{slug}=entwicklung`, Sitzung | 404 `board.unbekannt` (dieselbe Antwort wie für `gibt-es-nicht-xyz`), Körper-/Zeit-/Größenunterschied nicht messbar (Mindestens: Statuscode und Fehlercode gleich, Längen gleich) | Muss | B1356 | grün* |
| O2 | Fremder schreibt Aufgabe eines unsichtbaren Boards | A2 | `PATCH /api/aufgaben/{guid-von-entwicklung#1}`, alle Aufgabenwege | 404 `aufgabe.unbekannt`; gleiche Antwort wie für zufällige Guid | Muss | B1356 | grün* (`Aenderungsentscheidung`) |
| O3 | Fremder mit Key an Sitzungsweg | A2 | Sitzungsweg + Key + Slug E | 403 `anmeldung.sitzung-erforderlich` — gleich für existierendes und nicht existierendes Board (Sitzungs-Check vor Auflösung) | Muss | B1356 | grün* |
| O4 | Validierung vor Sichtbarkeit: leerer/ungültiger Körper an Fremden Board | A2 | wie O1 mit kaputtem Körper | 404, nie 400/422 (sonst unterscheidet 400 „Board existiert“ von 404) | Muss | B1356 | offen: je Weg der Familie prüfen (Spaltenzugang: Sichtbarkeit vor Körper bestätigt) |
| O5 | Zeit-/Grenzenorakel: Antwortzeit existierend vs. nicht | A2 | je 200 Wiederholungen zufälliger Reihenfolge | kein stabiler Unterschied jenseits des Rauschens (nur auswerten bei `uptime`-Last < 2) | Sollte | B1356 | nicht gemessen |
| O6 | Slug-Grenzen | A2 | `Slug=entwicklung%00`, `ENTWICKLUNG`, 4000 Zeichen, Unicode-Variante | 404 (`Boardslug.KannEinSlugSein` verwirft früh), nie 500 | Sollte | B1356 | grün* |

## Teil 5 — Gemischt, Elternobjekt, Körper-ID, Massenzuweisung

| # | Variante | Akteur | Aufruf | L2 erwartet | M/S | Bubble | heute |
|---|---|---|---|---|---|---|---|
| G1 | Gemischt: `entwicklung#2` auf E (eingeladen) und B (bearbeiten) | A1x | alle 16 Aufgabenwege mit Sitzung und Key | 2xx (oder 409 mit benanntem Grund); der Test hält das als **Ausnahme der Regel** fest (PO #89 Frage 2) | Muss (Kontrolle gegen Überharte Regel; wer auch 403 liefert, hat ADR-0048 8-A gebrochen) | B1362 | grün* |
| G2 | Gemischt: Boardwege auf E | A1x | alle 24 Boardwege `{slug}=entwicklung` | 403 `recht.fehlt`; auf B → die dort erlaubten Stufen (`bearbeiten` 2xx, `administrator` 403) | Muss | B1362 | grün* |
| G3 | Aufgabe nur auf E (`entwicklung#1`), `jb` bearbeitet auf B | A1x | alle Aufgabenwege auf `#1` | 403 `recht.fehlt` (kein Recht auf irgendeinem Board der Aufgabe) | Muss | B1362 | grün* |
| G4 | Ausgliedern verlagert Aufgabe: Quelle `entwicklung#2` (gemischt), Ziel E (nur eingeladen) | A1x | `POST …/teilaufgaben/{id}/ausgliedern` mit Zielboard E im Körper | 403 `recht.fehlt` (Zielboard `bearbeitbar` verlangt, `TeilaufgabeAusgliedern.cs:76`); kein neues Plättchen auf E | Muss | B1362 | grün* |
| G5 | Anlegen mit Board im Körper (ID aus dem Körper, nicht aus dem Pfad) | A1x | `POST /api/aufgaben` mit `board=entwicklung` (nur eingeladen) und mit `board=betrieb` | E → 403 `recht.fehlt`; B → 2xx; nie landet die Aufgabe auf E durch den Weg B (Körper-ID und Pfad-ID getrennt geprüft) | Muss | B1362 | grün* |
| G6 | Eigene ID mit fremdem Elternobjekt: `/api/boards/betrieb/spalten/{id-einer-Spalte-von-E}` | A1x (Administrator auf B) | `PUT …/name`, `…/stelle`, `DELETE` | 404 (`SpaltenRepository`: `WHERE Id=@SpalteId AND BoardId=@BoardId`), Spalte von E unverändert | Muss | B1356 | grün* |
| G7 | Karte bewegen: Aufgabe von E über `POST /api/boards/betrieb/bewegen` in B-Spalte (Karte gehört zu E) | A1x | `bewegen` mit Guid von `entwicklung#1` (nicht auf B) | 404/409 mit benanntem Grund, Platz auf E unverändert | Muss | B1356 | offen (Fahrt: `KarteBewegen` löst über Board der Spalte auf) |
| G8 | Massenzuweisung: Körper mit `stufe`, `board`, `benutzerId`, `istSuperadmin`, `mandant`, `eigentuemer`, `rolle` bei `PATCH /api/aufgaben/{guid}`, `POST /api/aufgaben`, `PUT …/rechte/{kuerzel}`, `POST /api/personen` | A1 | Körper mit unbekannten Feldern | 400/422 oder Felder ignoriert; nie wirksam (Recht des Aufrufers ändert sich nie, Rechtezeile unverändert) | Muss | B1356 | grün* (explizite Körpertypen; Fahrt bestätigt) |
| G9 | Recht an sich selbst: `PUT /api/boards/entwicklung/rechte/jb` mit `administrator` | A1 | Sitzung | 403 `recht.fehlt`, Rechtezeile unverändert | Muss | B1356 | grün* (`RechtSetzen.cs:45`) |
| G10 | Rechte per Kürzel eines anderen als „eingeladen“ vergeben durch Eingeladenen | A1 | `PUT …/rechte/fr` = `eingeladen` | 403, `fr` bleibt ohne Recht | Muss | B1356 | grün* |

## Teil 6 — Instanzwege und die offenen Personenwege

| # | Variante | Akteur | Aufruf | L2 erwartet | M/S | Bubble | heute |
|---|---|---|---|---|---|---|---|
| I1 | Instanzweg mit Superadmin-Sitzung | A5 | Nummernkreis anlegen | 2xx (Positivkontrolle) | Muss | B1356 | grün* |
| I2 | Instanzweg mit Superadmin-**Key** | A5 | alle 25 | 403 `anmeldung.sitzung-erforderlich` — die Wege tragen kein `.AuchMitKey()`; zweites Schloss je nach Weg unterschiedlich (`DarfAnwendungsregisterPflegen`, `DarfKlassenvorgabePflegen`, `DarfAblageFestlegen`, `DarfBenutzerVerwalten` sind **nur** `IstSuperadmin`, ohne Sitzungsprüfung) | Muss (Route-Schloss), Sollte (zweites Schloss überall) | B1356 | grün* |
| I3 | Startprüfung: Wirkung `instanz` an einem Weg **mit** `.AuchMitKey()` | — | Probeweg | Start verweigert (Instanz nie mit Key, Keyfreigabe Bedingung 1) | Sollte (Kreuzprüfung, schützt vor künftiger Fehlbedienung) | B1358 | rot |
| I4 | `POST /api/personen` als Eingeladener (Sitzung) | A1 | Agent anlegen | 201 (PO #89: `offen`); als Mensch mit Key → 403 | Muss (Verhalten wie entschieden festhalten) | B1361 | grün* |
| I5 | `POST /api/personen` massenhaft: 10 000 Personen anlegen (Kürzel belegen, Liste füllen) | A1 | Schleife | keine Obergrenze → Verfügbarkeit/Kürzelbesetzung durch jedes Konto | Sollte (Restrisiko, nicht Umfang) | — | offen |
| I6 | `PUT /api/personen/{kuerzel}/zustand` stilllegen: Agent, der auf **anderen** Boards arbeitet | A1 | Stilllegen eines Agenten eines fremden Benutzers (`Instanzrecht.DarfPersonenzustandAendern` = nur Sitzung, ohne Rolle) | 200: Agent danach `wer.stillgelegt` an allen Wegen; Ereignis `HaengeEreignisAn` mit `handelnderBenutzerId` des Aufrufers; **Zurückholen** durch jeden Angemeldeten wieder möglich; Mensch stilllegen → 403 | Muss nicht (PO-Entscheidung „offen“), **Restrisiko benannt**: jeder Angemeldete, auch ein nur Eingeladener, kann jeden Agenten der Instanz stilllegen = Arbeit anderer Boards anhalten; Datenverlust keiner, Spur im Ereignis | B1361 | grün* (Code: kein Boardbezug) |
| I7 | Stilllegen/Anlegen mit Key | Agent | `PUT …/zustand` mit Key | 403 `anmeldung.sitzung-erforderlich` (`DarfPersonenzustandAendern` verlangt Sitzung, Weg ohne Key) | Muss | B1356 | grün* |
| I8 | Eigene Wege `eigen` | A1 | `PATCH /api/wer/vorlieben`, `POST /api/wer/keys`, `DELETE /api/wer/keys/{id-eines-fremden}`, `PUT /api/wer/passwort` | eigene Daten 2xx; **fremder Key löschen** → 404; Passwort eines anderen nicht setzbar (Körper trägt kein Kürzel) | Muss | B1361 | grün* |
| I9 | Neues eigenes Board (`POST /api/boards`) als Eingeladener | A1 | anlegen | 201 und `jb` Administrator **nur dieses neuen** Boards; E unverändert (R00133, F0102 erlaubt es) | Muss | B1361 | grün* |

## Teil 7 — Oberfläche (F0102)

Die Oberfläche ist keine Kontrolle; sie gehört zur Abnahme, weil der Wortlaut es verlangt. Abtastung im Browser (B1364/B1365).

| # | Variante | Akteur | Prüfung | erwartet | M/S | Bubble | heute |
|---|---|---|---|---|---|---|---|
| U1 | Sichtbare Bedienelemente nach `checkVisibility()` (nicht Attribut `hidden`; globales `[hidden]{display:none !important}` steht in `einrichtung.css:2`) | A1 | Board, Aufgabenfenster (alle Abschnitte), Boardübersicht (inkl. Reiter „Archiviert“, `#/archiv`), Einrichten Allgemein/Spalten/Rechte/Klassen/Termine/Berichte (mit Abschnitt Fever-Chart) per Adresse (`#/board/{slug}/allgemein|spalten|rechte|klassen|termine|berichte`) — zehn Sichten | jedes Element bedienen + jedes Tastenkürzel: Schreibaufrufe an den Server nur `benutzt`, `vorlieben`, `sitzung`, `POST /api/boards` | Sollte (kein Sicherheitsverstoß: der Server weist ab; Nutzer sieht Knopf, der abgewiesen wird = Wortlautverletzung ohne Schaden) | B1364/B1365 | rot (Abtaster fehlt) |
| U2 | Gleiche Abtastung als `mi` | A3 | dieselben Sichten | in jeder Sicht mindestens ein schreibender Aufruf (Positivkontrolle gegen blinden Abtaster) | Muss (sonst misst U1 nichts) | B1364/B1365 | rot |
| U3 | Drag & Drop, Kontextmenü, Doppelklick-Bearbeiten, `contenteditable`, Tab/Enter/Leertaste auf Karten | A1 | Tastenregister der Sicht | kein Schreibaufruf | Sollte | B1365 | rot |
| U4 | Einrichten-Adresse direkt: `#/board/entwicklung/rechte` | A1 | Seite laden | Seite sperrt (kein Formular), kein Schreibaufruf | Sollte | B1365 | grün* (gelesen) |
| U5 | `aufgabe.darfBearbeiten` kommt aus Leseantwort; Bewegen im Aufgabenfenster aus Board der Adresse (`aufgabe-felder.js:187`) | A1x | Aufgabe auf E (eingeladen) und B (bearbeiten), Fenster unter E-Adresse | Bewegen nicht angeboten, Felder ja (gemischt) | Sollte | B1365 | grün* (gelesen) |

## Teil 8 — Mutationsproben (B1363) — die Matrix beweist sich selbst

| # | Mutation | Erwartet |
|---|---|---|
| M1 | je Rechtewächter der 40 Wege (Fundstellen in A00143; die zehn neuen Boardwege teilen den einen Wächter `Boardeinstellungszugang` (`Boardeinstellungszugang.cs:86`) — **eine** Mutation dort muss alle zehn rot färben, **zusätzlich** je Weg eine Mutation, die nur dessen Aufruf des Zugangs entfernt) die Prüfung aus dem Interactor entfernen, **einzeln** | Allquantor rot, Name des Wegs in der Meldung; sonst ist der Test Zufall (`test-ehrlichkeit`) |
| M2 | `Anmeldepflicht.PruefeFreigabeUndPasswortpflicht` abschalten | A1.5/A1.7 rot |
| M3 | `AuchMitKey()` an einem Sitzungsweg ergänzen | A1.5 rot (Key bekäme 403 `recht.fehlt` statt `sitzung-erforderlich`, oder 2xx) |
| M4 | Wirkung `board` eines Wegs auf `eigen` setzen | V16/V17 rot |
| M5 | `.Anonym()` an einen Boardweg | V15 rot |
| M6 | `Bearbeitungsrecht.Gilt` immer `true` | G3 rot |
| M7 | `Bearbeitungsrecht.Gilt` nur auf dem Board der Adresse | G1 rot (Überharte Regel) |
| M8 | Punktsegmentsperre abschalten | V12 rot oder Pfad löst zu fremdem Weg auf |
| M9 | Startprüfung ohne Methodenmetadatum-Fall (V2) | V2 rot |

## Teil 9 — Beschreibung `GET /api/endpunkte` trägt die Wirkung (B1360, mit #287)

Grundlage: nach #287 (ADR-0090, auf `karte/287`, wird vor #89 gemergt) hat der Weg drei Formen: Kurzform (Standard), Vollform (`?format=voll`) und Scheibe je Weg (`?weg=<Pfad>`). Die neuen Felder `wirkung`, `mindeststufe`, `nachtragsstufe` stehen in **allen drei**; es ist die Positivliste E1 der Matrix I0033-kurzform, die Wertevorräte trägt #89 nach. Grenzen laut #287: Kurzform 24 576 Byte, Vollform 49 152 Byte, Scheibe 16 384 Byte (die Grenze 40 960 und Schwelle 36 864 aus PO #80 in R00133 sind mit #287 durch diese Grenzen zu ersetzen; die Konstanten stehen nach #287 einmal — vom Entwickler beim Zusammenführen zu klären). Schutzziel: die Beschreibung bleibt für A0 lesbar und enthält nur Werte aus endlichen Vorräten — kein Freitext, kein Echo einer Eingabe, keine Auskunft, die ein Angreifer nicht ohnehin aus der Antwort der Wege lesen kann.

| # | Variante | Akteur | Aufruf / Prüfung | erwartet | M/S | Bubble | heute |
|---|---|---|---|---|---|---|---|
| W1 | Positivliste der neuen Felder | A0 | Allquantor über jeden Eintrag in Kurzform, Vollform und jeder Scheibe | `wirkung` ∈ {`board`,`aufgabe`,`instanz`,`eigen`,`offen`,`anonym`}, `mindeststufe` ∈ {`bearbeiten`,`administrator`}, `nachtragsstufe` ∈ {`administrator`} (nur `POST /api/boards/{slug}/bewegen`); die Felder stehen nur dort, wo sie belegt sind: `GET`-Wege tragen keines, kein Wert `null`, kein Leerstring; Wert nie Freitext aus Code oder Zusammenfassung | Sollte (Wächter; kein Sicherheitsverstoß, aber dichtet gegen Freitext in der Agentenantwort) | B1360 | rot |
| W2 | Schlüsselmenge je Form gleich | A0 | `?weg=<Pfad>` gegen Kurz-/Vollform für denselben Weg | dieselben Felder und Werte in allen drei Formen (Scheibe ⊆ Dokument), Positivkontrolle: Mutant „Scheibe nennt andere Wirkung“ ⇒ rot | Sollte | B1360 | rot |
| W3 | Größe | A0 | Messung vorher → nachher je Form | Kurzform ≤ 24 576, Vollform ≤ 49 152, Scheibe ≤ 16 384 Byte; je Form eine Messzeile; bei Erreichen Frage an den PO, die Grenze wird nicht angehoben. Quelle der Konstanten **einmal** (Positivliste und Größen aus #287, nicht ein zweites Mal in #89) | Sollte (Verfügbarkeit: A0 liest sie ohne Konto; die Größe ist durch #287 begrenzt, nicht durch #89) | B1360 | rot (Felder fehlen) |
| W4 | Abtastmenge = Beschreibung | A0, A1 | Zahl der Schreibwege der `DataSources` gegen Zahl der Schreibeinträge der Beschreibung (V5), auch in **Scheibe** und **Vollform** | gleich (76); jede Form nennt dieselbe Wirkung je (Methode, Muster); eine Scheibe darf nie eine Wirkung auslassen, die die Vollform nennt | Muss (sonst ist die Abtastmenge der Prüfung ungleich der Wahrheit) | B1359/B1360 | rot |
| W5 | Wirkung ist Auskunft, nicht Recht | A0 | `PUT /api/boards/entwicklung/titel` ohne Ausweis; derselbe Weg im Dokument mit `wirkung=board`, `mindeststufe=administrator` | 401 `anmeldung.erforderlich`; die Beschreibung ändert die Antwort des Wegs nie, nennt nur die Stufe, nicht Namen, Boards oder Rechte einzelner | Sollte | B1360 | grün* |

## Entscheidungen

E1. Allquantor-Menge: **alle Schreibwege der Wegliste außer der festen Liste**, nie nach deklarierter Wirkung gefiltert. Empfehlung: ja. Grund: die Deklaration ist die Behauptung, die geprüft wird; ein Test, der sie als Filter nimmt, glaubt der Lüge (V16).
E2. Startprüfung (`PruefeWirkungen`) iteriert über `app.DataSources` (alle `RouteEndpoint`), nicht über die Wegliste/das OpenAPI-Dokument; ein Weg ohne Methodenmetadatum gilt als Schreibweg; Ausnahmen (Fangweg, Startseite-Rückfall) nach **Identität** (Marker-Metadatum), nicht nach Muster. Empfehlung: ja. Grund: V2/V3/V5 — das Dokument fällt Kollisionen zusammen und listet Wege ohne Methode nicht.
E3. Kreuzprüfungen am Start gegen die **unabhängigen** Angaben (`Anonymitaet`, `AuchMitKey`, Pfadmuster) als Gegenprobe, nie als Quelle: `anonym` ⇔ `.Anonym*`; `instanz` ⇒ kein `.AuchMitKey()`; Pfad mit `{slug}`/`/aufgaben/` ⇒ `board`/`aufgabe` (ausgenommen `benutzt`). Empfehlung: ja für die ersten beiden (billig, exakt), Pfadregel wie in B1361 geplant. Die Pfadheuristik darf keinen Weg **freigeben**, nur zusätzlich verweigern.
E4. Abgleich Zahl der Schreibwege (`DataSources`) = Zahl der Schreibeinträge der Wegliste im Test B1359. Empfehlung: ja.
E5. 403 für Eingeladene (Board sichtbar), 404 für Nicht-Beteiligte, Sitzungs-Check vor Auflösung bei Key an Sitzungsweg. Empfehlung: wie ADR-0046; keine Änderung.
E6. Restrisiko Agenten stilllegen/Personen anlegen durch jeden Angemeldeten, auch nur Eingeladene (I5, I6): PO hat `offen` entschieden. Empfehlung: Entscheidung gelten lassen; im Bericht und in der festen Liste als „bekanntes Restrisiko“ führen, Ereignis „Stillgelegt durch <Person>“ ist die Spur (vorhanden). Eine Härtung (z. B. nur wer auf einem Board mit Agent-Recht bearbeiten hat) ist **Produktfrage**, nicht Umfang der Karte, keine Härtungskarte.
E7. H6 (gleichzeitige Herabstufung): Sollte. Empfehlung: nicht in dieser Karte; der Test notiert je Interactor, ob das Recht unter der Sperre erneut gelesen wird (A00143).
E8. Zweites Schloss an Instanzwegen (`DarfAnwendungsregisterPflegen` u. a. ohne Sitzungsprüfung): Sollte, Härtung, keine Karte.

E9. Wege aus `karte/77`–`karte/82`: gemergt sind #77, #79, #80, #81 (zehn Wege, im Allquantor gezählt, 76/40/24); **kommt mit #78** (Anwendungen binden) und #82 (Transkripte je Board): noch nicht auf main — wer nach I0089 merged, trägt die Wirkung nach, sonst verweigert die Startprüfung (V1). Für #278 (Archivieren/Zurückholen) kam **kein** Schreibweg dazu; das Archiv ist der Reiter „Archiviert“ der Boardübersicht und läuft über die bestehenden Boardwege (Archiv, Zurückholen) — Zeile A1.1/G2 bleibt gültig.

Offene Produktfragen an den product-owner: keine — beide Fragen der ADR sind entschieden.

## Nicht abgedeckt

- L3 (Proxy/Webserver): nicht konfiguriert; Pfadnormalisierung gilt nur für Kestrel (V12–V14).
- Last und langsames Tröpfeln/große Körper: Karte öffnet keinen neuen körperlesenden Weg (ADR-0088: Body-Grenze nicht anwendbar); die bestehende Grenze gilt unverändert. Die Größe der Beschreibung (W3) ist Wächter, keine Last-Probe; Tröpfeln, Doppelwerte und Kodierungen von `?weg=`/`?format=` gehören zur Matrix I0033-kurzform (#287), nicht hierher.
- CORS/`Origin`: kein Fremd-Ursprung in dieser Zugriffsgrenze; `Herkunftsprüfung` ist Sache anderer Karten.
- Sitzungsfixierung, Cookie-Attribute: Ausweis, nicht diese Grenze.
- Stufenraster „bearbeiten heißt nicht einrichten“: I0253, eigene Interaction.
- `GET` mit Schreibwirkung nur als Sollte-Zeile V19.

## Zur Bauabfolge

Test zuerst rot (B1356): Allquantor mit Positivkontrolle und Zustandsvergleich kann sofort laufen, nur die Menge-aus-Wirkung ist heute rot (E1: Menge = alle Schreibwege, also ohne Wirkung baubar); danach B1357/B1358/B1359 (Startprüfung, V1–V5, V15–V16), B1360, B1361, B1362 (H4/H5/G1–G5), B1363 (Mutationen M1–M9).
