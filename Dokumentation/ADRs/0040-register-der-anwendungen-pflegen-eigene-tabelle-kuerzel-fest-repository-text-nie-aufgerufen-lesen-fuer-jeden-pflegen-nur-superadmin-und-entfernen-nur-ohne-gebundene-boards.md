# ADR-0040: Register der Anwendungen pflegen — eigene Tabelle, Kürzel fest, Repository-Text nie aufgerufen, Lesen für jeden Angemeldeten, Pflegen nur Superadmin, Entfernen nur ohne gebundene Boards

**Status**: Akzeptiert
**Datum**: 2026-12-01
**Entscheider**: Claude (autonom, architekt, Auftrag Director, Karte #24)
**Kontext-Anforderung**: — (WBS I0024; Auftrag „Anwendungen“ und „Superadmin“; Vision Leitplanken 2, 11)
**Erprobt durch**: — (jede Festlegung ist am Bau prüfbar; „greift nie auf den Text zu“ prüft ein Test mit lauschendem Socket und ein Abhängigkeitstest des Topics)
**Ergänzt**: ADR-0038 und ADR-0039 (gleiche Seite D0004, gleiche Form, gleiche Rechtelinie), ADR-0020 (Form des Kürzels)

## Kontext

Der Auftrag: „Ein Register führt je Anwendung Kürzel und Name, z.B. `kd: kanbanD`, wahlweise mit einer Angabe zum Repository als Text … kanbanE greift auf kein Repository zu; die Angabe ist nur für Menschen und Agenten. Ein Board bindet 0:N registrierte Anwendungen … Die Herkunft einer Aufgabe nennt die Anwendung mit Kürzel, z.B. `kd:I0007`; kanbanE löst sie nicht auf.“ Nur der Superadmin pflegt das Register. Fertig-Kriterium I0024: der Superadmin trägt `kd: kanbanD` mit `ssh://host/kanbanD` ein, die API liefert Kürzel, Name und Text unverändert, kanbanE greift nie auf den Text zu, ein doppeltes Kürzel wird mit 409 abgewiesen.

Leser des Registers: I0078 (Board bindet „registrierte“ Anwendungen, nicht registriertes Kürzel → 400), I0108 (Herkunft `kd:I0007`, unbekanntes Kürzel → 400), I0122 (Commit-Verweise `<kürzel>:<hash>`, unbekanntes Kürzel → 400, alles oder nichts). Bestand: Muster von ADR-0038/0039 (Tabelle je Vorgabe, Topic, `Instanzrecht`, Körpergrenze 16 KiB, Fehlerform `{code}`), Kürzelregel der Person (ADR-0020: `^[a-z0-9]{1,8}$`), Artboard D0004 mit Navigationseintrag „Anwendungen“, aber ohne Abschnitt. Kein Register-Code im Bestand. Referenz kanbanD hat kein Register (Herkunft ist Freitext); keine Übernahme.

Die Karte öffnet **keine neue Zugriffsgrenze**: dieselbe Grenze wie ADR-0038 (Superadmin, Sitzung, kurze Texte). Besonderheit: der Repository-Text ist **Fremdtext, der nie ausgeführt, aufgelöst oder verlinkt wird** — das ist die Grenze, die zu halten ist (kein SSRF, kein `javascript:`-Link, kein Git-Aufruf). Keine Angriffsmatrix; der security-reviewer prüft im Bau-Review Rechte und diese Nicht-Nutzung.

## Optionen

### Frage 1 — Speicherung

**A: Tabelle `dbo.Anwendung`, eine Zeile je Anwendung, Kürzel als Schlüssel. Gewählt.** Stärke: Eindeutigkeit hält die Datenbank (auch bei zwei gleichzeitigen Aufrufen); die Bindung (I0078) und die Herkunftsprüfung lesen über eine Stelle; Fremdschlüssel von der Bindungstabelle ist möglich. Schwäche: eine Migration mehr (bewusst, wie ADR-0038).
**B: JSON-Dokument in einer Einstellungszeile.** Schwäche wie ADR-0038 B (Eindeutigkeit im Code, Wettlauf, kein Fremdschlüssel von der Bindung). Verworfen.

### Frage 2 — Entfernen einer Anwendung, die Boards binden

Verweise an Aufgaben (Herkunft, Commit-Verweise) sind **Text** und tragen das Kürzel ohne Fremdschlüssel; sie bleiben unberührt (wie Signale und Klassen). Offen ist nur die **Bindung** (I0078), die als „registrierte Anwendung“ verweist.

**A: Entfernen verweigern, solange ein Board die Anwendung bindet — 409 `anwendung.gebunden` mit Zahl der Boards. Gewählt.** Die Bindungstabelle (I0078) trägt einen Fremdschlüssel auf `dbo.Anwendung` ohne Kaskade; die Datenbank hält es, der Interaktor fängt die Verletzung (547) und meldet 409. Stärke: nie eine Bindung an eine nicht registrierte Anwendung; ein Fehlklick löscht keine Konfiguration fremder Boards; Tippfehler lassen sich ändern (Name, Repository) statt löschen. Schwäche: ein Board-Administrator, der nie entbindet, hält eine Anwendung im Register fest; wer entbindet, entscheidet I0078 (Empfehlung: auch der Superadmin darf Bindungen lösen).
**B: Bindungen mit entfernen (Kaskade).** Schwäche: still unumkehrbar, ein Wiederanlegen bringt die Bindungen nicht zurück; die Bestätigung bräuchte eine Zahl, die I0024 nicht kennt. Verworfen.
**C: Nichts tun, Bindung bleibt verwaist.** Schwäche: bricht „bindet registrierte Anwendungen“. Verworfen.

I0024 baut das Entfernen **ohne** Bindungsprüfung (es gibt keine Bindungstabelle, 404/204); der Vertrag steht hier, I0078 ergänzt Fremdschlüssel, Fangen von 547 und die Zeile „409 `anwendung.gebunden`“ samt Test. Bis I0078 kann nichts binden, die Lücke ist leer.

### Frage 3 — Kürzel ändern

**A: Kürzel fest; ändern heißt entfernen und neu anlegen. Gewählt.** Herkunft und Commit-Verweise tragen es als Text; ein Umbenennen ließe sie ins Leere zeigen, ohne dass kanbanE sie nachziehen darf (es löst nicht auf). Nur Name und Repository-Text sind änderbar. Kein Trigger (anders als Person): Entfernen ist erlaubt, ein Trigger schützte nichts.
**B: Kürzel änderbar mit Nachziehen in allen Verweisen.** Schreibt in fremde Aufgaben, Historienflut. Verworfen.

### Entschieden ohne echte Wahl

- **Recht und Weg wie ADR-0038**: Lesen jeder angemeldete Aufrufer (Sitzung **oder** Key — Agenten brauchen die Kürzel, I0108), Pflegen nur Superadmin mit Sitzung; Key → 403 `recht.fehlt`; `Instanzrecht.DarfAnwendungsregisterPflegen(benutzer)` rein (`IstSuperadmin`).
- **Kürzel**: `^[a-z0-9]{1,8}$` (Regel der Person, ein Zeichenvorrat; kein `:` und kein Leerraum, sonst wird `kd:I0007` mehrdeutig); eindeutig durch Primärschlüssel, binär verglichen (`_BIN2`). Keine reservierten Kürzel.
- **Name**: nach Trimmen 1–60 Zeichen, keine Steuer- und Zeilenumbruchzeichen, eindeutig ohne Beachtung von Groß/Klein (`Latin1_General_100_CI_AS_SC`, wie ADR-0038), 409 `anwendung.name-vergeben`.
- **Repository-Text**: optional; fehlt er oder ist er `null`, steht `null`. Sonst 1–500 Codepunkte, **keine Steuer- und Zeilenumbruchzeichen, kein Leerraum am Anfang oder Ende** (ein Trimmen würde „unverändert“ verletzen; deshalb abweisen statt verändern), 400 `anwendung.repository-ungueltig`. Keine Prüfung auf Adressform (`ssh://`, `https://`, `git@…`, ein Pfad, ein Satz sind gleich gültig), keine Eindeutigkeit. Die Antwort gibt ihn Zeichen für Zeichen zurück; ein leerer Text gilt als ungültig (nicht gesetzt = `null`).
- **Nie aufgerufen**: das Topic hat keine Abhängigkeit auf Netz, Prozess, Dateisystem oder Git; die Oberfläche zeigt den Text als **Text** (`textContent`, kein `<a href>`, kein Kopieren in Adresse oder Markup). Kein Hinweis „erreichbar“ oder „geprüft“.
- **Obergrenze** 50 (409 `anwendung.zu-viele`). **Reihenfolge**: nach Kürzel aufsteigend (binär), kein Umsortieren (Register, kein Menü mit Rang).
- **Keine Historie, kein Ereignisstrom**, Protokollzeilen `anwendung.angelegt/geaendert/entfernt` (Kürzel, Benutzer; nie Name oder Repository-Text) und `anwendung.abgewiesen grund=<code>`; `GeaendertAm`/`GeaendertVonBenutzerId`. Lesen `Cache-Control: no-cache`. Letzter Schreiber gewinnt beim Ändern.

## Entscheidung

**Gewählt: 1 A (Tabelle), 2 A (Entfernen nur ohne gebundene Boards, Vertrag für I0078), 3 A (Kürzel fest).**

### Form der Schnittstelle (Topic `Anwendungsregister`, Host `Anwendungsregister/Anwendungsendpunkt`)

| Aufruf | Antwort |
|---|---|
| `GET /api/anwendungen` | 200 `{ "anwendungen": [ {kuerzel, name, repository} … ] }`, nach Kürzel; `repository` ist Text oder `null` |
| `POST /api/anwendungen` `{kuerzel, name, repository?}` | 201 die angelegte Anwendung |
| `PUT /api/anwendungen/{kuerzel}` `{name, repository?}` | 200 die geänderte Anwendung (`name` Pflicht; fehlt `repository` oder ist `null`, wird der Text entfernt) |
| `DELETE /api/anwendungen/{kuerzel}` | 204 |

Abweisungen (Reihenfolge 401, 403, 413/415, 400, 404, 409; alle `{code}`): 401 ohne Sitzung (Lesen auch mit Key); 403 `recht.fehlt` für Nicht-Superadmin und für einen Key beim Pflegen; 413 `anfrage.zu-gross` (16 KiB, vor dem Lesen); 415 `anfrage.kein-json`; 400 `anfrage.ungueltig` (auch unbekannte Felder, `kuerzel` im Körper des `PUT`), `anwendung.kuerzel-ungueltig`, `anwendung.name-ungueltig`, `anwendung.repository-ungueltig`; 404 `anwendung.unbekannt`; 409 `anwendung.kuerzel-vergeben`, `anwendung.name-vergeben`, `anwendung.zu-viele`, ab I0078 `anwendung.gebunden`. Body-Grenze nach Projektregel: Grenzprobe fürs Gate `Content-Length: 16385` und chunked 1 MiB.

### Ablauf (Interaktor je Operation im Topic)

Recht prüfen → Eingabe prüfen (rein: `Anwendungskuerzel`, `Anwendungsname`, `Repositorytext`) → eine Transaktion: Zählen und Einfügen mit `UPDLOCK, HOLDLOCK` bzw. Ändern/Löschen der Zeile; Verletzung des Unique-Index/Primärschlüssels (2627/2601) wird 409, nie 500 → Protokollzeile → Ergebnis. Lesestelle `Anwendungsauskunft`: `LiesAsync()` und `KenntAsync(kuerzel)` (für I0078, I0108, I0122; vergleicht binär, Kleinschreibung ist Teil der Form). Zeit über `TimeProvider`.

### Datenmodell

`dbo.Anwendung (Kuerzel VARCHAR(8) PK _BIN2, Name NVARCHAR(60) NOT NULL, Repository NVARCHAR(500) NULL, GeaendertAm DATETIMEOFFSET NOT NULL, GeaendertVonBenutzerId INT NOT NULL → Benutzer)`; `UX_Anwendung_Name` mit `Latin1_General_100_CI_AS_SC`. Migration: nächste freie Nummer beim Bau (nach #13, #22, #23 prüfen). **Kein** Fremdschlüssel von Aufgaben; ein Fremdschlüssel von der Bindung (I0078) ist vorgesehen.

### Oberfläche

Dialog D0004, Abschnitt „Anwendungen“ (Navigationseintrag besteht im Artboard; Vorlage `Auftrag/Wireframes/Instanz.html` hat ihn nur als Eintrag). **Das Artboard D0004 ist um den Abschnitt zu ergänzen** (gestalter, vor dem Bau der Oberfläche): Liste (Kürzel in Festschrift, Name, Repository-Text als Text, nie als Link), leer, lädt, Ladefehler, Anlegen/Ändern (Kürzel beim Ändern gesperrt), Entfernen mit Bestätigung, Zustände 400 (je Feld), 403, 409 (Kürzel vergeben, Name vergeben, ab I0078 „von N Boards gebunden“).

## Konsequenzen

- Neues Topic `Anwendungsregister` (A00089), Datenhoheit über `dbo.Anwendung`; I0078, I0108, I0122 lesen über `Anwendungsauskunft`, schreiben nie.
- `Instanzrecht` bekommt `DarfAnwendungsregisterPflegen`.
- I0078 ergänzt den Fremdschlüssel von der Bindung, das Fangen von 547 → `anwendung.gebunden` und die Frage, wer Bindungen anderer Boards lösen darf (Empfehlung: auch der Superadmin).
- Kürzel der Anwendungen und der Personen sind getrennte Namensräume (`kd:` Herkunft, `@mi` Person); ein gleiches Kürzel in beiden ist erlaubt.
- Bau nach #13: die Einrichtungssperre lässt `/api/anwendungen` erst im Zustand `abgeschlossen` durch; die zentrale Testhilfe „eingerichtete Instanz“ aus #13 ist der Ausgangszustand aller Tests dieser Karte.

## Pre-Mortem

- *Es ist gescheitert, weil* jemand dem Repository-Text später „hilfsweise“ einen Link oder eine Erreichbarkeitsprobe gab. Gegenmittel: Abhängigkeitstest des Topics (kein `System.Net.*`, `System.Diagnostics.Process`, `System.IO`), Akzeptanztest mit lauschendem Socket, Oberflächentest „kein `<a>`“.
- *…weil* „unverändert“ durch Trimmen oder Normalisieren verletzt wurde. Gegenmittel: Rand-Leerraum wird abgewiesen, nicht entfernt; Test mit Unicode (`ssh://höst/ü`), 500 Zeichen genau, Rückgabe byte-gleich.
- *…weil* zwei parallele Anlegungen desselben Kürzels 500 lieferten. Gegenmittel: 2627/2601 → 409, Test mit Haken zwischen Zählen und Einfügen.
- *…weil* eine Anwendung nach Entfernen mit anderer Bedeutung unter demselben Kürzel neu angelegt wurde und alte Herkunftstexte falsch deuten. Gegenmittel: benannt; Herkunft ist Text ohne Auflösung, die Folge ist Verwechslung durch Menschen, nicht durch kanbanE.
- *…weil* eine Anwendung nie entfernt werden konnte, weil ein Board gebunden blieb. Gegenmittel: I0078 regelt das Lösen durch den Superadmin; PO-Frage 1.
- *…weil* I0108 und I0122 das Register je Aufruf einzeln befragten (Wettlauf, N Lesungen). Gegenmittel: `Anwendungsauskunft.KenntAsync` und `LiesAsync` als eine Lesestelle; I0122 liest die Liste einmal.

## Fragen an den PO (mit Empfehlung)

1. Darf das Entfernen einer Anwendung scheitern, solange ein Board sie bindet (409), und soll der Superadmin Bindungen lösen dürfen? Empfehlung: ja und ja.
2. Genügt ein Kürzel aus 1–8 Kleinbuchstaben und Ziffern (wie Personen, `kd`, `gw`)? Empfehlung: ja.
3. Dürfen alle Angemeldeten (auch Agenten mit Key) den Repository-Text lesen? Empfehlung: ja, er ist für „Menschen und Agenten“ gedacht.

## Quellen / Bezuege

`Dokumentation/Auftrag/kanbanE-auftrag.md` (Anwendungen, Superadmin, Commit-Verweise), WBS I0024, I0078, I0108, I0122, ADR-0038, ADR-0039, ADR-0020 (Kürzelform), Artboard `Dokumentation/Wireframes/D0004.dc.html` (Navigation).
