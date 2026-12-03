---
id: R00075
status: Neu
datum: 2026-12-03
---

# R00075: Zu langsamer Körper ergibt 408 an jedem Weg

## Beschreibung

Ein Aufrufer der API schickt den Körper einer Anfrage langsamer, als der Webserver es zulässt. Das kann eine stockende Verbindung sein oder ein Angreifer, der Verbindungen offen halten will. Kestrel bricht das Lesen dann nach der Schonfrist ab. Heute fangen nur 6 von 24 Wegen mit Körper diesen Abbruch selbst und antworten 408 `anfrage.zu-langsam`. An den übrigen 18 Wegen läuft die Ausnahme bis zur Fehlerkette durch: Die Antwort ist 500 `server.fehler`, und im Protokoll steht eine Zeile der Stufe Error. Dasselbe gilt für einen kaputten Transportrahmen und für einen Client, der mitten im Körper abbricht.

Künftig gilt an jedem Weg mit Körper dasselbe. Ein zu langsamer Körper ergibt 408 `anfrage.zu-langsam`, ein kaputter Rahmen 400 `anfrage.ungueltig`, und ein abgebrochener Körper schreibt keine Error-Zeile. Nie entsteht ein 500, und nichts wird geschrieben. Eine 500 im Protokoll bedeutet damit wieder nur einen echten Programmfehler.

Mitgeplant ist die Härtung der JSON-Tür aus den Reviews zu #208. Die Gate-Regel R10 nimmt `Jsonanfrage.cs` künftig nicht mehr ganz aus, und zwei tote Fänge für ein einzelnes Ersatzzeichen entfallen.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 „Weboberfläche und REST-API gleichberechtigt“ und Leitplanke 6 (Agenten über dieselbe API, stockende Netze sind dort erwartbar); Leitplanke 11 (eine Ausnahme ist Stufe Error, abgewiesene Anfragen nur mit Ursache); Leitplanke 12 (Flut: Grenzen statt Ausfall).

### Domänenbezug
- [Weg (API)](../Dokumentation/Domaenenwissen/D00052-weg-api.md)
- [API-Beschreibung](../Dokumentation/Domaenenwissen/D00053-api-beschreibung.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)
- [Protokollzeile](../Dokumentation/Domaenenwissen/D00024-protokollzeile.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)

## User Stories

### US-1
**Ein stockender Körper wird klar abgewiesen**

Als Agent `entw`, der sich als `mi` anmeldet und über ein wackliges Netz Boards anlegt, möchte ich bei einem zu langsam gesendeten Körper die Antwort 408 `anfrage.zu-langsam` statt eines Serverfehlers. So weiß ich, dass ich die Anfrage einfach erneut senden kann und nichts halb angelegt ist.

**Szenario: Körper unter der Mindestrate**
- **Gegeben** `mi` mit Sitzung und 1 Board
- **Wenn** `entw` `POST /api/boards` mit einem Körper aus 8 000 Leerzeichen und `{"titel":"Getröpfelt"}` (8 023 Bytes, angekündigt per `Content-Length`) mit 5 Bytes je Sekunde sendet
- **Dann** antwortet kanbanE 408 `{"fehler":"anfrage.zu-langsam"}` (heute 500 `server.fehler`)
- **Und** `mi` sieht weiter 1 Board

**Szenario: Derselbe Körper zügig getröpfelt**
- **Gegeben** dasselbe
- **Wenn** `entw` denselben Körper mit 1 000 Bytes je Sekunde sendet (8 023 Bytes in etwa 8 s, also nach der Schonfrist von 5 s)
- **Dann** antwortet kanbanE 201, und `mi` sieht 2 Boards, darunter „Getröpfelt“

### US-2
**Transportfehler sind keine Serverfehler**

Als Betreiber der Instanz möchte ich, dass ein kaputter Transportrahmen oder ein abgebrochener Körper nie als Serverfehler im Protokoll steht. Sonst geht ein echter Programmfehler im Rauschen unter, und ein anonymer Aufrufer könnte Error-Zeilen erzeugen, so viele er will.

**Szenario: Kaputte Chunk-Länge**
- **Gegeben** eine Instanz mit offener Einrichtung
- **Wenn** ein Aufrufer ohne Sitzung `POST /api/einrichtung/superadmin` gestückelt sendet, mit der Chunk-Länge `zz`
- **Dann** antwortet kanbanE 400 `anfrage.ungueltig` (heute 500), und die Einrichtung bleibt offen

**Szenario: Abbruch mitten im Körper**
- **Gegeben** dieselbe Instanz
- **Wenn** ein Aufrufer 100 Bytes ankündigt, 6 davon sendet und die Verbindung schließt
- **Dann** steht im Protokoll keine Zeile der Stufe Error (heute Error `anfrage.fehlgeschlagen ausnahme=ConnectionResetException`)

### US-3
**Jeder Weg verhält sich gleich, auch ein neuer**

Als Betreiber möchte ich, dass jeder Weg mit Körper, auch ein später hinzugefügter, einen zu langsamen Körper gleich beantwortet und 408 in seiner Beschreibung nennt. Ein Client soll sich auf eine einzige Regel verlassen können.

**Szenario: Abtastung über alle Wege**
- **Gegeben** jeder Weg mit Körper, jeweils in dem Zustand, in dem sein Beispielkörper angenommen würde
- **Wenn** an jeden Weg gleichzeitig ein Körper mit 5 Bytes je Sekunde gesendet wird
- **Dann** antwortet jeder Weg 408 `anfrage.zu-langsam`, keiner mit 5xx

## Funktionale Anforderungen

- Ein Körper, dessen Lesen Kestrel wegen der Mindestrate abbricht (Vorgabe von Kestrel: 240 Bytes je Sekunde nach 5 s Schonfrist; kanbanE setzt keinen eigenen Wert), ergibt an jedem Weg mit Körper 408 `anfrage.zu-langsam`, bevor eine Fachlogik schreibt.
- „Weg mit Körper“ heißt: jeder Weg mit `requestBody` in `openapi.json` (22 am Stand 64b15a9, gezählt an `BeschreibeKoerper`) und die beiden Herkunftswege `PUT` und `DELETE /api/aufgaben/{guid}/herkunft/{kürzel}:{verweis}`, die den Körper lesen, um einen nicht leeren abzuweisen. Das sind zusammen 24. Ausgenommen ist `POST /api/boards/{slug}/benutzt`, denn dieser Weg weist jeden Körper ungelesen mit 413 ab.
- Ein kaputter Transportrahmen (ungültige Chunk-Länge) ergibt 400 `anfrage.ungueltig`. Bricht der Client mitten im Körper ab, gilt das wie jeder Abbruch durch den Client: keine Antwort und keine Error-Zeile.
- Die API-Beschreibung nennt an jedem Weg mit Körper 408 `anfrage.zu-langsam`, neben 400, 413 und 415.
- Die Abweisung schreibt die Protokollzeile `anfrage.abgewiesen` mit Status und Grund, nie mit dem Körper (Leitplanke 11).
- Ein echter Programmfehler bleibt 500 `server.fehler` mit Error-Zeile.

## Nicht-funktionale Anforderungen

- Sicherheit: Mit einem langsamen oder kaputten Körper erzeugt kein Aufrufer, auch kein anonymer (`POST /api/sitzung`, `POST /api/einrichtung/superadmin`), eine 500 oder eine Error-Zeile. Die Gate-Regel R10 erkennt jede zweite Leseform in `Jsonanfrage.cs`.
- Zeit: Das Gate prüft den Mechanismus (Status, Code, Protokoll), keine Wanduhr. Die Zeit bis zur 408 legt Kestrel fest (geprobt: 5,2 s). Ein Test wartet höchstens 60 s als Budget, nie auf einen festen Zeitpunkt (`rollen/planer/zeitkriterien.md`).
- Wartbarkeit: Die Regel steht an einer Stelle der Fehlerkette. Ein neuer Weg erbt sie ohne eigenen Fang, und die Abtastung (K2) erfasst ihn über `openapi.json`.

## Akzeptanzkriterien

Je Kriterium steht in Klammern die vorgeschlagene Testebene; der entwickler nennt die gewählte im Bericht. „Heute“ heißt Stand 64b15a9 (main = `karte/218`). „Geprobt“ heißt: an einer eigenen Instanz gemessen (planer 218, Ablage `plan-218/probe-ergebnis.txt`). „Gezählt“ heißt: aus dem Quelltext begründet, nicht an einer Instanz geprobt.

### Zu langsam
- [ ] **K1** Gegeben `mi` mit Sitzung und 1 Board, wenn `POST /api/boards` mit 8 000 Leerzeichen und `{"titel":"Getröpfelt"}` (8 023 Bytes, `Content-Length`) mit 5 Bytes je Sekunde gesendet wird, dann 408 `{"fehler":"anfrage.zu-langsam"}`, und `mi` sieht 1 Board. Heute: 500 `server.fehler` nach etwa 5,8 s (#195, geprobt). Mit 1 000 Bytes je Sekunde kommt derselbe Körper nach etwa 8 s an, das liegt über der Schonfrist von 5 s und viermal über der Mindestrate von 240 Bytes je Sekunde: 201, `mi` sieht 2 Boards. Rechnung: 8 023 B ÷ 1 000 B/s ≈ 8,0 s; 8 023 B ÷ 5 B/s ≈ 1 605 s, Kestrel bricht nach der Schonfrist ab. (Akzeptanz, API-Treiber über TLS)
- [ ] **K2** Gegeben jeder Weg mit Körper (24, Definition unter „Funktionale Anforderungen“), jeweils im Zustand, in dem sein Beispielkörper aus der Beispieltabelle der Beschreibungsprüfung angenommen würde, wenn an alle 24 Wege gleichzeitig der Anfang des Beispielkörpers mit 5 Bytes je Sekunde gesendet wird (`Content-Length` 4 096), dann antwortet jeder Weg 408 `anfrage.zu-langsam` und keiner mit 5xx. Die Zahl der abgetasteten Wege ist gleich der Zahl der Wege mit `requestBody` in `openapi.json` plus 2. Diese Positivkontrolle macht einen neuen Weg ohne Probe rot. Heute antworten 18 Wege 500 (gezählt: alle außer `PUT /api/boards/{slug}/info`, `PATCH /api/aufgaben/{guid}`, `PUT` und `DELETE` Herkunft, `PUT` Recht und `POST` Kommentar; an `POST /api/einrichtung/superadmin` geprobt: 500 nach 5,2 s). Mutant „Abbildung in der Fehlerkette entfernt“ → genau diese 18 rot. (Akzeptanz, Abtastung)

### Transportfehler
- [ ] **K3** Gegeben eine Instanz mit offener Einrichtung, wenn ohne Sitzung an `POST /api/einrichtung/superadmin` gestückelt mit der Chunk-Länge `zz` gesendet wird, dann 400 `{"fehler":"anfrage.ungueltig"}`, und die Einrichtung bleibt offen (heute 500, geprobt). Kündigt ein Aufrufer dort 100 Bytes an, sendet 6 und schließt die Verbindung, dann steht keine Zeile der Stufe Error im Protokoll (heute Error `anfrage.fehlgeschlagen ausnahme=ConnectionResetException`, geprobt). Mit Sitzung von `mi` gilt beides ebenso an `POST /api/boards`, und kein Board entsteht. (Akzeptanz)

### Protokoll und Beschreibung
- [ ] **K4** Gegeben die Abweisungen aus K1 und K3, wenn das Protokoll gelesen wird, dann steht je Abweisung eine Zeile `anfrage.abgewiesen` mit `status=408 grund=anfrage.zu-langsam` bzw. `status=400 grund=anfrage.ungueltig`, ohne Körperinhalt (das Wort `Getröpfelt` steht in keiner Zeile), keine Zeile der Stufe Error und kein `anfrage.fehlgeschlagen`. Der Bestandstest für 500 `server.fehler` mit Error-Zeile bei einem echten Programmfehler (`SuperadminFestlegenTests.Wenn_beim_festlegen_etwas_unerwartetes_scheitert_dann_500_und_eine_errorzeile_mit_pfad_aber_ohne_eingabe`) bleibt grün. (Akzeptanz, Konsole und Protokolldatei)
- [ ] **K5** Gegeben `openapi.json`, wenn die Beschreibungsprüfung läuft, dann nennt jeder Weg mit `requestBody` und jeder der beiden Herkunftswege 408 `anfrage.zu-langsam`, so wie heute schon 400, 413 und 415 an jedem Weg mit `requestBody`. Heute nennen es 6 der 24 Wege (gezählt an `.Fehler(408`). (Akzeptanz, `BeschreibungspruefungTests`)

### JSON-Tür eng gefasst
- [ ] **K6** Gegeben die Gate-Regel R10 „JSON nur durch die Tür“, wenn in `Jsonanfrage.cs` eine zweite Leseform steht (Mutant: neue Hilfsmethode mit `JsonDocument.Parse(inhalt)` bzw. `Utf8JsonReader leser = new(inhalt)`), dann ist R10 rot und nennt Datei und Zeile (heute grün, weil die Datei ganz ausgenommen ist: 208-security-reviewer-2, M16/M16b). Dasselbe gilt in jeder anderen Datei für `Utf8JsonReader x = new(…)`, `new System.Text.Json.Utf8JsonReader(…)` und `JsonObject.Parse(…)`. Ausgenommen bleibt nur die eine Lesestelle des begrenzten Lesens in `Jsonanfrage.cs`. Der Bestand und die Tür-Tests bleiben grün. (Unit, `KanbanE.BL.Tests/Architektur/JsonleserTests`)

## Betroffene Verzeichnisstruktur

- Fehlerkette: `Source/KanbanE.Web/Fehlerprotokoll.cs` oder eine eigene kleine Stelle davor, unter `Anfragekontext` (Reihenfolge in `Start/Webanwendung.cs:94–103`), damit `Abweisung.Merke` in der Anfragezeile ankommt.
- Lesestelle: `Source/KanbanE.Web/Jsonanfrage.cs`; Endpunkte mit eigenem Fang: `Boards/BoardInfoEndpunkt.cs`, `Aufgaben/Aufgabenaenderungsendpunkt.cs`, `Aufgaben/Aufgabenherkunftsendpunkt.cs`, `Aufgaben/Kommentarendpunkt.cs`, `Boards/Rechteendpunkt.cs`; Beschreibung je Weg an den 24 Wegen (`.Fehler(408, "anfrage.zu-langsam")`).
- BL: `Source/KanbanE.BL/Boards/Rechte/Verwaltung/Stufeneingabe.cs`.
- Tests: `Source/KanbanE.AcceptanceTests/Testfaelle/Api/` (neuer Testfall „Körper zu langsam“), `Treiber/ApiTreiber.cs` (Senden mit Rate, Rahmen und Abbruch), `Testsprache/Api/Beschreibungspruefung*.cs`, `Source/KanbanE.BL.Tests/Architektur/JsonleserTests.cs`, `Source/KanbanE.BL.Tests/Boards/Rechte/StufeneingabeTests.cs`.

## Technische Überlegungen

### Optionen (Pflicht, Bug-Ansätze)

| | 1 Fang je Weg | 2 Lesestelle liefert ein Ergebnis | 3 Abbildung an einer Stelle der Fehlerkette |
|---|---|---|---|
| Was | jeder der 18 Wege fängt 408 wie BoardInfo | `LiesBegrenztAsync` gibt `Gelesen \| ZuGross \| ZuLangsam` zurück, alle 20 Aufrufstellen bilden ab | eine Stelle bildet `BadHttpRequestException` 408 → 408 `anfrage.zu-langsam`, 400 → 400 `anfrage.ungueltig` ab, Abbruch durch den Client → still |
| Umfang | 18 Fänge | 20 Aufrufstellen, ein neuer Typ | 1 Stelle, 4 Fänge weniger |
| Neuer Weg | vergisst es leicht (Disziplin) | Typ zwingt zur Behandlung | erbt es ohne Zutun |
| Transportrahmen, Abbruch | je Weg ein weiterer Fang | ein weiterer Zweig im Typ | an derselben Stelle |
| Protokoll | Zeile je Weg | Zeile je Weg | die allgemeine Zeile `anfrage.abgewiesen` mit Grund |
| Risiko | Lücken wie heute | großer Diff in 20 Dateien | eine Ausnahme wird zur Abweisung, bevor etwas geschrieben ist (alle Wege lesen den Körper vor dem Schreiben, R00060) |

Empfehlung **3**: Die Regel steht an einer Stelle, deckt Transportrahmen und Abbruch mit ab und gilt für jeden künftigen Weg. Verworfen sind 1 (es wiederholt die heutige Lücke) und 2 (zwanzig Stellen für ein Verhalten, das keine Stelle unterschiedlich braucht).

### Ablauf (Vorplanung; die Bubbles entscheidet der entwickler)

1. **Treiber und roter Test zuerst** (B0760): Der Treiber sendet Kopf und Körper mit einer Rate (Bytes je Takt) über TLS und liest Statuszeile und Antwortkörper. Vorbild ist `ApiTreiber.SendeAngekuendigtenRumpfNieAsync`. K1 ist auf 64b15a9 rot (500).
2. **Abbildung in der Kette** (B0760, B0761)
   - 2.1 `BadHttpRequestException` mit 408 → `Abweisung.Merke(kontext, "anfrage.zu-langsam")` und 408, nur wenn die Antwort noch nicht begonnen hat.
   - 2.2 `BadHttpRequestException` mit 400 → `anfrage.ungueltig` und 400.
   - 2.3 Abbruch durch den Client (`ConnectionResetException` bzw. `IOException` bei gesetztem `RequestAborted`) → still, wie heute `OperationCanceledException`.
   - 2.4 `Jsonanfrage` fängt weiter nur 413.
3. **Eigene Fänge und Beschreibung** (B0762): Die 408-Fänge in BoardInfo, Aufgabenänderung, Herkunft und Kommentar entfallen. Die Abbildung von `Rechteendpunkt.LiesKoerperAsync` bleibt, weil der Rechte-Weg den Körper erst im Interactor nach der Rechteprüfung liest (`Rohkoerper`, eigene Zeile mit `boardId`). An jedem der 24 Wege steht `.Fehler(408, "anfrage.zu-langsam")`, und die Beschreibungsprüfung verlangt 408 neben 400, 413 und 415.
4. **Abtastung** (B0763): Alle 24 Wege werden gleichzeitig getröpfelt (`Task.WhenAll`), damit die Probe etwa eine Schonfrist dauert statt 24. Grundlage sind Beispieltabelle und Zustände aus `Beschreibungspruefung.Pflichtfelder.cs` (`Koerperproben`); die Herkunftswege kommen benannt dazu.
5. **R10 eng** (B0764): Die Ausnahme für `Jsonanfrage.cs` gilt nur für die eine Fundstelle des begrenzten Lesens (`Body.ReadAtLeastAsync`), nicht für die ganze Datei. Das Muster wird um `Utf8JsonReader x = new(`, `new System.Text.Json.Utf8JsonReader` und `JsonObject.Parse` ergänzt, je mit Testfall in `R10_die_Pruefung_erkennt_einen_eigenen_Koerperleser`.
6. **Toter Fang** (B0765): `Jsonanfrage.Textfeld` verliert `catch (InvalidOperationException)`, denn hinter der Tür kann `GetString` nicht mehr werfen (208-code-reviewer-1). `Stufeneingabe.Lies` prüft mit `Jsonkoerper.IstTextgueltig` statt `Utf8.IsValid`, und der Fang entfällt. Ein Unit-Test `Stufeneingabe.Lies` mit `{"stufe":"\ud800"}` → `anfrage.ungueltig` bleibt grün; der Mutant „ohne Prüfung“ wirft und wird rot.

### Grobentwurf

- Abbildung der Transportfehler (Integration in der Middleware-Kette, fängt): kein neuer öffentlicher Typ; ein Zweig in `Fehlerprotokoll.Setze` oder eine eigene `Transportfehler.Setze(IApplicationBuilder)` zwischen `Anfragekontext` und `Fehlerprotokoll`.
- Adapter-Verhalten an der Systemgrenze, kein Interactor: Der Transport liegt vor jedem Interactor. Die Kriterien laufen deshalb als Akzeptanztests gegen das echte Programm (Kestrel ist der Prüfling), nicht gegen einen Interactor.

### Änderungen an bestehenden Klassen

- `Fehlerprotokoll` (oder neue Stelle davor): Fänge für 408, 400 und den Abbruch.
- 4 Endpunkte: der eigene 408-Fang entfällt. Herkunft, Aufgabenänderung und Kommentar verlieren auch ihren 400-Fang (dort schon `anfrage.ungueltig`), weil die Kette ihn übernimmt. Die eigene Zeile `board.info-abgewiesen` bzw. `aufgabe.*-abgewiesen` für diese beiden Gründe entfällt zugunsten von `anfrage.abgewiesen`.
- 24 Wegbeschreibungen: `.Fehler(408, "anfrage.zu-langsam")`.
- `Jsonanfrage.Textfeld`, `Stufeneingabe.Lies`: der tote Fang entfällt.
- `JsonleserTests`: Ausnahme je Fundstelle, Muster erweitert.

## Tests

- **Unit**: `JsonleserTests` (K6, neue Testfälle für die drei Formen und Mutanten M16/M16b), `StufeneingabeTests` (Ersatzzeichen ohne Fang).
- **Integration**: keine eigene. Der Transport ist nur am echten Programm prüfbar.
- **Akzeptanz (API-Treiber)**: K1, K3, K4 an zwei Wegen, K2 als Abtastung, K5 in `BeschreibungspruefungTests`. Der Bestandstest `BoardInfoApiTests.Wenn_der_Rumpf_nie_ankommt_…` erwartet statt `board.info-abgewiesen` künftig `anfrage.abgewiesen grund=anfrage.zu-langsam`.
- **E2E (Browser)**: keine. Die Oberfläche sendet kleine Körper in einem Stück, und kein Hot Path ist betroffen.
- **Rot-Beleg**: K1 und K2 sind auf 64b15a9 rot (500). K3 ist rot (500 bzw. Error-Zeile). K5 ist rot (18 Wege ohne 408). K6 ist rot mit Mutant M16b in `Jsonanfrage.cs`.

## Abhängigkeiten

- Abhängig von: I0207 / R00060 „Ungültiges Unicode an der JSON-Tür abweisen“ (auf main, Beispieltabelle und `Koerperproben`).
- Blockiert: nichts.
- Berührt: I0208 / R00061 (Beschreibungsprüfung, Abtastung (d)) und `karte/216`. Wer später merged, gleicht die Tabelle der Beschreibungsprüfung ab.

## Offene Fragen

- keine. Entschieden mit Empfehlung (Bericht 218-planer-1): Option 3; Rechte behält die eigene Abbildung; Abbruch durch den Client gilt als still (keine Antwort, keine Error-Zeile, wie `OperationCanceledException` heute).

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser ist die Probe aus #195: `POST /api/boards` mit langsamem Körper ergibt 500, an der Einrichtung geprobt nach 5,2 s. Die Ursache liegt in der Kette, nicht in einem einzelnen Weg. Kestrel wirft beim Lesen `BadHttpRequestException` (408 bzw. 400), `Jsonanfrage` fängt davon nur 413, und `Fehlerprotokoll` macht aus allem Übrigen 500 mit Error-Zeile. Wenn genau diese Ausnahmen vor `Fehlerprotokoll` zu Abweisungen werden, antwortet jeder Weg, der den Körper liest, 408 bzw. 400. Das gilt auch für einen künftigen Weg, ohne eigenen Fang. Die Anfragezeile nennt dann den Grund statt einer Ausnahme. Damit hört ein anonymer Aufrufer auf, Error-Zeilen zu erzeugen, und eine 500 im Protokoll zeigt wieder einen Programmfehler an (Leitplanke 11). Der Hebel liegt in der Kette und nicht an den Wegen, weil 18 Wege dieselbe Lücke haben. Ein Fang je Weg würde sie beim nächsten Weg wieder öffnen.

## Missing-Docs

- Kestrels Mindestrate (`MinRequestBodyDataRate`, Vorgabe 240 B/s, 5 s Schonfrist) ist im Projekt nirgends genannt. Die 35 s aus #102 („Rumpf nie geliefert“) und die 5,2–5,8 s hier lassen sich ohne diesen Wert nicht einordnen. Ein Satz in ADR-0052 oder in `Dokumentation/Bibliotheken/` würde helfen.

## Notizen

- Weiche: fehlt, nicht falsch gebaut. Kein Kriterium verlangt 408 für die 18 Wege. R00060 „kein 5xx aus Fremdtext“ meint den Inhalt des Körpers, nicht seine Lieferzeit. Deshalb eine neue Interaction I0221 und kein aus-bug.
- Herkunft: Befundkarte #218 (195-security-reviewer-1, Härtung); Bezug #102 (102-security-reviewer-2: 408 an Info nach 35 s); Härtung #208: 208-code-reviewer-1 (Sollte: toter Fang in `Textfeld`, `Stufeneingabe`), 208-security-reviewer-2 (Optional: R10 nimmt `Jsonanfrage.cs` ganz aus; Muster übersieht drei Formen).
- Eine eigene Mindestrate oder Schonfrist setzt diese Anforderung nicht. Das wäre eine Betriebsentscheidung (Leitplanke 12) und keine Fehlerbehebung.
- Umfang: I0221: 6 Bubbles · 5 klar (2 + 2 + 2 + 2 + 1, Richtwert, ungemessen) · 1 unklar (B0763, Bandbreite 2–4 h: Zustände je Weg aus der Beispieltabelle, Herkunftswege ohne Beispiel).
