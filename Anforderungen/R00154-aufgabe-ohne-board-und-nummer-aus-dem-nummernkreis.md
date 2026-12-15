---
id: R00154
status: Neu
datum: 2026-12-15
---

# R00154: Nummer aus dem Nummernkreis — Aufgabe ohne Board anlegen, Nummer erst beim ersten Platz, nie wieder vergeben

## Beschreibung

Jeder angemeldete Mensch und jeder Agent mit API-Key legt über einen eigenen Weg eine Aufgabe **ohne Board** an. Sie hat noch keine Nummer und keinen Platz und verbraucht keine Nummer. Ihre Nummer bekommt sie erst, wenn sie zum ersten Mal auf ein Board gelegt wird, und zwar aus dem Nummernkreis dieses Boards. Danach ist die Nummer fix. Die Vergabe bleibt, wie sie mit I0094 gebaut ist: gleichzeitige Anlagen bekommen lückenlos fortlaufende Nummern, eine zurückgerollte Anlage verbraucht keine, und eine gelöschte Nummer wird nie wieder vergeben. Diese Anforderung deckt Karte #98 (I0098) ab. Sie ist reine API, ohne Oberfläche. Die Maske „+ Neue Aufgabe“ der Aufgabenliste ist I0257 (Karte #305).

Nicht Teil (Zielknoten in der WBS): Lesen der boardlosen Aufgabe durch ihren Anleger und die Aufgabenliste (I0128) — bis dahin liest sie nur der Superadmin (PO #98); Auflegen auf ein Board über die API (I0129, ruft den Nummernschritt dieser Anforderung); Nummer ausdrücklich setzen (I0042); endgültig löschen (I0112); Maske (I0257); Obergrenze boardloser Aufgaben je Benutzer (keine, PO #98; Matrix N7 beurteilt); Datenprüfung „Aufgabe mit Platz ohne Nummer“ im Start-Check (Vorschlag ADR-0108 Folgeaufgabe 4, Ort offen).

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 3 (Aufgaben eigenständig, unabhängig vom Board), Zielbild 1 (Mensch und Agent gleichberechtigt), Leitplanke 7 (eine Transaktion je Aktion) und Leitplanke 11 (nie Inhalte im Protokoll).

### Domänenbezug
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md), [Board](../Dokumentation/Domaenenwissen/D00001-board.md), [Platz](../Dokumentation/Domaenenwissen/D00022-platz.md), [Nummernkreis](../Dokumentation/Domaenenwissen/D00005-nummernkreis.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md), [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md), [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md), [Protokoll](../Dokumentation/Domaenenwissen/D00023-protokoll.md)

„Aufgabe ohne Board“ und „Eingeladener“ haben noch keinen Glossareintrag (Missing-Docs).

## User Stories

„Eingerichtete Instanz“: Superadmin `sa`; `mi` („Mira Imhof“) mit `bearbeiten` auf „Entwicklung“ (Kreis `entwicklung`, Spalten „Zu erledigen“ und „In Arbeit“) und „Bau“ (Kreis `bau`); `jb` („Jonas Bauer“) auf „Entwicklung“ eingeladen (nur sehen); ein API-Key von `mi`. Auf „Entwicklung“ gibt es noch keine Aufgabe.

### US-1

**Eine Aufgabe festhalten, bevor klar ist, wohin sie gehört**

Als `mi`, die einen Einfall notieren will, bevor sie weiß, auf welches Board er gehört, möchte ich eine Aufgabe ohne Board anlegen, damit ich sie nicht auf ein falsches Board legen muss und dabei keine Nummer eines Boards verbrauche.

**Szenario: Ohne Board anlegen**
- **Gegeben** die eingerichtete Instanz
- **Wenn** `mi` die Aufgabe „Login reparieren“ mit Zuständiger `mi` ohne Board anlegt
- **Dann** antwortet die API 201 mit der Aufgabe, ohne Board, ohne Spalte und ohne Nummer
- **Und** die nächste Aufgabe, die `mi` auf „Entwicklung“ anlegt, bekommt `entwicklung#1`

**Szenario: Auch ein Eingeladener und ein Agent**
- **Gegeben** die eingerichtete Instanz
- **Wenn** `jb` mit Sitzung und der Agent mit dem Key von `mi` je eine Aufgabe ohne Board anlegen
- **Dann** antwortet die API beide Male 201

**Szenario: Ein vergessenes Board legt nie still boardlos an**
- **Gegeben** die eingerichtete Instanz
- **Wenn** `mi` auf dem gewohnten Anlegeweg ohne Board anlegt oder auf dem Weg ohne Board ein Board mitschickt
- **Dann** antwortet die API 400, und es entsteht keine Aufgabe

### US-2

**Die Nummer kommt mit dem ersten Board und bleibt**

Als `mi`, die eine boardlose Aufgabe später auf „Entwicklung“ legt, möchte ich, dass sie dann die nächste Nummer von „Entwicklung“ bekommt und diese behält, damit Verweise wie `entwicklung#3` in Commits und Gesprächen nie ins Leere zeigen.

**Szenario: Erster Platz vergibt die Nummer**
- **Gegeben** `entwicklung#1` und `entwicklung#2` bestehen, und `mi` hat „Login reparieren“ ohne Board angelegt
- **Wenn** die Aufgabe zum ersten Mal auf „Entwicklung“ gelegt wird
- **Dann** trägt sie `entwicklung#3`

**Szenario: Weitere Boards ändern die Nummer nicht**
- **Gegeben** „Login reparieren“ trägt `entwicklung#3`
- **Wenn** sie zusätzlich auf „Bau“ gelegt, „Entwicklung“ auf einen anderen Kreis umgestellt oder „Entwicklung“ gelöscht wird
- **Dann** trägt sie weiter `entwicklung#3`, und der Kreis `bau` zählt nicht weiter

### US-3

**Nummern bleiben eindeutig, auch unter Last und nach dem Löschen**

Als Agent der Software Factory, der mit anderen Agenten gleichzeitig Aufgaben anlegt, möchte ich lückenlos fortlaufende, nie wiederholte Nummern, damit ein Verweis auf eine Nummer immer genau eine Aufgabe meint.

**Szenario: 20 gleichzeitige Anlagen**
- **Gegeben** „Entwicklung“ ohne Aufgaben
- **Wenn** 20 Aufrufe gleichzeitig je eine Aufgabe auf „Entwicklung“ anlegen
- **Dann** tragen die 20 Aufgaben genau die Nummern 1 bis 20, jede einmal

**Szenario: Gelöschte Nummer**
- **Gegeben** `entwicklung#1` bis `entwicklung#3`, und `entwicklung#3` wurde gelöscht
- **Wenn** `mi` eine weitere Aufgabe auf „Entwicklung“ anlegt
- **Dann** trägt sie `entwicklung#4`

### US-4

**Eine boardlose Aufgabe verrät sich niemandem**

Als `mi`, die eine Aufgabe ohne Board für sich notiert, möchte ich, dass niemand sonst ihre Existenz, ihren Titel oder ihre Nummer erfährt, damit meine Notiz privat bleibt.

**Szenario: Fremde lesen ins Leere**
- **Gegeben** `mi` hat „Login reparieren“ ohne Board angelegt
- **Wenn** `jb` sie über ihre Kennung liest
- **Dann** antwortet die API 404, gleich wie für eine Kennung, die es nicht gibt
- **Und** der Superadmin liest sie, ohne Board

## Funktionale Anforderungen
- Eigener Weg `POST /api/aufgaben/ohne-board`, Körper `{"titel": …, "zustaendige": [Kürzel]?}`, Sitzung oder API-Key, Wirkung `offen` (jeder Angemeldete, auch Eingeladene, nicht bei Passwortpflicht) (ADR-0108 Festlegung 2, PO #98 Frage 1).
- Die Felder `board`, `spalte`, `zeitpunkt`, `key` und jedes unbekannte Feld werden mit 400 `anfrage.ungueltig` abgewiesen; Titel- und Zuständigen-Fehler wie am Bestandsweg (`titel.ungueltig`, `zustaendige.ungueltig`, `zustaendige.unbekannt`, `zustaendige.stillgelegt`). Es gibt kein 403 und kein 404.
- Die Antwort 201 hat die Form von `POST /api/aufgaben` mit `board`, `spalte` und `nummer` gleich `null` und `Cache-Control: no-store`.
- Die Aufgabe ohne Board hat keinen Platz, keine Nummer, keinen Zählerschritt und genau ein Ereignis „Aufgabe angelegt“ ohne Board; es geht keine Meldung an ein Board.
- `POST /api/aufgaben` ohne `board` bleibt 400 `board.fehlt` (PO #98).
- Beim ersten Platz zieht die Aufgabe die nächste Nummer des Kreises des Zielboards, unter der Sperre ihrer Zeile, als letzter Schreibvorgang; hat sie schon eine Nummer, bleibt diese (ADR-0108 Festlegung 4). Der Schritt ist hier gebaut und am Schritt abgenommen; sein Aufrufer über die API ist I0129.
- Die Vergabe ist die vorhandene Zählerzeile je Kreis (ADR-0013, ADR-0108 Entscheidung 1 A): genau ein Ort erhöht den Zähler, genau ein Ort schreibt die Nummer einer Aufgabe.
- Sichtbarkeit unverändert: eine Aufgabe ohne Platz liest nur der Superadmin, bis I0128 die Regel für den Anleger baut (PO #98).

## Nicht-funktionale Anforderungen
- Alles oder nichts: bricht das Anlegen oder der erste Platz ab, ist keine Nummer verbraucht und die nächste Vergabe lückenlos.
- Keine Verklemmung: Sperrfolge Aufgabenzeile → Board-Zeile → Platz → Zähler; kein Weg schreibt nach dem Zähler noch etwas (X00007).
- Körper höchstens 16 KiB, geprüft vor dem Lesen; darüber 413 `anfrage.zu-gross`.
- Die API-Beschreibung bleibt in Kurzform ≤ 24 576 Byte und Vollform ≤ 49 152 Byte, gemessen vorher → nachher; die Grenzen werden nie angehoben (ADR-0090).
- Protokoll nur mit Kennungen (`aufgabe.angelegt benutzerId aufgabeId boardId=keines`), nie mit dem Titel (Leitplanke 11).
- Sicherheit: Angriffsmatrix `Dokumentation/Sicherheit/Angriffsmatrix-I0098.md` durch den security-reviewer vor dem Bau (Kandidaten N1–N7 in ADR-0108).

## Akzeptanzkriterien

Fertig-Kriterium der Karte (WBS I0098, wörtlich): „Gegeben 20 gleichzeitige Anlegeaufrufe auf „Entwicklung“, wenn alle fertig sind, dann tragen die Aufgaben 20 verschiedene, lückenlos fortlaufende Nummern; eine ohne Board angelegte Aufgabe hat keine Nummer, bis sie zum ersten Mal auf ein Board kommt, und eine gelöschte Nummer wird nie wieder vergeben.“ Die Proben P1–P10 der ADR-0108 sind unten in Klammern genannt.

### Nummerntreue
- [ ] K1 — Gegeben „Entwicklung“ ohne Aufgaben, wenn 20 Anlagen gleichzeitig laufen, dann tragen die Aufgaben genau 1 bis 20, je Anlage ein Zählerschritt, keine Anlage scheitert an einer Verklemmung; bricht jede zehnte nach dem Ziehen der Nummer ab, tragen die 18 übrigen genau 1 bis 18. (P1, Bestand aus I0094 als Regressionsprobe)
- [ ] K2 — Gegeben „Entwicklung“ ohne Aufgaben und 5 boardlose Aufgaben, wenn gleichzeitig 10 Aufgaben auf „Entwicklung“, 5 ohne Board angelegt und die 5 boardlosen zum ersten Mal auf „Entwicklung“ gelegt werden, dann tragen die 15 Aufgaben mit Platz genau 1 bis 15, die 5 neu boardlosen keine Nummer, und keine Anlage scheitert an einer Verklemmung. (P2)
- [ ] K3 — Gegeben `entwicklung#1` bis `entwicklung#3`, wenn `entwicklung#3` gelöscht und danach angelegt wird, dann trägt die neue `entwicklung#4`; ebenso nach Löschen von `entwicklung#2` statt `#3`. (P8)

### Ohne Board anlegen
- [ ] K4 — Gegeben die eingerichtete Instanz, wenn `mi` „Login reparieren“ mit Zuständiger `mi` ohne Board anlegt, dann antwortet die API 201 mit `board`, `spalte` und `nummer` leer, die Aufgabe hat keinen Platz, der Verlauf genau „angelegt“ ohne Board, kein Board bekommt eine Meldung, und die nächste Anlage auf „Entwicklung“ trägt `entwicklung#1`. (P3)
- [ ] K5 — Gegeben die eingerichtete Instanz, wenn `jb` mit Sitzung und der Agent mit dem Key von `mi` ohne Board anlegen, dann antwortet die API beide Male 201; ohne Anmeldung 401. (P7, PO #98 Frage 1)
- [ ] K6 — Gegeben die eingerichtete Instanz, wenn auf dem Weg ohne Board ein Körper mit `board`, `spalte`, `zeitpunkt`, `key` oder einem unbekannten Feld kommt, dann 400 `anfrage.ungueltig`; ein leerer Titel, ein unbekanntes und ein stillgelegtes Kürzel bekommen dieselben Fehler wie am Bestandsweg; `POST /api/aufgaben` ohne `board` bleibt 400 `board.fehlt`; in keinem Fall entsteht eine Aufgabe. (P7, N1, N4)
- [ ] K7 — Gegeben die eingerichtete Instanz, wenn ein Körper mit angekündigter Länge 16 385 Byte oder ohne Längenangabe in Stücken mit 1 MiB kommt, dann 413 `anfrage.zu-gross`, und es entsteht keine Aufgabe. (P7, N5)

### Nummer beim ersten Platz
- [ ] K8 — Gegeben `entwicklung#1`, `entwicklung#2` und die boardlose „Login reparieren“, wenn sie zum ersten Mal auf „Entwicklung“ kommt, dann trägt sie `entwicklung#3`; kommt sie danach auf „Bau“, wird „Entwicklung“ auf einen anderen Kreis umgestellt oder gelöscht, oder wird sie wieder boardlos und erneut aufgelegt, trägt sie weiter `entwicklung#3`, und kein Kreis zählt weiter. (P4)
- [ ] K9 — Gegeben die boardlose „Login reparieren“, wenn sie gleichzeitig auf „Entwicklung“ und „Bau“ gelegt wird, dann bekommt sie genau eine Nummer, genau ein Kreis zählt einen Schritt, und der zweite Platz sieht die Nummer des ersten. (P5, N6)
- [ ] K10 — Gegeben die boardlose „Login reparieren“, wenn der erste Platz nach dem Ziehen der Nummer abbricht, dann hat sie keinen Platz und keine Nummer, und die nächste Anlage auf „Entwicklung“ bekommt die Nummer, die sonst sie bekommen hätte. (P6)

### Sichtgrenze und Durchsetzung
- [ ] K11 — Gegeben `mi` hat „Login reparieren“ ohne Board angelegt, wenn `jb` oder `mi` selbst sie über ihre Kennung, die Aufgabenliste, die Suche oder den Verlauf liest, dann antwortet die API 404 gleich wie für eine unbekannte Kennung (Status, Code, Rumpf, Köpfe), und nirgends steht ihr Titel; der Superadmin liest sie mit leerer Board-Liste. Nach I0128 liest `mi` sie (Erwartung wird dort gedreht). (P3, P9, N3)
- [ ] K12 — Gegeben der Quelltext, wenn ein zweiter Ort den Zähler erhöht, ein zweiter Ort die Nummer einer Aufgabe schreibt oder ein Weg einer bestehenden Aufgabe einen Platz gibt, ohne den Nummernschritt zu rufen, dann ist die Suite rot; ohne diese Verstöße grün. (P10)
- [ ] K13 — Gegeben die API-Beschreibung vor dem Bau, wenn der neue Weg beschrieben ist, dann nennt `GET /api/endpunkte` ihn mit Wirkung `offen`, die feste Liste der Wege ohne Boardbezug trägt ihn mit Grund, die Kurzform bleibt ≤ 24 576 Byte und die Vollform ≤ 49 152 Byte (Maß vorher → nachher im Bericht des entwicklers). (P7)
- [ ] K14 — Gegeben ein Titel mit dem Wort `MARKE9C2B`, wenn er ohne Board angelegt wird und die Datenbank beim Schreiben scheitert, dann ist nichts geschrieben, die Antwort 500, und `MARKE9C2B` steht nicht im Protokoll (Positivkontrolle: `aufgabeId=` steht darin).

## Betroffene Verzeichnisstruktur
Interactor im Themenordner `Source/KanbanE.BL/Aufgaben/OhneBoard/` (A00164); die beiden Schritte in `Source/KanbanE.BL/Aufgaben/Aufgabenanlegeschritt.cs`; Endpunkt unter `Source/KanbanE.Web/Aufgaben/`; feste Liste in `Source/KanbanE.AcceptanceTests/Testsprache/Api/Beschreibungspruefung.Wirkung.cs`; Testauswahl in `Werkzeuge/Testauswahl/zuordnung.toml`. Keine Migration (`NummernkreisId`/`Nummer` und `AufgabeEreignis.BoardId` sind schon `NULL`-fähig).

## Technische Überlegungen

Entscheidungen: [ADR-0108](../Dokumentation/ADRs/0108-aufgabe-ohne-board-eigener-weg-ohne-nummer-nummer-beim-ersten-platz-unter-der-sperre-der-aufgabenzeile-zaehlerzeile-bleibt-sichtbarkeit-und-maske-gehoeren-i0128.md) (Entscheidungen 1–3, Festlegungen 1–8, Proben P1–P10, Angriffskandidaten N1–N7), Baustein [A00164](../Dokumentation/Architektur/A00164-aufgabe-ohne-board-anlegen.md), Ergänzungen A00031, A00025, A00032, A00098, X00007; PO #98 (`AI-Team/po-entscheidungen.md` Z. 557–563).

### Ablauf
1. **Adapter** `POST /api/aufgaben/ohne-board`: Inhaltstyp → Größe (16 KiB vor dem Lesen) → Form (unbekannte Felder 400) → Interactor.
2. **Interactor** `AufgabeOhneBoardAnlegen` in einer Transaktion:
   - 2.1 Eingabe prüfen (`Aufgabeneingabepruefung`, `Titelregel`, `Kuerzelliste`)
   - 2.2 Zuständige über das Topic Personen auflösen
   - 2.3 `Aufgabenanlegeschritt.LegeOhnePlatzAnAsync` (Aufgabe, Zuständige, Ereignis ohne Board)
   - 2.4 Commit; keine Meldung, Protokollzeile, Antwort 201
3. **Erster Platz** (Aufrufer I0129; hier am Schritt abgenommen): Aufgabenzeile `UPDLOCK` → Platz → `NummeriereWennNochKeineAsync` als letzter Schreibvorgang (nur bei `NummernkreisId IS NULL`, Eintragen mit `WHERE Nummer IS NULL`, sonst Abbruch).

### Grobentwurf

Vorplanung aus der WBS (I0098, B1596–B1605) — welche Bubbles es am Ende werden, entscheidet der entwickler:

| Bubble | Eingabe → Ausgabe | Aufwand |
|---|---|---|
| B1596 `Aufgabenanlegeschritt.LegeOhnePlatzAnAsync` | Transaktion + Kennung + Benutzer + Titel + Zuständige + Zeit → Aufgabe ohne Platz und Nummer | 2 |
| B1597 `Aufgabenanlegeschritt.NummeriereWennNochKeineAsync` | Transaktion + Anlageort + Aufgaben-Id → Nummer | 2-4 |
| B1598 `AufgabeOhneBoardAnlegen` (Interactor) | Benutzer + Anfrage → `AufgabeAngelegt` oder Abweisung | 2 |
| B1599 Endpunkt `POST /api/aufgaben/ohne-board` | HTTP → Antwort | 2 |
| B1600 Beschreibung, Wirkung `offen` und Key-Liste | Weg → API-Beschreibung, feste Liste | 2 |
| B1601 Nummerntreue unter Last und nach dem Löschen | gleichzeitige Aufrufe → Nummernmenge | 2-4 |
| B1602 Abtasttests Zähler-, Nummern- und Platzschreiber | Quelltext → Verstöße | 2 |
| B1603 Sichtgrenze: boardlos nur für den Superadmin | boardlose Aufgabe → Antworten je Leseweg | 2 |
| B1604 Testauswahl-Zuordnung | Pfade → Auswahl | 2 |
| B1605 Treiber und Testfälle | Testumgebung → API-Treiber | 2 |

Elemente (Signaturen aus A00164):
- `AufgabeOhneBoardAnlegen` (Interactor) — `AusfuehrenAsync(AngemeldeterBenutzer, Aufgabenanfrage, ct)` → `AufgabeAngelegt | TitelAbgelehnt | ZustaendigeAbgelehnt | UnbekannteZustaendige | StillgelegteZustaendige`
- `Aufgabenanlegeschritt` (internal, Ressourcenzugriff) — neu `LegeOhnePlatzAnAsync(tx, id, benutzer, titel, zustaendigePersonIds, zeit)` und `NummeriereWennNochKeineAsync(tx, ort, aufgabeId)`

### Änderungen an bestehenden Klassen
- `Aufgabenanlegeschritt` — zwei neue Methoden; `LegeAnAsync` und `NummeriereAsync` unverändert in Signatur und Verhalten (geteilt mit ADR-0056, ADR-0107, `karte/95`).
- `Beschreibungspruefung.Wirkung.cs` — ein Eintrag in der festen Liste mit Grund.
- `Wegliste`, `openapi.json`, `FalscheMethode`, `Werkzeuge/Testauswahl/zuordnung.toml` — neuer Weg und Ordner.
- `Aufgabensichtbarkeit`, `SiehtDieAufgabe` — **unverändert** (PO #98).

## Tests
Ebenen je Kriterium (Vorschlag des planer, der entwickler nennt die gewählte im Bericht):
- K1–K3: Integrationstest gegen SQL Server; K1 ist Bestand (`AufgabeAnlegenTests` Z. 267) und wird zugeordnet, nicht neu gebaut. Ohne Wanduhr-Assert.
- K4: Unit-Test des Interactors (Testrepository, Zähler 0) und ein Fall über den API-Treiber.
- K5–K7, K11, K13: über den API-Treiber (Adapter, Byte-Gleichheit, API-Beschreibung), K5 und K11 mit Sitzung und mit Key; K11 zuerst rot gegen einen Mutanten, der den Anleger durchlässt.
- K8–K10: Integrationstest am Schritt `NummeriereWennNochKeineAsync` — der Test setzt den Platz selbst, bis I0129 den Weg bietet; K9 und K10 deterministisch mit Haken (zwischen Platz und Nummer; nach der Nummer), nie über Threads mit Barrier.
- K12: Abtasttest über den Quelltext mit je einem Mutanten und Positivkontrolle.
- K14: Integrationstest mit Protokollsenke.
- Kein Browser-E2E: keine Oberfläche in dieser Karte.

## Abhängigkeiten
- Abhängig von: I0094 Aufgabe im Dialog anlegen (gruen, Braucht der WBS).
- Blockiert: I0257 Neue Aufgabe in der Aufgabenliste, mit und ohne Board (Karte #305, Braucht I0098, I0128, I0094); I0042 Nummer ausdrücklich setzen (Braucht I0098).
- Verträge, kein Braucht: I0129 ruft `NummeriereWennNochKeineAsync` als letzten Schreibvorgang und erbt die Sperrfolge; I0042 setzt nur oberhalb des Zählerstands, sonst 409, Zähler auf `max(Letzte, gesetzt)`; I0097 weist eine boardlose Quelle mit 404 ab; I0128 dreht K11 für den Anleger.

## Offene Fragen
- keine an den Auftraggeber; die drei Fragen der ADR und die Bestätigungen (Weg, Nummer beim ersten Platz, Sichtregel bei I0128, keine Obergrenze) hat der product-owner am 2026-12-15 nach Empfehlung entschieden.
- Hinweis an die Abnahme: K3 (Löschen) und K8–K10 (erster Platz) haben bis I0112 bzw. I0129 kein Gegeben über die API; sie werden mit Testhilfe am Interactor bzw. Schritt abgenommen, nicht durch einen Menschen über die API.

## Manuelle Vorbereitungstätigkeiten
- Angriffsmatrix `Dokumentation/Sicherheit/Angriffsmatrix-I0098.md` durch den security-reviewer vor dem Bau (Kandidaten N1–N7 in ADR-0108).

## Manuelle Nachbereitungstätigkeiten
- Wer zuletzt von den offenen Karten mit neuen Wegen (#97, #39, #76, #125, #98) auf `main` kommt, misst Kurz- und Vollform der API-Beschreibung erneut.

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute muss jede Aufgabe beim Anlegen auf ein Board, und damit zieht sie sofort eine Nummer dieses Boards. Wer einen Einfall festhalten will, bevor er weiß, wohin er gehört, legt ihn auf ein falsches Board und verbraucht dort eine Nummer, die beim Umlegen bleibt. Ein eigener Weg ohne Board legt die Aufgabe ohne Platz und ohne Nummer an. Der Nummernschritt unter der Sperre der Aufgabenzeile vergibt erst beim ersten Platz aus dem Kreis des Zielboards. So trägt jede Nummer genau eine Aufgabe auf dem Board, auf dem sie zuerst lag. Hebel ist der Schritt im Anlegeschritt und nicht ein Trigger oder eine zweite Vergabe: Die Vergabe bleibt an einem Ort, und die Abtasttests halten jeden künftigen Platz-Einfüger daran fest.

## Missing-Docs
- Glossareinträge „Aufgabe ohne Board“ und „Eingeladener“ fehlen.

## Notizen
- Verworfene Alternativen: siehe ADR-0108 (`SEQUENCE`, `MAX(Nummer)+1`; `board: null` am Bestandsweg, Marker `ohneBoard`; Trigger auf `Platz`, Nummer sofort aus einem Standardkreis).
- Schnitt: kein Feature — die Vergabe mit Board ist Bestand aus I0094, der neue Teil (Weg und Schritt) wird nicht getrennt fertig; die Maske ist I0257 (WBS-Notiz I0098).
- Umfang (gezählt aus der WBS, I0098): 10 Bubbles, 8 Standardmuster (2h) und 2 unklar (2–4h), gezählt 20–24h (Richtwerte, ungemessen).
