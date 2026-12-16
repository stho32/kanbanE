# ADR-0120: Abhängigkeiten zwischen Aufgaben — zwei Tabellen (`braucht` gerichtet, `verwandt` ungerichtet), eine Zeile je Beziehung mit zwei Sichten, Kreisprüfung durch ebenenweise Suche mit Deckel unter einem Schloss, „wartet auf“ wird beim Lesen abgeleitet, nur Sichtbares wird gezeigt

**Status**: Akzeptiert — die Entscheidungen gelten; drei Fragen an den PO unten mit Empfehlung (ohne Antwort gilt die Empfehlung); die Teile „archiviert“ hängen an I0111 (ADR-0117, `Vorgeschlagen` auf `karte/111`) · Nachzug 2026-12-17: N2a/N2b (Entscheidungen des Baus) · Nachzug 2026-12-16: N2 (Schreibplatz) `Vorgeschlagen`, bis die Messprobe grün ist; die Fragen 1–3 sind vom PO entschieden (N0)
**Datum**: 2026-12-15 · **Nachgezogen**: 2026-12-16 (Lauf 109-architekt-2, Abschnitt „Nachzug 2026-12-16“ unten; die ursprünglichen Festlegungen bleiben stehen, der Nachzug nennt je Punkt, was er ersetzt)
**Entscheider**: Claude (autonom, architekt, Auftrag Director, Karte #109, Lauf 109-architekt-1)
**Kontext-Anforderung**: — (WBS I0109 Abhängigkeiten, D0011; Vision Leitplanke 3 „Abhängigkeiten als eigene Beziehung“; Betreiber 2026-11-30 wörtlich: „Vorgänger sowie unbestimmte Verknüpfungen: Relates To, Depends On und Required By-Abhängigkeiten müssen eingegeben und verwaltet werden können“)
**Erprobt durch**: — (Bestand an `karte/109` = `main` a4308541 gelesen, nichts gebaut; die Messungen aus „Pre-Mortem“ sind als Vorschläge für Proben formuliert)
**Ergänzt**: 0048 (Entscheidung 3-A Elementwege, Festlegung 4 ohne Versionssprung für eigene Beziehungen), 0089 (404-Gleichheit, Differenztest), 0099 (Muster Ablage mit `LoeseAsync` für Archivieren und Löschen), 0100 (Wiederholung ändert nichts)

## Kontext

**Bestand (gelesen, `main` a4308541; höchste Nummern über `main` und alle `karte/*`: ADR-0119 und A00178 auf `karte/74`; Migrationen 0054 `karte/111`, 0055 `karte/107`, 0056 `karte/74` vergeben)**

- Es gibt weder Tabelle noch Weg noch Lesefeld für Abhängigkeiten; `AufgabeLesen` und `Karte` (`Karte.cs`: Zuständige, Signale, Klasse, Labels, Fälligkeit, Herkunft, Fortschritt) kennen nichts davon. Der Vorgänger kanbanD trug „braucht“ als Label `braucht:<n>`; das ist entschieden verworfen (Vorgänger-Herkunft H245; Auftrag: eigene Beziehung über die GUID).
- **Aufgaben liegen auf null, einem oder mehreren Boards** (`dbo.Platz`, `UNIQUE (BoardId, AufgabeId)`; `IX_Platz_Aufgabe (AufgabeId) INCLUDE (BoardId, SpalteId)` besteht seit Migration 0047). Eine Aufgabe ist sichtbar, wenn der Leser mindestens eines ihrer aktiven Boards sieht oder Superadmin ist; nicht sichtbar heißt `404 aufgabe.nicht-gefunden`, byte-gleich zu „gibt es nicht“ (ADR-0089; Differenztest mit Marker). Bearbeiten darf, wer auf mindestens einem sichtbaren, nicht archivierten Board der Aufgabe `bearbeiten` hat (`Bearbeitungsrecht.Gilt`).
- **„Erledigt“ ist je Board** die gesetzte oder, ohne Wahl, die abgeleitete Abschlussspalte (ADR-0085, `Boardberichtsbasis.LiesAsync`; nur dieser Baustein greift auf `dbo.BoardBerichtsbasis` zu, Architekturtest). **„Archiviert“** gibt es für Aufgaben noch nicht; ADR-0117 (`karte/111`) legt `ArchiviertAm` an `dbo.Aufgabe` fest, Plätze bleiben, Lesen bleibt, jeder Schreibweg antwortet `409 aufgabe.archiviert`.
- **Muster zum Weiterbauen**: Elementwege `PUT`/`DELETE /api/aufgaben/{guid}/<menge>/<element>` für Mengen, die mehrere Handelnde ändern (ADR-0048 Entscheidung 3-A; Beispiel `signale`, `Aufgabensignalendpunkt.cs`); eigene Tabelle je Beziehung ohne Versionssprung (Fortschritt ADR-0067, Commits ADR-0092, Reservierung ADR-0099); Ablage mit `LoeseAsync(tx, aufgabeId)` für Archivieren (A00154); endgültiges Löschen verlangt, dass jede abhängige Tabelle in derselben Transaktion zuerst geleert wird (ADR-0100, Architekturtest „jede Löschung von `dbo.Platz` nennt `dbo.AufgabeSchluessel`“).
- **Verwandte Knoten der WBS**: I0092 „Verdeckte Verweise“ (Braucht I0109: X wartet auf Y, Y nur auf einem für `jb` unsichtbaren Board), I0111 (archiviert), I0112 (endgültig löschen), I0097 (duplizieren), I0070 (live), I0038 (nächste Karte ziehen), I0035 (Liste und Filter), I0090 (Sichtbarkeitstest).
- **Grenze der Endpunktbeschreibung** (ADR-0090/0098 Nr. 9): Kurzform ≤ 24 576 B (Schwelle 22 118), Vollform ≤ 49 152 B, nie angehoben. Letzte Messung in den Laufberichten: Kurzform 13 029 B, Vollform 37 472 B; ein Weg kostet rund 100 B (Kurz) und 300 B (Voll).

**Qualitätsszenarien, die den Schnitt treiben**

1. **Nie ein Kreis** — A braucht B, B braucht C: `C braucht A` wird mit 409 abgewiesen; zwanzig gleichzeitige Aufrufe, deren Kanten zusammen einen Kreis schließen würden, lassen nach ihrem Ende höchstens eine Kante des Kreises stehen; ein Volldurchlauf des Graphen findet keinen Kreis (Maß: 0 Kreise in 100 Wiederholungen).
2. **Heißer Pfad bleibt heiß** — Board mit einer Abschlussspalte von 10 000 Karten, Kartenseite mit 51 Karten, jede mit 20 Vorgängern: das Ableiten von „wartet auf“ kostet eine Anweisung mehr und liest höchstens `51 × 20 × Plätze des Vorgängers` Zeilen, unabhängig von der Spaltengröße (Leitplanke 12: Board in unter 1 s).
3. **Nichts verraten** — wer B nicht sehen darf, sieht in A weder Nummer, Titel, Zahl noch Marker von B; die Ausgabe ist byte-gleich zu einer Welt ohne diese Kante (ADR-0089, Differenztest); die Kreisabweisung nennt nie einen Pfad.
4. **Agent wiederholt** — dasselbe `PUT` oder `DELETE` zweimal: Zustand, Historie und Meldungen wie nach dem ersten; ein Agent mit Key setzt Vorgänger ohne Sitzung.
5. **Kreisprüfung ist begrenzt** — eine Raute-Kette von 30 Stufen (2³⁰ Pfade, 61 Aufgaben) wird in unter 1 s geprüft; die Arbeit ist durch einen Deckel begrenzt, nicht durch die Größe des Graphen.
6. **Ein Fenster, das vor B erledigt war, lügt nicht** — nach dem Bewegen von B in die Abschlussspalte zeigt das nächste Lesen von A kein „wartet auf“ B mehr.

**Kräfte**: das Fertig-Kriterium ist wörtlich (Kreis abgewiesen; „wartet auf“ mit Nummer an Karte und Fenster, solange B weder erledigt noch archiviert ist); Gegenrichtung und ungerichtete Verknüpfung kamen mit dem Betreiberauftrag 2026-11-30 dazu; „erledigt“ gehört den Boards, „archiviert“ der Aufgabe, die Beziehung gehört keinem von beiden.

## Begriffe (gemeinsame Bedeutung)

| Wort | Bedeutung |
|---|---|
| **braucht** (Depends On, Vorgänger) | gerichtet: „A braucht B“, B ist Vorgänger von A; A **wartet auf** B, solange B offen ist |
| **gebraucht von** (Required By) | dieselbe Zeile aus Sicht von B; keine eigene Beziehung, keine eigenen Schreibwege |
| **verwandt** (Relates To) | ungerichtet, symmetrisch, ohne Wirkung: kein Kreis, kein Warten |
| **offen** (für „wartet auf“) | B ist nicht archiviert und nicht erledigt; **erledigt** heißt: B liegt auf mindestens einem aktiven Board und auf **jedem** aktiven Board in der wirksamen Erledigt-Spalte (Frage 1) |
| **Gegenstück** | die jeweils andere Aufgabe einer Beziehung |

## Optionen

### Entscheidung 1 — Datenmodell

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Zwei Tabellen**: `dbo.AufgabeBraucht (AufgabeId, VorgaengerId)` und `dbo.AufgabeVerwandt (NiedrigId, HochId)` mit `CHECK (NiedrigId < HochId)`. Gewählt | jede Tabelle trägt genau die Regeln ihrer Art im Schema (`AufgabeId <> VorgaengerId`; kanonische Reihenfolge, Eindeutigkeit der ungerichteten Kante); Kreisprüfung und „wartet auf“ lesen nur `AufgabeBraucht`; ein Schreiber, zwei Löschstellen | zwei Tabellen, zwei Stellen im Löschen und im Architekturtest |
| B | Eine Tabelle `dbo.AufgabeBeziehung (Art, VonId, NachId)` | eine Löschstelle; ein Lesen für alle Sichten | Regeln hängen an `Art` (zwei `CHECK` mit Fallunterscheidung), jeder Lesepfad filtert auf `Art` (gefilterte Indizes), Kreisprüfung liest eine gemischte Tabelle |
| C | Kanten als Feld der Aufgabe (`PATCH {braucht: [guid]}` mit Version) | wörtlich „ein Feld wie Labels“ | die Gegenrichtung wäre eine Aufgabe, deren Version ein Fremder ändert (falsche 409 beim Titel); Mengen, die mehrere Handelnde unabhängig ändern, gehören nach ADR-0048 in Elementwege; Kreisprüfung im Aufgaben-`PATCH` vermischt zwei Aggregate |
| D | Label `braucht:<n>` | — | verworfen durch den Auftrag (H245): zeigt auf eine Nummer statt auf die GUID, Nummer änderbar (I0042), keine Gegenrichtung, kein Schema |

**Festlegung A.** Beide Tabellen: Fremdschlüssel auf `dbo.Aufgabe (Id)` **ohne Kaskade** (das Löschen räumt ausdrücklich ab, Entscheidung 8); Primärschlüssel über beide Spalten; `AufgabeBraucht` zusätzlich `IX_AufgabeBraucht_Vorgaenger (VorgaengerId, AufgabeId)` für die Gegenrichtung und `CK (AufgabeId <> VorgaengerId)`; `AufgabeVerwandt` zusätzlich `IX_AufgabeVerwandt_Hoch (HochId, NiedrigId)`. **Die Reihenfolge der ungerichteten Kante bestimmt SQL, nicht .NET**: `uniqueidentifier` ordnet in SQL Server nach der letzten Byte-Gruppe zuerst, `Guid.CompareTo` anders; die Anweisung ordnet selbst (`CASE WHEN @A < @B …`), sonst weist der `CHECK` einen Teil der Kanten ab (Rücklese-Probe: 100 zufällige GUID-Paare in beiden Richtungen, Gelerntes „Identität durch das Speicherformat rundlaufen lassen“). Keine Spalte mit Zeit oder Person: wer und wann steht in der Historie (Entscheidung 7). Eine Migration (`0057`, Nummer beim Bau gegen `main` und alle `karte/*` prüfen), idempotent.

### Entscheidung 2 — Kreisprüfung

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | **Rekursiver CTE** von B über `AufgabeBraucht` bis A | eine Anweisung | zählt **Pfade**, nicht Aufgaben: die Raute-Kette aus Szenario 5 erzeugt 2³⁰ Zeilen (SQL Server erlaubt in der Rekursion kein `DISTINCT`); `MAXRECURSION` fängt nur die Tiefe |
| **B** | **Ebenenweise Suche mit Besucht-Menge und Deckel**: von B die Vorgänger Ebene für Ebene holen, jede Aufgabe einmal, Abbruch bei Fund von A (Kreis), bei leerer Ebene (frei) oder beim Deckel; Deckel **2 000 besuchte Aufgaben und 100 Ebenen**; Überschreiten → `409 abhaengigkeit.zu-verzweigt`, nie stilles „frei“. Gewählt | Arbeit ≤ Deckel, unabhängig von der Pfadzahl; ein SQL-Stapel mit Tabellenvariablen oder eine Anweisung je Ebene (höchstens 100); einfach zu zählen (Gelerntes „Grenzen, die Arbeit begrenzen“: Messen und Buchen in einer Funktion) | eine riesige Vorgängerkette wird abgewiesen statt geprüft (akzeptiert: 2 000 erreichbare Vorgänger einer Aufgabe sind kein Projektplan, sondern ein Fehler) |
| C | Hüllentabelle (alle erreichbaren Paare gepflegt) | Prüfung ein Index-Lookup | Schreibverstärkung bei jeder Kante und bei jedem Entfernen (Neuaufbau); die Pflege der Hülle ist selbst der Kreis-Wettlauf |
| D | Kein Prüfen beim Schreiben, Kreis beim Lesen erkennen | billig | verletzt das Kriterium („wird abgewiesen“) |

**Festlegung B.** Geprüft wird nur das **Setzen von `braucht`** (Entfernen und `verwandt` können keinen Kreis schließen). `A braucht A` ist ein Formfehler an der Tür (`400 abhaengigkeit.selbst`, vor der Datenbank). Gesucht wird von B aus **über alle Kanten, auch über Aufgaben, die der Aufrufer nicht sieht** — die Invariante gilt global. Die Abweisung heißt `409 abhaengigkeit.kreis` und nennt **nie** Pfad, Zwischenaufgabe, Nummer oder Titel (Frage 2). Der Deckel steht als Konstante im Baustein (`Kreispruefung.HoechsteBesuchte`, `HoechsteEbenen`) und im Protokoll bei jedem Abbruch.

### Entscheidung 3 — Wettlauf zweier Kanten, die zusammen einen Kreis schließen

Gegenbeispiel zur Intuition: Bestehen `Y → … → U` und `V → … → X` (jeweils „braucht“-Ketten), schließen die gleichzeitigen Kanten `X braucht Y` und `U braucht V` einen Kreis, obwohl sie **keinen Endpunkt teilen**; jede Prüfung sieht die Kante der anderen nicht.

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | Zeilensperren (`UPDLOCK`) auf den Aufgabenzeilen beider Enden, aufsteigend | Muster des Hauses (ADR-0098) | **schützt nicht**: die Beispielkanten teilen keine Zeile; nur der Zweierkreis wäre sicher |
| **B** | **Ein Schloss für alle Schreibwege der Abhängigkeiten**: eine Wächterzeile `dbo.AbhaengigkeitSperre (Id = 1)` mit `UPDLOCK` in der Transaktion, nach den billigen Abweisungen (Form, 404, 403, 404 des Gegenstücks) und vor Obergrenzen, Kreisprüfung und Einfügen. Gewählt | schließt Kreis- und Obergrenzen-Wettlauf mit einer Regel; die Datenbank entscheidet, keine Anwendungsuhr; mit Haken zwischen Prüfung und Einfügen deterministisch prüfbar | alle Schreiber der Instanz laufen nacheinander (eine Prüfung ≤ Deckel, Größenordnung 10 ms; reicht für rund 100 Schreiber/s, Szenario: Agenten setzen einige je Minute) |
| C | `SERIALIZABLE` mit Wiederholung bei Verklemmung (1205) | kein globales Schloss | Bereichssperren auf beiden Tabellen, Verklemmung als Normalfall, Wiederholung ohne Obergrenze; Test trifft die Lücke nur zufällig |
| D | Nachprüfen nach dem Einfügen und zurückrollen | optimistisch | zwei Wettläufer können beide zurückrollen oder beide bleiben (gleiche Lücke eine Ebene höher) |

**Festlegung B.** Das Schloss nehmen **alle vier** Schreibwege (auch `verwandt`, auch Entfernen): ein Schloss, eine Regel, eine Probe. Die Wächterzeile entsteht in der Migration. Die Abnahme ist deterministisch (Gelerntes „Prüfen-dann-Handeln“): ein Haken zwischen Kreisprüfung und `INSERT`, in dessen Lücke ein zweiter Aufruf mit der schließenden Gegenkante läuft — genau einer gewinnt, der andere bekommt 409, im Graphen steht kein Kreis; dazu zwanzig Threads, die zufällig Kanten einer Kette von 20 Aufgaben in beide Richtungen setzen, Volldurchlauf danach.

### Entscheidung 4 — Schreibwege, Rechte, Sichtbarkeit

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Elementwege nur für die schreibbare Richtung**: `PUT`/`DELETE /api/aufgaben/{guid}/braucht/{vorgaenger}` und `…/verwandt/{andere}`, `{guid}` ist der **Wartende** (bei `verwandt` der Aufgaben-Anker des Aufrufers); „gebraucht von“ ist nur Lesesicht, ihr Eingeben im Fenster von B ruft den Weg von A mit vertauschten Rollen. Gewählt | vier Wege (rund 400 B Kurzform, 1 200 B Vollform — die Grenzen bleiben); ein Rechtsfall; Muster Signale | wer in B eingibt, braucht `bearbeiten` an A (die Oberfläche meldet 403 verständlich) |
| B | Sechs Wege (zusätzlich `PUT/DELETE …/gebraucht-von/{nachfolger}`) | Gegenrichtung als eigener Weg | doppelte Wege für dieselbe Zeile, zwei Rechtsfälle, +600 B Vollform; wer in B schreibt, ändert die Wartelage von A — nach den Rechten an B? |
| C | `PATCH /api/aufgaben/{guid}` mit `braucht`/`verwandt`-Listen | ein Weg | siehe Entscheidung 1 C: Liste ersetzen hat das Rennen zweier Agenten, die Version springt für Fremde |

**Festlegung A.** Wirkung `aufgabe`, Stufe `bearbeiten`, `.AuchMitKey()`; **kein Körper** (`Leerkoerper`, 16 KiB vor dem Puffern, `413 anfrage.zu-gross`; Grenzprobe fürs Gate je Weg: `Content-Length: 16385` und chunked 1 MiB). **Das Recht gilt an der Aufgabe, deren Wartelage sich ändert** (A bei `braucht`; bei `verwandt` die Aufgabe des Pfades): `Bearbeitungsrecht.Gilt(A)`. Das Gegenstück muss der Aufrufer **sehen** (`Aufgabensichtbarkeit`), bearbeiten muss er es nicht — ein Fremder soll B weder blockieren noch freigeben können, nur A binden, an dem er ohnehin schreibt. Reihenfolge der Abweisungen: 401 → Form der GUIDs (400 `aufgabe.ungueltig`) → `A = B` (400 `abhaengigkeit.selbst`, nur `braucht`) → Körper → Transaktion: **A sichtbar (404) → Recht an A (403) → Gegenstück sichtbar (404, byte-gleich zu „gibt es nicht“) → A archiviert (409 `aufgabe.archiviert`, ab I0111)** → Schloss → Obergrenzen (409) → Kreis (409) → Einfügen. Ein Eingeladener bekommt damit auf jedem Weg 403, unabhängig vom Gegenstück (Allquantor-Test ADR-0088). Antwort `200` mit der Leseantwort von A (wie Signale); ein wiederholtes `PUT` und ein `DELETE` einer nicht vorhandenen Kante antworten `200` mit demselben Stand, ohne zu schreiben (Szenario 4). **Kein Versionssprung** an A oder B (ADR-0048 Festlegung 4): ein offenes Fenster mit Titelentwurf bleibt gültig. Ein Agent im Namen einer Person (`X-KanbanE-Wer`, ADR-0072) setzt die Historie unter dieser Person; Agenten dürfen Abhängigkeiten setzen (die Sperre aus ADR-0101 betrifft Board-Einstellungen, nicht Aufgaben).

**Obergrenzen** (je Aufgabe, 409, im selben Schloss gezählt): `braucht` ≤ 20 (`abhaengigkeit.zu-viele`), `gebrauchtVon` ≤ 200 (`abhaengigkeit.ziel-voll`, gemeldet an den Setzer von A), `verwandt` ≤ 50 je Seite (`zu-viele` bzw. `ziel-voll`). Begründung: 20 Vorgänger sind im Fenster lesbar und ein Deckel für die Kartenabfrage (51 × 20); 200 Nachfolger begrenzen die Meldungen eines Zustandswechsels von B; die Zahlen stehen als Konstanten und im Protokoll, nicht in der Beschreibung. Mit Spannenprobe (genau Grenze erlaubt, Grenze + 1 abgewiesen, Obergrenze nicht still ignoriert).

### Entscheidung 5 — „wartet auf“

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Beim Lesen abgeleitet**: aus den Kanten von A, dem Platzstand des Vorgängers und der Erledigt-Spalte je Board (`Wartesicht.Offen` als SQL-Fragment, das die Berichtsbasis und — ab I0111 — `Aufgabenzustand.Offen` aufruft), eine Anweisung je Kartenseite bzw. je Fenster. Gewählt | eine Wahrheit; B bewegen, archivieren, löschen und „Erledigt heißt“ ändern **ohne** Code in diesen Bausteinen; Arbeit ∝ Kanten der gezeigten Karten, nie ∝ Spaltengröße (`IX_Platz_Aufgabe`) | jeder Lesepfad, der „wartet“ zeigt, ruft das Fragment (Architekturtest: genau ein Text) |
| B | Gespeichertes Flag `Wartet` an A, von Ereignissen nachgezogen | Lesen ist ein Feld | zweite Wahrheit; jede Bewegung nach „Erledigt“ muss die Nachfolger schreiben (der Boards-Baustein kennt Abhängigkeiten, Zyklus der Bausteine, ADR-0054); „Erledigt heißt“ ändern verlangt Neuberechnung aller Nachfolger |
| C | Beim Bewegen von B die Nachfolger mit-lesen und melden, nichts speichern | Weckruf gleich | ändert `KarteBewegen`, `Spalten`, `Berichtsbasis`, I0111 und I0112 gleichzeitig; Boards dürfen Aufgaben-Abhängigkeiten nicht kennen (Richtung der Bausteine) |

**Festlegung A.** Ein **Vorgänger ist offen**, wenn er nicht archiviert ist (nur ab I0111) und nicht erledigt; erledigt heißt: mindestens ein Platz auf einem aktiven Board und **kein** Platz auf einem aktiven Board außerhalb der wirksamen Erledigt-Spalte dieses Boards (Frage 1; ein Vorgänger ohne Platz — Aufgabe ohne Board oder alle Boards gelöscht/archiviert — gilt als **nicht erledigt**, Frage 1b). Der Zustand ist **vom Leser unabhängig** (er rechnet über alle Plätze, nicht nur über die sichtbaren); die Leseantwort zeigt nur, ob eine sichtbare Kante wartet, nie, warum. A selbst muss weder offen noch erledigt sein: das Fertig-Kriterium nennt nur B. Die Lesewerte: `GET /api/aufgaben/{guid}` bekommt `abhaengigkeiten: {braucht: [{aufgabe, kreis, nummer, titel, wartet}], gebrauchtVon: […], verwandt: […]}` (nur sichtbare Gegenstücke, Reihenfolge Kreis, Nummer; additiv, Version unverändert); die Karte (`Karte.cs`) bekommt `Kartenwartet(Anzahl, Erste: [Aufgabennummer], höchstens 3)`, **ohne Titel** (die Karte hat keinen Platz; Fremdtext bleibt im Fenster, X00013), gefüllt durch **eine** Abfrage je Seite für alle Karten der Seite. Eine Aufgabe ohne Nummer (ohne Board) erscheint als Kante nur im Fenster mit Titel. Nach I0111 entfällt das Warten auf eine archivierte Aufgabe durch eine Zeile im Fragment; vor I0111 ist dieser Zweig ein roter Test der Folgekarte (Entscheidung 9).

### Entscheidung 6 — Sichtbarkeit der Gegenstücke und das Orakel der Kreisabweisung

- **Gegenstücke nur, wenn sichtbar.** In `braucht`, `gebrauchtVon` und `verwandt` stehen nur Aufgaben, die der Leser nach `Aufgabensichtbarkeit` sehen darf; Zahl, Nummer, Titel und Marker einer unsichtbaren Aufgabe tauchen nirgends auf, auch nicht in `wartetAuf` der Karte. Der Differenztest (ADR-0089) deckt die Kante ab. **I0092** („Verdeckte Verweise“: Nummer ohne Titel für ein unsichtbares Y) ist die **ausdrückliche Ausnahme** und braucht eine eigene Zeile in der Liste der bewussten Ausnahmen (Frage 2); bis dahin gilt „nicht sichtbar, nicht gezeigt“.
- **Das Orakel der Kreisabweisung** — „zwischen diesen zwei Aufgaben gibt es einen Weg, auch über Unsichtbares“ — verrät ein Bit über fremde Aufgaben. Es lässt sich nicht vermeiden, ohne die Invariante aufzugeben; es bleibt auf **ein Bit zwischen zwei Aufgaben, die der Aufrufer sieht und von denen er an einer bearbeitet**, begrenzt und nennt nie Pfad oder Länge (Frage 2). Die Angriffsmatrix prüft: Antwort byte-gleich für einen Kreis über Unsichtbares und einen über Sichtbares; kein Pfad, keine Nummer, kein Titel im Text.

### Entscheidung 7 — Historie und Ereignisse

Je geänderter Kante **eine** Historienzeile an der Aufgabe des Pfades: `aufgabe.braucht` / `aufgabe.braucht-entfernt` mit `vorgaengerId`, `aufgabe.verwandt` / `aufgabe.verwandt-entfernt` mit `andereId` (Ids, nie Nummern, Betreiber-Regel 2026-12-02), handelnde Person und Benutzer wie in ADR-0072; ein wiederholter Aufruf schreibt nichts. Nach dem Commit einmal je Board `aufgabe.geaendert` für **beide** Aufgaben (A auf allen Boards von A, B auf allen Boards von B, doppelte Boards einmal): Fenster und Karte lesen nach (A: „wartet auf“, B: „gebraucht von“). Eine Meldung nennt weiter nur Aufgabe und Board, nie das Gegenstück. **Zustandswechsel des Vorgängers** (B in die Abschlussspalte bewegt, archiviert, gelöscht, „Erledigt heißt“ geändert) melden die Nachfolger **nicht** in dieser Karte: Entscheidung 5 A macht das Lesen richtig; Fenster und Sicht lesen beim Öffnen und bei jedem `aufgabe.geaendert` ihrer eigenen Aufgabe nach. Die Folgekarte „Weckruf der abgeleiteten Wechsel“ (Vorschlag im Bericht) ergänzt einen Abonnenten am Ereignisverteiler (heute ohne Abonnentenschnittstelle, A00080), der aus `aufgabe.bewegt`/`archiviert`/`geloescht` die Nachfolger (≤ 200) nachschlägt und je Board `aufgabe.geaendert` meldet.

### Entscheidung 8 — Löschen, Archivieren, Kopieren

- **Endgültig löschen (I0112)**: `Abhaengigkeitsablage.LoeseAlleAsync(tx, aufgabeId)` löscht in derselben Transaktion alle Zeilen beider Richtungen beider Tabellen **vor** der Aufgabe und liefert die betroffenen Gegenstücke für die Meldungen (Muster `Reservierungsablage.LoeseAsync`); ein Architekturtest verlangt: jede Löschung von `dbo.Aufgabe` nennt `dbo.AufgabeBraucht` und `dbo.AufgabeVerwandt`, und nur das Topic schreibt beide Tabellen. Ohne Kaskade, weil ein gemeinsamer Weg ohnehin die Meldungen verlangt und zwei Kaskadenpfade derselben Tabelle auf dieselbe Elternzeile in SQL Server nicht zulässig sind (Annahme, billig zu prüfen; die Entscheidung hängt nicht daran).
- **Archivieren (I0111)**: Kanten bleiben unberührt (Zurückholen stellt den Zustand wieder her); eine archivierte Aufgabe als **Wartende** ist schreibgesperrt (`409 aufgabe.archiviert`), als **Vorgänger** beendet sie das Warten (Entscheidung 5), ihre Kante bleibt lesbar (ADR-0117: „Verweise müssen auf eine archivierte Aufgabe zeigen können“); eine Kante zu einem bereits archivierten Vorgänger darf gesetzt werden (sie wartet nicht).
- **Duplizieren (I0097)**: die Kopie hat **keine** Kanten (das Kriterium nennt sie nicht; Kanten an der Kopie wären eine zweite Wahrheit). **Board duplizieren** kopiert keine Aufgaben (ADR-0066); **Board löschen/archivieren** lässt Kanten stehen (Plätze verschwinden, der Vorgänger kann „ohne Platz“ nicht erledigt sein, Frage 1b). **Teilaufgabe ausgliedern** legt keine Kante an. **Anlegen mit `key` (I0039)** nimmt keine Kanten mit: Setzen ist selbst idempotent, ein Agent legt an und setzt danach.

### Entscheidung 9 — Schnitt in Bausteine und Karten

Ein Baustein `KanbanE.BL/Aufgaben/Abhaengigkeiten` (A00179) als Kind von A00031, Muster A00154: Ablage, Kreisprüfung (rein, gegen eine schmale Kantennaht testbar), vier Interactors (zwei je Art), ein Leser `Abhaengigkeitensicht` (Fenster) und `Kartenwartet` (Seite); Host-Adapter dünn. Abhängigkeiten **nach außen**: `PlatzRepository`, `Boardberichtsbasis` (Fragment), `Rechte`, `Ereignisse`, `Aufgabensichtbarkeit` — keine Rückrichtung; kein anderer Baustein kennt die Tabellen außer über `LoeseAlleAsync` (ADR-0054, R6). Zuschnitt in **drei Karten** (Bericht, „Vorschläge“).

## Entscheidung

Zwei Tabellen (`AufgabeBraucht`, `AufgabeVerwandt`) ohne Kaskade, kanonische ungerichtete Kante durch SQL; vier Elementwege am Wartenden, Recht `bearbeiten` an der Aufgabe des Pfades, Gegenstück muss sichtbar sein, 404 byte-gleich, kein Versionssprung; ein Schloss (Wächterzeile) für alle Schreibwege; Kreisprüfung ebenenweise mit Deckel 2 000 / 100, Obergrenzen 20 / 200 / 50; „wartet auf“ beim Lesen aus Platzstand und Erledigt-Spalte abgeleitet (ein Fragment, kein Flag); nur sichtbare Gegenstücke, Kreisabweisung ohne Pfad; Historie je Kante, Meldung `aufgabe.geaendert` für beide Aufgaben; Löschen durch Ablage-Operation in der Transaktion des Löschens, Duplizieren ohne Kanten.

## Konsequenzen

- **Positiv**: das Fertig-Kriterium ist ohne Eingriff in `KarteBewegen`, Spalten, Berichtsbasis erfüllbar; die Kante kann nie einen Kreis schließen, auch nicht im Wettlauf; kein Versionskonflikt an Fremden; I0092, I0111, I0112, I0097, I0038 finden definierte Haken.
- **Negativ (akzeptiert)**: ein globales Schloss für Schreiber; eine zu verzweigte Kette wird abgewiesen (Deckel); ein offenes Fenster und eine offene Sicht zeigen den abgeleiteten Wechsel von B erst beim nächsten Lesen (Folgekarte Weckruf); „erledigt auf allen Boards“ kann ein Warten ohne Ende erzeugen, wenn ein zweites Board die Aufgabe nie bewegt (Frage 1; Ausweg: Kante entfernen, Aufgabe archivieren).
- **Durchsetzung** (Makro): Architekturtest „nur `Aufgaben/Abhaengigkeiten` schreibt `dbo.AufgabeBraucht`/`AufgabeVerwandt`“; Architekturtest „jede Löschung von `dbo.Aufgabe` nennt beide Tabellen“; Architekturtest „genau ein Text für ‚Vorgänger offen‘“ (`Wartesicht`); die Schemaregel (Verweise per Primärschlüssel, ADR-0049) trifft zu — beide Tabellen verweisen per Id; Sichtbarkeitstest S1–S6 um die Kante erweitert (Marker im Titel von B, Leser ohne B, Differenz byte-gleich, Superadmin sieht beide).
- **Betrieb**: keine Konfiguration, keine neue Umgebung; Migration beim Start, idempotent. Fehlerpfad: Codes oben, Datenbankfehler 500 mit Protokollzeile ohne Titel (Aufgabe-Id, Gegenstück-Id, Ergebnis, besuchte Zahl). Beobachtbar: Zähler der Abbrüche `zu-verzweigt`, der `kreis`-Abweisungen, Wartezeit am Schloss (Warnung ab 250 ms).
- **Endpunktbeschreibung**: vier Wege, Zusammenfassung ≤ 170 Zeichen, Fehlercodes in `openapi.json`; der Bau meldet die gemessene Größe vorher → nachher (Erwartung Kurzform 13 029 → ≈ 13 430 B, Vollform 37 472 → ≈ 38 670 B); keine Grenze wird angehoben.
- **Angriffsmatrix nötig** (Label `sicherheit`, security-reviewer vor dem Bau): neue Schreibwege mit Sichtbarkeits- und Rechtegrenze, Kreis-Orakel, Wettlauf, GUID im Pfad, Meldungen an fremde Boards, Obergrenzen als Speichergrenze.
- **Oberfläche betroffen**: ja. Artboard nötig: D0011 (Abschnitt „Abhängigkeiten“ im Aufgabenfenster, Empfehlung als Teil der Ansicht `details`, keine neue Ansicht, damit `Ansichtenliste` unberührt bleibt) und D0007 (Zeichen „wartet auf #n“ an der Karte). Beide Artboards kennen es heute nicht (gelesen: kein Treffer).

## Pre-Mortem

1. **Die Kreisprüfung weist Gutes ab oder lässt Böses durch.** Früh-Indikator: Protokollzähler `zu-verzweigt` > 0 in einem Monat oder ein gefundener Kreis im Volldurchlauf der Testwelt. Gegenmaßnahme vor dem Bau: Raute-Test (30 Stufen) und Zufallstest (20 Threads, 100 Läufe) in der Abnahme; Deckel als Konstante mit Test auf beiden Seiten (2 000 genau erlaubt, 2 001 abgewiesen; 100 Ebenen genau, 101 abgewiesen).
2. **Das Board wird langsam.** Früh-Indikator: Kartenseite mit 51 Karten × 20 Vorgängern wird mit der Größe der Abschlussspalte langsamer (Plan: nein, `IX_Platz_Aufgabe`). Gegenmaßnahme: Probe als **Vorschlag 1** (Wegwerf-Datenbank, Zähler der gelesenen Zeilen statt Wanduhr); fällt sie durch, greift Variante B der Entscheidung 5 über eine eigene ADR.
3. **Menschen deuten „erledigt“ anders** (zwei Boards, eines steht still). Früh-Indikator: Fragen „warum wartet #7 noch, #3 ist doch erledigt“. Gegenmaßnahme: Frage 1 an den PO vor dem Bau; der gestalter wählt einen Wortlaut, der den Zustand des Vorgängers ohne Boardnamen nennt.
4. **Das Fenster lügt nach dem Bewegen von B** (kein Weckruf). Früh-Indikator: Nutzermeldung „Fenster zeigt noch ‚wartet auf‘“. Gegenmaßnahme: Fenster liest beim Öffnen und bei `aufgabe.geaendert` der eigenen Aufgabe nach; Folgekarte Weckruf vor der Abnahme durch den Betreiber.

## Fragen an den PO — mit Empfehlung (ohne Antwort gilt die Empfehlung)

1. **Wann gilt eine Aufgabe auf mehreren Boards als erledigt?** (a) auf **jedem** aktiven Board in der Erledigt-Spalte — Empfehlung: ein Nachfolger startet nicht, solange irgendein Team an B noch arbeitet; (b) auf **mindestens einem** Board — früher frei, aber ein Team kann das andere freigeben. 1b: Ein Vorgänger ohne Platz auf einem aktiven Board gilt als **nicht erledigt** (Empfehlung; der Nachfolger wartet, bis B archiviert oder die Kante entfernt wird).
2. **Darf die Kreisabweisung ein Bit über Unsichtbares verraten** („es gibt einen Weg A → … → C“), und darf I0092 später die Nummer eines unsichtbaren Vorgängers zeigen (neue Ausnahme in der festen Liste, A00144)? Empfehlung: das Bit ja (nicht vermeidbar, ohne die Invariante aufzugeben), ohne Pfad und ohne Länge; die Nummer unsichtbarer Vorgänger erst mit I0092 und nur als Zahl, nie Titel oder Board.
3. **Soll „Nächste Karte ziehen“ (I0038) wartende Karten überspringen?** Empfehlung: ja für Agenten, mit einem Filter `wartet=ja|nein` in der Aufgabenliste (Gleichheitsfilter der Positivliste ADR-0097) — Folgeknoten, nicht Teil von I0109; „wartet auf“ ist hier nur Anzeige und sperrt weder Bewegen noch Reservieren.

## Nachzug 2026-12-16 (Lauf 109-architekt-2) — nach PO-Antworten und Angriffsmatrix

Anlass: PO-Antworten (1)–(11) vom 2026-12-15/16 (`AI-Team/po-entscheidungen.md` Z. 576–588), Angriffsmatrix I0109 (`Dokumentation/Sicherheit/Angriffsmatrix-I0109.md`, Entscheidungen E-A bis E-G, Muss Z63), Bericht 109-security-reviewer-1, Frage des planers (109-planer-1). Nichts oben ist umgeschrieben; wo der Nachzug etwas ersetzt, steht „ersetzt“. Nummern bleiben (ADR-0120, A00179, Migration 0057).

### N0 — Antworten des PO auf die drei Fragen (Stand 2026-12-15/16)

| Frage | Antwort des PO | Gegen die Empfehlung oben |
|---|---|---|
| 1 / 1b erledigt auf mehreren Boards | auf **jedem** aktiven Board in der Erledigt-Spalte; Vorgänger ohne Platz **nicht erledigt**; fester Hilfesatz am Abschnitt, nie je Eintrag (Z. 576–577) | gleich |
| 2 Bit der Kreisabweisung | **ja, genau ein Bit**, ohne Pfad und Länge, byte-gleich über Sichtbares und Unsichtbares; Meldung nennt die zwei vom Aufrufer genannten Nummern (Z. 578) | gleich, Meldung präzisiert (N1) |
| 2b Nummer unsichtbarer Vorgänger | erst mit I0092, nur die Zahl; bis dahin „nicht sichtbar, nicht gezeigt“, auch nicht in `wartet` der Karte (Z. 579) | gleich |
| 3 Überspringen in „Nächste Karte ziehen“ | **ja für jeden Aufrufer** des Weges `ziehen`, nicht nur Agenten; Filter `wartet=ja|nein`; Bewegen und Reservieren nie gesperrt (Z. 580) | **weicht ab** (Empfehlung: nur Agenten) |
| (11) Filter und Ziehen | zählen **nur Sichtbares**, eine Regel für Karte, Fenster, Filter und Ziehen; kein zweites Bit (Z. 588) | folgt aus 2, 2b, 3 |

Folge für Entscheidung 5: „wartet“ ist für einen Aufrufer genau das, was die Karte ihm zeigt. Der Zustand von B bleibt vom Leser unabhängig abgeleitet (Platzstand aller Plätze); gezeigt und für Filter und Ziehen gezählt wird je Leser nur, was er sehen darf.

### N1 — Festlegung B (Kreismeldung): ersetzt „nennt nie … Nummer“

Entscheidung 2, Festlegung B und Entscheidung 6 sagen, die Abweisung nenne „nie Pfad, Zwischenaufgabe, Nummer oder Titel“. Nach PO (2) und (8) gilt:

- Die Kreismeldung (409 `abhaengigkeit.kreis`) nennt **genau die zwei Aufgaben, die der Aufrufer selbst angegeben hat** (die Wartende `A` im Pfad, das Gegenstück `B`), in Nummernform „#<B> braucht schon (direkt oder über andere Aufgaben) #<A>. Das ergäbe einen Kreis.“ (PO (8) wörtlich). **Nie** Pfad, Länge, Zwischenaufgabe, dritte Nummer oder Titel.
- **Byte-gleich** über Sichtbares und Unsichtbares: Status, Kopfzeilen (ohne `Date`), Körper und Länge hängen nur von `(A, B)` ab, nie vom Weg dazwischen (Probe: Matrix Z41 gegen Z40, auch mit fünf unsichtbaren Zwischenaufgaben).
- Beide Aufgaben sieht der Aufrufer (Abweisungsreihenfolge: 404 vor Recht vor Kreis), an `A` darf er bearbeiten; die zwei Nummern verraten also nichts, was er nicht schon sieht. Die Nummern setzt die Oberfläche aus der Auswahl des Nutzers (Matrix Z91, nie aus dem Fehlerkörper); ein Server-Text mit Nummern nennt nur diese zwei.
- Hingenommen ist damit **Bit 1** (siehe N4); alles darüber hinaus ist ein Befund.

### N2 — Neue Entscheidung 10: Schreibplatz vor der Verbindung, Prüfung und Schreiben als ein Stapel (Muss Z63)

**Befund (Matrix Z63, am Bestandsweg gemessen, Ablage des security-reviewers).** Entscheidung 3 B nimmt das Schloss über `UPDLOCK` auf der Wächterzeile **in der Transaktion**: jeder Wartende hält dabei eine geöffnete SQL-Verbindung. Der Pool hat 100. Gemessen an der gleichen Klasse (wartende Schreiber an einer von außen gehaltenen Zeile): 60 gleichzeitige `PUT` → `GET /api/boards/entwicklung` 0,0 s; **150** gleichzeitige `PUT` → derselbe Lesepfad **14,1 s** (Pool leer, danach 150 × 200 nach ≈ 20 s). Das Schloss ist **global**; ein einziges Konto mit `bearbeiten` genügt, und die Haltezeit wächst mit der Kettenlänge (bis 100 Rundreisen bei Anweisung je Ebene). Das verletzt Qualitätsszenario 2 (Board in unter 1 s, Leitplanke 12) für alle Nutzer. Belegt: `dialog` (Matrix) und gemessen; der Entwurf unten ist noch nicht gebaut.

**Optionen**

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | Bestand: `UPDLOCK` auf der Wächterzeile, jeder Aufruf wartet mit offener Verbindung | eine Regel, schon entschieden | Pool-Erschöpfung durch Wartende, gemessen 14,1 s für alle Lesepfade; verworfen |
| **B** | **In-Prozess-Schreibplatz (`SemaphoreSlim(1,1)`) mit begrenzter Warteschlange vor dem Öffnen der Verbindung; Wächterzeile bleibt die Wahrheit in der Datenbank; Prüfung und Schreiben als ein T-SQL-Stapel; `LOCK_TIMEOUT`; Überlast → 503 `abhaengigkeit.beschaeftigt`.** Gewählt | Wartende halten **keine** Verbindung (asynchron wartend, wie `Pruefplatz` ADR-0019); die Datenbank-Sperre bleibt, wo mehr als ein Prozess oder der Löschweg (I0112) schreibt; Haltezeit = ein Stapel | gilt nur je Prozess; ein Konto kann die vier Schreibwege für Sekunden „beschäftigt“ machen (N4, Bit-Liste unten: kein Leck, Verfügbarkeit der Schreibwege) |
| C | Wie B, aber `K = 8` Plätze (Vorschlag der Matrix) | scheinbar mehr Durchsatz | die Wächterzeile serialisiert ohnehin; `K − 1` Verbindungen halten wartend, nichts gewonnen; verworfen (K = 1 ist die ehrliche Zahl) |
| D | `sp_getapplock` statt Wächterzeile | Sperre ohne Zeile | derselbe Fehler: Wartende halten Verbindungen; verworfen |
| E | Optimistisch: ohne Schloss prüfen, beim Einfügen auf Versionszähler der Wächterzeile prüfen, wiederholen | keine Wartenden | Wiederholung ohne Obergrenze unter Last, Test trifft die Lücke nur zufällig; verworfen |
| F | Asynchron: `202` und Auftragstabelle | entkoppelt | bricht Szenario 4 (Antwort `200` mit Leseantwort, Wiederholung idempotent) und die Reihenfolge der Abweisungen; verworfen |

**Festlegung B (Reihenfolge, ersetzt die Reihenfolge in Entscheidung 4):**
401 → Form beider GUIDs (400 `aufgabe.ungueltig`) → Selbstbezug (400 `abhaengigkeit.selbst`, **beide** Arten, N3) → Körper (413) → **kurze Leseprüfung ohne Schloss auf einer eigenen Verbindung, die vor dem Warten zurückgegeben wird**: A sichtbar (404) → Recht an A (403) → Gegenstück sichtbar (404, byte-gleich) → A archiviert (409, ab I0111) → **Schreibplatz anfordern** → **ein Stapel in einer Transaktion**: `SET LOCK_TIMEOUT`; `UPDLOCK` auf der Wächterzeile; Aufgaben A und B existieren noch (sonst 404) und A nicht archiviert; Obergrenzen (409); Kreis (409) als Schleife je Ebene mit der Besucht-Menge in einer Tabellenvariablen (Deckel 2 000 / 100 als **Parameter**, ein Quelltext der Konstanten); Einfügen oder Entfernen; Historienzeile; Commit → Platz frei → Meldungen nach dem Commit (Entscheidung 7).

- **Abweisungen vor dem Platz kosten keinen Platz und keine Wächterzeile** (Matrix Z66): 400/401/403/404 füllen die Warteschlange nicht; ein Eingeladener oder ein Unsichtbares-Rater kann sie nicht belegen.
- **Konstanten** (im Baustein, im Protokoll, nicht in der Beschreibung, nicht als Einstellung): Warteschlange `HoechsteWartende = 32` (ohne den Halter), Wartefrist am Platz 5 s, `LOCK_TIMEOUT` 5 s, Befehlsfrist 10 s. Begründung: 32 × Haltezeit (Größenordnung 10 ms, Deckelfall unter 100 ms) bleibt unter der Wartefrist; die Wartenden einer Spitze werden abgearbeitet, nicht abgewiesen.
- **Überlast**: Warteschlange voll, Wartefrist am Platz überschritten, `LOCK_TIMEOUT` (SQL-Fehler 1222) oder Befehlsfrist ⇒ **503 `abhaengigkeit.beschaeftigt` mit `Retry-After: 1`**, **nichts geändert**, Protokollzeile mit Zähler. Nie 500, nie ein Kreis, der durchgelassen wird.
- **503 statt 429, begründet**: 429 sagt „du (dieses Konto) bist zu schnell“ und gehört im Haus der Fehlversuchsbremse je Konto (`anmeldung.warten`, `passwort.warten`, ADR-0019); die Ursache hier ist die **gemeinsame** Auslastung der Instanz, nicht das Verhalten des Aufrufers. Für diese Klasse nutzt das Haus 503 mit `Retry-After: 1` (`Pruefplatz`, `*.ueberlastet`, ADR-0019). Ein Agent wiederholt beides; die Oberfläche zeigt eine feste Meldung (Vorschlag: „Gerade zu viel los, versuche es gleich noch einmal.“ — der Wortlaut steht nicht im freigegebenen D0011 und braucht die Bestätigung des PO, Frage 2 am Ende des Nachzugs).
- **Rechte zwischen Leseprüfung und Stapel**: Recht und Sicht werden vor dem Warten geprüft, nicht im Stapel wiederholt. Das Fenster ist die Wartezeit am Platz (≤ 5 s); die Entscheidung ist hingenommen — in der Bestandsreihenfolge der Entscheidung 4 lag zwischen Rechteprüfung und Schreiben dieselbe Lücke (Prüfung, dann Warten am Schloss, dann Schreiben). Der Stapel wiederholt nur, was Fremdschlüssel und Zustand schützt: Existenz beider Aufgaben, A nicht archiviert.
- **Idempotenz** bleibt: findet der Stapel die Kante, schreibt er nichts und der Aufruf antwortet `200` mit dem Stand (Szenario 4).
- **Eine Implementierung des Kreisalgorithmus** in Produktion: der Stapel. Die reine .NET-Kreissuche aus der WBS (B1785) bleibt als **Testorakel** im Testprojekt und wird mit dem Stapel auf denselben Graphen abgeglichen (Raute, Spanne des Deckels, Ebene 100/101; Gelerntes „Regel in zwei Sprachen — Grenzwerte abgleichen“). Verfahren und Zuschnitt von B1785/B1786 entscheidet der planer (Vorschlag unten).

**Abnahme (Messprobe, ersetzt „Haken NachDerPruefung“ für Z50/Z52 durch „Halter behalten“):** ein Haken zwischen Prüfung und `INSERT` ist in einem Stapel nicht möglich; die deterministische Probe (Gelerntes „Prüfen-dann-Handeln“) hält die Sperre von außen und prüft, was danach gilt.

| Probe | Aufbau | Abnahme (Zähler, keine Wanduhr) | Mutant |
|---|---|---|---|
| **Lesepfade bleiben bei N Schreibern schnell** (Z63) | ein Fremdhalter hält die Wächterzeile; **N = 150** gleichzeitige gültige `PUT` (mehr als der Pool 100); währenddessen laufen `GET /api/boards/<slug>` und `GET /api/aufgaben/<guid>` im Takt | Sitzungen, die auf eine Sperre warten (`sys.dm_exec_requests`, `wait_type LIKE 'LCK%'`) **≤ 1** während der ganzen Last; jede Antwort der 150 ist 200, 409 oder 503 (**kein 500**); `≥ 150 − (HoechsteWartende + 1)` Aufrufe sind 503; alle Lesezugriffe antworten 200, grobe Schranke unter 3 s (Beobachtung, nicht Gate; Leitplanke 12 „grobe Schranken“, gemessene Bestandsgrenze 14,1 s) | Schreibplatz weggelassen oder `K = N` ⇒ wartende Sitzungen > 1 |
| Warteschlange begrenzt | Schreibplatz mit kleinen Konstanten (Grenze 2), Halter im Test behalten | genau `Grenze` Wartende, der Rest sofort 503, Zähler nach dem Ende unverändert (Zurücknehmen) | Grenze ignoriert |
| **Haltezeit = ein Stapel** (Z64) | Kette von 100 Ebenen, Deckel genau getroffen | Rundreisen unter dem Schloss ≤ 4 (Stapel, Historie, Commit); geholte Kantenzeilen ≤ 20 × 2 000 + 20 | Anweisung je Ebene |
| **Kreis nach dem Schloss** (Z50 ersetzt) | Fremdhalter hält die Wächterzeile **und schreibt die schließende Gegenkante**; Aufruf A läuft los; Prüfung, dass A auf der Sperre wartet (Zähler); Fremdhalter committet | A antwortet **409 `kreis`**, im Graphen steht kein Kreis | Schloss weggelassen, nach der Prüfung genommen, nur auf Aufgabenzeilen: A schließt den Kreis ⇒ rot |
| **Obergrenze im Wettlauf** (Z52 ersetzt) | derselbe Aufbau mit dem 21. `braucht` | genau 20 Kanten nach dem Ende | Zählen vor dem Schloss ⇒ 21 |
| `LOCK_TIMEOUT` | Fremdhalter über 5 s | 503 `beschaeftigt`, nichts geändert, Protokollzeile | Frist fehlt ⇒ Aufruf hängt |
| Verklemmung (Z54) | je 20 × Kante ↔ Signal ↔ Bewegen an denselben zwei Aufgaben | SQL-Fehler 1205 = 0; der Weg nimmt **kein** `UPDLOCK` auf `dbo.Aufgabe` | — |

**Betrieb** (`rollen/architekt/testbarkeit-und-betrieb.md`): keine Konfiguration; Zähler `abhaengigkeit.beschaeftigt` und Wartezeit am Platz (Warnung ab 250 ms) im Protokoll (nie Titel, nie Nummer); der Fehlerpfad ist der 503 mit `Retry-After`. **Erster Test** (Integration, echte Datenbank): Fremdhalter hält die Wächterzeile, Schreibplatz mit Grenze 2, vier gleichzeitige `PUT` ⇒ 2 warten, 2 sofort 503, nach der Freigabe `200`; ersetzt: Schreibplatz-Konstanten, Uhr. **Löschen (I0112)** nimmt dieselbe Wächterzeile in seiner Transaktion (Matrix Z53) — Pflichtzeile der Karte I0112, kein Verbleib einer Kante zu einer gelöschten Aufgabe (Fremdschlüssel 547 ist kein zulässiger Ausgang).

**Pre-Mortem N2.** (1) *Die Warteschlange ist zu klein: Agenten bekommen im Alltag 503.* Früh-Indikator: Zähler `abhaengigkeit.beschaeftigt` > 0 in einem Monat Betrieb ohne Last; Gegenmaßnahme: die Konstanten stehen im Protokoll, ein Anheben ist eine neue Entscheidung mit Messung. (2) *Ein zweiter Prozess entsteht (zwei Instanzen je Datenbank).* Die Wächterzeile trägt die Richtigkeit weiter, nur die Verbindungsfreiheit gilt je Prozess; ADR-0007 legt „eine Instanz je Datenbank“ fest. (3) *Der Stapel und die .NET-Suche weichen ab.* Abgleichtest über die Spanne, Mutant „Deckel 3 000“ rot.

### N3 — E-A: `verwandt` auf sich selbst ⇒ 400 (ersetzt „nur `braucht`“ in Entscheidung 4)

- `PUT` und `DELETE …/verwandt/<A>` auf `A` selbst ⇒ **400 `abhaengigkeit.selbst`** vor der Datenbank, wie bei `braucht`; ohne diese Zeile wiese der `CHECK (NiedrigId < HochId)` die Zeile ab und der Aufruf endete als 500.
- **Wortlaut (Vorschlag analog PO (8)):** „Eine Aufgabe kann nicht mit sich selbst verwandt sein.“ Für `braucht` bleibt „Eine Aufgabe kann sich nicht selbst brauchen.“ Bestätigung durch den PO, bis dahin gilt der Vorschlag (Frage 1 am Ende des Nachzugs).
- **Selbstvergleich auf geparsten GUIDs** (`Guid == Guid`, nach dem Parsen beider Pfadwerte), nie auf dem Text (GROSS, `%2D`, ohne Bindestriche sind dieselbe Aufgabe; Matrix Z04, Z26). Reihenfolge: nach der Form beider GUIDs (die Gegenstück-GUID ist auch bei „Selbst“ geprüft), vor dem Körper, null Rundreisen.
- Probe: Mutant „Prüfung nur für `braucht`“ ⇒ rot (Z05); Mutant „Textvergleich“ ⇒ rot (Z04).

### N4 — E-C und E-D: die Liste der hingenommenen Bits

Alles, was ein Weg oder eine Antwort über Fremdes verrät, steht hier abschließend; jede weitere Aussage ist ein Befund. (Quelle der Zeilen: Matrix, „Bits, die hingenommen sind“.)

| Bit | Aussage | Hingenommen durch | Was nie |
|---|---|---|---|
| **1** Kreis über Unsichtbares | „zwischen diesen zwei Aufgaben, die du kennst, gibt es einen Weg“ | PO (2) | Pfad, Länge, dritte Nummer, Titel, Zwischenaufgabe, Anzahl |
| **1b** Größenbit | „von B aus sind mehr als 2 000 Aufgaben oder 100 Ebenen erreichbar“ (`zu-verzweigt`) | **diese ADR (E-C), Empfehlung; bis der PO anders entscheidet** | die Zahl, welche Aufgaben, ob sichtbar |
| **2** Obergrenze | „B hat ≥ 200 Nachfolger“, „A hat ≥ 20 Vorgänger“, „≥ 50 verwandte“ (`ziel-voll`, `zu-viele`), unsichtbare Kanten gezählt | PO (5) und (8) für `ziel-voll`; **`zu-viele` und `verwandt` diese ADR (E-C)** | irgendeine Zahl unter der Grenze, ein Feld „insgesamt“ |
| **3** Wartezustand | `wartet: true`, obwohl B auf allen sichtbaren Boards erledigt ist (Platz auf unsichtbarem Board) | PO (1) | Boardname, Zahl der Boards, Grund, ein Zusatz je Eintrag |
| **4** Weckruf-Zeitbit | „an dieser Aufgabe hat sich (für dich unsichtbar) ein Vorgänger geändert“ (Meldung `aufgabe.geaendert` an einem Board, auf dem der Vorgänger nicht liegt) | **diese ADR (E-D), Empfehlung; gilt, bis der PO anders entscheidet** | GUID, Nummer, Titel des Vorgängers, Spalte, Richtung |

- **Bits 1b, 2 und 4 sind hingenommen** (ausdrückliche Annahme, nicht vom PO bestätigt, außer `ziel-voll`). Der PO bestätigt zusätzlich, dass die Weckruf-Meldung nicht unter „byte-gleich zu einer Welt ohne Kante“ von R00166 K8 fällt (Frage 3 am Ende des Nachzugs).
- **E-D, Begründung:** die Gegenvariante „nur auf Boards wecken, auf denen B liegt“ verfehlt F0156 (eine Aufgabe auf zwei Boards, die ein Leser über beide sieht, bliebe stale) und Leitplanke 12 (Live in unter 1 s in allen betroffenen Sichten). Preis: ein Leser, der nur das Board von A sieht, bekommt eine Meldung, deren Anlass er nicht sieht; die Meldung nennt weder B noch einen Grund.
- Folge für A00144: die Liste „bewusster Ausnahmen“ verweist auf diese Tabelle (Vorschlag unten, nicht in dieser Karte geschrieben).

### N5 — E-E bis E-G nach Empfehlung

- **E-E Kapazität einer fremden Aufgabe füllen** (Matrix Z62): **in K1 hingenommen (Sollte).** Wer ein Board mit `bearbeiten` hat, auf dem er 200 Aufgaben anlegt, kann einer für ihn lesbaren Aufgabe `E1` ihre 200 Nachfolger füllen; der Eigner von `E1` kann die Kanten nicht entfernen (Recht gilt an der wartenden Aufgabe). Abhilfe bis dahin: Superadmin oder Board-Admin des Setzers. **Folgeknoten (nur benannt, nicht gebaut):** „eingehende Kante entfernen“ — wer an `B` bearbeiten darf, entfernt eine Kante `X braucht B`; verlangt eigene Rechtsregel (Recht an B, Sicht auf X) und einen eigenen Weg `DELETE …/gebraucht-von/{nachfolger}`; Entscheidung 4 B (sechs Wege) war dafür verworfen, die Begründung bleibt, solange kein Griefing gemessen ist.
- **E-F `DELETE` bei unsichtbar gewordenem Gegenstück:** **wie Entscheidung 4: 404, die Kante ist für diesen Aufrufer nicht aufräumbar, bis I0092**; danach tolerant (200). Kein Leck, nur Aufräumbarkeit (Sollte).
- **E-G Meldungsflut an ein fremdes Board** (Z82): **hingenommen.** Meldungen je Aufruf ≤ Boards(A) + Boards(B), Wiederholungen schreiben nichts; die Rate ist die des Angreifers, kein Verstärker; das Projekt kennt für diese Wege keine Anfragenbegrenzung (Leitplanke 12: grobe Schranken). Der Schreibplatz (N2) begrenzt die Rate der Schreibwege ohnehin auf die Stapelrate.

### N6 — Z31: Die neuen Wege erhöhen die Version nicht

Entscheidung 4 sagt es schon („Kein Versionssprung“, ADR-0048 Festlegung 4); der Nachzug macht es prüfbar, weil der nächstliegende Bestandsweg (`Aufgabensignalendpunkt`, `ErhoeheStandAsync`) das Gegenteil tut und leicht nachgebaut würde: **alle vier Wege schreiben weder `Version` noch `GeaendertAm` an A oder B und nehmen kein `UPDLOCK` auf `dbo.Aufgabe`**. Probe (Matrix Z31): nach `PUT` und `DELETE` sind `Version` und `GeaendertAm` beider Aufgaben unverändert; ein `PATCH` mit der Version von vor der Kante antwortet 200, nicht 409 (Mutant W14: `ErhoeheStand` aufgerufen ⇒ rot).

### Fragen an den PO (gelten mit Empfehlung, bis eine Antwort kommt)

1. Wortlaut für „verwandt auf sich selbst“: „Eine Aufgabe kann nicht mit sich selbst verwandt sein.“ (Empfehlung).
2. Wortlaut der Überlast im Fenster bei 503 `abhaengigkeit.beschaeftigt`: „Gerade zu viel los, versuche es gleich noch einmal.“ (Empfehlung; nicht im freigegebenen D0011, die Meldung ist ein `role="alert"` an der Eingabe wie die acht anderen).
3. Bits 1b, 2 und 4 (N4) als hingenommen bestätigen (Empfehlung: ja), samt der Feststellung, dass die Weckruf-Meldung nicht unter R00166 K8 „byte-gleich“ fällt.

## Nachzug 2026-12-17 (Lauf 109-architekt-3) — Entscheidungen des Baus

Anlass: Baubericht 109-entwickler-1 (Teilstand, Zweig `karte/109`) und PO-Entscheidung (16) (`AI-Team/po-entscheidungen.md`, 2026-12-17). Nichts oben ist umgeschrieben; wo der Nachzug etwas ersetzt, steht „ersetzt“. Belegt: `code` (Worktree `karte/109`).

### N2a — „Erster Test“ von N2: gebaut ist die Fassung aus R00166/WBS (ersetzt die Fassung mit Grenze 2 ohne Halter-Abzug)

N2 nennt als ersten Test „Schreibplatz mit Grenze 2, vier gleichzeitige `PUT` ⇒ 2 warten, 2 sofort 503“. Das widerspricht der Konstante `HoechsteWartende = 32` **ohne den Halter** (Festlegung B): der Halter zählt nicht zu den Wartenden, vier Aufrufe an Grenze 2 ergäben 1 Halter, 2 Wartende, 1 Abgewiesenen. Es gilt die Fassung aus R00166/WBS:

- **Konstante**: ein Halter hält, `HoechsteWartende` = 32 warten, jeder weitere bekommt sofort 503 `abhaengigkeit.beschaeftigt`.
- **Test mit kleiner Grenze** (Einheit, `SchreibplatzTests`, B1803): `Schreibplatz` nimmt `hoechsteWartende` und `wartefrist` als Konstruktorparameter und die Uhr als `TimeProvider`; der Test setzt die Grenze 2 selbst: **ein Halter, zwei Wartende, ein Abgewiesener**; Zähler nach dem Ende unverändert. Ein zweiter Test prüft `Schreibplatz.HoechsteWartende == 32`, damit die Konstante der Entscheidung nicht still wandert.
- Der Integrationstest „Fremdhalter an der Wächterzeile“ prüft den **Stapel** (Kreis nach dem Schloss, Obergrenze im Wettlauf, `LOCK_TIMEOUT` ⇒ 503), nicht die Grenze; der Messprobe-Eintrag „Warteschlange begrenzt (Grenze 2, Halter im Test behalten)“ der Tabelle in N2 liest sich ebenso als „ein Halter plus zwei Wartende“.
- Der Status von N2 bleibt `Vorgeschlagen`, bis die Messprobe Z63 (150 gleichzeitige `PUT`) grün ist; sie gehört zu B1793.

### N2b — Festlegungen des Baus

1. **Name `AbhaengigkeitRepository`** (ersetzt `Abhaengigkeitsablage` in Entscheidung 8 und A00179): Architekturregel R4 ([A00008](../Architektur/A00008-einheitstests.md)) erlaubt `Microsoft.Data.SqlClient` im Fachthema nur in einem `Repository`-Typ; „Ablage“ besteht den Test nicht. `LoeseAlleAsync(tx, aufgabeId)` und die Pflicht des Löschens (I0112) bleiben. Das Muster `Reservierungsablage` ist damit nicht die Namensvorlage, nur die Form der Methode.
2. **Planhinweis `OPTION (FORCE ORDER, LOOP JOIN)` gehört zur „wartet auf“-Abfrage** (`Kartenwartet.LiesWartende`, Entscheidung 5): ohne ihn wählt der Optimierer bei wenigen tausend Aufgaben einen Hash-Join mit Durchlauf der Aufgabentabelle. Messung der Probe B1783 an der Erledigt-Spalte: **10 731 gelesene Zeilen ohne Hinweis gegenüber 1 020 mit Hinweis** bei 10 000 Karten; Arbeit ∝ Kanten der Karten, nicht ∝ Haus. Der Hinweis ist ein Teil des Vertrags der Abfrage (wie in `AufgabenRepository`), kein Feinschliff; ein Kommentar am Text nennt die Messung. Folge: ändert sich die Abfrage, wiederholt sich die Zeilenprobe (Zähler, keine Uhr).
3. **Fremdhalter-Test statt Haken** (bestätigt N2 „Halter behalten“): die Integrationsprobe hält die Wächterzeile von außen (`Fremdhalter`), lässt den wartenden Stapel auflaufen und prüft, was nach der Freigabe gilt. Ein Haken `NachDerPruefung` entfällt, weil Prüfung und Schreiben ein Stapel sind.
4. **API-Fehler nur als Code** (PO (16), ersetzt „ein Server-Text mit Nummern“ in N1 und die Lesart „Meldung“ der Tabelle): `409 abhaengigkeit.kreis` und `400 abhaengigkeit.selbst` antworten `{"fehler":"<code>"}`, **ohne Satz und ohne Zusatzfeld**; das gilt für alle Fehlercodes dieser Interaction. Die Sätze (Kreis, Selbstbezug `braucht`, Selbstbezug `verwandt`, Überlast) stehen als feste Texte Code → Satz in der Oberfläche (F0155, R00167, B1797); die Nummern kommen aus der Auswahl des Nutzers. Die Byte-Gleichheit der Kreisabweisung (N1) bleibt, jetzt über Status, Kopfzeilen und `{"fehler":"abhaengigkeit.kreis"}`. Bit 1 (N4) bleibt hingenommen, der Code verrät nichts Zusätzliches.

Pre-Mortem N2b: *Der Planhinweis wird bei einem Umbau der Abfrage gestrichen.* Früh-Indikator: Zeilenprobe B1783 rot; Gegenmaßnahme: die Probe ist Teil des Gates der Karte.

## Quellen / Bezüge

- WBS `Dokumentation/Planung/kanbane.md` I0109, I0092, I0111, I0112, I0097, I0070, I0038, I0035; Kartentext #109 mit Betreiberauftrag 2026-11-30; Vorgänger-Herkunft H182, H184, H245; Vision Leitplanken 3, 4, 7, 11, 12
- A00031, A00098, A00154 (Muster Ablage und `LoeseAsync`), A00143/A00144 (Wirkung, Sichtbarkeit, Ausnahmenliste), A00139 (Berichtsbasis, Erledigt-Spalte), A00032 (Platzierung), A00080 (Verteiler), A00062 (Beschreibung)
- ADR-0048, 0049, 0054, 0066, 0067, 0072, 0085, 0088, 0089, 0090, 0092, 0097, 0098, 0099, 0100, 0101, 0117 (`karte/111`)
- Code: `Source/KanbanE.BL/Boards/Ansicht/Karte.cs`, `Source/KanbanE.Web/Aufgaben/Aufgabensignalendpunkt.cs`, `Source/KanbanE.BL/Migrationen/0047_aufgabe_eingang.sql` (`IX_Platz_Aufgabe`)
- Nachzug 2026-12-16: `Dokumentation/Sicherheit/Angriffsmatrix-I0109.md` (Z05, Z26, Z31, Z41, Z43, Z50–Z54, Z61–Z66), `AI-Team/po-entscheidungen.md` Z. 576–588, Bericht 109-security-reviewer-1; ADR-0019 (`Pruefplatz`, 503 mit `Retry-After`); Messung der Pool-Erschöpfung am Bestandsweg (150 Wartende → 14,1 s) aus der Matrix
