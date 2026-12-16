---
id: R00137
status: Neu
datum: 2026-12-13
---

# R00137: Superadmin sieht alle Boards

## Beschreibung

Der Superadmin sieht und bearbeitet jedes aktive Board und jede Aufgabe wie ein Administrator, auch wenn ihm auf dem Board nie ein Recht vergeben wurde — mit seiner Sitzung und mit seinem API-Key, an jedem Board- und Aufgabenweg der API und in der Oberfläche. Der Bestand leistet das schon (ADR-0091); diese Anforderung macht es abnehmbar und hält es: ein Test über den Umschalter, eine geschlossene Abtastung aller Wege als „Superadmin ohne Rechtezeile“ gegen die Administratorin als Positivkontrolle, und ein Wächter, der jede neue Stelle mit einer eigenen Superadmin-Ausnahme sichtbar macht. Kein Mensch erbt den Durchgriff über Kürzel, Namen oder den Kopf `X-KanbanE-Wer`.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 2 (der Superadmin betreibt die Instanz und sieht alle Boards; API-Keys erben die Rechte ihres Benutzers) und Leitplanke 3 (ein einziger Weg für Rechte über die REST-API).

Nicht Umfang: ein Kennzeichen des Durchgriffs in Umschalter oder Board-Kopf (PO #93 Frage 2: nein; eine eigene Interaction mit gestalter, falls je gewünscht); ein Protokoll des Lesens; ein Umbau auf einen Wert „wirksame Stufe“ (ADR-0091 Variante B, erst wenn der Wächter wächst); die Instanzverwaltung (bleibt Sitzung, A00111).

### Domänenbezug
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Administrator eines Boards](../Dokumentation/Domaenenwissen/D00009-administrator-eines-boards.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md)
- [Kürzel](../Dokumentation/Domaenenwissen/D00041-kuerzel.md)
- [Abgelöstes Kürzel](../Dokumentation/Domaenenwissen/D00056-abgeloestes-kuerzel.md)
- [Instanzrecht](../Dokumentation/Domaenenwissen/D00044-instanzrecht.md)
- [Weg (API)](../Dokumentation/Domaenenwissen/D00052-weg-api.md)

„Wirkung (eines Wegs)“ fehlt im Glossar (schon in R00133 gemeldet, Definition A00143/A00144).

## User Stories

Personen und Daten: `sa` ist der Superadmin (Konto-Merkmal, keine Rechtezeile auf irgendeinem Board); `mi` „Mira Imhof“ ist Administratorin von „Personal“ und „Entwicklung“; `jb` „Jonas Bauer“ ist auf „Entwicklung“ nur eingeladen, hat kein Recht auf „Personal“ und einen API-Key. Auf „Entwicklung“ liegt `entwicklung#1` mit Teilaufgabe, Kommentar, Signal, Herkunft und `mi` als Zuständiger (Welt aus R00133); auf „Personal“ steht in jedem Textfeld der Marker `zqx7personal` (Welt aus R00136).

### US-1

**Fremdes Board über den Umschalter öffnen und bearbeiten**

Als `sa`, der die Instanz betreibt, möchte ich ein Board, auf dem mir niemand ein Recht gegeben hat, über den Umschalter finden, öffnen und darin arbeiten, damit ich bei Problemen eines Teams helfen kann, ohne mir erst ein Recht geben zu lassen.

**Szenario: Umschalter, Board, neue Aufgabe**
- **Gegeben** „Personal“ hat nur `mi` als Administratorin, `sa` hat dort keine Rechtezeile
- **Wenn** `sa` im Umschalter „Personal“ sucht, es wählt und die Aufgabe „Probe“ anlegt
- **Dann** zeigt die Boardseite den Titel „Personal“, und „Probe“ steht in der ersten Spalte
- **Und** das Ereignis der neuen Aufgabe nennt `sa` als Handelnden

**Szenario: Gegenprobe**
- **Gegeben** dieselbe Welt
- **Wenn** `jb` `GET /api/boards/personal` aufruft
- **Dann** bekommt er dieselbe Antwort wie für ein Board, das es nicht gibt

### US-2

**Jeder Board- und Aufgabenweg wie bei der Administratorin**

Als `sa` möchte ich an jedem Weg, der ein Board oder eine Aufgabe liest oder ändert, dasselbe Ergebnis bekommen wie die Administratorin des Boards, damit es keinen Weg gibt, an dem mein Durchgriff still fehlt.

**Szenario: alle Schreibwege mit Sitzung**
- **Gegeben** die API-Beschreibung nennt 24 Schreibwege mit Wirkung „Board“ und 16 mit Wirkung „Aufgabe“ (24 + 16 = 40, Stand R00133)
- **Wenn** `sa` mit seiner Sitzung und `mi` mit ihrer Sitzung jeden dieser 40 Wege auf „Entwicklung“ bzw. `entwicklung#1` gleich aufrufen
- **Dann** bekommt `sa` je Weg denselben Status wie `mi` (2xx, oder 409 mit demselben benannten Grund), nie 403 `recht.fehlt` und nie 404
- **Und** jede gelungene Änderung von `sa` steht als Ereignis mit `sa` als Handelndem in der Historie

**Szenario: alle Lesewege**
- **Gegeben** die API-Beschreibung nennt 10 Lesewege mit Wirkung „Board“, 2 mit „Aufgabe“ und 3 mit „Sichtbare“ (10 + 2 + 3 = 15, Stand R00136)
- **Wenn** `sa` jeden dieser 15 Wege für „Personal“ aufruft, die Mengenwege mit Suche nach `zqx7personal`
- **Dann** bekommt `sa` je Weg denselben Status wie `mi` (200), jede Fundstelle des Markers, die `mi` sieht, steht auch bei `sa`, und jeder Mengenweg nennt genau einen Eintrag „Personal“
- **Und** die Boardübersicht nennt als eigene Rolle „über Superadmin“

**Szenario: Ereignisstrom**
- **Gegeben** `sa` hat den Ereignisstrom von „Personal“ offen
- **Wenn** `mi` auf „Personal“ eine Aufgabe anlegt
- **Dann** erreicht `sa` genau eine Zeile dazu

**Szenario: gelöschte und archivierte Boards**
- **Gegeben** `mi` hat „Altakte“ gelöscht und „Altsystem“ archiviert
- **Wenn** `sa` Wege auf „Altakte“ aufruft und im Umschalter nach „Altsystem“ sucht
- **Dann** bekommt er für „Altakte“ 404 wie `mi`, findet „Altsystem“ nicht im Umschalter, wohl aber in der Archivliste, und kann es zurückholen

### US-3

**Mit dem Key des Superadmin auf Boards, nie auf der Instanz**

Als `sa`, der einen Agenten mit seinem API-Key arbeiten lässt, möchte ich, dass der Key auf Boards und Aufgaben so weit reicht wie ich selbst, aber nie Rechte, Keys oder die Instanz verwaltet, damit ein Agent nachvollziehbar mit meinen Rechten arbeitet und ein gestohlener Key keine Instanz übernimmt.

**Szenario: Key an Key-Wegen und an Sitzungswegen**
- **Gegeben** der API-Key von `sa`
- **Wenn** der Agent damit jeden der 40 Board- und Aufgabenwege aufruft
- **Dann** bekommt ein Weg, der Keys annimmt, denselben Status wie `mi` mit Sitzung, und ein Weg nur mit Sitzung 403 `anmeldung.sitzung-erforderlich`

**Szenario: Instanz bleibt Sitzung**
- **Gegeben** der API-Key von `sa`
- **Wenn** der Agent einen Schreibweg mit Wirkung „Instanz“ aufruft, etwa einen Nummernkreis anlegen, oder einem Benutzer ein Recht auf „Personal“ gibt
- **Dann** bekommt er 403, und Instanz und Rechte sind danach unverändert

### US-4

**Kein Durchgriff über Namen, Kopf oder Rechtezeile**

Als `mi` möchte ich sicher sein, dass nur das eine Superadmin-Konto den Durchgriff hat, nie ein Mensch, der sich wie der Superadmin nennt, damit niemand über Kürzel oder Kopfzeilen auf „Personal“ kommt.

**Szenario: Kopf `X-KanbanE-Wer`**
- **Gegeben** der API-Key von `jb`
- **Wenn** der Agent „Personal“ und „Entwicklung“ mit dem Kopf `X-KanbanE-Wer: sa` liest und eine Aufgabe auf „Personal“ anlegen will
- **Dann** wird jeder Aufruf mit 403 `wer.keine-vertretung` abgewiesen (`sa` ist ein Mensch, kein Agent) — auch das Lesen von „Entwicklung“, das `jb` ohne den Kopf darf —, keine Antwort enthält Inhalt von „Personal“, und auf „Personal“ entsteht kein Ereignis
- **Und** nach dem Kürzelwechsel des Superadmin auf `xa` wird derselbe Aufruf mit `X-KanbanE-Wer: xa` mit 403 `wer.keine-vertretung` und mit dem abgelösten `sa` mit 403 `wer.umbenannt` abgewiesen

**Szenario: Kürzel gewechselt**
- **Gegeben** der Superadmin hat sein Kürzel von `sa` auf `xa` gewechselt
- **Wenn** er eine Aufgabe auf „Personal“ anlegt und `jb` sein Kürzel auf das abgelöste `sa` wechseln will
- **Dann** gelingt die Aufgabe des Superadmin (201), der Wechsel von `jb` wird abgewiesen, und `jb` liest „Personal“ weiter wie nicht vorhanden

**Szenario: keine Rechtezeile für den Superadmin**
- **Gegeben** `mi` verwaltet die Rechte von „Personal“
- **Wenn** sie dem Superadmin ein Recht geben will
- **Dann** bekommt sie 409 `recht.superadmin`, und die Rechteliste von „Personal“ nennt den Superadmin nie

### US-5

**Eine neue Ausnahme fällt auf**

Als `mi`, deren Boards der Superadmin sehen darf, möchte ich, dass jede neue Stelle mit einer eigenen Superadmin-Ausnahme im Gate auffällt, damit der Durchgriff nicht still über das Vereinbarte hinauswächst.

**Szenario: neue Datei in irgendeinem Ordner**
- **Gegeben** die feste Liste der 44 Dateien in der Geschäftslogik, die das Superadmin-Merkmal nennen (17 für den Durchgriff unter Boards und Aufgaben, 27 für Konto und Instanz), und die feste Liste der 21 Dateien, die das Instanzrecht fragen
- **Wenn** eine weitere Datei das Merkmal nennt oder das Instanzrecht fragt — gleich in welchem Ordner, etwa unter `Boardkopie/` — oder eine Datei der Liste es nicht mehr tut
- **Dann** wird das Gate rot und nennt die Datei

## Funktionale Anforderungen
- Der Superadmin ohne Rechtezeile bekommt an jedem Board- und Aufgabenweg (Lesen und Schreiben) dasselbe Ergebnis wie ein Administrator mit Rechtezeile.
- Sitzung und API-Key des Superadmin haben denselben Durchgriff auf Boards und Aufgaben; Wege nur mit Sitzung und die Instanzverwaltung bleiben dem Key verschlossen.
- Superadmin ist allein das Konto-Merkmal; Kürzel, Anmeldename und der Kopf `X-KanbanE-Wer` geben keinen Durchgriff.
- Gelöschte Boards bleiben für den Superadmin 404; archivierte erreicht er wie ein Administrator nur über die Archivliste.
- Die Menge der Stellen mit Superadmin-Ausnahme ist festgeschrieben; jede Änderung daran macht das Gate rot.

## Nicht-funktionale Anforderungen
- Sicherheit: Label `sicherheit`; Angriffsmatrix `Angriffsmatrix-I0093.md` mit den Zeilen S1–S6 (ADR-0091), je Zeile ein Wächter; die Abtastung nimmt ihre Wegliste aus der API-Beschreibung, nie von Hand.
- Performance: nicht anwendbar — kein neuer Weg, keine neue Abfrage.
- Benutzerfreundlichkeit: keine neue Oberfläche (PO #93 Frage 2).

## Akzeptanzkriterien

### Kriterium der Interaction (I0093)
- [x] Gegeben „Personal“ mit `mi` als einziger Administratorin und `sa` ohne Rechtezeile, wenn `sa` „Personal“ im Umschalter öffnet und „Probe“ anlegt, dann steht „Probe“ in der ersten Spalte und das Ereignis nennt `sa`.

### Abtastung (S1–S3, S6)
- [x] Gegeben 40 Schreibwege mit Wirkung „Board“ oder „Aufgabe“ in der API-Beschreibung (24 + 16; weniger lässt die Abtastung scheitern), wenn `sa` mit Sitzung und `mi` mit Sitzung jeden gleich aufrufen, dann weicht kein Status ab und keiner ist 403 `recht.fehlt` oder 404.
- [x] Gegeben der Key von `sa`, wenn er dieselben 40 Wege aufruft, dann gleichen Key-Wege der Sitzung von `mi` und Sitzungswege antworten 403 `anmeldung.sitzung-erforderlich`; jeder Schreibweg mit Wirkung „Instanz“ antwortet dem Key 403.
- [x] Gegeben 15 Lesewege mit Wirkung „Board“, „Aufgabe“ oder „Sichtbare“ (10 + 2 + 3), wenn `sa` und `mi` sie gleich für „Personal“ rufen, dann hat `sa` je Weg denselben Status wie `mi`, jede Fundstelle von `zqx7personal` aus der Antwort an `mi` steht auch in der an `sa`, und die Mengenwege nennen „Personal“ genau einmal.
- [x] Gegeben ein gelöschtes und ein archiviertes Board, wenn `sa` sie aufruft, dann bekommt er je Weg dieselbe Antwort wie `mi`; das archivierte erscheint nur in der Archivliste.
- [ ] Gegeben je eine Aufgabe, die `jb` angelegt hat und die nur auf dem gelöschten „Altakte“ bzw. nur auf dem archivierten „Altsystem“ liegt, wenn `sa` und `mi` sie lesen oder einen ihrer Schreibwege rufen (Fortschritt, Zuständige, Signale, Herkunft, Ausgliedern, Ändern, Nachtrag), dann bekommt `sa` beim archivierten „Altsystem“ je Weg dieselbe Antwort wie `mi` (404 oder 409 wie `mi`) und die Aufgabe bleibt unverändert; die Aufgabe nur auf dem gelöschten „Altakte“ ist eine Aufgabe ohne Board (R00172): `sa` und ihr Anleger `jb`, solange er auf „Altakte“ noch ein Recht hat, lesen und ändern sie, `mi` und jeder andere bekommt je Weg 404 wie für eine unbekannte Aufgabe, und sie bleibt für sie unverändert; eine verwaiste Aufgabe, die auf gar keinem Board liegt (auch keinem gelöschten oder archivierten) und die `mi` nicht angelegt hat, ändert `sa` weiter (Fortschritt ändern gelingt), `mi` bekommt 404 (PO #93, `AI-Team/po-entscheidungen.md` Zeile 517; neu gefasst nach PO 2026-12-16 Zeilen 591 und 593).

### Grenzen (S4, S5)
- [x] Gegeben der Key von `jb` mit `X-KanbanE-Wer: sa`, wenn er „Personal“ oder „Entwicklung“ liest oder auf „Personal“ eine Aufgabe anlegen will, dann antwortet jeder Aufruf 403 `wer.keine-vertretung` (auch auf „Entwicklung“, das `jb` ohne den Kopf lesen darf), keine Antwort enthält den Marker `zqx7personal`, und „Personal“ bleibt ohne neues Ereignis und mit derselben Aufgabenzahl; nach dem Kürzelwechsel des Superadmin auf `xa` antwortet derselbe Aufruf mit `X-KanbanE-Wer: xa` 403 `wer.keine-vertretung` und mit dem abgelösten `sa` 403 `wer.umbenannt`.
- [x] Gegeben der Superadmin mit dem neuen Kürzel `xa`, wenn er auf „Personal“ eine Aufgabe anlegt und `jb` auf `sa` wechseln will, dann gelingt das Anlegen, und der Wechsel wird abgewiesen.
- [x] Gegeben `mi` auf „Personal“, wenn sie dem Superadmin ein Recht geben will, dann antwortet die Instanz 409 `recht.superadmin`, und die Rechteliste nennt ihn nicht.

### Halt
- [x] Gegeben die feste Liste der 39 Dateien der Geschäftslogik mit dem Superadmin-Merkmal (12 Durchgriff unter Boards und Aufgaben + 27 Konto und Instanz = 39) und die feste Liste der 21 Dateien, die das Instanzrecht fragen, wenn in irgendeinem Ordner eine Datei hinzukommt oder wegfällt (Probe: neue Datei mit dem Merkmal unter `Boardkopie/`), dann ist das Gate rot mit dem Dateinamen.
- [x] Gegeben die Beschreibung aller Wege (Stand `karte/89`: 25 Schreibwege mit Wirkung „Instanz“; weniger lässt den Test scheitern), wenn ein Schreibweg mit Wirkung „Instanz“ Keys annimmt (Probe: Nummernkreis anlegen bekommt `.AuchMitKey()`), dann ist das Gate rot mit Methode und Pfad des Wegs; ohne diese Änderung ist die Menge solcher Wege leer. Grund: die Instanzrechte fragen nur das Merkmal, nicht den Zugang — allein dieser Halt hält den Key des Superadmin von der Instanz fern (Angriffsmatrix S2.4).
- [x] Gegeben jede Stelle der Gruppe „Durchgriff“ mit dem Merkmal (heute 28 in 17 Dateien, am Stand nach der Angleichung neu gezählt) einzeln auf „kein Superadmin“ gestellt, wenn die Abtastung läuft, dann wird sie rot mit dem betroffenen Weg (Mutationsprobe; keine überlebende Mutante).

**Ebene je Kriterium (Vorschlag):** Kriterium der Interaction als Browser-Akzeptanztest (das Kriterium nennt Umschalter und Board); Abtastung und Grenzen als Akzeptanztests gegen das echte Programm über HTTP (der Allquantor hängt an der Wegliste der API-Beschreibung, wie in R00133/R00136); Halt als Architekturtest bzw. Mutationsprobe im Bericht.

## Betroffene Verzeichnisstruktur
Tests unter `Source/KanbanE.AcceptanceTests/Testfaelle/Superadmin/` (neuer Themenordner, Testsprache aus `Testfaelle/Eingeladener/` und der Marker-Welt aus I0090 wiederverwendet); Wächter in `Source/KanbanE.BL.Tests/Architektur/ArchitekturTests.cs`. Produktivcode unter `Source/KanbanE.BL/Aufgaben/` für die Angleichung (B1396); unter `Boards/` und `Aufgaben/` darüber hinaus nur, wenn die Abtastung einen Weg findet, an dem der Durchgriff fehlt oder zu weit reicht.

## Technische Überlegungen

### Ablauf
1. **Kriterium-Test zuerst** (braucht weder I0089 noch I0090) — B1387
2. **Wächter** über die feste Dateiliste — B1388; **Instanzwege nur mit Sitzung** über die Beschreibung (S2.4) — B1395
3. **Abtastung** nach dem Merge von I0089 und I0090
   - 3.1 Schreibwege mit Sitzung (S1) — B1389
   - 3.2 dieselben mit Key (S2) — B1390
   - 3.3 Lesewege in der Marker-Welt (S3) — B1391
   - 3.4 Kopf, Kürzel, Rechtezeile (S4, S5) — B1392
   - 3.5 gelöschte und archivierte Boards (S6) — B1393
   - 3.6 Aufgabe ohne aktives Board: eine Frage für Lesen und Schreiben (PO Zeile 517) — B1396
4. **Mutationsprobe** über die Stellen der Gruppe „Durchgriff“ (heute 28 in 17 Dateien, nach B1396 neu gezählt) — B1394

### Grobentwurf

**Vorplanung** aus der WBS (I0093, B1387–B1396); welche Bubbles es am Ende werden, entscheidet der entwickler.

**Wichtige Einstiegsstellen:** `Sichtbarkeitsfilter.QuelleFuerSuperadmin`, `RechteRepository` (`Darf`, `DarfAsync`, `LiesWirksameStufeAsync`, `LiesVorlagenrechtUnterSperreAsync`, `FindeSichtbaresAsync`), `Bearbeitungsrecht`, `Nachtragsrecht`, `Rechteregel` (409 `recht.superadmin`) — Bestand nach A00146; die Wegliste mit `wirkung` aus I0089/I0090 (`GET /api/endpunkte`).

**Klassen-Entwurf (Test):**
- `DurchgriffDesSuperadminTests` (Testfälle S1–S6) — fährt die Wegliste als `sa` und als `mi` und vergleicht je Weg.
- `Durchgriffsabtastung` (Testsprache) — Wegliste + Welt + Benutzer → Antworten je Weg; Abweichungen als benannte Liste.
  - `Abweichungen Vergleiche(Wegliste wege, Testbenutzer pruefling, Testbenutzer kontrolle)`
- `InstanzwegeNurMitSitzung` (Test über die Beschreibung der Wege) — Menge der Schreibwege mit Wirkung `instanz` und Zugang `auch-key`, Soll leer; Menge der Instanzwege ≥ 25.
- `DurchgriffNurAnDenBenanntenStellen` (Architekturtest) — feste Mengen über den ganzen Quelltext der Geschäftslogik: 44 Dateipfade mit dem Merkmal (Gruppen „Durchgriff“ 17, „Konto und Instanz“ 27) und 21 mit Aufruf des Instanzrechts, `Is.EquivalentTo`.

### Änderungen an bestehenden Klassen
Eine geplant (B1396, PO #93 Zeile 517): `AufgabenherkunftTransaktion`, `AufgabensignalTransaktion`, `ZustaendigeTransaktion`, `Aenderungsentscheidung` (`Platzanzahl == 0 && !IstSuperadmin`) und `AufgabeFortschrittAendern` (`AufgabeExistiertAsync` ohne Boardzustand) fragen wie `AufgabeLesen`, ob die Aufgabe auf einem aktiven Board liegt; die Superadmin-Ausnahme bleibt nur für die verwaiste Aufgabe (auf gar keinem Board). `AufgabeLesen` selbst gehört dazu, falls die erste Fahrt von B1393 bestätigt, dass `sa` eine Aufgabe liest, die nur auf einem gelöschten Board liegt (Lesung: `Platzanzahl` zählt für ihn nur aktive Boards, die Ausnahme fragt nur „archiviert“). Findet die Abtastung eine weitere Lücke, wird sie ebenso an der Stelle der Entscheidung (A00015) behoben, nie mit einer neuen Ausnahme an einem Endpunkt.

## Tests
- **Unit:** keine neue pure Logik.
- **Integration/Akzeptanz:** S1–S6 gegen das echte Programm mit eigener Test-Datenbank; Positivkontrolle `mi` im selben Lauf; Wegzahl gegen die Beschreibung (40 bzw. 15, weniger ist rot).
- **E2E:** nur das Kriterium der Interaction (Umschalter → Board → Aufgabe anlegen).
- **Rot-Beleg:** der Bestand ist grün — jeder neue Test war einmal rot über einen Mutanten (B1394; für B1387 `QuelleFuerSuperadmin` über `BoardRecht`); ausgenommen die Aufgabe ohne aktives Board (B1393), die am Stand vor B1396 rot ist.

## Abhängigkeiten
- Abhängig von: I0087 Rechte vergeben (gruen); I0089 Eingeladen heißt nur sehen (R00133, rot, Zweig `karte/89` — Pflichtangabe `wirkung`, Welt des Eingeladenen); I0090 Nur Sichtbares, überall (R00136, rot, Zweig `karte/90` — Wirkung der Lesewege, Marker-Welt).
- Blockiert: —

## Offene Fragen
- Keine an den Auftraggeber. Die Zahlen 40 und 15 sind Stand der Nachbarzweige; zählt die Beschreibung beim Merge mehr Wege, gilt die größere Zahl (der Test nimmt die Menge aus der Beschreibung, die Zahl ist Untergrenze).

## Manuelle Vorbereitungstätigkeiten
- Keine.

## Manuelle Nachbereitungstätigkeiten
- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser: Der Durchgriff des Superadmin ist im Bestand an 28 Stellen in 17 Dateien verstreut und nur je Weg einzeln getestet; gleichzeitig ziehen I0089 und I0090 eine neue Rechte- und Sichtbarkeitsgrenze durch genau diese Wege. Wenn die Abtastung jeden Weg aus der API-Beschreibung als Superadmin ohne Rechtezeile neben der Administratorin fährt, dann fällt jeder Weg auf, an dem die neue Grenze den Superadmin versehentlich mit aussperrt — ein Allquantor statt Beispielen. Der Wächter macht jede neue Superadmin-Ausnahme im Diff sichtbar, und die Grenzszenarien (Kopf, Kürzel, Rechtezeile, Key auf der Instanz) belegen, dass der Durchgriff nur dem einen Konto gehört. Der Hebel ist der Halt, nicht ein Umbau: das Verhalten stimmt heute (ADR-0091), es fehlt nur der Beweis, der beim nächsten Weg nicht verfällt.

## Missing-Docs
- Glossar: „Wirkung (eines Wegs)“ und „Durchgriff“ fehlen (fachspezialist).

## Notizen

Optionen (ADR-0091): A Bestand + Abtastung + Wächter — **gewählt**; Key: Sitzung und Key — **gewählt** (PO #93 Frage 1).

**Verworfene Alternativen:**
- B ein Wert „wirksame Stufe“: Umbau an 17 Dateien mitten in I0089/I0090 ohne Szenario, das ihn fordert; Folgeentscheidung, falls der Wächter wächst.
- C synthetische Rechtezeilen: widerspricht ADR-0013 und `recht.superadmin`, ein Entzug schüfe genau die Lücke.
- D „Zugriff übernehmen“: verletzt das Kriterium (sieht und bearbeitet ohne Zwischenschritt).
- Kennzeichen in Umschalter/Board-Kopf: PO #93 Frage 2 nein.

Drei Amigos (still, Empfehlung gilt): Grenzwert Wegzahl → aufgenommen als Untergrenze; leere Menge (Beschreibung ohne `wirkung`) → durch die Untergrenze abgedeckt; Kürzelwechsel → aufgenommen mit beiden Identitäten (D00008, D00056).

**Berichtigungen** (über `/anforderung review`, still nach Empfehlung):
- **Aufgabe nur auf gelöschtem Board ist ohne Board** (berichtigt 2026-12-16, Lauf 128-planer-2, Anlass PO Zeilen 591 und 593 zu #128 I0128, Bericht 128-architekt-2): Das Kriterium „Gegeben je eine Aufgabe, die nur auf dem gelöschten „Altakte“ …“ unter „Abtastung“ gilt für den gelöschten Fall nur noch für alle außer dem Anleger mit verbliebenem Recht und `sa`; die Aufgaben der Probe legt `jb` an, damit `mi` Dritte bleibt. Wieder offen (`[ ]`), bis F0167 gebaut ist; Nachweis und Umstellung der Bestandstests `PruefeGeloeschtesBoardAsync`/`PruefeVerwaisteAufgabeAsync` in B1861 (R00172). Szenario „gelöschte und archivierte Boards“ (US-2) betrifft Boardwege und bleibt.
- **Kopf `X-KanbanE-Wer: sa` wird abgewiesen, nicht übergangen** (berichtigt 2026-12-13, Lauf 93-planer-2, Anlass Angriffsmatrix-I0093 S4.1/S4.3 und Bericht 93-security-reviewer-1): US-4 „Kopf“ und das Kriterium S4 verlangten „dieselben Antworten wie ohne den Kopf“. Nach A00120 und `Handelndenaufloesung` (die Anmeldepflicht löst den Kopf vor jedem Weg auf) bekommt ein Key mit dem Kürzel eines Menschen an jedem Weg 403 `wer.keine-vertretung`, ein abgelöstes Kürzel 403 `wer.umbenannt` — auch dort, wo `jb` ohne Kopf 200 oder 404 bekäme. Das Schutzziel bleibt (kein Durchgriff, kein Ereignis, kein Inhalt von „Personal“); berichtigt sind Szenario, Kriterium und das Fertig-Kriterium von B1392.
- **Wächter über die ganze Geschäftslogik** (berichtigt 2026-12-13, Lauf 93-planer-2, Anlass Angriffsmatrix-I0093 Abschnitt „Wächter“ und Bericht 93-security-reviewer-1 Punkt 4): Der Wächter zählte nur `Boards/` und `Aufgaben/`; ein Boardweg in einem anderen Ordner (etwa `Boardkopie/`), der den Superadmin unterscheidet, wäre nicht aufgefallen. Jetzt gilt die feste Menge für jeden Ordner der Geschäftslogik (Stand `karte/93` ce63c26b: 44 Dateien, Textsuche `IstSuperadmin` ohne Groß-/Kleinschreibung — 17 Durchgriff, 27 Konto und Instanz unter `Benutzer/` 19, `Benutzerverwaltung/` 6, `Personen/` 1, `Start/` 1), dazu die Menge der 21 Dateien, die `Instanzrecht` fragen, weil eine Instanzprüfung den Superadmin ohne das Wort im Text unterscheidet. Berichtigt: US-5, Kriterium „Halt“, Klassen-Entwurf, B1388.
- **Aufgabe ohne aktives Board angleichen** (ergänzt 2026-12-13, Lauf 93-planer-2, Anlass PO #93 Zeile 517 zu Angriffsmatrix-I0093 S6.2/S6.6): Der Bestand ließ den Superadmin an fünf Stellen auf eine Aufgabe schreiben, die nur auf einem gelöschten oder archivierten Board liegt, wo `mi` 404 bekommt. Die Beschreibung („gelöschte Boards bleiben 404“) und das Kriterium „dieselbe Antwort wie `mi`“ verlangten das schon; neu sind das ausdrückliche Kriterium zur Aufgabe nur auf solchen Boards mit der Ausnahme der verwaisten Aufgabe, die geplante Änderung an fünf Klassen (B1396), Ablauf 3.6 und der Rot-Beleg.
- **Instanzwege nur mit Sitzung als Halt** (ergänzt 2026-12-13, Lauf 93-planer-2, Anlass Angriffsmatrix-I0093 S2.4, Muss für den Bau): `DarfBenutzerVerwalten`, `DarfKlassenvorgabePflegen`, `DarfAnwendungsregisterPflegen`, `DarfAblageFestlegen` prüfen nur das Merkmal (`Instanzrecht.cs:7-16`); dass der Key des Superadmin die Instanz nicht erreicht, hängt allein am fehlenden `.AuchMitKey()`. Die Probe mit `jb` (I0089) fängt das nicht, weil `jb` schon am Merkmal scheitert. Neu: Kriterium unter „Halt“, Ablauf 2, Klassen-Entwurf, B1395. Lesewege der Instanz (etwa die Personenliste, S2.6) nehmen Keys weiter an und sind nicht Teil dieser Menge.
