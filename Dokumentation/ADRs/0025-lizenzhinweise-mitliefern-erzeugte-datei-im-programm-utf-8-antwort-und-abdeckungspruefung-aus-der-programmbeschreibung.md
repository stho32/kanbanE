# ADR-0025: Lizenzhinweise mitliefern — eine erzeugte Datei im Programm unter `/LIZENZEN.md`, Antwort mit UTF-8, Abdeckungsprüfung gegen die Programmbeschreibung, Verweis in der Fußzeile

**Status**: Akzeptiert
**Datum**: 2026-11-30
**Entscheider**: Claude (autonom, architekt, Auftrag Betreiber)
**Kontext-Anforderung**: — (WBS I0165 „Lizenzhinweise mitliefern“; Vision Leitplanken 4 und 14; Auftrag des Betreibers: „Lizenzhinweise der eingebetteten Schriften und Pakete werden mitgeliefert“; F39)
**Erprobt durch**: Proben unter `gemeinsam/scratchpad/arch-165/` der Factory-Ablage (Stand `karte/165` ce363de = `main` plus I0033-Dokumente, .NET 10.0.100): Wiederherstellung für `linux-x64` und `win-x64`, gebautes Programm gegen eine Wegwerf-Datenbank `kanbanE_Test_arch165_<zeit>` (gelöscht), Aufrufe mit `curl`, Anzeige in Chrome und Firefox ohne Fenster. Ergebnisse im Abschnitt „Erprobt“. Nicht erprobt: die Erzeugung selbst (Generator ungebaut), Anzeige in Firefox mit Fenster.

## Kontext

Belege:

- Kriterium I0165 (WBS `Dokumentation/Planung/kanbane.md`): Gegeben die ausgelieferte Anwendung, wenn die Lizenzhinweise geöffnet werden, dann nennen sie die MIT-Lizenz von kanbanE und jede eingebettete Schrift und jedes Paket mit Lizenztext, darunter die OFL der Schriften.
- Heute im Code: `Source/KanbanE.Web/wwwroot/LIZENZEN.md` hat 513 Byte (MIT von kanbanE, Verweis auf `fonts/LICENSE-OFL.txt`, Gestaltung aus kanbanD); die Oberfläche trägt sechs Schriftdateien (IBM Plex Sans 400/500/600, IBM Plex Mono 400/500, dazu `fonts/LICENSE-OFL.txt`, 93 Zeilen). Kein Paket ist genannt, kein Verweis in der Oberfläche (`index.html` hat nur die Kopfzeile `header.kz`). `LICENSE` (MIT, „Copyright (c) 2026 Stefan Hoffmann“) liegt im Wurzelordner, nicht im Programm.
- Der Host liefert `wwwroot/**` als eingebettete Ressource (`ManifestEmbeddedFileProvider`, ADR-0003) über `UseStaticFiles` **vor** der Anmeldepflicht; die Einrichtungssperre gilt nur unter `/api` (`Einrichtungssperre.cs`). Der Rückfall `index.html` greift für unbekannte Pfade ohne Dateiendung.
- **Die Notiz der WBS stimmt nicht**: „`/LIZENZEN.md` liefert die Startseite, `.md` fehlt in der Typtabelle“ war „begründet aus der Tabelle, nicht geprobt“. Die Probe zeigt: `GET /LIZENZEN.md` antwortet 200 mit den Bytes der Datei und `Content-Type: text/markdown` — **ohne `charset`**. `FileExtensionContentTypeProvider` aus ASP.NET Core 10.0.0 kennt `.md` (`text/markdown`). Der echte Mangel ist ein anderer: Ohne Zeichensatz zeigt Chrome „OberflÃ¤che“, Firefox ebenso (Bildschirmfotos in der Ablage) — die deutschen Umlaute der Hinweise sind heute kaputt.
- Was im Programm steckt: Die Programmbeschreibung `KanbanE.Web.deps.json` nennt **25 NuGet-Pakete** (Azure.Core, Azure.Identity, Microsoft.Bcl.*, Microsoft.Data.SqlClient mit SNI-Laufzeit, Microsoft.Identity.Client, Microsoft.IdentityModel.*, Serilog und zwei Senken, System.ClientModel u. a.). Dieselben 25 stehen in `project.assets.json` (Ziel `net10.0` wie `net10.0/linux-x64` und `net10.0/win-x64`): die Menge ist plattformgleich. Eingetragen sind nur neun Pakete von Hand (`PackageReference` in BL und Web); drei davon (`Microsoft.Extensions.Configuration*`) liefert das Framework selbst, sie fehlen in der Beschreibung. Reine Nutzung von npm gibt es nicht: die Oberfläche ist eigenes JavaScript ohne `package.json`, nur die Schriften sind Fremdbestand (Dateinamen im Fontsource-Schema).
- Das selbstständige Programm (I0011, ADR-0023) bündelt die Laufzeit: `Microsoft.NETCore.App.Runtime.<rid>` und `Microsoft.AspNetCore.App.Runtime.<rid>` (MIT) mit je einer `THIRD-PARTY-NOTICES.TXT` (76 623 und 55 638 Byte für Linux, 78 041 und 56 748 Byte für Windows — Fremdteile der Laufzeit mit eigenen Hinweisen) liegen im NuGet-Zwischenspeicher, sobald für die Plattform wiederhergestellt wurde.
- **Lizenztexte liegen nicht in den Paketen**: Von den 25 Paketen tragen 19 nur einen Lizenzausdruck (16 × `MIT`, 3 × `Apache-2.0`) in der `.nuspec`, **keine** Lizenzdatei; fünf MIT-Pakete bringen `THIRD-PARTY-NOTICES.TXT` und meist `LICENSE.TXT` mit; Serilog.Sinks.Console und Serilog.Sinks.File nennen keinen Urheber (`<copyright>` fehlt). Ein NOTICE einer Apache-Bibliothek ist unter den 25 nicht vorhanden. `Microsoft.Data.SqlClient.SNI.runtime` (nur Windows, native Bibliothek) trägt **keinen** MIT-Text, sondern „Microsoft Software License Terms“ mit Weitergabebedingungen (`LICENSE.txt` im Paket).
- Muster im Bestand des Vorgängers: kanbanD erzeugt `web/LIZENZEN.md` aus `Cargo.lock` mit einem Generator, bettet die Datei ein und sichert sie mit einem Test gegen das Veralten (kanbanD ADR-0045, dort Nachtrag N1: die Liste ist eine Obermenge). Die Hinweise sind dort 15 546 Zeilen lang.

Qualitätsszenarien:

1. **Vollständigkeit** — Kommt ein Paket, eine neue Version oder eine Schrift dazu, ohne dass die Datei erneuert wird, wird das Gate rot, ohne dass jemand 25 Einträge nachzählt.
2. **Selbstständigkeit** — Wer nur die ausgelieferte Programmdatei hat, findet die Hinweise im laufenden Programm, ohne Netz und ohne Anmeldung; auch vor der Einrichtung.
3. **Lesbarkeit** — Die Hinweise erscheinen im Browser als Text mit richtigen Umlauten, ohne Download-Dialog.
4. **Rechtlich belastbar** — Jede Lizenz erscheint mit vollem Text (MIT, Apache-2.0, OFL 1.1, die Microsoft-Bedingungen der SNI-Bibliothek), jeder Urheber, wo die Quelle einen nennt; Hinweise der Laufzeit stehen wörtlich dabei. (Technische Umsetzung der Hinweispflicht, keine Rechtsberatung.)
5. **Wenig Pflege** — Die Datei ist ein Erzeugnis; Handpflege entfällt.

## Optionen

### Entscheidung 1: Wo liegen die Hinweise?

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| **A** Eine Datei im Programm, eingebettet unter fester Adresse `/LIZENZEN.md`, **und** dieselben Bytes als `LIZENZEN.md` im Paket neben `LICENSE` | Wer das Programm betreibt, hat sie; wer das Archiv ansieht, sieht sie ohne Start; ein Quelltext, zwei Fundorte | Das Paket ändert sich (B0203 „genau diese Dateien“ verlangt nachziehen); zwei Fundorte müssen gleich bleiben | Test: Paket-Datei byte-gleich zur eingebetteten (Quelle: dieselbe Datei im Repository) |
| B Nur im Programm | Eine Stelle; erfüllt das Kriterium wörtlich | Wer das Archiv entpackt und das Programm nie startet (Weitergabe, Prüfung), sieht nur `LICENSE`; die Hinweise der Pakete liegen dann nur im Programm | — |
| C Nur im Archiv neben dem Programm | Einfach zu lesen | Verletzt das Kriterium („ausgelieferte Anwendung … geöffnet“); die einzelne Programmdatei trägt nichts | — (verworfen) |
| D Ausgabe über die Kommandozeile (`kanbanE lizenzen`) | Funktioniert ohne Browser | Neuer Befehl ohne Nachfrage; nicht das, was „geöffnet“ in einer Oberflächenanwendung heißt | — |

### Entscheidung 2: Wie antwortet das Programm — Adresse, Inhaltstyp, Zugang?

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| **A** Bestehende statische Auslieferung, `.md` und `.txt` bekommen **`text/plain; charset=utf-8`** über einen `FileExtensionContentTypeProvider` in den `StaticFileOptions` (zwei Zeilen) | Beseitigt den belegten Fehler (Umlaute); Browser zeigen Text statt Download in jeder Form; Zugang bleibt anonym und vor der Einrichtung (Probe) | `.md` trägt nicht den „richtigen“ Typ; die Seite erscheint als Quelltext, nicht gerendert | Probe Firefox/Chrome (unten), Test `Content-Type` samt `charset` |
| B `.md` → `text/markdown; charset=utf-8` | Richtiger Typ; in Chrome und Firefox (ohne Fenster) angezeigt | Ob Firefox mit Fenster inline zeigt oder zum Speichern anbietet, ist nicht belegt | Handprobe; bei Download-Dialog auf A zurück (ein Wert) |
| C Unverändert (`text/markdown` ohne Zeichensatz) | Keine Änderung | **Heute kaputt**: „OberflÃ¤che“ in Chrome und Firefox | Probe (rot) |
| D Gerenderte Seite `lizenzen.html` (aus Markdown erzeugt) | Schöne Darstellung, Design-Tokens | Zweite Form derselben Daten, Maskierung, ein Markdown-Umwandler als neue Abhängigkeit — für einen Pflichttext überdimensioniert | — |

### Entscheidung 3: Woher kommt die Liste?

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| **A** **Erzeugt** von einem Werkzeug aus Programmbeschreibung (Pakete), `fonts/`, `LICENSE`, Standardtexten und dem NuGet-Zwischenspeicher; die Datei wird **committet** und eingebettet; ein Test prüft Vollständigkeit (Entscheidung 4) | Quelle ist das Programm selbst, nicht ein zweites Verzeichnis; die Datei ist im Review sichtbar; Programm und Gate brauchen den Zwischenspeicher nicht | Die Datei kann veralten — durch Entscheidung 4 abgefangen; das Werkzeug muss laufen, wenn sich Pakete ändern | Mutante: Paketversion anheben ohne Neuerzeugung → Test rot |
| B Von Hand gepflegt | Kein Werkzeug | 25 Pakete mit Texten und die Laufzeit-Hinweise (rund 270 000 Byte) von Hand zu kopieren; jede Aktualisierung (Dependabot) driftet | — |
| C Zur Bauzeit erzeugt (MSBuild-Schritt, nicht committet) | Nie veraltet | Die Laufzeit-Hinweise liegen nur im Zwischenspeicher, wenn für die Plattform wiederhergestellt wurde — ein einfacher `dotnet build` hat sie nicht; Inhalt hängt vom Rechner ab; im Review unsichtbar | — |
| D Fremdwerkzeug (`nuget-license`, `dotnet-project-licenses`) | Fertig | Neue Abhängigkeit, liefert Ausdrücke und Adressen, keine Volltexte; Anpassung an Deutsch und an die Laufzeit-Hinweise bleibt | — |

Ort des Werkzeugs: ein Unterbefehl `lizenzen` in `KanbanE.Tools` (Muster ADR-0001/0009: Werkzeuge gehören nicht ins Programm); `KanbanE.BL` und `KanbanE.Web` bleiben frei davon, weil sie ausgeliefert werden.

### Entscheidung 4: Wie wird Vollständigkeit geprüft?

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| **A** Orakel ist `KanbanE.Web.deps.json` neben dem gestarteten Programm (alle Einträge mit `type: package`), dazu die Dateien unter `wwwroot/fonts` und die Fremddateien in `wwwroot`; der Testfall liest die **ausgelieferte** Datei über den Treiber | Prüft genau das, was ausgeliefert wird; findet Transitives; kein zweites Verzeichnis | Das Orakel fehlt im Einzeldatei-Programm (die Beschreibung ist eingebündelt): dort laufen nur die Prüfungen ohne Orakel | Mutanten: ein Paket mehr in der Beschreibung ohne Eintrag → rot; eine Schrift ohne Eintrag → rot |
| B Nur die `PackageReference`-Zeilen der Projekte | Einfach | Sieht neun Einträge statt 25: Transitives (Azure, Identity, IdentityModel) bliebe ungeprüft; drei Einträge liefert das Framework | Probe: neun gegen 25 |
| C `dotnet list package --include-transitive` als Prozess im Test | Offiziell | Langsam, braucht Netz oder Zwischenspeicher, zweite Wahrheit neben der Beschreibung | — |
| D `project.assets.json` des Web-Projekts | Gleiche Menge (Probe: 25 = 25) | Liegt nur im Build-Ordner des Quelltextbaums, nicht neben dem Programm; im Prüfablauf gegen ein veröffentlichtes Programm nicht greifbar | — |

### Entscheidung 5: Wie kommen vollständige Lizenztexte in die Datei?

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| **A** Standardtexte im Repository (MIT-Vorlage, Apache-2.0 aus `/usr/share/common-licenses`, OFL aus `fonts/LICENSE-OFL.txt`, die Microsoft-Bedingungen aus dem SNI-Paket), Urheberzeile je Paket aus der `.nuspec`; Hinweise der Laufzeit wörtlich aus den Laufzeitpaketen; vorhandene `NOTICE*` und Lizenzdateien der Pakete werden übernommen | Offline, wiederholbar; jeder Text steht einmal ganz da, Pakete verweisen mit ihrem Urheber darauf | Standardtexte müssen mit dem Ausdruck des Pakets zusammenpassen — unbekannter Ausdruck bricht die Erzeugung | Mutante: Paket mit unbekanntem Ausdruck (`BSD-3-Clause`) → Erzeugung bricht mit Meldung |
| B Texte aus dem Netz (SPDX) beim Erzeugen | Stets amtlich | Nicht wiederholbar, Netz nötig, Quelle ändert sich | — |
| C Nur Name, Ausdruck und Adresse | Kurz | Ist kein Lizenztext: bei Apache-2.0 muss der Text mitgehen; im LAN ohne Netz nicht lesbar | — (verworfen) |

### Entscheidung 6: Verweis aus der Oberfläche

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| **A** Ein Link „Lizenzen“ in einer Fußzeile von `index.html` (statisch, sichtbar in jedem Zustand: Einrichtung, Anmeldung, Board), `target="_blank" rel="noopener"` | Erreichbar auch vor Einrichtung und ohne Anmeldung; unabhängig davon, wann Navigation (I0161) und Hilfe (I0162) kommen | Eine Gestaltung ohne Wireframe: sie braucht Freigabe (Leitplanke 3) | Browser-Test je Zustand: Link vorhanden, öffnet 200 |
| B Eintrag im Kontomenü oder in der Navigation | Wo Nutzer Menüs suchen | Menü gibt es erst mit I0161; vor der Anmeldung nicht sichtbar (Kontomenü) | — |
| C Nur in der Kürzelhilfe (I0162) | Kein neues Element | Nur für Menschen, die `?` kennen; nicht vor der Anmeldung | — |
| D Kein Verweis | Nichts zu bauen | Hinweise nur für Menschen, die die Adresse kennen; das Kriterium spricht vom „Öffnen“ in der Anwendung | — |

## Entscheidung

**Gewählt: 1 A, 2 A (Rückfall B), 3 A, 4 A, 5 A, 6 A.**

1. **Datei.** `Source/KanbanE.Web/wwwroot/LIZENZEN.md` bleibt die Datei, wird aber vom Werkzeug **erzeugt** und committet; sie wird wie bisher eingebettet. Aufbau: Kopf (kanbanE unter MIT, Text vollständig wie `LICENSE`), „Schriften“ (je Familie mit Urheber, Verweis auf OFL, Text wörtlich aus `fonts/LICENSE-OFL.txt`), „Übernommene Gestaltung“ (wie heute), „Pakete“ (je Paket `Name Version`, Lizenzausdruck, Urheber aus der `.nuspec`, Verweis auf den Text unter „Lizenztexte“), „Lizenztexte“ (je verschiedener Text einmal vollständig: MIT-Vorlage, Apache-2.0, OFL 1.1, Microsoft-Bedingungen der SNI-Bibliothek; ein `NOTICE` eines Pakets hängt direkt unter dem Paket), „Laufzeit“ (die `THIRD-PARTY-NOTICES.TXT` der Laufzeitpakete für beide Plattformen wörtlich, mit Name und Version der Pakete). Die Liste ist wie bei kanbanD eine **Obermenge** über Windows und Linux (SNI-Bibliothek steht auch im Linux-Paket, obwohl dort nur ihre Windows-Teile liegen).
2. **Antwort.** Adresse bleibt `/LIZENZEN.md` (Großschreibung wie die Datei; der Fußzeilenlink nennt sie so). In `Webanwendung` bekommen die `StaticFileOptions` einen `ContentTypeProvider`, der `.md` und `.txt` als `text/plain; charset=utf-8` ausgibt; alles andere bleibt Standard. Kein eigener Endpunkt, kein neuer Pfad in der Routentabelle; die Datei bleibt anonym und vor der Anmeldepflicht (Probe). Die bestehenden Kopfzeilen `Cache-Control: public, max-age=3600` gelten weiter; ein erneuerter Text ist nach höchstens einer Stunde sichtbar.
3. **Werkzeug.** `dotnet run --project Source/KanbanE.Tools -- lizenzen` schreibt die Datei; `lizenzen --pruefen` erzeugt in den Speicher und vergleicht (Ausgang 1 bei Abweichung) — **nur zum Nachsehen für den Menschen und den Release-Lauf**, nicht für das Gate. Das Werkzeug liest: `KanbanE.Web.deps.json` des Web-Projekts (Paketliste), den NuGet-Zwischenspeicher für `.nuspec`, `LICENSE*`, `NOTICE*`, `THIRD-PARTY-NOTICES.TXT`, die Laufzeitpakete aus einer Wiederherstellung mit `-r win-x64` und `-r linux-x64` (eigener `RestoreOutputPath`, damit `obj` des Web-Projekts unberührt bleibt — **nicht erprobt**; der Entwickler prüft es), `Source/KanbanE.Web/wwwroot/fonts/`, `LICENSE`, und die Standardtexte in `Source/KanbanE.Tools/Lizenztexte/`. Unbekannter Lizenzausdruck oder fehlender Text: Abbruch mit der Meldung, welches Paket. Nichts wird aus dem Netz geholt, außer was `dotnet restore` ohnehin beschafft.
4. **Prüfung.** Ein Akzeptanztestfall in Fachsprache (Treiber der REST-API, Kategorie `Akzeptanz`, Muster A00063) ruft `GET /LIZENZEN.md` ohne Cookie auf und prüft gegen das **Orakel** `KanbanE.Web.deps.json` neben dem Programm: je Paket steht `Name Version` in der Datei und sein Lizenzausdruck hat einen Text; je Datei unter `wwwroot/fonts` steht die Familie; der OFL-Text steht wörtlich da; `LICENSE` steht wörtlich da. Kein Orakel nötig und deshalb auch in der Kategorie `Auslieferung` (Programm aus I0011): Antwort 200, `Content-Type` mit `charset=utf-8`, die Datei nennt „MIT License“, „SIL Open Font License“ und „Apache License“. Die Prüfung läuft in den drei Zuständen: Einrichtung offen, nach Einrichtung ohne Sitzung, mit Sitzung.
5. **Verweis.** Eine Fußzeile in `index.html` mit dem Link „Lizenzen“ (`/LIZENZEN.md`, neuer Tab). Aussehen und Stellung gibt der gestalter frei, bevor gebaut wird (Frage unten); die Fußzeile ist kein Navigationspunkt und bleibt von I0161 unberührt.
6. **Paket.** Das Skript aus ADR-0023 (A00060) legt zusätzlich `LIZENZEN.md` in den Paketordner (Kopie der Datei aus dem Quelltext). Das setzt I0011 auf `main` voraus; die Karte I0165 baut diese Zeile erst, wenn `Auslieferung/veroeffentlichen.sh` da ist, und zieht B0203 („genau diese Dateien“) und D00048 nach.

Bewusst in Kauf genommen:

- **Die Datei kann veralten, wenn jemand ein Paket ändert und das Werkzeug nicht ausführt.** Das Gate sieht es nur, wenn die Beschreibung eine Version oder ein Paket nennt, das die Datei nicht kennt — das ist die Regel. Eine Änderung nur am Lizenztext eines Pakets (gleiche Version) bemerkt der Test nicht; dafür ist `lizenzen --pruefen` im Release-Lauf (Ausgang 1) da.
- **Obermenge**: ein Leser sieht auch Pakete, die nur in einer Plattform vorkommen.
- **`text/plain`** statt `text/markdown`: die Datei erscheint als Quelltext. Rückweg auf B ist ein Wert.
- **Die Hinweise sind lang** (Laufzeit-Hinweise allein rund 270 000 Byte); das Programm trägt sie als eine Ressource unter 110 MB — unwesentlich.
- **Microsoft-Bedingungen der SNI-Bibliothek** sind keine Open-Source-Lizenz und verlangen u. a., dass Weitergebende Endnutzer auf Bedingungen verpflichten, die den Schutz mindestens so wahren. Die Datei gibt den Text wörtlich wieder; ob das für ein LAN-Programm genügt, ist keine technische Frage (Frage 1 unten).
- **Eingebettete Schriften nach Fontsource**: die Familie steht in der Datei, der Fundort (npm-Paket) nicht; die Schriften liegen als Dateien im Repository.

## Erprobt

| Probe | Befehl (Kern) | Ergebnis |
|---|---|---|
| Heutige Antwort | Programm aus `karte/165` (ce363de), Wegwerf-Datenbank, `curl --cacert ca.pem https://127.0.0.1:<port>/LIZENZEN.md` | **200**, `content-type: text/markdown`, 513 Byte, **kein `charset`**. `/fonts/LICENSE-OFL.txt` 200 `text/plain`, ebenfalls ohne `charset`. `/gibtsnicht.md` 404 (leerer Rumpf), `/gibtsnicht` 200 `text/html; charset=utf-8` (Rückfall). Einrichtung war offen, kein Cookie — die Datei war trotzdem erreichbar. |
| Typtabelle | `new FileExtensionContentTypeProvider().TryGetContentType(…)` | `LIZENZEN.md → text/markdown`, `.markdown → text/markdown`, `.txt → text/plain`: `.md` ist bekannt; die Notiz der WBS ist widerlegt. |
| Anzeige Chrome (ohne Fenster) | `--dump-dom` auf `/LIZENZEN.md` | Inline als Text, aber „Oberfl**Ã¤**che“ (Umlaut zerstört). |
| Anzeige Firefox (ohne Fenster) | Bildschirmfoto, kleiner Test-Server auf `127.0.0.1` | `text/markdown; charset=utf-8` und `text/plain; charset=utf-8`: richtig mit Umlauten; `text/markdown` ohne Zeichensatz: „GrÃ¶ÃŸe“. Download-Dialog erschien nicht; ob er mit Fenster erscheint, ist nicht belegt. |
| Mengen | `KanbanE.Web.deps.json` (Wiederherstellung `linux-x64`) gegen `project.assets.json` (`net10.0`, `linux-x64`, `win-x64`) | Alle drei Mengen gleich: **25** Pakete; neun `PackageReference`-Zeilen von Hand. |
| Texte im Zwischenspeicher | `.nuspec` und Dateien der 25 Pakete und der Laufzeitpakete | 19 Pakete nur mit Ausdruck (`MIT` 16, `Apache-2.0` 3), ohne Datei; 5 mit Hinweisdatei; Serilog-Senken ohne Urheber; kein `NOTICE`; SNI-Paket mit eigenem Lizenztext (kein MIT); Laufzeit-Hinweise je 55–78 KB; Apache-2.0-Volltext vorhanden unter `/usr/share/common-licenses/Apache-2.0`. |

Aufgeräumt: Wegwerf-Datenbank gelöscht (`sys.databases` ohne `kanbanE_Test_arch165%`), Programm und Test-Server beendet (`ps` leer, Ports frei), Kopien und Zwischenspeicher der Probe entfernt.

## Konsequenzen

- Neue Bausteine: [A00064 Lizenzhinweise](../Architektur/A00064-lizenzhinweise.md) (die erzeugte Datei und ihre Antwort), [A00065 Lizenzgenerator](../Architektur/A00065-lizenzgenerator.md) (Werkzeug), [A00066 Lizenzprüfung](../Architektur/A00066-lizenzpruefung.md) (Akzeptanztest). A00020 (Werkzeuge) bekommt einen zweiten Befehl neben dem Weiterreichen an Playwright.
- **Durchsetzung** der Regel „jedes im Programm enthaltene Paket und jede Schrift steht in den Hinweisen“ (sonst ein Wunsch): der Akzeptanztestfall aus Entscheidung 4. Mutanten, jeder muss den Test rot machen: (a) ein Eintrag der Beschreibung ohne Gegenstück in der Datei (Probe: Paket in `KanbanE.Web.csproj` anhängen, bauen, Gate fahren — rot); (b) eine Schrift ohne Eintrag; (c) die Datei ohne `charset` ausliefern; (d) `ContentTypeProvider` entfernen; (e) die Datei hinter der Anmeldepflicht ausliefern (nach `Anmeldepflicht.Setze` mappen).
- **Body-Grenze** (Gelerntes der Projektschicht): nicht anwendbar — die Datei wird nur mit `GET`/`HEAD` gelesen, ein Anfragekörper wird nicht gelesen.
- **Allquantor** (gelernt): „jedes Paket“ und „jede Schrift“ werden über die ganze Menge der Beschreibung bzw. des Ordners geprüft, nicht an Beispielen.
- **Nach I0011**: B0203 und D00048 nennen `LIZENZEN.md` im Paket; der Test der Auslieferung nimmt die Datei in die Aufzählung („genau diese Dateien“) auf. B0207 („jede Datei unter `wwwroot` außer `index.html` und `LIZENZEN.md`“) braucht die Ausnahme nicht mehr — die Datei kommt mit 200 und denselben Bytes (Probe).
- `A00006` verlinkt die Datei; A00001 („die ausgelieferte Anwendung nennt sie (I0165)“) ist mit dieser ADR eingelöst.
- Neue Abhängigkeit: keine. `KanbanE.Tools` liest nur Dateien und den Zwischenspeicher; kein neues Paket.

## Pre-Mortem

Es ist ein Monat nach dem ersten Release. Es ging schief, weil …

1. **… Dependabot ein Paket anhob und niemand das Werkzeug ausführte.** Früh-Indikator: der Testfall nennt „Paket X 1.2.4 fehlt“. Gegenmaßnahme: Meldung nennt den Befehl; der Test ist Teil des Gates.
2. **… ein Paket den Ausdruck wechselte** (`MIT` → `BSD-3-Clause`) **oder eine Lizenz mit eigener Datei brachte.** Früh-Indikator: das Werkzeug bricht mit „unbekannter Ausdruck bei Paket X“ ab. Gegenmaßnahme: Standardtext ergänzen, sonst nichts; kein stilles Überspringen.
3. **… der Test wegen fehlender Beschreibung neben dem Programm nie lief** (nur das Einzeldatei-Programm geprüft). Früh-Indikator: der Auslieferungslauf prüft nur die Prüfungen ohne Orakel. Gegenmaßnahme: das Gate auf `main` fährt die Kategorie `Akzeptanz` mit `dotnet KanbanE.Web.dll`; der Release-Lauf ergänzt `lizenzen --pruefen`.
4. **… Firefox mit Fenster die Datei zum Speichern anbot.** Gegenmaßnahme: Wir liefern `text/plain`; B (`text/markdown`) bleibt Ausweichvariante, falls jemand einen Renderer einbinden will.
5. **… der Link in der Fußzeile den Aufbau der Seiten stört** (Fußzeile über dem Board, auf dem Handy). Gegenmaßnahme: gestalter-Freigabe vor dem Bau, Browser-Test je Zustand.

## Offene Fragen (mit Empfehlung)

1. **Genügt es, die Microsoft-Bedingungen der SNI-Bibliothek wörtlich in die Hinweise aufzunehmen?** (Frage an den **Betreiber**; nur er kann das für das Projekt bewerten, die Rolle gibt keine Rechtsberatung.) Empfehlung: ja für ein von Hand betriebenes LAN-Programm; eine Änderung wäre ein Wechsel der Treiberbibliothek (nicht vorgesehen).
2. **Wo steht die Fußzeile und wie sieht sie aus** (Wireframes kennen sie nicht, Leitplanke 3)? (Frage an den **gestalter**, bevor der entwickler baut.) Empfehlung: eine schlichte Zeile am Seitenende in kleiner Schrift, Link „Lizenzen“.
3. **Reihenfolge mit I0011**: Die Paketzeile (Entscheidung 6) braucht das Skript aus I0011. (Frage an den **Director**.) Empfehlung: als eigene Bubble „Paket trägt `LIZENZEN.md`“ mit „Braucht I0011“; die Karte ist nicht blockiert, wenn I0011 später landet.
4. **Notiz der WBS und B0207 berichtigen.** (Frage an den **planer**.) Empfehlung: die Notiz „`/LIZENZEN.md` liefert die Startseite“ streichen (widerlegt) und in B0207 die Ausnahme für `LIZENZEN.md` entfernen.

## Quellen / Bezüge

- Vision R00000 (Leitplanken 3, 4, 13, 14), WBS I0165 und I0011 samt Notiz zu `/LIZENZEN.md`, ADR-0001, ADR-0003, ADR-0009, ADR-0023, A00006, A00020, A00058–A00063; Quellcode: `Source/KanbanE.Web/Start/Webanwendung.cs`, `Startseite.cs`, `Einrichtung/Einrichtungssperre.cs`, `wwwroot/LIZENZEN.md`, `wwwroot/index.html`.
- kanbanD ADR-0045 (Lizenzhinweise aus der Paketliste erzeugt, eingebettet, mit Test; N1 Obermenge) — Vorbild, im Nachbarprojekt `~/Projekte/kanbanD` gelesen.
- Eigene Proben (oben). Aussagen über Aussehen in Firefox mit Fenster und über die Rechtswirkung der Microsoft-Bedingungen stehen im Gedächtnis des Architekten und sind **nicht abgerufen**.
