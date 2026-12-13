---
id: R00133
status: Neu
datum: 2026-12-12
---

# R00133: Eingeladen heißt nur sehen

## Beschreibung

Wer auf einem Board nur eingeladen ist, sieht das Board und seine Aufgaben, kann aber nichts daran ändern — weder in der Oberfläche noch über die API, weder mit Sitzung noch mit seinem API-Key. Jeder Schreibweg der API nennt dafür seine Wirkung (Board, Aufgabe, Instanz, eigene Daten, jeder Angemeldete, vor der Anmeldung) als Pflichtangabe; ein Weg ohne sie lässt das Programm nicht starten, und ein Test fährt jeden Board- und Aufgabenweg als Eingeladener. Die Oberfläche wird in jeder Sicht, die ein Eingeladener erreicht, abgetastet.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 2 (Benutzer mit Rechten je Board: eingeladen, bearbeiten, Administrator; API-Keys erben die Rechte ihres Benutzers), Leitplanke 3 (ein einziger Weg für Rechte über die REST-API) und Leitplanke 6 (ein Agent darf nie mehr als sein Benutzer).

Nicht Umfang: das Stufenraster „Bearbeiten heißt nicht einrichten“ (I0253, PO #89 Frage 3); Sichtbarkeit fremder Boards (I0090); Rechte an Aufgaben auf mehreren Boards über das hier Festgehaltene hinaus (I0091); ein Wächter „Lesen ändert nichts“ für `GET`-Wege (ADR-0088, Härtung).

### Domänenbezug
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Administrator eines Boards](../Dokumentation/Domaenenwissen/D00009-administrator-eines-boards.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)
- [Stufe](../Dokumentation/Domaenenwissen/D00011-stufe.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Instanzrecht](../Dokumentation/Domaenenwissen/D00044-instanzrecht.md)

„Wirkung (eines Schreibwegs)“ und „Mindeststufe“ fehlen im Glossar — Eintrag durch den fachspezialisten (Definition: A00143).

## User Stories

Personen und Daten: `mi` „Mira Imhof“ ist Administratorin von „Entwicklung“; `jb` „Jonas Bauer“ ist auf „Entwicklung“ nur eingeladen und hat einen API-Key; `tk` „Tom Kraus“ darf „Entwicklung“ bearbeiten. Auf „Entwicklung“ liegt die Aufgabe `entwicklung#1` mit Teilaufgabe, Kommentar, Signal, Herkunft und `mi` als Zuständiger.

### US-1

**Mit Sitzung nichts ändern**

Als `mi`, die `jb` auf „Entwicklung“ nur zum Mitlesen eingeladen hat, möchte ich, dass `jb` über die API nichts an „Entwicklung“ und seinen Aufgaben ändern kann, damit eine Einladung nie heimlich zum Bearbeiten wird.

**Szenario: jeder Board- und Aufgabenweg**
- **Gegeben** die API-Beschreibung nennt 24 Schreibwege mit Wirkung „Board“ und 16 mit Wirkung „Aufgabe“
- **Wenn** `jb` mit seiner Sitzung jeden dieser 40 Wege auf „Entwicklung“ bzw. `entwicklung#1` aufruft
- **Dann** bekommt jeder Aufruf 403 `recht.fehlt`
- **Und** Ereignisse von „Entwicklung“ und Stand von `entwicklung#1` sind danach dieselben wie vorher

**Szenario: Wege der Instanz**
- **Gegeben** `jb` ist kein Superadmin
- **Wenn** er einen Schreibweg mit Wirkung „Instanz“ aufruft, etwa einen Nummernkreis anlegen
- **Dann** bekommt er 403

### US-2

**Mit dem Key ebenso wenig**

Als `mi` möchte ich, dass ein Agent mit dem Key von `jb` genauso wenig ändern kann wie `jb` selbst, damit ein Agent nie mehr darf als sein Benutzer.

**Szenario: Key an Key-Wegen und an Sitzungswegen**
- **Gegeben** der API-Key von `jb`
- **Wenn** der Agent damit jeden der 40 Board- und Aufgabenwege aufruft
- **Dann** bekommt ein Weg, der Keys annimmt, 403 `recht.fehlt`, und ein Weg nur mit Sitzung 403 `anmeldung.sitzung-erforderlich`
- **Und** „Entwicklung“ ist danach unverändert

**Szenario: Gegenprobe**
- **Gegeben** dieselben 40 Wege
- **Wenn** `mi` sie aufruft
- **Dann** gelingt jeder (2xx, oder 409 mit benanntem Grund)

### US-3

**Eingeladen hier, bearbeiten dort**

Als `jb`, der auf „Entwicklung“ eingeladen ist und „Betrieb“ bearbeiten darf, möchte ich eine Aufgabe, die auf beiden Boards liegt, weiter ändern können, damit eine Einladung auf einem Board mir nicht das Recht auf dem anderen nimmt.

**Szenario: gemischt**
- **Gegeben** `entwicklung#2` liegt auf „Entwicklung“ und auf „Betrieb“
- **Wenn** `jb` ihren Titel ändert
- **Dann** gelingt das (200)
- **Und** ein Boardweg auf „Entwicklung“ — etwa eine Karte bewegen — bekommt weiter 403 `recht.fehlt`

**Szenario: Herabstufung wirkt sofort**
- **Gegeben** `tk` darf „Entwicklung“ bearbeiten und hat gerade `entwicklung#1` geändert
- **Wenn** `mi` ihn auf „eingeladen“ herabstuft und `tk` danach mit Sitzung und mit Key `entwicklung#1` ändern will
- **Dann** bekommt er beide Male 403 `recht.fehlt`, ohne sich neu anzumelden

### US-4

**Die Oberfläche bietet nichts an**

Als `jb` möchte ich in der Oberfläche von „Entwicklung“ keine Aktion zum Ändern angeboten bekommen, damit ich nicht auf Knöpfe drücke, die dann abgewiesen werden.

**Szenario: jede Sicht abgetastet**
- **Gegeben** `jb` öffnet Board „Entwicklung“, das Aufgabenfenster von `entwicklung#1` mit allen Abschnitten, die Boardübersicht mit den Reitern Aktiv und Archiviert und die Einrichten-Adressen Allgemein, Spalten, Rechte, Klassen, Termine und Berichte
- **Wenn** er jedes sichtbare Bedienelement bedient und jedes Tastenkürzel drückt
- **Dann** geht kein schreibender Aufruf an den Server außer der eigenen Nutzungsmarke, den eigenen Vorlieben, der Sitzung und dem Anlegen eines eigenen Boards

**Szenario: Gegenprobe als Administratorin**
- **Gegeben** dieselben zehn Sichten
- **Wenn** `mi` sie auf dieselbe Weise abtastet
- **Dann** löst sie in jeder Sicht mindestens einen schreibenden Aufruf aus

## Funktionale Anforderungen

- Jeder Schreibweg (jede Methode außer `GET`, `HEAD`, `OPTIONS`) trägt genau eine Wirkung: `board` oder `aufgabe` mit Mindeststufe (`bearbeiten`, `administrator`, bei Nachtrag zusätzlich die Nachtragsstufe), `instanz`, `eigen`, `offen` oder `anonym`.
- Ein Schreibweg ohne Wirkung lässt das Programm nicht starten; die Meldung nennt den Weg. Fangweg und Dateiausgabe sind ausgenommen.
- Die API-Beschreibung (`GET /api/endpunkte` in Kurzform, `?format=voll` und `?weg=<Pfad>`, R00134) nennt je Schreibweg Wirkung und Mindeststufe, die Beschreibungsseite zeigt sie als Spalte; die Felder stehen nur, wo sie belegt sind (kein leeres Feld an `GET`-Wegen).
- Die Wege mit Wirkung `eigen`, `offen`, `anonym` bilden eine feste Liste mit Grund je Weg (A00143); `POST /api/personen` und `PUT /api/personen/{kuerzel}/zustand` stehen darin als `offen` mit Grund „Instanz-Person, kein Boardweg“ (PO #89 Frage 1).
- Ein Eingeladener bekommt auf jedem Board- und Aufgabenweg seines Boards 403; die Rechte entscheidet weiter jeder Interactor unter seiner Sperre (ADR-0046, ADR-0088).
- Eine Aufgabe auf mehreren Boards darf ändern, wer auf mindestens einem davon bearbeiten darf (ADR-0048 8-A, PO #89 Frage 2) — auch wenn er auf einem anderen nur eingeladen ist.

## Nicht-funktionale Anforderungen

- Sicherheit: kein Board- oder Aufgabenweg ohne Prüfung des Rechts, nachgewiesen für alle Wege der Beschreibung, nicht für Beispiele; jede Abweisung lässt den Zustand unverändert.
- Wartbarkeit: ein neuer Schreibweg scheitert am Start, bis er seine Wirkung nennt; ein neuer Weg mit Wirkung `eigen`, `offen` oder `anonym` ist ein sichtbarer Diff der festen Liste.
- Performance: keine Anforderung — keine neue Abfrage im Lese- oder Schreibpfad (Metadatum und Startprüfung laufen einmal beim Start).
- Größe der Beschreibung (PO #287, R00134): `GET /api/endpunkte` (Kurzform) misst höchstens 24 576 Byte und höchstens halb so viel wie `GET /api/endpunkte?format=voll`, die Vollform höchstens 49 152 Byte, jede Antwort von `?weg=` höchstens 16 384 Byte; `wirkung`, `mindeststufe` und `nachtragsstufe` stehen, wo belegt, in Kurzform, Vollform und `?weg=`; der Bericht nennt beide Messungen vorher → nachher. Misst die Kurzform 22 118 Byte oder mehr, kommt die Karte „Kurzform kompakter“ vor die nächste Karte mit neuem Weg; das Erreichen einer Grenze ist eine Frage an den PO, keine Grenze wird angehoben. Rechenbeispiel (Hypothese, gezählt aus dem Code, ungemessen): main 0f32f666 hat 113 Operationen auf 81 Pfaden, davon 75 Schreibwege und 40 Board- und Aufgabenwege; je Schreibweg rund 18 Byte (`,"wirkung":"board"`), je Board- oder Aufgabenweg rund 30 Byte (`,"mindeststufe":"bearbeiten"`), je Nachtrag 33 Byte ⇒ 75 × 18 + 40 × 30 + 33 ≈ 2 600 Byte; Kurzform 12 503 → rund 15 100 (unter der Schwelle 22 118, unter der Hälfte der Vollform), Vollform 35 094 → rund 37 700.

## Akzeptanzkriterien

Vorgeschlagene Testebene je Kriterium in Klammern; die endgültige Ebene nennt der entwickler im Bericht. Die Abtastung über die API läuft über den API-Treiber gegen das echte Programm (Allquantor, kein Hot Path), Metadatum und Startprüfung als Unit- bzw. Integrationstest, die Oberfläche im Browser, weil Sichtbarkeit und Tastatur Browser-Eigenes sind.

### Kein Schreibweg für Eingeladene über die API (F0101)

Fertig-Kriterium (wörtlich): Gegeben `jb` ist auf „Entwicklung“ nur eingeladen und hat einen API-Key, wenn er jeden Schreibweg, dessen Wirkung „Board“ oder „Aufgabe“ ist, auf „Entwicklung“ bzw. eine Aufgabe von „Entwicklung“ mit Sitzung und mit seinem Key aufruft, dann bekommt jeder Aufruf 403, Ereignisse und Aufgaben von „Entwicklung“ sind danach unverändert, und dieselben Aufrufe der Administratorin `mi` gelingen; die Menge der Wege kommt aus der API-Beschreibung, und ein Schreibweg ohne Wirkungsangabe lässt das Programm nicht starten.

- [ ] **Erster Test** (API-Treiber): Gegeben `jb` eingeladen auf „Entwicklung“, wenn er jeden Weg der Beschreibung mit Wirkung `board` oder `aufgabe` (Stand main a615de8f: 40 — 24 `board`, 16 `aufgabe`) mit Sitzung aufruft, dann bekommt jeder 403 `recht.fehlt`, und Ereigniszähler von „Entwicklung“ und Version jeder Aufgabe sind vorher und nachher gleich.
- [ ] Gegeben der Key von `jb`, wenn er dieselben 40 Wege aufruft, dann bekommt ein Key-Weg 403 `recht.fehlt` und ein Sitzungsweg 403 `anmeldung.sitzung-erforderlich`; „Entwicklung“ bleibt unverändert. (API-Treiber)
- [ ] Gegeben `jb` ist kein Superadmin, wenn er jeden Weg mit Wirkung `instanz` aufruft, dann bekommt er jedes Mal 403. (API-Treiber)
- [ ] Gegeben dieselben 40 Wege, wenn `mi` jeden mit gültigem Ziel und Körper aufruft, dann antwortet jeder mit 2xx oder 409 mit benanntem Grund; ein Weg, dessen Gegenprobe 400, 404 oder 403 liefert, lässt den Test scheitern. (API-Treiber)
- [ ] Gegeben die Beschreibung nennt keinen oder weniger als 40 Board- und Aufgabenwege, dann scheitert der Test, statt leer grün zu sein. (API-Treiber)
- [ ] Gegeben die Prüfung des Rechts in einem Interactor eines Board- oder Aufgabenwegs ist abgeschaltet (je Wächter einzeln, Liste in A00143), dann scheitert der Test mit diesem Weg; mit allen Wächtern ist er grün. (Mutationsprobe, Ergebnisliste im Bericht)
- [ ] Gegeben ein Schreibweg ohne Wirkung, wenn das Programm startet, dann verweigert es den Start und nennt den Weg; mit Wirkung startet es; ein `GET`-Weg ohne Wirkung startet. (Integration)
- [ ] Gegeben die Beschreibung, dann trägt jeder Schreibweg eine Wirkung und jeder Weg mit `board` oder `aufgabe` eine Mindeststufe, z. B. `PUT /api/boards/{slug}/titel` → `board`/`administrator`, `POST /api/boards/{slug}/bewegen` → `board`/`bearbeiten` mit Nachtragsstufe `administrator`, `PATCH /api/aufgaben/{guid}` → `aufgabe`/`bearbeiten`; die Beschreibungsseite zeigt die Spalte „Wirkung“; dieselben Felder stehen gleich in Kurzform, `?format=voll` und `?weg=<Pfad>` (z. B. `?weg=/api/boards/{slug}/bewegen` → `POST` mit `board`/`bearbeiten`/`administrator`); ein `GET`-Weg trägt in keiner der drei Formen ein Feld `wirkung`, `mindeststufe` oder `nachtragsstufe`; die Kurzform misst höchstens 24 576 Byte und höchstens halb so viel wie die Vollform, die Vollform höchstens 49 152 Byte, jede `?weg=`-Antwort höchstens 16 384 Byte. (API-Treiber)
- [ ] Gegeben die Wege mit Wirkung `eigen`, `offen`, `anonym`, dann sind es genau die 11 der festen Liste, je mit Grund; ein zusätzlicher Weg mit `eigen` lässt den Test mit seinem Namen scheitern; kein Weg mit Board-Adresse oder Aufgaben-Guid im Pfad trägt `eigen`, `offen` oder `anonym` außer der eigenen Nutzungsmarke. (Integration)
- [ ] Gegeben `jb` ist auf „Entwicklung“ eingeladen und darf „Betrieb“ bearbeiten, und `entwicklung#2` liegt auf beiden, wenn `jb` sie ändert, dann gelingt es (200), und ein Boardweg auf „Entwicklung“ bekommt 403 `recht.fehlt`; liegt die Aufgabe nur auf „Entwicklung“, bekommt die Änderung 403 `recht.fehlt`. (API-Treiber)
- [ ] Gegeben `tk` darf „Entwicklung“ bearbeiten, wenn `mi` ihn auf „eingeladen“ herabstuft, dann bekommt sein nächster Änderungsaufruf mit Sitzung und mit Key 403 `recht.fehlt`, ohne Neuanmeldung. (API-Treiber)

### Keine Änderungsaktion in der Oberfläche für Eingeladene (F0102)

Fertig-Kriterium (wörtlich): Gegeben `jb` ist auf „Entwicklung“ nur eingeladen, wenn er in jeder Sicht, die er erreicht — Board, Aufgabenfenster mit allen Abschnitten, Boardübersicht mit den Reitern Aktiv und Archiviert und die Einrichten-Adressen Allgemein, Spalten, Rechte, Klassen, Termine und Berichte per Adresse —, jedes sichtbare Bedienelement bedient und jedes Tastenkürzel drückt, dann geht kein schreibender Aufruf an den Server außer der eigenen Nutzungsmarke, den eigenen Vorlieben, der Sitzung und dem Anlegen eines eigenen Boards, während dieselbe Abtastung als Administratorin `mi` in jeder dieser Sichten mindestens einen schreibenden Aufruf auslöst.

- [ ] Gegeben `jb` eingeladen, wenn er die zehn Sichten abtastet (jedes Element, das der Browser als sichtbar meldet, einmal bedient, jedes Tastenkürzel der Sicht einmal gedrückt), dann zählt das Netzprotokoll 0 schreibende Aufrufe außer eigener Nutzungsmarke, eigenen Vorlieben, Sitzung und dem Anlegen eines eigenen Boards (Wirkung `offen`). (Browser)
- [ ] Gegeben `mi`, wenn sie dieselben zehn Sichten abtastet, dann zählt das Netzprotokoll in jeder Sicht mindestens einen schreibenden Aufruf. (Browser, Positivkontrolle)
- [ ] Gegeben eine Probesicht mit einem sichtbaren Knopf, der schreibt, dann zählt die Abtastung 1 Aufruf; ist der Knopf versteckt, 0. (Browser, Probe des Abtasters)
- [ ] Gegeben die Abtastung, dann nennt ihr Ergebnis die Zahl der abgetasteten Sichten (10) und je Sicht die Zahl der bedienten Elemente größer 0. (Browser)

## Betroffene Verzeichnisstruktur

- Metadatum und Startprüfung: `Source/KanbanE.Web/Api/` neben `Wegmetadaten.cs` und `Wegliste.cs`; Eintrag je Weg an den Endpunkten in `Source/KanbanE.Web/`.
- Beschreibung: das Dokument von `GET /api/endpunkte` und die Beschreibungsseite (A00062), die Beschreibungsprüfung (A00063).
- Tests: Startprüfung über den bestehenden Treiber `Source/KanbanE.AcceptanceTests/Treiber/Startverweigerung.cs` (echtes Programm mit Probeweg); `Source/KanbanE.AcceptanceTests/Testsprache/` (Thema „Eingeladener“, Treiber API und Browser) für Allquantor, Kontrollfälle und Abtastung; feste Liste neben `Testsprache/Api/FalscheMethode.Keys.cs`.

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (F0101: B1356–B1363, F0102: B1364–B1365); welche Bubbles es am Ende werden, entscheidet der entwickler. Beide Features sind parallel baubar.

1. **Testfall „Eingeladener schreibt nie“ zuerst rot** (B1356) — Menge aus `GET /api/endpunkte`, gefiltert auf Schreibmethoden und Wirkung `board`/`aufgabe`
   - 1.1 je Weg ein gültiges Ziel (Board, Aufgabe, Spalte, Teilaufgabe, Kürzel) aus der Welt und ein gültiger Körper aus dem Beschreibungsschema (Muster `Fuellzeichenwelt`)
   - 1.2 `jb` mit Sitzung, dann mit Key; Zustand vorher/nachher vergleichen
   - 1.3 Gegenprobe als `mi`: zerstörende Wege (Board löschen, archivieren, Recht entziehen, Spalte entfernen) zuletzt oder je in eigener Welt
2. **Wirkung als Metadatum** (B1357) — `.Wirkung(Wegwirkung …)` in der Form von `.AuchMitKey()`
3. **Startprüfung** (B1358) — `PruefeWirkungen(app)`, Muster `PruefeHandlersignaturen`
4. **Wirkung an allen Wegen** (B1359) — nach dem Inventar A00143, Stufe je Fundstelle
5. **Beschreibung** (B1360) — Felder `wirkung`, `mindeststufe`, `nachtragsstufe`; Spalte in der Seite
6. **Feste Listen und Pfadregel** (B1361)
7. **Kontrollfälle** (B1362) — „gemischt“, Herabstufung
8. **Mutationsprobe** (B1363) — je Wächter einzeln, zurück per `git checkout` + `touch`, erzwungener Neubau
9. **Abtaster** (B1364) und **Abtastung der zehn Sichten** (B1365) — Sichtbarkeit über `checkVisibility()`, nicht über das Attribut `hidden`; Tastenkürzel aus dem Tastenregister

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** die Endpunkt-Registrierung in `KanbanE.Web` (ein `.Wirkung(…)` je Schreibweg), der Programmstart (Startprüfung neben `PruefeHandlersignaturen`), das Dokument der API-Beschreibung. Keine Migration, keine Konfiguration, kein neuer Weg.

- `Wegwirkung` (DTO, immutable, geschlossene Form) — Art (`Board`, `Aufgabe`, `Instanz`, `Eigen`, `Offen`, `Anonym`) und bei Board/Aufgabe Mindeststufe und optionale Nachtragsstufe.
  - `static Wegwirkung Board(Stufe mindeststufe, Stufe? nachtrag = null)`, `static Wegwirkung Aufgabe(Stufe mindeststufe, Stufe? nachtrag = null)`, `static Wegwirkung Instanz`, `Eigen`, `Offen`, `Anonym`
- `Wegmetadaten` (bestehend, erweitert) — `RouteHandlerBuilder Wirkung(this RouteHandlerBuilder weg, Wegwirkung wirkung)`; `void PruefeWirkungen(IEnumerable<Endpoint> endpunkte)` wirft `StartVerweigertException` mit den Wegen ohne Wirkung.
- Testsprache „Eingeladener“ (Acceptance) — `Gegeben jb ist eingeladen …`, `Wenn jb jeden Board- und Aufgabenweg ruft`, `Dann ist jeder abgewiesen und Entwicklung unverändert`; Treiber liefert je Weg Ziel und Körper.
- Abtaster (Browser-Treiber) — Sicht → sichtbare Bedienelemente und Tastenkürzel → gezählte Schreibaufrufe je Element.

### Änderungen an bestehenden Klassen

- alle Endpunkt-Klassen mit Schreibwegen in `KanbanE.Web` — je Weg ein `.Wirkung(…)`.
- Dokument der API-Beschreibung (A00062) und Beschreibungsprüfung (A00063) — neue Felder.
- `FalscheMethode.Keys.cs` — Vorbild für die feste Liste, nicht geändert.

## Tests

**Kandidaten für Unit Tests (pure Logik nach IOSP):**
- `Wegwirkung` — Formen und Stufen ohne Seiteneffekte.
- Startprüfung über eine Liste von Endpunkten — reine Auswahl der Wege ohne Wirkung.

**Integration:** Programmstart mit Probeweg (verweigert/gelingt); feste Liste und Pfadregel über die Wegliste.
**E2E:** API-Treiber für den Allquantor, die Kontrollfälle und die Beschreibung (US-1 bis US-3); Browser nur für die Abtastung (US-4).

## Abhängigkeiten
- Abhängig von: R00040 (I0087 Rechte vergeben und entziehen, gruen) — Stufen und Herabstufung.
- Blockiert: I0253 Bearbeiten heißt nicht einrichten (Stufenraster; nutzt die Mindeststufe aus der Beschreibung).

## Offene Fragen
- keine offenen; die Fragen der ADR-0088 sind vom product-owner entschieden (PO #89, `AI-Team/po-entscheidungen.md` Zeilen 495–497).

## Manuelle Vorbereitungstätigkeiten
- Angriffsmatrix I0089 durch den security-reviewer vor dem Bau (ADR-0088, Zeilen A1–A8).

## Manuelle Nachbereitungstätigkeiten
- Wege aus `karte/77` bis `karte/82` (Klassen, Anwendungen, Termine, Berichte, Fever-Einstellungen, Transkripte je Board) brauchen die Wirkungsangabe: wer nach I0089 merged, trägt sie an seinen neuen Wegen nach, sonst verweigert der Start; merged I0089 nach ihnen, trägt I0089 sie nach. Stand main a615de8f: Klassen, Termine, Berichtsbasis und Fever sind gemerged und gehören zu I0089 (10 Boardwege, alle `board`/`administrator`); offen sind Anwendungen binden (#78) und Transkripte je Board (#82).

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser ist, dass die Rechte heute je Interactor geprüft werden und nirgends bewiesen ist, dass jeder der 40 Board- und Aufgabenwege einen Eingeladenen abweist (X00002 nennt den „Test je Route“, gebaut ist er nicht). Wenn jeder Schreibweg seine Wirkung als Pflichtangabe trägt, dann kennt die API-Beschreibung die vollständige Menge der Board- und Aufgabenwege, und ein vergessener Weg scheitert schon beim Start. Weil der Allquantor-Test seine Menge aus genau dieser Beschreibung zieht, wird jeder neue Boardweg ohne Rechteprüfung automatisch rot — ohne Liste, die jemand pflegen muss. Die Mutationsprobe zeigt, dass der Test jeden einzelnen Wächter wirklich prüft, und die Abtastung der Oberfläche zeigt dasselbe für das, was ein Mensch angeboten bekommt. Der Hebel liegt an der Beschreibung und nicht an den Interactors, weil die Rechte unter der Sperre bleiben müssen (ADR-0046) und ein zentraler Filter sie doppelt läse (ADR-0088, Variante A).

## Missing-Docs
- Wie die Beschreibung einen gültigen Körper je Weg liefert (Schema aus `Accepts<T>`), ist für die Gegenprobe nötig und in A00062 nicht beschrieben.

## Notizen

**Verworfene Alternativen** (ADR-0088):
- A — zentraler Filter in der Web-Pipeline: liest das Recht vor der Sperre und bildet die Aufgabenregel im Adapter nach.
- C — gemeinsamer Zugangsbaustein für alle Interactors: Umbau von rund zehn Interactors ohne bewiesenen Gewinn; die Aufgabenwege passen nicht in die Form.
- D — Zeilenschutz in der Datenbank: zweite Wahrheit, die Regeln sind nicht als Tabellenprädikat ausdrückbar.

**Schnitt**: zwei Features nach Schnittstellen (API, Oberfläche), weil das Fertig-Kriterium zwei getrennt prüfbare Hälften hat; ein dritter Slice „nur Startprüfung“ wäre von außen nicht prüfbar und ist deshalb Bubble von F0101.

**Drei Amigos (still, Empfehlung übernommen)**: Leerfall „Beschreibung nennt keine Wege“ → als Kriterium aufgenommen; Fehlfall „Gegenprobe mit ungültigem Körper“ → aufgenommen (Gegenprobe muss 2xx/409 sein); Grenzfall „Weg mit Nachtrag“ → aufgenommen (Mindeststufe und Nachtragsstufe in der Beschreibung); „Eingeladener auf archiviertem Board“ → verworfen (archivierte Boards ändert nur der Administrator, die Archiv-Sicht ist Teil der Abtastung); „ohne Recht 404 statt 403“ → nicht aufgenommen, gehört zur Angriffsmatrix (A4) und ist am heutigen Stand nicht für alle 40 Wege belegt.

**Umfang** (`/planung zaehlen I0089`, gezählt aus der WBS): 10 Bubbles — 4 Standard (2 h), 6 unklar (2–4 h); Rest 8 h klar + 12–24 h unklar (Richtwerte, ungemessen). I0253 ist nicht bis Bubble geplant und nicht enthalten.

- Ergänzung 2026-12-13 (planer, #89, Abgleich mit main a615de8f): das Stufenraster heißt I0253 (I0252 hat #286 vergeben); seit der Planung gemergte Boardwege (Klassen #77, Termine #79, Berichtsbasis #80, Fever #81 — 10 Wege, alle `board`/`administrator`, nur Sitzung) heben die Board- und Aufgabenwege von 30 auf 40; das Archiv ist seit #278 der Reiter „Archiviert“ der Boardübersicht, und die neuen Einrichten-Adressen Klassen, Termine und Berichte gehören zur Abtastung (zehn statt sieben Sichten); Größenregel der Beschreibung nach PO #80 aufgenommen. Inhalt der Regeln sonst unverändert.

- Ergänzung 2026-12-13 (planer, #89, Rebase auf main 0f32f666 nach #287): die Größenregel der Beschreibung folgt PO #287 (Zeilen 491–494) und R00134 statt PO #80 — Kurzform ≤ 24 576 Byte (Schwelle 22 118, höchstens halbe Vollform), `?format=voll` ≤ 49 152 Byte, `?weg=` ≤ 16 384 Byte; „unter 40 960“ und die Schwelle 36 864 entfallen; Wirkung, Mindeststufe und Nachtragsstufe stehen in allen drei Formen (PO #287 (3)); Zeilenverweis der PO-Entscheidungen #89 jetzt 495–497. Inhalt der Regeln sonst unverändert.
