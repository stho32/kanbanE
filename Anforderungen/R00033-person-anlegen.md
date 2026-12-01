---
id: R00033
status: Neu
datum: 2026-12-01
---

# R00033: Person anlegen

## Beschreibung

Jeder angemeldete Benutzer legt über die API Personen an, die keine Benutzer sind: Agenten wie `entw` „Entwickler“ und abgebildete Menschen ohne Anmeldung wie `pk` „Petra Klein“. Eine Person hat ein festes Kürzel, einen Namen und eine Art (`human` oder `agent`); das Kürzel ist über alle Personen eindeutig, auch über die der Benutzer und `sa`. So kann die Factory je Rolle ihre Agenten-Person selbst anlegen, und Arbeit lässt sich Menschen zuordnen, die sich nie anmelden.

Zahlt ein auf: [Vision](R00000-vision.md) — Menschen und Agenten arbeiten gleichberechtigt auf den Boards; Auftrag „Personen“: „jeder Benutzer kann sie anlegen, auch über die API“.

### Domänenbezug
- [Person](../Dokumentation/Domaenenwissen/D00040-person.md)
- [Kürzel](../Dokumentation/Domaenenwissen/D00041-kuerzel.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)
- [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)
- [Protokollzeile](../Dokumentation/Domaenenwissen/D00024-protokollzeile.md)

## User Stories

„Eingerichtete Instanz“ heißt: Superadmin `sa` und Ablageordner festgelegt (zentrale Hilfe der Testsprache aus #13, `EingerichteteInstanz`), dazu hat der Superadmin die Benutzer `mi` und `jb` ohne Superadmin-Recht angelegt (`POST /api/benutzer`); es gibt also genau die Personen `sa`, `mi`, `jb`, und eine Person `entw` gibt es nicht.

### US-1

**Agenten-Person anlegen**

Als Benutzer `mi` ohne Superadmin-Recht möchte ich die Agenten-Person `entw` „Entwickler“ anlegen, damit der Agent unter diesem Kürzel Aufgaben übernehmen und Zeiten erfassen kann.

**Szenario: Agent anlegen**
- **Gegeben** eine eingerichtete Instanz
- **Wenn** `mi` die Person `{kuerzel: "entw", name: "Entwickler", art: "agent"}` anlegt
- **Dann** antwortet kanbanE 201 mit `{kuerzel: "entw", name: "Entwickler", art: "agent"}`
- **Und** es gibt genau eine Person `entw` der Art Agent und keinen Benutzer zu ihr

### US-2

**Ein Kürzel gehört einer Person**

Als Benutzer `mi` möchte ich, dass ein Kürzel nur einmal vergeben wird, egal ob es einem Agenten, einem abgebildeten Menschen oder einem Benutzer gehört, damit jede Zuständigkeit eindeutig ist.

**Szenario: Kürzel vergeben**
- **Gegeben** die Person `entw` besteht
- **Wenn** `mi` `entw` erneut, `sa` oder `jb` als Person anlegt
- **Dann** wird jedes mit 409 `person.kuerzel-vergeben` abgewiesen
- **Und** legt der Superadmin einen Benutzer mit Kürzel `entw` an, wird das mit 409 `benutzer.kuerzel-vergeben` abgewiesen

### US-3

**Abgebildeten Menschen anlegen, Angaben prüfen**

Als Benutzer `jb` möchte ich die Kollegin Petra Klein, die sich nie anmeldet, als Person `pk` anlegen, damit ihr Aufgaben zugeordnet werden können — mit Kürzel, wie kanbanE sie verlangt.

**Szenario: Mensch ohne Anmeldung, falsche Angaben**
- **Gegeben** eine eingerichtete Instanz
- **Wenn** `jb` `{kuerzel: "pk", name: "  Petra Klein  ", art: "human"}` anlegt
- **Dann** antwortet kanbanE 201 mit dem Namen „Petra Klein“ und der Art `human`, und es gibt keinen Benutzer zu `pk`
- **Und** das Kürzel `Entwickler1` wird mit 400 `kuerzel.ungueltig` abgewiesen (1–8 Kleinbuchstaben oder Ziffern), die Art `bot` mit 400 `art.ungueltig`

### US-4

**Keine Vermüllung**

Als Superadmin möchte ich, dass ein Agent in einer Schleife die Instanz nicht mit Personen füllen kann, damit Auswahl und Übersicht der Personen brauchbar bleiben.

**Szenario: Obergrenze**
- **Gegeben** 1000 Personen
- **Wenn** `mi` eine weitere Person anlegt
- **Dann** wird sie mit 409 `person.zu-viele` abgewiesen
- **Und** der Superadmin legt trotzdem einen Benutzer an

### US-5

**Nachvollziehbar, ohne Namen im Protokoll**

Als Betreiber möchte ich im Protokoll sehen, welche Person angelegt oder warum ein Anlegen abgewiesen wurde, ohne dass dort Namen von Menschen stehen.

**Szenario: Protokoll**
- **Gegeben** eine eingerichtete Instanz
- **Wenn** `mi` `entw` anlegt und danach noch einmal
- **Dann** steht im Protokoll `person.angelegt kuerzel=entw art=agent` und `person.anlegen-abgewiesen grund=kuerzel-vergeben`
- **Und** der Name „Entwickler“ steht nirgends im Protokoll

## Funktionale Anforderungen

- `POST /api/personen {kuerzel, name, art}` legt eine Person an; alle drei Felder Pflicht, unbekannte Felder werden abgewiesen; Antwort 201 `{kuerzel, name, art}`.
- Jeder Angemeldete darf anlegen, Superadmin oder nicht; ohne Anmeldung 401; es gibt kein 403.
- Kürzel `^[a-z0-9]{1,8}$`, nicht kleingeschrieben, nicht getrimmt; Name nach Trimmen 1–200 UTF-16-Einheiten, dieselbe Regel wie beim Benutzer; Art genau `human` oder `agent`.
- Das Kürzel ist über alle Personen eindeutig, auch über die Personen der Benutzer und `sa`; einmal vergeben bleibt es vergeben.
- Höchstens 1000 Personen über diesen Weg; das Anlegen eines Benutzers zählt mit, wird aber nie wegen der Obergrenze abgewiesen.
- Die angelegte Person hat keinen Benutzer und damit keine Anmeldung; ihre Art ändert sich danach nie.

## Nicht-funktionale Anforderungen

- Sicherheit: neuer Schreibweg für jeden Angemeldeten; Angriffsmatrix in ADR-0041 (Kürzel besetzen, abgebildeter Mensch nie handelnd, Art nie änderbar, Vermüllung, Körpergrenze, anonym). Anfragekörper über 16 KiB werden vor dem Lesen mit 413 abgewiesen (Bestand `Jsonanfrage`).
- Betrieb: Abweisungen in der Reihenfolge 401, 415, 413, 400, 409; Protokollzeilen `person.angelegt kuerzel=… art=…` und `person.anlegen-abgewiesen grund=<kein-json|zu-gross|ungueltig|kuerzel-vergeben|zu-viele>`, nie der Name.

## Akzeptanzkriterien

Vorgeschlagene Testebene je Kriterium in Klammern; die endgültige nennt der entwickler im Bericht. Alle Kriterien sind heute rot: `POST /api/personen` gibt es nicht (geprüft auf `karte/133` 014d073, gleich `main` 39f1163 plus ADR). Einzige Ausnahme im Teil: 401 ohne Sitzung (Kriterium 5) antwortet schon heute, weil die Anmeldepflicht jeden Pfad unter `/api` abweist — dieser Teil ist Bestandsschutz, der Rest des Kriteriums (415, 413) ist rot.

### Anlegen

- [ ] Gegeben eine eingerichtete Instanz ohne Person `entw`, wenn `mi` (kein Superadmin) `{kuerzel: "entw", name: "Entwickler", art: "agent"}` und `jb` `{kuerzel: "pk", name: "  Petra Klein  ", art: "human"}` anlegt, dann antwortet kanbanE je 201 mit `{kuerzel: "entw", name: "Entwickler", art: "agent"}` bzw. `{kuerzel: "pk", name: "Petra Klein", art: "human"}`, es gibt danach genau eine Person `entw` der Art Agent und eine Person `pk` der Art Mensch, und zu keiner von beiden einen Benutzer (vorher 3 Personen `sa`, `mi`, `jb` und 3 Benutzer, nachher 5 Personen und 3 Benutzer). (Integration gegen den Interactor; Akzeptanztest über den API-Treiber)

### Eindeutigkeit

- [ ] Gegeben die Person `entw` besteht, wenn `mi` `entw` erneut, `sa` oder `jb` als Person anlegt, dann antwortet kanbanE je 409 `person.kuerzel-vergeben` und die Zahl der Personen bleibt gleich; legt der Superadmin einen Benutzer mit Kürzel `entw` an, antwortet kanbanE 409 `benutzer.kuerzel-vergeben`; 20 gleichzeitige Anlegungen von `c1` ergeben genau einmal 201 und 19-mal 409 `person.kuerzel-vergeben`, nie 500, und genau eine Person `c1`. (Integration gegen SQL Server; Akzeptanztest über den API-Treiber für `entw`, `sa`, `jb` und den Benutzer)

### Angaben

- [ ] Gegeben eine eingerichtete Instanz, wenn `mi` eine Person mit dem Kürzel `Entwickler1`, `ENTW`, ` entw`, `abcdefghi` (9 Zeichen) oder leer anlegt, dann antwortet kanbanE 400 `kuerzel.ungueltig`; mit dem Namen leer, „   “ oder aus 201 UTF-16-Einheiten 400 `name.ungueltig`; mit der Art `Agent`, `mensch` oder `bot` 400 `art.ungueltig`; ohne `art`, mit `art: 2` oder mit dem zusätzlichen Feld `aktiv` 400 `anfrage.ungueltig`; `{kuerzel: "X", name: "", art: "bot"}` ergibt den ersten Fehler `kuerzel.ungueltig`; nach jeder Abweisung ist die Zahl der Personen gleich; Positivkontrolle: Kürzel `a1b2c3d4` mit einem Namen aus 200 UTF-16-Einheiten gelingt mit 201. (Unit für die Regeln über alle Formen; Akzeptanztest über den API-Treiber für `Entwickler1`, `bot`, `aktiv` und die Reihenfolge)

### Obergrenze

- [ ] Gegeben 999 Personen (`sa`, `mi`, `jb` und 996 über den Weg selbst angelegte), wenn `mi` 20 Personen mit verschiedenen freien Kürzeln gleichzeitig anlegt, dann antwortet kanbanE genau einmal 201 und 19-mal 409 `person.zu-viele` (999 + 1 = 1000), nie 500; legt danach der Superadmin den Benutzer `tk` an, antwortet kanbanE 201 und es gibt 1001 Personen. (Integration gegen SQL Server mit Haken zwischen Zählen und Einfügen, nicht nur Threads; Akzeptanztest über den API-Treiber für die 1001. Person und den Benutzer)

### Grenze und Protokoll

- [ ] Gegeben eine eingerichtete Instanz, wenn eine Person ohne Sitzung angelegt wird, dann antwortet kanbanE 401; mit einem Körper, der kein JSON ist, 415 `anfrage.kein-json`; mit `Content-Length: 16385` und mit 1 MiB chunked 413 `anfrage.zu-gross`; nach jeder Abweisung ist die Zahl der Personen gleich. (Akzeptanztest über den API-Treiber)
- [ ] Gegeben eine eingerichtete Instanz, wenn `mi` `{kuerzel: "entw", name: "Marke7Q", art: "agent"}` zweimal anlegt und danach einmal mit dem Kürzel `ENTW`, dann enthält das Protokoll je eine Zeile `person.angelegt kuerzel=entw art=agent`, `person.anlegen-abgewiesen grund=kuerzel-vergeben` und `person.anlegen-abgewiesen grund=ungueltig`, aber nirgends „Marke7Q“; Positivkontrolle: „Marke7Q“ steht im gesendeten Körper, und eine gezielt geschriebene Zeile mit „Marke7Q“ wird von derselben Suche gefunden. (Akzeptanztest über den API-Treiber)

## Betroffene Verzeichnisstruktur

- Topic `Personen`: `Source/KanbanE.BL/Personen/` — `Personenname`, Abbildung der Art, Angabenprüfung, Kürzelverletzung, Repository mit Obergrenze, Interactor `PersonAnlegen` (A00090).
- Topic `Benutzer`: `Source/KanbanE.BL/Benutzer/Anlegen/Benutzerangabenregel.cs` und `Schluesselverletzung.cs` rufen die Regeln aus `Personen`.
- Host: `Source/KanbanE.Web/Personen/Personenendpunkt.cs`, Bindung in `ApiWege`.
- Tests: `Source/KanbanE.BL.Tests/Personen/`, `Source/KanbanE.BL.IntegrationTests/Personen/`, `Source/KanbanE.AcceptanceTests/Testfaelle/Personen/` und Testsprache.

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (B0378–B0383) und ADR-0041; welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler.

1. **Endpunkt** `POST /api/personen` (B0382) — Anmeldepflicht, `Jsonanfrage.LiesBegrenztAsync` (415, 413), JSON an der Grenze, dann der Interactor; Protokollzeile, Antwort
2. **Person anlegen** (B0381), billig vor teuer:
   - 2.1 Angaben prüfen (B0378): Kürzel, Name, Art — der erste Fehler zählt
   - 2.2 eine Transaktion (B0380): Zählen mit `UPDLOCK, HOLDLOCK`, über 999 → zu viele; `LegeAnAsync`
   - 2.3 Verletzung 2627/2601 über den Schlüsselnamen `UQ_Person_Kuerzel` (B0379) → vergeben; jede andere → Ausnahme (500)
3. **Testsprache und Treiber** (B0383)

Oberfläche: keine in diesem Slice. Der Dialog D0015 „Personen“ hat noch kein Artboard; die Maske „+ Person“ kommt mit dem Artboard D0015 zusammen mit I0134 und I0135.

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** Bindung in `ApiWege` neben `Benutzerendpunkt`; Endpunktliste (`/api/endpunkte`).

- `Personenname` (Operation, pur) — eine Regel für den Anzeigenamen einer Person: trimmen, 1–200 UTF-16-Einheiten.
- `Personenangabenregel` (Operation, pur) — Rohangaben → `Personenangaben` oder Fehlercode; Abbildung `human`/`agent` ↔ `Personenart`.
- Kürzelverletzung (Operation, pur) — Fehlernummer + Meldung → Kürzel vergeben ja/nein; aus `Schluesselverletzung` herausgelöst.
- `PersonenRepository` (Ressource, erweitert) — Zählen und Einfügen unter Obergrenze in einer Transaktion.
- `PersonAnlegen` (Interactor) — `Task<Personenanlage> AnlegenAsync(AngemeldeterBenutzer aufrufer, Personenrohangaben roh, CancellationToken ct)`; Ausgänge Angelegt, Ungueltig(code), KuerzelVergeben, ZuViele; kein Wurf an den Endpunkt.
- `Personenrohangaben`, `Personenangaben` (DTO, immutable).

### Änderungen an bestehenden Klassen

- `Benutzerangabenregel`: Namensprüfung über `Personenname` (gleiches Verhalten, ein Ort).
- `Schluesselverletzung`: Kürzel-Stück aus `Personen` nutzen; `Personen` ruft nie `Benutzer`.
- `PersonenRepository`: Anlegen mit Obergrenze.
- Endpunktliste und API-Beschreibung (`.Beschreibe/.Fehler` mit 400, 409, 413, 415).

### Bauhinweise für den entwickler

- **Test zuerst**, in dieser Reihenfolge (A00090): Unit für Kürzel, Art und `Personenname` (mit den Formen aus Kriterium 3) → Kürzelverletzung → Repository gegen SQL Server (Obergrenze mit Haken zwischen Zählen und Einfügen, Schlüsselname im Schematest) → Interactor (Wettlauf 20 × `c1`, Obergrenze 20 parallel bei 999) → Endpunkt mit Protokollzeilen (Akzeptanz).
- **Testhilfe „eingerichtete Instanz“** aus #13 (auf `main`, `EingerichteteInstanz.RichteEinAsync` in `KanbanE.AcceptanceTests/Testsprache/Benutzer/`) ist der Ausgangszustand aller Akzeptanztests dieser Karte; sie legt nur `sa` und die Ablage fest — `mi` und `jb` legt der Test danach über `POST /api/benutzer` an (Testsprache `BenutzerAnlegen`), damit die Zählung „3 Personen, 3 Benutzer“ stimmt.
- **Migrationsnummer beim Bau prüfen**: ADR-0041 braucht keine Migration (`dbo.Person` aus `0004_person.sql` trägt den Fall; `main` endet bei `0009_ablage.sql`). Braucht der Bau doch eine, die nächste freie Nummer auf dem Stand nach dem Rebase nehmen.
- **Recht**: kein `Instanzrecht.DarfPersonAnlegen`; ein Test hält fest, dass ein Nicht-Superadmin 201 bekommt. Keine Rechtsvorprüfung vor dem Körper wie bei `Benutzerendpunkt`.
- **Kein Kleinschreiben, kein Trimmen des Kürzels** — ` entw` und `ENTW` sind 400, nicht 409.
- **Körpergrenze fürs Gate**: `Content-Length: 16385` und chunked 1 MiB → 413 `anfrage.zu-gross`.
- **Key-Fall**: Keys gibt es noch nicht (I0028, I0031); im Akzeptanztest als Satz vermerken, dass ein Key später wie eine Sitzung 201 bekommt.

## Tests

Nach Skill `test-pyramide` und der Regel „Interactor je Interaction, E2E nur für den Hot Path“.

**Kandidaten für Unit Tests:** `Personenname`, `Personenangabenregel`, Kürzelverletzung — reine Regeln.
**Integration:** `PersonenRepository` und `PersonAnlegen` gegen SQL Server (Eindeutigkeit, Obergrenze, Wettlauf).
**E2E:** API-Akzeptanz über den API-Treiber für alle sechs Kriterien (Auswahl der Formen siehe Kriterien); kein Browser — es gibt keine Oberfläche in diesem Slice.

## Abhängigkeiten

- Abhängig von: R00005 Anmelden und abmelden (I0014, Sitzung und Anmeldepflicht); R00012 Benutzer anlegen (I0019, `dbo.Person`, `Kuerzelregel`, `PersonenRepository`, `Schluesselverletzung` — Code auf `main`); R00028 Ablageordner festlegen (I0013, Testhilfe „eingerichtete Instanz“); ADR-0041, ADR-0020; Architektur A00090.
- Blockiert: I0134 Person stilllegen und zurückholen, I0135 Personenübersicht, I0032 Als Agent handeln, I0106 Zuständige setzen.

## Offene Fragen

- Keine für den Bau. Entschieden (Director #133, 2026-12-01, nach Empfehlung des architekt): Obergrenze 1000 Personen; Abnahme über die API ohne Maske, Maske mit dem Artboard D0015 später; ein Angemeldeter darf ein Kürzel besetzen, das ein Mensch später als Benutzer braucht.

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser: Die Factory soll je Rolle als eigene Agenten-Person arbeiten, und Aufgaben sollen Menschen zugeordnet werden, die sich nie anmelden — heute entsteht eine Person nur, wenn der Superadmin einen Benutzer mit Passwort anlegt. Wenn jeder Angemeldete über `POST /api/personen` eine Person ohne Benutzer anlegen kann, dann legt die Factory ihre Agenten selbst an, ohne Anmeldedaten zu erfinden, und I0094, I0106 und I0032 finden ein Kürzel, auf das sie verweisen können. Weil das Kürzel über `UQ_Person_Kuerzel` für alle Personen eindeutig ist, bedeutet `entw` überall denselben Agenten, gleich ob ein Benutzer oder eine Person zuerst kam; die Obergrenze verhindert, dass eine Agentenschleife diese Liste unbrauchbar macht. Der Hebel liegt hier, weil jede spätere Personen-Interaction (Stilllegen, Übersicht, Handeln als Agent) eine Person ohne Benutzer voraussetzt.

## Missing-Docs

- Keine.

## Notizen

**Verworfene Alternativen** (aus ADR-0041, dort mit Begründung):
- `POST /api/benutzer` um `art` und optionales Passwort erweitern — vermischt Anmeldezugang und Identität, Recht je Art verschieden.
- Einstellungen als Ganzes ersetzen (`PUT /api/einstellungen`) — Eindeutigkeit im Code, Schreiber überschreiben einander.
- Benutzer ohne Anmeldemöglichkeit — macht Agenten zu Benutzern mit Pseudo-Zugang.

**Außerhalb dieses Slices:** Lesen der Personen (`GET /api/personen`, I0094/I0135), Stilllegen und die nie änderbare Art (I0134), Handeln als Agent mit `X-KanbanE-Wer` (I0032), Maske „+ Person“ (Artboard D0015), Key-Aufrufe (I0031).

**Umfang:** I0133: 6 Bubbles — 2 Standardmuster (2h), 4 unklar (2–4h): 12–20h, Hypothesen-Zählung aus der Untergrenze je Bubble, ungemessen (Richtwerte).
