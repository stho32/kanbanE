---
id: R00032
status: Neu
datum: 2026-12-01
---

# R00032: Register der Anwendungen pflegen

## Beschreibung

Der Superadmin führt das Register der Anwendungen, auf die sich Boards und Aufgaben beziehen: je Anwendung ein festes Kürzel und ein Name, etwa `kd` „kanbanD“, wahlweise mit einem Repository-Text wie `ssh://host/kanbanD`. Er ändert Name und Repository-Text und entfernt Anwendungen wieder. Jeder Angemeldete liest das Register; kanbanE speichert den Repository-Text und gibt ihn Zeichen für Zeichen zurück, ruft ihn aber nie auf — er ist nur für Menschen und Agenten.

Zahlt ein auf: [Vision](R00000-vision.md) — Superadmin pflegt die instanzweiten Vorgaben; Auftrag „Ein Register führt je Anwendung Kürzel und Name … wahlweise mit einer Angabe zum Repository als Text … kanbanE greift auf kein Repository zu“.

### Domänenbezug
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Instanzrecht](../Dokumentation/Domaenenwissen/D00044-instanzrecht.md)
- [Kürzel](../Dokumentation/Domaenenwissen/D00041-kuerzel.md) — dort das Kürzel einer Person; das Kürzel einer Anwendung ist ein eigener Namensraum (ADR-0040)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)
- [Protokollzeile](../Dokumentation/Domaenenwissen/D00024-protokollzeile.md)

Die Begriffe „Anwendung“ und „Repository-Text“ fehlen im Glossar (offene Frage an den fachspezialist, siehe unten).

## User Stories

„Eingerichtete Instanz“ heißt: Superadmin und Ablageordner festgelegt (zentrale Hilfe der Testsprache aus #13), leeres Register; `mi` ist ein Benutzer ohne Superadmin-Recht.

### US-1

**Anwendung eintragen**

Als Superadmin möchte ich die Anwendung `kd` „kanbanD“ mit dem Repository-Text `ssh://host/kanbanD` eintragen, damit Boards und Aufgaben sich mit dem Kürzel `kd` auf sie beziehen können und Menschen wie Agenten nachlesen, wo ihr Repository liegt.

**Szenario: Eintragen und lesen**
- **Gegeben** eine eingerichtete Instanz
- **Wenn** ich `kd` „kanbanD“ mit `ssh://host/kanbanD` und danach `gw` „gitreviewA“ ohne Repository-Text eintrage
- **Dann** nennt das Register `gw` „gitreviewA“ ohne Text und `kd` „kanbanD“ mit `ssh://host/kanbanD`, in dieser Reihenfolge (nach Kürzel)
- **Und** `mi` liest dasselbe Register

### US-2

**Ändern und entfernen**

Als Superadmin möchte ich Name und Repository-Text einer Anwendung korrigieren und eine Anwendung entfernen, die niemand mehr braucht, damit das Register stimmt.

**Szenario: Ändern, entfernen**
- **Gegeben** das Register mit `kd` „kanbanD“ und `ssh://host/kanbanD`
- **Wenn** ich den Namen auf „kanbanD Server“ ändere und den Repository-Text entferne
- **Dann** nennt das Register `kd` „kanbanD Server“ ohne Text
- **Und** entferne ich `kd`, ist das Register leer, und ein zweites Entfernen wird als unbekannt abgewiesen

### US-3

**Der Text bleibt, wie er kam**

Als Agent, der das Register liest, möchte ich den Repository-Text genau so bekommen, wie der Superadmin ihn eingetragen hat, damit ich mit ihm selbst weiterarbeiten kann.

**Szenario: Unverändert oder abgewiesen**
- **Gegeben** eine eingerichtete Instanz
- **Wenn** der Superadmin einen Repository-Text mit Umlauten und genau 500 Zeichen einträgt
- **Dann** kommt er Zeichen für Zeichen zurück
- **Und** ein Text mit Zeilenumbruch, mit Leerraum am Rand oder mit 501 Zeichen wird abgewiesen, nie still gekürzt

### US-4

**Nur der Superadmin pflegt, eindeutig**

Als Benutzer `mi` ohne Superadmin-Recht möchte ich das Register lesen können, damit ich die Kürzel kenne — ändern darf ich es nicht.

**Szenario: Kein Recht, doppelt**
- **Gegeben** das Register mit `kd` „kanbanD“
- **Wenn** `mi` eine Anwendung einträgt, `kd` ändert oder entfernt
- **Dann** wird er wegen fehlenden Rechts abgewiesen, und das Register ist unverändert
- **Und** trägt der Superadmin `kd` ein zweites Mal ein, wird das als vergeben abgewiesen

### US-5

**Im Browser pflegen**

Als Superadmin möchte ich das Register in den Einstellungen der Instanz pflegen, damit ich dafür keine API-Aufrufe brauche.

**Szenario: Eintragen, Fehler, Entfernen im Browser**
- **Gegeben** eine eingerichtete Instanz und der angemeldete Superadmin im Browser
- **Wenn** ich im Abschnitt „Anwendungen“ `kd` „kanbanD“ mit `ssh://host/kanbanD` eintrage
- **Dann** steht die Anwendung mit Kürzel, Name und Repository-Text in der Liste, der Text als Text, nicht als Link
- **Und** ein zweites `kd` zeigt in Worten, dass das Kürzel vergeben ist, und meine Eingabe bleibt stehen
- **Und** beim Entfernen fragt die Oberfläche nach

## Funktionale Anforderungen

- Eine Anwendung hat Kürzel, Name und optional einen Repository-Text; das Kürzel ist fest (`^[a-z0-9]{1,8}$`, binär eindeutig), änderbar sind nur Name und Repository-Text.
- Name nach Trimmen 1–60 Codepunkte, ohne Steuer- und Zeilenumbruchzeichen, eindeutig ohne Beachtung von Groß/Klein.
- Repository-Text fehlt (`null`) oder hat 1–500 Codepunkte ohne Steuer- und Zeilenumbruchzeichen und ohne Leerraum am Anfang oder Ende; sonst wird er abgewiesen, nie verändert. Eine Adressform wird nicht geprüft, Eindeutigkeit nicht verlangt.
- Höchstens 50 Anwendungen; das Register ist nach Kürzel sortiert (binär).
- Lesen darf jeder Angemeldete; eintragen, ändern und entfernen nur der Superadmin mit Sitzung.
- kanbanE ruft den Repository-Text nie auf: keine Verbindung, kein Prozess, kein Dateizugriff, kein Link.

## Nicht-funktionale Anforderungen

- Sicherheit: der Repository-Text ist Fremdtext; er wird nie ausgeführt, aufgelöst oder verlinkt, und die Oberfläche zeigt ihn nur als Text. Rechtegrenze wie „Signale der Instanz pflegen“ (ADR-0038, ADR-0040), keine Angriffsmatrix.
- Betrieb: Protokollzeilen `anwendung.angelegt`, `anwendung.geaendert`, `anwendung.entfernt` mit Kürzel und Benutzer, `anwendung.abgewiesen grund=<code>`; Name und Repository-Text stehen nie im Protokoll.
- Anfragekörper über 16 KiB werden vor dem Lesen abgewiesen (Bestand `Jsonanfrage`).

## Akzeptanzkriterien

Vorgeschlagene Testebene je Kriterium in Klammern; die endgültige nennt der entwickler im Bericht. Alle Kriterien sind heute rot: `/api/anwendungen` gibt es nicht (geprüft auf `main` 0842129 und `karte/24` 6ad39ed).

### Eintragen und lesen

- [ ] Gegeben eine eingerichtete Instanz, wenn der Superadmin `kd` („kanbanD“, `ssh://host/kanbanD`) und danach `gw` („gitreviewA“, ohne Repository-Text) einträgt, dann antwortet jedes Eintragen 201, und `GET /api/anwendungen` nennt dem Superadmin wie `mi` genau `gw` („gitreviewA“, `repository: null`) und `kd` („kanbanD“, `ssh://host/kanbanD`) in dieser Reihenfolge; ändert er `kd` auf „kanbanD Server“ ohne Repository-Text, antwortet kanbanE 200 und das Register nennt `kd` mit diesen Werten; entfernt er `kd`, antwortet kanbanE 204, das Register nennt nur noch `gw`, und ein zweites Entfernen antwortet 404 `anwendung.unbekannt`. (Integration gegen den Interactor; Akzeptanztest über den API-Treiber)
- [ ] Gegeben ein lauschender Socket auf einem freien Port P der Testmaschine, wenn der Superadmin `kd` mit `ssh://127.0.0.1:P/kanbanD` und `gw` mit `http://127.0.0.1:P/gitreviewA` einträgt, `kd` auf `git@127.0.0.1:P` ändert, das Register liest und den Abschnitt „Anwendungen“ im Browser öffnet, dann nimmt der Socket keine einzige Verbindung an; Positivkontrolle: ein gezielter Verbindungsaufbau des Tests auf P wird als eine Verbindung gezählt. (Akzeptanztest über API- und Browser-Treiber; dazu Abhängigkeitstest des Topics ohne `System.Net.*`, `System.Diagnostics.Process`, `System.IO`)

### Werte

- [ ] Gegeben eine eingerichtete Instanz, wenn der Superadmin den Repository-Text `ssh://höst/` gefolgt von 489 × `ü` (11 + 489 = 500 Codepunkte) bzw. 499 × `a` gefolgt von `😀` (500 Codepunkte, 501 UTF-16-Einheiten) einträgt, dann antwortet kanbanE 201 und das Register gibt jeden Text Zeichen für Zeichen zurück; ein Text mit 501 Codepunkten, leer, mit Zeilenumbruch, mit Tab oder mit Leerraum am Anfang oder Ende wird mit 400 `anwendung.repository-ungueltig` abgewiesen, die Kürzel `KD`, `k d`, `kd:x`, `abcdefghi` (9 Zeichen) und leer mit 400 `anwendung.kuerzel-ungueltig`, ein Name aus 61 Codepunkten oder leer mit 400 `anwendung.name-ungueltig`; nach jeder Abweisung ist das Register unverändert. (Unit für die Wertregeln über alle Formen; Integration gegen SQL Server für die 500-Codepunkte-Grenze mit `😀`; Akzeptanztest über den API-Treiber für `ssh://höst/…`, Rand-Leerraum und `kd:x`)

### Abweisen

- [ ] Gegeben das Register mit `kd` („kanbanD“), wenn der Superadmin erneut `kd` bzw. `kd2` mit dem Namen „KANBAND“ einträgt, dann antwortet kanbanE 409 `anwendung.kuerzel-vergeben` bzw. 409 `anwendung.name-vergeben`; sind 50 Anwendungen eingetragen, wird die 51. mit 409 `anwendung.zu-viele` abgewiesen; zwei gleichzeitige Eintragungen von `neu` ergeben genau einmal 201 und einmal 409 `anwendung.kuerzel-vergeben`, nie 500. (Integration gegen SQL Server mit Haken zwischen Zählen und Einfügen; Akzeptanztest über den API-Treiber für das doppelte Kürzel)
- [ ] Gegeben das Register mit `kd` („kanbanD“, `ssh://host/kanbanD`), wenn `mi` eine Anwendung einträgt, `kd` ändert oder entfernt, dann antwortet kanbanE jeweils 403 `recht.fehlt` und das Register ist unverändert, `GET /api/anwendungen` antwortet ohne Sitzung 401; das Protokoll enthält zu jeder Abweisung eine Zeile `anwendung.abgewiesen grund=recht.fehlt`, zu jedem Eintragen, Ändern und Entfernen eine Zeile `anwendung.angelegt`/`geaendert`/`entfernt` mit `kd`, aber nie den Namen „kanbanD“ oder den Repository-Text (Probe mit Markenwort als Name und Text, Positivkontrolle mit gezielt geschriebenem Markenwort). (Integration gegen den Interactor; Akzeptanztest über den API-Treiber)

### Im Browser

- [ ] Gegeben eine eingerichtete Instanz und der angemeldete Superadmin, wenn er in den Einstellungen der Instanz unter „Anwendungen“ `kd` („kanbanD“, `ssh://host/kanbanD`) und `xs` („Probe“, `javascript:alert(1)`) einträgt, dann stehen beide mit Kürzel, Name und Repository-Text in der Liste, jeder Text als Text und in keinem Link; ein zweites `kd` zeigt in Worten, dass das Kürzel vergeben ist, und die Eingabe bleibt stehen; beim Ändern ist das Kürzel nicht änderbar; Entfernen fragt nach und nimmt die Anwendung erst nach Bestätigung aus der Liste. (Browser-E2E: Browser-Eigenes — Fremdtext als Text statt Link, Fehlerpfad durch die Oberfläche; kein Hot Path)

## Betroffene Verzeichnisstruktur

- Topic `Anwendungsregister`: `Source/KanbanE.BL/Anwendungsregister/` — Wertregeln, Repository mit SQL, Auskunft und Interactors (A00089); Migration in `Source/KanbanE.BL/Migrationen/`.
- Topic `Benutzer`: `Source/KanbanE.BL/Benutzer/Instanzrecht.cs` (+ `DarfAnwendungsregisterPflegen`).
- Host: `Source/KanbanE.Web/Anwendungsregister/Anwendungsendpunkt.cs`; Oberfläche in `Source/KanbanE.Web/wwwroot/` (Einstellungen der Instanz, Abschnitt Anwendungen).
- Tests: `Source/KanbanE.BL.Tests/Anwendungsregister/` (Unit, Abhängigkeitstest), `Source/KanbanE.BL.IntegrationTests/Anwendungsregister/`, `Source/KanbanE.AcceptanceTests/Testfaelle/Anwendungsregister/` und Testsprache.

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (B0371–B0377) und ADR-0040; welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler.

1. **Endpunkte** `GET|POST /api/anwendungen`, `PUT|DELETE /api/anwendungen/{kuerzel}` (B0375) — Sitzung, Körpergrenze, JSON an der Grenze, dann der Interactor
2. **Pflegen** (B0374), billig vor teuer:
   - 2.1 Recht (`Instanzrecht.DarfAnwendungsregisterPflegen`)
   - 2.2 Wertregeln (B0371)
   - 2.3 eine Transaktion (B0372): Zählen und Einfügen unter `UPDLOCK, HOLDLOCK` bzw. Ändern/Löschen; Verletzung 2627/2601 → 409
   - 2.4 Protokollzeile, Ergebnis
3. **Lesen** (B0373): `Anwendungsauskunft.LiesAsync()` und `KenntAsync(kuerzel)` — die eine Lesestelle für I0078, I0108, I0122
4. **Oberfläche** nach Artboard D0004, Abschnitt Anwendungen (B0376)

Artboard: `Dokumentation/Wireframes/D0004.dc.html`, Abschnitt „Anwendungen“ — heute nur als Navigationseintrag; der gestalter ergänzt ihn vor dem Bau der Oberfläche (Liste, leer, lädt, Ladefehler, Eintragen/Ändern, Entfernen-Bestätigung, Zustände 400 je Feld, 403, 409).

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** Bindung in `Webanwendung.cs` neben `Signaleendpunkt`; Migration; Endpunktliste.

- `Anwendungskuerzel`, `Anwendungsname`, `Repositorytext` (Operation, pur) — Text → gültiger Wert oder Abweisungscode; Länge in Codepunkten.
- `AnwendungRepository` (Ressource) — Lesen nach Kürzel, Anlegen mit Obergrenze, Ändern, Löschen; Unique-Verletzung als Ausgang.
- `Anwendungsauskunft` (Interactor Lesen) — `LiesAsync()`, `KenntAsync(kuerzel)`.
- Interactor je Operation (Anlegen, Ändern, Entfernen) mit `AngemeldeterBenutzer`; Ergebnis als Ausgang, kein Wurf an den Endpunkt.
- `Anwendung` (DTO, immutable), `Anwendungsliste` (benannte Collection).

### Änderungen an bestehenden Klassen

- `Instanzrecht`: `DarfAnwendungsregisterPflegen` (rein, `IstSuperadmin`).
- Endpunktliste und API-Beschreibung (`/api/endpunkte`, `.Beschreibe/.Fehler`).

### Bauhinweise für den entwickler

- **Rebase vor dem Bau** auf `main` nach dem Merge von #13, #22 und #23: #13 bringt die Einrichtungssperre (`/api/anwendungen` erst im Zustand `abgeschlossen`) und die zentrale Testhilfe „eingerichtete Instanz“ (B0350), Ausgangszustand aller Tests dieser Karte; #22 bringt das Muster `Signaleendpunkt` und den Rahmen der Einstellungen; #23 bringt die Erweiterungen von `Instanzrecht` und das Muster `KlassenRepository`.
- **Migrationsnummer beim Bau prüfen**: `main` endet heute bei `0009_ablage.sql`, #22 und #23 bringen je eine — nächste freie Nummer auf dem Stand nach dem Rebase nehmen.
- **Test zuerst**, in dieser Reihenfolge (Bauhinweis des architekt): Wertregeln (Unit, mit `😀` an der Grenze) → Abhängigkeitstest des Topics → Migration und Repository (Integration gegen SQL Server: Index ohne Groß/Klein, Obergrenze, Gleichzeitigkeit mit Haken zwischen Zählen und Einfügen, nicht nur Threads; 500 Codepunkte mit `😀` rundlaufen lassen) → Interactors → Endpunkte mit Protokollzeilen (Akzeptanz, Socket-Probe) → Oberfläche (Browser).
- **Spaltenbreite**: `NVARCHAR(500)` zählt UTF-16-Einheiten, 500 Codepunkte mit einem Zeichen außerhalb der Grundebene passen nicht hinein (abgewiesen mit 500 oder still abgeschnitten). Die Spalte so breit wählen, dass 500 Codepunkte immer passen (`NVARCHAR(1000)`), die Grenze prüft `Repositorytext`; beim Namen ebenso.
- **Socket-Probe muss rot werden können**: Positivkontrolle im selben Test, Ende ereignisgenau (nach der letzten Antwort bzw. dem Laden der Seite), keine feste Wartezeit als Urteil; ein Mutant, der den Text per `HttpClient` abruft, macht sie rot.
- **Nie trimmen, nie normalisieren**: Rand-Leerraum abweisen; keine Unicode-Normalisierung (`ü` als ein oder zwei Codepunkte kommt zurück, wie er kam).
- **Erst zeichnen, dann bauen**: B0376 erst, wenn der gestalter Artboard D0004 um den Abschnitt Anwendungen ergänzt hat; Fehlertexte kommen aus dem Artboard. Text nur über `textContent`, nie `href`, `src` oder `innerHTML`.
- **Körpergrenze** fürs Gate: `Content-Length: 16385` und chunked 1 MiB an `POST` und `PUT` → 413 `anfrage.zu-gross`.
- **Entfernen ohne Bindungsprüfung**: Bindungen gibt es erst mit I0078; dort kommen Fremdschlüssel ohne Kaskade und 547 → 409 `anwendung.gebunden` (Notiz an I0078 in der WBS).

## Tests

Nach Skill `test-pyramide` und der Regel „Interactor je Interaction, E2E nur für den Hot Path“.

**Kandidaten für Unit Tests:** `Anwendungskuerzel`, `Anwendungsname`, `Repositorytext` — reine Regeln; Abhängigkeitstest des Topics.
**Integration:** Migration, `AnwendungRepository`, `Anwendungsauskunft`, Interactors gegen SQL Server.
**E2E:** API-Akzeptanz für die Kriterien 1–5 (Auswahl); Browser für Kriterium 6 und den Browser-Anteil von Kriterium 2 (Fremdtext als Text, kein Abruf beim Anzeigen).

## Abhängigkeiten

- Abhängig von: R00005 Anmelden und abmelden (I0014, Sitzung); R00028 Ablageordner festlegen (I0013, Einrichtungssperre und Testhilfe); R00030 Signale der Instanz pflegen (I0022, Muster und Rahmen der Einstellungen — Code noch nicht auf `main`); R00031 Klassen-Vorgabe der Instanz pflegen (I0023, `Instanzrecht`, Muster — Code noch nicht auf `main`); ADR-0040, ADR-0038, ADR-0020; Architektur A00089, A00021.
- Blockiert: I0078 Anwendungen binden, I0108 Herkunft setzen und entfernen, I0122 Commit-Verweise hinterlegen (lesen über `Anwendungsauskunft`).

## Offene Fragen

- Keine für den Bau. Entschieden (Director #24, 2026-12-01, nach Empfehlung des architekt): Entfernen scheitert ab I0078 mit 409, solange ein Board bindet, das Lösen regelt I0078; Kürzel 1–8 Kleinbuchstaben und Ziffern; alle Angemeldeten, auch Agenten, lesen den Repository-Text.
- Vorläufig (planer, Karte #24): Längen zählen in Codepunkten, nicht in UTF-16-Einheiten; Key-Kriterien entfallen hier (siehe Notizen).
- An den fachspezialist: Begriffe „Anwendung“, „Anwendungskürzel“, „Repository-Text“ ins Glossar, mit Abgrenzung zu D00041 „Kürzel“ der Person.

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser: Boards sollen Anwendungen binden (I0078), Aufgaben ihre Herkunft als `kd:I0007` nennen (I0108) und Commits als `kd:3f2a9c1` (I0122) — und jede dieser Interactions weist ein „nicht registriertes Kürzel“ mit 400 ab; heute gibt es kein Register, gegen das sie prüfen könnten. Wenn der Superadmin die Anwendungen an einer Stelle pflegt, die alle drei über dieselbe Auskunft lesen, dann bedeutet `kd` überall dasselbe, und ein Tippfehler wie `kb` fällt beim Eintragen auf statt in der Historie zu bleiben. Weil der Repository-Text nur gespeichert und unverändert zurückgegeben, nie aufgerufen wird, finden Menschen und Agenten das Repository, ohne dass kanbanE eine Verbindung nach außen öffnet oder einen Link in die Oberfläche setzt. Der Hebel liegt hier, weil das Register vor jeder Bindung und jeder Herkunft da sein muss.

## Missing-Docs

- Keine.

## Notizen

**Verworfene Alternativen** (aus ADR-0040, dort mit Begründung):
- JSON-Einstellungszeile — Eindeutigkeit nur im Code, kein Fremdschlüssel von der Bindung.
- Entfernen mit Kaskade auf die Bindungen — still unumkehrbar; verwaiste Bindung — bricht „bindet registrierte Anwendungen“.
- Kürzel änderbar mit Nachziehen — schreibt in fremde Aufgaben.

**Außerhalb dieses Slices:** Bindung an Boards und 409 `anwendung.gebunden` (I0078), Herkunft (I0108), Commit-Verweise (I0122). API-Keys gibt es noch nicht (I0028, I0031); sobald es sie gibt, liest ein Key das Register mit 200 und bekommt beim Pflegen 403 `recht.fehlt` (ADR-0040) — als Kriterium heute nicht prüfbar.

**Umfang:** I0024: 7 Bubbles — 4 Standardmuster (2h), 3 unklar (2–4h): 14–20h, Hypothesen-Zählung aus der Untergrenze je Bubble, ungemessen (Richtwerte).
