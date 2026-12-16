# ADR-0121: Verlauf der Karte — ein lesender Weg je Aufgabe aus den beiden Historientabellen zur Lesezeit, nur Ereignisse sichtbarer Boards, feste Positivliste der Felder je Art, Schlüsselseiten nach fachlichem Zeitpunkt (neueste zuerst)

**Status**: Akzeptiert — Fragen 1 bis 5 vom product-owner am 2026-12-16 entschieden (`AI-Team/po-entscheidungen.md`, Zeilen 579–585): Frage 1 **B eng** (anonyme Bewegung) statt der Empfehlung strikt, Fragen 2 bis 5 nach Empfehlung; nachgezogen im Lauf 113-architekt-2 (siehe Nachtrag)
**Datum**: 2026-12-16
**Entscheider**: Claude (autonom, architekt, Karte #113 I0113, Lauf 113-architekt-1)
**Kontext-Anforderung**: — (WBS I0113 „Verlauf der Karte“, D0011, Braucht I0099; Vision Zielbild 4, Leitplanken 3, 7, 11; Auftrag „Verlauf“ Zeilen 389–392)
**Erprobt durch**: — (Lesung der Bestände; die eine prüfbare Annahme, Frage 4, wird beim Bau gemessen, Abschnitt „Messung beim Bau“)
**Ergänzt**: ADR-0014 (Historie), ADR-0049 (Verweise per Primärschlüssel, Alt- und Neuform), ADR-0074 (Nachtragen), ADR-0089 (nur Sichtbares, überall), ADR-0097 (Schlüssel-Cursor), ADR-0048 (Fenster, Ansichten)

## Kontext

**Bestand** (`main` und `karte/113` bei `7ace20e5`, gelesen 2026-12-16; ADR-Nummern über `main` und alle `karte/*`: höchste 0120 auf `karte/109`, A-Nummern: höchste A00179 auf `karte/109`, X-Nummern: X00017 auf `karte/107`, Migrationen: höchste 0050 auf `karte/76`, 0057 in der WBS von `karte/109` vorgemerkt):

- Die Historie liegt in zwei anhängenden Tabellen, beide mit `Nr` aus der einen Sequenz `dbo.EreignisNr`, `Zeitpunkt` (fachlich), `GeschriebenAm`, `Nachgetragen`, `BenutzerId`, `PersonId` (nullable, Altzeilen), `AufgabeId`, `BoardId` und je einem Index `(AufgabeId, Nr)`: `dbo.AufgabeEreignis` (`Art`, `AlterWert`, `NeuerWert` als JSON oder Text) und `dbo.Spaltenwechsel` (`VonSpalteId` null = Zugang, `NachSpalteId`) (`0006_aufgabe.sql:57-97`). Trigger verbieten `UPDATE` und `DELETE`; die Historie wächst nur (Leitplanke 7).
- Geschrieben werden heute in `AufgabeEreignis`: `aufgabe.angelegt` (Titel, `zustaendigeIds`, `boardId`, `spalteId`, bei `key` zusätzlich `schluessel`), `aufgabe.titel|klasse|labels|faellig` (alt und neu), `aufgabe.beschreibung` (**nur der neue Text**, bis 20 000 Zeichen), `aufgabe.herkunft|commits|signal|zustaendige|reserviert|freigegeben`, `teilaufgabe.*`, `aufgabe.ausgegliedert`, `aufgabe.board-entfernt` (`EreignisRepository.cs:150-330`, `:625`). Nicht in der Historie: Kommentare (eigene Tabelle `AufgabeKommentar`, eigene Ansicht, I0105), Fortschritt (ADR-0067 Frage 3: bewusst keine Zeile), Umsortieren (PO #62), Platz und Reihenfolge.
- Die Zeile `Spaltenwechsel` mit `VonSpalteId NULL` wird beim Anlegen geschrieben (`Aufgabenanlegeschritt.cs:32`) **zusätzlich** zu `aufgabe.angelegt`; A00026 legt fest, der Verlauf zeigt beide als **eine** Zeile; das Kriterium von I0113 (angelegt, umbenannt, zweimal bewegt = 4 Einträge) setzt das voraus.
- Ein Leser dieser Tabellen für Aufgaben fehlt. Muster: `Ereignisse/BenutzerverlaufRepository.cs` (SQL im Topic Ereignisse) mit `Benutzerverwaltung/Verlauf/BenutzerVerlaufLesen.cs`; Seitenmuster der Kommentare (`Kommentarseitenwahl`: Vorgabe 50, höchstens 200, `Lesemass` als Zähler) und ADR-0097 (Schlüssel-Cursor, keine Offsets).
- Sichtbarkeit: ADR-0089 macht jeden `GET` zu einem Weg mit Wirkung; „nicht sichtbar heißt 404“; die Ausnahmeliste der Seitenkanäle (A00144) ist geschlossen und nennt je Zeile nur eine Zahl, nie Person, Zeit oder Text. Der Auftrag sagt zum Verlauf (Zeilen 391–392): „Bewegungen auf Boards, die der Benutzer nicht sehen darf, stehen im Verlauf ohne den Namen des Boards.“ Beides zugleich ist nicht möglich, wenn die Aufgabe auf zwei Boards liegt (Differenztest S5 vergleicht die Rümpfe mit und ohne das verborgene Board).
- Das Fenster hat nur einen Platzhalter „Der Verlauf wird noch nicht angezeigt.“ (`aufgabe-ansichten.js:23`, PO #100); das Modul `verlauf` meldet sich beim Rahmen an (A00100). Die Endpunktbeschreibung misst Kurzform 13 029 B, Vollform 37 472 B (Grenzen 24 576 und 49 152, nie angehoben).

**Qualitätsszenarien** (Maß in Klammern):

1. *Richtigkeit*: Aufgabe angelegt, umbenannt, zweimal bewegt → die Ansicht zeigt 4 Einträge, neueste zuerst, mit Person, Zeitpunkt und beim Umbenennen altem und neuem Titel (Integrationstest, gestellte Uhr, Gate).
2. *Vertraulichkeit*: `jb` ohne Recht auf „Personal“ liest den Verlauf einer Aufgabe auf „Entwicklung“ und „Personal“ → die Antwort ist byte-gleich der in einer Welt ohne „Personal“ (bis auf die feste Ausnahmeliste); Markerscan über Antwort und Seite (Sichtbarkeitstest S1–S6).
3. *Last*: Aufgabe mit 10 000 Ereignissen → eine Seite braucht dieselbe feste Zahl Abfragen wie eine mit 3, jede Seite höchstens `limit` + 1 gelieferte Zeilen; die Antwort ist je Eintrag nach oben begrenzt (Zähler am Leser, keine Wanduhr).
4. *Vollständigkeit*: ein nachgetragener Eintrag steht an seinem fachlichen Zeitpunkt mit „nachgetragen von <Person> am <Schreibzeit>“; Alt- und Neuform eines Ereignisses (ADR-0049) lesen gleich.
5. *Änderbarkeit*: eine neue Ereignisart einer späteren Karte (archiviert, Abhängigkeit, Anhang) erscheint nie roh, sondern erst, wenn jemand ihre Felder in die Positivliste einträgt; ein Test fällt auf, wenn eine Art fehlt.

## Optionen

### Frage 1 — Sichtbarkeit von Ereignissen auf Boards, die der Betrachter nicht sieht

| Option | Wirkung | Stärke | Schwäche |
|---|---|---|---|
| A (Empfehlung des architekt, vom PO nicht gewählt) | **Strikt**: Ereignisse mit `BoardId` eines nicht sichtbaren Boards fehlen ganz (auch in `anzahl`); `aufgabe.angelegt` bleibt, aber ohne `board` und `spalte`, wenn dessen Board nicht sichtbar ist | folgt ADR-0089 ohne neue Ausnahme; Differenztest S5 unverändert; später erweiterbar (zusätzlich zeigen ist billig, Zurücknehmen nach Veröffentlichung nicht) | widerspricht dem Wortlaut des Auftrags (Zeile 392); wer eine Karte von zwei Boards sieht, erfährt nichts über Zeiten und Personen auf dem verborgenen |
| **B eng** (gewählt, PO 2026-12-16) | **Anonym** (Wortlaut des Auftrags): **nur** eine Bewegung (Bewegen und Zugang) auf einem nicht sichtbaren Board als ein Eintrag „Auf einem anderen Board bewegt.“ mit Person, fachlichem Zeitpunkt und Nachtrag, ohne Board, Slug, Titel, Id, Spalte, ohne Unterscheidung von Bewegen und Zugang; `board-entfernt` und jede Feldänderung auf dem Board bleiben strikt weg | erfüllt den Auftrag wörtlich; lückenlose Spur für den Betrachter | ein verborgenes Board verrät Dasein, Zeit und Handelnde (Inhalt, nicht nur eine Zahl): braucht eine neunte Ausnahme der geschlossenen Liste **mit Inhalt** und lockert ADR-0089 Festlegung 6; S5 muss die Einträge ausnehmen |
| C | **Marker ohne Person**: ein Eintrag „auf einem anderen Board“ mit Zeit, ohne Person, ohne Ort | Spur der Zeitfolge, weniger Inhalt als B | verrät dennoch Dasein und Zeitpunkte; zwei Linien (B und strikt) beim Differenztest |

### Frage 2 — Wo wird der Verlauf gelesen

| Option | Wirkung | Stärke | Schwäche |
|---|---|---|---|
| **A** (gewählt) | `UNION ALL` über `AufgabeEreignis` und `Spaltenwechsel` zur Lesezeit, ein Leser im Topic Ereignisse, keine Migration | keine zweite Wahrheit; ADR-0014 („eine Bewegung ist eine Zeile“) bleibt; wirkt rückwirkend für alle Bestandszeilen; neue Ereignisarten sind sofort lesbar | Sortieren je Seite über alle Zeilen der Aufgabe (Annahme: Größenordnung Hunderte, selten Tausende, Frage 4) |
| B | Projektion `dbo.AufgabeVerlauf`, von jedem Schreiber mitgeschrieben | Seite per Index | doppelte Wahrheit; rund zehn Schreibstellen plus jede kommende Karte (#107, #109, #111) können abdriften; Rückfüllung; Migration |
| C | SQL-Sicht `dbo.AufgabeVerlaufQuelle` (Migration) | eine Definition, später für I0043 (Board-Folge) wiederverwendbar | Migration und Pflege der Sicht für einen Leser; die Faltung des Zugangs gehört in die Sicht und ist dort schlecht testbar; Nutzen erst mit dem zweiten Leser |

### Frage 3 — Fremdtext der Beschreibung im Verlauf

| Option | Wirkung | Stärke | Schwäche |
|---|---|---|---|
| **A** (gewählt) | `aufgabe.beschreibung` nur als „geändert“ mit `laenge` (Zeichen), der Text wird gar nicht gelesen | Antwort je Eintrag beschränkt; kein Markdown in der Verlaufsliste; keine NVARCHAR(MAX)-Lesung je Zeile | der Wortlaut früherer Fassungen ist über diesen Weg nicht zu sehen (er steht in der Tabelle, bei der Beschreibung ohnehin nur der neue Text) |
| B | die ersten 200 Zeichen als Auszug | Ahnung des Inhalts | Fremdtext mit Markdown-Resten in einer Liste; zweite Darstellungsregel; Zeichenzählung in SQL |
| C | voller neuer Text | Diff möglich | bis 20 000 Zeichen × 100 Einträge je Seite; Renderer in der Liste; Protokoll- und Größenrisiko |

### Frage 4 — Seiten und Reihenfolge

| Option | Wirkung | Stärke | Schwäche |
|---|---|---|---|
| **A** (gewählt) | Schlüssel-Cursor `(Zeitpunkt, Nr)`, neueste zuerst nach **fachlichem** Zeitpunkt, `limit` 1–100 (Vorgabe 50), Abfragewert `nach`, Antwortfeld `weiter` | keine Doppelten und Lücken bei Schreibzugriffen zwischen den Seiten; trägt Nachträge an ihrem fachlichen Platz (WBS-Kriterium); Muster ADR-0097 | der Cursor trägt eine Ereignisnummer (ein Seitenkanal wie Ausnahme 8, nur eine Zahl je Seite) |
| B | Offset (`ab=<n>`) | kein Zahlwert aus der Sequenz | verschiebt sich bei Schreibzugriffen (Doppelte, Lücken); Muster ADR-0097 hat Offsets bewusst verworfen |
| C | alles in einer Antwort mit Deckel (500) | einfach | ein Deckel schneidet still ab oder verlangt doch Seiten; Antwort bis ≈ 2 MB |

### Frage 5 — Zugang beim Anlegen

| Option | Wirkung | Stärke | Schwäche |
|---|---|---|---|
| **A** (gewählt) | der **erste** Zugang (kleinste `Nr` mit `VonSpalteId NULL`) auf dem Board von `aufgabe.angelegt` entfällt in der Lesung; spätere Zugänge sind eigene Einträge „zum Board hinzugefügt“ | genau 4 Einträge im Kriterium; unabhängig von Zeitstempeln und Nachträgen; wirkt für Bestandszeilen | eine Regel im Leser, die ein Test festhalten muss |
| B | beide Zeilen zeigen | keine Regel | 5 statt 4 Einträge; widerspricht A00026 und dem Kriterium |
| C | beim Schreiben keinen Zugang mehr schreiben | einfach lesbar | ändert die Schreibseite und ADR-0022/0016; Bestandszeilen bleiben; Berichte (Durchlaufzeit) lesen den Zugang |

## Entscheidung

**Gewählt: 1 B eng (PO), 2 A, 3 A, 4 A, 5 A.** Ein lesender Weg `GET /api/aufgaben/{guid}/verlauf?limit=&nach=` im Topic Aufgaben (Baustein A00180) liest über **einen** Leser im Topic Ereignisse die beiden Historientabellen zur Lesezeit, zeigt nur Ereignisse sichtbarer Boards, gibt je Ereignisart nur die Felder einer festen Positivliste aus und blättert mit einem Schlüssel-Cursor über den fachlichen Zeitpunkt. Die Ansicht „Verlauf“ im Fenster (A00181) zeigt die Seiten mit „Ältere laden“.

Die Quelle genügt für Person, Zeitpunkt, alten und neuen Wert aller heutigen Arten; ihre zwei Lücken sind gewollt (die Beschreibung trägt nur den neuen Text und wird nur als „geändert“ gezeigt; Kommentare und Fortschritt stehen nicht in der Historie). Mit B eng als Sichtbarkeit (PO 2026-12-16, Wortlaut des Auftrags Zeile 392) erhält ADR-0089 Festlegung 6 eine zehnte Zeile **mit Inhalt** (Festlegung 14); alles andere bleibt strikt. Der Entwurf war so gebaut, dass die Antwort **eine** Funktion (`Verlaufssicht.Beurteile`, Festlegung 4) und die Ausnahmeliste ändert, kein Schema — das hat sich bestätigt.

Akzeptierte Schwäche (neu): Die anonyme Bewegung verrät einem Betrachter ohne Recht **Dasein, Zeitpunkt und Handelnde** einer Bewegung auf einem verborgenen Board — Inhalt, nicht nur eine Zahl; der PO nimmt das nach dem Wortlaut des Auftrags in Kauf, begrenzt auf Art, Zeitpunkt, Person, Nachtrag (nie Ort, nie Richtung). Wer den Verlauf eines Boards mit nur einer Bewegung kennt, erkennt auf einer gemeinsamen Aufgabe, dass sie dort bewegt wurde; mehr nicht. (Die frühere Schwäche „Auftragssatz nicht erfüllt“ entfällt.) Ein zweiter Schwachpunkt ist die Annahme, das Sortieren über die Zeilen einer Aufgabe sei billig; sie wird beim Bau gemessen und hat eine benannte Reserve (Index, ohne die Schnittstelle zu ändern).

## Festlegungen

1. **Weg und Form.** `GET /api/aufgaben/{guid}/verlauf` — Wirkung `aufgabe`, ohne Mindeststufe (eingeladen sieht, R00133), `.AuchMitKey()`, `Cache-Control: no-store`, dünner Adapter in `KanbanE.Web/Aufgaben/`. Abfragewerte `limit` (Ganzzahl 1–100, Vorgabe 50) und `nach` (Cursor `<Ticks>.<Nr>`, UTC-Ticks des Zeitpunkts und Ereignisnummer, ASCII-Ziffern, je 1–19 Stellen) über `Abfragewert.Aus` (X00015); jedes unbekannte oder doppelte Feld, jedes ungültige `limit` oder `nach` ist `400 verlauf.ungueltig`. **Reihenfolge der Abweisungen**: 401 → `400 aufgabe.ungueltig` (keine GUID) → `400 verlauf.ungueltig` (Form vor Sicht, ADR-0073 Szenario 5) → `404 aufgabe.nicht-gefunden` (unbekannt, nicht sichtbar und gelöscht byte-gleich) → 200. Antwort: `{eintraege: […], anzahl, weiter}`; `weiter` ist `null` auf der letzten Seite.
2. **Eintrag.** `art` (stabiler Name, bei Spaltenwechseln `aufgabe.bewegt` oder `aufgabe.zugang`), `zeitpunkt` (fachlich, mit Versatz), `nachgetragen` (`null` oder `{geschriebenAm}`), `wer {kuerzel, name, stillgelegt}` (die Person der Handlung; fehlt `PersonId` in einer Altzeile, die des Benutzers der Zeile), `ueber {kuerzel, name}` (die Person des Benutzers der Zeile, wenn sie nicht `wer` ist: „über Key von“, ADR-0072) und die Felder der Art. Kürzel stehen immer als **heutiges** Kürzel über den Primärschlüssel (ADR-0049); eine Altform mit Kürzel wird über das Kürzelregister aufgelöst, sonst als gespeicherter Text gezeigt.
3. **Positivliste je Art** (A00180, Abschnitt Notizen): jede Art hat eine Zeile mit genau den Feldern, die sie nennt; `teilaufgabe.ausgegliedert` nennt `text` (Teilaufgabentext, ≤ 500 Zeichen) und `neueAufgabeId` (Guid der neuen Aufgabe) **nur, wenn die neue Aufgabe für den Betrachter sichtbar ist** (eine Sichtprüfung je Seite über alle ausgegliederten Aufgaben, nicht je Eintrag; sonst `neueAufgabeId` `null`), `aufgabe.ausgegliedert` (die neue Aufgabe) nennt keine Felder und nie die Quelle (kein Titel, keine Nummer, keine Guid); `aufgabe.archiviert` und `aufgabe.zurueckgeholt` keine Felder (auch kein Board); eine Art ohne Zeile wird nur mit `art`, `zeitpunkt`, `nachgetragen`, `wer`, `ueber` gezeigt, nie mit rohem Wert. Nie ausgegeben: `schluessel` (Idempotenzschlüssel eines Agenten), der Text von `aufgabe.beschreibung`, Hashes von `aufgabe.commits` (nur `anzahl`), Kennungen fremder Boards, Ereignisnummern außer im Cursor.
4. **Eine Sichtbarkeitsfunktion.** `Verlaufssicht.Beurteile(ereignis, sichtbareBoards, istSuperadmin)` → `Voll | OhneOrt | Anonym | Verborgen` ist die einzige Stelle der Regel: Ereignis ohne `BoardId` → `Voll`; mit `BoardId` eines sichtbaren Boards (dasselbe Prädikat wie Boardsuche und Übersicht, `Sichtbarkeitsfilter`, aktive Boards, Superadmin alle nicht gelöschten) → `Voll`; sonst für `aufgabe.angelegt` → `OhneOrt`, für eine Zeile der Tabelle der Spaltenwechsel (Bewegen und Zugang, **jede** Zeile, auch der Anlegezugang, soweit er nicht gefaltet ist) → `Anonym`, für alles andere (`aufgabe.board-entfernt`, jede Feldänderung dieses Boards) → `Verborgen`. `Anonym` liefert genau `art` (fest `aufgabe.bewegt-anonym`), `zeitpunkt`, `nachgetragen`, `wer`, `ueber` — nie `board`, `von`, `nach`, Slug, Id, Spalte, und der Eintrag ist für Bewegen und Zugang **byte-gleich** (keine Unterscheidung). Sie wirkt in der Seitenabfrage **und** in `anzahl` (SQL-Prädikat), nie erst nach dem Lesen; der anonyme Eintrag **zählt** in `anzahl` und im Cursor, `Verborgen` nie.
5. **Quelle und Faltung.** Der Leser liegt in `Ereignisse/` (nur lesend; R4 „ein schreibendes Repository“ bleibt gewahrt), `UNION ALL` der beiden Tabellen je `AufgabeId`; die erste Zugangszeile je (Aufgabe, Board) auf dem Anlegeboard entfällt, wenn `aufgabe.angelegt` auf demselben Board steht (Festlegung 5 A). Sortierung `Zeitpunkt DESC, Nr DESC`; Seite = `TOP (limit + 1)` mit Schranke `(Zeitpunkt < z) OR (Zeitpunkt = z AND Nr < n)`.
6. **Feste Zahl Abfragen.** Sicht der Aufgabe (A00098-Weg), Zählung, Seite und die Auflösung der Verweise **je Art der Verweise eine Abfrage für die ganze Seite** (Personen, Spalten samt Boards, Klassen, Signale, Anwendungen): höchstens acht, gleich für 1, 50 und 100 Einträge; der Leser trägt `Lesemass` wie `KommentareLesen`.
7. **Größe.** Jede Antwort ist je Eintrag beschränkt: Titel ≤ 200 Zeichen (alt und neu), Labels ≤ 20 × 50, Teilaufgabentext ≤ 500, Fremdtext sonst nur Kennungen; die gelesene Zeile enthält für `aufgabe.beschreibung` und `aufgabe.commits` nie den Rohwert (`LEN` und `COUNT` in SQL). Obergrenze einer Seite ≈ 0,5 MB bei 100 Einträgen.
8. **Ausnahmeliste, Zeile 9.** Der Cursor (`nach`, `weiter`) enthält die Ereignisnummer: dieselbe Begründung wie Zeile 8 (`Eingang`) und Zeile 1 (Strom): globale Sequenz, Lücken zeigen nur Schreibaktivität anderswo; **Muss:** die Nummer steht in keinem anderen Feld (Differenztest nimmt genau `weiter` und `nach` aus). PO-Zeile: Frage 2, 2026-12-16 (ja, nur diese beiden Felder).
9. **Aufgabe archiviert, ohne Board, gelöscht.** Eine archivierte Aufgabe (ADR-0117, „bleibt lesbar“) hat einen Verlauf wie jede andere: die Sicht ist die des Direktwegs `GET /api/aufgaben/{guid}`; `aufgabe.archiviert` und `aufgabe.zurueckgeholt` tragen weder Lauf-Kennung noch Board (nach Eintrag in die Positivliste; bis dahin bloße Einträge). Eine endgültig gelöschte Aufgabe (I0112) ist nicht mehr lesbar (404, wie jeder Weg der Aufgabe); ihre Ereignisse bleiben in der Tabelle für Berichte und den Superadmin über die Datenbank.
10. **Live.** Das Modul meldet sich beim Strom (A00084) für `aufgabe.geaendert`, `aufgabe.bewegt` und `aufgabe.angelegt` **dieser** Aufgabe an; solange die Ansicht offen ist, liest sie auf eine Meldung die **erste** Seite neu (mehrere Meldungen während einer Lesung zu einer, wie `liestNochmal`); geladene ältere Seiten werden verworfen und mit „Ältere laden“ neu geholt. Ein Eintrag hat keine Kennung für den Browser.
11. **Protokoll.** Zeile `aufgabe.verlauf-gelesen` mit Aufgaben-Id, Benutzer, `anzahl` und `limit`, nie Titel, Namen oder Werte (Leitplanke 11); `Pfadfeld` bekommt `verlauf` in die Liste der Mengen einer Aufgabe.
12. **Beschreibung der Endpunkte.** Ein Weg, Zusammenfassung ≤ 170 Zeichen, Fehlercodes und Antwortform in `openapi.json`; der Bau meldet die gemessene Größe vorher → nachher (Erwartung Kurzform 13 029 → ≈ 13 150 B, Vollform 37 472 → ≈ 38 400 B); die Grenzen 24 576 B und 49 152 B werden **nie** angehoben.
13. **Body-Grenze**: nicht anwendbar — der Weg liest keinen Anfragekörper.
14. **Ausnahmeliste, Zeile 10 (anonyme Bewegung).** Der Eintrag `aufgabe.bewegt-anonym` eines nicht sichtbaren Boards ist die **einzige** Ausnahme der Liste mit Inhalt: Art, Zeitpunkt, Person (`wer`, `ueber`), Nachtrag. Er ist an Weg (`GET /api/aufgaben/{guid}/verlauf`, dieselbe Sichtfunktion für I0043) und Felder gebunden; der Differenztest nimmt genau diese Einträge aus (Anzahl und Reihenfolge) und prüft zugleich, dass in ihnen kein Marker, kein Board-, Spalten-, Slug- oder Id-Bezug steht und Bewegen und Zugang nicht zu unterscheiden sind; ein Feld mit Boardbezug in einem anonymen Eintrag oder ein Eintrag anderer Art (Feldänderung, `board-entfernt`) macht den Test rot. Ergänzung zu ADR-0089 Festlegung 6 (datierter Nachtrag dort), PO-Zeile Frage 1.

## Konsequenzen

**Positiv:**

- Keine Migration, kein Schreibweg ändert sich: der Verlauf ist ein reiner Leser über das, was ADR-0014 festhält.
- Der Leser ist die Grundlage für I0043 (Board-Folge der Spaltenwechsel): dieselbe Positivliste, dieselbe Sichtfunktion, anderer Schlüssel.
- Neue Ereignisarten späterer Karten tauchen nicht roh auf; sie kommen mit ihren Feldern in die Liste und ein Test zwingt dazu.

**Negativ / in Kauf zu nehmen:**

- Die anonyme Bewegung ist die erste Ausnahme der Sichtbarkeitsliste **mit Inhalt** (Dasein, Zeit, Person einer Bewegung auf einem verborgenen Board, Festlegung 14); der Differenztest bekommt eine zweite, benannte Ausnahme neben den Zahlen, und jede Erweiterung des anonymen Eintrags um ein Feld wäre ein Satzwechsel.
- Das Sortieren je Seite über alle Zeilen einer Aufgabe wächst linear mit ihrer Historie (Frage 2 A); Gegenmittel: Index `IX_AufgabeEreignis_Aufgabe_Zeit (AufgabeId, Zeitpunkt DESC, Nr DESC)` und ein gleicher auf `Spaltenwechsel` in einer Migration — die Schnittstelle bleibt.
- Das Fenster verliert beim Live-Nachlesen die geladenen älteren Seiten; für eine Spur, die selten lang ist, vertretbar.
- Der Wortlaut früherer Beschreibungsfassungen ist in der Oberfläche nicht lesbar.

**Durchsetzung** (Makro, Positivliste und Sicht):

- Architekturtest „jede Art, die ein Schreiber in `AufgabeEreignis` schreibt (Konstanten und `AufgabeFeldAnhaengenAsync`-Aufrufe), hat eine Zeile in der Positivliste oder steht in der benannten Liste ‚bewusst bloß‘“ (Mutant: neue Art ohne Zeile → rot).
- Sichtbarkeitstest S1–S6 (A00144) mit einer Aufgabe auf „Entwicklung“ und „Personal“: Marker in Titel (alt, neu), Teilaufgabentext, Kennungen; Differenz mit und ohne „Personal“ byte-gleich bis auf Zeile 9; Mutant „Prädikat in `anzahl` vergessen“ rot.
- Abtasttest: jede Art der Positivliste mit Werten, die einen Marker tragen, kommt nur als dort genanntes Feld in die Antwort (kein `schluessel`, kein Beschreibungstext, kein Hash).
- Zähler: `Lesemass.Abfragen` gleich für 1, 50, 100 Einträge; `gelieferteZeilen ≤ limit + 1` je Seite.

**Messung beim Bau** (kein Gate, im Bericht des Entwicklers): Aufgabe mit 10 000 Ereignissen (Testdaten), erste Seite, Seite 100: logische Lesezugriffe und Dauer; über 50 ms oder 5 000 logische Lesezugriffe → Reserve (Index) vor dem Weitergehen.

**Folgeaufgaben** (Planungsstoff, nicht von mir zu bauen):

- Anforderung I0113 mit Features: F-Lesen (Weg und Leser, Positivliste, Faltung, Sicht, Seiten), F-Ansicht (Modul, Liste, Seiten, Live, Zustände); Bubbles nach Flow-Design; Artboard D0011 „Verlauf“ vor der Ansicht.
- Eintrag der Zeile 9 in A00144 samt Ausnahmeliste (nach PO-Antwort, Frage 2), `Pfadfeld`, Wegliste.
- Berichtigung A00145 Zeile 12 und 85: „Verlauf hält den Wert“ stimmt für Fortschritt nicht (ADR-0067 Frage 3: keine Historienzeile).

## Pre-Mortem

Es ist ein Monat nach dem Bau. Der Verlauf ist gescheitert, weil …

1. **… eine neue Ereignisart roh in der Antwort stand** (Idempotenzschlüssel eines Agenten, ein Beschreibungstext, ein Hash). Früh-Indikator: der Abtasttest zählt ein Feld mehr als die Positivliste. Gegenmaßnahme im Entwurf: Positivliste statt Sperrliste (Festlegung 3), der Architekturtest über alle Arten.
2. **… eine Karte auf zwei Boards dem Betrachter ohne Recht mehr als die anonyme Bewegung des verborgenen verriet** (`anzahl` und Seite mit verschiedenen Prädikaten, oder ein Umweg über den Cursor, oder ein Board-, Spalten- oder Idbezug oder die Art „Zugang“ im anonymen Eintrag, oder eine Feldänderung oder `board-entfernt` des verborgenen Boards). Früh-Indikator: Differenztest S5 rot, `anzahl` ≠ Zahl der Einträge einer vollständigen Folge. Gegenmaßnahme: das eine SQL-Prädikat für Zählung und Seite (Festlegung 4), Mutant im Gate.
3. **… die Seite bei Karten mit langer Historie träge wurde** (Sortieren über alle Zeilen, mehr Ereignisarten, Agenten mit Reservierungen im Takt). Früh-Indikator: Messung beim Bau ab 5 000 logischen Lesezugriffen. Gegenmaßnahme: Reserve-Index (kein Schnittstellenwechsel), die Zahl der Abfragen ist fest.

## Fragen an den PO — beantwortet am 2026-12-16 (`AI-Team/po-entscheidungen.md`, Zeilen 579–585); die Empfehlung steht je Frage dahinter

1. **Antwort: B eng, nicht nach Empfehlung** (Wortlaut des Auftrags Zeile 392; nicht richtungsweisend). **Verborgene Boards im Verlauf**: strikt weglassen (A) oder anonym zeigen (B, Wortlaut des Auftrags) oder nur Marker (C)? **Empfehlung A**: zusätzlich zeigen lässt sich später, Zurücknehmen nach Veröffentlichung nicht; B verlangt eine Ausnahme der geschlossenen Liste mit Inhalt. Wählt der PO B, folgt eine neue ADR, die ADR-0089 Festlegung 6 ergänzt.
2. **Antwort: ja.** **Ereignisnummer im Cursor** als Zeile 9 der Ausnahmeliste (Zahl, keine Inhalte): ja? **Empfehlung ja**, dieselbe Begründung wie Zeile 8.
3. **Antwort: ja.** **Beschreibung nur als „geändert“ mit Länge** (nicht der Text)? **Empfehlung ja**; wer den Wortlaut braucht, bekommt später einen eigenen Weg (eigene Interaction), nicht diesen.
4. **Antwort: bindende Wortlaute** (Zustände, Zeilenform, Satz je Art; Nachtrag statt „nachgetragen von <Person> am <Zeit>“: Marke „nachgetragen“ mit „Geschrieben am <Zeit>“). **Wortlaute und Leerzustand** („Noch keine Einträge.“, „Ältere laden“, „nachgetragen von <Person> am <Zeit>“, „über Key von <Person>“): mit dem Artboard zur Freigabe; Empfehlung: die des gestalter.
5. **Antwort: nein** (Archivieren und Zurückholen stehen im Verlauf). **Kommentare und Fortschritt im Verlauf**: nein (eigene Ansicht, ADR-0067)? **Empfehlung nein.**

## Quellen / Bezüge

- Code: `Source/KanbanE.BL/Migrationen/0006_aufgabe.sql:57-117`, `Ereignisse/EreignisRepository.cs:150-330, 333, 625`, `Ereignisse/BenutzerverlaufRepository.cs`, `Aufgaben/Kommentare/Kommentarseitenwahl.cs`, `KommentareLesen.cs`, `Aufgaben/Aendern/Historienwerte.cs`, `Aufgaben/Aufgabenanlegeschritt.cs:32`, `KanbanE.Web/wwwroot/aufgabe-ansichten.js:23`, `KanbanE.BL.Tests/Architektur/ArchitekturTests.cs:93-111`
- Modell: A00026, A00098, A00100, A00120, A00122, A00144, A00145, A00175 (auf `karte/111`), A00179 (auf `karte/109`)
- ADR: 0014, 0022, 0048, 0049, 0067, 0072, 0073, 0074, 0089, 0097, 0117 (auf `karte/111`), 0120 (auf `karte/109`)
- Auftrag `Dokumentation/Auftrag/kanbanE-auftrag.md` Zeilen 40–55, 389–392; WBS I0113, I0043, I0041

## Nachtrag 2026-12-16 (Karte #113, Lauf 113-architekt-2)

Nachgezogen nach den PO-Zeilen 579–585 (Bericht 113-product-owner-1); die Entscheidung der Fragen 2 bis 5 und der Rest der Festlegungen gelten unverändert. Geändert gegenüber dem Stand des Laufs 113-architekt-1: Status Akzeptiert; Frage 1 **B eng** statt strikt (Optionstabelle, Entscheidung, „Akzeptierte Schwäche“, Festlegung 4 mit `Voll | OhneOrt | Anonym | Verborgen`, neue Festlegung 14 = Zeile 10, Negativ, Pre-Mortem 2); Festlegung 3 um die Positivliste von `teilaufgabe.ausgegliedert`, `aufgabe.ausgegliedert`, `aufgabe.archiviert`, `aufgabe.zurueckgeholt` ergänzt (beantwortet die offene Frage zur Gegenseite in A00180); Festlegung 8 verweist auf die PO-Zeile; Fragenabschnitt mit den Antworten. Nicht geändert: Optionen A der Fragen 2 bis 5, Kontext, Quellen. Mit dem Wortlaut „nachgetragen“ ändert sich Qualitätsszenario 4 (der Satz „nachgetragen von <Person> am <Schreibzeit>“ wird zur Marke „nachgetragen“ mit „Geschrieben am“, Person in der Zeile); das Szenario selbst (fachlicher Platz) bleibt.

## Nachtrag 2026-12-16 (Karte #113, Lauf 113-architekt-3) — Festlegung 4 nach Angriffsmatrix und PO-Zeilen 586–593

Nachgezogen nach der Angriffsmatrix I0113 (Lauf 113-security-reviewer-1, Befunde am Bestand E1–E8), den PO-Läufen 113-product-owner-2 und -3 und den PO-Zeilen 586–593. Der Text oben bleibt stehen; wo er von diesem Nachtrag abweicht (Festlegung 4: „jede Feldänderung dieses Boards“ → `Verborgen`; Konsequenzen: „Feldänderung als anonym“), gilt dieser Nachtrag. Die Entscheidung (Frage 1 B eng, 2 bis 5 A) ist unverändert.

**Festlegung 4, vollständige Regel von `Verlaufssicht.Beurteile(zeile, sichtbareBoards, istSuperadmin)`** (die eine Stelle; Mutant je Zeile der Tabelle):

| Zeile | Ergebnis | Beleg |
|---|---|---|
| Feldänderung (`AufgabeEreignis` mit `BoardId` NULL: Titel, Klasse, Labels, Fälligkeit, Beschreibung, Herkunft, Commits, Signal, Zuständige, Reservierung, Teilaufgaben, Ausgliedern, Archivieren) | `Voll` — **aufgabenweit**; wer die Aufgabe sieht, sieht ihre Feldänderungen auch aus der Zeit, in der sie nur auf einem für ihn verborgenen Board lag; Orte (Board, Spalte, Slug) bleiben geschützt | E1, PO-Zeile 589 (ersetzt „jede Feldänderung dieses Boards → `Verborgen`“; die Zeitscheibe je Platz ist verworfen) |
| `aufgabe.angelegt` | `OhneOrt` (Titel, Zuständige; kein `board`, kein `spalte`), solange ihr Board nicht sichtbar ist; sonst `Voll` | PO-Zeile 579, E1 |
| Spaltenwechsel (Bewegen und Zugang, jede Zeile, auch der nicht gefaltete Anlegezugang) auf einem nicht sichtbaren Board | `Anonym` | PO-Zeile 579 |
| `aufgabe.board-entfernt` auf einem nicht sichtbaren Board (heute schreibt es nur `BoardLoeschen`) | `Verborgen`, nie anonym; frühere Bewegungen auf dem gelöschten Board erscheinen danach für jeden, Superadmin eingeschlossen, anonym | E2, PO-Zeile 586 |
| **neue Art mit Board-Bezug (`BoardId` nicht NULL) und ohne Zeile in dieser Tabelle** | `Verborgen` (geschlossen: eine unbekannte Art mit Ort verrät nie etwas) | neu, Fehlerrichtung „weglassen“ |
| neue Art ohne Board-Bezug und ohne Zeile der Positivliste | `Voll`, aber nur Grundfelder (Festlegung 3) | Festlegung 3 |

- **Sichtbar** heißt für Board-Zeilen genau das Prädikat des Direktwegs `GET /api/aufgaben/{guid}` (`boards` der Aufgabe, `Aktiv`): ein **archiviertes** Board ist für jeden nicht sichtbar, Administrator und Superadmin eingeschlossen; seine Zugang- und Bewegungszeilen sind `Anonym`, nach dem Zurückholen wieder `Voll`; ein gelöschtes Board gilt für jeden als nicht sichtbar (E3, PO-Zeile 590).
- **Sicht zur Lesezeit** (E4, PO-Zeile 591): jeder Lesezugriff prüft Recht und Sicht frisch; Erteilen und Entziehen wirken rückwirkend auf die ganze Spur (`Voll` ↔ `Anonym`), auch zwischen zwei Seiten (der Cursor bleibt gültig, weil er nur eine Schranke ist). Ein Zeitscheiben-Recht gibt es nicht.
- **`anzahl` ist die Gesamtzahl** (E5, PO-Zeile 592): auf jeder Seite gleich, unabhängig von `nach` und `limit`; gezählt werden `Voll`, `OhneOrt` und `Anonym`, nie `Verborgen`, nie der gefaltete Anlegezugang; bei einer Schranke ohne Treffer ist `eintraege` leer und `weiter` `null`. Zählung und Seite stehen im **selben** SQL-Prädikat (V1).
- **Festlegung 1, Fehler und Reihenfolge** (E6, PO-Zeile 593): `verlauf.ungueltig` (400) gilt für `limit` außerhalb 1–100 oder nicht kanonisch (`+5`, `05`, `5.0`, Nicht-ASCII-Ziffern, Leerraum, leer), doppelte, unbekannte und anders geschriebene Felder und ein `nach`, das nicht die **kanonische** Form `<Ticks>.<Nr>` hat (ASCII-Ziffern, keine führenden Nullen, kein Vorzeichen, Zeit außerhalb des darstellbaren Bereichs, Leerraum, leer); nie 500. Der Weg trennt (anders als `GET /api/aufgaben`) nicht zwischen Limit- und Filterfehler. Reihenfolge fest: 401 → `400 aufgabe.ungueltig` → `400 verlauf.ungueltig` → 404 → 200; unbekannte und unsichtbare Aufgabe sind byte-gleich.
- **Route**: `GET /api/aufgaben/{guid}/verlauf` hat dieselbe Form wie der Direktweg `{kreis}/{nummer}` und fällt heute **in diesen** (400 `aufgabe.ungueltig`, geprobt in der Matrix), weil es den Weg noch nicht gibt. Der Bau registriert ihn mit dem festen Segment `verlauf` wie `kommentare` (Muster `Kommentarendpunkt`), so dass er dem Direktweg vorgeht und ein Kreis namens `verlauf` oder `kommentare` lesbar bleibt (Probe A8: `entwicklung/1`, `<guid>/verlauf`, `<guid>/kommentare`, `verlauf/1`).
- **Positivliste, Ausgliedern** (E8, PO-Zeile 588): die Aufgabennummer der neuen Aufgabe steht als **eigenes Feld** `neueAufgabeNummer` (Text in der Anzeigeform des Betrachters, `entwicklung#2`) neben `neueAufgabeId`; beide sind unter derselben einen Sichtprüfung je Seite entweder gesetzt oder beide `null` (nicht sichtbar, gelöscht, archiviert ohne Sicht, ohne Board; nicht von „nicht vorhanden“ zu unterscheiden); die rohe Id erscheint nie im Satz. **Nie hinaus** (Rohwert-Felder der Zeilen): `schluessel` (Idempotenzschlüssel `key` bei `aufgabe.angelegt`), `quelleAufgabeId`, `teilaufgabeId`, `boardId`, `spalteId`, `nach`/`version`/`erledigt` der Teilaufgabe, der Beschreibungstext.
- **Festlegung 12, Größe der Endpunktbeschreibung**: Kurzform ≤ 24 576 B, Vollform ≤ 49 152 B; die Grenzen werden **nie angehoben**; der Bau meldet die gemessene Größe vorher → nachher, und überschreitet der Zuwachs die Grenze, wird die Beschreibung gekürzt, nicht die Grenze verschoben.

**Benannte Schwäche (Restrisiko, PO-Zeile 589)**: wurde der Titel einer Aufgabe auf einem verborgenen Board aussagekräftig geschrieben und später umbenannt, sieht ein später Berechtigter den früheren Titel (und andere frühere Feldwerte, z. B. Labels und Teilaufgabentexte). Das ist dieselbe Lage wie bei Kommentaren und beim Anlegen-Eintrag (der Titel steht schon). Gegenmittel nur mit Schema (Zeitscheibe je Platz) und als Satzwechsel im Auftrag, nicht in dieser Karte; Umkehr ist billig, weil die Sicht zur Lesezeit gerechnet wird und kein Datenformat betroffen ist. Der Differenztest nimmt davon nichts aus: für Feldänderungen gibt es keine Ausnahme der Liste (Zeile 10 bleibt die einzige mit Inhalt).

**Durchsetzung (ergänzt)**: Mutanten „`BoardId` NULL → anonym/verborgen“ und „neue Art mit Ort → `Voll`“ rot; Sichtbarkeitstest mit archiviertem und gelöschtem Board; Reihenfolge-Probe 401 → 400 → 400 → 404 → 200 mit byte-gleichem 404; Probe A8 der Route.
