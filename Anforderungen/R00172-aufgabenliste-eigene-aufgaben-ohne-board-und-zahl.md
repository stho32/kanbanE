---
id: R00172
status: Neu
datum: 2026-12-16
---

# R00172: Aufgabenliste — eigene Aufgaben ohne Board und Zahl

## Beschreibung

Wer eine Aufgabe angelegt hat, die auf keinem Board liegt, findet sie wieder: in der Liste `GET /api/aufgaben` an ihrer Stelle in der Anlagefolge, gezielt mit `ohneboard=ja`, und er darf sie lesen und bearbeiten wie der Superadmin. Auf Wunsch (`gesamt=ja`) nennt die erste Seite, wie viele Aufgaben zu den Filtern passen. Niemand sonst — auch keine Zuständige — erfährt von einer fremden Aufgabe ohne Board: nicht in einer Seite, nicht in der Zahl, nicht über ihre GUID, nicht über einen Schreibweg.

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
- Eine Aufgabe ohne Board sieht und bearbeitet nur, wer sie angelegt hat, und der Superadmin — über Sitzung und Key gleich.
- `GET /api/aufgaben` nimmt `ohneboard=ja` (nur Aufgaben ohne Board, die der Aufrufer sieht) und `gesamt=ja` (Feld `gesamt` in der Antwort) an.
- `ohneboard` zusammen mit `board` oder `spalte`, `gesamt` zusammen mit `nach` und jeder andere Wert als `ja` sind 400 `lesen.filter-ungueltig`.
- Ohne `gesamt=ja` trägt die Antwort kein Feld `gesamt`.

## Nicht-funktionale Anforderungen
- Performance: jede Seite und jede Zahl p95 < 300 ms bei 100 000 Aufgaben für jeden Benutzer, auch nachdem der Superadmin zuerst gerufen hat; die Zahl des Superadmins < 1 s (Messreihe, nicht Gate).
- Sicherheit: Zugriffsgrenze wird erweitert (Label `sicherheit`); Angriffsmatrix vor dem Bau.

## Akzeptanzkriterien

### Liste und Zahl
- [ ] Gegeben `mi` sieht 120 Aufgaben auf drei Boards (130 Karten, 10 auf zwei Boards) und hat zwei Aufgaben ohne Board angelegt, `jb` eine, wenn `mi` mit Sitzung oder mit ihrem Key die Liste mit `limit=50&gesamt=ja` liest und `weiter` folgt, dann kommt jede der 122 Aufgaben genau einmal in Anlagefolge (50, 50, 22) und die erste Seite nennt `gesamt` 122 (130 − 10 + 2).
- [ ] Gegeben derselbe Bestand, wenn `mi` mit `ohneboard=ja` liest, dann kommen genau ihre zwei Aufgaben ohne Board; der Superadmin bekommt drei; wer keine eigene Aufgabe ohne Board hat, bekommt eine leere Seite (200, `weiter` leer).
- [ ] Gegeben derselbe Bestand, wenn `mi` mit `gesamt=ja&label=ui` liest und 12 ihrer Aufgaben das Label „ui“ tragen, dann ist `gesamt` 12 und gleich der Zahl der Aufgaben über alle Seiten desselben Filters.
- [ ] Gegeben derselbe Bestand, wenn `mi` `ohneboard=ja` zusammen mit `board` oder `spalte`, `gesamt=ja` zusammen mit `nach`, oder `ohneboard`/`gesamt` mit einem anderen Wert als `ja` ruft, dann antwortet kanbanE 400 `lesen.filter-ungueltig`.

### Sicht und Recht der Aufgabe ohne Board
- [ ] Gegeben `mi` hat „Angebot prüfen“ ohne Board angelegt, wenn sie es über die GUID liest und den Fortschritt auf 40 % setzt, dann antwortet kanbanE 200 mit `boards: []` und der Fortschritt steht danach bei 40 %.
- [ ] Gegeben `jb` hat eine Aufgabe ohne Board angelegt, wenn `mi` die Liste (jede Seite, `weiter`, `gesamt`), die GUID oder einen Schreibweg dieser Aufgabe ruft, dann ist jede Antwort Byte für Byte gleich der Antwort in einer Welt ohne diese Aufgabe bzw. für eine unbekannte GUID (404).
- [ ] Gegeben `jb` ist Zuständige an einer Aufgabe ohne Board, die `mi` angelegt hat, wenn `jb` Liste, Zahl oder GUID ruft, dann sieht `jb` sie nicht (nicht in der Seite, nicht gezählt, 404) (PO #128 (2): „Nur der Anleger und der Superadmin sehen und öffnen sie“).

### Antwortzeit und Beschreibung
- [ ] Gegeben der Messbestand mit 100 000 Aufgaben und fünf Benutzern, wenn die Messreihe am Programm mit dem Superadmin zuerst und zuletzt läuft (`limit=50` und `200`, mit und ohne `ohneboard`, `gesamt` und Filter, auch die Form ohne neue Filter aus R00143), dann liegt jede Seite und jede Zahl bei p95 < 300 ms, die Zahl des Superadmins < 1 s — abgenommen im Messbericht, nicht im Gate.
- [ ] Gegeben die Endpunktbeschreibung, wenn ein Agent sie liest, dann nennt sie `ohneboard` und `gesamt` mit je einem Beispiel und den Satz „Aufgaben ohne Board siehst du nur, wenn du sie angelegt hast.“; die Kurzform bleibt ≤ 24 576 B, die Vollform ≤ 49 152 B (Grenzen nicht angehoben).

Ebene je Kriterium (Vorschlag): 1–7 Integration gegen den Interactor (Treiber in-process), dazu je ein Akzeptanztest über den echten Einstieg für Sitzung und Key (Kriterium 1) und für die Byte-Gleichheit (Kriterium 6); 8 Messung am Programm; 9 `BeschreibungspruefungTests`. Kein Browser.

## Betroffene Verzeichnisstruktur
Logik im Topic `Source/KanbanE.BL/Aufgaben/Liste/` (Abfrageform, Repository, Interactor) und `Source/KanbanE.BL/Boards/Platzierung/` sowie `Boards/Rechte/` (Sichtbarkeit, Bearbeitungsrecht); Adapter `Source/KanbanE.Web/Aufgaben/`; Tests gespiegelt in `KanbanE.BL.Tests`, `KanbanE.BL.IntegrationTests`, `KanbanE.AcceptanceTests` (Testsprache für „Aufgabe ohne Board“).

## Technische Überlegungen

Vorplanung (Bubbles der WBS, F0167) — welche Bausteine es am Ende werden, entscheidet der entwickler:

1. **Sicht** (B1844): Aufgabe + Aufrufer → sichtbar; `Aufgabensichtbarkeit.IstSichtbar`, `PlatzRepository.LiesVerwaisteAufgabe(n)` mit Anleger, `SichtbarePlaetze.IstEigeneOhneBoard` — eine Regel (ADR-0123 Nr. 2).
2. **Recht** (B1845): `Bearbeitungsrecht.Gilt` für den Anleger einer Aufgabe ohne Platz.
3. **Testumgebung** (B1846): Aufgabe über den echten Weg anlegen, danach Platzzeilen entfernen (wie `AufgabenOhneAktivesBoard`).
4. **Positivliste** (B1847): `ohneboard`, `gesamt` in `Aufgabenabfrageform`, Widersprüche → `FormFalsch`.
5. **Seitenabfrage** (B1848): zwei Zweige `UNION ALL`, je `TOP (limit + 1)`, `OPTION (RECOMPILE)` (ADR-0123 Nr. 3).
6. **Zahl** (B1849): rechtsgetrieben, `OPTION (RECOMPILE)` (ADR-0123 Nr. 4).
7. **Interactor und Adapter** (B1850): `Aufgabenseite` mit `Gesamt?`, Beschreibung.
8. **Wächter** (B1851): Äquivalenz der drei Ausdrucksformen, Differenztest, Abtastung A00144 S1–S6 mit „eigene/fremde Aufgabe ohne Board“.
9. **Messreihe** (B1852).

Keine Migration, kein neuer Index (nur, wenn die Messreihe ihn verlangt). Fehlerpfad: Datenbankfehler → 500 mit Protokollzeile ohne Filterwerte (ADR-0123 „Betrieb“).

**Bestandstest kippt**: `AufgabenOhneAktivesBoard.PruefeVerwaisteAufgabeAsync` (R00137, Kriterium „eine verwaiste Aufgabe … `mi` bekommt 404“) lässt `mi` die Waise anlegen; mit der Anleger-Regel sieht `mi` sie. Der Test wird auf eine Waise umgestellt, die `mi` nicht angelegt hat (z. B. von `jb`); die Aussage von R00137 (fremde Waise 404, Superadmin ändert) bleibt.

## Tests
Unit: `Aufgabenabfrageform` (Positivliste, Widersprüche). Integration gegen SQL Server: Sicht, Recht, Seite, Zahl, Äquivalenz, Differenz. Akzeptanz (API): Sitzung und Key, Byte-Gleichheit. Kein E2E.

## Abhängigkeiten
- Abhängig von: F0112 / R00143 „Seite, Direktweg und sechs Filter“ (gebaut auf `main`; WBS-Status noch `rot`)
- Blockiert: F0168 / R00173 „Seite Aufgabenliste“; I0129 „Auf ein Board legen und vom Board nehmen“ (Recht des Anlegers)

## Offene Fragen
- **Aufgaben, die nur auf gelöschten Boards liegen** (an den product-owner, vor dem Bau): R00110 (Z. 47) und die Oberfläche beim Löschen sagen „sie bleiben ohne Board bestehen“, der Auftrag Z. 219 „eine Aufgabe auf keinem Board bleibt in der Aufgabenliste sichtbar“ — ADR-0123 zählt aber nur Aufgaben **ohne jede Platzzeile** als „ohne Board“; eine Aufgabe auf einem gelöschten Board behält ihre Platzzeile und stünde in keinem Zweig: für den Anleger still verloren. Empfehlung: „ohne Board“ heißt „auf keinem nicht gelöschten Board“ (archivierte Boards zählen weiter als Board, sie lassen sich zurückholen); dann ändert sich Zweig 2 und die Zahl um diese Bedingung, und R00137 (Aufgabe nur auf gelöschtem Board: Superadmin wie `mi` 404) gilt für sie nicht mehr — architekt misst Zweig 2 nach. Bis zur Antwort baut F0167 die Fassung der ADR (keine Platzzeile); die Kriterien oben gelten in beiden Lesarten.

## Manuelle Vorbereitungstätigkeiten
- keine

## Manuelle Nachbereitungstätigkeiten
- keine

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute sieht eine Aufgabe ohne Board nur der Superadmin; wer sie angelegt hat, verliert sie aus den Augen, obwohl der Auftrag verlangt, dass sie in der Aufgabenliste sichtbar bleibt. Wenn die Sichtbarkeitsregel an ihrer einen Stelle den Anleger aufnimmt, erben Liste, Einzelweg und alle Schreibwege die Sicht, ohne dass ein Weg eine Ausnahme bekommt; der zweite Zweig der Seitenabfrage holt diese Aufgaben in die Anlagefolge, ohne die gemessen schnelle Abfrage über die Boardrechte zu verlangsamen. `ohneboard` und `gesamt` sind die zwei Fragen, die die Seite (R00173) für ihre Reiter und die Zahl stellt — als Filter am selben Weg bekommen Agenten dieselben Möglichkeiten. Der Hebel liegt am Weg und nicht an der Oberfläche, weil nur dort die Zugriffsgrenze und die Antwortzeit entschieden werden.

## Missing-Docs
- Glossar: „Aufgabe ohne Board“, „Anleger“, „Zuständige“, „Seite (einer Liste)“.

## Notizen
- Verworfene Alternativen (ADR-0123): ein ODER im Sichtbarkeitsprädikat (gemessen bis 1 865 ms); je Reiter ein eigener Weg (dreifache Beschreibung); Zahl bei jeder Seite (277–578 ms); Zuständige sehen mit (PO #128 (2): nein).
- Umfang: 9 Bubbles (B1844–B1852), Untergrenze 18–26 Einheiten nach Aufwandsspalte (gezählt, nicht geschätzt).
