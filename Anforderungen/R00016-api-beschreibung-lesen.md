---
id: R00016
status: Neu
datum: 2026-11-30
---

# R00016: API-Beschreibung lesen

## Beschreibung

Wer kanbanE über die API ansprechen will, liest ohne Anmeldung und ohne Key, welche Wege die Instanz hat. Es gibt drei Wege dafür: `GET /api/openapi.json` liefert die vollständige Beschreibung als OpenAPI 3.1, `GET /api/endpunkte` die knappe Liste als JSON und `GET /api` eine lesbare Seite. Jeder Weg unter `/api`, den die Instanz annimmt, steht in allen drei Sichten. Je Weg stehen dort Körper, Abfrageparameter, Antworten samt Fehlercodes und ob der Weg ohne Anmeldung geht. Ein neuer Weg erscheint ohne Handarbeit an einer Liste, und ein Weg ohne Beschreibung macht das Gate rot.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 (Weboberfläche und REST-API gleichberechtigt), Nutzer „Agenten, vor allem Instanzen der Software Factory“, Leitplanken 1 (ein Prozess, nichts von außen), 6 (Gleichberechtigung: der Agent erkundet die API selbst) und 11 (Protokoll ohne Inhalte).

Hinweis zum Domänenwissen: „API-Beschreibung“ und „Weg“ fehlen im Glossar. Diese Anforderung nennt einen **Weg** das Paar aus Methode und Pfad unter `/api`, so wie es die Protokollzeile `api.endpunkt` beim Start nennt. Die **API-Beschreibung** ist das eine Dokument mit seinen drei Sichten (Offene Fragen).

### Domänenbezug
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Einrichtung](../Dokumentation/Domaenenwissen/D00012-einrichtung.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)
- [Wartezeit](../Dokumentation/Domaenenwissen/D00030-wartezeit.md)
- [Protokollzeile](../Dokumentation/Domaenenwissen/D00024-protokollzeile.md)
- [Ereignisname (Protokoll)](../Dokumentation/Domaenenwissen/D00026-ereignisname-protokoll.md)

## User Stories

### US-1

**Ein Agent erkundet eine frische Instanz**

Als Agent der Software Factory, dem noch niemand einen Key gegeben hat, möchte ich die Wege der Instanz ohne Anmeldung lesen, damit ich weiß, was ich mit einem Key später tun kann und wie ich ihn benutze.

**Szenario: Liste und Dokument ohne Anmeldung**
- **Gegeben** eine Instanz, deren Einrichtung noch offen ist, und ein Aufruf ohne Cookie und ohne Key
- **Wenn** der Agent `GET /api/endpunkte` und `GET /api/openapi.json` ruft, oder `GET /api/endpunkte?weg=<Pfad>` für einen Weg
- **Dann** antworten beide mit 200 und JSON; die Liste nennt unter anderem `POST /api/einrichtung/superadmin` mit `anonym` `einrichtung` und `GET /api/boards` mit `anonym` `nein`
- **Und** das Dokument hat `openapi` `3.1.x`, und `GET /api/boards` antwortet in diesem Zustand 409 `{fehler: "einrichtung.offen"}`

### US-2

**Ein Agent baut einen Aufruf allein aus dem Dokument**

Als Agent der Software Factory möchte ich aus `GET /api/openapi.json` je Weg Körper, Antworten und Fehlercodes lesen, damit ich einen gültigen Aufruf baue und jede Abweisung behandle, ohne den Quelltext von kanbanE zu kennen.

**Szenario: Board anlegen nachlesen**
- **Gegeben** eine eingerichtete Instanz
- **Wenn** der Agent im Dokument die Operation `POST /api/boards` liest
- **Dann** nennt sie eine Zusammenfassung, einen Körper mit dem Pflichtfeld `titel`, die Antwort 201 mit Schema, 400 mit `anfrage.ungueltig | board.titel-leer | board.titel-zu-lang | board.titel-ohne-adresse`, 401 `anmeldung.erforderlich`, 409 `board.adresse-vergeben` mit `{fehler, slug}`, 413 `anfrage.zu-gross` und 415 `anfrage.kein-json`
- **Und** ein Aufruf mit dem Körper `{}` (ohne `titel`) antwortet 400

### US-3

**Ein Mensch liest die Seite im LAN**

Als Superadmin, der einem Kollegen die Agenten-API zeigen will, möchte ich die Beschreibung im Browser lesen, ohne dass etwas aus dem Internet geladen wird, damit sie im LAN ohne Netz und ohne fremdes Skript funktioniert.

**Szenario: Seite ohne Fremdcode**
- **Gegeben** eine eingerichtete Instanz
- **Wenn** er `https://<adresse>:<port>/api` öffnet
- **Dann** sieht er je Pfad eine Tabelle mit Methode, Anonymität, Zusammenfassung, Parametern, Körper und Antworten
- **Und** die Seite enthält kein Skript und keine Adresse außerhalb der Instanz

## Funktionale Anforderungen

- `GET /api/openapi.json`, `GET /api/endpunkte` und `GET /api` antworten immer ohne Anmeldung, auch während die Einrichtung offen ist.
- Die drei Sichten entstehen aus einem Dokument. Das Dokument wird aus der Routentabelle des Programms erzeugt; was diese nicht kennt (Zusammenfassung, Abfrageparameter, Fehlercodes, Körper), trägt jeder Weg selbst an seiner Registrierung.
- `GET /api/endpunkte` antwortet in zwei Formen, beide geordnet nach Pfad und dann Methode (ordinal), nicht seitenweise: ohne Parameter mit der **Kurzform** `{ausweis, mehr, endpunkte: [{methode, pfad, anonym, zugangsgrenze}]}` ohne Freitext, mit `?format=voll` mit der **Vollform** `{ausweis, endpunkte: [{methode, pfad, anonym, zugangsgrenze, zusammenfassung}]}`; `?weg=<Pfad>` liefert die Einzelheiten eines Pfads (R00134). `anonym` ist `immer`, `einrichtung` oder `nein`. Pfade stehen ohne Einschränkung (`{id}`, nicht `{id:int}`).
- Jede Operation nennt `security` und `x-anonym`. Nicht anonyme Wege nennen 401, und Wege, die während der Einrichtung gesperrt sind, nennen 409. Die Fehlerform ist `{fehler}` bzw. `{fehler, wartezeitSekunden}`, als gemeinsames Schema.
- `GET /api` liefert immer die Seite, auch mit `Accept: application/json`; es gibt keine Aushandlung des Inhalts.
- Das Dokument nennt keinen Host (`servers` fehlt). Es nennt die Sitzung als Weg der Anmeldung; der API-Key kommt mit I0031 Mit API-Key aufrufen dazu.
- Der Fangweg `/api/{**rest}` ist kein Weg der Instanz und steht in keiner Sicht.

## Nicht-funktionale Anforderungen

- Performance: Das Dokument wird beim ersten Aufruf einmal gebaut; danach kostet ein Aufruf weder Datenbank noch Neuerzeugung. Grenzen: `openapi.json` höchstens 256 KiB, `endpunkte` höchstens 32 KiB.
- Sicherheit: Die Seite hat kein Skript und keine fremde Adresse und trägt `Content-Security-Policy: default-src 'none'; style-src 'self'; font-src 'self'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'`. Jeder Text wird HTML-kodiert. Ein Aufrufer kann über Kopfzeilen nichts in die Antworten anderer Aufrufer schreiben. `Cache-Control: no-store` gilt wie für jeden Weg unter `/api`.
- Abhängigkeit: `Microsoft.AspNetCore.OpenApi` fest auf 10.0.11 (10.0.1 bricht den Bau mit `NU1903`, ADR-0024).
- Barrierefreiheit: Die Seite hat Tabellenüberschriften, eine Überschrift je Pfad und den Kontrast der Tokens. Das prüft der ux-reviewer nach dem Bau, kein eigener Test.

## Akzeptanzkriterien

In Klammern steht die vorgeschlagene Testebene je Kriterium; die endgültige nennt der entwickler im Bericht. Alle Kriterien laufen als Akzeptanztest mit dem API-Treiber gegen das echte Programm (A00063). Einen Interactor gibt es nicht, weil die Interaction keine Fachlogik hat und `KanbanE.BL` kein ASP.NET kennen darf (ADR-0024). Einheitstests des Renderers scheiden aus, weil Testprojekte `KanbanE.Web` nicht referenzieren (R2). Ein Browser-Test ist nicht nötig, weil die Seite per HTTP gelesen wird. **M** heißt: die Menge der Zeilen `api.endpunkt` im Konsolenprotokoll ohne den Fangweg `*`, Einschränkungen entfernt. Auf dem heutigen `main` sind das 16 Wege, mit #62 Karte bewegen 17. Der Test zählt M aus dem Protokoll und schreibt die Zahl nie fest.

### Ohne Anmeldung

- [ ] Gegeben eine Instanz mit offener Einrichtung und dieselbe nach der Einrichtung, wenn `GET /api/openapi.json`, `GET /api/endpunkte` und `GET /api` ohne Cookie gerufen werden, dann antworten alle drei mit 200, mit `application/json`, `application/json` und `text/html; charset=utf-8` und mit `Cache-Control: no-store`, und `openapi` beginnt mit `3.1.`. Positivkontrolle: `GET /api/boards` antwortet bei offener Einrichtung 409 `einrichtung.offen` und danach ohne Cookie 401. (Akzeptanztest, API-Treiber)

### Vollständig

- [ ] Gegeben die laufende Instanz und M, wenn die drei Sichten gelesen werden, dann steht jedes Paar (Methode, Pfad) aus M in `endpunkte`, in `openapi.json` und auf der Seite, und keine Sicht enthält ein Paar, das nicht in M steht. Rechenbeispiel: Die Zeile `api.endpunkt methode=GET pfad=/api/boards/{slug}/spalten/{id:int}/karten` erscheint als `GET /api/boards/{slug}/spalten/{id}/karten`. Liegt beim Bau #62 auf `main`, steht `POST /api/boards/{slug}/bewegen` in allen drei. Der Fangweg steht genau einmal im Protokoll und in keiner Sicht. Mutant: ein Weg mit `ExcludeFromDescription()` → rot. (Akzeptanztest, Abtastung über ganz M)
- [ ] Gegeben `openapi.json`, wenn jede Operation geprüft wird, dann hat jede eine nicht leere Zusammenfassung und mindestens eine 2xx-Antwort; jede mit `x-anonym` `nein` nennt 401 mit dem Schema der Fehlerform; jede, die einen Körper liest, nennt den Körper mit Schema sowie 400, 413 und 415; `x-anonym` gleicht für jeden Weg dem Wert `anonym` der Zeile `api.endpunkt`. Mutant: einem Weg die Zusammenfassung nehmen → rot, und die Meldung nennt Methode und Pfad. (Akzeptanztest, Abtastung über alle Operationen)

### Körper und Fehler

- [ ] Gegeben `openapi.json`, wenn die Operation `POST /api/boards` gelesen wird, dann nennt sie den Körper mit dem Pflichtfeld `titel`, 201 mit Schema, 400 mit den vier Codes `anfrage.ungueltig`, `board.titel-leer`, `board.titel-zu-lang` und `board.titel-ohne-adresse`, 401 `anmeldung.erforderlich`, 409 `board.adresse-vergeben` mit den Feldern `fehler` und `slug`, 413 `anfrage.zu-gross` und 415 `anfrage.kein-json`. (Akzeptanztest)
- [ ] Gegeben jeder Weg, der einen Körper liest (heute sechs, mit #62 sieben), und je Weg ein vollständiger Beispielkörper in der Tabelle des Tests, wenn der Aufruf mit diesem Körper ohne eines seiner Pflichtfelder laut Schema gesendet wird, dann antwortet die Instanz 400; mit dem vollständigen Körper antwortet sie nicht 400. Ein Weg mit Körper ohne Zeile in der Tabelle lässt den Test scheitern. Mutant: eine Eigenschaft im Körpertyp umbenennen → rot. (Akzeptanztest, Abtastung über alle Wege mit Körper)

### Endpunktliste

- [ ] Gegeben die laufende Instanz, wenn `GET /api/endpunkte` gerufen wird, dann hat jeder Eintrag genau `methode`, `pfad`, `anonym` und `zusammenfassung`, und die Liste ist ordinal nach Pfad und dann Methode geordnet: `GET /api/boards` vor `POST /api/boards` vor `GET /api/boards/{slug}`, und `DELETE /api/sitzung` vor `POST /api/sitzung`. Die Zusammenfassung gleicht der im Dokument. (Akzeptanztest)

### Seite

- [ ] Gegeben die laufende Instanz, wenn `GET /api` gerufen wird, auch mit `Accept: application/json`, dann kommt `text/html` mit dem Kopf `Content-Security-Policy` aus den nicht-funktionalen Anforderungen, ohne `<script` und ohne `http://` oder `https://`. Ein Text des Dokuments mit `<`, `>` oder `&` steht kodiert auf der Seite (`&lt;`, `&gt;`, `&amp;`); einen solchen fachlich echten Text wählt der entwickler, etwa eine Grenze eines Abfrageparameters. Mutant ohne Kodierung → rot. (Akzeptanztest per HTTP; Darstellung und Struktur prüft der ux-reviewer nach dem Bau)

### Einmal gebaut, ohne fremden Host

- [ ] Gegeben eine frisch gestartete Instanz, wenn die erste Anfrage `GET /api/openapi.json` mit `Host: evil.example` kommt und danach 199 Aufrufe gemischt über die drei Wege mit dem echten Host, dann steht genau eine Zeile `api.beschreibung-gebaut` im Protokoll (eine, nicht 200 und nicht 0). Die erste und eine spätere Antwort von `openapi.json` sind byte-gleich, `evil.example` steht in keiner Antwort, und `servers` fehlt. `openapi.json` ist höchstens 262 144 Byte groß, `endpunkte` höchstens 32 768 Byte. (Akzeptanztest)

## Betroffene Verzeichnisstruktur

- `Source/KanbanE.Web/`: `ApiBeschreibung.cs` wird die Komponente A00062 (Metadatum, Transformer, drei Sichten; bei Wachstum ein Themenordner `ApiBeschreibung/`). `ApiWege.cs` bleibt unverändert der unabhängige Leser der Routentabelle.
- `Source/KanbanE.Web/Einrichtung/Einrichtungssperre.cs`: nimmt die freien Pfade aus der Konstante in `ApiBeschreibung`.
- Alle Registrierungen von Wegen (`Anmeldung/`, `Einrichtung/`, `Boards/`, `Benutzer/`, `Aufgaben/`, `Start/Webanwendung.cs`): Metadatum je Weg, kleine Körpertypen nur zur Beschreibung neben dem Endpunkt.
- `Source/KanbanE.Web/KanbanE.Web.csproj`: Paket `Microsoft.AspNetCore.OpenApi` 10.0.11.
- `Source/KanbanE.AcceptanceTests/Testfaelle/Api/` und `Testsprache/Api/`: Beschreibungsprüfung (A00063). Die Treiber-Methoden der drei Wege stehen im API-Treiber.

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (B0213–B0226). Welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler.

1. **Test zuerst**: Vergleich mit M (B0213) und Pflichtprüfung (B0224), beide rot
2. **Dokument**
   - 2.1 Paket fest, `AddOpenApi`, Dokumenttransformer: `info`, Schemas der Fehlerform, Sitzung, ohne `servers` (B0215)
   - 2.2 Metadatum `.Beschreibe`, `.Abfrage`, `.Fehler` (B0214), Operationstransformer mit Anonymität, 401 und 409 (B0216)
3. **Sichten**: Endpunktliste (B0217), Seite (B0218), einmal bauen und als Bytes ausliefern samt Zeile `api.beschreibung-gebaut` (B0219)
4. **Freie Wege an einer Stelle** (B0220)
5. **Wege beschreiben**: vorher `main` in `karte/33` holen und M zählen; Instanz, Einrichtung, Anmeldung (B0221), Boards samt `bewegen` (B0222), Benutzer, Aufgaben und jeder weitere Weg von `main` (B0223)
6. **Proben**: Pflichtfeld je Körper (B0225), Seite, fremder Host und Größe (B0226)

Kein Artboard: Die WBS legt für D0006 keinen Bildschirm fest. Für die Seite gibt es kein Wireframe, siehe Offene Fragen.

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** `Webanwendung` registriert `AddOpenApi` und ruft `ApiBeschreibung.Bilde`; jede Registrierung eines Wegs trägt ihr Metadatum; `Einrichtungssperre` liest die freien Pfade.

- Metadatum (Erweiterungen im Stil von `.Anonym()`): `Beschreibe(string zusammenfassung)`, `Abfrage(string name, string text)`, `Fehler(int status, string codes)`; die Datensätze dahinter sind unveränderlich.
- Operationstransformer (Operation): macht aus Metadatum und `Anonymitaet` Zusammenfassung, Parameter, Statusbeschreibungen, `security`, `x-anonym`, 401 und 409.
- Dokumenttransformer (Operation): `info`, gemeinsame Schemas der Fehlerform, Sicherheitsschema der Sitzung, kein `servers`.
- `Endpunktliste` (benannte Sammlung): aus dem Dokument, geordnet.
- Seitenrenderer (Operation, pur): Dokument → HTML-Bytes.
- `ApiBeschreibung` (Integration): mappt die drei Wege, baut beim ersten Aufruf einmal (`Lazy`, Fehler nicht gemerkt) und liefert Bytes aus; hält die Konstante der freien Pfade.

### Änderungen an bestehenden Klassen

- `ApiBeschreibung`: statt drei 404-Wegen die drei Sichten.
- `Einrichtungssperre`: keine eigene Abschrift der drei Pfade.
- Jede Registrierung eines Wegs unter `/api`: Metadatum; `Accepts<T>` braucht dort die `Func<HttpContext, Task<IResult>>`-Variable wie in `Boardendpunkt` (CS1929 am Lambda, Gelerntes des architekt).

## Tests

Nach dem Skill `test-pyramide`, mit der Ausnahme aus ADR-0024: Die Regel „Interactor je Interaction“ greift nicht, weil es keine Fachlogik gibt. Alle Kriterien laufen als Akzeptanztests mit dem API-Treiber.

**Kandidaten für Unit Tests (pure Logik nach IOSP):** keine; Renderer und Endpunktliste wären es, aber die Testprojekte referenzieren `KanbanE.Web` nicht (R2). Sie werden über die Akzeptanztests abgedeckt.

**Integration:** keine eigene Ebene; Datenbank und Bibliothek laufen im Akzeptanztest mit.
**E2E:** die Kriterien oben gegen das Programm auf freiem Port. Kein Browser: Die Seite wird per HTTP gelesen.

## Abhängigkeiten

- Abhängig von: R00001 Gerüst: Programm starten (I0001, auf `main`) mit dem Akzeptanztest-Projekt und dem API-Treiber; ADR-0012 (Anmeldepflicht, Zeile `api.endpunkt`); ADR-0024, A00062, A00063.
- Reihenfolge: R00014 Karte bewegen (#62) liegt vor dieser Karte auf `main`; ihr Weg `POST /api/boards/{slug}/bewegen` wird hier beschrieben.
- Blockiert: keine Interaction über `Braucht`. Jede spätere Karte mit einem neuen Weg muss ihn beschreiben, sonst wird die Pflichtprüfung rot. I0031 Mit API-Key aufrufen ergänzt das Schema des Keys.

## Offene Fragen

- **Wireframe der Seite** (gestalter): Vorläufig gilt kein Wireframe (Director, Karte #33): eine schlichte Tabelle je Pfad mit den vorhandenen Tokens, und der ux-reviewer prüft nach dem Bau.
- **`Accept: application/json` auf `GET /api`** (product-owner): Vorläufig gilt keine Aushandlung (Director, Karte #33); ein Kriterium prüft das.
- **Schema des API-Keys**: kommt mit I0031 (Notiz dort); bis dahin nennt das Dokument nur die Sitzung.
- **Begriffe** (fachspezialist): „API-Beschreibung“ und „Weg“ fehlen im Glossar.

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- Keine. Vorschlag an den Director, nicht Teil dieser Anforderung: Die Auslieferungsprüfung (A00061) ruft einmal `GET /api/openapi.json` und belegt so die Erzeugung im selbstständigen Programm.

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute antworten die drei Wege der Beschreibung mit 404. Ein Agent der Software Factory muss den Quelltext lesen oder raten, welche Wege, Körper und Fehlercodes es gibt. Das widerspricht der Gleichberechtigung von Mensch und Agent aus der Vision. Erzeugt das Programm die Beschreibung aus seiner eigenen Routentabelle, kann sie nicht hinter dem Code zurückbleiben. Der Vergleich mit der Zeile `api.endpunkt` und die Pflichtprüfung je Operation machen jeden unbeschriebenen Weg zu einem roten Gate, bevor er auf `main` landet. Weil die Beschreibung ohne Anmeldung lesbar ist, kann ein Agent eine frische Instanz erkunden, bevor er einen Key hat. Weil sie einmal gebaut wird und keinen Host enthält, kostet ein anonymer Aufruf nichts und kann die Antworten anderer nicht verändern. Der Hebel ist die Routentabelle als einzige Quelle; eine handgeführte Liste würde mit der ersten neuen Karte veralten.

## Missing-Docs

- Die API des Dokument- und Operationstransformers in `Microsoft.OpenApi` 2.7.x ist nur aus der Probe des architekt bekannt, nicht aus der Herstellerdokumentation.
- Wie `x-anonym` und `security: []` im 3.1-Schreiber der Bibliothek erscheinen, ist nicht erprobt.

## Notizen

**Verworfene Alternativen** (Umfang; die technischen Optionen stehen in ADR-0024):
- Seite als eigene Interaction oder als eigenes Feature: verworfen, weil die Seite eine Sicht desselben Dokuments ist (zwei Bubbles auf demselben Rahmen) und das Kriterium alle drei Sichten verlangt. Das wäre ein Schnitt nach Sichten, also nach Schichten.
- Erst Dokument und Liste ohne Beschreibung je Weg, das Metadatum als Ausbaustufe: verworfen, weil „vollständig“ dann nur Methode und Pfad hieße und ein Agent keinen Aufruf bauen könnte (Qualitätsszenario 2 in ADR-0024).
- Vorschlag 3 des architekt ohne 415: um 415 `anfrage.kein-json` ergänzt, weil jeder Weg mit Körper ihn heute schon liefert.
- Feste Zahl der Wege im Kriterium: verworfen, weil #62, #11 und spätere Karten vor dem Bau auf `main` landen können; der Test zählt M aus dem Protokoll.

**Außerhalb dieser Anforderung:** Schema des API-Keys (I0031), „Ausprobieren“ auf der Seite, typisierte Körper im Lesepfad (Umbau bei Berührung), Aushandlung des Inhalts auf `GET /api`.

**Umfang:** API-Beschreibung lesen (I0033) = 14 Bubbles: 8 Standard (~2h), 6 unklar (2–4h). Rest: 16h klar + 12–24h unklar · Richtwerte (ungemessen).

## Ergänzung 2026-12-07 (PO, #199)

Anlass: Mit dem Weg „Anmeldung einrichten“ (#199) misst `openapi.json` 265 776 Byte (259,6 KiB); vorher 260 969 Byte (99,5 % der Grenze von 256 KiB in „Nicht-funktionale Anforderungen“, Performance). Die Anforderung oben bleibt stehen; ab diesem Datum gilt (Protokoll: `AI-Team/po-entscheidungen.md`, Zeile vom 2026-12-07):

- **Grenze**: `openapi.json` höchstens **320 KiB** statt 256 KiB; `endpunkte` bleibt bei 32 KiB. Begründung: Die Beschreibung wächst mit jedem Weg (rund 5 KB je Weg mit Körper und Fehlerklassen); 256 KiB trugen nur bis zum heutigen Stand. 320 KiB lassen etwa 54 KB Abstand (rund ein Fünftel, etwa zehn weitere Wege) und bleiben eine Schranke, die ein Wachstum außer der Reihe sichtbar macht. Kein Nutzerschaden: das Dokument wird einmal gebaut und danach aus dem Speicher geliefert.
- **Verworfen**: Kürzen unter 256 KiB (kein Nutzen für Leser, nähme Agenten die Beschreibung je Weg, vgl. „Verworfene Alternativen“); 512 KiB lassen (die Schranke prüfte nichts mehr, 100 % Luft).
- **Folgen**: Der Test der Beschreibungsprüfung prüft 320 KiB statt 512 KiB (entwickler); ADR-0024 bekommt eine datierte Ergänzung zum Budget (architekt). Wird 320 KiB erreicht, ist das eine Frage an den PO, kein stilles Anheben.

## Ergänzung 2026-12-13 (PO #80)

Anlass: Mit den drei Wegen der Berichtsbasis (I0080) misst `endpunkte` 33 422 Byte; die Grenze von 32 KiB (32 768 Byte) war überschritten. Der Text oben und die Ergänzung vom 2026-12-07 bleiben stehen; ab diesem Datum gilt (Protokoll: `AI-Team/po-entscheidungen.md`, Zeile 478; ADR-0024, Ergänzung 2026-12-13):

- **Grenze**: `endpunkte` höchstens 40 960 Byte (40 KiB) statt 32 KiB — in „Nicht-funktionale Anforderungen“ (Performance) und im Akzeptanzkriterium „… `endpunkte` höchstens 32 768 Byte“ gilt dieser Wert. `openapi.json` bleibt bei 320 KiB (Ergänzung 2026-12-07).
- **Schwelle**: misst ein Bericht des entwicklers 36 864 Byte (90 %) oder mehr, kommt die Karte „Endpunkte-Beschreibung als Kurzform“ vor die nächste Karte, die einen Weg bringt. Wird 40 960 Byte erreicht, ist das eine Frage an den PO; die Grenze wird nicht still angehoben.
- **Verworfen**: Kürzen unter 32 KiB (nähme Agenten die Zusammenfassung je Weg; selbst Mindestzusammenfassungen ergaben 33 131 Byte); Anheben ohne Schwelle (verschiebt dieselbe Frage nur).

## Ergänzung 2026-12-13 (PO #287)

Anlass: Karte #287 „Endpunkte-Beschreibung als Kurzform“ (ADR-0090; Protokoll: `AI-Team/po-entscheidungen.md`, Zeilen #287 (1)–(4)). Ausbaustufe 2 dieser Anforderung ist [R00134](R00134-endpunkte-als-kurzform-und-einzelheiten-je-weg.md) (WBS F0106; Ausbaustufe 1 ist F0105). Geändert sind zwei Sätze oben; der Rest bleibt stehen:

- **US-1, Szenario „Liste und Dokument ohne Anmeldung“, Wenn**: bisher „Wenn der Agent `GET /api/endpunkte` und `GET /api/openapi.json` ruft“; ergänzt um „oder `GET /api/endpunkte?weg=<Pfad>` für einen Weg“ (PO #287 (1)).
- **Funktionale Anforderungen, Endpunktliste**: bisher „`GET /api/endpunkte` antwortet mit `{endpunkte: [{methode, pfad, anonym, zusammenfassung}]}` …“ (seit I0031 schon um `ausweis` und `zugangsgrenze` überholt); jetzt Kurzform als Standard und Vollform mit `?format=voll` (PO #287 (4)).
- **Akzeptanzkriterium „Endpunktliste“**: gilt für die Vollform (`?format=voll`); die Kurzform prüft R00134.
- **Grenzen**: für `endpunkte` gelten ab dem Bau die Grenzen aus R00134 (Kurzform 24 576 Byte mit Schwelle 22 118, Vollform 49 152 Byte ohne Schwelle, Einzelheiten je Pfad 16 384 Byte); sie lösen Grenze 40 960 und Schwelle 36 864 aus der Ergänzung 2026-12-13 (PO #80) ab (PO #287 (2)). `openapi.json` bleibt bei 320 KiB.
- „Fehlercodes stehen dort“ (Beschreibung, erster Absatz) gilt für die Beschreibung als Ganzes (`openapi.json`, dazu `?weg=`), nicht für die Liste (PO #287 (1)).
