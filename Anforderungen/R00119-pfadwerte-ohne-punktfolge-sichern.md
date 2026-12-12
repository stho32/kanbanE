---
id: R00119
status: Neu
datum: 2026-12-11
---

# R00119: Pfadwerte ohne Punktfolge sichern — kein frei wählbarer Wert kann `.` oder `..` heißen

## Beschreibung

Jeder frei wählbare Wert, den Oberfläche oder Agent als Segment in einen Weg setzen (Slug eines Boards, Kürzel, Nummernkreis-Präfix, Signal- und Klassenschlüssel, Herkunftselement, Ids), folgt heute einer Regel, die keinen Punkt zulässt (Bestandsaufnahme A00130). Diese Anforderung baut keine neue Abweisung, sondern einen Wächter: Tests, die jede dieser Regeln gegen Punktfolgen prüfen und rot werden, sobald eine Regel gelockert wird oder ein neuer Weg einen Parameter ohne Regel bekommt. So bleibt die Aussage „ein Wert kann nie `.` oder `..` heißen und deshalb nie ein anderes Objekt treffen“ dauerhaft wahr.

Zahlt ein auf: [Vision](R00000-vision.md) — Leitplanke 6 „Gleichberechtigung … ein Agent darf nie mehr als sein Benutzer“: ein Agent, der einen angelegten Wert wieder in einen Weg setzt, trifft genau das genannte Objekt.

### Domänenbezug
- [Slug](../Dokumentation/Domaenenwissen/D00002-slug.md)
- [Kürzel](../Dokumentation/Domaenenwissen/D00041-kuerzel.md)
- [Nummernkreis](../Dokumentation/Domaenenwissen/D00005-nummernkreis.md)
- [Weg (API)](../Dokumentation/Domaenenwissen/D00052-weg-api.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)

## User Stories

### US-1
**Eine gelockerte Regel fällt vor dem Merge auf**

Als Betreiber einer kanbanE-Instanz, deren Agenten angelegte Kürzel und Slugs in Wege setzen, möchte ich, dass jede Änderung, die einen Punkt in einer Pfadwertregel zulässt, im Gate rot wird, damit nie ein Board, eine Person oder eine Anwendung `.` oder `..` heißen kann und ein Aufruf mit diesem Wert das Elternobjekt trifft.

**Szenario: Bestand hält**
- **Gegeben** die 11 Pfadwertregeln aus A00130 am Stand dieser Karte
- **Wenn** jeder Kandidat `.`, `..`, `...`, `%2e`, `.a`, `a.`, `a.b` jeder Regel vorgelegt wird
- **Dann** weist jede Regel jeden Kandidaten ab: 77 Fälle, 77 Abweisungen
- **Und** je Regel wird ein gültiger Beispielwert (`entwicklung` für den Slug, `mi` für das Personenkürzel, `KE` für den Präfix …) angenommen

**Szenario: Titel aus Punkten ergibt keinen Slug mit Punkt**
- **Gegeben** ein Board-Titel aus den Kandidaten, etwa `..` oder `a.b`
- **Wenn** daraus der Slug abgeleitet wird
- **Dann** ist er leer und das Anlegen wird abgewiesen (`..` → keine Adresse) oder er enthält keinen Punkt (`a.b` → `a-b`)

**Szenario: Kürzel mit Punkt eingeschmuggelt (Fehlerfall)**
- **Gegeben** die Kürzelregel wird auf `[a-z0-9.]` gelockert
- **Wenn** der Wächter läuft
- **Dann** ist er rot, und die Meldung nennt die Regel und den Kandidaten (etwa „Personenkürzel nimmt `..` an“)

### US-2
**Ein neuer Weg bringt seine Regel mit**

Als Betreiber möchte ich, dass ein neuer Weg mit einem Pfadparameter ohne Eintrag in der Tabelle der Pfadwertregeln im Gate rot wird, damit kein künftiger Wert ohne geprüfte Regel in einen Weg gelangt.

**Szenario: alle heutigen Parameter haben eine Regel**
- **Gegeben** die Wege, die `GET /api/endpunkte` am Stand dieser Karte nennt
- **Wenn** je Weg jeder Parameter `{…}` mit der Tabelle abgeglichen wird
- **Dann** hat jedes Paar (Weg, Parameter) eine Zeile, außer dem Fangweg `/api/{**rest}`, und die Zahl der geprüften Paare ist größer als 0

**Szenario: Parameter ohne Regel (Fehlerfall)**
- **Gegeben** die Zeile für `{praefix}` fehlt in der Tabelle
- **Wenn** der Routentest läuft
- **Dann** ist er rot, und die Meldung nennt `/api/nummernkreise/{praefix}` und `{praefix}`

## Funktionale Anforderungen

- Eine Tabelle nennt je Paar (Weg, Pfadparameter) die Regel, die den Wert prüft; dieselbe Tabelle speist Allquantor und Routentest (eine Quelle, keine Abschrift).
- Allquantor: jede Regel × jeder Kandidat aus {`.`, `..`, `...`, `%2e`, `.a`, `a.`, `a.b`} → abgewiesen; je Regel ein gültiger Beispielwert → angenommen.
- Routentest: jeder Parameter jedes Wegs aus `GET /api/endpunkte` außer dem Fangweg hat eine Zeile.
- Kein Produktivcode, keine neue Abweisung, keine neuen Fehlercodes (ADR-0073), keine Oberfläche, keine Datenbank-Änderung (PO #276).

## Nicht-funktionale Anforderungen

- Sicherheit: Rückschrittschutz für die Pfadwertregeln; die Abweisung am Rand (Punktsegmente im Rohziel) leistet I0244 / R00118, nicht diese Anforderung.
- Performance: kein Zeitkriterium; reine Tabellentests.

## Akzeptanzkriterien

Fertig-Kriterium von I0245 im Wortlaut: „Gegeben die Pfadwertregeln aus A00130 (Board-Slug samt Ableitung aus dem Titel, Kürzel von Person, Benutzer, Anwendung und Git-Remote, Nummernkreis-Präfix, Signal- und Klassenschlüssel, Herkunftselement, Ids), wenn jeder Kandidat aus {`.`, `..`, `...`, `%2e`, `.a`, `a.`, `a.b`} jeder Regel vorgelegt wird, dann weist jede Regel jeden Kandidaten ab; jeder `{param}` jedes Wegs aus `GET /api/endpunkte` (außer dem Fangweg `/api/{**rest}`) hat eine Zeile in der Tabelle der Regeln, ein Parameter ohne Zeile macht den Routentest rot; je Regel ein Mutant, der einen Punkt zulässt (Slug `[a-z0-9.-]`, Kürzel `[a-z0-9.]`, …), macht den Allquantor rot. Kein Produktivcode, keine neuen Fehlercodes, keine Oberfläche.“

Je Kriterium die vorgeschlagene Testebene in Klammern.

### Allquantor (Einheitstest, `KanbanE.BL.Tests`)
- [x] Gegeben die 11 Regeln (Board-Slug, Personenkürzel, Zielkürzel des Benutzers, Anwendungskürzel, Remotekürzel, Nummernkreis-Präfix, Signalschlüssel, Klassenschlüssel, Herkunftselement, Guid-Id, Zahl-Id), wenn jeder der 7 Kandidaten jeder Regel vorgelegt wird, dann sind alle 11 × 7 = 77 Fälle abgewiesen und der Test prüft die Fallzahl 77.
- [x] Gegeben je Regel ein gültiger Beispielwert (`entwicklung`, `mi`, `MI`, `kd`, `KE`, `fertig`, `kd:4711`, eine Guid, `1`), wenn er der Regel vorgelegt wird, dann wird er angenommen (Positivkontrolle: der Allquantor ist nicht leer grün).
- [x] Gegeben ein Board-Titel `..`, `...`, `.a`, `a.` oder `a.b`, wenn der Slug abgeleitet wird, dann ist er leer (Anlegen ohne Adresse abgewiesen) oder enthält keinen Punkt (`a.b` → `a-b`).

### Routentest (Akzeptanztest mit dem API-Treiber)
- [x] Gegeben die Wege aus `GET /api/endpunkte`, wenn je Weg jeder Parameter `{…}` (Einschränkung wie `:int` entfernt) abgeglichen wird, dann hat jedes Paar (Weg, Parameter) eine Zeile der Tabelle, genau der Fangweg `/api/{**rest}` ist ausgenommen, und die Zahl der Paare ist größer als 0 und gleich der Zahl der Parameter in der Liste.
- [x] Gegeben die Zeile `{praefix}` fehlt in der Tabelle, wenn der Routentest läuft, dann ist er rot und nennt Weg und Parameter.

### Mutationsprobe (entwickler, im Bericht; nicht committet)
- [x] Gegeben je eigene Regel ein Mutant, der einen Punkt zulässt (9 Mutanten: Slug `[a-z0-9.-]`, Personenkürzel `[a-z0-9.]`, Zielkürzel `[A-Za-z0-9.]`, Anwendungs- und Remotekürzel `[a-z0-9.]`, Präfix mit Punkt als Zeichen, Signal- und Klassenschlüssel mit Punkt in der Zeichenklasse, Herkunft ohne Pflicht-Doppelpunkt), wenn der Allquantor läuft, dann ist er bei jedem Mutanten rot; nach dem Zurücklegen (`git checkout` + `touch`, erzwungener Neubau) grün.

## Betroffene Verzeichnisstruktur

Tests in `Source/KanbanE.BL.Tests/Wege/` (Allquantor, Regeltabelle) und `Source/KanbanE.AcceptanceTests/Testfaelle/Api/` (Routentest); die Regeln selbst in `Source/KanbanE.BL/` bleiben unverändert.

## Technische Überlegungen

### Ablauf
1. **Regeltabelle** (Testdaten): Paar (Weg, Parameter) → Regel (Prüffunktion, gültiger Beispielwert).
2. **Allquantor**: Regeln × Kandidaten → Urteil je Fall; Fallzahl und Positivkontrolle.
3. **Routentest**: `GET /api/endpunkte` → Paare (Weg, Parameter) → Paare ohne Zeile (leer).
4. **Mutationsprobe** je Regel, Ergebnis im Bericht.

### Grobentwurf (Vorplanung — welche Bubbles es am Ende werden, entscheidet der entwickler)

- B1222 Testfall Allquantor über alle Pfadwertregeln — Regeltabelle × Kandidaten → Urteil je Fall
- B1223 Routentest: jeder Pfadparameter hat eine Regel — Endpunktliste → Paare ohne Regel (leer)
- B1224 Mutationsprobe je Regel — Mutant → Testergebnis rot

**Wichtige Einstiegsstellen:** die Prüffunktionen `Boardslug.KannEinSlugSein`, `Boardtitelpruefung.Pruefe`, `Kuerzelregel.IstGueltig`, `Zielkuerzel.Aus`, `Anwendungskuerzel.Pruefe`, `Remotekuerzel.Pruefe`, `Nummernkreispraefix.IstGueltig`, `Signalschluessel.Pruefe`, `Klassenschluessel.Pruefe`, `Aufgabenherkunftspruefung.Pruefe` (alle in `KanbanE.BL`, über `InternalsVisibleTo` für beide Testprojekte sichtbar); die Endpunktliste aus I0033.

Die Tabelle braucht eine Quelle für beide Testprojekte (z. B. als eingebundene Datei in `KanbanE.AcceptanceTests`), weil die Akzeptanztests `KanbanE.BL.Tests` nicht referenzieren.

### Änderungen an bestehenden Klassen
Keine.

## Tests
- **Unit:** Allquantor und Slug-Ableitung — reine Funktionen ohne Seiteneffekte.
- **Integration:** keine (keine Datenbank berührt).
- **Akzeptanz:** Routentest über den API-Treiber in-process; kein Browser-E2E (kein Hot Path, keine Oberfläche).

## Abhängigkeiten
- Abhängig von: I0244 Punkt-Segmente im Pfad abweisen (R00118, Zweig `karte/274`, rot) — A00130 nennt die Punktsegmentsperre als zweite Absicherung.
- Blockiert: —

## Offene Fragen
- keine; PO #276 (1) Wächter statt Abweisung und (2) keine weiteren DB-CHECKs sind entschieden (`AI-Team/po-entscheidungen.md`).

## Manuelle Vorbereitungstätigkeiten
- keine

## Manuelle Nachbereitungstätigkeiten
- keine

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser war der Fund aus Karte #75: ein Segment `..` im Weg trifft das Elternobjekt mit derselben Methode, und die Karte #276 fragte, ob ein angelegter Wert so heißen kann. Die Bestandsaufnahme (A00130) zeigt: heute nicht, weil jede Regel eine Whitelist ohne Punkt ist. Das Risiko liegt also in der Zukunft — eine gelockerte Regel (Punkt im Kürzel für Versionsnamen) oder ein neuer Weg mit einem Parameter ohne Regel machte `..` wieder möglich, ohne dass ein Test es merkt. Der Wächter bindet die Aussage an das Gate: wer eine Regel lockert, sieht den Allquantor rot; wer einen Weg ohne Regel einführt, sieht den Routentest rot. Eine Sonderregel für `.`/`..` je Wert wäre tote Doppelung, weil die Regeln Punkte schon ausschließen.

## Missing-Docs
- keine

## Notizen

Verworfene Alternativen (architekt #276, PO #276 (1)):
- A) nichts bauen — ließe ein späteres Lockern unbemerkt.
- B) Sonderregel `.`/`..` je Wert mit neuem Fehlercode — tote Doppelung, die Regeln schließen Punkte schon aus.

Außerhalb des Umfangs: DB-CHECKs für Anwendungs-, Remote-, Signal- und Klassenschlüssel (PO #276 (2): nein, Härtung); Remote-Pfad im JSON-Körper (kein Wegsegment).
