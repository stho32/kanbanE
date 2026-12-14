# ADR-0099: Reservieren und freigeben — eigene Tabelle je Aufgabe, Besitzer ist Benutzer und Instanz, ein bedingtes UPDATE mit INSERT unter Sperre entscheidet den Wettlauf, Frist 24 Stunden ab Beginn und nur beim Lesen ausgewertet (Uhr des Hosts), kooperatives Schloss ohne Versionssprung, Historie nur beim Wechsel

**Status**: Akzeptiert — Fragen an den PO unten mit Empfehlung (ohne Antwort gilt die Empfehlung)
**Datum**: 2026-12-14
**Entscheider**: Claude (autonom, architekt, Karte #37 I0037, Lauf 37-architekt-1)
**Kontext-Anforderung**: — (WBS I0037; Auftrag „Reservierungen und Ziehen“ und „Factory-Instanz“; Vision Leitplanken 3, 6, 7, 11; Betreiber-Regel 2026-12-02 „in der Datenbank nie per Kürzel verweisen“)
**Erprobt durch**: Wegwerf-Probe gegen die lokale SQL-Server-Instanz (Datenbank mit `READ_COMMITTED_SNAPSHOT ON`, danach gelöscht, Skripte in `gemeinsam/scratchpad/arch-37/` der Factory): zwei Sitzungen gleichzeitig, je 1500 Runden um dieselbe freie Aufgabe mit der Folge von Festlegung 5 — in jeder Runde genau ein Gewinner (`neu`) und ein `vergeben`, 0 Fehler (kein 1205, kein 2627); 1000 Runden um eine **abgelaufene** Zeile — genau eine Übernahme, die andere `vergeben`; mit gehaltener Sperre (A schläft 3 s vor dem Commit) wartet B und bekommt danach `vergeben`. Die Probe zeigt **nicht**, dass `UPDLOCK` zusätzlich zu `HOLDLOCK` nötig ist (auch `HOLDLOCK` allein gab saubere Runden); es bleibt als Hausregel (X00007), weil zwei Leser mit einer Bereichssperre `S` beim Einfügen verklemmen könnten.
**Ergänzt**: ADR-0007 (Meldung nach dem Commit), ADR-0014 (Historie), ADR-0049 (Person per Id), ADR-0072 (handelnde Person), ADR-0088 (Wirkung), ADR-0089 (Sichtbarkeit), ADR-0091 (Durchgriff), ADR-0092 (Vorbild eigene Ressource ohne Versionssprung), ADR-0097 (Filter `reserviert`)

## Kontext

**Bestand (Zweig `karte/37` = `main` 7aaac5b2, gelesen 2026-12-14; ADR-Nummern über `main` und alle `karte/*`: höchste 0098 auf `karte/36`; A-Nummern: höchste A00153 auf `karte/36`; Migrationen: höchste 0046 auf `karte/298`, `0047` ist für `karte/35` vorgesehen)**:

- **Es gibt keine Reservierung im Code.** Treffer für „reserv“ in `Source/` sind Port- und Sperrbegriffe (`Infotakt.Reserviere`); der Kopf `X-KanbanE-Instanz` wird von nichts gelesen (er steht nur im Auftrag, in D00018 und im Fertig-Kriterium). `dbo.Aufgabe` trägt weder Spalten noch Tabelle dafür. Die Uhr ist `TimeProvider` (ein Parameter der Interactors, in Tests `GestellteUhr`); `AufgabeLesen` hat heute **keine** Uhr (`AufgabeLesen.cs:10`).
- **Die Nachbarn zeigen das Muster**: `dbo.AufgabeFortschritt` (ADR-0067) und `dbo.AufgabeCommit` (ADR-0092) sind eigene Tabellen je Aufgabe mit Fremdschlüssel auf `Aufgabe(Id)`, eigener Schreiber im Topic Aufgaben, **ohne** Versionssprung (ADR-0048 Festlegung 4), Meldung `aufgabe.geaendert` je Board nach dem Commit. Schreibwege nennen `.Wirkung(Wirkungen.AufgabeBearbeiten)` und `.AuchMitKey()`; `Bearbeitungsrecht.Gilt` ist die eine Regel (Superadmin immer, sonst `bearbeiten` auf einem Board der Aufgabe — der Durchgriff aus ADR-0091 ist darin schon enthalten).
- **Die handelnde Person** kommt aus `AngemeldeterBenutzer.HandelndePersonId` (ADR-0072); `Handelnder` trägt `Personenart` (`Mensch`, `Agent`), `AngemeldeterBenutzer` bei Sitzung nicht — die Art einer eigenen Person liegt nur in `dbo.Person`.
- **Der Auftrag** („Reservierungen und Ziehen“, „Factory-Instanz“): jede Instanz nennt eine selbst gewählte Kennung im Kopf `X-KanbanE-Instanz`; „zwei Instanzen bekommen nie dieselbe Karte“; Menschen sehen Reservierungen als Schloss und können sie freigeben; Archivieren entfernt die Reservierung; die Factory-Instanz reserviert bei der Vergabe mit **einer** Kennung für alle Rollen („hält die eine Reservierung, bis der letzte fertig ist“), gibt bei Ergebnis, Abbruch oder Timeout frei und **erneuert** nach 24 h.
- **Das Vorbild** (kanbanD, nur gelesen): `src/dienst/reservierung.rs` — frei oder abgelaufen → reserviert, eigene Instanz → verlängert, fremde gültige → 409 mit Inhaber; freigeben darf die eigene Instanz oder ein Mensch, die fremde Instanz eines Agenten bekommt 409, keine Reservierung 404; „eine fremde Reservierung sperrt nur Reservieren und Ziehen“; `RESERVIERUNG_MINUTEN = 1440`, gültig solange `< 1440`. Dort sichert ein Prozess-Mutex die Atomarität, und die Instanz ist reiner Text („schützt vor Versehen, nicht vor Angriffen“).
- **ADR-0097 Nr. 7 und 10** (`karte/35`): der Filter heißt `reserviert=ja|nein`, „abgelaufene Reservierung (24 h) zählt als frei — Regel legt I0037 fest“; F0114 (Filter) braucht I0037 und wird nach dem Merge dieser Karte gebaut. (Der Auftrag der Karte nennt den Filter „reservierung“; es gilt der Name der ADR-0097.)

**Qualitätsszenarien, die den Schnitt treiben**:

1. **Wettlauf** — Zwei Instanzen reservieren dieselbe freie Aufgabe gleichzeitig (je 20 Aufrufe): genau eine Instanz hält sie, jeder Aufruf der anderen bekommt 409, es gibt eine Zeile und eine Historienzeile.
2. **Ablauf** — Die Reservierung von `lauf-7` ist 24 h alt (Uhr gestellt): sie erscheint weder im Lesen noch im Filter, `lauf-8` reserviert mit 200 (übernommen), die Zeilenzahl bleibt 1.
3. **Wiederholbar** — Die Factory erneuert nach einem Abbruch (gleicher Benutzer, gleiche Instanz, andere Rolle als Person): 200, `Beginn` neu, Person neu, keine Historienzeile, keine Meldung; zweimal freigeben: beide 204, das zweite ohne Wirkung.
4. **Eingeladen heißt nur sehen, unsichtbar heißt nicht vorhanden** — `jb` (eingeladen) bekommt auf beiden Wegen mit Sitzung und Key 403, der Stand bleibt; wer die Aufgabe nicht sieht, bekommt 404 byte-gleich zu „gibt es nicht“, **auch ohne** Instanz-Kopf.
5. **Ein Mensch im Fenster wird nicht gestört** — Ein Agent reserviert, während `mi` die Beschreibung bearbeitet: `mi`s Speichern bekommt kein `aufgabe.veraltet`.
6. **Fremd freigeben nur als Mensch** — Ein Agent mit `lauf-8` gibt eine Reservierung von `lauf-7` frei: 409, Zeile unverändert; `mi` (Mensch, `bearbeiten`) gibt sie frei: 204; der Superadmin ohne Boardrecht: 204.
7. **Arbeit je Aufruf bleibt konstant** — Neu, verlängert, übernommen, vergeben: dieselbe feste Zahl von Datenbankaufrufen, unabhängig von der Zahl der Reservierungen.

## Optionen

### Frage 1 — Wo steht die Reservierung

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | Spalten an `dbo.Aufgabe` (`ReserviertVonPersonId`, `ReserviertInstanz`, `ReserviertSeit`) | keine neue Tabelle, ein Lesen; der bedingte `UPDATE` ist trivial | die breite Aufgabenzeile wird von Reservieren und `PATCH` gemeinsam gesperrt; die Spalten gehören dem Aufgabenschreiber (Datenhoheit: zwei Schreiber an einer Zeile); der Filter braucht einen gefilterten Index auf der größten Tabelle |
| **B** | **Eigene Tabelle `dbo.AufgabeReservierung` mit einer Zeile je Aufgabe, `PRIMARY KEY (AufgabeId)`.** Gewählt | ein Schreiber (der Baustein); der Primärschlüssel ist die Wettlauf-Linie der Datenbank; ADR-0067 und ADR-0092 haben denselben Zuschnitt; Fremdschlüssel auf `Person` und `Benutzer` (ADR-0049); die Tabelle ist klein (höchstens eine Zeile je jemals reservierter Aufgabe) | eine Migration und ein Join mehr beim Lesen |
| C | Zustand aus der Historie ableiten (letzte `aufgabe.reserviert` ohne spätere `aufgabe.freigegeben`, Frist berechnet) | keine zweite Quelle | jede Frage „wer hält?“ liest die Historie, der Wettlauf hat keine Datenbank-Linie, die Historie ist nur anhängend (ADR-0014) und dient nicht als Sperre |
| D | Im Prozessspeicher (wie `Infotakt`) | schnell, keine Migration | ein Neustart löscht alle Sperren — zwei Agenten nähmen nach dem Start dieselbe Karte; die Vision verlangt, dass eine Sicherung den Zustand umfasst |

Gewählt B: nur sie hält den Wettlauf in der Datenbank, trennt den Schreiber von der Aufgabe und überlebt den Neustart.

### Frage 2 — Wie wird der Wettlauf entschieden

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Bedingtes `UPDATE` (nur eigene oder abgelaufene Zeile) und, wenn es keine Zeile traf, `INSERT … WHERE NOT EXISTS (… WITH (UPDLOCK, HOLDLOCK))`, beides in einer Transaktion; der Primärschlüssel ist die zweite Linie.** Gewählt | die Entscheidung steht in der Anweisung, kein Lesen-dann-Schreiben; wiederverwendbar für „Ziehen“ (#38), ohne Aufgabenzeilen zu sperren; die Probe oben zeigt es unter `READ_COMMITTED_SNAPSHOT` | zwei Anweisungen im Fall „keine Zeile“; die Fälle neu, verlängert, übernommen kommen aus `OUTPUT deleted.*` bzw. aus der Zeilenzahl |
| B | Zeile der Aufgabe mit `UPDLOCK` sperren, Reservierung lesen, entscheiden, schreiben | liest sich wie das Muster der Herkunft | jeder Versuch sperrt die Aufgabenzeile gegen `PATCH`, Bewegen und Kommentare; „Ziehen“ müsste viele Aufgabenzeilen sperren |
| C | Prozess-Sperre in C# (`lock`) wie in kanbanD | einfach | gilt nur, solange genau ein Prozess läuft (Leitplanke: ja), verdeckt die Datenbank als Wahrheit; ein Test mit zwei Läufern auf einer Datenbank sähe es nicht |
| D | Optimistisch: `rowversion`, bei Konflikt wiederholen | keine Sperre | Wiederholungsschleife (X00007: keine), Verlierer-Latenz, mehr Pfade zu testen |

Gewählt A.

### Frage 3 — Wem gehört eine Reservierung

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | Die Instanz-Kennung allein (Vorbild) | genau der Wortlaut des Auftrags | zwei Benutzer, die zufällig `lauf-1` wählen, erneuern und lösen gegenseitig ihre Sperren — „zwei Instanzen bekommen nie dieselbe Karte“ gilt dann nur, solange niemand eine Kennung doppelt wählt |
| **B** | **`(Benutzer des Keys oder der Sitzung, Instanz)`.** Gewählt | eine Kennung ist je Benutzer gültig; die Kennung eines anderen Benutzers kollidiert nicht, löst nicht und erneuert nicht; die Factory (ein Key für alle Rollen) ist unberührt | dieselbe Kennung unter zwei Keys **desselben** Benutzers gilt als dieselbe Instanz (gewollt: der Benutzer hat sie so benannt); die Kennung ist kein Geheimnis und kein Ausweis |
| C | An die `KeyId` binden | strenger | ein neu ausgestellter Key (Rotation) kann seine eigenen Reservierungen nicht mehr lösen, nur noch ein Mensch |

Gewählt B (PO-Frage 2).

### Frage 4 — Frist, Uhr und Ablauf

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Frist als reine Operation (`Reservierungsfrist`, 24 h, lebend ⇔ `jetzt − Beginn < 24 h`); „jetzt“ kommt als `TimeProvider` in den Interactor und als Parameter `@Jetzt` in jedes SQL; abgelaufene Zeilen werden nie gelöscht, nur nicht mehr gelesen und beim nächsten Reservieren überschrieben.** Gewählt | ein stellbarer Provider reicht für den Integrationstest („Uhr gestellt“); kein Hintergrundlauf, kein Zeitfenster zwischen Ablauf und Aufräumen; `Beginn` statt `Ablauf` zu speichern lässt den Akzeptanztest die Zeile in der Test-Datenbank um 25 h zurückschieben | die Regel steht in C# **und** im SQL-Fragment des Lesens (zweite Ausdrucksform — Äquivalenzwächter an der Grenze, Festlegung 2); eine nie wieder berührte abgelaufene Zeile bleibt liegen (begrenzt durch die Zahl der Aufgaben) |
| B | Ein Hintergrundlauf löscht abgelaufene Zeilen | Tabelle immer sauber | ein neuer Dauerbetrieb im Programm (Start, Gesundheit, Fehlerpfad); ein Lesen zwischen Ablauf und Lauf müsste die Frist trotzdem prüfen |
| C | Die Datenbankzeit (`SYSDATETIMEOFFSET()`) im SQL | keine Uhr im Interactor | ein Test kann die Zeit nicht stellen; Hausregel: „jetzt“ kommt über den Provider |
| D | Ein Uhrschalter im Programm (Umgebungsvariable) für die Akzeptanztests | „Uhr gestellt“ über den ganzen Weg | ein Schalter im ausgelieferten Programm, der die Zeit der Instanz verbiegt (Angriffsfläche, Betriebsrisiko) für einen einzigen Test; der Provider im Interactor und die Verschiebung von `Beginn` decken ihn ab |

Gewählt A.

### Frage 5 — Wer gibt frei

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Die eigene Instanz (Benutzer und Kennung) oder ein Mensch (die handelnde Person hat die Art `Mensch`), jeweils mit dem Recht `bearbeiten` (Eingeladene nie, #89; der Superadmin über den Durchgriff, #93). Die fremde Instanz eines Agenten bekommt 409.** Gewählt | Wortlaut von Vision und Vorbild; die Frage „Mensch?“ stützt sich auf die Person, nicht auf einen Kopf | ein Agent, der mit dem Key eines Menschen **ohne** `X-KanbanE-Wer` arbeitet, ist dieser Mensch (ADR-0072: eigene Person immer erlaubt) und gibt damit jede frei |
| B | Jeder mit dem Recht `bearbeiten` | einfachste Regel | der Schutz „zwei Instanzen“ wäre mit jedem Aufruf zu brechen |
| C | Fremde Reservierungen gibt nur ein Administrator des Boards frei | enger | Menschen mit `bearbeiten` sähen das Schloss und könnten es nicht lösen (Vision: „Menschen … können sie freigeben“) |

Gewählt A (PO-Frage 1).

### Frage 6 — Historie, Meldung, Version

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Eine Historienzeile nur bei einem Wechsel des Halters (`aufgabe.reserviert` bei neu und übernommen, `aufgabe.freigegeben` beim Lösen eines lebenden Schlosses), genau dann eine Meldung `aufgabe.geaendert` je Board nach dem Commit; Verlängern und Freigeben ohne Schloss schreiben nichts; keine `Version + 1`.** Gewählt | die Historie sagt, wer wann das Schloss hielt und **wer es als Mensch löste**, ohne bei jeder Erneuerung der Factory eine Zeile zu füllen; Szenario 5 | die Anzeige „läuft ab“ ändert sich bei einer Verlängerung ohne Meldung — ein offenes Fenster zeigt das alte `laeuftAb` bis zum nächsten Lesen (nur eine Zeitangabe) |
| B | Keine Historie (wie Fortschritt) | spart Zeilen | ein von einem Menschen gelöstes Agenten-Schloss bliebe ohne Spur |
| C | Eine Zeile je Aufruf | vollständig | die Factory erneuert je Auftrag; viele Zeilen je Karte ohne Aussage |

Gewählt A.

## Entscheidung

**Gewählt: 1 B, 2 A, 3 B, 4 A, 5 A, 6 A.** Die Reservierung ist eine eigene Ressource der Aufgabe, wie Fortschritt und Commit-Verweise: eine Tabelle mit einer Zeile je Aufgabe, ein Schreiber, ein Weg zum Setzen und einer zum Lösen, kein Einfluss auf die Version. Den Wettlauf entscheidet die Anweisung in der Datenbank. Eine Reservierung ist ein **kooperatives** Schloss: sie sperrt nur Reservieren (und „Ziehen“, #38), nie Bewegen, Ändern, Kommentieren oder Zeiten (Vorbild; Auftrag „Menschen sehen am Schloss, was gerade läuft“).

Was überwiegt: der Auftrag verlangt „nie dieselbe Karte“ (Datenbank-Linie), ein Neustart darf es nicht vergessen (Tabelle), ein Mensch im Fenster darf nicht gestört werden (keine Version), und die Frist muss in einem Test stellbar sein (Provider). Was ich bewusst in Kauf nehme:

- **Die Kennung ist kein Ausweis.** Wer dieselbe Kennung unter demselben Benutzer nennt, ist dieselbe Instanz. Die Bindung an den Benutzer (Frage 3 B) schließt den Zufallstreffer zwischen Benutzern aus, nicht den Angriff durch jemanden, der den Key des Besitzers hat — der darf ohnehin alles, was dieser darf.
- **Keine Obergrenze je Instanz.** Ein Key mit `bearbeiten` kann viele Karten reservieren und „Ziehen“ anderer Instanzen ausbremsen, bis ein Mensch sie löst; derselbe Bearbeiter kann die Karten ohnehin verschieben oder ändern. Eine Obergrenze ist ein eigener Regelfall und kommt erst, wenn der Betrieb es zeigt (Früh-Indikator im Pre-Mortem).
- **Eine abgelaufene Zeile bleibt liegen**, bis jemand sie überschreibt oder die Aufgabe archiviert wird (I0111). Sie ist unsichtbar (Lesen und Filter prüfen die Frist), aber vorhanden; die Tabelle wächst höchstens mit der Zahl der Aufgaben.
- **Ein Agent mit dem Key eines Menschen ohne Wer-Kopf** gilt als Mensch (ADR-0072) und kann jede Reservierung lösen.
- **Freigeben ohne Schloss ist 204, nicht 404** (Abweichung vom Vorbild): die Factory gibt nach Abbruch und nach Ablauf frei, ohne zu wissen, ob das Schloss noch steht; ein 404 wäre dort ein Fehler, der keiner ist.

## Festlegungen

1. **Tabelle** (Migration, Nummer beim Bau gegen `main` und alle `karte/*` prüfen; heute 0046 auf `karte/298`, 0047 für `karte/35`): `dbo.AufgabeReservierung (AufgabeId UNIQUEIDENTIFIER NOT NULL, BenutzerId INT NOT NULL, PersonId INT NOT NULL, Instanz VARCHAR(64) COLLATE Latin1_General_100_BIN2 NOT NULL, Beginn DATETIMEOFFSET NOT NULL)`; `PRIMARY KEY (AufgabeId)`; `FK → dbo.Aufgabe(Id)`, `FK → dbo.Benutzer(Id)`, `FK → dbo.Person(Id)` ohne Kaskade; `CHECK (DATALENGTH(Instanz) BETWEEN 1 AND 64 AND Instanz NOT LIKE '%[^A-Za-z0-9._-]%')` (binäre Kollation: kein Falten). Kein weiterer Index (die Tabelle ist klein; die Boardliste von I0074 misst und entscheidet). **Datenhoheit**: der Baustein `Aufgabe Reservierung` (A00154) ist der einzige Schreiber; Lesen und Filter greifen nur lesend zu, die Archivierung (I0111) löscht die Zeile in ihrer Transaktion über eine Operation des Bausteins. Der Schema-Wächter aus ADR-0049 (Fremdschlüssel nur auf Primärschlüssel, keine Spalte `*Kuerzel*`) bleibt grün: `PersonId` und `BenutzerId`, nie ein Kürzel.
2. **Frist**: `Reservierungsfrist.Dauer = 24 h` steht einmal; lebend ⇔ `jetzt − Beginn < 24 h` (genau 24 h ist frei, wie „nach 24 h ist sie frei“; ein Beginn in der Zukunft nach einem Uhrsprung zurück gilt als lebend, ohne Sonderregel). Zweite Ausdrucksform für Mengen: das SQL-Fragment `Reservierungssicht.Lebend` (`r.Beginn > DATEADD(HOUR, -24, @Jetzt)`), das Lesen, der Filter `reserviert=ja|nein` (F0114, ADR-0097 Nr. 7) und der Versuch nehmen; **Äquivalenzwächter** (Gelerntes „Regel in zwei Sprachen — Grenzwerte abgleichen“): `Beginn` = `jetzt − 24 h + 1 Tick`, `jetzt − 24 h`, `jetzt − 24 h − 1 Tick`, `jetzt`, `jetzt + 1 h` gegen beide Ausdrucksformen. „Jetzt“ kommt aus `TimeProvider`, nie aus `SYSDATETIMEOFFSET()`.
3. **Instanz-Kopf**: `X-KanbanE-Instanz`, höchstens einmal, nicht leer, `^[A-Za-z0-9._-]{1,64}$`, ordinal, nie gefaltet, nie getrimmt (über HTTP/1.1 schneidet Kestrel Rand-Leerraum, über HTTP/2 wäre er ungültig — wie beim Wer-Kopf, A00120). Reine Operation `Instanzkennung.Lies(StringValues)` → `KeinKopf | Kennung(text) | Ungueltig` im Baustein; sie wird **am Adapter** der beiden Wege (und von #38) gelesen, nicht in `Anmeldepflicht`, und fließt nie in Rechte, Sichtbarkeit, Mandant oder `Instanzrecht`.
4. **Besitz**: `Halter(BenutzerId, Instanz)`; „eigene Reservierung“ ⇔ beide gleich. Die Person der Zeile ist die **handelnde** Person des letzten Setzens (`HandelndePersonIdPflicht`); sie wechselt bei einer Verlängerung mit der Rolle der Factory, ohne dass der Besitz wechselt.
5. **Reservieren** — `POST /api/aufgaben/{guid}/reservierung`, ohne Körper, `.AuchMitKey()`, kein `.AuchBeiPasswortpflicht()`, `.Wirkung(Wirkungen.AufgabeBearbeiten)`. **Reihenfolge der Abweisungen**: 401 → Kennung (`400 aufgabe.ungueltig`) → Körper (`413 anfrage.zu-gross`, jeder Inhalt `400 anfrage.ungueltig`) → Form des Kopfes, **wenn er da ist** (`400 instanz.ungueltig`, für jeden, auch ohne Sicht) → in **einer Transaktion**: sichtbar (`404 aufgabe.nicht-gefunden`, byte-gleich, Boardzustand wie `SiehtDieAufgabe`) → Recht (`403 recht.fehlt`, `Bearbeitungsrecht.Gilt`) → Kopf fehlt (`400 instanz.fehlt`) → Versuch. Der **Fehler „Kopf fehlt“ steht hinter Sicht und Recht**, damit der Allquantor-Test des Eingeladenen (ADR-0088) und der Sichtbarkeitstest (ADR-0089) ohne Kopf 403 bzw. 404 sehen. **Versuch** (eine Operation `Reservierungsablage.VersucheAsync(tx, aufgabeId, halter, personId, jetzt)`): (a) `UPDATE dbo.AufgabeReservierung SET BenutzerId, PersonId, Instanz, Beginn = @Jetzt OUTPUT deleted.BenutzerId, deleted.Instanz, deleted.Beginn WHERE AufgabeId = @A AND ((BenutzerId = @B AND Instanz = @I) OR NOT Lebend)`; eine Zeile ⇒ `Verlaengert` (alte Zeile lebend und eigen) oder `Uebernommen` (alte Zeile abgelaufen); (b) keine Zeile ⇒ `INSERT … SELECT … WHERE NOT EXISTS (SELECT 1 FROM dbo.AufgabeReservierung WITH (UPDLOCK, HOLDLOCK) WHERE AufgabeId = @A)`; eine Zeile ⇒ `Neu`, keine ⇒ `Vergeben` (eine lebende fremde Zeile steht da). Eine `2627`-Verletzung (zweite Linie) gilt wie `Vergeben`. Antwort **200** mit der Angabe der Reservierung (`person {kuerzel, name}`, `instanz`, `beginn`, `laeuftAb`, UTC, ISO 8601) für `Neu`, `Verlaengert` und `Uebernommen`; **`409 reservierung.vergeben`** ohne Inhaber im Körper (der Halter steht im Lesen der Aufgabe, jeder mit Leserecht sieht ihn).
6. **Freigeben** — `DELETE /api/aufgaben/{guid}/reservierung`, ohne Körper, sonst wie 5, der Kopf ist **optional** (ist er da, gilt die Form). In der Transaktion: sichtbar → Recht → die Zeile mit `UPDLOCK` lesen; **keine Zeile oder eine abgelaufene** ⇒ `204` ohne Wirkung (nichts geschrieben, nichts gemeldet); **lebend** und (`Halter` gleich oder die handelnde Person hat in `dbo.Person` die Art `Mensch`, in der Transaktion gelesen, nie aus einem Kopf) ⇒ Zeile löschen, Historienzeile, `204`; lebend und fremd und Agent ⇒ `409 reservierung.vergeben`. Ein Mensch gibt nach dem Recht `bearbeiten` jede frei; der Superadmin über den Durchgriff (ADR-0091) ohne eigene Zeile im Code.
7. **Kooperativ**: nichts außer Reservieren (und „Ziehen“) liest die Zeile; Bewegen, Ändern, Kommentieren und Zeiten antworten wie ohne Schloss. **Keine** `Version + 1`, kein `GeaendertAm` an der Aufgabe, kein `aufgabe.veraltet` durch Reservieren (ADR-0048 Festlegung 4).
8. **Historie und Meldung**: `aufgabe.reserviert` bei `Neu` und `Uebernommen` — `NeuerWert {"instanz":"lauf-7","personId":12}`, bei `Uebernommen` zusätzlich `AlterWert` mit Kennung und `personId` des abgelaufenen Halters; `aufgabe.freigegeben` beim Lösen eines lebenden Schlosses — `AlterWert {"instanz":…,"personId":…}`, `NeuerWert` leer; Benutzer und handelnde Person der Zeile wie überall (`PersonId` aus `HandelndePersonId`). `Verlaengert` und `204` ohne Schloss: keine Zeile, keine Meldung. Nach dem Commit je nicht gelöschtem Board **eine** Meldung `aufgabe.geaendert` (Art besteht, keine Änderung an `strom.js`; ADR-0007).
9. **Lesen** (A00098, `GET /api/aufgaben/{guid}` und der Direktweg über Kreis und Nummer): `reservierung` ist `null` oder `{person: {kuerzel, name}, instanz, beginn, laeuftAb}`; eine abgelaufene Zeile ergibt `null` — die Antwort ist **byte-gleich** zu der einer nie reservierten Aufgabe. `AufgabeLesen` bekommt `TimeProvider` (Konstruktor); die Zeile kommt über `LEFT JOIN` im selben Kopf-Lesen (kein zusätzlicher Datenbankaufruf; der Abfragezähler der Leseantwort bleibt stehen). Jeder mit Leserecht sieht Halter und Kennung (Eingeladene eingeschlossen: das Schloss ist Information, keine Handlung); die Person erscheint mit dem **heutigen** Kürzel und Namen (Umbenennen und Stilllegen wirken beim Lesen, ADR-0049).
10. **Grenzen**: beide Wege lesen keinen Körper — es gilt `Leerkoerper` (höchstens 16 KiB vor dem Puffern, darüber `413 anfrage.zu-gross`, jeder Inhalt darunter `400 anfrage.ungueltig`); **Grenzprobe fürs Gate**: `Content-Length: 16385` und chunked mit 1 MiB ⇒ 413, ein Byte Inhalt ⇒ 400, auf beiden Wegen; Kopf höchstens 64 Zeichen. Keine Obergrenze der Reservierungen je Benutzer oder Instanz.
11. **Protokoll** (X00001): `aufgabe.reserviert aufgabeId benutzerId ergebnis=neu|verlaengert|uebernommen instanzLaenge`, `aufgabe.freigegeben aufgabeId benutzerId ergebnis=freigegeben|ohne-schloss`, `aufgabe.abgewiesen grund` (`instanz.ungueltig`, `instanz.fehlt`, `reservierung.vergeben`, `recht.fehlt`, `aufgabe.nicht-gefunden`); die Kennung steht **nie** im Wortlaut im Protokoll, nur ihre Länge (Gelerntes „Benutzereingaben im Log“).
12. **Beschreibung** (A00111-Muster): beide Wege tragen den Kopf `X-KanbanE-Instanz` als Parameter, die Fehlerliste und `.Beschreibe(…)` in zwei Sätzen; Kurzform ≤ 24 576 B und Vollform ≤ 49 152 B werden **nie angehoben** — der Zuwachs ist je Weg eine Kurzform-Zeile mit den vier Pflicht- und den drei Wirkungsfeldern; die Probe misst vorher/nachher gegen die Schwelle 22 118 B, steht das Maß darüber, löst das die Karte „Kurzform kompakter“ aus (R00134), nie eine Anhebung.
13. **Vertrag für „Ziehen“ (#38)**: dieselbe Operation `VersucheAsync` je Kandidat in der Transaktion des Ziehens; „die eigene zählt als frei“ ist `Halter` gleich oder nicht lebend; die Auswahl der obersten freien Karte ohne Warten auf fremde Sperren (`READPAST`) und die Zuständigkeit sind Sache von #38.
14. **Vertrag für F0114 (Filter `reserviert=ja|nein`)**: der Filter nimmt `Reservierungssicht.Lebend` mit `@Jetzt` aus dem Provider, nicht eine eigene Zeitrechnung; ein Wert außerhalb von `ja|nein` ist `400 lesen.filter-ungueltig` (ADR-0097). Ein Filter nach Instanz („welche Karten hält meine Kennung?“) ist **nicht** Teil dieser Karte (Vorschlag im Bericht).
15. **Archivieren und Löschen**: I0111 (Archivieren, Auftrag „entfernt die Reservierung“) löscht die Zeile in seiner Transaktion über eine Operation des Bausteins; das Löschen eines Boards lässt Aufgaben ohne Platz zurück, deren Zeile unsichtbar bleibt (404 für jeden Weg) und folgenlos ist.

## Konsequenzen

**Positiv:**
- Zwei Instanzen bekommen nie dieselbe Karte, auch nach einem Neustart und mit zwei Läufern auf derselben Datenbank (Szenario 1; Probe).
- Die Factory kann nach jedem Abbruch dasselbe wiederholen und dieselbe Kennung für alle ihre Rollen nutzen (Szenario 3).
- Ein Mensch kann jedes Schloss lösen und hinterlässt eine Spur (Szenario 6); ein Mensch im Fenster wird nie „veraltet“ (Szenario 5).
- „Ziehen“ (#38), der Filter (F0114) und die Anzeige (I0074) bauen auf Tabelle, Frist, Fragment und Operation auf, ohne eine Entscheidung zu wiederholen.

**Negativ / in Kauf zu nehmen:**
- Zwei Ausdrucksformen der Frist (C# und SQL-Fragment) brauchen den Äquivalenzwächter.
- `AufgabeLesen` bekommt einen Konstruktorparameter; Start und Tests ändern sich mit.
- Die Anzeige „läuft ab um …“ eines offenen Fensters kann nach einer Verlängerung bis zum nächsten Lesen veraltet sein.
- Kein Weg „Reservierungen meiner Kennung“ und keine Liste je Board bis I0074 — ein Agent, der seine Kennung nach einem Absturz behält, sucht die Karten über `GET /api/aufgaben?reserviert=ja` und die Leseantwort.

**Durchsetzung:** Integrationstest mit Haken zwischen Versuch (a) und (b) (zwei Aufrufe, deterministisch — nicht über Threads mit Barrier) und Mutanten „Bedingung `NOT Lebend` weg → zweiter überschreibt“, „`WHERE NOT EXISTS` weg → `2627` als 500“, „Besitz ohne Benutzer → fremde Kennung erneuert“; Zählertest „Datenbankaufrufe je Aufruf konstant in den vier Fällen“; Äquivalenzwächter der Frist (Festlegung 2); Allquantor-Tests aus ADR-0088 (Eingeladener, ohne Kopf) und ADR-0089 (unsichtbar, ohne Kopf, byte-gleich) laufen über die neuen Wege, sobald sie in der Wegliste stehen; Test „Lesen vor und nach Ablauf byte-gleich zu nie reserviert“; Test „Version und `GeaendertAm` unverändert, Meldung erst nach dem Commit“; Architekturtest „einziger Schreiber der Tabelle“ und „kein `SYSDATETIME`, `GETDATE`, `UtcNow` im Baustein“; Schema-Wächter ADR-0049.

## Pre-Mortem

1. **Das Schloss hält nicht.** Ein Weg, der die Zeile liest und danach schreibt (Ziehen oder ein später gebauter Weg), umgeht die Bedingung des `UPDATE`. Früh-Indikator: ein zweiter Schreiber von `AufgabeReservierung` neben dem Baustein. Gegenmittel: Architekturtest „einziger Schreiber“; #38 ruft `VersucheAsync`.
2. **Die Frist weicht auseinander.** Lesen sagt „frei“, der Versuch sagt „vergeben“ (zwei Ausdrucksformen). Früh-Indikator: ein Test an der Grenze 24 h fehlt oder prüft nur eine Form. Gegenmittel: Äquivalenzwächter über denselben Satz Beginnwerte.
3. **Die Zeit kommt von zwei Uhren.** Ein Pfad nimmt `SYSDATETIMEOFFSET()` oder `DateTimeOffset.UtcNow`. Früh-Indikator: ein Test mit gestellter Uhr, der nur einen der Pfade stellt. Gegenmittel: `@Jetzt` ist in jedem SQL des Bausteins Parameter (Grep-Test).
4. **Ein Mensch lässt sich nicht von einem Agenten unterscheiden.** Ein Agent arbeitet mit dem Key eines Menschen ohne Wer-Kopf und löst fremde Schlösser. Früh-Indikator: Historienzeilen `aufgabe.freigegeben` mit Person `Mensch`, die dieser nicht kennt. Gegenmittel: die Regel aus ADR-0072 (Agenten immer mit Wer-Kopf), nicht dieser Baustein; die Historienzeile nennt die handelnde Person.
5. **Die Hortung.** Ein Agent reserviert alle Karten und lässt „Ziehen“ leer laufen. Früh-Indikator: die Zahl lebender Reservierungen je Benutzer wächst über die Zahl der laufenden Aufträge. Gegenmittel (nicht jetzt): eine Obergrenze je Benutzer als eigene Entscheidung; bis dahin löst ein Mensch.
6. **Der Allquantor-Test fährt ohne Kopf und sieht 400.** Die Prüfung „Kopf fehlt“ steht vor Sicht oder Recht. Früh-Indikator: der Eingeladene auf `POST …/reservierung` bekommt 400 statt 403, der Unsichtbare 400 statt 404. Gegenmittel: Festlegung 5 mit je einer Probe dafür.

## Fragen an den PO — mit Empfehlung (ohne Antwort gilt die Empfehlung)

1. **Wer darf eine fremde Reservierung freigeben?** Empfehlung: jeder **Mensch** mit dem Recht `bearbeiten` auf einem Board der Aufgabe, dazu der Superadmin (Durchgriff); die fremde Instanz eines Agenten nie; Eingeladene nie. Alternative: nur Administratoren des Boards (Frage 5 C) — dann könnte ein Bearbeiter ein Schloss sehen und nicht lösen.
2. **Gehört eine Instanz-Kennung zu einem Benutzer?** Empfehlung: ja — eine Reservierung gehört dem Paar (Benutzer des Keys, Kennung); die Factory nutzt einen Key für alle Rollen und ist nicht betroffen. Alternative: die Kennung allein (wie kanbanD) — zwei Benutzer mit gleicher Kennung teilten dann ein Schloss.
3. **Freigeben ohne Reservierung?** Empfehlung: `204` (wiederholbar, auch nach Ablauf). Alternative: `404` wie kanbanD — die Factory müsste den Fehler beim Aufräumen schlucken.

## Quellen / Bezüge

- Code (Bestand `main` 7aaac5b2): `Source/KanbanE.BL/Aufgaben/Fortschritt/AufgabeFortschrittAendern.cs` (Transaktion, Haken, Meldung), `Source/KanbanE.Web/Aufgaben/Aufgabenfortschrittsendpunkt.cs` und `Leerkoerper.cs` (Wege ohne Körper), `Source/KanbanE.BL/Aufgaben/Bearbeitungsrecht.cs`, `Source/KanbanE.BL/Benutzer/AngemeldeterBenutzer.cs`, `Benutzer/Handelnde/Handelnder.cs`, `Source/KanbanE.BL/Personen/Personenart.cs`, `Source/KanbanE.BL/Aufgaben/Lesen/AufgabeLesen.cs:10` und `AufgabenleseRepository.cs:25–60` (Kopf-Lesen), `Source/KanbanE.BL/Ereignisse/EreignisRepository.cs:167–203` (Historienzeilen), `Source/KanbanE.Web/Api/Wirkungen.cs`, `Source/KanbanE.AcceptanceTests/Testsprache/Api/Endpunktgrenzen.cs`, `Source/KanbanE.BL/Migrationen/0045_aufgabe_commit.sql`
- Vorbild (nur gelesen): `~/Projekte/kanbanD/src/dienst/reservierung.rs`, `src/modell/aufgabe.rs:109–130`, `src/web/endpunkte.rs:114, 135–137`; `Dokumentation/Vorgaenger/kanband/herkunft.md` H311, H329–H331, H334, H336
- Dokumente: `Dokumentation/Auftrag/kanbanE-auftrag.md` (Abschnitte „Reservierungen und Ziehen“, „Factory-Instanz“, „Archivieren“), D00018 Agent, WBS I0037, I0038, I0074, I0035/F0114, I0111, I0089, I0090, I0093
- ADRs: 0007, 0014, 0048, 0049, 0054, 0064, 0067, 0072, 0073, 0088, 0089, 0090, 0091, 0092; ADR-0097 (`karte/35`) und ADR-0098 (`karte/36`); Aspekte X00001, X00004, X00007, X00012; Bausteine A00031, A00098, A00111, A00120, A00143, A00144, A00146, A00154 (neu)
