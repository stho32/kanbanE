---
id: R00118
status: Neu
datum: 2026-12-11
---

# R00118: Punkt-Segmente im Pfad abweisen — `%2e%2e` trifft nie einen anderen Weg

## Beschreibung

Ein Agent oder Werkzeug, das eine Id aus Fremdtext in einen Pfad setzt (`…/spalten/<id>`, `…/rechte/<kürzel>`, `…/herkunft/<element>`), trifft heute statt des Kindes den Weg des Elternobjekts, wenn die Id `..`, `.` oder eine kodierte Form davon ist: Kestrel löst solche Segmente vor der Anwendung auf, und das Routing wählt den Elternweg **mit derselben Methode**. `DELETE /api/boards/entwicklung/spalten/%2e%2e` löschte in der Probe der Karte #75 das Board. Nach dieser Anforderung weist kanbanE jedes Rohziel mit einem Dot-Segment ab, bevor irgendein Weg gewählt wird: 400 `{"fehler":"pfad.ungueltig"}`, nichts ändert sich, die Antwort hängt an nichts außer der Anforderungszeile.

Zahlt ein auf: [Vision](R00000-vision.md) — „Mensch und Agent arbeiten gleichberechtigt … der Agent über die REST-API“ (Zielbild 1, Leitplanke 6): ein Agent, der eine fehlerhafte Id sendet, darf nie ein anderes Objekt treffen als das genannte.

### Domänenbezug
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)
- [Weg (API)](../Dokumentation/Domaenenwissen/D00052-weg-api.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Spalte](../Dokumentation/Domaenenwissen/D00003-spalte.md)
- [Administrator eines Boards](../Dokumentation/Domaenenwissen/D00009-administrator-eines-boards.md)

## User Stories

### US-1
**Eine falsche Id trifft nie das Elternobjekt**

Als Agent der Software Factory mit dem Key „factory“ von `mi`, die „Entwicklung“ administriert, möchte ich, dass ein Aufruf mit `..` oder `%2e%2e` an der Stelle einer Id abgewiesen wird, damit ein Fehler in meiner Id-Quelle nie ein Board, eine Spalte oder ein Recht löscht, das ich nicht gemeint habe.

**Szenario: Spalte `%2e%2e` löschen**
- **Gegeben** das Board „Entwicklung“ mit den Spalten 1, 2, 3 und der Key „factory“ von `mi`
- **Wenn** er `DELETE /api/boards/entwicklung/spalten/%2e%2e` sendet
- **Dann** kommt 400 `{"fehler":"pfad.ungueltig"}`
- **Und** das Board besteht über die API gelesen weiter mit denselben drei Spalten

**Szenario: Ausstieg vor `/api`**
- **Gegeben** dasselbe Board
- **Wenn** er `DELETE /x/%2e%2e/api/boards/entwicklung` sendet
- **Dann** kommt 400 `pfad.ungueltig`, und das Board besteht

**Szenario: Antwort verrät nichts über Anmeldung und Einrichtung**
- **Gegeben** eine Instanz vor der Einrichtung und eine eingerichtete Instanz
- **Wenn** `DELETE /api/boards/entwicklung/spalten/..` ohne Anmeldung, mit ungültigem Key, mit falscher Herkunft und mit der Sitzung von `mi` gesendet wird
- **Dann** sind Status und Körper aller Antworten gleich: 400 `pfad.ungueltig` (nicht 409, 401 oder 403)

### US-2
**Ids mit Punkten bleiben nutzbar**

Als Betreiber einer kanbanE-Instanz möchte ich, dass Ids und Pfade, die nur Punkte enthalten, aber kein Dot-Segment sind, wie bisher beantwortet werden, damit kein bestehender Client und kein gespeicherter Verweis bricht.

**Szenario: Punkte im längeren Segment**
- **Gegeben** das Board „Entwicklung“
- **Wenn** `DELETE /api/boards/entwicklung/spalten/...`, `…/spalten/..;` und `…/spalten/%252e%252e` gesendet werden
- **Dann** kommt je dieselbe Antwort wie vor dieser Anforderung (Stand 023949f2)

**Szenario: Herkunft mit Pfadzeichen in der Oberfläche**
- **Gegeben** an einer Aufgabe die Herkunft `kd:..` und `kd:x/../../../../benutzer/jb`
- **Wenn** der Superadmin sie im Fenster der Aufgabe entfernt und rückgängig macht
- **Dann** wirkt das genau an diesem Element, wie heute (die Oberfläche kodiert das Element, es entsteht kein Dot-Segment)

## Funktionale Anforderungen

- Jedes Rohziel (nicht nur unter `/api`), dessen Pfad ohne Abfrage ein Segment enthält, das nach einmaligem Dekodieren genau `.` oder `..` ist, wird mit 400 `{"fehler":"pfad.ungueltig"}` abgewiesen, bevor Einrichtungssperre, Herkunftsprüfung, statische Dateien, Routing und Anmeldepflicht laufen.
- Dekodiert wird je Segment einmal von links nach rechts: `%` mit zwei Hexziffern wird zum Zeichen, jedes andere `%` bleibt Zeichen. Rechenbeispiel: `%2%65%2e` → `%2e.` (drei Zeichen, kein Treffer); `%2E%2e` → `..` (Treffer); `%252e%252e` → `%2e%2e` (kein Treffer, kein zweites Dekodieren).
- Kein Treffer: leere Segmente (`//`), `\` und `%5c`, `;` (`..;`), `%2F` im Wert, Punkte in längeren Segmenten (`...`, `.a`, `a..`, `a.b`), Abfrage und Fragment (`?y=..`, `#..`).
- Je Abweisung eine Zeile `anfrage.abgewiesen` mit Grund `pfad.ungueltig` und `pfad_laenge` = Länge des Rohziels; kein Wert des Rohziels und nicht der normalisierte Pfad in der Zeile.
- `pfad.ungueltig` ist ein Randcode der API-Beschreibung (wie `herkunft.unzulaessig`), nicht je Weg.
- Außerhalb `/api` bleibt 404 ohne Körper, mit der Ausnahme Dot-Ziel: 400 mit Körper (Ergänzung zu ADR-0073 Abschnitt 5).

## Nicht-funktionale Anforderungen

- Sicherheit: kein Orakel — die Antwort hängt nur an der Anforderungszeile, nie an Anmeldung, Recht, Existenz oder Einrichtungszustand; Angriffsmatrix (security-reviewer) vor dem Bau.
- Rückwärtsverträglichkeit: jedes Ziel ohne Dot-Segment behält Status und Körper.
- Last: eine lineare Zerlegung des Rohziels je Anfrage (höchstens die Länge der Anforderungszeile, Kestrel-Grenze 8 KiB); kein Zeitkriterium.

## Akzeptanzkriterien

Fertig-Kriterium von I0244 im Wortlaut: „Gegeben das Board „Entwicklung“ mit Spalten und `mi` als dessen Administratorin, wenn `DELETE /api/boards/entwicklung/spalten/%2e%2e` (ebenso `..`, `.%2E`, `%2E.`, `%2e`, an jeder Segmentposition, auch `/x/%2e%2e/api/boards/entwicklung`) roh gesendet wird, dann antwortet kanbanE 400 `{"fehler":"pfad.ungueltig"}` und nichts hat sich geändert — mit und ohne Anmeldung, mit Key, mit falscher Herkunft und vor der Einrichtung dieselbe Antwort; `...`, `..;`, `%252e%252e`, `//` und `%5c` behalten ihr bisheriges Verhalten.“

Testebene in Klammern (Einheit = reine Funktion; Akzeptanz = Rohanfrage auf dem Socket gegen das echte Programm, weil `HttpClient` `..` vor dem Senden selbst auflöst; Architektur = Quelltexttest; E2E = Browser). Kein neuer Browser-E2E: keine sichtbare Änderung, kein Hot Path.

- [x] **K1** Gegeben „Entwicklung“ mit den Spalten 1, 2, 3 und `mi` mit Sitzung, wenn `DELETE /api/boards/entwicklung/spalten/%2e%2e` gesendet wird, dann kommt 400 `{"fehler":"pfad.ungueltig"}`, und Board und Spalten sind danach über die API gelesen unverändert (drei Spalten); ebenso für `..`, `.%2E`, `%2E.` und `DELETE /x/%2e%2e/api/boards/entwicklung`. Heute rot: das Board wird gelöscht (Probe #75). (Akzeptanz)
- [x] **K2** Gegeben die Tabelle aus ADR-0079 Abschnitt 2, wenn die Regel ein Rohziel prüft, dann sind `.`, `..`, `%2e`, `%2E`, `%2e%2e`, `%2E%2E`, `.%2e`, `%2e.`, `.%2E`, `%2E.`, `%2E%2e` an erster, mittlerer und letzter Stelle und vor `?` Treffer; `...`, `.a`, `a..`, `a.b`, `..;`, `%2e%2e%2e`, `%252e%252e`, `%2e%2e%2f`, `%2%65%2e`, `%5c..%5c`, `\..\x`, `//`, `..#f`, `/x?y=..`, `/x?%2e%2e` und das leere Ziel sind keine. (Einheit)
- [x] **K3** Gegeben die Zeilen `api.endpunkt` ohne Fangweg, wenn jeder Weg mit jedem Dot-Segment an jeder Position (jedes `{…}` ersetzt, ein angehängtes Segment, ein vorangestelltes `/x/%2e%2e/…`) in den Formen `.`, `..`, `%2e`, `%2E%2e`, `.%2E`, `%2e.` mit GET, POST, PUT, PATCH und DELETE gesendet wird, dann ist jede Antwort 400 `pfad.ungueltig`, und Boards, Spalten, Aufgaben, Rechte und Keys sind über die API gelesen vorher gleich nachher; die Zahl der Proben ist das Produkt der Mengen (fehlt ein Weg, rot). (Akzeptanz)
- [x] **K4** Gegeben K1, wenn derselbe Aufruf ohne Anmeldung, mit gültigem Key, mit ungültigem Key, mit falscher Herkunft (`Origin: https://fremd.example`) und an einer Instanz vor der Einrichtung gesendet wird, dann sind Status, Körper und Kopfzeilen (ohne `date`) byte-gleich zur Antwort mit Sitzung. (Akzeptanz)
- [x] **K5** Gegeben die Liste „kein Treffer“ aus K2, wenn sie an `DELETE /api/boards/entwicklung/spalten/<form>`, `GET /api/wer/<form>/vorlieben` und `GET /<form>` gesendet wird, dann sind Status und Körper gleich den am Ausgangsstand 023949f2 festgehaltenen Antworten. (Akzeptanz)
- [x] **K6** Gegeben eine Rohanfrage mit der Marke `zz274zz` vor einem Dot-Segment, wenn sie abgewiesen wird, dann steht genau eine Zeile `anfrage.abgewiesen status=400 grund=pfad.ungueltig` mit `pfad_laenge` gleich der Länge des Rohziels im Protokoll, und weder die Marke noch der normalisierte Pfad steht in irgendeiner Zeile. (Akzeptanz)
- [x] **K7** Gegeben die Formen aus K2, wenn sie auf dem Socket an einen Kestrel-Testhost ohne Sperre gehen, der den normalisierten Pfad zurückgibt, dann löst Kestrel genau so auf wie in ADR-0079 „Erprobt“; weicht ein Fall ab, ist der Test rot mit Hinweis auf ADR-0079. (Akzeptanz)
- [x] **K8** Gegeben `Webanwendung.BindeEndpunkteAn`, wenn die Sperre nach `UseRouting` oder nach der Einrichtungssperre eingehängt wird, dann ist die Architekturregel zur Reihenfolge (nächste freie Nummer nach R13) rot mit Datei und Zeile; heutiger Bestand mit Sperre unmittelbar nach `Fehlerprotokoll` grün. (Architektur)
- [x] **K9** Gegeben die Mutanten M1–M10 aus ADR-0079 Abschnitt 5 (nicht eingehängt; nur `..`; nur `%2e` klein; Prüfung auf `Request.Path`; ohne Mischform; nach Einrichtungssperre; Präfix `/api`; zweites Dekodieren; Abfrage mitgeprüft; Handler-Prüfung statt Sperre), wenn die Tests aus K1–K8 je gegen einen Mutanten laufen, dann ist für jeden mindestens einer rot. (Einheit, Akzeptanz, Architektur)
- [x] **K10** Gegeben die Beschreibungsprüfung, wenn sie läuft, dann führt sie `pfad.ungueltig` als Randcode und an keinem einzelnen Weg; sie bleibt grün. (Akzeptanz)
- [x] **K11** Bestandstests mit Dot-Segmenten ziehen mit, die Erwartung wird geschärft, nie gelockert: `RechteApiTests` (`%2e%2e`, `..`, `%2e`: 405 → 400 `pfad.ungueltig`; `jb%00` bleibt 400 von Kestrel), `NummernkreiseApiTests` (`/api/./nummernkreise`, `/api/%2e/nummernkreise`), `ThemaAusweisApiTests` (`/api/wer/./vorlieben`, `/api/wer/../wer/vorlieben`), `BenutzerAuflistenApiTests` (`/api/Benutzer/%2e`), `SuperadminFestlegenTests` und `AblageordnerFestlegenTests` (`GET /api/instanz/../boards`), `KommentareUeberDieApiTests`, `HerkunftAendernTests`, `TeilaufgabenUeberDieApiTests`, `TeilaufgabeAusgliedernUeberDieApiTests`, `AnmeldungInDerListeApiTests` und `Testsprache/Api/FalscheMethode.Keys.cs` erwarten an jedem Rohziel mit Dot-Segment 400 `pfad.ungueltig`; die Pfadproben in `HerkunftImBrowserTests` (O3) und `AnwendungskuerzelBrowserTests` bleiben unverändert grün (E2E, Bestand). (Akzeptanz, E2E)

## Betroffene Verzeichnisstruktur

Interactor `Pruefe(rohziel)` in `Source/KanbanE.BL/` (Themenordner nach Wahl des entwicklers, ohne ASP.NET-Typen); Middleware `Source/KanbanE.Web/Pfad/Punktsegmentsperre.cs` (A00129); `Source/KanbanE.Web/Start/Webanwendung.cs`; Architekturregel in `Source/KanbanE.BL.Tests/Architektur/`; Testfälle neben A00121 in `Source/KanbanE.AcceptanceTests/`.

## Technische Überlegungen

### Ablauf

1. Rohanfrage-Probe zuerst rot (K1)
2. Regel als reine Funktion (K2)
3. Middleware unmittelbar nach `Fehlerprotokoll.Setze`, Abweisung über `Abweisung.Merke`, Zeile mit `pfad_laenge` (K1, K6, K8, K10)
4. Abtastung, Orakel, Gegenprobe, Rohprobe, Mutanten (K3–K5, K7, K9)
5. Bestandstests schärfen (K11)

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Vorplanung** aus der WBS (B1216–B1221); welche Bubbles es werden, entscheidet der entwickler.

- B1216 Testfall Abnahme-Probe: Rohanfrage → Status, Körper, Zustand vorher/nachher
- B1217 Regel: Rohziel → Treffer ja/nein
- B1218 Sperre: `RawTarget` → Regel → 400 über `Abweisung.Merke` oder weiter
- B1219 Abtastung: Zeilen `api.endpunkt` + Beispielwerte → Rohanfragen → Befundliste
- B1220 Gegenprobe und Rohprobe: Rohanfragen → Antworten gegen Festwerte
- B1221 Bestandstests → geschärfte Erwartungen

**Einstiegsstellen:** `Webanwendung.BindeEndpunkteAn` (Reihenfolge), `Abweisung.Merke` (Erzeugungsort), Rohanfrage-Treiber der Kestrel-Rohproben aus I0034 (B1138), Prüfmenge aus B1134.

### Änderungen an bestehenden Klassen

- `Webanwendung`: ein Aufruf `Punktsegmentsperre.Setze` nach `Fehlerprotokoll.Setze`.
- Beschreibungsprüfung: Randcode `pfad.ungueltig`.
- Bestandstests nach K11.

## Tests

- **Einheit:** K2 (Regel), Teile von K9.
- **Architektur:** K8.
- **Akzeptanz:** K1, K3–K7, K10, K11 über Rohanfragen gegen das echte Programm.
- **E2E:** kein neuer; zwei bestehende Browser-Tests bleiben grün (K11).
- Jeder neue Test war einmal rot (Stand 023949f2 oder Mutant M1–M10).

## Abhängigkeiten

- Abhängig von: I0034 Einheitliche Fehlerform (grün) — Wegemenge, Prüfmenge und Rohanfrage-Treiber.
- Blockiert: —

## Offene Fragen

- An den architekt: Herkunftselement oder Anwendungskürzel, das genau `.` oder `..` lautet, ist schon heute über die API nicht erreichbar und bekommt künftig 400. Anlegen solcher Werte an der Tür verhindern? Empfehlung: ja, eigene Karte, nicht Teil dieser Anforderung (WBS „Offene Fragen“).
- HTTP/2 (Matrix P7): vermutlich derselbe Parser, der Treiber spricht nur HTTP/1.1; nicht Kriterium.

## Manuelle Vorbereitungstätigkeiten

- Angriffsmatrix (security-reviewer), klein: Zeilen P1–P7 aus ADR-0079 Abschnitt 6; Pflege der Zeile A4 in `Dokumentation/Sicherheit/Angriffsmatrix-I0034.md` (`%2e%2e` und `..` ergeben jetzt 400 `pfad.ungueltig`, vorher „400 oder Fangweg“).

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser: `DELETE …/spalten/%2e%2e` löschte in #75 das Board, weil Kestrel das Segment vor der Anwendung auflöst und das Routing den Elternweg mit derselben Methode wählt; jede Prüfung im Handler kommt zu spät, weil der Handler des Kindes nie läuft. Wenn die Sperre das Rohziel vor allen anderen Gliedern prüft (K1, K8), erreicht kein Dot-Ziel einen Weg; wenn die Abtastung jeden Weg in jeder Position und Form probt (K3), erbt jeder neue Weg den Schutz ohne eigenen Code; wenn die Gegenprobe (K5) und die Rohprobe (K7) festhalten, was nicht getroffen wird und wie Kestrel auflöst, bricht weder ein Client noch bleibt eine Lücke nach einem Kestrel-Update unbemerkt.

## Missing-Docs

- Ob der Rohanfrage-Treiber aus B1138 Methode, Kopfzeilen und Körper frei setzen kann, ist für K3/K4 zu prüfen.

## Notizen

- Verworfen (ADR-0079): Prüfung im Handler (wirkungslos), Kestrel-Schalter (gibt es nicht), nur Dokumentation (Kodieren hilft nicht), Prüfung auf `Request.Path` (schon normalisiert).
- Umfang: 1 Interaction, 6 Bubbles (gezählt, B1216–B1221); Aufwandsspalte der Bubbles 1 + 2 + 2 + 2–4 + 2 + 2–4 = 11–15 (Hypothese aus der Zählung, kein Urteil).
