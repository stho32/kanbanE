# ADR-0023: Release ausliefern — Tag löst den Workflow aus, selbstständiges Einzeldatei-Programm ohne Trimming, Version aus dem Tag, Prüfung durch die Akzeptanztests gegen das Programm

**Status**: Akzeptiert
**Datum**: 2026-11-30
**Entscheider**: Claude (autonom, architekt, Auftrag Betreiber)
**Kontext-Anforderung**: — (WBS I0011 „Release ausliefern“; Vision Leitplanken 1, 13, 14, 15; Auftrag des Betreibers: Tags setzt der Betreiber selbst, das Repository liegt auf GitHub)
**Erprobt durch**: Probe-Veröffentlichungen unter `gemeinsam/scratchpad/arch-11/probe/` der Factory-Ablage (Stand `main` 506c482, .NET 10.0.100): Einzeldatei Linux und Windows, Ordner, getrimmt; Start gegen eine Wegwerf-Datenbank `kanbanE_Test_arch11_<zeit>` (gelöscht); Start im Container `mcr.microsoft.com/dotnet/runtime-deps:10.0` ohne .NET. Ergebnisse im Abschnitt „Erprobt“. Nicht erprobt: alles, was nur auf GitHub-Runnern läuft (Workflow, Windows-Start, Veröffentlichung).

## Kontext

I0011 ist die erste Karte, die kanbanE aus dem Quelltext heraus zu den Menschen bringt, die es betreiben. Belege:

- Kriterium I0011 (WBS `Dokumentation/Planung/kanbane.md`): Tag `v1.2.3` auf `main`; der Release-Workflow läuft; es entstehen selbstständige Programme für Windows und Linux, die ohne installiertes .NET starten und in `GET /api/instanz` die Version `1.2.3` nennen.
- Vision Leitplanke 13: kanbanE ist ein CLI-Programm, von Hand gestartet, kein Dienst; Leitplanke 14: MIT; Leitplanke 2: genau ein Prozess je Datenbank, SQL Server bleibt Voraussetzung und liegt nie im Paket.
- Heute im Code: `.github/workflows/` fehlt, es gibt keine Tags. Die Version steht an **einer** Stelle, `Source/Directory.Build.props` (`<Version>0.1.0</Version>`, `IncludeSourceRevisionInInformationalVersion=false`), und kommt über `Programmversion.Lies()` (`AssemblyInformationalVersion`) in `GET /api/instanz` und in die Zeile `start.bereit` (`Webanwendung.cs`). Ein Test verlangt nur die Form `\d+.\d+.\d+` (`ProgrammversionTests`).
- Die Konfigurationsdatei ist Pflicht: Ohne `kanbanE.json` neben dem Programm (oder `--konfiguration`) endet der Start mit Code 2 (`Konfigurationsdatei`, `Startkonfiguration`); sie braucht `datenbank` und `port`. Zertifikate entstehen beim ersten Start neben der Konfiguration (ADR-0005).
- Die Oberfläche ist als Ressource im Programm (`wwwroot/**` eingebettet mit Manifest, ADR-0003), ebenso die Migrationen. Schriften liegen in `wwwroot/fonts`.
- Die Abnahme-Suite startet das Programm schon als echten Prozess (`Programmprozess`, `Programmpfad`: `dotnet KanbanE.Web.dll`), auf eigener Test-Datenbank und freiem Port.
- Das Repository liegt auf GitHub (`stho32/kanbanE`, Remote `github`), das GitNAS ist Spiegel. Die Vorlage `erstelle-release-workflow` zählt bei jedem Push auf `main` automatisch eine Patch-Version hoch; der Betreiber will stattdessen selbst Tags setzen — das ist hier die Vorgabe, die Vorlage dient nur als Gerüst (Zwei-Stufen-Muster, ein Release für alle Plattformen, `Compress-Archive` statt `zip` auf Windows, Version nur zur Bauzeit).

Qualitätsszenarien, die den Schnitt treiben:

1. **Selbstständigkeit** — Auf einem Windows- oder Linux-Rechner ohne .NET genügt das Entpacken, eine Konfigurationsdatei und ein erreichbarer SQL Server; der erste Start liefert unter `https://…/api/instanz` die Version des Tags.
2. **Herkunft** — Aus einem Tag entsteht genau eine Version, die Programm, Dateiname und Release gleich nennen; ein Tag, der keine Version ist, startet nichts.
3. **Prüfbarkeit vor dem Veröffentlichen** — Ein Release erscheint nur, wenn beide Programme gebaut sind und gestartet wurden; ein halbes Release gibt es nicht.
4. **Testbarkeit ohne GitHub** — Was das Kriterium behauptet, lässt sich auf dem Entwicklungsrechner prüfen (Linux); was nur auf einem Runner läuft, ist benannt.
5. **Lieferkette** — Wer ein Programm herunterlädt, kann prüfen, dass es das Programm dieses Tags ist.

## Optionen

### Entscheidung 1: Was löst einen Release aus, und in welchen Stufen läuft er?

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| **A** Tag `v[0-9]+.[0-9]+.[0-9]+` → Jobs `pruefen` → `bauen` (Matrix Windows, Linux) → `veroeffentlichen`; dazu `workflow_dispatch` als Probelauf ohne Release | Der Betreiber setzt den Tag, der Tag ist die Version; ein Release entsteht erst nach beiden grünen Bauten; der Probelauf prüft den Workflow ohne Tag | Zwei Auslöser; Fehler im Workflow zeigen sich erst auf GitHub | Probelauf per Hand; `actionlint` lokal |
| B Jeder Push auf `main` zählt eine Patch-Version hoch (Vorlage) | Null Handarbeit | Betreiber will Tags selbst; jede Änderung wäre ein Release; Version und Inhalt entkoppelt | — (verworfen, widerspricht der Vorgabe) |
| C Nur `workflow_dispatch` mit Versionseingabe | Kein Tag-Muster nötig | Kein Tag im Git, die Version steht nur im Workflow-Lauf; Betreiber-Vorgabe „Tag“ verletzt | — |

### Entscheidung 2: Welche Form hat das selbstständige Programm?

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| **A** `--self-contained`, **Einzeldatei**, `IncludeNativeLibrariesForSelfExtract`, **ohne Trimming**, ohne Kompression | Eine Datei; Oberfläche und Migrationen sind schon Ressourcen; keine Laufzeit-Reflexion bricht | ~110 MB; unter Windows entpackt das Programm beim ersten Start die native SqlClient-Bibliothek (`Microsoft.Data.SqlClient.SNI.dll`) in einen Ordner unter `%TEMP%` | Probe Linux (Start, `/`, Schrift, Version); Windows nur über den Runner |
| B `--self-contained`, **Ordner** (mehrere hundert Dateien) | Keine Entpackung; Fehler leichter zu finden | 371 Dateien, 115 MB; der Betreiber kopiert einen Ordner statt einer Datei; der Ordner ist verwundbar für halb überschriebene Stände | Probe Ordner (Größe) |
| C Einzeldatei **mit Trimming** (`PublishTrimmed`) | 35 MB statt 110 MB | **bricht die Anwendung**: `GET /api/instanz` endet mit 500 (`NotSupportedException`, Reflexion der JSON-Ausgabe), 66 Trimm-Warnungen (`IL2026`), die bei `TreatWarningsAsErrors` den Bau stoppen; `Microsoft.Data.SqlClient` ist nicht trim-sicher | Probe Trimmen (rot, siehe „Erprobt“) |
| D Einzeldatei mit `InvariantGlobalization` (kein ICU auf Linux nötig) | Weniger Voraussetzungen | **geht nicht**: `Microsoft.Data.SqlClient` 6.0.2 wirft „Globalization Invariant Mode is not supported“, der Start endet mit Code 1 | Probe Invariant (rot) |
| E Framework-abhängig oder Container | klein / vertraut | verletzt das Kriterium („ohne installiertes .NET“) bzw. verlangt Docker | — |

### Entscheidung 3: Woher kommt die Version, und wie gelangt sie in `GET /api/instanz`?

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| **A** Der Tag ist die einzige Quelle: das Veröffentlichungsskript zerlegt `v1.2.3`, prüft die Form und baut mit `-p:Version=1.2.3`; `Directory.Build.props` behält `0.1.0` als Entwicklungsstand | Keine zweite Stelle, die vom Tag abweichen kann; kein neues Paket; `Programmversion` bleibt unverändert; Entwicklungsstände melden `0.1.0` | Wer das Programm lokal ohne Skript baut, sieht `0.1.0` — gewollt | Probe: `-p:Version=1.2.3` → Antwort `1.2.3` und Zeile `start.bereit … version="1.2.3"` |
| B Versionsdatei im Repository, Tag muss ihr gleichen | Version auch ohne Tag lesbar | Zwei Stellen; vergessenes Hochzählen bricht den Workflow erst auf GitHub | — |
| C Version aus Git-Beschreibung (MinVer, Nerdbank.GitVersioning) | Jeder Stand hat eine eindeutige Version | Neues Paket mit langer Bindung; Entwicklungsstände melden `1.2.4-alpha.0.7`, der Test `\d+.\d+.\d+` und die Anzeige ändern sich; Shallow-Klone brauchen Sonderbehandlung | — |

Vorabversionen (`v1.2.3-rc1`) sind nicht vorgesehen; das Tag-Muster des Workflows und das Skript lehnen sie ab. Additiv später möglich.

### Entscheidung 4: Wie wird das Programm im Workflow geprüft?

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| **A** Die Akzeptanztests laufen **gegen das veröffentlichte Programm**: `KANBANE_PROGRAMM=<Pfad>` lässt `Programmpfad`/`Programmprozess` das Programm direkt starten (bereinigte Umgebung: kein `DOTNET_ROOT`, `PATH` ohne `dotnet`); Linux-Job mit SQL-Server-Dienst: Kategorie `Auslieferung` (Start, Version, Oberfläche, bestehende Start- und Zertifikatstests); Windows-Job ohne SQL Server: Kategorie `AuslieferungStart` (Start mit unerreichbarer Datenbank → Code 5); dazu im Linux-Job ein Start im Container `runtime-deps` | Dieselben Testfälle, Treiber und Testumgebung wie im Gate (Leitplanke 10); lokal auf Linux gleich fahrbar; die Windows-Probe belegt, dass Programm, Zertifikat und SqlClient-Bibliothek ohne .NET laden | Windows startet **nie** bis `/api/instanz` (kein SQL Server auf dem Runner) — die Version dort belegt nur die gemeinsame Bauanweisung | Linux-Probe (Exit 5 im Container) |
| B Skript mit `curl` in Bash | Wenige Zeilen im Workflow | Zweite Testwelt neben der Suite, Zertifikat- und Portlogik doppelt, nicht in Fachsprache | — |
| C Nur bauen, nicht starten | Schnell | Ein Programm, das nicht startet (fehlende native Bibliothek, Trimmen), käme ins Release — genau der Fall, den das Kriterium verbietet | — |
| D Windows ebenfalls voll (SQL Express/LocalDB auf dem Runner) | Version auch unter Windows belegt | Ob die Runner-Images eine startbare Instanz haben, ist nicht belegt (Gedächtnis, nicht abgerufen) | Erster Probelauf: nachsehen; wenn ja, A um Windows erweitern |

### Entscheidung 5: Wo liegt die Logik des Workflows?

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| **A** Ein Skript `Auslieferung/veroeffentlichen.sh <rid> <tag> <ziel>` (Tag prüfen, veröffentlichen, Paket und Prüfsumme bilden), der Workflow verdrahtet nur | Derselbe Befehl im Runner und auf dem Rechner; der Akzeptanztest ruft ihn auf | Bash auf Windows-Runnern (Git Bash, `shell: bash`) | Skript lokal; Windows nur Runner |
| B Alles im YAML | Kein zweiter Ort | Nicht lokal fahrbar, nur durch Pushen prüfbar | — |
| C C#-Werkzeug in `KanbanE.Tools` | Plattformneutral, testbar | `KanbanE.Tools` ist ein Weiterreicher ohne Fachlichkeit (A00020); Veröffentlichen ruft `dotnet publish` ohnehin als Prozess auf | — |

Archiv unter Windows: `Compress-Archive` im Workflow-Schritt (`zip` fehlt dort, Vorlage); unter Linux `tar.gz` (behält das Ausführungsrecht).

## Entscheidung

**Gewählt: 1 A, 2 A, 3 A, 4 A, 5 A.**

1. **Workflow `.github/workflows/release.yml`** (A00059). Auslöser: `push: tags: ['v[0-9]+.[0-9]+.[0-9]+']` und `workflow_dispatch` (Eingabe `version`, Standard `0.0.0`; Probelauf **ohne** Release). `permissions: contents: read` für den ganzen Workflow; **nur** der Job `veroeffentlichen` bekommt `contents: write`. Jobs:
   - `pruefen` (Linux): Tag-Form prüfen; bei Tag zusätzlich „der getaggte Commit liegt auf `origin/main`“ (`git merge-base --is-ancestor`, braucht `fetch-depth: 0`); `dotnet build Source/kanbanE.sln --warnaserror` und die Einheitstests (`KanbanE.BL.Tests`). Der volle Lauf aller Ebenen ist das Gate auf `main`; der Workflow wiederholt ihn nicht.
   - `bauen` (Matrix `windows-latest` und `ubuntu-latest`, `fail-fast: false`): `Auslieferung/veroeffentlichen.sh`, dann Prüfung nach Entscheidung 4, dann das Archiv als Artefakt.
   - `veroeffentlichen` (Linux, `needs: [pruefen, bauen]`, nur bei Tag): beide Archive laden, `SHA256SUMS.txt` über beide bilden, `gh release create "$TAG" --verify-tag --generate-notes <archive> SHA256SUMS.txt`. Das Release entsteht in **einem** Schritt mit allen Dateien.
   - Aktionen nur von GitHub (`actions/checkout`, `setup-dotnet`, `upload-artifact`, `download-artifact`), keine fremde Aktion; Veröffentlichen über `gh`. .NET kommt über `setup-dotnet` mit `10.0.x`.
2. **Programm.** `dotnet publish Source/KanbanE.Web -c Release -r <win-x64|linux-x64> --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:Version=<x.y.z>`; **kein** Trimmen, **keine** Kompression, **keine** Invariant-Globalisierung. Veröffentlicht wird nur die Programmdatei, umbenannt in `kanbanE` bzw. `kanbanE.exe` (Umbenennen probiert); `.pdb`, `web.config` und `*.staticwebassets.endpoints.json` bleiben draußen. **Paket** `kanbanE-<x.y.z>-<rid>.zip|.tar.gz` mit einem Ordner `kanbanE-<x.y.z>-<rid>/`: Programm, `kanbanE.beispiel.json` (Schlüssel `datenbank`, `adresse`, `port`, `log-ordner`, `log-stufe` mit Platzhaltern, kein Geheimnis), `LIESMICH.md` (Voraussetzungen, Start von Hand, erste Anmeldung am Superadmin-Schritt, Vertrauen des Stammzertifikats, „kein Dienst“), `LICENSE`. **Voraussetzungen des Ziels** (stehen im `LIESMICH.md`): Windows x64 (aktuell unterstütztes Windows; Gedächtnis, nicht abgerufen) bzw. Linux x64 mit glibc, **`libicu`** (Pflicht, Variante D geht nicht) und OpenSSL; ein erreichbarer SQL Server. Ein Linux-Rechner ohne ICU scheitert beim Start laut — das Paket sagt es vorher.
3. **Version.** Das Skript nimmt den Tag (`v1.2.3`), lässt nur `^v(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$` zu und baut mit `-p:Version=1.2.3`; der Dateiname nennt dieselbe Zahl. `Directory.Build.props` bleibt `0.1.0`, `Programmversion` bleibt unverändert. Beim Probelauf (`workflow_dispatch`) ist die Version die Eingabe.
4. **Prüfung.** `Programmpfad` bekommt eine zweite Quelle: gesetzt `KANBANE_PROGRAMM`, startet `Programmprozess` dieses Programm direkt (nicht `dotnet <dll>`) mit bereinigter Umgebung; `KANBANE_ERWARTETE_VERSION` nennt die erwartete Version. Ein neuer Testfall in Fachsprache („Wenn das selbstständige Programm startet, dann nennt die Instanz die Version des Tags“) und eine Auswahl bestehender Start-, Zertifikats- und Oberflächen-Testfälle tragen zusätzlich die Kategorie `Auslieferung`; die Kategorie `AuslieferungStart` trägt die Probe ohne Datenbank (Exit-Code 5 beim unerreichbaren SQL Server). Linux-Job: SQL-Server-Dienst-Container, `MSSQL_PORT` und `MSSQL_SA_PASSWORD` für `SqlServerZugang` (Bestand), Kategorie `Auslieferung`; danach **ein** Start im Container `mcr.microsoft.com/dotnet/runtime-deps:10.0` gegen eine unerreichbare Datenbank (erwartet Exit 5) als Beleg ohne .NET. Windows-Job: Kategorie `AuslieferungStart`.
5. **Lokal fahrbar (Linux, ohne GitHub):** `Auslieferung/veroeffentlichen.sh linux-x64 v1.2.3 <ziel>`, dann `KANBANE_PROGRAMM=<ziel>/kanbanE KANBANE_ERWARTETE_VERSION=1.2.3 dotnet test Source/KanbanE.AcceptanceTests --filter "TestCategory=Auslieferung"`; `actionlint` über das Docker-Abbild `rhysd/actionlint` (lokal vorhanden). **Nur auf GitHub prüfbar:** Windows-Programm (Entpackung der SqlClient-Bibliothek), `gh release create`, Berechtigungen, Tag-auf-`main`-Wächter, Probelauf. Der Akzeptanztest der Karte beweist also die Linux-Hälfte des Kriteriums und die Schritte des Skripts; die Windows-Hälfte beweist erst der erste Runner-Lauf.
6. **Lieferkette (Empfehlung, nicht Muss).** `SHA256SUMS.txt` im Release (Format von `sha256sum -c`). Eine Herkunftsbescheinigung (`actions/attest-build-provenance`, braucht `id-token: write` und `attestations: write`) ist nach dem ersten grünen Probelauf einzuschalten, **wenn das Repository öffentlich ist** oder der Plan es erlaubt (Frage an den Betreiber unten). **Keine Code-Signatur** (Authenticode für Windows, Schlüsselpaar für Linux): sie braucht ein Zertifikat bzw. einen Schlüssel, den nur der Betreiber beschaffen kann. Folge ohne Signatur: Windows-SmartScreen warnt beim ersten Start einer heruntergeladenen `kanbanE.exe`; für ein LAN-Programm, das von Hand gestartet wird, ist das tragbar und steht im `LIESMICH.md`.

Bewusst in Kauf genommen:

- **Die Windows-Hälfte ist im Workflow nur bis zum Startcode geprüft**, nicht bis zur Versionsantwort. Gegenmaßnahme: der Betreiber startet das erste echte Windows-Paket einmal von Hand gegen seinen SQL Server (Handprobe des Betreibers, kein Code); Variante D der Entscheidung 4 holt es nach, falls der Runner eine Instanz bietet.
- **110 MB je Programm**; Trimmen ist ausgeschlossen, solange `Microsoft.Data.SqlClient` und die reflexionsbasierte JSON-Ausgabe so sind, wie sie sind. Rückweg: erst die JSON-Ausgabe auf erzeugten Quelltext umstellen und SqlClient prüfen — eine eigene Karte, kein Teil von I0011.
- **Linux braucht `libicu`**, solange SqlClient den Invariant-Modus nicht trägt. Die Voraussetzung steht im Paket.
- **Kein arm64, kein macOS.** Additiv: ein Matrix-Eintrag (`linux-arm64` mit einem arm64-Runner), sobald jemand ihn braucht.
- **Der Workflow wiederholt nicht das ganze Gate**; ein Tag auf einem Stand, dessen Akzeptanztests rot sind, würde ein Release erzeugen. Schutz: das Gate auf `main` (Director) und der Wächter „Tag liegt auf `main`“.

## Erprobt

Probe-Veröffentlichungen, `nice -n 19`, `-m:1`, Last ≤ 4,6; alle aus dem Stand `main` 506c482 im Worktree, Ausgabe außerhalb in eigenen Ablageorten.

| Probe | Befehl (Kern) | Ergebnis |
|---|---|---|
| Linux, Einzeldatei, ohne Trimmen, `-p:Version=1.2.3` | `publish -r linux-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true` | Bau 7 s (warmer Cache), 109 944 270 Byte. Start mit `env -i PATH=/usr/bin:/bin` gegen Wegwerf-Datenbank: Migrationen 6 eingespielt, `GET /api/instanz` mit der CA der ersten Erzeugung → `{"adresse":"https://127.0.0.1:…","version":"1.2.3","einrichtung":"offen"}`; Zeile `start.bereit … version="1.2.3"`; `GET /` 200 (Startseite), `GET /fonts/ibm-plex-mono-latin-400-normal.woff2` 200 mit 14 708 Byte, `GET /seite.js` 200. Es entsteht kein Entpackordner (`~/.net`, `/tmp/.net` fehlen): unter Linux ist keine native Bibliothek nötig. |
| Windows, Einzeldatei, Kreuzbau | `publish -r win-x64 …` | Bau 6 s, 113 566 862 Byte; die SNI-Bibliothek ist im Bündel (Zeichenkette gefunden); nicht gestartet (kein Windows). |
| Ordner | `publish -r linux-x64 --self-contained` | 371 Dateien, 115 MB; als `tar.gz` 51,1 MB gegen 47,3 MB der Einzeldatei: der Größenunterschied im Paket ist klein. |
| Trimmen | `+ -p:PublishTrimmed=true -p:TreatWarningsAsErrors=false` | Bau 26 s, 34,9 MB, **66 Warnungen** (64× `IL2026`, 2× `IL2104`); Start geht, aber `GET /api/instanz` → **HTTP 500**, Protokoll `anfrage.fehlgeschlagen … ausnahme="NotSupportedException"`, ebenso `POST /api/einrichtung/superadmin`. **Rot, verworfen.** |
| Invariante Globalisierung | `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1` beim Start | `start.verweigert code=1 ursache="NotSupportedException: Globalization Invariant Mode is not supported."` **Rot, verworfen.** |
| Datenbank unerreichbar | Start mit `Server=127.0.0.1,1` | Exit **5** (`DatenbankNichtErreichbar`), Meldung ohne Passwort (`grep` auf das Passwort: 0 Treffer). Das ist die Windows-Probe von Entscheidung 4. |
| Umbenennen | Kopie als `kanbanE` | Start wie vorher (Exit 5 mit unerreichbarer Datenbank): ein Dateiname ändert nichts. |
| Ohne .NET | Container `mcr.microsoft.com/dotnet/runtime-deps:10.0`, kein `dotnet` im Abbild (`which dotnet` leer, `/usr/share/dotnet` fehlt) | `./kanbanE …` → Exit **5**: das Programm startet, erzeugt das Zertifikat und versucht die Datenbank. |

Aufgeräumt: die Wegwerf-Datenbank ist gelöscht (`sys.databases` zeigt keine `kanbanE_Test_arch11%`), alle Probe-Prozesse beendet. Dass `-p:Version=…` den Wert aus `Directory.Build.props` schlägt, ist damit belegt: eine globale Eigenschaft gewinnt.

## Konsequenzen

- Neuer Container [A00058 Auslieferung](../Architektur/A00058-auslieferung.md) mit [A00059 Release-Workflow](../Architektur/A00059-release-workflow.md), [A00060 Veröffentlichungsskript](../Architektur/A00060-veroeffentlichungsskript.md) und [A00061 Auslieferungsprüfung](../Architektur/A00061-auslieferungspruefung.md). Ort im Repository: `.github/workflows/release.yml` und `Auslieferung/` (Skript, `kanbanE.beispiel.json`, `LIESMICH.md`); beides gehört nicht zur Solution.
- **Durchsetzung** der drei Regeln, die sonst ein Wunsch wären: (a) *kein Trimmen* — der Akzeptanztest `Auslieferung` bricht, weil `GET /api/instanz` 500 liefert; (b) *Version nur aus dem Tag* — ein Test ruft das Skript mit `v1.2.3` und prüft die Antwort, und mit `v1.2`, `1.2.3`, `v1.2.3-rc1`, `v1.2.3.4`, `v01.2.3`, dass kein Paket entsteht; (c) *Beispielkonfiguration bleibt gültig* — ein Einheitstest liest `kanbanE.beispiel.json` mit dem `KonfigurationLeser` (Platzhalter dürfen nicht hinter dem Schema zurückbleiben).
- `Programmpfad` und `Programmprozess` bekommen die zweite Quelle `KANBANE_PROGRAMM`; ohne die Variable bleibt alles wie heute.
- `AI-Team/factory.md`, Abschnitt Umgebung, Zeile „Veröffentlichen (Demo)“: nach I0011 kann die Demo aus dem Skript statt aus `dotnet publish` (framework-abhängig) kommen — Vorschlag an den Director, nicht Teil der Karte.
- **Gelerntes „Body-Grenze vor dem Bau“**: nicht anwendbar, die Karte fügt keinen Weg hinzu, der einen Anfragekörper liest.
- Vision: Leitplanke 13 bleibt unberührt (kein Dienst); die Richtungsfrage „Betrieb als Dienst“ bleibt offen und wäre eine eigene Entscheidung (Unit-Datei, Windows-Dienst) auf demselben Paket.

## Pre-Mortem

Es ist ein Monat nach dem ersten Release. Es ging schief, weil …

1. **… das Windows-Programm beim ersten Start des Betreibers nicht lief** (Entpackordner unter `%TEMP%` gesperrt oder die SqlClient-Bibliothek fehlte). Früh-Indikator: der Windows-Job meldet Exit 1 statt 5. Gegenmaßnahme im Entwurf: die Probe `AuslieferungStart` im Windows-Job; das `LIESMICH.md` nennt `DOTNET_BUNDLE_EXTRACT_BASE_DIR` für gesperrte Temp-Ordner; erster echter Windows-Start durch den Betreiber vor der Weitergabe.
2. **… ein Linux-Rechner ohne ICU das Programm ablehnte.** Früh-Indikator: Meldung „Couldn't find a valid ICU package“ beim ersten Start. Gegenmaßnahme: Voraussetzung im Paket und in der Release-Beschreibung; der Container-Beleg im Workflow nutzt bewusst das Microsoft-Abbild `runtime-deps`, das ICU enthält — er belegt „ohne .NET“, nicht „ohne ICU“.
3. **… ein Tag auf den falschen Commit oder ein zweiter Tag mit derselben Zahl gesetzt wurde.** Früh-Indikator: `pruefen` bricht ab (Commit nicht auf `main`) oder `gh release create` meldet ein vorhandenes Release. Gegenmaßnahme: Wächter im Job `pruefen`, `--verify-tag`; Tags werden nie verschoben (Hinweis im `LIESMICH.md` des Repositories für den Betreiber, nicht im Paket).
4. **… das Release mit rotem Gate erschien.** Früh-Indikator: Gate auf `main` rot, aber ein Tag gesetzt. Gegenmaßnahme: der Betreiber setzt Tags nach dem grünen Gate; der Workflow baut mit `--warnaserror` und fährt die Einheitstests; sein Probelauf ist ohne Release.

## Offene Fragen (mit Empfehlung)

1. **Ist `stho32/kanbanE` öffentlich?** (Frage an den **Betreiber**, bestimmt, ob Herkunftsbescheinigungen kostenlos sind.) Empfehlung: ja einschalten, wenn öffentlich; sonst nur `SHA256SUMS.txt`.
2. **Soll es später eine Signatur geben** (Authenticode-Zertifikat für Windows, Schlüssel für die Prüfsummen)? (Frage an den **Betreiber**, nur er kann Zertifikat und Schlüssel beschaffen und ablegen.) Empfehlung: jetzt nicht; Prüfsummen und Herkunft genügen für ein LAN-Programm.
3. **Hat der Windows-Runner eine startbare SQL-Instanz?** (Frage an den **entwickler**, im ersten Probelauf prüfen.) Empfehlung: wenn ja, `AuslieferungStart` im Windows-Job durch die volle Kategorie `Auslieferung` ersetzen.
4. **Vorabversionen** (`v1.2.3-rc1`)? (Frage an den **product-owner**.) Empfehlung: nein; die Zahl allein reicht, ein späterer Bedarf ändert das Tag-Muster und die Regel im Skript.

## Quellen / Bezuege

- Vision R00000 (Leitplanken 1, 2, 13, 14, 15); WBS I0011; ADR-0003, ADR-0004, ADR-0005, ADR-0009; Quellcode: `Source/Directory.Build.props`, `Source/KanbanE.BL/Instanz/Programmversion.cs`, `Source/KanbanE.Web/Start/Webanwendung.cs`, `Source/KanbanE.BL/Konfiguration/Konfigurationsdatei.cs`, `Source/KanbanE.AcceptanceTests/Testumgebung/Programmpfad.cs`, `Programmprozess.cs`, `SqlServerZugang.cs`.
- Vorlage `~/.claude/commands/erstelle-release-workflow.md` (Zwei-Stufen-Muster, Cross-Platform-Fallstricke); Skill `adr-vorlage`, `optionen-vor-entscheidung`, `verstaerken-und-pre-mortem`.
- Eigene Proben (oben). Aussagen über GitHub-Runner (Namen, vorinstallierte Werkzeuge, Tag-Muster mit `+`, Aktionen, Berechtigungen) und über die unterstützten Windows-Versionen stehen im Gedächtnis des Architekten und sind **nicht abgerufen**; der Probelauf `workflow_dispatch` ist die Gegenprobe.
