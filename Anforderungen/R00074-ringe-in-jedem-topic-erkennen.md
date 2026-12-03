---
id: R00074
status: Neu
datum: 2026-12-03
---

# R00074: Ringe in jedem Topic erkennen, Ring in Aufgaben auflösen

## Beschreibung

Der Architekturtest R6 erkennt künftig Ringe beliebiger Länge, nicht nur Paare. Er läuft über die Topic-Ebene und über die Komponenten **jedes** obersten Ordners von `KanbanE.BL`. Eine feste Liste von Topics gibt es nicht mehr. Damit er dort grün sein kann, verschwinden zwei Ringe. Der echte Ring `Lesen` ↔ `Aufgabenherkunft` in `Aufgaben` fällt weg, weil `Lesen` einen eigenen Lesewert für die gespeicherte Herkunft bekommt. Der Scheinring `Loeschen` ↔ `Verlauf` in `Benutzerverwaltung` fällt weg, weil nur Typen auf oberster Ebene als Typnamen einer Komponente zählen. Nach außen ändert sich nichts: die API liefert die Herkunft einer Aufgabe wie bisher.

Zahlt ein auf: [Vision](R00000-vision.md) — keinen Zielbild-Punkt. Die Anforderung ist Entwicklungs-Infrastruktur (Dialog D0019 „Entwicklung und Gate“). Sie hält den Schnitt der BL nach Topics (ADR-0009) prüfbar, auf dem alle Interactions aufbauen.

### Domänenbezug
- [Kürzel](../Dokumentation/Domaenenwissen/D00041-kuerzel.md) — die gespeicherte Herkunft trägt das **heutige** Kürzel der Anwendung, nachgeschlagen über den Primärschlüssel (ADR-0049)

Begriffe, die das Glossar nicht führt (es führt nur Produktbegriffe):
- **Topic**: ein oberster Ordner von `KanbanE.BL` mit Quelltext (`Quelltext.ObersteOrdner`, R3).
- **Komponente**: ein Unterordner eines Topics mit Quelltext. Dateien direkt im Topic-Ordner gehören keiner Komponente.
- **Verweis**: Komponente X verweist auf Y, wenn ein Wort im Quelltext von X der Name eines Typs von Y ist. Wörter werden wie heute gelesen, ohne Memberzugriff, Strings und Kommentare.
- **Typ auf oberster Ebene**: ein Typ, der nicht in einem anderen Typ steht. Gemessen wird die Klammertiefe, nachdem Kommentare sowie normale, wörtliche, rohe und Zeichenliterale entfernt sind. Beim Datei-Namensraum `namespace X;` ist das Tiefe 0, beim Block-Namensraum Tiefe 1.
- **Ring**: eine stark zusammenhängende Gruppe von mindestens zwei Komponenten bzw. Topics. Jedes Mitglied erreicht jedes andere über Verweise.

## User Stories

### US-1
**Ein eingeführter Ring macht das Gate rot und nennt ihn**

Als entwickler, der eine Komponente in irgendeinem Topic der BL ändert, möchte ich, dass R6 jeden Ring findet, gleich wie lang, und seine Mitglieder nennt. Dann erfahre ich im Gate von der Rückabhängigkeit und nicht erst im Review oder beim nächsten Umbau.

**Szenario: Ring über drei Komponenten**
- **Gegeben** ein Testbaum im Temp-Ordner mit den Komponenten `A`, `B`, `C` eines Topics und den Verweisen `A → B → C → A`
- **Wenn** R6 läuft
- **Dann** ist R6 rot, und die Meldung nennt den Ring `A, B, C`
- **Und** ohne den Verweis `C → A` ist R6 grün

**Szenario: Rückabhängigkeit in Aufgaben**
- **Gegeben** eine Kopie des Standes der Karte, in der `Lesen/Herkunftsliste.cs` wieder `Aufgabenherkunftsangabe` nutzt
- **Wenn** R6 für das Topic `Aufgaben` läuft
- **Dann** ist R6 rot mit dem Ring `Aufgabenherkunft, Lesen`

### US-2
**Gleich benannte Fälle zweier Ergebnisse sind kein Verweis**

Als entwickler, der für einen Interactor ein Ergebnis mit Fällen wie `Unbekannt` oder `OhneBearbeitungsrecht` schreibt (Hausmuster), möchte ich, dass ein gleich benannter geschachtelter Fall in einer Nachbarkomponente keine Kante erzeugt. Sonst wird das Gate rot, ohne dass es einen Verweis gibt.

**Szenario: Scheinring**
- **Gegeben** ein Testbaum mit `A/AErgebnis.cs` (`public abstract record AErgebnis { public sealed record Unbekannt : AErgebnis; }`) und `B/BErgebnis.cs` gleich mit `BErgebnis`
- **Wenn** die Verweise der Komponenten bestimmt werden
- **Dann** gibt es keine Kante, und R6 ist grün

**Szenario (Grenze): Klammern in Literalen und Kommentaren**
- **Gegeben** eine Datei mit `'{'`, `"}"`, `@"{"`, einem rohen String mit `{`, `// {` und `/* { */` vor `public sealed record Oben;` und darin einem geschachtelten `record Innen`
- **Wenn** die Typen auf oberster Ebene bestimmt werden
- **Dann** ist das Ergebnis genau {`Oben`}

### US-3
**Jede neue Komponente steht sofort unter R6**

Als architektur-reviewer, der eine Karte mit einer neuen Komponente prüft (etwa `Aufgaben/Kommentare` aus #105), möchte ich, dass R6 sie ohne einen nachgetragenen Testfall prüft. Dann kann eine vergessene Zeile keine Lücke im Gate öffnen.

**Szenario: alle Topics**
- **Gegeben** der Stand der Karte mit 20 obersten Ordnern in `KanbanE.BL`
- **Wenn** die Architekturtests laufen
- **Dann** läuft R6 für die Komponenten jedes dieser Ordner, darunter `Aufgaben` und `Benutzerverwaltung`, und jeder Fall ist grün

## Funktionale Anforderungen

- Als Typnamen einer Komponente zählen nur Typen auf oberster Ebene. Die Wörter einer Komponente werden wie heute gelesen (ADR-0054, 2A).
- R6 sucht stark zusammenhängende Komponenten statt gegenseitiger Paare, auf der Topic-Ebene und in jedem Topic. Die Meldung nennt je Ring die Mitglieder sortiert.
- Der Komponentenfall von R6 läuft über `Quelltext.ObersteOrdner("KanbanE.BL")`. Die feste Liste `Boards`, `Benutzer` entfällt.
- `Aufgaben/Lesen` bekommt einen eigenen Lesewert für die gespeicherte Herkunft mit heutigem Kürzel. `Lesen` nennt keinen Typ aus `Aufgabenherkunft` mehr (ADR-0054, 1B).
- `Aufgabenherkunftsangabe` bleibt die geprüfte Eingabe beim Setzen der Herkunft. Weder sie noch ihre Tests ändern sich.

## Nicht-funktionale Anforderungen

- Keine neue Abhängigkeit im Testprojekt, also weder Roslyn noch IL-Lesen (ADR-0054, verworfen wegen der Gate-Zeit ≤ 30 min, ADR-0026).
- Für API-Clients ändert sich nichts: Felder, Werte und Reihenfolge von `herkunft` bleiben gleich.
- Betrieb: nichts zu starten oder zu konfigurieren.

## Akzeptanzkriterien

Die Proben P1–P9 stammen wörtlich aus der Übergabe des architekt (`arch-216/uebergabe-planer.md`). In Klammern steht die vorgeschlagene Testebene, die endgültige nennt der entwickler im Bericht. Einen Interactor in `KanbanE.BL` gibt es nicht, denn das ist Test-Infrastruktur und ein Lesewert. Mutanten laufen nur auf committetem Stand in einer eigenen Kopie.

### Verweise lesen

- [x] **K1 Typen auf oberster Ebene** (Einheit, Lexer; Gegenprobe am ganzen Baum) Beleg: `QuelltextTests.P4_…`, `QuelltextTests.Wenn_ein_Literal_oder_Kommentar_Klammern_enthaelt_…` (28 Literalarten, 8 Lexer-Mutanten rot), `QuelltextTests.P5_…` (alle Dateien der BL)
  - P4: Gegeben eine Datei mit `'{'`, `"}"`, `@"{"`, `"""` + Zeilenwechsel + `{` + Zeilenwechsel + `"""`, `// {`, `/* { */` vor `public sealed record Oben;` und darin geschachteltem `record Innen`, wenn die Typen auf oberster Ebene bestimmt werden, dann sind es {`Oben`}. Heute rot: die Funktion fehlt, und heute zählt auch `Innen`.
  - P5: Gegeben jede `.cs`-Datei in `KanbanE.BL`, dann liefert jede mindestens einen Typ auf oberster Ebene. Im Nachbau des architekt grün über 438 Dateien.
  - Fehlfall: Ein Literal, das der Lexer übersieht, verschiebt die Tiefe. P5 wird dann rot, darum ist P5 Teil des Kriteriums und kein einmaliger Nachweis.
- [x] **K2 Scheinring weg, echter Ring über geschachtelten Typ bleibt** (Einheit, Testbaum im Temp-Ordner wie R5) Beleg: `QuelltextTests.P1_…`, `RingsucheTests.P2_…` (äußerer Typ, `using static`, Alias)
  - P1: Gegeben ein Topic mit den Komponenten `A` und `B`, dazu `A/AErgebnis.cs` mit `namespace T.A; public abstract record AErgebnis { public sealed record Unbekannt : AErgebnis; }` und `B/BErgebnis.cs` gleich mit `BErgebnis`. Wenn die Verweise bestimmt werden, dann hat `Komponentenverweise` keine Kante, und R6 ist grün. Heute rot: `A <-> B`.
  - P2: Gegeben der Baum aus P1, in dem zusätzlich `B` `AErgebnis.Unbekannt` und `A` `BErgebnis` nennt, dann ist R6 rot mit dem Ring `A, B`. Ebenso in der Variante, in der `B` `using static T.A.AErgebnis;` enthält und bloß `Unbekannt` nennt. Heute rot, das bleibt so: es ist die Positivkontrolle für P1.

### Ringe finden

- [x] **K3 Ring über drei** (Einheit, Testbaum) Beleg: `RingsucheTests.P3_…` (Ring `A, B, C`; offen grün), `Wenn_zwei_getrennte_Ringe_bestehen_…`
  - P3: Gegeben ein Baum `A → B → C → A`, wenn R6 läuft, dann ist R6 rot, und die Meldung nennt den Ring `A, B, C`. Derselbe Baum ohne `C → A` ist grün. Heute wird der Ring nicht erkannt, weil R6 nur Paare sucht.
- [x] **K4 Alle Topics geprüft und grün** (Architekturtest am echten Code; Mutant in einer Kopie) Beleg: `ArchitekturTests.R6_die_komponenten_eines_topics_bilden_keinen_ring` mit 21 Fällen = 21 oberste Ordner auf Basis 64b15a9 (darunter `Aufgaben` mit `Kommentare`, `Benutzerverwaltung`, `Fremdtext`), `R6_der_komponentenfall_laeuft_fuer_jeden_obersten_ordner_der_bl_ohne_feste_liste`; P8-Mutant rot mit `Loeschen, Verlauf`
  - P6: Gegeben der echte Code, wenn R6 für jeden Eintrag aus `ObersteOrdner("KanbanE.BL")` läuft, dann sind alle Fälle grün. Die Zahl der Fälle ist gleich der Zahl der Ordner (laut Übergabe heute 21), und `Aufgaben` sowie `Benutzerverwaltung` sind darunter. Heute rot: `Aufgaben` mit dem Ring `Aendern, Aufgabenherkunft, Lesen`, `Benutzerverwaltung` mit dem Scheinring `Loeschen, Verlauf`.
  - Zählung des planer am 2026-12-03 auf `dfd0568`: Es gibt **20** oberste Ordner mit Quelltext (`git ls-tree -d dfd0568:Source/KanbanE.BL/`, ohne `bin`/`obj`). 21 sind es nur, wenn man den Fall der Topic-Ebene mitzählt. Das Kriterium hängt an der Gleichheit „Fälle = Ordner“, nicht an der Zahl.
  - P8: Gegeben `Benutzerverwaltung` ohne Änderung, nur mit der neuen Lesart der Typen, dann ist R6[`Benutzerverwaltung`] grün. Mit dem Mutanten „Typen werden wieder einschließlich geschachtelter gezählt“ ist R6 dort rot. Heute rot.
- [x] **K5 Ring in Aufgaben aufgelöst, Rückfall erkannt** (Mutant am echten Code, in einer Kopie, zurücklegen nach Regel) Beleg: P7-Mutant macht R6[`Aufgaben`] rot mit dem Ring `Aendern, Aufgabenherkunft, Lesen` (stark zusammenhängende Gruppe enthält `Aufgabenherkunft, Lesen`) und `R6_das_lesen_der_aufgaben_nennt_keinen_typ_der_aufgabenherkunft` rot
  - P7: Gegeben eine Kopie des Standes der Karte, in der `Lesen/Herkunftsliste.cs` wieder `Aufgabenherkunftsangabe` nutzt, wenn R6 läuft, dann ist R6[`Aufgaben`] rot mit dem Ring `Aufgabenherkunft, Lesen`. Ohne den Mutanten ist R6 grün. Die Probe wird nach dem Bau gefahren.

### Bestand

- [x] **K6 Herkunft nach außen unverändert** (API-Akzeptanz, Bestand) Beleg: `HerkunftAendernTests`, `AufgabeLesenTests` (Akzeptanz und Integration) ohne Änderung grün
  - P9: Gegeben eine Aufgabe mit der Herkunft `kbe:R00047`, wenn `GET /api/aufgaben/{guid}` gerufen wird, dann ist das Feld `herkunft` unverändert, also gleiche Kürzel, Verweise und Reihenfolge. Heute grün, das ist der Regressionsschutz, und die vorhandenen Tests reichen.
  - Hinweis des planer: Die vorhandenen Tests prüfen das mit `kd:I0007` und `kd:R00014` (`HerkunftAendernTests`, Reihenfolge und Version) und mit der leeren Liste (`AufgabeLesenTests`). Sie laufen ohne Änderung grün.

## Betroffene Verzeichnisstruktur

- `Source/KanbanE.BL.Tests/Architektur/Quelltext.cs`: Lexer und Typen auf oberster Ebene (`TypnamenIn`).
- `Source/KanbanE.BL.Tests/Architektur/ArchitekturTests.cs` (R6, Zeilen 253–288): Ringsuche, `TestCaseSource` über die obersten Ordner. Die Einheitstests mit Testbaum liegen beim Test von R5 im selben Ordner.
- `Source/KanbanE.BL/Aufgaben/Lesen/`: neu `Herkunftseintrag.cs`, geändert `Herkunftsliste.cs` und `AufgabenleseRepository.cs`.
- Das Web bleibt unverändert (`KanbanE.Web/Aufgaben/Aufgabenleseantwort.cs:82–90` liest `Kuerzel` und `Verweis` über die Eigenschaften).

## Technische Überlegungen

### Ablauf

Die Bubbles B0757–B0759 aus der WBS sind Vorplanung. Welche es beim Bauen wirklich werden, entscheidet der entwickler. Die Reihenfolge folgt der Übergabe des architekt: Jede Bubble beginnt mit ihrer Probe und ist einzeln grün.

1. **Lexer und Typen auf oberster Ebene** (B0757): P4, P5, P1 zuerst rot
   - 1.1 Kommentare (`//`, `/* */`) und Literale (normal, wörtlich `@"…"`, roh `"""…"""`, Zeichen `'…'`) entfernen, interpolierte Formen eingeschlossen
   - 1.2 Klammertiefe je Deklaration, Datei- oder Block-Namensraum
2. **Eigener Lesewert** (B0758): `Herkunftseintrag(Kuerzel, Verweis)` in `Lesen`, `Herkunftsliste` und `LiesHerkunftAsync` umgestellt, P9 bleibt grün
3. **Ringsuche über alle Topics** (B0759): P3, P2, P6, P8 rot, dann grün, danach die Mutantenprobe P7. Diese Bubble wird erst grün, wenn 1 und 2 fertig sind.

Kein Artboard: D0019 hat keinen Bildschirm.

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

Entscheidung und Varianten stehen in [ADR-0054](../Dokumentation/ADRs/0054-zyklenfreiheit-in-allen-topics-herkunft-im-lesen-als-eigener-lesewert-verweise-nur-ueber-typen-auf-oberster-ebene-vor-adr-0053.md) (gewählt 1B, 2A, 3A). Bausteine: [A00008 Einheitstests](../Dokumentation/Architektur/A00008-einheitstests.md) (R6), [A00031 Aufgaben](../Dokumentation/Architektur/A00031-aufgaben.md), [A00098 Aufgabe lesen](../Dokumentation/Architektur/A00098-aufgabe-lesen.md).

**Wichtige Einstiegsstellen:** `Quelltext.Verweise` (Typnamen je Ordner); die beiden R6-Tests; `AufgabenleseRepository.cs:115`.

- `Herkunftseintrag` (DTO, immutable record): die gespeicherte Herkunft einer Aufgabe mit heutigem Kürzel der Anwendung. Der Kommentar sagt, warum es neben `Aufgabenherkunftsangabe` einen zweiten Typ gleicher Form gibt (ADR-0054).
  - `public sealed record Herkunftseintrag(string Kuerzel, string Verweis)`
- `Herkunftsliste` (benannte Collection, bestehend): enthält künftig `Herkunftseintrag`.
- Typen auf oberster Ebene (Operation, pur, im Test): `.cs`-Text → Typnamen. Den Namen wählt der entwickler.
- Ringsuche (Operation, pur, im Test): Verweise → Ringe mit sortierten Mitgliedern, zum Beispiel Tarjan.

### Änderungen an bestehenden Klassen

- `Quelltext`: `TypnamenIn` zählt nur Typen auf oberster Ebene; `WoerterOhneMemberzugriff` bleibt.
- `ArchitekturTests`: `GegenseitigeVerweise` und `Paar` werden durch die Ringsuche ersetzt, die Komponentenfälle kommen über `TestCaseSource`.
- `Herkunftsliste`, `AufgabenleseRepository`: auf `Herkunftseintrag` umgestellt, `using KanbanE.BL.Aufgaben.Aufgabenherkunft` entfällt.

## Tests

Nach dem Skill `test-pyramide`. „Interactor je Interaction“ greift nicht, weil es keine neue Fachlogik gibt.

**Kandidaten für Unit Tests (pure Logik nach IOSP):** Lexer und Typen auf oberster Ebene (K1), Verweise und Ringsuche am Testbaum im Temp-Ordner (K2, K3), alle in `KanbanE.BL.Tests/Architektur/`.
**Integration:** keine neue. Der Lesewert läuft über die bestehenden Tests des Lesens.
**E2E:** keine neue. Die API-Akzeptanz der Herkunft ist Bestand (K6). K4 läuft als Architekturtest am echten Code, K5 als Mutantenprobe in einer Kopie.

## Abhängigkeiten

- Abhängig von: nichts (ADR-0054, Entscheidung 3A).
- Blockiert: I0214 Zahlen und Mehrfachwerte an jedem Leseweg gleich lesen (R00067, auf `karte/196`). Dort entfällt in B0740 der Teil „R6 transitiv“, es bleibt die Blattregel für `Abfragen`. I0214 bekommt `Braucht` I0220, nachzutragen auf `karte/196`.
- Neben #105 (`Aufgaben/Kommentare`): die Reihenfolge ist frei. Wer als Zweiter auf `main` kommt, fährt R6[`Aufgaben`] mit `Kommentare`. Im Nachbau des architekt ist das grün.

## Offene Fragen

- **Zahl der Fälle in P6** (architekt): Die Übergabe nennt 21, gezählt sind 20 Ordner (siehe K4). Empfehlung: Das Kriterium prüft die Gleichheit, nicht die Zahl. Vorläufig gilt die Empfehlung.
- **Begriffe Topic, Komponente, Verweis, Ring** (fachspezialist): Sie fehlen im Glossar. Empfehlung: Die Erklärung bleibt in dieser Anforderung, wie bei R00018 bis R00021.

## Manuelle Vorbereitungstätigkeiten

- keine

## Manuelle Nachbereitungstätigkeiten

- Nach dem Merge: in der Planung von #196 `Braucht` I0220 an I0214 setzen und B0740 auf die Blattregel kürzen (planer auf `karte/196`).

## Warum löst diese Anforderung das Problem? (Pflicht)

Den Anlass gab ADR-0053 (#196). Es wollte R6 zu einer Ringsuche machen, musste `Aufgaben` und `Benutzerverwaltung` aber ausnehmen, weil dort heute Ringe bestehen: ein echter über den Typ `Aufgabenherkunftsangabe`, der in `Lesen` etwas anderes bedeutet als in `Aufgabenherkunft`, und ein Scheinring über gleich benannte geschachtelte Fälle. Wenn die Heuristik nur Typen auf oberster Ebene zählt, fallen alle Scheinkanten weg und keine echte, denn ein geschachtelter Typ ist von außen nur über den Namen seines äußeren Typs erreichbar. Wenn `Lesen` einen eigenen Lesewert bekommt, fällt der echte Ring weg. Danach kann R6 ohne Ausnahme über jedes Topic laufen. Jede neue Komponente steht dann sofort unter Prüfung, und ein Rückfall in den Ring wird im Gate rot mit Namen. Hebel ist die Heuristik selbst und nicht eine Ausnahmeliste je Topic: Eine Liste müsste man bei jeder neuen Komponente pflegen, und gerade das hat die Lücke in `Aufgaben` entstehen lassen.

## Missing-Docs

- Die Lesart der C#-Literale (rohe und interpolierte Strings) ist für den Lexer aus der Sprachreferenz zu belegen, insbesondere `$"""…"""` mit mehreren `$`. Der entwickler nennt die Fundstelle im Bericht.

## Notizen

- Umfang: I0220 Ringe in jedem Topic erkennen, Ring in Aufgaben auflösen = 3 Bubbles, davon 2 Standard (~2 h) und 1 unklar (2–4 h). Rest: 4 h klar + 2–4 h unklar. Das sind Richtwerte aus der Hypothesen-Zählung, nicht gemessen.
- Verworfene Alternativen (ADR-0054):
  - 1A Typ nach `Lesen` verschieben: `Lesen` ändert sich aus Schreibgründen, und ein Typ trägt zwei Bedeutungen.
  - 1C Typ in die Topic-Wurzel legen: R6 sieht ihn dort nicht, und die Wurzel wird zum Sammelplatz.
  - 1D Richtung umkehren: bricht „Schreiber antwortet mit dem Bild“ (ADR-0048).
  - 2B Eigene Namen verdecken: entfernt nur 3 von 8 Scheinkanten.
  - 2C Typen per Reflexion: nicht am Testbaum prüfbar.
  - 3B #196 zuerst: `Aufgaben` bliebe lange ungeprüft.
  - 3C Parallel: der Algorithmus entstünde doppelt, ein Merge-Konflikt wäre sicher.
