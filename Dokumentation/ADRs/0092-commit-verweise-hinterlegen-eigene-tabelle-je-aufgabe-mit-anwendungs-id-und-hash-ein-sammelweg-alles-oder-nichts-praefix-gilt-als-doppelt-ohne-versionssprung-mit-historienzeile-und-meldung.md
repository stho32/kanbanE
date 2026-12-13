# ADR-0092: Commit-Verweise hinterlegen — eigene Tabelle je Aufgabe mit Anwendungs-Id und Hash in fester Reihenfolge, ein Sammelweg `POST /api/aufgaben/{guid}/commits` mit alles oder nichts, ein Präfix gilt als doppelt, kein Versionssprung, eine Historienzeile und eine Meldung je Aufruf, Entfernen einer Anwendung zählt Commit-Verweise mit

**Status**: Akzeptiert — Fragen an den PO unten mit Empfehlung (ohne Antwort gilt die Empfehlung)
**Datum**: 2026-12-13
**Entscheider**: Claude (autonom, architekt, Karte #122 I0122, Lauf 122-architekt-1)
**Kontext-Anforderung**: — (WBS I0122; Auftrag „Arbeit hinter der Karte / Commits“; Vision Leitplanken 3, 6, 7, 11; Betreiber-Regel 2026-12-02 „in der Datenbank nie per Kürzel verweisen“; F30, Antwort des Betreibers 2026-11-28)
**Erprobt durch**: — (Bestand per Lesen belegt; jede Festlegung ist je Test prüfbar, keine Annahme braucht eine Wegwerf-Probe)
**Ergänzt**: ADR-0040 (Register: I0122 ist einer der drei Leser), ADR-0048 (Entscheidungen 3, 4, Festlegung 2: `ansichten`), ADR-0049 (Verweise per Primärschlüssel), ADR-0064 (Key-Regel), ADR-0067 (Vorbild ohne Versionssprung)

## Kontext

**Bestand (Zweig `karte/122` = `main` 3e037113, gelesen 2026-12-13; ADR-Nummern über `main` und alle 14 `karte/*`: höchste 0091 auf `karte/93`, A-Nummern: höchste A00146 auf `karte/93`, Migrationen: höchste 0044 auf `main`)**:

- **Es gibt keine Commit-Verweise im Code.** Treffer für „commit“ in `Source/` sind nur Datenbankbegriffe; die Tabelle `dbo.AufgabeCommit` und jeder Weg fehlen. `ansichten` ist die feste Liste `inhalt, zeiten, details, verlauf` (`Ansichtenliste.Rechne()`, B0473; I0100 hat sie ausdrücklich für `commits` an I0122 verschoben).
- **Das Factory-Werkzeug `board.py commits` kennt nur kanbanD**: `POST /api/aufgaben/{nr}/commits` mit `{"commits": ["kd:<hash>", …]}`, Antwort mit der Liste `commits`; es zählt `len(commits)` vorher und nachher (`werkzeuge/board.py:1294–1317`). kanbanE wird heute nicht angesprochen. Der Weg unten behält Pfadform und Körperfeld, damit das Werkzeug später nur die Kennung (GUID statt Nummer) ändern muss.
- **Der nächste Nachbar ist die Herkunft (I0108)**: `AufgabeHerkunft (AufgabeId, AnwendungId, Verweis)` mit Fremdschlüssel auf `Anwendung(Id)`; Elementwege `PUT`/`DELETE …/herkunft/{element}` mit Key; Reihenfolge der Transaktion Sichtbarkeit → Recht → „vorhanden“ → Obergrenze → Schreiben unter der Sperre der Aufgabe, danach die der Anwendung; `Version + 1`, Historienzeile `aufgabe.herkunft` mit `{anwendungId, verweis}`, Meldung `aufgabe.geaendert` je Board; Kürzel wird beim Lesen über `JOIN dbo.Anwendung` gebildet (`AufgabenherkunftTransaktion.cs`, `AufgabenleseRepository.cs:96–103`). Die Anwendung ist **durch ihre Herkunft festgehalten**: `Anwendung` entfernen zählt `AufgabeHerkunft` und antwortet 409 `anwendung.verwendet` (`AnwendungRepository.cs:56–60`, `:204–219`; PO #108). Kürzel einer Anwendung ist änderbar (I0201 grün, Tabelle `Anwendungskuerzelregister`).
- **Teilaufgaben und Fortschritt ändern die Aufgabe ohne Versionssprung** (ADR-0048 Festlegung 4: „nicht … eigene Ressourcen“; ADR-0067): das Fenster eines Menschen bekommt von einem Agenten kein `409 aufgabe.veraltet`.
- **Der Auftrag** (Abschnitt „Commits“): Verweis `<kürzel>:<hash>`; kanbanE prüft Form und Kürzel, nicht den Commit; „mehrere Verweise in einem Aufruf gelten alles oder nichts; schon hinterlegte werden übersprungen, der Aufruf ist wiederholbar“; nach einem Rebase ersetzt ein Agent alte durch neue in einem Aufruf (I0123); die Ansicht listet sie und lässt Hashes kopieren (I0124). **F30** (Betreiber 2026-11-28): gespeichert wird, was geliefert wird (7–64 Hex, klein); doppelt ist ein Verweis, wenn einer Präfix des anderen ist. **F32**: Commit-Verweise tragen immer ein Kürzel.
- **Wirkungspflicht aus ADR-0088** (`karte/89`, noch nicht auf `main`): jeder Schreibweg nennt `.Wirkung(Wirkungen.AufgabeBearbeiten)`; der Start verweigert Wege ohne sie, ein Allquantor-Test fährt jeden Weg als Eingeladener und braucht dafür einen gültigen Körper aus der Beschreibung.

**Qualitätsszenarien, die den Schnitt treiben**:

1. **Wiederholbar nach Abbruch** — Der Merge-Schritt hat 12 Verweise gesendet und die Antwort nie bekommen; er sendet noch einmal. Antwort 200, Zeilen vorher = nachher, Historienzeilen und Meldungen +0.
2. **Alles oder nichts** — Ein Aufruf mit 30 Verweisen, einer mit unbekanntem Kürzel (oder ein 501. Platz): 400, 0 Zeilen, 0 Historienzeilen, 0 Meldungen, Version der Aufgabe unverändert.
3. **Kürzel ändern kostet keine Verweiszeile** — Der Superadmin ändert `kd` in `kx`: geänderte Zeilen außerhalb `Anwendung` und `Anwendungskuerzelregister` = 0; die Leseantwort zeigt danach `kx:…`.
4. **Arbeit je Aufruf bleibt begrenzt** — 1, 10, 100 und 500 Verweise in einem Aufruf: die Zahl der Datenbankaufrufe ist konstant (kein Aufruf je Verweis), der Präfixvergleich läuft im Speicher gegen höchstens 500 Bestandszeilen.
5. **Ein Mensch im Fenster wird nicht gestört** — Ein Agent hinterlegt Commits, während `mi` die Beschreibung bearbeitet: `mi`s nächster Speichern bekommt kein `aufgabe.veraltet` wegen der Commits.
6. **Eingeladen heißt nur sehen** — `jb` (eingeladen) bekommt auf diesem Weg mit Sitzung und mit Key 403, der Stand bleibt unverändert.

## Optionen

### Frage 1 — Speicherung

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Eigene Tabelle `dbo.AufgabeCommit (AufgabeId, Nr, AnwendungId, Hash)`; Fremdschlüssel auf `Aufgabe(Id)` und `Anwendung(Id)`, `Nr` ist die Reihenfolge der Aufnahme je Aufgabe; Hash `VARCHAR(64)` binär, nur `[0-9a-f]`.** Gewählt | Verweis per Primärschlüssel (Szenario 3); die Datenbank hält „nie eine Anwendung ohne Register“ und macht „Anwendung in Gebrauch“ zählbar; stabile Plätze tragen I0123 („an den Plätzen der alten“) | eine Tabelle und eine Migration mehr; `Anwendung` entfernen muss die Tabelle mitzählen (Folge unten) |
| B | Eine JSON- oder Textspalte `Commits` an `Aufgabe` (`["kd:3f2a9c1", …]`) | keine Migration einer neuen Tabelle, ein Lesen | verweist per Kürzel (Betreiber-Regel verletzt, Kürzelwechsel zeigt ins Leere); schreibt die breite Aufgabenzeile und konkurriert mit `PATCH`; Prüfung „doppelt“ und „Anwendung in Gebrauch“ nur durch Lesen und Parsen |
| C | Die Herkunftstabelle mit einer Spalte „Art“ erweitern | wiederverwendet Weg, Sperrfolge und Zählung | zwei Bedeutungen in einer Tabelle: Herkunft ist ein beliebiger Verweistext bis 100 Zeichen mit Obergrenze 20 und binärer Ordnung, ein Commit ein Hash mit eigener Doppelt-Regel (Präfix), Reihenfolge und Obergrenze 500; der Filter `origin:` (I0066) und die Karte würden Commits mitzählen |
| D | Tabelle mit dem Kürzel als Text (`Verweis = 'kd:3f2a9c1'`) | ein Feld, wie der Auftrag es nennt | Betreiber-Regel 2026-12-02 verletzt; das Entfernen einer Anwendung bliebe unbemerkt |

Gewählt A: nur sie erfüllt Szenario 3 und die Regel, ohne Herkunft und Commits zu vermischen.

### Frage 2 — Schreibweg

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Ein Sammelweg `POST /api/aufgaben/{guid}/commits` mit `{"commits": ["<kürzel>:<hash>", …]}`, Antwort 200 mit der Leseantwort; später `POST …/commits/ersetzen` (I0123) und `DELETE …/commits/{element}` (I0124).** Gewählt | „alles oder nichts in einem Aufruf“ ist das Kriterium; derselbe Pfad und dasselbe Körperfeld wie in kanbanD (`board.py`); ein Aufruf ist eine Transaktion; wiederholbar | der Körper trägt eine Liste (Grenze vor dem Puffern nötig, Zahl und Form je Element prüfen) |
| B | Elementwege `PUT /api/aufgaben/{guid}/commits/{element}` wie bei der Herkunft | Muster schon da, kein Körper | ein Aufruf je Verweis: „beide in einem Aufruf, keiner gespeichert“ ist nicht herstellbar; 12 Verweise = 12 Transaktionen |
| C | Ein Feld `commits` im `PATCH` der Aufgabe | ein Weg | zieht Version, Feldhistorie und das Rennen mit dem Menschen im Fenster hinein; ADR-0048 Entscheidung 3-A legt Mengen mit mehreren unabhängigen Schreibern auf Elementwege |

### Frage 3 — Wirkung auf Version, Historie und Meldung

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Keine `Version + 1` der Aufgabe; eine Historienzeile `aufgabe.commits` je Aufruf mit den neu hinterlegten `{anwendungId, hash}`; eine Meldung `aufgabe.geaendert` je Board nach dem Commit; ein Aufruf ohne Neues schreibt nichts.** Gewählt | ein Commit-Verweis ist wie Teilaufgabe, Kommentar und Fortschritt eine **eigene Ressource** der Aufgabe, kein Feld (ADR-0048 Festlegung 4); Szenario 5; die Historie sagt, wer wann welche Commits verknüpfte (Verlauf I0113, Rebase I0123); eine Zeile je Aufruf, nicht je Verweis | die Version kennzeichnet den Titelstand, nicht „etwas an der Aufgabe hat sich geändert“ — das Fenster liest über die Meldung nach, nicht über die Version |
| B | Wie Herkunft: `Version + 1` | eine Regel für alle Elementwege | jedes Hinterlegen macht das offene Fenster eines Menschen „veraltet“ (Szenario 5) |
| C | Wie Fortschritt: keine Historie | spart Zeilen | eine Verknüpfung, die später mit dem Ersetzen nach dem Rebase (I0123) nachvollzogen werden soll, bliebe ohne Spur; ein Aufruf hat selten mehr als eine Zeile |

## Entscheidung

**Gewählt: 1 A, 2 A, 3 A.** Die Herkunft ist das Vorbild für Sperrfolge, Reihenfolge der Abweisungen, Rechte, Key und Verweis per Id; von ihr unterscheiden sich Commits dreimal begründet: ein Sammelweg statt Elementwegen (alles oder nichts), feste Plätze statt binärer Ordnung (I0123), kein Versionssprung (eigene Ressource).

Was überwiegt: der Auftrag verlangt einen wiederholbaren Sammelaufruf, die Regel verlangt Verweise per Id, die Zusage an I0123 verlangt stabile Plätze — alle drei fallen mit einer Tabelle und einem Weg zusammen. Was ich bewusst in Kauf nehme:

- Ein Präfix gilt als doppelt (F30): zwei **verschiedene** Commits mit gleichen ersten ≥ 7 Zeichen innerhalb **einer Aufgabe und einer Anwendung** werden als einer behandelt. Die Wahrscheinlichkeit ist klein (Rechnung: 7 Hexzeichen = 16⁷ ≈ 2,7·10⁸ Werte; eine Aufgabe mit 20 Commits hat 190 Paare, also etwa 7·10⁻⁷ für eine Gleichheit der ersten sieben Zeichen); die Antwort ist 200 wie bei jeder Wiederholung, der Agent erkennt es am gleichbleibenden Stand. Ein längerer Hash ersetzt einen gespeicherten kürzeren **nicht** (nichts ändert sich ohne Aufruf von I0123).
- Die Reihenfolge der Aufnahme entscheidet im Aufruf, welcher von zwei sich deckenden Verweisen bleibt.
- `Anwendung` entfernen liest eine Tabelle des Topics Aufgaben, wie es das schon für `AufgabeHerkunft` tut (Datenhoheit: nur lesend und zählend, nie schreibend; ein Weg über das Topic Aufgaben hätte einen Zyklus Register → Aufgaben → Register gebaut).

## Festlegungen

1. **Tabelle** (Migration `0045_aufgabe_commit.sql`, Nummer beim Bau gegen `main` und alle `karte/*` prüfen): `dbo.AufgabeCommit (AufgabeId UNIQUEIDENTIFIER NOT NULL, Nr INT NOT NULL, AnwendungId INT NOT NULL, Hash VARCHAR(64) COLLATE Latin1_General_100_BIN2 NOT NULL)`; `PK (AufgabeId, Nr)`; `FK → dbo.Aufgabe(Id)`, `FK → dbo.Anwendung(Id)` ohne Kaskade; `UNIQUE (AufgabeId, AnwendungId, Hash)` als zweite Linie gegen genau gleiche Verweise; `CHECK (LEN(Hash) BETWEEN 7 AND 64 AND Hash NOT LIKE '%[^0-9a-f]%')` (binäre Kollation: Großbuchstaben fallen durch); `INDEX IX_AufgabeCommit_Anwendung (AnwendungId, AufgabeId)` für die Zählung beim Entfernen. Der Schema-Wächter aus ADR-0049 (Fremdschlüssel nur auf Primärschlüssel, keine Spalte `*Kuerzel*`) bleibt grün. `Nr` wird unter der Sperre der Aufgabe als `MAX(Nr) + 1` in der Reihenfolge des Aufrufs vergeben; Lücken nach Entfernen sind erlaubt, angezeigt wird nach `Nr`.
2. **Form des Verweises** (reine Operation `Commitverweis.Pruefe(element)`, wiederverwendbar für I0123): geteilt am ersten `:`; Kürzel nach `Anwendungskuerzel.Pruefe`; Hash `^[0-9a-f]{7,64}$` — **nie gefaltet, nie getrimmt**: Großbuchstaben, Leerraum, ein zweiter Doppelpunkt, ein leerer Teil sind `400 commits.ungueltig`. `Commitverweis.Deckt(a, b)`: gleiche Anwendung und einer der Hashes ist ein Präfix des anderen (`StartsWith`, ordinal).
3. **Weg**: `POST /api/aufgaben/{guid}/commits`, `.AuchMitKey()`, **kein** `.AuchBeiPasswortpflicht()` (wie Herkunft), `.Wirkung(Wirkungen.AufgabeBearbeiten)` sobald ADR-0088 auf `main` ist (wer von beiden zweiter merged, nimmt die Zeile auf); Körper `application/json`, **ein** Feld `commits` (Liste von Zeichenketten); unbekanntes, doppeltes oder fehlendes Feld und jedes Element, das keine Zeichenkette ist, sind keine Lesart; ungültiges Unicode weist die eine JSON-Tür vor jedem Feld ab (ADR-0052). Antwort `200` mit der Leseantwort (A00098) — **auch** wenn nichts neu war.
4. **Grenzen** (alle vor der Datenbank, außer 6): Körper **höchstens 64 KiB (65 536 Byte)**, vor dem Puffern, sonst `413 anfrage.zu-gross` (Rechnung: 500 Verweise je höchstens 76 Byte = 38 000 Byte plus Rahmen; Grenzprobe fürs Gate `Content-Length: 65537` und chunked mit 1 MiB); 1–500 Elemente je Aufruf (`[]` und 501 sind `400 commits.ungueltig` bzw. `commits.zu-viele`); höchstens **500 Verweise je Aufgabe** (nach dem Überspringen gezählt: ein Wiederholungsaufruf an der Grenze bleibt 200; sonst `400 commits.zu-viele`, nichts gespeichert); Kürzel höchstens 8, Hash 7–64 Zeichen, Element höchstens 73 Zeichen.
5. **Reihenfolge der Abweisungen**: 401 → Kennungsform (`400 aufgabe.ungueltig`) → Körper (`413`, `415`, `408`) → JSON-Tür und Felder (`400 anfrage.ungueltig`) → Zahl und Form je Element (`400 commits.ungueltig | commits.zu-viele`) → Register (`400 commits.anwendung-unbekannt`; nur das **heutige** Kürzel gilt, ein durch I0201 abgelöstes ist unbekannt, nie umgeleitet) → in **einer Transaktion**: Sperre der Aufgabe (`UPDLOCK`), sichtbar (sonst `404 aufgabe.nicht-gefunden`, byte-gleich) → Recht (`403 recht.fehlt`, `Bearbeitungsrecht.Gilt`: `bearbeiten` auf mindestens einem Board der Aufgabe oder Superadmin) → Sperre der beteiligten Anwendungen **in aufsteigender Id** (`SperreAsync`; eine inzwischen entfernte → `400 commits.anwendung-unbekannt`) → Bestand der Aufgabe lesen (eine Abfrage, ≤ 500 Zeilen) → je Element in der Reihenfolge des Aufrufs gegen Bestand und bisher Angenommene mit `Deckt` prüfen (deckt ⇒ übersprungen) → Obergrenze (`400 commits.zu-viele`) → alle Neuen mit **einer** Anweisung einfügen (`Nr` aufsteigend) → bei mindestens einem Neuen: Historienzeile, Commit, Meldungen. Wer keine neuen Zeilen hat, schreibt nichts (kein Ereignis, keine Meldung, `Version`, `GeaendertAm` unverändert).
6. **Register wird einmal gefragt**: eine Abfrage „Ids dieser Kürzel“ je Aufruf (`Anwendungsauskunft`, neue Methode für eine Menge von Kürzeln oder die Liste mit Ids; höchstens 50 Anwendungen), nie eine Abfrage je Verweis (ADR-0040 Pre-Mortem).
7. **Historie**: Art `aufgabe.commits`, `AlterWert` leer, `NeuerWert` `{"commits":[{"anwendungId":1,"hash":"3f2a9c1"}, …]}` mit den **neu** hinterlegten (nie Kürzel, ADR-0049 Festlegung 5); eine Zeile je Aufruf mit Neuem; Handelnde wie bei der Herkunft (`PersonId` aus dem Benutzer). I0123 hängt `aufgabe.commits-ersetzt` mit `{"paare":[{"alt":{…},"neu":{…}}]}` an.
8. **Meldung**: `aufgabe.geaendert` (Art besteht, nur Kennung der Aufgabe, `Strommeldung`) je nicht gelöschtem Board, nach dem Commit; das offene Fenster liest die ganze Aufgabe nach (ADR-0048 Entscheidung 6, Muster `weckruf-dann-nachlesen`). Keine neue Meldungsart, keine Änderung an `strom.js`.
9. **Lesen** (A00098): `commits: [{anwendung, hash}]` in der Reihenfolge `Nr`, `anwendung` ist das **heutige** Kürzel über `JOIN dbo.Anwendung` (Szenario 3); eine zusätzliche Abfrage mit fester Zahl, unabhängig von der Zahl der Verweise; eigener Lesewert `Commiteintrag(Kuerzel, Hash)` im Topic Lesen, **keine** Abhängigkeit zur Schreibkomponente (ADR-0054, R6). `ansichten`: `Ansichtenliste.Rechne(...)` nimmt einen kleinen Befund `{hatKosten, hatCommits, hatLaeufe}` und liefert in der Reihenfolge Inhalt, Zeiten, Details, Kosten, Commits, Läufe, Verlauf nur die, deren Daten da sind; I0122 setzt `hatCommits` aus „mindestens ein Verweis“ (die eine Regel aus B0473, die I0119/I0120 und I0125 mit ihrem Flag erweitern). **Das Menü zeigt die Namen aus `ansichten`, zu denen ein Modul angemeldet ist** (B0547): bis I0124 fehlt `commits` im Menü, ein leerer Reiter erscheint nie — das beantwortet die Frage „Ansicht ohne Modul“ der WBS an den architekt und präzisiert ADR-0048 Festlegung 2 („das Menü zeigt genau diese Liste“) auf „höchstens diese Liste“.
10. **`Anwendung` entfernen und die Folgenwarnung**: `ZaehleAufgabenMitHerkunft` zählt `DISTINCT AufgabeId` über **Herkunft oder Commit-Verweis** (zwei Tabellen, dieselben Sperrhinweise `UPDLOCK, HOLDLOCK, FORCESEEK` je Tabelle); 409 `anwendung.verwendet` mit `aufgaben` bleibt. Ohne diese Änderung endete das Entfernen am Fremdschlüssel (547), der Wiederholungslauf zählte wieder nur die Herkunft und liefe in denselben Fehler → 500. Die Oberfläche nennt in der Meldung „Herkunft **oder** Commit-Verweise“ (Wortlaut Frage 1). Die Folgenwarnung des Kürzelwechsels bleibt unverändert (Commit-Verweise folgen dem neuen Kürzel von selbst; Agenten mit `kd:…` laufen dort ins Leere, was die Warnung schon sagt).
11. **Protokoll**: `aufgabe.commits aufgabeId angefragt neu uebersprungen benutzerId` und `aufgabe.abgewiesen grund`; nie Hash, Kürzel oder Körper (Leitplanke 11). Lesen mit `Cache-Control: no-store` wie die Leseantwort.

## Konsequenzen

**Positiv:**
- Der Merge-Schritt des Directors kann denselben Aufruf nach jedem Abbruch wiederholen (Szenario 1) und wird nie halb gespeichert (Szenario 2).
- Ein Kürzelwechsel braucht keine Änderung an Commit-Verweisen (Szenario 3); der Schema-Wächter (ADR-0049) bleibt unverändert grün.
- I0123 (Ersetzen) und I0124 (Ansicht, Entfernen, Eintragen) bauen auf Tabelle, Form, Deckt-Regel, Historienart und Leseform auf, ohne eine Entscheidung zu wiederholen (Abschnitt „Vorbereitung“ in A00147).
- Ein Mensch im Fenster wird von Agenten-Commits nicht „veraltet“ (Szenario 5).

**Negativ / in Kauf zu nehmen:**
- Ein Lesen mehr in der Leseantwort (der Abfragezähler der Leseantwort steigt um eins; vorhandene Zähler-Tests werden angepasst, die Zahl bleibt konstant bei 0, 1 und 500 Verweisen).
- Bis zum Bau von I0123 gibt es keinen Weg, einen falschen Verweis zu entfernen (kein `DELETE`, I0124) — ein vertippter Hash bleibt stehen.
- Die Leseantwort wächst um höchstens etwa 40 KB bei 500 Verweisen (Obergrenze, nicht Regelfall).

**Durchsetzung:** Schema-Wächter ADR-0049 (Fremdschlüssel, Namen); Zählertest „Datenbankaufrufe je Aufruf konstant bei 1, 10, 100, 500 Verweisen“ am einzigen Schreibort; Mutantenproben je Wächter (Obergrenze 500/501, Hash 6/7 und 64/65 Zeichen, Großbuchstabe, `Deckt` in beide Richtungen, Register vor Sichtbarkeit, `Version` unverändert, Meldung nach dem Commit); Allquantor-Test aus ADR-0088 für den Eingeladenen (sobald auf `main`).

## Pre-Mortem

1. **Das Entfernen einer Anwendung antwortet 500.** Die Zählung vergaß die zweite Tabelle (siehe Festlegung 10). Früh-Indikator: ein Test „Anwendung mit **nur** Commit-Verweisen entfernen → 409“ ist nicht im Plan. Gegenmittel: dieser Test, auch mit Haken zwischen Zählung und Löschen (beide Reihenfolgen, Muster `Aufgabenherkunftshaken`).
2. **Der Aufruf schreibt halb.** Ein Fehler beim 17. Verweis lässt 16 stehen (zum Beispiel die Obergrenze erst beim Einfügen geprüft). Früh-Indikator: Zähler der Zeilen nach einem abgewiesenen Aufruf ≠ vorher. Gegenmittel: alles wird in **einer** Transaktion geprüft, bevor eingefügt wird; Test mit Haken nach dem zehnten Element und mit dem 501. Platz.
3. **Der Präfixvergleich verschluckt Neues.** `Deckt` vergleicht über Anwendungsgrenzen oder nur in eine Richtung. Früh-Indikator: `kd:3f2a9c1` und `gw:3f2a9c1` ergeben einen Verweis, oder kurz-dann-lang und lang-dann-kurz ergeben verschiedene Ergebnisse. Gegenmittel: Test über beide Richtungen und beide Anwendungen (Allquantor über Paare, Positivkontrolle).
4. **Eine zweite Quelle für die Ordnung.** Die Anzeige sortiert nach Hash statt nach `Nr`, I0123 „an den Plätzen“ trifft ins Leere. Früh-Indikator: die Leseantwort bei Aufnahme `b…`, `a…` zeigt `a…` zuerst. Gegenmittel: Test mit absteigender Aufnahme.
5. **Der Weg fehlt in der Wirkungsliste von ADR-0088.** Wer zuerst merged, nimmt die Zeile des anderen auf; der Start verweigert den Weg sonst (gewollt). Früh-Indikator: Start der Anwendung nach dem Merge schlägt fehl.

## Fragen an den PO — mit Empfehlung (ohne Antwort gilt die Empfehlung)

1. **Wortlaut der Meldung „Anwendung in Gebrauch“** (Artboard D0004, Abschnitt „in Gebrauch“, `anwendungen.js`): heute „1 Aufgabe verwendet kanbanD als Herkunft. Entferne zuerst diese Herkunftsverweise.“ — mit Commit-Verweisen stimmt „als Herkunft“ nicht mehr. **Empfehlung:** „1 Aufgabe verwendet kanbanD in Herkunft oder Commit-Verweisen. Entferne zuerst diese Verweise.“ (Plural „3 Aufgaben verwenden …“); der gestalter zieht den Satz im Artboard nach, danach der Bau.
2. **Eine Anwendung mit Commit-Verweisen bleibt im Register** (409 `anwendung.verwendet`, wie bei der Herkunft, PO #108), obwohl das Artboard D0004 im Dialog „Entfernen“ noch sagt, Herkunfts- und Commit-Verweise „bleiben stehen“. **Empfehlung:** ja, sperren; der Dialog-Satz im Artboard wird mit Frage 1 angepasst. Alternative (Verweise mitlöschen) würde Historie und Verknüpfung still verlieren.
3. **Grenzen**: 500 Verweise je Aufruf und je Aufgabe, 64 KiB Körper. **Empfehlung:** so; ein Verlauf von 500 Commits an einer Karte ist unrealistisch, ein niedrigeres Maß (etwa 200) würde I0123 (500 Paare, Auftrag) widersprechen.

## Quellen / Bezüge

- Code: `Source/KanbanE.BL/Aufgaben/Aufgabenherkunft/` (Vorbild: `AufgabenherkunftAendern.cs`, `AufgabenherkunftTransaktion.cs`, `Aufgabenherkunftspruefung.cs`), `Aufgaben/AufgabenRepository.cs:114–135`, `Aufgaben/Lesen/AufgabenleseRepository.cs:96–103`, `Aufgaben/Lesen/Ansichtenliste.cs`, `Anwendungsregister/AnwendungRepository.cs:56–60, 187–240`, `Anwendungsregister/Kuerzelwechsel/AnwendungskuerzelRepository.cs`, `Source/KanbanE.Web/Aufgaben/Aufgabenherkunftsendpunkt.cs`, `Jsonanfrage.LiesBegrenztAsync`; Migrationen `0013_anwendung.sql`, `0021_aufgabe_herkunft.sql`, `0025_anwendungskuerzel_aenderbar.sql`
- Dokumente: Auftrag `Dokumentation/Auftrag/kanbanE-auftrag.md` („Commits“, „Kein Review in kanbanE“), WBS I0122–I0124, B0473, B0547, `Dokumentation/Vorgaenger/kanband/offene-fragen.md` (F30, F32, F35), `herkunft.md` (H411, H412, H400–H402), Factory-Werkzeug `werkzeuge/board.py` (`commits`)
- ADRs: 0014, 0040, 0048, 0049, 0052, 0054, 0064, 0067, 0073, 0088 (`karte/89`); Bausteine A00147 (neu), A00031, A00089, A00098, A00099; Aspekte X00005, X00007, X00014
