---
id: R00101
status: Neu
datum: 2026-12-08
---

# R00101: API-Key widerrufen — eigener Key, sofort wirksam, über die API und auf der Seite „Eigene API-Keys“

## Beschreibung

Ein angemeldeter Benutzer widerruft einen seiner API-Keys, etwa „factory“, weil die Automatisierung abgeschaltet wird oder der Schlüssel in falsche Hände geraten sein könnte. Ab dem Widerruf bekommt jeder neue Aufruf mit diesem Key 401; seine anderen Keys („sensor“) arbeiten unverändert weiter. Der Widerruf ist endgültig. Die Zeile bleibt in der Liste mit „widerrufen am …“, und der Name ist danach für einen neuen Key frei. Widerrufen kann nur der Eigentümer mit Sitzung. Ein Key widerruft nie, auch nicht sich selbst, und eine fremde Key-Kennung ist von einer unbekannten nicht zu unterscheiden. Agenten widerrufen über `DELETE /api/wer/keys/{id}`, Menschen auf der Seite „Eigene API-Keys“ mit einem Bestätigungsdialog.

Nicht Teil: Widerruf fremder Keys durch den Superadmin (Notweg, eigene Anforderung nach I0029), Wiederherstellen, Aufräumen oder Begrenzen widerrufener Zeilen in der Liste, Beenden eines offenen Ereignisstroms (der Strom nimmt heute keine Keys an; I0031/I0070), „zuletzt benutzt“ (I0030).

Zahlt ein auf: [Vision](R00000-vision.md) — Menschen und Agenten arbeiten an denselben Boards, Agenten handeln über einen Key ihres Benutzers (Zielbild 1); Leitplanke 6 (Mensch und Agent gleichberechtigt, ein Agent nie mit mehr als seinem Benutzer: API zuerst, ein Key pflegt keine Keys), 7 (jede schreibende Aktion eine Transaktion) und 11 (Protokoll ohne Schlüssel und Inhalte). Kein Widerspruch zur Vision.

### Domänenbezug
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md) („ein Widerruf macht ihn sofort ungültig“)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md), [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md), [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md), [Protokoll](../Dokumentation/Domaenenwissen/D00023-protokoll.md), [Protokollzeile](../Dokumentation/Domaenenwissen/D00024-protokollzeile.md)

„widerrufen“ steht nur als Satz im Eintrag API-Key (siehe Missing-Docs).

## User Stories

„Eingerichtete Instanz“ heißt wie in R00034: Superadmin `sa` und Ablageordner festgelegt (zentrale Testhilfe B0350); `mi` und `jb` sind Benutzer ohne Superadmin-Recht (über `POST /api/benutzer` angelegt). `mi` legt ihre Keys „factory“ und „sensor“ über `POST /api/wer/keys` an (R00034); `jb` hat den Key „agent“.

### US-1
**Einen Key über die API widerrufen**

Als `mi`, deren Factory abgeschaltet wird, möchte ich den Key „factory“ mit meiner Sitzung widerrufen, damit niemand mehr mit diesem Schlüssel als ich handelt, während mein Sensor mit „sensor“ weiterläuft.

**Szenario: Widerruf wirkt sofort und nur auf diesen Key**
- **Gegeben** die eingerichtete Instanz, `mi` mit Sitzung und den Keys „factory“ und „sensor“, beide an `GET /api/wer` mit 200 `mi`
- **Wenn** `mi` „factory“ widerruft
- **Dann** antwortet kanbanE 204, der nächste Aufruf mit „factory“ bekommt 401
- **Und** „sensor“ an `GET /api/wer` antwortet weiter 200 `mi`, und die Liste von `mi` nennt „factory“ mit Zeitpunkt des Widerrufs

**Szenario: Name wieder frei**
- **Gegeben** „factory“ von `mi` ist widerrufen
- **Wenn** `mi` einen neuen Key „factory“ anlegt
- **Dann** gelingt es (201), und die Liste nennt zwei „factory“ mit verschiedener Kennung, eine davon widerrufen

### US-2
**Kein Fremder und kein Key widerruft**

Als `mi` möchte ich, dass weder ein gestohlener Key noch ein anderer Benutzer meine Keys widerrufen oder ihre Existenz erfahren kann, damit mich niemand aussperrt und niemand meine Keys ausspäht.

**Szenario: Key an der Pflege**
- **Gegeben** `mi` mit „factory“ und „sensor“
- **Wenn** jemand mit dem Key „factory“ „sensor“ oder „factory“ selbst widerrufen will
- **Dann** weist kanbanE ab (Sitzung erforderlich), und beide Keys arbeiten weiter

**Szenario: Fremde Kennung**
- **Gegeben** `jb` mit Sitzung und die Kennung von „factory“ (`mi`)
- **Wenn** `jb` sie widerrufen will
- **Dann** antwortet kanbanE genau so wie auf eine nie vergebene Kennung, und „factory“ arbeitet weiter

### US-3
**Auf der Seite „Eigene API-Keys“ widerrufen**

Als `mi` möchte ich einen Key auf der Seite „Eigene API-Keys“ widerrufen und vorher sehen, was das bewirkt, damit ich nicht versehentlich eine laufende Automatisierung abschalte.

**Szenario: Bestätigen**
- **Gegeben** die Seite „Eigene API-Keys“ mit „factory“ und „sensor“
- **Wenn** `mi` bei „factory“ „Widerrufen“ wählt
- **Dann** fragt ein Dialog mit dem Namen „factory“ und dem Satz, dass Aufrufe mit diesem Key sofort abgewiesen werden und sich das nicht rückgängig machen lässt; der Fokus liegt auf „Abbrechen“
- **Und** nach dem Bestätigen steht „factory“ gedämpft mit „widerrufen am …“ ohne Knopf unter „sensor“

**Szenario: Abbrechen**
- **Gegeben** der Dialog zu „factory“
- **Wenn** `mi` Esc drückt
- **Dann** geht keine Anfrage an den Server, und „factory“ bleibt aktiv

**Szenario: Der Server bestätigt nicht**
- **Gegeben** der Dialog zu „factory“ und eine abgebrochene Netzverbindung
- **Wenn** `mi` bestätigt
- **Dann** steht eine Meldung in Worten, dass der Widerruf nicht bestätigt ist, und die Liste wird neu geladen

## Funktionale Anforderungen

- Weg `DELETE /api/wer/keys/{id}` (ADR-0062 Frage 2 A), `{id}` ist die `KeyId` (GUID) aus `GET /api/wer/keys`; Antwort 204 ohne Körper, `Cache-Control: no-store`. Ein Körper am `DELETE` wird nie gelesen.
- Reihenfolge der Antworten (Herkunftsprüfung davor wie an jedem schreibenden Weg, 403 `herkunft.unzulaessig`): ohne Ausweis 401 `anmeldung.erforderlich` → jeder Key, auch der betroffene, 403 `anmeldung.sitzung-erforderlich` → Benutzer unter Passwortpflicht 403 `passwort.wechsel-erforderlich` → jede Kennung, die kein Key des Aufrufers ist (fremd, nie vergeben, keine GUID), 404 `key.unbekannt`, byte-gleich → 204. Datenbank nicht erreichbar → 500 `server.fehler` wie an jedem Weg (Bestand `Fehlerprotokoll`; ADR-0062 nennt 503, der Bestand antwortet 500).
- Nur der Eigentümer mit Sitzung; auch der Superadmin bekommt für fremde Keys 404 (Frage 1).
- Idempotent: ein eigener, schon widerrufener Key antwortet erneut 204, `widerrufenAm` bleibt der erste Zeitpunkt; gleiches gilt bei gleichzeitigem Widerruf und bei Widerruf gleichzeitig mit dem Löschen des Benutzers.
- Wirkung: ab dem Commit des Widerrufs löst keine neue Anfrage den Key auf (kein Zwischenspeicher, ADR-0062 Frage 4). Nach außen 401 wie bei jedem ungültigen Key; im Protokoll Grund `key.widerrufen` (statt bisher `key.unbekannt`).
- Protokollzeile `key.widerrufen` mit `keyId`, nie mit Name, Schlüssel oder Hash.
- Endgültig, kein Wiederherstellen (Frage 2). Die Zeile bleibt; `GET /api/wer/keys` nennt sie mit `widerrufenAm`, aktive zuerst; widerrufene Keys unbegrenzt (Frage 3).
- Der Name wird mit dem Widerruf frei; die Obergrenze von 20 zählt nur aktive Keys (Bestand R00034).
- Maske (F0043): Knopf „Widerrufen“ je aktiver Zeile mit dem Namen im Zugänglichkeitsnamen; Bestätigungsdialog mit dem Namen als Text, Folgesatz, Knöpfen „Abbrechen“ (Fokus) und „Widerrufen“, Sendesperre; widerrufene Zeilen gedämpft mit „widerrufen am …“, ohne Knopf, aktive zuerst; Fehlerantworten als Meldung in Worten. Wortlaute nach dem freigegebenen Artboard D0005, bis dahin die Sätze dieser Anforderung.

## Nicht-funktionale Anforderungen

- Sicherheit: neuer Schreibweg an einer Zugriffsgrenze; `Dokumentation/Sicherheit/Angriffsmatrix-I0029.md` (security-reviewer) liegt vor und deckt die Zeilen aus `.factory/laeufe/29-architekt-1.md` (Key an `DELETE`, Cookie und Key zugleich, fremd/unbekannt byte-gleich, Superadmin, CSRF, ohne Ausweis, Passwortpflicht, Körper, Wettläufe, Sofortwirkung, Marke, Name wieder frei, Datenbank weg — Bestand 500 `server.fehler`, nicht 503).
- Datenmodell: Verweis auf den Key nur per `KeyId`, nie per Name (zwei Zeilen „factory“ sind möglich); keine Migration.
- Arbeit begrenzt: genau eine Datenbankabfrage je Auflösung eines Keys, auch nach dem Widerruf (Zähler, nicht Wanduhr); der Widerruf selbst ein Statement, im Sonderfall „schon widerrufen oder nicht eigen“ genau eine zweite Abfrage.
- Protokoll: nie Name, Schlüssel oder Hash (Leitplanke 11).
- Darstellung: per Tastatur vollständig bedienbar, Fokus nach jeder Handlung auf einem sichtbaren Element, nie auf `body`; hell, dunkel, 360 px ohne waagerechtes Scrollen, Text 4,5:1; Zustand „widerrufen“ nicht nur über Farbe; Name nur als Text (`textContent`).

## Akzeptanzkriterien

In Klammern die vorgeschlagene Testebene; die endgültige nennt der entwickler im Bericht. Interactor-Kriterien als Integrationstest, Weg-Eigenes (Statuscodes, Körper, Freigabe) als Akzeptanztest über den API-Treiber, Browser nur für Browser-Eigenes (Tastatur, Fokus, Ansage, Sendesperre, Fremdtext) — der Widerruf ist kein Hot Path. Alle Kriterien sind heute rot: auf `karte/29` (8d6a549a) kennt `Source/KanbanE.Web/Benutzer/Keyendpunkt.cs` nur `MapPost` und `MapGet` (kein `DELETE`), `Schluesselaufloesung` kennt nur den Grund `key.unbekannt`, und `wwwroot/api-keys.js` enthält kein „widerruf“.

### Über die API (F0042)

- [ ] **K1** Gegeben `mi` mit Sitzung und den Keys „factory“ und „sensor“, beide an `GET /api/wer` mit 200 `mi`, wenn `mi` „factory“ widerruft, dann antwortet kanbanE 204 mit `Cache-Control: no-store`, der nächste Aufruf mit „factory“ an `GET /api/wer` im selben Prozess antwortet 401 byte-gleich zur Abweisung ohne Ausweis, „sensor“ antwortet weiter 200 `mi`, `GET /api/wer/keys` nennt „factory“ mit `widerrufenAm` hinter „sensor“, und im Protokoll stehen `key.widerrufen` mit der `keyId` von „factory“ und für den abgewiesenen Aufruf der Grund `key.widerrufen` — beides ohne den Namen „Marke-Widerruf“ (Name eines zweiten widerrufenen Keys), ohne Schlüssel und ohne Hash, mit Positivkontrolle (ein gezielt geschriebenes Markenwort wird gefunden). (Akzeptanz, API-Treiber)
- [ ] **K2** Gegeben „factory“ und „sensor“ von `mi` in einem Prozess, wenn „factory“ 1-, 10- und 30-mal hintereinander aufgelöst, dann widerrufen und erneut aufgelöst wird, dann löst jede Auflösung genau eine Datenbankabfrage aus (1, 10, 30 und nach dem Widerruf 1), und schon die erste Auflösung nach dem Widerruf ergibt „kein Benutzer“ mit Grund `key.widerrufen`; ein nie vergebener Wert gültiger Form ergibt `key.unbekannt`. Ein Mutant mit Zwischenspeicher macht die Probe rot. (Integration)
- [ ] **K3** Gegeben `mi` mit „factory“ und „sensor“, wenn mit dem Key „factory“ (ohne Cookie) `DELETE` auf „sensor“ und auf „factory“ selbst gesendet wird, dann antwortet kanbanE je 403 `anmeldung.sitzung-erforderlich`, und danach antworten beide Keys an `GET /api/wer` weiter 200 `mi`. Positivkontrolle: derselbe `DELETE` mit der Sitzung von `mi` gelingt. (Akzeptanz)
- [ ] **K4** Gegeben `mi` mit „factory“ und `jb` mit „agent“, wenn `jb` mit Sitzung `DELETE` auf die Kennung von „factory“, auf eine nie vergebene GUID und auf `abc` sendet und `sa` mit Sitzung `DELETE` auf „factory“ sendet, dann antwortet kanbanE jedes Mal 404 `key.unbekannt`, die drei Antworten an `jb` sind byte-gleich (Status, Kopfzeilen außer `Date` und Anfrage-Kennung, Körper), und „factory“ antwortet danach weiter 200 `mi`. (Akzeptanz)
- [ ] **K5** Gegeben „factory“ von `mi` und die Uhr auf 10:00, wenn `mi` „factory“ widerruft, die Uhr auf 10:05 steht und `mi` erneut widerruft, dann antworten beide mit 204 (Interactor: `Widerrufen`), `widerrufenAm` bleibt 10:00, und es gibt genau eine Protokollzeile `key.widerrufen`; zwei gleichzeitige Widerrufe (Haken zwischen Statement und zweiter Abfrage) ergeben beide `Widerrufen` und einen Zeitpunkt; ein Widerruf gleichzeitig mit dem Löschen von `mi` (Haken) lässt den ersten Zeitpunkt stehen. (Integration, gestellte Uhr)
- [ ] **K6** Gegeben `mi` mit „factory“, wenn `DELETE` auf „factory“ ohne Ausweis, mit Sitzung von einem fremden Origin, mit Sitzung unter Passwortpflicht (über die Testumgebung gesetzt), mit Sitzung und einem Körper von 1 MiB mit `Content-Length` sowie als `chunked` und mit Sitzung bei nicht erreichbarer Datenbank gesendet wird, dann antwortet kanbanE 401 `anmeldung.erforderlich`, 403 `herkunft.unzulaessig`, 403 `passwort.wechsel-erforderlich`, 204 wie ohne Körper (der Körper wird nie gelesen; am Mutanten „Körper lesen“ rot) und 500 `server.fehler` ohne Protokollzeile `key.widerrufen`; die Protokollzeile `api.endpunkt` beim Start nennt den Weg mit `zugangsgrenze` `sitzung` (die Abtastung aus R00034 fährt ihn mit Key und erwartet 403), die API-Beschreibung nennt ihn mit 204, 403 und 404. (Akzeptanz)
- [ ] **K7** Gegeben `mi` mit 20 aktiven Keys, darunter „factory“, und ein 21. Anlegen antwortet 409 `key.zu-viele`, wenn `mi` „factory“ widerruft und danach einen neuen Key „factory“ und dann einen weiteren Key „extra“ anlegt, dann gelingt „factory“ mit 201 (20 − 1 widerrufen = 19 aktive, + 1 = 20), „extra“ antwortet 409 `key.zu-viele` (wäre der 21. aktive), und `GET /api/wer/keys` nennt 21 Einträge, davon zwei „factory“ mit verschiedener `id`, einer mit `widerrufenAm`. (Akzeptanz)

### Auf der Seite „Eigene API-Keys“ (F0043)

- [ ] **K8** Gegeben `mi` auf der Seite „Eigene API-Keys“ mit „sensor“ und „factory“ und ein Server, der 2 s braucht, wenn `mi` per Tastatur bei „factory“ „Widerrufen“ wählt, zuerst Esc drückt, dann erneut wählt und mit Doppelklick bzw. zweimal Enter bestätigt, dann trägt der Knopf den Namen „factory“ im Zugänglichkeitsnamen, der Dialog zeigt „factory“ als Text und den Folgesatz mit dem Fokus auf „Abbrechen“, nach Esc ging kein `DELETE` und der Fokus steht wieder auf dem Knopf, nach dem Bestätigen geht genau ein `DELETE`, danach steht „factory“ gedämpft mit „widerrufen am …“ ohne Knopf unter „sensor“, der Fokus steht auf einem sichtbaren Element und die Ansage nennt „factory widerrufen“; ein Key namens `<b>x</b>` steht als Text in Liste und Dialog; hell, dunkel, 360 px ohne waagerechtes Scrollen. Danach antwortet der widerrufene Key an `GET /api/wer` 401. (Browser)
- [ ] **K9** Gegeben der Dialog zu „factory“, wenn der Server auf den Widerruf mit 404 `key.unbekannt`, 401, 403 `anmeldung.sitzung-erforderlich`, 403 `passwort.wechsel-erforderlich`, 500 oder 503 antwortet oder die Verbindung abbricht (Abtastung aller Antworten des Weges), dann steht je eine Meldung in Worten ohne Statuscode, bei 404, 5xx und Netzabbruch wird die Liste neu geladen („nicht bestätigt, Liste neu laden“), bei 401 führt die Seite zur Anmeldung, der Fokus liegt nie auf `body`, und eine Liste nur mit widerrufenen Keys zeigt diese Zeilen ohne Knopf und lässt das Anlegen zu. Der Statuscode wird am Antwortobjekt geprüft, nicht im Seitentext (R00079). (Browser)

## Betroffene Verzeichnisstruktur

Schnitt nach ADR-0062, A00091, X00003:

- Topic `Benutzer/Keys`: `Source/KanbanE.BL/Benutzer/Keys/ApiKeyRepository.cs` (`WiderrufeEinenAsync`, Auflösung ohne Filter auf `WiderrufenAm`), `Schluesselaufloesung.cs` (Grund `key.widerrufen`), neuer Interactor `ApiKeyWiderrufen.cs` (Name entscheidet der Bau).
- Host: `Source/KanbanE.Web/Benutzer/Keyendpunkt.cs` (`MapDelete`).
- Oberfläche: `Source/KanbanE.Web/wwwroot/api-keys.js` (+ `.css`).
- Tests: `Source/KanbanE.BL.IntegrationTests/Benutzer/Keys/`, `Source/KanbanE.AcceptanceTests/Testfaelle/Keys/` (neue Testfälle Widerruf, `EigeneApiKeysImBrowserTests.cs`), `Testsprache/Keys/EigeneKeys.cs`.
- Wireframe: [D0005](../Dokumentation/Wireframes/D0005.dc.html), Abschnitt „Widerruf“ — fehlt noch (gestalter, Freigabe product-owner), vor dem Bau von F0043.
- Sicherheit: [Angriffsmatrix-I0029](../Dokumentation/Sicherheit/Angriffsmatrix-I0029.md) (security-reviewer, 47842bfb); ihre Zeilen gelten neben diesen Kriterien.

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (F0042: B0989–B0993, F0043: B0994–B0997); welche Bubbles es beim Bauen werden, entscheidet der entwickler. F0042 ist ohne Artboard baubar.

1. **Über die API** (F0042)
   - 1.1 Einen eigenen Key widerrufen im Speicher (B0989); Auflösung mit Grund `key.widerrufen` (B0991) — parallel baubar
   - 1.2 Interactor (B0990)
   - 1.3 Weg `DELETE` (B0992)
   - 1.4 Testfälle K1, K3, K4, K6, K7 (B0993)
2. **Maske** (F0043, nach dem freigegebenen Artboard; B0995–B0997 nach F0042)
   - 2.1 Liste mit widerrufenen Keys (B0994, braucht nur das Artboard)
   - 2.2 Bestätigungsdialog und Senden (B0995); Fehlerpfade (B0996)
   - 2.3 Testfälle K8, K9 (B0997)

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** der neue Weg `DELETE /api/wer/keys/{id}`; `Anmeldepflicht` (unverändert: der Weg trägt weder `.AuchMitKey()` noch `.AuchBeiPasswortpflicht()`); die Auflösung in `Schluesselaufloesung`.

- `ApiKeyWiderrufen` (Integration) — `AusfuehrenAsync(AngemeldeterBenutzer, string kennung, ct)` → `Widerrufen` | `Unbekannt`.
- `ApiKeyRepository.WiderrufeEinenAsync(benutzerId, keyId, zeit, ct)` (Operation) → `Widerrufen` | `SchonWiderrufen` | `Unbekannt`.

### Änderungen an bestehenden Klassen

- `ApiKeyRepository.FindeAktivenBenutzerAsync`: liest die Zeile ohne Filter auf `WiderrufenAm`, liefert den Zustand mit.
- `Schluesselaufloesung`: Grund `key.widerrufen` neben `key.form` und `key.unbekannt`.
- `Keyendpunkt`: `MapDelete` mit Beschreibung „Widerruft einen eigenen API-Key; die Zeile bleibt in der Liste“, Kennung per `Guid.TryParse` im Weg (keine Routen-Einschränkung, sonst 404 ohne JSON-Körper).
- `api-keys.js`: Zustand je Zeile, Knopf, Dialog, Fehlerpfade.

## Tests

Nach Skill `test-pyramide`: Integration gegen SQL Server für den Speicher (Eigentum im Statement, schon widerrufen, Wettläufe mit Haken, Name wieder frei), den Interactor (Protokollzeile, Kennung ohne GUID ohne Abfrage) und die Auflösung (Grund, Zähler der Abfragen mit Positivkontrolle); Akzeptanz über den API-Treiber für K1, K3, K4, K6, K7; Browser mit verzögertem Fake und gegen das echte Programm für K8 und K9.

## Abhängigkeiten

- Abhängig von: R00034 (I0028 API-Key anlegen, grün), R00039 (I0017 Passwortpflicht), R00037 (I0021 Benutzer löschen, `WiderrufeAlle`) — grün.
- Blockiert: Notweg „Keys des Superadmin widerrufen“ (eigene Anforderung nach I0029); I0031/I0070 übernehmen die Probe „Widerruf beendet den offenen Strom“, sobald der Strom Keys annimmt.

## Offene Fragen

Bis zur Antwort gilt jeweils die Empfehlung (WBS „Offene Fragen“, ADR-0062).

- **product-owner** (1): Widerruft der Superadmin fremde Keys einzeln? Empfehlung: nein in dieser Karte.
- **product-owner** (2): Ist ein Widerruf endgültig? Empfehlung: ja.
- **product-owner** (3): Bleiben widerrufene Keys unbegrenzt in der Liste? Empfehlung: ja, bis sie stören.
- **product-owner** (4): Ist der Widerruf unter Passwortpflicht gesperrt? Empfehlung: ja (ADR-0045).
- **product-owner** (5): Bestätigungsdialog statt „Namen tippen“ oder sofortigem Widerruf? Empfehlung: Dialog.
- **product-owner** (mit dem Artboard): Wortlaute von Dialog, Ansage und Meldungen.
- **security-reviewer** (Matrix C9): Datenbank nicht erreichbar — die Matrix erwartet 503 „wie Nachbarwege“, der Bestand (`Fehlerprotokoll`) antwortet an jedem Weg 500 `server.fehler`. Empfehlung: 500 wie Bestand (K6), „nie 204“ bleibt die Zusage; Cookie und Key zugleich regelt Matrix A5 (403).

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute kann `mi` einen Key nur loswerden, indem der Superadmin sie löscht oder ihr die Anmeldung entzieht — beides trifft alle Keys und den Menschen. Wenn `mi` „factory“ mit ihrer Sitzung widerruft, dann setzt ein einziges Statement `WiderrufenAm` an genau dieser eigenen Zeile, und weil die Auflösung ohne Zwischenspeicher bei jeder Anfrage die Zeile liest, scheitert schon der nächste Aufruf mit „factory“, während „sensor“ unberührt bleibt. Weil nur die Sitzung widerrufen darf und fremde wie unbekannte Kennungen dieselbe Antwort bekommen, kann ein gestohlener Key weder Keys aussperren noch fremde ausspähen; der Dialog fängt den Fehlklick ab, dessen Folge ohnehin nur ein neuer Key ist.

## Missing-Docs

- Glossar: „widerrufen“ als eigener Eintrag (heute nur ein Satz in D00019); Vorschlag an den fachspezialist.

## Notizen

**Verworfene Alternativen** (ADR-0062): Zeile löschen (keine Spur, widerspricht Auftrag und Vorlage), Verlaufsereignis mit `WiderrufenVon` (konstante Spalte, falsches Topic); `POST …/widerruf` und `PATCH` (mehr Fläche ohne Gewinn); Lesen-prüfen-schreiben und 403 für fremd (Lücke, Orakel); Zwischenspeicher mit Invalidierung oder Lebensdauer (Fenster, in dem der Key noch gilt); „Rückgängig“ (unmöglich) und Namen tippen (Aufwand ohne Gegenwert).

**Schnitt:** zwei Slices nach Schnittstellen wie R00100 und R00034 — F0042 liefert den ganzen Wert für Agenten und ist ohne Artboard baubar; F0043 braucht F0042 und das Artboard. Ein Schnitt nach Regeln (erst ohne Eigentumsprüfung) wurde verworfen: ein Widerruf ohne Eigentum wäre ein offenes Tor.

**Gegenbeispiele (Drei Amigos, ohne Dialog nach Empfehlung):** Key gegen sich selbst aufgenommen (K3); Superadmin mit Sitzung auf fremden Key aufgenommen (K4); keine GUID als dritte Variante des byte-gleichen 404 aufgenommen (K4); zweiter Widerruf und Wettläufe aufgenommen (K5); Grenze 20 mit Rechenbeispiel aufgenommen (K7); Liste nur mit widerrufenen Keys aufgenommen (K9); Anfrage, deren Auflösung vor dem Commit abgeschlossen war, läuft zu Ende (ADR-0062, akzeptierte Schwäche) — kein Kriterium; offener Ereignisstrom mit Key — heute nicht herstellbar (Strom nimmt keine Keys an), gehört I0031/I0070.
