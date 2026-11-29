---
id: R00005
status: Neu
datum: 2026-11-28
---

# R00005: Anmelden und abmelden

## Beschreibung

Ein Benutzer meldet sich mit Anmeldename und Passwort an und sieht danach die Startseite. Er meldet sich wieder ab. Ein falsches Passwort und ein unbekannter Anmeldename ergeben dieselbe Meldung, und auch an der Antwort ist nicht zu erkennen, welcher der beiden Fälle vorlag. Nach dem Abmelden ist die Sitzung auf dem Server beendet, und jede Seite führt zurück zur Anmeldung. Ab hier verlangt jeder Weg der API eine Anmeldung, wenn er nicht ausdrücklich als anonym gekennzeichnet ist.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 2 (Benutzer melden sich an), Leitplanken 6 (Rechte an einer Stelle), 11 (nie Passwörter im Protokoll), 12 (API p95 unter 300 ms) und 15 (nur HTTPS, `Secure`-Cookie); Nicht-Ziel „keine E-Mails“ (kein Passwort-Reset per Link).

## User Stories

Als Mitarbeiterin `mi`, die kanbanE im Büro und zu Hause im Browser nutzt,
möchte ich mich mit meinem Anmeldenamen und Passwort anmelden und am Ende wieder abmelden,
damit ich an meine Boards komme und niemand nach mir an diesem Rechner meine Sitzung weiterbenutzt.

### US-1

**Anmelden**

- **Gegeben** `mi` mit dem Passwort `mi-passwort-0815`, und `mi` ist nicht angemeldet
- **Wenn** ich `https://nuc5:51234/` öffne und mich als `mi` mit `mi-passwort-0815` anmelde
- **Dann** sehe ich die Startseite mit `mi` in der Kopfzeile, und nach dem Neuladen bin ich weiterhin angemeldet

### US-2

**Zurück, wo ich war**

- **Gegeben** ich bin nicht angemeldet und öffne den Verweis `https://nuc5:51234/#/boards/entwicklung`
- **Wenn** die Anmeldeseite erscheint und ich mich anmelde
- **Dann** steht in der Adresszeile weiterhin `#/boards/entwicklung` und nicht die Adresse der Startseite; die Ansicht des Boards selbst kommt mit I0050 Board ansehen

### US-3

**Vertippt oder unbekannt — dieselbe Meldung**

- **Gegeben** die Anmeldeseite
- **Wenn** ich `mi` mit `mi-passwort-0816` eingebe, und danach `xy` mit `mi-passwort-0815`
- **Dann** sehe ich beide Male „Anmeldung fehlgeschlagen.“ ohne Hinweis, ob der Name oder das Passwort falsch war, mein Anmeldename bleibt stehen, das Passwortfeld ist leer, und ich bin nicht angemeldet

### US-4

**Abmelden**

- **Gegeben** ich bin als `mi` angemeldet und habe `#/boards/entwicklung` offen
- **Wenn** ich mich abmelde und danach „Zurück“ drücke oder die Startseite öffne
- **Dann** sehe ich jedes Mal die Anmeldeseite und keine Daten, und ein Agent, der mein altes Cookie noch hat, bekommt für `GET /api/wer` 401 `anmeldung.erforderlich`

### US-5

**Ohne Anmeldung kein Zugang, auch nicht von fremden Seiten**

- **Gegeben** eine eingerichtete Instanz, und eine fremde Seite `https://fremd.example` im selben Browser
- **Wenn** ein Client ohne Sitzung einen beliebigen Weg der API ruft bzw. die fremde Seite den Browser mit `mi`/`mi-passwort-0815` anzumelden versucht
- **Dann** antwortet kanbanE mit 401 `anmeldung.erforderlich` außer für Anmelden, Abmelden (ohne Sitzung 204, nichts zu beenden), Instanz und API-Beschreibung, und der Anmeldeversuch der fremden Seite wird mit 403 `herkunft.unzulaessig` ohne Cookie abgewiesen

### US-6

**Abmelden geht schief**

- **Gegeben** ich bin als `mi` angemeldet und die Verbindung bricht ab, während ich mich abmelde
- **Wenn** ich auf „Abmelden“ klicke
- **Dann** steht nicht „Abgemeldet.“ da, sondern „Abmelden hat nicht geklappt. Deine Sitzung ist möglicherweise noch aktiv.“ mit „Erneut versuchen“, `mi` bleibt in der Kopfzeile, und erst wenn das Abmelden gelingt, sehe ich „Abgemeldet.“

## Funktionale Anforderungen

- `POST /api/sitzung` mit `{anmeldename, passwort}` meldet an: bei Erfolg 200, ein neues Sitzungs-Cookie und `{anmeldename}`; sonst 401 `{fehler: "anmeldung.fehlgeschlagen"}`, für unbekannten Namen und falsches Passwort gleich und ohne Cookie.
- Jede Anmeldung stellt eine neue Sitzung aus. Eine mitgesendete alte Sitzung desselben Browsers wird dabei beendet, Sitzungen auf anderen Geräten bleiben bestehen.
- `DELETE /api/sitzung` meldet ab: Die Sitzung des Cookies ist danach auf dem Server beendet, und die Antwort 204 lässt das Cookie ablaufen. Ohne oder mit ungültigem Cookie kommt ebenfalls 204.
- Jeder Weg unter `/api/` ohne Sitzung oder Key antwortet 401 `{fehler: "anmeldung.erforderlich"}`. Ausgenommen sind nur die als anonym gekennzeichneten Wege: Anmelden, Abmelden, Instanz, API-Beschreibung und bei offener Einrichtung die Einrichtung.
- Eine schreibende Anfrage ohne Key, deren Herkunft nicht die Instanz selbst ist, wird mit 403 `{fehler: "herkunft.unzulaessig"}` abgewiesen. Das gilt auch für Anmelden, Abmelden und die Einrichtung.
- Bei 401 `anmeldung.erforderlich` zeigt die Oberfläche die Anmeldeseite mit Anmeldename und Passwort. Nach dem Anmelden kehrt sie zur zuletzt geöffneten Adresse zurück. Das Abmelden verwirft den Zustand der Seite erst nach der Antwort 204; endet es mit 5xx, einer anderen Antwort oder einem Verbindungsabbruch, bleibt die Seite stehen und sagt, dass die Sitzung möglicherweise noch aktiv ist.
- Die Anmeldeseite zeigt den Hinweis, dass bei einem vergessenen Passwort der Superadmin ein neues setzt. Es gibt keinen Reset-Link.

## Nicht-funktionale Anforderungen

- Sicherheit: Bei unbekanntem Anmeldenamen prüft kanbanE gegen einen beim Start erzeugten Scheinhash. Je Versuch wird also genau ein Hash geprüft, und die Antwortzeit verrät den Fall nicht (ADR-0012).
- Sicherheit: Das Passwort steht nie in Protokoll, Antwort oder Fehler. Das Protokoll nennt nur „angemeldet“ oder „fehlgeschlagen“, nie den eingegebenen Namen zusammen mit dem Grund.
- Sicherheit: Antworten unter `/api/`, die eine Sitzung voraussetzen, tragen `Cache-Control: no-store`.
- Leistung: Eine Anmeldung kostet einen Hash, gemessen rund 166 ms (ADR-0010). Schranke: p95 unter 300 ms (Leitplanke 12, grob).
- Integrität: Neue Sitzung, Beenden der alten und Aufräumen abgelaufener Sitzungen laufen in einer Transaktion (Leitplanke 7). Der Hash wird vor der Transaktion geprüft.

## Akzeptanzkriterien

In Klammern steht die vorgeschlagene Testebene je Kriterium; die endgültige nennt der entwickler im Bericht. In allen Beispielen besteht der Benutzer `mi` mit dem Passwort `mi-passwort-0815` (16 Zeichen); bis I0019 legt ihn die Testsprache an. `xy` ist ein Anmeldename, den es nicht gibt.

### Anmelden

- [ ] Gegeben `mi` ist nicht angemeldet, wenn er sich im Browser mit `mi-passwort-0815` anmeldet, dann sieht er die Startseite mit seinem Anmeldenamen `mi`, und das bleibt auch nach dem Neuladen so. (Browser-E2E: Hot Path)
- [ ] Gegeben `mi` ist im Browser A mit Sitzung W1 und auf Gerät B mit Sitzung W2 angemeldet, wenn ein Client mit `{"anmeldename": "mi", "passwort": "mi-passwort-0815"}` anmeldet, dann ist die Antwort 200 mit dem Cookie `__Host-kanbanE-sitzung` (`Secure`, `HttpOnly`, `SameSite=Lax`, `Path=/`, ohne `Domain`), und `GET /api/wer` nennt mit diesem Cookie `mi` und trägt `Cache-Control: no-store`. Meldet er sich in A erneut an, erhält A einen neuen Wert W3 ungleich W1, `GET /api/wer` mit W1 antwortet 401, und mit W2 nennt er weiterhin `mi`. (Akzeptanztest über den API-Treiber)

### Fehlgeschlagen ohne Hinweis

- [ ] Gegeben `mi`, wenn ein Client mit `mi`/`mi-passwort-0816` und mit `xy`/`mi-passwort-0815` anmeldet, dann sind beide Antworten 401 `{"fehler": "anmeldung.fehlgeschlagen"}`, mit gleichem Rumpf und gleichen Köpfen außer `Date` und beide ohne `Set-Cookie`. Dabei prüft kanbanE in beiden Fällen genau einen Hash. (Akzeptanztest über den API-Treiber; „genau ein Hash“ als Integrationstest gegen `Anmeldung` mit zählender Naht)
- [ ] Gegeben die Anmeldeseite, wenn ein Mensch `mi` mit `mi-passwort-0816` bzw. `xy` mit `mi-passwort-0815` eingibt, dann erscheint jeweils dieselbe Meldung „Anmeldung fehlgeschlagen.“ ohne Hinweis, was falsch war, er ist nicht angemeldet, der Anmeldename bleibt stehen, und das Passwortfeld ist leer. (Browser-E2E: Fehlerpfad durch die Oberfläche)

### Abmelden

- [ ] Gegeben `mi` ist mit Sitzung W1 angemeldet, wenn er sich abmeldet, dann ist die Antwort 204 mit einem abgelaufenen `__Host-kanbanE-sitzung` (`Max-Age=0`), und `GET /api/wer` mit dem alten Wert W1 antwortet 401 `{"fehler": "anmeldung.erforderlich"}`. Abmelden ohne Cookie antwortet ebenfalls 204. (Akzeptanztest über den API-Treiber)
- [ ] Gegeben `mi` ist angemeldet, wenn `DELETE /api/sitzung` mit 5xx endet oder die Verbindung abbricht, dann zeigt die Seite nicht „Abgemeldet.“, sondern in `role="alert"` „Abmelden hat nicht geklappt. Deine Sitzung ist möglicherweise noch aktiv.“ mit dem Ausweg „Erneut versuchen“, `mi` steht weiter in der Kopfzeile, und der Eintrag „Abmelden“ ist wieder bedienbar; erst eine 204-Antwort verwirft den Zustand der Seite und zeigt „Abgemeldet.“ in `role="status"`. Probe: Playwright bricht die erste `DELETE /api/sitzung`-Anfrage ab (`route.abort`) bzw. beantwortet sie mit 503, dann `GET /api/wer` 200 und nach einem Neuladen ist die Sitzung noch da; der zweite Klick mit freigegebenem Weg ergibt 204, und `GET /api/wer` antwortet 401. (Browser-E2E: Fehlerpfad durch die Oberfläche)
- [ ] Gegeben `mi` hat die Adresse `#/boards/entwicklung` geöffnet, wenn er sich abmeldet und danach die Startseite, `#/boards/entwicklung` oder „Zurück“ im Browser öffnet, dann sieht er jedes Mal die Anmeldeseite und keine Daten. Meldet er sich dort an, kehrt er zu `#/boards/entwicklung` zurück. (Browser-E2E: Hot Path)

### Anmeldepflicht und Herkunft

- [ ] Gegeben eine eingerichtete Instanz ohne Sitzung, wenn ein Client jeden Endpunkt abtastet, den das Programm registriert, dann antwortet jeder mit 401 `{"fehler": "anmeldung.erforderlich"}`, außer `POST /api/sitzung`, `DELETE /api/sitzung`, `GET /api/instanz` und der API-Beschreibung. Nach abgeschlossener Einrichtung antwortet auch `POST /api/einrichtung/superadmin` ohne Sitzung mit 401. Bei offener Einrichtung bleibt es bei 409 `einrichtung.offen` (R00003). (Akzeptanztest über den API-Treiber; die Abtastung kommt aus der Endpunktliste des Programms, nicht aus einer festen Pfadliste)
- [ ] Gegeben `mi`, wenn sich ein Client mit `mi-passwort-0815` und `Origin: https://fremd.example` anmeldet, dann ist die Antwort 403 `{"fehler": "herkunft.unzulaessig"}` ohne `Set-Cookie`. Mit dem `Origin` der Instanz und ganz ohne `Origin` und `Sec-Fetch-Site` (Agent) ist sie 200. Ein Abmelden mit fremdem `Origin` ergibt 403, und die Sitzung bleibt bestehen. (Unit: Entscheidungstabelle der Herkunftsprüfung; Akzeptanztest über den API-Treiber für die genannten Fälle)

### Passwort bleibt geheim

- [ ] Gegeben `mi`, wenn `mi` mit dem Passwort `Kanbane-Marke-5517` vergeblich und danach mit `mi-passwort-0815` erfolgreich anmeldet, dann steht weder `Kanbane-Marke-5517` noch `mi-passwort-0815` in der Konsolen- und Protokollausgabe oder in einer Antwort, und keine Protokollzeile nennt den Anmeldenamen zusammen mit dem Grund des Fehlschlags. (Akzeptanztest, echtes Programm, mit Positivkontrolle: die Marke steht im gesendeten Anfragekörper)

## Betroffene Verzeichnisstruktur

Der Schnitt folgt ADR-0009 und R00003 (I0012, im Bau auf `karte/12`):

- Topic `Benutzer`: `Source/KanbanE.BL/Benutzer/`. Neue Einstiege sind `Anmeldung` und `Sitzung.Beenden`. Dazu kommen der Scheinhash und der Neu-Hash im Baustein `Passwort` und die Erweiterung des Repositorys (A00021).
- Host: `Source/KanbanE.Web/Anmeldung/` mit Herkunftsprüfung, Anmeldepflicht samt Kennzeichnung „anonym“ am Endpunkt und den Endpunkten `POST`/`DELETE /api/sitzung` (A00022). Die Oberfläche liegt in `Source/KanbanE.Web/wwwroot/`.
- Tests: `Source/KanbanE.BL.Tests/Benutzer/` (Scheinhash), `Source/KanbanE.Web.Tests/` bzw. der Testspiegel nach ADR-0009 (Entscheidungstabelle Herkunft), `Source/KanbanE.BL.IntegrationTests/Benutzer/` (Anmeldung, Sitzung tauschen und beenden, Neu-Hash) und `Source/KanbanE.AcceptanceTests/` (Testfälle „Anmelden und abmelden“).

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (B0070–B0079). Welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler.

1. **Jede Anfrage unter `/api/`**
   - 1.1 Einrichtungssperre (B0034, R00003): bei offener Einrichtung 409
   - 1.2 Herkunftsprüfung (B0075): schreibende Methode ohne Key, `Origin` fremd bzw. ohne `Origin` mit `Sec-Fetch-Site` `cross-site`/`same-site` → 403
   - 1.3 Sitzung auflösen (B0033); Anmeldepflicht (B0076): nicht anonym gekennzeichnet und kein Benutzer → 401 `anmeldung.erforderlich`; sonst `Cache-Control: no-store`
2. **`POST /api/sitzung`** (B0077 → B0073)
   - 2.1 nicht JSON → 415, Feld fehlt → 400
   - 2.2 Anmeldename lesen (B0071); genau ein Hash prüfen: der des Benutzers oder der Scheinhash (B0070), vor jeder Transaktion
   - 2.3 fehlgeschlagen → 401, Protokoll „fehlgeschlagen“
   - 2.4 Erfolg: wenn nötig Neu-Hash (B0074); neue Sitzung ausstellen (B0030); eine Transaktion: alte Sitzung des Cookies löschen, abgelaufene aufräumen, neue anlegen (B0071) → 200 + `Set-Cookie`
3. **`DELETE /api/sitzung`** (B0077 → B0072), als anonym gekennzeichnet (idempotent, ohne Daten): Cookie → SHA-256 → Zeile löschen → 204 + abgelaufenes Cookie
4. **Oberfläche** (B0078): jede 401 `anmeldung.erforderlich` → Adresse merken, Anmeldeseite; Erfolg → zurück zur Adresse; Abmelden → `DELETE` → erst bei 204 Zustand leeren → Anmeldeseite; sonst bleibt die Seite stehen, Streifen „Abmelden hat nicht geklappt.“ mit „Erneut versuchen“ (Frist je Anfrage 10 s, nur `GET /api/wer` entscheidet über das Formular — Notiz im Artboard)
5. **Akzeptanztest** (B0079): Testsprache „Anmelden und abmelden“, API-Treiber mit Cookie-Speicher und Herkunftsköpfen, Browser-Treiber, Protokoll der Testinstanz lesen

Artboard: `Dokumentation/Wireframes/D0003.dc.html` (Dialog D0003 Anmelden). Der gestalter zeichnet es vor dem Bau aus `Dokumentation/Auftrag/Wireframes/Anmelden.html`, Abschnitt „Anmelden“. Für diesen Slice gelten die Zustände leer, wird gesendet und fehlgeschlagen ohne Wartezeit, der Ort von „Abmelden“ auf den angemeldeten Seiten, der Zustand „Abmelden fehlgeschlagen“ und „abgemeldet“. Der Product Owner hat das Artboard in der Fassung b26c32b freigegeben (`AI-Team/po-entscheidungen.md`). Den Abschnitt „Neues Passwort festlegen“ baut I0017, die Wartezeit in der Meldung I0015 und „Stammzertifikat herunterladen“ I0018.

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** Middleware-Kette in `Program.cs` (`KanbanE.Web`): Einrichtungssperre → Herkunft → Sitzung auflösen → Anmeldepflicht → Rechte. Dazu die Endpunkte `POST`/`DELETE /api/sitzung`, die Kennzeichnung „anonym“ an `POST`/`DELETE /api/sitzung`, `GET /api/instanz`, der API-Beschreibung und, bei offener Einrichtung, der Einrichtung sowie `index.html` der Oberfläche.

- `Passwort` (Operation, erweitert): Scheinhash beim Start, Neu-Hash-Bedarf.
  - `Passworthash Scheinhash` (je Prozess), `bool BrauchtNeuHash(Passworthash hash)`
- `Anmeldekandidat` (DTO, immutable): Id, Anmeldename und `Passworthash` eines Benutzers.
- `Anmeldeergebnis` (DTO, immutable): angemeldet (Cookie-Wert, Anmeldename) oder fehlgeschlagen.
- `Benutzerrepository` (Operation, Ressourcenzugriff, erweitert): Kandidat lesen, Sitzung tauschen, Sitzung löschen, Hash ersetzen, wenn unverändert.
  - `Anmeldekandidat? LiesAnmeldekandidat(string anmeldename)`, `void TauscheSitzung(NeueSitzung neu, string? alterIdHash)`, `void LoescheSitzung(string idHash)`
- `Anmeldung` (Integration, Einstieg des Topics): ein Hash je Versuch, neue Sitzung.
  - `Anmeldeergebnis Anmelden(string anmeldename, string passwort, string? alterWert)`
- `Sitzung` (Integration, Einstieg, erweitert):
  - `void Beenden(string? wert)`
- `Herkunftspruefung` (Operation, pur, im Host): Entscheidung aus Methode, Anfrage-Ursprung, `Origin`, `Sec-Fetch-Site` und Key.
- Endpunkt-Kennzeichnung „anonym“ (Metadatum am Endpunkt) und Middleware `Anmeldepflicht` (dünner Adapter).

### Änderungen an bestehenden Klassen

- `Program.cs`: Herkunftsprüfung und Anmeldepflicht einhängen, zwei Endpunkte, Kennzeichnung der anonymen Wege.
- `GET /api/wer` (B0036): Das 401 kommt künftig aus der Anmeldepflicht und trägt `anmeldung.erforderlich`.
- `index.html` (I0001/I0012): Anmeldeseite, Rückkehr zur Adresse, Abmelden in der Kopfzeile.
- Testsprache und Treiber (B0039): Benutzer `mi` anlegen, Anmelden, Abmelden, Köpfe `Origin`/`Sec-Fetch-Site`.

## Tests

Die Tests folgen dem Skill `test-pyramide` und der Regel „Interactor je Interaction, E2E nur für den Hot Path“. Scheinhash und Herkunftsentscheidung sind pure Logik. „Genau ein Hash“, der Sitzungstausch und das Beenden laufen gegen `Anmeldung` und `Sitzung` auf einer echten Test-Datenbank. Antwortgleichheit, Abmelden, Anmeldepflicht und Herkunft laufen gegen das echte Programm über den API-Treiber. Der Browser kommt nur für den Hot Path (Anmelden, Abmelden mit Rückkehr) und die Fehlerpfade der Anmeldeseite und des Abmeldens zum Einsatz.

**Kandidaten für Unit Tests (pure Logik nach IOSP):**
- Scheinhash: Format, aktuelle Runden, frisches Salz.
- `Herkunftspruefung`: Tabelle aus Methode, `Origin`, `Sec-Fetch-Site` und Key.

**Integration:** Anmelden mit zählender Naht „Hash prüfen“, Sitzung tauschen (zweites Gerät bleibt), Beenden, Neu-Hash mit `WHERE PasswortHash = <alter Wert>`.
**E2E:** Der API-Treiber prüft Anmelden, gleiche Antwort, Abmelden, Abtastung der Endpunkte, Herkunft und Marke im Protokoll. Der Browser-Treiber prüft Anmelden mit Neuladen, den Fehlerpfad sowie Abmelden mit Rückkehr und „Zurück“ sowie den Abmeldefehler. Eine Zeitprobe (Verhältnis der Antwortzeiten unter 2) ist nur eine Rauchprobe und kein Gate.

## Abhängigkeiten

- Abhängig von: R00003 Superadmin-Passwort festlegen (I0012, im Bau auf `karte/12`) mit Tabellen `dbo.Benutzer`/`dbo.Sitzung`, Passwort, Sitzungswert, `Sitzung.Aufloesen` und `GET /api/wer`; R00002 Nur HTTPS (I0003) für das `__Host-`-Cookie; ADR-0010, ADR-0012, A00021, A00022, X00003.
- Blockiert: I0015 Fehlversuche bremsen, I0016 Eigenes Passwort ändern, I0018 Stammzertifikat von der Anmeldeseite laden, I0019 Benutzer anlegen, I0022, I0023, I0024, I0026, I0028 API-Key anlegen, I0049 Board anlegen, I0133, I0163 (alle `Braucht` I0014).

## Offene Fragen

- Keine blockierenden. Vorläufig gilt die Empfehlung (planer, Karte #14):
  - Der Anmeldename wird ohne Unterscheidung von Groß- und Kleinschreibung verglichen (Kollation der Datenbank); die Form legt I0019 fest. Dazu gibt es kein Kriterium.
  - „Abmelden“ steht in der Kopfzeile jeder angemeldeten Seite neben dem Anmeldenamen; das Wireframe zeigt es nur bei I0017.
  - Die Testsprache legt `mi` bis I0019 direkt in der Test-Datenbank an; von Hand lässt sich alles mit `superadmin` prüfen.
  - Ein leerer Anmeldename oder ein leeres Passwort gilt als fehlgeschlagen (401, ein Hash) und nicht als 400. Nur ein fehlendes Feld ergibt 400.

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Der Auftrag verlangt, dass Benutzer sich in der Oberfläche an- und abmelden. Bis hier gibt es nur die eine Sitzung, die die Einrichtung ausstellt. Kann sich `mi` mit Name und Passwort eine neue Sitzung holen, kommt er in jedem Browser an seine Arbeit. Weil jede Anmeldung genau einen Hash prüft, bei unbekanntem Namen den Scheinhash, verrät weder die Meldung noch die Antwortzeit, ob es einen Namen gibt. Damit bleibt I0015 die einzige Stelle, an der Versuche gebremst werden. Die Anmeldepflicht als Vorgabe ist der eigentliche Hebel für „jede Seite führt zur Anmeldung zurück“. Die Oberfläche besteht aus einer Datei, und nur die API kann „nicht angemeldet“ sicher sagen: Antwortet jeder Weg ohne Sitzung mit 401 und zeigt die Oberfläche dann die Anmeldeseite, gilt das auch für jeden Weg, den spätere Karten anlegen. Abmelden löscht die Sitzung auf dem Server, darum öffnet auch ein kopiertes Cookie nichts mehr.

## Missing-Docs

- Wie die Liste aller registrierten Endpunkte samt Metadaten (Minimal-API, `EndpointDataSource`) unter .NET 10 im Akzeptanztest zugänglich ist, ohne eine zweite Pfadliste zu pflegen.
- Ob Chromium headless `Sec-Fetch-Site` und `Origin` bei `fetch` mit `DELETE` aus derselben Herkunft so setzt, wie ADR-0012 annimmt; das ist im Projekt noch nicht erprobt.

## Notizen

**Verworfene Alternativen** (Optionen aus ADR-0012, dort bewertet):
- Feste Mindestdauer statt Scheinhash: verworfen, weil sie auf einem langsamen Rechner zu kurz schläft, auf einem schnellen unnötig lang und die Streuung messbar bleibt.
- Weiterleitung durch den Server (302 auf `/anmelden`): verworfen, weil Adressen nach `#` den Server nie erreichen und eine zweite Wahrheit neben der API entstünde.
- Anmeldepflicht je Endpunkt: verworfen, weil jeder neue Endpunkt sie vergessen kann.
- Bestehende Sitzung des Browsers weiterverwenden: verworfen wegen Session Fixation; dem steht kein Vorteil gegenüber.

**Außerhalb dieses Slices:** Fehlversuche bremsen samt Wartezeit-Meldung (I0015), Passwort ändern (I0016), vergebenes Passwort ersetzen (I0017), Stammzertifikat auf der Anmeldeseite (I0018), Keys in der Anmeldepflicht und in `GET /api/wer` (I0028), Schließen offener Ereignisströme beim Abmelden (I0070), „alle Sitzungen beenden“ (nicht verlangt).

**Umfang:** I0014: 10 Bubbles — 5 Standardmuster (2h), 5 unklar (2–4h): 20–30h, ungemessen (0 von 10 Werten belegt, Richtwerte).
