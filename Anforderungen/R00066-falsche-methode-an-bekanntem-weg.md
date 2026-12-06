---
id: R00066
status: Neu
datum: 2026-12-03
---

# R00066: Falsche Methode an bekanntem Weg

## Beschreibung

Ruft ein angemeldeter Benutzer oder ein Agent einen Pfad der API mit einer Methode, die es an diesem Pfad nicht gibt (`DELETE /api/benutzer-suche`, `PUT /api/boards`), antwortet kanbanE künftig 405 mit dem Kopf `Allow`, der die Methoden des Pfads nennt, und dem Körper `{"fehler":"methode.nicht-erlaubt"}`. Heute fängt der Fangweg `/api/{**rest}` jede solche Anfrage ab und antwortet 404, als gäbe es den Pfad nicht. Ein Pfad, zu dem es gar keinen Weg gibt, bleibt 404 und trägt künftig ebenfalls einen Körper `{"fehler":"weg.unbekannt"}`.

Diese Anforderung deckt die Befundkarte #195 ab (Herkunft: Bau #188, Angriffsmatrix-I0019-I0021, Zeilen A7 und B16). Sie bringt **keinen neuen Weg, keine Migration und keine Oberfläche**. Die Wege, die Anmeldepflicht und die API-Beschreibung bleiben, wie sie sind.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 (Weboberfläche und REST-API gleichberechtigt), Nutzer „Agenten, vor allem Instanzen der Software Factory“, Leitplanke 6 (der Agent erkundet die API selbst und braucht dafür richtige Signale).

### Domänenbezug
- [Weg (API)](../Dokumentation/Domaenenwissen/D00052-weg-api.md)
- [API-Beschreibung](../Dokumentation/Domaenenwissen/D00053-api-beschreibung.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [Protokollzeile](../Dokumentation/Domaenenwissen/D00024-protokollzeile.md)

Begriffe wie im Glossar: Ein **Weg** ist das Paar aus Methode und Pfad, und der **Fangweg** `/api/{**rest}` ist kein Weg. Neu in dieser Anforderung ist das **Pfadmuster**. Gemeint ist der Pfad eines Wegs mit seinen Platzhaltern (`/api/boards/{slug}`). Mehrere Wege können dasselbe Pfadmuster haben: `GET` und `POST /api/boards` teilen `/api/boards`.

## User Stories

„Eingerichtete Instanz“ heißt hier: Superadmin `sa`, `mi` („Mira Imhof“, kein Superadmin) mit `bearbeiten` auf „Entwicklung“ (Slug `entwicklung`), ohne Recht auf „Personal“ (Slug `personal`); `mi` hat einen gültigen API-Key.

### US-1

**Falsche Methode wird als falsche Methode gemeldet**

Als Agent mit dem Key von `mi`, der einen Weg mit der falschen Methode ruft, möchte ich 405 und die erlaubten Methoden erfahren, damit ich meinen Aufruf korrigiere, statt den Pfad für falsch zu halten.

**Szenario: Abnahme-Probe der Karte #195**
- **Gegeben** die eingerichtete Instanz und `mi` mit Sitzung
- **Wenn** `mi` `DELETE /api/benutzer-suche?q=a` ruft
- **Dann** antwortet die API 405 mit `Allow: GET` und `{"fehler":"methode.nicht-erlaubt"}`
- **Und** `PUT /api/boards` mit dem Körper `{"titel":"Probe"}` antwortet 405 mit `Allow: GET, POST`, und kein Board „Probe“ entsteht

**Szenario: Mit Key**
- **Gegeben** die eingerichtete Instanz
- **Wenn** ein Agent mit dem Key von `mi` `PUT /api/boards` ruft
- **Dann** antwortet die API 405 mit `Allow: GET, POST`, nicht 403 `anmeldung.sitzung-erforderlich`

**Szenario: Unbekannter Pfad**
- **Gegeben** die eingerichtete Instanz und `mi` mit Sitzung
- **Wenn** `mi` `DELETE /api/gibt-es-nicht` ruft
- **Dann** antwortet die API 404 mit `{"fehler":"weg.unbekannt"}` und ohne `Allow`

### US-2

**Jeder Weg der Routentabelle verhält sich gleich**

Als Betreiber, der neue Wege dazubaut, möchte ich, dass jedes Pfadmuster der Routentabelle falsche Methoden mit 405 beantwortet, damit kein Weg vergessen wird und kein neuer Weg eine Lücke öffnet.

**Szenario: Abtastung**
- **Gegeben** die eingerichtete Instanz und die Zeilen `api.endpunkt` ihres Startprotokolls
- **Wenn** zu jedem Pfadmuster jede Methode aus GET, HEAD, POST, PUT, PATCH, DELETE, OPTIONS gerufen wird, die dort keinen Weg hat
- **Dann** antwortet jede mit 405 und `Allow` mit genau den Methoden der Wege dieses Pfadmusters
- **Und** jede Methode, die dort einen Weg hat, bekommt nie 405

### US-3

**Die Anmeldung kommt vor der Methode**

Als Betreiber möchte ich, dass ein Aufruf ohne Anmeldung nichts über Pfade und Methoden erfährt, was er nicht ohnehin in der API-Beschreibung lesen kann, damit 405 kein neues Orakel öffnet.

**Szenario: Ohne Ausweis**
- **Gegeben** die eingerichtete Instanz
- **Wenn** ohne Sitzung und ohne Key `DELETE /api/benutzer-suche` und `DELETE /api/gibt-es-nicht` gerufen werden
- **Dann** antworten beide 401 mit `{"fehler":"anmeldung.erforderlich"}`, gleich in Status, Kopf `Allow` (fehlt) und Körper

**Szenario: Recht spielt keine Rolle**
- **Gegeben** die eingerichtete Instanz und `mi` mit Sitzung
- **Wenn** `mi` `DELETE /api/boards/entwicklung`, `DELETE /api/boards/personal` und `DELETE /api/boards/gibt-es-nicht` ruft
- **Dann** sind die drei Antworten gleich: 405, `Allow: GET`, `{"fehler":"methode.nicht-erlaubt"}`

## Funktionale Anforderungen

- Hat ein Pfad unter `/api` mindestens einen Weg, aber keinen mit der Methode der Anfrage, ist die Antwort 405 mit `Allow` (die Methoden aller Wege, deren Pfadmuster den Pfad trifft, durch „, “ getrennt) und `{"fehler":"methode.nicht-erlaubt"}`. Ob ein Pfadmuster trifft, entscheidet die Routentabelle mit ihren Einschränkungen (`{id:int}`), genau wie beim Routing.
- Hat ein Pfad unter `/api` keinen Weg, ist die Antwort 404 mit `{"fehler":"weg.unbekannt"}` und ohne `Allow`.
- `HEAD` und `OPTIONS` sind Methoden wie andere: Es gibt in der Routentabelle keinen Weg mit ihnen, also antworten sie an einem bekannten Pfad mit 405. `HEAD` bekommt dabei keinen Körper. Es gibt kein CORS und keine Vorabanfrage, deshalb erhält `OPTIONS` keine Sonderbehandlung. `Allow` nennt `HEAD` und `OPTIONS` nicht.
- Köpfe, die eine Methode überschreiben wollen (`X-HTTP-Method-Override`, `X-Method-Override`, `?_method=`), ändern nichts. Es zählt die Methode der Anfrage.
- Die Anmeldepflicht prüft vor der Methode, und zwar so, als wäre der Pfad ein Weg, der auch Keys zulässt. Ohne gültigen Ausweis folgt 401. Ein Benutzer mit offenem Passwortwechsel bekommt 403 `passwort.wechsel-erforderlich`. Sonst folgt 404 oder 405, egal ob der Ausweis eine Sitzung oder ein Key ist.
- Was vor dem Routing prüft, bleibt vorn: 403 `herkunft.unzulaessig` bei fremder Herkunft, 409 `einrichtung.offen` und `einrichtung.ablage-fehlt` während der Einrichtung.
- Der Körper einer Anfrage mit falscher Methode wird nicht gelesen, und nichts wird geschrieben.

## Nicht-funktionale Anforderungen

- Sicherheit: 404 oder 405 hängen nur vom Pfadmuster ab und nie von Daten (Board vorhanden, sichtbar, Recht). Die Methoden eines Pfads stehen ohnehin ohne Anmeldung in der API-Beschreibung, deshalb verrät 405 nichts Neues. Ohne Ausweis gibt es kein 405. Die Zugangsgrenze des Fangwegs wird `auch-key`. Er liefert nie Daten, nur 404 oder 405. Jeder echte Weg behält seine Zugangsgrenze.
- Protokoll: Jede Abweisung mit 404 oder 405 ergibt genau eine Zeile `anfrage.abgewiesen` mit Status und Grund. Der Pfad steht darin wie bei jeder Abweisung (`Pfadfeld`).
- Leistung: Die Methoden je Pfad liest die Instanz aus der Routentabelle, die beim Start einmal gebaut wird. Eine Anfrage greift nicht auf die Datenbank zu.

## Akzeptanzkriterien

### 405 statt 404
- [x] **K1** Gegeben die eingerichtete Instanz und `mi` mit Sitzung, wenn `DELETE /api/benutzer-suche?q=a` und `PUT /api/boards` mit dem Körper `{"titel":"Probe"}` gerufen werden, dann antworten beide 405 mit `{"fehler":"methode.nicht-erlaubt"}`, der erste mit `Allow: GET`, der zweite mit `Allow` = {GET, POST}, und `GET /api/boards` zeigt kein Board „Probe“. Das ist die Abnahme-Probe von #195 wörtlich. Heute rot: 404 ohne Körper und ohne `Allow`.
- [x] **K2** Gegeben die eingerichtete Instanz und `mi` mit Sitzung, wenn zu **jedem** Pfadmuster aus den Zeilen `api.endpunkt` (ohne `*`) mit Beispielwerten für die Platzhalter jede der sieben Methoden GET, HEAD, POST, PUT, PATCH, DELETE, OPTIONS gerufen wird, dann gilt für jede Methode ohne Weg an diesem Pfadmuster: 405, `Allow` gleich der Menge der Methoden mit Weg, und `{"fehler":"methode.nicht-erlaubt"}` (bei HEAD ohne Körper). Keine Methode mit Weg bekommt 405. Rechenbeispiel: `/api/boards` hat die Wege GET und POST, also ergeben HEAD, PUT, PATCH, DELETE und OPTIONS 5 Antworten 405 mit `Allow` = {GET, POST}. `/api/aufgaben/{guid}` hat GET (lesen) und PATCH (ändern), also ergeben 5 Methoden 405 mit `Allow` = {GET, PATCH}. Ein Pfadmuster, das in der Abtastung fehlt oder abweicht, lässt den Test mit Methode und Pfadmuster in der Meldung fehlschlagen. Heute rot: jede dieser Antworten ist 404.

### Unbekannt bleibt 404
- [x] **K3** Gegeben die eingerichtete Instanz und `mi` mit Sitzung, wenn `GET /api/gibt-es-nicht`, `DELETE /api/boards/entwicklung/gibt-es-nicht` und `DELETE /api/boards/entwicklung/spalten/abc/karten` gerufen werden (beim letzten verfehlt `abc` die Einschränkung `int`), dann antworten alle drei 404 mit `{"fehler":"weg.unbekannt"}` und ohne `Allow`. `POST /api` dagegen antwortet 405 mit `Allow: GET`. Heute: 404 ohne Körper (rot wegen des Körpers), `POST /api` 404 (rot).

### Anmeldung vor Methode, kein Orakel
- [x] **K4** Gegeben die eingerichtete Instanz, wenn `DELETE /api/benutzer-suche` und `DELETE /api/gibt-es-nicht` gerufen werden, dann antworten
  - (a) ohne Sitzung und ohne Key beide 401 mit `{"fehler":"anmeldung.erforderlich"}`, gleich in Status, Köpfen außer der Anfrage-Kennung und Körper (heute grün, bleibt grün);
  - (b) mit dem Key von `mi` 405 bzw. 404 (heute rot: beide 403 `anmeldung.sitzung-erforderlich`);
  - (c) als `mi` mit offenem Passwortwechsel (Passwort vom Superadmin neu gesetzt) beide 403 `passwort.wechsel-erforderlich` (heute grün);
  - (d) mit `Origin: https://boese.example` beide 403 `herkunft.unzulaessig` (heute grün).
- [x] **K5** Gegeben die eingerichtete Instanz und `mi` mit Sitzung, wenn `DELETE /api/boards/entwicklung` (sichtbar), `DELETE /api/boards/personal` (ohne Recht) und `DELETE /api/boards/gibt-es-nicht` gerufen werden, dann sind die drei Antworten in Status (405), `Allow` (GET) und Körper gleich. Heute: drei gleiche 404, also rot wegen des Status.

### Protokoll und Beschreibung
- [x] **K6** Gegeben die eingerichtete Instanz mit Protokollstufe Information, wenn `mi` `DELETE /api/benutzer-suche` und `DELETE /api/gibt-es-nicht` ruft, dann steht je Anfrage genau eine Zeile `anfrage.abgewiesen`, und zwar mit `status=405 grund=methode.nicht-erlaubt` bzw. `status=404 grund=weg.unbekannt`. Die API-Beschreibung nennt danach dieselben Wege wie vorher. Das Startprotokoll trägt weiter genau eine Zeile mit Methode `*` (`/api/{**rest}`), und `BeschreibungspruefungTests` bleibt unverändert grün. Heute rot für die 405-Zeile; die übrigen Teile sind grün und bleiben grün.

## Betroffene Verzeichnisstruktur

Der Fangweg liegt in `Source/KanbanE.Web/Start/Webanwendung.cs`. Die Auskunft „Methoden eines Pfads“ entsteht im Web-Teil neben `ApiWege.cs`. Die Entscheidung 404/405 kommt als reiner Interactor in `Source/KanbanE.BL/` (Themenordner nach Wahl des Entwicklers, etwa `Protokoll/` oder ein neuer Ordner `Wege/`), sein Einheitstest in `Source/KanbanE.BL.Tests/` mit gespiegelter Struktur. Die Akzeptanztests liegen in `Source/KanbanE.AcceptanceTests/Testfaelle/Api/`, die Testsprache in `Testsprache/Api/`. Keine Migration, keine Datei in `wwwroot/`.

## Technische Überlegungen

### Optionen

| | A: Fangweg fragt die Routentabelle (Empfehlung) | B: Schattenweg je Pfadmuster | C: Fangweg entfernen, 405 von ASP.NET nutzen |
|---|---|---|---|
| Idee | Der Fangweg bestimmt die Methoden aller Pfadmuster, die den Pfad treffen, und antwortet 404 oder 405 | Je Pfadmuster ein zusätzlicher Endpunkt ohne Methode mit niedrigerer `Order`, der 405 antwortet | Ohne `/api/{**rest}` wählt das Routing seinen eingebauten 405-Endpunkt, eine Middleware ergänzt den Körper |
| Beschreibung und Protokoll | unverändert, ein Fangweg `*` | jeder Schattenweg erscheint als Zeile `*` und müsste aus Beschreibung und Protokoll gefiltert werden (bricht B0213) | Fangweg-Zeile entfällt, B0213 und D00052 sind anzupassen |
| `Allow` | Vereinigung über alle treffenden Muster, wie das Routing | nur das Muster mit dem höchsten Vorrang | wie das Routing |
| Anmeldepflicht | Metadatum am Fangweg (`.AuchMitKey()`) | Metadatum je Schattenweg | eingebauter Endpunkt ohne Metadaten, also bekommt ein Key 403 (K4b rot), Sonderfall nötig |
| Risiko | eigene Musterprüfung muss dem Routing gleichen (B0732) | Rangfolge zwischen Literal- und Platzhaltermustern | der Startseiten-Fangweg `{**path}` fängt dann `/api/…` (Startseite für API-Pfade) |

Empfohlen ist A: Sie ändert nur den einen Adapter, der heute falsch antwortet, hält Beschreibung und Protokoll stabil und lässt die Anmeldepflicht unberührt bis auf ein Metadatum. Die Gefahr, dass die Musterprüfung vom Routing abweicht, fängt die Abtastung K2 ab. Am billigsten ist es, die Muster mit `RoutePatternFactory` und `TemplateBinder`/`RoutePatternMatcher` samt Einschränkungen aus den `RouteEndpoint`s der `EndpointDataSource` beim Start zu bauen.

### Ablauf
1. **Vor dem Routing** (unverändert): Kopfzeilen, Fehlerprotokoll, Einrichtungssperre (409), Herkunftsprüfung (403).
2. **Routing**: Kein Weg passt in Methode und Pfad, also wählt das Routing den Fangweg `/api/{**rest}` (unverändert).
3. **Anmeldepflicht** (unverändert, liest Metadaten des Fangwegs): ohne Ausweis 401. Ein Key ist zulässig (neu: `.AuchMitKey()` am Fangweg). Bei offenem Passwortwechsel 403.
4. **Fangweg** (neu, dünner Adapter):
   - 4.1 `Wegmethoden` des Pfads aus der beim Start gebauten Auskunft holen (B0732)
   - 4.2 Interactor entscheidet (B0731): leere Menge ergibt 404 `weg.unbekannt`, sonst 405 `methode.nicht-erlaubt` + `Allow`
   - 4.3 Status, `Allow`, Körper über `Abweisung.Merke` schreiben; der Körper der Anfrage wird nicht gelesen

### Grobentwurf (Vorplanung, die Bubbles entscheidet der Entwickler)

**Wichtige Einstiegsstellen:** `app.MapFallback("/api/{**rest}", …)` in `Webanwendung.BindeEndpunkteAn` (heute `Abweisung.Merke` + `Results.NotFound()` ohne Körper).

- `Fangantwort` (DTO, immutable): Status 404 oder 405, Fehlercode, `Allow`-Text oder leer
- `Fangweg` (Interactor, pur, in `KanbanE.BL`)
  - `Fangantwort Entscheide(string methode, Wegmethoden wegmethoden)`
- `Wegmethoden` (benannte Collection): Methoden aller Pfadmuster, die einen Pfad treffen, ohne Doppelte, in fester Reihenfolge (GET, POST, PUT, PATCH, DELETE, dann ordinal)
- `Pfadmusterauskunft` (Operation, im Web-Teil): beim Start aus den `RouteEndpoint`s unter `/api` mit `IHttpMethodMetadata` gebaut; der Fangweg selbst zählt nicht
  - `Wegmethoden MethodenFuer(PathString pfad)`

Bubbles aus der WBS (I0213), als Datenfluss:
- B0729 Testfall Abnahme-Probe und Ausweis vor Methode: Testsprache → Testfälle (K1, K4), zuerst rot
- B0730 Abtasttest über die Routentabelle: Konsolenprotokoll + Beispielwerte → Aufrufe je (Pfadmuster, Methode) → Befundliste (K2), zuerst rot
- B0731 Abweisung des Fangwegs entscheiden: Methode + `Wegmethoden` → `Fangantwort` (Interactor)
- B0732 Methoden eines Pfads aus der Routentabelle: Pfad + `EndpointDataSource` → `Wegmethoden` (K3: Einschränkung `int`)
- B0733 Fangweg als dünner Adapter: HTTP-Anfrage → 404/405 mit Kopf und Körper, `.AuchMitKey()`
- B0734 Kein Orakel, Protokoll, Beschreibung und Bestandstests (K5, K6)

**Umfang** (`/planung zaehlen I0213`, gezählt aus der Hypothesen-Zählung der Untergrenzen, ungemessen): Falsche Methode an bekanntem Weg (I0213) = 6 Bubbles, davon 4 Standard (~2h: B0729, B0731, B0733, B0734) und 2 unklar (2–4h: B0730, B0732). Rest: 8h klar + 4–8h unklar · Richtwerte (ungemessen). Nicht enthalten: nichts, I0213 ist bis Bubble geplant.

Artboard: entfällt (D0006 hat keinen Bildschirm).

### Änderungen an bestehenden Klassen
- `Webanwendung`: Der Fangweg ruft Auskunft und Interactor und trägt `.AuchMitKey()`. Er bleibt der einzige Weg ohne Methode.
- Bestandstests mit heute erwartetem 404 an bekanntem Pfad werden auf 405 umgestellt: `HerkunftAendernTests.B0540_…` (GET, HEAD, POST, PATCH an `…/herkunft/kd:I0007` und POST mit `X-HTTP-Method-Override: PUT`, Meldung „auch kein 405“). Lockerungen `AnyOf(404, 405)` an Methodenproben werden auf 405 geschärft: `BenutzerAuflistenApiTests`, `BenutzerSuchenApiTests`, `RechteApiTests`, `PersonenAuflistenApiTests`, `EigeneKeys.Grenzen`. `ProtokollSchreibenTests` bekommt die Abweisung `(405, "methode.nicht-erlaubt")` in seiner Liste „jede Art der Abweisung“.
- **Key-Grenze, bewusst geändert:** Mit `.AuchMitKey()` steht der Fangweg im Startprotokoll als `methode=* pfad=/api/{**rest} zugangsgrenze=auch-key`. `EigeneKeys.DannSindGenauWerUndDieLesewegeFuerKeysGeoeffnetAsync` erwartet heute genau vier Key-Wege und ruft jeden Weg mit `zugangsgrenze=sitzung` mit Key, erwartet dabei 403 `anmeldung.sitzung-erforderlich`, auch den Fangweg (`/api/beispiel`). Der Test wird so umgestellt: Der Fangweg kommt als fünfter Eintrag `* /api/{**rest}` in die Menge, die vier echten Key-Wege bleiben genau dieselben, und der Fangweg antwortet mit Key 404 `weg.unbekannt`. Jeder echte Weg mit `sitzung` bleibt mit Key 403. Den geänderten Test prüft der security-reviewer.

## Tests

Nach der Projektregel „Interactor je Interaction, E2E nur für den Hot Path“: Der Interactor `Fangweg` trägt die Entscheidung 404/405 und wird als Einheit getestet. Alle sechs Kriterien hängen am echten HTTP-Weg mit Middleware-Reihenfolge, Köpfen und Protokoll. Sie laufen deshalb als Akzeptanztests gegen das echte Programm über den API-Treiber, ohne Browser.

**Unit:** `Fangweg.Entscheide` (pur): leere Menge → 404, Menge ohne Methode → 405 mit `Allow`, Methode in Kleinschreibung, Reihenfolge und Doppelte in `Allow`.
**Integration:** keine eigene; `Pfadmusterauskunft` hängt an ASP.NET und wird über K2/K3 geprüft (Testprojekte referenzieren `KanbanE.Web` nicht).
**Akzeptanz (API, ohne Browser):** K1 wörtlich (Abnahme-Probe #195). K2 als Abtastung über die Zeilen `api.endpunkt` (Vorbild: `Beschreibungspruefung` liest dieselben Zeilen). K3–K6 je ein Testfall. Mutanten, von denen jeder rot werden muss:
- „Fangweg wieder immer 404“: K1, K2, K5 rot
- „ein Pfadmuster fehlt in der Auskunft“: K2 rot mit Methode und Muster
- „Einschränkung ignoriert“: K3 rot
- „`.AuchMitKey()` entfernt“: K4b rot
- „405 vor der Anmeldepflicht“: K4a rot
- „`Allow` nur das erste Muster“: K2 an `/api/aufgaben/{guid}` rot

## Abhängigkeiten
- Abhängig von: I0033 API-Beschreibung lesen (R00016, grün: Zeilen `api.endpunkt`, Beschreibungsprüfung A00063), I0001 Gerüst (R00001, grün: Fangweg B0007).
- Blockiert: keine. I0034 Einheitliche Fehlerform (rot, ohne Requirement) findet 404 und 405 des Fangwegs schon in der Form `{fehler}` vor. I0031 Mit API-Key aufrufen (rot) erbt die Regel „Key an unbekanntem Pfad 404, an falscher Methode 405“.

## Offene Fragen

- keine an den Auftraggeber; die Entscheidungen stehen unter Notizen.

## Manuelle Vorbereitungstätigkeiten
- keine

## Manuelle Nachbereitungstätigkeiten
- keine

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser waren die Zeilen A7 und B16 der Angriffsmatrix I0019–I0021. Im Bau #188 antwortete `DELETE /api/benutzer-suche` mit 404, obwohl der Pfad existiert und nur die Methode falsch ist. Die Ursache ist der Fangweg `/api/{**rest}`: Er passt auf jede Methode, darum findet das Routing immer einen Kandidaten und erzeugt nie sein 405. Wenn der Fangweg selbst die Methoden des Pfads aus der Routentabelle liest, dann sieht ein Agent an einer falschen Methode 405 mit den erlaubten Methoden statt eines Pfads, den es angeblich nicht gibt. Er korrigiert also die Methode, statt Pfad, Slug oder Rechte zu verdächtigen. Der Hebel ist der Fangweg und nicht jeder einzelne Weg, denn nur er sieht alle falschen Aufrufe. Die Abtastung über die Routentabelle sorgt dafür, dass auch jeder künftige Weg ohne Handarbeit richtig antwortet.

## Missing-Docs

- `D00052 Weg (API)` kennt das Pfadmuster und die Antwort des Fangwegs (404/405) noch nicht; ein Nachtrag durch `/domaenenwissen` wäre nützlich.
- Wie ASP.NET Core einen Fangweg gegenüber dem eingebauten 405 bevorzugt, ist im Projekt nirgends festgehalten; eine Zeile im Architekturmodell (A00063 bzw. A00023) würde Folgekarten das Nachforschen ersparen.

## Notizen

**Entscheidungen der Detailplanung (Empfehlung angenommen):**
- `HEAD` an einem Weg mit nur `GET` ergibt 405 und kein 200 ohne Körper. Grund: Die Routentabelle und die API-Beschreibung kennen nur `GET`, und ein `HEAD` würde den Lesevorgang mit Rechteprüfung und Datenbankzugriff ganz durchlaufen. Agenten nutzen `HEAD` nicht.
- `OPTIONS` bekommt keine Sonderbehandlung, weil es kein CORS gibt (Leitplanke 1: ein Prozess, eine Herkunft).
- Ein Key an falscher Methode oder an unbekanntem Pfad bekommt 405 bzw. 404 statt 403 `anmeldung.sitzung-erforderlich`. Grund: Das 403 behauptet „mit Sitzung ginge es“, und das ist an einem Pfad ohne passenden Weg falsch. 404/405 verraten nur, was die API-Beschreibung ohne Anmeldung zeigt.
- Der Fehlercode heißt `methode.nicht-erlaubt` (nach dem Muster `weg.unbekannt`, `anfrage.kein-json`).
- Elementwege mit Rohpfadprüfung (`/api/aufgaben/{guid}/herkunft/{element}`, #108, `RawTarget`): `GET …/herkunft/kd:a%2Fb` trifft das Pfadmuster und ergibt 405 mit `Allow` = {PUT, DELETE}, obwohl `PUT` an genau diesem Rohpfad 404 `weg.unbekannt` ergibt. Das wird hingenommen: 405 hängt am Pfadmuster und nicht an der Prüfung im Weg, und es verrät keine Daten.

**Verworfene Alternativen:**
- B (Schattenweg je Pfadmuster): Jeder Schattenweg erscheint als Zeile `*` und als Endpunkt in der Beschreibung, und `Allow` nennt nur das Muster mit dem höchsten Vorrang.
- C (Fangweg entfernen): Der Startseiten-Fangweg würde `/api/…` übernehmen, und der eingebaute 405-Endpunkt trägt keine Metadaten, also bekäme ein Key 403.
- 404 behalten und nur dokumentieren: Das falsche Signal für Agenten bliebe, und die Angriffsmatrix verlangt 405.

**Bewusst nicht im Umfang:** die Fehlerform aller anderen 4xx (I0034), Keys an weiteren Wegen (I0031), `HEAD` als Lesen ohne Körper.
