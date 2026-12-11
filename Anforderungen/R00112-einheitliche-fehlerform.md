---
id: R00112
status: Neu
datum: 2026-12-11
---

# R00112: Einheitliche Fehlerform — jede Abweisung unter /api ist `{fehler}`, bewiesen über alle Wege und beim Bau bewacht

## Beschreibung

Ein Agent, der einen Fehler provoziert (falscher Körper, ungültiger Pfadwert, fehlende Anmeldung, falsche Methode, Überlast), bekommt an jedem Weg unter `/api` dieselbe Antwort: einen Status aus einer festen Liste und ein JSON-Objekt mit dem Code im Feld `fehler` — nie 422, nie Klartext, nie einen leeren Körper, nie einen Ausnahmetext. Die Form gibt es schon (`Abweisung.Merke`); diese Anforderung macht sie durchsetzbar: ein Test über alle Wege beweist sie, ein Start-Wächter und eine Architekturregel verhindern, dass ein neuer Weg sie bricht, und der einzige abweichende Fall (Zahl der Spalte im Pfad) wird zum Formfehler 400.

Zahlt ein auf: [Vision](R00000-vision.md) — „Mensch und Agent arbeiten gleichberechtigt … der Agent über die REST-API“ (Zielbild 1, Leitplanke 6): ein Agent ordnet jede Abweisung über einen Code, ohne Sonderfälle je Weg.

### Domänenbezug
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Spalte](../Dokumentation/Domaenenwissen/D00003-spalte.md)

## User Stories

### US-1
**Jede Abweisung hat dieselbe Form**

Als Agent der Software Factory mit dem Key „factory“ von `mi` möchte ich auf jeden fehlerhaften Aufruf eine Antwort `{fehler}` mit festem Status bekommen, damit ich ohne Sonderfall je Weg entscheiden kann, ob ich korrigiere, warte oder einen Menschen rufe.

**Szenario: Körper mit falschem Typ**
- **Gegeben** „factory“ darf „Entwicklung“ bearbeiten
- **Wenn** er `POST /api/aufgaben` mit dem Körper `[]` sendet
- **Dann** antwortet die API 400 mit `Content-Type: application/json; charset=utf-8` und einem Objekt, dessen `fehler` ein Code ist (Bestand nach ADR-0052: `anfrage.ungueltig` oder der Code des Felds)
- **Und** der Körper enthält weder `[]` noch einen Ausnahmetext

**Szenario: GUID im Pfad ungültig**
- **Gegeben** „factory“ wie oben
- **Wenn** er `GET /api/aufgaben/abc` ruft
- **Dann** antwortet die API 400 `{"fehler":"aufgabe.ungueltig"}`

**Szenario: über alle Wege**
- **Gegeben** das laufende Programm mit allen Wegen der Endpunktliste
- **Wenn** jeder Weg (außer dem Fangweg) mit jeder Provokation der Liste aus ADR-0073 gerufen wird
- **Dann** hat jede Antwort mit Status ≥ 400 die Form aus US-1, und keine ist 422, Klartext, HTML oder ohne Körper (außer `HEAD`)

### US-2
**Tippfehler in der Spalte ist ein Formfehler**

Als Agent mit dem Key „factory“ von `mi`, die „Entwicklung“ sehen darf, möchte ich bei `…/spalten/abc/karten` 400 `spalte.ungueltig` bekommen statt 404 `weg.unbekannt`, damit ich einen Tippfehler von einer fehlenden Spalte unterscheiden kann.

**Szenario: Zahl ungültig**
- **Gegeben** Board „Entwicklung“ mit Spalte 1
- **Wenn** „factory“ `GET /api/boards/entwicklung/spalten/abc/karten` ruft
- **Dann** antwortet die API 400 `{"fehler":"spalte.ungueltig"}`

**Szenario: Grenze und fehlendes Ziel**
- **Gegeben** Board „Entwicklung“ ohne Spalte 999
- **Wenn** „factory“ `…/spalten/999/karten` und `…/spalten/2147483648/karten` ruft
- **Dann** ist die erste Antwort 404 `board.nicht-gefunden` und die zweite 400 `spalte.ungueltig`

**Szenario: kein Orakel**
- **Gegeben** „Personal“, das `mi` nicht sehen darf, und kein Board `gibt-es-nicht`
- **Wenn** „factory“ `…/personal/spalten/abc/karten`, `…/gibt-es-nicht/spalten/abc/karten` und `…/entwicklung/spalten/abc/karten` ruft
- **Dann** sind Status, Körper und vergleichbare Kopfzeilen (ohne `date`) der drei Antworten gleich

### US-3
**Neue Wege können die Form nicht still brechen**

Als Betreiber von kanbanE möchte ich, dass ein Weg mit getyptem Parameter den Start verweigert und eine fremde Fehlerform den Architekturtest rot macht, damit die Form auch nach künftigen Karten gilt.

**Szenario: getypter Parameter**
- **Gegeben** ein Weg unter `/api` mit dem Handler `(HttpContext k, int seite) =>`
- **Wenn** kanbanE startet
- **Dann** endet es mit Exit-Code 1 und einer Zeile, die Methode und Muster des Wegs nennt, ohne eine Anfrage anzunehmen

**Szenario: fremde Fehlerform im Quelltext**
- **Gegeben** ein Endpunkt in `KanbanE.Web` mit `Results.UnprocessableEntity(…)`
- **Wenn** der Architekturtest läuft
- **Dann** ist er rot und nennt Datei und Zeile

**Szenario: Entwicklungsumgebung gesetzt**
- **Gegeben** `ASPNETCORE_ENVIRONMENT=Development`
- **Wenn** kanbanE startet und eine Anfrage mit abgeschnittenem Körper `{` eingeht
- **Dann** antwortet es wie in `Production` mit 400 `{fehler}`, ohne HTML-Fehlerseite

### US-4
**Alle Pflichtstatus und Zusatzfelder sind belegt**

Als Betreiber möchte ich, dass jeder Lauf der Prüfung 400, 401, 403, 404, 405, 409, 413, 415 und 503 mindestens einmal sieht und Zusatzfelder nur aus der festen Liste zulässt, damit der Beweis nicht schweigend leer bleibt.

**Szenario: Positivkontrolle**
- **Gegeben** eine eingerichtete und eine nicht eingerichtete Testinstanz
- **Wenn** die Prüfung über alle Wege läuft
- **Dann** zählt sie jeden der neun Pflichtstatus mindestens einmal, sonst ist sie rot mit dem fehlenden Status

**Szenario: Zusatzfeld außerhalb der Liste**
- **Gegeben** eine Abweisung `board.adresse-vergeben` mit `{"fehler":"board.adresse-vergeben","slug":"entwicklung"}`
- **Wenn** die Beschreibungsprüfung die Felder abgleicht
- **Dann** ist sie grün; trüge dieselbe Antwort zusätzlich `details`, wäre sie rot

## Funktionale Anforderungen

- Jede Antwort mit Status ≥ 400 unter `/api` ist ein JSON-Objekt mit `fehler` nach dem Muster `^[a-z0-9]+([.-][a-z0-9]+)*$`.
- Status nur aus `400 401 403 404 405 408 409 413 415 429 503` (500 `server.fehler` nur für Unerwartetes, nie durch Eingabe provozierbar); nie 422.
- Zusatzfelder nur aus der festen Liste, je an ihren Code gebunden: `wartezeitSekunden`, `slug`, `anwendungen`, `aufgaben`, `kuerzel`, `meldung` (ADR-0073, X00004).
- Kein Ausnahmetext, keine Ausnahmeart, kein Stapel, kein Dateipfad, kein SQL und kein eingesandter Wert im Fehlerkörper (Ausnahme `slug` im Adresskonflikt).
- Die Spalte im Pfad der Kartenseite wird als Text angenommen und vor jeder Abfrage geprüft; ungültig = 400 `spalte.ungueltig`.
- Kein Handler unter `/api` hat einen Parameter außer `HttpContext` und `string`; sonst verweigert der Start.
- Das Programm läuft immer in der Umgebung `Production`.
- Außerhalb `/api` und für Abweisungen, die Kestrel vor der Anwendung trifft, ändert sich nichts; diese sind belegt, nicht zugesichert.

## Nicht-funktionale Anforderungen

- Sicherheit: kein Informationsabfluss über Fehlerkörper (Marke der Eingabe nie im Körper); Formfehler 400 hängt nur am Wert, nie an Existenz oder Recht (kein Orakel); Angriffsmatrix des security-reviewer vor dem Bau.
- Rückwärtsverträglichkeit: kein Status und kein Code eines bestehenden Wegs ändert sich außer dem Zahlfall der Spalte; Oberfläche und Agenten bleiben unverändert.
- Gate-Zeit: die Prüfung über alle Wege läuft in der Abtastung der Wege, nicht in der Auswahl nach Diff (X00008); Kosten |Wege| × |Provokationen| Anfragen mit höchstens 16 KiB + 1.

## Akzeptanzkriterien

Fertig-Kriterium von I0034 im Wortlaut: „Gegeben ein Rumpf mit falschem Typ oder ein Pfadparameter `abc` statt einer GUID, wenn er eingeht, dann antwortet die API 400 mit `{fehler}`, nie 422 und nie Klartext; 401, 403, 404, 409 und 503 kommen in derselben Form.“

Testebene in Klammern (Einheit, Integration, Akzeptanz = API-Treiber gegen das echte Programm, Architektur = Quelltexttest). Kein Browser-E2E: keine sichtbare Änderung, kein Hot Path; die Oberfläche ruft die Kartenseite nur mit Zahlen.

### Spalte im Pfad als Formfehler (F0067)

- [ ] **K1** Gegeben „Entwicklung“ mit Spalte 1 und der Key von `mi`, wenn `GET /api/boards/entwicklung/spalten/abc/karten` gerufen wird, dann kommt 400 `{"fehler":"spalte.ungueltig"}` und genau eine Zeile `anfrage.abgewiesen` mit `grund=spalte.ungueltig`; mit der Sitzung von `mi` ebenso. (Akzeptanz)
- [ ] **K2** Gegeben die Pfadwerte `abc`, `0`, `01`, `-1`, `+1`, `１` (Vollbreite), `2147483648` und 300 Ziffern, wenn die Spalte gelesen wird, dann ist jeder ein Formfehler; `1`, `42` und `2147483647` sind Zahlen. (Einheit; Akzeptanz für `abc`, `01`, `2147483648`)
- [ ] **K3** Gegeben „Personal“ (für `mi` unsichtbar) und kein Board `gibt-es-nicht`, wenn `…/spalten/abc/karten` an „Entwicklung“, „Personal“ und `gibt-es-nicht` gerufen wird, dann sind Status, Körper und Kopfzeilen (ohne `date`) der drei Antworten byte-gleich. (Akzeptanz)
- [ ] **K4** Gegeben „Entwicklung“ ohne Spalte 999, wenn `…/spalten/999/karten` gerufen wird, dann kommt 404 `board.nicht-gefunden` wie bisher; `…/spalten/abc/karten?limit=0` kommt 400 `spalte.ungueltig` (Pfadform vor Abfragewert). (Akzeptanz)
- [ ] **K5** Gegeben der Weg der Kartenseite, wenn `POST …/spalten/abc/karten` gesendet wird, dann kommt 405 `methode.nicht-erlaubt` mit `Allow: GET`; `GET /api/openapi.json` nennt `spalte.ungueltig` unter 400 dieses Wegs, und die Beschreibungsprüfung ist grün. (Akzeptanz)

### Fremde Fehlerform beim Bau abgewiesen (F0068)

- [ ] **K6** Gegeben eine Wegliste mit `(HttpContext k, int seite) =>`, `Guid`, einem Datensatz oder `[FromBody]`, wenn der Start-Wächter sie prüft, dann wirft er mit Methode und Muster des Wegs; `(HttpContext k, string slug) =>` ist frei. (Einheit) Mit dem Mutanten im echten Programm endet der Start mit Exit-Code 1 und dieser Zeile. (Akzeptanz)
- [ ] **K7** Gegeben je ein Probetext mit `Results.Problem`, `ValidationProblem`, `UnprocessableEntity`, `Results.StatusCode(`, `TypedResults.`, `ProblemDetails`, `AddProblemDetails`, `UseExceptionHandler`, `UseStatusCodePages`, `UseDeveloperExceptionPage` und `new Fehlerantwort(` in einem Endpunkt, wenn die Architekturregel prüft, dann meldet sie jeden mit Datei und Zeile; `new Fehlerantwort(` in `Protokoll/Abweisung.cs` und `Fehlerprotokoll.cs` sowie Treffer in Kommentaren und Zeichenketten meldet sie nicht; der Bestand ist frei. (Architektur)
- [ ] **K8** Gegeben `ASPNETCORE_ENVIRONMENT=Development` und `DOTNET_ENVIRONMENT=Development`, wenn kanbanE startet, dann ist die Umgebung `Production` (Integration), und `POST /api/aufgaben` mit Körper `{` ergibt 400 JSON `{fehler}`, kein HTML. (Akzeptanz)

### Fehlerform über alle Wege bewiesen (F0069)

- [ ] **K9** Gegeben die Zeilen `api.endpunkt`, wenn die Prüfmenge gebildet wird, dann enthält sie jede Zeile außer dem Fangweg (Zahl gleich der Zeilenzahl − 1; ein fehlender Weg ⇒ rot) und je Weg die Provokationen aus ADR-0073 Entscheidung 7, jede mit eigener Marke. (Einheit)
- [ ] **K10** Gegeben gebaute Antworten, wenn die Invarianten geprüft werden, dann meldet die Prüfung 422 (I1), Klartext, HTML und leeren Körper (I2/I3), ein Feld außerhalb der Liste (I3), `fehler` ohne passende Zeile `anfrage.abgewiesen` (I4), Marke oder Ausnahmetext im Körper (I5) und eine abweichende Wiederholung (I6); `HEAD` ohne Körper und 429 mit `wartezeitSekunden` meldet sie nicht. (Einheit)
- [ ] **K11** Gegeben das laufende Programm, wenn jeder Weg der Prüfmenge mit jeder Provokation gerufen wird, dann hat keine Antwort ≥ 400 einen Befund nach I1–I6; der Mutant „Fangweg ohne Körper“ macht den Test rot, ebenso `Results.StatusCode(422)`, `ex.Message` im Körper und `Results.Json(new Fehlerantwort(…))` ohne `Abweisung.Merke`. (Akzeptanz)
- [ ] **K12** Gegeben eine eingerichtete und eine nicht eingerichtete Testinstanz, wenn die Prüfung läuft, dann kommen 400, 401, 403, 404, 405, 409 (Einrichtung), 413, 415 und 503 (`strom.zu-viele`, elfter Strom) je mindestens einmal vor; fehlt einer, ist sie rot mit diesem Status. (Akzeptanz)
- [ ] **K13** Gegeben fünf Rohanfragen auf einem Socket (ungültige Anforderungszeile, zu lange Anforderungszeile, Kopfsumme über der Grenze, nicht unterstützte Protokollversion, ungültiger `Host`), wenn sie eingehen, dann sind Status und Körperlänge je Probe festgehalten, es entsteht keine Zeile `anfrage.abgewiesen`, und eine folgende normale Anfrage antwortet 200. Kein Körper wird zugesichert. (Akzeptanz)
- [ ] **K14** Gegeben die echten Abweisungen der Beschreibungsprüfung, wenn ihre Felder abgeglichen werden, dann tragen sie außer `fehler` nur `wartezeitSekunden` (`*.warten`), `slug` (`board.adresse-vergeben`), `anwendungen` (`remote.verwendet`), `aufgaben` (Anwendung verwendet), `kuerzel` (Stilllegung) und `meldung` (Zugangsdaten im Remote); ein anderes Feld oder ein Feld an einem anderen Code ⇒ rot. (Akzeptanz)

### Bestandstests, die sich ändern (vorher benannt, überholt durch K1 und K5)

- `Testsprache/Api/FalscheMethode.Keys.cs`: `SitzungswegeNebenDemRouting` hält `/api/boards/entwicklung/spalten/abc/karten` mit Key als 404 `weg.unbekannt` fest — **überholt**; der Eintrag entfällt, der Fall wird 400 `spalte.ungueltig` (K1). Muster `{id:int}` in der Liste der Key-Wege (Zeile 28) wird `{id}`.
- `Testsprache/Api/FalscheMethode.Pfade.cs:64` (`GET … verfehlt int` → 404) — überholt, jetzt 400; `:90` (Pfad mit `abc` in der Fangweg-Abtastung) — mit 400/405 statt Fangweg.
- `Testsprache/Api/FalscheMethode.Abnahme.cs:52` (`DELETE …/spalten/abc/karten` → 404 „Einschränkung int verfehlt“) — überholt, jetzt 405 `Allow: GET`.
- Muster `{id:int}` in `FalscheMethode.Abtastung.cs:68/85`, `Testsprache/Keys/EigeneKeys.cs:233`, `Treiber/BoardarchivSichtprobe.cs:13/78` → `{id}`.
- Sonst bleibt jeder bestehende Test unverändert grün.

## Betroffene Verzeichnisstruktur

Adapter `Source/KanbanE.Web/Boards/` (Kartenseite), `Source/KanbanE.Web/Api/Wegmetadaten.cs`, `Source/KanbanE.Web/Start/Webanwendung.cs`; Fachlogik der Spaltennummer im Topic der Kartenseite in `Source/KanbanE.BL/`; Architekturregel in `Source/KanbanE.BL.Tests/Architektur/`; Prüfung über alle Wege in `Source/KanbanE.AcceptanceTests/Testfaelle/Api/` und `Testsprache/Api/` (A00121).

## Technische Überlegungen

### Ablauf

1. **Spalte als Text** (F0067)
   - 1.1 Weg `/{slug}/spalten/{id}/karten`, Handler `(HttpContext, string, string)`
   - 1.2 Interactor: Form der Spalte → Abfragewerte → Sichtbarkeit → Seite; Formfehler `spalte.ungueltig` über `Abweisung.Merke`
   - 1.3 `.Fehler(400, "spalte.ungueltig | lesen.limit-ungueltig | lesen.cursor-ungueltig")`
2. **Wächter** (F0068, nach F0067)
   - 2.1 `Wegmetadaten.PruefeHandlersignaturen(app)` neben `PruefeEindeutigeFehlerstatus` (`Webanwendung.cs:100`)
   - 2.2 Architekturregel „keine fremde Fehlerform“
   - 2.3 `WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Production", … })`
3. **Beweis** (F0069, parallel)
   - 3.1 Prüfmenge × Provokationen → Rohanfragen mit Marke
   - 3.2 Antwort + Zeile `anfrage.abgewiesen` → Befunde I1–I6
   - 3.3 Pflichtstatus zählen; Kestrel-Rohproben; Zusatzfeldliste

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Vorplanung** aus der WBS (B1128–B1139); welche Bubbles es werden, entscheidet der entwickler.

- F0067: Pfadtext → Spaltennummer oder Formfehler (B1128) · Weg ohne Einschränkung, Interactor prüft Form zuerst (B1129) · Bestandstests nachziehen (B1130)
- F0068: Endpunkte → nichts oder `StartVerweigertException(1, Weg)` (B1131) · Quelltext → Befundliste (B1132) · Umgebungsvariablen → `Production` (B1133)
- F0069: Zeilen `api.endpunkt` + Beispieltabelle → Proben (B1134) · Rohantwort + Protokoll + Marke → Befunde (B1135) · Pflichtstatus herstellen (B1136) · Testfall (B1137) · Kestrel-Rohproben (B1138) · Zusatzfeldliste (B1139)

**Wichtige Einstiegsstellen:** `Boardleseendpunkt.Bilde` (einziger Weg mit `{id:int}` und `int`-Parameter), `Webanwendung` (Builder, Wächteraufrufe beim Start), `Abweisung.Merke` (einziger Erzeugungsort, Orakel des Tests).

### Änderungen an bestehenden Klassen

- `Boardleseendpunkt`: Muster und Handler der Kartenseite, Beschreibung 400.
- `Wegmetadaten`: neue Prüfung `PruefeHandlersignaturen`.
- `Webanwendung`: Builder mit fester Umgebung; Aufruf des Wächters.
- Testsprache `FalscheMethode.*`, `EigeneKeys`, `BoardarchivSichtprobe`, `Beschreibungspruefung`: siehe Bestandstests.

## Tests

- **Einheit:** Spaltennummer (K2), Start-Wächter (K6), Invarianten-Prüfer (K10), Prüfmenge (K9) — pure Logik.
- **Architektur:** K7 gegen Probetexte und Bestand.
- **Integration:** Umgebung `Production` am gebauten Host (K8).
- **Akzeptanz:** K1, K3–K5, K6 (Start), K8, K11–K14 gegen das echte Programm.
- **E2E:** keiner (keine Oberfläche betroffen).
- Jeder neue Test war einmal rot (Vorher-Stand oder Mutant aus ADR-0073).

## Abhängigkeiten

- Abhängig von: I0031 Mit API-Key aufrufen (grün); F0068 braucht F0067 (heutiger `int`-Parameter der Kartenseite); F0067 und F0069 sind parallel.
- Blockiert: —

## Offene Fragen

Fragen an den product-owner, bis zur Antwort gilt die Empfehlung (ADR-0073):
1. Ungültiger Zahlwert im Pfad = 400 `spalte.ungueltig` statt 404? Empfehlung: ja. Bei Nein entfällt F0067, und der Wächter (K6) braucht eine benannte Ausnahme für den `int`-Parameter der Kartenseite.
2. Kein generisches `feld`/`details`? Empfehlung: ja.
3. Datenbank nicht erreichbar bleibt 500, kein 503? Empfehlung: ja.

An den architekt: ADR-0073 nennt die Architekturregel R12; R12 ist durch ADR-0053 (Leseform) belegt. Vorschlag: R13.

## Manuelle Vorbereitungstätigkeiten

- Angriffsmatrix (security-reviewer): Informationsabfluss über Fehlerkörper (Marken, Stapel/Pfade bei `Development`, Kestrel-Rohantworten), Reihenfolge 400 vor 403/404 bei Pfadform, Zusatzfelder `slug`/`meldung`.

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser: die Form `{fehler}` gilt heute nur nach Brauch in rund 25 Endpunktdateien; ein neuer Handler mit `int`- oder `Guid`-Parameter ließe das Framework mit 400 ohne Körper antworten (in `Development` mit 500), und kein Test würde rot. Wenn der Start getypte Parameter verweigert und die Architekturregel fremde Fehlerformen verbietet, dann kann ein solcher Weg gar nicht erst entstehen; wenn zusätzlich die Prüfung über alle Wege jede Abweisung gegen I1–I6 hält und jeden Pflichtstatus sieht, dann fällt auch ein Fall auf, den kein Wächter abdeckt. Dadurch kann sich ein Agent auf einen einzigen Code im Feld `fehler` verlassen. Der Hebel sitzt an der Durchsetzung und nicht an der Form, weil die Form schon stimmt; ein Netz am Rand oder Problem Details (ADR-0073, Optionen B und D) würde fehlende Fachcodes verdecken oder Oberfläche und Agenten brechen.

## Missing-Docs

- Verhalten von Kestrel bei Abweisungen vor der Anwendung (Status, Körper, Verbindungsende) ist Vermutung (ADR-0073 Entscheidung 6); K13 belegt es beim ersten Lauf.
- Ob die Parameterliste eines Minimal-API-Handlers mit Closure verlässlich aus den Endpunkt-Metadaten lesbar ist (B1131), ist im Projekt noch nicht erprobt.

## Notizen

Optionen aus ADR-0073 (gewählt: A Allquantor-Test plus Wächter). Verworfene Alternativen:
- B Netz am Rand (`UseStatusCodePages`): heute nicht erreichbar und nicht testbar, verdeckt fehlende Fachcodes; bleibt nachrüstbar.
- C Ausnahmen statt Ergebnis: Umbau von etwa 25 Dateien, widerspricht X00004.
- D Problem Details: bricht Oberfläche und Agenten (`inhalt.fehler`).

Schnitt: drei Slices statt einer Interaction, weil die Zählung zwölf Bubbles ergibt (mehr als acht) und die Teile getrennt fertig werden; Wächter nach der Spalte, weil der heutige Handler der Kartenseite einen `int`-Parameter hat.

Umfang (`/planung zaehlen`, gezählt): F0067 3 Bubbles (6 h), F0068 3 Bubbles (6–8 h), F0069 6 Bubbles (12–16 h); zusammen 12 Bubbles, 24–30 h (9 × 2 + 3 × 2–4); bis Bubble geplant, Aufwand je Bubble ist die Untergrenze aus der WBS, keine Schätzung.
