# ADR-0074: Nachtragen mit frühem Zeitpunkt — Feld `zeitpunkt` im Körper von Anlegen und Bewegen, RFC 3339 mit Versatz, nur Administrator, die Spalten „fachlich“ und „geschrieben“ bestehen schon, monoton je Aufgabe und Board, Zukunft mit 60 s Toleranz, der Strom meldet die Schreibzeit

**Status**: Akzeptiert — Fragen 1–3 vom PO beantwortet (2026-12-11, `AI-Team/po-entscheidungen.md`, Einträge #41 I0041 (1)–(3)); Festlegungen 3 und 5 nach PO (4)–(8) angeglichen (2026-12-11, Lauf 41-architekt-2)
**Datum**: 2026-12-11
**Entscheider**: Claude (autonom, architekt, Karte #41 I0041, Lauf 41-architekt-1)
**Kontext-Anforderung**: — (WBS I0041 Mit früherem Zeitpunkt nachtragen, D0006; Vision Leitplanke 4 „Nachtragen mit früherem Zeitpunkt für Übernahmen“; D00017)
**Erprobt durch**: — (Bestand per Lesen belegt, `main` 267e4f2e; jede Festlegung ist am Bau je Test prüfbar)
**Ergänzt**: ADR-0014 (Festlegung 3 und 6: dort „Richtung“, hier die Einzelheiten), ADR-0072 (Person neben dem Benutzer), ADR-0073 (Fehlerform)

## Kontext

**Bestand** (Code gelesen auf `main` 267e4f2e und `karte/32`, `karte/34`):

- Die drei Historientabellen tragen schon `Zeitpunkt` (fachlich), `GeschriebenAm`, `Nachgetragen BIT`, `BenutzerId`, `PersonId` und `CHECK (Zeitpunkt <= GeschriebenAm)` (`Migrationen/0003_boards.sql`, `0006_aufgabe.sql`, `0008_benutzer_ereignis.sql`); `INSTEAD OF UPDATE, DELETE`-Trigger machen sie anhängend. Jeder Schreibweg in `EreignisRepository` setzt heute `@Jetzt` für beide Zeitpunkte und `Nachgetragen = 0`; `Wechsel`, `Aufgabenanlage` und `GeschriebenesEreignis` tragen ein einziges `Zeitpunkt`. Es ist **keine Migration nötig**.
- Die Zeit kommt aus `TimeProvider` im Interactor (`AufgabeAnlegen.cs:113`, `KarteBewegen.cs:112`), nie aus der Anfrage. `AufgabeAnlegen` und `KarteBewegen` lesen den Körper tolerant: unbekannte Felder werden still ignoriert (`Bewegungsform.Pruefe`, `Aufgabenendpunkt.LiesAnfrage`) — ein heute mitgeschicktes `zeitpunkt` wirkt also **nicht**, und der Absender erfährt es nicht. Der Kommentar-Leser weist es ausdrücklich als unbekanntes Feld ab (B0572).
- Ein Anlegen schreibt `aufgabe.angelegt` (`AufgabeEreignis`) und einen Zugang (`Spaltenwechsel` mit `VonSpalteId NULL`), beide mit demselben Zeitpunkt (`Aufgabenanlage.Zeitpunkt`); ein Bewegen schreibt genau einen `Spaltenwechsel` unter der Boardsperre (`KarteBewegen.SpeichereAsync`, `SperreBoardAsync`).
- Rechte: `RechteRepository.Darf(benutzer, board, Boardstufe.Administrator)` ist wahr für Superadmin und Board-Administrator; ein Key erbt die Rechte seines Eigentümers (A00111, ADR-0064). Die handelnde Person kommt mit ADR-0072 (`karte/32`) als Wert neben dem Benutzer in jede Schreibstelle; Rechte lesen sie nie.
- Strom: `Strommeldung` trägt `id` (= `Nr` aus `EreignisNr`), `art`, `board`, `zeit` und Kennungen, nie Inhalt. `Nr` ordnet die Schreibfolge, nicht die fachliche Zeit.
- Berichte (D0016, D0017) und der Verlauf (I0043, I0113) sind noch nicht gebaut; ADR-0014 legt fest: Berichte lesen `Spaltenwechsel (BoardId, Zeitpunkt)`, der Verlauf sortiert nach `(Zeitpunkt, Nr)`, Zustandstabellen mit Audit-Spalten sind keine Berichtsquelle, ein Bericht-Cache hängt an `Nr`.

Qualitätsszenarien:

1. **Integrität der Historie** — Ein Nachtrag ändert nie eine bestehende Zeile und lässt sich nie als echter Eintrag ausgeben: `GeschriebenAm`, `Nachgetragen`, `BenutzerId` und `PersonId` setzt allein der Server.
2. **Übernahme** — Ein Administrator überträgt eine kanbanD-Aufgabe mit ihrem Anlege- und ihren Bewegungszeitpunkten; Verlauf und Berichte zählen an den alten Tagen, jede Zeile nennt daneben die wahre Schreibzeit.
3. **Folgerichtigkeit** — Eine Bewegung „vor“ dem Anlegen oder vor einem früheren Wechsel derselben Aufgabe entsteht nicht; die Kette Von → Nach bleibt je Aufgabe und Board in der Zeit lückenlos.
4. **Ehrliche Ablehnung** — Wer ohne Recht einen Zeitpunkt mitschickt, bekommt 403 und nie einen stillen „jetzt“-Eintrag.

## Optionen

**A: Feld `zeitpunkt` im JSON-Körper der Wege, die nachtragen dürfen.** Stärke: der Wunsch steht im Beschreibungsschema des Weges (`BeschreibeKoerper`), im selben Lesevorgang wie die übrigen Felder, und Wege ohne Nachtragen weisen ihn als unbekanntes Feld ab, wo ihr Leser streng ist. Schwäche: jeder Leser nimmt das Feld einzeln auf (zwei Stellen heute), und die tolerant lesenden Wege müssen es ausdrücklich prüfen.
**B: Kopf `X-KanbanE-Zeitpunkt` an jedem schreibenden Weg.** Stärke: eine einzige Stelle in der Anmeldepflicht, passt zum Wer-Kopf. Schwäche: der Kopf wirkt auf jeden Weg „still“, auch auf solche ohne Nachtragen — genau der Fall „Absender glaubt, nachgetragen zu haben“; er steht nicht im Körperschema; Proxys und Protokolle behandeln Köpfe anders als Körper. Der Wer-Kopf ist Identität, ein Zeitpunkt ist Inhalt der Aktion.
**C: Eigener Weg (`POST /api/nachtragen/aufgaben …`) oder Sammelweg für Übernahmen.** Stärke: Trennung — kein normaler Weg bekommt eine zweite Bedeutung, Rechte und Beschreibung an einer Stelle. Schwäche: eine zweite Fassung der Anlege- und Bewege-Regeln (Platz, Nummer, Sperre, Zuständige) oder ein Umweg über die erste; mehr Oberfläche der API für einen Randfall.
**D: Nur der Betreiber über ein Werkzeug (Datenbank-Skript).** Stärke: nichts in der API. Schwäche: widerspricht dem Auftrag (Agenten übernehmen über die API) und umgeht Transaktion, Recht, Ereignis.

## Entscheidung

**Gewählt: A.** Der Wunsch ist Inhalt der Aktion, nicht Identität, und gehört in den Körper, in dem ihn die Beschreibung und die Tests des Weges sehen; die Tatsache „unbekanntes Feld wird abgewiesen“ besteht bei den strengen Lesern schon. Bewusst in Kauf genommen: **die Prüfregel braucht zwei Aufrufstellen** (Anlegen und Bewegen), und die tolerant lesenden Leser müssen das Feld ausdrücklich behandeln — beides trägt eine gemeinsame Regelklasse (Festlegung 1) und ein Allquantor-Test über alle schreibenden Wege (Durchsetzung).

### Festlegungen

1. **Eine Regelklasse, zwei Aufrufer.** Die Komponente `Nachtragen` (A00122, unter `Ereignisse`) liest `zeitpunkt`, entscheidet nach Uhr und Recht und liefert dem Interactor den fachlichen Zeitpunkt samt `Nachgetragen`; `AufgabeAnlegen` und `KarteBewegen` rufen sie, die Repositories schreiben. Der Endpunkt reicht den Wunsch nur durch (ADR-0014 Festlegung 6).
2. **Wege.** In `I0041` nehmen genau zwei Wege `zeitpunkt` an: `POST /api/aufgaben` (Anlegen: `aufgabe.angelegt` und Zugang tragen **denselben** fachlichen Zeitpunkt) und `POST /api/boards/{slug}/bewegen` (ein Spaltenwechsel). Weitere Wege (Kommentieren, Archivieren, Ändern, Teilaufgaben, Fortschritt, Rechte, Info, Duplizieren, Ausgliedern) lehnen das Feld ab: 400 `anfrage.ungueltig` wie jedes unbekannte Feld — auch bei `zeitpunkt: null` und bei Schreibvarianten des Namens (Festlegung 3, E4 und E5). Je zusätzlichen Weg kommt eine eigene Interaction mit Test; PO: Kommentieren als I0241 nach I0041, Archivieren und Feldänderungen nein (Fragen 1 bis 3). Auf `board.angelegt` und alle `recht.*`- und `benutzer.*`-Ereignisse gibt es kein Nachtragen (D00017).
3. **Format.** JSON-Text nach RFC 3339 **mit** Versatz oder `Z` (`2026-03-01T09:00:00+01:00`, `2026-03-01T08:00:00Z`), 0 bis 7 Nachkommastellen. Ohne Versatz, nur Datum, Leerraum am Rand, Schaltsekunde `:60`, Versatz über ±14 h, mehr als 7 Nachkommastellen, Zahl, Objekt, Liste, `true` und ein leerer Text sind `zeitpunkt.ungueltig` (400). Gelesen mit `DateTimeOffset.TryParseExact` und festen Formaten (Kultur ohne Einfluss), nie `Parse`. Gespeichert wird auf UTC normalisiert (Versatz 0); die Anzeige in der Zeitzone des Betrachters ist Sache der Leser. `zeitpunkt: null` gilt **an Anlegen und Bewegen** wie „fehlt“ (Muster `index: null` in `Bewegungsform`) — kein Nachtrag, kein Recht nötig. Streng gelesen, nach PO (5)–(8):
   - **E2 doppelter Schlüssel**: kommt `zeitpunkt` zweimal im Körper vor, ist es 400 `zeitpunkt.ungueltig`, nichts geschrieben. **Hinweis:** `Jsonkoerper.LiesObjekt` lässt doppelte Schlüssel zu; der neue Leser erkennt sie selbst (Aufzählung der Eigenschaften des Objekts, wie der Aenderungsanfrageleser). Keine Umstellung von `Jsonkoerper` in I0041 (Folgen für alle Wege).
   - **E3 Schreibweise des Wertes**: kleines `t` oder `z` und ein Leerzeichen statt `T` (`2026-03-01t08:00:00z`, `2026-03-01 08:00:00Z`) sind 400 `zeitpunkt.ungueltig`; es gelten allein die festen Formate mit `T` und `Z`/Versatz, keine weitere Lesart.
   - **E4 Schreibvarianten des Namens**: jeder Schlüssel, der ordinal ohne Groß/Klein gleich `zeitpunkt` ist, aber nicht genau `zeitpunkt` (etwa `Zeitpunkt`), ist 400 `zeitpunkt.ungueltig` — nie still „jetzt“. Das gilt an **allen** Wegen mit Körper; wo `zeitpunkt` abgewiesen wird, lautet der Code `anfrage.ungueltig`.
   - **E5 `null` an anderen Wegen**: an jedem anderen schreibenden Weg ist schon das Vorhandensein des Schlüssels `zeitpunkt` (auch mit `null`) 400 `anfrage.ungueltig`; nur Anlegen und Bewegen deuten `null` als „kein Nachtrag“.
4. **Recht.** Ist `zeitpunkt` gesetzt (nicht `null`), verlangt der Weg `Boardstufe.Administrator` auf dem Board der Aktion (`RechteRepository.Darf`: Board-Administrator oder Superadmin) — **unabhängig vom Wert**, auch für „jetzt“; 403 `zeitpunkt.recht-fehlt`. Ein Key erbt die Rechte seines Eigentümers (A00111); die Wer-Person nach ADR-0072 gibt dem Key **kein** Recht (Rechte lesen sie nie). Sitzung und Key sind gleich; die Oberfläche sendet das Feld nie (D00017: „in der Oberfläche gibt es das nicht“) — eine Sperre „nur Key“ brächte keine Sicherheit, die Herkunftsprüfung schützt die Sitzung wie jede Schreibung.
5. **Reihenfolge der Prüfungen** an einem Weg — **Bestandsreihenfolge Form vor Sicht** (ADR-0073 Szenario 5; PO (4)): (a) Form des Körpers inklusive Form von `zeitpunkt` → 400; ein ungültiger Wert ist für **jeden** 400 `zeitpunkt.ungueltig`, auch für `ab` bei unsichtbarem Board, denn der Formfehler hängt nur am Wert und verrät nichts über das Board; (b) Board unsichtbar → 404 wie heute, also auch `ab` mit **gültigem** Wert ohne Sicht → 404; (c) Bearbeitungsrecht → 403 wie heute; (d) **Nachtragsrecht → 403**; (e) Inhalt des Zeitpunkts: Zukunft, Untergrenze → 400; (f) Zustandsprüfungen (Aufgabe, Spalte; Verlaufsgrenze) → 404/409. So erfährt ein Nichtadministrator nichts über Uhr, Grenzen oder den Verlauf; ein Administrator bekommt für denselben Wunsch immer dieselbe Antwort.
6. **Zukunft und Toleranz.** `GeschriebenAm` ist `uhr.GetUtcNow()` des Interactors (ein Aufruf je Aktion). Ist `zeitpunkt > GeschriebenAm + 60 s`: 400 `zeitpunkt.zukunft`. Liegt er in `(GeschriebenAm, GeschriebenAm + 60 s]`, wird er auf `GeschriebenAm` gesetzt (Uhrenabweichung des Absenders; der `CHECK` bliebe sonst verletzt) und `Nachgetragen` bleibt 0. Bei `zeitpunkt < GeschriebenAm` ist `Nachgetragen = 1`. Jede Entscheidung ist am Ergebnis prüfbar (`Zeitpunkt`, `GeschriebenAm`, `Nachgetragen` stehen in der Zeile).
7. **Untergrenze.** Nicht vor `2000-01-01T00:00:00Z` (`zeitpunkt.zu-frueh`, 400). Nicht „vor der Erstellung des Boards“: Eine Übernahme legt das Board jetzt an und trägt Aufgaben mit alten Zeiten nach (`board.angelegt` wird nicht nachgetragen). Die Konstante steht an einer Stelle; Berichte rechnen ihre Zeitachse aus dem kleinsten vorhandenen Zeitpunkt, nicht aus `board.angelegt`.
8. **Monotonie je Aufgabe und Board.** Ein nachgetragener Zeitpunkt darf nicht vor dem Zeitpunkt des **letzten bisherigen Spaltenwechsels** dieser Aufgabe auf diesem Board liegen (der Zugang des Anlegens ist ein Spaltenwechsel); sonst 409 `zeitpunkt.vor-verlauf`. Gleichheit ist erlaubt (Verlauf ordnet nach `(Zeitpunkt, Nr)`). Gelesen in der Transaktion des Bewegens unter der Boardsperre (`SperreBoardAsync`), also ohne Wettlauf; Index `IX_Spaltenwechsel_Aufgabe (AufgabeId, Nr)` genügt. Begründung: `VonSpalteId` ist die **jetzige** Spalte; ein Wechsel, der in der Zeit vor einem anderen Wechsel derselben Aufgabe stünde, machte die Kette Von → Nach unwahr, und die Historie ist nicht änderbar. Ohne Zeitpunkt (jetzt) kann die Regel nie greifen, weil `jetzt` ≥ jeder früher geschriebene Zeitpunkt — das gilt auch nach einem Nachtrag.
9. **Nummern und Platz folgen der Schreibfolge.** Die Nummer einer nachgetragenen Aufgabe kommt aus dem Nummernkreis in der Reihenfolge des Schreibens, nicht des Zeitpunkts; Übernahmen, die kanbanD-Nummern erhalten wollen, nutzen die Herkunft (`kd:I0007`, I0108). Der Platz wird wie bei jedem Anlegen oben vergeben; ein nachgetragenes Bewegen verlegt die Karte **jetzt** (der Zustand ist der heutige) und schreibt den Zeitpunkt nur in die Historie.
10. **Zwei Zeitpunkte, drei Wahrheiten.** `Zeitpunkt` (fachlich) ist, was Berichte und Verlauf lesen. `GeschriebenAm` ist immer der Provider, nie ein Wert des Aufrufers. `Nachgetragen` setzt allein die Regelklasse. Die Audit-Spalten der Zustandstabellen (`Aufgabe.AngelegtAm`, `GeaendertAm`) bleiben **wahr** (Schreibzeit) und sind keine Berichtsquelle (ADR-0014 Festlegung 7); `Nr` bleibt Schreibfolge. Ein Körper mit `geschriebenAm`, `nachgetragen`, `benutzer`, `person` ist weiterhin nur ein unbekanntes Feld und ändert nichts (Test).
11. **Live.** Der Rahmen im Strom bleibt wie er ist: `zeit` ist die **Schreibzeit** (`GeschriebenAm`), `id` die `Nr`; kein neues Feld, keine Aussage über Nachträge (Weckruf ohne Inhalt). `GeschriebenesEreignis` bekommt `GeschriebenAm` neben `Zeitpunkt`; der Verteiler und `Strommeldung` nehmen die Schreibzeit. Die Sicht lädt nach (ADR-0007) und liest den fachlichen Zeitpunkt aus der Lesung. Ein Bericht-Cache hängt an `Nr` (ADR-0014 Festlegung 10): ein Nachtrag erzeugt eine größere `Nr` und entwertet ihn.
12. **Anzeige „nachgetragen“.** Die Leser (I0043 API, I0113 Verlauf der Karte, später Berichte) geben je Eintrag `zeitpunkt`, `geschriebenAm`, `nachgetragen` und Benutzer und Person aus; der Verlauf zeigt die Zeile mit dem Zusatz „nachgetragen von … am …“. I0041 selbst baut **keine** Oberfläche. Die Lesekriterien gehören den Knoten, die lesen (Vorschlag in der Übergabe).
13. **Beobachtbarkeit.** Ein erfolgreicher Nachtrag schreibt eine Protokollzeile `aufgabe.nachgetragen benutzerId boardId aufgabeId art` (der Zeitpunkt selbst steht nicht drin, er ist in der Historie); Abweisungen stehen mit ihrem Code in den bestehenden Abweisungszeilen (`aufgabe.abgewiesen grund=zeitpunkt.zukunft`).
14. **Körpergrenze.** Die Grenze der beiden Wege bleibt wie sie ist (`Jsonanfrage.LiesBegrenztAsync`, 413 `anfrage.zu-gross`); das Feld macht den Körper um höchstens 40 Zeichen größer, eine eigene Grenze brauchen die Wege nicht.

### Fehlercodes (neu)

| Status | Code | Wann |
|---|---|---|
| 400 | `zeitpunkt.ungueltig` | Typ, Muster, Versatz, Doppelschlüssel, Schreibweise (`t`, `z`, Leerzeichen), Schreibvariante des Namens |
| 400 | `zeitpunkt.zukunft` | über `GeschriebenAm + 60 s` |
| 400 | `zeitpunkt.zu-frueh` | vor `2000-01-01T00:00:00Z` |
| 403 | `zeitpunkt.recht-fehlt` | Feld gesetzt, kein Administrator |
| 409 | `zeitpunkt.vor-verlauf` | vor dem letzten Spaltenwechsel von Aufgabe und Board |

Sie entstehen am einen Erzeugungsort der Fehlerform (ADR-0073); der Bau folgt dessen Allquantor-Test.

## Konsequenzen

- Keine Migration für Anlegen und Bewegen. Kommentieren braucht eine (Spalten `GeschriebenAm`, `Nachgetragen` an `dbo.AufgabeKommentar`) und wäre eine eigene Interaction (Frage 1).
- Zwei Interactors bekommen einen Parameter und einen Aufruf; `Wechsel`, `Aufgabenanlage` und `GeschriebenesEreignis` bekommen `GeschriebenAm` und `Nachgetragen`; `EreignisRepository` schreibt statt `@Jetzt, @Jetzt, 0` Zeitpunkt, Schreibzeit und Kennzeichen (`FuegeAufgabenereignisAn`, `FuegeWechselAn` und deren Aufrufer für Anlegen und Bewegen).
- **Bauordnung gegen #32**: `karte/32` benennt `AngemeldeterBenutzer.PersonId` um und ändert dieselben Records und Schreibstellen; der Bau von I0041 folgt nach dem Merge von #32 und liest die Person aus `Handelnde`.
- Fehlt der Zeitpunkt im Körper, ändert sich nichts am Verhalten; das Verhalten „unbekanntes Feld wird still ignoriert“ endet für genau dieses Feld an Anlegen und Bewegen.

**Durchsetzung (Makro, X00007, X00004):**

- Integrationstest je Weg gegen SQL Server, mit gestellter Uhr: Administrator legt mit `2026-03-01T09:00:00+01:00` an → je eine Zeile `aufgabe.angelegt` und Zugang mit `Zeitpunkt = 2026-03-01T08:00:00Z`, `GeschriebenAm` = Uhr, `Nachgetragen = 1`, `BenutzerId`, `PersonId`; derselbe Aufruf ohne Feld → `Nachgetragen = 0`, beide Zeitpunkte gleich (Positivkontrolle, der Test muss rot werden können); Bewegen ebenso; scheitert die Aktion nach der Prüfung (Rollback), steht keine Zeile da.
- Tabelle der Entscheidungen als Einheitstest der Regelklasse: Uhr `T`, `zeitpunkt` ∈ {`T+61 s` → zukunft, `T+60 s` → auf `T` gesetzt, `Nachgetragen 0`, `T` → 0, `T−1 s` → 1, `1999-12-31T23:59:59Z` → zu früh, `2000-01-01T00:00:00Z` → angenommen}; Formtabelle (Versatz fehlt, Datum, `:60`, Versatz `+14:01`, 8 Nachkommastellen, Zahl, `""`, Liste, `2026-03-01t08:00:00z`, `2026-03-01 08:00:00Z`, doppelter Schlüssel, Name `Zeitpunkt`) je 400 `zeitpunkt.ungueltig`; je Fall ein Mutant im Leser (Zeile entfernt → Test rot).
- Rechte-Matrix: Eingeladen, Bearbeiter, Administrator, Superadmin, Key des Bearbeiters, Key des Administrators, Key des Administrators mit Wer-Person (ADR-0072): Bearbeiter und Eingeladene bekommen 403 `zeitpunkt.recht-fehlt` mit **gesetztem** `zeitpunkt` (auch „jetzt“), ohne Feld bleiben sie unverändert; `zeitpunkt: null` verlangt nichts.
- Monotonie: Bewegen nachgetragen auf `T0` nach Anlegen auf `T0` → angenommen; auf `T0 − 1 s` → 409, keine Zeile; zwei gleichzeitige Nachträge derselben Aufgabe unter der Boardsperre → Reihenfolge nach Sperre, nie beide gegen denselben Stand geprüft.
- Reihenfolge: `ab` mit ungültigem Wert und unsichtbarem Board → 400 `zeitpunkt.ungueltig`, mit gültigem Wert → 404, beide gleich für Sichtbare und Unsichtbare (Gleichheit der Antwort).
- Allquantor: jeder schreibende Weg außer Anlegen und Bewegen weist ein Körperfeld `zeitpunkt` — auch `null` und Schreibvarianten des Namens — mit 400 `anfrage.ungueltig` ab (Abtastung über die Wegeliste, Ausnahmeliste = die zwei Wege; Mutant: ein dritter Weg liest es still → rot).
- Körper mit `geschriebenAm`, `nachgetragen`, `benutzerId`, `personId` ändern nichts (Zeile trägt Server-Werte).
- Strom: Nachtrag erzeugt einen Rahmen mit `zeit = GeschriebenAm`, `id = Nr`, ohne `zeitpunkt` (Rahmenprüfung `Strommeldung`).
- Architekturtest R4 (ADR-0014): Einfügen in Historientabellen nur im Repository der Ereignisse; `GeschriebenAm` nur aus dem Provider im Interactor, nie aus einer Anfrage.

## Pre-Mortem

| Wir sind gescheitert, weil … | Früh-Indikator | Gegenmaßnahme im Entwurf |
|---|---|---|
| ein Nachtrag die Berichte einer vergangenen Woche still verändert | Zahlen einer Woche ändern sich ohne Hinweis | `Nachgetragen` ist Spalte und filterbar; die Berichte weisen „davon nachgetragen“ aus (Vorschlag für den ersten Berichtsslice, ADR-0014 Pre-Mortem); Cache an `Nr` |
| ein Nichtadministrator unbemerkt „jetzt“-Einträge bekommt, obwohl er einen Zeitpunkt schickte | Aufruf mit Feld und Antwort 201 beim Bearbeiter | Recht hängt am **Vorhandensein** des Feldes, 403 vor jeder Zeitprüfung; Test mit „jetzt“ |
| ein Übernahme-Agent bekommt wegen Reihenfolge 409 und weicht aus | Übernahmeläufe brechen mit `vor-verlauf` ab | Fehlercode benennt den Grund; die Übernahme schreibt je Aufgabe in zeitlicher Folge (Beschreibung des Weges sagt es); Gleichheit erlaubt |
| Zeitformate und Zeitzonen laufen auseinander (naiver Zeitpunkt wird als Ortszeit des Servers gelesen) | Zeilen um Stunden verschoben | Versatz ist Pflicht, feste Formate ohne Kultur, UTC-Normalisierung, Formtabelle als Test |
| Nachträge und eine gleichzeitige Bewegung verwirren die Kette Von → Nach | Wechselkette mit Lücke | Monotonie unter der Boardsperre geprüft, Test mit zwei Verbindungen |
| ein späterer Weg liest `zeitpunkt` ohne die Regelklasse | ein Weg schreibt `Nachgetragen = 0` mit altem Zeitpunkt | Allquantor-Test; Architekturtest: Zeitpunkt der Historie nur aus der Regelklasse oder dem Provider |

## Offene Fragen

An den product-owner — alle drei beantwortet, gleich der Empfehlung (keine war richtungsweisend, jede Folge ist als eigene Interaction nachrüstbar):

1. **Kommentieren nachtragbar machen** (D00017 und ADR-0014 nennen es; Kommentare der Übernahme tragen alte Zeiten)? **Beantwortet: ja** (PO, `AI-Team/po-entscheidungen.md`, Zeile #41 I0041 (1)), als eigene Folge-Interaction I0241 nach I0041, nicht Teil von #41; Empfehlung war: **ja, als eigene Folge-Interaction nach I0041** (Migration `AufgabeKommentar` + `GeschriebenAm`, `Nachgetragen`; Anzeigereihenfolge bleibt die Eingangsreihenfolge, die Zeit ist nur Anzeige). Nicht in I0041, weil das Kriterium der Karte nur Anlegen und Bewegen nennt. Die Migration (`GeschriebenAm`, `Nachgetragen` an `AufgabeKommentar`) kommt mit I0241, nicht mit I0041.
2. **Board archivieren nachtragbar?** **Beantwortet: nein** (PO, Zeile #41 I0041 (2); weicht von D00017 ab, dort wird angeglichen). Empfehlung war: **nein.** `board.archiviert` hält einen Zustand fest, der jetzt gilt (ADR-0069); ein Ereignis in der Vergangenheit widerspräche dem Zustand und zählte in der Aktivität falsch.
3. **Weitere Aufgabenänderungen (Titel, Beschreibung, Teilaufgaben, Zuständige) nachtragbar?** **Beantwortet: nein** (PO, Zeile #41 I0041 (3); die Übernahme legt die Aufgabe im Endzustand an). Empfehlung war: **nein**; das Anlegen trägt Titel und Zuständige schon, mehr braucht die Übernahme von Zugang und Bewegungen nicht. Später je Weg nachrüstbar.

## Quellen / Bezüge

- Vision Leitplanken 4, 7, 12; D00017 Nachtragen; WBS I0041, I0043, I0113, I0105 (Nachtragen ausdrücklich nicht Teil), B0192, B0570, B0572
- Code (Dateien oben genannt); ADR-0014, ADR-0007, ADR-0048, ADR-0049, ADR-0064, ADR-0069, ADR-0072 (`karte/32`), ADR-0073 (`karte/34`)
- Modell: [A00122 Nachtragen](../Architektur/A00122-nachtragen.md), [A00026 Ereignisse](../Architektur/A00026-ereignisse.md)
