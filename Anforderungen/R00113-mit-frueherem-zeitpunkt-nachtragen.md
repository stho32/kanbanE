---
id: R00113
status: Neu
datum: 2026-12-11
---

# R00113: Mit früherem Zeitpunkt nachtragen

## Beschreibung

Ein Administrator eines Boards überträgt Aufgaben aus einem Altsystem (kanbanD) über die API und gibt beim Anlegen und beim Bewegen den Zeitpunkt mit, zu dem das damals geschah. Die Historie trägt diesen fachlichen Zeitpunkt, vermerkt den Eintrag als nachgetragen und nennt daneben immer die wahre Schreibzeit, den Benutzer und die Person, die geschrieben haben. Wer kein Administrator ist, einen ungültigen, zukünftigen oder vor dem bisherigen Verlauf liegenden Zeitpunkt schickt, wird ausdrücklich abgewiesen — nie still „jetzt“ eingetragen.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 4 „Ein vollständiges Archiv in der Datenbank: … unveränderliche Historie, Nachtragen mit früherem Zeitpunkt für Übernahmen; Berichte und Verlauf werden daraus gerechnet“.

Nicht Umfang (ADR-0074; entschieden vom product-owner, `AI-Team/po-entscheidungen.md` #41 I0041 (1)–(3)): Kommentieren nachtragen (Folge-Interaction I0241), Archivieren und weitere Aufgabenänderungen (Titel, Beschreibung, Teilaufgaben, Zuständige) nachtragen (nein — diese Wege weisen `zeitpunkt` mit 400 `anfrage.ungueltig` ab); `board.angelegt`, `recht.*`, `benutzer.*` nachtragen (D00017); Leser, die „nachgetragen“ anzeigen — die Spaltenwechsel-API (I0043), der Verlauf der Karte (I0113) und die Berichte (ab I0141) tragen dieses Kriterium; eine Oberfläche (die Oberfläche sendet das Feld nie).

Das Glossar [Nachtragen](../Dokumentation/Domaenenwissen/D00017-nachtragen.md) nennt Anlegen und Bewegen, künftig Kommentieren (I0241); Archivieren ist gestrichen (PO #41 I0041 (2)). I0041 liefert Anlegen und Bewegen (ADR-0074 Festlegung 2).

### Domänenbezug
- [Nachtragen](../Dokumentation/Domaenenwissen/D00017-nachtragen.md)
- [Historie](../Dokumentation/Domaenenwissen/D00015-historie.md)
- [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md)
- [Spaltenwechsel](../Dokumentation/Domaenenwissen/D00045-spaltenwechsel.md)
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md)
- [Karte](../Dokumentation/Domaenenwissen/D00007-karte.md)
- [Administrator eines Boards](../Dokumentation/Domaenenwissen/D00009-administrator-eines-boards.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)
- [Person](../Dokumentation/Domaenenwissen/D00040-person.md)
- [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)
- [Protokollzeile](../Dokumentation/Domaenenwissen/D00024-protokollzeile.md)

## User Stories

Personen und Daten: Board `entwicklung` „Entwicklung“ mit den Spalten „Zu erledigen“, „In Arbeit“, „Erledigt“; `mi` Mira Imhof (Administratorin von „Entwicklung“, Agent mit ihrem API-Key), `tk` Tom Kraus (bearbeiten), `jb` Jonas Bauer (eingeladen), `ab` Anna Berg (kein Recht), der Superadmin ohne eigenes Recht auf dem Board. Die Uhr des Servers ist im Test gestellt auf `2026-12-11T10:00:00Z`. Zeitpunkte nach RFC 3339 mit Versatz; gespeichert in UTC.

### US-1

**Aufgabe mit früherem Zeitpunkt anlegen**

Als `mi`, Administratorin von „Entwicklung“, die mit einem Agenten die offenen Aufgaben aus kanbanD übernimmt, möchte ich beim Anlegen den ursprünglichen Anlegezeitpunkt mitgeben, damit Verlauf und Berichte die Aufgabe an ihrem wahren Tag zählen und trotzdem sichtbar bleibt, dass sie heute übertragen wurde.

**Szenario: Nachtrag**
- **Gegeben** `mi` ist Administratorin von „Entwicklung“
- **Wenn** sie „Altlast übernehmen“ mit Zeitpunkt `2026-03-01T09:00:00+01:00` anlegt
- **Dann** tragen `aufgabe.angelegt` und der Zugang in „Zu erledigen“ den Zeitpunkt `2026-03-01T08:00:00Z`
- **Und** beide Zeilen tragen die Schreibzeit `2026-12-11T10:00:00Z`, „nachgetragen“, Benutzer und Person von `mi`
- **Und** die Aufgabe bekommt die nächste Nummer und den obersten Platz in „Zu erledigen“ wie jede neue

**Szenario: Uhr des Absenders geht 30 s vor**
- **Gegeben** `mi` ist Administratorin von „Entwicklung“
- **Wenn** sie eine Aufgabe mit Zeitpunkt `2026-12-11T10:00:30Z` anlegt
- **Dann** trägt die Historie die Schreibzeit `2026-12-11T10:00:00Z` als Zeitpunkt und vermerkt nicht „nachgetragen“

**Szenario: Felder, die nur der Server setzt**
- **Gegeben** `mi` ist Administratorin von „Entwicklung“
- **Wenn** sie neben dem Zeitpunkt auch Schreibzeit, „nachgetragen: nein“, einen anderen Benutzer und eine andere Person mitschickt
- **Dann** tragen die Zeilen die Werte des Servers, wie im Szenario „Nachtrag“

### US-2

**Karte mit früherem Zeitpunkt bewegen**

Als `mi` möchte ich die Bewegungen einer übernommenen Aufgabe mit ihren damaligen Zeitpunkten nachtragen, damit Durchlaufzeit und Durchsatz die alte Arbeit richtig enthalten.

**Szenario: Nachtrag einer Bewegung**
- **Gegeben** `entwicklung#20` wurde von `mi` mit Zeitpunkt `2026-03-01T09:00:00+01:00` angelegt
- **Wenn** `mi` sie mit Zeitpunkt `2026-03-02T10:00:00+01:00` nach „In Arbeit“ bewegt
- **Dann** liegt die Karte jetzt in „In Arbeit“
- **Und** der Spaltenwechsel „Zu erledigen“ → „In Arbeit“ trägt `2026-03-02T09:00:00Z`, die Schreibzeit, „nachgetragen“, Benutzer und Person von `mi`
- **Und** die Spaltenwechsel von „Entwicklung“ nach Zeitpunkt gelesen nennen Zugang und Wechsel von `entwicklung#20` vor dem Wechsel von `entwicklung#21`, das `tk` heute ohne Zeitpunkt bewegt hat

**Szenario: vor dem bisherigen Verlauf**
- **Gegeben** `entwicklung#20` wie oben, ihr Zugang trägt `2026-03-01T08:00:00Z`
- **Wenn** `mi` sie mit Zeitpunkt `2026-03-01T07:59:59Z` bewegt
- **Dann** wird das mit „vor dem Verlauf“ (409) abgewiesen, die Karte bleibt, und es entsteht kein Spaltenwechsel

**Szenario: gleichzeitig mit dem letzten Wechsel**
- **Gegeben** `entwicklung#20` wie oben
- **Wenn** `mi` sie mit genau `2026-03-01T08:00:00Z` bewegt
- **Dann** wird die Bewegung angenommen und steht im Verlauf nach dem Zugang

### US-3

**Ehrliche Abweisung ohne Recht**

Als `mi` möchte ich sicher sein, dass nur Administratoren die Vergangenheit eines Boards ergänzen können und ein falsch konfigurierter Agent eines Bearbeiters es merkt, damit Berichte nicht von jedem verschoben werden und kein Agent glaubt, nachgetragen zu haben.

**Szenario: Bearbeiter schickt einen Zeitpunkt**
- **Gegeben** `tk` darf „Entwicklung“ bearbeiten
- **Wenn** `tk` eine Aufgabe mit Zeitpunkt `2026-12-11T10:00:00Z` (also „jetzt“) anlegt
- **Dann** wird das mit „Nachtragsrecht fehlt“ (403) abgewiesen, und es entsteht keine Aufgabe

**Szenario: ohne Zeitpunkt bleibt alles wie bisher**
- **Gegeben** `tk` darf „Entwicklung“ bearbeiten
- **Wenn** `tk` eine Aufgabe ohne Zeitpunkt oder mit leerem Zeitpunkt (`null`) anlegt
- **Dann** entsteht sie wie heute mit der Schreibzeit als Zeitpunkt und ohne „nachgetragen“

**Szenario: Agent mit Key und Wer-Person**
- **Gegeben** der Agent von `tk` handelt mit dem Key von `tk` für die Person `mi`
- **Wenn** er eine Karte mit Zeitpunkt bewegt
- **Dann** wird das mit „Nachtragsrecht fehlt“ (403) abgewiesen, denn die Person gibt kein Recht

### US-4

**Ungültige Zeitpunkte**

Als Agent von `mi` möchte ich bei einem falschen Zeitpunkt einen eindeutigen Grund bekommen, damit ich meine Übernahme korrigieren kann, statt still falsche Tage zu schreiben.

**Szenario: Zeitpunkt ohne Versatz**
- **Gegeben** `mi` ist Administratorin von „Entwicklung“
- **Wenn** ihr Agent eine Aufgabe mit `2026-03-01T09:00:00` anlegt
- **Dann** wird das als „Zeitpunkt ungültig“ (400) abgewiesen, ohne Aufgabe

**Szenario: Zukunft**
- **Gegeben** die Uhr steht auf `2026-12-11T10:00:00Z`
- **Wenn** der Agent von `mi` eine Karte mit `2026-12-11T10:01:01Z` bewegt
- **Dann** wird das als „Zeitpunkt in der Zukunft“ (400) abgewiesen, die Karte bleibt

**Szenario: zu früh**
- **Gegeben** `mi` ist Administratorin von „Entwicklung“
- **Wenn** ihr Agent eine Aufgabe mit `1999-12-31T23:59:59Z` anlegt
- **Dann** wird das als „Zeitpunkt zu früh“ (400) abgewiesen

**Szenario: anderer Weg**
- **Gegeben** `entwicklung#20` besteht
- **Wenn** der Agent von `mi` sie mit einem Zeitpunkt umbenennt oder kommentiert
- **Dann** wird das als ungültige Anfrage (400) abgewiesen, und weder Titel noch Kommentar ändern sich

## Funktionale Anforderungen

- Anlegen und Bewegen über die API nehmen ein optionales Feld `zeitpunkt` an; jeder andere schreibende Weg weist es ab, auch mit `null`, doppelt oder in einer anderen Schreibweise des Namens.
- Das Feld hat genau eine Lesart: Name genau `zeitpunkt`, höchstens einmal im Körper, Wert in einem der festen Formate; alles andere an Anlegen und Bewegen ist 400 `zeitpunkt.ungueltig`.
- Ist `zeitpunkt` gesetzt, ist das Recht Administrator des Boards oder Superadmin nötig, unabhängig vom Wert.
- Ein früherer Zeitpunkt wird als fachlicher Zeitpunkt geschrieben und als nachgetragen vermerkt; Schreibzeit, Benutzer und Person setzt allein der Server.
- Bis 60 s in der Zukunft gilt der Zeitpunkt als „jetzt“; weiter in der Zukunft, vor dem 01.01.2000 und vor dem letzten Spaltenwechsel derselben Aufgabe auf diesem Board wird abgewiesen.
- Nummer, Platz und der heutige Zustand folgen der Schreibfolge; nur die Historie trägt den fachlichen Zeitpunkt.

## Nicht-funktionale Anforderungen

- Sicherheit: Angriffsmatrix-I0041 (security-reviewer) vor dem Bau; ein Nichtadministrator erfährt nichts über Uhr, Grenzen oder Verlauf (Prüfreihenfolge); Integrität der Historie (keine bestehende Zeile ändert sich, „nachgetragen“ ist nicht abschaltbar).
- Beobachtbarkeit: ein erfolgreicher Nachtrag schreibt eine Protokollzeile `aufgabe.nachgetragen` mit Benutzer-, Board- und Aufgabenkennung und Art, ohne den Zeitwert; Abweisungen stehen mit ihrem Grund in den bestehenden Abweisungszeilen.
- Leistung: keine neue Grenze; der Körper der beiden Wege behält seine Grenze (413), das Feld ist höchstens 40 Zeichen lang. Anlegen und Bewegen sind kein Pfad des Lastprofils, der sich durch eine Abfrage über den Index `(AufgabeId, Nr)` messbar ändert.

## Akzeptanzkriterien

Vorgeschlagene Testebene je Kriterium in Klammern; die endgültige Ebene nennt der entwickler im Bericht. Kriterien laufen gegen den Interactor bzw. über den API-Treiber; kein Browser (keine Oberfläche). Nachtragen ist kein Hot Path. Die Uhr ist in jedem Test gestellt (`2026-12-11T10:00:00Z`).

### Nachtragswunsch prüfen und abweisen (F0070)

- [x] Gegeben ein Zeitpunktwert, wenn er gelesen wird, dann gilt diese Formtabelle: `2026-03-01T09:00:00+01:00` → `2026-03-01T08:00:00Z`; `2026-03-01T08:00:00Z` und `2026-03-01T08:00:00.1234567Z` → angenommen; fehlt oder `null` → kein Nachtrag; `2026-03-01T09:00:00` (ohne Versatz), `2026-03-01`, ` 2026-03-01T08:00:00Z` (Leerraum), `2026-03-01T08:59:60Z`, Versatz `+14:01`, `2026-03-01T08:00:00.12345678Z`, `2026-03-01t08:00:00z` (kleines `t`/`z`), `2026-03-01 08:00:00Z` (Leerzeichen statt `T`), `5`, `true`, `{}`, `[]`, `""` → je 400 `zeitpunkt.ungueltig`; das Ergebnis ist unter den Kulturen `de-DE` und `en-US` gleich. (Test ohne Datenbank, Tabelle; eine Zeile je Fall als Akzeptanztest über den API-Treiber; PO #41 I0041 (6))
- [x] Gegeben `mi` ist Administratorin von „Entwicklung“, wenn Anlegen oder Bewegen einen Körper mit doppeltem Schlüssel (`{"zeitpunkt":"2026-03-01T08:00:00Z","zeitpunkt":null,…}`, umgekehrt, zweimal derselbe Wert) oder mit einer Schreibvariante des Namens (`"Zeitpunkt":"2026-03-01T08:00:00Z"`, `ZEITPUNKT`, `zeitPunkt` — jeder Name, der ohne Groß/Klein gleich `zeitpunkt` ist, aber nicht genau `zeitpunkt`, mit jedem Wert) bekommt, dann je 400 `zeitpunkt.ungueltig`, ohne Aufgabe, ohne Spaltenwechsel, Nummernkreis unverändert; nie „letzter gewinnt“ und nie still „jetzt“. Positivkontrolle: derselbe Körper mit einmal `zeitpunkt` wird angenommen. (Test ohne Datenbank für den Leser; Akzeptanztest über den API-Treiber mit rohem Körper; PO #41 I0041 (5), (7))
- [x] Gegeben die Uhr `T = 2026-12-11T10:00:00Z` und das Recht Administrator, wenn entschieden wird, dann: `T + 61 s` → 400 `zeitpunkt.zukunft`; `T + 60 s` → Zeitpunkt `T`, nicht nachgetragen; `T` → nicht nachgetragen; `T − 1 s` → nachgetragen; `1999-12-31T23:59:59Z` → 400 `zeitpunkt.zu-frueh`; `2000-01-01T00:00:00Z` → nachgetragen. Ohne Recht → 403 `zeitpunkt.recht-fehlt` für jeden dieser Werte. (Test ohne Datenbank, Tabelle)
- [x] Gegeben „Entwicklung“, wenn `POST /api/aufgaben` bzw. `POST /api/boards/entwicklung/bewegen` mit gesetztem `zeitpunkt` gerufen wird, dann gilt je Weg diese Rechte-Matrix: `mi` und Superadmin → weiter zur Zeitprüfung (mit gültigem früherem Wert 201 bzw. 200); Key von `mi` wie `mi`; `tk` und Key von `tk` → 403 `zeitpunkt.recht-fehlt`, auch mit dem Wert „jetzt“; Key von `tk` mit Wer-Person `mi` → 403 `zeitpunkt.recht-fehlt`; `jb` → 403 wie ohne Feld; `ab` → 404 wie ohne Feld. Dieselben Aufrufe ohne Feld und mit `zeitpunkt: null` antworten wie heute. In keinem abgewiesenen Fall entsteht eine Aufgabe, ein Spaltenwechsel oder ein Weckruf, und der Nummernkreis bleibt. (Akzeptanztest über den API-Treiber, alle Zeilen)
- [x] Gegeben `ab` (Board unsichtbar) bzw. `tk` (kein Administrator), wenn sie an Anlegen und Bewegen einen Zeitpunkt schicken, dann gilt die Prüfreihenfolge Form → Sicht → Bearbeitungsrecht → Nachtragsrecht → Zeitinhalt → Zustand: `ab` mit ungültigem Wert (`2026-03-01T09:00:00`) bekommt 400 `zeitpunkt.ungueltig`, byte-gleich zu demselben Aufruf gegen das Board `gibt-es-nicht`; `ab` mit gültigem früherem Wert (`2026-03-01T08:00:00Z`) bekommt dieselbe Antwort wie ohne Feld (404), byte-gleich zu `gibt-es-nicht`, nie 403 `zeitpunkt.recht-fehlt`; `tk` mit ungültigem Wert 400 `zeitpunkt.ungueltig`, mit `T + 1 h` 403 `zeitpunkt.recht-fehlt`, nie `zeitpunkt.zukunft`; `mi` mit `T + 1 h` an einer Karte in einer unbekannten Spalte bekommt 400 `zeitpunkt.zukunft` vor dem Spaltenfehler. (Integrationstest gegen den Interactor, Byte-Gleichheit über den API-Treiber; Form vor Sicht ist der Bestand beider Adapter, ADR-0073 Szenario 5, entschieden PO #41 I0041 (4))
- [x] Gegeben jeder schreibende Weg der API-Beschreibung außer Anlegen und Bewegen, wenn er mit sonst gültigem Körper und je einer dieser Varianten gerufen wird — `"zeitpunkt":"2026-03-01T08:00:00Z"`, `"zeitpunkt":null`, `"Zeitpunkt":"2026-03-01T08:00:00Z"` (Schreibvariante des Namens) —, dann antwortet er je 400 `anfrage.ungueltig` und ändert nichts; abgetastet über die Wegeliste der API-Beschreibung (Zahl der geprüften Fälle = 3 × (Zahl der schreibenden Wege mit Körper minus 2)), nicht über Beispiele; ein dritter Weg, der das Feld still liest oder `null` still überliest, macht den Test rot. (Architektur- oder Akzeptanztest mit Mutant; PO #41 I0041 (7), (8))
- [x] Gegeben `tk` wird mit Zeitpunkt abgewiesen bzw. `mi` mit `T + 1 h`, wenn das Protokoll gelesen wird, dann steht die Abweisung mit ihrem Grund (`zeitpunkt.recht-fehlt` bzw. `zeitpunkt.zukunft`), aber nicht der gesendete Zeitwert. (Integrationstest mit Protokolldatei)

### Aufgabe mit Zeitpunkt anlegen (F0071)

- [x] Gegeben `mi` ist Administratorin von „Entwicklung“, wenn sie „Altlast übernehmen“ mit `zeitpunkt: 2026-03-01T09:00:00+01:00` anlegt, dann tragen `aufgabe.angelegt` und der Zugang in „Zu erledigen“ je `Zeitpunkt 2026-03-01T08:00:00Z`, `GeschriebenAm 2026-12-11T10:00:00Z`, `Nachgetragen` 1, `BenutzerId` und `PersonId` von `mi`; die Aufgabe hat die nächste Nummer (`entwicklung#20`, wenn zuvor 19 vergeben sind) und den obersten Platz in „Zu erledigen“, ihr Anlegezeitpunkt ist die Schreibzeit. Positivkontrolle: derselbe Aufruf ohne Feld trägt beide Zeitpunkte `2026-12-11T10:00:00Z` und `Nachgetragen` 0. (Akzeptanztest über den API-Treiber, Zeilen über die Test-Datenbank gelesen; Integrationstest gegen SQL Server für den Ereignisschreiber)
- [x] Gegeben die Uhr `2026-12-11T10:00:00Z`, wenn `mi` mit `2026-12-11T10:00:30Z` anlegt, dann tragen beide Zeilen `Zeitpunkt` = `GeschriebenAm` = `2026-12-11T10:00:00Z` und `Nachgetragen` 0. (Integrationstest gegen den Interactor)
- [x] Gegeben `mi` legt mit Zeitpunkt an und schickt zusätzlich `geschriebenAm: 2020-01-01T00:00:00Z`, `nachgetragen: false`, `benutzerId` von `tk` und `personId` von `tk`, wenn die Zeilen gelesen werden, dann tragen sie die Werte des Servers wie im ersten Kriterium dieser Gruppe. (Akzeptanztest über den API-Treiber)
- [x] Gegeben ein offener Strom von „Entwicklung“, wenn `mi` mit `2026-03-01T09:00:00+01:00` anlegt, dann trägt die Meldung `zeit = 2026-12-11T10:00:00Z` (Schreibzeit) und `id` = `Nr` der Zeile, und ihre Felderliste ist dieselbe wie ohne Nachtrag (kein `zeitpunkt`). (Test ohne Datenbank für die Felderliste, Mutant „`zeit` aus dem fachlichen Zeitpunkt“ → rot; Integrationstest gegen das echte Programm, ereignisgenau gewartet)
- [x] Gegeben `mi` legt nachgetragen an, wenn das Protokoll gelesen wird, dann steht genau eine Zeile `aufgabe.nachgetragen` mit Benutzer-, Board- und Aufgabenkennung und Art `aufgabe.angelegt`, ohne den Zeitwert; ein Anlegen ohne Zeitpunkt schreibt sie nicht. (Integrationstest mit Protokolldatei)
- [x] Gegeben das Anlegen scheitert nach der Prüfung des Zeitpunkts (Rollback), wenn die Historie gelesen wird, dann steht keine Zeile da. (Integrationstest gegen SQL Server)

### Karte mit Zeitpunkt bewegen (F0072)

- [x] Gegeben `mi` ist Administratorin von „Entwicklung“, wenn sie über die API eine Aufgabe mit Zeitpunkt `2026-03-01T09:00:00+01:00` anlegt und mit `2026-03-02T10:00:00+01:00` nach „In Arbeit“ bewegt, dann tragen `aufgabe.angelegt`, der Zugang und der Spaltenwechsel diesen fachlichen Zeitpunkt (UTC `2026-03-01T08:00:00Z` bzw. `2026-03-02T09:00:00Z`), daneben die wahre Schreibzeit `GeschriebenAm`, `Nachgetragen` 1, Benutzer und Person von `mi`, und die Spaltenwechsel des Boards nach Zeitpunkt gelesen stehen vor einem heute geschriebenen; ein Zeitpunkt mehr als 60 s in der Zukunft bekommt 400, `tk` (bearbeiten) mit Zeitpunkt 403. (Akzeptanztest über den API-Treiber; Kriteriumssatz von I0041 wörtlich)
- [x] Gegeben `entwicklung#20` wurde mit `2026-03-01T08:00:00Z` angelegt und `tk` hat `entwicklung#21` heute ohne Zeitpunkt nach „In Arbeit“ bewegt, wenn `mi` `entwicklung#20` mit `2026-03-02T10:00:00+01:00` nach „In Arbeit“ bewegt, dann liegt die Karte jetzt in „In Arbeit“ an der Stelle, die ein heutiges Bewegen ergäbe, der Spaltenwechsel „Zu erledigen“ → „In Arbeit“ trägt `2026-03-02T09:00:00Z`, `GeschriebenAm` = Uhr, `Nachgetragen` 1, Benutzer und Person von `mi`, und die Lesung der Spaltenwechsel von „Entwicklung“ nach `(BoardId, Zeitpunkt)` liefert in dieser Folge: Zugang `#20` (01.03.), Wechsel `#20` (02.03.), Wechsel `#21` (11.12.). (Integrationstest gegen SQL Server über den Index `(BoardId, Zeitpunkt)`)
- [x] Gegeben der letzte Spaltenwechsel von `entwicklung#20` auf „Entwicklung“ trägt `2026-03-01T08:00:00Z`, wenn `mi` sie mit `2026-03-01T07:59:59Z` bewegt, dann 409 `zeitpunkt.vor-verlauf`, die Karte bleibt in ihrer Spalte, kein Spaltenwechsel, kein Weckruf; mit genau `2026-03-01T08:00:00Z` wird die Bewegung angenommen und steht im Verlauf nach dem Zugang (Ordnung `(Zeitpunkt, Nr)`). Ein Spaltenwechsel derselben Aufgabe auf einem anderen Board zählt für diese Grenze nicht. (Integrationstest gegen SQL Server; Akzeptanztest über den API-Treiber für 409 und die Gleichheit)
- [x] Gegeben zwei Nachträge derselben Aufgabe auf „Entwicklung“ — der erste auf `2026-03-05T00:00:00Z`, der zweite auf `2026-03-04T00:00:00Z` —, wenn der zweite an der Boardsperre wartet, bis der erste geschrieben ist, dann prüft er gegen den Stand nach dem ersten und bekommt 409 `zeitpunkt.vor-verlauf`; in umgekehrter Reihenfolge werden beide angenommen. (Integrationstest gegen SQL Server, deterministisch über einen Haken zwischen Sperre und Prüfung, nicht über Threads mit Barrier)
- [x] Gegeben ein offener Strom von „Entwicklung“, wenn `mi` nachgetragen bewegt, dann trägt die Meldung `zeit` = Schreibzeit und `id` = `Nr`, wie beim Anlegen. (Integrationstest gegen das echte Programm)

## Betroffene Verzeichnisstruktur

Die Regelklasse liegt im Themenordner `Source/KanbanE.BL/Ereignisse/Nachtragen/` (A00122), ihre Aufrufer in `Source/KanbanE.BL/Aufgaben/` (Anlegen) und `Source/KanbanE.BL/Boards/Bewegen/` (Bewegen); die Endpunkt-Adapter in `Source/KanbanE.Web/Aufgaben/` und beim Bewegen-Weg; die Tests spiegeln diese Themenordner in den Test-, Integrations- und Akzeptanztestprojekten.

## Technische Überlegungen

### Ablauf

**Vorplanung** aus der WBS (B1140–B1151) — welche Bubbles es am Ende werden, entscheidet der entwickler.

1. **Adapter liest den Körper** (`Bewegungsform`, `Aufgabenendpunkt.LiesAnfrage`)
   - 1.1 `Nachtragswunsch.Lies(körper)` → kein Wunsch, Wunsch(UTC) oder `zeitpunkt.ungueltig` (Form: Eigenschaften aufgezählt, doppelter Schlüssel und Schreibvariante des Namens erkannt; Form vor Sicht wie im Bestand, ADR-0073 Szenario 5)
2. **Interactor** (`AufgabeAnlegen`, `KarteBewegen`) — eine Uhr je Aktion: `GeschriebenAm = uhr.GetUtcNow()`
   - 2.1 Sicht und Bearbeitungsrecht wie heute
   - 2.2 Wunsch vorhanden: `darfAdministrieren = RechteRepository.Darf(benutzer, board, Boardstufe.Administrator)`
   - 2.3 `Nachtragsentscheidung.Treffe(wunsch, geschriebenAm, darfAdministrieren)` → `Zeitangabe` oder `OhneRecht` (403, Stufe d), `Zukunft`/`ZuFrueh` (400, Stufe e)
   - 2.4 Bewegen: Zustandsprüfungen wie heute, dann unter `SperreBoardAsync` `Verlaufsgrenze.PruefeAsync(tx, aufgabe, board, zeitpunkt)` → ok oder 409 (Stufe f)
   - 2.5 `Aufgabenanlage` bzw. `Wechsel` mit `Zeitangabe` an `EreignisRepository` (schreibt `Zeitpunkt`, `GeschriebenAm`, `Nachgetragen`, `BenutzerId`, `PersonId`)
   - 2.6 Nach dem Commit: Weckruf mit `zeit = GeschriebenAm`; Protokollzeile `aufgabe.nachgetragen`, wenn nachgetragen
3. **Abweisung** über den einen Erzeugungsort der Fehlerform (ADR-0073)

### Grobentwurf

**Wichtige Einstiegsstellen:** die beiden Endpunkte `POST /api/aufgaben` und `POST /api/boards/{slug}/bewegen` (Feld und Codes in der API-Beschreibung); die Interactors `AufgabeAnlegen` und `KarteBewegen`; `EreignisRepository` als einziger Schreiber der Historie.

- `Nachtragswunsch` (DTO, immutable, mit Lesefunktion) — liest das Feld nach festen Formaten.
  - `static Nachtragslesung Lies(JsonElement? feld)`
- `Nachtragsentscheidung` (Kalkulator, pur) — Recht, Toleranz 60 s, Untergrenze 2000-01-01Z; Konstanten an einer Stelle.
  - `Nachtragsergebnis Treffe(Nachtragswunsch? wunsch, DateTimeOffset geschriebenAm, bool darfAdministrieren)`
- `Zeitangabe` (DTO, immutable) — `Zeitpunkt`, `GeschriebenAm`, `Nachgetragen`.
- `Verlaufsgrenze` (Operation/Ressourcenzugriff) — größter `Zeitpunkt` der Spaltenwechsel von Aufgabe und Board, in der Transaktion.
  - `Task<bool> LiegtVorVerlaufAsync(SqlTransaction tx, long aufgabeId, int boardId, DateTimeOffset zeitpunkt)`

### Änderungen an bestehenden Klassen

- `Aufgabenanlage`, `Wechsel`, `GeschriebenesEreignis`: `Zeitangabe` bzw. `GeschriebenAm` und `Nachgetragen` neben `Zeitpunkt` (nach dem Merge von #32, das dieselben Records ändert).
- `EreignisRepository.FuegeAufgabenereignisAn`, `FuegeWechselAn`: schreiben die Zeitangabe statt `@Jetzt, @Jetzt, 0`.
- `AufgabeAnlegen`, `KarteBewegen`: ein Parameter, ein Aufruf der Entscheidung, die Verlaufsgrenze beim Bewegen.
- `Bewegungsform`, `Aufgabenendpunkt.LiesAnfrage`: lesen `zeitpunkt`; die Beschreibung der Wege nennt Feld und Codes.
- `Strommeldung` bzw. Verteiler: `zeit` aus `GeschriebenAm`.

## Tests

Nach `~/.claude/skills/test-pyramide/SKILL.md`: Akzeptanzkriterien als Integrationstests gegen die Interactors (Treiber in-process) und über den API-Treiber; kein Browser.

**Kandidaten für Unit Tests (pure Logik nach IOSP):**
- `Nachtragswunsch` — Formtabelle, ohne Datenbank und Uhr.
- `Nachtragsentscheidung` — Toleranz- und Rechtetabelle, Uhr und Recht als Wert.
- `Strommeldung` aus `GeschriebenesEreignis` — Felderliste und `zeit`.

**Integration:** `EreignisRepository` mit Zeitangabe, `Verlaufsgrenze` unter der Boardsperre (Haken), Interactors mit gestellter Uhr, Lesung nach `(BoardId, Zeitpunkt)` — gegen SQL Server auf eigener Test-Datenbank.
**E2E:** keiner; die Szenarien von US-1 bis US-4 laufen über den API-Treiber.

## Abhängigkeiten

- Abhängig von: I0031 Mit API-Key aufrufen (gruen), I0087 Rechte vergeben und entziehen (gruen); im Bau nach dem Merge von #32 (ADR-0072, Person neben dem Benutzer) und #34 (ADR-0073, Fehlerform).
- Innerhalb: F0071 braucht F0070; F0072 braucht F0070 und F0071.
- Blockiert: I0241 Kommentar mit früherem Zeitpunkt nachtragen (rot); die Kriterien „nachgetragen“ an I0043, I0113 und „Berichte tragen den Zeitpunkt“ an I0141 setzen dieses Nachtragen voraus.

## Offene Fragen

Keine offen. **Entschieden** (product-owner 2026-12-11, `AI-Team/po-entscheidungen.md` #41 I0041 (1)–(8), alle gleich der Empfehlung, nicht richtungsweisend):

1. Kommentieren nachtragbar? **Ja**, als eigene Folge-Interaction I0241 (nicht Teil dieser Anforderung).
2. Board archivieren nachtragbar? **Nein** (400 `anfrage.ungueltig`).
3. Titel, Beschreibung, Teilaufgaben, Zuständige nachtragbar? **Nein** (400 `anfrage.ungueltig`).
4. Reihenfolge bei ungültigem Zeitpunkt (Angriffsmatrix E1)? **Form vor Sicht** wie im Bestand: 400 `zeitpunkt.ungueltig` für jeden, auch `ab`; mit gültigem Wert bleibt `ab` 404.
5. Doppelter Schlüssel `zeitpunkt` (E2)? 400 `zeitpunkt.ungueltig`.
6. Kleines `t`/`z`, Leerzeichen statt `T` (E3)? Abweisen, 400 `zeitpunkt.ungueltig`.
7. Schreibvarianten des Namens (E4)? 400 `zeitpunkt.ungueltig` an Anlegen und Bewegen, 400 `anfrage.ungueltig` an jedem anderen Weg.
8. `zeitpunkt: null` an anderen Wegen (E5)? 400 `anfrage.ungueltig`; nur an Anlegen und Bewegen heißt `null` „kein Nachtrag“.

## Manuelle Vorbereitungstätigkeiten

- Angriffsmatrix-I0041 durch den security-reviewer vor dem Bau.
- Merge von #32 und #34 auf `main` abwarten.

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser ist die Übernahme aus kanbanD: ein Agent überträgt heute Aufgaben, und jede bekommt den heutigen Tag — Durchlaufzeit, Burndown und Durchsatz der Vergangenheit sind damit leer, und alles scheint am Übernahmetag passiert zu sein. Schlimmer: ein heute mitgeschicktes `zeitpunkt` wird an Anlegen und Bewegen still ignoriert, der Agent glaubt also, nachgetragen zu haben. Wenn Anlegen und Bewegen den Zeitpunkt annehmen, ihn in die bestehende Spalte `Zeitpunkt` schreiben und `Nachgetragen` samt Schreibzeit daneben setzen, dann rechnen die Berichte (die nach ADR-0014 `Spaltenwechsel (BoardId, Zeitpunkt)` lesen) die alte Arbeit an ihren wahren Tagen, und jede Zeile bleibt als Nachtrag erkennbar. Der Hebel liegt genau an den zwei Schreibstellen der Historie, weil alle Leser von dort rechnen; ein eigener Sammelweg oder ein Datenbank-Skript hätte Recht, Sperre und Ereignis umgangen (ADR-0074, verworfene Optionen). Die Beschränkung auf Administratoren und die ausdrückliche Abweisung halten das Archiv vertrauenswürdig: nur wer das Board verantwortet, darf seine Vergangenheit ergänzen, und niemand ergänzt sie aus Versehen.

## Missing-Docs

- Strenges Lesen von RFC-3339-Zeitpunkten mit `DateTimeOffset.TryParseExact` (Formatliste für 0–7 Nachkommastellen und Versatz `Z`/`±hh:mm`) ist im Projekt noch kein Muster (Trainer-Anfrage des architekt, Lauf 41-architekt-1).

## Notizen

**Optionen** (ADR-0074): A Feld `zeitpunkt` im Körper von Anlegen und Bewegen — gewählt.

Verworfene Alternativen:
- B Kopf `X-KanbanE-Zeitpunkt`: wirkt still auf jedem Weg, auch auf solchen ohne Nachtragen, und steht nicht im Körperschema.
- C eigener Nachtrags- oder Sammelweg: zweite Fassung der Anlege- und Bewegeregeln (Platz, Nummer, Sperre).
- D Datenbank-Skript des Betreibers: umgeht Transaktion, Recht und Ereignis und widerspricht dem Auftrag (Agenten übernehmen über die API).

**Kriterium geteilt** (Karte #41): das ursprüngliche Fertig-Kriterium „dann tragen Historie und Berichte diesen Zeitpunkt, die Historie vermerkt „nachgetragen“ …“ verlangt Leser, die noch nicht gebaut sind. Diese Anforderung prüft die Zeilen und die Lesung nach `(BoardId, Zeitpunkt)`; die Anzeige gehört I0043, I0113 und I0141.

**Umfang** (gezählt in der WBS, `/planung zaehlen`-Regel: Untergrenze je Bubble 2 h, `2-4` je unklarer Bubble): F0070 5 Bubbles (3 × 2 + 2 × 2-4) = 10–14 h; F0071 4 Bubbles (3 × 2 + 1 × 2-4) = 8–10 h; F0072 3 Bubbles (2 × 2 + 1 × 2-4) = 6–8 h; zusammen 12 Bubbles, 24–32 h als Hypothesen-Zählung, keine Messung.
