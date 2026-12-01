# ADR-0031: Lesen ohne Sperren — `READ_COMMITTED_SNAPSHOT` vom Läufer gesetzt, Lesezugriffe schreibender Transaktionen behalten ihre Sperren

**Status**: Akzeptiert
**Datum**: 2026-12-01
**Entscheider**: Claude (autonom, architekt, Auftrag Betreiber)
**Kontext-Anforderung**: — (Karte #184 „Deadlock: Board lesen gegen Aufgabe anlegen liefert 500 unter Last“, Fehlerbehebung ohne neue Anforderung; Vision Leitplanken 2 und 7, Qualitätsziel „Boardsicht antwortet unter Last unter 300 ms“ aus ADR-0016)
**Erprobt durch**: Proben unter `gemeinsam/scratchpad/arch-184/` der Factory-Ablage (Stand `karte/184` cc171d4, SQL Server 2025 auf `mssql-lokal`, Wegwerf-Datenbank `kanbanE_Test_arch184_a`, danach gelöscht, `nice -n 10`, Rechnerlast 1–3): deterministische Verklemmung (`szenario2.sh`, `szenario3.sh`), Lastschleifen (`lauf.sh`), Läuferschritt (`p_alter.sql`); Deadlock-Graph aus `gemeinsam/scratchpad/entw1-176/lastmessung/deadlock-roh.xml`
**Ergänzt**: ADR-0002 (Isolationsstufe der Datenbank ist jetzt festgelegt), ADR-0015 (Konsequenz „Isolationsstufe unverändert“ gilt nicht mehr), ADR-0016 (der dort genannte Rückweg `READ_COMMITTED_SNAPSHOT` wird gegangen)

## Kontext

Belege:

- **Befund (Karte #184, Lauf 176-entwickler-6):** `GET /api/boards/{slug}` endet unter Last mit `SqlException 1205` → HTTP 500, auf `main` e44d815 91–128 × je 90-s-Lauf, Board-p95 981–2 600 ms. Der Deadlock-Graph nennt zwei Prozesse unter `read committed (2)`: der Leser (`BoardleseRepository.LiesSpaltenMitErsterSeite`) hält `S` auf einem Schlüssel von `dbo.Nummernkreis` und wartet auf `S` an `dbo.Platz` (PK_Platz); der Schreiber (`UPDATE dbo.Nummernkreis … OUTPUT`, `NummernkreisRepository.ZieheNaechsteNummer`) hält `X` auf `dbo.Platz` und wartet auf `X` an `dbo.Nummernkreis`.
- **Ursache im Code:** `AufgabeAnlegen.SpeichereAsync` legt `Platz` (X, bis Commit) an und zieht die Nummer **zuletzt** (ADR-0013, ADR-0016: „Zähler zuletzt“, damit die Sperre auf dem Zähler kurz ist). Der Leser ruft je Karte `Aufgabe` und `LEFT JOIN dbo.Nummernkreis` (für `Kennung`) und liest danach die nächste `Platz`-Zeile; unter `read committed` mit Sperren hält er die Lesesperre auf der zuletzt gejointen Nummernkreis-Zeile, solange er auf die nächste Zeile wartet. Die Reihenfolge der Positionen ist nicht die Reihenfolge der Commits (`SEQUENCE PlatzOben` fällt, der später begonnene Schreiber W2 mit dem kleineren Wert wird vor dem früheren W1 fertig): der Leser liest die fertige Zeile von W2 samt Nummernkreis-`S`, stößt auf die offene Zeile von W1, W1 will den Zähler — Kreis. Die Zählerzeile ist dieselbe für **alle** Karten eines Boards, darum trifft es jeden Leser.
- **Vorab vorhergesehen:** ADR-0016 (Konsequenzen, Pre-Mortem) und `A00028`/`A00032` (Offene Fragen) nennen `READ_COMMITTED_SNAPSHOT` ausdrücklich als Rückweg, „nicht eine andere Positionsvergabe“, wenn Boardsicht und Anlegen sich blockieren; ADR-0015 hielt die Isolationsstufe „unverändert, ADR-0002“. Die Wartezeit der Leser auf offene `Platz`-Einfügungen war bei 30 Dauerschreibern schon in der Probe von ADR-0016 gemessen (3 s).
- **Randbedingungen aus dem Bestand:** Migrationen laufen je Datei in **einer** Transaktion und dürfen keine Transaktionssteuerung enthalten (ADR-0002, ADR-0011); `ALTER DATABASE` ist in einer Transaktion nicht erlaubt (Probe: Fehler 226). Auf einer Datenbank läuft genau eine Instanz (Vision Leitplanke 2). Die Datenbank legt der Betreiber an (Kollation, ADR-0002); die Testdatenbanken legen `Testdatenbank` (Integration und Akzeptanz) an und lassen den Läufer ein.
- **Schreibende Transaktionen lesen auch:** `PlatzRepository.LiesBisherigenPlatz`, `LiesNachbarn` und `LiesHoechstePosition` (Karten bewegen, ADR-0022) lesen `Platz` ohne Hinweis, nachdem die Board-Zeile gesperrt ist. **Anlegen nimmt die Board-Zeile nicht** (ADR-0022), kann also gleichzeitig offene Einfügungen auf `Platz` haben. Unter Sperren wartet der Beweger auf sie und sieht sie; unter Zeilenversionen sähe er sie nicht.

## Optionen

**A: `READ_COMMITTED_SNAPSHOT ON` an der Datenbank**, gesetzt vom Läufer beim Start; alle Lesezugriffe ohne Hinweis lesen die letzte bestätigte Zeilenversion und nehmen keine Lesesperren. Stärke: beseitigt die **Klasse** Leser-gegen-Schreiber (Verklemmung und Wartezeit), nicht nur die beobachtete Kante; keine Änderung der Abfragen; der Rückweg stand schon in ADR-0016. Schwäche: ändert das Verhalten **jedes** Lesens ohne Hinweis, auch in schreibenden Transaktionen (siehe Festlegung 2); Zeilenversionen kosten `tempdb`; der Schalter ist ein `ALTER DATABASE` und passt nicht in eine Migrationsdatei.
**B: `ALLOW_SNAPSHOT_ISOLATION ON`, nur das Board-Lesen läuft in einer Transaktion `Snapshot`.** Stärke: Wirkung nur dort, wo gewollt; schreibende Transaktionen behalten ihre Sperren. Schwäche: ebenfalls ein `ALTER DATABASE`; jeder künftige Lesepfad (Suche, Liste, Karten-Seite, Info) muss es wissen, ein vergessener Pfad verklemmt wieder (die Klasse bleibt offen); Lesen braucht Transaktion und Umgebungswissen im Repository; Aktualisierungskonflikt-Fehler 3960 nur bei Schreiben unter Snapshot, hier nicht.
**C: Schreiber zieht die Nummer zuerst (Reihenfolge Nummernkreis → Platz).** Stärke: nur eine Zeile Code, keine Datenbankeinstellung. Schwäche: der Zähler (heiß, einer je Board) wird bis zum Commit gehalten — alle Anleger eines Boards laufen hintereinander, und jeder Leser wartet auf die ganze Transaktion (ADR-0013/0016 haben „zuletzt“ gerade deswegen gewählt). Probe: W2 wartet 4 527 ms statt 1 018 ms auf W1, der Leser 2 002 ms.
**D: Lesen ohne Nummernkreis-Join** (`Kennung` aus einem eigenen, vorangestellten Lesen der Kreise). Stärke: beseitigt genau die beobachtete Kante. Schwäche: der Leser **wartet weiter** auf offene `Platz`-Einfügungen (Probe: 2 092 ms bis W1 fertig; Last p95 1,1–2,6 s, Ziel 300 ms unerreicht), und jede andere Zeile, die er in einer Zeile lang hält (`Aufgabe`, `AufgabeZustaendige`), ist die nächste Kante: die Klasse bleibt.
**E: Wiederholung bei 1205.** Stärke: einfach, kein Schema. Schwäche: heilt die Wartezeit nicht (Ziel p95 < 300 ms), verdeckt die Ursache, bricht „keine Wiederholungsschleife“ (ADR-0016, ADR-0022) und die Abnahme „0 Einträge `sql_nummer=1205`“ wörtlich.
**F: `NOLOCK`/`READPAST` im Leser.** Stärke: keine Sperren. Schwäche: schmutzige Lesungen (Karten, die zurückgerollt werden, doppelte oder fehlende Zeilen bei Seitenteilungen) bzw. fehlende Karten bei `READPAST`; widerspricht „Boardsicht zeigt bestätigte Stände“.

## Entscheidung

**Gewählt: A, mit Festlegung 2.** A beseitigt die Klasse statt einer Kante, braucht keine Änderung der Leseabfragen und ist der in ADR-0016 vorgesehene Rückweg. Die Schwäche von A (Verhaltensänderung für Lesen in schreibenden Transaktionen) wird mit `READCOMMITTEDLOCK` auf genau den drei Platz-Lesungen des Bewegens aufgefangen — dort wirkt die Sperre als Teil des Entwurfs (ADR-0022). B hätte keine Wirkung auf künftige Lesepfade, C und D lösen nicht das Ziel (p95 < 300 ms), E und F brechen eine Vorgabe.

Festlegungen:

1. **Der Läufer setzt die Einstellung** (Topic `Migrationen`, A00018): vor dem Lesen des Journals, **außerhalb** jeder Transaktion und nicht als `.sql`-Datei, prüft er `SELECT is_read_committed_snapshot_on FROM sys.databases WHERE database_id = DB_ID()` und führt bei `0` `ALTER DATABASE CURRENT SET READ_COMMITTED_SNAPSHOT ON WITH ROLLBACK IMMEDIATE` aus. `ROLLBACK IMMEDIATE`, weil die Anweisung sonst wartet, solange irgendeine andere Verbindung (auch eine ruhende des Pools, auch ein offenes Werkzeug des Betreibers) offen ist (Probe: Anweisung hängt 4 s bis zur Zeitgrenze); beim Start gibt es nach Leitplanke 2 keine andere Instanz, und die Anweisung läuft nur einmal je Datenbank. Scheitert sie (fehlendes Recht `ALTER` auf der Datenbank), verweigert der Start mit **Exit-Code 3** und nennt Einstellung und Fehlergrund (A00023). Der Zustand `1` kostet je Start eine Abfrage. Die Datei-Vorprüfung auf Transaktionssteuerung bleibt unberührt.
2. **Lesen in schreibenden Transaktionen mit Sperrbedarf behält das Verhalten von heute:** `LiesBisherigenPlatz`, `LiesNachbarn`, `LiesHoechstePosition` in `PlatzRepository` lesen `dbo.Platz WITH (READCOMMITTEDLOCK)`. Grund: „Mitte der Nachbarn“ kann einen Folgenwert treffen, dessen Anleger noch offen ist (Nachbarn −1024 und −3072 bestätigt, −2048 vom offenen Anleger vergeben): unter Zeilenversionen sähe der Beweger −2048 nicht und verletzte `PK_Platz` (2627, 500); unter Sperre wartet er auf den Anleger und rechnet mit −2048. Weitere Lesungen in Schreibwegen (`UnbekannteKuerzel` auf `Person`, `LiesErsteSpalte`/`LiesGewaehlteSpalte` mit `HOLDLOCK`, Benutzer-Zeilen mit `UPDLOCK`) brauchen keinen Hinweis: sie sehen entweder bestätigte Stände ohne Schaden oder tragen schon ihren eigenen Sperrhinweis (`HOLDLOCK`/`UPDLOCK` gelten unter Zeilenversionen weiter).
3. **Alle anderen Lesungen bleiben, wie sie sind** und lesen ab jetzt die letzte bestätigte Version: Boardsicht (`BoardleseRepository`), Kartenseiten, Boardsuche, Liste, Rechte, Info. `anzahl` und `karten` sind getrennte Lesungen (ADR-0015) und bleiben es.
4. **Anlegen ändert sich nicht:** Nummer zuletzt, eine Transaktion, keine Wiederholungsschleife. Ein `1205` bleibt ein Fehler (500 mit Protokollzeile `sql_nummer=1205`), kein Fall, den der Code fängt.
5. **Testdatenbanken** laufen wie Produktion: sie bekommen die Einstellung vom Läufer beim ersten Einspielen (Integration und Akzeptanz), kein zweiter Weg; eine Datenbank-Vorlage (A00075) trägt sie mit.

Bewusst in Kauf genommen:
- **Zeilenversionen kosten `tempdb`** (14 Byte je Zeile und die Versionen offener Transaktionen). Bei dem Lastprofil (rund 50 Anfragen je Sekunde, Transaktionen unter einer Sekunde) belanglos; langlaufende offene Transaktionen ließen den Versionsspeicher wachsen — das Protokoll langer Transaktionen (X00007, Schwelle 1 000 ms) ist der Frühindikator.
- **Der Start braucht das Recht, die Einstellung zu ändern**, und das Setzen rollt andere Verbindungen zurück. Beides trifft nur den ersten Start gegen eine Datenbank ohne Einstellung; wer das Recht nicht vergeben will, stellt die Einstellung vorher selbst — der Läufer erkennt `1` und tut nichts.
- **Lesen sieht nie eine offene Zeile**: eine Karte, deren Anlegen noch läuft, fehlt in der Sicht (vorher: der Leser wartete auf sie). Das Ereignis nach dem Commit (ADR-0007) und das Nachladen heilen das; für den Leser ist es der Bestätigungsstand, den die Vision verlangt.
- **Jede künftige schreibende Transaktion, die auf einem Lesen als Wache beruht**, muss `READCOMMITTEDLOCK`, `UPDLOCK` oder `HOLDLOCK` nennen; das ist eine stille Regel, die der Test unten und X00007 festhalten.

## Erprobt

Probe gegen die lokale SQL-Server-Instanz, Wegwerf-Datenbank mit der Kollation aus ADR-0002; vereinfachtes Schema (`Nummernkreis`, `Spalte`, `Aufgabe`, `AufgabeZustaendige`, `Platz` mit den Schlüsseln der Migrationen 0003–0006), 1 000 Aufgaben in Spalte 1, fünf in Spalte 2; der Leser ist die Abfrage `LiesSpaltenMitErsterSeite` wörtlich; Schreiber wie `AufgabeAnlegen` (Folgenwert, `Aufgabe`, `Platz`, Nummer zuletzt). Größenordnung, kein Gate (Rechnerlast 1–3).

| Versuch | Ergebnis |
|---|---|
| Szenario: W1 beginnt, hält die Platz-Einfügung in Spalte 2 4–5 s; W2 beginnt später (kleinerer Wert), wird fertig; der Leser startet danach — **Basis** | Leser **1205** nach 2 882–2 911 ms (dreimal, auch in der Wiederholung) — der Graph von #184 |
| dasselbe mit nur W1 (ohne fertige Zeile von W2) | kein Kreis: der Leser wartet 2 628 ms bis zum Commit von W1 |
| dasselbe mit **A** (`READ_COMMITTED_SNAPSHOT ON`) | Leser 4 ms, 59 Zeilen, `anzahl` 4 040 (offene Zeile unsichtbar), W1/W2 unverändert; mit nur W1 20 ms |
| dasselbe mit **D** (ohne Nummernkreis-Join) | keine Verklemmung, Leser **2 092 ms** (wartet auf W1) |
| dasselbe mit **C** (Nummer zuerst) | keine Verklemmung, Leser 2 002 ms, W2 **4 527 ms** statt 1 018 ms |
| Schleife 20 s: sechs Schreiber (je ~50 ms Pause, Spalte 2), vier Leser | Basis: Leser p95 1 147–1 156 ms, max 4,3 s, 80 Lesungen je Leser; D: p95 1,1–2,6 s; **A: p95 20–21 ms, max 46–70 ms, 442–487 Lesungen je Leser**, Schreiber 204–208 gleich, 0 Fehler |
| Läuferschritt | `ALTER DATABASE` in einer Transaktion: Fehler 226 (also nie in einer Migrationsdatei); allein auf der Verbindung mit `WITH ROLLBACK IMMEDIATE`: Wert 0 → 1; ohne die Klausel bei offener zweiter Verbindung: hängt |

- **Grenzen der Probe:** vereinfachtes Schema, SQL-Schleifen statt der HTTP-Schicht und des Lastgenerators `lg.py`; die Verklemmung ist deterministisch nachgestellt, in der freien Schleife trat sie nicht von selbst auf (dort zeigte die Basis die Wartezeit). Ob p95 < 300 ms bei 28 Clients und 1 000 Aufgaben über die HTTP-Schicht hält, belegt die Lastprobe der Karte (Abnahme), nicht diese ADR. Die Probe von C in der Schleife war durch einen Skriptfehler unbrauchbar; belegt ist C nur im Szenario. Das Verhalten des Beweger-Nachbarn unter Zeilenversionen ist hergeleitet (Mitte-Rechnung), nicht gemessen — die Durchsetzung unten macht daraus einen Test.

## Konsequenzen

**Positiv:**
- Die Boardsicht wartet auf keinen Schreiber und verklemmt mit keinem: die Klasse Leser-gegen-Schreiber ist weg, nicht nur die Kante über `Nummernkreis`.
- Anlegen bleibt in der Form von ADR-0016 (Nummer zuletzt, kurze Sperre auf dem Zähler).
- Die Abnahme der Karte (0 × 500, 0 × `sql_nummer=1205`, p95 < 300 ms) hängt an einem Mechanismus, nicht an Glück der Last.

**Negativ / Inkauf zu nehmen:** siehe oben.

**Durchsetzung (Makro):**
- **Deterministischer Integrationstest** (Test zuerst, `KanbanE.BL.IntegrationTests`, gegen SQL Server): Board mit zwei Spalten, in Spalte 1 eine Aufgabe mit Nummer; ein Schreiber **W1** läuft `AufgabeAnlegen` in Spalte 2 und hält an einem Haken im Repository **nach `PlatziereObenAsync`, vor `NaechsteAsync`** (ein `TaskCompletionSource`-Paar); ein zweiter Schreiber **W2** legt danach in Spalte 2 an und wird fertig (kleinerer Folgenwert, vor W1 bestätigt); dann ruft der Test `BoardleseRepository.LiesSpaltenAsync` auf und gibt W1 frei. Erwartung: der Leser **ist fertig, bevor W1 freigegeben wird** (`Task.WhenAny` mit Frist 5 s), ohne Ausnahme, mit W1 nicht in der Antwort; danach laufen W1 und W2 durch, Nummern lückenlos. **Positivkontrolle:** auf `main` (ohne Läuferschritt) schlägt derselbe Test mit `SqlException 1205` fehl; mit `READ_COMMITTED_SNAPSHOT OFF` gesetzt (Test-Hilfe) ebenso. Die Reihenfolge ist durch die Haken festgelegt, keine Last nötig.
- **Läufertest:** Datenbank ohne Einstellung → nach `EinspielenAsync` ist `is_read_committed_snapshot_on = 1`; zweiter Lauf ändert nichts und schickt kein `ALTER`; ein Login ohne das Recht → `StartVerweigertException` mit Code 3 und der Einstellung im Text; mit einer zweiten offenen Verbindung gelingt das Setzen (`ROLLBACK IMMEDIATE`).
- **Test des Bewegens unter Versionen:** drei bestätigte Karten mit Werten −1024 und −3072 (Lücke −2048); ein offener Anleger hält den Wert −2048 (Haken wie oben); ein Zug „Platz 2“ in dieselbe Spalte wartet auf den Anleger (Antwort erst nach dessen Commit) und endet ohne `2627`; **Positivkontrolle:** dieselbe Anordnung mit `Platz` ohne `READCOMMITTEDLOCK` endet mit `2627` (Mutationsprobe auf die Hinweise).
- Das Lastprofil der Karte bleibt die Abnahme (Messung, nicht Gate): 90 s, je Sekunde 12 `POST /api/aufgaben` und 25 `GET /api/boards/<slug>`, 28 Clients, 1 000 Aufgaben: 0 × 500, 0 × `sql_nummer=1205`, Board-p95 < 300 ms.
- Bestehende Tests: ADR-0022 E3 (16 Beweger, 4 Anleger, ein Leser) und ADR-0016 (20 gleichzeitige Anleger, Leser unter 300 ms) laufen unverändert weiter und müssen unter der Einstellung grün bleiben.

**Festlegungen für den Bau (Richtung, nicht Zeile für Zeile):**
- `Source/KanbanE.BL/Migrationen/`: neue Klasse (z. B. `Datenbankeinstellung`) mit `StelleSicherAsync(SqlVerbindung, ct)`, aufgerufen in `MigrationenEinspielen.EinspielenAsync` direkt nach `OeffneZumStartAsync`, vor `LiesJournalAsync`; Fehler in `StartVerweigertException(Startcode.Migration, …)`; eine Protokollzeile, wenn sie ändert.
- `Source/KanbanE.BL/Boards/Platzierung/PlatzRepository.cs`: `WITH (READCOMMITTEDLOCK)` an `dbo.Platz` in `LiesBisherigenPlatz`, `LiesNachbarn`, `LiesHoechstePosition` (Kommentar: „liest unter Sperre; Anlegen hält offene Zeilen ohne Board-Sperre“).
- Keine Migration `.sql`, keine Änderung an `BoardleseRepository`, `AufgabeAnlegen`, `NummernkreisRepository`.
- Doku mit dem Bau: A00018 (Schnittstelle), X00007 (Isolation), A00028/A00032 (Offene Fragen erledigt).

## Pre-Mortem

| Wir sind gescheitert, weil … | Früh-Indikator | Gegenmaßnahme im Entwurf |
|---|---|---|
| der Beweger unter Versionen eine offene Zeile übersieht (`PK_Platz` 2627) | Test „Bewegen neben offenem Anleger“ rot, Protokoll `sql_nummer=2627` | `READCOMMITTEDLOCK` auf den drei Platz-Lesungen (Festlegung 2), Mutationsprobe |
| der Anwendungslogin das Recht nicht hat und der Start verweigert | Exit-Code 3 mit Text „READ_COMMITTED_SNAPSHOT“ | Meldung nennt Einstellung und Recht; der Betreiber kann sie vorab selbst setzen, der Läufer erkennt `1` |
| `tempdb` wächst durch lange offene Transaktionen | Protokoll „lange Transaktion“ (> 1 000 ms), Größe `tempdb` | Transaktionen bleiben kurz (X00007); Messung im Betrieb |
| p95 bleibt über 300 ms, weil die Zeit woanders liegt (Zählen, Abfrageplan, Verbindungspool) | Lastprobe der Karte: p95 ≥ 300 ms ohne 500 | Plan und Wartezeiten messen (`sys.dm_os_wait_stats`); Rückweg ist nicht „andere Isolation“, sondern der Abfrageplan |
| eine neue schreibende Transaktion beruht auf einem Lesen als Wache und schlüpft durch | Mutationstest „Hinweis weg“ rot | Regel in X00007; Reviewer-Prüfpunkt „Lesen in Schreibwegen nennt Sperrhinweis“ |
| der Leser zeigt kurz eine Karte weniger als der Schreiber gerade angelegt hat | Nutzer meldet „Karte erscheint verzögert“ | Ereignis nach dem Commit (ADR-0007) löst das Nachladen aus; Bestätigungsstand ist Absicht |

## Offene Fragen (mit Empfehlung)

- Keine, die den Bau aufhält. Empfehlung für den Betrieb: die Einstellung in der Anleitung zur Datenbank nennen (ein Satz in der Installationsbeschreibung), damit ein Betreiber sie vor dem ersten Start setzen kann.

## Quellen / Bezuege

- Karte #184; Deadlock-Graph `gemeinsam/scratchpad/entw1-176/lastmessung/deadlock-roh.xml`; Lastgenerator `lg.py`, `m3.py` ebenda
- ADR-0002, ADR-0007, ADR-0011, ADR-0013, ADR-0015, ADR-0016, ADR-0022
- `Source/KanbanE.BL/Aufgaben/AufgabeAnlegen.cs`, `Nummernkreise/NummernkreisRepository.cs`, `Boards/Ansicht/BoardleseRepository.cs`, `Boards/Platzierung/PlatzRepository.cs`, `Migrationen/MigrationenEinspielen.cs`
- Aspekt X00007; Bausteine A00018, A00028, A00032, A00055
