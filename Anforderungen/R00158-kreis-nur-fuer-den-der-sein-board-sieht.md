---
id: R00158
status: Neu
datum: 2026-12-15
---

# R00158: Kreis nur für den, der sein Board sieht

## Beschreibung

Eine Aufgabe, die auf einem Board mit eigenem Nummernkreis angelegt wurde, trägt dessen Slug für immer als Kreis (`personal#2`), auch wenn sie geteilt oder verschoben wird. Wer das Board dieses Kreises nicht sieht, bekommt die Nummer der Aufgabe künftig nicht mehr — weder beim Lesen der Aufgabe noch als Karte noch in der Aufgabenliste —, und die Kreisadresse antwortet ihm wie ein Kreis, den es nicht gibt. Damit verrät weder eine Antwort noch das Raten über die Kreisadresse den Namen eines Boards, auf das er kein Recht hat.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielgruppe („jeder sieht nur, was ihn angeht“), Zielbild 2 (Rechte je Board, API-Keys erben die Rechte ihres Benutzers) und Leitplanke 6 (ein Agent darf nie mehr als sein Benutzer).

Herkunft: Befundkarte #309 (Angriffsmatrix-I0043 Entscheidung 2, Zeile C3), Entscheidung [ADR-0112](../Dokumentation/ADRs/0112-kreis-eines-nicht-sichtbaren-boards-wird-nie-genannt-die-nummer-fehlt-fuer-diesen-leser-der-direktweg-antwortet-404-eine-sichtbarkeitsregel-fuer-den-kreis-in-sql.md) Variante A, PO #309 (`AI-Team/po-entscheidungen.md`, Zeilen 560–561). Die Zusagen von R00136 US-1 und US-2 bleiben im Wortlaut; diese Anforderung schließt die Lücke, die die Welt von R00136 nicht abgedeckt hat (dort lag nur `entwicklung#3` auf beiden Boards, also ein Kreis des sichtbaren Boards).

Nicht Umfang: eine Anzeige oder ein Hinweis „Nummer verborgen“ in der Oberfläche (PO #309 Frage 2: ohne Nummer wird nichts angezeigt, wie heute bei `null`); ein Kreiswechsel beim Teilen oder Verschieben (bricht ADR-0061 und PO #83 (1)); eine neunte Zeile der festen Ausnahmeliste (A00144); Ereignisstrom und Verlauf (nennen keine Nummer); `GET /api/nummernkreise` (nur Superadmin).

### Domänenbezug
- [Nummernkreis](../Dokumentation/Domaenenwissen/D00005-nummernkreis.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Slug](../Dokumentation/Domaenenwissen/D00002-slug.md)
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md)
- [Platz](../Dokumentation/Domaenenwissen/D00022-platz.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)

## User Stories

Personen und Daten: die Welt von R00136 — `mi` „Mira Imhof“ ist Administratorin von „Entwicklung“ und „Personal“; `jb` „Jonas Bauer“ ist auf „Entwicklung“ eingeladen, hat auf „Personal“ kein Recht und hat einen API-Key; „Personal“ hat den Slug und eigenen Nummernkreis `zqx7personal` (Marker). Dazu: `mi` legt auf „Personal“ die Aufgabe `zqx7personal#2` „Urlaubsplan abstimmen“ an und platziert sie zusätzlich auf „Entwicklung“ (sie liegt auf beiden); sie legt auf „Personal“ `zqx7personal#3` „Raumplan prüfen“ an und verschiebt sie nach „Entwicklung“ (sie liegt nur dort); aus `zqx7personal#2` gliedert sie eine Teilaufgabe als eigene Aufgabe auf „Entwicklung“ aus (deren Quelle ist `zqx7personal#2`). Titel und übrige Felder dieser Aufgaben tragen keinen Marker. Eine Aufgabe im globalen Nummernkreis `NUM` liegt als `NUM#1` (erste Aufgabe dieses Kreises) auf „Entwicklung“.

### US-1

**Keine Nummer aus einem verborgenen Kreis**

Als `mi`, die „Personal“ nur für sich und die Personalabteilung führt und einzelne Aufgaben mit „Entwicklung“ teilt, möchte ich, dass `jb` an diesen Aufgaben weder Kreis noch Nummer sieht, damit er den Namen von „Personal“ nicht über die Nummer einer geteilten Aufgabe erfährt.

**Szenario: Geteilte Aufgabe lesen**
- **Gegeben** `zqx7personal#2` liegt auf „Personal“ und „Entwicklung“
- **Wenn** `jb` sie über ihre Guid liest
- **Dann** bekommt er die Aufgabe mit Titel „Urlaubsplan abstimmen“ und ohne Nummer
- **Und** in der Antwort steht nirgends `zqx7personal`

**Szenario: Karte und Liste**
- **Gegeben** `zqx7personal#2` und `zqx7personal#3` liegen in der ersten Spalte von „Entwicklung“
- **Wenn** `jb` die Karten dieser Spalte und die Aufgabenliste liest
- **Dann** tragen beide Aufgaben keine Nummer, `entwicklung#1` und `NUM#1` tragen ihre Nummer unverändert

**Szenario: Quelle einer ausgegliederten Aufgabe**
- **Gegeben** die aus `zqx7personal#2` ausgegliederte Aufgabe liegt auf „Entwicklung“
- **Wenn** `jb` sie liest
- **Dann** nennt ihre Quelle die Aufgabe ohne Nummer

**Szenario: Wer das Board sieht, sieht die Nummer**
- **Gegeben** dieselbe Welt
- **Wenn** `mi` dieselben Aufgaben liest
- **Dann** sieht sie `zqx7personal#2` und `zqx7personal#3` unverändert

**Szenario: Recht verloren**
- **Gegeben** `jb` darf „Personal“ sehen und liest `zqx7personal#2` mit Nummer
- **Wenn** `mi` ihm das Recht auf „Personal“ entzieht und er die Aufgabe erneut über die Guid liest
- **Dann** trägt sie keine Nummer mehr

### US-2

**Kreisadresse eines verborgenen Boards wie nicht vorhanden**

Als `mi` möchte ich, dass `jb` über die Kreisadresse `zqx7personal/2` dieselbe Antwort bekommt wie über einen Kreis, den es nicht gibt, damit er durch Raten von Kreisnamen nicht herausfinden kann, welche Boards es gibt.

**Szenario: Kreisadresse einer für ihn sichtbaren Aufgabe**
- **Gegeben** `jb` sieht `zqx7personal#2` über „Entwicklung“
- **Wenn** er sie über die Kreisadresse `zqx7personal/2` und daneben `gibt-es-nicht/2` abruft, mit Sitzung und mit seinem Key
- **Dann** bekommt er beide Male „Aufgabe nicht gefunden“ mit gleichem Status, Fehlercode, Rumpf und Köpfen bis auf Datum und Anfragekennung
- **Und** dieselbe Kreisadresse liefert `mi` die Aufgabe

**Szenario: Kreisadressen, die er sieht**
- **Gegeben** dieselbe Welt
- **Wenn** `jb` `entwicklung/1` und `NUM/1` abruft
- **Dann** bekommt er beide Aufgaben

## Funktionale Anforderungen
- Die Nummer einer Aufgabe (Kreis und Zahl) erhält ein Leser nur, wenn ihr Kreis global ist oder er das Board sieht, dessen Slug der Kreis ist; sonst fehlt sie (`nummer` ist `null`), auch in der Quelle einer ausgegliederten Aufgabe.
- „Sieht das Board“ heißt dasselbe wie überall: aktives Board, Recht ab „eingeladen“; der Superadmin sieht jedes Board; ein archiviertes oder gelöschtes Board sieht kein anderer Leser.
- Die Kreisadresse `GET /api/aufgaben/{kreis}/{nummer}` antwortet für einen Kreis, dessen Board der Leser nicht sieht, mit derselben 404 `aufgabe.nicht-gefunden` wie für einen unbekannten Kreis — auch wenn er die Aufgabe über ein anderes Board sieht.
- Die Beschreibung des Wegs `GET /api/aufgaben/{kreis}/{nummer}` und des Feldes `nummer` nennt die Regel in einem Satz.

## Nicht-funktionale Anforderungen
- Sicherheit: eine Regel an einer Stelle für alle Lesewege mit Nummer und für die Kreisadresse; die feste Ausnahmeliste von R00136 bleibt bei acht Zeilen (Zeile 2 gilt nur für globale Kreise).
- Leistung: die Zahl der Datenbankabfragen je Lesen bleibt gleich, unabhängig davon, wie viele Aufgaben einer Seite einen verborgenen Kreis tragen (Rechenbeispiel: eine Kartenseite mit 30 Karten, davon 0, 1, 10 oder 30 mit Kreis `zqx7personal`, kostet jedes Mal dieselbe Zahl Abfragen wie heute).
- Protokoll: unverändert; die Kreisadresse erscheint dort weiter nur in der Form, die R00143 vorgibt.

## Akzeptanzkriterien

### Kriterium der Interaction (I0260)
- [ ] Gegeben `jb` hat kein Recht auf „Personal“, sieht „Entwicklung“, und die Aufgabe `zqx7personal#2` ist auf „Personal“ angelegt und mit „Entwicklung“ geteilt, wenn `jb` sie über ihre Guid, als Karte von „Entwicklung“, in der Aufgabenliste und über die Kreisadresse `zqx7personal/2` liest, dann trägt sie keine Nummer und keinen Kreis, nirgends steht `zqx7personal`, die Kreisadresse bekommt dieselbe 404 wie `gibt-es-nicht/2`, und `mi`, die „Personal“ sieht, liest unverändert `zqx7personal#2`. (API-Treiber)

### Keine Nummer, kein Marker
- [ ] Gegeben `zqx7personal#2` auf beiden Boards und `zqx7personal#3` nur auf „Entwicklung“, wenn `jb` mit Sitzung und mit Key jede der beiden über die Guid, die Karten der Spalte von „Entwicklung“ und die Aufgabenliste liest, dann ist `nummer` an beiden `null`, alle übrigen Felder sind wie für `mi`. (API-Treiber)
- [ ] Gegeben die aus `zqx7personal#2` ausgegliederte Aufgabe auf „Entwicklung“, wenn `jb` sie liest, dann nennt `quelle` die Aufgabe mit `nummer` `null`. (API-Treiber)
- [ ] Gegeben diese Welt, wenn `jb` **jeden** lesenden Weg der API-Beschreibung mit gültigen Zielen aus „Entwicklung“ aufruft, dann steht `zqx7personal` in keinem Rumpf und keinem Kopf; die Menge der Wege kommt aus der Beschreibung, nicht aus einer Liste im Test. (API-Treiber)
- [ ] Gegeben dieselbe Welt, wenn `mi` dieselben Wege liest, dann tragen die Aufgaben `zqx7personal#2` und `zqx7personal#3` (Positivkontrolle: der Marker ist wirklich da). (API-Treiber)
- [ ] Gegeben `NUM#1` und `entwicklung#1` auf „Entwicklung“, wenn `jb` sie über Guid, Karten und Liste liest, dann tragen beide ihre Nummer (globaler Kreis und Kreis des sichtbaren Boards bleiben). (API-Treiber)
- [ ] Gegeben `jb` darf „Personal“ sehen und liest `zqx7personal#2` mit Nummer, wenn `mi` ihm das Recht entzieht und er die Aufgabe erneut liest, dann ist `nummer` `null`; dasselbe gilt, wenn „Personal“ archiviert oder gelöscht wird; der Superadmin ohne Rechtezeile sieht die Nummer weiter. (API-Treiber)

### Kreisadresse ohne Orakel
- [ ] Gegeben `jb` sieht `zqx7personal#2` und `zqx7personal#3` über „Entwicklung“, wenn er mit Sitzung und mit Key `zqx7personal/2`, `zqx7personal/3` und `gibt-es-nicht/2` abruft, dann bekommt er dreimal 404 `aufgabe.nicht-gefunden` mit gleichem Status, Rumpf und Köpfen bis auf Datum und Anfragekennung, und dieselben Aufgaben über ihre Guid liefern 200. (API-Treiber)
- [ ] Gegeben dieselbe Welt, wenn `mi` `zqx7personal/2` abruft, dann bekommt sie die Aufgabe; wenn `jb` `entwicklung/1` und `NUM/1` abruft, bekommt er beide. (API-Treiber)
- [ ] Gegeben die API-Beschreibung, wenn sie gelesen wird, dann nennen der Weg `GET /api/aufgaben/{kreis}/{nummer}` und das Feld `nummer` die Regel „nur für Leser, die das Board des Kreises sehen“ in einem Satz. (Beschreibungsprüfung)

### Kosten
- [ ] Gegeben eine Kartenseite, eine Seite der Aufgabenliste, das Lesen einer Aufgabe und die Kreisadresse, wenn 0, 1, 10 oder 30 der gelesenen Aufgaben einen für den Leser verborgenen Kreis tragen, dann ist die Zahl der Datenbankabfragen jedes Mal dieselbe und gleich der von heute. (Integration, Abfragezähler)

## Betroffene Verzeichnisstruktur
Das Prädikat liegt neben `Aufgabensichtbarkeit` in `Source/KanbanE.BL/Boards/Platzierung/`; eingesetzt wird es in `Source/KanbanE.BL/Aufgaben/Lesen/` (Aufgabe, Quelle, Kreisadresse), `Source/KanbanE.BL/Boards/Ansicht/` (Karten) und `Source/KanbanE.BL/Aufgaben/Liste/` (Liste). Akzeptanztests unter `Source/KanbanE.AcceptanceTests/Testfaelle/Sichtbarkeit/`, die Welt in `Testsprache/Sichtbarkeit/`; Integration unter `Source/KanbanE.BL.IntegrationTests/`. Die Testauswahl in `Werkzeuge/Testauswahl/zuordnung.toml`.

## Technische Überlegungen

Grundlage: ADR-0112 (Entscheidung 1–5), A00144 (Ausnahmeliste, Zeile 2 nur globale Kreise), A00025 (Nummernkreise). Die Bubbles der WBS sind **Vorplanung**; welche es am Ende werden, entscheidet der Entwickler.

### Ablauf
1. **Prädikat** `Kreissichtbarkeit.IstSichtbar("n")` (B1637): Kreis global ODER Board mit diesem Kreis sichtbar nach `Sichtbarkeitsfilter.BoardBIstSichtbar` und `Boardzustand.Aktiv`; Superadmin wie überall.
2. **Leseabfragen** (B1639): `AufgabenleseRepository` (Aufgabe und Quelle), `BoardleseRepository` (Karten), `AufgabenlisteRepository` (Liste) liefern Kennung und Nummer nur unter dem Prädikat (`CASE WHEN … THEN … END`), sonst `NULL`; `Nummernantwort.Aus` und `Aufgabennummer?` bleiben.
3. **Kreisadresse** (B1640): `LiesSichtbareKennungImKreis` prüft zusätzlich das Prädikat; ein Treffer ohne Kreissichtbarkeit ist „nicht gefunden“.
4. **Beschreibung** (B1640): ein Satz an Weg und Feld.
5. **Halt** (B1641–B1643): Abfragezähler, Testauswahl, Mutationsprobe je Stelle.

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** die drei Lese-Repositories und die Auflösung der Kreisadresse; keine neue Route, kein neuer Endpunkt, keine Migration (falls der Kreis sein Board nur über den Slug findet, prüft der Entwickler am Schema, ob ein Verweis per Primärschlüssel vorhanden ist — gemeinsames Gelerntes „nie per Kürzel verweisen“).

- `Kreissichtbarkeit` (statische SQL-Bausteine, Operation) — liefert die Bedingung, ob der Leser den Kreis eines Nummernkreis-Alias sehen darf.
  - `string IstSichtbar(string nummernkreisAlias)`

### Änderungen an bestehenden Klassen
- `AufgabenleseRepository` — Abfrage der Aufgabe, der Quelle und `LiesSichtbareKennungImKreis` mit dem Prädikat.
- `BoardleseRepository` — Kartenabfrage (`LiesPlatz`) mit dem Prädikat.
- `AufgabenlisteRepository` — Seitenabfrage mit dem Prädikat.
- `Sichtbarkeitswelt` (Testsprache) — Zusatz „geteilte Aufgaben aus Personal“, nur in Welt 1 und nur in den Tests dieser Anforderung.

## Tests
Nach Skill `test-pyramide`.

**Kandidaten für Unit Tests:** keine — die Regel ist SQL; reine Logik entsteht nicht.

**Integration:** Prädikat je Leser und Kreisart (global, sichtbar, verborgen, archiviert, gelöscht, Superadmin) gegen die echte Test-Datenbank; Abfragezähler an den vier Lesestellen.

**E2E:** API-Treiber über die echte HTTP-Grenze für US-1 und US-2 (Sichtbarkeit ist kein Hot Path, kein Browser nötig; die Oberfläche behandelt `null` schon). Mutationsprobe: das Prädikat je Stelle einzeln entfernt → mindestens ein Test rot.

## Abhängigkeiten
- Abhängig von: I0090 „Nur Sichtbares, überall“ (gruen, R00136: Welt, Markerscan, Sichtbarkeitsregel), F0112 „Seite, Direktweg und sechs Filter“ (rot in der WBS, Code der Liste und der Kreisadresse auf `main`, R00143).
- Blockiert: nichts.

## Umfang
I0260: 7 Bubbles (B1637–B1643), Aufwand laut WBS 6 × fest (2, 2, 2, 2, 1, 2) und 1 × 2–4 (B1639) — Summe 13–15 (gezählt aus der Spalte Aufwand, Richtwerte ungemessen).

## Offene Fragen
- keine (PO #309 hat Variante A und die Anzeige ohne Nummer entschieden).

## Manuelle Vorbereitungstätigkeiten
- keine

## Manuelle Nachbereitungstätigkeiten
- keine

## Warum löst diese Anforderung das Problem? (Pflicht)
Auslöser ist der Befund der Angriffsmatrix zu I0043: ein Eingeladener von „Entwicklung“ liest an einer geteilten Aufgabe `kreis: personal` und kann über die Kreisadresse Slugs fremder Boards erraten. Der Slug wählt der Administrator frei und kann Vertrauliches tragen (`kuendigung-meier`). Wenn die Nummer nur noch unter derselben Sichtbarkeitsregel ausgegeben wird wie das Board selbst, dann erscheint der Slug in keiner Antwort eines Lesers ohne Recht, und weil die Kreisadresse dieselbe Regel prüft, antwortet sie für einen verborgenen Kreis wie für einen unbekannten — das Raten bringt nichts mehr. Der Hebel liegt bei der Ausgabe und der Auflösung, nicht beim Teilen: der Kreis ist unveränderlich (PO #83 (1)), also endet das Leck nur durch Weglassen. Eine Stelle für die Regel sorgt dafür, dass ein vergessener Leseweg den Markerscan rot macht statt erst einen Prüfer zu brauchen.

## Missing-Docs
- keine

## Notizen
Verworfene Alternativen (ADR-0112): B Festwert statt Kreis — die Zahl zeigte die Größe des verborgenen Kreises und kollidierte in der Anzeige mit einer eigenen Nummer; C neunte Zeile der Ausnahmeliste — erstmals ein Name statt einer Zahl, und das Orakel der Kreisadresse bliebe; D Warnung beim Teilen — schließt weder API noch Kreisadresse; E Kreiswechsel beim Teilen — bricht ADR-0061 und PO #83 (1).

Akzeptierte Schwäche: `nummer: null` hat zwei Gründe (noch nicht platziert, verborgen); heute muss sie niemand unterscheiden (ADR-0112).
