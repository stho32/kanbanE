# ADR-0123: Aufgabenliste der Oberfläche — ein Weg mit Reitern als Filter, eigene Aufgaben ohne Board über einen zweiten Zweig der Seitenabfrage, Zahl nur auf Wunsch und rechtsgetrieben, Reihenfolge der Anlage bleibt

**Status**: Akzeptiert — gemessen an einer Wegwerf-Datenbank (siehe „Erprobt“); gebaut ist nichts. Drei Fragen an den product-owner (Reihenfolge und Spalte „Geändert“, Zuständige und Aufgaben ohne Board, Zeitpunkt des Archiv-Reiters); bis zur Antwort gilt die Empfehlung.
**Datum**: 2026-12-16
**Entscheider**: Claude (autonom, architekt, Karte #128, Lauf 128-architekt-1)
**Kontext-Anforderung**: — (WBS I0128 „Aufgabenliste seitenweise“, D0014; kein Requirement)
**Erprobt durch**: SQL-Probe auf der lokalen SQL-Server-Instanz, Wegwerf-Datenbank `arch128_probe` (entfernt): 100 000 Aufgaben, 1 000 Boards, 107 100 Plätze, 1 000 Aufgaben ohne Platz (je 20 je Anleger), 30 % archiviert, fünf Benutzer (40 Boards; ein spätes Board; Board 7 mit 10 000 Karten; 3 Boards; Superadmin); 33 bis 50 Messungen je Form, je warm; Skripte und Zusammenfassungen in der Ablage des Directors (`gemeinsam/scratchpad/arch-128/`). Der Bau wiederholt die Reihe am echten Programm.
**Ergänzt**: ADR-0097 (Weg, Cursor, Filter, Sichtbarkeitsregel — Entscheidungen 1 bis 4 bleiben, Nr. 6 und 7 wachsen), ADR-0091 (Durchgriff des Superadmin), ADR-0089 (Wirkung, nicht sichtbar heißt 404), ADR-0093 (Hauptnavigation, Ziel `g a`), ADR-0090 (Grenzen der Endpunkte-Beschreibung)

## Kontext

Fertig-Kriterium I0128: „Gegeben `mi` sieht 3 Boards und hat eine eigene Aufgabe ohne Board, wenn sie die Aufgabenliste öffnet, dann stehen seitenweise alle Aufgaben, die sie sehen darf, ihre Aufgabe ohne Board und auf Wunsch das Archiv, jede mit Board-Namen vor der Nummer (`entwicklung#12`), filterbar; ein Klick auf eine Zeile öffnet ihre Aufgabe als Fenster, die Aufgabe ohne Board unter `#/aufgaben/aufgabe/<guid>` über der Liste, und wer sie nicht sehen darf, liest „Aufgabe nicht gefunden“.“ Zusätze: Kürzel `g a`, Eintrag im Menü „Mehr“ nur für Personen mit Recht, Kürzel der Liste in der Kürzelhilfe.

Bestand (gelesen, `karte/128` = `main` 6aaefc04):

- **Der Lesehandel ist gebaut**: `GET /api/aufgaben` (`Aufgabenlisteendpunkt`, Interactor `AufgabenSeiteLesen`, `AufgabenlisteRepository`) mit Cursor über `Eingang`, `limit` 1–200, sechs Filtern (`board`, `spalte`, `klasse`, `signal`, `zustaendige`, `label`) und `weiter`; `GET /api/aufgaben/{kreis}/{nummer}` besteht (`Aufgabennummerendpunkt`). Es gibt **keinen** Filter `schluessel`, `reserviert`, `archiv` (Positivliste in `Aufgabenabfrageform`: acht Namen) und **keine Gesamtzahl** (ADR-0097 Nr. 1).
- **Aufgaben ohne Board gibt es heute nur über die Testumgebung**: `POST /api/aufgaben` ohne `board` ist 400 `board.fehlt` (`AufgabeAnlegen`, `Aufgabenendpunkt`); I0098 (Anlegen ohne Board) und I0129 (von Board nehmen) sind `rot`. „Sehen“ gilt für sie heute **nur für den Superadmin** (`Aufgabensichtbarkeit.IstSichtbar`, `SichtbarePlaetze.IstVerwaist`, `PlatzRepository.LiesVerwaisteAufgaben`); `Bearbeitungsrecht.Gilt` hat denselben Zug. A00098 und A00151 haben die Regel für den Anleger ausdrücklich an I0128 verwiesen.
- **Die Vorlage** `Dokumentation/Auftrag/Wireframes/Aufgabenliste.html` (eine Ansicht) zeigt: Reiter „Alle 2.418“, „Ohne Board 3“, „Archiv 11.902“; Filter Board, Klasse, Zuständig, Label, Signal; Spalten Nummer, Titel, „Boards · Spalte“ (eine Zeile je Aufgabe, mehrere Boards durch Komma), Klasse, Zuständig, Labels, Fällig, **Geändert**; „1–12 von 2.418“ mit „Zurück“ und „Weiter“; Zeile ohne Nummer mit „–“ und „ohne Board“; eine Auswahlleiste („Auf Board legen …“, „Von Board nehmen …“, „Archivieren“) für I0129 bis I0131. **Ein Artboard D0014 gibt es nicht** (`Dokumentation/Wireframes/` führt D0002 bis D0020 ohne D0014; auch auf keinem Zweig `karte/*`).
- **Daten, die fehlen**: Archiv (`archiv=…`, I0111, `rot`, Spalte `ArchivierungLaufId` nach ADR-0075); I0128 nennt I0111 nicht unter „Braucht“.
- **Vorgaben**: Vision Leitplanke 12 (Messbestand 100 000 Aufgaben; einzelne Objekte p95 < 300 ms, Filter und Suche < 1 s); ADR-0097 Szenarien 1 bis 5; ADR-0090 (Endpunktbeschreibung Kurzform ≤ 24 576 B, Vollform ≤ 49 152 B, Scheibe ≤ 16 384 B, nie anheben).

Qualitätsszenarien, die den Schnitt treiben:

1. **Antwortzeit**: jede Seite (mit und ohne Filter, mit Aufgaben ohne Board) und jede Zahl in p95 < 300 ms bei 100 000 Aufgaben, **für jeden Benutzer** — auch für den mit drei Boards, nachdem der Superadmin zuerst gerufen hat.
2. **Nur Sichtbares, auch bei der Zahl**: Seite, `weiter` und Zahl sind Byte für Byte gleich mit und ohne eine verborgene Aufgabe (ADR-0089); eine Aufgabe ohne Board eines anderen Anlegers ist für `mi` nie sichtbar, nie gezählt.
3. **Vollständig und ohne Doppel** (ADR-0097 Szenario 2) auch mit dem neuen Zweig.
4. **Mehrere Boards, eine Zeile**: jede Aufgabe genau einmal, mit allen Boards, die der Aufrufer sieht.
5. **Weitere Oberflächen ohne Umbau**: Auswahl, Zeilenmenü und Suche (I0129 bis I0132) hängen sich an dieselbe Seite und denselben Weg.

## Optionen

### Entscheidung 1: Wie bekommt die Seite ihre Reiter („Alle“, „Ohne Board“, „Archiv“)?

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Ein Weg `GET /api/aufgaben`, Reiter als Filter** (`ohneboard=ja`, `archiv=nein\|ja\|alle`), Reiter „Alle“ = `archiv=nein` | eine Seitenform, ein Cursor, eine Sichtbarkeitsregel, eine Beschreibung; Agenten bekommen dieselben Möglichkeiten | zwei Namen mehr in der Positivliste |
| B | Je Reiter ein eigener Weg (`/api/aufgaben/ohne-board`, `/api/aufgaben/archiv`) | sprechende Adressen | dreifach Beschreibung und Größe der Endpunkte-Beschreibung, drei Wege in der Abtastung (ADR-0064, ADR-0089), Filter müssten dreifach gelten |
| C | Die Oberfläche ruft „alle“ und „ohne Board“ getrennt und mischt | kein neuer Parameter | zwei Cursor-Ströme, Mischreihenfolge im Browser (Szenario 3 verletzt), doppelte Arbeit |

### Entscheidung 2: Wer sieht eine Aufgabe ohne Board?

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Anleger und Superadmin** (`Aufgabe.AngelegtVonBenutzerId`) | entspricht „ihre Aufgabe ohne Board“ und der Empfehlung aus A00098; keine neue Tabelle, keine Migration | eine Aufgabe, die jemand anderem zugewiesen wurde, sieht der nicht, bis sie auf ein Board kommt |
| B | Anleger, **Zuständige** (Person des Benutzers) und Superadmin | Zuweisung wirkt sofort | zweiter Weg zum Sehen über `AufgabeZustaendige`; Personen der Art Agent und Key-Zugang (Person ≠ Benutzer) brauchen eigene Regeln; mehr Fälle in der Matrix; Zuweisung wird zur Freigabe |
| C | Nur Superadmin (Bestand) | nichts zu bauen | das Kriterium („ihre Aufgabe ohne Board“) ist nicht herstellbar |

### Entscheidung 3: Wie sieht die Seitenabfrage aus, wenn „sichtbar“ zwei Wege hat (Platz auf sichtbarem Board, eigene ohne Board)?

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | Die eine Bedingung um `OR (NOT EXISTS Platz AND (@IstSuperadmin = 1 OR a.AngelegtVonBenutzerId = @BenutzerId))` erweitern | kleinste Änderung | **gemessen zu langsam** (siehe „Erprobt“): das ODER hindert den Optimierer, aus den Boardrechten heraus zu treiben, er läuft über die Anlagefolge; bis 1 865 ms für Benutzer mit wenigen Boards |
| **B** | **Zwei Zweige, `UNION ALL`, je `TOP (limit + 1)`, außen noch einmal `TOP (limit + 1)` nach `Eingang` absteigend**: Zweig 1 = Platz auf sichtbarem Board (wie heute), Zweig 2 = kein Platz und (Superadmin oder Anleger) | beide Zweige sind einfach und schnell; die Mengen sind disjunkt (Zweig 1 verlangt einen Platz, Zweig 2 verbietet ihn), also kein Doppel und kein `DISTINCT`; alle Filter hängen als gleiche Fragmente an beiden Zweigen | die Abfrage ist doppelt so lang; ein neuer Filter muss an beiden Zweigen stehen (ein Test über die Positivliste hält das) |
| C | Hilfstabelle „sichtbare Aufgaben je Benutzer“ | schnelle Abfrage | zweiter Schreiber, Entzug muss sofort wirken (ADR-0046) — abgelehnt wie in ADR-0097 Nr. 2 D |

### Entscheidung 4: Gesamtzahl und Reiterzahlen

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | Keine Zahl (ADR-0097 Nr. 1) | nichts zu zählen | die Vorlage zeigt „von 2.418“ und Reiterzahlen; die Nutzerin weiß nicht, wie viel noch kommt |
| B | Zahl bei jeder Seite | einfach | `COUNT(*)` über die sichtbare Menge kostet 277–578 ms (Benutzer mit 40 bzw. 3 Boards), ein gedeckeltes `COUNT` über `TOP (10 001)` 267–4 593 ms — bei jeder Seite untragbar |
| **C** | **Zahl nur auf Wunsch** (`gesamt=ja` → Feld `gesamt` in der Antwort), **aus den Boardrechten heraus gezählt** (Rechte → Boards → Plätze → je Aufgabe einmal, plus die eigenen ohne Board), von der Oberfläche **einmal je Filterstand** angefragt, nie bei „Weiter“ und „Zurück“ | 13 bis 48 ms gemessen (statt bis 578 ms); Abfrage skaliert mit der sichtbaren Menge, nicht mit allen Aufgaben; eine Zahl nie ohne Wunsch | eine zweite Abfrage-Form neben der Seite (Äquivalenz der Mengen gehört in denselben Test, Nr. 4 von ADR-0097); der Superadmin zählt „alle“ und braucht ≈ 0,5 s |

### Entscheidung 5: Reihenfolge (Vorlage zeigt „Geändert“)

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Reihenfolge der Anlage bleibt** (ADR-0097 Nr. 2); die Spalte „Geändert“ der Vorlage entfällt in der ersten Fassung | stabiler Lauf (Szenario 3); keine Migration, kein zweiter Cursor-Typ | die Vorlage zeigt eine Sortierung nach Änderung; wer „zuletzt bearbeitet“ sucht, findet es hier nicht |
| B | Reihenfolge nach `GeaendertAm` (Cursor `(GeaendertAm, Eingang)`) | entspricht der Vorlage | Zeilen wandern während des Blätterns (Doppel oder Lücken, ADR-0097 Entscheidung 1 E); Index und Cursor-Typ neu; „Zurück“ zeigt andere Aufgaben als vorher |
| C | Spalte „Geändert“ anzeigen, Reihenfolge nach Anlage | Vorlage fast gleich | eine Spalte, die nicht sortiert ist, täuscht |

Pre-Mortem der Wahl A1 + A2 + B3 + C4 + A5:

1. *Eine Aufgabe ohne Board eines anderen ist für `mi` sichtbar oder gezählt.* Früh: der Differenz-Test (mit und ohne die fremde Aufgabe: Seite, `weiter`, `gesamt` byte-gleich) und der Äquivalenztest (Nr. 4 von ADR-0097) werden rot. Gegenmaßnahme im Entwurf: die Regel steht an **einer** Stelle für alle drei Ausdrucksformen (Prädikat, Zählabfrage, Einzelweg), die Tests stehen vor dem Bau.
2. *Die Seite ist für einen Benutzer langsam, obwohl die Probe grün war.* Gemessen und belegt: die Produktionsform ohne `OPTION (RECOMPILE)` zeigt Planabhängigkeit vom ersten Aufrufer (siehe „Erprobt“, dritte Reihe). Früh: die Messreihe am Programm mit **Superadmin zuerst**. Gegenmaßnahme: `OPTION (RECOMPILE)` an der Seiten- und der Zählabfrage (Plan je Aufruf, kein Fremdplan), Messreihe am echten Weg mit drei Benutzern in beiden Reihenfolgen.
3. *Eine Aufgabe fehlt oder erscheint doppelt im Lauf, während sie von „ohne Board“ auf ein Board wechselt* (I0129). Früh: Lauftest mit gleichzeitigem Legen und Nehmen zählt Doppel und Fehlende. Die Mengen der Zweige sind je Anweisung disjunkt; ein Wechsel **zwischen** den Zweigen derselben Anweisung kann sie einmal übersehen (siehe Konsequenzen, akzeptierte Schwäche).

## Entscheidung

**1. Ein Weg, Reiter als Filter.** `GET /api/aufgaben` bleibt der einzige Lesezugang der Liste für Oberfläche und Agenten (Sitzung oder Key). Die Positivliste wächst um `ohneboard` (`ja`: nur Aufgaben ohne Platz, die der Aufrufer sehen darf; jeder andere Wert 400 `lesen.filter-ungueltig`), `archiv` (`nein`, `ja`, `alle`, Vorgabe `nein`; **mit F0115**, ADR-0097 Nr. 7, nicht früher) und `gesamt` (`ja`; jeder andere Wert 400). `ohneboard` und `board` zusammen sind 400 (ein Widerspruch, kein leeres Ergebnis); `ohneboard=ja` mit `spalte` ebenso. Reiter der Seite: „Alle“ = ohne `archiv`, „Ohne Board“ = `ohneboard=ja`, „Archiv“ = `archiv=ja`. Es gibt keinen neuen Weg, keinen neuen Parameter für die Seitengröße und keinen Cursor-Typ neben `Aufgabencursor(Eingang)`.

**2. Sichtbarkeit der Aufgaben ohne Board (Variante A).** Eine Aufgabe ohne Platzzeile sieht, wer Superadmin ist **oder sie angelegt hat** (`AngelegtVonBenutzerId = Aufrufer`, gilt für Sitzung und Key des Benutzers). Der Anleger **darf sie bearbeiten** (wie der Superadmin), solange sie ohne Board ist — sonst bliebe I0129 („auf ein Board legen“) dem Anleger verschlossen. Die Regel ändert genau diese Stellen: `Aufgabensichtbarkeit.IstSichtbar` (SQL), `PlatzRepository` (Abfrage nach verwaisten: `LiesVerwaisteAufgabe` und `LiesVerwaisteAufgaben`, Einzel und Menge, beide bekommen den Anleger), `SichtbarePlaetze` (`IstVerwaist` heißt künftig „ohne Board und für den Aufrufer eigen“; Name wird beim Bau zu `IstEigeneOhneBoard`) und `Bearbeitungsrecht.Gilt` (eine Zeile). Alle Schreib- und Lesewege der Aufgabe (A00143, A00144) erben sie, weil sie nur diese zwei Fragen stellen (`SiehtDieAufgabe`, `Bearbeitungsrecht.Gilt`); die Abtastung von A00144 (S1–S6) bekommt die Spalte „eigene Aufgabe ohne Board“ und „fremde Aufgabe ohne Board“. Meldungen (Ereignisse) gehen an die Boards einer Aufgabe; eine Aufgabe ohne Board hat keine — der Anleger sieht Änderungen seiner Aufgabe erst nach dem Neuladen (Anzeigeregel, keine Zusage). Zuständige sehen **nicht** (Variante B bleibt eine additive Erweiterung derselben zwei Stellen).

**3. Eine Seitenabfrage mit zwei Zweigen (Variante B).** `AufgabenlisteRepository` baut die Abfrage aus festen Fragmenten:

```
SELECT TOP (@LimitMitFortsetzung) u.Id, u.Eingang, … FROM (
    SELECT TOP (@LimitMitFortsetzung) a.Id, a.Eingang FROM dbo.Aufgabe a WHERE a.Eingang < @Nach AND <Filter> AND <Platz auf sichtbarem Board> ORDER BY a.Eingang DESC
    UNION ALL
    SELECT TOP (@LimitMitFortsetzung) a.Id, a.Eingang FROM dbo.Aufgabe a WHERE a.Eingang < @Nach AND <Filter> AND <kein Platz> AND (@IstSuperadmin = 1 OR a.AngelegtVonBenutzerId = @BenutzerId) ORDER BY a.Eingang DESC
) u ORDER BY u.Eingang DESC OPTION (RECOMPILE)
```

Mit `ohneboard=ja` entfällt Zweig 1, mit `board=…` oder `spalte=…` Zweig 2 (eine Aufgabe ohne Platz liegt auf keinem Board). Alle Filter der Positivliste hängen als **dasselbe** Fragment an beiden Zweigen. Die Zusatzabfragen (Boards der Seite, Karten-Teilabfragen) bleiben, die Zahl der Abfragen je Seite bleibt fest und unabhängig von `limit` (ADR-0097 Nr. 8). **Kein neuer Index und keine Migration**: der Zweig 2 hat im Messbestand höchstens 90 ms ohne Index (Vorgabe: gemessen, siehe „Erprobt“); ein Index `(AngelegtVonBenutzerId, Eingang DESC)` ist erst bei einem Bestand weit über 100 000 nötig und gehört dann zur Messreihe, nicht in diese Karte. `OPTION (RECOMPILE)` steht an **beiden** Formen (Seite, Zahl) und gilt auch für den Bestand der Karte #35: dort fehlte es.

**4. Zahl nur auf Wunsch.** `gesamt=ja` fügt der Antwort `gesamt` hinzu (ganze Zahl der Aufgaben, die der Aufrufer sieht und die zu den Filtern passen; ohne den Cursor `nach`, mit `nach` ist `gesamt=ja` 400 — die Zahl hängt nicht von der Seite ab). Gezählt wird **aus den Rechten heraus**: für Benutzer ohne Superadmin `BoardRecht` → `Board` (aktiv) → `Platz` → `Aufgabe` mit `GROUP BY AufgabeId`, zuzüglich der eigenen ohne Platz; für den Superadmin „alle Aufgaben mit Platz auf aktivem Board oder ohne Platz“. Die Zahl ist Wirkung `sichtbare` wie die Seite; ein Test vergleicht sie je Welt und Benutzer mit der Länge der vereinigten Seiten. Die Oberfläche fragt `gesamt` **einmal je Filterstand** (erste Seite) und die Reiterzahlen („Alle“, „Ohne Board“, „Archiv“) **nach** der ersten Zeichnung mit je einem Aufruf `limit=1&gesamt=ja`; „1–50 von 2.418“ errechnet sie aus der Position im Zurück-Keller, nie aus einem Versatz in der Anfrage.

**5. Reihenfolge und Blättern.** Die Reihenfolge bleibt `Eingang` absteigend (ADR-0097 Nr. 2), die Spalte „Geändert“ der Vorlage entfällt in der ersten Fassung (Frage 1 an den product-owner). „Zurück“ ist ein Keller der Cursor im Browser (jede Seite merkt den `nach`, mit dem sie geholt wurde); die Seite ruft nie rückwärts. Der Server kennt kein „Zurück“.

**6. Eine Zeile je Aufgabe, Nummer wie die Anzeige.** Das Element bleibt das aus ADR-0097 Nr. 1 (Karte plus `boards`). „Board-Name vor der Nummer“ ist `nummer.anzeige` (`entwicklung#12` für eigene Kreise, `NUM-1234` für globale); sie nennt den **Nummernkreis**, nicht ein Board der Zeile — eine Aufgabe, die auf „Bau“ liegt und im Kreis „entwicklung“ nummeriert ist, heißt weiter `entwicklung#12`. „Boards · Spalte“ sind die `boards` der Antwort (nur sichtbare). Eine Aufgabe ohne Nummer (I0098) zeigt „–“, eine ohne Board „ohne Board“. Der Filter `board` trifft jede Aufgabe, die auch auf diesem Board liegt (eine Zeile bleibt eine Zeile). Der Text kommt nur über `textContent` (A00101).

**7. Oberfläche.** Neue Komponente **A00183 Aufgabenliste-Seite der Oberfläche** (`wwwroot/aufgabenliste.js`, Eltern A00006): Adresse `#/aufgaben`, Ziel „Aufgaben“ mit Kürzel `a` (`g a`) über `navigation.registriereZiel` im **eigenen** Modul (A00148; Zeile im Wächter B1419), im Menü „Mehr“ nur, wenn die Person mindestens ein Board sieht oder Superadmin ist (Anzeigeregel; der Server antwortet für jeden Angemeldeten, bei keinem sichtbaren Board mit leerer Seite). Jede Zeile öffnet ihre Aufgabe unter **`#/aufgaben/aufgabe/<guid>`** über der Liste (eine Adresse für alle Zeilen, auch für Aufgaben mit Boards; die Leseantwort der Aufgabe `GET /api/aufgaben/{guid}` braucht kein Board); 404 dort heißt „Aufgabe nicht gefunden“ (derselbe Text für „gibt es nicht“ und „darf sie nicht sehen“). Die Filterwerte kommen aus den bestehenden Lesewegen (Boards, `GET /api/klassen`, `GET /api/signale`, Personensuche); **`label` ist ein Textfeld** (Gleichheit ohne Rücksicht auf Groß und Klein, höchstens 100 Zeichen), weil es keine Liste aller Labels gibt (Frage 3 an den product-owner betrifft nur die Auswahl, nicht die Wirkung). Filter und Reiter stehen in der Adresse (`#/aufgaben?reiter=…&klasse=…`), damit Neuladen und Zurück im Browser dasselbe zeigen; der Cursor steht **nicht** in der Adresse (ein Lesezeichen mit Cursor lieferte eine Seite von gestern). Die Auswahlleiste und das Zeilenmenü der Vorlage gehören I0129 bis I0131: die Seite stellt dafür eine Zeilenform und einen Anmeldepunkt (`kanbanE.aufgabenliste.registriereZeilenaktion`) bereit, nichts davon jetzt.

**8. Archiv.** Der Reiter „Archiv“ erscheint, wenn der Filter `archiv` gebaut ist (F0115, I0111); bis dahin ist er nicht im Reiter und nicht in der Kürzelhilfe (A00148: angeboten wird nur, was gebaut ist). I0128 wird deshalb in zwei Features geschnitten (Nr. 10): „Liste“ (jetzt baubar) und „Archiv-Reiter“ (Braucht F0115).

**9. Beschreibung und Größe.** `ohneboard`, `gesamt`, später `archiv` sind je eine `Abfrage(...)` an `GET /api/aufgaben` (rund je 100 B in Voll- und Scheibenform); die Kurzform wächst nicht. Gemessen vom Bau: Kurzform ≤ 24 576, Vollform ≤ 49 152, Scheibe ≤ 16 384 B, nie anheben. Beschreibung der Sichtbarkeit: „Aufgaben ohne Board siehst du nur, wenn du sie angelegt hast.“

**10. Zuschnitt für die Planung.** I0128 hat zwei Features: **F-Liste** (Weg-Erweiterung `ohneboard`, `gesamt`, Sichtbarkeit und Recht der eigenen Aufgabe ohne Board, Zweig 2 der Abfrage; Seite mit Reitern „Alle“ und „Ohne Board“, Filterleiste, Zurück/Weiter, Zahl, Fenster-Öffnen, `g a`, Kürzelhilfe) und **F-Archiv-Reiter** (Braucht F0115). Die Karte hat eine hohe Zahl an Bubbles; die Teile Weg und Seite sind unabhängig baubar (Weg zuerst, Seite liest ihn). Die Angriffsmatrix gehört **vor** den Bau (Label `sicherheit`).

## Konsequenzen

- Neues im Topic `Aufgaben`: **A00151** wächst um Zweig 2, `ohneboard`, `gesamt`, `archiv` (Soll); neue Komponente **A00183** (Oberfläche). Datenhoheit unverändert: `Aufgabe.AngelegtVonBenutzerId` bleibt beim Topic `Aufgaben`, `Platz` bei `Boards`; die Liste schreibt nichts.
- **Durchsetzung** (Makro, X00002): (a) **Äquivalenztest** aus ADR-0097 Nr. 4 bekommt die Welt „eigene und fremde Aufgabe ohne Board, mit Superadmin“ und prüft **drei** Ausdrucksformen gegeneinander: Prädikat, Zählabfrage, `SiehtDieAufgabe` je Aufgabe; (b) **Differenz-Test** (A00144 S1–S6): mit und ohne eine fremde Aufgabe ohne Board sind Seite, `weiter` und `gesamt` Byte für Byte gleich; (c) **Abtastung** der Positivliste (jeder Name wirkt, jeder andere 400) und „jeder Filter hängt an beiden Zweigen“ (ein Test, der jeden Filter ohne Board-Zweig-Wirkung findet); (d) **Messreihe am Programm** (Messbestand 100 000, fünf Benutzer wie „Erprobt“, **Superadmin zuerst und zuletzt**, mit `limit=50` und `limit=200`), p95 < 300 ms für jede Seite und jede Zahl außer der des Superadmins (< 1 s); im Gate nur Zähler und Endzustand; (e) Lauftest (Doppel und Fehlende) mit gleichzeitigem Anlegen, Legen und Nehmen (zufällige Reihenfolge, nicht wartezeitgebunden); (f) Architekturtest: jede Abfrage der Liste trägt `Aufgabensichtbarkeit`, keine schreibt `Eingang`.
- **Betrieb**: keine Migration, keine Konfiguration, kein neuer Container. Fehlerpfad: Datenbankfehler → 500 mit Protokollzeile (Benutzer, Zugang, Namen der Filter, `limit`, Zeilen, Abfragen, bei `gesamt` die Zahl — nie Filterwerte, Titel, Slug). `OPTION (RECOMPILE)` kostet je Aufruf eine Planbildung (in der Probe unter den gemessenen Zeiten enthalten).
- **Body-Grenze**: nicht anwendbar (nur `GET`). Abfragegrenzen: wie ADR-0097, dazu `ohneboard` und `gesamt` je höchstens einmal und nur `ja`.
- **Erster Test** (Integration gegen SQL Server, Treiber in-process, ein Akzeptanztest über Sitzung und Key): `mi` sieht „Entwicklung“, „Plattform“, „Buchhaltung“ (drei Boards mit 60, 40, 20 Aufgaben, davon zehn auf zwei Boards) und hat zwei Aufgaben ohne Board angelegt (Testumgebung), `jb` hat eine; `mi` ruft `?limit=50&gesamt=ja`: 50 Aufgaben, `gesamt` 122 (je Aufgabe einmal, die Doppelten einmal), `weiter` gesetzt, die eigenen ohne Board an ihrer Stelle in der Anlagefolge, die von `jb` nicht; `?ohneboard=ja`: genau die zwei; `?board=plattform&ohneboard=ja`: 400; die Aufgabe von `jb` per GUID: 404 byte-gleich zu einer unbekannten GUID; Superadmin `?ohneboard=ja`: drei; Reiter-Seite im Browser: `g a` öffnet `#/aufgaben`, ein Klick auf die Zeile ohne Board öffnet `#/aufgaben/aufgabe/<guid>`, Neuladen zeigt dasselbe. Ersetzte Provider: keine (Uhr nur für die Testdaten).
- **Akzeptierte Schwächen**: (1) Ein Wechsel „ohne Board → auf ein Board“ **zwischen** der Auswertung der beiden Zweige derselben Anweisung kann die Aufgabe einmal auslassen (kein Doppel; Fenster in Mikrosekunden, ohne Zeilenversionierung nicht auszuschließen); sie erscheint beim nächsten Lauf. (2) Die Zahl `gesamt` ist ein Stand zum Zeitpunkt des Aufrufs; wer blättert, während andere anlegen, sieht „von N“ leicht abweichen. (3) Der Superadmin zählt in etwa 0,5 s; er ist ein Nutzer, die Seite zeichnet vorher. (4) Kein Oder, keine Textsuche (I0132). (5) Die Oberfläche kennt kein „Springe auf Seite n“.

## Erprobt

Wegwerf-Datenbank (entfernt), vereinfachtes Schema mit `UX_Aufgabe_Eingang (Eingang DESC)` und `IX_Platz_Aufgabe`; Fünf Benutzer; 100 000 Aufgaben (30 % mit `ArchivierungLaufId`), 1 000 Aufgaben ohne Platz (je 20 je Anleger), Board 7 mit 10 000 Karten. Zeit der zweiten Ausführung, `OPTION (RECOMPILE)`, Last des Rechners 4,4 bis 7,0:

- **Entscheidung 3 A (ein ODER)** gegen die Form von heute: Seite für den Benutzer mit **drei Boards** 375 ms (Anfang), 1 312 ms (mit `archiv=nein`); mit **Board 7** 1 186 ms, 1 865 ms (`archiv=ja`); heute (ohne den Anleger-Zweig) 2 und 46 ms. Die Wahl A hätte Szenario 1 für die typische Nutzerin verfehlt.
- **Entscheidung 3 B (zwei Zweige)**: größte Zeit **68 ms** (alle fünf Benutzer, erste und tiefe Seite, mit `archiv=nein`, `archiv=ja`, `klasse`); ohne jeden zusätzlichen Index höchstens **90 ms** (33 Messungen).
- **Entscheidung 4 B (Zahl über die sichtbare Menge)**: 277 ms (40 Boards), 413 ms (3 Boards), 575 ms (Board 7), Superadmin 462–552 ms; gedeckelt mit `TOP (10 001)` 267 bis 4 593 ms. **Entscheidung 4 C (rechtsgetrieben)**: 13 bis 48 ms (alle Nicht-Superadmins, `archiv=nein` und `archiv=ja`); die Zahlen sind gleich den alten (2 520 bzw. 7 090 für die zwei Benutzer mit Treffern).
- **Produktionsform ohne `OPTION (RECOMPILE)`** (`sp_executesql` mit Parametern, Plan des ersten Aufrufers wird geteilt): die Form von heute zeigt nach einem ersten Aufruf des Superadmin 624 ms (Board 7) und 529 ms (ein spätes Board), die Zwei-Zweig-Form 436 und 498 ms; mit `OPTION (RECOMPILE)` je höchstens 90 ms. Das Ergebnis betrifft **auch den Bestand** aus Karte #35 (dort ohne `RECOMPILE`).
- Grenzen der Probe: eine einzelne SQL-Abfrage, kein Programm, keine Statistiken eines Betriebsbestands, kein Zeilenversionsstand; die Zahlen sind Obergrenzen der Größenordnung. Der Bau wiederholt die Reihe am echten Weg.

## Offene Fragen

1. **An den product-owner — Reihenfolge und Spalte „Geändert“ (Entscheidung 5)**: Die Vorlage sortiert nach Änderung und zeigt „Geändert“. Empfehlung A: Reihenfolge der Anlage (neueste zuerst), Spalte entfällt; „zuletzt bearbeitet“ bleibt Wunsch für I0132 (Suche) oder eine spätere Karte mit eigenem Cursor. Alternative B: nach Änderung, mit Doppeln und Lücken beim Blättern in Kauf genommen.
2. **An den product-owner — Zuständige und Aufgaben ohne Board (Entscheidung 2)**: Sieht eine Person die Aufgabe ohne Board, der sie **zugewiesen** ist? Empfehlung: nein, nur Anleger und Superadmin (Variante A); die Zuweisung wirkt, sobald die Aufgabe auf ein Board kommt. Alternative B: ja, mit eigener Prüfung für Agenten-Personen.
3. **An den product-owner — Archiv-Reiter und Reiterzahlen**: (a) Soll I0128 grün werden, bevor das Archiv (I0111) da ist (Empfehlung: ja, zwei Features, der Archiv-Reiter kommt mit F0115)? (b) Reiterzahlen „Alle 2.418 · Ohne Board 3 · Archiv 11.902“ der Vorlage ungefiltert und nach der ersten Zeichnung (Empfehlung: ja), oder weglassen? (c) `label` als Textfeld statt Auswahl (Empfehlung: Textfeld; eine Liste aller Labels gibt es nicht).
4. **An den planer**: I0128 „Braucht“ I0094, I0099, I0161, I0162 — für den Reiter „Archiv“ zusätzlich F0115 (I0111); für den Text „eigene Aufgabe ohne Board“ im Kriterium gibt es bis I0098 und I0129 keinen Weg, sie anzulegen — der Abnahmetest legt sie über die Testumgebung an.
