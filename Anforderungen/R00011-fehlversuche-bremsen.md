---
id: R00011
status: Neu
datum: 2026-11-28
---

# R00011: Fehlversuche bremsen

## Beschreibung

Nach 5 Fehlversuchen in Folge für einen Anmeldenamen weist kanbanE jeden weiteren Anmeldeversuch für diesen Namen bis zum Ablauf einer Wartezeit ab, auch mit dem richtigen Passwort, und prüft dabei kein Passwort. Die Antwort nennt die Wartezeit, die mit jedem weiteren Fehlversuch wächst (30 s, verdoppelt bis höchstens 15 min). Andere Benutzer melden sich unberührt an, und ob es den Namen gibt, ist an der Antwort nicht zu erkennen. Damit eine Flut von Versuchen den Rechner nicht auslastet, laufen höchstens halb so viele Passwortprüfungen gleichzeitig, wie der Rechner Kerne hat.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 2 (Benutzer melden sich an), Leitplanken 11 (abgewiesene Anfragen nur mit Ursache, nie Passwörter), 12 (API p95 unter 300 ms, Flut mit 503 und `Retry-After`) und 13 (eine Instanz, von Hand gestartet); Auftrag: „Wiederholte Fehlversuche bei der Anmeldung werden gebremst.“

### Domänenbezug
- [Anmeldename](../Dokumentation/Domaenenwissen/D00014-anmeldename.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)

## User Stories

Als Superadmin `superadmin`, der kanbanE im LAN für 20 Menschen und bis zu 30 Agenten betreibt,
möchte ich, dass kanbanE wiederholte falsche Anmeldungen für einen Namen bremst und dabei die Wartezeit nennt,
damit niemand im Netz Passwörter durchprobieren kann und eine Flut von Versuchen die Arbeit der Angemeldeten nicht ausbremst.

### US-1

**Nach fünf Fehlversuchen warten**

- **Gegeben** `mi` mit dem Passwort `mi-passwort-0815`, und auf der Anmeldeseite wurde 5-mal `mi` mit `mi-passwort-0816` eingegeben
- **Wenn** ich jetzt `mi` mit dem richtigen Passwort `mi-passwort-0815` eingebe
- **Dann** sehe ich „Anmeldung fehlgeschlagen. Nächster Versuch in 30 s.“ (oder eine kleinere Zahl, wenn seit dem letzten Fehlversuch Zeit vergangen ist), ich bin nicht angemeldet, mein Anmeldename bleibt stehen, und nach Ablauf der Wartezeit gelingt die Anmeldung mit `mi-passwort-0815`

### US-2

**Die Wartezeit wächst**

- **Gegeben** `mi` ist nach 5 Fehlversuchen 30 s gesperrt
- **Wenn** nach Ablauf jeder Sperre ein weiterer Fehlversuch kommt
- **Dann** nennt kanbanE als Wartezeit nacheinander 60, 120, 240, 480 und danach immer 900 s, und Versuche während einer Sperre verlängern sie nicht

### US-3

**Die anderen arbeiten weiter**

- **Gegeben** `mi` ist gesperrt
- **Wenn** ich mich als `superadmin` mit meinem Passwort anmelde
- **Dann** bin ich angemeldet, und ein Vertipper von mir ergibt „Anmeldung fehlgeschlagen.“ ohne Wartezeit

### US-4

**Keine Hintertür über Schreibweise oder unbekannte Namen**

- **Gegeben** `mi`, und `xy` gibt es nicht
- **Wenn** jemand je einmal `mi`, `MI`, `Mi`, `mi␣` und `MI␣` mit falschem Passwort versucht bzw. 5-mal `xy`
- **Dann** wird der 6. Versuch als `mi` auch mit dem richtigen Passwort abgewiesen, und die Antwort für `xy` sieht genauso aus wie die für `mi` — niemand erfährt so, ob es einen Namen gibt

### US-5

**Erfolg oder Ruhe setzt zurück**

- **Gegeben** `mi` hat sich 4-mal vertippt
- **Wenn** er sich dann richtig anmeldet, oder wenn nach einer abgelaufenen Sperre 15 min lang kein Versuch kommt
- **Dann** beginnt die Zählung neu, und er hat wieder 5 Versuche vor einer Sperre

### US-6

**Flut ohne Stillstand**

- **Gegeben** alle Plätze für Passwortprüfungen sind belegt (halb so viele wie der Rechner Kerne hat)
- **Wenn** eine weitere Anmeldung nicht binnen 1 s einen Platz bekommt
- **Dann** antwortet kanbanE 503 `anmeldung.ueberlastet` mit `Retry-After: 1`, die Anmeldeseite zeigt „Die Anmeldung hat nicht geklappt. Bitte erneut versuchen.“, und der Versuch zählt nicht als Fehlversuch

### US-7

**Das Protokoll verrät keinen Namen**

- **Gegeben** ein Name `Kanbane-Marke-7741`, den es nicht gibt
- **Wenn** er 6-mal versucht wird
- **Dann** steht im Protokoll die Zeile `anmeldung.gesperrt fehlversuche=5 wartezeitSekunden=30`, aber nirgends `Kanbane-Marke-7741`

### US-8

**Auch „Passwort ändern“ ist gebremst**

- **Gegeben** `mi` ist angemeldet und hat beim Ändern seines Passworts 5-mal ein falsches bisheriges Passwort eingegeben
- **Wenn** er danach sein richtiges bisheriges und ein neues Passwort nennt
- **Dann** ändert kanbanE nichts und antwortet 429 `passwort.warten` mit der Wartezeit; weil Fehlversuche beim Ändern und beim Anmelden zusammen zählen, ist auch die Anmeldung als `mi` für diese Zeit gesperrt, und andere Benutzer ändern ihr Passwort unberührt

## Funktionale Anforderungen

- Gezählt wird je Benutzer: Jede Schreibweise, die kanbanE als denselben Anmeldenamen erkennt (Groß- und Kleinschreibung, Leerzeichen am Ende), trifft denselben Zähler. Namen, die es nicht gibt, werden genauso gezählt.
- Ein Anmeldeversuch zählt, bevor das Passwort geprüft wird. Damit können gleichzeitige Versuche die Schwelle nicht überholen.
- Ab dem 5. Fehlversuch gilt nach dem letzten Fehlversuch eine Wartezeit von `min(900 s, 30 s · 2^(n−5))`, wobei `n` die Zahl der Fehlversuche ist: 30, 60, 120, 240, 480 und danach 900 s.
- Ein Versuch während der Wartezeit wird mit 429 `{fehler: "anmeldung.warten", wartezeitSekunden}` und `Retry-After` abgewiesen, ohne `Set-Cookie`. Er prüft kein Passwort und zählt nicht als Fehlversuch.
- Eine erfolgreiche Anmeldung setzt den Zähler zurück. Kommt nach dem Ende der Wartezeit 15 min lang kein Versuch, vergisst kanbanE die Fehlversuche ebenfalls; bei weniger als 5 Fehlversuchen gilt das 15 min nach dem letzten Versuch.
- Gleichzeitig laufen höchstens `max(1, Kernzahl / 2)` Passwortprüfungen. Wer binnen 1 s keinen Platz bekommt, erhält 503 `{fehler: "anmeldung.ueberlastet"}` mit `Retry-After: 1`, und sein Versuch zählt nicht.
- Die Anmeldeseite zeigt bei 429 „Anmeldung fehlgeschlagen. Nächster Versuch in 30 s.“ mit der Zahl aus der Antwort. Eine 503 zeigt wie bisher „Die Anmeldung hat nicht geklappt. Bitte erneut versuchen.“
- Die Fehlversuche liegen nur im Speicher des Programms. Ein Neustart hebt alle Sperren auf, und es gibt keinen Befehl zum Entsperren.
- Dieselbe Bremse gilt für „Eigenes Passwort ändern“ (`PUT /api/wer/passwort`, I0016, [ADR-0018](../Dokumentation/ADRs/0018-eigenes-passwort-aendern.md), Weg A):
  - Ein falsches bisheriges Passwort (`passwort.bisheriges-falsch`, auch ein zu langes) zählt im selben Zähler wie die Anmeldefehler desselben Benutzers. Fehlversuche beim Anmelden und beim Ändern zählen zusammen und sperren beide Wege.
  - Der Versuch zählt, bevor das bisherige Passwort geprüft wird. Während der Wartezeit weist die Änderung mit 429 `{fehler: "passwort.warten", wartezeitSekunden}`, `Retry-After` und `Cache-Control: no-store` ab, ohne ein Passwort zu prüfen und ohne den Versuch zu zählen.
  - Ein neues Passwort, das zu kurz oder zu lang ist (400), prüft kein Passwort und zählt nicht; es wird vor der Sperre beantwortet. Eine erfolgreiche Änderung setzt den Zähler zurück.
  - Der Prüfplatz gilt auch hier, und zwar um beide Hashes der Änderung: Wer binnen 1 s keinen Platz bekommt, erhält 503 `{fehler: "passwort.ueberlastet"}` mit `Retry-After: 1`, und sein Versuch zählt nicht.
- Jede Abweisung der Anmeldung und der Passwortänderung (401, 429, 503) nennt ihren Grund (der Fehlercode der Antwort) und schreibt genau eine Zeile `anfrage.abgewiesen`. Eine 503 mit genanntem Grund gilt dafür als Abweisung; ein Fehler des Servers ohne Grund bleibt `anfrage.fehlgeschlagen` (ADR-0017).

## Nicht-funktionale Anforderungen

- Sicherheit: Für Namen, die es gibt, und für Namen, die es nicht gibt, sind Antworten auf gesperrte Versuche gleich, damit die Bremse nicht verrät, welche Namen es gibt (ADR-0012).
- Sicherheit: Das Protokoll nennt bei einer Sperre die Zahl der Fehlversuche und die Wartezeit, nie den Anmeldenamen (Leitplanke 11).
- Leistung: Ein gesperrter Versuch kostet eine Leseabfrage und keinen Hash. Bei einer Flut bleibt die Hälfte der Kerne für die übrigen Anfragen frei. p95 unter 300 ms gilt im Normalbetrieb, nicht unter Angriff (ADR-0019).
- Speicher: Einträge entstehen nur durch geprüfte Versuche, und der Prüfplatz begrenzt deren Rate. Bei 8 Kernen sind das rund 24 je Sekunde, bei 30 min Lebensdauer höchstens rund 43 000 Einträge (ADR-0019, gerechnet).

## Akzeptanzkriterien

In Klammern steht die vorgeschlagene Testebene je Kriterium; die endgültige nennt der entwickler im Bericht. In allen Beispielen besteht `mi` mit dem Passwort `mi-passwort-0815`. Bis I0019 legt ihn die Testsprache an. `mi-passwort-0816` ist falsch, und `xy` ist ein Anmeldename, den es nicht gibt. „Gestellte Uhr“ heißt: Die Zeit kommt im Test über eine einstellbare Uhr.

### Sperre

- [ ] Gegeben `mi` hat 5 Fehlversuche in Folge, der letzte um 10:00:00. Wenn `mi` sich um 10:00:12 mit dem richtigen Passwort `mi-passwort-0815` anmeldet, dann ist die Antwort 429 `{"fehler": "anmeldung.warten", "wartezeitSekunden": 18}` mit `Retry-After: 18` und `Cache-Control: no-store`, ohne `Set-Cookie`, und kanbanE prüft dafür kein Passwort (0 Hash-Prüfungen). Rechenbeispiel: Die Sperre läuft bis 10:00:30, und 10:00:29,4 ergibt 1 (0,6 s aufgerundet). Um 10:00:30 meldet `mi-passwort-0815` an. (Integration gegen `Anmeldung` mit gestellter Uhr und zählender Naht; Akzeptanztest über den API-Treiber am echten Programm: 429, `Retry-After` gleich `wartezeitSekunden`, Wert zwischen 1 und 30, kein `Set-Cookie`)
- [ ] Gegeben eine gestellte Uhr, wenn `mi` nach dem Ablauf jeder Sperre einen weiteren Fehlversuch macht, dann betragen die Wartezeiten nach dem 5., 6., 7., 8., 9., 10. und 11. Fehlversuch 30, 60, 120, 240, 480, 900 und 900 s. Kommen nach dem 5. Fehlversuch innerhalb der Sperre 20 weitere Versuche, ist die Wartezeit nach dem nächsten Fehlversuch nach Ablauf trotzdem 60 s und nicht mehr. (Unit gegen die Bremse mit gestellter Uhr; Integration für den Schritt 30 → 60)
- [ ] Gegeben `mi` ist gesperrt, wenn sich `superadmin` mit seinem richtigen Passwort anmeldet, dann ist die Antwort 200 mit Sitzung. Ein falscher Versuch von `superadmin` ergibt 401 `anmeldung.fehlgeschlagen` und nicht 429. (Akzeptanztest über den API-Treiber)

### Zurücksetzen

- [ ] Gegeben `mi` hat 4 Fehlversuche, wenn `mi` sich mit `mi-passwort-0815` anmeldet und danach erneut 4 Fehlversuche macht, dann ist keiner dieser Versuche gesperrt, und die folgende Anmeldung mit `mi-passwort-0815` gelingt (200). (Integration gegen `Anmeldung`)
- [ ] Gegeben `mi` hat 5 Fehlversuche, der letzte um 10:00:00 (Sperre bis 10:00:30), wenn um 10:15:30 ein Fehlversuch kommt, dann zählt er als erster einer neuen Folge: Die nächsten 4 Versuche werden noch geprüft, und erst nach dem 5. Fehlversuch dieser Folge gilt wieder 30 s. Kommt derselbe Fehlversuch schon um 10:15:29, gilt danach eine Sperre von 60 s. Gegeben 100 000 verschiedene unbekannte Namen mit je einem Fehlversuch, wenn danach 31 min kein Versuch kommt und dann ein Versuch eintrifft, dann hält die Bremse nur noch dessen Eintrag. (Unit gegen die Bremse mit gestellter Uhr)

### Wer gezählt wird

- [ ] Gegeben `mi`, wenn je ein Fehlversuch als `mi`, `MI`, `Mi`, `mi␣` und `MI␣` kommt (`␣` = Leerzeichen am Ende), dann wird der 6. Versuch als `mi` mit `mi-passwort-0815` mit 429 abgewiesen. Ebenso wird bei `xy`, den es nicht gibt, der 6. Versuch nach 5 Fehlversuchen mit 429 abgewiesen, und seine Antwort gleicht der von `mi` bei gleicher Wartezeit in Status, Rumpf und Köpfen außer `Date`. `mi` mit U+00A0 am Ende ist ein anderer, unbekannter Name. (Integration gegen `Anmeldung` auf echter Test-Datenbank für die Schreibweisen; Akzeptanztest über den API-Treiber für die Gleichheit der Antworten)
- [ ] Gegeben `mi` ohne Fehlversuche und 10 Prüfplätze, wenn 10 falsche Anmeldungen für `mi` gleichzeitig eintreffen, dann prüft kanbanE genau 5 Passwörter, 5 Antworten sind 401 `anmeldung.fehlgeschlagen` und 5 sind 429 `anmeldung.warten`. Die Probe ist deterministisch: Die Naht „Hash prüfen“ hält jede Prüfung an, bis alle 10 Anfragen entschieden oder angehalten sind, und gibt erst dann frei. (Integration gegen `Anmeldung` mit haltender, zählender Naht; Mutante „Buchung nach dem Hash“ ergibt 10 Prüfungen)

### Überlast

- [ ] Gegeben 2 Prüfplätze, beide mit einer laufenden Prüfung belegt, wenn 3 weitere Anmeldungen für `ab`, `cd` und `xy` eintreffen, dann erhalten sie nach 1 s (gestellte Uhr) 503 `{"fehler": "anmeldung.ueberlastet"}` mit `Retry-After: 1`, und ihr Versuch zählt nicht: Jeder der drei Namen hat danach weiterhin 5 Versuche vor einer Sperre. Rechenbeispiel Plätze: 8 Kerne → 4, 3 Kerne → 1, 1 Kern → 1. (Integration gegen `Anmeldung` mit gestellter Uhr und haltender Naht; Status, Rumpf und Kopf im Test des Endpunkts)

### Passwort ändern (ADR-0018)

- [ ] Gegeben `mi` ist angemeldet und hat beim Ändern 5-mal ein falsches bisheriges Passwort genannt (400 `passwort.bisheriges-falsch`), wenn er danach das richtige bisherige `mi-passwort-0815` und ein zulässiges neues nennt, dann ist die Antwort 429 `{"fehler": "passwort.warten", "wartezeitSekunden": N}` mit `Retry-After: N` und `Cache-Control: no-store`, ohne `Set-Cookie`; kanbanE prüft dafür kein Passwort (0 Hash-Prüfungen, kein neuer Hash), und das Passwort bleibt unverändert. Ein anderer Benutzer ändert sein Passwort derweil unberührt (204). (Integration gegen `Passwortaenderung` mit zählender Naht und gestellter Uhr; Akzeptanztest über den API-Treiber am echten Programm, N als Spanne 1 bis 30)
- [ ] Gegeben die Fehlversuche beim Anmelden und beim Ändern von `mi` zusammen 5 (3 Anmeldefehler als `mi`, `MI` und `mi␣` und 2 falsche Änderungen, sowie umgekehrt 5 falsche Änderungen), dann sind Anmeldung und Änderung gesperrt (`anmeldung.warten` und `passwort.warten`), und keiner der gesperrten Wege prüft ein Passwort. (Integration gegen `Anmeldung` und `Passwortaenderung` mit gemeinsamer Bremse; Akzeptanztest über den API-Treiber in beiden Richtungen)
- [ ] Gegeben `mi` hat 4 Fehlversuche beim Ändern, wenn die Änderung mit dem richtigen bisherigen Passwort gelingt, dann kann er wieder 4-mal fehlgehen, und die nächste richtige Änderung gelingt. Ein zu kurzes oder zu langes neues Passwort (je 6-mal) zählt nicht; ein zu langes bisheriges Passwort (129 Zeichen) zählt als Fehlversuch ohne Hash. (Integration gegen `Passwortaenderung`)
- [ ] Gegeben 10 gleichzeitige falsche Änderungen von `mi`, wenn die Naht „Hash prüfen“ jede Prüfung anhält, dann prüft kanbanE genau 5 Passwörter, 5 Antworten sind `passwort.bisheriges-falsch` und 5 sind 429. Gegeben der einzige Prüfplatz ist belegt, dann ist eine weitere Änderung nach 1 s 503 `{"fehler": "passwort.ueberlastet"}` mit `Retry-After: 1` und zählt nicht. (Integration gegen `Passwortaenderung` mit haltender Naht und gestellter Uhr; Akzeptanztest mit 30 Benutzern gegen das echte Programm mit 1 Prüfplatz)

### Protokoll und Anmeldeseite

- [ ] Gegeben eine gesperrte Anmeldung (429), eine überlastete Anmeldung (503), eine gesperrte und eine überlastete Passwortänderung, dann steht je Abweisung genau eine Zeile `anfrage.abgewiesen` mit dem `status` und dem `grund` gleich dem Fehlercode der Antwort (`anmeldung.warten`, `anmeldung.ueberlastet`, `passwort.warten`, `passwort.ueberlastet`). Beginnt mit dem 5. Fehlversuch beim Ändern eine Sperre, steht dazu die Zeile `passwort.gesperrt fehlversuche=5 wartezeitSekunden=30`, nie ein Passwort. (Akzeptanztest, echtes Programm, mit Positivkontrolle: die Passwörter stehen im gesendeten Anfragekörper)

- [ ] Gegeben der Name `Kanbane-Marke-7741`, den es nicht gibt, wenn 6 Versuche mit diesem Namen kommen, dann steht in der Konsolen- und Protokollausgabe eine Zeile `anmeldung.gesperrt fehlversuche=5 wartezeitSekunden=30`, und `Kanbane-Marke-7741` steht in keiner Zeile. Rechenbeispiel: Ein weiterer Fehlversuch nach Ablauf schreibt `fehlversuche=6 wartezeitSekunden=60`. (Akzeptanztest, echtes Programm, mit Positivkontrolle: Die Marke steht im gesendeten Anfragekörper; die Folgezeile mit gestellter Uhr im Test des Endpunkts)
- [ ] Gegeben `mi` ist gesperrt, wenn ein Mensch auf der Anmeldeseite `mi` mit `mi-passwort-0815` eingibt, dann erscheint in `role="alert"` „Anmeldung fehlgeschlagen. Nächster Versuch in 30 s.“ mit der Zahl aus der Antwort (im echten Programm zwischen 1 und 30). Er ist nicht angemeldet, der Anmeldename bleibt stehen, das Passwortfeld ist leer, und der Fokus steht im Passwortfeld. (Browser-E2E: Fehlerpfad durch die Oberfläche; der Test prüft die Zahl als Spanne, nicht fest 30)

## Betroffene Verzeichnisstruktur

Der Schnitt folgt ADR-0009, ADR-0019 und R00005:

- Topic `Benutzer`: `Source/KanbanE.BL/Benutzer/Bremse/` (Fehlversuchsbremse A00046: Wartezeit, Buchen, Vergessen, Zählschlüssel) und `Source/KanbanE.BL/Benutzer/Pruefplatz/` (A00047). Die Reihenfolge entsteht in `Source/KanbanE.BL/Benutzer/Anmelden/Anmeldung.cs`.
- Host: `Source/KanbanE.Web/Anmeldung/Sitzungsendpunkt.cs` (429, 503, Protokollzeile) und `Source/KanbanE.Web/Start/Webanwendung.cs` (je eine Instanz von Bremse und Prüfplatz). Die Oberfläche liegt in `Source/KanbanE.Web/wwwroot/anmeldung.js`.
- Tests: `Source/KanbanE.BL.Tests/Benutzer/Bremse/` und `.../Pruefplatz/` (Unit, gestellte Uhr), `Source/KanbanE.BL.IntegrationTests/Benutzer/Anmelden/` (Anmeldung mit zählender und haltender Naht), `Source/KanbanE.AcceptanceTests/` (Testfälle „Fehlversuche bremsen“).

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (B0146–B0154). Welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler. Die Reihenfolge in Schritt 2 ist verbindlich (ADR-0019).

1. **`POST /api/sitzung`**: 415, 413 und 400 wie bisher; dabei zählt kein Versuch.
2. **`Anmeldung.AnmeldenAsync`** (B0151)
   - 2.1 Kandidat lesen (Bestand B0071)
   - 2.2 Zählschlüssel bilden (B0149): Id des Kandidaten, sonst normalisierter Name in eigenem Namensraum
   - 2.3 `Buche(schluessel)` (B0147, Wartezeit B0146, Vergessen B0148)
     - 2.3.1 Gesperrt: Ergebnis „gesperrt“ mit Wartezeit, kein Hash und kein Platz
   - 2.4 `Pruefplatz.BelegeAsync()` (B0150)
     - 2.4.1 Ohne Platz nach 1 s: `Buchung.Zuruecknehmen()`, Ergebnis „überlastet“
   - 2.5 Genau ein Hash (bei unbekanntem Namen der Scheinhash, bei veralteten Runden zusätzlich der Neu-Hash), beides unter demselben Platz; danach Platz freigeben
   - 2.6 Stimmt: `Buchung.Erfolg()`, weiter wie R00005. Stimmt nicht: Die Buchung bleibt; beginnt damit eine Sperre, trägt das Ergebnis Anzahl und Wartezeit für die Protokollzeile.
3. **Antwort** (B0152): gesperrt → 429 mit `wartezeitSekunden` und `Retry-After`; überlastet → 503 mit `Retry-After: 1`; Beginn oder Verlängerung einer Sperre → Zeile `anmeldung.gesperrt fehlversuche={n} wartezeitSekunden={s}`
4. **Oberfläche** (B0153): 429 `anmeldung.warten` → Meldung mit der Zahl; alles andere wie R00005
5. **Akzeptanztest** (B0154): Testsprache „Fehlversuche bremsen“, API-Treiber, Browser-Treiber, Protokoll der Testinstanz lesen

Artboard: `Dokumentation/Wireframes/D0003.dc.html` (Dialog D0003 Anmelden). Für diesen Slice gilt der Zustand „Wartezeit“ der Anmeldeseite, den der gestalter vor dem Bau nachzeichnet; heute steht er dort unter „Offen“. Quelle ist `Dokumentation/Auftrag/Wireframes/Anmelden.html` mit dem Wortlaut „Anmeldung fehlgeschlagen. Nächster Versuch in 30 s.“

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** `Anmeldung.AnmeldenAsync` (Reihenfolge), `Sitzungsendpunkt` (Antworten), `Webanwendung` (eine Instanz von Bremse und Prüfplatz je Prozess), `anmeldung.js` (Meldung).

- `Wartezeit` (Operation, pur): Wartezeit und Vergessensfrist aus der Zahl der Fehlversuche.
  - `static TimeSpan? Nach(int fehlversuche)`, `static TimeSpan Vergessensfrist(int fehlversuche)`, `static int GanzeSekunden(TimeSpan rest)`
- `Zaehlschluessel` (DTO, immutable): Schlüssel mit Namensraum Id oder Name; die Bremse kennt weder Kandidat noch Namen.
  - `static Zaehlschluessel AusBenutzer(int benutzerId)`, `static Zaehlschluessel AusUnbekanntemNamen(string wert)`
- `Anmeldeschluessel` (Operation, pur, in Anmelden): bildet den Schlüssel aus Kandidat und getipptem Namen.
  - `static Zaehlschluessel Aus(Anmeldekandidat? kandidat, string getippterName)`
- `Fehlversuchsbremse` (Operation mit Zustand, eine Instanz je Prozess): bucht, entscheidet und vergisst.
  - `Bremsentscheid Buche(Zaehlschluessel schluessel)`
- `Bremsentscheid` (DTO, immutable): gesperrt mit Wartezeit oder eine `Buchung`.
- `Buchung` (Operation): `void Erfolg()`, `void Zuruecknehmen()`, dazu die Anzahl und die Wartezeit nach einem Fehlschlag.
- `Pruefplatz` (Operation, eine Instanz je Prozess): `Task<IDisposable?> BelegeAsync(CancellationToken ct)`
- `Anmeldeergebnis` (DTO, erweitert): zusätzlich „gesperrt“ (Wartezeit) und „überlastet“ sowie die begonnene Sperre (Anzahl, Wartezeit).

### Änderungen an bestehenden Klassen

- `Anmeldung`: Bremse und Prüfplatz im Konstruktor; Reihenfolge nach Schritt 2.
- `Sitzungsendpunkt.Beantworte`: zwei neue Ausgänge und die Protokollzeile.
- `Webanwendung`: Bremse und Prüfplatz einmal erzeugen und an `Anmeldung` geben.
- `anmeldung.js` (`wendeAnmeldeantwortAn`): Zweig für 429 `anmeldung.warten`.
- Testsprache und Treiber (B0079): Fehlversuche herstellen, 429 lesen, Protokoll lesen.

## Tests

Die Tests folgen dem Skill `test-pyramide` und der Regel „Interactor je Interaction, E2E nur für den Hot Path“. Wartezeit, Zählschlüssel, Bremse und Prüfplatz sind Unit-Kandidaten mit gestellter Uhr. Die Reihenfolge, die Schreibweisen über die echte Kollation, die gleichzeitigen Versuche und die Überlast laufen als Integrationstests gegen `Anmeldung` auf einer echten Test-Datenbank. Das echte Programm läuft mit echter Uhr; dort prüfen die Akzeptanztests Antwortform, Gleichheit, andere Benutzer und Protokoll, und Zeiten nur als Spanne.

**Kandidaten für Unit Tests (pure Logik nach IOSP):**
- `Wartezeit`: Folge, Obergrenze ohne Überlauf, Aufrunden.
- `Zaehlschluessel`: Namensräume, Normalisierung, U+00A0.
- `Fehlversuchsbremse` mit gestellter Uhr: Buchen, Sperre ohne Buchung, Erfolg, Zurücknehmen, Vergessen, 100 000 Namen.
- `Pruefplatz` mit einer Uhr, die Zeitgeber kennt.

**Integration:** `Anmeldung` mit zählender und haltender Naht „Hash prüfen“ (Halter behalten statt Barrier, Lehre „Prüfen-dann-Handeln“): gesperrt ohne Hash, Schreibweisen, 10 gleichzeitige → 5 Prüfungen, Überlast mit Zurücknehmen, Erfolg setzt zurück.
**E2E:** API-Treiber: 429-Form, `mi` und `xy` gleich, `superadmin` unberührt, Marke nicht im Protokoll. Browser-Treiber: Wartezeit-Meldung als Fehlerpfad durch die Oberfläche.

**Mutanten für die Abnahme des Gates** (ADR-0019): Buchung nach dem Hash; Schlüssel nach getippter Schreibweise; Sperre zählt eigene Abweisungen mit; Zurücknehmen fehlt; Vergessen fehlt; Wartezeit fest 30 s.

## Abhängigkeiten

- Abhängig von: R00005 Anmelden und abmelden (I0014, auf main) mit `Anmeldung`, Scheinhash, zählender Naht und Anmeldeseite; ADR-0010, ADR-0012, ADR-0019, A00021, A00022, A00046, A00047.
- Blockiert: keine Interaction über `Braucht`. I0016 Eigenes Passwort ändern (R00008, auf main) nutzt Bremse und Prüfplatz mit dieser Anforderung (ADR-0018, „Passwort ändern“ in den Kriterien).

## Offene Fragen

- Keine blockierenden. Vorläufig gilt die Empfehlung (planer, Karte #15); Fragen an den product-owner:
  - Deckt der Verfall nach Wartezeit + 15 min Ruhe „5 Fehlversuche in Folge“? Empfehlung: ja.
  - Soll der Superadmin eine Sperre aufheben können? Empfehlung: nein, ein Neustart genügt, und die Sperre dauert höchstens 15 min.
  - Zählt die Meldung „Nächster Versuch in 30 s.“ herunter? Empfehlung: nein, sie nennt die Zahl aus der Antwort.
- Die 401 des 5. Fehlversuchs bleibt `anmeldung.fehlgeschlagen` ohne Wartezeit (ADR-0019). Die Wartezeit erscheint mit dem nächsten Versuch.

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Der Auftrag verlangt, dass wiederholte Fehlversuche gebremst werden. Heute kann jeder im LAN beliebig oft raten, und jeder Versuch kostet einen Hash. Zählt kanbanE je Benutzer und vor dem Hash, kostet ein Name höchstens 5 Prüfungen je Wartezeit, auch bei gleichzeitigen Anfragen. Die wachsende Wartezeit macht Raten über Stunden unwirtschaftlich: Ab dem 10. Fehlversuch bleiben 4 Versuche je Stunde. Weil die Bremse an der Identität hängt und unbekannte Namen gleich behandelt, hilft weder eine andere Schreibweise noch ein Blick auf die Antwort. Der Prüfplatz ist der zweite Hebel: Die Sperre schützt ein Konto, nicht den Rechner, und erst die Obergrenze gleichzeitiger Prüfungen hält eine Flut mit vielen verschiedenen Namen von den Antwortzeiten der Angemeldeten fern.

## Missing-Docs

- Wie `Task.WaitAsync(TimeSpan, TimeProvider)` mit einer selbst gebauten gestellten Uhr zusammenspielt (welche Zeitgeber-Methoden sie liefern muss) — im Projekt noch nicht erprobt.

## Notizen

**Verworfene Alternativen** (Optionen aus ADR-0019, dort bewertet):
- Zähler nach getippter Schreibweise: verworfen, weil `MI` und `mi␣` je 5 weitere Versuche brächten.
- Zähler je Adresse des Anrufers oder je Name und Adresse: verworfen, weil es „für `mi`“ und „andere unberührt“ verfehlt und ein Adresswechsel neue Versuche brächte.
- Zähler in der Datenbank: verworfen, weil jeder Fehlversuch eine Schreibtransaktion kostete, auch für unbekannte Namen.
- Fehlschlag nach dem Hash buchen: verworfen, weil gleichzeitige Versuche die Schwelle überholen.
- Verzögern statt Abweisen: verworfen, weil es Verbindungen offen hält und keine Wartezeit nennt.

**Außerhalb dieses Slices:** eine eigene Meldung der Wartezeit auf der Seite „Passwort ändern“ (sie zeigt bei 429 und 503 wie bei jedem Ausfall „Die Passwortänderung hat nicht geklappt. Bitte erneut versuchen.“), Entsperren durch den Superadmin, Zahlen als Einstellung der Konfiguration, Flutgrenze je Key (I0047).

**Umfang:** I0015 = 9 Bubbles: 6 Standard (~2h), 3 unklar (2–4h). Rest: 12h klar + 6–12h unklar · 0 von 9 Werten belegt, Richtwerte (ungemessen).
