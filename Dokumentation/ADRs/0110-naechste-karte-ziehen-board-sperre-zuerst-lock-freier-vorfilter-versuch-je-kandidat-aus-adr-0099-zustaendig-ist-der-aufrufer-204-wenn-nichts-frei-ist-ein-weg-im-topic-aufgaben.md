# ADR-0110: Nächste Karte ziehen — Boardzeile zuerst, lock-freier Vorfilter, `VersucheAsync` aus ADR-0099 je Kandidat entscheidet, zuständig wird der Aufrufer, 204 wenn nichts frei ist, ein Interactor im Topic Aufgaben

**Status**: Akzeptiert — zwei Fragen an den PO unten gelten nach Empfehlung bis zur Antwort
**Datum**: 2026-12-15
**Entscheider**: Claude (autonom, architekt, Karte #38 I0038, Lauf 38-architekt-1)
**Kontext-Anforderung**: — (WBS I0038; Vision Leitplanken 2, 6, 7; Auftrag „Reservierungen und Ziehen“; PO #37 Zeile „kooperativ: ein fremdes Schloss sperrt nur Reservieren und Ziehen“)
**Erprobt durch**: Wegwerf-Probe gegen die lokale SQL-Server-Instanz (Datenbank mit `READ_COMMITTED_SNAPSHOT ON`, danach gelöscht, Skripte `setup.sql` und `worker.sql` in `gemeinsam/scratchpad/arch-38/` der Factory): die Folge von Festlegung 3 (Boardzeile `UPDLOCK`, lock-freier Vorfilter, Aufgabenzeile `UPDLOCK`, bedingtes `UPDATE`, sonst `INSERT … WHERE NOT EXISTS (… UPDLOCK, HOLDLOCK)`, Zuständige, Version, Platz) in zwei gleichzeitigen Sitzungen, je 400 Runden. **A**: eine freie Karte, ein Board — in jeder Runde genau ein `gezogen` und ein `keine` (400 und 400), 0 Fehler. **B**: dieselben drei Karten auf zwei Boards in gegenläufiger Reihenfolge, je Sitzung ein Board — 800 × `gezogen`, in jeder Runde zwei verschiedene Karten, 0 Fehler (kein 1205, kein 2627). Die Probe zeigt **nicht** den Fall „zwei Boards, dieselbe Karte zuerst und Verlierer hält danach eine Aufgabensperre“ (Pre-Mortem 2) und nicht die Last mit mehr als zwei Sitzungen.
**Ergänzt**: ADR-0099 (Vertrag Festlegung 13), ADR-0022 (Sperre je Board, Platz oben), ADR-0007 (Meldung nach dem Commit), ADR-0014 (Historie), ADR-0049 (Person per Id), ADR-0072 (handelnde Person), ADR-0088 (Wirkung), ADR-0089 (Sichtbarkeit), ADR-0091 (Durchgriff), ADR-0098 (Sperrfolge Board vor Aufgaben)

## Kontext

**Bestand (`karte/38` = `main` 77e730e6, gelesen 2026-12-15; ADR-Nummern über `main` und alle `karte/*`: höchste 0109 auf `karte/149`, A-Nummern: höchste A00165 auf `karte/149`; Migrationen: 0049 (#39), 0050 (#76), 0051 (#125), 0052 (#149) vergeben — diese Karte braucht keine)**:

- **Die Reservierung steht** (I0037, grün auf `main`): `ReservierungRepository.VersucheAsync(tx, aufgabeId, halter, personId, jetzt, ct)` → `Neu | Verlaengert | Uebernommen | Vergeben`, einziger Schreiber von `dbo.AufgabeReservierung`; Frist `Reservierungsfrist` und SQL-Fragment `Reservierungssicht.Lebend`; Historienzeile `AufgabeReserviertAnhaengenAsync` (`ReservierungRepository.cs`, `AufgabeReservieren.cs`, A00154, ADR-0099 Festlegungen 5, 8, 13).
- **Bewegen**: `KarteBewegen` sperrt die Boardzeile (`UPDLOCK, ROWLOCK`), liest die Zielspalte mit `HOLDLOCK`, bestimmt den Platz (`Platzieren.AnAsync`, Index 0 = oben, `Position` aufsteigend), hängt den `Spaltenwechsel` an und meldet `aufgabe.bewegt` nach dem Commit (`KarteBewegen.cs`, A00055, ADR-0022). Antworten dort: 400 `spalte.ungueltig`, 404 `board.nicht-gefunden` byte-gleich für unsichtbar und fehlend, Körper höchstens 16 KiB vor dem Puffern (`Jsonanfrage.cs:13`), 413 `anfrage.zu-gross`, 415 `anfrage.kein-json`.
- **Zuständige**: `ZustaendigeTransaktion` sperrt die Aufgabenzeile (`SperreStandAsync`), prüft Obergrenze 20 und fügt `dbo.AufgabeZustaendige (AufgabeId, PersonId)` ein, erhöht den Stand der Aufgabe (`Version + 1`) und hängt `aufgabe.zustaendige` an (`ZustaendigeTransaktion.cs`, A00099/I0106).
- **Reihenfolge und Vorrang im Modell**: eine Spalte ordnet ihre Karten allein über `dbo.Platz.Position` (der Mensch ordnet); `Klasse`, `Signal` und `Label` tragen **keinen Rang** (Migrationen 0010, 0020, 0039), es gibt kein Feld „gesperrt“ an der Aufgabe, Checklisten-Teilaufgaben (`AufgabeTeilaufgabe`) sind keine Karten, ausgegliederte (`AufgabeAusgliederung`) sind gewöhnliche Karten. Archivierte Karten (I0111, noch nicht gebaut) verlieren ihren Platz („fehlt auf beiden Boards“).
- **Das Vorbild** (kanbanD, nur gelesen): `POST /api/boards/{slug}/ziehen {von, nach?}` — oberste Karte in `von` ohne fremde gültige Reservierung (eigene zählt als frei, archivierte nicht), reserviert für Wer und Instanz, Wer zuständig, oben in `nach` (ohne: die Spalte rechts; letzte Spalte → 400), keine freie Karte → 404 „nichts zu ziehen“, Agent über der WIP-Grenze → 409, Agent aus Menschen-Spalte → 403; atomar unter einer Prozess-Sperre (`reservierung.rs:76–110`, `endpunkte.rs:136`).
- **Nachbarn, nur genannt**: I0044 WIP-Grenze (rot; nennt „Ziehen“ in seinem Fertig-Kriterium), I0045 Menschen-Spalten (rot, `Entnahme`), ADR-0101 auf `karte/46` (Agenten und Board-Einstellungen; Ziehen ist `bearbeiten`, keine Einstellung — nicht betroffen), #36 Sammelweg (ADR-0098: Aufgabenzeilen aufsteigend, Board vor Aufgaben bei Bewegen-Arten), #39 Schlüssel (anderer Weg).

**Qualitätsszenarien**:

1. **Wettlauf** — Zwei Instanzen rufen gleichzeitig `ziehen` auf „Bereit“ mit einer freien Karte: genau eine bekommt sie (reserviert, zuständig, oben in der Folgespalte), die andere bekommt keine; bei mehr freien Karten bekommen beide verschiedene.
2. **Kein Teilzustand** — Bricht ein Schritt ab (Zuständige, Platz, Historie), bleibt weder Schloss noch Zuständigkeit noch Platzwechsel zurück; eine Historienzeile je Wirkung, eine Meldung je Wirkung und Board, nur nach dem Commit.
3. **Keine Selbstblockade** — Ziehen verklemmt weder mit Bewegen noch mit Zuständige-Ändern, Reservieren, Sammeländern oder Anlegen (0 × 1205 in der Probe).
4. **Unsichtbar heißt nicht vorhanden, eingeladen heißt nur sehen** — wer das Board nicht sieht, bekommt 404 byte-gleich zu „gibt es nicht“, auch ohne Instanz-Kopf; wer es nur sieht, 403, auch ohne Instanz-Kopf.
5. **Arbeit je Aufruf bleibt klein** — die Zahl der Datenbankaufrufe hängt von der Zahl der Karten in der Spalte und der Zahl der reservierten Karten nicht ab, nur von der Zahl verlorener Rennen im selben Aufruf.

## Optionen

### Frage 1 — Wo wohnt der Schreibweg

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | `KarteBewegen` bekommt eine Betriebsart „ziehen“ | ein Interactor für Platz und Spaltenwechsel | Bewegen (Nachtrag, Index, Zeitpunkt) und Ziehen (Auswahl, Besitz, Zuständigkeit) haben fast nichts gemeinsam außer dem Platzwechsel; die Eingabeformen vermischen sich; das Topic Boards bekäme eine Abhängigkeit auf die Reservierung und die Zuständigen, die heute das Topic Aufgaben auf Boards hat — ein Kreis |
| **B** | **Ein eigener Interactor `AufgabeZiehen` im Topic Aufgaben (Baustein A00166), der in **einer** Transaktion `Platzieren` (Boards), `ReservierungRepository.VersucheAsync` (A00154), die Zuständigen- und Standoperationen (A00031) und `EreignisRepository` aufruft; ein dünner Adapter unter `KanbanE.Web/Aufgaben/`.** Gewählt | die Abhängigkeit zeigt in die heutige Richtung (Aufgaben → Boards, wie bei `AufgabeReservieren` und `AufgabeAnlegen`); jeder Bestand hat weiter genau einen Schreiber (Architekturtest aus ADR-0099 Pre-Mortem 1); der Interactor ist reine Integration | ein Interactor mehr; er ruft vier Besitzer — jeder Aufruf ist eine bestehende, getestete Operation, kein neues SQL auf fremden Tabellen |
| C | Zwei Aufrufe des Aufrufers (Reservieren, danach Bewegen) | kein neuer Weg | nicht atomar: zwischen den Aufrufen sieht ein Mensch eine reservierte Karte in der alten Spalte, ein Absturz lässt ein Schloss ohne Zug; das Fertig-Kriterium („ein Aufruf“) ist verfehlt; der Aufrufer müsste die Kandidaten selbst lesen |
| D | Serverseitig zwei Transaktionen (Reservieren, dann Bewegen, bei Fehler Freigeben) | der Aufrufer sieht einen Aufruf | Teilzustand sichtbar; die Kompensation ist selbst ein Weg mit Fehlerfall |

Gewählt B.

### Frage 2 — Wie wird die Karte gewählt und der Wettlauf entschieden

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Boardzeile `UPDLOCK, ROWLOCK` zuerst (wie Bewegen); darunter je Kandidat: ein lock-freier Lesevorfilter nach der nächsten Karte der Spalte, die frei, abgelaufen oder eigen ist; Aufgabenzeile `UPDLOCK`; `VersucheAsync`; bei `Neu`, `Verlaengert`, `Uebernommen` weiter, bei `Vergeben` (verlorenes Rennen mit einem anderen Board) die nächste Karte.** Gewählt | die Sperre, die der Platzwechsel ohnehin braucht, serialisiert alle Zieher und Beweger **eines** Boards; die Entscheidung über Besitz bleibt die der Datenbank-Linie aus ADR-0099 (gilt auch über Boards hinweg); die WIP-Zählung (I0044) steht unter derselben Sperre; keine zweite Logik | Zieher eines Boards warten aufeinander (Millisekunden; Ziehen ist selten gegenüber Lesen) |
| B | `UPDLOCK, READPAST` auf der Kandidatenzeile (Warteschlangen-Entnahme), Boardzeile erst danach | zwei Zieher warten nie aufeinander, jeder bekommt eine andere Karte | die Sperrfolge kehrt sich um (Kandidat vor Board) — entgegen X00007 und ADR-0098; `READPAST` überspringt auch eine Karte, die gerade ein Mensch ändert, und liefert dann „nicht die oberste“; der Gewinn (kein Warten) trägt nicht: Ziehen hält die Sperre Millisekunden |
| C | Prozessweite Sperre in C# (`lock`, `SemaphoreSlim`) | einfach | ADR-0099 Frage 2 C: verdeckt die Datenbank als Wahrheit, gilt nur für einen Prozess |
| D | Eine Anweisung wählt und reserviert (`UPDATE TOP (1) … OUTPUT`) | eine Runde | der Platzwechsel, die Zuständigen und die Historie folgen ohnehin; die Anweisung müsste den Vorfilter und die Bedingungen des Versuchs ein zweites Mal ausdrücken (zwei Ausdrucksformen der Frist, Pre-Mortem 2 aus ADR-0099) |

Gewählt A (Probe oben). **READPAST kommt nicht vor** — der Auftrag nannte es als Möglichkeit; die Boardsperre macht es überflüssig.

### Frage 3 — Antwort, wenn nichts frei ist (auch für den Verlierer)

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **`204 No Content`.** Gewählt | der Normalfall „Schlange leer“ ist kein Fehler (keine Fehlerstatistik, keine Wiederholung durch Clients); der Statuscode allein unterscheidet vom Erfolg `200`; entspricht dem PO-Entscheid „204, Ergebnis erreicht“ bei Freigeben ohne Schloss; der Verlierer erfährt nichts über den Gewinner | ein Client, der blind den Körper als JSON liest, scheitert an der leeren Antwort (Beschreibung nennt es) |
| B | `404` mit Code (kanbanD: „nichts zu ziehen“) | gleich dem Vorgänger | teilt sich den Status mit `board.nicht-gefunden`; ein leerer Eingang erzeugt Fehlerzeilen in Protokoll und Messung |
| C | `200 {gezogen: false}` | ein Pfad zum Lesen des Körpers | der Aufrufer prüft ein Feld statt den Status; `Bewegen` kennt es (`bewegt: false`), dort aber als Nicht-Fehler eines vorhandenen Ziels |
| D | `409` | „Rennen verloren“ ist ein Konflikt | falsch: ohne freie Karte hat keiner verloren; eine leere Spalte ist kein Konflikt |

Gewählt A (PO-Frage 1).

### Frage 4 — Was „zuständig“ heißt

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Die handelnde Person (`HandelndePersonIdPflicht`, also `X-KanbanE-Wer` oder die eigene Person des Keys) wird den Zuständigen **hinzugefügt**, wenn sie es nicht schon ist; Stand `+ 1` und Historienzeile `aufgabe.zustaendige` wie im Zuständigen-Weg (I0106), Obergrenze 20.** Gewählt | eine Regel für „wer ist zuständig“ (kein zweiter Schreibpfad); ein Mensch im Fenster sieht „veraltet“, weil sich ein bearbeitbarer Wert wirklich geändert hat; Vorbild kanbanD (`push`, wenn nicht enthalten) | eine Karte mit 20 Zuständigen, zu denen der Aufrufer nicht gehört, ist für ihn **nicht ziehbar** — er überspringt sie (Festlegung 4) |
| B | Die Zuständigen **ersetzen** | „die Karte gehört jetzt mir“ | löscht Zuständige, die ein Mensch gesetzt hat; neue Regel, die der Weg „Zuständige“ nicht kennt |
| C | Nur reservieren, nicht zuständig machen | kein Versionssprung | verfehlt das Fertig-Kriterium („zuständig“) |

Gewählt A (PO-Frage 2).

## Entscheidung

**Gewählt: 1 B, 2 A, 3 A, 4 A.** `POST /api/boards/{slug}/ziehen` ist **ein** Aufruf, **eine** Transaktion: Boardzeile sperren, die oberste Karte der Spalte `von` wählen, die der Aufrufer halten darf, sie über `VersucheAsync` reservieren, den Aufrufer zuständig machen und die Karte oben in die Folgespalte legen; danach Historie, nach dem Commit Meldungen. Die Reservierung bleibt ein kooperatives Schloss (ADR-0099 Festlegung 7): Ziehen ist neben Reservieren der **einzige** Weg, der sie liest.

Was überwiegt: das Fertig-Kriterium verlangt genau einen Gewinner **und** den vollständigen Zustand (reserviert, zuständig, oben in der Folgespalte) in einem Zug; die Reservierungslogik darf nicht doppelt stehen; die Sperrfolge der Bausteine darf nicht umkehren. Was ich bewusst in Kauf nehme:

- **Zieher eines Boards warten aufeinander** (Boardzeile). Bei der erwarteten Last (wenige Agenten, ein Zug je Auftrag) unmerklich; die Probe lief 800 Züge in 45 s mit zwei Sitzungen im Gleichschritt.
- **Der Vorfilter lock-frei, der Versuch entscheidet.** Zwischen Vorfilter und Versuch kann eine Karte, die auf einem **anderen** Board liegt, reserviert werden; der Versuch sagt `Vergeben`, der Aufruf nimmt die nächste. Eine solche Karte hat der Aufruf dann gesperrt (Aufgabenzeile `UPDLOCK`) bis zum Commit — eine bewusste, seltene Nebenwirkung (Pre-Mortem 2).
- **Ein Aufrufer kann nicht erfahren, warum nichts frei ist** (leer, alles fremd reserviert, alles mit 20 Zuständigen). Wer es wissen will, liest `GET /api/aufgaben?reserviert=ja` (F0114) und die Leseantwort.
- **Keine Klassenreihenfolge, kein „gesperrt“-Begriff**: die Reihenfolge ist die des Menschen (`Position`), „gesperrt“ ist allein die fremde lebende Reservierung. Ein Rang nach Klasse wäre eine neue Regel; sie braucht eine Entscheidung und eine Vision-Zeile, nicht dieses Verfahren.

## Festlegungen

1. **Weg**: `POST /api/boards/{slug}/ziehen`, Körper `{von: string, nach?: string}` (Spaltennamen, verglichen mit `Spaltennamenpruefung.SindGleich`, der Regel, die die Eindeutigkeit der Namen sichert), Kopf `X-KanbanE-Instanz` (Form nach `Instanzkennung.Lies`, ADR-0099 Festlegung 3, wird **am Adapter** gelesen), `.AuchMitKey()`, kein `.AuchBeiPasswortpflicht()`, `.Wirkung(Wirkungen.BoardBearbeiten)`. Der Weg liegt in der Wegliste (Allquantor ADR-0088/0089).
2. **Reihenfolge der Abweisungen**: 401 → 415 `anfrage.kein-json` → 413 `anfrage.zu-gross` (Körper ≤ 16 KiB vor dem Puffern, `Jsonanfrage`) → Form (`400 anfrage.ungueltig`, `400 spalte.ungueltig` bei fehlendem oder nicht-String `von`/`nach`) → Form des Instanz-Kopfes, **wenn er da ist** (`400 instanz.ungueltig`, für jeden, auch ohne Sicht) → in **einer Transaktion**: Board sichtbar (`404 board.nicht-gefunden`, byte-gleich) → Recht (`403 recht.fehlt`, `RechteRepository.Darf` Stufe `bearbeiten`, Durchgriff des Superadmin darin) → Kopf fehlt (`400 instanz.fehlt`) → Spalten auflösen (`400 spalte.ungueltig` für unbekanntes, entferntes oder gleiches `von`/`nach`; `400 spalte.keine-folge`, wenn `nach` fehlt und `von` die letzte aktive Spalte ist) → Zusatzregeln des Agenten (**nur genannt**: I0045 `403` aus einer Menschen-Spalte, I0044 `409` über der WIP-Grenze der Zielspalte; beide stehen **vor** der Auswahl, damit kein Schloss entsteht, das sie zurücknehmen müssen; bis zu ihrem Bau gibt es sie nicht) → Auswahl. Der Kopf-fehlt-Fehler steht hinter Sicht und Recht (ADR-0099 Festlegung 5, aus demselben Grund).
3. **Sperrfolge und Auswahl** (X00007 wird ergänzt): Boardzeile `UPDLOCK, ROWLOCK` (`PlatzRepository.SperreBoardAsync`) → `von` und `nach` mit `HOLDLOCK` (wie `LiesZielspalteAsync`, ADR-0078 Entscheidung 5) → je Kandidat **Aufgabenzeile `UPDLOCK`** (`SperreStandAsync`) → Reservierungszeile im Versuch → Zuständige → Stand → Platz → Ereignisse. Der **Vorfilter** ist **eine** Abfrage ohne Sperre: die Karte mit der kleinsten `Position` über der zuletzt geprüften, deren Reservierungszeile fehlt, **nicht** `Reservierungssicht.Lebend` ist oder dem Halter (Benutzer **und** Kennung) gehört; Schlüsselfolge über `Position`, nie `OFFSET`. Ein Kandidat mit 20 Zuständigen, zu denen der Aufrufer nicht gehört, wird nach der Aufgabensperre **übersprungen** (vor dem Versuch, kein Schloss). Antwort des Versuchs: `Neu`, `Verlaengert`, `Uebernommen` ⇒ gewählt; `Vergeben` ⇒ nächster Kandidat. Keine Wiederholungsschleife außer dieser Kandidatenfolge; keine Karte ⇒ Festlegung 6. Bewegen, Zuständige-Ändern, Sammeländern und Reservieren bleiben unverändert; Archivieren (I0111) nimmt dieselbe Folge **Board → Aufgabe → Reservierung**.
4. **Zug**: `Platzieren.AnAsync(…, index 0)` in die Folgespalte (die nächste aktive Spalte nach `Spalte.Position`, nie eine entfernte; `von` ≠ `nach`); die Karte liegt zuoberst; weil `von ≠ nach` ist, entsteht immer ein Spaltenwechsel. **Zuständig**: Aufrufer = `HandelndePersonIdPflicht` (die Person hinter dem Key, mit oder ohne `X-KanbanE-Wer`); schon zuständig ⇒ keine Zeile, kein Stand, keine Historie. Der Zeitpunkt aller Zeilen ist `TimeProvider`, einmal je Aufruf; es gibt keinen Nachtrag.
5. **Historie und Meldung**: Zeilen nach dem Muster der Besitzer, alle in der einen Transaktion: `aufgabe.reserviert` bei `Neu` und `Uebernommen` (ADR-0099 Festlegung 8; `Verlaengert` schreibt nichts), `aufgabe.zustaendige` nur bei einer neuen Zuständigkeit (I0106), der `Spaltenwechsel` immer. Nach dem Commit je nicht gelöschtem Board der Aufgabe **einmal** `aufgabe.bewegt` (Nr des Wechsels) und, wenn Reservierung oder Zuständigkeit geschrieben wurden, **einmal** `aufgabe.geaendert` (Nr der letzten Aufgabenzeile) — keine neue Meldungsart, keine Änderung an `strom.js` (ADR-0007). Eine abgewiesene, leere oder zurückgerollte Anfrage meldet nichts.
6. **Antwort**: `200 {aufgabe, von: {id, name}, nach: {id, name}, reservierung: {person: {kuerzel, name}, instanz, beginn, laeuftAb}}` (die Form von `reservierung` ist die des Lesens, ADR-0099 Festlegung 9; `aufgabe` die GUID, den Rest liest der Aufrufer über `GET /api/aufgaben/{guid}`) bei einer gezogenen Karte; `204` ohne Körper, wenn nichts zu ziehen ist (leer, alles fremd reserviert, alles unziehbar) — **für den Verlierer eines Rennens und für eine leere Spalte dieselbe Antwort**. Fehler: 400 `anfrage.ungueltig | spalte.ungueltig | spalte.keine-folge | instanz.ungueltig | instanz.fehlt`, 401, 403 `recht.fehlt`, 404 `board.nicht-gefunden`, 413 `anfrage.zu-gross`, 415 `anfrage.kein-json`; kein 409 bis I0044.
7. **Grenzen**: Körper höchstens 16 KiB, vor dem Puffern gemessen (**Bestand** `Jsonanfrage.HoechstgroesseInByte`, kein neues Limit); **Grenzprobe fürs Gate**: `Content-Length: 16385` und chunked mit 1 MiB ⇒ 413 `anfrage.zu-gross`, ohne den Körper zu puffern. Spaltennamen höchstens 200 Codepunkte (die Grenze des Spaltennamens), Kopf höchstens 64 Zeichen. Keine Obergrenze der Reservierungen je Instanz (ADR-0099, PO #37).
8. **Protokoll** (X00001): `aufgabe.gezogen boardId aufgabeId benutzerId ergebnis=neu|verlaengert|uebernommen vonSpalteId nachSpalteId kandidaten=n instanzLaenge`, `aufgabe.ziehen-leer boardId benutzerId vonSpalteId kandidaten=0|n` (Information, kein Fehler), `aufgabe.ziehen-abgewiesen grund`; **nie** die Kennung, nie ein Spaltenname im Wortlaut (nur Ids und Längen).
9. **Beschreibung** (A00111-Muster): der Weg trägt den Kopf `X-KanbanE-Instanz` als Parameter, die Fehlerliste und `.Beschreibe(…)` in zwei Sätzen, die `204`-Antwort ausdrücklich; Kurzform ≤ 24 576 B und Vollform ≤ 49 152 B werden **nie angehoben**; Zuwachs: eine Kurzform-Zeile; die Probe misst vor und nach gegen die Schwelle 22 118 B, steht das Maß darüber, löst das die Karte „Kurzform kompakter“ (R00134) aus.
10. **Datenhoheit**: keine neue Tabelle, keine Migration. Schreiber bleiben: `Platz` (`Platzieren`), `AufgabeReservierung` (`ReservierungRepository`), `AufgabeZustaendige` und `Aufgabe.Version` (`AufgabenRepository`), Historie (`EreignisRepository`); `AufgabeZiehen` schreibt **keine** dieser Tabellen mit eigenem SQL (Architekturtest, Erweiterung des Tests aus B1484).

## Konsequenzen

**Positiv:**
- Genau ein Gewinner je freier Karte und vollständiger Zustand in einem Zug; die Reservierung hat weiter eine Logik.
- Ein Agent braucht einen Aufruf je Karte und eine einzige Frage („200 oder 204?“).
- Der Weg ist testbar ohne neue Infrastruktur: Integrationstest gegen SQL Server mit `GestellteUhr`, aufzeichnendem Verteiler und den vorhandenen Haken des Versuchs.

**Negativ / in Kauf zu nehmen:**
- Ein Interactor ruft vier Besitzer; ändert einer seine Signatur, bricht dieser Test zuerst.
- Die Boardsperre macht Ziehen zu einem Serialisierungspunkt je Board.
- Die Auswahl ist ein Lesen-dann-Entscheiden, abgesichert nur durch Boardsperre **und** Versuch (zwei Linien); wer die Boardsperre entfernt, bekommt weiter genau einen Gewinner, aber Platzwechsel können sich überschneiden.

**Durchsetzung:** Integrationstest „zwei gleichzeitige Aufrufe, eine freie Karte → genau einer 200, der andere 204; Reservierung, Zuständige, Platz oben, Historie und Meldungen je einmal“ (Haken zwischen Vorfilter und Versuch, **deterministisch**, nicht über Threads mit Barrier — Gelerntes „Prüfen-dann-Handeln“); „zwei freie Karten → zwei Gewinner, verschiedene Karten“; „fremde lebende Reservierung wird übersprungen, abgelaufene übernommen, eigene verlängert“; „20 Zuständige ohne den Aufrufer → Karte übersprungen, kein Schloss“; „Zug scheitert nach dem Versuch → kein Schloss, keine Zuständigkeit, kein Platzwechsel“ (Rollback-Haken je Schritt); Mutanten „Vorfilter ohne Frist (`Lebend` weg) → 204 trotz freier Karte“, „Bedingung des Versuchs weg → 2627 als 500“, „Boardsperre weg“, „Zuständige nach statt vor dem Versuch“, „Platz unten statt oben“, „Meldung vor dem Commit“, „Meldung auch bei 204“; Allquantor-Tests ADR-0088 (Eingeladener, ohne Kopf: 403) und ADR-0089 (unsichtbares Board, ohne Kopf: 404 byte-gleich); Zählertest „Datenbankaufrufe je Aufruf bei 1, 10, 100 Karten in der Spalte und 0, 10, 100 fremd reservierten gleich“; Test „Protokoll nennt weder Kennung noch Spaltenname“; Grenzprobe der Körpergröße; Messung der Beschreibung.

## Pre-Mortem

1. **Zwei Karten, ein Zug.** Ein Kandidat ist gewählt, der Platzwechsel schlägt fehl (`PK_Platz`), das Schloss bleibt. Früh-Indikator: eine reservierte Karte, die in „Bereit“ liegt, mit Person und Zuständigkeit des Aufrufers und ohne Spaltenwechsel in der Historie. Gegenmittel: alles in einer Transaktion, Rollback-Haken je Schritt im Test.
2. **Der Verlierer hält eine fremde Aufgabensperre.** Auf zwei Boards liegen dieselben Karten in gegenläufiger Reihenfolge; ein Aufruf verliert das Rennen um die erste Karte (`Vergeben`) und hält deren Aufgabenzeile bis zum Commit; ein Sammelweg (ADR-0098) sperrt aufsteigend nach Id gegenläufig → 1205. Früh-Indikator: ein 1205 im Protokoll auf `ziehen` oder dem Sammelweg. Gegenmittel: der Vorfilter hält die Zahl der verlorenen Rennen klein; die Probe B zeigt 0 × 1205 bei zwei Sitzungen; **der entwickler fährt vor dem Merge dieselbe Probe mit 4 Sitzungen und drei Boards** (Vorschlag 2). Zeigt sie 1205, wird die Aufgabensperre erst **nach** dem Versuch genommen (Folge Board → Reservierung → Aufgabe) und I0111 richtet sich danach — eine neue ADR.
3. **Die Spalte „Bereit“ ist gefüllt, aber ziehen liefert 204.** Alle Karten sind fremd reserviert, abgelaufene Schlösser stehen noch als Zeilen da und der Vorfilter prüft die Frist nicht oder anders als das Lesen. Früh-Indikator: `GET /api/aufgaben?reserviert=nein` nennt Karten der Spalte, `ziehen` liefert 204. Gegenmittel: der Vorfilter nimmt `Reservierungssicht.Lebend` mit `@Jetzt` (ADR-0099 Festlegung 2), Äquivalenzwächter an der Grenze 24 h über Vorfilter, Versuch und Filter.
4. **Hortung durch Ziehen.** Ein Agent zieht in einer Schleife alle Karten. Früh-Indikator: die Zahl lebender Reservierungen je Benutzer wächst über die Zahl laufender Aufträge. Gegenmittel: die WIP-Grenze (I0044) hält die Zielspalte; sonst löst ein Mensch (ADR-0099 Pre-Mortem 5).
5. **Das Weckruf-Rauschen.** Eine Anfrage mit 204 oder Abweisung meldet trotzdem. Früh-Indikator: ein offener Strom zeigt Meldungen ohne Änderung. Gegenmittel: Meldungen entstehen erst nach dem Commit eines Zugs; Test „204 → 0 Meldungen“.

## Fragen an den PO — mit Empfehlung (ohne Antwort gilt die Empfehlung)

1. **Was antwortet der Weg, wenn nichts frei ist?** Empfehlung: `204 No Content` (Festlegung 6). Alternative: `404` wie im Vorgänger — dann müssten Aufrufer ihn von „Board unbekannt“ am Fehlercode unterscheiden, und ein leerer Eingang füllte die Fehlermessung.
2. **Wird der Aufrufer zu den Zuständigen hinzugefügt oder werden sie ersetzt?** Empfehlung: hinzugefügt (wie im Vorgänger und im Zuständigen-Weg; ersetzen würde Zuständige löschen, die ein Mensch gesetzt hat).

## Quellen / Bezüge

- Code (Bestand `main` 77e730e6): `Source/KanbanE.BL/Aufgaben/Reservierung/ReservierungRepository.cs` (`VersucheAsync`, `Uebernimm`, `FuegeEinWennFrei`), `AufgabeReservieren.cs` (Folge und Meldung), `Source/KanbanE.BL/Boards/Bewegen/KarteBewegen.cs`, `Boards/Platzierung/PlatzRepository.cs` (`SperreBoardAsync`, `LiesZielspalteAsync`, `LiesBoardsDerAufgabeAsync`), `Platzieren.cs`, `Aufgaben/Zustaendige/ZustaendigeTransaktion.cs`, `Source/KanbanE.Web/Boards/Bewegungsendpunkt.cs`, `Source/KanbanE.Web/Jsonanfrage.cs:13`, `Source/KanbanE.BL/Migrationen/0005`, `0006`, `0018`, `0048`.
- Vorbild (nur gelesen): `~/Projekte/kanbanD/src/dienst/reservierung.rs:76–110`, `src/dienst/zugregeln.rs`, `src/web/endpunkte.rs:136`.
- Modell: A00154, A00055, A00031, A00032, X00007; ADR-0099, ADR-0022, ADR-0098 (`karte/36`), ADR-0101 (`karte/46`).
- Probe: `gemeinsam/scratchpad/arch-38/setup.sql`, `worker.sql` der Factory (nicht im Projekt; die Datenbank der Probe ist gelöscht).
