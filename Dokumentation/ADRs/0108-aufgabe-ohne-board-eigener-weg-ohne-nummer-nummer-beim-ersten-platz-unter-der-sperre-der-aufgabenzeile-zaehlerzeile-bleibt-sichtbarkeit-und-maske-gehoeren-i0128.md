# ADR-0108: Aufgabe ohne Board — eigener Weg ohne Nummer, Nummer beim ersten Platz unter der Sperre der Aufgabenzeile, Zählerzeile bleibt, Sichtbarkeit und Maske gehören I0128

**Status**: Akzeptiert (die Fragen 1–3 gehen an den product-owner; bis zur Antwort gilt die Empfehlung, keine hält den Bau auf)
**Datum**: 2026-12-15
**Entscheider**: Claude (autonom, architekt, Auftrag Director, Karte #98)
**Kontext-Anforderung**: — (Karte #98 I0098 „Nummer aus dem Nummernkreis“, WBS D0010; Auftrag `Dokumentation/Auftrag/kanbanE-auftrag.md` Z. 155 und Z. 311–316; ADR-0013 Zählerzeile, ADR-0016 Anlegen, ADR-0061 Nummernkreise, ADR-0071 Board löschen, ADR-0091 Durchgriff des Superadmin, ADR-0097 Sichtbarkeitsregel, ADR-0107 Duplizieren auf `karte/97`)
**Erprobt durch**: — (kein Build im Auftrag; die Annahmen sind am Code gelesen, `main` 77e730e6; die Abnahme-Proben P1–P10 stehen unten)

## Kontext

Bestand (am Code gelesen, `main` 77e730e6):

- **Vergabe**: `NummernkreisRepository.NaechsteAsync` ist `UPDATE dbo.Nummernkreis SET Letzte = Letzte + @n OUTPUT inserted.Letzte` (`Nummernkreise/NummernkreisRepository.cs:28–44`), je Kreis eine Zählerzeile; der Anlegeweg ruft sie als **letzten** Schreibvorgang (`Aufgabenanlegeschritt.NummeriereAsync`, danach `AufgabenRepository.NummerEintragenAsync`). Die Sperre der Zählerzeile hält bis zum Commit, Rollback nimmt die Nummer mit, der Zähler sinkt nie. Probe des Bestands: `AufgabeAnlegenTests` Zeile 267 (20 gleichzeitige Anlegen, jedes zehnte scheitert → `1..18`, je ein Zählerschritt, keine Verklemmung), `NummernUeberBoardsTests` Zeile 79 (50 Anlegen auf 5 Boards eines Kreises, jede zehnte zurückgerollt → `NUM-1..45`); ADR-0013: `SEQUENCE` ließ 213 Lücken.
- **Aufgabe ohne Nummer gibt es schon im Schema**: `Aufgabe.NummernkreisId/Nummer` sind `NULL` bis zur Eintragung, `CK_Aufgabe_Nummer` erlaubt nur beide `NULL` oder beide gesetzt, `UX_Aufgabe_Nummer (NummernkreisId, Nummer) WHERE Nummer IS NOT NULL` (`Migrationen/0006_aufgabe.sql`).
- **Anlegen verlangt ein Board**: `AufgabeAnlegen` weist ohne `board` mit `OhneBoard` ab (400 `board.fehlt`, `Aufgabenendpunkt.cs:142`); der Weg trägt `Wirkungen.BoardBearbeitenMitNachtrag`, `Board` ist `JsonRequired` (`Aufgabenendpunkt.cs:27, 208`). Ein Weg, der eine Aufgabe ohne Platz anlegt, existiert nicht.
- **Aufgaben ohne Board gibt es trotzdem**: Board löschen (ADR-0071, PO #86) lässt Aufgaben, die nur dort lagen, **mit ihrer Nummer** bestehen; die Sichtbarkeitsregel (`Boards/Platzierung/Aufgabensichtbarkeit.cs`, ADR-0097 Entscheidung 1) gibt eine Aufgabe ohne jeden Platz nur dem Superadmin; PO 2026-12-11 (#86, Frage 2): die Regel für Anleger und Zuständige trifft I0128.
- **Auflegen auf ein Board**: das Hinzufügen eines Platzes zu einer bestehenden Aufgabe ist I0129 (rot); `PlatzRepository` und `Platzierung` (A00032) kennen es noch nicht. Sonst bekommt eine Aufgabe ihren ersten Platz nur beim Anlegen, Ausgliedern und Duplizieren (alle drei: neue Aufgabe, Nummer sofort).
- Auftrag Z. 311–316: „Eine Aufgabe, die ohne Board angelegt wird, hat noch keine Nummer; sie bekommt sie, wenn sie zum ersten Mal auf ein Board gelegt wird“; „Eine Nummer wird atomar vergeben … nie wiederverwendet, auch nicht nach dem Löschen“; „Eine einmal vergebene Nummer ist fix … auch wenn sie auf weitere Boards gelegt wird oder ihr Board einen anderen Default-Nummernkreis bekommt“.
- ADR-0107 (`karte/97`, Zeile 117) lässt „Kopie einer boardlosen Quelle“ ausdrücklich für I0098 offen.

Qualitätsziele mit Szenario:

| Ziel | Szenario (Maß) |
|---|---|
| Nummerntreue | 20 gleichzeitige Anlegeaufrufe auf einem Board, dazwischen boardlose Anlegen und Auflegen boardloser Aufgaben: die Aufgaben mit Nummer tragen genau `1..k` ohne Lücke und ohne Doppel, kein Aufruf endet in 1205 (Verklemmung); eine zurückgerollte Anlage verbraucht keine Nummer; eine gelöschte Nummer erscheint nie wieder |
| Kein Orakel, kein Ausweiten | Wer eine boardlose Aufgabe nicht sehen darf, erfährt weder, dass sie existiert, noch ihre Nummer; I0098 macht niemandem etwas neu sichtbar (Matrix C aus I0086) |
| Änderbarkeit | Eine zweite Maske („+ Neue Aufgabe“ in der Aufgabenliste) und die Nachbarn #42, #97, #129 hängen sich an einen Schritt, nicht an eine Kopie des Anlegens |

## Optionen

### Entscheidung 1 — Wie wird die Nummer vergeben (Bestand bestätigen oder wechseln)

**A: Zählerzeile je Kreis, `UPDATE … OUTPUT` als letzte schreibende Anweisung (Bestand, ADR-0013).** Stärke: lückenlos bei Rollback (belegt: `1..n` bei 10 % Rollbacks), nie wieder vergeben, weil der Zähler nur steigt, Sammelblock in einer Anweisung (`Naechste(tx, kreis, n)`), verklemmungsfrei, weil jeder Schreiber die Zählerzeile zuletzt nimmt. Schwäche: Anlegen auf einem Kreis ist serialisiert (gemessen 157 Vergaben/s auf einem Kreis; Rückweg und Richtungsfrage stehen in A00025).

**B: `SEQUENCE` je Kreis.** Stärke: sperrfrei, schnell. Schwäche: nach Rollback entsteht eine Lücke (Probe ADR-0013: 213 Lücken bei 2000 Versuchen) — verletzt „lückenlos“.

**C: `MAX(Nummer)+1` unter Bereichssperre.** Stärke: keine Zählertabelle. Schwäche: gibt die Nummer der zuletzt gelöschten Aufgabe wieder aus (verletzt „nie wieder vergeben“) und verklemmt unter Bereichssperren (Befund bei Platz, A00032).

**Gewählt: A.** Keine Neuentscheidung; der Bestand erfüllt beide Hälften des Kriteriums. Genau gesagt heißt „lückenlos“: eine Nummer wird nie verbraucht, ohne dass eine Aufgabe sie trägt, **außer** durch endgültiges Löschen (I0112) — dort bleibt die Lücke, weil „nie wieder“ Vorrang hat. Rollback einer Anlage hinterlässt keine Lücke.

### Entscheidung 2 — Wie wird eine Aufgabe ohne Board angelegt

**A: Derselbe Weg, `board` darf `null` sein.** Stärke: ein Weg. Schwäche: ein vergessenes oder falsch geschriebenes Feld legt still eine Aufgabe an, die nur der Superadmin sieht; `null` und „fehlt“ unterscheiden sich im JSON nur mit Sondercode; Wirkung `board` (Recht am Board) passt nicht, weil es kein Board gibt.

**B: Derselbe Weg mit Marker `"ohneBoard": true`.** Stärke: ausdrücklich. Schwäche: ein Körper mit zwei Formen (Board-Felder, Nachtrag, Spalte, `key` sind dann verboten), die Wirkung `board` am Weg lügt für die zweite Form, die Fehlerliste und die Beschreibung des Wegs vermischen zwei Verträge.

**C: Eigener Weg `POST /api/aufgaben/ohne-board`.** Stärke: eigene Wirkung (`offen`: jeder Angemeldete, ohne Boardbezug, ADR-0088), eigener schmaler Körper `{titel, zustaendige?}`, eigene Fehlerliste, ein fehlendes `board` am Bestandsweg bleibt 400. Schwäche: ein zweiter Weg samt Beschreibung zu pflegen; die Maske wählt den Weg nach der Auswahl.

**Gewählt: C.** Die Schwäche ist klein (ein Endpunkt, ein Interactor), und die Verwechslung „vergessenes Board“ ↔ „gewollt boardlos“ ist ausgeschlossen.

### Entscheidung 3 — Wann und wo bekommt die Aufgabe ihre Nummer

**P1: Beim Auflegen, im Schreibweg des Auflegens, unter der Sperre der Aufgabenzeile, als letzter Schreibvorgang.** Stärke: eine Transaktion mit dem Platz — kein Platz ohne Nummer, keine Nummer ohne Platz; die Aufgabenzeile entscheidet den Wettlauf „zwei Boards gleichzeitig“; die Reihenfolge Aufgabe → Platz → Zähler ist die des Bestands. Schwäche: jeder künftige Weg, der einer Aufgabe einen Platz gibt, muss den Schritt rufen (Durchsetzung unten).

**P2: Datenbank-Trigger auf `Platz`.** Stärke: kein Weg kann es vergessen. Schwäche: versteckte Logik, der Zähler wäre nicht der letzte Schreibvorgang (der Trigger feuert mitten im Einfügen), Testbarkeit schlechter, widerspricht der Hausregel „Logik im Interactor“.

**P3: Nummer schon beim boardlosen Anlegen aus einem Standardkreis des Anlegers.** Stärke: nie ohne Nummer. Schwäche: widerspricht dem Auftrag (Z. 314); es gibt keinen „Kreis des Anlegers“.

**Gewählt: P1.** Der Schritt `NummeriereWennNochKeine` zieht nur, wenn `NummernkreisId IS NULL`; eine vorhandene Nummer bleibt fix (Auftrag Z. 316; auch nach „Board löschen“ und „Kreis umstellen“).

## Entscheidung

Festlegungen (jede mit Abnahme-Probe unten):

1. **Vergabe unverändert** (Entscheidung 1 A). Es gibt genau einen Ort, der `Letzte` erhöht (`NummernkreisRepository`), und genau einen, der `Aufgabe.Nummer` schreibt (`AufgabenRepository.NummerEintragenAsync`).
2. **Weg ohne Board.** `POST /api/aufgaben/ohne-board`, Körper `{"titel": …, "zustaendige": [Kürzel]?}`, unbekannte Felder (`board`, `spalte`, `zeitpunkt`, `key`) → 400 `anfrage.ungueltig`; Wirkung `offen` (feste Liste der Wirkungen bekommt einen Eintrag mit Begründung im Diff), Sitzung oder Key, nicht bei Passwortpflicht; Körpergrenze unverändert 16 KiB vor dem Lesen (`Jsonanfrage.HoechstgroesseInByte`, 413 `anfrage.zu-gross`, Grenzprobe fürs Gate: `Content-Length: 16385` und chunked 1 MiB); Antwort `201` wie `POST /api/aufgaben` mit `board: null`, `spalte: null`, `nummer: null`, `Cache-Control: no-store`; Fehler 400 `titel.ungueltig`, `zustaendige.ungueltig`, `zustaendige.unbekannt`, `zustaendige.stillgelegt`. Es gibt kein 403 und kein 404 (kein Board, keine Quelle); Nachtragen entfällt (das Recht dazu hängt am Board, ADR-0074), ebenso der Schlüssel `key` (je Board, I0039).
3. **Interactor.** Neue Komponente `Aufgabe ohne Board anlegen` (A00164, `KanbanE.BL/Aufgaben/OhneBoard`): Eingabe prüfen (`Aufgabeneingabepruefung`, `Titelregel`, `Kuerzelliste`), Zuständige über das Topic Personen auflösen, dann eine neue Methode `Aufgabenanlegeschritt.LegeOhnePlatzAnAsync` (Aufgabe, Zuständige, `aufgabe.angelegt` mit `BoardId NULL` und ohne `boardId`/`spalteId` im Wert; kein Platz, kein Zugang, kein Zähler, keine Strommeldung, weil es kein Board gibt). `LegeAnAsync` und `NummeriereAsync` bleiben unverändert in Signatur und Verhalten (ADR-0056, ADR-0107 und `karte/95` teilen sie).
4. **Nummer beim ersten Platz.** `Aufgabenanlegeschritt.NummeriereWennNochKeineAsync(tx, ort, aufgabeId)`: (a) Zeile der Aufgabe `UPDLOCK` lesen, (b) ist `NummernkreisId` gesetzt: nichts tun, die Nummer bleibt, (c) sonst `NaechsteAsync(tx, ort.KreisId, 1)` und Eintragen mit `WHERE Nummer IS NULL`; betrifft das Eintragen nicht genau eine Zeile, bricht die Transaktion ab (der Zähler geht mit zurück). Der Kreis ist der des Zielboards zum Zeitpunkt des Platzierens (`Anlageort.KreisId`). Aufrufer ist **ausschließlich** I0129 (Auflegen), und zwar als letzter Schreibvorgang nach dem Platz. Jede **neue** Aufgabe mit Platz (Anlegen, Ausgliedern, Duplizieren) nummeriert weiter sofort mit `NummeriereAsync` und dem Kreis des Zielboards (#97: Kopie bekommt die Nummer des **Kreises ihres Zielboards**, nie die der Quelle).
5. **Sperrfolge** für alle Wege mit Nummer: Zeile der Aufgabe → Board-Zeile (nur Bewegen/Neuordnen, ADR-0022) → Platz → Zählerzeile; kein Weg, der die Zählerzeile hält, schreibt danach noch etwas. Das ist X00007 („Zähler zuletzt“) um den ersten Platz erweitert.
6. **Sichtbarkeit unverändert.** Eine Aufgabe ohne jeden Platz sieht nur der Superadmin; die Regel für Anleger und Zuständige trifft I0128 (PO 2026-12-11 #86, Frage 2; Auftrag Z. 155 sagt „Anleger und Superadmin“, die Linie des PO nennt zusätzlich die Zuständigen — sie entscheidet dort). `SiehtDieAufgabe`, `Aufgabensichtbarkeit.IstSichtbar` und alle Schreiber (Ändern, Kommentieren, Reservieren …) bleiben unberührt. Folge: bis I0128 gebaut ist, sieht der Anleger seine boardlose Aufgabe nicht wieder; darum gibt es in I0098 **keine Maske**, und I0128 kommt vor jeder Freigabe der Maske.
7. **Die Maske** „+ Neue Aufgabe“ der Aufgabenliste ist eine **eigene Interaction in D0014** („Neue Aufgabe in der Aufgabenliste, mit und ohne Board“), Braucht I0098 und I0128, Label `oberflaeche`, Artboard zuerst: der Dialog bekommt eine Auswahl „Board“ mit dem Eintrag „Kein Board (nur für mich)“ und ruft je Auswahl `POST /api/aufgaben` oder `POST /api/aufgaben/ohne-board`. Gründe: D0014 hat noch kein Artboard und die Seite fehlt (I0128 rot); das Kriterium von I0098 ist serverseitig vollständig abnehmbar; eine Maske hier würde die Karte an den Artboard- und Seitenbau binden.
8. **Löschen und Wiedervergabe.** Eine gelöschte Nummer wird nie wieder vergeben, weil nur `Letzte` zählt (Festlegung 1). Der Löschweg selbst (I0112) schreibt am Zähler nichts; die Probe P8 löscht die Aufgabe mit der höchsten Nummer per Testhilfe und prüft die nächste.

Die gewählten Schwächen, bewusst akzeptiert:

- Anlegen und erstes Auflegen auf einem Kreis bleiben serialisiert; Richtwert aus A00025 gilt (p95 des Anlegens über 150 ms → Richtungsfrage an den Betreiber, `SEQUENCE` kostet die Lückenlosigkeit).
- Ein zweiter Anlegeweg: die Beschreibung und die Fehlerliste zweier Endpunkte sind zu pflegen; der Anlegeschritt ist geteilt, nicht der Interactor.
- Bis I0128 ist eine boardlose Aufgabe für ihren Anleger ein „Schreibloch“ (nur über den Superadmin lesbar). Das Risiko ist klein, weil keine Maske den Weg bis dahin anbietet; ein Agent mit Key könnte ihn rufen.
- Es gibt keine Obergrenze boardloser Aufgaben je Benutzer. Gleichstand mit dem Bestand (auch auf einem Board gibt es keine Obergrenze je Bearbeiter, 16 KiB je Aufruf); eine Grenze bräuchte einen Index auf `AngelegtVonBenutzerId` und eine Zählung unter Sperre. Die Angriffsmatrix entscheidet, ob das ein Muss ist.

## Konsequenzen

- **Schema**: keine Migration (`NummernkreisId`/`Nummer` sind `NULL`-fähig, `AufgabeEreignis.BoardId` ist `NULL`-fähig); die nächste freie Nummer (0049 #39, 0050 #76, 0051 #125 sind geplant) wird hier nicht gebraucht.
- **Modell**: neue Komponente [A00164](../Architektur/A00164-aufgabe-ohne-board-anlegen.md); [A00031](../Architektur/A00031-aufgaben.md), [A00025](../Architektur/A00025-nummernkreise.md), [A00032](../Architektur/A00032-platzierung.md), [A00098](../Architektur/A00098-aufgabe-lesen.md) und der Aspekt [X00007](../Architektur/Aspekte/X00007-transaktionen-und-nebenlaeufigkeit.md) zeigen auf diese ADR.
- **Sicherheit: Label `sicherheit` — ja, Angriffsmatrix durch den security-reviewer vor dem Bau.** Gründe: neuer Schreibweg mit Wirkung `offen` (jeder Angemeldete, auch ein nur Eingeladener, ein Key), neuer Grenzfall der Sichtbarkeit (Fremde dürfen weder Existenz noch Nummer erfahren), Fremdtext (Titel, Kürzel) in einem Weg ohne Board-Rechteprüfung. Kandidaten:

  | Nr | Angriff | Erwartung |
  |---|---|---|
  | N1 | Körper mit `board`, `spalte`, `zeitpunkt`, `key` oder unbekanntem Feld | 400 `anfrage.ungueltig`, nichts geschrieben |
  | N2 | Eingeladener (nur sehen) und Key mit Wirkung `offen` | 201 (Entscheidung Frage 1); die feste Liste der `offen`-Wege trägt die Begründung |
  | N3 | Leser Fremder liest die boardlose Aufgabe über Liste, Direktweg `{kreis}/{nummer}`, GUID, Suche, Verlauf, Strom | 404 byte-gleich zu „unbekannt“, nirgends eine Nummer oder ein Titel |
  | N4 | Titel/Kürzel mit Steuerzeichen, Überlänge, Zuständige stillgelegt oder fremd | 400 wie am Bestandsweg, Protokoll nennt nie den Titel |
  | N5 | Körper 16 385 Byte und chunked 1 MiB | 413 vor dem Lesen |
  | N6 | Zwei Auflegen derselben boardlosen Aufgabe auf zwei Boards gleichzeitig | genau eine Nummer, ein Zählerschritt |
  | N7 | Wiederholung ohne Obergrenze (Verstärkung) | Messung, ob eine Obergrenze nötig ist (Sollte, siehe Schwäche) |

- **Durchsetzung** (Makro, X00007): (a) ein Abtasttest über den Quelltext — `SET Letzte` kommt nur in `NummernkreisRepository`, `Nummer =` nur in `AufgabenRepository.NummerEintragen` vor; (b) der Zählertest am einzigen Vergabeort (je Aufgabe ein `UPDATE`) gilt auch für das erste Auflegen; (c) ein Abtasttest über alle Schreibwege von `Platz` (Einfügen): jeder Aufrufer, der einer **bestehenden** Aufgabe einen Platz gibt, ruft `NummeriereWennNochKeine` (heute null Aufrufer außer I0129; der Test ist rot, sobald ein Weg ohne den Schritt einfügt); (d) der Allquantor-Test „Eingeladener“ nimmt den neuen Weg aus der Menge der 403-Wege, weil seine Wirkung `offen` ist — mit Eintrag in der festen Liste.
- **Testbarkeit (erster Test)**: Einheit — Testrepository mit Zähler 0: `AufgabeOhneBoardAnlegen` mit „Login reparieren“ und `["mi"]` → `Angelegt`, feste GUID, `Nummer = null`, kein Platz, ein Ereignis `aufgabe.angelegt` (`BoardId NULL`), keine Meldung am Verteiler, Zähler unverändert 0; Eingabe ungültig → nichts geschrieben. Integrationstest gegen SQL Server siehe Proben. Ersetzt: Uhr, GUID, Verteiler.
- **Betrieb**: kein Start, keine Konfiguration; Fehlerpfad Datenbankfehler → 500 mit Protokollzeile `aufgabe.angelegt benutzerId aufgabeId boardId=keines` (nie Titel); Protokoll der Abweisungen wie am Bestandsweg.
- **Nachbarn (Verträge)**:
  - **I0042 (Nummer ausdrücklich setzen)**: dieselbe Sperrfolge — Aufgabenzeile, dann der Zählerhub `Letzte = max(Letzte, gesetzt)` in **derselben** Transaktion als letzter Schreibvorgang; gesetzt werden darf nur eine Nummer **oberhalb** des Zählerstands oder die schon eigene (sonst 409 `nummer.vergeben`, weil sie vergeben **oder verbraucht** ist); sonst ließe sich eine gelöschte Nummer wiederholen. Auch eine boardlose Aufgabe darf so eine Nummer bekommen; die „nächste = 501“ des Kriteriums ist dann der gewollte Sprung (Lücke durch ausdrückliche Wahl).
  - **I0035/I0037 (`{kreis}/{nummer}`)**: der Direktweg liest über `UX_Aufgabe_Nummer`; eine boardlose Aufgabe mit Nummer (nach Board löschen) ist darüber nur auffindbar, wenn die Sichtbarkeitsregel sie freigibt (I0128).
  - **I0039 (`key`)**: gilt je Board; boardlos gibt es keinen Schlüssel.
  - **I0097 / ADR-0107**: eine boardlose Quelle hat keinen sichtbaren Platz und fällt unter 404 `board.nicht-gefunden` byte-gleich (Entscheidung 3 (c) von ADR-0107); ADR-0107 braucht keine Ergänzung. Die Alternative „Kopie bleibt boardlos“ bräuchte einen dritten Körper-Fall und gehört nur dann in eine Karte, wenn der PO sie will (Frage 2).
  - **I0129 (Auflegen)**: ruft `NummeriereWennNochKeine` als letzten Schritt; schreibt den Zugang (`Spaltenwechsel` mit `VonSpalteId NULL`) mit; nimmt die Sperrfolge aus Festlegung 5.
  - **I0128 (Aufgabenliste)**: nimmt die Sichtbarkeit für Anleger und Zuständige in `Aufgabensichtbarkeit.IstSichtbar` und `SichtbarePlaetze.SiehtDieAufgabe` zugleich (der Äquivalenztest hält beide zusammen) und gibt boardlosen Aufgaben `boards: []`.
  - **#304 (I0256 Beschreibung im Anlegedialog)**: die Beschreibung am Bestandsweg bekommt dort ihre eigene Körpergrenze; der Weg ohne Board bleibt bis zu dieser Karte bei 16 KiB — wer #304 baut, entscheidet ihn mit (Empfehlung: dieselbe Grenze wie dort, damit der Dialog mit beiden Wegen gleich umgeht).
- **Pre-Mortem** (ein Monat nach dem Start):
  1. *Eine neue Platzierung vergisst die Nummer* (ein Weg „Karte auf Board legen“ außer I0129) — Früh-Indikator: der Abtasttest (c) schlägt an oder eine Aufgabe mit Platz und `Nummer IS NULL` taucht im Bericht der Aufgabenliste auf; Gegenmaßnahme: Wächter im Entwurf, Datenprüfung „Aufgabe mit Platz ohne Nummer“ im Start-Check.
  2. *Der Zähler wird zum Engpass* — Früh-Indikator: p95 des Anlegens über 150 ms; Gegenmaßnahme: Richtungsfrage an den Betreiber (A00025), nicht schleichend `SEQUENCE`.
  3. *Boardlose Aufgaben sammeln sich unsichtbar* — Früh-Indikator: Zahl der Aufgaben ohne Platz in der Instanz wächst, der Superadmin sieht sie nur in der Liste; Gegenmaßnahme: I0128 vor der Maske, eine Obergrenze oder eine Aufräum-Sicht, wenn die Angriffsmatrix N7 es verlangt.

## Abnahme-Proben (für den planer und den entwickler)

- **P1** (Fertig-Kriterium, Interactor, Integration gegen SQL Server): 20 gleichzeitige `AufgabeAnlegen` auf „Entwicklung“ ohne Fehlschlag → 20 verschiedene Nummern genau `1..20`, ein Zählerschritt je Aufruf, kein 1205. Positivkontrolle: dieselbe Probe mit jedem zehnten Abbruch nach der Nummer → `1..18` (Bestand).
- **P2** Mischlast: 10 Anlegen auf einem Board, 5 Anlegen ohne Board, 5 Auflegen boardloser Aufgaben (Test setzt den Platz selbst und ruft `NummeriereWennNochKeineAsync` als letzten Schritt) gleichzeitig → die 15 Aufgaben mit Nummer tragen genau `1..15`; die 5 boardlosen ohne Auflegen tragen `NULL`; kein 1205.
- **P3** Anlegen ohne Board → `Nummer`, `NummernkreisId` `NULL`; kein `Platz`; `Letzte` des Kreises unverändert; genau ein Ereignis `aufgabe.angelegt` mit `BoardId NULL`; keine Meldung; als Superadmin gelesen `boards: []` (Lesen sonst nach R00143 K-Superadmin).
- **P4** Erstes Auflegen vergibt die nächste Nummer des Zielboard-Kreises; ein zweites Board, dann „Kreis umstellen“ und „Board löschen“ ändern die Nummer nie (`Nummer` gleich vor und nach); wieder boardlos und erneut aufgelegt → dieselbe Nummer, kein Zählerschritt.
- **P5** Zwei gleichzeitige Auflegen derselben boardlosen Aufgabe auf zwei Boards (deterministisch: Haken zwischen Platz und Nummer im ersten Aufruf, zweiter wartet an der Aufgabenzeile) → eine Nummer, ein Zählerschritt, der zweite sieht sie.
- **P6** Haken nach der Nummer im Auflegen → Ausgangsstand: kein Platz, `Nummer NULL`, `Letzte` unverändert, die nächste Vergabe ohne Lücke.
- **P7** Wege: Körper mit `board`/`spalte`/`zeitpunkt`/`key`/Zusatzfeld → 400; Titel- und Zuständigen-Fehler wie am Bestandsweg; 16 385 Byte und chunked 1 MiB → 413; Wirkung `offen` im Wegeverzeichnis, Eintrag in der festen Liste; ohne Anmeldung 401; Eingeladener `jb` und Key → 201 (Frage 1).
- **P8** Drei Aufgaben `#1..#3`, die dritte per Testhilfe gelöscht → die nächste trägt `#4`; ebenso nach Löschen der mittleren.
- **P9** Fremder (`jb`, kein Superadmin) liest die boardlose Aufgabe über GUID, Liste, `{kreis}/{nummer}` (nach Auflegen und Entfernen) → 404 byte-gleich zu „unbekannt“; der Superadmin sieht sie (Bestand).
- **P10** Abtasttests (a) und (c) aus „Durchsetzung“: je ein Mutant (zweiter `SET Letzte`-Ort; ein Weg, der `Platz` einfügt, ohne den Schritt) wird rot.

## Fragen

1. **Eingeladene und Keys** (product-owner): Darf jeder Angemeldete, auch ein nur Eingeladener, eine Aufgabe ohne Board anlegen? Empfehlung: **ja** (Auftrag Z. 155: eine boardlose Aufgabe gehört ihrem Anleger; ADR-0088 sperrt Board-Wirkungen, diese hat keine).
2. **Boardlose Aufgabe duplizieren** (product-owner): Soll I0097 sie kopieren können (Kopie bleibt boardlos, ohne Nummer)? Empfehlung: **nein**; erst auflegen, dann kopieren. Bei „ja“ eine eigene Karte, nicht diese.
3. **Nummer unterhalb des Zählerstands ausdrücklich setzen** (I0042, product-owner): Empfehlung: **409**, nur oberhalb des Zählerstands (Festlegung unter „Nachbarn“); sonst widerspräche I0042 dem Kriterium „gelöschte Nummer nie wieder“.

## Folgeaufgaben (Vorschläge für Anforderungen)

1. **I0098 bauen**: Weg, Interactor, Schritte `LegeOhnePlatzAnAsync` und `NummeriereWennNochKeineAsync`, Proben P1–P10, Abtasttests; Labels `sicherheit` (Angriffsmatrix vor dem Bau), kein `oberflaeche`.
2. **Neue Interaction in D0014** „Neue Aufgabe in der Aufgabenliste, mit und ohne Board“ (Braucht I0098, I0128, I0094; Artboard D0014 zuerst; Label `oberflaeche`).
3. **I0129 und I0042** erben die Verträge dieser ADR (Hinweis in ihre WBS-Zeilen).
4. Datenprüfung „Aufgabe mit Platz und `Nummer IS NULL`“ im Start-Check (Pre-Mortem 1), klein, an I0098 oder an die Prüfung der Instanz.
