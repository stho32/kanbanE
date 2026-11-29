---
id: R00008
status: Neu
datum: 2026-11-28
---

# R00008: Eigenes Passwort ändern

## Beschreibung

Ein angemeldeter Benutzer ändert sein Passwort selbst. Dazu nennt er das bisherige und ein neues. Danach gilt bei jeder Anmeldung nur noch das neue Passwort. Seine Sitzungen auf anderen Geräten enden, die Sitzung, in der er ändert, bleibt bestehen. Stimmt das bisherige Passwort nicht, bleibt das alte gültig, er bleibt angemeldet, und seine Eingaben stehen noch da.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 2 (Benutzer melden sich an), Leitplanken 6 (ein Key darf nie mehr als sein Benutzer), 7 (jede schreibende Aktion eine Transaktion), 11 (nie Passwörter im Protokoll) und 15 (nur HTTPS); Nicht-Ziel „keine E-Mails“ (kein Passwort-Reset per Link). Auftrag: „Benutzer ändern ihr Passwort selbst in der Oberfläche; dazu nennen sie das bisherige.“

### Domänenbezug
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [Anmeldename](../Dokumentation/Domaenenwissen/D00014-anmeldename.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)

## User Stories

Als Mitarbeiterin `mi`, die ihr Passwort an einem fremden Rechner eingegeben hat,
möchte ich mein Passwort selbst durch ein neues ersetzen, indem ich das bisherige nenne,
damit niemand mit dem alten Passwort oder einer dort zurückgelassenen Sitzung an meine Boards kommt.

### US-1

**Passwort ändern**

- **Gegeben** ich bin als `mi` mit dem Passwort `mi-passwort-0815` im Browser angemeldet
- **Wenn** ich im Kontomenü „Passwort ändern“ wähle, `mi-passwort-0815` als bisheriges und zweimal `mi-neues-passwort-2026` als neues Passwort eingebe und ändere
- **Dann** sagt die Seite, dass mein Passwort geändert ist und andere Geräte abgemeldet wurden, ich bleibe angemeldet, und nach dem Abmelden komme ich nur noch mit `mi-neues-passwort-2026` hinein, mit `mi-passwort-0815` erscheint „Anmeldung fehlgeschlagen.“

### US-2

**Andere Geräte sind abgemeldet**

- **Gegeben** ich bin als `mi` im Büro und zu Hause angemeldet, und `jb` ist ebenfalls angemeldet
- **Wenn** ich im Büro mein Passwort ändere
- **Dann** bin ich im Büro weiter angemeldet, zu Hause führt die nächste Seite zur Anmeldung, und `jb` arbeitet ungestört weiter

### US-3

**Bisheriges Passwort vertippt**

- **Gegeben** ich bin als `mi` angemeldet und habe „Passwort ändern“ geöffnet
- **Wenn** ich als bisheriges Passwort `mi-passwort-0816` und zweimal `mi-neues-passwort-2026` eingebe und ändere
- **Dann** steht eine Meldung am bisherigen Passwort, alle drei Eingaben stehen noch da, ich bin weiter angemeldet und sehe keine Anmeldeseite, mein Passwort bleibt `mi-passwort-0815`, und nachdem ich das bisherige korrigiert habe, gelingt die Änderung

### US-4

**Neues Passwort passt nicht**

- **Gegeben** ich bin als `mi` angemeldet und habe „Passwort ändern“ geöffnet
- **Wenn** ich als neues Passwort `kurz-pw-011` (11 Zeichen) eingebe, bzw. die Wiederholung vom neuen abweicht
- **Dann** nennt die Seite den Grund (mindestens 12 Zeichen bzw. die Wiederholung stimmt nicht), meine Eingaben bleiben stehen, und mein Passwort bleibt `mi-passwort-0815`

### US-5

**Änderung geht schief**

- **Gegeben** ich bin als `mi` angemeldet und die Verbindung bricht ab, während ich ändere
- **Wenn** ich auf „Passwort ändern“ klicke
- **Dann** sagt die Seite, dass die Änderung nicht geklappt hat, meine Eingaben stehen noch da, ich bin weiter angemeldet und kann es erneut versuchen

## Funktionale Anforderungen

- `PUT /api/wer/passwort` mit `{bisheriges, neues}` ändert das Passwort des angemeldeten Benutzers. Der Benutzer ergibt sich allein aus der Sitzung, die Adresse enthält keine Benutzer-Id.
- Bei Erfolg kommt 204 ohne Körper und ohne `Set-Cookie`. In derselben Transaktion enden alle anderen Sitzungen dieses Benutzers. Die aufrufende Sitzung behält ihren Wert, Sitzungen anderer Benutzer bleiben unberührt.
- Für das neue Passwort gilt die Passwortregel (12 bis 128 Zeichen, gezählt in Unicode-Codepunkten). Ein Verstoß ergibt 400 `passwort.zu-kurz` bzw. `passwort.zu-lang`, und es wird kein Hash geprüft.
- Stimmt das bisherige Passwort nicht, kommt 400 `passwort.bisheriges-falsch`, nie 401. Das Passwort und alle Sitzungen bleiben unverändert.
- Nicht JSON ergibt 415. Ein fehlendes Feld oder eines, das kein Text ist, ergibt 400 `anfrage.ungueltig`. Ein Körper über 16 KiB ergibt 413 `anfrage.zu-gross`.
- Die Oberfläche bietet „Passwort ändern“ im Kontomenü an. Dort stehen das bisherige Passwort, das neue und seine Wiederholung. Ist die Wiederholung ungleich, sendet die Seite nichts. Bei `passwort.bisheriges-falsch` steht die Meldung am bisherigen Passwort, und alle Eingaben bleiben stehen. Nach dem Erfolg sagt die Seite, dass andere Geräte abgemeldet wurden.

## Nicht-funktionale Anforderungen

- Sicherheit: Es wird genau ein Hash für das bisherige Passwort geprüft. Bei verletzter Regel und bei einem bisherigen Passwort über 128 Zeichen wird kein Hash geprüft (ADR-0018).
- Sicherheit: Herkunftsprüfung (403 `herkunft.unzulaessig`) und Anmeldepflicht (401 `anmeldung.erforderlich`) gelten wie für jeden schreibenden Weg unter `/api/` (R00005).
- Sicherheit: Weder das bisherige noch das neue Passwort steht in Protokoll, Antwort oder Fehler. Das Protokoll nennt `passwort.geaendert` mit Anmeldename und Anzahl beendeter Sitzungen bzw. `passwort.aenderung-abgewiesen` mit dem Grund.
- Integrität: Passwort ersetzen und andere Sitzungen beenden laufen in einer Transaktion. Den neuen Hash bildet kanbanE vor der Transaktion (Leitplanke 7, X00007). Es gibt nie den Zustand „neues Passwort, alte Sitzungen leben“.
- Leistung: Eine Änderung kostet eine Hash-Prüfung des bisherigen und eine Hash-Bildung des neuen Passworts, je rund 166 ms (gemessen in ADR-0010), zusammen also rund 330 ms (2 × 166 ms). Das liegt über der groben Schranke p95 unter 300 ms aus Leitplanke 12; ein Kriterium dazu gibt es nicht (Offene Fragen).

## Akzeptanzkriterien

In Klammern steht die vorgeschlagene Testebene je Kriterium; die endgültige nennt der entwickler im Bericht. In allen Beispielen besteht der Benutzer `mi` mit dem Passwort `mi-passwort-0815` (16 Zeichen) und der Benutzer `jb` mit `jb-passwort-4711`; bis I0019 legt die Testsprache beide an. Das neue Passwort ist `mi-neues-passwort-2026` (22 Zeichen).

### Ändern

- [ ] Gegeben `mi` ist im Browser angemeldet, wenn er sein Passwort von `mi-passwort-0815` auf `mi-neues-passwort-2026` ändert, dann sagt die Seite, dass das Passwort geändert ist und andere Geräte abgemeldet wurden, und `mi` bleibt angemeldet, auch nach dem Neuladen. Meldet er sich danach ab, scheitert die Anmeldung mit `mi-passwort-0815`, und mit `mi-neues-passwort-2026` gelingt sie. (Browser-E2E: Hot Path)
- [ ] Gegeben `mi` ist in Browser A mit Sitzung W1 und auf Gerät B mit W2 angemeldet und `jb` mit W3, wenn `mi` über W1 sein Passwort ändert, dann ist die Antwort 204 ohne `Set-Cookie`. `GET /api/wer` nennt danach mit W1 weiter `mi`, antwortet mit W2 401 `anmeldung.erforderlich` und nennt mit W3 weiter `jb`. Eine Anmeldung von `mi` mit `mi-passwort-0815` ergibt 401 `anmeldung.fehlgeschlagen`, mit `mi-neues-passwort-2026` 200. (Akzeptanztest über den API-Treiber)

### Abgewiesen, nichts geändert

- [ ] Gegeben `mi` mit W1 und W2, wenn er als bisheriges Passwort `mi-passwort-0816` nennt, dann ist die Antwort 400 `passwort.bisheriges-falsch`. W1 und W2 nennen weiter `mi`, die Anmeldung mit `mi-passwort-0815` gelingt, und die mit `mi-neues-passwort-2026` scheitert. Dasselbe gilt für ein bisheriges Passwort aus 129 Zeichen. Dabei prüft kanbanE für 16 Zeichen genau einen Hash, für 129 Zeichen keinen. (Akzeptanztest über den API-Treiber; die Anzahl der Hash-Prüfungen als Integrationstest gegen `Passwortaenderung` mit zählender Naht)
- [ ] Gegeben `mi`, wenn er das richtige bisherige Passwort nennt und als neues `kurz-pw-011` (11 Zeichen, eines unter der Mindestlänge 12) bzw. 129-mal `a` (eines über 128), dann ist die Antwort 400 `passwort.zu-kurz` bzw. `passwort.zu-lang`, die Anmeldung mit `mi-passwort-0815` gelingt weiter, und kanbanE prüft keinen Hash. Mit genau 12 Zeichen (`zwoelf-zei12`) gelingt die Änderung. (Akzeptanztest über den API-Treiber; „kein Hash“ als Integrationstest mit zählender Naht)
- [ ] Gegeben `mi` mit W1, wenn ein Client mit W1 einen Körper sendet, der kein JSON ist, ein Feld fehlt (`{"neues": "mi-neues-passwort-2026"}`) oder 16 KiB + 1 Byte groß ist (einmal mit `Content-Length`, einmal mit `Transfer-Encoding: chunked`), dann antwortet kanbanE 415, 400 `anfrage.ungueltig` bzw. 413 `anfrage.zu-gross`, und die Anmeldung mit `mi-passwort-0815` gelingt weiter. (Akzeptanztest über den API-Treiber)

### Fehlerpfade in der Oberfläche

- [ ] Gegeben `mi` ist im Browser angemeldet, wenn er als bisheriges Passwort `mi-passwort-0816` und zweimal `mi-neues-passwort-2026` nennt, dann steht eine Meldung am bisherigen Passwort, alle drei Eingaben bleiben stehen, die Anmeldeseite erscheint nicht, und `mi` steht weiter in der Kopfzeile. Mit dem korrigierten bisherigen Passwort gelingt die Änderung ohne erneute Eingabe des neuen. (Browser-E2E: Fehlerpfad durch die Oberfläche)
- [ ] Gegeben `mi` ist im Browser angemeldet, wenn die Wiederholung vom neuen Passwort abweicht, das neue zu kurz ist oder die Änderung mit 503 endet bzw. die Verbindung abbricht, dann nennt die Seite den Grund bzw. dass die Änderung nicht geklappt hat, die Eingaben bleiben stehen, `mi` bleibt angemeldet, und bei abweichender Wiederholung geht keine Anfrage an den Server. Probe: Playwright zählt die Anfragen an `PUT /api/wer/passwort` und beantwortet bzw. bricht die erste mit 503 bzw. `route.abort` ab; danach gelingt die Anmeldung mit `mi-passwort-0815` weiter. (Browser-E2E: Fehlerpfad durch die Oberfläche)

### Unteilbar

- [ ] Gegeben `mi` mit W1 und W2, wenn zwischen der Prüfung des bisherigen Passworts und dem Schreiben eine andere Anfrage den Hash von `mi` ersetzt, dann ist der Ausgang `passwort.bisheriges-falsch`, der Hash ist der der anderen Anfrage, und W2 besteht. Scheitert das Schreiben nach dem Ersetzen des Hashs, sind Hash, W1 und W2 unverändert. (Integrationstest gegen `Passwortaenderung` bzw. das Repository auf echter Test-Datenbank; Haken zwischen Prüfung und Schreiben, deterministisch, nicht über Threads)

### Zugang

- [ ] Gegeben `mi` mit W1, wenn `PUT /api/wer/passwort` ohne Cookie kommt, mit W1 und `Origin: https://fremd.example` oder mit W1 und `Sec-Fetch-Site: cross-site`, dann ist die Antwort 401 `anmeldung.erforderlich` bzw. 403 `herkunft.unzulaessig`, und die Anmeldung mit `mi-passwort-0815` gelingt weiter. Dieselbe Anfrage mit W1 und dem `Origin` der Instanz ergibt 204. (Akzeptanztest über den API-Treiber)

### Passwort bleibt geheim

- [ ] Gegeben `mi`, wenn er einmal mit dem bisherigen Passwort `Kanbane-Marke-5517` vergeblich und danach erfolgreich auf `Kanbane-Marke-6628-neu` ändert, dann steht keines der beiden Passwörter und auch nicht `mi-passwort-0815` in der Konsolen- und Protokollausgabe oder in einer Antwort, und das Protokoll trägt je eine Zeile `passwort.aenderung-abgewiesen` und `passwort.geaendert` mit `beendeteSitzungen`. (Akzeptanztest, echtes Programm, mit Positivkontrolle: die Marke steht im gesendeten Anfragekörper)

## Betroffene Verzeichnisstruktur

Der Schnitt folgt ADR-0009, ADR-0018 und A00041:

- Topic `Benutzer`: `Source/KanbanE.BL/Benutzer/Aendern/` mit dem Einstieg `Passwortaenderung` und seinem Ergebnis. Erweitert werden `Sitzung` und `AngemeldeterBenutzer` (Benutzer-Id und IdHash) sowie das Repository (Hash lesen, ersetzen und andere Sitzungen beenden).
- Host: `Source/KanbanE.Web/Anmeldung/` mit dem Endpunkt `PUT /api/wer/passwort` neben `GET /api/wer`. Die Oberfläche liegt in `Source/KanbanE.Web/wwwroot/` beim Kontomenü (`anmeldung.js`).
- Tests: `Source/KanbanE.BL.IntegrationTests/Benutzer/` (Repository, `Passwortaenderung` mit zählender Naht und Haken, Sitzung auflösen) und `Source/KanbanE.AcceptanceTests/` (Testfälle „Passwort ändern“ über API- und Browser-Treiber).

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (B0101–B0106). Welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler.

1. **Jede Anfrage unter `/api/`** wie bisher (R00005): Einrichtungssperre → Herkunftsprüfung → Sitzung auflösen → Anmeldepflicht. Neu ist, dass `Sitzung.AufloesenAsync` die Benutzer-Id und den IdHash der Sitzung mitliefert (B0101).
2. **`PUT /api/wer/passwort`** (B0104 → B0103)
   - 2.1 nicht JSON → 415; Körper über `Jsonanfrage.LiesBegrenztAsync` → über 16 KiB 413; Feld fehlt oder ist kein Text → 400 `anfrage.ungueltig`
   - 2.2 Passwortregel auf `neues` (B0028) → 400 `passwort.zu-kurz` bzw. `passwort.zu-lang`, ohne Hash
   - 2.3 `bisheriges` über 128 Zeichen → `passwort.bisheriges-falsch`, ohne Hash
   - 2.4 gespeicherten Hash lesen (B0102), genau ein `Stimmt` (B0029) → falsch: 400 `passwort.bisheriges-falsch`
   - 2.5 neuen Hash bilden, vor der Transaktion
   - 2.6 eine Transaktion (B0102): `UPDATE dbo.Benutzer … WHERE Id = @id AND PasswortHash = @alt`; trifft es keine Zeile → `passwort.bisheriges-falsch`, nichts gelöscht; sonst `DELETE dbo.Sitzung WHERE BenutzerId = @id AND IdHash <> @aktuell`
   - 2.7 204 ohne Körper und ohne `Set-Cookie`; Protokoll `passwort.geaendert benutzer=<Anmeldename> beendeteSitzungen=<n>`, bei jeder Ablehnung `passwort.aenderung-abgewiesen grund=<…>`
3. **Oberfläche** (B0105): Kontomenü → „Passwort ändern“ → drei Felder → Wiederholung im Browser abgleichen → `PUT` → Meldung je Fehlercode am passenden Feld bzw. Hinweis „andere Geräte abgemeldet“; 5xx und Abbruch → „nicht geklappt“, Eingaben bleiben; 401 `anmeldung.erforderlich` → Anmeldeseite wie bisher
4. **Akzeptanztest** (B0106): Testsprache „Passwort ändern“, API-Treiber mit einem Cookie je Gerät und den Grenzkörpern, Browser-Treiber mit Kontomenü und abgefangenen Anfragen, Protokoll der Testinstanz lesen

Artboard: `Dokumentation/Wireframes/D0003.dc.html` (Dialog D0003 Anmelden). Der gestalter zeichnet die Zustände von „Passwort ändern“ vor dem Bau als weitere Abschnitte desselben Artboards. Vorlage ist `Dokumentation/Auftrag/Wireframes/Anmelden.html`, Abschnitt „Neues Passwort festlegen“, ohne den Hinweis „vom Superadmin vergeben“, der zu I0017 gehört. Für diesen Slice gelten der Eintrag „Passwort ändern“ im Kontomenü und die Zustände Eingabe, wird gesendet, bisheriges falsch, Regelverstoß, Wiederholung ungleich, nicht geklappt und geändert.

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** Endpunkt `PUT /api/wer/passwort` in `KanbanE.Web/Anmeldung/` (ohne Kennzeichnung „anonym“), der Eintrag „Passwort ändern“ im Kontomenü der Oberfläche und `Sitzung.AufloesenAsync`, das den angemeldeten Benutzer für jeden Weg bildet.

- `AngemeldeterBenutzer` (DTO, immutable, erweitert): Benutzer-Id, IdHash der Sitzung, Anmeldename, Superadmin-Merkmal; ohne Passwort.
- `Passwortaenderung` (Integration, Einstieg des Topics): prüft Regel und bisheriges Passwort und ersetzt.
  - `Task<Passwortaenderungsergebnis> AendernAsync(int benutzerId, string aktuellerIdHash, string bisheriges, string neues, CancellationToken ct)`
- `Passwortaenderungsergebnis` (DTO, immutable): geändert mit Anzahl beendeter Sitzungen, zu kurz, zu lang oder bisheriges falsch.
- `IBenutzerRepository` (Operation, Ressourcenzugriff, erweitert):
  - `Task<Passworthash> LiesPasswortHashAsync(int benutzerId, CancellationToken ct)`
  - `Task<Ersetzungsausgang> AendereHashUndBeendeAndereSitzungenAsync(int benutzerId, Passworthash alt, Passworthash neu, string aktuellerIdHash, CancellationToken ct)`
- `Ersetzungsausgang` (DTO, immutable): ersetzt mit Anzahl beendeter Sitzungen, oder der Hash war nicht mehr der gelesene.
- Endpunkt „Passwort ändern“ (dünner Adapter): Körper lesen, `Passwortaenderung` rufen, Ergebnis auf 204/400 abbilden, protokollieren.

### Änderungen an bestehenden Klassen

- `GespeicherteSitzung` und `BenutzerRepository.LiesSitzungAsync`: Benutzer-Id mitlesen.
- `Sitzung.AufloesenAsync`: Benutzer-Id und IdHash in `AngemeldeterBenutzer`.
- `Program.cs` bzw. die Wegeliste: Endpunkt einhängen.
- `anmeldung.js` / `index.html`: Eintrag im Kontomenü und Ansicht „Passwort ändern“.
- Testsprache und Treiber (B0079): zweiter Benutzer `jb`, mehrere Geräte je Benutzer, Passwort ändern.

## Tests

Die Tests folgen dem Skill `test-pyramide` und der Regel „Interactor je Interaction, E2E nur für den Hot Path“. Die Regel auf das neue Passwort ist schon getestet (B0028). Die Anzahl der Hash-Prüfungen, der Wettlauf und der Rückbau laufen gegen `Passwortaenderung` und das Repository auf einer echten Test-Datenbank. Antworten, Sitzungen, Grenzen, Zugang und Protokoll laufen gegen das echte Programm über den API-Treiber. Den Browser braucht es nur für den Hot Path (ändern und mit dem neuen anmelden) und für die Fehlerpfade der Ansicht.

**Kandidaten für Unit Tests (pure Logik nach IOSP):**
- Abbildung `Passwortaenderungsergebnis` → Status und Fehlercode, falls sie als eigene Funktion entsteht.

**Integration:** `Passwortaenderung` mit zählender Naht (ein Hash, keiner bei Regelverstoß und bei über 128 Zeichen), Haken zwischen Prüfung und Schreiben, Fehler nach dem `UPDATE`, andere Sitzungen beenden (eigene und fremde bleiben), `Sitzung.AufloesenAsync` mit Id und IdHash.
**E2E:** Der API-Treiber prüft Ändern mit drei Sitzungen, die Ablehnungen, die Körpergrenze mit `Content-Length` und chunked, Zugang und Herkunft sowie die Marke im Protokoll. Der Browser-Treiber prüft Ändern mit Neuladen und neuer Anmeldung sowie die Fehlerpfade (bisheriges falsch, Wiederholung ungleich, zu kurz, 503 und Abbruch).

## Abhängigkeiten

- Abhängig von: R00005 Anmelden und abmelden (I0014) mit Anmeldepflicht, Herkunftsprüfung, Kontomenü, `Sitzung.AufloesenAsync`, `IPasswortverfahren` und Testsprache; R00003 (I0012) mit Passwortregel, Hash und `dbo.Sitzung`; ADR-0010, ADR-0012, ADR-0018, A00021, A00022, A00027, A00041.
- Blockiert: keine Interaction trägt `Braucht` I0016. I0015 Fehlversuche bremsen und I0028 API-Key anlegen übernehmen je ein Kriterium für diesen Weg (Notizen in der WBS).

## Offene Fragen

- Keine blockierenden. Vorläufig gilt die Empfehlung (planer, Karte #16):
  - Das neue Passwort darf dem bisherigen gleichen (Empfehlung architekt, ADR-0018). Es gibt kein Kriterium dazu; die anderen Sitzungen enden auch dann. Frage an den product-owner.
  - Bis I0015 gebaut ist, ist das Raten des bisherigen Passworts ungebremst. Das ist bewusst in Kauf genommen, weil der Angreifer dafür schon eine Sitzung braucht (ADR-0018 „Bremse“).
  - Verliert eine Änderung den Wettlauf gegen eine andere Änderung oder gegen das Neu-Hashen bei einer Anmeldung, meldet sie „bisheriges falsch“, obwohl es stimmte. Das ist selten, und ein zweiter Versuch gelingt.
  - Die Antwortzeit einer Änderung liegt gerechnet bei rund 330 ms und damit über der groben Schranke 300 ms (Leitplanke 12). Empfehlung: für diese seltene Aktion hinnehmen, die Runden des Hashs nicht senken. Frage an den product-owner.
  - Ein Key darf das Passwort nicht ändern (403 `anmeldung.sitzung-erforderlich`). Prüfbar wird das erst mit I0028, das Kriterium steht dort.

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Der Auftrag verlangt, dass Benutzer ihr Passwort selbst ändern und dazu das bisherige nennen. Der übliche Anlass ist ein Verdacht: Das Passwort oder die Sitzung ist in fremde Hände geraten. Ein neues Passwort allein hilft dann nicht, denn wer ein kopiertes Cookie hat, braucht das Passwort nicht. Darum enden in derselben Transaktion alle anderen Sitzungen. Das Cookie des Angreifers ist danach wertlos, der Benutzer selbst bleibt angemeldet. Das bisherige Passwort als Bedingung verhindert, dass jemand an einem kurz verlassenen Rechner das Konto übernimmt. Weil ein falsches bisheriges Passwort 400 ergibt und nicht 401, führt ein Tippfehler nicht auf die Anmeldeseite, und die Eingaben bleiben stehen, wie das Fertig-Kriterium verlangt.

## Missing-Docs

- Wie ein Fehler nach dem `UPDATE` auf SQL Server deterministisch ausgelöst wird, ohne Haken im Produktionscode (Testtrigger oder Decorator um das Repository); im Projekt gibt es dafür bisher nur `RepositoryMitHaken` für Haken zwischen Prüfung und Schreiben.

## Notizen

**Verworfene Alternativen** (Optionen aus ADR-0018, dort bewertet):
- Ein gemeinsamer Weg `PUT /api/benutzer/{id}/passwort` für Selbst-Ändern und Neusetzen durch den Superadmin: verworfen, weil eine Verzweigung zwischen zwei Rechtefragen ein fremdes Passwort erreichbar macht.
- Alle Sitzungen beenden, auch die eigene: verworfen, weil der Benutzer sich sofort wieder anmelden müsste, obwohl er sein Passwort eben bewiesen hat.
- Keine Sitzung beenden: verworfen, weil das Cookie eines Angreifers die Gegenmaßnahme überlebte.
- 401 für ein falsches bisheriges Passwort: verworfen, weil die Oberfläche jedes 401 als „nicht angemeldet“ deutet und die Eingaben verloren gingen.
- Eigener Fehlversuchszähler in I0016: verworfen; es gilt der eine Zähler von I0015.

**Außerhalb dieses Slices:** Bremse für das bisherige Passwort (I0015), Ablehnung mit Key (I0028), Neusetzen durch den Superadmin (I0020), vergebenes Passwort bei der Anmeldung ersetzen (I0017), Notweg auf dem Server (I0010), eine Liste der eigenen Sitzungen (nicht verlangt).

**Umfang:** I0016: 6 Bubbles — 2 Standardmuster (2h), 4 unklar (2–4h): 12–20h, ungemessen (die bestätigten Ist-Zeiten liegen unter der Untergrenze je Bubble und sind kein Beleg; Richtwerte wie R00005).
