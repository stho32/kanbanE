# ADR-0073: Einheitliche Fehlerform — ein Körper `{fehler}`, ein Erzeugungsort, keine Framework-Bindung an Wegen, ein Allquantor-Test über alle Wege

**Status**: Akzeptiert (Fragen 1–3 an den product-owner gelten nach Empfehlung bis zur Antwort)
**Datum**: 2026-12-11
**Entscheider**: Claude (autonom, architekt, Auftrag Director, Karte #34)
**Kontext-Anforderung**: — (Karte #34, I0034 „Einheitliche Fehlerform“, D0006 Agenten-API; Aspekt [X00004](../Architektur/Aspekte/X00004-fehlerbehandlung.md) nennt die Form seit I0001, ohne Durchsetzung)
**Erprobt durch**: nichts gebaut (Auftrag „keine Builds“); Bestand am Quelltext von `karte/34` (= `main` 267e4f2e) gelesen; Kestrel-Verhalten vor der Anwendung ist Vermutung und wird vom Test aus Entscheidung 6 belegt

## Kontext

Der Fertig-Satz der WBS: Ein Rumpf mit falschem Typ oder ein Pfadparameter `abc` statt einer GUID ergibt 400 mit `{fehler}`, nie 422, nie Klartext; 401, 403, 404, 409 und 503 kommen in derselben Form.

**Bestand** (Quelltext `KanbanE.Web`, Stand `karte/34`):

| Frage | Befund |
|---|---|
| Form | Ein Typ `Fehlerantwort(string Fehler)`, gebaut nur über `Abweisung.Merke(kontext, grund)` ([A00037](../Architektur/A00037-abweisungsprotokoll.md)); die Middleware ganz außen schreibt bei Status ≥ 400 mit gemerktem Grund genau eine Zeile `anfrage.abgewiesen`. Fünf Antworttypen tragen ein Zusatzfeld: `Wartezeitantwort` (429, `wartezeitSekunden`), `Adresskonflikt` (`slug`), `Verwendungsantwort` (Remote: `anwendungen`; Anwendung: `aufgaben`), `Stillgelegtenantwort` (`kuerzel`), `Zugangsdatenantwort` (`meldung`). |
| Model-Binding | Es gibt keines: Endpunkte nehmen `HttpContext`, `string` aus der Route und den Körper über die eine Tür `Jsonanfrage` ([ADR-0052](0052-texteingaben-haerten-json-tuer-weist-ungueltiges-unicode-vor-jedem-feldzugriff-ab-eine-einzeilerregel-im-topic-fremdtext-abtastung-ueber-jeden-weg-mit-koerper.md)); kein `ReadFromJsonAsync`, kein `[From…]`, kein `Results.UnprocessableEntity`, `Problem`, `ProblemDetails`, `UseExceptionHandler`, `UseStatusCodePages`. 422 und Klartext kommen heute nirgends vor. |
| Pfadparameter GUID | `/api/aufgaben/{guid}` ist `string`; `Aufgabenkennung.Aus` (ASCII-Hex 8-4-4-4-12) → `aufgabe.ungueltig` 400, vor jeder Datenabfrage. Erfüllt das Kriterium schon. |
| Pfadparameter Zahl | Einziger Weg mit Einschränkung: `GET /api/boards/{slug}/spalten/{id:int}/karten`. `abc` trifft die Einschränkung nicht, fällt in den Fangweg und ist 404 `weg.unbekannt`; ein Test hält das fest (`FalscheMethode.Keys.cs`, `SitzungswegeNebenDemRouting`). Die Zahl steht als `int spalteId` im Handler. |
| 401 / 403 / 409 / 503 | `Anmeldepflicht` (401 mit `WWW-Authenticate`, 403 `anmeldung.sitzung-erforderlich`, `passwort.wechsel-erforderlich`), `Herkunftspruefung` (403), `Einrichtungssperre` (409 `einrichtung.*`), Bremse und Strom (429, 503 mit `Retry-After`): alle `WriteAsJsonAsync`/`Results.Json` mit `Abweisung.Merke`. |
| 404 / 405 | Fangweg `/api/{**rest}` ([Fangweg](../../Source/KanbanE.BL/Wege/Fangweg.cs)): 404 `weg.unbekannt`, 405 `methode.nicht-erlaubt` mit `Allow`; hinter der Anmeldepflicht, damit 404 für Ausgeloggte nie ein Orakel ist. Außerhalb `/api` antwortet die Startseite für Nicht-GET 404 **ohne Körper**, statische Dateien ebenso. |
| 413 / 408 / 415 | `anfrage.zu-gross` (Prüfung vor dem Lesen und bei chunked), `anfrage.zu-langsam`, `anfrage.kein-json`; Lesefehler des Transports werden in `Jsonanfrage` zu `Koerperlesefehler` und in `Fehlerprotokoll` zu 400/408. |
| 500 | `Fehlerprotokoll`: Ausnahme vor Antwortbeginn → 500 `server.fehler`; Protokoll nur Pfad und Ausnahmeart, nie Meldung. Datenbank nicht erreichbar ist heute ebenfalls 500; einen Wartungsmodus gibt es nicht. |
| Oberfläche | Liest `antwort.inhalt.fehler` (Code → Meldung), nie mehr. Agenten der Factory ebenso. |
| API-Beschreibung | `.Fehler(status, "code | code")` je Weg; [A00063](../Architektur/A00063-beschreibungspruefung.md) hält echte Abweisungen gegen die Beschreibung. |
| Tests | `FalscheMethode.*` tastet alle Wege ab (Zeilen `api.endpunkt`) für 405, Orakel-Paare und Ausweis; Beschreibungsprüfung für Abweisungen; ADR-0052 für den Körper. Keine Prüfung sagt „jede Antwort ≥ 400 unter `/api` hat die Form“. |

**Die Lücke** ist deshalb keine fehlende Form, sondern fehlende **Durchsetzung**: Heute ist die Form Brauch in rund 25 Endpunktdateien. Drei Wege können sie brechen, ohne dass ein Test rot wird: (a) ein neuer Handler mit getyptem Parameter (`int`, `Guid`, Datensatz) — das Framework antwortet bei Bindungsfehlern selbst mit 400 **ohne Körper**, in der Umgebung `Development` wirft es stattdessen, und `Fehlerprotokoll` machte daraus 500; (b) ein Handler, der `Results.StatusCode`, `Results.Problem` o. ä. nutzt; (c) ein Fehler, der an `Abweisung.Merke` vorbei gebaut wird. Dazu kommt die Unstimmigkeit der Zahl im Pfad (404 statt 400).

## Qualitätsziele und Szenarien

1. **Eine Form für Maschinen** — Provoziert ein Aufrufer an irgendeinem Weg unter `/api` einen Fehler (fehlende oder falsche Anmeldung, falsche Methode, Pfadwert ungültig, Körper falschen Typs, abgeschnitten, zu groß, falscher Inhaltstyp, doppelter Abfragewert, Überlast), antwortet kanbanE mit einem Status aus der festen Liste `400 401 403 404 405 408 409 413 415 429 503`, `Content-Type: application/json; charset=utf-8` und einem Objekt, dessen Feld `fehler` ein Code ist. Maß: 0 Antworten 422, 0 Antworten ohne Körper (außer auf `HEAD`), 0 Klartext/HTML, 0 Antworten 5xx außer `503`, über alle Wege × alle Provokationen.
2. **Kein Abfluss über Fehler** — Weder Ausnahmeart, Meldung, Stapel, Dateisystempfad, SQL-Text noch ein eingesandter Wert erscheint im Fehlerkörper (Ausnahme: `slug` im Adresskonflikt, den der Aufrufer selbst wählte und der ohnehin die Adresse ist). Maß: Marken in Pfad, Abfrage und Körper der Proben kommen im Antwortkörper nie vor.
3. **Neue Wege fallen auf** — Ein neuer Weg, der die Form bricht, macht das Gate rot, bevor die Karte Erledigt erreicht. Maß: Mutanten unter „Konsequenzen“.
4. **Bestand bleibt lesbar** — Oberfläche und Agenten brauchen keine Änderung. Maß: kein Status und kein Code eines bestehenden Weges ändert sich außer dem einen in Entscheidung 3 (Frage 1).
5. **Kein neues Orakel** — 404 für nicht sichtbar und nicht vorhanden bleibt byte-gleich; ein Formfehler (400) hängt nur an Pfadmuster und Wert, nie an Existenz oder Recht.

## Optionen

| | A. Form schon da, nur einen Test | B. Netz am Rand (`UseStatusCodePages` unter `/api`) | C. Ausnahmen statt Ergebnis (Endpunkte werfen, eine Middleware formt) | D. Problem Details (RFC 9457) |
|---|---|---|---|---|
| Inhalt | Allquantor-Test, sonst nichts | A + Middleware, die jede leere 4xx/5xx-Antwort unter `/api` mit einem Körper füllt | alle Endpunkte werfen `Abweisungsausnahme`; eine Middleware baut Status und Körper | `application/problem+json` mit `type/title/status/detail` |
| Stärke | kein Code im Host | fängt unbekannte Framework-Pfade | ein Erzeugungsort | Norm |
| **Benannte Schwäche** | der Test fängt nur, was er provoziert; ein Framework-Pfad, den niemand probiert, bleibt offen | heute **nicht erreichbar** (Kestrel antwortet vor der Anwendung, eigene Handler antworten immer mit Körper): toter, nicht testbarer Code; verdeckt zudem das Versäumnis, den Code zu nennen (generischer Code statt Fachcode) | Umbau von ~25 Dateien; Ausnahmen für erwartete Abweisungen widersprechen [X00004](../Architektur/Aspekte/X00004-fehlerbehandlung.md) (Ergebnis in der Fachlogik, Ausnahmen nur an der Grenze) | bricht Oberfläche und Agenten (`inhalt.fehler`), zwingt zu einer zweiten Beschreibung der Codes |
| Aufwand | klein | klein | groß | groß |
| Verworfen? | nein (Teil der Wahl) | ja | ja | ja |

**Gewählt: A plus Wächter** (Entscheidungen 2 und 7): der Test beweist die Form über alle Wege, ein Start-Wächter und ein Architekturtest nehmen den Framework-Pfaden die Möglichkeit, überhaupt aufzutreten. Das Netz B bleibt nachrüstbar (zehn Zeilen), sobald der Test einen Fall findet, den ein Wächter nicht schließt.

## Entscheidung

### 1. Die Form

- Körper aller Fehler unter `/api`: JSON-Objekt, Pflichtfeld `fehler` (Zeichenkette), Muster `^[a-z0-9]+([.-][a-z0-9]+)*$`, Form `<thema>.<grund>`; der Code nennt, wenn es ein Feld gibt, das Feld (`titel.ungueltig`, `spalte.ungueltig`). **Kein** allgemeines `feld`, `details`, `meldung`, `trace`: die Oberfläche ordnet über den Code, und ein Freitext wäre ein Weg für Ausnahmetexte.
- **Zusatzfelder** nur code-gebunden und nur aus der festen Liste: `wartezeitSekunden` (429 `*.warten`), `slug` (`board.adresse-vergeben`), `anwendungen` (`remote.verwendet`), `aufgaben` (Anwendung verwendet), `kuerzel` (Stilllegung, Liste), `meldung` (Zugangsdaten im Remote; fester Text des Servers). Ein neues Zusatzfeld braucht eine Zeile in dieser Liste (Aspekt X00004) und im Test.
- Nie im Körper: Ausnahmeart, Meldung, Stapel, Pfad im Dateisystem, SQL, eingesandte Werte.
- Statusliste: `400 401 403 404 405 408 409 413 415 429 503` und `500 server.fehler` (nur für wirklich Unerwartetes, nie provozierbar durch Eingabe — Fehler der Eingabe sind nie 500). Nie `422`, nie `501/502/504`.
- `Content-Type: application/json; charset=utf-8` (was `WriteAsJsonAsync` und `Results.Json` setzen). `HEAD` trägt den Kopf, keinen Körper (Bestand). `401` trägt `WWW-Authenticate: Bearer realm="kanbanE"`; `405` trägt `Allow`; `429` und `503` tragen `Retry-After`, wo der Bestand es setzt.
- Erweiterung ist additiv (neue Codes, neue Zusatzfelder); ein bestehender Code ändert Status oder Bedeutung nie.

### 2. Wo sie erzwungen wird

Der Rand ist die bestehende Kette ganz außen: `Anfragekontext` (Zeile `anfrage.abgewiesen`) → `Fehlerprotokoll` (500, Körperlesefehler) → `Herkunftspruefung` → `Einrichtungssperre` → `Anmeldepflicht` → Endpunkte → Fangweg. Jede dieser Stellen und jeder Endpunkt baut den Fehlerkörper **nur über `Abweisung.Merke`**; das ist der eine Erzeugungsort und zugleich das Orakel des Tests. Kein zusätzliches Netz (Option B verworfen), keine Ausnahmen für Abweisungen (Option C).

### 3. Pfadparameter

- Route-Werte werden als `string` angenommen und in der Fachlogik nach einer festen Form geprüft, **vor** jeder Datenabfrage (Vorbild `Aufgabenkennung`, `Teilaufgabenkennung`): ungültige Form = 400 mit Code des Parameters, gültige Form eines nicht vorhandenen oder nicht sichtbaren Ziels = die bekannte 404 desselben Codes.
- **Die Einschränkung `{id:int}` entfällt** (Frage 1): `/spalten/abc/karten` ist dann 400 `spalte.ungueltig` (Zahl = nur ASCII-Ziffern ohne führende Null, wie `Ziffernspanne`, [X00015](../Architektur/Aspekte/X00015-abfrageparameter-lesen.md)); die Fachlogik nimmt die Spalte als Text. Folge: `GET …/spalten/abc/karten` ist 400 statt 404, und `POST …/spalten/abc/karten` ist 405 mit `Allow: GET` statt 404 (wie jeder andere Weg mit passendem Muster); die API-Beschreibung nennt `spalte.ungueltig` unter 400. Sonst gilt Frage 1 mit Nein: 404 bleibt, der Test führt `abc` als dokumentierte Ausnahme.
- Kein Weg hat danach eine Routen-Einschränkung; der Fangweg `weg.unbekannt` gilt nur noch für Pfade, deren Muster kein Weg hat.

### 4. Körper, Abfrage, Framework-Fehler

- Körper nur durch die Tür (`Jsonanfrage`, ADR-0052): Typ des Wurzelwerts oder Feldtyp falsch, abgeschnitten, ungültiges Unicode → 400 `anfrage.ungueltig` oder der Code des Felds (Bestand); falscher Inhaltstyp 415 `anfrage.kein-json`; zu groß 413 `anfrage.zu-gross` (Prüfung vor dem Lesen); zu langsam 408 `anfrage.zu-langsam`. Keine Bindung des Frameworks an Wegen: **kein Handler hat einen anderen Parameter als `HttpContext` und `string`** (und die in der Methode registrierten Dienste kommen aus dem Closure, nicht aus dem Parameter).
- Abfrage nur über `Abfragewert` ([X00015](../Architektur/Aspekte/X00015-abfrageparameter-lesen.md)): ungültig = 400 `lesen.*`.
- Umgebung fest: `WebApplication.CreateBuilder` bekommt `EnvironmentName = Production`; so gibt es weder Entwicklerfehlerseite (HTML mit Stapel) noch das Werfen der Bindung (`ThrowOnBadRequest`) in einer Entwicklungsumgebung. Das Verhalten ist dann in Test und Betrieb gleich.
- 500: bleibt `server.fehler`, ein Protokollsatz `anfrage.fehlgeschlagen` ohne Meldung. Die Datenbank ist nicht 503: ein Dauerzustand „Wartung“ gibt es nicht, und ein 503 für jeden kurzzeitigen Datenbankfehler würde Agenten zum Wiederholen verleiten, wo ein Mensch nachsehen muss (Frage 3).
- 503 bleibt auf die fünf Überlastfälle beschränkt (`anmeldung.ueberlastet`, `passwort.ueberlastet`, `vorlieben.ueberlastet`, `info.zu-schnell`, `strom.zu-viele`), je mit `Retry-After`.

### 5. Außerhalb `/api` und im Strom

- `/api/**` ist der Geltungsbereich. Startseite, statische Dateien und `//api…` bleiben, wie sie sind: unbekannte Nicht-API-Adresse mit Nicht-GET oder unbekannter Datei ist 404 **ohne Körper** (Browser-Ressource, kein Agentenweg; die Antwort ist für jeden Pfad gleich, also kein Orakel). `//api…` bleibt 404 JSON `weg.unbekannt`.
- Ereignisstrom: Fehler **vor** dem ersten Rahmen sind normale JSON-Fehler (404 `board.nicht-gefunden`, 503 `strom.zu-viele`); nach dem ersten Rahmen gibt es keinen Status mehr, das Ende ist der Schlussrahmen `zugriff.beendet` ([ADR-0068](0068-ereignisstrom-mit-key-oeffnen-per-auchmitkey-herzschlag-und-rechtepruefung-ueber-eine-ausweispruefung-ohne-vermerk-und-zwischenspeicher-widerruf-spaetestens-am-herzschlag-schlussrahmen-nur-solange-der-ausweis-lebt-letzte-nutzung-nur-beim-oeffnen.md)). Der Test prüft nur die Fehler vor dem ersten Rahmen.

### 6. Was Kestrel vor der Anwendung abweist (nicht erreichbar, dokumentiert)

Der Server lehnt manche Anfragen ab, bevor eine Middleware läuft: ungültige Anforderungszeile oder Kopfzeilen, zu lange Anforderungszeile oder Kopfsumme (Kestrel-Grenzen), nicht unterstützte Protokollversion, ungültiger `Host`, Rahmenfehler von HTTP/2. Vermutung: Status 400/431/505 **ohne Körper**, Verbindung danach geschlossen; kein Weg der Anwendung kann das ändern. Das ist die einzige zulässige Ausnahme von Ziel 1. Der Test belegt Status und leeren Körper für fünf Rohproben (Beleg im Bericht, keine Zusicherung auf einen Körper) und hält fest, dass nichts davon einen Protokolleintrag der Anwendung braucht. Ändert sich der Befund (z. B. ein Körper wird doch gesendet), wird die Zeile dieser Entscheidung nachgezogen.

### 7. Durchsetzung

- **R12 — keine fremde Fehlerform** (Architekturtest, `KanbanE.BL.Tests/Architektur`, Quelltext wie R1–R6 und R10/R11): in `KanbanE.Web` stehen `Results.Problem`, `ValidationProblem`, `UnprocessableEntity`, `Results.StatusCode(`, `TypedResults.`, `ProblemDetails`, `AddProblemDetails`, `UseExceptionHandler`, `UseStatusCodePages`, `UseDeveloperExceptionPage` nirgends; `new Fehlerantwort(` nur in `Protokoll/Abweisung.cs` und (500) `Fehlerprotokoll.cs`. Mutant: ein Handler mit `Results.UnprocessableEntity(…)` → rot.
- **Start-Wächter** `Wegmetadaten.PruefeHandlersignaturen` neben `PruefeEindeutigeFehlerstatus`: jeder Weg unter `/api` hat Handlerparameter nur vom Typ `HttpContext` und `string`; sonst wirft der Start mit dem Namen des Wegs (Exit 1, [ADR-0011](0011-start-verweigern-exit-codes-und-reihenfolge.md)). Mutant: `(HttpContext k, int seite) =>` → Start scheitert.
- **Allquantor-Test** `Fehlerformprüfung` ([A00121](../Architektur/A00121-fehlerformpruefung.md)): Prüfmenge M = Zeilen `api.endpunkt` ohne den Fangweg (gleiche Quelle wie [A00063](../Architektur/A00063-beschreibungspruefung.md) und die Abtastung der falschen Methode), mal Provokationsliste P (Pfadwerte `abc`, leer, 300 Zeichen, Nil-GUID, `%FF`; Körper `[]`, `"x"`, `123`, `null`, `{`, leer, Feld mit falschem Typ je Feld der Beispieltabelle, falscher Inhaltstyp, 16 KiB + 1; Abfrage doppelt und `abc`; Methode ohne Weg; ohne Anmeldung; Key an Sitzungsweg). Je Antwort mit Status ≥ 400 gilt: (I1) Status in der Liste aus Entscheidung 1 außer 500; (I2) `Content-Type` JSON; (I3) Körper ist Objekt, `fehler` passt zum Muster, weitere Felder nur aus der Liste; (I4) `fehler` ist gleich dem `grund` der einen Zeile `anfrage.abgewiesen` zu dieser Anfrage (Beweis, dass die Antwort über `Abweisung.Merke` lief); (I5) keine Marke der Eingabe und keine Ausnahmetexte im Körper; (I6) gleiche Provokation, gleiche Antwort. Pflichtstatus müssen gesehen werden (Positivkontrolle): 400 401 403 404 405 409 413 415 503. Mutanten: `Results.StatusCode(422)`, `int`-Parameter, `ex.Message` im Körper, `Results.Json(new Fehlerantwort(…))` ohne `Merke`, Fangweg ohne Körper → je Invariante rot.
- Byte-Gleichheit: die Orakel-Paare der Abtastung ([A00063](../Architektur/A00063-beschreibungspruefung.md), `FalscheMethode.Orakel`) bleiben unverändert; neu ein Paar je Pfadparameter: Formfehler bei vorhandenem und bei nicht vorhandenem Ziel → gleicher Status, gleicher Körper, gleiche vergleichbare Kopfzeilen.

### 8. Rückwärtsverträglichkeit

Oberfläche (`inhalt.fehler`) und Agenten sind unberührt; kein Code, kein Status, kein Zusatzfeld ändert sich außer dem Zahlfall der Spalte (Frage 1; die Oberfläche ruft den Weg nur mit Zahlen auf). Die Beschreibungsprüfung zieht den neuen Code `spalte.ungueltig` am Weg nach.

## Konsequenzen

### Testbarkeit und Betrieb

- Erster Test (Einheit, ohne Provider): Quelltextprobe R12 gegen eine Beispieldatei mit `Results.UnprocessableEntity` → Befund; `Wegmetadaten.PruefeHandlersignaturen` gegen einen Weg mit `int`-Parameter → Ausnahme mit Wegname.
- Erster Test der Abtastung (Akzeptanz): ein Weg × eine Provokation, bis alle laufen; Positivkontrolle |M| = Zahl der Zeilen `api.endpunkt` − 1.
- Betrieb: keine Konfiguration, keine neue Zeile im Protokoll (die vorhandene `anfrage.abgewiesen` ist das Orakel). Die Last: ein Durchlauf ist |M| × |P| Anfragen mit höchstens 16 KiB + 1; die Prüfung gehört nicht in die Auswahl nach Diff, sondern in die Abtastung der Wege (sie läuft, wenn `Source/KanbanE.Web/**` oder die Beispieltabelle sich ändert; Kosten unter [X00008](../Architektur/Aspekte/X00008-gate-zeit-und-testauswahl.md) prüfen).

### Pre-Mortem

| Es ist ein Monat später, gescheitert, weil … | Früh-Indikator | Gegenmaßnahme im Entwurf |
|---|---|---|
| ein neuer Weg einen `Guid`- oder `int`-Parameter nimmt und ein Entwickler es „bequemer“ findet | Start scheitert mit Wegname | Start-Wächter, R12 |
| die Abtastung schweigt, weil ein neuer Weg nicht in der Beispieltabelle steht | Zahl der Zeilen `api.endpunkt` ≠ Zahl der getesteten Wege | Positivkontrolle der Menge, wie in A00063 |
| ein Framework-Update bringt einen Pfad mit leerem Körper (z. B. 405 durch das Routing statt Fangweg) | Abtastung rot mit Weg und Status | Option B als nachrüstbares Netz, kein Umbau |
| die Oberfläche verlässt sich auf `404` für `spalten/abc` | Browsertest zur Spaltenliste rot | die Oberfläche ruft nur Zahlen auf; Probe in der Karte (Frage 1) |
| Zusatzfelder wachsen, bis die Form Freitext trägt | `meldung` in neuen Antworten | feste Liste, ein Eintrag je Feld und Test |

### Folgeaufgaben (Planungsstoff, keine Arbeitsliste des architekt)

- [ ] Allquantor-Test A00121 mit Provokationsliste, Pflichtstatus und Rohproben der Kestrel-Abweisungen
- [ ] R12 und Start-Wächter; `EnvironmentName = Production`
- [ ] Spalte als Text, 400 `spalte.ungueltig`, `Fehler(400, …)` am Weg, Test `SitzungswegeNebenDemRouting` anpassen (nur wenn Frage 1 = ja)
- [ ] Liste der Zusatzfelder in X00004 und in der Beschreibungsprüfung führen

## Fragen an den product-owner (gelten nach Empfehlung bis zur Antwort)

1. Ein ungültiger Zahlwert im Pfad (`/spalten/abc/karten`) ist 400 `spalte.ungueltig` statt 404 `weg.unbekannt`? **Empfehlung: ja** — wie bei der GUID: ein Agent soll einen Tippfehler vom fehlenden Ziel unterscheiden können; das Format wird vor jeder Abfrage geprüft, also kein Orakel; Kosten: ein Test und die Beschreibung ändern sich.
2. Kein generisches Feld `feld`/`details` in der Fehlerform, der Code nennt das Feld? **Empfehlung: ja** — die Oberfläche und die Agenten ordnen heute über den Code; ein Freitextfeld lädt zum Durchreichen von Ausnahmetexten ein.
3. Datenbank nicht erreichbar bleibt 500 `server.fehler`, kein 503? **Empfehlung: ja** — 503 ist für Überlast mit `Retry-After` reserviert; ein Ausfall braucht einen Menschen, kein Wiederholen.

## Erprobt

Nichts gebaut und nichts gestartet (Auftrag ohne Builds). Gelesen: `Program.cs`, `Start/Webanwendung.cs`, `Fehlerprotokoll.cs`, `Fehlerantwort.cs`, `Jsonanfrage.cs`, `Protokoll/Abweisung.cs`, `Protokoll/Anfragekontext.cs`, `Anmeldung/Anmeldepflicht.cs`, `Einrichtung/Einrichtungssperre.cs`, `Anmeldung/Herkunftspruefung.cs`, `Wege/Fangwegendpunkt.cs`, `KanbanE.BL/Wege/Fangweg.cs`, `Startseite.cs`, `Boards/Boardleseendpunkt.cs`, `Aufgaben/Aufgabenleseendpunkt.cs`, `Api/Wegmetadaten.cs`, Beschreibungs- und Abtasttests der Akzeptanztests. **Offene Probe** (Aufgabe des Allquantor-Tests, Entscheidung 6): Status und Körper der Kestrel-Abweisungen vor der Anwendung.
