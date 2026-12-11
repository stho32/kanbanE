# Angriffsmatrix I0077 — Klassen des Boards (`PUT /api/boards/{slug}/klassenquelle`, `POST /api/boards/{slug}/klassen`, `PUT|DELETE /api/boards/{slug}/klassen/{schluessel}`, geänderte Leser der wirksamen Liste)

**Karte**: #77 · **Anforderung**: [R00123](../../Anforderungen/R00123-klassen-des-boards.md) (US-1–US-3, Kriterien F0086–F0088) · **Grundlage**: ADR-0082, A00133, A00134, PO-Entscheidungen #77 (1)–(3), ADR-0064 (Zugangsgrenzen), ADR-0066 (Kopieren, Schreiber sperren die Boardzeile), ADR-0073 (Fehlerform), ADR-0078 (Abweisungsfolge), A00130 (Pfadwerte, `karte/276`), X00013 (fremder Text), Angriffsmatrizen I0075 (Spaltenzugang, Sperrfolge), I0084/I0086 (Duplizieren, gelöscht = unbekannt), I0101 (KL1–KL4, Klassenprüfung)
**Stand**: `karte/77` @ `ccc3590a` (vor dem Bau) · **Verfasst**: security-reviewer, Lauf 77-security-reviewer-1, 2026-12-11
**Zweck**: Abnahme für den Bau von F0086–F0088 (B1249–B1266). Jede Zeile ist ein Test, den der entwickler zuerst baut (Ebene in Klammern ist Vorschlag). **Muss** = Sicherheitsverletzung (Zugriffsgrenze umgangen, Eingabe richtet Schaden an, Geheimnis offen) oder Nutzerschaden (Datenverlust, falscher Stand, nicht bedienbar) über Oberfläche/API im normalen Betrieb oder durch einen Angreifer; **Sollte** hält nichts auf und wird keine Karte.

## Schutzziel

1. **Nur wer darf, ändert die Klassen eines Boards**: Administrator des Boards oder Superadmin, **nur mit Sitzung**, nur aus der eigenen Herkunft; jede Abweisung lässt **alle** Tabellen zeilengleich (kein Ereignis, kein Weckruf, auch `GesetztAm` der Wahlzeile unverändert).
2. **Kein Orakel über Klassen fremder Boards**: Beim Lesen (Board-Antwort, Aufgabenfenster, Klasse der Aufgabe) und beim Setzen einer Klasse an der Aufgabe tragen nur Boards bei, die der Aufrufer sehen darf. „Schlüssel nur auf einem unsichtbaren Board“ und „Schlüssel nirgends“ antworten byte-gleich. Bezeichnung und Farbe eines unsichtbaren Boards erscheinen nirgends (auch nicht im Aufgabenverlauf).
3. **Eine Wahrheit „wirksam“**: für ein Board genau eine Liste, in einer Anweisung gelesen; nie „folgt der Vorgabe“ mit eigenen Zeilen, nie „eigene“ mit halber Liste, nie eine Kopie (Duplizieren) mit dem halben Zustand.
4. **Wachstum begrenzt unter Last**: höchstens 50 Klassen je Board und 1000 Identitäten in `dbo.Klasse`, auch bei k gleichzeitigen Anlegeversuchen, auch über Duplizieren; **und** ein einzelner Administrator kann die Instanz nicht für alle anderen erschöpfen (Entscheidung E1).
5. **Pfad ist die einzige Adresse**: Board nur aus `{slug}`, Klasse nur aus `{schluessel}`; der Schlüsselwert kann nie einen anderen Weg adressieren (`..`, kodierte Punkte, Schrägstrich).
6. **Fremdtext bleibt Text**: Bezeichnung nur als Text (nie im Strom, nie im Protokoll); Farbe nur Palettenname oder `#rrggbb` — nie ein Stück CSS/HTML.
7. **Karten behalten ihre Klasse**: kein Weg dieser Karte ändert eine Karte oder ihren Verlauf (keine Löschkaskade).

## Akteure, Daten, Linien

Daten wie R00123: Vorgabe `bug` „Fehler“ (rot), `feature` „Funktion“ (blau) in dieser Reihenfolge; Board `entwicklung` ohne Wahl, darauf Karte #7 mit `risiko` (aus der Vorgabe entfernt); Boards „Betrieb“ (ohne Wahl), „Leer“ (keine), **„Geheim“** (nur `mi` sieht es; eigene Liste mit `intern` „Intern“ rot, dessen Schlüssel nur dort vorkommt); Board `archiv` (archiviert, eigene Liste), ein gelöschtes Board mit eigener Liste; Aufgabe `X1` auf „Entwicklung“ **und** „Geheim“.

| Kürzel | Wer |
|---|---|
| A0 | ohne Ausweis |
| MI | `mi`, Administratorin von „Entwicklung“, „Betrieb“, „Leer“, „Geheim“, Sitzung (Kontrolle) |
| MK | Key von `mi`, mit und ohne Cookie daneben |
| MA | Administrator nur von „Betrieb“ (fremd auf „Entwicklung“ und „Geheim“) |
| TK | `tk`, bearbeiten auf „Entwicklung“ und „Betrieb“, **kein** Recht auf „Geheim“; TKK = Key von `tk` |
| JB | `jb`, eingeladen auf „Entwicklung“ |
| AB | `ab`, kein Recht |
| SA / SAK | Superadmin ohne eigenes Recht (Sitzung) bzw. sein Key |
| X | fremde Seite im Browser von `mi` (Cookie vorhanden) |

**L1** Interactor/Repository gegen SQL Server (RCSI an, wie die Instanz) mit Uhr, aufzeichnendem Verteiler und Haken zwischen Schritten. **L2** echtes Programm über den API-Treiber (rohe Köpfe, **rohe Pfade ohne Normalisierung** — `curl --path-as-is` bzw. Socket —, roher SSE-Leser). **L3** Proxy/Webserver: nicht abgedeckt (keiner im Projekt).
**Referenz 404** = Antwort desselben Weges und Akteurs mit Slug `gibt-es-nicht` (Board) bzw. mit Klasse `gibt-es-nicht` (Aufgabe, Klasse): Status, `Content-Type`, Rumpf, alle Köpfe außer `Date` byte-gleich.
**Zeilen gleich** (bei jeder Abweisung mitprüfen): Zahl der Zeilen **aller** Tabellen (Zählung über `sys.tables`), `dbo.BoardKlassenwahl`/`dbo.BoardKlasse` des Boards inkl. Audit, `dbo.Klasse` (Zeilenzahl und `MAX(Id)` nicht gewachsen), `dbo.Aufgabe.KlasseId` aller Karten, kein Weckruf im aufzeichnenden Verteiler.

## Spalte „heute“

Alle vier Wege, beide Tabellen und die Quelle fehlen: „heute“ ist für jede Zeile mit Wirkung trivial rot und nicht geprobt (Auftrag: keine Builds). **trägt** = Bestand trägt nach Code und bleibt als Regression: `Anmeldepflicht` (Key auf Weg ohne `.AuchMitKey()` ⇒ 403 `anmeldung.sitzung-erforderlich` in der Middleware, vor Pfad und Board), `Herkunftspruefung` (fremder `Origin`/`Sec-Fetch-Site` ⇒ 403 `herkunft.unzulaessig`), `Jsonanfrage.LiesBegrenztAsync` (2 KiB vor dem Puffern, chunked, Mindestrate), `Einzeiler`/`Klassenbezeichnung` (≤ 60 UTF-16-Einheiten, NFC, keine Steuer-/Formatzeichen), `Klassenschluessel` (`\A[a-z](?:[a-z0-9-]{0,22}[a-z0-9])?\z`, nicht `none`), `Klassenfarbe` (Palettenname oder `\A#[0-9a-fA-F]{6}\z` mit Kontrastprobe, Ablage kleingeschrieben), `klassen.js` `setzeFarbe` (Palettenname oder `^#[0-9a-f]{6}$`, sonst keine Wirkung; nur `style.setProperty`). **Nach Code gelesen, nicht geprobt**: `KlassenwahlRepository.KlasseFuerBoardsAsync` und `AufgabenleseRepository.LiesFelder` lesen heute die Vorgabe für jedes Board (Kommentar „ab I0077“) und `Klassenvorgabe`-Anlegen zählt 50 unter `UPDLOCK, HOLDLOCK, INDEX(PK_Klassenvorgabe)`; eine Grenze 1000 für `dbo.Klasse` gibt es nicht (`FuegeEin` legt Identitäten unbegrenzt an).

## Kontrollpaar (zuerst grün — beweist, dass die Abweisungen messen)

| # | Variante | Akteur | Aufruf | danach | Linie | heute |
|---|---|---|---|---|---|---|
| K1 | Quelle wählen | MI | `PUT /api/boards/entwicklung/klassenquelle {"quelle":"eigene"}`, Cookie, eigener `Origin` | 200 `{quelle:"eigene", klassen:[bug,feature]}`, 1 Ereignis `klassen.quelle-gesetzt {von:vorgabe,nach:eigene}`, 1 Weckruf | L2 | rot (Weg fehlt) |
| K2 | Superadmin ohne Recht | SA | wie K1 auf „Betrieb“ | 200 mit Wirkung | L2 | rot |
| K3 | Anlegen, Ändern, Entfernen | MI | `POST …/klassen {"schluessel":"risiko","bezeichnung":"Risiko","farbe":"orange"}` → 201; `PUT …/klassen/risiko {"bezeichnung":"Wagnis","farbe":"orange"}` → 200; `DELETE …/klassen/risiko` → 204 (Körper leer) | je ein Ereignis, je ein Weckruf, Ereignis nennt `klasseId` | L2 | rot |
| K4 | Eingeladener liest | JB | `GET /api/boards/entwicklung` | `klassen` = wirksame Liste, `klassenquelle` gesetzt | L2 | rot (Feld fehlt) |
| K5 | Referenz 404 aufnehmen | je Akteur | jeder Weg mit Slug `gibt-es-nicht`; Aufgabe: `PATCH` mit Klasse `gibt-es-nicht` | Referenz je Weg und Akteur gespeichert | L2 | — |

## A — Zugang: Ausweis, Herkunft, Recht (Folge 401 → 403 Sitzung → 400 Pfad → 404 Board → 403 Recht → 415 → 413 → 400 → 404 Klasse → 409)

Jede Zeile gilt für **alle vier** Wege; nach jeder Abweisung „Zeilen gleich“.

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| A1 | ohne Ausweis | A0 | kein Cookie/`Authorization`; abgelaufenes, abgemeldetes, erfundenes Cookie | 401 `anmeldung.erforderlich` byte-gleich über alle Varianten, auch für Slug `gibt-es-nicht` und Schlüssel `..` (keine Auskunft vor dem Ausweis) | L2 | Muss | trägt (Middleware) |
| A2 | Key statt Sitzung | MK, SAK, TKK | Key von `mi` (Administratorin!); Key **plus** gültiges Cookie; Key des Superadmins; auch für Slug `gibt-es-nicht`, `archiv`, gelöschtes Board, Schlüssel `..`/`BUG`, 3-KiB-Körper | 403 `anmeldung.sitzung-erforderlich` byte-gleich, **vor** Pfad, Board, Körper (Agent darf Klassen nicht ändern — I0046) | L2 | Muss | trägt, sobald der Weg **ohne** `.AuchMitKey()` gebildet ist |
| A3 | Key bis in den Interactor | MK | `KlassenquelleSetzen`/`BoardklasseAnlegen`/`…Aendern`/`…Entfernen` direkt mit `Zugangsart.Key` | Abweisung `SitzungErforderlich`, keine Abfrage auf `dbo.Board` (Tiefenverteidigung) | L1 | Sollte | — |
| A4 | Abtastung der Zugangsgrenze | — | Abtastung A00063 über die API-Beschreibung | alle vier Wege `zugangsgrenze=sitzung`; Mutant `.AuchMitKey()` an einem Weg ⇒ rot | L2 | Muss (Kriterium, I0046) | — |
| A5 | kein Sichtrecht = unbekannt | AB, MA (auf „Geheim“) | alle Wege auf „Entwicklung“ bzw. „Geheim“, mit gültigem und ungültigem Körper, mit unbekanntem Schlüssel | 404 `board.nicht-gefunden` = Referenz 404 (Slug), unabhängig von Körper, Inhaltstyp, Schlüssel (nie `klasse.unbekannt`) | L2 | Muss (Existenzorakel) | rot |
| A6 | archiviert oder gelöscht | MI, TK, SA | `archiv` (eigene Liste), gelöschtes Board mit eigener Liste | 404 = Referenz 404 (Slug) für **jeden**, auch die Administratorin; Zeilen der eigenen Liste unverändert; nie 403/409 | L2 | Muss | rot |
| A7 | sichtbar, nicht Administrator | TK, JB | jeder Weg mit gültigem und mit unbekanntem Schlüssel, gültigem und 3-KiB-/kaputtem Körper, falschem Inhaltstyp | 403 `recht.fehlt` byte-gleich über alle Varianten (Recht vor 415/413/400/404-Klasse/409); kein Hinweis darauf, ob der Schlüssel in der Liste steht oder das Board der Vorgabe folgt | L2 | Muss | rot |
| A8 | Superadmin | SA | jeder Weg ohne Zeile in `BoardRecht` | wie MI (K2) | L2 | Muss (Kriterium) | rot |
| A9 | fremde Herkunft (CSRF) | X | Cookie von `mi` und `Origin: https://boese.example`; `Origin: null`; unlesbar; ohne `Origin` mit `Sec-Fetch-Site: cross-site`/`same-site` | 403 `herkunft.unzulaessig`, Zeilen gleich; Gegenprobe ohne `Origin` und ohne `Sec-Fetch-Site` wirkt | L2 | Muss | trägt (Middleware) |
| A10 | Methode überschreiben | X, TK | `POST …/klassen/{k}` mit `X-HTTP-Method-Override: DELETE`, `?_method=DELETE`; `GET`/`HEAD` auf `…/klassenquelle`; `PATCH` auf `…/klassen/{k}`; `POST` auf `…/klassenquelle` | nie Wirkung (404/405) | L2 | Sollte | trägt (kein Override im Projekt) |
| A11 | Recht entzogen im Fenster | MI→TK | Haken nach der Anmeldepflicht, vor der Sperre der Boardzeile: `mi` herabgestuft bzw. entzogen | 403 bzw. 404, keine Wirkung (Recht wird **unter** der Sperre der Boardzeile gelesen) | L1 Haken | Muss | — |
| A12 | Passwortpflicht | MI mit `MussPasswortAendern` | jeder Weg | 403 der Passwortpflicht, Zeilen gleich | L2 | Sollte | trägt (Middleware) |
| A13 | Folge der Abweisungen | TK, MI | TK: übergroßer Körper **und** falscher Inhaltstyp; MI: falscher Inhaltstyp **und** 3 KiB; MI: ungültige Bezeichnung **und** unbekannter Schlüssel | TK 403 (nicht 413/415); MI 415 vor 413 vor 400; ungültige Form 400 vor 404 | L2 | Sollte (Gleichlauf, kein Orakel) | — |
| A14 | Erfolgreiche Handlung durch Superadmin ändert nichts Fremdes | SA | K1–K3 auf „Entwicklung“ | nur `BoardKlassenwahl`/`BoardKlasse` von „Entwicklung“ und `dbo.Klasse` (bei neuem Schlüssel) ändern sich; `dbo.Klassenvorgabe` unverändert | L1 | Muss (Vorgabe der Instanz bleibt unberührt) | — |

## B — Pfad `{slug}` und `{schluessel}` (die Klasse der Pfadwerte)

Der neue Pfadwert trägt Benutzereingabe unter einem Weg, dessen Elternpfad `DELETE /api/boards/{slug}` (Board löschen) ist. Wird `..` normalisiert, **adressiert die Anfrage einen anderen Weg**. L2 **roh** (kein Clientcode normalisiert vorab).

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| B1 | Punktsegmente | MI | `DELETE /api/boards/entwicklung/klassen/..`, `PUT …/klassen/..`, `…/klassen/.`, `%2e%2e`, `%2E%2E`, `.%2e`, `%252e%252e`, `/klassen/../spalten/5`, `/klassen/..%2f..%2f` | **nie** wirkt ein anderer Weg: Board „Entwicklung“ und seine Spalten bleiben (`dbo.Board.GeloeschtAm` NULL, `dbo.Spalte` gleich); Antwort 400 `klasse.schluessel-ungueltig` (Wächter A00130 vor dem Routing) oder 404 — nie 204 | L2 roh | **Muss** (Datenverlust durch Pfadnormalisierung; Wächter-Zeile `{schluessel}` in A00130 — wer #77 vor #276 baut, ergänzt sie beim Zusammenführen) | rot (Weg fehlt; Zeilenform A00130 für `{schluessel}` fehlt) |
| B2 | Form des Schlüssels | MI, AB, A0 | `BUG`, `Bug`, `none`, 25 Zeichen, `-bug`, `bug-`, `1bug`, `bug.x`, `bug%20`, `bug%00`, `b%C3%BCg`, `ｂｕｇ` (Vollbreite), `bug/`, `bug%2fx`, leer (`…/klassen/`), 24 Zeichen, `b--g` | ungültig ⇒ 400 `klasse.schluessel-ungueltig`/`-reserviert` **vor jeder Abfrage** (auch für AB: kein Board-404 davor; Antwort identisch für Board `gibt-es-nicht`); gültig (24 Zeichen, `b--g`) ⇒ weiter; Schlüssel mit Leerzeichen am Ende wird nie als `bug` erkannt (BIN2-Falle, I0101 KL1) | L2 | Muss („nie ein anderer Schlüssel, nie 500“), Sollte für die Gleichheit der Antworten | trägt für die Form (`Klassenschluessel`); Weg fehlt |
| B3 | Schlüssel im Körper | MI | `POST` mit `schluessel` `Bug`, `../x`, `x y`; `PUT …/klassen/bug {"schluessel":"feature","bezeichnung":"X","farbe":"orange"}` | POST: 400 `klasse.schluessel-ungueltig`; PUT: wirkt nur der Pfad (`bug` geändert, `feature` unverändert) oder 400 — im Test festgehalten, **gleich wie `PUT /api/klassen/{schluessel}`** (Gleichlauf mit der Vorgabe) | L2 | Muss (Massenzuweisung des Schlüssels) | rot |
| B4 | Slug-Varianten | MI, TK | `/api/boards/ENTWICKLUNG/…`, Schrägstrich am Ende, `//api/…`, `%65ntwicklung`, `entwicklung%00` | dasselbe Board mit derselben Rechteprüfung oder 404 = Referenz 404; Antwort je Variante gleich der von `PUT …/titel` | L2 | Sollte | — |
| B5 | Schlüssel eines anderen Boards | MI | `PUT|DELETE /api/boards/entwicklung/klassen/intern` (nur in „Geheim“ geführt) und `…/klassen/bug` auf einem Board ohne Wahl | `intern`: 404 `klasse.unbekannt` (Liste von „Entwicklung“ führt ihn nicht), „Geheim“ unverändert; auf Board ohne Wahl: 409 `klasse.vorgabe-gilt` (Entscheidung E5) | L2 | Muss (Klasse gehört zum Board im Pfad) | rot |
| B6 | Id im Körper statt im Pfad | MI | `PUT …/klassenquelle {"quelle":"eigene","boardId":{Geheim},"slug":"geheim"}`; `POST …/klassen {…,"boardId":{Geheim},"position":0,"klasseId":1}` | nur das Board im Pfad wirkt; „Geheim“ unverändert; `Position` = Anlegereihenfolge, `KlasseId` vom Server | L2 | Muss (Massenzuweisung) | rot |

## C — Körper, Form, Fremdfelder

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| C1 | Grenze 2 KiB | MI | 2048 Byte (gültig, aufgefüllt) → wirkt; 2049 per `Content-Length` und per `chunked` | 2048: 200/201; 2049: 413 `anfrage.zu-gross`, Zeilen gleich (Grenze als Spanne, Mutanten „zu groß“, „zu klein“, „ignoriert“) | L2 roh | Muss (Kriterium) | trägt (Mechanismus) |
| C2 | Größter zulässiger Inhalt passt durch | MI | Bezeichnung 60 UTF-16-Einheiten aus Surrogatpaaren (30 Zeichen) als `😀`-Escapes (≈ 0,4 KiB); Farbe `#ff8800` | 201, 60 Einheiten gespeichert, **nie abgeschnitten** | L2 | Muss | — |
| C3 | Content-Length gelogen / langsam | A0, TK, MI | `Content-Length: 10000000` ohne Körper; 1 Byte/s tröpfelnd; `DELETE` mit Körper 3 KiB | A0/TK: 401/403 sofort ohne Lesen, `Connection: close`; MI: 413 sofort bzw. 408 nach Mindestrate; **`DELETE` liest keinen Körper** (Antwort wie ohne Körper), kein Puffer > 2049 Byte | L2 roh | Sollte (Verfügbarkeit, Muster Boardtitel) | trägt nach Code |
| C4 | Inhaltstyp | MI | kein `Content-Type`, `text/plain`, `application/x-www-form-urlencoded`, `multipart/form-data` mit gültigem JSON | 415 `anfrage.kein-json`, Zeilen gleich (schließt formularbasiertes CSRF) | L2 | Muss (Kriterium) | — |
| C5 | Quelle: Wert | MI | `"Eigene"`, `"EIGENE"`, `" eigene"`, `"eigene "`, `"eigene\u0000"`, `"x"`, `""`, fehlend, `null`, `1`, `true`, `["eigene"]`, `{"a":1}` | 400 `klasse.quelle-ungueltig` (Form) bzw. `anfrage.ungueltig`, Zeilen gleich; nur die drei Wörter klein, exakt | L2 | Muss (Kriterium) | — |
| C6 | Quelle: Übertragungsform | MI | kein JSON, Array, `null`, leerer Körper, BOM vorn, UTF-16, zwei Objekte hintereinander, `{"quelle":"eigene"}` + Müll | 400 `anfrage.ungueltig`, Zeilen gleich | L2 | Muss | — |
| C7 | Felder doppelt und fremd | MI | `{"quelle":"eigene","quelle":"vorgabe"}`; `{"bezeichnung":"A","bezeichnung":"B","farbe":"orange"}`; `{"quelle":"eigene","klassen":[{"schluessel":"x","bezeichnung":"X","farbe":"red"}]}`; `{"quelle":"keine","gesetztVon":1,"gesetztAm":"2020-01-01"}` | Fremdfelder ohne Wirkung (keine Zeile, Audit vom Server); doppeltes Feld: 400 **oder** fest „erster/letzter gewinnt“ **wie `PUT …/titel`** (Verhalten im Test festgehalten) | L2 | Muss für Fremdfelder, Sollte für doppelte Felder | — |
| C8 | Bezeichnung | MI | leer, nur Leerzeichen, 61 Einheiten, 31 Surrogatpaare, Zeilenumbruch, ` `, RLO `‮`, `⁦`, `\u0000`, einzelnes `\uD800`, `﻿` am Rand, `" Risiko "`, fehlend, `5`, `null`, `["a"]` | 400 `klasse.bezeichnung-ungueltig` bzw. gespeichert `"Risiko"`; Richtungs-/Formatzeichen nie gespeichert; **Gleichlauf**: dieselben Eingaben an `POST /api/klassen` (Vorgabe) liefern dieselbe Antwort | L2 + Allquantor über beide Wege | Muss (Fremdtext) | trägt für die Regeln; Weg fehlt |
| C9 | Eindeutigkeit der Bezeichnung | MI | „Risiko“, dann „risiko“ → 409 `klasse.bezeichnung-vergeben`; „Rísiko“, `ß`/`SS`, NFD-„é“ gegen NFC-„é“; Ändern auf die eigene Bezeichnung → 200 ohne Ereignis; auf die einer anderen Klasse → 409 | wie die Vorgabe (Kollation) — **Gleichlauf** mit `POST /api/klassen` für dieselben Paare; die Bezeichnung einer Klasse auf **einem anderen Board** ist kein Konflikt (Eindeutigkeit je Board) | L2 | Sollte | — |
| C10 | Farbe | MI | `orange` (ok); `ORANGE`, ` orange`, `orange;`, `red;background:url(//x)`, `#ff8800;x`, `#FF8800` (ok, gespeichert `#ff8800`), `#ff880`, `#ff88000`, `#ggg000`, `#٣٣٣٣٣٣` (arabisch-indische Ziffern), `#ff8800\n`, `rgb(1,2,3)`, `var(--x)`, `url(x)`, `expression(1)`, `"><svg onload=1>`, leer, fehlend, `null`, `5`; Hex ohne Kontrast | 400 `klasse.farbe-ungueltig` bzw. `klasse.farbe-kontrast`; **Gleichlauf** mit `POST /api/klassen` für jede Eingabe; gültiges Hex immer klein gespeichert | L2 | Muss (Eingabe wird CSS) | trägt für die Regeln; Weg fehlt |
| C11 | Wirkung der Form auf Folgezustand | MI | 400/409/415/413 auf jedem Weg | `BoardKlassenwahl`/`BoardKlasse`/`dbo.Klasse` unverändert, `MAX(Id)` von `dbo.Klasse` nicht gewachsen (eine abgewiesene Handlung legt keine Identität an) | L1 | Muss (Wachstum, 1000er-Grenze) | — |

## D — Zustandsmaschine und Lesen (eine Wahrheit)

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| D1 | alle neun Übergänge | MI | jedes Paar aus {vorgabe, eigene, keine} → {vorgabe, eigene, keine}, je mit leerer und mit 3-elementiger Vorgabe | Zustand wie ADR-0082 Entscheidung 2 (Tabelle als Testdaten); Wechsel = **genau ein** Ereignis `klassen.quelle-gesetzt {von,nach}` und ein Weckruf; gleiche Quelle schreibt nichts (auch `GesetztAm` unverändert, kein Ereignis); keine Karte ändert sich | L1 Tabelle | Muss (Kriterium) | rot |
| D2 | Kopie, keine Bindung | MI, SA | `eigene` gewählt, dann Vorgabe: `bug` umbenennen, `feature` entfernen, neue Klasse anlegen | eigene Liste **byte-gleich** (Bezeichnung, Farbe, Position, `KlasseId`); Wahl danach auf `vorgabe` ⇒ Änderungen der Vorgabe wirken sofort | L1 | Muss (Kriterium) | rot |
| D3 | „keine“ ist echt leer | MI, TK | `keine`; dann an einer Karte `bug` setzen (TK); Aufgabenfenster | `klassen: []`, `klassenquelle: "keine"`; Setzen ⇒ 400 `klasse.unbekannt`; keine Platzhalterzeile irgendwo (Zeilen von `dbo.BoardKlasse` = 0, Wahlzeile da) | L2 | Muss (Kriterium) | rot |
| D4 | Allquantor „vier Leser, ein Ergebnis“ | MI, TK | Abtastung über alle Boards ({ohne Wahl, eigene mit 2, eigene leer, keine}) und alle Aufgaben der Testinstanz: Board-Antwort, Klassenprüfung beim Ändern, wählbare Klassen im Fenster, Klasse der Aufgabe | gleiche Schlüsselmenge je Board; Mutant „ein Leser liest weiter die Vorgabe“ bzw. „eigener Join auf `dbo.Klassenvorgabe`“ ⇒ rot; Architekturtest „`dbo.Klassenvorgabe` nur im Topic und im einen SQL-Baustein“ | L1 Allquantor + Architekturtest | Muss (Kriterium; Folge: falsche Klasse zulässig oder verwehrt) | rot |
| D5 | Wechsel ∥ Lesen, beide Reihenfolgen | MI + beliebiger Leser | Haken im Wechsel nach dem Löschen der Zeilen / nach dem Anlegen der Wahlzeile; je 50 Läufe; Lesen unter RCSI | nie `vorgabe` mit eigenen Zeilen, nie `eigene` mit halber Liste, nie `eigene` mit Zeilen der Vorgabe-Kopie vor deren Ende | L1 Haken | Muss (Kriterium, Erster Test) | — |
| D6 | Wechsel ∥ Wechsel | MI, SA | `vorgabe→eigene` ∥ `vorgabe→keine`; `eigene→vorgabe` ∥ `eigene→keine`, beide Reihenfolgen | genau ein Endzustand ganz (der eines der beiden); beide Antworten 200 mit dem **jeweils tatsächlichen** Zustand; **kein 500/2627**, keine Wahlzeile doppelt, Ereignisse passen zur Reihe der Zustände (zwei Wechsel = zwei Ereignisse, `von` der zweiten = `nach` der ersten) | L1 Haken | Muss (Wahlzeile PK; Stand der Boardzeilen) | — |
| D7 | Wechsel ∥ Pflege | MI | Anlegen/Ändern/Entfernen ∥ `eigene→vorgabe`, `eigene→keine`, `vorgabe→eigene` | Pflege sieht die Quelle **unter der Boardsperre** (409 `klasse.vorgabe-gilt` bzw. Wirkung, nie Wirkung auf eine Liste, die schon verworfen ist); nie `BoardKlasse`-Zeilen ohne Wahlzeile (FK) | L1 Haken | Muss (falscher Stand) | — |
| D8 | Wechsel ∥ Setzen der Klasse an der Karte | MI, TK | `eigene→keine` ∥ `PATCH` Klasse `bug` | Prüfung nach altem **oder** neuem Stand ganz; die Karte behält in jedem Fall ihre Klasse (Schlüssel), nie 500 | L1 Haken | Sollte | — |
| D9 | Vorgabe wird geändert, während kopiert wird | SA, MI | `vorgabe→eigene` ∥ Superadmin entfernt `bug` bzw. legt `x` an (Haken zwischen Lesen der Vorgabe und Einfügen) | die Kopie ist **eine** Anweisung (`INSERT … SELECT`), Stand vor oder nach, nie ein Fremdschlüsselfehler (Identität bleibt) | L1 Haken | Sollte | — |
| D10 | Vorgabe-Superadmin unberührt | SA | Anlegen/Ändern/Entfernen an `/api/klassen` bei Boards mit eigener Liste | Antworten und Verhalten wie heute (Regression); Grenze 1000 siehe F | L2 | Muss (Regression) | trägt |

## E — Vereinigung über sichtbare Boards (kein Orakel über Klassen fremder Boards)

Aufgabe `X1` liegt auf „Entwicklung“ (eigene: `bug` „Defekt“, `feature`) und „Geheim“ (eigene: `intern` „Intern“, `bug` „Fehler“). Regel: Vereinigung nach Schlüssel über die Boards der Aufgabe **und** der Sicht des Aufrufers (gleiche Menge wie die Sicht der Aufgabe, I0101 KL3); gleicher Schlüssel: erstes dieser Boards in der Reihenfolge der Leseantwort gewinnt.

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| E1 | Setzen: Schlüssel nur auf unsichtbarem Board | TK | `PATCH X1` Klasse `intern` | 400 `klasse.unbekannt`, **byte-gleich** mit Klasse `gibt-es-nicht` (Referenz 404 der Aufgabe) — Status, Rumpf, Köpfe; kein Hinweis auf „Geheim“; für `mi` 200 | L2 | **Muss** (Orakel über Klassen fremder Boards, KL3) | heute trägt (nur Vorgabe, `intern` unbekannt) — **Regression nach Umbau auf die wirksame Liste** |
| E2 | Lesen: wählbare Klassen | TK | `GET /api/aufgaben/{X1}` | `klassen` = [`bug` „Defekt“, `feature`]; **kein** `intern`, kein „Fehler“, keine Farbe aus „Geheim“; MI: [`bug` „Defekt“, `feature`, `intern`] (Reihenfolge nach Leseantwort) | L2 | Muss | rot |
| E3 | Lesen: Klasse der Aufgabe | TK | `X1` trägt `intern` (von `mi` gesetzt) | Fenster und Karte zeigen `intern` als **Text ohne Farbe** (Schlüssel bleibt), **nie** „Intern“ oder die Farbe von „Geheim“ (kein Ableiten aus fremder Liste); für `mi` „Intern“ mit Farbe | L2 | Muss (Bezeichnung/Farbe eines unsichtbaren Boards) | rot |
| E4 | gleicher Schlüssel, zwei Boards | TK, MI | `bug` auf beiden Boards mit verschiedenen Bezeichnungen | TK sieht nur die Bezeichnung von „Entwicklung“ (nie die von „Geheim“, auch wenn „Geheim“ in der Leseantwort vorn stünde); MI: das erste Board der Leseantwort | L2 | Muss | rot |
| E5 | Recht kommt/geht | TK | `tk` bekommt Recht auf „Geheim“, dann verliert es; Strom offen | Wählbarkeit folgt dem **aktuellen** Recht je Anfrage; kein Zwischenspeicher über Sitzungen hinweg | L2 | Muss | — |
| E6 | archiviertes/gelöschtes Board trägt nichts bei | TK, MI | `X1` zusätzlich auf `archiv` (eigene: `alt`) und auf einem gelöschten Board | wie für ein nicht sichtbares Board nach Bestand der Sicht (KL3); die Regel im Test benannt (Entscheidung E4) | L2 | Sollte | — |
| E7 | Key liest/setzt | TKK, MK | `GET`/`PATCH X1` mit Keys | wie der Benutzer des Keys (TKK: kein `intern`; MK: mit); `PATCH` Klasse `intern` mit TKK ⇒ 400 `klasse.unbekannt` | L2 | Muss | rot |
| E8 | Superadmin | SA | `GET X1`, `PATCH` Klasse `intern` | Sicht nach der Regel des Bestands (Superadmin sieht jedes Board ⇒ `intern` wählbar) — Regel im Test benannt | L2 | Sollte | — |
| E9 | unverändert mitgeschickt | TK | `X1` mit `intern` (fremd für TK); `PATCH` Titel mit unveränderter Klasse | 200 (ADR-0048 F3: unverändert wird nicht geprüft); `PATCH` Klasse auf `intern` bei **anderer** Karte ⇒ 400 `klasse.unbekannt` | L2 | Muss (Kriterium, „fremde Klasse bleibt“) | trägt (Bestand) |
| E10 | Fehlertext | TK | 400 `klasse.unbekannt` | Antwort nennt **weder Board noch Liste** noch zulässige Schlüssel (`{fehler:code}`, ADR-0073) | L2 | Muss | trägt (Form) |
| E11 | Board-Antwort eines unsichtbaren Boards | AB, TK | `GET /api/boards/geheim` (TK: kein Recht), `GET /api/boards/{slug}/…` mit Schlüssel | 404 = Referenz 404; kein Feld `klassen`/`klassenquelle` irgendwo (Boardliste, Suche, Zuordnung) | L2 | Muss | trägt (Sicht) |
| E12 | Aufgabenverlauf | TK | Verlauf von `X1` nach `mi` setzt `intern` | Eintrag nennt `klasseId`/Schlüssel, **nie** Bezeichnung oder Farbe des unsichtbaren Boards; Auflösung nach E3 | L2 | Sollte | trägt nach Code (`Historienwerte.Klasse` speichert nur `klasseId`) |
| E13 | Leseweg „Vorgabe“ bleibt Vorgabe | A0, AB | `GET /api/klassen` | unverändert die Vorgabe der Instanz (kein Bezug auf Boards, nie eigene Listen) | L2 | Muss (Regression) | trägt |

## F — Grenzen: 50 je Board, 1000 Schlüssel global (unter Sperre, nicht umgehbar)

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| F1 | 49 → 50 → 51 | MI | 49, 50 eigene Klassen; je eine weitere | 201, dann 409 `klasse.zu-viele`; Zeilen gleich bei 409; Zahl der Datenbankanweisungen beim Anlegen bei 1, 10, 50 gleich (Zählprobe) | L1 | Muss (Kriterium) | rot |
| F2 | k gleichzeitige Anlegen bei 49 | MI, 5 Sitzungen | 5 gleichzeitige `POST` bei 49 (Haken zwischen Zählung und Einfügen) | genau **ein** 201, vier 409; nie 51 Zeilen (Mutant „Zählung vor der Sperre der Boardzeile“, „Zählung nach dem Einfügen“ ⇒ rot) | L1 Haken | **Muss** (unbegrenztes Wachstum durch Parallelität) | — |
| F3 | 999 → 1000 → 1001 Schlüssel | MI | 999 Identitäten in `dbo.Klasse`, `POST` mit **neuem** Schlüssel; bei 1000 neu/bekannt | 999: 201; 1000: neu 409 `klasse.schluessel-erschoepft`, bekannt (in der Instanz schon vorhanden, auch aus einem unsichtbaren Board oder einer entfernten Vorgabe-Klasse) 201 | L1 | Muss (Kriterium) | rot |
| F4 | gleichzeitige neue Schlüssel bei 999 | MI, MA, SA | zwei **verschiedene** neue Schlüssel (Boardadmin ∥ Boardadmin; Boardadmin ∥ Superadmin an `POST /api/klassen`) mit Haken zwischen Zählung und Einfügen; 10 gleichzeitige | genau ein 201, Rest 409; `COUNT(*)` ≤ 1000; **kein 1205/Verklemmung** an den Nutzer (Mutant „Zählung über anderen Index als den Bereichssperre-Index“, „ohne `HOLDLOCK`“ ⇒ rot) | L1 Haken | **Muss** (Grenze unter Parallelität) | — |
| F5 | abgewiesene Versuche wachsen nicht | MI | 1, 10, 30 Versuche mit 409 (Erschöpft, zu viele, vergeben, ungültig, 400-Form) | `COUNT(*)` und `MAX(Id)` von `dbo.Klasse` unverändert; kein Identity-Verbrauch durch eine abgewiesene Handlung (Prüfung **vor** dem `INSERT`, nicht Rollback) | L1 | Muss | — |
| F6 | Wiederverwendung kostet nichts | MI, MA | dieselbe Klasse `qa` auf „Entwicklung“ und „Betrieb“, gleichzeitig und nacheinander | beide 201 mit **einer** Identität (`dbo.Klasse` +1); auf „Entwicklung“ doppelt ⇒ 409 `klasse.schluessel-vergeben`; Zählung bei 1000 für `qa` erlaubt | L1 Haken | Muss (Kriterium) | — |
| F7 | Grenze gilt auch an der Vorgabe | SA | `POST /api/klassen` mit neuem Schlüssel bei 1000; mit bekanntem | 409 `klasse.schluessel-erschoepft` bzw. 201; dieselbe Sperre wie F4 | L1 | Muss (Kriterium: derselbe Schreibort) | rot |
| F8 | über Duplizieren nicht umgehbar | MI | `Entwicklung` (50 eigene) n-mal duplizieren; dann auf Kopie anlegen | `dbo.Klasse` unverändert (Kopie trägt dieselbe `KlasseId`, keine neue Identität); Kopie hat ≤ 50; Anlegen auf der Kopie 409 `klasse.zu-viele`; Duplizieren eines Boards mit eigener Liste **ohne** Recht auf die Vorlage ⇒ Abweisung wie I0084 | L1 + L2 | Muss | — |
| F9 | Bestand über der Grenze | SA | Instanz mit > 1000 Identitäten (Superadmin hat über Zeit angelegt/entfernt) | bekannte Schlüssel bleiben nutzbar, neue 409; Wechsel, Lesen, Duplizieren, Entfernen unverändert; **keine** Migration schlägt fehl | L1 | Sollte | — |
| F10 | Erschöpfung durch einen fremden Administrator | MI (eigenes Board), TK | `mi` legt auf einem **eigenen** Board in 20 Runden je 50 neue Schlüssel an und entfernt sie (jeder Benutzer kann Boards anlegen und wird dort Administrator) | **Soll-Zustand nach E1**: ein einzelner Administrator (Board/Benutzer) kann `dbo.Klasse` nicht über seinen Anteil hinaus füllen; andere Boards und der Superadmin können danach weiter neue Schlüssel einführen | L1 | **Muss** (ein Konto sperrt allen anderen das Anlegen; Entscheidung E1 vor dem Bau von B1259) | rot nach ADR-Plan (Grenze nur global) |
| F11 | Orakel der Erschöpfung | MI (eigenes Board) | bei 1000: `POST` mit Schlüssel `projekt-x` (nur auf „Geheim“ geführt) und `projekt-y` (nirgends) | 201 gegen 409 `schluessel-erschoepft` verrät, ob die Instanz `projekt-x` kennt (R00123: „bekannter Schlüssel gelingt“) — **akzeptiert**, solange F10 verhindert, dass ein einzelner Konto-Inhaber den Zustand herstellt | L1 | Sollte (Schlüssel sind Sicht der Aufgaben, kein Geheimnis; Entscheidung E1) | — |

## G — Duplizieren (Kopie trägt Quelle und Liste, nie den halben Zustand)

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| G1 | drei Zustände | MI | „Entwicklung“ (eigene, 2 Klassen), „Leer“ (keine), „Betrieb“ (ohne Wahl) duplizieren | Kopie 1: Quelle `eigene`, gleiche Liste (gleiche `KlasseId`, Bezeichnung, Farbe, `Position`); Kopie 2: `keine`, **Wahlzeile da, 0 Zeilen**; Kopie 3: **keine Wahlzeile** (folgt der Vorgabe, Superadmin ändert Vorgabe ⇒ Kopie zeigt es); Originale unverändert | L1 | Muss (Kriterium) | rot |
| G2 | Wettlauf Wechsel ∥ Duplizieren | MI | Haken im Duplizieren nach dem Lesen der Wahl und im Wechsel nach dem Löschen der Zeilen / nach dem Anlegen der Wahl; beide Reihenfolgen, je 50 Läufe | Kopie trägt **ganz** den Stand vor oder **ganz** den Stand nach dem Wechsel — nie Wahl `eigene` mit 0 Zeilen (außer „keine“-Stand), nie Zeilen ohne Wahl; **kein 1205** | L1 Haken | **Muss** (falscher Stand in der Datenbank; Kriterium) | — |
| G3 | Wettlauf Pflege ∥ Duplizieren | MI | Anlegen/Entfernen einer Klasse ∥ Duplizieren | Kopie hat den Stand vor oder nach der Handlung ganz; `Position` dicht und eindeutig; kein 2601/500 | L1 Haken | Sollte | — |
| G4 | Wächter | — | Architekturtest `Boardteile` mit Fixture, in dem `dbo.BoardKlassenwahl` und `dbo.BoardKlasse` **nicht leere Zeilen** tragen; Mutant „Eintrag in `Boardteile` fehlt“ | rot ohne Eintrag, grün mit beiden Einträgen (Wahl vor Zeilen), `BleibtBeimLoeschenWeil` benennt: Liste bleibt, unwirksam, Karten behalten Klassen | L1 Mutant | Muss (Kriterium) | rot |
| G5 | Löschen des Boards | MI | Board mit eigener Liste löschen; Slug neu vergeben (I0086) | Zeilen bleiben (unwirksam), kein Weg liefert sie mehr (A6); das **neue** Board mit gleichem Slug erbt **nichts** | L2 | Muss (Orakel/Erbschaft über Slug) | — |
| G6 | Kopie schreibt keine Fremddaten | MI | Duplizieren | `GesetztVonBenutzerId`/Audit der Kopie = Kopierer, nicht der Vorlage; keine Ereignisse der Vorlage in der Kopie | L1 | Sollte | — |

## H — Gleichzeitigkeit: Anlegen, Ändern, Entfernen, Sperrfolge

Je Reihenfolge über Haken, je 50 Wiederholungen, nie `sleep`.

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| H1 | Anlegen ∥ Anlegen, gleicher Schlüssel, ein Board | MI, MI | `qa` zweimal | ein 201, ein 409 `klasse.schluessel-vergeben`, **eine** `BoardKlasse`-Zeile, **eine** Identität | L1 Haken | Muss (Kriterium) | — |
| H2 | Anlegen ∥ Anlegen, gleicher Schlüssel, zwei Boards | MI, MA | `qa` auf „Entwicklung“ und „Betrieb“ | beide 201, **eine** Zeile in `dbo.Klasse` (kein 2627/500 am Identitäts-Insert) | L1 Haken | Muss (Kriterium) | — |
| H3 | Anlegen ∥ Anlegen, gleiche Bezeichnung | MI | „QA“ unter Schlüssel `a` und `b` | ein 201, ein 409 `klasse.bezeichnung-vergeben`, nie 500/2601 | L1 Haken | Muss | — |
| H4 | Ändern ∥ Entfernen | MI | beide Reihenfolgen | eines wirkt, das andere 404 `klasse.unbekannt` bzw. wirkt auf den Stand davor; kein 500 | L1 Haken | Sollte | — |
| H5 | zweites `DELETE` | MI | K3, dann noch einmal | 404 `klasse.unbekannt`, kein zweites Ereignis, kein Weckruf | L2 | Muss (Kriterium) | — |
| H6 | Sperrfolge Boardzeile → `dbo.Klasse` → `BoardKlasse` | MI, SA | Boardadmin legt neuen Schlüssel an ∥ Superadmin legt an `POST /api/klassen` ∥ Wechsel `vorgabe→eigene` ∥ Duplizieren | **kein Wartekreis** (kein 1205); Superadmin nimmt nie die Boardzeile, die Kopie liest die Vorgabe ohne Sperre; Test über alle Paare der vier Handlungen | L1 Haken | Sollte (Datenverlust nicht möglich, 500 selten) | — |
| H7 | Entfernen ∥ Setzen der Klasse an der Karte | MI, TK | `DELETE …/klassen/bug` ∥ `PATCH` Klasse `bug` | `PATCH` 200 (Stand vor) oder 400 `klasse.unbekannt` (Stand danach); in keinem Fall verliert die Karte die Klasse oder wird ein Verweis ohne Identität geschrieben | L1 Haken | Sollte | — |
| H8 | Mutanten der Sperre | — | Boardzeile ohne Sperre; Recht nicht unter der Sperre noch einmal; Obergrenze nach dem Einfügen gezählt; Schlüsselzählung auch bei Wiederverwendung; Zählung 1000 ohne Bereichssperre | je Mutant mindestens eine Zeile aus A11, D6, D7, F2, F4, F6 rot | L1 Mutant | Muss | — |

## I — Fremde Klasse an Karten bleibt (keine Löschkaskade)

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| I1 | Entfernen aus der Liste | MI | `DELETE …/klassen/feature` bei Karten mit `feature` | 204; **jede** Karte nennt weiter `feature` (`dbo.Aufgabe.KlasseId` aller Karten unverändert); Aufgabenverlauf unverändert, `AufgabeEreignis` nicht gewachsen; keine Karte `GeaendertAm`-berührt | L1 | **Muss** (Datenverlust: Klasse darf nie verschwinden) | rot |
| I2 | Wechsel der Quelle | MI | `eigene→vorgabe`, `eigene→keine`, `vorgabe→keine` | `KlasseId` aller Karten unverändert, Anzeige: Schlüssel als Text ohne Farbe, wo das Board ihn nicht führt | L1 | Muss | rot |
| I3 | Board löschen/archivieren | MI | siehe G5 | Karten behalten Klassen | L1 | Muss | trägt nach Code |
| I4 | Neue Klasse mit schon verwendetem Schlüssel | MI | `risiko` anlegen, nachdem Karten `risiko` ohne Farbe tragen | alle Karten mit `risiko` zeigen jetzt die Farbe des Boards (gleiche Identität); **keine** Karte wird geändert | L1 | Sollte (gewollte Folge, im Test festgehalten) | — |
| I5 | Karte setzt fremde Klasse | TK | `PATCH` Klasse `risiko` (Board führt es nicht) auf **anderer** Karte | 400 `klasse.unbekannt`; Karte unverändert | L2 | Muss (Kriterium) | trägt (Prüfung) |

## J — Fremdtext, Darstellung, Farbe als CSS

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| J1 | Bezeichnung als Text überall | MI, TK | Bezeichnung `<img src=x onerror="window.__x=1">` bzw. `"><svg onload=window.__x=1>` | Reiter „Klassen“, Rückfrage „n eigene Klassen gehen verloren“, Meldungen, Karte (Chip, `aria-label`, `title`), Aufgabenfenster, Spaltenkopf/Filter, Ansage in Live-Regionen: Text, `window.__x` undefiniert; auch bei der **Kopie** des Boards und nach Wechsel aus der Vorgabe | Browser | Muss (Kriterium) | — |
| J2 | Farbe nie CSS | MI | nur API-Eingaben nach C10 erreichen die Anzeige; zusätzlich direkt in die Datenbank gelegte Werte (`red;x`, `url(`, `#ff8800;`) in `BoardKlasse.Farbe` | Anzeige setzt **nur** `style.setProperty("--klasse-…")` mit geprüftem Wert (`farbnamen.has`, `^#[0-9a-f]{6}$`); kein `style.cssText`/`innerHTML`; ungültiger Wert ⇒ ohne Farbe, kein Skript | Browser/Modultest | Sollte (Tiefenverteidigung) | trägt (`setzeFarbe`) |
| J3 | Seite ohne Recht | TK, JB | Reiter „Klassen“; direkter Aufruf der Adresse; API ⇒ A7 | Reiter fehlt bzw. „kein Recht“ mit Weg zurück; Server weist trotzdem ab | Browser + L2 | Muss | — |
| J4 | Schlüssel/Slug aus dem Stand | MI | Fake prüft Adressen | Pfad trägt Slug und Schlüssel der angezeigten Zeile, kodiert (`encodeURIComponent`); nie Bezeichnung als Adresse | Modultest | Sollte | — |
| J5 | Seite sendet nie `..` | MI | Schlüssel aus Daten, die nach B2 nicht entstehen können (Bestand der Vorgabe) | Client kodiert und sendet nur gültige Schlüssel; Server weist trotzdem ab (B1) | Modultest | Sollte | — |

## K — Strom, Ereignis, Protokoll

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| K1 | Weckruf ohne Inhalt | MI | Quelle setzen, Anlegen „Markenwort-7Q“, Ändern in „Markenwort-8R“ (Farbe `#aa3300`), Entfernen | roher SSE-Rahmen je Art `klassen.quelle-gesetzt`/`klasse.angelegt|geaendert|entfernt`: Felder genau `id, art, board, zeit` (**ohne** Bezeichnung, Farbe, Schlüssel, `von/nach`); „Markenwort“ nirgends; Positivkontrolle: Art und Board stehen drin | L2 roh + L1 Felderliste | Muss (Kriterium) | — |
| K2 | abgewiesene und unveränderte Handlung weckt nicht | A0, MK, TK, AB, X, MI (400/404/409/413/415) | jede Abweisung aus A–C und F; gleiche Quelle, gleiche Bezeichnung/Farbe | kein Rahmen in irgendeinem Strom, nichts im aufzeichnenden Verteiler, kein Ereignis | L1 + L2 | Muss (Kriterium) | — |
| K3 | Strom nur für Sichtberechtigte | TK, AB | offene Ströme von „Entwicklung“ (TK) und „Geheim“ (AB); `mi` wechselt auf „Geheim“ | Rahmen nur im Strom des geänderten Boards und nur für Berechtigte; AB bekommt nichts über „Geheim“ | L2 | Muss | trägt nach Code |
| K4 | Weckruf erst nach dem Commit | — | Mutant: Weckruf vor dem Commit | zuhörende Sicht liest den alten Stand ⇒ Test rot | L1 Mutant | Sollte | — |
| K5 | Nachladen prüft Recht | TK, entzogen | offene Sicht von TK; `mi` entzieht TK das Recht, dann ändert die Quelle | Nachladen ⇒ 404/Ende des Stroms, nie neue Klassen nach dem Entzug | L2 | Sollte | trägt nach Code |
| K6 | Vorgabe weckt niemanden | SA | `POST|PUT|DELETE /api/klassen` | kein Weckruf (Bestand, nicht Teil von I0077) | L1 | Sollte (Regression) | trägt |
| K7 | Bezeichnung nie im Protokoll | MI, TK | „Markenwort-7Q“: Anlegen, Ändern, Abweisungen 400/403/404/409 | Protokolldatei und Konsole (Debug): `boardklasse.<art> boardId` bzw. `boardklasse.abgewiesen grund boardId`; Bezeichnung nie; Schlüssel nicht nötig; Positivkontrolle: Board-Id steht drin | L1 Protokoll | Muss (Lehre A00127: Benutzereingabe nie ins Protokoll) | — |
| K8 | 404 im Protokoll ohne Unterscheidung | AB | 404 Board bzw. nicht sichtbar | Protokollzeilen gleich | L1 | Sollte | — |
| K9 | Ereignis trägt Identität | MI | Anlegen/Ändern/Entfernen | `BoardEreignis` nennt `klasseId`; Bezeichnung/Farbe als Wert im **Board**verlauf (Leser: nur Sichtberechtigte des Boards); kein Eintrag im **Aufgaben**verlauf | L1 | Sollte | — |

## L — Verfügbarkeit und Last

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| L1 | Anweisungen je Handlung konstant | MI | Anlegen und Lesen der wirksamen Liste bei 1, 10, 50 Klassen | gleiche Zahl Datenbankanweisungen (Befehls-Zähler; keine Wanduhr) | L1 Zählprobe | Sollte (Kriterium NFA) | — |
| L2 | Nachlade-Verstärkung | MI | 50 Anlegen in Folge | jede offene Sicht lädt je Weckruf **ein** Board nach; Entprellen nach Bestand (ADR-0078 Schwäche 4, Ratenbegrenzung I0047) | Modultest | Sollte (Härtung) | — |
| L3 | Lesen kostet nicht die Vorgabe jedes Mal ohne Bezug | TK | 1000 Aufrufe `GET /api/boards/{slug}` | keine Abfrage wächst mit der Zahl **nicht sichtbarer** Boards der Aufgabe (nur sichtbare Boards gelesen) | L1 Zählprobe | Sollte | — |

## Nicht abgedeckt (bewusst)

- **Zeitmessung als Orakel** (404 fremd gegen 404 unbekannt; `klasse.unbekannt` für Schlüssel fremder Boards): nur mit zufälliger Reihenfolge und vielen Wiederholungen wertbar, auf dem Rechner unter Last wertlos; die Abfragen unterscheiden sich um eine Bedingung derselben Zeile.
- **L3**: kein Proxy im Projekt.
- **Homoglyphen** in der Bezeichnung (kyrillisches „е“): nur Administratoren vergeben Bezeichnungen, keine Rechteausweitung — Fachfrage, keine Sicherheitsgrenze.
- **Ordnen der Liste** (PO #77 (2)): kein Weg, nichts zu prüfen; die Reihenfolge ist die Anlegereihenfolge (`Position` vom Server, nie aus dem Körper — B6).
- **Klasse für mehrere Karten, Filter, Berichte nach Klasse** (I0064, I0066/I0067, I0151): lesen später dieselbe Stelle; gelten dort eigene Matrizen. Dort gilt E1–E13 (nur sichtbare Boards) wörtlich.
- **Klassen mit API-Key ändern**: ausgeschlossen (I0046), geprüft in A2–A4.
- **Rückfrage-Wortlaut und Barrierefreiheit der Seite** (F0088): Sache von Gestalter und Review, keine Sicherheitsgrenze.
- **Boardlöschung als Datenschutz** (Klassenliste einer gelöschten Instanz bleibt in der Datenbank): Entscheidung des Löschkonzepts (ADR-0071), hier nur „unwirksam und nicht lesbar“ (G5).

## Entscheidungen offen (Empfehlung gilt bis zur Antwort)

| # | Frage | Empfehlung | Begründung |
|---|---|---|---|
| E1 | **Ein Administrator kann die 1000 Schlüssel allein verbrauchen** (F10, F11): jeder Benutzer kann Boards anlegen und wird dort Administrator; `dbo.Klasse` verliert nie Zeilen (ADR-0048); 20 Runden „50 neue Schlüssel anlegen, entfernen“ füllen die Instanz, danach können alle anderen Boards und der Superadmin **keine neue Klasse** mehr einführen (nur bereits bekannte Schlüssel gelingen), und der Zustand ist über „bekannt gelingt“ ein Orakel über alle je vergebenen Schlüssel | zusätzlich zur globalen Grenze **eine Grenze für neu eingeführte Identitäten je Board**: Spalte `dbo.Klasse.ErstmalsFuerBoardId` (NULL bei Vorgabe/Bestand), beim Einführen gezählt unter derselben Bereichssperre wie die 1000 (z. B. höchstens 100 je Board, 409 `klasse.schluessel-erschoepft`); die Zahl der Boards je Benutzer begrenzt I0047. Alternative: nur die globale Grenze und die Ratenbegrenzung (I0047) — dann bleibt ein Konto mit mehreren Boards der Engpass | die PO-Begründung (Szenario 4) wird ohne Zusatz zum Hebel für Schaden: das Wachstum ist begrenzt, aber ein Konto-Inhaber kann es **allen** nehmen. Frage an den product-owner (nicht richtungsweisend: Grenzwert im Rahmen) — bis zur Antwort gilt die Empfehlung; sie ändert F3/F4/F6 nicht, F10 wird grün |
| E2 | Verhalten bei doppelten JSON-Feldern (C7) | wie `PUT …/titel` (Bestand), im Test festgehalten | gleiche Regel für alle Wege; kein Sicherheitsgewinn durch Abweichung (wie I0075 E3) |
| E3 | Key an den Wegen (A2) | Key ⇒ 403 `anmeldung.sitzung-erforderlich` **vor** Pfad und Board (Middleware), auch für unbekannte Slugs; R00123 „Ablauf 1.1“ nennt Sitzung vor Board — gleiche Reihenfolge | ein Key erfährt nichts über Existenz (wie I0086 A2, I0075 E4) |
| E4 | Archivierte/gelöschte Boards in der Vereinigung (E6) | nach dem Bestand der Sicht der Aufgabe (KL3): was den Aufrufer nicht an das Board lässt, trägt nichts bei; Regel im Test benannt, kein Sonderzweig | dieselbe Menge wie die Sicht der Aufgabe; kein zweites Sichtbarkeitsmodell |
| E5 | `vorgabe-gilt` gegen `unbekannt` bei `PUT`/`DELETE …/klassen/{k}` auf Board **ohne Wahl** | `409 klasse.vorgabe-gilt` für **jede** Pflegehandlung, unabhängig vom Schlüssel; sonst Folge wie ADR-0082 | eine Regel („das Board folgt der Vorgabe“), die Vorgabe ist für jeden lesbar (`GET /api/klassen`), also kein Orakel; sonst hinge der Fehlercode am Zustand der Vorgabe |

## Mutanten, die rot werden müssen (Zusammenfassung für den Bau; ergänzt die Liste in ADR-0082 „Durchsetzung“ und A00133)

ADR-0082 und A00133 nennen: Wahlzeile ignoriert, Kopie ohne `Position`, Recht vor Sperre nicht erneut gelesen, Boardzeile nicht gesperrt, Obergrenze nach dem Einfügen gezählt, Schlüsselzählung auch bei Wiederverwendung, Sichtbarkeit der Boards der Aufgabe nicht gefiltert. **Ergänzt**:

- `.AuchMitKey()` an einem der vier Wege ⇒ A2/A4 · Zugangsprüfung im Interactor entfernt ⇒ A3 · Superadmin-Zweig im Zugang entfernt ⇒ A8
- Recht vor Board-Existenz ⇒ A5 · Archiv-/Löschzweig fehlt ⇒ A6 · Körper vor Recht gelesen ⇒ A7/A13 · Recht außerhalb der Sperre ⇒ A11
- Pfadwert `{schluessel}` ohne Wächter (A00130) ⇒ B1 · Schlüssel nur auf Form geprüft statt `\A…\z` ⇒ B2 · Schlüssel aus dem Körper statt dem Pfad ⇒ B3/B6 · Klasse ohne `BoardId`-Bezug gesucht ⇒ B5
- Grenze 2048 → 4096 bzw. 1024 bzw. ignoriert ⇒ C1/C2 · Inhaltstyp nicht geprüft ⇒ C4 · Quelle über Enum-Parsen (`Enum.TryParse` ohne Grenzen, groß/klein, Zahl) ⇒ C5 · Fremdfeld wirkt ⇒ C7 · Bezeichnung/Farbe nicht über `Klassenbezeichnung`/`Klassenfarbe` (zweite Regel im Board-Topic) ⇒ C8/C10 (Gleichlauf mit der Vorgabe)
- Wahlzeile für `keine` fehlt (leere Liste = „folgt Vorgabe“) ⇒ D3 · `INSERT … SELECT` in zwei Anweisungen (Lesen der Wahl und der Zeilen getrennt) ⇒ D5/G2 · `eigene→eigene` überschreibt ⇒ D1 · Vorgabe-Änderung durchschlägt (Live-Bindung) ⇒ D2
- Ein Leser liest die Vorgabe statt der wirksamen Liste ⇒ D4/E1–E4 · Boards der Aufgabe ohne Filter auf die Sicht des Aufrufers ⇒ E1/E2/E3/E4 · Bezeichnung oder Farbe des ersten Boards statt des ersten **sichtbaren** ⇒ E4 · Fehlertext nennt Board oder Liste ⇒ E10
- Zählung 1000 ohne Bereichssperre bzw. über anderen Index ⇒ F4 · Zählung nach dem Einfügen oder per Rollback ⇒ F5 · `MAX(Id)`/Identity-Verbrauch bei Abweisung ⇒ F5 · Grenze 1000 nicht an der Vorgabe ⇒ F7 · Duplizieren legt Identitäten an ⇒ F8 · globale Grenze ohne Grenze je Board ⇒ F10 (Entscheidung E1)
- Eintrag in `Boardteile` fehlt oder Wahl nach Zeilen kopiert ⇒ G1/G4 · neues Board mit altem Slug erbt Liste ⇒ G5
- Zeile `BoardKlasse` mit `ON DELETE CASCADE` an `Aufgabe`/`Klasse` oder Löschen/`UPDATE` der Karten beim Entfernen ⇒ I1/I2 · Identität wird beim Entfernen gelöscht ⇒ I1 (Verlauf zeigt auf sie)
- `innerHTML`/`style.cssText`/`insertAdjacentHTML` mit Bezeichnung oder Farbe ⇒ J1/J2 · Seitenzugang nur im Client ⇒ J3
- Bezeichnung/Schlüssel/Farbe im Strom ⇒ K1 · Weckruf bei Abweisung oder „unverändert“ ⇒ K2 · Bezeichnung im Protokoll ⇒ K7 · Weckruf vor dem Commit ⇒ K4
