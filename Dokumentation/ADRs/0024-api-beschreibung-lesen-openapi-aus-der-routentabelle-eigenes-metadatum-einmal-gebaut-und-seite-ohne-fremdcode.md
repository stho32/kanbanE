# ADR-0024: API-Beschreibung lesen — OpenAPI 3.1 aus der Routentabelle mit eigenem Metadatum, Endpunktliste und Seite als Sichten desselben Dokuments, einmal gebaut, Seite ohne Fremdcode

**Status**: Akzeptiert
**Datum**: 2026-11-30
**Entscheider**: Claude (autonom, architekt, Auftrag Director für Karte #33)
**Kontext-Anforderung**: — (WBS I0033 „API-Beschreibung lesen“; Vision R00000: API zuerst, Agenten als Nutzer, Leitplanken 1, 5, 6; Auftrag Abschnitt „API“: `GET /api` beschreibt alle Endpunkte, `GET /api/openapi.json` vollständig als OpenAPI 3.1, `GET /api/endpunkte` knapp als JSON, ohne Key erreichbar)
**Erprobt durch**: Probe-Anwendung unter `gemeinsam/scratchpad/arch-33/probe/` der Factory-Ablage (.NET 10.0.100, Laufzeit `Microsoft.AspNetCore.App` 10.0.0, `Microsoft.AspNetCore.OpenApi` 10.0.1 und 10.0.11, Last ≤ 4,1): drei Endpunkte im Stil des Hosts (Handler mit `HttpContext` und `IResult`, Pfadparameter `{id:int}`, `MapFallback("/api/{**rest}")`), eigenes Metadatum, Dokumenttransformer, Abruf über Kestrel. Ergebnisse im Abschnitt „Erprobt“. Nicht erprobt: der Lauf mit allen echten Endpunkten des Hosts, die Seite (wird erst gebaut), das Verhalten im Einzeldatei-Programm von ADR-0023.

## Kontext

Heute trägt der Host nur die Hülle: `ApiBeschreibung.cs` mappt `GET /api`, `GET /api/openapi.json`, `GET /api/endpunkte` als anonyme Wege mit `404`; `ApiWege.cs` schreibt beim Start je Methode und Pfad eine Zeile `api.endpunkt … anonym=…`, aus der der Abtasttest der Anmeldepflicht seine Wegliste liest. Belege:

- Kriterium I0033 (WBS `Dokumentation/Planung/kanbane.md`): ohne Key `GET /api/openapi.json` → vollständige Beschreibung als OpenAPI 3.1, `GET /api/endpunkte` → knappe Liste als JSON, `GET /api` → lesbare Seite; jeder Endpunkt der Instanz steht in beiden.
- Der Host registriert Minimal-API-Endpunkte; die Handler lesen ihren Körper von Hand (`Jsonanfrage.LiesBegrenztAsync`, `JsonDocument`), antworten mit `IResult` (`Results.Ok`, `Results.Json`, `Results.Conflict(new { fehler, slug })`) und haben **keine** Typen, aus denen sich ein Schema ableiten ließe. Fehler haben eine Form: `{fehler}` (`Fehlerantwort`), bei Wartezeit `{fehler, wartezeitSekunden}` (`Wartezeitantwort`).
- Anonym ist, was `Anonymitaet` am Endpunkt kennzeichnet (`immer`, `einrichtung`, `nein`); `Einrichtungssperre` hält ihre eigene Liste freigegebener Wege (`/api/instanz`, die drei Beschreibungspfade, die Einrichtung), weil sie **vor** `UseRouting` läuft und den Endpunkt noch nicht kennt. `Anmeldepflicht` setzt auf **jede** Antwort unter `/api` `Cache-Control: no-store`.
- Parallel baut Karte #62 `POST /api/boards/{slug}/bewegen`; weitere Wege folgen mit jeder Karte. Eine handgepflegte Liste würde mit jedem Weg altern.
- ADR-0023: das Einzeldatei-Programm wird **nicht getrimmt**; reflexionsbasierte Erzeugung (Schemas aus Typen) ist damit erlaubt.
- Die Wireframes des Auftrags kennen keine API-Seite; Gestaltung vor dem Bau freizugeben ist Leitplanke 3.

Qualitätsszenarien, die den Schnitt treiben:

1. **Drift ausgeschlossen** — Eine Karte fügt `POST /api/boards/{slug}/bewegen` hinzu, ohne die Beschreibung anzufassen; ohne zusätzliche Handarbeit stehen Methode und Pfad in allen drei Sichten, und eine Beschreibung, die dem Weg fehlt, macht ein Gate rot, bevor sie auf `main` landet.
2. **Agent liest in einem Aufruf** — Ein Agent ohne Key bekommt aus `GET /api/openapi.json` je Weg Körper, Abfrageparameter, Antworten samt Fehlerform und die Aussage, ob er anonym oder angemeldet ist; `GET /api/endpunkte` liefert dasselbe knapp.
3. **Anonym und billig** — Wer ohne Anmeldung die Beschreibung abruft, löst keine Arbeit pro Aufruf aus (kein Erzeugen, keine Datenbank) und kann nichts in der Antwort anderer Aufrufer verändern.
4. **Mensch liest ohne Netz** — Die Seite zeigt sich im LAN ohne CDN und ohne fremdes Skript.

## Optionen

### Entscheidung 1: Woher kommt die Beschreibung?

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| **A** Mischform: `Microsoft.AspNetCore.OpenApi` (≥ 10.0.11) erzeugt das Dokument aus der Routentabelle (Pfade, Methoden, Pfadparameter, Schemas der Typen aus `Accepts<T>`/`Produces<T>`); ein **eigenes Metadatum** am Endpunkt (`Zusammenfassung`, Abfrageparameter, Fehlercodes je Status) und ein Operationstransformer ergänzen, was die Routentabelle nicht weiß | Neue Wege erscheinen ohne Handarbeit mit Methode und Pfad; gültiges OpenAPI 3.1 vom Hersteller; kleines eigenes Vokabular | Neue Abhängigkeit mit Zug (`Microsoft.OpenApi`); Zusammenfassung, Körpertyp und Fehlercodes sind trotzdem Handarbeit je Weg — nur sie, nicht die Liste | Probe: Dokument aus echter Routentabelle, 3.1, Transformer greift (siehe „Erprobt“) |
| B Ganz eigene Beschreibung: Routentabelle lesen, Schemas mit `JsonSchemaExporter` (im Framework), OpenAPI-Dokument selbst als JSON schreiben | Keine Abhängigkeit; volle Kontrolle | Wir schreiben und pflegen ein OpenAPI-Dokument von Hand (Verweise, `components`, Pfadparameter-Normalisierung, `requestBody`, `security`); Fehler in der Form sieht erst ein Werkzeug des Agenten | Test mit einem OpenAPI-Parser (neue Abhängigkeit im Test, damit gleich im Spiel) |
| C Bibliothek mit **nur** Standardmetadaten (`WithSummary`, `Produces`, `Accepts`) | Keine eigene Schicht | Abfrageparameter und Fehlercodes lassen sich nicht ausdrücken (die Handler lesen `Request.Query` von Hand); Anonymität steht nicht im Dokument | Probe: der Parameter erscheint nur über das eigene Metadatum |
| D Eingebettete statische `openapi.json` | Trivial, keine Abhängigkeit | Altert mit der ersten Karte; „jeder Endpunkt steht in beiden“ wäre ein Wunsch | — (verworfen, Szenario 1) |

### Entscheidung 2: Wie wird Vollständigkeit erzwungen?

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| **A** Die Routentabelle ist die Quelle; ein **unabhängiger Leser** derselben Tabelle (`ApiWege`, Zeile `api.endpunkt`) ist das Orakel eines Akzeptanztests: jede Zeile steht in `endpunkte`, in `openapi.json` und auf der Seite, und umgekehrt; dazu eine Pflichtprüfung je Operation (Zusammenfassung, 2xx-Antwort, 401 bei nicht anonymen Wegen, Körper-Schema bei Körper) | Ein neuer Weg ist ohne Eingriff in der Liste; ein Weg ohne Beschreibung lässt das Gate rot werden | Zwei Mutanten: Weg mit `ExcludeFromDescription()` → Vergleich rot; Weg ohne Zusammenfassung → Pflichtprüfung rot |
| B Handgeführte Liste der Wege, Test gegen die Routentabelle | Beschreibung unabhängig vom Code | Doppelte Pflege; jede Karte ändert zwei Stellen | — |
| C Nur der Vergleichstest, keine Pflichtprüfung | Weniger Rot im Gate | Ein Weg ohne Körper-Schema und Fehlercodes steht „vollständig“ in der Liste und beschreibt nichts | — |

### Entscheidung 3: Schemas der Körper und die Fehlerform

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| **A** Je Endpunkt ein kleiner Datentyp für Anfrage und Antwort, nur für die Beschreibung (`Accepts<T>`, `Produces<T>`); `Fehlerantwort` und `Wartezeitantwort` als gemeinsame Komponentenschemas; `401 anmeldung.erforderlich` und `409 einrichtung.offen` entstehen **im Transformer aus der Anonymität**, nicht je Weg; die Fehlercodes eines Wegs stehen als Text je Status (`400 titel.ungueltig \| board.fehlt`) | Eine Stelle für die Fehlerform; die allgemeinen Antworten kann kein Weg vergessen | Körpertypen sind Dokumentation, nicht Lesepfad: Umbenennen im Typ lässt den Parser unberührt (Restrisiko, siehe Pre-Mortem) |
| B Fehlercodes als `enum` im Schema | Maschinenlesbar | Die Codes sind Zeichenketten, verstreut über `Abweisung.Merke`-Aufrufe; ein `enum` wäre eine zweite Liste, die altert | — |
| C Nur `{fehler: string}`, keine Codes | Kein Drift | Ein Agent erfährt nicht, welche Codes er behandeln soll | — |
| D Endpunkte auf typisierte Körper umbauen (System.Text.Json), Schema aus dem Lesepfad | Kein Drift | Umbau aller Endpunkte, Eingriff in die geprüften Grenzen von `Jsonanfrage` (16 KiB, 413) | — (nicht in dieser Karte; Umbau bei Berührung) |

### Entscheidung 4: Anonymität der drei Pfade

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| **A** Die drei Pfade bleiben `Anonym()` (`immer`); die Pfadliste steht **einmal** als Konstante in `ApiBeschreibung`, `Einrichtungssperre` benutzt sie statt ihrer zweiten Abschrift; das Dokument nennt je Operation `security: []` und `x-anonym` | Eine Quelle für „frei“; im Modus „offen“ und danach bleibt die Beschreibung lesbar | `Einrichtungssperre` bleibt eine Liste neben der Kennzeichnung, weil sie vor dem Routing läuft | Test: Instanz im Modus „offen“ → die drei Pfade 200, jeder andere Weg unter `/api` 409 |
| B Beschreibung erst nach der Einrichtung frei | Weniger preisgeben | Ein Agent kann eine frische Instanz nicht erkunden; verletzt das Kriterium („ohne Key“) und den Auftrag | — |
| C `Einrichtungssperre` liest die Kennzeichnung vom Endpunkt | Keine Liste | Der Endpunkt ist vor `UseRouting` unbekannt; die Sperre müsste hinter das Routing — Umbau der Reihenfolge von ADR-0012/ADR-0010 | — |

### Entscheidung 5: Die lesbare Seite

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| **A** Eigene, vom Server aus **demselben Dokument** gerenderte HTML-Seite, ohne Skript, mit Stil aus den eingebetteten `kd-tokens.css`/`kd-base.css`, restriktive `Content-Security-Policy` | Ohne Netz, ohne Fremdcode, auch für Agenten mit `curl` lesbar; klein; kann nicht von der Liste abweichen | Wir pflegen einen kleinen Renderer; keine Ausprobier-Funktion | Probe der fertigen Seite: kein `<script`, kein fremder Host, Text mit `<` maskiert |
| B Swagger UI eingebettet | Bekannt, „Ausprobieren“ | Mehrere MB Fremd-Skript als Ressource im anonymen Pfad, Lizenzhinweise, eigene Pflege bei Updates; Ausprobieren braucht Cookie oder Key, die die Seite nicht kennt | — (nicht erprobt) |
| C Scalar (Paket) | Moderne Oberfläche | Fremdpaket und Fremd-Skript im anonymen Pfad; ob es ohne Netz auskommt, ist nicht belegt (nicht erprobt) | — |
| D Statische Seite, die per Skript `openapi.json` lädt | Klein | Leer ohne Skript und für `curl`; die Seite hängt an einem zweiten Aufruf | — |

### Entscheidung 6: Größe und Caching

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| **A** Dokument **einmal** bei der ersten Anfrage bauen (Routentabelle ist nach dem Start fest), Bytes und alle drei Sichten im Speicher halten; **ohne** `servers`; `Cache-Control: no-store` bleibt (Middleware); kein ETag | Anonymer Aufruf kostet nichts; kein Host-Header im Dokument; keine neue Regel für Caches | Jeder Aufruf überträgt das Dokument voll (geschätzt zweistellige KB; nicht gemessen, ein Test setzt die Grenze 256 KiB) | Test: 200 Aufrufe → eine Zeile `api.beschreibung-gebaut`; `Host: evil.example` → String nicht im Dokument |
| B Bei jedem Aufruf erzeugen (wie `MapOpenApi`) | Einfach | Erzeugen je anonymem Aufruf (Verstärkung ohne Konto); `servers` spiegelt den Host-Header des Aufrufers | — |
| C Einmal bauen **mit** `servers` aus der ersten Anfrage | Vollständige URL im Dokument | Der erste Aufrufer friert seinen Host-Header für alle ein (Probe: `servers` enthält die Adresse der Anfrage) | Probe — Verhalten bestätigt, Variante verworfen |
| D `public, max-age=3600` | Weniger Verkehr | Nach einem Update liest der Browser eine Stunde die alte Beschreibung (Gelerntes I0014: gemischte Stände) | — |

## Entscheidung

**Gewählt: 1 A, 2 A, 3 A, 4 A, 5 A, 6 A.**

1. **Quelle.** `Microsoft.AspNetCore.OpenApi` in der Version **≥ 10.0.11** im Projekt `KanbanE.Web` (nicht in der BL: Grenzregel R2). `AddOpenApi` wird im Aufbau der Anwendung registriert, nicht `MapOpenApi`: der Standardendpunkt steht selbst **nicht** im Dokument und erzeugt je Aufruf neu. Stattdessen mappt `ApiBeschreibung` `GET /api/openapi.json` selbst, holt das Dokument über `IOpenApiDocumentProvider` (Dienst mit Schlüssel `"v1"`) und schreibt es mit `SerializeAsJsonAsync(OpenApiSpecVersion.OpenApi3_1)`; so steht der Weg selbst im Dokument. Der Wert `openapi` ist `3.1.x`.
2. **Eigenes Metadatum** am Endpunkt, im Stil von `.Anonym()`: `.Beschreibe(zusammenfassung)` plus `.Abfrage(name, text)` und `.Fehler(status, "code | code")`; Körper und Antworten über die Standard-Erweiterungen `Accepts<T>("application/json")` und `Produces<T>(status)`. **Ein** Operationstransformer macht daraus Zusammenfassung, Abfrageparameter, Statusbeschreibungen und — aus `Anonymitaet` — `security` (`[]` bei `immer`), `x-anonym` und die allgemeinen Antworten 401/409. Ein Dokumenttransformer setzt `info` (Titel `kanbanE API`, Version aus `Programmversion.Lies()`), das Schema `Fehlerantwort`/`Wartezeitantwort` und das Sicherheitsschema der Sitzung (Cookie `__Host-kanbanE-sitzung`); **`servers` bleibt leer**. Das Schema des Keys kommt mit I0028/I0031, nicht vorher (ein Schema, das der Host noch nicht annimmt, wäre falsch).
3. **Sichten desselben Dokuments.** `GET /api/endpunkte` → 200 `{endpunkte: [{methode, pfad, anonym, zusammenfassung}]}`, geordnet nach Pfad, dann Methode (ordinal), Pfad mit `{name}` ohne Einschränkung (`{id}`, nicht `{id:int}`), `anonym` ∈ `immer|einrichtung|nein` (gleicher Wortlaut wie die Zeile `api.endpunkt`); verpackt, aber **nicht seitenweise** (feste kleine Menge — bewusste Abweichung vom Listenmuster der übrigen Wege). `GET /api` → 200 `text/html; charset=utf-8`, eine Tabelle je Pfad mit Methode, Anonymität, Zusammenfassung, Parametern, Körper und Antworten; Text wird HTML-kodiert; Kopf `Content-Security-Policy: default-src 'none'; style-src 'self'; font-src 'self'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'`; Stil über die eingebetteten Dateien; **kein Skript, keine Adresse außerhalb der Instanz**. Beide Sichten und das JSON entstehen aus **einer** Dokumentinstanz in einem Schritt.
4. **Einmal gebaut.** Beim ersten Aufruf (`Lazy`, Fehler werden nicht gemerkt) entstehen Dokument, Endpunktliste und Seite; danach werden Bytes ausgeliefert. Eine Zeile `api.beschreibung-gebaut anzahl={Anzahl}` (Information) belegt das Bauen. Weder Datenbank noch Anmeldung sind beteiligt. Grenzen als Fitness Function: `openapi.json` ≤ 256 KiB, `endpunkte` ≤ 32 KiB.
5. **Anonym.** Die drei Pfade bleiben `Anonym()`; die Pfadliste steht einmal als Konstante in `ApiBeschreibung` und ersetzt die Abschrift in `Einrichtungssperre`. Die Beschreibung nennt auch den Weg der Einrichtung — gewollt (Auftrag: „jeder Endpunkt“); sie enthält Formen und Codes, keine Werte.
6. **Vollständigkeit** wird im Akzeptanztest `Beschreibungsprüfung` ([A00063](../Architektur/A00063-beschreibungspruefung.md)) durchgesetzt: Menge M = die Zeilen `api.endpunkt` ohne den Fangweg `*` (`/api/{**rest}`, dessen Antwort die Anmeldepflicht und `weg.unbekannt` regeln); jede Zeile von M steht in `endpunkte`, in `openapi.json` und auf der Seite, und keine Sicht enthält mehr als M; jede Operation hat Zusammenfassung und mindestens eine 2xx-Antwort, nicht anonyme Wege nennen 401, Wege mit Körper nennen Körper-Schema und 413; der Fangweg `*` ist die einzige Ausnahme und wird einzeln benannt (genau eine Zeile `*`).

Bewusst in Kauf genommen:

- **Eine neue Abhängigkeit mit Versionszug.** Version 10.0.1 des Pakets zieht `Microsoft.OpenApi` 2.0.0 mit einer als hoch eingestuften Sicherheitsmeldung (GHSA-v5pm-xwqc-g5wc); `TreatWarningsAsErrors` bricht dann schon die Wiederherstellung (`NU1903`). Ab 10.0.11 kommt 2.7.5 und der Bau ist grün. Die Version wird **festgelegt**, nicht schwimmend; Dependabot-Pull-Requests auf diese Abhängigkeit laufen durch das normale Gate. Rückweg: Variante B mit demselben Orakel-Test.
- **Die Körpertypen sind Dokumentation.** Solange die Endpunkte per `JsonDocument` lesen, kann ein Typ vom Parser abweichen. Gegenmaßnahme: die Pflichtfeld-Probe aus „Konsequenzen“; Umbau auf typisierte Körper bei Berührung eines Wegs, nicht in einer Umbaukarte.
- **Kein „Ausprobieren“ auf der Seite.** Wer Wege aufrufen will, nimmt den Agenten oder ein Werkzeug mit dem OpenAPI-Dokument.
- **Das Dokument ändert sich nur mit einem Neustart.** Wege entstehen nur im Code; ein Neustart ist ein neues Dokument.

## Erprobt

Probe-Anwendung (`Microsoft.NET.Sdk.Web`, `TreatWarningsAsErrors=true`, Standardlaufzeit 10.0.0), gebaut mit `nice -n 19`, `-m:1`, Last ≤ 4,1; Ablage `gemeinsam/scratchpad/arch-33/probe/` (Ziel außerhalb: Build-Cache `target-33-arch`), Prozess beendet (`ps -p` leer).

| Probe | Ergebnis |
|---|---|
| Wiederherstellung mit Paket 10.0.1 | **rot**: `NU1903` — `Microsoft.OpenApi` 2.0.0 mit hoher Sicherheitsmeldung, als Fehler gezählt |
| Wiederherstellung mit Paket 10.0.11 (aus dem lokalen Paketordner) | grün; zieht `Microsoft.OpenApi` 2.7.5; Bau ohne Warnung |
| `GET /api/openapi.json` über `MapOpenApi` | `openapi: "3.1.1"`; Pfade und Methoden aus der Routentabelle; `{id:int}` wird zu `{id}` mit Schema `integer/int32`; `MapFallback` steht nicht im Dokument; **der Weg `/api/openapi.json` selbst fehlt** |
| Handler mit `HttpContext` und `IResult` ohne Metadaten | Operation mit leerer `200`-Antwort, **kein** Körper, **kein** Schema — die Bibliothek erfindet nichts |
| `Accepts<T>`/`Produces<T>` | `requestBody` und Antwortschemas als `$ref` auf `components/schemas`; Eigenschaften in camelCase (`fehler`); `Accepts` war am Aufruf mit Lambda-Handler nicht verfügbar (CS1929), mit einer `Func<HttpContext, Task<IResult>>`-Variable (so baut `Boardendpunkt`) ja |
| Eigenes Metadatum + `AddOperationTransformer` (`ctx.Description.ActionDescriptor.EndpointMetadata`) | `summary` und zwei Abfrageparameter erscheinen in der Operation; Abfrageparameter ohne Metadatum fehlen (die Handler lesen sie von Hand) |
| `servers` | enthält `http://127.0.0.1:<port>/` — den Host der **Anfrage**; dasselbe Dokument für alle einzufrieren hieße, den Host des ersten Aufrufers zu veröffentlichen |
| Eigener Endpunkt über `IOpenApiDocumentProvider` (Schlüssel `"v1"`) und `SerializeAsJsonAsync(OpenApiSpecVersion.OpenApi3_1)` | 200, gültiges JSON, `/api/openapi.json` **steht im Dokument**; Größe der Probe 3 619 Byte für drei Wege (Hochrechnung auf rund 45 Operationen: zweistellige KB, nicht gemessen) |

Nicht erprobt: Dokument mit allen echten Endpunkten (der Test `Beschreibungsprüfung` wird es erstmals zeigen), Verhalten im selbstständigen Einzeldatei-Programm (Empfehlung: die Auslieferungsprüfung ruft einmal `GET /api/openapi.json`), die Seite.

## Konsequenzen

- Neue Bausteine [A00062 API-Beschreibung](../Architektur/A00062-api-beschreibung.md) (unter A00003, ersetzt den Helfer `ApiBeschreibung.cs` im Root des Hosts) und [A00063 Beschreibungsprüfung](../Architektur/A00063-beschreibungspruefung.md) (unter A00010); [A00003](../Architektur/A00003-host-und-api.md) und [A00010](../Architektur/A00010-akzeptanztests.md) verweisen darauf.
- **Bauauftrag an den entwickler** (Reihenfolge nach Test zuerst): (a) Test `Beschreibungsprüfung` rot, (b) Paket festlegen, Metadatum, Transformer, Sichten, (c) `Beschreibe`/`Accepts`/`Produces`/`Fehler` an **alle** bestehenden Wege — das ist der größte Teil der Arbeit —, (d) Konstante statt zweiter Liste in `Einrichtungssperre`.
- **Reihenfolge mit Karte #62:** ein Weg ohne Beschreibung macht die Pflichtprüfung rot. Wer später auf `main` landet, ergänzt `Beschreibe`/`Accepts`/`Produces`/`Fehler` für `POST /api/boards/{slug}/bewegen` (Körper `{aufgabe, spalte, index?}`, Antwort `{bewegt, aufgabe, von, nach}`, Fehlercodes nach [A00003](../Architektur/A00003-host-und-api.md)).
- **Durchsetzung** der Regeln, die sonst ein Wunsch wären: (a) *Vollständigkeit* — Vergleich mit dem Orakel `api.endpunkt`, Mutanten `ExcludeFromDescription` und fehlende Zusammenfassung; (b) *einmal gebaut* — 200 Aufrufe ohne Anmeldung ergeben genau eine Zeile `api.beschreibung-gebaut`; (c) *kein Host im Dokument* — Aufruf mit `Host: evil.example` und danach mit dem echten Host liefert byte-gleiche Antworten ohne die Fremdadresse; (d) *Seite ohne Fremdcode* — kein `<script`, kein `http://`/`https://`, Kopf `Content-Security-Policy` vorhanden, Text mit `<` und `"` in der Zusammenfassung ist maskiert (Mutant: unmaskiert → rot); (e) *Körpertyp trifft Lesepfad* — je Weg mit Körper ein Aufruf mit dem Beispiel aus dem Schema ohne ein Pflichtfeld → 400 (Mutant: Eigenschaft im Typ umbenannt → der Aufruf ohne das neue Pflichtfeld ist nicht mehr 400); der Test führt eine Tabelle Beispielkörper je Weg, und ein neuer Weg mit Körper bricht ihn, bis dort eine Zeile steht.
- **Gelerntes „Body-Grenze vor dem Bau“**: nicht anwendbar, die drei Wege sind `GET` ohne Körper und lesen keinen; `Content-Length` an einem `GET` wird nicht gelesen. Die Beschreibung **nennt** je Weg mit Körper `413 anfrage.zu-gross` (Grenze 16 KiB, `Jsonanfrage`).
- Die Interaction ist ein dünner Adapter des Hosts, kein Interactor in `KanbanE.BL`: es gibt keine Fachlogik, und die BL darf kein ASP.NET kennen (R2). Testebene: Akzeptanztest (API-Treiber) gegen das echte Programm; kein Browser-E2E, die Seite wird per HTTP gelesen; Einheitstests des Renderers scheiden aus, weil Testprojekte `KanbanE.Web` nicht referenzieren dürfen (R2).
- Zu ADR-0012: Anonymität und `Cache-Control: no-store` für die drei Wege bleiben unverändert; die Antwortform des Fangwegs ändert sich nicht.
- Vorschlag an den Director (nicht Teil der Karte): die Auslieferungsprüfung ([A00061](../Architektur/A00061-auslieferungspruefung.md)) ruft einmal `GET /api/openapi.json` — belegt die Erzeugung im Einzeldatei-Programm ohne Trimmen.
- Wird ein Weg anonym oder nicht mehr anonym, ändert sich `x-anonym` im Dokument von selbst; die Liste im Abtasttest ändert sich sichtbar (ADR-0012).

## Pre-Mortem

Es ist ein Monat nach dem Einbau. Es ging schief, weil …

1. **… eine Karte einen Weg ohne Beschreibung baute und das Gate erst auf `main` rot wurde.** Früh-Indikator: die Pflichtprüfung nennt Methode und Pfad. Gegenmaßnahme: Meldung des Tests nennt die fehlende Zeile und das Vokabular (`Beschreibe`, `Accepts`, `Produces`, `Fehler`); der Director gibt Karten mit neuen Wegen den Hinweis im Auftrag.
2. **… ein Paketupdate eine Sicherheitsmeldung oder einen Bruch brachte** (wie 10.0.1/`Microsoft.OpenApi` 2.0.0). Früh-Indikator: Wiederherstellung rot mit `NU1903`/`NU1605`. Gegenmaßnahme: festgelegte Version, Dependabot nur über das Gate; Rückweg Variante B, das Orakel bleibt.
3. **… ein Körpertyp von dem abwich, was der Parser liest** und Agenten ein falsches Feld sendeten. Früh-Indikator: Pflichtfeld-Probe rot. Gegenmaßnahme: Probe (e); langfristig typisierte Körper bei Berührung.
4. **… das Dokument den Host eines Aufrufers enthielt oder ein Proxy eine alte Fassung hielt.** Früh-Indikator: Test (c). Gegenmaßnahme: `servers` leer; `no-store`.
5. **… die Seite doch Fremdcode oder ungeprüften Text auslieferte** (eine Zusammenfassung mit `<`). Früh-Indikator: Test (d). Gegenmaßnahme: HTML-Kodierung im Renderer, CSP-Kopf als zweite Linie.
6. **… die Erzeugung im selbstständigen Programm brach** (Reflexion, Trimmen später). Früh-Indikator: Aufruf in der Auslieferungsprüfung 500. Gegenmaßnahme: ADR-0023 schließt Trimmen aus; wer es einführt, trifft diese Erzeugung zuerst.

## Offene Fragen (mit Empfehlung)

1. **Soll die Seite ein eigenes Wireframe bekommen?** (Frage an den **gestalter**; Leitplanke 3 verlangt Freigabe vor dem Bau.) Empfehlung: nein — schlichte Tabelle mit den vorhandenen Tokens, Material 3 nur im Rahmen der Tokens; der ux-reviewer prüft sie nach dem Bau auf Lesbarkeit, Kontrast und Tastaturfluss (Tabellenüberschriften, Sprungmarken je Pfad).
2. **Wann kommt das Schema des API-Keys ins Dokument?** (Frage an den **planer**.) Empfehlung: Kriterium von I0031 („Mit API-Key aufrufen“) um „`securitySchemes` nennt den Key“ ergänzen; bis dahin nur die Sitzung.
3. **Soll `GET /api` per `Accept: application/json` die Endpunktliste liefern?** (Frage an den **product-owner**.) Empfehlung: nein; `endpunkte` ist der Weg für Agenten, keine Aushandlung des Inhalts.
4. **Reihenfolge der Merges von #33 und #62?** (Frage an den **director**.) Empfehlung: #33 zuerst; #62 ergänzt `Beschreibe` und bleibt sonst unverändert — andernfalls ergänzt #33 beim Zusammenführen den Weg selbst.

## Ergänzung 2026-12-07 (Budget der Beschreibung, Karte #199)

Das Budget für `openapi.json` in Entscheidung 4 steigt von 256 KiB auf **320 KiB**; `endpunkte` bleibt bei 32 KiB. Anlass: Mit I0206 misst die Beschreibung 265 776 Byte, die frühere Grenze war überschritten. Die Anhebung hat der product-owner entschieden (`AI-Team/po-entscheidungen.md` Z. 272; `Anforderungen/R00016-api-beschreibung-lesen.md`, Abschnitt „Ergänzung 2026-12-07 (PO, #199)“). Der Text oben bleibt unverändert; maßgeblich für die Fitness Function ist diese Ergänzung.

Regel: **Wird 320 KiB erreicht, geht die Frage an den product-owner; die Grenze wird nicht still angehoben.**

## Ergänzung 2026-12-13 (Budget der Endpunktliste, Karte #80, PO #80)

Das Budget für `GET /api/endpunkte` steigt von 32 KiB (32 768 Byte) auf **40 KiB (40 960 Byte)**; `openapi.json` bleibt bei 320 KiB. Anlass: Mit I0080 misst die Liste 33 422 Byte, die Grenze war überschritten. Die Anhebung hat der product-owner entschieden (`AI-Team/po-entscheidungen.md` Zeile 478, Commit 87b046d9); gekürzt wird nicht, Zusammenfassungen werden nicht um der Grenze willen verstümmelt. Der Text oben und die Ergänzung vom 2026-12-07 bleiben unverändert; maßgeblich für die Fitness Function von `endpunkte` ist diese Ergänzung.

Regel: **Schwelle 36 864 Byte (90 %).** Misst ein Bericht des entwicklers diesen Wert oder mehr, kommt Karte #287 „Endpunkte-Beschreibung als Kurzform“ vor die nächste Karte, die einen Weg bringt. **Wird 40 960 Byte erreicht, geht die Frage an den product-owner; die Grenze wird danach nie wieder still angehoben.** Jeder Bericht eines entwicklers nennt die Messung (Byte vorher → nachher).

## Quellen / Bezuege

- Vision R00000 (Leitplanken 1, 3, 5, 6); Auftrag `Dokumentation/Auftrag/kanbanE-auftrag.md` (Abschnitt API); WBS I0033; ADR-0003, ADR-0007, ADR-0009 (R2), ADR-0012 (Anmeldepflicht, Abtasttest), ADR-0017 (Ereignisnamen), ADR-0022 (Weg `bewegen`), ADR-0023 (kein Trimmen); Quellcode: `Source/KanbanE.Web/ApiBeschreibung.cs`, `ApiWege.cs`, `Anmeldung/Anonymitaet.cs`, `Anmeldung/Anmeldepflicht.cs`, `Einrichtung/Einrichtungssperre.cs`, `Start/Webanwendung.cs`, `Fehlerantwort.cs`, `Jsonanfrage.cs`, `Boards/Boardendpunkt.cs`.
- Eigene Proben (oben). Aussagen über Eigenschaften der Bibliothek stammen aus der Probe, nicht aus der Herstellerdokumentation (nicht abgerufen); die Sicherheitsmeldung GHSA-v5pm-xwqc-g5wc ist die Ausgabe des Wiederherstellens, nicht nachgelesen. Skills `optionen-vor-entscheidung`, `verstaerken-und-pre-mortem`, `dependency-probe`, `adr-vorlage`.
