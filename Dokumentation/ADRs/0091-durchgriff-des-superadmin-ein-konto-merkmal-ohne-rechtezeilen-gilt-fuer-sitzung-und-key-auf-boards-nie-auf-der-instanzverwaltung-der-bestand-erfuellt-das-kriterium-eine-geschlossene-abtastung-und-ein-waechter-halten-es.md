# ADR-0091: Durchgriff des Superadmin — ein Konto-Merkmal ohne Rechtezeilen, gilt für Sitzung und Key auf Boards, nie auf der Instanzverwaltung; der Bestand erfüllt das Kriterium, eine geschlossene Abtastung und ein Wächter halten es

**Status**: Akzeptiert — Frage 1 (Key) und Frage 2 (Kennzeichnung) unten an den PO mit Empfehlung; beide ändern am Bestand nichts, solange die Empfehlung gilt
**Datum**: 2026-12-13
**Entscheider**: Claude (autonom, architekt, Auftrag Director, Karte #93 I0093, Lauf 93-architekt-1)
**Kontext-Anforderung**: — (WBS I0093 „Superadmin sieht alle Boards“, D0009; Vision Zielbild 2 und Leitplanke „Key erbt die Rechte seines Benutzers“)
**Erprobt durch**: nichts gebaut (Auftrag: kein Build); Bestand am Quelltext von `karte/93` (= `main` 3e037113) gelesen, Nachbarn am Stand von `karte/89` (ADR-0088, Wirkungsprüfung) und `karte/90` (ADR-0089, A00144) nur gelesen
**Ergänzt**: ADR-0013 (der Superadmin hat keine Zeilen), ADR-0007 (eine Stelle entscheidet), ADR-0088 und ADR-0089 (Pflichtangabe `wirkung`; dort fehlt die Zeile „Superadmin ohne Rechtezeile“)

## Kontext

Kriterium (WBS I0093): Gegeben ein Board, auf dem der Superadmin kein Recht vergeben bekam, wenn er Umschalter und Board öffnet, dann sieht und bearbeitet er es wie ein Administrator.

**Bestand (Code, `main`) — die Kernfragen des Auftrags, belegt:**

| Frage | Befund | Fundstelle |
|---|---|---|
| Woran erkennt die Prüfung den Superadmin? | Konto-Merkmal `IstSuperadmin` der Benutzerzeile, bei jedem Auflösen neu gelesen (Sitzung und Key); keine Rechtezeile, kein Kürzel- oder Namensvergleich; das Kürzel `sa` ist nur ein Wert | `AngemeldeterBenutzer.cs`, `Sitzung.cs:42`, `Schluesselaufloesung.cs:98`, `Superadmin.cs`; ADR-0013 |
| Sieht er alle Boards (Umschalter, Suche, Übersicht, Strom)? | ja: eigene Quelle ohne `BoardRecht` (`Sichtbarkeitsfilter.QuelleFuerSuperadmin`), Prädikat `@IstSuperadmin = 1 OR EXISTS …` für Einzelabfragen; Archivierte nur über die Archivliste | `Sichtbarkeitsfilter.cs`, `BoardsuchRepository.cs:39`, `BoarduebersichtRepository.cs:83`, `BoardstromAbonnieren.cs` (über `SichtbareBoardIdAsync`) |
| Bearbeitet er „wie ein Administrator“? | ja: `RechteRepository.Darf`, `LiesWirksameStufeAsync`, `LiesVorlagenrechtUnterSperreAsync`, `DarfAsync` und `FindeSichtbaresAsync` (Stufe `Administrator`, wenn keine Zeile da ist) liefern es; für Aufgaben `Bearbeitungsrecht.Gilt` und `Nachtragsrecht.Gilt` | `RechteRepository.cs:122-203`, `Aufgaben/Bearbeitungsrecht.cs`, `Aufgaben/Nachtragsrecht.cs` |
| Wo steht die Ausnahme? | **28 Zeilen in 17 Dateien** unter `Boards/` und `Aufgaben/` (`IstSuperadmin` bzw. `AufruferIstSuperadmin`), davon 5 in `RechteRepository`, je eine im Aufgabenrecht, in den Aufgabentransaktionen, in `Rechteregel`, in Übersicht und Suche; kein Endpunkt prüft selbst | Zählung `grep -rn "IstSuperadmin\|AufruferIstSuperadmin" Boards Aufgaben` |
| Gilt es für Keys? | ja, ungeprüft ausgesprochen: `Keybenutzer.IstSuperadmin` kommt vom Eigentümer, dieselbe Prüfung; Instanzrechte nennen dagegen „nur Sitzung, auch nicht der Key des Superadmin“ | `Keybenutzer.cs`, `Instanzrecht.cs:13-50`; A00111 Regel (3) |
| Wird es sichtbar? | Übersicht der Boards zeigt „Eigene Rolle: über Superadmin“ (`UeberSuperadmin`, Artboard D0020); Rechte-Seite führt ihn nicht in der Liste („Er steht nicht in dieser Liste“); Umschalter und Board-Kopf kennzeichnen nichts | `BoarduebersichtRepository.cs:114`, `boards.js:25`, `index.html:975` |
| Wird es protokolliert? | Schreiben: jede Handlung ist eine Transaktion mit Ereignis, das die handelnde Person nennt (ADR-0072); Lesen: nein, nirgends | Vision Zielbild 4; ADR-0072 |
| Wird es getestet? | je Weg einzeln („Superadmin ohne eigenes Boardrecht“ bei Umbenennen, Bewegen, Duplizieren, Berichten, Fever, Anwendungen); **kein geschlossener Test über alle Wege**; #89 prüft den Superadmin nur als Gegenprobe der Instanzwege | `Boards/BoardUmbenennenApiTests.cs:23`, `KarteBewegenTests.cs:10`, `karte/89: EingeladenerSchreibtNie.cs:99` |

Das Kriterium ist auf `main` im Kern erfüllt (I0049, I0051, I0087 haben es mitgebaut). Was fehlt, ist nicht eine Funktion, sondern der Halt: die Ausnahme liegt an 28 Stellen, und zwei Nachbarkarten ziehen eine neue Grenze durch genau diese Wege.

**Kräfte / Szenarien (mit Maß):**
1. **Durchgriff bleibt vollständig** — nach #89 und #90 gilt für jeden Board- und Aufgabenweg: Superadmin ohne Zeile bekommt dasselbe Ergebnis wie ein Administrator (Probe: Allquantor über alle Wege mit Wirkung `board` und `aufgabe`, Anzahl ≥ der Wege des Eingeladenen-Tests, 0 Abweichungen).
2. **Kein zweiter Weg** — es gibt keine zweite Stelle, die „Superadmin“ anders bestimmt als das Konto-Merkmal (Probe: Architekturtest, feste Dateimenge; Key von `jb` mit `X-KanbanE-Wer: sa` bekommt keinen Durchgriff).
3. **Der Durchgriff wächst nicht still** — ein neuer Weg mit eigener Ausnahme für den Superadmin fällt im Diff auf (Probe: Wächter schlägt rot, wenn eine achtzehnte Datei `IstSuperadmin` nennt).
4. **Ein gestohlener Key des Superadmin** richtet höchstens an Boardinhalten Schaden an, nie an Ausweis, Rechten und Instanz (Probe: dieselbe Abtastung mit Key, Sitzungswege 403).

## Optionen

### Entscheidung 1 — Mechanismus

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Bestand halten: Konto-Merkmal ohne Zeilen, Ausnahme an den benannten Stellen; neu: geschlossene Abtastung „Superadmin ohne Rechtezeile“ über alle Wege und ein Wächter, der die Menge der Dateien mit der Ausnahme festschreibt.** Gewählt | erfüllt das Kriterium ohne Umbau am sicherheitskritischen Kern; ADR-0013 und die PO-Entscheidung 2026-11-28 (#49: Superadmin sieht alles, nie 404) bleiben wahr; Gate-Kosten klein | die Ausnahme bleibt verstreut (28 Zeilen); der Wächter zeigt nur, wo sie steht, nicht, dass sie überall dasselbe meint |
| B | Ein Wert „wirksame Stufe“ (`Boardzugang`: Stufe plus Herkunft Zeile oder Superadmin), aus dem `Darf`, `Bearbeitungsrecht`, `Nachtragsrecht`, `Rechteregel` und die Übersicht ableiten | eine Stelle für die Frage, Herkunft („über Superadmin“) fällt ab | Umbau an 17 Dateien mitten in zwei laufenden Karten (#89, #90 berühren dieselben Wege); die SQL-Prädikate bleiben in zwei Formen (Einzelabfrage, Liste), also immer noch nicht „eine Stelle“; Gewinn ist Ordnung, kein Szenario fordert ihn |
| C | Synthetische Zeilen: für den Superadmin eine `BoardRecht`-Zeile `Administrator` je Board (Trigger oder beim Anlegen) | kein Sonderfall im SQL und im Code | widerspricht ADR-0013 und `Rechteregel` (409 `recht.superadmin`); 1000 Boards mal Pflege bei Anlegen, Kopie, Zurückholen; ein Entzug wäre möglich und erzeugte genau die Lücke, die man schließen will; der Superadmin stünde in der Rechteliste |
| D | „Zugriff übernehmen“: der Superadmin sieht alle, bearbeitet aber erst nach einer ausdrücklichen Übernahme (Ereignis `zugriff.superadmin`, zeitlich begrenzt) | der Durchgriff ist sichtbar und protokolliert wie bei Notzugängen | verletzt das Kriterium („sieht und bearbeitet“, ohne Zwischenschritt); neue Zustände, neue Oberfläche, neues Ereignis für eine Rolle, die es einmal je Instanz gibt (Vision: der Superadmin betreibt die Instanz) |

**Gewählt A.** B bleibt als Aufräumschritt denkbar, wenn der Wächter zeigt, dass die Menge wächst (Folgeentscheidung unten). C und D verfehlen ein Szenario oder das Kriterium.

### Entscheidung 2 — Geltung für Keys

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Sitzung und Key des Superadmin haben den Durchgriff auf Boards und Aufgaben; die Instanzverwaltung bleibt Sitzung (Bestand).** Gewählt | Vision Zielbild 2 wörtlich („Keys erben die Rechte ihres Benutzers“); Agenten der Factory arbeiten nachvollziehbar mit den Rechten des Eigentümers (Nutzer und Nutzen); keine Änderung am Bestand | ein gestohlener Key des Superadmin liest und ändert jedes Board, nicht Ausweis, Rechte, Instanz (A00111 Regel (3), `Instanzrecht` „auch nicht der des Superadmin“) |
| B | nur Sitzung | kleinster Schaden bei Diebstahl | der Key des Superadmin wäre rechtloser als der jedes Benutzers: ohne Zeile 404 überall; bricht Leitplanke und vorhandene Tests; kein Szenario verlangt es |
| C | Key sieht alle Boards, schreibt aber nur mit Sitzung | Lesen ohne Schreibschaden | zwei Regeln je Weg statt einer; kein Weg unterscheidet heute nach „Lesen/Schreiben“ des Meisters; widerspricht „gleichberechtigt“ |

**Gewählt A (Frage 1 an den PO, Empfehlung A).** Akzeptierte Schwäche: Diebstahl eines Superadmin-Keys öffnet alle Boardinhalte. Gegenmaß, bereits da: Keys einzeln widerrufbar, jede Handlung nennt Key und handelnde Person in der Historie (ADR-0072); Rechte vergeben, Keys anlegen und Instanz bleiben Sitzung.

### Entscheidung 3 — Sichtbarkeit und Protokoll des Durchgriffs

- **Schreiben** ist protokolliert, ohne Neues: das Ereignis jeder Handlung nennt den handelnden Superadmin; wer auf einem Board mitliest, sieht „sa“ als Handelnden.
- **Lesen** wird **nicht** protokolliert: ein Leseereignis je Boardöffnung wäre Rauschen im Archiv (Vision: unveränderliche Historie der Aktionen) und gäbe der Karte keinen Nutzen; das Archiv bleibt die Wahrheit der Änderungen.
- **Kennzeichnung**: die Übersicht trägt „über Superadmin“ (D0020); **Umschalter und Board-Kopf bleiben ohne Kennzeichen** (Frage 2 an den PO, Empfehlung nein). Grund: der Umschalter ist eine Suche über Titel und Adresse (`Boardtreffer(Slug, Titel)`), ein Kennzeichen kostet eine Zeile je Treffer (LEFT JOIN `BoardRecht`) und eine Bildschirmänderung für eine Rolle mit einem Konto.
- **Kein neuer Bildschirm, kein Artboard.** Wünscht der PO ein Kennzeichen, ist das eine eigene Interaction mit dem gestalter.

### Entscheidung 4 — Reihenfolge zu #89 und #90

Nicht unabhängig bauen, sondern **nach #89 und #90**. Grund: die Abtastung nutzt die Pflichtangabe `wirkung`, die Wegliste `Wegfaelle` und die Welt des Eingeladenen aus #89 und die Lesezeile (Marker sichtbar statt unsichtbar) aus #90; ein eigener Wegkatalog daneben wäre ein zweiter Weg. Der Kriterium-Test (Umschalter → Board öffnen → Karte anlegen als Superadmin ohne Zeile) und der Wächter haben keine Abhängigkeit und können als erste Bubbles laufen, liegen aber in derselben Karte. Die Karte bekommt `Braucht` I0089 und I0090 zusätzlich zu I0087 (Aufgabe des Directors/planers).

## Pre-Mortem (Variante A)

1. **Ein neuer Weg vergisst den Superadmin** (404 oder 403 für `sa`, obwohl er sehen und bearbeiten soll). Früh-Indikator: die Abtastung S1 findet einen Weg mit 403/404 für `sa`. Gegenmaß: Wegliste aus der Pflichtangabe, nicht von Hand; ein Weg ohne Fall bricht den Test.
2. **#89/#90 verengen den Durchgriff unbemerkt** (z. B. die Wirkungsprüfung liest `Stufe` und lässt `sa` ohne Zeile durch die Abweisung fallen). Früh-Indikator: S1 rot nach dem Merge der Nachbarn. Gegenmaß: Reihenfolge Entscheidung 4, Positivkontrolle als Administrator im selben Lauf.
3. **Ein Mensch erbt den Durchgriff durch Namen oder Kopf** (`X-KanbanE-Wer: sa`, Konto mit Anmeldename `superadmin`, Kürzel `sa`). Früh-Indikator: S4 oder S5 grün für einen Nicht-Superadmin. Gegenmaß: das Merkmal kommt nur aus der Benutzerzeile; `Wer` gibt nie ein Recht (ADR-0072); es gibt genau ein Konto mit dem Merkmal (Einrichtung, ADR-0010).

## Konsequenzen

- **Durchsetzung** (Makro, `X00002`): (1) Architekturtest `DurchgriffNurAnDenBenanntenStellen` mit der festen Menge der 17 Dateien (Muster `ArchitekturTests` mit `Is.EquivalentTo`): jede weitere Datei unter `Boards/` oder `Aufgaben/`, die `IstSuperadmin` nennt, macht ihn rot; (2) Abtastung S1 bis S6 unten; (3) Review-Punkt für `architektur-reviewer`: neue Rechteprüfung ohne `RechteRepository`/`Bearbeitungsrecht`/`Nachtragsrecht` ist ein Befund.
- Folgeentscheidung (nicht jetzt): wächst die feste Menge über 17, ist Variante B (ein Wert „wirksame Stufe“) fällig; neue ADR, die diese ablöst.
- **Abtastung (Soll), ein Weg je Zeile der Angriffsmatrix (Vorschlag, Matrix schreibt der security-reviewer):**
  - **S1** Allquantor Schreibwege: jeder Weg mit Wirkung `board` oder `aufgabe` (Liste aus #89), Superadmin ohne Rechtezeile, Sitzung: kein 403 `recht.fehlt`, kein 404, Zustand geändert wie bei der Positivkontrolle „Administrator“; Wege mit Zugang „nur Sitzung“ mit Sitzung 2xx.
  - **S2** dieselben Wege mit Key des Superadmin: Wege mit `.AuchMitKey()` 2xx, Sitzungswege 403 `anmeldung.sitzung-erforderlich`; Instanzwege mit Key unverändert 403.
  - **S3** Lesewege (Wirkung `board`, `aufgabe`, `sichtbare`, aus #90): ein verborgenes Board mit Marker erscheint für `sa` in Liste, Suche, Übersicht, Info, Strom, Aufgabe, Kommentaren (Positiv-Gegenstück zum Markerscan; geschlossene Ausnahme der Abtastung #90, keine Zeile der festen Liste der Ausnahmen, weil es die Rolle ist, nicht ein Seitenkanal).
  - **S4** Key von `jb` mit `X-KanbanE-Wer: sa`: kein Durchgriff.
  - **S5** `PUT /api/boards/{slug}/rechte/sa`: 409 `recht.superadmin`; die Rechteliste nennt `sa` nie.
  - **S6** gelöschtes Board: 404 auch für `sa`; archiviertes Board: nicht über Umschalter und Wege, nur Archivliste und Zurückholen.
- **Erster Test (Acceptance, echtes Programm, eigene Test-Datenbank):** Welt „Personal“ nur für `mi` (Administrator), `sa` ohne Zeile; `sa` öffnet in der Oberfläche den Umschalter, sucht „Personal“, wählt es, die Boardseite zeigt den Titel und „Neue Aufgabe“, `sa` legt „Probe“ an — die Karte steht in der ersten Spalte, das Ereignis nennt `sa`; `GET /api/boards/personal` als `jb` bleibt 404. Ersetzte Provider: keine.
- **Betrieb:** kein neuer Container, keine Konfiguration, keine Migration. **Body-Grenze:** nicht anwendbar — kein neuer Weg, kein neuer Körper.
- **Oberfläche:** nicht nötig (kein neuer Bildschirm, kein Artboard); Kennzeichen nur nach Frage 2.

## Fragen

1. **Key des Superadmin** (an den product-owner): Bleibt der Durchgriff auf Boards für den Key des Superadmin wie heute (Empfehlung A), oder soll er nur für die Sitzung gelten? Folge bei „nur Sitzung“: Änderung an 28 Stellen, Bruch der Leitplanke „Keys erben“, neue Zeile in A00111.
2. **Kennzeichen** (an den product-owner): Soll der Umschalter oder die Board-Kopfzeile einen Durchgriff kennzeichnen? Empfehlung nein; die Übersicht zeigt „über Superadmin“, Schreiben steht in der Historie.

## Betroffen für den planer

- Kriterium der Interaction bleibt; Ergänzung der Abnahme: S1 bis S6 (Anzahl der Wege gegen die Liste aus #89 gezählt, Positivkontrolle Administrator) und der Wächter; `Braucht` zusätzlich I0089 und I0090.
- Label `sicherheit` (Zugriffsgrenze); Angriffsmatrix `Angriffsmatrix-I0093.md` mit S1 bis S6, ein Wächter je Zeile.
