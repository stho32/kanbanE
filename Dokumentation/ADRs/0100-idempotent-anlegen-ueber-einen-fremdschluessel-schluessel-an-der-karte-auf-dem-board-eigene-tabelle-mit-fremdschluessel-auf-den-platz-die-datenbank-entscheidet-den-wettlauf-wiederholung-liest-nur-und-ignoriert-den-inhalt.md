# ADR-0100: Idempotent anlegen über einen Fremdschlüssel — der Schlüssel hängt an der Karte auf einem Board (eigene Tabelle mit Fremdschlüssel auf den Platz), die Datenbank entscheidet den Wettlauf, eine Wiederholung liest nur und ignoriert ihren Inhalt, die archivierte Karte kommt mit I0111 zurück

**Status**: Akzeptiert — das Schema ist an einer Wegwerf-Datenbank erprobt (siehe „Erprobt“); gebaut ist nichts. Zwei Fragen an den product-owner (Zuschnitt wegen I0111; Recht beim Wiederöffnen), bis zur Antwort gilt die Empfehlung.
**Datum**: 2026-12-14
**Entscheider**: Claude (autonom, architekt, Karte #39, Lauf 39-architekt-1)
**Kontext-Anforderung**: — (WBS I0039 „Idempotent anlegen über einen Schlüssel“, D0006; kein Requirement; Vision Leitplanken 7, 8, 12; Vorgänger H315, H186, `anforderungen-entwurf.md` Abschnitt „Sensoren“)
**Erprobt durch**: SQL-Probe auf der lokalen SQL-Server-Instanz, Wegwerf-Datenbank `arch39_probe` (entfernt); Skript und Ausgabe in der Ablage des Directors (`gemeinsam/scratchpad/arch-39/`). Der Wettlauf (Entscheidung 2) ist noch nicht gebaut und braucht die Probe im Bau.
**Ergänzt**: ADR-0016 (Anlegen, Entscheidung 6 C: der Dialog sendet keinen Schlüssel), ADR-0049 (Verweise per Primärschlüssel), ADR-0052 (Texteingaben an der Grenze), ADR-0064 (Key-Zugang), ADR-0074 (Nachtragen), ADR-0089 (nicht sichtbar heißt 404), ADR-0090 (Grenzen der Endpunkte-Beschreibung); Nachbarn auf anderen Zweigen: ADR-0097 (`karte/35`, Filter `schluessel`), ADR-0098 (`karte/36`, Sammelanfragen), ADR-0099 (`karte/37`, Reservierung)

## Kontext

Fertig-Kriterium I0039: „Gegeben Board ‚Entwicklung‘ ohne Schlüssel `k4`, wenn eine Aufgabe mit `key: "k4"` angelegt wird, dann kommt 201; erneut angelegt kommt 200 unverändert, archiviert wird sie wieder geöffnet, ` k4 ` mit Leerzeichen trifft dieselbe, und auf einem anderen Board entsteht mit `k4` eine eigene Aufgabe.“ WBS-Notiz: „Eindeutigkeit je Board erzwingt die Datenbank“. Der Agent der Vorgängerin legt damit Befunde eines Sensors genau einmal an (Auftrag: „legt idempotent über Schlüssel an“).

Bestand (gelesen, `karte/39` = `main` 02b09e26):

- **`POST /api/aufgaben` kennt `key` heute nicht.** Der Körper ist `{titel, board, zustaendige?, spalte?, zeitpunkt?}` (`Aufgabenendpunkt.cs:60-90`, Record `Aufgabeneingabe:208`); die JSON-Tür lässt unbekannte Felder durch und die Lesung beachtet nur ihre Namen. Ein Aufruf mit `key: "k4"` legt **bei jedem Aufruf eine neue Aufgabe an** (201) — ein Sensor, der heute schon `key` sendet, erzeugt Dubletten. `.AuchMitKey()` (`Aufgabenendpunkt.cs:27`) meint den **API-Key des Benutzers** (ADR-0064), nicht den Fremdschlüssel; beide Wörter dürfen in Beschreibung und Fehlertexten nicht verwechselt werden.
- **Anlegen** (`AufgabeAnlegen.cs`): Recht und Nachtragsrecht vor dem Wert, dann **eine** Transaktion: Anlageort (Board aktiv, Spalte) → Zuständige auflösen → Aufgabe, Platz oben, Ereignis `aufgabe.angelegt` und Zugang → **Nummer zuletzt** (Zähler nur bis zum Commit gesperrt, ADR-0016). Der Verteiler meldet nach dem Commit.
- **Schema**: `dbo.Aufgabe` (GUID), `dbo.Platz` mit `UQ_Platz_Board_Aufgabe (BoardId, AufgabeId)` — eine Karte liegt höchstens einmal je Board. Eine Aufgabe kann auf mehreren Boards liegen. Es gibt **keine** Spalte für einen Fremdschlüssel und **keinen** Archivzustand der Aufgabe (I0111 ist `rot`; ADR-0075 legt ihn als nullbare Lauf-Kennung an der Aufgabe fest und lässt Archivieren die Platzierung erhalten). Das Entfernen einer Karte von einem Board (I0045 u. a.) ist nicht gebaut; im Code löscht nichts eine Platzzeile.
- **Einzeilige Fremdtexte** laufen durch `Einzeiler` (NFC, Trim samt Füllzeichen, kein `Cc`/`Zl`/`Zp`/`Cf`, mindestens ein sichtbares Zeichen; X00014). Binärer Vergleich ist im Haus üblich (`AufgabeCommit.Hash`: `Latin1_General_100_BIN2`).
- **Wettlauf-Vorbild**: das Anlegen eines Boards entscheidet gleichzeitige Aufrufe über die `UNIQUE`-Verletzung, keine Vorabfrage (X00007); keine Wiederholungsschleife. Für Haken zwischen Prüfung und Handlung gibt es das Muster `NachDerAufloesung` (`AufgabeAnlegen.cs:30`).
- **Körpergrenze** des Wegs: 16 KiB vor dem Puffern, 413 `anfrage.zu-gross` (`Jsonanfrage.HoechstgroesseInByte`); unverändert.
- **Nachbarn**: ADR-0097 (`karte/35`) legt den Filter `schluessel=<Text>` fest, der „mit I0039“ kommt, und nennt: Fremdschlüssel je Board eindeutig, ohne `board` trifft er die sichtbaren Aufgaben aller Boards. ADR-0098 (`karte/36`) ändert gesammelt; ein Idempotenzschlüssel ist ausdrücklich I0039, Sammel-Anlegen (I0096) baut später auf dem Rahmen. I0098 (Nummer; `board` wird optional) und I0042 (Nummer setzen) ändern an `key` nichts, siehe Konsequenzen.

Qualitätsszenarien, die den Schnitt treiben:

1. **Wiederholbarkeit** — ein Sensor sendet dieselbe Anlage nach einer verlorenen Antwort, nach einem Neustart oder zwanzigmal gleichzeitig: es gibt genau eine Aufgabe, genau eine Nummer ist verbraucht, jede Antwort nennt dieselbe GUID (eine 201, die übrigen 200), keine 500.
2. **Kein Orakel** — wer das Board nicht sehen oder nicht bearbeiten darf, erfährt über `key` nichts (ADR-0089); ein Schlüssel eines anderen Boards, auch eines unsichtbaren, ändert keine Antwort.
3. **Eindeutigkeit gehört der Datenbank** — auch wenn der Programmcode die Vorabprüfung vergäße, kann kein zweiter Schlüssel `(Board, Wert)` entstehen.
4. **Ein Wert, eine Identität** — ` k4 `, `k4` und `k4` mit Füllzeichen am Rand sind derselbe Schlüssel; `K4` und `k4` sind es nicht; was gespeichert ist, ist das, was verglichen wird.
5. **Nichts Neues für Menschen** — Dialog, Boardsicht und Nummernvergabe bleiben unverändert; die Beschreibung bleibt in ihren Grenzen (Kurzform ≤ 24 576 B, Vollform ≤ 49 152 B, nie anheben).

## Optionen

### Entscheidung 1: Wo lebt der Schlüssel, und wofür gilt „je Board“?

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | Spalten an der Aufgabe: `Aufgabe.Schluessel`, `Aufgabe.SchluesselBoardId`, gefilterter `UNIQUE (SchluesselBoardId, Schluessel)` | eine Tabelle weniger, Filter ist ein Prädikat | der Schlüssel gehört dem Board der Anlage **für immer**: verlässt die Karte das Board, bleibt der Name belegt und zeigt auf eine Aufgabe, die der Aufrufer nicht mehr sieht — der Wiederholer kann weder 200 bekommen (Leck) noch neu anlegen (Eindeutigkeit); jede Antwort darauf ist ein Orakel. Die breite, heiße Tabelle bekommt zwei Spalten |
| **B** | **Eigene Tabelle `dbo.AufgabeSchluessel (BoardId, Schluessel, AufgabeId)`, PK `(BoardId, Schluessel)`, Fremdschlüssel `(BoardId, AufgabeId)` auf `dbo.Platz`** | der Schlüssel gilt, **solange die Karte auf dem Board liegt**: ein Treffer ist per Konstruktion eine Karte des Boards, das der Aufrufer bearbeiten darf; kein Orakel, keine Waise; die Datenbank erzwingt beides | der Fremdschlüssel bindet das spätere „Karte vom Board nehmen“ (Topic Boards): wer eine Platzzeile löscht, muss vorher den Schlüssel löschen, sonst Fehler 547 — gewollt (fail-fast, Test rot), aber eine Kopplung |
| C | Spalte an `dbo.Platz` (`Platz.Schluessel`, gefilterter Index) | keine zweite Tabelle, Verlassen des Boards löscht ihn mit | `Platz` gehört `Boards`: Aufgaben schreibt eine fremde Tabelle (Datenhoheit); jede Bewegung schreibt dieselbe Zeile |
| D | Idempotenz über eine vom Aufrufer gewählte `id` (GUID) statt `key` | Idempotenz ohne Zustand | verlangt das Kriterium nicht; der Fremdschlüssel eines Sensors ist ein Text mit Sinn, keine GUID; Aufrufer wählt die Identität der Aufgabe (ADR-0016 Entscheidung 6 B, verworfen) |

### Entscheidung 2: Wie wird der Wettlauf zweier gleichzeitiger Anlagen entschieden?

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | Nur die Vorabfrage, kein Fang | einfach | beide sehen „nicht da“, beide legen an: Dublette oder 500 (Szenario 1 und 3 verletzt) |
| **B** | **Vorabfrage zum Antworten, die `PK`-Verletzung (2627, Name `PK_AufgabeSchluessel`) entscheidet; der Verlierer rollt zurück und liest** (wie das Anlegen eines Boards, X00007) | keine neue Sperrart, die Datenbank hat das letzte Wort; Rollback nimmt Aufgabe, Platz, Ereignis **und die Nummer** zurück (die Nummer kommt nach dem Schlüssel, siehe Ablauf unter „Entscheidung“, Punkt 3) | der Verlierer hat Arbeit umsonst gemacht (Folgenwerte verfallen; Lücken sind erlaubt); der Fang ist ein zweiter Pfad, der getestet sein muss |
| C | Bereichssperre bei der Vorabfrage (`UPDLOCK, HOLDLOCK`) | Verlierer wartet statt zu scheitern | eine zusätzliche Sperrart auf dem Anlegeweg, die Reihenfolge „Board vor Rechte, Zähler zuletzt“ bekommt einen Teilnehmer; unter `READ_COMMITTED_SNAPSHOT` (ADR-0031) leicht falsch einzuschätzen |
| D | `sp_getapplock` je `(Board, Schlüssel)` | serialisiert ohne Datenzeilen | Sperre außerhalb der Datenbank-Eindeutigkeit; Verwaltung des Namens (Hash) |

### Entscheidung 3: Was heißt „unverändert“, wenn die Wiederholung andere Felder sendet?

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Der Inhalt der Wiederholung gilt nicht**: 200 mit dem **gespeicherten** Stand; geprüft werden Form, Recht und `board`/`key`, sonst nichts | eine Wiederholung nach verlorener Antwort liefert dieselbe Antwort wie die erste (Idempotenz); Menschen dürfen die Karte inzwischen geändert, bewegt oder die Zuständige stillgelegt haben | ein Sensor, der den Titel ändern wollte, merkt es nur am Titel der Antwort — er ändert über `PATCH` |
| B | 409 bei Abweichung | der Aufrufer erfährt es sicher | bricht die Idempotenz: dieselbe Wiederholung antwortet je nach Zwischenstand verschieden; ein Mensch, der den Titel ändert, macht den Sensor kaputt |
| C | 200 plus Liste der abweichenden Felder (`abweichungen: [...]`) | der Sensor sieht es | ein neuer Vergleich je Feld (Zuständige als Menge, Spalte, Zeitpunkt), ein neues Antwortfeld, das nicht verlangt ist; vertagt |
| D | die Wiederholung **ändert** die Karte (Upsert) | ein Weg für beides | widerspricht „200 unverändert“ und der Rechte-/Versionsregel des `PATCH` |

### Entscheidung 4: Archiviert → wieder geöffnet, aber der Archivzustand ist nicht gebaut

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | I0039 wartet auf I0111 (Archiv), dann alles auf einmal | ein Zug, ein Kriterium | I0039 hängt an zwei roten Vorgängern (I0111 braucht I0099, I0162); Anlegen mit Schlüssel liegt Wochen ungenutzt |
| **B** | **Zwei Features: „Anlegen mit Schlüssel“ (201, 200, Trimmen, je Board) jetzt; „archivierte Karte wieder öffnen“ mit `Braucht` I0111.** I0039 wird `gruen`, wenn beide es sind (wie ADR-0097, Entscheidung 5 B) | jede Zeile hat ihren Schreiber (I0111 besitzt den Archivzustand); der Vertrag steht jetzt, I0111 baut ihn mit | I0039 bleibt bis I0111 offen; bis dahin antwortet eine archivierte Karte wie eine offene mit 200 und **bleibt archiviert** (siehe Konsequenzen) |
| C | I0039 baut den Archivzustand selbst | wörtlich erfüllt | zweiter Entwurf des Zustands neben ADR-0075; I0111 müsste umbauen |

### Entscheidung 5: Gestalt des Schlüssels

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | Text nach `Einzeiler` (NFC, Trim samt Füllzeichen, sichtbar, kein Steuerzeichen), **1 bis 128 Codepunkte**, gespeichert `NVARCHAR(256)` mit `COLLATE Latin1_General_100_BIN2`, **Groß-/Kleinschreibung zählt** | derselbe Fremdtext-Weg wie jedes Feld; Vergleich im Speicherformat (gelernt: Identität durch das Speicherformat rundlaufen); der Index bleibt klein (≤ 516 B je Schlüssel) | `K4` ≠ `k4`: ein Sensor muss seine Schreibweise halten (so ist ein Fremdschlüssel gemeint) |
| B | Kleinbuchstaben falten | verzeiht Schreibweisen | der Fremdschlüssel eines Sensors ist Fremdtext; Faltung erfindet Identität, `ǆ`/`ß` ziehen Sonderfälle |
| C | nur `[A-Za-z0-9._:-]` | kein Unicode-Thema | Sensoren schicken Pfade, Titel, URLs als Schlüssel; unnötig eng |

## Pre-Mortem der Wahl B1 + B2 + A3 + B4 + A5

1. *Die Wiederholung dupliziert doch*, weil Vorabfrage und Einfügen nicht dieselbe Normalform sehen (` k4 ` gegen `k4`, NFC gegen NFD). Früh: der Rücklese-Test mit den Rändern (Füllzeichen, NFD, `K4`) auf einer echten Datenbank ist rot. Gegenmaßnahme: **eine** Funktion macht die Speicherform (`Einzeiler`), Vorabfrage und Einfügen nehmen nur sie; die Spalte vergleicht binär.
2. *Der Verlierer des Wettlaufs sieht 500*, weil die Verletzung eines anderen Index (Nummer, Platz) als „Schlüssel doppelt“ gelesen oder verschluckt wird. Früh: 20 gleichzeitige Aufrufe mit einem Schlüssel: nicht genau eine 201 und 19 mal 200 mit derselben GUID. Gegenmaßnahme: der Fang erkennt **nur** `PK_AufgabeSchluessel` (Name als eigenes Wort, wie `SqlEindeutigkeitsverletzung.NenntSchluessel`); jede andere Verletzung bleibt 500 mit Zeile; der Haken zwischen Vorabfrage und Einfügen macht den Pfad deterministisch.
3. *Ein später gebautes „Karte vom Board nehmen“ scheitert mit 547 oder lässt eine Waise*. Früh: dessen Integrationstest mit einer Karte, die einen Schlüssel trägt. Gegenmaßnahme: Fremdschlüssel ohne Kaskade (fail-fast); die Karte, die den Platz löscht, löscht den Schlüssel in derselben Transaktion; Architekturtest „jede Löschung von `dbo.Platz` nennt `dbo.AufgabeSchluessel`“ (Durchsetzung).
4. *Das Wiederöffnen schlüpft ein Recht durch*: wer anlegen darf, öffnet archivierte Karten, die er nicht öffnen dürfte. Früh: die Angriffsmatrix (Zeile „Bearbeiter öffnet archivierte Karte über `key`“). Gegenmaßnahme: Entscheidung 4 verlangt von I0111 eine Operation `Zurueckholen` mit dem Rechtsmaß; weicht es vom Anlegerecht ab, entscheidet der product-owner (Frage 2).

## Entscheidung

**Gewählt: 1 B, 2 B, 3 A, 4 B, 5 A.**

**1. Tabelle (Migration, Nummer: die nächste freie über `main` und alle `karte/*`; Stand: 0046 auf `main`, 0047 auf `karte/35`, 0048 geplant für `karte/37` — frei ist 0049, der Director reserviert).**

```sql
CREATE TABLE dbo.AufgabeSchluessel
(
    BoardId    INT                 NOT NULL,
    Schluessel NVARCHAR(256) COLLATE Latin1_General_100_BIN2 NOT NULL,
    AufgabeId  UNIQUEIDENTIFIER    NOT NULL,
    CONSTRAINT PK_AufgabeSchluessel PRIMARY KEY CLUSTERED (BoardId, Schluessel),
    CONSTRAINT UQ_AufgabeSchluessel_Karte UNIQUE (BoardId, AufgabeId),
    CONSTRAINT FK_AufgabeSchluessel_Platz FOREIGN KEY (BoardId, AufgabeId) REFERENCES dbo.Platz (BoardId, AufgabeId),
    CONSTRAINT CK_AufgabeSchluessel_Laenge CHECK (DATALENGTH(Schluessel) BETWEEN 2 AND 512)
);
CREATE INDEX IX_AufgabeSchluessel_Schluessel ON dbo.AufgabeSchluessel (Schluessel) INCLUDE (BoardId, AufgabeId);
```

Ein Schlüssel je Karte und Board (`UQ_…_Karte`), jeder Wert höchstens einmal je Board (`PK`). Der Schlüssel ist **nach dem Anlegen unveränderlich**: kein Feld im `PATCH` (ADR-0098 bleibt unberührt), kein Weg ihn zu setzen oder zu löschen außer dem Entfernen der Karte vom Board und dem endgültigen Löschen (I0112) in deren Transaktion. `IX_…_Schluessel` trägt den Filter `schluessel` ohne `board` aus ADR-0097 (Entscheidung 7), der als Feature unter I0035 nach diesem Feature kommt. Die Migration ist idempotent (jeder Schritt prüft zuerst, wie `0047`), ein Rückfüllen entfällt (bisherige `key`-Felder wurden ignoriert). Besitzer und einziger Schreiber ist das Topic `Aufgaben` (Komponente A00155); die Platzzeile bleibt bei `Boards` — der Fremdschlüssel ist ein Verweis, kein Schreiben.

**2. Weg und Antwort.** `POST /api/aufgaben` nimmt das Feld **`key`** (Text, optional; der Name aus dem Kriterium und aus kanbanD, damit vorhandene Sensoren unverändert weiterlaufen; der Filter heißt `schluessel`, ADR-0097). Ist `key` kein Text: 400 `key.ungueltig` in der Tür, wie `zustaendige.ungueltig`. Der Text selbst wird **nach** dem Recht geprüft wie der Titel (Recht vor Wert): Form nach Entscheidung 5, Abweisung 400 `key.ungueltig`; `key` ohne `board` ist 400 (`board.fehlt` solange `board` Pflicht ist, danach `key.ungueltig` — I0098 trägt die Zeile nach). Ergebnis: **201** neue Aufgabe, **200** eine Karte dieses Boards trägt den Schlüssel; Körper in beiden Fällen die bekannte `Aufgabenantwort`, bei 200 aus dem **gespeicherten** Stand (Titel, Spalte, Zuständige, Nummer) gelesen, plus `key` in der gespeicherten Form (getrimmt) — das zeigt dem Aufrufer, was getroffen wurde. Kein weiterer Statuswert, kein Feld „neu“. In der Beschreibung: `Produces<Aufgabenantwort>(200)` mit einem Satz, `key` im Körper, `key.ungueltig` in der Fehlerliste. **Zahlen vor dem Bau**: Körpergrenze unverändert 16 KiB (`Jsonanfrage`), Abweisung 413 `anfrage.zu-gross`; Grenzprobe fürs Gate wie beim Bestand (Content-Length 16 385 und chunked 1 MiB); `key` ≤ 128 Codepunkte (≤ 512 Byte UTF-8, auch voll maskiert höchstens 1,5 KiB, weit unter der Grenze). Beschreibung: Kurzform wächst nicht (nur statische Felder, ADR-0090); Vollform um rund 250 B (Körperfeld, 200er-Antwort, ein Fehlercode) — der Bau misst und nennt beide Werte; die letzte Messung auf `karte/89` lag bei 15 559 / 38 901 B, der Abstand zu 24 576 / 49 152 B ist groß genug.

**3. Ablauf in der einen Transaktion von `AufgabeAnlegen`.** Der Interactor behält Reihenfolge und Hausregeln (Recht vor Wert, Nachtragsrecht, Nummer zuletzt). Neu, nur wenn `key` gesetzt ist:
 1. nach der Prüfung, dass das Board am Anlageort noch aktiv ist: `SELECT … FROM dbo.AufgabeSchluessel WHERE BoardId = @b AND Schluessel = @k` (ohne Sperrhinweis).
 2. **Treffer**: Zustand der Karte lesen (Titel, Spalte, Zuständige, Nummer) und als `Aufgabenanlageergebnis.SchluesselGetroffen` zurückgeben; **nichts schreiben**, kein Ereignis, kein Strom, keine Nummer, kein Platz. `spalte` und `zustaendige` der Wiederholung werden nicht gegen den Bestand geprüft (Entscheidung 3 A); Form und Recht der Tür und `zeitpunkt` sind schon geprüft und gelten weiter. Ist die Karte archiviert, gilt Entscheidung 4.
 3. **Kein Treffer**: wie bisher anlegen; **nach** dem Platz (der Fremdschlüssel braucht ihn) und **vor** der Nummer: `INSERT INTO dbo.AufgabeSchluessel`. Die Nummer bleibt die letzte schreibende Anweisung; wer an `PK_AufgabeSchluessel` scheitert, hat sie nie geholt. `aufgabe.angelegt` bekommt `key` in `Neu`, wenn gesetzt (die Historie nennt, wofür die Karte angelegt wurde; lesbar für alle, die das Board sehen).
 4. **Wettlauf**: Verletzt das Einfügen `PK_AufgabeSchluessel` (2627, Name als eigenes Wort), rollt die Transaktion zurück; der Interactor liest in einer **neuen** Transaktion einmal (Schritt 1–2) und antwortet mit dem Treffer; liegt auch dann keiner vor (die Karte wurde dazwischen vom Board genommen), wiederholt er den Anlegeweg **ein** weiteres Mal, danach 500 mit Protokollzeile (keine Schleife, X00007). Jede andere Eindeutigkeitsverletzung bleibt ein Fehler (500). **Haken** `NachDerSchluesselsuche` zwischen Vorabfrage und Einfügen (wie `NachDerAufloesung`), damit der Verlierer-Pfad ohne Threads prüfbar ist.

**4. Archivierte Karte (Feature „wieder öffnen“, `Braucht` I0111).** Findet Schritt 2 eine archivierte Karte, ruft der Interactor I0111 in **derselben** Transaktion: `AufgabeZurueckholen.InTransaktionAsync(tx, aufgabeId, benutzer, ct)`, die den Lauf-Zustand löscht (ADR-0075: `ArchivierungLaufId` wird `NULL`, die Karte liegt auf ihrem erhaltenen Platz), das Ereignis `aufgabe.zurueckgeholt` je Aufgabe anhängt und es nach dem Commit meldet; ist sie schon offen, ist das ein Nichts (zwei gleichzeitige Wiederholer öffnen genau einmal). **Die Nummer bleibt** (eine Aufgabe behält ihre Nummer lebenslang, I0098); das Ereignis ist dasselbe wie beim Zurückholen von Hand, der Auslöser steht nicht im Ereignis (der Benutzer ist der Aufrufer). Das Recht ist das Anlegerecht des Boards (Bearbeiten), solange der product-owner nichts anderes sagt (Frage 2). Was I0039 vor I0111 tut: eine archivierte Karte gibt es nicht, also trifft nie eine; das Feature fügt nur die Verzweigung und die Abnahme hinzu. **Nicht** wiedergeöffnet wird eine Karte, die nur in einer Endspalte („Erledigt“) liegt — sie ist nicht archiviert; die Antwort ist 200 und ändert nichts (akzeptiert, siehe Konsequenzen).

**5. Sichtbarkeit (keine neue Regel, eine Prüfspur).** Der Schlüssel wird nur am Board gesucht, für das der Aufrufer das Bearbeitungsrecht schon bewiesen hat (404/403 kommen vorher, byte-gleich wie bisher); ein Treffer ist wegen Entscheidung 1 B eine Karte **dieses** Boards, also für den Aufrufer sichtbar (`Aufgabensichtbarkeit`: Platz auf einem aktiven, sichtbaren Board). Ein gleicher Schlüssel auf einem anderen, auch unsichtbaren Board ist ein anderer Name und verändert keine Antwort. **Vertrag an den Filter `schluessel` (I0035, ADR-0097 Nr. 7)**: der Filter ohne `board` verbindet `dbo.AufgabeSchluessel` **über `BoardId` mit den für den Aufrufer sichtbaren Boards**, nicht nur über die Sichtbarkeit der Aufgabe — sonst verriete `?schluessel=geheim` einer Karte, die auf zwei Boards liegt und nur auf dem unsichtbaren den Schlüssel trägt, dessen Wert (Wirkung `sichtbare`, ADR-0089). Probe fürs Gate des Filters: Karte auf A (sichtbar) und B (unsichtbar), Schlüssel nur auf B → `?schluessel=<Wert>` ist byte-gleich der Seite, wenn der Schlüssel nie vergeben wurde. Liest ein Weg später den Schlüssel einer Karte aus (Leseantwort, Liste), nennt er ihn nur je **sichtbarem** Board (`boards[].key`), nie auf der Karte ohne Board.

**6. Protokoll und Beobachtbarkeit.** Zeilen nennen Benutzer, Board, Aufgabe und Ergebnis, **nie den Schlüssel im Wortlaut** (nur die Länge in Codepunkten): `aufgabe.angelegt` unverändert plus `schluesselLaenge=<n>`; neu `aufgabe.schluessel-getroffen benutzerId boardId aufgabeId wiedergeoeffnet=<ja|nein>` (Information); `aufgabe.schluessel-wettlauf benutzerId boardId` (Information, der Verlierer hat gefangen). Nichts davon schreibt ins Ereignis- oder Verlaufsgedächtnis.

## Konsequenzen

- **Neu im Topic `Aufgaben`**: Komponente **A00155 Aufgabe Schlüssel** (`KanbanE.BL/Aufgaben/Schluessel`, Kind von A00031): `Schluesselregel` (Form und Speicherform), `SchluesselRepository` (Suchen, Einfügen, Fang), das Ergebnis `SchluesselGetroffen`; `AufgabeAnlegen` und `Aufgabenendpunkt` (Feld, Statusabbildung 200) wachsen um wenige Zeilen, der Endpunkt bleibt dünn.
- **Datenhoheit unverändert**: `dbo.AufgabeSchluessel` schreibt allein `Aufgaben`; `Platz` bleibt bei `Boards`; den Archivzustand schreibt allein I0111, I0039 ruft nur dessen Operation.
- **Durchsetzung** (Makro, X00007, X00014): (a) Integrationstest gegen SQL Server — 20 gleichzeitige Aufrufe mit **einem** Schlüssel: genau eine 201, 19 mal 200 mit derselben GUID, ein Zeileneintrag in `AufgabeSchluessel`, **eine** Nummer verbraucht (Zähler +1), kein 500; (b) deterministische Probe über den Haken `NachDerSchluesselsuche` (Verlierer-Pfad ohne Threads), mit Mutanten „Fang entfernt“, „Fang fängt jede 2627“, „Fang antwortet 409“; (c) Rücklesetest mit dem lesenden Weg über ` k4 `, `k4`, `k4` mit Füllzeichen, NFD-`ä`, `K4`, 128 und 129 Codepunkten, einem Steuerzeichen, einem Surrogat — gegen die echte Datenbank (Kollation); (d) Sichtbarkeitstest: unsichtbares Board und Board ohne Bearbeitungsrecht antworten mit `key` **byte-gleich** wie ohne (404/403 vor jedem Schlüsselurteil); ein Schlüssel auf dem anderen Board ändert nichts; (e) Architekturtest: jede Anweisung, die `dbo.Platz` löscht, nennt `dbo.AufgabeSchluessel`; nichts außer `Aufgaben` schreibt die Tabelle; (f) die Wiederholung schreibt **nichts**: Zähler der Historienzeilen, Nummern und Plätze vor und nach (Positivkontrolle: der erste Aufruf schreibt sie).
- **Betrieb**: Start spielt die Migration ein (idempotent); kein neuer Container, keine Konfiguration; Fehlerpfad: Verletzung eines anderen Index, Datenbankfehler → 500 mit Zeile (X00004). Eine Wiederholung ist ein Lesen: kein Ereignis, kein Live-Strom, keine Last auf dem Nummernzähler.
- **Sicherheit**: Label `sicherheit` — neues Eingabefeld an einer Grenze (Fremdtext), neue Existenzfrage (Schlüssel, Boardgrenze), Prüfen-dann-Handeln (Wettlauf), ein Zustandswechsel über ein schwächeres Recht (Wiederöffnen). Angriffsmatrix `Angriffsmatrix-I0039` mit mindestens: D1 Orakel über Board ohne Recht und mit Recht, aber ohne Sicht (Byte-Gleichheit); D2 Schlüssel auf zweitem Board, auch unsichtbar; D3 Wettlauf mit gleichem Schlüssel und mit zwei Schlüsseln, die erst nach der Normalisierung gleich sind; D4 Unicode (Füllzeichen, NFD, Bidi, Surrogat, 129 Punkte, Nullbyte); D5 Wiederholung mit abweichendem `zustaendige`/`spalte`/`zeitpunkt` — nichts wird geschrieben, kein Urteil darüber; D6 Wiederöffnen mit dem schwächsten Recht (nach I0111); D7 Filter `schluessel` (I0035) gegen den Vertrag Nr. 5; D8 Schlüssel im Protokoll (Markenwort suchen).
- **Oberfläche**: nicht betroffen. Der Dialog sendet keinen Schlüssel (ADR-0016 Entscheidung 6 C: er trüge das Wiederöffnen, das ein Mensch im Dialog nicht meint); es gibt keine Maske, keinen Reiter, keinen Weckruf. Der Schlüssel erscheint in keiner Ansicht (kein Wireframe).
- **Nachbarn**: *#35 / I0035*: der Filter `schluessel` und sein Index liegen auf dieser Tabelle; I0035 baut ihn **nach** diesem Feature (`Braucht` I0039, ADR-0097 Entscheidung 10) mit dem Vertrag aus Nr. 5; fehlt der Filter bis dahin, ist der Name ein unbekannter Name (400). *#36 / I0036*: `PATCH` kennt kein `key`; Sammel-Anlegen (I0096) ruft später dieselbe Operation je Eintrag in der gemeinsamen Transaktion — darum liegt die Schlüsselsuche in einem Baustein, der eine `SqlTransaktion` nimmt, und das Ergebnis `SchluesselGetroffen` ist für einen Sammelaufruf ein Eintrag mit `ok` (der Rahmen entscheidet über das Gesamtergebnis, nicht dieser ADR). *#42 / I0042, #98 / I0098*: die Nummer steht nicht im Schlüssel; 200 liest die **aktuelle** Nummer der Karte (auch nach einem Setzen); I0098 macht `board` optional und trägt `key` ohne `board` als 400 `key.ungueltig` nach; eine Aufgabe ohne Board kann keinen Schlüssel tragen (er ist ein Name des Boards). *#37 / I0037*: die Reservierung ändert den Schlüssel nicht; ein Treffer auf eine reservierte Karte antwortet 200 wie sonst, ohne die Reservierung zu berühren.
- **Akzeptierte Schwächen**: (1) `K4` ≠ `k4` und kein Schlüssel über 128 Codepunkte; (2) die Wiederholung ändert nichts — wer andere Werte will, schreibt per `PATCH` (Titel einer Karte, die ein Mensch geändert hat, bleibt der des Menschen); (3) eine Karte in einer Endspalte wird nicht „wieder geöffnet“, ein Sensor, dessen Befund wiederkehrt, nachdem ein Mensch die Karte auf „Erledigt“ gezogen hat, legt keine neue Karte an; (4) bis I0111 gebaut ist, ist das Wiederöffnen eine Verzweigung ohne Zweig; (5) der Verlierer des Wettlaufs verbraucht Folgenwerte (`PlatzOben`, `EreignisNr`) — Lücken sind erlaubt, die Nummer nicht; (6) der Fremdschlüssel auf `Platz` koppelt das spätere „Karte vom Board nehmen“ an diese Tabelle (Durchsetzung (e)).

## Erprobt

Wegwerf-Datenbank `arch39_probe` (entfernt), Schema wie oben mit einem Platz-Nachbau (`PK_Platz`, `UQ_Platz_Board_Aufgabe`): Ergebnisse gelesen in `gemeinsam/scratchpad/arch-39/probe-ausgabe.txt`:

- Fremdschlüssel auf die **Eindeutigkeitsbeschränkung** `(BoardId, AufgabeId)` ist möglich; gleicher Schlüssel auf einem Board **ohne** Platz der Karte: 547, nicht 2627.
- Derselbe Wert auf einem anderen Board mit eigener Karte: eingefügt (Kriterium „auf einem anderen Board entsteht mit `k4` eine eigene Aufgabe“). Derselbe Wert am selben Board: 2627 `PK_AufgabeSchluessel`. Ein zweiter Schlüssel für dieselbe Karte: 2627 `UQ_AufgabeSchluessel_Karte` (die beiden Namen sind unterscheidbar).
- `K4` neben `k4` am selben Board: beide da (Binärvergleich). Platz löschen, solange der Schlüssel hängt: 547 (kein Kaskade, fail-fast). Platz bewegen (`UPDATE SpalteId, Position`): erlaubt.
- Nicht erprobt: der Wettlauf selbst (braucht den Bau) und der Verbrauch der Nummer des Verlierers; beide stehen als Abnahme (a) und (b) unter „Durchsetzung“.

## Offene Fragen

1. **An den product-owner — Zuschnitt (Entscheidung 4)**: Die Zeile „archiviert wird sie wieder geöffnet“ hängt an I0111 (rot). Empfehlung: zwei Features (jetzt Anlegen mit Schlüssel, mit I0111 das Wiederöffnen), I0039 `gruen` nach beiden. Alternative: I0039 wartet auf I0111. Ohne Antwort gilt die Empfehlung.
2. **An den product-owner — Recht beim Wiederöffnen**: Reicht das Anlegerecht des Boards (Bearbeiten) oder verlangt I0111 für das Zurückholen mehr? Empfehlung: Bearbeiten; die Wiederholung ist eine Anlage, und wer anlegen darf, darf die schon angelegte Karte wieder auf die Tafel holen. Verlangt I0111 mehr, antwortet das Wiederöffnen mit 403 `recht.fehlt` **nach** dem Treffer (der Aufrufer sieht die Karte ohnehin) und öffnet nicht.
