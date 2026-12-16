---
id: R00172
status: Neu
datum: 2026-12-16
---

# R00172: Aufgabenliste — eigene Aufgaben ohne Board und Zahl

## Beschreibung

Wer eine Aufgabe angelegt hat, die auf keinem Board liegt, findet sie wieder: in der Liste `GET /api/aufgaben` an ihrer Stelle in der Anlagefolge, gezielt mit `ohneboard=ja`, und er darf sie lesen und bearbeiten wie der Superadmin. Auf Wunsch (`gesamt=ja`) nennt die erste Seite, wie viele Aufgaben zu den Filtern passen. Niemand sonst — auch keine Zuständige — erfährt von einer fremden Aufgabe ohne Board: nicht in einer Seite, nicht in der Zahl, nicht über ihre GUID, nicht über einen Schreibweg.

„Ohne Board“ heißt: auf keinem nicht gelöschten Board. Eine Aufgabe, die nur noch auf gelöschten Boards liegt, ist ohne Board; ihr Anleger sieht sie aber nur, solange er auf einem dieser gelöschten Boards noch ein Recht hat — wem das Recht vorher entzogen wurde, der bekommt sie durch das Löschen nicht zurück (404 wie unbekannt). Ein archiviertes Board zählt als Board: eine Aufgabe nur darauf sieht niemand, auch nicht der Superadmin (PO 2026-12-16 Z. 591 und Q1 = B Z. 593; ADR-0123 Nachtrag 2026-12-16).

Diese Anforderung klammert das Feature F0167 „Weg“ der Interaction I0128 „Aufgabenliste seitenweise“. Die Seite der Oberfläche ist F0168 (R00173) und liest diesen Weg; der Reiter „Archiv“ ist F0169 (`ausbau`, kommt mit F0115/I0111). I0128 ist grün, wenn F0167 und F0168 grün sind.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 (Mensch und Agent gleichberechtigt über die REST-API), Zielbild 2 (Rechte, API-Keys erben die Rechte ihres Benutzers), Zielbild 7 (Nicht-Sichtbares ist nicht vorhanden) und Leitplanke 12 (Messbestand 100 000 Aufgaben, einzelne Objekte p95 < 300 ms); Auftrag Z. 219 „eine Aufgabe auf keinem Board bleibt in der Aufgabenliste sichtbar“ und Z. 396 „dazu seine Aufgaben ohne Board“.

Nicht Umfang: Aufgaben ohne Board anlegen (I0098) oder vom Board nehmen (I0129) — bis dahin entsteht eine Aufgabe ohne Board nur in der Testumgebung; Sicht für Zuständige (PO #128 (2)); Filter `archiv` (F0115); Sortierwahl (PO #128 (1)); Textsuche (I0132); die Oberfläche (R00173).

### Domänenbezug
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Nummernkreis](../Dokumentation/Domaenenwissen/D00005-nummernkreis.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)

„Aufgabe ohne Board“, „Anleger“ und „Zuständige“ fehlen im Glossar (Missing-Docs).

## User Stories

### US-1
**Eigene Aufgaben ohne Board in der Liste finden**

Als Teamleiterin `mi`, die Aufgaben für später notiert, ohne sie schon einem Board zuzuordnen, möchte ich meine Aufgaben ohne Board in derselben Liste wie alle anderen finden und gezielt herausfiltern, damit keine davon verloren geht.

**Szenario: Lauf über alle Seiten mit Zahl**
- **Gegeben** `mi` sieht „Entwicklung“, „Plattform“ und „Buchhaltung“ mit 120 Aufgaben (130 Karten, 10 Aufgaben liegen auf zwei ihrer Boards) und hat zwei Aufgaben ohne Board angelegt; `jb` hat eine Aufgabe ohne Board angelegt
- **Wenn** `mi` `GET /api/aufgaben?limit=50&gesamt=ja` ruft und jedem `weiter` folgt
- **Dann** kommen drei Seiten mit 50, 50 und 22 Aufgaben, neueste Anlage zuerst, ihre zwei Aufgaben ohne Board an ihrer Stelle in der Anlagefolge mit `boards: []`
- **Und** die erste Seite trägt `gesamt` 122 (130 Karten − 10 doppelte + 2 ohne Board); die Aufgabe von `jb` kommt nicht vor

**Szenario: Nur die Aufgaben ohne Board**
- **Gegeben** derselbe Bestand
- **Wenn** `mi` `GET /api/aufgaben?ohneboard=ja&gesamt=ja` ruft
- **Dann** kommen genau ihre zwei Aufgaben ohne Board und `gesamt` 2
- **Und** der Superadmin bekommt mit demselben Aufruf drei Aufgaben

**Szenario: Widerspruch im Aufruf**
- **Gegeben** derselbe Bestand
- **Wenn** `mi` `GET /api/aufgaben?ohneboard=ja&board=plattform` ruft
- **Dann** antwortet kanbanE 400 `lesen.filter-ungueltig`, nie eine leere Seite

### US-2
**Eigene Aufgabe ohne Board bearbeiten, fremde bleibt verborgen**

Als `mi` möchte ich meine Aufgabe ohne Board öffnen und ändern, und als `jb` darf ich von ihr nichts erfahren, damit eine notierte Aufgabe privat bleibt, bis sie auf ein Board kommt.

**Szenario: Anleger liest und ändert**
- **Gegeben** `mi` hat die Aufgabe „Angebot prüfen“ ohne Board angelegt
- **Wenn** `mi` sie über ihre GUID liest und ihren Fortschritt auf 40 % setzt
- **Dann** antwortet kanbanE 200 mit `boards: []`, und danach steht der Fortschritt bei 40 %

**Szenario: Zuständige sieht nicht**
- **Gegeben** `jb` ist Zuständige an „Angebot prüfen“ (ohne Board, angelegt von `mi`)
- **Wenn** `jb` die Liste, die Zahl oder die GUID der Aufgabe ruft
- **Dann** steht sie in keiner Seite, `gesamt` zählt sie nicht, und die GUID antwortet 404 Byte für Byte wie eine unbekannte

## Funktionale Anforderungen
- Eine Aufgabe ohne Board (auf keinem nicht gelöschten Board) sieht und bearbeitet nur, wer sie angelegt hat — liegt sie auf gelöschten Boards, nur mit verbliebenem Recht auf einem davon —, und der Superadmin; über Sitzung und Key gleich.
- `GET /api/aufgaben` nimmt `ohneboard=ja` (nur Aufgaben ohne Board, die der Aufrufer sieht) und `gesamt=ja` (Feld `gesamt` in der Antwort) an.
- `ohneboard` zusammen mit `board` oder `spalte`, `gesamt` zusammen mit `nach` und jeder andere Wert als `ja` (auch `gesamt=nein`) sind 400 `lesen.filter-ungueltig`, geprüft vor der Auflösung der Filterwerte.
- Ohne `gesamt=ja` trägt die Antwort kein Feld `gesamt`.

## Nicht-funktionale Anforderungen
- Performance: jede Seite und jede Zahl p95 < 300 ms bei 100 000 Aufgaben für jeden Benutzer, auch nachdem der Superadmin zuerst gerufen hat; die Zahl des Superadmins < 1 s (Messreihe, nicht Gate).
- Sicherheit: Zugriffsgrenze wird erweitert (Label `sicherheit`); Angriffsmatrix vor dem Bau.

## Akzeptanzkriterien

### Liste und Zahl
- [ ] Gegeben `mi` sieht 120 Aufgaben auf drei Boards (130 Karten, 10 auf zwei Boards) und hat zwei Aufgaben ohne Board angelegt, `jb` eine, wenn `mi` mit Sitzung oder mit ihrem Key die Liste mit `limit=50&gesamt=ja` liest und `weiter` folgt, dann kommt jede der 122 Aufgaben genau einmal in Anlagefolge (50, 50, 22) und die erste Seite nennt `gesamt` 122 (130 − 10 + 2).
- [ ] Gegeben derselbe Bestand, wenn `mi` mit `ohneboard=ja` liest, dann kommen genau ihre zwei Aufgaben ohne Board; der Superadmin bekommt drei; wer keine eigene Aufgabe ohne Board hat, bekommt eine leere Seite (200, `weiter` leer).
- [ ] Gegeben derselbe Bestand, wenn `mi` mit `gesamt=ja&label=ui` liest und 12 ihrer Aufgaben das Label „ui“ tragen, dann ist `gesamt` 12 und gleich der Zahl der Aufgaben über alle Seiten desselben Filters.
- [ ] Gegeben derselbe Bestand, wenn `mi` `ohneboard=ja` zusammen mit `board` oder `spalte`, `gesamt=ja` zusammen mit `nach`, oder `ohneboard`/`gesamt` mit einem anderen Wert als `ja` (auch `gesamt=nein`) ruft, dann antwortet kanbanE 400 `lesen.filter-ungueltig` mit gleichem Rumpf — bei `ohneboard=ja&board=…` gleich für ein sichtbares, ein unsichtbares, ein gelöschtes, ein unbekanntes und ein leeres Board (nie 404 `board.nicht-gefunden`, nie eine leere Seite); `ohneboard=ja`, `gesamt=ja` und beide zusammen allein antworten 200.

### Sicht und Recht der Aufgabe ohne Board
- [ ] Gegeben `mi` hat „Angebot prüfen“ ohne Board angelegt, wenn sie es über die GUID liest und den Fortschritt auf 40 % setzt, dann antwortet kanbanE 200 mit `boards: []` und der Fortschritt steht danach bei 40 %.
- [ ] Gegeben `jb` hat eine Aufgabe ohne Board angelegt und ist Zuständige an „Angebot prüfen“ (ohne Board, angelegt von `mi`), wenn `mi` die Aufgabe von `jb` bzw. `jb` „Angebot prüfen“ über die Liste (jede Seite, `weiter`, `gesamt`), die GUID oder einen Schreibweg ruft, dann ist jede Antwort Byte für Byte gleich der Antwort in einer Welt ohne diese Aufgabe bzw. für eine unbekannte GUID (404) (PO #128 (2): „Nur der Anleger und der Superadmin sehen und öffnen sie“).
- [ ] Gegeben `mi` hat „Angebot prüfen“ auf „Altakte 1“ angelegt und behält dort ihr Recht, `jb` ist Bearbeiter auf „Altakte 1“, und „Altakte 1“ wird gelöscht, wenn `mi`, der Superadmin und `jb` die Aufgabe über GUID, Nummer, Liste und `gesamt` lesen und ihren Fortschritt auf 40 % setzen, dann lesen und ändern `mi` und der Superadmin sie (200, `boards: []`, `gesamt` gleich der Zahl der Aufgaben über alle Seiten), `jb` bekommt 404 wie für eine unbekannte; eine Aufgabe von `mi` nur auf dem archivierten „Archiv 1“ bekommt jeder mit 404, auch der Superadmin.
- [ ] Gegeben `ex` hat eine Aufgabe auf „Altakte 2“ angelegt, ein Administrator entzieht `ex` dort das Recht und löscht danach „Altakte 2“, wenn `ex` die Aufgabe über GUID, Liste, `gesamt` oder ihre Kommentare liest, dann ist jede Antwort gleich der für eine unbekannte Aufgabe (404, nicht in der Seite, nicht gezählt); der Superadmin liest sie (200).

### Antwortzeit und Beschreibung
- [ ] Gegeben der Messbestand mit 100 000 Aufgaben und fünf Benutzern, wenn die Messreihe am Programm mit dem Superadmin zuerst und zuletzt läuft (`limit=50` und `200`, mit und ohne `ohneboard`, `gesamt` und Filter, auch die Form ohne neue Filter aus R00143), dann liegt jede Seite und jede Zahl bei p95 < 300 ms, die Zahl des Superadmins < 1 s — abgenommen im Messbericht, nicht im Gate.
- [ ] Gegeben die Endpunktbeschreibung, wenn ein Agent sie liest, dann nennt sie `ohneboard` und `gesamt` mit je einem Beispiel und den Satz „Aufgaben ohne Board siehst du nur, wenn du sie angelegt hast.“; die Kurzform bleibt ≤ 24 576 B, die Vollform ≤ 49 152 B (Grenzen nicht angehoben).

Ebene je Kriterium (Vorschlag): 1–8 Integration gegen den Interactor (Treiber in-process), dazu je ein Akzeptanztest über den echten Einstieg für Sitzung und Key (Kriterium 1) und für die Byte-Gleichheit (Kriterien 6–8); 9 Messung am Programm; 10 `BeschreibungspruefungTests`. Kein Browser.

**Muss-Zeilen der Angriffsmatrix → Kriterium** (`Dokumentation/Sicherheit/Angriffsmatrix-I0128.md`; die Probe steht dort, je Muss-Zeile ein Test zuerst; Sollte-Zeilen halten nichts auf):

| Kriterium | Muss-Zeilen |
|---|---|
| 1 Liste und Zahl | Kontrollpaar K1, E1, E2, E3, C7, I2 |
| 2 `ohneboard=ja` | A1, E4, D5 |
| 3 Zahl mit Filter | D2, D3, D4, E5, H2 |
| 4 Abweisungen | A4, A5, A6 |
| 5 Anleger liest und ändert | Kontrollpaar K2, C1, H3, I1 |
| 6 Dritte erfahren nichts | Kontrollpaar K5, A7, C2, C3, C4, D1, G1, G2, G3, G4, H1, I4, F8, F9 |
| 7 nur gelöschtes Board, archiviert | Kontrollpaar K3, K4, B1, B2, B3, B4, C5, F2, F5, F6, F7, Abschnitt K: K1 |
| 8 Entzug bleibt wirksam | F1, F4, E6, I3, Abschnitt K: K2 |
| 9 Antwortzeit | J1 (Zähler im Gate, nicht Wanduhr) |
| ohne eigenes Kriterium | J4 Fehlerpfad (Protokoll nur Filternamen, Technische Überlegungen) |

## Betroffene Verzeichnisstruktur
Logik im Topic `Source/KanbanE.BL/Aufgaben/Liste/` (Abfrageform, Repository, Interactor) und `Source/KanbanE.BL/Boards/Platzierung/` sowie `Boards/Rechte/` (Sichtbarkeit, Bearbeitungsrecht); Adapter `Source/KanbanE.Web/Aufgaben/`; Tests gespiegelt in `KanbanE.BL.Tests`, `KanbanE.BL.IntegrationTests`, `KanbanE.AcceptanceTests` (Testsprache für „Aufgabe ohne Board“).

## Technische Überlegungen

Vorplanung (Bubbles der WBS, F0167) — welche Bausteine es am Ende werden, entscheidet der entwickler:

1. **Sicht** (B1844): Aufgabe + Aufrufer → sichtbar; ein Fragment „kein Platz auf einem nicht gelöschten Board“ plus (Superadmin oder Anleger und (keine Platzzeile oder `BoardRecht`-Zeile auf einem gelöschten Board der Aufgabe)) in allen fünf Fassungen: `Aufgabensichtbarkeit.IstSichtbar` (auch Nummernweg), `PlatzRepository.LiesVerwaisteAufgabe(n)`, Zweig 2, Zahl; dazu `SichtbarePlaetze.IstEigeneOhneBoard` — eine Regel (ADR-0123 Nr. 2 mit Nachtrag), Architekturtest „ein Fragment“.
2. **Recht** (B1845): `Bearbeitungsrecht.Gilt` für den Anleger einer Aufgabe ohne Platz.
3. **Testumgebung** (B1846): Aufgabe über den echten Weg anlegen, danach Platzzeilen entfernen (wie `AufgabenOhneAktivesBoard`); gelöschte Boards über die echten Wege; Welt-Regel W1 (`mq`: `Benutzer.Id` ≠ `Person.Id`).
4. **Positivliste** (B1847): `ohneboard`, `gesamt` in `Aufgabenabfrageform`, Widersprüche → `FormFalsch`.
5. **Seitenabfrage** (B1848): zwei Zweige `UNION ALL`, je `TOP (limit + 1)`, `OPTION (RECOMPILE)` (ADR-0123 Nr. 3).
6. **Zahl** (B1849): rechtsgetrieben, `OPTION (RECOMPILE)` (ADR-0123 Nr. 4).
7. **Interactor und Adapter** (B1850): `Aufgabenseite` mit `Gesamt?`, Beschreibung.
8. **Wächter** (B1851): Äquivalenz der Ausdrucksformen, Differenztest, Abtastung A00144 S1–S6 mit „eigene/fremde Aufgabe ohne Board“.
9. **Bestandstests umstellen** (B1861).
10. **Messreihe** (B1852).

Keine Migration, kein neuer Index (nur, wenn die Messreihe ihn verlangt). Fehlerpfad: Datenbankfehler → 500 mit Protokollzeile ohne Filterwerte (ADR-0123 „Betrieb“).

**Bestandstests kippen** (B1861): `AufgabenOhneAktivesBoard.PruefeGeloeschtesBoardAsync` und `PruefeVerwaisteAufgabeAsync` (R00137) lassen `mi` die Aufgabe anlegen und erwarten 404. Sie werden geteilt in Aufgabenwege (Anleger mit Recht und Superadmin Erfolg, Dritte 404 byte-gleich unbekannt) und Boardwege (404/409 unverändert); kein „404 für Dritte“-Test fällt weg — die Zahl der 404-Zellen für Dritte ist danach nicht kleiner (Zählung im Test). R00137 ist im Kriterium zur Aufgabe nur auf gelöschtem Board nachgezogen.

## Tests
Unit: `Aufgabenabfrageform` (Positivliste, Widersprüche). Integration gegen SQL Server: Sicht, Recht, Seite, Zahl, Äquivalenz, Differenz. Akzeptanz (API): Sitzung und Key, Byte-Gleichheit. Kein E2E.

## Abhängigkeiten
- Abhängig von: F0112 / R00143 „Seite, Direktweg und sechs Filter“ (gebaut auf `main`; WBS-Status noch `rot`)
- Blockiert: F0168 / R00173 „Seite Aufgabenliste“; I0129 „Auf ein Board legen und vom Board nehmen“ (Recht des Anlegers)

## Offene Fragen
- keine (gelöschte Boards entschieden: PO 2026-12-16 Z. 591, Q1 = B Z. 593; Q2–Q5, Q7, Q8 bestätigt Z. 594–600)

## Manuelle Vorbereitungstätigkeiten
- keine

## Manuelle Nachbereitungstätigkeiten
- keine

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute sieht eine Aufgabe ohne Board nur der Superadmin; wer sie angelegt hat, verliert sie aus den Augen, obwohl der Auftrag verlangt, dass sie in der Aufgabenliste sichtbar bleibt. Wenn die Sichtbarkeitsregel an ihrer einen Stelle den Anleger aufnimmt, erben Liste, Einzelweg und alle Schreibwege die Sicht, ohne dass ein Weg eine Ausnahme bekommt; der zweite Zweig der Seitenabfrage holt diese Aufgaben in die Anlagefolge, ohne die gemessen schnelle Abfrage über die Boardrechte zu verlangsamen. `ohneboard` und `gesamt` sind die zwei Fragen, die die Seite (R00173) für ihre Reiter und die Zahl stellt — als Filter am selben Weg bekommen Agenten dieselben Möglichkeiten. Der Hebel liegt am Weg und nicht an der Oberfläche, weil nur dort die Zugriffsgrenze und die Antwortzeit entschieden werden.

## Missing-Docs
- Glossar: „Aufgabe ohne Board“, „Anleger“, „Zuständige“, „Seite (einer Liste)“.

## Notizen
- Verworfene Alternativen (Q1): A — Anleger sieht nach dem Löschen auch mit vorher entzogenem Recht (hebt einen Entzug durch ein fremdes Ereignis auf, ADR-0046); C — für gelöschte Boards nur der Superadmin (nimmt R00110 „bleiben ohne Board bestehen“ dem Anleger).
- Verworfene Alternativen (ADR-0123): ein ODER im Sichtbarkeitsprädikat (gemessen bis 1 865 ms); je Reiter ein eigener Weg (dreifache Beschreibung); Zahl bei jeder Seite (277–578 ms); Zuständige sehen mit (PO #128 (2): nein).
- Umfang: 10 Bubbles (B1844–B1852, B1861), 22–30 Einheiten nach Aufwandsspalte (gezählt, nicht geschätzt; vorher 18–26).
- **Berichtigungen** (über `/anforderung review`, still nach Empfehlung; 2026-12-16, Lauf 128-planer-2, Anlass PO Z. 591–600, Angriffsmatrix-I0128, Bericht 128-architekt-2): Definition „ohne Board“ mit Variante B in Beschreibung und Funktionalen Anforderungen; Kriterium 4 um Q2/Q3; Kriterien 6 und 7 (fremde Aufgabe, Zuständige) gebündelt; neu Kriterium 7 (nur gelöschtes Board, archiviert) und 8 (Entzug bleibt wirksam, F1); Zuordnung Muss-Zeile → Kriterium; Offene Frage geschlossen; User Stories unverändert.
