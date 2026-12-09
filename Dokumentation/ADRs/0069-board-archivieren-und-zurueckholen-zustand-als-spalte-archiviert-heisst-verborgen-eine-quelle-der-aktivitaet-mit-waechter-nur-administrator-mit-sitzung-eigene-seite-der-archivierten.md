# ADR-0069: Board archivieren und zurückholen — Zustand als Spalte am Board, „archiviert“ heißt für alle Wege verborgen (404), eine Quelle der Aktivität mit Wächter, nur Administrator mit Sitzung, `PUT` und `DELETE` an `…/archivierung`, Liste der Archivierten auf eigener Seite

**Status**: Akzeptiert — Fragen an den PO unten mit Empfehlung (ohne Antwort gilt die Empfehlung)
**Datum**: 2026-12-09
**Entscheider**: Claude (autonom, architekt, Karte #85 I0085, Lauf 85-architekt-1)
**Kontext-Anforderung**: — (WBS I0085 Board archivieren und zurückholen, D0008; Vision Leitplanken 3, 6, 12; Kartenkommentar „Anzeige und Rückweg in der Oberfläche mit festlegen“)
**Erprobt durch**: — (Bestand per Lesen belegt; jede Festlegung ist am Bau je Test prüfbar; die eine Annahme mit Sperrenwirkung — Entscheidung 5 — hat eine Probe im Bau)
**Ergänzt**: ADR-0021 (Quelle der Sichtbarkeit; Durchsetzungszeile „archiviertes Board fehlt in Liste und Suche“), ADR-0046 (Strom endet sofort), ADR-0064 (Einordnung eines Schreibwegs nach der Regel für Keys), ADR-0065 und ADR-0066 (Sperre der Boardzeile, Ereignis, Weckruf), ADR-0043 (Muster „Filter plus Wächtertest mit Ausnahmeliste“)

## Kontext

**Bestand (Code auf `main` 9da94379 und `karte/84`, gelesen 2026-12-09; höchste Nummern über alle `karte/*`: ADR-0068, A00115, Migration 0034)**:

- `dbo.Board` trägt schon `GeloeschtAm DATETIMEOFFSET NULL` (`Migrationen/0003_boards.sql`), **gesetzt wird sie nirgends** (I0086 baut das Löschen); gelesen wird sie an 17 Fundstellen mit `GeloeschtAm IS NULL`: `Sichtbarkeitsfilter` (Quelle Superadmin, Quelle mit Boardrecht), `RechteRepository` (`LiesSichtbaresBoard`, `SperreBoardzeile`, `LiesBoardsOhneAdministrator`), `BoardRepository` (`SperreTitel`, `SperreVorlage`), `PlatzRepository` (fünf Texte, darunter `SperreBoard`, `LiesErsteSpalte`, `LiesGewaehlteSpalte`, `LiesSichtbarePlaetzeDerAufgabe`), `BoardnutzungRepository` (zuletzt benutzt), `NummernkreiszuordnungRepository` (drei Texte), `VerwaisteBoardsRepository`. Ein Wächter wie für Benutzer (`GeloeschtFilterSqlTests`, ADR-0043) besteht für `dbo.Board` **nicht**.
- **Eine** Antwort auf „sieht der Benutzer die Aufgabe“: `PlatzRepository.LiesSichtbareDerAufgabeAsync` (nur Plätze auf nicht gelöschten, sichtbaren Boards); Lesen, Ändern, Kommentieren, Teilaufgaben, Zuständige, Signale und Fortschritt gehen alle durch `SichtbarePlaetze` (`Aufgaben/Bearbeitungsrecht.cs`, `AufgabeLesen`). Boardlesen, Strom, Rechte und Key-Wege gehen durch `RechteRepository.FindeSichtbaresAsync`.
- Boardzeile gesperrt (`UPDLOCK, ROWLOCK`) wird bei: Kartenbewegen (`PlatzRepository.SperreBoard`), Rechte (`SperreBoardzeile`, `SperreBoardsMitRecht`), Nummernkreis zuordnen, Umbenennen (`SperreTitel`), Duplizieren (`SperreVorlage`). **Aufgabe anlegen sperrt die Boardzeile nicht**: `LiesErsteSpalte`/`LiesGewaehlteSpalte` lesen sie ohne Sperre, nur `dbo.Spalte` mit `HOLDLOCK` (`PlatzRepository.cs`, Zeilen 80–100).
- Der Strom prüft die Sichtbarkeit beim Verbinden und bei jedem Herzschlag (`FindeSichtbaresAsync`); `recht.*`-Weckrufe lösen die Prüfung sofort aus und enden mit dem Schlussrahmen `zugriff.beendet` (ADR-0046, A00081).
- `dbo.Board.Slug` ist `UNIQUE` und nie wieder frei (ADR-0013); der eigene Kreis trägt die Kennung des Slugs (Migration 0032). Boardverweise laufen per `BoardId` (ADR-0049).
- Die Planung kennt „archiviert“ für drei Dinge: Aufgabe (I0111, I0058, I0064, I0130), Board (I0085) und das „vollständige Archiv“ der Vision (Leitplanke 4 = die Historie). Domänenwissen D00001 nennt „Archiv- und Löschzustand“ als später. Für D0008 liegt **kein** Artboard zur Archivierung vor (`D0008.dc.html` kennt „Allgemein“ und „Board duplizieren“; `D0007` den Umschalter); `#/boards/…` ist laut A00030 keine Route.
- ADR-0066 (Tabellenklassen): „archiviert-Zustand (I0085): nicht kopiert“; die Kopie ist aktiv.

**Kräfte**: Kriterium: archiviert fehlt es im Umschalter und steht unter den archivierten Boards; zurückgeholt steht es wieder da, **mit allen 3 Karten**. Ein Zustand, den 17 Abfragen je einzeln kennen müssen, wird früher oder später an einer vergessen (Leitplanke 12: Rechte und Sichtbarkeit an einer Stelle). Archivieren ist der billige, umkehrbare Schritt vor dem Löschen (I0086): nichts darf dabei verloren gehen, auch Rechte und Nutzung nicht. Agenten arbeiten an Karten; ein archiviertes Board soll sie nicht verwirren.

## Optionen

### Entscheidung 1 — Wirkung auf Lesen und Schreiben

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Verborgen**: ein archiviertes Board ist für jeden Weg wie ein unbekanntes (404 `board.nicht-gefunden`), außer für die Archivliste und das Zurückholen. Gewählt | ein Prädikat (die Quelle der Aktivität) schließt Lesen **und** Schreiben, Strom, Key, Suche, Aufgabenfenster in einem Zug; künftige Leser (Portfolio, Berichte, Aufgabenliste I0128) erben es über den Sichtbarkeitsfilter | wer das Board öffnen will, um nachzulesen, muss es erst zurückholen |
| B | Nur lesbar: sichtbar mit Schreibsperre, im Umschalter in einem eigenen Abschnitt | Nachlesen ohne Zurückholen; ehrlicher für „Archiv“ als Wort | jeder Schreibweg (heute rund 20, mit jeder Karte mehr) braucht eine Prüfung; der Umschalter zeigt „archiviert“ doch (Kriterium: „fehlt im Umschalter“); Suche, Zuletzt-benutzt, Strom, Rechte brauchen je eine Zweitregel |
| C | `GeloeschtAm` wiederverwenden (ein Merker mit „Grund“) | keine Migration | vermengt zwei Absichten: Löschen (I0086, „Board ist weg“) und Zurückholen schließen sich im Wortlaut aus; das Umkehren verlöre die Unterscheidung; Löschen müsste die Archivmarke „überschreiben“ |
| D | Eigene Tabelle `BoardArchiv (BoardId, Am, Von)` statt Spalte | `dbo.Board` bleibt unverändert | jeder Filter wird ein `NOT EXISTS` (17 Stellen, teurer); die Historie liegt schon in `BoardEreignis` |

**Festlegung**: A. Aufgaben, die nur auf archivierten Boards liegen, sind wie Aufgaben ohne sichtbaren Platz (404 für den Leser) — sie sind **nicht** „Aufgaben ohne Board“ im Sinne von I0128; liegen sie auch auf einem aktiven Board, bleiben sie dort sichtbar und das archivierte erscheint nicht unter „weitere Boards“. Keine Aufgabe wird verändert, kein Timer gestoppt, keine Reservierung entfernt (anders als beim Archivieren einer **Aufgabe**, I0111).

### Entscheidung 2 — Zustand: Spalten statt Zustandsfeld

**Festlegung**: Migration `0035_board_archiviert.sql`: `dbo.Board` bekommt `ArchiviertAm DATETIMEOFFSET NULL` und `ArchiviertVonBenutzerId INT NULL` (Fremdschlüssel auf `dbo.Benutzer`, Verweis per Primärschlüssel, ADR-0049) mit `CK_Board_Archiviert_beides_oder_nichts` (beide NULL oder beide gesetzt). **Kein** Index (Mengengerüst: 10 000 Boards gesamt; die Archivliste liest je Seite höchstens 20 Boards über `BoardRecht` bzw. den Scan des Superadmin wie die Suche, 58 ms bei 10 000 Boards laut A00053; ein gefilterter Index ist eine spätere Messfrage). Gelöscht (I0086) und archiviert sind **unabhängig**: „gelöscht“ gewinnt in jedem Prädikat; I0086 entscheidet, was ein Löschen mit der Archivmarke tut. Verworfen: ein `Zustand`-Feld, das `GeloeschtAm` ablöst (zerlegt I0086 und 17 Fundstellen in einer Karte, ohne Umkehrbarkeit zu gewinnen).

### Entscheidung 3 — Eine Quelle der Aktivität, mit Wächter

**Festlegung**: Ein Helfer `Boardzustand` (`Boards/Boardzustand.cs`, neben `Sichtbarkeitsfilter`) trägt die Texte `Aktiv(alias)` = `{alias}.GeloeschtAm IS NULL AND {alias}.ArchiviertAm IS NULL` und `Archiviert(alias)` = `{alias}.GeloeschtAm IS NULL AND {alias}.ArchiviertAm IS NOT NULL`; **die 17 Fundstellen ersetzen** ihr `GeloeschtAm IS NULL` durch `Aktiv` (mit Alias, weil `dbo.Benutzer` dieselbe Spaltenbezeichnung trägt). Ein Architekturtest `BoardzustandFilterSqlTests` (Muster `GeloeschtFilterSqlTests`, ADR-0043): jede SQL-Anweisung über `dbo.Board` enthält `Aktiv`/`Archiviert` oder steht mit Grund in einer Ausnahmeliste; Mutanten wie beim Vorbild (Kommentar, `CASE`, fremder Alias, `OR` auf oberster Ebene). **Ausnahmen mit Grund** (Soll, der Bau prüft sie je Text):

- `BoardAnlegen`-`INSERT` — legt an.
- `VerwaisteBoardsRepository` und `RechteRepository.LiesBoardsOhneAdministrator` — ein archiviertes Board, das seinen letzten Administrator verliert, bleibt für den Superadmin als verwaist sichtbar (R00095); sonst käme es nie zurück, wenn niemand es kennt.
- `RechteRepository.SperreBoardsMitRecht` — sperrt alle Boards des Benutzers ohne Filter (Reihenfolge); beim Löschen eines Benutzers werden die Rechte auch an archivierten Boards entzogen.
- `NummernkreiszuordnungRepository` (drei Texte) — Instanzverwaltung des Superadmin zeigt und stellt auch archivierte Boards um, ein Kreis wird nie scheinbar leer; die Zuordnung wirkt nur auf neue Aufgaben.
- die Archivierungstexte selbst (Sperre nach Slug ohne Aktivfilter, Liste der Archivierten).

Die Sichtbarkeit selbst bleibt **eine** Stelle: `Sichtbarkeitsfilter.QuelleFuerSuperadmin`, `QuelleMitBoardrecht` und `BoardBIstSichtbar` schließen über `Aktiv` aus; ihr Äquivalenztest (A00053) bleibt gültig. Neu daneben: `Sichtbarkeitsfilter.QuelleArchivierteVerwaltbar` (Superadmin: alle archivierten; sonst archivierte Boards mit Stufe `Administrator`) und `ArchiviertBIstVerwaltbar` für die Einzelabfrage.

Verworfen: berechnete Spalte `Aktiv` (die SQL-Texte blieben ohne Wächter, ein Wegfall merkt niemand), Sicht `dbo.AktivesBoard` (verlagert dieselben 17 Texte, mehr Umbau als Nutzen, R4 „genau ein Schreiber“ unberührt).

### Entscheidung 4 — Recht, Zugang, Wege

**Festlegung**: Archivieren und Zurückholen darf der **Administrator des Boards und der Superadmin**, nur mit **Sitzung** (kein `.AuchMitKey()`; Einordnung nach ADR-0064: Pflege des Boards durch Menschen, Bedingung 2 verfehlt, wie Umbenennen und Duplizieren; mit Key 403 `anmeldung.sitzung-erforderlich`). Wege (ohne Körper; ein mitgesendeter Körper wird **nicht gelesen** — weder 413 noch 415 noch 400 auf ihm):

| Weg | Wirkung | Antworten |
|---|---|---|
| `PUT /api/boards/{slug}/archivierung` | archivieren | `200 {slug, titel, archiviertAm}`; schon archiviert → `200` unverändert (kein Ereignis, `archiviertAm` bleibt) |
| `DELETE /api/boards/{slug}/archivierung` | zurückholen | `200 {slug, titel}`; nicht archiviert → `200` unverändert |
| `GET /api/archivierte-boards?seite&proSeite` | Liste der Archivierten, die der Aufrufer zurückholen darf | `200 {boards: [{slug, titel, archiviertAm, archiviertVon: {kuerzel, name}, karten}], weiter}`; nur Sitzung; wer nichts verwaltet, bekommt eine leere Liste (kein 403) |

Reihenfolge: 401 → 403 `anmeldung.sitzung-erforderlich` → 404 `board.nicht-gefunden` → 403 `recht.fehlt` → Wirkung. 404 gilt für unbekannt, **nicht sichtbar** und für ein archiviertes Board, dessen Aufrufer nicht Administrator ist (Bearbeiter und Eingeladene sehen archivierte Boards nicht, auch nicht ihre Existenz — byte-gleiche Antwort); 403 `recht.fehlt` für ein aktives Board mit sichtbarer Stufe unter Administrator. Der Pfad `archivierte-boards` (statt `boards/archiviert`) vermeidet die Kollision mit einem Board namens `archiviert` (gültiger Slug). `karten` ist die Zahl der Plätze des Boards (eine Zählung je Seitenzeile über den Schlüssel `(BoardId, …)` von `dbo.Platz`, höchstens `proSeite`); Seitengröße 20, höchstens 100; kein Suchtext in I0085.

Direkte Adresse `#/board/<slug>` eines archivierten Boards: Boardsicht „Board nicht gefunden“ (404, wie unbekannt); `GET /api/boards/{slug}` und alle Wege darunter (Aufgaben, Rechte, Info, Kopien, Strom, Nummernkreis) 404, mit Key ebenso. `POST /api/aufgaben` mit `board: <archiviert>` — dieselbe Abweisung wie bei einem unbekannten Board. Duplizieren eines archivierten Boards: 404 (Frage 3). Zurückholen **ändert keine Rechte**: die Zeilen in `BoardRecht` bleiben samt Stufe und `StufeSeit`; ebenso `BoardNutzung` (das Board steht wieder unter „zuletzt benutzt“).

### Entscheidung 5 — Gleichzeitigkeit

**Festlegung**: Archivieren und Zurückholen laufen in **einer Transaktion unter `UPDLOCK, ROWLOCK` auf der Boardzeile** (Sperre nach Slug im Muster `SperreVorlage`, ohne Aktivfilter); Sichtbarkeit und Stufe werden **in** der Sperre gelesen (404/403 wie beim Aufruf danach); Zustand prüfen (gleich → unverändert, nichts geschrieben), `UPDATE`, Ereignis, Commit, Weckruf. Wirkung auf die übrigen Schreiber:

- **Strikt serialisiert** (sperren die Boardzeile): Kartenbewegen, Rechte, Nummernkreis zuordnen, Umbenennen, Duplizieren — ein laufender wartet den Archivierenden ab oder umgekehrt; ein später beginnender findet das Board nicht aktiv (Filter in seiner Sperrabfrage) und weist wie bei einem unbekannten Board ab. Eine Zeile, Reihenfolge Benutzer → Board: kein neuer Deadlock-Pfad zu erwarten.
- **Aufgabe anlegen** (sperrt die Boardzeile heute nicht) bekommt eine **gemeinsame Sperre**: `LiesErsteSpalte` und `LiesGewaehlteSpalte` lesen `dbo.Board` mit `WITH (HOLDLOCK)`. Ein Archivieren wartet dann mit seinem `UPDATE` (braucht X) auf ein offenes Anlegen, und ein Anlegen, das nach dem Commit des Archivierens liest, findet das Board nicht aktiv. Ohne den Zusatz könnte eine Aufgabe ihren Platz auf einem Board bekommen, das in derselben Millisekunde archiviert wurde. **Probe im Bau** (Haken in der Transaktion, beide Reihenfolgen, wie `BoardkopiesperreTests`); trägt die Annahme nicht, ist die Zeile als Ausnahme mit Grund festzuhalten und zu melden.
- **Nicht serialisiert** (lesen `SichtbarePlaetze` ohne Boardsperre): Ändern, Kommentieren, Teilaufgaben, Zuständige, Signale, Fortschritt. Ein Schreiben, dessen Sichtprüfung vor dem Commit des Archivierens bestand, gilt als davor geschehen; es ändert nur eine Aufgabe, die das Board beim Zurückholen wieder zeigt. **Bewusst in Kauf genommene Schwäche** (Fenster: eine Transaktion, Millisekunden, kein Leck: der Schreiber hatte das Recht, als er begann).

Archivieren und Zurückholen gleichzeitig: serialisiert über dieselbe Sperre, letzter Schreiber gewinnt, jede Zustandsänderung ist eine Ereigniszeile (die Kette zeigt beide).

### Entscheidung 6 — Ereignis, Strom, Live

**Festlegung**: `BoardEreignis` bekommt die Arten `board.archiviert` und `board.zurueckgeholt`, ohne Alt- und Neuwert (der Zustand steht in der Spalte, Wer und Wann im Ereignis: `BenutzerId`, `PersonId`, Zeit der Uhr). `EreignisRepository.BoardArchiviertAnhaengenAsync` / `BoardZurueckgeholtAnhaengenAsync`. Nach dem Commit meldet der Verteiler `board.archiviert` in den Strom **des Boards**: der Weckruf löst wie `recht.*` die **sofortige** Sichtbarkeitsprüfung aus; ist das Board nicht mehr sichtbar, schreibt der Strom `zugriff.beendet` und endet mit Grund `recht` — in unter 1 s für **jeden** offenen Strom, auch den eines Administrators (A00081 wird um die Art ergänzt). Der Schlussrahmen trägt keinen Grund; die Sicht zeigt nach dem Neuladen 404 „Board nicht gefunden“ (Frage 5). `board.zurueckgeholt` wird in die Historie geschrieben, aber **nicht gemeldet** (kein Strom kann zu einem archivierten Board offen sein; jede Liste lädt beim Öffnen frisch). `Strommeldung.ZusatzfelderJeArt` kennt `board.archiviert` mit genau `id`, `art`, `board`, `zeit` (Felderliste verglichen, nie ein Titel).

### Entscheidung 7 — Oberfläche: wo stehen die Archivierten, wie holt man sie zurück

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Eigene Seite `#/archiv`** mit der Liste (Titel, Adresse, archiviert am und von, Karten, „Zurückholen“ je Zeile); Einstieg als letzte Zeile im Umschalter, Archivieren auf „Einrichten · Allgemein“. Gewählt | Platz für Zeilen mit Wer, Wann, Karten und Schaltfläche je Zeile; seitenweise Laden ohne den Combobox-Vertrag des Umschalters zu brechen; auch ohne geöffnetes Board erreichbar | eine neue Adresse (`#/archiv`; die Routenregel von A00030 wird ergänzt) und ein neues Artboard |
| B | Zweiter Abschnitt im Umschalter-Popover („Archivierte“) | ein Ort für alles | der Popover ist eine Combobox mit 10 oder 20 Einträgen und Tastaturvertrag (A00054); Schaltflächen und Metadaten je Zeile sprengen ihn, besonders bei 360 px |
| C | Reiter im Bereich „Einrichten“ | passt zur Navigation | „Einrichten“ gehört einem **Board**; ein archiviertes hat keine Seite; Administratoren ohne Superadmin kämen nie dorthin |

**Festlegung A**: Archivieren aus „Einrichten · Allgemein“ (Zeile „Board archivieren …“, danach eine Rückfrage, deren Wortlaut das Artboard festlegt und die sagt, was geschieht: verschwindet für alle aus Liste, Suche und Strom, nichts wird gelöscht, zurückholbar unter „Archivierte Boards“). Nach 200 geht die Oberfläche auf `#/` (zuletzt benutztes sichtbares Board oder „kein Board“) mit einem Hinweis „Board „<Titel>“ archiviert.“ und **„Rückgängig“** (= `DELETE …/archivierung`, derselbe Weg wie „Zurückholen“). Der Eintrag „Archivierte Boards“ im Umschalter erscheint nur, wenn der Aufrufer mindestens ein Archiviertes verwalten darf: die Antwort von `GET /api/boards?sortierung=zuletzt` trägt dazu ein Feld `archivierte` (Zahl, 0 bei keinem, nie Namen). Zurückholen auf der Seite: Zeile bleibt „wird zurückgeholt“ bis zur Antwort, danach verschwindet sie und ein Hinweis nennt „Board „<Titel>“ ist wieder da.“ mit Verweis auf `#/board/<slug>`; 404 (inzwischen von anderer Hand zurückgeholt oder Recht entzogen) → Zeile verschwindet mit dem Hinweis „nicht mehr im Archiv“. Titel nur über `textContent`. Der Artboard-Bedarf steht im Bericht (gestalter, Freigabe product-owner).

## Entscheidung

1. **Verborgen statt nur lesbar**: archiviert = 404 für alle Wege außer Archivliste und Zurückholen; Aufgaben, Rechte und Nutzung unberührt (Entscheidung 1).
2. **Zwei Spalten** `ArchiviertAm`/`ArchiviertVonBenutzerId` am Board (Migration 0035), unabhängig von `GeloeschtAm`, kein Index (Entscheidung 2).
3. **Eine Quelle der Aktivität** `Boardzustand` für 17 Fundstellen mit Wächtertest und Ausnahmeliste mit Grund (Entscheidung 3).
4. **Nur Administrator oder Superadmin, nur Sitzung**; `PUT`/`DELETE /api/boards/{slug}/archivierung` ohne gelesenen Körper, `GET /api/archivierte-boards`; 404 für Nicht-Administratoren an archivierten Boards (Entscheidung 4).
5. **Sperre auf der Boardzeile** und gemeinsame Sperre im Anlegen von Aufgaben; die nicht serialisierten Aufgabenschreiber sind die benannte Schwäche (Entscheidung 5).
6. **Ereignisse** `board.archiviert` (mit Weckruf, beendet Ströme sofort) und `board.zurueckgeholt` (nur Historie) (Entscheidung 6).
7. **Seite `#/archiv`**, Einstieg im Umschalter und „Rückgängig“ im Hinweis, Archivieren aus „Allgemein“ (Entscheidung 7).
8. **Schnitt**: Unterordner `Boards/Archivierung/` (`BoardArchivieren`, `BoardZurueckholen`, `ArchivierteBoardsLesen`; Ausgänge `Archiviert | Unveraendert | BoardUnbekannt | KeinRecht` bzw. `Zurueckgeholt | …`), `BoardRepository.ArchivierungSetzenAsync`/`ArchivierungAufhebenAsync` (einzige Schreibstellen der Spalten, R4), Web-Endpunkt `Boards/Archivierungsendpunkt.cs` (Sitzung, Muster `Boardtitelendpunkt`), Oberfläche `archiv.js`/`.css` (neues Modul, Router A00030).

## Konsequenzen

- **Migration `0035_board_archiviert.sql`** (nächste freie über `main` und alle `karte/*`; `main` hat 0034); der Bau prüft die Nummer zum Bauzeitpunkt erneut.
- **Durchsetzung**: (a) `BoardzustandFilterSqlTests` (Entscheidung 3, Positivkontrolle mindestens 17 Fundstellen); (b) Integrationstest „archiviertes Board fehlt in Liste, Suche, Zuletzt-benutzt, Boardsicht, Aufgabenfenster, Strom und Key-Wegen, steht in der Archivliste; zurückgeholt stehen alle 3 Aufgaben und `BoardRecht` unverändert da“ (ADR-0021 verlangt ihn schon); (c) R4: die beiden Spalten schreibt nur `BoardRepository`; (d) Zugangsgrenze `sitzung` für die drei Wege in der Abtastung (ADR-0064); (e) Strom: der Rahmen von `board.archiviert` ohne Inhalt (Felderliste); (f) Schemawächter von ADR-0066: die Spalten bleiben „nicht kopiert“ (die Kopie ist aktiv); (g) Sperrenprobe zu Entscheidung 5.
- **Zukunft erbt**: I0086 (Löschen): `Boardzustand` kennt „gelöscht“ schon; ein archiviertes Board lässt sich löschen (der Administrator sieht es in der Archivliste); I0128 (Aufgabenliste), Portfolio und Berichte nutzen `Sichtbarkeitsfilter` und lassen archivierte Boards ohne eigene Regel weg; Reservierungen (I0074) und Timer bleiben unberührt.
- **Begriff**: „archiviert“ meint beim Board etwas anderes als bei der Aufgabe (I0111) und als das „vollständige Archiv“ der Vision (Historie). Der fachspezialist bekommt die Eintragsfrage (Bericht); die Oberfläche sagt „archiviert“ für Boards und „Archivierte Boards“ für die Seite.
- Schwächen, bewusst in Kauf genommen: nicht serialisierte Aufgabenschreiber (Entscheidung 5); kein Nachlesen archivierter Boards ohne Zurückholen (Frage 2); ein archiviertes Board hält Slug und Aufgabennummern weiter belegt (`entwicklung#12` bleibt Adresse); der Strom nennt den Grund seines Endes nicht; keine Zwischenstufe zwischen „sichtbar“ und „verborgen“.
- Folgearbeit: Artboards (siehe Bericht); Eintrag im Umschalter (D0007), Zeile in „Allgemein“ und Seite „Archivierte Boards“ (D0008); die API-Beschreibung nennt die drei Wege.

## Pre-Mortem

1. **Ein Leser vergisst den Aktivfilter** (die 18. Abfrage in einer späteren Karte) — ohne Wächter ein stilles Datenleck; der Wächter nennt den Text und verlangt Filter oder Grund (Konsequenz a).
2. **Der Superadmin sieht ein verwaistes archiviertes Board nie** — die Ausnahme in `VerwaisteBoardsRepository` hält es in der Liste der Personen; über `#/archiv` sieht er alle archivierten.
3. **Das Archivieren hängt hinter einem langen Anlegen** — die gemeinsame Sperre hält nur bis zum Commit des Anlegens (Millisekunden), das Archivieren wartet höchstens so lange wie das Kartenbewegen.
4. **Jemand archiviert „Entwicklung“ im Streit, alle Agenten bekommen 404** — Zurückholen ist ein Weg, die Historie zeigt Wer und Wann (`board.archiviert`); Agenten sehen kein „archiviert“ (Information nur für Administratoren, kein Leck).
5. **Ein Browser-Tab mit offenem Board zeigt weiter Karten** — der Strom endet in unter 1 s; Aktionen im Tab antworten 404 mit der Meldung „Board nicht mehr sichtbar“ (Fehlerpfade der Dialoge, ADR-0066).
6. **„Archiv“ wird mit der Historie verwechselt** — Begriffsfrage an den fachspezialisten, durchgehende Wörter in der Oberfläche.
7. **Das Zurückholen bringt einen Zustand zurück, den niemand erwartet** — es ändert keine Aufgabe, kein Recht, keinen Platz; nach dem Zurückholen wirken alle Wege wie vorher.

## Fragen an den PO — mit Empfehlung (ohne Antwort gilt die Empfehlung)

1. Wer darf archivierte Boards sehen und zurückholen? Empfehlung: nur Administratoren des Boards und der Superadmin; Bearbeiter und Eingeladene sehen archivierte Boards nicht (404, Existenz verborgen).
2. Soll ein Administrator ein archiviertes Board **lesen** können, ohne es zurückzuholen (Sicht „archiviert“, nur lesbar)? Empfehlung nein in I0085; als eigene Interaction später, wenn gewünscht.
3. Darf ein archiviertes Board **Vorlage** zum Duplizieren sein? Empfehlung nein (verborgen, 404); wer es braucht, holt es zurück, dupliziert und archiviert wieder. Wird „Vorlage“ ein dauerhaftes Muster, ist ein eigenes Vorlagen-Kennzeichen die richtige Antwort (ADR-0066, „Folge der PO-Entscheidung“).
4. Dürfen Agenten (Key) archivieren oder zurückholen? Empfehlung nein (Pflege des Boards durch Menschen, ADR-0064).
5. Soll der Strom beim Archivieren den Grund nennen („Board archiviert“) statt nur zu enden? Empfehlung nein in I0085 (der Rahmen bleibt ohne Inhalt); ein Grund wäre ein neues Feld des Schlussrahmens.
6. Wortlaut „archiviert“ für Boards, obwohl die Planung dasselbe Wort für Aufgaben verwendet? Empfehlung ja, mit „Archivierte Boards“ als Seitenname; Glossareintrag durch den fachspezialisten.

## Quellen / Bezuege

- `Source/KanbanE.BL/Migrationen/0003_boards.sql`, `0032_nummernkreis_praefix_fest.sql`
- `Source/KanbanE.BL/Boards/BoardRepository.cs`, `Rechte/Sichtbarkeitsfilter.cs`, `Rechte/RechteRepository.cs`, `Platzierung/PlatzRepository.cs`, `Nutzung/BoardnutzungRepository.cs`, `Suche/BoardsuchRepository.cs`, `Nummernkreiszuordnung/NummernkreiszuordnungRepository.cs`; `Benutzerverwaltung/VerwaisteBoardsRepository.cs`; `Aufgaben/AufgabeAnlegen.cs` (Zeile 86), `Aufgaben/Bearbeitungsrecht.cs`
- `Source/KanbanE.BL.Tests/Architektur/GeloeschtFilterSqlTests.cs` (Muster des Wächters)
- [ADR-0013](0013-boards-schluessel-nummernkreis-rechte-und-anlegen.md), [ADR-0021](0021-board-wechseln-suche-ueber-sichtbare-boards-quelle-der-sichtbarkeit-und-combobox.md) (Durchsetzungszeile I0085), ADR-0043, ADR-0046, ADR-0049, ADR-0064, [ADR-0065](0065-board-umbenennen-nur-der-titel-der-slug-bleibt-adresse-und-kennung-des-eigenen-kreises-titel-nicht-eindeutig-sperre-und-letzter-schreiber-gewinnt-ereignis-und-weckruf-ohne-titel-nur-administrator-mit-sitzung-put-an-titel.md), [ADR-0066](0066-board-duplizieren-struktur-ohne-aufgaben-und-rechte-eigener-kreis-eine-transaktion-unter-sperre-topic-boardkopie-schemawaechter-sehen-genuegt-nur-sitzung.md)
- Modell: [A00116](../Architektur/A00116-board-archivieren.md), [A00117](../Architektur/A00117-archiv-seite-der-oberflaeche.md), [A00024](../Architektur/A00024-boards.md), [A00015](../Architektur/A00015-rechte.md), [A00081](../Architektur/A00081-ereignisstrom-endpunkt.md)
