# ADR-0056: Teilaufgabe ausgliedern — ein Weg an der Teilaufgabe, Anlegen und Entfernen in einer Transaktion, Rechte am Zielboard, Rückverweis per Primärschlüssel, ohne Rückgängig

**Status**: Vorgeschlagen (bis die PO-Fragen 1–5 beantwortet sind und ADR-0055 mit dem Kern von #211 auf `main` steht; bis zur Antwort gilt die Empfehlung)
**Datum**: 2026-12-05
**Entscheider**: Claude (autonom, architekt, Auftrag Director, Karte #234)
**Kontext-Anforderung**: — (Karte #234 „Teilaufgabe als eigene Aufgabe ausgliedern“, Betreiber-Auftrag 2026-12-04; R00051 Teilaufgaben, ADR-0048 Festlegungen 3, 4, 7, 8, ADR-0049, ADR-0055 auf Zweig `karte/233`, Angriffsmatrix-I0104)
**Erprobt durch**: — (kein Build im Auftrag; die Wartefolge der Sperren und die Atomarität sind als Abnahme-Proben P2, P3 und P11 beschrieben)

## Kontext

Bestand (am Code gelesen, `main` f9ec06b2):

- **Teilaufgaben** sind eine eigene Ressource der Aufgabe (`dbo.AufgabeTeilaufgabe`, höchstens 100, Text 1 Zeile bis 500 Codepunkte, eigene Kennung und `Version`). Alle Wege laufen durch `Teilaufgabentransaktion`: Sperre der Aufgabe (`SperreStandAsync`) vor jedem Lesen, dann Sichtbarkeit vor Recht an einer Stelle (`Aenderungsentscheidung`, Recht = `bearbeiten` auf mindestens einem sichtbaren Board der Aufgabe, ADR-0048 Entscheidung 8-A), dann der Weg; 409 `teilaufgabe.veraltet`, 404 `teilaufgabe.nicht-gefunden`; nach dem Commit eine Meldung `aufgabe.geaendert` je Board (`Teilaufgabentransaktion.cs`). Ein Weg zum Entfernen existiert nicht (DELETE → 405); ADR-0055 (Zweig `karte/233`, Vorgeschlagen) legt ihn als Mengenoperation fest, mit `teilaufgabe.entfernt` (Kennung, Text, Haken, Version, Stelle, Vorgänger) und Wiederherstellen aus dieser Zeile.
- **Aufgabe anlegen** (`AufgabeAnlegen`): Board über `RechteRepository.FindeSichtbaresAsync` (Recht `bearbeiten` am Board, nicht an der Spalte), Spalte oder erste Spalte (`LiesAnlageortAsync`), dann in einer Transaktion Aufgabe, Platz oben, Ereignis `aufgabe.angelegt`, Zugang, Nummer zuletzt (Zähler bleibt kurz gesperrt); nach dem Commit eine Meldung `aufgabe.angelegt` für das Board. Titel 1–200 Codepunkte (`Titelregel`).
- **Herkunft** (I0108, A00099) ist das Paar `(Anwendung aus dem Register, Verweis ≤ 100 Codepunkte ohne Leerraum)`; der Verweis ist ein Text, den kanbanE nie auflöst (`Aufgabenherkunftspruefung`, `Aufgabenherkunftspfad`); je Aufgabe höchstens 20. Sie belegt, woher eine Aufgabe von außen kam.
- **Aufgabe** trägt Klasse (`KlasseId`), Labels (`AufgabeLabel`), Beschreibung (`AufgabeBeschreibung`), Zuständige (`AufgabeZustaendige` per `PersonId`), `Version`; je geändertem Feld eine Zeile `AufgabeEreignis` (ADR-0048 Festlegung 7, Szenario 4). Es gibt keinen Weg, eine Aufgabe zu löschen oder zu archivieren.
- **Strom**: `aufgabe.angelegt` und `aufgabe.geaendert` sind bekannte Arten (`EreignisstromEndpunkt.BildeMeldung`); die Boardsicht liest bei `aufgabe.geaendert` die Spalte der gezeigten Karte nach (`board-sicht.js` `beiAufgabenaenderung`), auf `aufgabe.angelegt` reagiert sie bis I0070 nicht.
- **Betreiber-Auftrag** (Kartenkommentar): aus dem Aufgabenfenster eine Teilaufgabe als neue Aufgabe auf demselben Board ausgliedern, der Text wird Titel; die Teilaufgabe verschwindet oder verweist auf die neue Aufgabe; Rechte nur für Mitglieder; zwei Schreibvorgänge atomar.

Qualitätsszenarien:

1. **Kein Halbstand** — Bricht das Ausgliedern an irgendeiner Stelle ab (Haken, Verbindung, Zeitüberschreitung), gibt es entweder die neue Aufgabe und keine Teilaufgabe oder umgekehrt keines von beiden; nie beides, nie nichts. Eine Wiederholung nach einem Abbruch erzeugt keine zweite Aufgabe.
2. **Rechte an einer Stelle** — Wer die Quelle nicht sehen darf, erfährt nichts über sie, ihre Teilaufgaben oder fremde Boards; wer auf dem Zielboard nichts anlegen darf, kann auch nichts entfernen lassen.
3. **Kein stiller Textverlust** — Der volle Text der Teilaufgabe steht nach dem Ausgliedern in der neuen Aufgabe (Titel und Rest) und im Verlauf der Quelle.
4. **Live** — Jede offene Sicht der Quelle und des Zielboards erfährt die Änderung mit höchstens einer Meldung je Art und Board; ein Ausgliedern löst keine Meldungsflut aus.
5. **Nachvollziehbar** — Von der neuen Aufgabe führt ein Verweis zur Quelle, von der Quelle ein Verlaufseintrag zur neuen Aufgabe; beide per Primärschlüssel (ADR-0049), nie über Kürzel oder Titel.

## Optionen

### Entscheidung 1: Form des Weges

**A: Ein Weg an der Teilaufgabe: `POST /api/aufgaben/{guid}/teilaufgaben/{id}/ausgliedern` mit `{board, version, spalte?}`; ein Interactor `TeilaufgabeAusgliedern` in einer Transaktion.** Vorteile: Szenario 1 gilt durch die Transaktion; die Version der Teilaufgabe schützt den Text, der zum Titel wird; Rechte, Sperre und Reihenfolge der Prüfungen entstehen einmal (Szenario 2); passt zu den Wegen an der Teilaufgabe. Schwäche: ein dritter Schreibweg, der in zwei Topic-Komponenten greift (`Teilaufgaben` und das Anlegen der Aufgabe).
**B: `POST /api/aufgaben` bekommt ein Feld `ausgliederung: {aufgabe, teilaufgabe, version}`.** Vorteil: ein Weg zum Anlegen. Schwäche: der Anlegeweg (Board-Recht zuerst) und der Teilaufgaben-Weg (Sichtbarkeit der Quelle zuerst) haben verschiedene Prüfreihenfolgen; das Feld macht aus einem einfachen Weg einen mit zwei Wahrheiten über Rechte und kann die Quelle als Orakel benutzen (Matrix F0020 F3).
**C: Zwei Aufrufe der Oberfläche (`POST /api/aufgaben`, dann `DELETE …/teilaufgaben/{id}`).** Vorteil: keine neue Server-Logik. Schwäche: bricht der zweite Aufruf, gibt es die Teilaufgabe doppelt; bricht der erste nach Serverstart ab, hat man eine neue Aufgabe ohne Spur; verletzt Szenario 1 und das Gebot des Betreibers („atomar“).
**D: Ausgliedern als Auftrag mit Wiederaufnahme (Outbox, Zustand `ausgliedernd` an der Teilaufgabe).** Vorteil: überlebt jeden Abbruch. Schwäche: neuer Zustand in Schema, Lesewert und Oberfläche für ein Ergebnis, das eine einzige Datenbanktransaktion ohnehin liefert.

### Entscheidung 2: Rechte

**A: Ein Zielboard, das ein sichtbares Board der Quelle sein muss; Recht `bearbeiten` auf diesem Board; geprüft in der Reihenfolge Quelle sichtbar → Zielboard unter den sichtbaren Plätzen der Quelle → Recht am Zielboard → Spalte → Teilaufgabe → Version.** Vorteile: eine Prüfung deckt beides — „Anlegen auf dem Board“ (Bestand: Recht hängt am Board, nie an der Spalte) und „Teilaufgabe der Quelle ändern“ (Recht auf mindestens einem Board der Aufgabe, ADR-0048 8-A), denn das Zielboard ist ein Board der Quelle; `404 board.nicht-gefunden` ist für unbekannt, unsichtbar und „kein Board der Quelle“ byte-gleich; Recht vor Wert. Schwäche: ein Bearbeiter von „A“ kann nicht nach „B“ ausgliedern, wo er nur eingeladen ist, auch wenn die Quelle auf beiden liegt (er wählt dann „A“).
**B: Wie Anlegen (Board zuerst, Recht am Board) und danach die Prüfung der Quelle.** Vorteil: der Anlegeweg bleibt wörtlich. Schwäche: ein Außenstehender kann mit einem Board seiner Wahl und beliebigen Kennungen die Quelle abtasten, bevor die Sichtbarkeit zählt.
**C: Beliebiges bearbeitbares Board der Instanz als Ziel.** Vorteil: auch „ausgliedern in ein anderes Board“. Schwäche: der Auftrag nennt „demselben Board“; ein Teil verlässt die Rechtegrenze der Quelle; zusätzliche Quelle-Sichtbarkeit an Zielboard-Lesern (siehe Entscheidung 4).

### Entscheidung 3: Was bleibt an der Quelle

**A: Die Teilaufgabe verschwindet; Spur ist der Verlauf (`teilaufgabe.entfernt` mit `neueAufgabeId`) und der Hinweis im Fenster mit Verweis auf die neue Aufgabe.** Vorteile: genau der Kern von ADR-0055 (Entfernen als Schritt, Nummerierung 1…n, Zähler n/m ohne eine Sonderzeile); keine neue Form in Liste, Ordnen, Ausblenden und Sammeln; der Verlauf trägt den vollen Text (Szenario 3). Schwäche: wer später nur die Teilaufgabenliste liest, sieht keine Spur; die Spur braucht den Verlauf (I0113) oder den Hinweis.
**B: Die Teilaufgabe bleibt als Verweiszeile (erledigt, Text, Link auf die neue Aufgabe).** Vorteil: die Liste zeigt dauerhaft, wohin es ging. Schwäche: eine zweite Sorte Zeile in allen Wegen der Teilaufgaben (Haken, Ordnen, Zähler, Sammeln, Wiederherstellen, Grenze 100), Schema und Lesewert ändern sich; ein Zustand, den der Betreiber nicht verlangt hat („verschwindet oder verweist“).
**C: Der Haken wird gesetzt, der Text bleibt.** Vorteil: keine neue Form. Schwäche: zählt als „erledigt“ ohne zu sein; die Liste lügt.

### Entscheidung 4: Rückverweis der neuen Aufgabe

**A: Eigene Tabelle `dbo.AufgabeAusgliederung (AufgabeId PK/FK, QuelleAufgabeId FK, TeilaufgabeId, BenutzerId FK, Zeitpunkt)`; die Leseantwort der neuen Aufgabe nennt `ausgegliedertAus: {id, nummer, titel} | null`, nur wenn der Leser die Quelle sehen darf; sonst fehlt das Feld (byte-gleich zu „nicht ausgegliedert“).** Vorteile: ein Verweis per Primärschlüssel, auflösbar und für „aus welcher Aufgabe kam das?“ abfragbar; Titel und Nummer der Quelle folgen ihrer Umbenennung (ADR-0049); die Sichtbarkeit der Quelle ist die der Quelle, nicht die der Kopie. Schwäche: ein Schema mehr (eine Zeile je Aufgabe, höchstens eine); Lesewert, Lesetest und Angriffsmatrix wachsen; sollte es später Löschen geben, braucht der Fremdschlüssel eine Regel (heute gibt es keinen Löschweg).
**B: Herkunft nutzen (`(Anwendung kanbane, Verweis <Nummer>)`).** Vorteil: kein Schema, die Oberfläche der Herkunft steht. Schwäche: die Herkunft ist ein Beleg aus einer **anderen** Anwendung, den kanbanE nie auflöst; sie verlangt einen Registereintrag der Instanz selbst (vom Superadmin gepflegt, änderbares Kürzel); der Verweis wäre Text auf eine Nummer, kein Primärschlüssel — verletzt ADR-0049 und das Muster, auf das #108 sich stützt (Verweis ohne Auflösung). Ein Mensch könnte ihn im Fenster entfernen.
**C: Nur im Verlauf (`aufgabe.ausgegliedert` und `teilaufgabe.entfernt` mit Kennungen).** Vorteil: kein Schema. Schwäche: der Verlauf (I0113) ist nicht gebaut; die Oberfläche hat keinen Rückverweis, den sie ohne Verlaufsansicht zeigen könnte.

### Entscheidung 5: Inhalt der neuen Aufgabe

**A: Titel = Text; ist der Text länger als 200 Codepunkte, wird der Titel auf 199 Codepunkte gekürzt (ohne Rand-Leerraum) plus „…“ und die Beschreibung der neuen Aufgabe ist der volle Text. Klasse (Verweis) und Labels der Quelle werden übernommen, Zuständige, Signale, Herkunft, Fälligkeit, Beschreibung, Kommentare nicht.** Vorteile: nie ein Fehler wegen der Länge (Text 500, Titel 200), nie ein Textverlust (Szenario 3); Thema (Klasse, Labels) reist mit, Verantwortung (Zuständige) wird neu vergeben; kein Wert kommt vom Client, also keine neue Eingabefläche. Schwäche: eine Teilaufgabe über 200 Zeichen erzeugt eine Aufgabe mit Beschreibung ohne Zutun des Menschen; „Labels der Quelle“ ist eine Annahme über den Wunsch (PO-Frage 2).
**B: Nur Titel (und Rest als Beschreibung).** Vorteil: kleinster Schreibweg. Schwäche: der Mensch klassiert und etikettiert jede ausgegliederte Aufgabe von Hand.
**C: Alles übernehmen einschließlich Zuständige.** Vorteil: die Kopie ist sofort „vollständig“. Schwäche: Personen werden ungefragt zuständig (stillgelegte Zuständige sind ein Fehlerfall, `zustaendige.stillgelegt`), und eine Teilaufgabe, die jemand anderem gehört, bleibt bei der Quelle-Besetzung hängen.
**D: Titel bei Überlänge ablehnen (400 `titel.zu-lang`).** Vorteil: keine Magie. Schwäche: der Betreiber muss die Teilaufgabe erst von Hand kürzen — die Funktion ist dann für lange Teilaufgaben, die sie am meisten brauchen, nutzlos.

### Entscheidung 6: Zielspalte und Platz

**A: Wie beim Anlegen: ohne `spalte` die erste Spalte des Zielboards, Platz oben; mit `spalte` (Ganzzahl) diese, wenn sie zum Zielboard gehört.** Vorteil: dieselbe Regel und derselbe Code wie `POST /api/aufgaben` (`LiesAnlageortAsync`, `PlatziereObenAsync`); nichts Neues zu lernen; die Oberfläche kann später eine Spalte anbieten, ohne den Weg zu ändern. Schwäche: bei einem Board mit begrenzter erster Spalte (falls es WIP-Grenzen gäbe) landet die Aufgabe dort; heute gibt es keine.
**B: Spalte der Quelle auf dem Zielboard.** Vorteil: das Neue steht neben der Quelle. Schwäche: die Quelle ist oft „in Arbeit“; ausgegliedert wird meist, was noch nicht angefangen ist.
**C: Immer eine Auswahl im Fenster.** Vorteil: der Mensch entscheidet. Schwäche: ein zusätzlicher Schritt bei jeder Ausgliederung; bis zu einem Artboard nicht definiert.

### Entscheidung 7: Rückgängig

**A: Kein Rückgängig in dieser Karte.** Vorteil: es gibt keinen Weg, eine Aufgabe zu entfernen; ein „Rückgängig“ müsste eine Aufgabe mit Nummer, Platz und Historie löschen (Hartlöschen verbraucht oder lückt die Nummer, Sperre auf dem Zähler); eine Prüfung „noch unberührt“ wüchse mit jedem Feld. Schwäche: ein Fehlklick hinterlässt eine Aufgabe, die der Mensch von Hand ablegt.
**B: Rückgängig als eigener Weg: neue Aufgabe löschen (nur solange unberührt) und die Teilaufgabe über ADR-0055 wiederherstellen.** Vorteil: wie beim Entfernen. Schwäche: braucht „Aufgabe löschen“ (nicht im Modell, eigene Sicherheitsfläche) und die „unberührt“-Regel.
**C: Wiederherstellen aus ADR-0055 allein.** Vorteil: Code ist da. Schwäche: die Teilaufgabe kehrt zurück, die neue Aufgabe bleibt — ein Duplikat, das niemand erwartet; deshalb nicht erlaubt (Festlegung 7).

### Entscheidung 8: Meldungen

**A: Nach dem Commit je Board der Quelle genau eine Meldung `aufgabe.geaendert` (Kennung der Quelle) und für das Zielboard genau eine `aufgabe.angelegt` (Kennung der neuen Aufgabe, Spalte).** Vorteil: jede Art behält ihre Bedeutung und ihren Leser (das Fenster der Quelle liest nach, die Boardsicht kennt „angelegt“ und liest mit I0070 die Spalte); keine neue Art, keine Änderung am Strom. Schwäche: auf dem Zielboard kommen zwei Weckrufe (verschiedener Art) — „höchstens ein Weckruf je Board“ wäre wörtlich nur zu erreichen, wenn die Boardsicht bei `aufgabe.geaendert` auch eine unbekannte Aufgabe lesen dürfte.
**B: Nur `aufgabe.geaendert` der Quelle.** Vorteil: ein Weckruf je Board. Schwäche: die neue Karte erscheint in anderen Sichten nicht; die Quelle meldet etwas, das die Karte der Quelle nicht betrifft.
**C: Eine neue Art `aufgabe.ausgegliedert`.** Vorteil: ein Weckruf mit beiden Kennungen. Schwäche: Strom und alle Leser lernen eine Art; die Leser tun trotzdem dasselbe wie bei A.

## Entscheidung

1-A, 2-A, 3-A, 4-A, 5-A, 6-A, 7-A, 8-A. Festlegungen:

1. **Weg.** `POST /api/aufgaben/{guid}/teilaufgaben/{id}/ausgliedern`, Körper `{"board": "<slug>", "version": <int ≥ 1>, "spalte": <int>?}`; `version` ist Pflicht (der Weg ist nicht umkehrbar); nur mit Sitzung (kein `.AuchMitKey()` bis I0031, kein `.AuchBeiPasswortpflicht()`); Antwort `201` mit der Antwort von `POST /api/aufgaben` (Aufgabe, Nummer, Board, Spalte) und `Cache-Control: no-store`. Statuscodes: `400 aufgabe.ungueltig | teilaufgabe.kennung-ungueltig | anfrage.ungueltig | board.fehlt | version.ungueltig | spalte.ungueltig`, `401`, `403 recht.fehlt`, `404 aufgabe.nicht-gefunden | board.nicht-gefunden | teilaufgabe.nicht-gefunden`, `408 anfrage.zu-langsam`, `409 teilaufgabe.veraltet`, `413 anfrage.zu-gross`, `415 anfrage.kein-json`. Die Karte nennt 412 für veraltet; der Bestand an Teilaufgaben nutzt 409 (412 gilt nur für If-Match beim Anwendungskürzel).
2. **Body-Grenze.** Wirksame Grenze vor dem Puffern: 1 KiB (benannte Konstante am Endpunkt, nicht der Helfer-Vorgabewert 16 KiB und nicht die 16 KiB der Teilaufgabenwege; der Körper enthält nur Slug, Version und Spalte). Darüber `413 anfrage.zu-gross` mit geschlossener Verbindung bei HTTP/1.1; Probe mit `Content-Length` und `chunked`. Reihenfolge wie `Teilaufgabenendpunkt`: Aufgabenform vor Teilaufgabenform vor Inhaltstyp vor Größe vor gültigem Unicode vor Form, alles vor der Datenbank.
3. **Eine Transaktion, eine Sperre, eine Prüfstelle.** Der Interactor `TeilaufgabeAusgliedern` (neue Komponente `KanbanE.BL/Aufgaben/Ausgliedern`) öffnet eine Transaktion und führt in dieser Reihenfolge aus: (a) Sperre der Quelle (`SperreStandAsync`); (b) Sichtbarkeit der Quelle (404 `aufgabe.nicht-gefunden`); (c) das Zielboard unter den sichtbaren Plätzen der Quelle (sonst 404 `board.nicht-gefunden`, byte-gleich für alle drei Gründe); (d) Recht `bearbeiten` am Zielboard (403 `recht.fehlt`); (e) Spalte gehört zum Zielboard (400 `spalte.ungueltig`); (f) die Teilaufgabe gehört dieser Aufgabe (404 `teilaufgabe.nicht-gefunden`, byte-gleich für unbekannt und fremd); (g) `version` stimmt (409 `teilaufgabe.veraltet`); (h) neue Aufgabe anlegen (Festlegung 4); (i) Teilaufgabe entfernen (Festlegung 5); (j) Commit. Recht vor Wert und Sichtbarkeit vor Recht an **einer** Stelle (Matrix F0020 F3, I0101 F1). Kein Teil der Schritte (h), (i) öffnet eine eigene Verbindung oder prüft Rechte noch einmal.
4. **Anlegen als Schritt.** Der Schreibkern aus `AufgabeAnlegen.SpeichereAsync` (Einfügen, Platz oben, `aufgabe.angelegt`, Zugang, Nummer zuletzt) wird ein Schritt im Topic `Aufgaben`, der eine `SqlTransaktion` nimmt; `AufgabeAnlegen` ruft ihn weiter mit einer eigenen Transaktion. Die Nummer bleibt der letzte Schreibvorgang der Transaktion, nach dem Entfernen. Dazu schreibt der Interactor je übernommenem Feld die Zeile des Änderungsweges (`aufgabe.klasse`, `aufgabe.labels`, `aufgabe.beschreibung`, Vorgänger `NULL`), die Zeile `AufgabeAusgliederung` und die Zeile `aufgabe.ausgegliedert` (Wert `{quelleAufgabeId, teilaufgabeId}`) auf der neuen Aufgabe. Die neue Aufgabe beginnt mit `Version 1`.
5. **Entfernen als Schritt.** Der Entfernen-Kern von #211 (ADR-0055 Entscheidung 2) liefert einen Schritt ohne eigene Sperre und ohne eigene Rechteprüfung, der eine `SqlTransaktion`, die Zeile der Teilaufgabe und optional `neueAufgabeId` nimmt; er löscht, nummeriert 1…n neu und schreibt `teilaufgabe.entfernt` mit den Feldern von ADR-0055 und `neueAufgabeId`. Die Zeile `teilaufgabe.entfernt` mit `neueAufgabeId` bleibt für `POST …/teilaufgaben` eine **vergebene Kennung** (ADR-0055) und ist für `…/wiederherstellen` **nicht wiederherstellbar**: `409 teilaufgabe.ausgegliedert`, nichts geschrieben. Stand und „zuletzt geändert“ der Quelle bleiben (ADR-0048 Festlegung 4).
6. **Übernahme.** Titel = Text, ist er länger als 200 Codepunkte: erste 199 Codepunkte ohne Rand-Leerraum plus „…“ (nie ein Ersatzpaar getrennt) und Beschreibung = voller Text; sonst keine Beschreibung. Der Text läuft vor dem Schreiben noch einmal durch `Titelregel` bzw. die Beschreibungsregel (ein später verschärfter Altbestand ergibt `400 teilaufgabe.ungueltig`, nichts geschrieben). Klasse (`KlasseId`) und Labels werden unter der Sperre der Quelle gelesen und kopiert; Zuständige, Signale, Herkunft, Fälligkeit, Kommentare, Zeiten nicht. Kein Wert kommt vom Client außer Zielboard, Version und Spalte.
7. **Rückverweis.** `dbo.AufgabeAusgliederung (AufgabeId UNIQUEIDENTIFIER PK, QuelleAufgabeId UNIQUEIDENTIFIER NOT NULL, TeilaufgabeId UNIQUEIDENTIFIER NOT NULL, BenutzerId INT NOT NULL, Zeitpunkt DATETIMEOFFSET NOT NULL)`, Fremdschlüssel auf `Aufgabe.Id` und `Benutzer.Id` (Schemaregel ADR-0049), Index auf `QuelleAufgabeId`; die Teilaufgabenkennung ist kein Fremdschlüssel (die Zeile verschwindet). Eigentum der neuen Komponente `Ausgliedern`; `GET /api/aufgaben/{guid}` ([A00098](../Architektur/A00098-aufgabe-lesen.md)) liefert `ausgegliedertAus: {id, nummer: {kreis, nummer, anzeige}, titel}`, nur wenn der Leser die Quelle sehen darf (Superadmin immer), sonst fehlt das Feld; `Lesen` besitzt dafür einen eigenen Lesewert und nennt keinen Typ aus `Ausgliedern` (Richtung `Ausgliedern` → `Lesen`, ADR-0054, R6). Die Migration nimmt die nächste freie Nummer zum Bauzeitpunkt über alle Zweige.
8. **Ereignisse.** Quelle: `teilaufgabe.entfernt` (ADR-0055) mit `neueAufgabeId`; neue Aufgabe: `aufgabe.angelegt`, `aufgabe.ausgegliedert`, je übernommenes Feld die Zeile des Änderungsweges. Alle Werte nur Kennungen, Zahlen und Text (Abtasttest ADR-0049 Festlegung 5). Meldungen nach dem Commit: je Board der Quelle eine `aufgabe.geaendert`, für das Zielboard eine `aufgabe.angelegt`; Insgesamt höchstens „Zahl der Boards der Quelle + 1“ Meldungen je Ausgliedern.
9. **Fenster.** Je Teilaufgabenzeile ein Eintrag „Als Aufgabe ausgliedern“ (nur mit Bearbeitungsrecht und nur an der Adresse eines Boards der Aufgabe, im Zeilenmenü, nicht neben dem Haken), ohne Rückfrage; danach der eine Hinweis des Abschnitts (ersetzt den vorigen): „Ausgegliedert als #<anzeige> <Titel>“ mit Verweis `#/board/<slug>/aufgabe/<guid>` und „Hinweis schließen“, ohne „Rückgängig“; die Zeile verschwindet, Fokus wie beim Entfernen auf die nächste Zeile (nie `BODY`), die Boardsicht liest die Zielspalte nach wie nach „Neue Aufgabe“. Bei 409 liest die Oberfläche nach und zeigt den neuen Stand der Teilaufgabe ohne Rückfrage. Die neue Aufgabe zeigt „Ausgegliedert aus #<anzeige>“ mit Verweis, wenn `ausgegliedertAus` da ist. Das Artboard (Zeilenmenü, Hinweis, Zustand „Rückverweis“) ergänzt der gestalter im Dialog D0011.
10. **Protokoll.** `teilaufgabe.ausgegliedert aufgabeId teilaufgabeId neueAufgabeId boardId benutzerId` und `teilaufgabe.abgewiesen grund=…`, nie Text oder Titel (Leitplanke 11).
11. **Reihenfolge.** Der Kern von #211 (Entfernen-Schritt mit `SqlTransaktion`, `teilaufgabe.entfernt` mit optionaler `neueAufgabeId`, die Weigerung beim Wiederherstellen) steht vor dem Weg dieser Karte auf `main`; Anlegen als Schritt, Tabelle und Lesewert sind davon unabhängig und können vorher gebaut werden.

## Begründung

Was überwiegt: der Betreiber will einen Klick, der aus einer Zeile eine Aufgabe macht, und er will, dass dabei nichts halb geschieht. Eine einzige Transaktion an der Teilaufgabe erfüllt das ohne neuen Zustand; die Prüfreihenfolge der Teilaufgabenwege, ergänzt um das Zielboard als drittes Glied, hält die Quelle als Orakel zu. Der Rückverweis per Primärschlüssel kostet eine kleine Tabelle und liefert ein auflösbares „woher“, das die Herkunft (Beleg einer fremden Anwendung) nicht liefern kann.

Was ich bewusst in Kauf nehme:

- Es gibt kein Rückgängig; ein Fehlklick hinterlässt eine Aufgabe, die der Mensch von Hand ablegt, bis es „Aufgabe löschen“ gibt (PO-Frage 4).
- Der volle Text einer überlangen Teilaufgabe steht in Verlauf und Beschreibung doppelt.
- Auf dem Zielboard kommen zwei Weckrufe verschiedener Art; die Boardsicht reagiert auf `aufgabe.angelegt` erst mit I0070.
- Die Quelle zeigt nach dem Ausgliedern nur Hinweis und Verlauf, keine dauerhafte Verweiszeile (PO-Frage 5).
- #234 baut erst nach dem Kern von #211; wählt der Betreiber eine andere Reihenfolge, baut #234 den Entfernen-Schritt und #211 geht darauf auf (Doppelbau-Risiko).

## Konsequenzen

- Neue Bausteine: [A00104 Teilaufgabe ausgliedern](../Architektur/A00104-teilaufgabe-ausgliedern.md); geändert: [A00100](../Architektur/A00100-aufgabenfenster-der-oberflaeche.md), [A00031](../Architektur/A00031-aufgaben.md) (Kinder); beim Merge nach `karte/233` kommt in A00103 (Zweig `karte/233`) die Zeile „Schritt für #234“ und in ADR-0055 der Verweis auf diese ADR.
- **Schema**: eine Migration `AufgabeAusgliederung`; keine Änderung an `AufgabeTeilaufgabe`.
- **Ereignisstrom**: keine neue Art.
- **Sicherheit**: Label `sicherheit` ja (siehe Übergabe): neuer zerstörender Schreibweg mit Kennungen und einem Board-Slug im Körper an der Grenze Quelle/Zielboard; zwei Schreibvorgänge in einer Transaktion; ein Lesewert, der von der Sichtbarkeit einer anderen Aufgabe abhängt. Angriffsmatrix durch den security-reviewer vor dem Bau.
- **Durchsetzung**: (a) Integrationstest „Haken wirft nach dem Anlegen, vor dem Entfernen“ → Ausgangsstand, keine Zeile `AufgabeAusgliederung`, kein Ereignis, die nächste Nummer ohne Lücke; Positivkontrolle ohne Haken; (b) Architekturtest R6: `Ausgliedern` hängt von `Teilaufgaben`, `Aendern`, `Lesen` und dem Anlegeschritt ab, keiner von ihnen von `Ausgliedern`; (c) Schemaregel ADR-0049 für `AufgabeAusgliederung`; (d) Zähler am Meldeort: je Ausgliedern genau eine `aufgabe.geaendert` je Board der Quelle und eine `aufgabe.angelegt`, bei 400/403/404/409/413 keine; (e) Review-Punkt des architektur-reviewer: kein zweiter Weg zum Anlegen einer Aufgabe außerhalb des Schritts.

## Pre-Mortem

Es ist Monate später schiefgegangen.

1. **Doppelte Aufgabe nach Wiederholung** — der Client wiederholt nach einem Verbindungsabbruch; die Teilaufgabe ist weg, der zweite Aufruf liefert 404 `teilaufgabe.nicht-gefunden` statt der neuen Aufgabe. Hingenommen: ohne Kennung vom Client gibt es keine Wiederholung ohne Folge; der Mensch sieht die Aufgabe auf dem Board. Gegenmittel (später): Kennung der neuen Aufgabe vom Client wie bei `POST …/teilaufgaben` mit `id` (Wiederholung 200).
2. **Deadlock** — Ausgliedern sperrt Quelle, dann Platz, dann den Zähler; ein anderer Weg sperrt in anderer Reihenfolge → 1205. Abnahme-Probe P11 fährt Ausgliedern, Anlegen und Bewegen gleichzeitig; der Bestand `AufgabeAnlegen` sperrt Platz vor Zähler, das passt.
3. **Informationsleck** — die neue Aufgabe zeigt Titel der Quelle einem Leser, der die Quelle nicht sehen darf. Festlegung 7: Sichtbarkeit der Quelle entscheidet, Probe P6.
4. **Fehlklick** — niemand findet die neue Aufgabe wieder. Hinweis mit Verweis, Nummer im Hinweis; „Aufgabe löschen“ ist die Folgekarte, nicht diese.
5. **Stille Rechteausweitung** — ein Bearbeiter von „A“ legt auf „B“ an. Festlegung 3 (d): Recht am Zielboard, Probe P5.

## Offene Fragen

1. **Titel bei Überlänge** (product-owner): kürzen und Rest in die Beschreibung (Empfehlung, Entscheidung 5-A) oder ablehnen (5-D)?
2. **Übernahme** (product-owner): Klasse und Labels, aber keine Zuständigen (Empfehlung, 5-A) — oder nur der Titel (5-B), oder alles (5-C)?
3. **Zielspalte** (product-owner): erste Spalte des Boards, oben (Empfehlung, 6-A), oder die Spalte der Quelle (6-B)?
4. **Rückgängig** (product-owner): ohne (Empfehlung, 7-A), mit „Aufgabe löschen“ als Folgekarte?
5. **Spur an der Quelle** (product-owner): Teilaufgabe verschwindet, Hinweis und Verlauf tragen die Spur (Empfehlung, 3-A) — oder Verweiszeile (3-B)?

## Folgeentscheidungen / Aufgaben

- [ ] Planung: Features und Reihenfolge nach der Übergabe an den planer (`gemeinsam/scratchpad/arch-234/uebergabe-planer.md`).
- [ ] ADR-0055 und A00103 beim Zusammenführen der Zweige um Verweise auf diese ADR ergänzen (gehört in #211).
- [ ] Gestalter: D0011 um Zeilenmenü, Hinweis und Rückverweis ergänzen.
- [ ] Angriffsmatrix durch den security-reviewer vor dem Bau.

## Ergänzung 2026-12-07 (nach #211, Karte #234)

Grundlage: Lauf 211-architekt-1 (Wortlaut), Lauf 234-planer-2 (Bedarf 1). Der Text oben bleibt stehen; die Festlegungen 5, 8 und 11 gelten ab hier in dieser Fassung.

- **Festlegung 11 (ersetzt, Reihenfolge).** Der Entfernen-Schritt von #211 (nimmt `SqlTransaktion`, ohne Sperre und Rechteprüfung) steht vor dem Weg dieser Karte auf `main`; `neueAufgabeId` im Wert von `teilaufgabe.entfernt` und die Weigerung beim Wiederherstellen (`409 teilaufgabe.ausgegliedert`) baut diese Karte selbst, vor dem Weg. Anlegen als Schritt, Tabelle und Lesewert sind davon unabhängig. Grund: ohne Erzeuger in #211 wären beide toter, ungeprüfter Code.
- **Festlegungen 5 und 8 (ergänzt, Ereigniswert).** Der Wert von `teilaufgabe.entfernt` trägt keine `position`: Ereignisse mit `position` im Wert sind im Haus verboten (ADR-0049 Festlegung 5, Angriffsmatrix-I0104 O6/H1). Die Stelle läuft über `nach` (Kennung des nächsten nicht mit entfernten Vorgängers) und die Nummernreihenfolge der Zeilen (ADR-0055). Neue Ereignisarten sind im Abtasttest `EreignisinhalteTests` einzutragen. Inhaltlich bleibt Festlegung 5 (Schritt ohne Sperre und Recht, 409 `teilaufgabe.ausgegliedert`).
