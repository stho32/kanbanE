---
id: R00015
status: Neu
datum: 2026-11-30
---

# R00015: Release ausliefern

## Beschreibung

Der Betreiber setzt auf `main` einen Tag wie `v1.2.3`. Daraus entsteht auf GitHub genau ein Release mit einem selbstständigen Programm für Windows und einem für Linux sowie einer Prüfsummendatei. Wer kanbanE auf einem Server im LAN einrichtet, lädt das Paket seiner Plattform, prüft die Prüfsumme und entpackt es. Dann legt er die Konfiguration nach dem mitgelieferten Beispiel an und startet das Programm von Hand, ohne dass auf dem Rechner .NET installiert ist. `GET /api/instanz` nennt danach die Version des Tags. Ein Tag, der keine Version ist, erzeugt nichts, und ein Probelauf prüft den Ablauf ohne Release.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 (kanbanE auf einem Server im LAN), Leitplanken 1 (ein Prozess, Oberfläche eingebettet), 2 (SQL Server bleibt Voraussetzung und liegt nicht im Paket), 13 (CLI-Programm, von Hand gestartet, kein Dienst), 14 (MIT, Lizenz geht mit) und 15 (HTTPS mit eigener Zertifizierungsstelle beim ersten Start).

Hinweis zum Domänenwissen: Die Begriffe „Release“ und „Paket“ fehlen im Glossar. Diese Anforderung nennt ein **Release** die Veröffentlichung zu einem Tag. Ein **Paket** ist das Archiv einer Plattform (Offene Fragen).

### Domänenbezug
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Einrichtung](../Dokumentation/Domaenenwissen/D00012-einrichtung.md)
- [Protokollzeile](../Dokumentation/Domaenenwissen/D00024-protokollzeile.md)
- [Ereignisname (Protokoll)](../Dokumentation/Domaenenwissen/D00026-ereignisname-protokoll.md)

## User Stories

### US-1

**Ein Tag wird zum Release**

Als Betreiber des Repositories `stho32/kanbanE` möchte ich mit einem Tag auf `main` ein Release auslösen, damit jede ausgelieferte Version genau einem geprüften Stand entspricht und ich nichts von Hand bauen muss.

**Szenario: Tag auf main**
- **Gegeben** der Stand von `main` hat ein grünes Gate, und es gibt noch keinen Tag `v1.2.3`
- **Wenn** ich `v1.2.3` auf diesen Commit setze und pushe
- **Dann** steht nach dem Lauf des Workflows auf GitHub genau ein Release `v1.2.3` mit `kanbanE-1.2.3-win-x64.zip`, `kanbanE-1.2.3-linux-x64.tar.gz` und `SHA256SUMS.txt`
- **Und** `gh attestation verify kanbanE-1.2.3-linux-x64.tar.gz -R stho32/kanbanE` bestätigt die Herkunft

Prüfweg: nur auf GitHub — durch den Betreiber nach dem ersten Tag, kein Test dieser Karte.

### US-2

**Ohne .NET starten und die Version sehen**

Als Superadmin, der kanbanE auf einem Linux-Server im LAN einrichtet, möchte ich das Paket entpacken und starten können, ohne .NET zu installieren, damit ich nur SQL Server und das Paket brauche und sehe, welche Version läuft.

**Szenario: Paket prüfen, entpacken, starten**
- **Gegeben** ein Rechner ohne .NET mit `libicu` und einem erreichbaren SQL Server, darauf `kanbanE-1.2.3-linux-x64.tar.gz` und `SHA256SUMS.txt` aus dem Release
- **Wenn** ich `sha256sum -c --ignore-missing SHA256SUMS.txt` aufrufe, das Archiv entpacke, `kanbanE.beispiel.json` als `kanbanE.json` mit meiner Datenbank und einem freien Port anlege und `./kanbanE` starte
- **Dann** meldet die Prüfsumme `OK`, die Startzeile nennt `version="1.2.3"`, und `GET https://<adresse>:<port>/api/instanz` nennt `"version": "1.2.3"`
- **Und** die Startseite erscheint mit ihrer Schrift, und die Einrichtung des Superadmin ist offen

### US-3

**Ein Tag, der keine Version ist, erzeugt nichts**

Als Betreiber möchte ich, dass ein vertippter Tag kein Release erzeugt, damit nie ein Programm mit einer falschen oder unklaren Version ausgeliefert wird.

**Szenario: Tag ohne Patch-Nummer**
- **Gegeben** das Veröffentlichungsskript auf dem Entwicklungsrechner
- **Wenn** ich es mit `linux-x64`, dem Tag `v1.2` und einem leeren Zielordner aufrufe
- **Dann** endet es mit einem Fehler, die Meldung nennt `v1.2` und die erwartete Form `v<major>.<minor>.<patch>`, und der Zielordner bleibt leer

### US-4

**Probelauf ohne Release**

Als Betreiber möchte ich den Workflow ohne Tag ausprobieren, damit ich einen Fehler im Workflow finde, bevor ein echtes Release scheitert.

**Szenario: Probelauf per Hand**
- **Gegeben** der Workflow auf GitHub
- **Wenn** ich ihn per Hand mit der Version `0.0.0` starte
- **Dann** bauen und prüfen beide Plattformen, beide Archive liegen als Artefakte am Lauf, und es entsteht weder ein Release noch ein Tag

Prüfweg: nur auf GitHub — durch den Betreiber, kein Test dieser Karte.

### US-5

**Klare Meldung, wenn der Start nicht geht**

Als Superadmin, der das Windows-Paket zum ersten Mal startet, möchte ich bei einem belegten Port oder einer nicht erreichbaren Datenbank eine klare Meldung und einen Exit-Code bekommen, damit ich die Ursache finde, ohne zu raten.

**Szenario: Port belegt**
- **Gegeben** das entpackte Windows-Paket auf einem Rechner ohne .NET, eine `kanbanE.json` mit Port 51234, und Port 51234 ist von einem anderen Programm belegt
- **Wenn** ich `kanbanE.exe` starte
- **Dann** endet es mit Exit-Code 4, und die Meldung nennt Port 51234

**Szenario: Datenbank nicht erreichbar**
- **Gegeben** dasselbe Paket mit freiem Port und der Datenbank `Server=127.0.0.1,1;…;Password=<geheim>`
- **Wenn** ich `kanbanE.exe` starte
- **Dann** endet es mit Exit-Code 5, und weder Meldung noch Protokoll enthalten das Passwort

## Funktionale Anforderungen

- Der Workflow `.github/workflows/release.yml` läuft bei einem Tag `v<major>.<minor>.<patch>` und per Hand (`workflow_dispatch` mit der Eingabe `version`). Nur ein Tag erzeugt ein Release.
- Die Version hat genau eine Quelle, den Tag: `v1.2.3` ergibt `1.2.3` in Programm, Paketname und Release. Ohne Tag gebaute Stände melden weiter `0.1.0` aus `Source/Directory.Build.props`.
- Gültig ist nur `^v(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$`; jede andere Form bricht ab, bevor gebaut wird. Vorabversionen (`-rc1`) gibt es nicht.
- Je Plattform (`win-x64`, `linux-x64`) entsteht ein selbstständiges Einzeldatei-Programm ohne Trimmen, ohne Kompression und ohne Invariant-Globalisierung (ADR-0023, Entscheidung 2).
- Ein Paket enthält genau einen Ordner `kanbanE-<version>-<rid>/` mit dem Programm (`kanbanE` bzw. `kanbanE.exe`), `kanbanE.beispiel.json`, `LIESMICH.md` und `LICENSE`; Linux als `tar.gz`, Windows als `zip`.
- `kanbanE.beispiel.json` nennt alle Schlüssel der Konfiguration mit Platzhaltern und enthält kein Geheimnis.
- `LIESMICH.md` nennt die Voraussetzungen (SQL Server, unter Linux `libicu` und OpenSSL), den Start von Hand, das Vertrauen des Stammzertifikats, dass kanbanE kein Dienst ist, die Warnung von SmartScreen ohne Signatur und `DOTNET_BUNDLE_EXTRACT_BASE_DIR` für einen gesperrten Temp-Ordner.
- Ein Release entsteht erst, wenn beide Programme gebaut und gestartet sind, in einem Schritt mit beiden Archiven, `SHA256SUMS.txt` und der Herkunftsbescheinigung.
- Ein Tag, dessen Commit nicht auf `main` liegt, erzeugt kein Release.

## Nicht-funktionale Anforderungen

- Sicherheit (Lieferkette): Der Workflow liest mit `contents: read`. Nur der Job `veroeffentlichen` bekommt `contents: write`, `id-token: write` und `attestations: write`. Er nutzt nur Aktionen aus `actions/` und `gh`, keine fremde Aktion. Prüfsummen stehen im Format von `sha256sum -c`.
- Sicherheit (Geheimnisse): Kein Paket enthält ein Passwort, einen Schlüssel oder ein Zertifikat. Zertifikate entstehen beim ersten Start neben der Konfiguration (ADR-0005).
- Größe: Ein Programm ist rund 110 MB groß, ein Archiv rund 47 MB (Probe ADR-0023). Dafür gibt es kein Gate; Trimmen ist ausgeschlossen, weil es `GET /api/instanz` mit 500 bricht.
- Betrieb: Das Paket startet kein Dienst und öffnet keinen Browser (Leitplanke 13, R00001).

## Akzeptanzkriterien

In Klammern steht die vorgeschlagene Testebene je Kriterium; die endgültige nennt der entwickler im Bericht. „Das Programm aus `v1.2.3`“ heißt: gebaut mit `Auslieferung/veroeffentlichen.sh linux-x64 v1.2.3 <ziel>` und gestartet über `KANBANE_PROGRAMM` mit bereinigter Umgebung (kein `DOTNET_ROOT`, `PATH` ohne Ordner mit `dotnet`). Auf dem Entwicklungsrechner ist alles mit Linux prüfbar. Was nur auf GitHub geht, trägt den Prüfweg „nach dem ersten Tag durch den Betreiber“ und ist kein blockierender Test dieser Karte. Die Karte setzt keinen Tag, pusht nicht und startet keinen Workflow.

### Version

- [ ] Gegeben das Programm aus `v1.2.3` und eine leere Test-Datenbank, wenn es startet, dann nennt `GET /api/instanz` die Version `1.2.3`, und die Protokollzeile `start.bereit` nennt `version="1.2.3"`. Ohne Skript gebaut nennt dasselbe Programm `0.1.0`; ein Test, der nur die Form `\d+.\d+.\d+` prüft, reicht nicht. (Akzeptanztest, Kategorie `Auslieferung`, gegen das veröffentlichte Programm)
- [ ] Gegeben das Veröffentlichungsskript, wenn es mit den Tags `v1.2`, `1.2.3`, `v1.2.3-rc1`, `v1.2.3.4`, `v01.2.3`, `v1.2.3 ` (Leerzeichen) und einem leeren Tag aufgerufen wird, dann endet es jedes Mal mit einem Exit-Code ungleich 0, nennt den Tag und die erwartete Form, und der Zielordner bleibt leer. `v0.0.0` und `v10.0.27` lässt die Prüfung durch (`10.0.27`, nicht `10.0.2`). (Akzeptanztest gegen das Skript im Gate auf Linux, kein Bau nötig; die gültigen Grenzfälle über die Prüfung der Form allein)

### Start ohne .NET

- [ ] Gegeben das Programm aus `v1.2.3`, wenn es im Abbild `mcr.microsoft.com/dotnet/runtime-deps:10.0` mit der unerreichbaren Datenbank `127.0.0.1,1` startet, dann endet es mit Exit-Code 5, nachdem es das Zertifikat erzeugt hat. Im Abbild findet `which dotnet` nichts (Positivkontrolle). (Lokaler Prüflauf `Auslieferung/pruefen.sh` mit Docker; derselbe Schritt im Linux-Job)
- [ ] Gegeben das Programm aus `v1.2.3` ohne SQL Server, wenn der konfigurierte Port belegt ist, dann endet es mit Exit-Code 4, und die Meldung nennt den Port. Ist der Port frei und die Datenbank `127.0.0.1,1` unerreichbar, endet es mit Exit-Code 5, und weder Meldung noch Protokoll enthalten das Passwort der Verbindung. Auf Windows prüft das der Windows-Job. (Akzeptanztest, Kategorie `AuslieferungStart`, lokal auf Linux; Windows nach dem ersten Probelauf durch den Betreiber)

### Oberfläche aus dem Programm

- [ ] Gegeben das Programm aus `v1.2.3`, wenn jede Datei unter `Source/KanbanE.Web/wwwroot/` abgerufen wird (aufgezählt aus dem Quelltext, heute 25 Dateien), dann kommt jede mit 200 und denselben Bytes wie im Quelltext. Ausgenommen sind `index.html`, das als Startseite unter `/` erscheint, und `LIZENZEN.md` (Offene Fragen). `/gibtsnicht.js` liefert die Startseite und nicht die Bytes einer Datei; das ist die Positivkontrolle, weil der Rückfall mit 200 antwortet. (Akzeptanztest, Kategorie `Auslieferung`, Abtastung aller Dateien)

### Paket und Prüfsumme

- [ ] Gegeben das Paket aus `v1.2.3` für `linux-x64`, wenn das Archiv `kanbanE-1.2.3-linux-x64.tar.gz` aufgelistet wird, dann enthält es genau den Ordner `kanbanE-1.2.3-linux-x64/` mit `kanbanE` (ausführbar), `kanbanE.beispiel.json`, `LIESMICH.md` und `LICENSE` und sonst nichts, also kein `.pdb`, keine `web.config` und keine `*.staticwebassets.endpoints.json`. Für `win-x64` gilt dasselbe mit `kanbanE.exe` in `kanbanE-1.2.3-win-x64.zip`. (Lokaler Prüflauf für Linux; Windows im Windows-Job, Prüfweg nach dem ersten Probelauf durch den Betreiber)
- [ ] Gegeben zwei Archive in einem Ordner, wenn die Prüfsummendatei gebildet wird, dann hat `SHA256SUMS.txt` genau zwei Zeilen, und `sha256sum -c SHA256SUMS.txt` meldet beide `OK`. Ist in einem Archiv ein Byte verändert, meldet es `FAILED` und endet mit einem Exit-Code ungleich 0. (Akzeptanztest gegen das Skript, lokal)
- [ ] Gegeben `Auslieferung/kanbanE.beispiel.json`, wenn sie mit dem `KonfigurationLeser` gelesen wird, dann liest er sie ohne Fehler, und sie nennt alle fünf Schlüssel `datenbank`, `adresse`, `port`, `log-ordner` und `log-stufe`. Der Wert von `datenbank` enthält kein Passwort außer einem Platzhalter in spitzen Klammern. `LIESMICH.md` nennt `libicu`, „kein Dienst“ und `DOTNET_BUNDLE_EXTRACT_BASE_DIR`. (Unit-Test in `KanbanE.BL.Tests/Konfiguration/`; Wortlaut prüft der rechtschreib-reviewer)

### Workflow

- [ ] Gegeben `.github/workflows/release.yml`, wenn die Datei geprüft wird, dann meldet `actionlint` keinen Befund. Die Prüfung der Datei ergibt außerdem:
  - Auslöser sind nur `push` auf Tags `v[0-9]+.[0-9]+.[0-9]+` und `workflow_dispatch`.
  - Oben steht `permissions: contents: read`. `contents: write`, `id-token: write` und `attestations: write` stehen nur im Job `veroeffentlichen`.
  - `veroeffentlichen` braucht `pruefen` und `bauen` und läuft nur bei einem Tag.
  - Jede Aktion stammt aus `actions/`.
  - Die Herkunftsbescheinigung beider Archive steht vor `gh release create --verify-tag` mit beiden Archiven und `SHA256SUMS.txt`.
  - `pruefen` bricht ab, wenn der getaggte Commit nicht auf `origin/main` liegt.

  (Akzeptanztest liest die Datei, im Gate; `actionlint` über das Docker-Abbild `rhysd/actionlint`)
- [ ] Gegeben der Workflow auf GitHub, wenn der Betreiber ihn per Hand mit `0.0.0` startet, dann bauen und prüfen beide Plattformen, beide Archive liegen als Artefakte am Lauf, und es entsteht kein Release. Setzt er danach den ersten Tag, entsteht genau ein Release mit drei Dateien, und `gh attestation verify` bestätigt beide Archive. (Nur auf GitHub; Prüfweg nach dem ersten Tag durch den Betreiber, kein Gate dieser Karte)

## Betroffene Verzeichnisstruktur

Der Schnitt folgt ADR-0023 und A00058–A00061; Auslieferung und Workflow gehören nicht zur Solution.

- `Auslieferung/`: `veroeffentlichen.sh` (Tag prüfen, veröffentlichen, Paket, Archiv), die Prüfsummen (eigenes Skript oder Unterbefehl, entscheidet der entwickler), `pruefen.sh` (lokaler Prüflauf), `kanbanE.beispiel.json`, `LIESMICH.md`.
- `.github/workflows/release.yml`.
- Testumgebung: `Source/KanbanE.AcceptanceTests/Testumgebung/Programmpfad.cs` und `Programmprozess.cs` (zweite Quelle `KANBANE_PROGRAMM`).
- Testfälle: `Source/KanbanE.AcceptanceTests/Testfaelle/Auslieferung/` (Version, Oberfläche, Startproben, Skript, Workflow-Datei); die Beispielkonfiguration in `Source/KanbanE.BL.Tests/Konfiguration/`.
- Unverändert: `Source/Directory.Build.props` (0.1.0), `Programmversion`, `Webanwendung`.

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (B0200–B0211). Welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler.

1. **Paket bauen** (`veroeffentlichen.sh <rid> <tag> <ziel>`)
   - 1.1 Tag prüfen und Version ableiten (B0200); ungültig → Abbruch vor dem Bau
   - 1.2 Programm veröffentlichen und umbenennen (B0201)
   - 1.3 Ordner mit Programm, Beispielkonfiguration, LIESMICH, LICENSE (B0202), Archiv `tar.gz` (B0203); unter Windows die `zip` im Workflow-Schritt mit `Compress-Archive`
2. **Prüfen** (A00061)
   - 2.1 `KANBANE_PROGRAMM` startet das Programm direkt mit bereinigter Umgebung (B0205)
   - 2.2 Kategorie `Auslieferung`: Version (B0206), Oberfläche (B0207), ausgewählte Bestandstests (B0208); Kategorie `AuslieferungStart`: Port belegt → 4, Datenbank unerreichbar → 5 (B0208)
   - 2.3 lokal und im Linux-Job: `pruefen.sh` mit Start im Abbild `runtime-deps` (B0209)
3. **Veröffentlichen** (Workflow, B0210, B0211)
   - 3.1 `pruefen`: Tag-Form, Tag liegt auf `origin/main` (`fetch-depth: 0`), Bau mit `--warnaserror`, Einheitstests
   - 3.2 `bauen` (Matrix `windows-latest`, `ubuntu-latest`, `fail-fast: false`): Schritt 1, dann 2 (Linux mit SQL-Server-Dienst: `Auslieferung`; Windows: `AuslieferungStart`), Archiv als Artefakt
   - 3.3 `veroeffentlichen` (nur bei Tag): Archive laden, `SHA256SUMS.txt` (B0204), Herkunftsbescheinigung, `gh release create "$TAG" --verify-tag --generate-notes …`

Kein Artboard: die Karte hat keine Oberfläche.

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** der Tag-Push als Auslöser des Workflows; `Auslieferung/veroeffentlichen.sh` als einziger Befehl für Runner und Rechner; `KANBANE_PROGRAMM` in der Testumgebung.

- `Programmpfad` (Testumgebung, Operation): `KANBANE_PROGRAMM` gesetzt → dieser Pfad, sonst wie heute `KanbanE.Web.dll`.
- `Programmprozess` (Testumgebung, Ressource): startet die Programmdatei direkt statt `dotnet <dll>`, Umgebung ohne `DOTNET_ROOT` und ohne `dotnet` im `PATH`.
- Testsprache „Release ausliefern“: `Gegeben das Programm aus dem Tag`, `Dann nennt die Instanz die Version`, `Dann kommt jede Datei der Oberfläche unverändert`, `Dann endet der Start mit`.
- Im Programm entsteht kein Interactor: die Interaction ist ein Ablauf außerhalb des Programms. Das Programm wird nur mit `-p:Version` gebaut.

### Änderungen an bestehenden Klassen

- `Programmpfad`, `Programmprozess`: zweite Quelle, bereinigte Umgebung; ohne die Variable unverändert.
- Bestehende Testfälle zu Start, Zertifikat und Instanz: zusätzlich Kategorie `Auslieferung` (Auswahl durch den entwickler).

## Tests

Die Tests folgen dem Skill `test-pyramide`. Die Regel „Interactor je Interaction“ greift hier nicht: Die Interaction läuft außerhalb des Programms, ihre Akzeptanztests treiben das Skript, die YAML-Datei und das veröffentlichte Programm. Es gibt keine Oberfläche und keinen Browser-Test.

**Kandidaten für Unit Tests (pure Logik nach IOSP):**
- Beispielkonfiguration gegen den `KonfigurationLeser` (Schema, kein Geheimnis).

**Integration:** `Programmpfad` und `Programmprozess` mit und ohne `KANBANE_PROGRAMM`; das Skript mit ungültigen Tags (endet vor dem Bau, darum im Gate); Prüfsummen mit verändertem Byte.
**E2E:** Version, Oberfläche und Startproben gegen das veröffentlichte Programm (Kategorien `Auslieferung`, `AuslieferungStart`), lokal mit `Auslieferung/pruefen.sh linux-x64 v1.2.3`; Start im Abbild `runtime-deps`; Textprüfung und `actionlint` der Workflow-Datei. Der volle Bau beider Plattformen und das Release laufen erst auf GitHub.

## Abhängigkeiten

- Abhängig von: R00001 Gerüst: Programm starten (I0001, auf `main`) mit `GET /api/instanz`, Version und eingebetteter Oberfläche; R00002 Nur HTTPS mit eigener Zertifizierungsstelle (I0003) für den Zertifikatsordner beim ersten Start; R00004 Start verweigern bei Fehler (I0002) mit Exit-Codes 4 und 5; ADR-0023, A00058–A00061.
- Blockiert: keine Interaction über `Braucht`. Die Demo könnte danach aus dem Skript statt aus dem framework-abhängigen `dotnet publish` kommen (Vorschlag an den Director).

## Offene Fragen

- **Code-Signatur** (Frage an den Betreiber): Authenticode für Windows bzw. ein Schlüssel für die Prüfsummen braucht ein Zertifikat oder einen Schlüssel, die nur der Betreiber beschaffen kann. Vorläufig gilt: keine Signatur in dieser Anforderung. Prüfsummen und Herkunftsbescheinigung genügen für ein LAN-Programm; SmartScreen warnt beim ersten Start, und `LIESMICH.md` sagt das.
- **Vorabversionen**: Vorläufig keine (Director, Karte #11). Skript und Tag-Muster lehnen `-rc1` ab; nachrüstbar, ohne Bestehendes zu ändern.
- **Herkunftsbescheinigung**: Eingeschaltet, weil `stho32/kanbanE` öffentlich ist (Director, geprüft 2026-11-30). Scheitert sie beim ersten Tag, entsteht kein Release. Dann wird der Lauf auf demselben Tag wiederholt; ein Tag wird nie verschoben.
- **SQL-Instanz auf dem Windows-Runner** (entwickler, erster Probelauf): Gibt es eine startbare Instanz, läuft unter Windows die volle Kategorie `Auslieferung` statt nur `AuslieferungStart`.
- **`/LIZENZEN.md`**: Die Typtabelle von ASP.NET Core 10 kennt `.markdown`, nicht `.md`. Deshalb antwortet heute der Rückfall mit der Startseite statt der Datei (begründet aus der Tabelle, nicht geprobt). Diese Anforderung nimmt die Datei aus der Abtastung aus; gelöst wird es in I0165 Lizenzhinweise mitliefern.
- **Begriffe** (fachspezialist): „Release“ und „Paket“ fehlen im Glossar.

## Manuelle Vorbereitungstätigkeiten

- Keine für den Bau dieser Karte. Der Betreiber setzt Tags erst nach dem Merge auf `main` und nach grünem Gate.

## Manuelle Nachbereitungstätigkeiten

- Probelauf des Workflows per Hand mit `0.0.0` durch den Betreiber; danach der erste Tag (Kriterium „Workflow auf GitHub“).
- Handprobe des ersten Windows-Pakets: Der Betreiber startet `kanbanE.exe` einmal gegen seinen SQL Server und sieht in `GET /api/instanz` die Version des Tags. Der Workflow startet unter Windows nur bis zum Exit-Code, nie bis zur Antwort.
- `gh attestation verify` für beide Archive des ersten Release.

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute läuft kanbanE nur, wo das .NET-SDK installiert ist und jemand aus dem Quelltext baut; ein Server im LAN bekommt es nicht ohne Entwicklerwerkzeug. Setzt der Betreiber einen Tag, baut der Workflow aus genau diesem Stand je Plattform ein Programm. Er startet es gegen eine echte Datenbank und veröffentlicht es erst, wenn beide Plattformen gestartet sind. Dann braucht der Superadmin auf dem Server nur das Paket, eine Konfiguration nach dem Beispiel und einen SQL Server, und `GET /api/instanz` sagt ihm, welcher Tag läuft. Weil die Version allein aus dem Tag kommt, können Programm, Paketname und Release nicht auseinanderlaufen. Prüfsumme und Herkunftsbescheinigung zeigen, dass ein heruntergeladenes Programm das dieses Tags ist. Der Hebel ist das eine Skript: Runner und Entwicklungsrechner rufen denselben Befehl. Deshalb ist auf Linux schon vor dem ersten Tag geprüft, was das Release später ausliefert.

## Missing-Docs

- Ob `windows-latest` eine startbare SQL-Server-Instanz (Express oder LocalDB) mitbringt, ist nicht belegt (ADR-0023, aus dem Gedächtnis).
- Wie `actions/attest-build-provenance` und `gh attestation verify` in der aktuellen Fassung aufgerufen werden, ist in ADR-0023 aus dem Gedächtnis beschrieben, nicht abgerufen.
- Tag-Muster in `on.push.tags` (Glob, `+` als Wiederholung) ist aus dem Gedächtnis; der Probelauf und ein Test-Tag auf einem Fork wären die Gegenprobe.

## Notizen

**Verworfene Alternativen** (Umfang; die technischen Optionen stehen in ADR-0023):
- Zwei Features nach Plattform (Linux, Windows): verworfen, weil beide dasselbe Skript, dieselben Tests und denselben Workflow nutzen und sich nur in einer Matrixzeile unterscheiden. Eine Hälfte allein erfüllt das Kriterium nicht.
- Linux zuerst, Windows als Ausbaustufe: verworfen, weil das Kriterium beide Plattformen verlangt und der Windows-Anteil klein ist (eine Matrixzeile, eine Startprobe).
- Erst Skript und Paket, der Workflow als eigene Interaction: verworfen, weil ein Paket ohne Release niemanden erreicht und der Workflow ohne Skript leer ist. Es wäre ein Schnitt nach Schichten.
- Erste Fassung des Kriteriums „jede Datei unter `wwwroot` antwortet 200“ (Vorschlag K4 des architekt): verschärft auf denselben Inhalt, weil der Rückfall jede unbekannte Adresse mit 200 und der Startseite beantwortet. Eine fehlende Datei wäre sonst grün.

**Außerhalb dieser Anforderung:** Code-Signatur, Vorabversionen, arm64 und macOS, Betrieb als Dienst (offene Richtungsfrage der Vision), Trimmen (eigene Karte nach Umstellung der JSON-Ausgabe), `/LIZENZEN.md` (I0165).

**Umfang:** Release ausliefern (I0011) = 12 Bubbles: 9 Standard (~2h), 3 unklar (2–4h). Rest: 18h klar + 6–12h unklar · Richtwerte (ungemessen).
