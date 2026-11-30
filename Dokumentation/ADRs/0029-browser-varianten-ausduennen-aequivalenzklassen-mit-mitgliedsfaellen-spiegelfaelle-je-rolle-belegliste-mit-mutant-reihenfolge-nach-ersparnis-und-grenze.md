# ADR-0029: Browser-Varianten ausdünnen — Äquivalenzklassen mit Mitgliedsfällen, Spiegelfälle je Rolle, Belegliste mit Mutant, Reihenfolge nach Ersparnis und eine Grenze, ab der nichts gestrichen wird

**Status**: Vorgeschlagen
**Datum**: 2026-11-30
**Entscheider**: Claude (autonom, architekt, Auftrag Betreiber) — die Lockerung der Projektregel „Formular in einem flüchtigen Behälter“ (Entscheidung 1, Punkt 4) muss der Betreiber freigeben
**Kontext-Anforderung**: — (Karte #172; Betreiber 2026-11-30 zur Frage, warum die Akzeptanztests so lange dauern: „1, 2 und 3“, darunter „Browser-Varianten ausdünnen, die tiefere Tests schon decken“; ergänzt ADR-0026 Entscheidung 4 und ADR-0027)
**Erprobt durch**: nur lesend und zählend (Probe ≤ 15 Minuten, keine Testläufe): Quelltext der drei Klassen, ihrer Treiber und der Oberflächen-Skripte, TRX des Gate-Laufs von #11 (`gemeinsam/scratchpad/entw1-11/coverage`, 707 Akzeptanztests), Zählung unter `gemeinsam/scratchpad/arch-172/zaehlung.md` der Factory-Ablage. Nicht erprobt: jede Mutante (die Äquivalenz der Klassen ist aus dem Quelltext gelesen, nicht gemessen), die Laufzeit nach dem Umbau (Schätzung aus dem Mittel je Fall), die Wirkung auf die Wanduhr bei Parallelität.

## Kontext

Belege:

- **Die drei teuersten Klassen sind drei Kreuzprodukte.** Laut `Werkzeuge/Testauswahl/laufzeiten.json` (Stand #170): `EigenesPasswortImBehaelterBrowserTests` 957,6 s (120 Fälle), `BoardWechselnImBrowserTests` 757,8 s (85), `AufgabeAnlegenImBrowserTests` 596,5 s (70) — zusammen 2 312 s, 44 % der Akzeptanzzeit. Im TRX von #11 (Summe 5 047 s): 934 s, 732 s, 595 s. Davon sind **248 Fälle Kreuzprodukte** aus `Enum.GetValues` — Passwort 120 (2 Rollen × 2 Behälter × 5 Wege × 6 Ausgänge), Boardwechsel 72 (6 Ausgänge × 6 Wege × 2 Rollen), Aufgabe 56 (7 Ausgänge × 4 Versuche × 2 Rollen) — und 27 Einzeltests mit je eigenem Beleg. Die Kreuzprodukte kosten 2 020 s (40 % der Akzeptanz).
- **Die Kosten hängen am Fall, nicht am Inhalt.** Mittel je Kreuzprodukt-Fall 7,8 s (Passwort), 8,5 s (Boardwechsel), 8,4 s (Aufgabe); Spanne in der Passwort-Klasse 5,0–9,2 s bei völlig verschiedenem Inhalt (TRX #11). Jeder Fall legt Datenbank, Temp-Ordner, Programmprozess und Chromium neu an (ADR-0027, Kontext). Die Fallzahl ist der Hebel; #171 senkt den Preis je Fall, nicht die Zahl.
- **Die Kreuzprodukte sind kaum Duplikate der tieferen Ebenen.** Alle Antworten außer „geändert“ und „bisheriges falsch“ sind im Browser gefälscht (`route.FulfillAsync/AbortAsync` in `Anmeldeseite.Passwort.cs`, `BoardwechselImBrowser.cs`, `Aufgabendialog.cs`); die Prüfkörper prüfen Fokus, Ansage, Verdeckung, Eingaben und Menü-Fokusziele (`seite.FokusLagImKopf`, `PruefeAusgangNichtVerdecktAsync`, `PruefeKontomenueFokuszieleAsync`). Die Fachlogik darunter ist unten geprüft: Passwort `EigenesPasswortApiTests` (Bisheriges falsch, Regel, Sitzungen, Grenzen), Integration `PasswortaenderungTests` (35,5 s), Unit `PasswortregelTests`; Aufgabe `AufgabeAnlegenTests` (API, u. a. `titel.ungueltig`, `zustaendige.unbekannt/ungueltig`), Unit `AufgabeneingabepruefungTests` (36 Fälle, 0 s); Boardwechsel `BoardWechselnApiTests`, Integration `BoardsucheTests`. **Das Einsparpotenzial liegt deshalb nicht zwischen den Ebenen, sondern in den Wiederholungen innerhalb des Browsers:** Achsenwerte, die denselben Zweig der Oberfläche und denselben sichtbaren Zustand erzeugen, und eine Rollenachse, die im Browser-Code nicht vorkommt. Das stützt den Befund der Karte nur zum Teil (eine einzige echte Doppelprüfung: der Schritt `PruefeGueltigesPasswortAsync` am Ende jedes Passwortfalls, zwei Anmeldungen, die `EigenesPasswortApiTests` und `EigenesPasswortBrowserTests` schon prüfen).
- **Gleiche Zweige in der Oberfläche** (gelesen): `passwort-aendern.js` `zeigeAusgang`: 204, 401, 400 mit bekanntem Code (`zeigeFeldfehler`, Feld nach Code), sonst ein Zweig „nicht geklappt“; `seite.frage` liefert für Netzabbruch `{status: 0}` und für 503 `{status: 503}` — beide enden im selben Zweig, derselbe Prüfkörper (`_ =>`). `board-wechsel.js`: `status !== 200` → `zeigeSuchfehler`, Serverfehler und Netzabbruch gleich. `aufgabe-neu.js`: `zustaendige.unbekannt` und `zustaendige.ungueltig` rufen dieselbe Funktion `zeigeFeldfehler(zustaendigeDomElement, …)` mit anderem Text; `status === 0` ist Netzabbruch **und** Frist (die Frist bricht die Anfrage per `AbortController`, `seite.js` `frage`).
- **Die Rolle ist im Browser-Code ohne Zweig.** `grep -in "superadmin\|rolle" wwwroot/*.js` trifft nur `einrichtung.js` (Einrichtungsseite, kein Kreuzprodukt). Im Passwortfall legt `GegebenMiMitPasswortAsync` keine Boards an: Mi und Superadmin sehen dasselbe Kontomenü und denselben leeren Umschalter, der Unterschied ist Anmeldename und Passwort. Im Boardwechsel unterscheiden sich beide nur im Zustand beim Öffnen (Liste der zuletzt benutzten gegen Hinweis „Noch kein Board benutzt“); die Antworten der Suche sind für beide gefälscht. Im Aufgabendialog unterscheidet sich der Wert der Vorbelegung (`mi`, `sa`).
- **Die Projektregel verlangt das Vollprodukt.** `AI-Team/entwickler.md`: „Formular in einem flüchtigen Behälter … die Browser-Probe ist ein Kreuzprodukt, keine Stichprobe — jede Ausgangsart × jeden Weg … × jede sichtbare Rolle“ (factory-optimizer #49). Das Kriterium in `R00013` (Zeile „Für jeden Ausgang … jeden Schließweg … und für `mi` wie den Superadmin gilt …“) ist ein Allquantor; das gemeinsame Gelernte verlangt dafür eine **Abtastung der ganzen Menge**, nicht Beispiele. Eine Liste der Hot-Path-Abläufe fehlt in `AI-Team/factory.md` (Suche „Hot“, „heißeste“ ohne Treffer); `R00008` markiert nur das erste Kriterium als „Browser-E2E: Hot Path“.
- **Aufteilung der Zeit auf die Wanduhr.** Bei klassenweiser Parallelität (ADR-0027) setzt die größte Klasse die untere Schranke; die größte Klasse ist heute die Passwort-Klasse mit 957 s, die untere Schranke Σ ÷ 3 liegt bei 28,0 Minuten.

Qualitätsszenarien:

1. **Gate-Zeit** — Die Summe der drei Klassen sinkt von 2 260 s auf höchstens 1 300 s (Messung wie ADR-0026 mit `lernen`); die Σ ÷ 3 der Akzeptanz sinkt von 28,0 auf höchstens 23 Minuten.
2. **Keine Probe geht verloren** — Für jedes Akzeptanzkriterium der Anforderungen R00008, R00009, R00013, das heute von einer der drei Klassen geprobt wird, nennt die Belegliste den Test vorher und nachher; jede entfernte Variante hat einen Mutanten, der nachher rot wird (im Vertreter oder auf der tieferen Ebene).
3. **Neue Achsenwerte sind rot, bis sie eingeordnet sind** — Ein neuer Wert in `Passwortausgang`, `Suchausgang`, `Aufgabenausgang`, `Behaelterweg`, `Suchschliessweg`, `Schliessversuch` oder `Behaelter` bricht die Erzeugung der Fälle, bis seine Klasse benannt ist (der Zweck der Projektregel bleibt: „ein neuer Schließweg ist rot, bis er gedeckt ist“).
4. **Auseinanderlaufen fällt auf** — Weicht die Oberfläche später für ein Mitglied einer Klasse vom Vertreter ab, wird der Mitgliedsfall rot (derselbe Prüfkörper), bevor jemand die Klasse für gleichwertig hält.
5. **Wiederholbar und lesbar** — Gleiche Enums ergeben dieselben Fälle in derselben Reihenfolge; die Fallnamen zeigen Klasse, Mitglied, Rolle und Art (Vertreter, Mitglied, Spiegel).

## Optionen

### Entscheidung 1: Wann ist eine Browser-Variante entbehrlich?

Ein Fall ist ein Tupel der Achsen eines Kreuzprodukts (Rolle, Behälter, Weg, Ausgang).

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| **A** **Vier Fragen je Fallgruppe**: (1) Gibt es einen Fall mit gleicher Verzweigung im Oberflächen-Code und gleichem sichtbaren Ergebnis (Ziel-Element, Fokusziel, Ansage, ARIA-Zustand)? Dann bilden beide eine **Äquivalenzklasse**, einer ist der **Vertreter**, die übrigen **Mitglieder**. (2) Ist das fachliche Verhalten, das den Unterschied zwischen den Mitgliedern ausmacht (Fehlernummer, Meldetext, Wirkung am Server), unten geprüft — benannter Test in der Belegliste? (3) Lässt ein Mutant, der die Variante allein rot machte, nachher im Vertreter oder auf der tieferen Ebene mindestens einen Test rot werden? (4) Trifft keine Gegenregel (Entscheidung 4, G1–G5) zu? Antwort ja, ja, ja, ja → entbehrlich | Sie ist prüfbar und benutzt die Aufzählungen, die es schon gibt; sie trennt Beleg von Kosten; jede Antwort steht in der Belegliste | Die Gleichheit der Zweige ist aus dem Quelltext gelesen, nicht bewiesen; ein späterer Umbau kann sie brechen | Mutant im Zweig (z. B. `passwort-aendern.js`, Standardzweig entfernt) → Vertreter **und** Mitgliedsfall rot; Mitglied läuft denselben Prüfkörper wie der Vertreter (Szenario 4) |
| B Nach Kosten: die teuersten Fälle (über 9 s) oder jede dritte Zeile streichen | Trivial, sofort wirksam | Kosten sagen nichts über den Beleg: die Spanne 5,0–9,2 s liegt in der Fixzeit je Fall; man streicht zufällig, auch einzigartige Belege (Mutante überlebt) | Mutant „Fokus aus dem offenen Menü holen“ (nur im Weg `KlickDaneben`) — fiele je nach Los aus der Liste |
| C Nur Duplikate zur tieferen Ebene streichen (Server-Wirkung im Browserfall, die API schon prüft) | Klarster Beleg („unten schon da“) | Im Kreuzprodukt gibt es fast keine Duplikate: die Antworten sind gefälscht, geprüft wird Oberfläche; sparen ließe sich nur `PruefeGueltigesPasswortAsync` (zwei Anmeldungen je Passwortfall, ungemessen) — das Hauptvolumen bleibt | Zählung: 0 von 248 Kreuzprodukt-Fällen haben einen vollständigen Zwilling unten |
| D Projektregel unverändert: Vollprodukt aus Rolle × Behälter × Weg × Ausgang | Null Risiko, die Regel stammt vom Betreiber (#49) | Keine Ersparnis; die Regel zählt Werte, die dieselbe Oberfläche erzeugen, mehrfach (20 der 120 Passwortfälle sind dieselbe Probe nur mit anderem Fehlerauslöser, 60 nur mit anderer Rolle) | Mutantenlauf zeigt keinen Mehrwert der gestrichenen Zellen — nicht erprobt |

**Gewählt: A**, mit vier **Festlegungen**, die die Fragen erst anwendbar machen:

1. **Achsen.** Je Kreuzprodukt gibt es die Achsen Behälter (falls vorhanden), Weg (Schließweg/-versuch), Ausgang und Rolle. Weg und Behälter sind **nie** Gegenstand der Ausdünnung (G4). Der Ausgang wird in **Ausgangsklassen** gruppiert, die Rolle wird **gespiegelt**.
2. **Fallarten.** *Vertreterfälle*: das Kreuzprodukt über Behälter × Weg × Ausgangsklassen für die erste Rolle (Mi), Vertreter = erster Wert der Klasse in der Reihenfolge der Aufzählung. *Mitgliedsfälle*: je übrigem Mitglied einer Klasse ein Fall, Weg und Behälter reihum über die Mitglieder gewählt, mit **demselben Prüfkörper** wie der Vertreter. *Spiegelfälle*: je weiterer Rolle so viele Fälle wie die größere der Zahlen (Wege, Ausgangsklassen), Behälter, Weg und Ausgangsklasse reihum gewählt, sodass jedes Paar (Rolle × Weg), (Rolle × Ausgangsklasse) und (Rolle × Behälter) mindestens einmal vorkommt. Das ist die Abtastung des Allquantors über alle Werte jeder Achse, kein Beispiel.
3. **Die Klasse steht an einer Stelle**: eine Abbildungsfunktion je Achse (`Ausgangsklasse(ausgang)`, `switch` mit `default: throw`), im Treiber neben der Aufzählung; sie ist die einzige Quelle der Gruppierung (Szenario 3).
4. **Wortlaut der Projektregel** (zur Freigabe durch den Betreiber, geschrieben vom Director, nicht von mir): „… die Browser-Probe ist ein Kreuzprodukt über die **Äquivalenzklassen** der Oberfläche: jeder Weg × jeder Behälter × jede Ausgangsklasse; jedes weitere Mitglied einer Klasse und jede weitere sichtbare Rolle hat mindestens einen Fall (Mitglieds- und Spiegelfall). Eine Klasse ist eine Menge von Werten, die im Oberflächen-Code dieselbe Verzweigung und denselben sichtbaren Zustand erzeugen; die Belegliste (ADR-0029) nennt je Klasse den Beleg. Eine Rolle ist nur dann Achse des vollen Produkts, wenn sie den Oberflächenzustand beim Probieren verändert.“

### Entscheidung 2: Was geschieht mit einer entbehrlichen Variante?

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| **A** **Zusammenlegen**: Äquivalenzklassen mit Vertreter, Mitgliedsfall und Spiegelfall (Entscheidung 1); die Fälle werden weiter aus den Aufzählungen **erzeugt** (`[TestCaseSource]`) | Behält die Erzeugung aus den Enums, die die Projektregel verlangt; jeder Achsenwert hat ≥ 1 Fall; der Mitgliedsfall zeigt Auseinanderlaufen; keine Probe fehlt, nur die Wiederholung | Die Gleichheit der Klasse ist eine Annahme; Mutantenprobe vor dem Streichen nötig | Mutant: Klasse bricht (Serverfehler bekommt eigenen Text) → Mitgliedsfall rot |
| B **Nach unten verschieben**: die Serverwirkung eines Browserfalls als Test auf API/Integration | Schneller, genauer, näher an der Ursache | Fast nichts verschiebbar (Kontext): Fokus, Ansage, Verdeckung sind Browser-eigen; nur die Doppelprüfung `PruefeGueltigesPasswortAsync` | Mutant: `passwort.bisheriges-falsch` → 401 statt 400 ⇒ `EigenesPasswortApiTests` rot (schon heute) |
| C **Streichen** ohne Ersatz | Größte Ersparnis | Ohne Vertreter ein Probenverlust; nur zulässig, wo die Belegliste einen gleichwertigen Test benennt | Mutante überlebt → Streichung zurücknehmen |
| D **Auf Nachtlauf/#174 verschieben**: das Vollprodukt als eigene Klasse `[Category("Vollprodukt")]`, die nur der volle Lauf fährt | Verliert nichts, entspricht ADR-0026 (voller Lauf am Ende) | Die Regel der Projektleitung wird erst am Ende geprüft; ein zweiter Satz Fälle ist zu pflegen und fault, weil niemand ihn fährt; die Wiederholungen bleiben bezahlt | Messung: der volle Lauf wird selten gefahren (#174 „am Ende der Gesamtentwicklung“), Vollprodukt-Klasse veraltet |
| E Nichts ändern, auf #170/#171 warten | Kein Risiko | #170 verteilt auf Worker, #171 senkt den Preis je Fall; die Fallzahl bleibt (248) | Σ ÷ 3 bleibt 28 Minuten |

**Gewählt: A**; B nur dort, wo die Belegliste einen benannten tieferen Test und einen dort roten Mutanten nennt (heute: der Schritt `PruefeGueltigesPasswortAsync` für Ausgänge ohne Serverwirkung — Kandidat, ungemessen); C nur für Fälle ohne Wirkung auf irgendeine Achse (erwartet: keine); D **verworfen**, bleibt aber die Rückfalloption, falls der Betreiber die Lockerung der Projektregel ablehnt (dann bleibt das Vollprodukt in einer Klasse für #174, das Gate fährt die Vertreter).

### Entscheidung 3: Wie wird „kein Akzeptanzkriterium verliert seine Probe“ nachgewiesen?

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| **A** **Belegliste** (A00078) je Klasse und Änderung: Zeilen Kriterium (Anforderung + Zeile) → Test vorher (voller Name, Ebene) → Test nachher (Name, Ebene) → Mutant (Datei, Änderung) → Ergebnis des Mutanten nachher (Test, rot) → Zeit vorher/nachher; Mutanten laufen auf **committetem** Stand in einer eigenen Kopie | Belegt Kriterium für Kriterium; zeigt, was unten steht; macht die Annahme der Klasse prüfbar; im Review lesbar | Handarbeit, kann veralten | Mutant überlebt → Zeile rot, Streichung zurückgenommen |
| B Abdeckungsvergleich der Zeilen vorher/nachher | Maschinell | Blind für die Oberfläche: Coverlet erfasst weder JavaScript noch den Programm-Kindprozess (ADR-0026, Kontext) | Probe: `passwort-aendern.js` hat keine Abdeckungszeile |
| C Fallzählung und Namensvergleich | Billig | Zählt Fälle, nicht Belege; die Namen sind aus den Enums erzeugt | Mutant im Zweig der Klasse → Zählung bleibt gleich |
| D Reviewurteil „sieht doppelt aus“ | Kein Aufwand | Meinung statt Beleg; Wiederholungsschleife im Review | — |

**Gewählt: A**, ergänzt um die Fallzählung aus C als Beiprodukt (Spalte „Fälle vorher/nachher“). Die Belegliste ist ein Dokument unter `Dokumentation/Tests/Belegliste-<Karte>.md`, das der testability-consultant erstellt und der entwickler mit dem Umbau committet; der code-reviewer prüft sie als Review-Punkt. Die Spalte „Mutant“ nennt mindestens: (a) den Zweig der Oberfläche der Klasse (löschen/umkehren), (b) bei jeder Rollenspiegelung eine Rollenabhängigkeit (Mutant: ein Zweig, der `superadmin` im Namen erkennt und den Fokus anders setzt), (c) die tieferen Mutanten (Server-Code, z. B. 400 → 401). Der Vorher-Stand ist der Commit vor dem Umbau (`git archive`), Mutanten laufen in einer Kopie in der Ablage.

### Entscheidung 4: Mit welcher Klasse beginnt es, und wo hört das Streichen auf?

**Reihenfolge** (Zahlen: Zählung unter `gemeinsam/scratchpad/arch-172/zaehlung.md`; Zeit = Mittel je Fall aus dem TRX von #11 × entfallene Fälle, Schätzung):

| Klasse | Fälle heute | davon Kreuzprodukt | Raster nachher | Fälle nachher | Ersparnis (Fälle, s) | Sicherheit der Äquivalenz |
|---|---|---|---|---|---|---|
| `EigenesPasswortImBehaelterBrowserTests` | 120 | 120 | 2 Behälter × 5 Wege × 5 Klassen = 50; Mitglied (Serverfehler) 1; Spiegel (Superadmin) 5 | 56 | −64, ≈ −498 s | hoch: Netzabbruch/503 im selben Zweig, derselbe Prüfkörper; Rolle: kein Boardbestand, keine Rollenzweige |
| `BoardWechselnImBrowserTests` | 85 | 72 | 5 Klassen × 6 Wege = 30; Mitglied (Netzabbruch) 1; Spiegel 6 | 50 | −35, ≈ −299 s | mittel: Rolle ändert den Zustand beim Öffnen (Hinweis statt Liste), danach gefälschte Antwort für beide |
| `AufgabeAnlegenImBrowserTests` | 70 | 56 | 5 Klassen × 4 Versuche = 20; Mitglieder (Zuständige ungültig, Frist) 2; Spiegel 5 | 41 | −29, ≈ −244 s | mittel: Frist ist ein eigener Auslöser mit eigener Zeitlinie (`Clock`), daher als Mitgliedsfall behalten |

Summe: 275 → 147 Fälle, Klassenzeit 2 260 s → ≈ 1 219 s (−1 041 s, −17,3 Minuten serielle Summe); Σ ÷ 3 der Akzeptanz 28,0 → ≈ 22,3 Minuten; die größte Klasse sinkt von 934 s auf ≈ 436 s, sodass danach nicht mehr eine Klasse die untere Schranke der Wanduhr setzt (die größten Klassen danach: Passwort ≈ 436 s, Boardwechsel ≈ 433 s, `BoardAnlegenImBrowserTests` 384 s; Σ ÷ 3 ≈ 1 335 s).

| Variante der Reihenfolge | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| **A** Nach Ersparnis, Passwort → Boardwechsel → Aufgabe, je Klasse ein eigener Commit mit Belegliste und Mutanten | Größte sichere Ersparnis zuerst (die Passwort-Klasse hat die belegbarste Äquivalenz und die größte Fallzahl); themenreine Commits; Rückbau je Klasse | Die Aufgaben-Klasse hat die kleinste Ersparnis und mit der Frist einen Sonderfall, sie kommt zuletzt | Mutantenliste je Klasse; eine fehlgeschlagene Klasse hält die anderen nicht auf |
| B Nach Risiko, wenigste Annahmen zuerst | Weniger Überraschungen | Beginnt mit der kleinsten Ersparnis (Aufgabe) | — |
| C Alle drei in einem Commit | Eine Belegliste | Ein Rückbau verliert alles; Review zu groß | Mutant in einer Klasse blockiert alle |
| D Nur die Passwort-Klasse, den Rest später | Kleinste Karte | Lässt 543 s auf dem Tisch; der Betreiber nannte alle drei | — |

**Gewählt: A.** Folgeklassen mit demselben Muster (Hochrechnung, nicht gelesen): `BoardAnlegenImBrowserTests` (50 Fälle, 384 s; 4 Wege × 5 Ausgänge × 2 Rollen — Netzabbruch und Frist wie im Aufgabendialog zu prüfen) und die Kreuzprodukte in `KarteZiehenTests` (nicht im TRX von #11). Sie sind **nicht** Teil dieser Karte; erst die Messung nach der ersten Welle entscheidet.

**Grenze — nichts wird gestrichen, wenn eine der Regeln zutrifft:**

- **G1** Der Wert hat im Oberflächen-Code **einen eigenen Zweig** oder erzeugt **einen anderen sichtbaren Zustand** (Ziel-Element, Fokusziel, Ansage, ARIA): er ist eine eigene Klasse, und jede Klasse hat Vertreter im vollen Produkt mit Behälter und Weg.
- **G2** Der Mutant der Variante überlebt nach dem Streichen: die Variante bleibt (sie war der einzige Beleg).
- **G3** Hot Path und Browser-Eigenes behalten ihre Probe: die Kriterien, die in der Anforderung „Browser-E2E“ tragen (R00008 Kriterium 1, „Fehlerpfade in der Oberfläche“; R00009 Kriterien der Zeilen 112–113, 129; R00013 Zeile 123 und 124), und jeder Test **außerhalb** der Kreuzprodukte (27 Einzeltests: 13 im Boardwechsel, 14 in der Aufgabenklasse). Die Einzeltests werden nicht angefasst.
- **G4** Weg und Behälter werden nie verengt — der Zweck der Projektregel (ein neuer Schließweg ist rot).
- **G5** Eine **Rolle** wird nur gespiegelt, solange die Oberfläche nach Rolle nichts anderes zeigt, als die Daten ohnehin vorgeben. Sobald ein Zweig des Browser-Codes (`wwwroot/*.js`) oder ein Treiber die Rolle auswertet, wird die Rolle wieder Achse des vollen Produkts für diese Klasse; die Belegliste enthält dafür die Mutantenzeile (b) und die Spiegelfälle sind das Frühwarnzeichen.

Zusätzlich gilt für **Klassen anderer Behälter** (Entscheidung 1, Punkt 1): ein neuer Behälter ist neue Achse und bekommt das volle Produkt.

## Entscheidung

**Gewählt: 1 A (mit den vier Festlegungen), 2 A (B und C nur mit Beleg, D verworfen), 3 A, 4 A (Reihenfolge Passwort → Boardwechsel → Aufgabe) mit den Grenzen G1–G5.**

Zusammengefasst: Die Browser-Probe bleibt ein Kreuzprodukt, aber über **Äquivalenzklassen**. Die Fälle werden weiter aus den Aufzählungen erzeugt; der Erzeuger kennt drei Fallarten (Vertreter, Mitglied, Spiegel) und bricht ab, wenn ein Wert keiner Klasse zugeordnet ist. Entbehrlich ist, was in einer Klasse mit einem Vertreter steht, dessen fachlicher Unterschied unten geprüft ist und dessen Mutant nachher rot wird; der Nachweis steht in einer Belegliste je Karte. Der Gewinn der ersten Welle ist ≈ 17 Minuten serielle Klassenzeit, rund 5,7 Minuten untere Schranke der Wanduhr bei drei Workern.

Bewusst in Kauf genommen:

- **Die Äquivalenz ist aus dem Quelltext gelesen, nicht gemessen.** Die Mutantenproben der Belegliste sind der Beleg und stehen noch aus — deshalb ist die ADR `Vorgeschlagen`. Fällt ein Mutant durch, bleibt die Achse oder der Wert im vollen Produkt (G2).
- **Fehler, die nur in einer gestrichenen Zelle auftreten (Kombination Rolle × Weg × Klasse), bleiben ungesehen.** Die Spiegelfälle decken jedes Paar, nicht jedes Tripel; das Risiko ist gering, weil der Browser-Code die Rolle nicht auswertet (G5), aber nicht null. Ein Fund aus dem vollen Lauf (#174) oder dem Review lässt die Zelle als Fall zurückkommen.
- **Die Projektregel des Betreibers wird gelockert.** Ohne Freigabe bleibt das Vollprodukt (Option D der Entscheidung 2 als Rückfall); die Zeit sinkt dann nur über #170/#171.
- **Mitgliedsfälle sind Wiederholungen.** Sie kosten ≈ 8 s je Fall und sind das Frühwarnsystem gegen Auseinanderlaufen; sie fallen erst weg, wenn eine Klasse nur noch ein Mitglied hat.

## Konsequenzen

- Neue Bausteine: [A00077 Variantenraster](../Architektur/A00077-variantenraster.md) (Erzeuger der Fälle in `KanbanE.AcceptanceTests`), [A00078 Belegliste](../Architektur/A00078-belegliste.md) (Nachweis je Karte); Aspekt [X00011 Browser-Varianten und Beleglage](../Architektur/Aspekte/X00011-browser-varianten-und-beleglage.md) (Makro). A00007 und A00010 verweisen auf die ADR.
- **Durchsetzung** (sonst ein Wunsch): (1) Der Erzeuger `Variantenraster` wirft bei einem Aufzählungswert ohne Klasse — Mutant (m1): Wert in `Passwortausgang` ergänzen → die Erzeugung der Fälle bricht; (2) ein kleiner Test der Erzeugung ohne Browser (läuft im Akzeptanzprojekt in unter 1 s): jeder Aufzählungswert jeder Achse kommt in ≥ 1 Fall vor, jedes Tripel Behälter × Weg × Klasse genau einmal, jedes Paar Rolle × Weg, Rolle × Klasse, Rolle × Behälter ≥ 1 mal; Mutanten (m2) Spiegel ohne Behälterwechsel → rot, (m3) Mitglied fehlt → rot; (3) Review-Punkt für den code-reviewer: die Belegliste liegt im Commit, jede Zeile „nachher“ nennt einen Test, der im TRX des Gate-Laufs vorkommt (Positivkontrolle: ein erfundener Name fehlt); (4) Mutanten der Oberfläche (m4 `passwort-aendern.js` Standardzweig entfernt, m5 `board-wechsel.js` `zeigeSuchfehler` leer, m6 `aufgabe-neu.js` `status === 0` entfernt, m7 `setzeAusgangsfokus` holt den Fokus immer, m8 `aufgabe-neu.js` Fokus nach Fehlschlag fehlt): jeder macht Vertreter **und** Mitgliedsfall rot, m7 mindestens die Fälle der Wege, die den Fokus im Kopf lassen; tiefere Mutanten (m9 `passwort.bisheriges-falsch` → 401, m10 `titel.ungueltig` → 500): `EigenesPasswortApiTests` bzw. `AufgabeAnlegenTests` rot, ohne Browser.
- **Laufzeit vorher/nachher** (Abnahme der Karte): vorher aus `laufzeiten.json` und dem TRX von #11 (Tabelle oben); nachher durch `lernen` nach einem Lauf der drei Klassen im Tagbetrieb (gleiche Worker, gleicher Rechner) — nur die drei Klassen, kein voller Lauf nötig.
- **Wechselwirkung mit ADR-0026**: Klassennamen bleiben, `zuordnung.toml` ändert sich nicht (`direkt = ["BoardWechseln*"]`, Leitklassen nennen keine der drei Klassen außer indirekt `BoardWechselnApiTests`); `pruefen` bleibt grün; Schätzungen im Gate sinken mit `lernen`. Der Fall „Karten, die eine der drei Klassen ändern“ (Rang 0, Muss-Menge, ADR-0026) wird billiger: die Klassen sind in der Muss-Menge nie gekappt, ihre Schätzung sinkt um bis zu 1 041 s.
- **Wechselwirkung mit ADR-0027 und -0028**: #170 verteilt die Klassen, danach setzt nicht mehr die Passwort-Klasse die untere Schranke; #171 senkt den Preis je Fall (≈ 3 s Löschen mit gepoolter Verbindung), die Ersparnis addiert sich. Beide ändern die Zählung nicht.
- **Auftrag an den Director** (die Dateien gehören nicht mir): (a) Betreiber fragen, ob die Projektregel „Formular in einem flüchtigen Behälter“ in `AI-Team/entwickler.md` wie in Entscheidung 1, Punkt 4, gefasst wird; (b) in `AI-Team/factory.md`, Abschnitt „Wissen“, die Hot-Path-Abläufe (die heißesten ≈ 10 %) benennen — heute fehlt die Liste, die „Interactor je Interaction, E2E nur für den Hot Path“ voraussetzt; (c) die Karte für die Folgeklassen erst nach der Messung der ersten Welle anlegen.
- Neue Abhängigkeit: keine. Nicht angefasst: Code, Tests, Anforderungen, `AI-Team/`, kanbanD, Board, Demo.

## Pre-Mortem

Es ist ein Monat nach dem Umbau. Es ging schief, weil …

1. **… ein Fehler in einer gestrichenen Zelle (Rolle × Weg × Klasse) auftrat, den das volle Produkt gefangen hätte.** Früh-Indikator: ein Fund im vollen Lauf (#174) oder im Review an einer Rolle, die nur als Spiegelfall vorkam. Gegenmaßnahme: der Fall kommt als Fallbuch-Zeile in die Belegliste zurück, die Rolle wird für diese Klasse wieder Achse (G5), Mutant (b) ist die erste Probe.
2. **… die Klassen auseinanderliefen, ohne dass es auffiel** (etwa bekommt der Serverfehler eine eigene Meldung). Früh-Indikator: ein Mitgliedsfall wird rot, obwohl der Vertreter grün bleibt. Gegenmaßnahme: derselbe Prüfkörper für Vertreter und Mitglied (Szenario 4); die Klasse wird getrennt und bekommt einen eigenen Vertreter.
3. **… die Belegliste veraltete oder nie gelesen wurde.** Früh-Indikator: ein Commit an einer der drei Klassen ohne Zeile in der Belegliste. Gegenmaßnahme: Review-Punkt des code-reviewer („Zeile „nachher“ nennt einen Test aus dem TRX“), Prüfung der Namen im Abgleich des Gates.
4. **… die Ersparnis ausblieb, weil Fixkosten je Fall nicht proportional sinken** (Anlauf der Seite, Chromium). Früh-Indikator: `lernen` zeigt für die drei Klassen mehr als 1 300 s. Gegenmaßnahme: Messung der Fixzeit je Fall (Leerfall) und Entscheidung über Folgeklassen und #171.
5. **… der Betreiber die Lockerung der Projektregel ablehnte** und die Karte stehen blieb. Früh-Indikator: keine Antwort auf Frage 1. Gegenmaßnahme: Rückfall D (Vollprodukt in `[Category("Vollprodukt")]` für #174, Vertreter im Gate) ist vorbereitet und kostet dieselbe Gate-Zeit; die ADR wird dann abgelöst.

## Offene Fragen (mit Empfehlung)

1. **Lockert der Betreiber die Projektregel „Formular in einem flüchtigen Behälter“ wie in Entscheidung 1, Punkt 4?** (Frage an den **Betreiber**, vermittelt vom **Director**.) Empfehlung: ja — sie bewahrt Weg × Behälter × Ausgangsklasse, ersetzt nur die Wiederholung gleicher Zweige und der Rolle; Rückfall D, wenn nein.
2. **Wer misst die Mutanten?** (Frage an den **Director**.) Empfehlung: testability-consultant (laut Karte) erstellt Belegliste und Mutantenproben je Klasse, der entwickler setzt `Variantenraster` und den Umbau; der code-reviewer prüft die Belegliste.
3. **Sollen die Folgeklassen (`BoardAnlegenImBrowserTests`, Kreuzprodukte in `KarteZiehenTests`) in diese Karte?** (Frage an den **Director**.) Empfehlung: nein, erst nach Messung der ersten Welle; eine weitere Karte mit demselben Muster.
4. **Soll `PruefeGueltigesPasswortAsync` (zwei Anmeldungen je Passwortfall) nur noch bei „geändert“ und „bisheriges falsch“ laufen?** (Frage an den **entwickler**/testability-consultant.) Empfehlung: ja, nach Messung der Zeit je Fall ohne diesen Schritt; ohne Messung nicht ändern.
5. **Hot-Path-Liste** in `AI-Team/factory.md`: fehlt. (Frage an den **Director**, Entscheidung beim **product-owner**.) Empfehlung: ergänzen; bis dahin gilt für G3 die Markierung „Browser-E2E“ in den Anforderungen.

## Quellen / Bezüge

- Karte #172 samt Auftrag des Betreibers; ADR-0026 (Gate, Testauswahl, Kontext zur Coverage-Blindheit), ADR-0027 (Parallelität), ADR-0028 (Testdatenbank), ADR-0009; Skill `test-pyramide` (Ebenen, Test zuerst, Zahl als Suchwerkzeug), Skill `test-ehrlichkeit` (Mutations-Probe im Kopf: würde der Test grün bleiben, wenn die Aktion weggelassen wird?), `gemeinsam/gelerntes.md` („Allquantor-Kriterien abtasten“, „Mutationsprobe … sauber zurückgelegt“, „Fehlerpfade durch die Oberfläche“, „Ein Test muss rot werden können“).
- Anforderungen R00008 (Kriterien „Ändern“, „Fehlerpfade in der Oberfläche“), R00009 (Zeilen 112, 113, 129), R00013 (Zeilen 123, 124); `AI-Team/entwickler.md` (Projektregel Behälter, factory-optimizer #49).
- Quelltext: `Source/KanbanE.AcceptanceTests/Testfaelle/{Benutzer/EigenesPasswortImBehaelterBrowserTests.cs, Boards/BoardWechselnImBrowserTests.cs, Aufgaben/AufgabeAnlegenImBrowserTests.cs}`, `Treiber/{Anmeldeseite.Passwort.cs, BoardwechselImBrowser.cs, Aufgabendialog.cs, Suchausgang.cs, Suchschliessweg.cs}`, `Testfaelle/Boards/Suchrolle.cs`; `Source/KanbanE.Web/wwwroot/{passwort-aendern.js, board-wechsel.js, aufgabe-neu.js, seite.js}`.
- Messdaten: `Werkzeuge/Testauswahl/laufzeiten.json`; TRX von #11 (`gemeinsam/scratchpad/entw1-11/coverage/_nuc5_2026-11-30_09_23_46.trx`); Zählung `gemeinsam/scratchpad/arch-172/zaehlung.md`.
