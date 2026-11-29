---
id: R00012
status: Neu
datum: 2026-11-28
---

# R00012: Benutzer anlegen

## Beschreibung

Der angemeldete Superadmin legt über `POST /api/benutzer` einen Benutzer mit Anmeldename, Kürzel, Name und Passwort an. Mit dem Benutzer entsteht in derselben Transaktion seine Person der Art Mensch, die das Kürzel für die ganze Instanz trägt; danach kann sich der Benutzer mit dem vergebenen Passwort anmelden. Ein schon vergebenes Kürzel oder ein schon vergebener Anmeldename wird mit 409 abgewiesen, jeder andere Benutzer bekommt 403, und es bleibt nie eine halbe Anlage liegen. Der Superadmin selbst wird dabei die Person `sa`.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 2 (Benutzer mit Rechten je Board, ein Superadmin für die Instanz), Nutzer und Nutzen („Der Superadmin betreibt die Instanz: Benutzer …“), Leitplanken 6 (Mensch und Agent gleichberechtigt, beide sind Personen), 7 (jede schreibende Aktion eine Transaktion), 11 (nie Passwörter im Protokoll) und 15 (nur HTTPS).

### Domänenbezug
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Anmeldename](../Dokumentation/Domaenenwissen/D00014-anmeldename.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md) (die andere Art einer Person)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)

Für „Person“, „Kürzel“ und „Benutzer“ gibt es noch keinen Eintrag im Domänenwissen (Offene Fragen).

## User Stories

Als Superadmin, der die Instanz für ein Team im LAN betreibt,
möchte ich für einen neuen Kollegen einen Benutzer mit Anmeldename, Kürzel, Name und Passwort anlegen,
damit er sich anmelden und als Person mit seinem Kürzel auf den Boards mitarbeiten kann.

### US-1

**Der Superadmin legt Jonas Bauer an**

- **Gegeben** ich bin als Superadmin angemeldet, und es gibt noch keinen Benutzer `jb`
- **Wenn** ich über `POST /api/benutzer` den Benutzer mit Anmeldename `jb`, Kürzel `jb`, Name „Jonas Bauer“ und dem Passwort „Startpasswort-2026“ anlege
- **Dann** antwortet kanbanE 201 mit Anmeldename `jb`, Kürzel `jb`, Name „Jonas Bauer“ und Art `human`, ohne Passwort; `jb` meldet sich mit „Startpasswort-2026“ an, und `GET /api/wer` nennt ihm Anmeldename `jb` und Kürzel `jb`

### US-2

**Das Kürzel ist schon vergeben**

- **Gegeben** es gibt den Benutzer `jb` mit Kürzel `jb`
- **Wenn** ich einen Benutzer mit Anmeldename `jonas`, Kürzel `jb` und Name „Jonas Berger“ anlegen will
- **Dann** antwortet kanbanE 409 `benutzer.kuerzel-vergeben`, und es gibt weiterhin genau eine Person `jb` und keinen Benutzer `jonas`

### US-3

**Der Anmeldename ist schon vergeben**

- **Gegeben** es gibt den Benutzer `jb`
- **Wenn** ich einen Benutzer mit Anmeldename `JB`, Kürzel `jb2` und Name „Jonas Berger“ anlegen will
- **Dann** antwortet kanbanE 409 `benutzer.anmeldename-vergeben`, weil Anmeldenamen ohne Unterschied von Groß- und Kleinschreibung gelten, und es gibt keine Person `jb2`

### US-4

**Ein anderer Benutzer darf keine Benutzer anlegen**

- **Gegeben** `mi` ist angemeldet und ist nicht Superadmin
- **Wenn** `mi` über `POST /api/benutzer` den Benutzer `jb` anlegen will
- **Dann** antwortet kanbanE 403 `recht.fehlt`, und es gibt danach keinen Benutzer und keine Person `jb`

### US-5

**Ein Kürzel mit Großbuchstaben wird abgewiesen**

- **Gegeben** ich bin als Superadmin angemeldet
- **Wenn** ich einen Benutzer mit Anmeldename `jb` und Kürzel `JB` anlegen will
- **Dann** antwortet kanbanE 400 `kuerzel.ungueltig`, und es gibt keinen Benutzer `jb`

### US-6

**Das Passwort steht nirgends**

- **Gegeben** ich bin als Superadmin angemeldet
- **Wenn** ich `jb` mit dem Passwort „Marke-7f3a-Passwort“ anlege und danach noch einmal mit demselben Passwort (409)
- **Dann** steht „Marke-7f3a-Passwort“ in keiner Antwort und in keiner Zeile des Protokolls, und das Protokoll nennt `benutzer.angelegt kuerzel=jb`

## Funktionale Anforderungen

- Nur der Superadmin darf Benutzer anlegen; die Regel steht an einer Stelle (Instanzrecht „Benutzer verwalten“) und wird vor allem anderen gefragt, auch vor dem Lesen der Anfrage.
- Jeder Benutzer ist genau eine Person der Art Mensch; Kürzel und Name gehören der Person, nicht dem Benutzer. Der vorhandene Superadmin wird beim Einspielen zur Person `sa` „Superadmin“ der Art Mensch.
- Kürzel: 1 bis 8 Kleinbuchstaben `a–z` oder Ziffern, eindeutig über alle Personen der Instanz, nach dem Anlegen unveränderlich.
- Anmeldename: 1 bis 64 Zeichen aus ASCII-Buchstaben, Ziffern, `.`, `_` und `-`, Anfang und Ende ein Buchstabe oder eine Ziffer; eindeutig ohne Unterscheidung von Groß- und Kleinschreibung; in dieser Version nicht änderbar.
- Name: am Rand von Leerraum befreit, danach 1 bis 200 UTF-16-Einheiten, ohne Steuerzeichen.
- Passwort: die Passwortregel aus R00003 (12 bis 128 Codepunkte), geprüft vor dem Hash.
- Formfehler werden in der Reihenfolge Anmeldename, Kürzel, Name, Passwort geprüft; die Antwort nennt den ersten.
- Ein angelegter Benutzer ist kein Superadmin und trägt die Pflicht, sein Passwort zu ersetzen; durchgesetzt wird sie erst mit I0017.
- Die Antwort auf das Anlegen nennt Anmeldename, Kürzel, Name und Art `human`, nie Passwort, Hash oder interne Id.
- `GET /api/wer` nennt zusätzlich zum Anmeldenamen das Kürzel des angemeldeten Benutzers.

## Nicht-funktionale Anforderungen

- Integrität: Person und Benutzer entstehen in einer Transaktion; scheitert ein Schritt, bleibt keins von beiden (Leitplanke 7, ADR-0020 Punkt 6).
- Nebenläufigkeit: Über die Eindeutigkeit entscheiden allein die Schlüssel der Datenbank (`UQ_Person_Kuerzel`, `UQ_Benutzer_Anmeldename`), keine Abfrage vorab; eine andere Verletzung ist ein Fehler (500), nie ein stilles 409.
- Sicherheit: Ein Nicht-Superadmin bekommt 403, bevor der Körper gelesen oder ein Hash gerechnet wird; je Anlegen höchstens ein Hash. Anmeldepflicht und Herkunftsprüfung aus R00005 gelten unverändert.
- Sicherheit: Der Körper ist auf den Bestand von 16 KiB begrenzt (`Jsonanfrage`), darüber 413.
- Protokoll: `benutzer.angelegt kuerzel=<kürzel>` und `benutzer.anlegen-abgewiesen grund=<grund>`; nie das Passwort, bei Abweisungen nie der Anmeldename im Wortlaut (Leitplanke 11).
- Leistung: keine eigene Schranke; das Anlegen ist selten, die Zeit dominiert der eine Hash (ADR-0010, rund 166 ms).

## Akzeptanzkriterien

In Klammern steht die vorgeschlagene Testebene je Kriterium; die endgültige nennt der entwickler im Bericht. In allen Beispielen ist `mi` ein angemeldeter Benutzer ohne Superadmin-Recht, den die Testumgebung anlegt; das Passwort von `jb` ist „Startpasswort-2026“ (18 Codepunkte), wo nichts anderes steht.

### Anlegen

- [ ] Gegeben der angemeldete Superadmin und noch kein Benutzer `jb`, wenn er `POST /api/benutzer` mit Anmeldename `jb`, Kürzel `jb`, Name „Jonas Bauer“ und Passwort „Startpasswort-2026“ sendet, dann ist die Antwort 201 mit genau `anmeldename` `jb`, `kuerzel` `jb`, `name` „Jonas Bauer“ und `art` `human` (kein Feld `passwort`, `hash` oder `id`, kein `Location`); danach meldet sich `jb` mit diesem Passwort an (200), und `GET /api/wer` nennt ihm Anmeldename `jb` und Kürzel `jb`. (Akzeptanztest über den API-Treiber)
- [ ] Gegeben der Superadmin hat `jb` angelegt, wenn die Datenbank gelesen wird, dann gibt es genau eine Person mit Kürzel `jb`, Name „Jonas Bauer“, Art Mensch, angelegt vom Superadmin, und genau einen Benutzer `jb`, der auf sie verweist, kein Superadmin ist und sein Passwort ersetzen muss. (Akzeptanztest über den API-Treiber, Zählung über die Testumgebung)
- [ ] Gegeben eine Datenbank im Stand vor dieser Anforderung mit eingerichtetem Superadmin, wenn kanbanE startet und die Migration einspielt, dann gibt es die Person `sa` „Superadmin“ der Art Mensch, der Superadmin verweist auf sie, `dbo.Benutzer` hat keine Spalten `Kuerzel` und `Name` mehr, und der Superadmin meldet sich mit seinem bisherigen Passwort an; `GET /api/wer` nennt Kürzel `sa`. (Integrationstest der Migration; Anmeldung und `/api/wer` im Akzeptanztest)

### Eindeutig und unveränderlich

- [ ] Gegeben der Benutzer `jb` mit Kürzel `jb`, wenn der Superadmin `jonas`/Kürzel `jb` bzw. `JB`/Kürzel `jb2` bzw. `JB`/Kürzel `jb` anlegen will, dann ist die Antwort 409 `benutzer.kuerzel-vergeben` bzw. 409 `benutzer.anmeldename-vergeben` bzw. 409 `benutzer.kuerzel-vergeben` (sind beide vergeben, zählt das Kürzel), und danach gibt es weiterhin genau einen Benutzer `jb` und eine Person `jb`, keinen Benutzer `jonas` und keine Person `jb2`. (Akzeptanztest über den API-Treiber)
- [ ] Gegeben der angemeldete Superadmin, wenn 20 Anlegeaufrufe gleichzeitig mit Kürzel `c1` und verschiedenen Anmeldenamen bzw. mit Anmeldename `c2` und verschiedenen Kürzeln laufen, dann ist je Gruppe genau einer angelegt und 19 sind „Kürzel vergeben“ bzw. „Anmeldename vergeben“, keiner endet mit einem Fehler, und es gibt keine Person ohne Benutzer (Personen = Benutzer + Personen der Testumgebung ohne Benutzer); 20 Aufrufe mit lauter verschiedenen Schlüsseln legen 20 an. (Integrationstest gegen `BenutzerAnlegen` auf SQL Server)
- [ ] Gegeben die Person `jb`, wenn ihr Kürzel in der Datenbank geändert werden soll, dann scheitert die Änderung und das Kürzel bleibt `jb`: mit gültiger Form (`jb2`) mit Fehler 51000 `person.kuerzel-fest` aus dem Trigger, mit ungültiger Form (`JB`) schon an der Formregel mit Fehler 547; eine Änderung ihres Namens gelingt. (Integrationstest gegen die Datenbank)

### Recht und Abweisungen

- [ ] Gegeben eine eingerichtete Instanz, wenn ohne Sitzung `jb` angelegt werden soll, dann ist die Antwort 401 `anmeldung.erforderlich`; mit der Sitzung von `mi` ist sie 403 `recht.fehlt`, auch wenn `mi` einen Körper von 1 MiB (chunked) sendet — dann 403, nicht 413. In allen Fällen gibt es danach keinen Benutzer und keine Person `jb`. (Akzeptanztest über den API-Treiber)
- [ ] Gegeben der angemeldete Superadmin, wenn er Kürzel `JB`, Anmeldename `müller`, Name „   “ bzw. ein Passwort aus 11 Zeichen sendet, dann ist die Antwort 400 `kuerzel.ungueltig`, `anmeldename.ungueltig`, `name.ungueltig` bzw. `passwort.zu-kurz`, und es entsteht nichts; sind Anmeldename `müller` und Kürzel `JB` zugleich falsch, kommt `anmeldename.ungueltig`. Die Grenzwerte Kürzel `abcdefgh` (8), ein Anmeldename aus 64 Zeichen, ein Name aus 200 UTF-16-Einheiten (196 × `a` und zwei Zeichen außerhalb der Basisebene wie „𝄞“ zu je 2 Einheiten: 196 + 2 × 2 = 200) und ein Passwort aus 12 Zeichen werden angelegt; 9, 65 bzw. 201 Einheiten werden abgewiesen. (Unit für die vier Formregeln mit allen Grenzen; Akzeptanztest über den API-Treiber je Feld ein Fehlfall und der gültige Grenzwertfall)
- [ ] Gegeben der angemeldete Superadmin, wenn er einen Körper von 16 385 Byte, einen Körper mit Inhaltstyp `text/plain` bzw. ein JSON-Objekt ohne `passwort` sendet, dann ist die Antwort 413 `anfrage.zu-gross`, 415 `anfrage.kein-json` bzw. 400 `anfrage.ungueltig`, und es entsteht kein Benutzer. (Akzeptanztest über den API-Treiber)

### Kein Geheimnis

- [ ] Gegeben der angemeldete Superadmin, wenn er `jb` mit dem Passwort „Marke-7f3a-Passwort“ anlegt und dasselbe danach noch einmal (409) und als `mi` (403) versucht, dann steht „Marke-7f3a-Passwort“ in keiner Antwort und in keiner Zeile des Protokolls, das Protokoll nennt `benutzer.angelegt kuerzel=jb` und je Abweisung `benutzer.anlegen-abgewiesen grund=kuerzel-vergeben` bzw. `grund=kein-recht` ohne den Anmeldenamen `jb` im Wortlaut. Positivkontrolle: die Marke steht im gesendeten Körper. (Akzeptanztest über den API-Treiber, Protokoll lesen über die Testumgebung)

## Betroffene Verzeichnisstruktur

Der Schnitt folgt ADR-0009 und ADR-0020 (Punkt 7: je Tabelle ein Schreiber):

- Topic `Personen` (neu): `Source/KanbanE.BL/Personen/` mit `Personen`, `Personenrepository`, `Kuerzelregel`, `Personenart` (A00052).
- Topic `Benutzer`: `Source/KanbanE.BL/Benutzer/` mit `BenutzerAnlegen`, `Benutzerangaben` (Regeln für Anmeldename und Name), `Instanzrecht`, `Anlegeergebnis`; Änderungen an `Einrichtung`, `BenutzerRepository`, `AngemeldeterBenutzer`, `Sitzung` (A00021, A00051).
- Migration: `Source/KanbanE.BL/Migrationen/NNNN_person.sql`, nächste freie Nummer beim Merge.
- Host: `Source/KanbanE.Web/Benutzer/Benutzerendpunkt.cs`; `Source/KanbanE.Web/Anmeldung/Werantwort.cs` bekommt `kuerzel`.
- Tests: `Source/KanbanE.BL.Tests/Benutzer/` und `Personen/` (Formregeln, Instanzrecht), `Source/KanbanE.BL.IntegrationTests/` mit `Personen/`, `Benutzer/`, `Migrationen/`, `Source/KanbanE.AcceptanceTests/` (Testfälle „Benutzer anlegen“, `Testumgebung/Benutzeranlage.cs`).

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (B0161–B0170). Welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler.

1. **Migration** `NNNN_person.sql` (B0161): `dbo.Person` mit `UQ_Person_Kuerzel`, `CK_Person_Kuerzel` (Binärkollation), `CK_Person_Art`, Trigger `TR_Person_KuerzelFest`; `Benutzer.PersonId` (Pflicht, `UQ_Benutzer_Person`) und `AngelegtVonBenutzerId`; Superadmin → Person `sa`; `Benutzer.Kuerzel`/`Name` entfallen; ein Batch ohne `GO`, `ALTER`/`UPDATE`/`CREATE TRIGGER` über `EXEC(N'…')`
2. **Bestand umziehen** (B0162–B0164): `Personen.Anlegen(tx, …)`; `Einrichtung` legt Person `sa` in ihrer Transaktion mit an; Testumgebung legt `mi`, `jb` als Person und Benutzer direkt an; `AngemeldeterBenutzer (Id, Anmeldename, Kuerzel, IstSuperadmin)` aus einer Abfrage mit Verbindung zur Person; `Werantwort {anmeldename, kuerzel}`
3. **`POST /api/benutzer`** (B0169)
   - 3.1 Anmeldepflicht (401) und Herkunft greifen vorher (R00005)
   - 3.2 Vorprüfung `Instanzrecht.DarfBenutzerVerwalten` → 403 `recht.fehlt`, **bevor** der Körper gelesen wird
   - 3.3 `Jsonanfrage.LiesBegrenztAsync` → 415, 413, 400 `anfrage.ungueltig`
4. **`BenutzerAnlegen.AnlegenAsync(aufrufer, angaben, ct)`** (B0168)
   - 4.1 Instanzrecht (B0166) → `KeinRecht`
   - 4.2 Formregeln (B0165), erster Fehler → `Ungueltig(feld, code)`
   - 4.3 ein `Passworthash` außerhalb der Transaktion
   - 4.4 `InTransaktionAsync`: `Personen.Anlegen` (B0162), dann Benutzer einfügen mit `MussPasswortAendern = 1` (B0167)
     - 4.4.1 Verletzung 2627/2601 auf `UQ_Person_Kuerzel` → `KuerzelVergeben`, auf `UQ_Benutzer_Anmeldename` → `AnmeldenameVergeben`, Rollback
     - 4.4.2 jeder andere Schlüsselname oder Fehler → Ausnahme, Rollback, 500
5. **Antwort** 201 `{anmeldename, kuerzel, name, art: "human"}` bzw. `{fehler}`; Protokollzeile je Ausgang
6. **Akzeptanztest** (B0170): Testsprache „Benutzer anlegen“ über den API-Treiber

Kein Artboard: I0019 bekommt in dieser Anforderung keine Maske (Offene Fragen). Der Dialog D0004 hat noch kein Artboard unter `Dokumentation/Wireframes/`.

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** die Migration `NNNN_person.sql`; der Endpunkt `POST /api/benutzer` in `KanbanE.Web/Benutzer/`; `Einrichtung.LegeSuperadminMitSitzungAn`; `Sitzung.Aufloesen`.

- `Personenart` (Aufzählung): `Mensch = 1`, `Agent = 2`; in der API `human`/`agent`.
- `Kuerzelregel` (Operation, pur): `Kuerzelpruefung Pruefe(string kuerzel)`
- `Personen` (Operation, Ressourcenzugriff, einziger Schreiber von `dbo.Person`): `int Anlegen(SqlTransaktion tx, string kuerzel, string name, Personenart art, int? vonBenutzerId)`
- `Benutzerangaben` (DTO, immutable): Anmeldename, Kürzel, getrimmter Name, Passwort; dazu die reinen Regeln für Anmeldename und Name.
  - `Angabenergebnis Pruefe(string anmeldename, string kuerzel, string name, string passwort)`
- `Instanzrecht` (Operation, pur): `bool DarfBenutzerVerwalten(AngemeldeterBenutzer benutzer)`
- `Anlegeergebnis` (DTO, immutable): `Angelegt`, `KeinRecht`, `Ungueltig(feld, code)`, `KuerzelVergeben`, `AnmeldenameVergeben`.
- `BenutzerRepository` (Operation, Ressourcenzugriff): Benutzer einfügen in der Transaktion, Schlüsselverletzung nach Schlüsselname übersetzt.
- `BenutzerAnlegen` (Integration, Interactor der Interaction): `Task<Anlegeergebnis> AnlegenAsync(AngemeldeterBenutzer aufrufer, Benutzerrohangaben angaben, CancellationToken ct)`

### Änderungen an bestehenden Klassen

- `AngemeldeterBenutzer`: wird `(Id, Anmeldename, Kuerzel, IstSuperadmin)`; `Id` verlangt auch I0049 (B0081, Karte #49) — wer als zweiter zusammenführt, übernimmt die Änderung.
- `Sitzung.Aufloesen`: liest das Kürzel über die Verbindung zur Person in der vorhandenen Abfrage.
- `Werantwort`: bekommt `kuerzel`.
- `Einrichtung`, `BenutzerRepository`: schreiben `Kuerzel`/`Name` nicht mehr in `dbo.Benutzer`, sondern über `Personen.Anlegen`.
- `Benutzeranlage` (Testumgebung) und die Integrationstests mit `INSERT INTO dbo.Benutzer`: legen Person und Benutzer an.

## Tests

Die Tests folgen dem Skill `test-pyramide` und der Regel „Interactor je Interaction, E2E nur für den Hot Path“. Die Formregeln und das Instanzrecht sind pure Logik. Migration, Trigger, Transaktion und Wettlauf laufen gegen `BenutzerAnlegen` bzw. die Datenbank auf einer echten Test-Datenbank. Antwortform, Statuscodes, Anmeldung und Protokoll laufen gegen das echte Programm über den API-Treiber. Ein Browser-Test entfällt, weil es keine Maske gibt.

**Kandidaten für Unit Tests (pure Logik nach IOSP):**
- `Kuerzelregel`, Regel für Anmeldename und Name, Reihenfolge der Formfehler: alle Grenzwerte aus dem Kriterium und aus B0165.
- `Instanzrecht`: Superadmin, `mi`.
- Abbildung `Anlegeergebnis` → Statuscode und Fehlercode.

**Integration:** Migration auf Stand 0002 mit Superadmin-Zeile; Schematest, dass `UQ_Person_Kuerzel` und `UQ_Benutzer_Anmeldename` existieren (sonst bricht die Zuordnung der 409 still); Trigger 51000; `Personen.Anlegen` mit Rollback; Zuordnung der Verletzungen samt unbekanntem Schlüsselnamen (Haken); `BenutzerAnlegen` mit 20 gleichzeitigen Aufrufen je Schlüssel und Positivkontrolle; Zähler am Passwortverfahren (1 bei `Angelegt` und 409, 0 bei 400/401/403) und am Lesepunkt `Jsonanfrage.LiesBegrenztAsync` (0 bei 403). Mutant „Rollback entfernt“ muss den Wettlauftest rot machen (Waise).
**E2E:** Der API-Treiber prüft 201 samt Anmeldung von `jb`, 401, 403 (auch 1 MiB chunked), 400 je Feld, 409 je Schlüssel, 413, 415 und die Marke im Protokoll.

## Abhängigkeiten

- Abhängig von: R00003 Superadmin-Passwort festlegen (I0012, auf `main`) mit `dbo.Benutzer`, Passwortregel und `Passworthash`; R00005 Anmelden und abmelden (I0014, auf `main`) mit Anmeldepflicht, Herkunftsprüfung, `Jsonanfrage` und `GET /api/wer`; ADR-0010, ADR-0012, ADR-0020, A00021, A00051, A00052.
- Berührt parallel: R00006 Board anlegen (I0049, Karte #49: `AngemeldeterBenutzer.Id`, Migration 0003) und Karte #94 (Zuständige lesen heute `Benutzer.Kuerzel`); Migrationsnummer und Datensatz beim Merge.
- Blockiert: I0017 Vergebenes Passwort bei der Anmeldung ersetzen, I0020 Passwort eines Benutzers neu setzen, I0021 Benutzer löschen, I0087 Rechte vergeben und entziehen (alle `Braucht` I0019).

## Offene Fragen

Keine blockierenden; vorläufig gilt jeweils die Empfehlung (planer, Karte #19):

- **Maske** (product-owner): Hat I0019 eine Maske? Empfehlung (architekt): nein — I0019 wird über `POST /api/benutzer` abgenommen; die Maske (Liste, „Benutzer anlegen“, Kürzel vor dem Absenden mit Hinweis „nicht änderbar“) wird eine eigene Bubble im Dialog D0004 nach dem Artboard des gestalter.
- **Vergebenes Passwort** (Director): Bis I0017 gilt das vom Superadmin vergebene Passwort dauerhaft, obwohl die Pflicht zum Ersetzen gespeichert ist. Empfehlung: keine Auslieferung an Nutzer mit I0019 ohne I0017; diese Anforderung behauptet nicht, das Passwort sei einmalig.
- **Glossar** (fachspezialist): „Person“, „Kürzel“ und „Benutzer“ fehlen im Domänenwissen, obwohl D00014 und D00018 sie verwenden.
- **Anmeldename änderbar?** Empfehlung (ADR-0020): nein in dieser Version.

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute endet jede Instanz beim Superadmin: Ein Team kann sich nicht anmelden, und jede Karte, die einen zweiten Menschen braucht, behilft sich mit Benutzern, die nur die Testumgebung direkt in die Datenbank schreibt. Legt der Superadmin `jb` über den Weg an, entsteht in einer Transaktion ein Benutzer, der sich anmelden kann, und eine Person mit einem Kürzel, das eindeutig ist und sich nie ändert. Weil die Person eine eigene Tabelle mit einem einzigen Eindeutigkeitsschlüssel ist, können Zuständige, Wer-Kopf, Historie und später die Agenten auf dasselbe Kürzel verweisen, ohne dass zwei Quellen auseinanderlaufen. Weil nur die Datenbank über „vergeben“ entscheidet und das Recht vor dem Lesen geprüft wird, entstehen weder doppelte Kürzel noch halbe Anlagen, und ein Nicht-Superadmin kostet weder Speicher noch Hash. Der Hebel liegt hier und nicht bei I0133: Wer zuerst Menschen anlegt, legt fest, wo die Person lebt — ein späterer Umzug träfe jede Karte, die bis dahin `Benutzer.Kuerzel` liest.

## Missing-Docs

- Wie sich in .NET 10 mit `Microsoft.Data.SqlClient` der Name des verletzten Schlüssels zuverlässig aus `SqlException` lesen lässt (Text der Meldung, Sprache der Instanz); die Probe des architekt belegt nur den Fehlertext in `sqlcmd`.

## Notizen

**Verworfene Alternativen** (Umfang; die technischen Optionen stehen in ADR-0020):
- Maske und API in einem Slice: verworfen, weil das Artboard D0004 fehlt und das Fertig-Kriterium nur die Wirkung verlangt; die Maske folgt nach dem Artboard.
- Person-Umzug als eigener Slice vor I0019: verworfen, weil er für sich keinem Nutzer etwas bringt und das Kriterium „Person `jb` der Art Mensch besteht“ ohnehin die Person verlangt.
- Person erst mit I0133, hier nur `UNIQUE (Kuerzel)` auf `Benutzer`: verworfen (ADR-0020, Option 1 D) — die Eindeutigkeit müsste über zwei Tabellen neu gebaut werden.

**Außerhalb dieses Slices:** Pflicht zum Ersetzen des Passworts durchsetzen (I0017), Passwort neu setzen (I0020), Benutzer löschen und Person stilllegen (I0021, I0134), Personen und Agenten anlegen (I0133), Benutzer auflisten und lesen (kein `Location`, bis ein Lesen existiert), Maske im Dialog D0004, Wer-Kopf mit Person (I0032).

**Umfang:** I0019: 10 Bubbles — 4 Standardmuster (2h), 6 unklar (2–4h): 20–32h, ungemessen (die bestätigten Ist-Zeiten aus R00002 und R00003 liegen mit 0,01–0,27 h unter der Untergrenze von 0,4 h je Bubble und sind kein Beleg; Richtwerte wie R00005 und R00006).

**Änderung 2026-11-28 (Quelle: PO-Entscheidung #19, `AI-Team/po-entscheidungen.md` Zeile 33):** Kriterium „Kürzel unveränderlich“ im Abschnitt „Eindeutig und unveränderlich“ neu gefasst. Der alte Wortlaut verlangte Fehler 51000 auch für `JB`; diese Form fängt die Formregel (CHECK, Fehler 547) vor dem Trigger ab. Beobachtbar bleibt: das Kürzel bleibt `jb`. Der Bau (AFTER-Trigger, ADR-0020) bleibt unverändert; keine User Story betroffen.
