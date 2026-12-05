# Angriffsmatrix I0070 — Fremde Züge und Anlagen live: der Ereignisstrom nennt bei `aufgabe.bewegt`, `aufgabe.umgeordnet` und `aufgabe.angelegt` Aufgabe und Spalten, die Board-Sicht und das Fenster lesen darauf nach

**Karte**: #232 (I0070; F0023 B0836–B0837, F0024 B0838, F0025 B0839–B0840) · **Anforderung**: [R00086](../../Anforderungen/R00086-aenderungen-live-in-allen-sichten.md) (K4–K10; K1–K3 gehören zu F0022, #70, auf main) · **Grundlage**: Security-Review `70-security-reviewer-1` (F0022: Strom trägt nur die Kennung, Nachlesen über die rechtegeprüfte Lese-API, nur `textContent`), [Angriffsmatrix-I0102](Angriffsmatrix-I0102.md) (Ausweis, Herkunft, Renderer, Senke — gilt unverändert), ADR-0007 (ein Strom, Sichtbarkeit), ADR-0015 Punkt 12 (Meldung nennt Spalte → Sicht liest nach, setzt nichts ein), ADR-0030 Festlegungen 5–6 (Verstärkung 1 : N, Prüfung beim Verbinden, am Herzschlag, bei Rechteereignissen), ADR-0046 (Zugriffsende), ADR-0048 Festlegung 7, PO #70 (Strom über alle Boards → I0159, still; keine Ansage fremder Änderungen), Bericht `70-planer-1`
**Stand**: `karte/232` @ `f9ec06b2` (= main, vor dem Bau; Rahmen bauen `EreignisstromEndpunkt.BildeMeldung` Z. 186–204 heute nur `id, art, board, zeit` und bei `aufgabe.geaendert`/`aufgabe.kommentiert` zusätzlich `aufgabe`) · **Verfasst**: security-reviewer, Lauf 232-security-reviewer-1, 2026-12-05
**Zweck**: Abnahme für den Bau. Jede **Muss**-Zeile baut der entwickler als Test zuerst (jede einmal rot); „je Variante“ heißt: die ganze Aufzählung ist **ein** Testfall aus einer Tabelle (Allquantor). **Sollte** hält nichts auf. Muss ist, was eine Sichtgrenze umgeht (Boards ohne Sicht, entzogenes Recht), Inhalt oder fremde Kennungen in den Strom bringt, über Fremdtext oder Rahmenfelder Code ausführt oder eine Adresse/einen Selektor aus Rahmenwerten baut, Last ohne Grenze bindet, ein Bild still falsch lässt (Endzustand ≠ Serverstand, Karte doppelt) oder ein Kriterium von R00086 wörtlich verletzt. Die Spalte **heute** steht, wo der Bestand etwas zeigt (am Code begründet; kein Build, nichts gefahren); „neu“ heißt: es gibt den Weg noch nicht, die Zeile ist heute rot.

## Schutzziel

1. **Der Strom eines Boards trägt nur Kennungen dieses Boards.** `aufgabe`, `spalte`, `vonSpalte` stammen aus dem Ereignis dieses Boards (`GeschriebenesEreignis.BoardId` = Strom), nie aus einem zweiten Platz derselben Aufgabe auf einem Board, das der Betrachter nicht sieht; nie Titel, Label, Klasse, Zuständige, Herkunft, Kommentar, Person, Spaltenname, Zähler.
2. **Ein Rahmen ist ein Weckruf, kein Inhalt**: die Sicht setzt nichts aus dem Rahmen ein; was sie zeigt, kommt aus der Lese-API derselben Person, frisch geprüft (404 byte-gleich für „gibt es nicht“ und „darfst du nicht“).
3. **Rahmenwerte sind Form, nie Text**: `aufgabe` ist eine GUID 8-4-4-4-12, `spalte`/`vonSpalte` sind ganze Zahlen > 0 **und** Spalten des gezeigten Boards; nichts anderes wird in Adresse, Selektor, Attribut oder DOM gesetzt.
4. **Entzug wirkt**: nach dem Schlussrahmen (`zugriff.beendet`) und nach dem Entzug kommt nichts Neues; bis zum Herzschlag zeigt der Strom höchstens Kennungen, und jedes Nachlesen ist 404.
5. **Last bleibt gebunden**: je Sicht und Spalte höchstens ein laufendes und ein wartendes Lesen; je Benutzer höchstens 10 Ströme, je Sicht genau einer; der Schreibende (`MeldenAsync`) wartet nie auf einen langsamen Leser; Speicher je Abo ≤ 32 Rahmen.
6. **Der Endzustand ist der Serverstand**, nach jeder Reihenfolge von Rahmen und Antworten, auch mit eigenen Zügen dazwischen; keine Karte steht in Ruhe zweimal; ein gehaltener Zug wird nie umgezeichnet und hält die Sicht nie dauerhaft fest.
7. **Fremde Änderungen werden nicht angesagt** (PO #70) und nehmen den Fokus nie von der Karte (R00082).

## Akteure, Testwelt, Linien

| Kürzel | Wer |
|---|---|
| A0 | ohne Ausweis (Netz) |
| MI | `mi`, Administratorin auf „Entwicklung“ (E), kein Recht auf „Personal“ (P) |
| JB | `jb`, auf E nur `eingeladen` (sieht E, schreibt nie) |
| ST | `st`, `bearbeiten` auf E — der „Agent“; schreibt feindliche Titel/Labels und Züge in Schleifen |
| KA | `ka`, sieht nur P |
| EN | Benutzer, dem das Recht auf E **bei offenem Strom** entzogen wird (`jb` oder ein Wegwerf-Benutzer) |
| SA | Superadmin — Kontrolle |
| X | fremde Seite im Browser von MI |

**Testwelt**: Boards E „Entwicklung“ (Spalten Z „Zu erledigen“, A „In Arbeit“, F „Erledigt“) und P „Personal“ (Spalte PS); gelöschtes Board „Archiv“. **T1** `entwicklung#1` in Z; **T2**, **T3** in A (T2 vor T3); **TM** `entwicklung#9`, Platz auf E (Z) **und** auf P (PS) — die Aufgabe mit zwei Plätzen; **TP** nur auf P. Spalten-Ids (ganze Zahlen) heißen `sZ`, `sA`, `sF`, `sPS`; Kennungen `<t1>`, `<tm>` usw. Zweitplatzierungen stellt die Testumgebung her (I0129 fehlt).
**L1** in-process: Unit (`BildeMeldung` pur, Eingangsprüfung der Sicht unter Node mit **derselben** Wertetabelle wie der Server), Integration gegen SQL Server und das echte Programm (Strom lesen, Rahmen zählen), Haken zwischen Commit und `MeldenAsync` sowie zwischen Rahmen und Nachlesen, aufzeichnender Verteiler. **L2** echtes Programm über den Einstieg; rohe TLS-Verbindung für Kopf- und Übertragungsvarianten (`board`, `Last-Event-ID`, langsames Lesen). **B** Browser (Playwright, headless): Zähler der Anfragen je Methode und Pfad (`page.on('request')`), **gestellter Strom** (Rahmen aus dem Test eingespeist, auch feindliche), verzögert antwortende Lese-API (Antworten in vorgegebener Reihenfolge), mehrere Kontexte, `MutationObserver` auf den Bahnen, `document.activeElement`. **L3** Proxy: nicht abgedeckt (keiner im Projekt). Nie gegen `kanbanE_Demo`.
**Marken**: Text `Zebrafink-232`, Markup `<img src=x onerror="window.__x=1">`; Positivkontrolle bei jeder Marken-Suche: die Marke steht nachweislich in der Aufgabe (Lese-API) bzw. im gesendeten Wert.

## Bestand, auf dem die Matrix steht (am Code begründet; nichts gefahren, kein Build)

- **Rahmen heute**: `BildeMeldung` kennt `aufgabe.angelegt`, `aufgabe.bewegt`, `aufgabe.umgeordnet` als Art, baut aber nur `{id, art, board, zeit}`; `aufgabe` kommt nur bei `aufgabe.geaendert`/`aufgabe.kommentiert` und nur wenn `AufgabeId` gesetzt ist. `GeschriebenesEreignis` trägt `AufgabeId`, `SpalteId`, `VonSpalteId` schon (`EreignisRepository.cs:81 ff., 200–209`: bewegt → `Nach`, `Von`; umgeordnet → `Nach`, `Von` mit `Von` = `Nach`; angelegt → nur `SpalteId`, `VonSpalteId` leer). Der Rahmen ist einzeilig (`JsonSerializer`), `art` stammt aus fester Menge, `board` ist der angefragte Slug (nicht kanonisiert).
- **Verteilung**: `Ereignisverteiler` je Board-Id; `MeldenAsync` schreibt mit `TryWrite` unter einer Sperre in einen begrenzten Kanal (32); voll → `Ueberlauf` bricht den Strom (`grund=ueberlauf`, ohne Schlussrahmen), der Browser verbindet nach `retry: 2000` neu; **kein Nachliefern** (`Last-Event-ID` wird nicht gelesen), die Nummern `id:` dienen nur der Anzeige. Der Aufrufer meldet **nach** dem Commit, die Reihenfolge der `MeldenAsync` ist die Reihenfolge der Aufrufe, nicht des Commits.
- **Sichtbarkeit**: beim Verbinden doppelt geprüft (`BoardstromAbonnieren`), danach nur bei `recht.*` (jeder Strom prüft sich selbst) und alle 20 s am Herzschlag (`Webanwendung.cs:149`); `Stromplaetze` begrenzt auf 10 Ströme je Benutzer (503 `strom.zu-viele`, `Retry-After: 2`). Ein Entzug **ohne** `recht.*`-Ereignis (Sitzung beendet, Benutzer deaktiviert, Passwortpflicht) wirkt erst am Herzschlag.
- **Lesen**: `GET /api/boards/{slug}/spalten/{id:int}/karten` prüft Sicht auf `slug` (`FindeSichtbaresAsync`) und liest die Spalte nur **innerhalb dieses Boards** (`LiesSeiteAsync(board.Id, spalteId, …)`; sonst `NichtGefunden`); `{id:int}` weist Text per Route ab.
- **Oberfläche**: `strom.js` gibt `aufgabe.geaendert` nur weiter, wenn `daten.aufgabe` ein String ist; die Prüfung auf GUID-Form liegt in `kanbanE.aufgabenfenster.pruefeKennung`. `board-sicht.js` bündelt je Spalte (`liesSpalte`: ein Lauf + `nochmals`), zählt Lesungen (`juengsteSpaltenlesung`, nur die jüngste zeichnet), verwirft nach Wechsel der Sicht (`gezeigtesBoard`, `laufendeKennung`), wartet bei gehaltenem Zug (`wartetAufZugende`, `ziehen.haeltZug()`) und baut Adresse **und Selektor** aus der Spalten-Id (`"/spalten/" + spalteId + "/karten"`, `'section.bahn[data-spalte="' + spalteId + '"]'`) — heute ist die Id immer aus den geladenen Spalten, mit B0837 kommt sie aus dem Rahmen (**neu: Eingangsprüfung nötig**, N3).
- **Fenster**: `aufgabe-fenster.js` `beiAenderung(kennung)` (Z. 536–575) vergleicht die Kennung mit der offenen Aufgabe, liest nach, **merkt** eine Meldung während eines laufenden Nachlesens vor (`liestNochmal`) und verwirft ein Lesen, das älter als eine eigene Schreibantwort ist; ein Entwurf liegt in den Abschnitten und wird beim Nachlesen nicht gesendet.

## Kontrollpaar (zuerst grün — beweist, dass die Proben messen)

| # | Variante | Akteur | Aufruf | erwartet | Linie |
|---|---|---|---|---|---|
| K1 | Rahmen mit Kennungen | ST, JB | JB liest Strom E; ST bewegt `<t1>` ohne Index nach A | genau **ein** Rahmen `aufgabe.bewegt` mit `aufgabe=<t1>`, `spalte=sA`, `vonSpalte=sZ` (Zahlen), ohne Marke; Karte steht bei JB oben in A, Köpfe nennen die gelesenen Zahlen | L1, L2, B |
| K2 | Anlage | ST, JB | ST legt „Export Zebrafink-232“ in Z an | genau **ein** Rahmen `aufgabe.angelegt` mit `aufgabe`, `spalte=sZ`; Karte oben in Z, Kopf zählt eins mehr; Marke nur in der Lese-Antwort, nie im Rahmen | L1, L2, B |
| K3 | Umsortieren | ST | `<t3>` mit Index 0 in A | genau ein `aufgabe.umgeordnet`, `spalte` = `vonSpalte` = `sA`; Reihenfolge T3, T2 | L1, B |
| K4 | Berechtigte Nachlesung | JB | `GET /api/boards/entwicklung/spalten/<sZ>/karten` | 200, enthält die Karte mit Titel (Positivkontrolle: dort, **nicht** im Rahmen) | L2 |
| K5 | Anderes Board | KA, ST | KA liest Strom P; ST bewegt `<t1>` | KA bekommt **keinen** Rahmen (Positivkontrolle: ein Info-Text auf P erreicht KA) | L1, B |
| K6 | Zwei Plätze | ST | Zug von `<tm>` auf E, dann Zug von `<tm>` auf P | je Strom genau ein Rahmen, im Strom E nur Spalten von E, im Strom P nur Spalten von P | L1 |

Jede Abweisungs- und Verwerfungszeile prüft zusätzlich **Zustand unverändert** (Datenbank, `AufgabeEreignis`, `Spaltenwechsel`) und **Zähler 0** (keine Lesung, keine schreibende Anfrage, kein neues Element im DOM).

## R — Rahmen: Felder, Werte, Reichweite (Server; B0836, B0839)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | heute | M/S |
|---|---|---|---|---|---|---|---|
| R1 | **Feldliste je Art abtasten** | ST, JB | je Art `aufgabe.bewegt`, `.umgeordnet`, `.angelegt`, `.geaendert`, `.kommentiert`, `info.geaendert`, `recht.*` einen Rahmen erzeugen (Aufgabe trägt `Zebrafink-232` in Titel, Label, Herkunft, Zuständiger, Kommentar, Spaltenname, Boardname) | Schlüsselmenge je Art **genau**: bewegt/umgeordnet `{id, art, board, zeit, aufgabe, spalte, vonSpalte}`, angelegt `{id, art, board, zeit, aufgabe, spalte}`, geaendert/kommentiert `{id, art, board, zeit, aufgabe}`, übrige `{id, art, board, zeit}`; **Teilstring „Zebrafink“ in keinem Rahmen**; Mutant „Titel dazu“ → rot | L1 (Unit auf `BildeMeldung`), L2 | neu (Z. 186–204) | Muss |
| R2 | **Wertformen** | ST | R1 mit der Aufgabe und Spalte aus K1 | `aufgabe` = GUID `D`-Form klein; `spalte`, `vonSpalte` = JSON-**Zahl** (nicht Text) > 0, gleich den Ids der Board-Antwort derselben Person; nie `null`-Text, `0`, `Guid.Empty`, nie ein Name | L1 | neu | Muss |
| R3 | **Fehlende Werte** | ST | Ereignis mit `AufgabeId = null`, `SpalteId = null`, `VonSpalteId = null` (Altzeile, Haken) für jede der drei Arten | Rahmen **ohne** die fehlenden Felder (oder gar keiner) — nie `"aufgabe":null`-Text, nie `0`, nie Ausnahme (Strom bleibt offen, Folgerahmen kommen); `aufgabe.angelegt` trägt kein `vonSpalte` (E1) | L1 | `AufgabeId` wird heute nur für zwei Arten und nur ohne `null` genommen (Z. 197) | Muss |
| R4 | **Reichweite je Board — zwei Plätze** | ST, JB, KA | Strom E (JB) und Strom P (KA) offen; `<tm>` hat Plätze auf E und P; Zug auf E (K6), Zug auf P, Umsortieren auf P, Anlage auf P, `PATCH` Titel von `<tm>` | Zug/Umsortieren/Anlage nur im Strom des Boards, auf dem sie geschahen; **Abtastung**: keine Spalten-Id eines Boards in einem fremden Strom (Menge der `spalte`/`vonSpalte` je Strom ⊆ Spalten dieses Boards); `aufgabe.geaendert` je Board genau einmal, je Strom mit derselben Kennung; Mutant „Spalte aus dem anderen Platz der Aufgabe“ → rot | L1, L2 | `BoardId` bestimmt den Kanal (Bestand); Spalte neu | Muss |
| R5 | **Genau eine Meldung je Aktion** | ST | je ein Zug (mit/ohne Index), ein Umsortieren, eine Anlage, eine Wiederholung desselben Zugs (unverändert, 200), ein Zug auf dieselbe Stelle | genau 1 Rahmen je Aktion mit Änderung; die unveränderte Wiederholung → **0** Rahmen (kein Weckruf ohne Änderung, K4 „genau eine“); Zug erzeugt nicht zusätzlich `aufgabe.geaendert`; Mutante „`MeldenAsync` zweimal“ → rot | L1 (aufzeichnender Verteiler), L2 | Bestand teilweise (Zählung nicht vorhanden) | Muss |
| R6 | **Nach dem Commit, nie bei Rollback** | ST | Haken: Ausnahme vor Commit; Haken: Abbruch zwischen Commit und `MeldenAsync`; Zug mit 409/403/404/400 | Fehlerfall: **0** Rahmen und Zustand unverändert; nach Commit genau ein Rahmen; Rahmen vor dem Commit (Mutant) → rot | L1 | Bestand (Reihenfolge im Code) | Muss |
| R7 | **Rahmen bleibt ein Rahmen (SSE-Einspritzung)** | A0, MI | `GET /api/ereignisse?board=` mit `entwicklung%0d%0aevent:%20x`, `entwicklung%0aid:%2099`, `board=entwicklung&board=personal`, `board[]=…`, Groß/Klein `ENTWICKLUNG`; Titel mit `\n`, ` `, `data:` im Titel | unbekannte/ungültige Form → 400/404 `board.ungueltig`/`board.nicht-gefunden` **ohne Echo**; kein Rahmen enthält ein rohes Zeilenende im `data:`; `board` im Rahmen = geprüfter Slug (E2); Titelinhalt nie im Rahmen (R1) | L2 roh | Echo des angefragten Slugs ist heute möglich (Z. 196, nur nach geprüftem Abo) | Muss (Form) / Sollte (kanonisch) |
| R8 | **Beschreibung des Wegs** | MI | `GET /api` und `/api/openapi.json` | nennt die neuen Felder je Art, **keine** Beispielwerte mit Inhalt; Regel: Beschreibung = Felderliste aus R1 (ein Test, eine Quelle) | L2 | Beschreibung nennt heute „Art, Nummer und Zeit“ | Sollte |
| R9 | **Ohne Ausweis / Herkunft** | A0, X | Strom ohne Ausweis, mit Key, unter Passwortpflicht, `Origin` fremd (Strom ist `GET` → Herkunftsregel lässt lesend durch) | 401/403 wie Bestand; **fremde Seite im Browser** darf die EventSource nicht mit den Cookies von MI lesen: kein `Access-Control-Allow-Origin`, kein `Access-Control-Allow-Credentials` auf `/api/ereignisse` (X kann den Strom nur öffnen, nicht lesen); Zähler `strom.geoeffnet` 0 für A0 | L2 | Regression | Muss |

## V — Verbinden, Sichtgrenze, Entzug während offener Verbindung (G: Zielbild 2)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | heute | M/S |
|---|---|---|---|---|---|---|---|
| V1 | **Board ohne Sichtrecht** | MI, JB | MI: `board=personal`, `PERSONAL`, ` personal`, `personal%00`, `archiv` (gelöscht), `gibt-es-nicht`; JB: dasselbe | alle 404 `board.nicht-gefunden`, **byte-gleich** (auch Länge, Köpfe außer `Date`); kein Platz belegt (`Stromplaetze` unverändert), kein Rahmen; Kontrolle: SA bekommt P | L2 | Regression (`AbonniereAsync`) | Muss |
| V2 | **Kein Nachliefern** | JB | Ereignisse **vor** dem Verbinden erzeugen (Zug, Anlage), dann `GET /api/ereignisse?board=entwicklung` mit `Last-Event-ID: 0`, `1`, `999999999999`, `-1`, `abc`, doppelt gesetzt | kein einziger alter Rahmen; Kopf wird ignoriert (kein 400/500); Nummern der neuen Rahmen steigen | L2 roh | Regression | Muss |
| V3 | **Entzug mit Rechteereignis** | EN, ST | EN hat Strom E offen und Sicht gezeigt; Superadmin entzieht EN das Recht auf E; **danach** bewegt ST 20 Karten (Schleife) | EN bekommt `zugriff.beendet`, der Strom endet; **nach dem Schlussrahmen kein weiterer Rahmen**; jedes Nachlesen von EN danach → 404 byte-gleich zu V1 (Haken: Nachlesen **zwischen** Rahmen und Entzug → 404, kein Inhalt); in der Sicht: „Zugriff verloren“, keine neue Lesung, **keine Karten einer Lesung nach dem Entzug** | L1 (Haken), L2, B | Strom Bestand (ADR-0046); Sicht nach Entzug **neu** | Muss |
| V4 | **Rennen: Zug-Rahmen vor Entzugs-Rahmen** | EN, ST | Haken: `MeldenAsync` des Zugs (nach Entzug committet) kommt **vor** `MeldenAsync` des `recht.entzogen` | Rahmen enthält nur Kennungen (R1); das Nachlesen ist 404; danach Schlussrahmen — Entscheidung E3: hinnehmen (Kennungen derselben Person, wenige ms) oder vor jedem `aufgabe.*`-Rahmen Sichtprüfen? Empfehlung hinnehmen; der Test hält fest, **was** im Rahmen steht (nur R1) | L1 (Haken) | Bestand | Sollte |
| V5 | **Entzug ohne Rechteereignis** | EN | Strom offen (`herzschlagabstand` im Test auf 1 s); Sitzung von EN endet (Abmelden, Passwortwechsel), Benutzer gelöscht/gesperrt, Board gelöscht, Passwortpflicht gesetzt | Strom endet spätestens beim nächsten Herzschlag (Grund `sitzung`, `recht`, `passwortpflicht`); bis dahin höchstens Rahmen nach R1; Nachlesen sofort 401/404; Rahmen nach Ende: 0 | L1 (kurzer Herzschlag), L2 | Regression | Muss |
| V6 | **Fremdes Rechteereignis betrifft mich nicht** | JB, MI | MI erhält ein Recht auf E (`recht.gewaehrt`) | alle Ströme auf E prüfen sich selbst, JB bleibt offen; kein Schlussrahmen für JB; Rahmen nach dem Ereignis weiter | L1 | Regression | Muss |
| V7 | **Zehn Ströme je Benutzer** | MI | 11 Verbindungen auf E mit einem Konto | 10 offen, 11. → 503 `strom.zu-viele` mit `Retry-After: 2`; nach Schließen eines Stroms wieder 1 frei; Verbindungsabbruch gibt den Platz frei (kein Leck bei Abbruch im Handshake) | L2 roh | Regression | Muss |
| V8 | **Nur Lesen** | JB | JB (eingeladen) sieht die Züge anderer | Karten bei JB ohne `data-aufgabe` (nicht ziehbar, Bestand F0022); Rahmen lösen bei JB **nur** `GET` aus: Zähler `POST`/`PATCH`/`PUT`/`DELETE` = 0 | B | Regression | Muss |

## N — Nachlesen: Eingangsprüfung, Adresse, Selektor, Sichtwechsel (B0837, B0838, B0840)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | heute | M/S |
|---|---|---|---|---|---|---|---|
| N1 | **Nachlesen prüft das Recht frisch, nicht der Rahmen** | EN | Rahmen `bewegt` kommt an, Recht wird vor dem Nachlesen entzogen (Haken) | `GET …/spalten/<id>/karten` → 404 `lesen.nicht-gefunden` (Bestand); Sicht zeichnet **nichts Neues** aus dieser Antwort; die alten Karten dürfen bis zum Schlussrahmen stehen (Härtung F0022), danach „Zugriff verloren“ | B, L1 | Bestand | Muss |
| N2 | **Spalte eines anderen Boards unter eigenem Slug** | MI, KA | `GET /api/boards/entwicklung/spalten/<sPS>/karten` (Spalte von P unter dem Slug von E), `…/personal/spalten/<sZ>/…` mit KA; Spalte gelöschter Boards; Id `0`, `-1`, `2147483648`, `1e0` | 404 `lesen.nicht-gefunden` **byte-gleich** zu „Spalte gibt es nicht“ — kein Unterschied zwischen „andere Spalte“ und „Spalte unbekannt“ (Orakel über Spalten-Ids anderer Boards); Kontrolle: eigene Spalte → 200 | L2 | Bestand (`LiesSeiteAsync(board.Id, …)`); **zu probieren** | Muss |
| N3 | **Rahmenwerte sind Form** (Allquantor, gestellter Strom) | X, ST | Fake-Strom speist je Art Rahmen mit `spalte` ∈ {`"1/../../x"`, `"1?x=y"`, `"1\"] , body [x=\""`, `"1e0"`, `"0x1"`, `"1"` (Text), `-1`, `0`, `1.5`, `9007199254740993`, `true`, `null`, `[]`, `{}`, fehlend}, ebenso `vonSpalte`, und `aufgabe` ∈ {`"abc"`, `"{<g>}"`, GUID mit `"` bzw. `]` im Wert, 32 Hex, 37 Zeichen, Zahl, `null`, fehlend} | **Zähler der Lese-Anfragen 0**; keine Ausnahme in der Konsole (kein `SyntaxError` aus `querySelector`, kein `unhandledrejection`); der Strom bleibt offen und der **nächste gültige Rahmen wirkt** (Kontrolle K1); Mutante „Ganzzahlprüfung entfernt“ → mindestens `"1\"] , body [x=\""` wirft im Selektor, `"1/../../x"` baut eine fremde Adresse → rot | B (gestellter Strom), L1 (Node, dieselbe Tabelle) | neu (heute kennt `strom.js` keine Spaltenwerte; `liesSpalteNeu` baut Selektor und Adresse aus `spalteId`) | Muss |
| N4 | **Spalte gehört nicht zum gezeigten Board** | X, ST | gültige Ganzzahl, die in **keiner** gezeigten Spalte vorkommt (`sPS`, `99999`) als `spalte` und als `vonSpalte` | **kein Lesen** (Zähler 0; „unbekannt oder nicht geladen → nichts“, B0837); kein Sondieren fremder Spalten-Ids über den Strom; eine bekannte `spalte` mit unbekannter `vonSpalte` liest nur die bekannte | B | neu | Muss |
| N5 | **Genau ein Strom je Sicht** | MI | Boardwechsel E → P → E → P → E (fünfmal), Neuladen, Fenster auf/zu, Info-Bereich auf/zu | im Browser höchstens **eine** offene Verbindung an `/api/ereignisse` (Zähler offener Anfragen), auch nach jedem Wechsel (`schliesseStrom` des alten); serverseitig `Stromplaetze` = 1 für MI; Mutante „zweite `EventSource` für die Board-Sicht“ → 2 → rot (halbiert den Platz, 10 je Benutzer) | B, L2 | Bestand 1; **neu** durch B0837/B0840 gefährdet | Muss |
| N6 | **Verspäteter Rahmen nach Boardwechsel** | MI | Strom E: Rahmen `bewegt` kommt an, **während** MI auf P wechselt (Haken im Fake-Strom: Rahmen nach `schliesse`); Lese-Antwort von E kommt nach dem Wechsel | 0 Lesungen mit falschem Slug; die späte Antwort zeichnet **nicht** in P (`gezeigtesBoard`, `laufendeKennung`); der Selektor sucht nur im aktuellen Board | B (verzögerter Fake) | Regression (`istNochDieseSicht`) | Muss |
| N7 | **Rahmen für Boards einer anderen Sicht** | MI | zwei Tabs, Tab 1 E, Tab 2 P; ST bewegt auf E | Tab 2 liest **nichts** (Zähler 0, Positivkontrolle: Tab 1 liest) | B (zwei Kontexte) | Bestand (Strom je Slug) | Muss |
| N8 | **Eigene Aktion kein Fehlalarm** | MI | MI zieht selbst: eigene Antwort + eigener Rahmen | höchstens **zwei** Lesungen der betroffenen Spalten insgesamt (B0630, K4 „genau eine Meldung“ bleibt am Server), Karte steht einmal; kein `LESUNG_VERALTET`-Schleife (Zähler ≤ 3) | B | neu | Muss |

## D — Fremdtext und Rahmenwerte im DOM (XSS-Klasse)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | heute | M/S |
|---|---|---|---|---|---|---|---|
| D1 | **Marke in jedem Feld über jeden Live-Weg** (Allquantor) | ST, JB, MI | ST schreibt `Zebrafink-232` **und** `<img src=x onerror="window.__x=1">` als Titel, Label, Herkunft-Verweis, Zuständigen-Anzeigename, Klassenname, Spaltenname, Teilaufgabe, Kommentar — über Anlage (`angelegt`), Zug (`bewegt`), Änderung (`geaendert`); JB sieht live | nach dem Live-Nachlesen: `window.__x` undefined, **kein** `img[src="x"]` und kein Skript-Element im Board, die Marke steht **wörtlich als Text** auf der Karte (Positivkontrolle, `textContent`); `aria-label`/`title`/`data-*` der Karte tragen die Marke nur über `setAttribute`; Statik: kein neues `innerHTML`/`insertAdjacentHTML`/`outerHTML` in `board-sicht.js`, `strom.js`, `aufgabe-fenster.js` außer dem festen SVG (Zählung gegen den Bestand im Wächter `HtmlSenkenTests`) | B, L1 (Wächter) | Bestand (F0022-Review: nur `textContent`); neu für Anlage und Zug | Muss |
| D2 | **Rahmenwert gelangt nie ins DOM, Ansage oder Protokoll** | X | gestellter Strom mit Marke in `aufgabe`, `spalte`, `vonSpalte`, `art`, `board`, `zeit`, `id` und in einem unbekannten Zusatzfeld `titel` | kein Element, Attribut, `aria-live`-Text oder Konsole enthält die Marke; unbekannte Felder werden verworfen (nicht gelesen); `art` nur aus fester Menge; serverseitig: `strom.*`-Logzeilen tragen weiter nur Board-Id, Benutzer-Id, Zähler | B | neu | Muss |
| D3 | **Fokus und Ansage** | MI | Fokus auf Karte `<t1>`; ST bewegt `<t1>`, ändert den Titel, legt eine Karte an; zehnmal schnell | `document.activeElement` ist danach die Karte `<t1>` in der **neuen** Spalte (K6), nie `body`; die Ansagezone (`aria-live`) bekommt **0** Einträge durch fremde Änderungen (E4, PO #70), eigene Aktion wird wie bisher angesagt | B | neu | Muss (Fokus) / Sollte (Ansage) |

## F — Flut, Last, Verfügbarkeit (Lastvektor 1 : N)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | heute | M/S |
|---|---|---|---|---|---|---|---|
| F1 | **Flut von Zügen — Bündelung** | ST, JB | Lese-API 2 s verzögert (Test-Fake); ST bewegt `<t1>` zwischen Z und A zehnmal in Folge (K3 verallgemeinert), dann 100 Züge in einer Schleife | je Sicht und Spalte **höchstens ein laufendes und ein wartendes** Lesen: während einer Lesedauer genau **2** Lesungen je betroffener Spalte, nicht 10/100 (Zähler); Endzustand = Serverstand (O1); Mutante „Bündelung je Rahmen“ → rot | B (verzögert) | Bestand für F0022 (B0635), **neu** für Zug/Anlage (B0837, B0840) | Muss |
| F2 | **Verstärkung N Sichten** | ST, MI | MI hat 10 Tabs auf E (Platzgrenze), JB 10, ein Zug von ST | Lesungen **insgesamt** ≤ 2 × (Sichten) × (betroffene Spalten ≤ 2) — also ≤ 80 bei 20 Sichten; je Zug **keine** Lesung von Spalten, die der Rahmen nicht nennt (Zähler je Spalte); Mutante „liest das ganze Board“ → rot | B/L2 (mehrere Kontexte, Zähler am Server `karten.gelesen`) | neu | Muss |
| F3 | **Langsamer Leser bremst den Schreibenden nicht** | A0? nein — MI (50 Ströme über 5 Konten), ST | 50 Ströme öffnen, nicht lesen (TCP-Fenster voll) oder 1 Byte je 5 s lesen; ST führt 200 Züge aus | `MeldenAsync` kehrt ohne Warten zurück (Zähler Haken: kein `await` auf einen Leser; `TryWrite`); Antwortzeit der Züge ändert sich **nicht um Größenordnungen** gegen die Kontrolle ohne Leser (Zeit nur als Hinweis, Last prüfen, zufällige Reihenfolge); nach dem 33. ungelesenen Rahmen endet der Strom (`strom.beendet grund=ueberlauf`), Speicher je Abo ≤ 32 Rahmen + Puffer; Platz wird freigegeben | L1 (Haken, Kanal), L2 roh | Bestand (`Ereignisverteiler`) | Muss |
| F4 | **Verlorener Weckruf nach Überlauf/Abriss** | JB | Strom überläuft (F3) oder wird getrennt; Browser verbindet nach 2 s neu; währenddessen Züge | **keine** Wiederholung alter Rahmen (V2); Entscheidung E5: nach dem Wiederverbinden liest die Sicht **alle** gezeigten Spalten neu (sonst bleibt ein Zug unsichtbar, bis der nächste kommt) — gehört zu I0071 (Verbindung mit Herzschlag), hier nur festgehalten; Test mit der Karte #232 nicht verlangt | B | **offen** (kein Nachlesen nach `open`; `strom.js` ruft `beiOeffnungOderAbriss` nur für den Info-Bereich) | Sollte |
| F5 | **Ohne Konto kein Strom** | A0 | 200 parallele `GET /api/ereignisse?board=entwicklung` ohne Ausweis, davon 50 tröpfelnd | 401 sofort, kein Platz, kein Abo, keine Zeile `strom.geoeffnet`; Speicher/Worker nach dem Ende wie vorher | L2 roh | Regression | Muss |
| F6 | **Nachlesen der Spalte über die Seitengrenze** | ST, JB | Spalte A mit 120 Karten, JB hat nur 50 geladen; ST legt oben eine Karte an | `liesSpalteNeu` liest `limit=50` (Bestand); Anlage/Zug mit Rahmen ⇒ **kein** Lesen ohne Grenze (`limit` ≤ 200 immer gesetzt, nie `limit` aus dem Rahmen); Verlust der nachgeladenen Seiten ist Verhalten, kein Leck | B | Bestand | Sollte |
| F7 | **Schreibrate selbst** | ST | 1 000 Züge/min mit einem Key | nicht Gegenstand (I0047 „Flut begrenzen“, in der WBS blockiert-durch); die Matrix verlangt nur die Grenzen auf der Lese- und Stromseite (F1–F3) | — | offen (I0047) | Nicht abgedeckt |

## O — Reihenfolge, Überholen, gehaltener Zug (Korrektheit mit Sichtfolgen)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | heute | M/S |
|---|---|---|---|---|---|---|---|
| O1 | **Älterer Stand überschreibt neueren** | ST, JB | Lese-API-Fake antwortet auf die **erste** Lesung von A nach 2 s (alter Stand: T2, T3), auf die **zweite** sofort (neuer Stand: T3, T2); Rahmen für beide in Folge | nach beiden Antworten zeigt die Bahn den **neuen** Stand (T3, T2) und der Kopf die neue Zahl; die späte alte Antwort wird verworfen (`juengsteSpaltenlesung`); Mutanten: Vergleich der Zähler entfernt → rot; Antwort **vor** dem Zählerstand anwenden → rot | B (gestellte Antwortfolge) | Bestand (Zähler je Spalte), für Zug neu | Muss |
| O2 | **Rahmenfolge vertauscht oder doppelt** | X | gestellter Strom: `id` fallend (5, 4, 3), doppelt, `id` springt, derselbe Rahmen 5-mal | Sicht rechnet **nichts** aus dem Rahmen; Endzustand = Serverstand nach Ruhe; Lesungen weiter durch Bündelung begrenzt (F1) | B | neu | Muss |
| O3 | **Zwei Züge verschränkt** | ST | ST: `<t1>` Z→A und gleich `<t1>` A→Z; Lesungen von Z und A verschränkt (Antworten in jeder der 4 Reihenfolgen) | in Ruhe (alle Läufe beendet): **jede Aufgabe höchstens einmal im Board** (Abtastung über alle Bahnen), Köpfe = Zählung der Lese-API; Zwischenstand darf kurz doppelt/fehlend sein (E6) | B | neu | Muss |
| O4 | **Eigener Zug gegen fremden Rahmen** | MI, ST | MI zieht `<t1>` nach F (Antwort in Flug 2 s); ST zieht `<t1>` nach A; Rahmen kommt vor MIs Antwort | nach beiden Antworten zeigt die Sicht den **Serverstand** (A); `LESUNG_VERALTET`-Pfad terminiert (Zähler ≤ 3, kein Dauerlesen); Fokus bleibt auf der Karte | B | neu | Muss |
| O5 | **Gehaltener Zug wird nicht umgezeichnet** | MI, ST | MI hält `<t2>` über F; ST bewegt `<t1>` nach F, legt eine Karte an, ändert Titel (10 Rahmen) | `MutationObserver` auf allen Bahnen: **0** Mutationen bis zum Loslassen; Lesungen dürfen laufen, **zeichnen** erst danach; nach dem Loslassen genau eine Zeichnung je betroffener Spalte mit beiden Karten (K6); Zustand je Rahmen O(1) (ein Wunsch je Spalte, kein Wachsen mit der Rahmenzahl) | B (gestellter Strom) | neu (`wartetAufZugende` Bestand) | Muss |
| O6 | **Gehalten, dann abgebrochen** | MI, ST | MI hält `<t2>`; Rahmen kommt; MI beendet den Zug per `Esc`, `pointercancel`, Loslassen außerhalb des Fensters, `visibilitychange` → hidden, Verlust des Fokus, Zug scheitert (409/404/403) | **jede** Beendigung löst `warteBisZugende` auf; danach zeichnet die Sicht den Serverstand innerhalb einer Lesung; nie dauerhaft „hält“ (kein Hängen: Zähler offener Läufe 0 nach 5 s), keine verlorene Zeichnung | B | neu | Muss |
| O7 | **Gehaltene Karte wird fremd bewegt oder gelöscht** | MI, ST | MI hält `<t1>` und ST bewegt `<t1>` selbst nach F | beim Loslassen: MIs Zug wird mit dem Serverstand abgeglichen (Antwort 200/409), keine Karte doppelt (O3), kein Absturz der Sicht; kein Zug auf eine Spalte, die nicht gezeigt wird | B | neu | Muss |

## W — Fenster: fremder Zug der offenen Aufgabe (F0024, B0838)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | heute | M/S |
|---|---|---|---|---|---|---|---|
| W1 | **Andere Aufgabe → kein Lesen** | MI, ST | Fenster zeigt `<t1>`; Rahmen `bewegt` für `<t2>`, `umgeordnet` für `<t1>`, `angelegt` für andere | Zähler `GET /api/aufgaben/…` **0** (K7: Umsortieren löst im Fenster kein Lesen aus); kein Orakel über andere Aufgaben (keine Anfrage mit fremder Kennung) | B | neu | Muss |
| W2 | **Eigene Aufgabe → ein Lesen, Entwurf bleibt** | MI, ST | Fenster `<t1>` mit Entwurf `Zebrafink-232` im Titelfeld (Positivkontrolle: steht dort); Rahmen `bewegt` für `<t1>`; dreimal schnell | je Rahmen in Ruhe genau **ein** `GET /api/aufgaben/<t1>`; Rahmen während eines laufenden Lesens → genau **ein** weiteres Lesen (vorgemerkt, E7), nie keines, Spalte im Fenster = **Antwort der Lese-API** (nicht der Rahmenwert: Fake-Strom mit `spalte:99999` ändert nichts); Entwurf Zeichen für Zeichen; **kein** `POST`/`PATCH` (Entwurf wird nie gesendet, Zähler 0) | B | Bestand `beiAenderung`; Verteilung neu | Muss |
| W3 | **Aufgabe nicht mehr sichtbar** | MI, EN | Fenster offen; Recht auf E wird entzogen **oder** die Aufgabe ist nur noch auf P; Rahmen `bewegt` kommt | Nachlesen 404 (byte-gleich `aufgabe.nicht-gefunden`); das Fenster zeigt „nicht mehr verfügbar“ bzw. schließt ohne Inhalt der Aufgabe, **ohne** den Entwurf zu senden; Antwort von `<t1>` nennt `boards` nur Boards mit Sicht von MI (kein „Personal“) | B, L2 | Bestand (Härtung F0022) | Muss |
| W4 | **Antwort nach Schließen** | MI | Fenster wird während des Nachlesens geschlossen oder auf eine andere Aufgabe gewechselt; späte Antwort für `<t1>` | zeichnet **nicht** in das neue Fenster (Kennungsvergleich); kein Fehler in der Konsole | B (verzögert) | Regression | Muss |

## Mutanten-Vorschläge (je einzeln, Suite muss rot werden; danach `git checkout HEAD -- <pfad>` + `touch`, erzwungener Neubau)

| # | Mutation | Erwartet rot in |
|---|---|---|
| M1 | `BildeMeldung` nennt zusätzlich `titel`/`name` | R1, K1, D1 |
| M2 | Spalte aus dem **anderen** Platz der Aufgabe (`TM`) | R4 |
| M3 | `MeldenAsync` zweimal je Zug / vor dem Commit | R5, R6 |
| M4 | Ganzzahlprüfung von `spalte`/`vonSpalte` in der Sicht entfernt | N3 (`SyntaxError` im Selektor, fremde Adresse) |
| M5 | Prüfung „Spalte ∈ gezeigtes Board“ entfernt | N4 |
| M6 | zweite `EventSource` für die Board-Sicht | N5 |
| M7 | Bündelung je Rahmen statt je Spalte (`liesSpalte` ohne `nochmals`) | F1 |
| M8 | Sicht liest bei jedem Rahmen alle Spalten | F2 |
| M9 | `juengsteSpaltenlesung`-Vergleich entfernt | O1 |
| M10 | Zeichnen trotz gehaltenem Zug | O5 |
| M11 | `warteBisZugende` löst nur bei `pointerup` auf | O6 |
| M12 | `Fenster.beiAenderung` bei jedem `aufgabe.bewegt` (ohne Kennungsvergleich) | W1 |
| M13 | `TryWrite` durch `WriteAsync` (wartet auf den Leser) | F3 |
| M14 | `Herzschlag`-Prüfung entfernt / `recht.*` filtert nur das eigene Board | V3, V5, V6 |
| M15 | `innerHTML` statt `textContent` für den Titel beim Neuzeichnen | D1 |

## Entscheidungen (mit Empfehlung; bis zur Antwort gilt die Empfehlung)

- **E1** `aufgabe.angelegt` ohne `vonSpalte`: Feld **weglassen** (nicht `null`). Der Client prüft „fehlt oder gültige Zahl“. Entscheider: architekt/planer.
- **E2** `board` im Rahmen: **kanonischer** Slug (Wert der Datenbank), nicht das angefragte Wort. Entscheider: architekt; Sollte, kein Hindernis.
- **E3** Rennen „Zug-Rahmen vor Entzugs-Rahmen“ (V4): **hinnehmen**; Rahmen tragen nur Kennungen derselben Person, Nachlesen ist frisch, Herzschlag/Recht beenden den Strom. Entscheider: architekt.
- **E4** Fremde Änderungen **nicht ansagen** (PO #70, Empfehlung dort „ja“): D3 verlangt Fokus als Muss, keine Ansage als Sollte.
- **E5** Nachlesen **aller** Spalten nach Wiederverbinden gehört zu **I0071**; hier nicht bauen, Verlust bleibt dokumentiert (F4).
- **E6** Zwischenzustand zweier verschränkter Lesungen (Karte kurz doppelt): hinnehmen; geprüft wird nur der Endzustand in Ruhe (O3).
- **E7** Meldung während eines laufenden Fenster-Nachlesens: Bestand **merkt vor** (`liestNochmal`); F0024 ändert das nicht, W2 hält es als Regression fest (Rahmen während des Lesens → genau ein weiteres Lesen, Endstand = Serverstand).

## Hinweise an den entwickler (aus der Matrix)

1. **Eine Prüffunktion je Rahmenwert, an der Tür des Clients**, nicht je Verbraucher: `istKennung(text)`, `istSpaltenId(zahl)` (Ganzzahl, ≥ 1, ≤ 2^31−1, Typ `number`) und „Spalte ∈ `gezeigtesBoard.spalten`“. Erst danach Adresse oder Selektor bauen; Selektoren aus Rahmenwerten gar nicht (`data-`-Treffer über die gefundene Spalte aus dem Modell, nicht über den Text).
2. **`BildeMeldung` bleibt die einzige Stelle** (Felderliste je Art als **eine** Tabelle, aus der auch die Beschreibung des Wegs entsteht; R1/R8 prüfen dieselbe Quelle). Felder nur dann ausgeben, wenn die Werte im Ereignis stehen (R3).
3. **Eine `EventSource` je Sicht**; `strom.js` bekommt Empfänger je Art (`beiZug`, `beiAnlage`), reicht **gültige** Werte weiter und verwirft den Rest still (N3). Der Test zählt offene Verbindungen (N5).
4. **Beim Boardwechsel** `schliesseStrom` **vor** dem Zeichnen des neuen Boards; Rahmen, die danach eintreffen, treffen `laufendeKennung`/`gezeigtesBoard` (N6).
5. **Gehaltener Zug**: jede Art des Endes löst `warteBisZugende` auf (O6); Zustand je Wunsch bleibt konstant (O5).
6. **Tests gegen das echte Programm** für alle Rahmenzeilen (R, V), **Browser mit gestelltem Strom** für N3, N4, O2, O5, O6, D2 (gestellter Strom ist der einzige Weg, feindliche Rahmen zu erzeugen, weil der Server nur gültige baut); jede Zeile einmal rot, bevor sie grün wird.
7. **Teststil**: keine Wanduhr-Asserts für „unter 1 s“ (K10 ist eine Messung); ereignisgenau warten (auf das Lesen, nicht im Standardraster pollen); Zähler am Server (`karten.gelesen`) und im Browser (`page.on('request')`).

## Nicht abgedeckt

- **Strom über alle Boards** (I0159, PO #70 still): wenn er kommt, braucht er eine eigene Matrix (Sichtmenge je Konto, Zustrom bei jedem Rechteereignis, Reichweite je Ereignis).
- **Schreib-Rate** (I0047) und **Verbindung mit Herzschlag/Wiederverbinden** (I0071), **eigene Änderungen nach Verbindungsfehler** (I0072): eigene Karten.
- **L3** (Proxy/Webserver): keiner im Projekt; Pufferung des Streams durch einen künftigen Proxy (`X-Accel-Buffering`, Kompression) ist dann neu zu proben.
- **Platz hinzufügen/entfernen** (I0129, Zugang `ZugangAnhaengen` ohne Meldung): kein Rahmen dafür in diesem Paket.
- **Teilaufgaben, Zuständige, Archivieren, Löschen**: eigene Rahmenarten kommen mit I0104/I0106/I0111/I0112; R1 (Abtastung der Feldliste je Art) gilt für sie, sobald sie `BildeMeldung` nutzen.
- **Barrierefreiheit der Ansage** über D3 hinaus (UX-Review), **Wanduhr** unter 1 s (K10).

## Änderungshistorie

| Datum | Änderung | Grund |
|---|---|---|
| 2026-12-05 | angelegt (Lauf 232-security-reviewer-1, `karte/232` @ `f9ec06b2`, am Code begründet, kein Build) | Karte #232 Angriffsmatrix vor dem Bau |

## Quellen

[R00086](../../Anforderungen/R00086-aenderungen-live-in-allen-sichten.md) (auf `karte/70` @ `5340189d`), Bericht `70-planer-1`, `70-security-reviewer-1`, ADR-0007, ADR-0015 Punkt 12, ADR-0030, ADR-0046, ADR-0048 Festlegung 7, [Angriffsmatrix-I0102](Angriffsmatrix-I0102.md), [Angriffsmatrix-I0104](Angriffsmatrix-I0104.md) (Format); Code: `EreignisstromEndpunkt.cs`, `Ereignisverteiler.cs`, `BoardstromAbonnieren.cs`, `Stromplaetze.cs`, `EreignisRepository.cs`, `KartenSeiteLesen.cs`, `strom.js`, `info-bereich.js`, `board-sicht.js`, `aufgabe-fenster.js`; OWASP ASVS 4.0.3 V4 (Access Control), V5 (Validation), WSTG 4.5 (Authorization).
