# ADR-0120: Abhängigkeiten zwischen Aufgaben — zwei Tabellen (`braucht` gerichtet, `verwandt` ungerichtet), eine Zeile je Beziehung mit zwei Sichten, Kreisprüfung durch ebenenweise Suche mit Deckel unter einem Schloss, „wartet auf“ wird beim Lesen abgeleitet, nur Sichtbares wird gezeigt

**Status**: Akzeptiert — die Entscheidungen gelten; drei Fragen an den PO unten mit Empfehlung (ohne Antwort gilt die Empfehlung); die Teile „archiviert“ hängen an I0111 (ADR-0117, `Vorgeschlagen` auf `karte/111`)
**Datum**: 2026-12-15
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

## Quellen / Bezüge

- WBS `Dokumentation/Planung/kanbane.md` I0109, I0092, I0111, I0112, I0097, I0070, I0038, I0035; Kartentext #109 mit Betreiberauftrag 2026-11-30; Vorgänger-Herkunft H182, H184, H245; Vision Leitplanken 3, 4, 7, 11, 12
- A00031, A00098, A00154 (Muster Ablage und `LoeseAsync`), A00143/A00144 (Wirkung, Sichtbarkeit, Ausnahmenliste), A00139 (Berichtsbasis, Erledigt-Spalte), A00032 (Platzierung), A00080 (Verteiler), A00062 (Beschreibung)
- ADR-0048, 0049, 0054, 0066, 0067, 0072, 0085, 0088, 0089, 0090, 0092, 0097, 0098, 0099, 0100, 0101, 0117 (`karte/111`)
- Code: `Source/KanbanE.BL/Boards/Ansicht/Karte.cs`, `Source/KanbanE.Web/Aufgaben/Aufgabensignalendpunkt.cs`, `Source/KanbanE.BL/Migrationen/0047_aufgabe_eingang.sql` (`IX_Platz_Aufgabe`)
