# ADR-0054: Zyklenfreiheit in allen Topics — Herkunft im Lesen als eigener Lesewert, Verweise nur über Typen auf oberster Ebene, R6 mit Ringsuche vor ADR-0053 Schritt 1

**Status**: Akzeptiert
**Datum**: 2026-12-03
**Entscheider**: Claude (autonom, architekt, Auftrag Director, Karte #216)
**Kontext-Anforderung**: — (Architekturkarte #216 aus ADR-0053 auf Zweig `karte/196`, Folgeaufgabe „Ring in `Aufgaben` auflösen“); Bestand I0108 Herkunft einer Aufgabe (R00047, Komponente `KanbanE.BL/Aufgaben/Aufgabenherkunft` ohne eigenen Baustein im Modell)
**Erprobt durch**: Probe „Varianten der Verweisheuristik“ (Nachbau von `Quelltext.Verweise` mit Tarjan-SCC, je Kante der tragende Typname; Stand `main` ec3d4d2 und Zweig `karte/105`): heute Ringe nur in `Aufgaben` und `Benutzerverwaltung`; mit „nur Typen auf oberster Ebene“ fällt der Scheinring in `Benutzerverwaltung`, in `Aufgaben` bleibt der echte Ring `Lesen` ↔ `Aufgabenherkunft`; mit zusätzlich verschobenem Lesewert (Option 1B, im Nachbau umgesetzt) ist jede Ebene ohne Ring, auch mit der Komponente `Kommentare` aus `karte/105`.
**Ergänzt**: ADR-0053 (Zweig `karte/196`, Entscheidung 3 und Folgeaufgabe „Eigene Karte: Ring in `Aufgaben` …“), [ADR-0009](0009-solution-nach-hausvorlage-bl-nach-topics.md) (BL nach Topics)

## Kontext

R6 (`Source/KanbanE.BL.Tests/Architektur/ArchitekturTests.cs:254–268`) prüft, dass Topics der BL und die Komponenten von `Boards` und `Benutzer` nur in eine Richtung voneinander abhängen. Er erkennt nur Paare (`A <-> B`). ADR-0053 macht daraus eine Ringsuche (SCC), lässt sie aber nur auf Topic-Ebene und in `Boards`/`Benutzer` laufen, weil zwei Topics heute rot wären. Die Probe zeigt, welche Kanten diese Ringe tragen.

**Echter Ring in `Aufgaben`** (Bestand #108 Herkunft auf `main`):

| Kante | tragender Typ | Fundstelle |
|---|---|---|
| `Lesen` → `Aufgabenherkunft` | `Aufgabenherkunftsangabe` | `Aufgaben/Lesen/Herkunftsliste.cs:8–17`, `Lesen/AufgabenleseRepository.cs:115` |
| `Aufgabenherkunft` → `Lesen` | `AufgabeLesen`, `Aufgabenbild`, `Aufgabenkennung`, `Aufgabenleseergebnis` | `Aufgabenherkunft/AufgabenherkunftAendern.cs`, `Aufgabenherkunftsergebnis.cs` |
| `Aufgabenherkunft` → `Aendern` | `Aenderungsmeldungen` | `Aufgabenherkunft/Herkunftsschreibung.cs`, `AufgabenherkunftTransaktion.cs` |
| `Aendern` → `Lesen` | `AufgabeLesen`, `Aufgabenbild`, `Aufgabenkennung` | `Aendern/AufgabeAendern.cs`, `Aenderungsergebnis.cs` |
| `Aendern` → `Aufgabenherkunft` | `OhneBearbeitungsrecht` — **Scheinkante** | geschachtelt in `Aenderungsergebnis` und in `Aufgabenherkunftsergebnis` |

Der Ring ist also direkt `Lesen` ↔ `Aufgabenherkunft`; „über `Aendern`“ läuft er nur zusätzlich, und die Kante `Aendern` → `Aufgabenherkunft` ist schon eine Täuschung der Heuristik. Der Typ, der ihn trägt, ist ein Record mit zwei Feldern (`Aufgabenherkunftspruefung.cs:15–34`: geprüfte Eingabe `kürzel:verweis`). `Lesen` benutzt ihn aber für etwas anderes: die gespeicherte Herkunft mit dem **heutigen** Kürzel der Anwendung, das über den Primärschlüssel nachgeschlagen wird (`AufgabenleseRepository.cs:52`, ADR-0049). Die Eingabe dagegen wird erst noch zu `AnwendungId` aufgelöst (`AufgabenherkunftAendern.cs:36–43`). Für Zuständige liegt dasselbe schon getrennt vor: `Lesen/Zustaendiger.cs` ist ein eigener Lesewert.

**Scheinringe durch die Textheuristik** (`Quelltext.cs:97–126`): Typnamen einer Komponente sind *alle* `class|record|interface|enum|struct`-Namen ihrer Dateien, auch geschachtelte. Gleich benannte geschachtelte Fälle zweier Ergebnis-Records gelten deshalb als gegenseitiger Verweis:

- `Benutzerverwaltung`: `Loeschen` ↔ `Verlauf` über `OhneVerwaltungsrecht` und `Unbekannt` (`Loeschergebnis`, `Verlaufsergebnis`), ein Scheinring.
- `Aufgaben`: `Aendern` → `Aufgabenherkunft`, mit `karte/105` auch `Aendern`/`Aufgabenherkunft` ↔ `Kommentare` über `OhneBearbeitungsrecht`.
- Auf Topic-Ebene und in `Benutzer` dazu fünf weitere Scheinkanten (`Abgewiesen`, `Gueltig`, `Eintrag`), noch ohne Ring.

In C# erreicht man einen geschachtelten Typ von außen nur über seinen äußeren Namen: qualifiziert, mit `using static`, über einen Alias oder durch Ableitung. In jedem dieser Fälle steht der äußere Typ im Text. Ein Verweis über einen geschachtelten Typ hinterlässt also immer den äußeren Namen.

## Qualitätsziel

**Zyklenfreiheit, prüfbar**: Kein Topic und keine Komponente der BL erreicht sich selbst über eine Kette von Verweisen. Fügt ein Entwickler einen Ring ein, wird das Gate rot und nennt den Ring. Ein gleich benannter geschachtelter Fall darf es nicht rot machen. Maß: der Mutant „echter Ring“ ist rot, der Scheinring ist grün, und es gibt kein `[TestCase]` je Topic, das man vergessen könnte.

## Optionen

### Entscheidung 1: Schnitt des Rings `Lesen` ↔ `Aufgabenherkunft`

#### Option 1A: `Aufgabenherkunftsangabe` nach `Lesen` verschieben

- Vorteile: ein Datei-Umzug und ein Namensraum. Das folgt dem Muster „`Lesen` besitzt die Werttypen der Aufgabe, Schreiber hängen von `Lesen` ab“ (`Aufgabenkennung`, `Aufgabenbild`).
- Nachteile: Die Prüfung der Eingabe (`Aufgabenherkunftspruefung.Pruefe`) liefert dann einen Typ aus `Lesen`. Ändert sich die Eingabeform (etwa eine Richtung oder eine Anwendungs-Id im Wert), ändert sich `Lesen` aus einem Schreibgrund. Außerdem bleiben zwei Bedeutungen in einem Typ: eingegebenes Kürzel und heutiges Kürzel.

#### Option 1B: `Lesen` bekommt einen eigenen Lesewert `Herkunftseintrag(Kuerzel, Verweis)`, `Aufgabenherkunftsangabe` bleibt die geprüfte Eingabe

- Vorteile: Jede Bedeutung hat ihren Typ, wie bei `Zustaendiger`. `Lesen` hängt nicht mehr an `Aufgabenherkunft`, und `Aufgabenherkunft` → `Lesen` bleibt die gewollte Richtung (Schreiber liest danach das Bild). Betroffen sind nur `Lesen/Herkunftsliste.cs`, `Lesen/AufgabenleseRepository.cs` und eine neue Datei. Der Web-Adapter liest `Kuerzel`/`Verweis` über die Eigenschaften (`KanbanE.Web/Aufgaben/Aufgabenleseantwort.cs:84–87`), JSON und Tests der Prüfung bleiben unverändert. Im Nachbau ohne Ring.
- Nachteile: zwei Records gleicher Form. Ein Leser könnte sie für Dopplung halten. DRY greift hier nicht, weil die Bedeutung verschieden ist.

#### Option 1C: Den Werttyp in den Topic-Ordner `Aufgaben/` legen (neben `Einzeilertext`, `Kuerzelliste`)

- Vorteile: Beide Komponenten dürfen ihn nutzen, ohne voneinander abzuhängen. Die Änderung ist ebenso klein wie bei 1A.
- Nachteile: Dateien direkt im Topic gehören keiner Komponente (`Quelltext.cs:84`), R6 sieht ihre Abhängigkeiten nicht. Die Topic-Wurzel wird zum Sammelplatz geteilter Typen, und das Problem von 1A (zwei Bedeutungen, ein Typ) bleibt.

#### Option 1D: Richtung umkehren — `Aufgabenherkunft` liefert das Lesen der Herkunft, `Lesen` hängt an `Aufgabenherkunft`, und `Aufgabenherkunft` antwortet ohne `Aufgabenbild`

- Vorteile: Die Herkunft gehört ganz einer Komponente (Schreiben und Lesen der Tabelle `AufgabeHerkunft`).
- Nachteile: Das Ergebnis `HerkunftGeaendert(Aufgabenbild …)` und das Nachlesen über `AufgabeLesen` (ADR-0048: eine Leseantwort je Aufgabe nach jeder Änderung) müssten umgebaut werden. Das gilt auch für `Aendern`, das dieselbe Form hat. Teuer, und das Leitmuster „Schreiber antwortet mit dem Bild“ bräche.

### Entscheidung 2: Schärfung der Verweisheuristik

#### Option 2A: Typnamen einer Komponente sind nur die Typen auf oberster Ebene (Klammertiefe nach Entfernen von Kommentaren, String- und Zeichenliteralen)

- Vorteile: Sie folgt der Sprachregel oben und verliert deshalb keinen echten Verweis. Im Nachbau entfernt sie alle acht Scheinkanten auf `main` (elf mit `karte/105`) und keine echte. Sie bleibt Text, also prüfbar an einem Testbaum im Temp-Ordner wie R5, und braucht kein neues Paket. Gegenprobe: in allen 438 Dateien der BL erkennt der Nachbau den Typ der Datei auf oberster Ebene, die sieben Ausnahmen sind Dateien mit mehreren Typen und `partial`-Teile.
- Nachteile: ein kleiner Lexer im Test (Kommentare, normale, wörtliche und rohe Strings, Zeichenliterale wie `'{'`). Ein unausgeglichenes `{` in einem Literal, das er übersieht, verschiebt die Tiefe. Deshalb gehört eine Gegenprobe über den ganzen Baum dazu.

#### Option 2B: Eigene Namen verdecken: Wörter, die die Komponente selbst deklariert, zählen nicht als Verweis

- Vorteile: eine Zeile (`woerter.ExceptWith(eigeneTypen)`). Entfernt beide Scheinringe.
- Nachteile: Sie entfernt nur drei der acht Scheinkanten. Wer einen geschachtelten Namen nur benutzt, ohne ihn zu deklarieren (`Abgewiesen` als Eigenschaft, `Gueltig` als Fall eines eigenen Enums), bleibt eine Scheinkante, und der nächste Scheinring ist eine Frage der Zeit.

#### Option 2C: Typen aus der übersetzten Assembly (`Type.IsNested`, Namensraum = Ordner), Wörter weiter aus dem Text

- Vorteile: Ob ein Typ geschachtelt ist, entscheidet der Compiler. Ohne Lexer.
- Nachteile: Die Regel lässt sich nicht mehr an einem Text-Testbaum zeigen (Mutant nur am echten Code). Sie stützt sich auf „Namensraum = Ordner“, was heute zwar stimmt (0 Abweichungen in 438 Dateien), aber von keiner Regel erzwungen wird. Außerdem trennt sie Typ- und Wortquelle.

Verworfen ohne eigene Option: Roslyn-Semantikmodell (neues Paket im Testprojekt, Übersetzungszeit im Gate ≤ 30 min, ADR-0026) und IL-Referenzen (Konstanten werden eingesetzt und sind unsichtbar).

### Entscheidung 3: Reihenfolge zu ADR-0053 (#196)

#### Option 3A: #216 zuerst auf `main`: Ringsuche (SCC), Schärfung 2A, Schnitt 1B, R6 für alle Topics; #196 Schritt 1 bringt danach nur die Blattregel für `Abfragen`

- Vorteile: Die Karte hängt an nichts (`karte/196` hat bisher nur Dokumente, `karte/105` berührt Quelltext und Architekturtest nicht). #196 Schritt 1 wird kleiner. Die Ringsuche entsteht einmal und gleich für alle Topics. Das Merge-Gate von #105 nach #216 ist laut Nachbau grün (Scheinkanten von `Kommentare` fallen mit 2A).
- Nachteile: Schritt 1 in ADR-0053 nennt „R6 transitiv“. Der planer muss diesen Punkt dort als „kommt mit #216“ führen, sonst entsteht die Ringsuche zweimal.

#### Option 3B: #196 Schritt 1 zuerst (Ringsuche für Topics, `Boards`, `Benutzer`), #216 danach ändert nur noch die Testfälle

- Vorteile: Die Reihenfolge der ADR-0053 bleibt wörtlich, und #216 wird kleiner.
- Nachteile: #216 wartet auf Planung und Bau eines viel größeren Schritts (Topic `Abfragen`, Umstellung von vier Listen, Vertragstest). Der echte Ring in `Aufgaben` bleibt so lange ungeprüft, und neue Komponenten in `Aufgaben` (#105 `Kommentare`) kommen ohne R6.

#### Option 3C: Parallel, jede Karte mit eigener Ringsuche

- Vorteile: keine Wartezeit.
- Nachteile: zwei Fassungen desselben Algorithmus in `ArchitekturTests.cs`, sicherer Merge-Konflikt an R6. Wer als Zweiter mergt, löst ihn von Hand auf.

## Entscheidung

**Gewählt: 1B, 2A, 3A.**

1B, weil der Ring nicht an einer falschen Richtung hängt, sondern an einem Typ mit zwei Bedeutungen: der eingegebenen Herkunft (wird zu `AnwendungId` aufgelöst) und der gespeicherten Herkunft mit heutigem Kürzel. Das Haus trennt beides schon bei Zuständigen (`Zustaendiger`). Bewusst in Kauf genommen: zwei Records gleicher Form. Der Kommentar am Lesewert sagt, warum es zwei sind.

2A, weil sie als einzige Variante die ganze Klasse „gleich benannter geschachtelter Typ“ beseitigt, durch die Sprachregel begründet ist und prüfbar bleibt wie die übrigen Regeln. Bewusst in Kauf genommen: ein Lexer im Testcode. Gegen sein Versagen hilft eine Gegenprobe über den ganzen Baum (jede Datei liefert mindestens einen Typ auf oberster Ebene).

3A, weil #216 sofort baubar ist, kein fremder Zweig vorausgehen muss und #196 dadurch kleiner wird. Bewusst in Kauf genommen: ADR-0053 Schritt 1 nennt „R6 transitiv“ noch als eigenen Punkt. Das klärt die Planung (siehe Folgeaufgaben), nicht eine Änderung an ADR-0053 auf fremdem Zweig.

### Soll nach dieser Entscheidung

- `KanbanE.BL/Aufgaben/Lesen/Herkunftseintrag.cs`: `public sealed record Herkunftseintrag(string Kuerzel, string Verweis)` mit dem Kommentar „gespeicherte Herkunft mit heutigem Kürzel der Anwendung, nicht die Eingabe“. `Herkunftsliste` und `AufgabenleseRepository.LiesHerkunftAsync` nutzen ihn, kein `using KanbanE.BL.Aufgaben.Aufgabenherkunft` mehr in `Lesen/`.
- `Quelltext.Verweise`: Typnamen nur auf oberster Ebene. Wörter wie heute (ohne Memberzugriff, ohne Strings und Kommentare).
- R6: Ringsuche (SCC) statt Paare. Die Meldung nennt je Ring die Mitglieder sortiert. Geprüft werden die Topic-Ebene und die Komponenten **jedes** obersten Ordners aus `Quelltext.ObersteOrdner("KanbanE.BL")` (`TestCaseSource`, keine feste Liste).
- Gerichtete Kanten in `Aufgaben` danach: `Aendern` → `Lesen`; `Aufgabenherkunft` → `Lesen`, `Aendern`; mit #105 `Kommentare` → `Lesen`, `Aendern`.

## Konsequenzen

**Positiv:**
- Jede neue Komponente in jedem Topic steht sofort unter R6, ohne dass jemand einen `TestCase` nachträgt.
- Die Klasse „Ergebnis-Records mit gleich benannten Fällen“ (`OhneBearbeitungsrecht`, `Unbekannt`, `Abgewiesen` …), ein Hausmuster für Interactor-Ergebnisse, erzeugt keine Scheinkanten mehr.
- `Lesen` hängt an keiner Schreibkomponente. Die Herkunft folgt der Form der Zuständigen.

**Negativ / Inkauf zu nehmen:**
- Zwei Records `(Kuerzel, Verweis)` in `Aufgaben`.
- Lexer im Testcode. Rohe Strings mit unausgeglichenen Klammern werden heute nicht genutzt (SQL-Blöcke), müssen aber im Lexer abgedeckt sein.
- Ein Verweis, der nur in einer Datei direkt im Topic-Ordner steht (`Aufgaben/Einzeilertext.cs` …), bleibt für R6 auf Komponentenebene unsichtbar, wie heute.

**Durchsetzung (R6 im Architekturtest, Review-Punkt des architektur-reviewer):**
- **Scheinring** (Einheit, Testbaum im Temp-Ordner wie R5): Komponenten `A` und `B` mit `record AErgebnis { sealed record Unbekannt : AErgebnis; }` bzw. `record BErgebnis { sealed record Unbekannt : BErgebnis; }` → keine Kante, R6 grün. Heute rot (Kante in beide Richtungen).
- **Echter Ring über geschachtelten Typ**: derselbe Baum, dazu nennt `B` `AErgebnis.Unbekannt` und `A` nennt `BErgebnis` → Ring `A, B`, rot. Variante mit `using static …AErgebnis;` in `B` → rot.
- **Ring über drei**: `A → B → C → A` → rot und Meldung nennt `A, B, C`; ohne `C → A` → grün.
- **Lexer**: Datei mit `'{'`, `"}"`, `@"{"`, `"""{"""` und Kommentar `// {` vor einem Typ auf oberster Ebene → der Typ zählt. Gegenprobe über die ganze BL: jede `.cs`-Datei liefert mindestens einen Typ auf oberster Ebene.
- **Mutant am echten Code**: `Lesen/Herkunftsliste.cs` nutzt wieder `Aufgabenherkunftsangabe` → R6[`Aufgaben`] rot mit Ring `Aufgabenherkunft, Lesen`; ohne Mutant grün. R6[`Benutzerverwaltung`] grün ohne Änderung in `Benutzerverwaltung`.
- **Allquantor**: Die Zahl der R6-Fälle ist gleich der Zahl der Einträge von `ObersteOrdner("KanbanE.BL")` (heute 21), und `Aufgaben` sowie `Benutzerverwaltung` sind darunter.

**Folgeentscheidungen / Aufgaben:**
- [ ] #216 (eine Karte, drei Bubbles in dieser Reihenfolge): Lexer und Typen auf oberster Ebene; `Herkunftseintrag` in `Lesen`; R6 als Ringsuche über alle Topics. Jede Bubble beginnt mit der Probe oben.
- [ ] #196 Schritt 1 (ADR-0053): „R6 transitiv“ entfällt dort, wenn #216 auf `main` ist. Es bleibt die Blattregel für `Abfragen`, als eigener Fall neben der Ringsuche.
- [ ] Nach Merge von #105: Merge-Gate fährt R6[`Aufgaben`] mit `Kommentare`, laut Nachbau grün.

## Pre-Mortem

| Scheitern | Früh-Indikator | Gegenmaßnahme im Entwurf |
|---|---|---|
| Der Lexer verliert einen Typ (unausgeglichene Klammer in einem neuen Literal), R6 übersieht echte Verweise | Gegenprobe „jede Datei liefert einen Typ auf oberster Ebene“ wird rot; Kantenzahl sinkt ohne Codeänderung | Gegenprobe als Test, Lexer-Testfälle je Literalart |
| Jemand legt geteilte Werttypen künftig direkt in den Topic-Ordner, um R6 zu umgehen | neue Dateien in `Aufgaben/` außerhalb einer Komponente mit Fachbegriff | Review-Punkt des architektur-reviewer; Schwäche hier benannt |
| `Herkunftseintrag` und `Aufgabenherkunftsangabe` werden wieder zu einem Typ zusammengelegt („Dopplung“) | Code-Review schlägt DRY vor | Kommentar am Lesewert und Verweis auf diese ADR; der Mutant oben macht R6 rot |

## Quellen / Bezuege

- Code `main` ec3d4d2: `Source/KanbanE.BL.Tests/Architektur/{ArchitekturTests.cs:254–288, Quelltext.cs:84–126}`, `Source/KanbanE.BL/Aufgaben/{Lesen/Herkunftsliste.cs, Lesen/AufgabenleseRepository.cs:52–116, Lesen/Zustaendiger.cs, Aufgabenherkunft/Aufgabenherkunftsangabe.cs, Aufgabenherkunftspruefung.cs, AufgabenherkunftAendern.cs, Aufgabenherkunftsergebnis.cs, Aendern/Aenderungsergebnis.cs}`, `Benutzerverwaltung/{Loeschen/Loeschergebnis.cs, Verlauf/Verlaufsergebnis.cs}`, `KanbanE.Web/Aufgaben/Aufgabenleseantwort.cs:84–87`
- Zweig `karte/105`: `Source/KanbanE.BL/Aufgaben/Kommentare/` (Kommentarergebnis mit `OhneBearbeitungsrecht`)
- Zweig `karte/196`: ADR-0053, Entscheidung 3 und Folgeaufgaben; Lauf `.factory/laeufe/196-architekt-1.md`
- [ADR-0049](0049-verweise-per-primaerschluessel-zustaendige-per-person-id-anwendung-mit-surrogat-id-ereignisse-neu-per-id-altform-bleibt-schemaregel-als-architekturtest.md) (Anwendung per Surrogat-Id, heutiges Kürzel beim Lesen), [ADR-0048](0048-aufgabenfenster-dialog-ueber-dem-board-eine-leseantwort-je-aufgabe-patch-mit-freiwilliger-version-verweise-per-primaerschluessel-und-meldung-je-board.md) (Schreiber antwortet mit dem Bild), [ADR-0026](0026-gate-hoechstens-30-minuten-testauswahl-nach-diff-themenzuordnung-fester-kern-zeitbudget-und-python-werkzeug.md) (Gate-Zeit)
