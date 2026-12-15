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
- **Dann** antwortet die API 409 `abhaengigkeit.kreis` mit „#1 braucht schon (direkt oder über andere Aufgaben) #3. Das ergäbe einen Kreis.“ und nichts ist geändert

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

## Nicht-funktionale Anforderungen

- Performance: „wartet auf“ einer Kartenseite kostet eine Anweisung je Seite und liest unabhängig von der Größe der Erledigt-Spalte gleich viele Zeilen (K10); gemessen als Zähler, nicht als Wanduhr.
- Sicherheit: kein Lesepfad nennt ein unsichtbares Gegenstück; die Kreisabweisung verrät genau ein Bit und nie Pfad, Länge, Zwischenaufgabe (PO #109 (2)); alle Schreibwege unter einem Schloss.
- Betrieb: Datenbankfehler 500 mit Protokollzeile `aufgabe.abhaengigkeit` (Aufgabe-Id, Gegenstück-Id, Art, Richtung, Ergebnis, besuchte Zahl), nie Titel oder Nummer.

## Akzeptanzkriterien

Vorschlag der Testebene je Kriterium in Klammern (Interactor = Integrationstest gegen den Interactor, Akzeptanz = über das echte Programm).

### Kreis (Fertig-Kriterium von I0109)
- [ ] **K1** Gegeben `#1` braucht `#2` und `#2` braucht `#3`, wenn `#3` `#1` brauchen soll, dann antwortet die API 409 `abhaengigkeit.kreis` mit „#1 braucht schon (direkt oder über andere Aufgaben) #3. Das ergäbe einen Kreis.“, und Kanten, Historie und Meldungen sind unverändert; `#1` braucht `#1` antwortet 400 `abhaengigkeit.selbst` mit „Eine Aufgabe kann sich nicht selbst brauchen.“ (Interactor, Akzeptanz)
- [ ] **K2** Gegeben `#1` braucht `#2` und `#2` braucht `#3` einmal über ein sichtbares `#2` und einmal über ein `#2`, das der Aufrufer nicht sieht, wenn `#3` `#1` brauchen soll, dann sind beide Antworten byte-gleich (Status, Code, Text) und nennen keine weitere Nummer, keinen Titel und keine Länge (Akzeptanz)
- [ ] **K3** Gegeben zwei bestehende Ketten `#5`→`#6` und `#7`→`#8` (jeweils „braucht“), wenn gleichzeitig `#8` `#5` und `#6` `#7` brauchen soll, dann ist genau eine der beiden Kanten gesetzt, die andere bekommt 409 `abhaengigkeit.kreis`, und im Graphen steht kein Kreis — deterministisch geprüft mit einem Haken zwischen Prüfung und Einfügen (Interactor)
- [ ] **K4** Gegeben eine Kette, über die von `#2` aus mehr als 2 000 Aufgaben oder mehr als 100 Ebenen erreichbar sind, wenn `#1` `#2` brauchen soll, dann antwortet die API 409 `abhaengigkeit.zu-verzweigt` mit „Die Aufgaben hängen zu verzweigt voneinander ab, ein Kreis lässt sich nicht mehr ausschließen. Nichts wurde geändert; entferne zuerst eine andere Abhängigkeit.“; genau 2 000 Aufgaben bzw. 100 Ebenen werden noch geprüft (Interactor)

### wartet auf
- [ ] **K5** Gegeben `#1` braucht `#2`, `#2` liegt auf „Entwicklung“ in „In Arbeit“, wenn `#1` gelesen und das Board angesehen wird, dann nennt die Leseantwort `#2` mit `wartet: true` und die Karte `#1` `wartet` mit `anzahl: 1` und der Nummer 2; nach dem Bewegen von `#2` in die Erledigt-Spalte `wartet: false` und kein `wartet` an der Karte; zurück bewegt wieder wie vorher (Akzeptanz)
- [ ] **K6** Gegeben `#2` liegt in der Erledigt-Spalte von „Entwicklung“ und zugleich auf „Personal“ in „In Arbeit“, wenn `#1` (braucht `#2`) gelesen wird, dann wartet `#1`; liegt `#2` auf beiden Boards in der Erledigt-Spalte oder ist „Personal“ archiviert, wartet `#1` nicht; liegt `#2` auf keinem aktiven Board, wartet `#1` (Interactor)

### Gegenrichtung, verwandt, Wiederholung
- [ ] **K7** Gegeben `#1` braucht `#2`, wenn `#2` gelesen wird, dann nennt es `#1` unter `gebrauchtVon`; `#1` verwandt `#4` erscheint bei beiden unter `verwandt`, wartet nicht und ist auch neben „braucht“ derselben zwei Aufgaben erlaubt; dasselbe `PUT` noch einmal und ein `DELETE` auf eine nicht bestehende Kante antworten 200, schreiben keine Historienzeile und senden keine Meldung; Version beider Aufgaben bleibt gleich (Interactor, Akzeptanz)

### Rechte und Sichtbarkeit
- [ ] **K8** Gegeben `jb` eingeladen auf „Entwicklung“, wenn er auf einem der vier Wege mit Sitzung oder mit Key schreibt, dann 403 `recht.fehlt` ohne Wirkung; ist das Gegenstück für `mi` unsichtbar oder gibt es die GUID nicht, antwortet die API byte-gleich 404 `aufgabe.nicht-gefunden` mit „Aufgabe nicht gefunden.“; ein Leser ohne Sicht auf `personal#5` bekommt Leseantwort von `#1` und Board-Antwort byte-gleich zu einer Welt ohne die Kante `#1` braucht `personal#5`; ein Agent mit Key „factory“ und `X-KanbanE-Wer: mi` setzt eine Kante, die Historie nennt `mi` (Akzeptanz)

### Obergrenzen
- [ ] **K9** Gegeben `#1` braucht 20 Aufgaben, wenn eine 21. dazukommen soll, dann 409 `abhaengigkeit.zu-viele` mit „Eine Aufgabe kann höchstens 20 andere brauchen.“; wird `#2` schon von 200 Aufgaben gebraucht, dann für die 201. 409 `abhaengigkeit.ziel-voll` mit „#2 wird schon von 200 Aufgaben gebraucht — mehr geht nicht.“; verwandt analog mit 50: „Eine Aufgabe kann mit höchstens 50 anderen verwandt sein.“ bzw. „#2 ist schon mit 50 Aufgaben verwandt — mehr geht nicht.“; genau 20, 200 und 50 sind erlaubt (Interactor)

### Board bleibt schnell
- [ ] **K10** Gegeben ein Board mit einer Kartenseite von 51 Karten, jede mit 20 Vorgängern, und einer Erledigt-Spalte mit 1 000 bzw. 10 000 Karten, wenn das Board gelesen wird, dann kostet „wartet auf“ eine Anweisung je Seite und liest bei 1 000 und bei 10 000 Karten gleich viele Zeilen (Zähler; Rechnung: höchstens 51 × 20 = 1 020 Kanten mal Plätze je Vorgänger, keine Zeile der Erledigt-Spalte außer den Plätzen dieser Vorgänger) (Interactor)

## Betroffene Verzeichnisstruktur

Logik im Themenordner `Source/KanbanE.BL/Aufgaben/Abhaengigkeiten/` (A00179), Migration `Source/KanbanE.BL/Migrationen/0057_aufgabe_abhaengigkeiten.sql`, dünne Adapter in `Source/KanbanE.Web/Aufgaben/`, Kartenfeld in `Source/KanbanE.BL/Boards/Ansicht/`; Tests spiegeln die Themenordner.

## Technische Überlegungen

Vorplanung, nicht Vertrag — welche Bubbles es werden, entscheidet der entwickler (WBS F0154, B1783–B1793): Probe → Migration → Kreisprüfung (rein) → Ablage → Lesen (Fenster, Karte) → zwei Interactors → vier Wege → Sichtbarkeit und Architekturtests → Testfälle.

### Ablauf
1. **Tür**: 401 → Form der GUIDs (400 `aufgabe.ungueltig`) → gleiche Aufgabe (400 `abhaengigkeit.selbst`, nur braucht) → Körper (413).
2. **Transaktion**
   - 2.1 Aufgabe im Pfad sichtbar (404) → Recht `bearbeiten` (403) → Gegenstück sichtbar (404 byte-gleich)
   - 2.2 Schloss auf `dbo.AbhaengigkeitSperre`
   - 2.3 Obergrenzen (409) → nur beim Setzen von braucht: Kreisprüfung von Vorgänger zur Aufgabe, ebenenweise, Deckel 2 000/100 (409)
   - 2.4 Einfügen bzw. Löschen, Historienzeile, Commit
3. **Nach dem Commit**: je Board der beiden Aufgaben einmal `aufgabe.geaendert`.

### Grobentwurf
Nach ADR-0120 und A00179: `Kreispruefung` (rein), `Abhaengigkeitsablage` (Ressource, einziger Schreiber, `LoeseAlleAsync` für I0112), `Abhaengigkeitensicht` und `Kartenwartet` (Lesen über das Fragment `Wartesicht.Offen`), Interactors `BrauchtSetzen`, `BrauchtEntfernen`, `VerwandtSetzen`, `VerwandtEntfernen` mit `Abhaengigkeitsergebnis`. Die Reihenfolge der ungerichteten Kante ordnet die SQL-Anweisung, nicht .NET.

### Änderungen an bestehenden Klassen
`Karte` (Feld `Wartet`), Board-Lesen, Leseantwort der Aufgabe (additiv), Wegliste, Endpunktbeschreibung (vorher/nachher messen, keine Grenze anheben), Sichtbarkeitstest S1–S6.

## Tests

Kriterien K1–K10 als Integrationstests gegen die Interactors und Akzeptanztests über das echte Programm (B1793); kein Browser-Test in diesem Slice. Kreisprüfung als Unit-Test (rein). Haken-Probe für K3, Spannenproben für K4 und K9.

## Abhängigkeiten
- Abhängig von: I0099 Aufgabe über ihre Adresse öffnen (gruen), I0090 Nur Sichtbares, überall (gruen)
- Blockiert: R00167 (F0155), R00168 (F0156), F0157, F0158 (I0038), F0159 (I0035), I0092, I0112 (`LoeseAlleAsync`)

## Umfang
F0154: 11 Bubbles, Aufwand je 2 bzw. 2-4 (gezählt aus der WBS, Untergrenze je Bubble; keine eigene Schätzung).

## Offene Fragen
- ADR-0120 Festlegung B („nennt nie … Nummer“) und PO #109 (8) (Meldung mit den zwei selbst genannten Nummern) widersprechen sich im Wortlaut; diese Anforderung folgt dem PO, der architekt zieht die ADR nach.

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

Verworfene Alternativen (ADR-0120): eine Tabelle mit Art (Regeln hängen an einer Fallunterscheidung), Kanten als Feld im Aufgaben-PATCH (Fremde ändern die Version), Label `braucht:<n>` (zeigt auf eine änderbare Nummer), rekursiver CTE (zählt Pfade), Zeilensperren an den Enden (schützen Kanten ohne gemeinsamen Endpunkt nicht), gespeichertes Flag „wartet“ (zweite Wahrheit). Nicht Umfang: Oberfläche (R00167), Weckruf (R00168), archiviert (F0157), Nummer unsichtbarer Vorgänger (I0092), Filter und Ziehen (F0159, F0158).
