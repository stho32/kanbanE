---
id: R00134
status: Neu
datum: 2026-12-13
---

# R00134: Endpunkte als Kurzform und Einzelheiten je Weg

## Beschreibung

Ein Agent, der eine Instanz ohne Vorwissen erkundet, liest mit `GET /api/endpunkte` eine **Kurzform**: je Weg nur Methode, Pfad und Zugang, ohne Freitext, damit die Liste sein Kontextbudget nicht aufzehrt. Braucht er zu einem Weg mehr, holt er mit `GET /api/endpunkte?weg=<Pfad>` die **Einzelheiten** dieses einen Pfads (Zusammenfassung, Fehlercodes, Körperschema, Abfragen je Methode) aus demselben Dokument wie `openapi.json`. Die bisherige Liste mit Zusammenfassungen bleibt als **Vollform** unter `?format=voll` erreichbar. Jede Form hat eine eigene Größengrenze, und die Kurzform trägt die Wachstumswache, die bisher an der ganzen Liste hing.

Zahlt ein auf: [Vision](R00000-vision.md) — Nutzer „Agenten, vor allem Instanzen der Software Factory“, Zielbild 1 (Weboberfläche und REST-API gleichberechtigt) und Leitplanke 6 (der Agent erkundet die API selbst). Ausbaustufe 2 von [R00016](R00016-api-beschreibung-lesen.md) API-Beschreibung lesen (WBS F0106 unter I0033).

### Domänenbezug
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Weg (API)](../Dokumentation/Domaenenwissen/D00052-weg-api.md)
- [API-Beschreibung](../Dokumentation/Domaenenwissen/D00053-api-beschreibung.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [Protokollzeile](../Dokumentation/Domaenenwissen/D00024-protokollzeile.md)

## User Stories

### US-1

**Ein Agent findet einen Weg in der Kurzform und liest seine Einzelheiten nach**

Als Agent der Software Factory, der eine Instanz zum ersten Mal sieht, möchte ich zuerst eine knappe Liste aller Wege und danach die Einzelheiten nur des Wegs lesen, den ich brauche, damit ich einen gültigen Aufruf baue, ohne 35 KB Liste oder das ganze Dokument in meinen Kontext zu laden.

**Szenario: Board anlegen in zwei Schritten**
- **Gegeben** eine eingerichtete Instanz und ein Aufruf ohne Cookie und ohne Key
- **Wenn** der Agent `GET /api/endpunkte` ruft, darin `POST /api/boards` findet und danach `GET /api/endpunkte?weg=/api/boards` ruft
- **Dann** nennt die erste Antwort je Weg nur `methode`, `pfad`, `anonym` und `zugangsgrenze` (keinen Satz Freitext) und unter `mehr`, wie er Einzelheiten, Vollform und Dokument bekommt
- **Und** die zweite Antwort nennt für `POST` die Zusammenfassung, den Körper mit dem Schema, in dem `titel` Pflicht ist, und die Fehler 400, 401, 409, 413 und 415 mit ihren Codes wie im Dokument; beide Antworten zusammen sind kleiner als 30 KB

**Szenario: Pfad, den es nicht gibt**
- **Gegeben** dieselbe Instanz
- **Wenn** der Agent `GET /api/endpunkte?weg=/api/Boards` ruft (falsche Groß-/Kleinschreibung)
- **Dann** antwortet die Instanz 404 `{fehler: "weg.unbekannt"}`, und `/api/Boards` steht nicht in der Antwort

### US-2

**Ein Agent, der die alte Liste braucht, liest die Vollform**

Als Agent der Software Factory, der alle Zusammenfassungen auf einmal braucht, möchte ich die bisherige Liste mit einem Parameter bekommen, damit nichts verloren geht, was es vorher gab.

**Szenario: Vollform**
- **Gegeben** eine eingerichtete Instanz
- **Wenn** der Agent `GET /api/endpunkte?format=voll` ruft
- **Dann** kommt die bisherige Liste `{ausweis, endpunkte}` mit `methode`, `pfad`, `anonym`, `zugangsgrenze` und `zusammenfassung` je Weg; jeder Eintrag gleicht dem Eintrag der Kurzform plus `zusammenfassung`

## Funktionale Anforderungen

- `GET /api/endpunkte` ohne Parameter und mit `?format=kurz` liefert die Kurzform `{ausweis, mehr, endpunkte}`. `ausweis` ist unverändert. `mehr` hat genau `weg`, `voll` und `dokument` mit je einem kurzen Satz zum Aufruf. Je Weg stehen `methode`, `pfad`, `anonym`, `zugangsgrenze` und, wo belegt (ab I0089), `wirkung`, `mindeststufe`, `nachtragsstufe`. Kein Feld ist `null`; ein nicht belegtes Feld fehlt. Ordnung wie bisher: ordinal nach Pfad, dann Methode.
- Regel für jedes künftige Feld: in die Kurzform kommt nur ein Feld mit endlichem Wertevorrat (Aufzählung, Zahl, Ja/Nein); Freitext steht nur in Vollform und Einzelheiten.
- `?format=voll` liefert die Vollform `{ausweis, endpunkte}`, je Weg die Felder der Kurzform plus `zusammenfassung` — Byte für Byte die Liste, die `GET /api/endpunkte` vor dieser Anforderung lieferte.
- `?weg=<Pfad>` (Pfad wie in der Liste, mit `{…}`, roh oder als `%7B…%7D`) liefert `{pfad, operationen: [{methode, anonym, zugangsgrenze, [Felder des Rechts], zusammenfassung, fehler, koerper?, abfragen?}]}`. `fehler` ist ein Objekt Status → Codes aus den Antworten des Dokuments ohne 2xx; `koerper` fehlt an Wegen ohne Körper, `abfragen` an Wegen ohne Abfrage. Quelle ist ausschließlich das einmal gebaute Dokument.
- Abfragefehler: `weg` oder `format` mehrfach, leer, `weg` länger als 256 Zeichen, `format` außer `kurz` und `voll`, `weg` zusammen mit `format` ⇒ 400 `anfrage.ungueltig`. Ein Pfad, der nicht in der Liste steht (exakt und ordinal verglichen) ⇒ 404 `weg.unbekannt`. Beide Antworten in der Fehlerform `{fehler}` ohne den Eingabewert. Unbekannte Parameternamen werden ignoriert.
- `weg`, `format`, 400 und 404 stehen im Dokument am Weg `GET /api/endpunkte`.
- Kein neuer Weg: die Zeilen `api.endpunkt` im Protokoll bleiben, wie sie sind. `GET /api/openapi.json` und `GET /api` ändern sich nicht.
- Zugang wie bisher: alle Formen ohne Anmeldung, auch bei offener Einrichtung; die Antwort hängt nur an der Abfrage, nicht an Anmeldung, Key oder `Host`.

## Nicht-funktionale Anforderungen

- **Größen** (PO #287 (2), ADR-0090 Entscheidung 7): Kurzform höchstens 24 576 Byte und höchstens halb so groß wie die Vollform; Vollform höchstens 49 152 Byte; jede Einzelheiten-Antwort höchstens 16 384 Byte. Rechenbeispiel Schwelle: 90 % von 24 576 = 22 118,4 ⇒ 22 118 Byte. Rechenbeispiel Hälfte, gemessen an der Demo vor #81: Kurzform 11 925 Byte, Vollform 34 373 Byte; 2 × 11 925 = 23 850 ≤ 34 373 ✓.
- **Wachstumswache**: misst ein Bericht des entwicklers für die Kurzform 22 118 Byte oder mehr, kommt die Karte „Kurzform kompakter“ (ADR-0090, Reserve D) vor die nächste Karte mit einem neuen Weg. Erreicht die Kurzform 24 576 oder die Vollform 49 152 Byte, ist das eine Frage an den PO; keine Grenze wird still angehoben. Jeder Bericht eines entwicklers, der einen Weg bringt, nennt beide Formen vorher → nachher. Diese Regeln lösen für `endpunkte` die Grenze 40 960 und die Schwelle 36 864 aus der Ergänzung 2026-12-13 (PO #80) von R00016 ab.
- **Performance**: alle Formen und alle Einzelheiten entstehen im selben einen Bau wie Dokument und Seite; danach kostet ein Aufruf nur Nachschlagen und Ausliefern von Bytes (gezählt an der Zeile `api.beschreibung-gebaut`, keine Wanduhr).
- **Sicherheit** (Label `sicherheit`): Die Einzelheiten zeigen nichts, was `openapi.json` nicht jedem schon zeigt (Einzelheiten ⊆ Dokument). Der Wert von `weg` ist nur Schlüssel einer Tabelle im Speicher (kein Muster, kein Teilstring, keine Datei, keine Datenbank), ist in der Länge begrenzt und steht in keiner Antwort. `Cache-Control: no-store` und `X-Content-Type-Options: nosniff` wie bisher.

## Akzeptanzkriterien

In Klammern die vorgeschlagene Testebene; die endgültige nennt der entwickler im Bericht. Alle Kriterien laufen als Akzeptanztest mit dem API-Treiber gegen das echte Programm (A00063); einen Interactor gibt es nicht, aus demselben Grund wie in R00016 (keine Fachlogik, `KanbanE.BL` kennt kein ASP.NET, ADR-0024). Kein Browser-Test: es gibt keine neue Oberfläche. **M** ist wie in R00016 die Menge der Zeilen `api.endpunkt` ohne den Fangweg, Einschränkungen entfernt; der Test zählt M aus dem Protokoll und schreibt keine Zahl fest. Die Grenzen 24 576, 22 118, 49 152 und 16 384 stehen im Test einmal als Konstanten.

### Kurzform

- [ ] Gegeben die laufende Instanz und M, wenn `GET /api/endpunkte` ohne Cookie gerufen wird, dann ist die Menge (Methode, Pfad) der Einträge gleich M in beide Richtungen; jeder Eintrag hat `methode`, `pfad`, `anonym` und `zugangsgrenze` und nur Felder aus der Positivliste `methode`, `pfad`, `anonym`, `zugangsgrenze`, `wirkung`, `mindeststufe`, `nachtragsstufe`; jeder Wert außer `pfad` hat höchstens 32 Zeichen, keiner ist `null`; die Wurzel hat genau `ausweis`, `mehr` und `endpunkte`, `ausweis` gleicht dem der Vollform, die Ordnung ist ordinal nach Pfad, dann Methode. Beispiel: `GET /api/boards` steht als `{methode: "GET", pfad: "/api/boards", anonym: "nein", zugangsgrenze: "auch-key"}`. Mutanten: ein Eintrag trägt `zusammenfassung` → rot; ein Weg fehlt → rot; ein neues Freitextfeld → rot. (Akzeptanztest, Abtastung über ganz M)
- [ ] Gegeben dieselbe Instanz, wenn `GET /api/endpunkte` und `GET /api/endpunkte?format=kurz` gerufen werden, dann sind beide Antworten Byte für Byte gleich. (Akzeptanztest)

### Vollform

- [ ] Gegeben die laufende Instanz, wenn `GET /api/endpunkte?format=voll` gerufen wird, dann bestehen alle bisherigen Prüfungen der Liste aus R00016 und I0031 in der Sache unverändert (genau die Felder `methode`, `pfad`, `anonym`, `zugangsgrenze`, `zusammenfassung`, Zusammenfassung gleich `summary` im Dokument, Wurzel genau `ausweis` und `endpunkte`), und je Weg gleicht der Eintrag dem der Kurzform plus `zusammenfassung`. Mutant: Vollform ohne `zusammenfassung` → rot. (Akzeptanztest)

### Einzelheiten je Weg

- [ ] Gegeben die laufende Instanz, M und `openapi.json`, wenn für jeden Pfad aus M `GET /api/endpunkte?weg=<Pfad>` gerufen wird, dann antwortet jeder mit 200; die Menge der Methoden gleicht den Methoden dieses Pfads in M; je Operation gleicht `zusammenfassung` dem `summary` im Dokument, `fehler` den Antworten ohne 2xx, `koerper` steht genau an Wegen mit Körper und nennt dessen Schema, `abfragen` gleicht den Abfrageparametern; jede Antwort ist höchstens 16 384 Byte groß, und keine nennt einen Pfad außerhalb M. Beispiel: `?weg=/api/boards` nennt für `POST` `fehler` mit 400 `anfrage.ungueltig | board.titel-leer | board.titel-zu-lang | board.titel-ohne-adresse`, 401, 409 `board.adresse-vergeben`, 413 und 415, und für `GET` kein `koerper`. Mutanten: `fehler` oder `koerper` fehlt → rot. (Akzeptanztest, Abtastung über alle Pfade)
- [ ] Gegeben ein Pfad mit Platzhalter, wenn `?weg=/api/boards/{slug}` einmal mit rohen Klammern und einmal als `?weg=/api/boards/%7Bslug%7D` gerufen wird, dann sind beide Antworten Byte für Byte gleich und 200. (Akzeptanztest)

### Abfragefehler ohne Spiegeln

- [ ] Gegeben die laufende Instanz, wenn `?weg=/api/Boards`, `?weg=/api/boards/` und `?weg=/api/gibt-es-nicht` gerufen werden, dann antwortet jeder Aufruf 404 `{fehler: "weg.unbekannt"}`; wenn `?weg=`, `?weg=/api/boards&weg=/api/sitzung`, `weg` mit 257 Zeichen, `?format=xml`, `?format=` und `?weg=/api/boards&format=voll` gerufen werden, dann antwortet jeder 400 `{fehler: "anfrage.ungueltig"}`. Grenze: `weg` mit genau 256 Zeichen, der nicht in der Liste steht, ergibt 404, nicht 400. (Akzeptanztest, Tabelle der Fälle)
- [ ] Gegeben die laufende Instanz, wenn `?weg=<script>x</script>` und ein Wert mit `%00` gesendet werden, dann ist die Antwort die Fehlerform (Positivkontrolle) und enthält den gesendeten Wert nicht; ein unbekannter Parameter (`?zwischenspeicher=1`) ändert die Kurzform nicht. Mutant: die Fehlerantwort gibt den Wert zurück → rot. (Akzeptanztest)

### Gleiche Antwort für jeden, einmal gebaut

- [ ] Gegeben die laufende Instanz, wenn Kurzform, `?format=voll` und `?weg=/api/boards` je ohne Anmeldung, mit Sitzung, mit Key und mit `Host: evil.example` gerufen werden, dann sind die vier Antworten je Abfrage Byte für Byte gleich, keine enthält `evil.example`, und alle tragen `Cache-Control: no-store` und `X-Content-Type-Options: nosniff`. (Akzeptanztest)
- [ ] Gegeben eine frisch gestartete Instanz, wenn 200 Aufrufe gemischt über Kurzform, Vollform, `?weg=` und Fehlerfälle kommen, dann steht genau eine Zeile `api.beschreibung-gebaut` im Protokoll, mit `anzahl` gleich der Zahl der Wege (eine, nicht 0 und nicht 200). Mutant: `?weg=` baut je Aufruf neu → rot. (Akzeptanztest)

### Größen

- [ ] Gegeben die laufende Instanz, wenn Kurzform und Vollform gelesen werden, dann gilt Kurzform ≤ 24 576 Byte, Vollform ≤ 49 152 Byte und 2 × Kurzform ≤ Vollform; Positivkontrolle Vollform > Kurzform; je Form steht eine Messzeile im Testprotokoll. (Akzeptanztest)

### Kein neuer Weg, Agent ohne Vorwissen

- [ ] Gegeben die Zeilen `api.endpunkt` vor und nach dem Bau, dann sind sie gleich; Positivkontrolle: `GET /api/endpunkte` steht darin genau einmal. (Akzeptanztest, Vergleich gegen das Orakel der Beschreibungsprüfung)
- [ ] Gegeben eine eingerichtete Instanz und ein Agent mit einem Key, der Boards anlegen darf, wenn er nur die Kurzform liest, darin `POST /api/boards` findet, `?weg=/api/boards` holt und daraus seinen Aufruf baut, dann antwortet die Instanz 201, und die beiden gelesenen Antworten sind zusammen kleiner als 30 720 Byte. (Akzeptanztest, `AlsAgentBeschreibungTests`)

## Betroffene Verzeichnisstruktur

- `Source/KanbanE.Web/ApiBeschreibung.cs`: `Beschreibungssichten` trägt Kurzform, Vollform und die Tabelle der Einzelheiten; der Weg `GET /api/endpunkte` wertet die Abfrage aus und trägt `.Abfrage`/`.Fehler`.
- `Source/KanbanE.Web/Api/`: `Wegliste.cs` (Kurzform und Vollform), neu eine pure Operation für die Einzelheiten je Pfad.
- `Source/KanbanE.AcceptanceTests/Testfaelle/Api/`, `Testsprache/Api/Beschreibungspruefung*.cs`, `Testfaelle/Agenten/AlsAgentBeschreibungTests.cs`, Treiber `BeschreibungApi.cs`.

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (F0106, B1380–B1386); welche Bubbles es beim Bauen werden, entscheidet der entwickler.

1. **Test zuerst**: Kurzform vollständig und knapp (B1380), Einzelheiten je Weg und Abfragefehler (B1381), beide rot
2. **Formen bilden**: Kurzform und Vollform (B1382), Einzelheiten je Pfad (B1383) — pure Operationen auf Wegliste bzw. Dokument
3. **Abfrage auswerten** über `Abfragewert.Aus` (B1384)
4. **Einmal bauen und je Form ausliefern** (B1385)
5. **Bestehende Prüfungen auf die Vollform stellen, Agent ohne Vorwissen** (B1386)

Kein Artboard: keine Oberfläche; die Seite `GET /api` bleibt unverändert.

### Grobentwurf

Datenfluss (Vorplanung):

- Wegliste (aus dem Dokument) → Kurzform-Bytes, Vollform-Bytes
- OpenAPI-Dokument (`JsonElement`) → Tabelle Pfad → Bytes (ordinal)
- Abfrage (`weg`, `format`) → Kurzform | Vollform | Pfad | Abfragefehler (400/404)
- erste Anfrage → ein Bau (Dokument, Kurzform, Vollform, Einzelheiten, Seite) → Bytes je Abfrage

Entscheidungen und Wächter im Einzelnen: ADR-0090 (Entscheidungen 1–9, Wächter T1–T9, Mutanten M1–M7), A00062, A00063.

### Änderungen an bestehenden Klassen

- `Beschreibungssichten`: zwei Formen der Liste und die Tabelle der Einzelheiten statt einer Liste.
- `Beschreibungspruefung`: die Zeilen, die die Liste abrufen, fragen ausdrücklich `?format=voll`; nichts wird gelockert. Die Grenze 40 960 an zwei Stellen weicht den Konstanten der Testsprache.

## Tests

Nach Skill `test-pyramide` mit der Ausnahme aus ADR-0024 wie in R00016: alle Kriterien als Akzeptanztests mit dem API-Treiber; keine Einheitstests (Testprojekte referenzieren `KanbanE.Web` nicht), kein Browser.

## Abhängigkeiten

- Abhängig von: F0105 Drei Sichten aus einem Dokument (R00016, grün auf `main`); I0031 Mit API-Key aufrufen (`zugangsgrenze`, `ausweis`, grün); ADR-0053/X00015 (`Abfragewert`).
- Blockiert: I0089 Eingeladen heißt nur sehen (#89, R00133) setzt auf die Kurzform auf; nach dem Merge dieser Anforderung ersetzt #89 sein Kriterium „unter 40 960 Byte“ durch beide Grenzen (Bericht 287-planer-1).

## Offene Fragen

- Keine. PO #287 (1)–(4) hat alle Fragen der ADR-0090 entschieden (`AI-Team/po-entscheidungen.md`).
- Lücke, bewusst hingenommen (PO #287 (4)): Leser der bisherigen Standardantwort außerhalb dieser Repositories sind nicht prüfbar; der Hinweis `mehr` und `?format=voll` sind der Ausweg.

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute liest ein Agent ohne Vorwissen zuerst die ganze Liste mit einer Zusammenfassung je Weg, rund 35 KB, nach #89 rund 38 KB; die Grenze 40 960 war fast erreicht, und jede Karte mit neuem Weg hätte sie weiter gedrückt (PO #80). Die Zusammenfassungen machen etwa zwei Drittel der Bytes aus, helfen aber nur für den einen Weg, den der Agent gerade braucht. Fehlercodes und Körperschema fehlen in der Liste ganz, dafür müsste er das 235-KB-Dokument lesen. Die Kurzform ohne Freitext senkt den Standard auf rund 12 KB (gemessen 11 925 Byte); `?weg=` liefert für einen Pfad alles, was der Agent für einen gültigen Aufruf braucht, in 0,2 bis 2,7 KB. Weil beides aus demselben einmal gebauten Dokument kommt, kann keine Form vom Dokument abweichen, und weil die Kurzform die Wachstumswache trägt, wird ihr Wachstum sichtbar, bevor es das Kontextbudget der Agenten trifft.

## Missing-Docs

- Wie das Schema des `requestBody` im Dokument steht (Verweis oder eingebettet), ist nur aus der Messung des architekt bekannt; die Scheibe übernimmt die Lesart des Dokuments.

## Notizen

**Verworfene Alternativen** (ADR-0090, PO #287):
- Vollform als Standard, Kurzform per Parameter: verfehlt das Kriterium der Karte (Kontextbudget je Agentenstart).
- Neue Interaction oder neuer Weg (`/api/endpunkte/kurz`): der Agent tut nichts Neues; ein neuer Weg vergrößerte die Liste selbst.
- `?weg=` nur mit Zusammenfassung: der Agent müsste für Fehlercodes doch das ganze Dokument lesen.
- Grenze der Liste anheben statt kürzen: verschiebt dieselbe Frage nur.
- Übergangszeit mit beiden Standards: Doppelwartung ohne bekannte Fremdleser.

**Umfang:** Kurzform und Einzelheiten je Weg (F0106) = 7 Bubbles: 5 Standard (~2h), 2 unklar (2–4h). Rest: 10h klar + 4–8h unklar · Richtwerte (ungemessen). Herkunft: Bubbles gezählt, Stunden Hypothese.
