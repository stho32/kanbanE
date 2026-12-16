---
id: R00166
status: Neu
datum: 2026-12-16
---

# R00166: Abhängigkeiten über die API setzen, lesen und entfernen

## Beschreibung

Wer an einer Aufgabe bearbeiten darf, hält über die API fest, welche anderen Aufgaben sie braucht (Depends On) und mit welchen sie verwandt ist (Relates To); die Gegenrichtung „gebraucht von“ (Required By) ist dieselbe Beziehung aus Sicht des Vorgängers. kanbanE weist jede Kante ab, die einen Kreis schließen würde, auch über Aufgaben, die der Aufrufer nicht sieht, und leitet beim Lesen ab, ob eine Aufgabe noch auf einen offenen Vorgänger wartet. Leseantwort und Karte nennen das „wartet auf“ mit der Nummer, ohne je etwas Unsichtbares zu zeigen.

Diese Anforderung klammert das Feature F0154 (Karte K1 von I0109 Abhängigkeiten). Die Oberfläche (F0155, R00167), der Weckruf offener Sichten (F0156, R00168) und „archiviert beendet das Warten“ (F0157, mit I0111) sind eigene Slices.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 3 (Aufgaben unabhängig von Boards, Abhängigkeiten als eigene Beziehung über die GUID), Leitplanke 6 (Mensch und Agent auf demselben Weg mit denselben Rechten), Leitplanke 12 (Board in unter 1 s auch bei großer Abschlussspalte).

### Domänenbezug
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md)
- [Karte](../Dokumentation/Domaenenwissen/D00007-karte.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Abschlussspalte](../Dokumentation/Domaenenwissen/D00004-abschlussspalte.md) (die Erledigt-Spalte eines Boards ist die Wahl „Erledigt heißt“, ohne Wahl die Abschlussspalte)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)
- [Historie](../Dokumentation/Domaenenwissen/D00015-historie.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md), [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)

Begriffe (PO #109 (6)): **braucht** (Depends On, Vorgänger), **gebraucht von** (Required By, dieselbe Zeile aus Sicht des Vorgängers), **verwandt** (Relates To, ungerichtet, ohne Wirkung); **wartet auf** ist der Zustand, nicht die Beziehung. Ein Vorgänger ist **offen**, solange er nicht erledigt ist; **erledigt** heißt: er liegt auf mindestens einem aktiven Board und auf **jedem** seiner aktiven Boards in dessen Erledigt-Spalte (PO #109 (1), (1b)).

## User Stories

### US-1
**Reihenfolge festhalten**

Als Entwicklerin `mi` mit `bearbeiten` auf „Entwicklung“ (oder ihr Agent mit dem Key „factory“) möchte ich festhalten, dass `entwicklung#1` die Aufgabe `entwicklung#2` braucht, damit jeder sieht, dass `#1` erst nach `#2` angefangen werden soll.

**Szenario: setzen und wieder freigeben**
- **Gegeben** `#1` und `#2` liegen auf „Entwicklung“ in „Zu erledigen“
- **Wenn** `mi` `PUT /api/aufgaben/<#1>/braucht/<#2>` sendet
- **Dann** antwortet die API 200 mit der Leseantwort von `#1`, die `#2` unter `braucht` mit `wartet: true` nennt
- **Und** die Board-Antwort nennt an der Karte `#1` `wartet` mit der Nummer 2; die Leseantwort von `#2` nennt `#1` unter `gebrauchtVon`

**Szenario: Vorgänger erledigt**
- **Gegeben** `#1` braucht `#2`
- **Wenn** `#2` in die Erledigt-Spalte von „Entwicklung“ bewegt wird
- **Dann** nennt das nächste Lesen von `#1` `#2` mit `wartet: false` und die Board-Antwort nennt an der Karte `#1` kein `wartet` mehr; die Kante bleibt

**Szenario: Kreis**
- **Gegeben** `#1` braucht `#2` und `#2` braucht `#3`
- **Wenn** `mi` setzt, dass `#3` `#1` braucht
- **Dann** antwortet die API 409 `abhaengigkeit.kreis`, das Fenster zeigt „#1 braucht schon (direkt oder über andere Aufgaben) #3. Das ergäbe einen Kreis.“, und nichts ist geändert

### US-2
**Verwandte Aufgaben**

Als Entwicklerin `mi` möchte ich `#1` mit `#4` als verwandt markieren, damit beide aufeinander verweisen, ohne dass eine auf die andere wartet.

**Szenario: verwandt**
- **Gegeben** `#1` braucht `#2`
- **Wenn** `mi` `PUT /api/aufgaben/<#1>/verwandt/<#4>` und danach `PUT /api/aufgaben/<#2>/verwandt/<#1>` sendet
- **Dann** nennen `#1` und `#4` einander unter `verwandt`, ebenso `#1` und `#2`, keine wartet deswegen, und es gibt keine Kreisprüfung

### US-3
**Nichts verraten, nichts erlauben**

Als `jb`, eingeladen auf „Entwicklung“ und ohne Sicht auf „Personal“, möchte ich, dass ich Abhängigkeiten weder setzen noch aus ihnen etwas über „Personal“ erfahren kann, damit die Sichtbarkeitsgrenze hält.

**Szenario: eingeladen**
- **Gegeben** `jb` ist auf „Entwicklung“ eingeladen
- **Wenn** er auf einem der vier Wege mit Sitzung oder Key schreibt
- **Dann** antwortet die API 403 `recht.fehlt` und nichts ist geändert

**Szenario: unsichtbarer Vorgänger**
- **Gegeben** `#1` auf „Entwicklung“ braucht `personal#5`, das nur auf „Personal“ liegt
- **Wenn** ein Leser ohne Sicht auf „Personal“ `#1` liest oder das Board „Entwicklung“ ansieht
- **Dann** sind Leseantwort und Board-Antwort byte-gleich zu einer Welt ohne diese Kante

## Funktionale Anforderungen

- Vier Wege: `PUT` und `DELETE` auf `/api/aufgaben/{guid}/braucht/{vorgaenger}` und `/api/aufgaben/{guid}/verwandt/{andere}`, ohne Körper; Erfolg und Wiederholung antworten 200 mit der Leseantwort der Aufgabe im Pfad.
- Das Recht `bearbeiten` gilt an der Aufgabe im Pfad; das Gegenstück muss der Aufrufer nur sehen.
- Kein Weg ändert Version oder Änderungszeit einer der beiden Aufgaben.
- Je geänderter Kante eine Historienzeile an der Aufgabe im Pfad (`aufgabe.braucht`, `aufgabe.braucht-entfernt`, `aufgabe.verwandt`, `aufgabe.verwandt-entfernt`, Werte per Id) und nach dem Commit je Board einmal `aufgabe.geaendert` für beide Aufgaben; eine Wiederholung schreibt und meldet nichts.
- `GET /api/aufgaben/{guid}` nennt `abhaengigkeiten` mit `braucht`, `gebrauchtVon`, `verwandt`, je Eintrag `aufgabe`, `kreis`, `nummer`, `titel`, `wartet`, nur für sichtbare Gegenstücke.
- Die Board-Antwort nennt je Karte mit offenem sichtbaren Vorgänger `wartet` mit `anzahl` und höchstens drei Nummern aufsteigend, ohne Titel.
- Obergrenzen als Konstanten, keine Einstellung: 20 Vorgänger, 200 Nachfolger, 50 verwandte je Aufgabe.
- Keine Aufgabe braucht sich selbst oder ist mit sich selbst verwandt: beide Arten antworten 400 `abhaengigkeit.selbst`, bevor die Datenbank gefragt wird (ADR-0120 N3).
- Sind die Schreibwege überlastet, antworten sie 503 `abhaengigkeit.beschaeftigt` mit `Retry-After: 1` und ändern nichts; Lesen bleibt davon unberührt (ADR-0120 N2).

## Nicht-funktionale Anforderungen

- Performance: „wartet auf“ einer Kartenseite kostet eine Anweisung je Seite und liest unabhängig von der Größe der Erledigt-Spalte gleich viele Zeilen (K10); gemessen als Zähler, nicht als Wanduhr.
- Verfügbarkeit: wer auf das Schreiben einer Abhängigkeit wartet, hält keine Datenbankverbindung; viele gleichzeitige Schreiber eines Kontos verlangsamen weder Board noch Aufgabe (K11, Matrix Z63).
- Sicherheit: kein Lesepfad nennt ein unsichtbares Gegenstück; hingenommen sind genau die Bits der Liste ADR-0120 N4 (Kreis, zu verzweigt, Obergrenze, Wartezustand, Weckruf; PO #109 (2), (14), (15)), jede weitere Aussage über Unsichtbares ist ein Befund; die Kreisabweisung nennt nie Pfad, Länge oder Zwischenaufgabe; alle Schreibwege hinter einem Schreibplatz und unter einem Schloss.
- Betrieb: Datenbankfehler 500 mit Protokollzeile `aufgabe.abhaengigkeit` (Aufgabe-Id, Gegenstück-Id, Art, Richtung, Ergebnis, besuchte Zahl), nie Titel oder Nummer; Überlast zählt `abhaengigkeit.beschaeftigt` im Protokoll.

## Akzeptanzkriterien

Vorschlag der Testebene je Kriterium in Klammern (Interactor = Integrationstest gegen den Interactor, Akzeptanz = über das echte Programm).

**Abnahme aus der Angriffsmatrix** (`Dokumentation/Sicherheit/Angriffsmatrix-I0109.md`, Karte #109): jede Muss-Zeile gehört mit ihrer Abnahme-Probe im Wortlaut der Matrix zur Abnahme dieser Anforderung; die Matrix bleibt der eine Ort der Probe. Zuordnung: K1 — Z40, Z46, Z47 (dazu Sollte Z04, Z05) · K2 — Z41, Z42 · K3 — Z50, Z51 (Fremdhalter statt Haken, ADR-0120 N2) · K4 — Z43, Z44, Z45 · K5, K6 — Z72, Z73 · K7 — Z26, Z30, Z31, Z80, Z81 · K8 — Z01–Z03, Z06–Z10, Z20–Z25, Z27–Z29, Z61, Z70, Z71, Z77 · K9 — Z60 · K10 — Z75 · K11 — Z63, Z66. Sollte-Zeilen (Z11, Z52, Z54, Z62, Z64, Z65, Z74, Z76, Z78, Z82) halten nichts auf.

### Kreis (Fertig-Kriterium von I0109)
- [ ] **K1** Gegeben `#1` braucht `#2` und `#2` braucht `#3`, wenn `#3` `#1` brauchen soll, dann antwortet die API 409 `abhaengigkeit.kreis`, das Fenster zeigt „#1 braucht schon (direkt oder über andere Aufgaben) #3. Das ergäbe einen Kreis.“, und Kanten, Historie und Meldungen sind unverändert; `#1` braucht `#1` antwortet 400 `abhaengigkeit.selbst`, das Fenster zeigt „Eine Aufgabe kann sich nicht selbst brauchen.“; `#1` verwandt `#1` antwortet 400 `abhaengigkeit.selbst`, das Fenster zeigt „Eine Aufgabe kann nicht mit sich selbst verwandt sein.“ — auch wenn die zweite GUID groß geschrieben oder mit `%2D` kodiert ist, und in beiden Fällen ohne Datenbankzugriff; die API antwortet nur mit Status und Code (`{"fehler":"<code>"}`, kein Satz), die Sätze werden im Fenster abgenommen (R00167 K7, WBS B1797; PO #109 (16)) (Interactor, Akzeptanz)
- [ ] **K2** Gegeben `#1` braucht `#2` und `#2` braucht `#3` einmal über ein sichtbares `#2` und einmal über ein `#2`, das der Aufrufer nicht sieht, wenn `#3` `#1` brauchen soll, dann sind beide Antworten byte-gleich (Status und Körper) und nennen keine weitere Nummer, keinen Titel und keine Länge (Akzeptanz)
- [ ] **K3** Gegeben zwei bestehende Ketten `#5`→`#6` und `#7`→`#8` (jeweils „braucht“), wenn gleichzeitig `#8` `#5` und `#6` `#7` brauchen soll, dann ist genau eine der beiden Kanten gesetzt, die andere bekommt 409 `abhaengigkeit.kreis`, und im Graphen steht kein Kreis — deterministisch geprüft: ein Fremdhalter hält die Sperre und schreibt die schließende Gegenkante, der zweite Aufruf wartet und bekommt nach dessen Commit 409 (ADR-0120 N2) (Interactor)
- [ ] **K4** Gegeben eine Kette, über die von `#2` aus mehr als 2 000 Aufgaben oder mehr als 100 Ebenen erreichbar sind, wenn `#1` `#2` brauchen soll, dann antwortet die API 409 `abhaengigkeit.zu-verzweigt`, das Fenster zeigt „Die Aufgaben hängen zu verzweigt voneinander ab, ein Kreis lässt sich nicht mehr ausschließen. Nichts wurde geändert; entferne zuerst eine andere Abhängigkeit.“; genau 2 000 Aufgaben bzw. 100 Ebenen werden noch geprüft (Interactor)

### wartet auf
- [ ] **K5** Gegeben `#1` braucht `#2`, `#2` liegt auf „Entwicklung“ in „In Arbeit“, wenn `#1` gelesen und das Board angesehen wird, dann nennt die Leseantwort `#2` mit `wartet: true` und die Karte `#1` `wartet` mit `anzahl: 1` und der Nummer 2; nach dem Bewegen von `#2` in die Erledigt-Spalte `wartet: false` und kein `wartet` an der Karte; zurück bewegt wieder wie vorher (Akzeptanz)
- [ ] **K6** Gegeben `#2` liegt in der Erledigt-Spalte von „Entwicklung“ und zugleich auf „Personal“ in „In Arbeit“, wenn `#1` (braucht `#2`) gelesen wird, dann wartet `#1`; liegt `#2` auf beiden Boards in der Erledigt-Spalte oder ist „Personal“ archiviert, wartet `#1` nicht; liegt `#2` auf keinem aktiven Board, wartet `#1` (Interactor)

### Gegenrichtung, verwandt, Wiederholung
- [ ] **K7** Gegeben `#1` braucht `#2`, wenn `#2` gelesen wird, dann nennt es `#1` unter `gebrauchtVon`; `#1` verwandt `#4` erscheint bei beiden unter `verwandt`, wartet nicht und ist auch neben „braucht“ derselben zwei Aufgaben erlaubt; dasselbe `PUT` noch einmal und ein `DELETE` auf eine nicht bestehende Kante antworten 200, schreiben keine Historienzeile und senden keine Meldung; Version beider Aufgaben bleibt gleich (Interactor, Akzeptanz)

### Rechte und Sichtbarkeit
- [ ] **K8** Gegeben `jb` eingeladen auf „Entwicklung“, wenn er auf einem der vier Wege mit Sitzung oder mit Key schreibt, dann 403 `recht.fehlt` ohne Wirkung; ist das Gegenstück für `mi` unsichtbar oder gibt es die GUID nicht, antwortet die API byte-gleich 404 `aufgabe.nicht-gefunden`, das Fenster zeigt „Aufgabe nicht gefunden.“; ein Leser ohne Sicht auf `personal#5` bekommt eine Leseantwort von `#1` und eine Board-Antwort byte-gleich zu einer Welt ohne die Kante `#1` braucht `personal#5` — das gilt für Leseantwort und Board-Antwort; die Weckmeldung `aufgabe.geaendert` ist davon ausgenommen und nennt nie den Vorgänger (PO #109 (15), R00168 K7); ein Agent mit Key „factory“ und `X-KanbanE-Wer: mi` setzt eine Kante, die Historie nennt `mi` (Akzeptanz)

### Obergrenzen
- [ ] **K9** Gegeben `#1` braucht 20 Aufgaben, wenn eine 21. dazukommen soll, dann 409 `abhaengigkeit.zu-viele`, das Fenster zeigt „Eine Aufgabe kann höchstens 20 andere brauchen.“; wird `#2` schon von 200 Aufgaben gebraucht, dann für die 201. 409 `abhaengigkeit.ziel-voll`, das Fenster zeigt „#2 wird schon von 200 Aufgaben gebraucht — mehr geht nicht.“; verwandt analog mit 50: „Eine Aufgabe kann mit höchstens 50 anderen verwandt sein.“ bzw. „#2 ist schon mit 50 Aufgaben verwandt — mehr geht nicht.“; genau 20, 200 und 50 sind erlaubt (Interactor)

### Board bleibt schnell
- [ ] **K10** Gegeben ein Board mit einer Kartenseite von 51 Karten, jede mit 20 Vorgängern, und einer Erledigt-Spalte mit 1 000 bzw. 10 000 Karten, wenn das Board gelesen wird, dann kostet „wartet auf“ eine Anweisung je Seite und liest bei 1 000 und bei 10 000 Karten gleich viele Zeilen (Zähler; Rechnung: höchstens 51 × 20 = 1 020 Kanten mal Plätze je Vorgänger, keine Zeile der Erledigt-Spalte außer den Plätzen dieser Vorgänger) (Interactor)

### Schreibwege unter Last
- [ ] **K11** Gegeben ein Fremdhalter hält die Sperre der Abhängigkeiten, wenn `mi` 150 gleichzeitige gültige `PUT` sendet und währenddessen im Takt das Board „Entwicklung“ und `#1` gelesen werden, dann wartet höchstens eine Sitzung der Instanz auf eine Sperre, jede der 150 Antworten ist 200, 409 oder 503 `abhaengigkeit.beschaeftigt` mit `Retry-After: 1` (nie 500), mindestens 117 sind 503 (Rechnung: 150 − (32 Wartende + 1 Halter) = 117), keine 503 hat etwas geändert, und jeder Lesezugriff antwortet 200 (Antwortzeit unter 3 s nur beobachtet, kein Gate); eine Abweisung mit 400, 401, 403 oder 404 belegt weder Schreibplatz noch Sperre (Akzeptanz, Messprobe Matrix Z63; Interactor für Z66)

## Betroffene Verzeichnisstruktur

Logik im Themenordner `Source/KanbanE.BL/Aufgaben/Abhaengigkeiten/` (A00179), Migration `Source/KanbanE.BL/Migrationen/0057_aufgabe_abhaengigkeiten.sql`, dünne Adapter in `Source/KanbanE.Web/Aufgaben/`, Kartenfeld in `Source/KanbanE.BL/Boards/Ansicht/`; Tests spiegeln die Themenordner.

## Technische Überlegungen

Vorplanung, nicht Vertrag — welche Bubbles es werden, entscheidet der entwickler (WBS F0154, B1783–B1793, B1803): Probe → Migration → Kreissuche als Testorakel → Stapel (produktiv) → Schreibplatz → Lesen (Fenster, Karte) → zwei Interactors → vier Wege → Sichtbarkeit und Architekturtests → Testfälle mit Messprobe.

### Ablauf
Reihenfolge der Abweisungen nach ADR-0120 N2 Festlegung B (ersetzt die Reihenfolge von Entscheidung 4):
1. **Tür**: 401 → Form beider GUIDs (400 `aufgabe.ungueltig`) → Selbstbezug als geparste GUID, beide Arten (400 `abhaengigkeit.selbst`) → Körper (413).
2. **Leseprüfung ohne Schloss** auf einer eigenen Verbindung, die vor dem Warten zurückgegeben wird: Aufgabe im Pfad sichtbar (404) → Recht `bearbeiten` (403) → Gegenstück sichtbar (404 byte-gleich) → (ab I0111: Aufgabe archiviert 409).
3. **Schreibplatz** anfordern (ein Platz, höchstens 32 Wartende, Wartefrist 5 s; voll oder Frist vorbei → 503 `abhaengigkeit.beschaeftigt` mit `Retry-After: 1`).
4. **Ein Stapel in einer Transaktion**: `SET LOCK_TIMEOUT` 5 s → `UPDLOCK` auf `dbo.AbhaengigkeitSperre` → beide Aufgaben bestehen noch (404) → Obergrenzen (409) → nur beim Setzen von braucht: Kreis als Schleife je Ebene, Deckel 2 000/100 als Parameter (409) → Einfügen bzw. Löschen, Historienzeile → Commit → Platz frei. `LOCK_TIMEOUT` oder Befehlsfrist → 503, nichts geändert.
5. **Nach dem Commit**: je Board der beiden Aufgaben einmal `aufgabe.geaendert`.

### Grobentwurf
Nach ADR-0120 (mit Nachzug N0–N6) und A00179: der Stapel ist die einzige Kreisprüfung in Produktion; die reine .NET-Kreissuche (`Kreispruefung`) liegt nur im Testprojekt und wird mit dem Stapel auf denselben Graphen abgeglichen. `Schreibplatz` (Muster `Pruefplatz`, ADR-0019), `Abhaengigkeitsablage` (Ressource, einziger Schreiber, Stapel, `LoeseAlleAsync` für I0112), `Abhaengigkeitensicht` und `Kartenwartet` (Lesen über das Fragment `Wartesicht.Offen`), Interactors `BrauchtSetzen`, `BrauchtEntfernen`, `VerwandtSetzen`, `VerwandtEntfernen` mit `Abhaengigkeitsergebnis`. Die Reihenfolge der ungerichteten Kante ordnet die SQL-Anweisung, nicht .NET.

### Änderungen an bestehenden Klassen
`Karte` (Feld `Wartet`), Board-Lesen, Leseantwort der Aufgabe (additiv), Wegliste, Endpunktbeschreibung (vorher/nachher messen, keine Grenze anheben), Sichtbarkeitstest S1–S6.

## Tests

Kriterien K1–K11 als Integrationstests gegen die Interactors und Akzeptanztests über das echte Programm (B1793); kein Browser-Test in diesem Slice. Kreissuche als Unit-Test (rein, Testorakel) und Abgleichtest gegen den Stapel. Fremdhalter-Probe für K3 und K11, Spannenproben für K4 und K9.

## Abhängigkeiten
- Abhängig von: I0099 Aufgabe über ihre Adresse öffnen (gruen), I0090 Nur Sichtbares, überall (gruen)
- Blockiert: R00167 (F0155), R00168 (F0156), F0157, F0158 (I0038), F0159 (I0035), I0092, I0112 (`LoeseAlleAsync`, dieselbe Wächterzeile), I0262 (eingehende Kante entfernen)

## Umfang
F0154: 12 Bubbles · 7 klar · 5 unklar (gezählt aus der WBS, klar 2 h, unklar 2–4 h, Richtwerte ungemessen: 24–34 h; vor dem Nachzug 11 Bubbles, 22–30 h).

## Offene Fragen
- keine (erledigt 2026-12-16: ADR-0120 N1 folgt PO #109 (8))

## Manuelle Vorbereitungstätigkeiten
- Migrationsnummer 0057 beim Bau erneut gegen `main` und alle `karte/*` prüfen.
- Probe vor dem Kriterium (factory.md „Schlank planen“): der entwickler fährt zuerst die Probe zu K10 (WBS B1783, höchstens eine halbe Stunde) und berichtet; liest sie bei der größeren Erledigt-Spalte mehr Zeilen, hält der Bau an und der architekt entscheidet (ADR-0120 Entscheidung 5, Variante B).

## Manuelle Nachbereitungstätigkeiten
- keine

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute kann niemand in kanbanE festhalten, dass eine Aufgabe auf eine andere wartet; Agenten und Menschen fangen Aufgaben an, deren Voraussetzung noch offen ist, und der Betreiber hat Depends On, Required By und Relates To ausdrücklich verlangt (2026-11-30). Wenn die Beziehung als eigene Zeile über die GUID mit Kreisprüfung unter einem Schloss gespeichert wird, dann kann kein Kreis entstehen, auch nicht im Wettlauf zweier Agenten, und „wartet auf“ folgt ohne Pflege aus Platz und Erledigt-Spalte des Vorgängers. Das führt dazu, dass Karte und API jederzeit wahr sagen, ob eine Aufgabe anfangen darf, und Agenten das über denselben Weg lesen wie Menschen. Der Hebel liegt hier, weil Oberfläche, Weckruf, Filter und Ziehen alle auf genau dieser Beziehung und diesem einen Fragment aufbauen.

## Missing-Docs
- Glossar: „Abhängigkeit“ und „Erledigt-Spalte“ fehlen (D00004 grenzt Abschlussspalte und „Erledigt heißt“ ab).

## Notizen

Verworfene Alternativen (ADR-0120): eine Tabelle mit Art (Regeln hängen an einer Fallunterscheidung), Kanten als Feld im Aufgaben-PATCH (Fremde ändern die Version), Label `braucht:<n>` (zeigt auf eine änderbare Nummer), rekursiver CTE (zählt Pfade), Zeilensperren an den Enden (schützen Kanten ohne gemeinsamen Endpunkt nicht), gespeichertes Flag „wartet“ (zweite Wahrheit). Nicht Umfang: Oberfläche (R00167), Weckruf (R00168), archiviert (F0157), Nummer unsichtbarer Vorgänger (I0092), Filter und Ziehen (F0159, F0158), eingehende Kante entfernen (I0262).

Nachtrag 2026-12-16 (planer, Lauf 109-planer-2) nach der Angriffsmatrix I0109 (Muss-Zeilen als Abnahme, Zuordnung oben), ADR-0120 Nachzug N0–N6 (Schreibplatz und Stapel, Reihenfolge der Abweisungen, verwandt auf sich selbst) und PO #109 (12)–(15): K1 (verwandt auf sich selbst), K3 (Fremdhalter statt Haken), K8 (nur Leseantwort und Board-Antwort, Weckmeldung ausgenommen), K11 neu (Überlast und Messprobe Z63), Funktionale und Nicht-funktionale Anforderungen, Ablauf, Grobentwurf, Tests, Umfang; Offene Frage erledigt. Verworfen im Nachzug (ADR-0120 N2): Warten mit offener Verbindung am Schloss (gemessen 150 Wartende → Board 14,1 s), acht Plätze, `sp_getapplock`, optimistisches Wiederholen, `202` mit Auftragstabelle.

Nachtrag 2026-12-17 (planer, Lauf 109-planer-3) nach PO #109 (16): die API antwortet bei allen Abweisungen dieser Interaction nur mit Status und Code (`{"fehler":"<code>"}`), die Sätze sind die Anzeige des Fensters (feste Texte Code → Satz, Nummern aus der Auswahl). Szenario „Kreis“, K1, K4, K8 und K9 lesen jetzt „antwortet … `<code>`, das Fenster zeigt „…““, K2 „byte-gleich (Status und Körper)“; die Wortlaute selbst sind unverändert (PO (8), (12)), abgenommen werden sie in R00167 K7 (WBS B1797). Keine User Story betroffen.
