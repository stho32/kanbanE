---
id: R00017
status: Neu
datum: 2026-11-30
---

# R00017: Lizenzhinweise mitliefern

## Beschreibung

Wer kanbanE betreibt oder benutzt, öffnet die Lizenzhinweise in der laufenden Anwendung, ohne Anmeldung und auch vor der Einrichtung. Die Hinweise nennen die MIT-Lizenz von kanbanE, jede eingebettete Schrift und jedes NuGet-Paket, das im Programm steckt, jeweils mit dem vollen Lizenztext, darunter die SIL Open Font License der Schriften. Sie erscheinen im Browser als lesbarer Text mit richtigen Umlauten, und dieselbe Datei liegt im Paket neben `LICENSE`. Die Hinweise entstehen aus dem Programm selbst; kommt ein NuGet-Paket dazu, ohne dass sie erneuert werden, wird das Gate rot.

Zahlt ein auf: [Vision](R00000-vision.md) — Leitplanke 4 („Lizenzhinweise gehen mit“), Leitplanke 14 (MIT wie kanbanD), Leitplanke 1 (ein Prozess, Oberfläche eingebettet) und Leitplanke 13 (Programm wird von Hand betrieben und weitergegeben).

Hinweis zum Domänenwissen: „Lizenzhinweise“ steht nicht im Glossar. Diese Anforderung meint damit die eine Datei `LIZENZEN.md`, die das Programm unter `/LIZENZEN.md` ausliefert und die im Paket liegt. Der Eintrag [Paket](../Dokumentation/Domaenenwissen/D00048-paket.md) zählt `LIZENZEN.md` noch nicht auf (Offene Fragen).

### Domänenbezug
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Einrichtung](../Dokumentation/Domaenenwissen/D00012-einrichtung.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md)
- [Release](../Dokumentation/Domaenenwissen/D00047-release.md)
- [Paket](../Dokumentation/Domaenenwissen/D00048-paket.md)
- [Version](../Dokumentation/Domaenenwissen/D00049-version.md)

## User Stories

### US-1

**Der Superadmin liest die Lizenzen vor der Einrichtung**

Als Superadmin, der kanbanE gerade zum ersten Mal gestartet hat, möchte ich die Lizenzhinweise öffnen, bevor ich die Instanz einrichte, damit ich weiß, unter welchen Bedingungen ich das Programm und seine Teile betreibe.

**Szenario: Hinweise von der Einrichtungsseite**
- **Gegeben** eine frisch gestartete Instanz, deren Einrichtung noch offen ist
- **Wenn** der Superadmin auf der Einrichtungsseite „Lizenzen“ öffnet
- **Dann** öffnet sich in einem neuen Tab ein Text, der kanbanE unter der „MIT License“ mit „Copyright (c) 2026 Stefan Hoffmann“ nennt und die Schriften „IBM Plex Sans“ und „IBM Plex Mono“ von IBM Corp. unter der SIL Open Font License 1.1 mit ihrem vollen Text
- **Und** Umlaute stehen richtig: „Oberfläche“, nicht „OberflÃ¤che“

### US-2

**Wer das Paket weitergibt, sieht alle Lizenzen ohne Start**

Als Superadmin, der das Paket eines Release an die Kollegin einer Nachbarabteilung weitergibt, möchte ich die Lizenzhinweise im entpackten Paket lesen, ohne das Programm zu starten, damit ich jede Lizenz mitgeben kann, die das Programm enthält.

**Szenario: Hinweise im Paket**
- **Gegeben** das Paket `kanbanE-1.2.3-linux-x64.tar.gz` aus dem Release zum Tag `v1.2.3`
- **Wenn** er es entpackt und `LIZENZEN.md` neben `LICENSE` öffnet
- **Dann** steht dort `Serilog 4.4.0` mit dem Ausdruck `Apache-2.0` und `Azure.Core 1.38.0` mit `MIT` und dem Urheber „© Microsoft Corporation. All rights reserved.“, und der volle Text der Apache License 2.0 und der MIT-Lizenz steht je einmal darin
- **Und** `Microsoft.Data.SqlClient.SNI.runtime 6.0.2` steht mit dem vollen Text seiner „MICROSOFT SOFTWARE LICENSE TERMS“, und die Datei hat dieselben Bytes wie die, die das gestartete Programm unter `/LIZENZEN.md` ausliefert

### US-3

**Eine Person auf dem Board findet die Lizenzen**

Als Benutzer `mi`, der auf dem Board „Entwicklung“ arbeitet, möchte ich die Lizenzhinweise von jeder Seite aus öffnen, damit ich sie nicht erst über eine Adresse suchen muss und mein Board dabei offen bleibt.

**Szenario: angemeldet vom Board**
- **Gegeben** `mi` ist angemeldet und sieht das Board „Entwicklung“
- **Wenn** `mi` „Lizenzen“ öffnet
- **Dann** erscheinen dieselben Hinweise wie in US-1 in einem neuen Tab
- **Und** im ersten Tab steht weiter das Board „Entwicklung“

**Szenario: abgemeldet von der Anmeldeseite**
- **Gegeben** `mi` hat sich abgemeldet und sieht die Anmeldeseite
- **Wenn** `mi` „Lizenzen“ öffnet
- **Dann** erscheinen die Hinweise ohne Anmeldung, es kommt weder die Anmeldeseite noch die Abweisung `anmeldung.erforderlich`

## Funktionale Anforderungen

- Die Lizenzhinweise sind eine Datei, die das Programm unter `/LIZENZEN.md` ausliefert, ohne Anmeldung und in jedem Zustand der Einrichtung.
- `.md` und `.txt` werden als `text/plain; charset=utf-8` ausgeliefert; jede andere Datei behält ihren Inhaltstyp.
- Die Datei entsteht mit einem Werkzeugbefehl (`lizenzen`) aus der Programmbeschreibung, den Schriftdateien, `LICENSE` und Standardtexten. Sie wird committet und eingebettet und nie von Hand geschrieben.
- Sie nennt jedes NuGet-Paket mit Name, Version, Lizenzausdruck und Urheber (wo die Quelle einen nennt) und jede Schriftfamilie mit Urheber. Jeder verschiedene Lizenztext steht einmal vollständig darin, ebenso die Hinweisdateien der NuGet-Pakete und der Laufzeit beider Plattformen.
- Beim Eintrag von `Microsoft.Data.SqlClient.SNI.runtime` steht neben dem Text seiner Bedingungen der Satz „Dieses NuGet-Paket steht nicht unter der MIT-Lizenz, sondern unter den folgenden Bedingungen; Ziffer 3 regelt die Weitergabe.“ Der Satz ist Standardtext des Werkzeugs, ohne Auslegung und ohne Rechtsbehauptung.
- Die Liste ist eine Obermenge über Windows und Linux.
- Ein unbekannter Lizenzausdruck bricht die Erzeugung ab und nennt das NuGet-Paket; nichts wird still übersprungen.
- Jede Seite der Oberfläche (Einrichtung, Anmeldung, Board) trägt einen Verweis „Lizenzen“, der die Hinweise in einem neuen Tab öffnet.
- Das Paket jedes Release enthält `LIZENZEN.md` neben `LICENSE`.

## Nicht-funktionale Anforderungen

- Performance: keine Grenze nötig. Die Datei ist eine eingebettete statische Ressource; `Cache-Control: public, max-age=3600` gilt wie für jede Datei der Oberfläche.
- Sicherheit: Die Datei ist ohne Anmeldung lesbar, weil sie nur öffentliche Lizenztexte enthält. Es gibt keinen neuen Weg und keine neue Abhängigkeit. Das Werkzeug holt nichts aus dem Netz, außer was `dotnet restore` beschafft.
- Benutzerfreundlichkeit: Der Verweis ist per Tastatur erreichbar. Aussehen und Stelle legt der gestalter vor dem Bau fest.
- Rechtliches: Die Hinweise setzen die Hinweispflicht technisch um; sie sind keine Rechtsberatung.

## Akzeptanzkriterien

In Klammern steht die vorgeschlagene Testebene je Kriterium; die endgültige nennt der entwickler im Bericht. Einen Interactor gibt es nicht: Die Interaction hat keine Fachlogik, es gibt nur eine statische Datei und ein Werkzeug (ADR-0025). Die Kriterien zur Antwort und zum Inhalt laufen als Akzeptanztests mit dem API-Treiber gegen das echte Programm (A00066), der Verweis als Browser-Test. **Orakel** heißt: die Programmbeschreibung `KanbanE.Web.deps.json` neben dem gestarteten Programm. Laut Probe des architekt nennt sie heute 25 NuGet-Pakete (19 nur mit Ausdruck: 16 × `MIT`, 3 × `Apache-2.0`; 5 MIT-NuGet-Pakete mit Hinweisdatei; 1 mit eigener Lizenzdatei; 19 + 5 + 1 = 25). Der Test zählt aus dem Orakel und schreibt die Zahl nie fest.

### Öffnen ohne Anmeldung

- [ ] Gegeben eine Instanz mit offener Einrichtung, dieselbe nach der Einrichtung ohne Sitzung und dieselbe mit Sitzung, wenn die Lizenzhinweise geöffnet werden, dann antworten sie mit 200 und `text/plain; charset=utf-8`, und der Text enthält „Oberfläche“ in UTF-8 sowie „MIT License“, „SIL Open Font License“ und „Apache License“. Ebenso kommt `fonts/LICENSE-OFL.txt` mit `charset=utf-8`. Heute rot: 200, aber `text/markdown` ohne Zeichensatz. Mutanten, jeder muss rot werden: Zeichensatz entfernt, eigene Typzuordnung entfernt, Datei hinter der Anmeldepflicht. (Akzeptanztest, API-Treiber, Kategorien `Akzeptanz` und `Auslieferung`; braucht kein Orakel und läuft darum auch gegen das Einzeldatei-Programm)

### Inhalt

- [ ] Gegeben die Datei `LICENSE` im Repository, wenn die Lizenzhinweise geöffnet werden, dann steht ihr Text wörtlich darin, mit der Zeile „Copyright (c) 2026 Stefan Hoffmann“. Heute rot: die Hinweise verweisen nur auf `LICENSE`. (Akzeptanztest)
- [ ] Gegeben die Schriftdateien unter `wwwroot/fonts` (heute drei Dateien IBM Plex Sans und zwei IBM Plex Mono, also zwei Familien), wenn die Lizenzhinweise geöffnet werden, dann steht jede Familie mit Urheber und der SIL Open Font License 1.1 darin, und der Text von `fonts/LICENSE-OFL.txt` steht wörtlich darin. Abtastung über alle Dateien des Ordners. Mutant: eine Schriftdatei einer dritten Familie ohne Eintrag → rot, die Meldung nennt die Datei. Heute rot: der OFL-Text fehlt. (Akzeptanztest, Orakel `wwwroot/fonts`)
- [ ] Gegeben das Orakel, wenn die Lizenzhinweise geöffnet werden, dann steht jedes NuGet-Paket mit `type: package` als `Name Version` darin (`Serilog/4.4.0` als `Serilog 4.4.0`) samt seinem Lizenzausdruck oder seiner Lizenzdatei, und zu jedem Ausdruck steht ein vollständiger Lizenztext darin. Abtastung über die ganze Menge. Mutant: ein NuGet-Paket mehr im Programm, ohne die Hinweise neu zu erzeugen → rot, die Meldung nennt Name und Version. Heute rot: kein NuGet-Paket genannt. (Akzeptanztest, Orakel)
- [ ] Gegeben die Hinweise sind mit dem Werkzeug erzeugt, wenn sie mit den Quellen verglichen werden, dann steht jede Lizenz wörtlich darin: die MIT-Vorlage, die Apache License 2.0, die OFL 1.1 und die „MICROSOFT SOFTWARE LICENSE TERMS“ von `Microsoft.Data.SqlClient.SNI.runtime` so, wie sie im NuGet-Paket liegen. Ebenso wörtlich stehen die Hinweisdateien der NuGet-Pakete und die `THIRD-PARTY-NOTICES.TXT` der Laufzeit-NuGet-Pakete beider Plattformen darin, je mit Name und Version. (Probe: `lizenzen --pruefen` am Stand der Karte, Ausgang 0; der Akzeptanztest prüft je Text die Kopfzeile)

### Erzeugung

- [ ] Gegeben ein NuGet-Paket mit dem Lizenzausdruck `BSD-3-Clause`, für den kein Standardtext vorliegt, wenn die Hinweise erzeugt werden, dann bricht die Erzeugung mit einem Ausgang ungleich 0 ab, die Meldung nennt NuGet-Paket und Ausdruck, und die bisherige Datei bleibt unverändert. (Einheitstest der Zuordnung; Ort der Werkzeug-Tests siehe Offene Fragen)
- [ ] Gegeben die committete Datei gleicht der Erzeugung, wenn `lizenzen --pruefen` läuft, dann ist der Ausgang 0; nach Änderung eines Zeichens in der Datei ist der Ausgang 1, und die Datei bleibt dabei unverändert. Zweimal erzeugt ergibt dieselben Bytes. (Probe am Werkzeug)

### Verweis

- [ ] Gegeben die Einrichtungsseite einer frischen Instanz, die Anmeldeseite und das Board „Entwicklung“ mit angemeldetem `mi`, wenn auf jeder dieser Seiten der Verweis „Lizenzen“ gesucht wird, dann ist er sichtbar und per Tastatur erreichbar und öffnet die Lizenzhinweise mit 200 in einem neuen Tab; im ersten Tab bleibt die Seite stehen. Heute rot: es gibt keinen Verweis. (Browser-Test: Sichtbarkeit und neuer Tab sind Browser-Eigenes)

### Paket

- [ ] Gegeben das Paket zum Tag `v1.2.3` für `linux-x64` und `win-x64`, wenn es entpackt wird, dann enthält der Ordner `kanbanE-1.2.3-<rid>/` genau die Programmdatei, `kanbanE.beispiel.json`, `LIESMICH.md`, `LICENSE` und `LIZENZEN.md`, und `LIZENZEN.md` hat dieselben Bytes wie die Antwort des Programms auf `/LIZENZEN.md`. Die Prüfung der Oberfläche aus dem Programm nimmt `LIZENZEN.md` nicht aus. Heute rot: es gibt kein Paket mit `LIZENZEN.md`. (Probe der Auslieferung, Kategorie `Auslieferung`; braucht I0011 auf `main`)

## Betroffene Verzeichnisstruktur

- `Source/KanbanE.Web/Start/Webanwendung.cs`: eigene Typzuordnung für `.md` und `.txt` in den `StaticFileOptions`.
- `Source/KanbanE.Web/wwwroot/LIZENZEN.md`: wird erzeugt und committet. `wwwroot/index.html` bekommt die Fußzeile mit dem Verweis.
- `Source/KanbanE.Tools/`: Unterbefehl `lizenzen` neben dem Weiterreichen an Playwright (A00020, A00065), die Standardtexte in `Lizenztexte/`.
- `Source/KanbanE.AcceptanceTests/Testfaelle/Lizenzen/` und `Testsprache/Lizenzen/`: Lizenzprüfung (A00066); der Browser-Test des Verweises unter `Testfaelle/Oberflaeche/`.
- `Auslieferung/veroeffentlichen.sh` (aus I0011): Kopie von `LIZENZEN.md` in den Paketordner, und der Test der Auslieferung zählt sie auf.

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (B0227–B0238). Welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler.

1. **Test zuerst**: Testfall „Lizenzhinweise vollständig“ (B0227) und „Hinweise ohne Anmeldung lesbar“ (B0228), beide rot
2. **Antwort**: Typzuordnung `.md`/`.txt` → `text/plain; charset=utf-8` (B0229)
3. **Erzeugung** in `KanbanE.Tools`
   - 3.1 Paketliste aus der Programmbeschreibung (B0230)
   - 3.2 Angaben je Paket aus dem NuGet-Zwischenspeicher (B0231)
   - 3.3 Lizenztext je Paket oder Abbruch (B0232)
   - 3.4 Hinweise der Laufzeit für `win-x64` und `linux-x64` (B0233)
   - 3.5 Schriftfamilien aus `wwwroot/fonts` (B0234)
   - 3.6 Zusammensetzen in fester Reihenfolge (B0235)
   - 3.7 Befehl `lizenzen [--pruefen]`, Datei erzeugen und committen (B0236)
4. **Verweis** in der Fußzeile, nachdem der gestalter Aussehen und Stelle festgelegt hat (B0237)
5. **Paket**: sobald I0011 auf `main` liegt, `main` holen, Kopie im Paket, Test der Auslieferung nachziehen (B0238)

Kein Artboard: D0018 hat kein Wireframe für eine Fußzeile, siehe Offene Fragen.

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

Die Entscheidungen und ihre Varianten stehen in [ADR-0025](../Dokumentation/ADRs/0025-lizenzhinweise-mitliefern-erzeugte-datei-im-programm-utf-8-antwort-und-abdeckungspruefung-aus-der-programmbeschreibung.md); die Bausteine sind [A00064 Lizenzhinweise](../Dokumentation/Architektur/A00064-lizenzhinweise.md), [A00065 Lizenzgenerator](../Dokumentation/Architektur/A00065-lizenzgenerator.md) und [A00066 Lizenzprüfung](../Dokumentation/Architektur/A00066-lizenzpruefung.md).

**Wichtige Einstiegsstellen:** `Webanwendung` (Typzuordnung), `index.html` (Fußzeile), `KanbanE.Tools/Program.cs` (Unterbefehl), das Veröffentlichungsskript aus I0011 (Paket).

- Paketliste (Operation, pur): Programmbeschreibung → Pakete (Name, Version), ohne Projekte, ohne Doppelte.
- Paketangaben (Operation, Ressource Dateisystem): Paket → Ausdruck oder Lizenzdatei, Urheber, Hinweisdateien.
- Lizenztexte (Operation, pur): Ausdruck → Standardtext oder Abbruch mit Paket und Ausdruck.
- Laufzeit-Hinweise (Operation, Ressource SDK): Plattformkennungen → Hinweise der Laufzeitpakete.
- Schriftfamilien (Operation): Ordner `fonts` → Familien mit Urheber und OFL-Text.
- Hinweis-Setzer (Operation, pur): Lizenzmodell → Markdown, deterministisch.
- Befehl `lizenzen` (Integration): liest, setzt zusammen, schreibt oder vergleicht.
- Die Datensätze dazwischen sind unveränderlich; die Namen entscheidet der entwickler.

### Änderungen an bestehenden Klassen

- `Webanwendung`: `StaticFileOptions` bekommen einen `ContentTypeProvider`.
- `KanbanE.Tools/Program.cs`: verteilt auf `lizenzen` oder wie bisher auf Playwright.
- Testumgebung (A00014): liefert den Pfad der Programmbeschreibung neben dem gestarteten Programm, falls sie ihn noch nicht kennt.

## Tests

Nach dem Skill `test-pyramide`, mit der Ausnahme aus ADR-0025: Die Regel „Interactor je Interaction“ greift nicht, weil es keine Fachlogik gibt.

**Kandidaten für Unit Tests (pure Logik nach IOSP):** Paketliste, Lizenztext-Zuordnung, Schriftfamilien, Hinweis-Setzer; sie brauchen ein Testprojekt mit Verweis auf `KanbanE.Tools` (Offene Fragen).

**Integration:** Paketangaben und Laufzeit-Hinweise gegen den echten Zwischenspeicher; `lizenzen --pruefen` als Probe.
**E2E:** die Kriterien „Öffnen ohne Anmeldung“ und „Inhalt“ als Akzeptanztests mit dem API-Treiber gegen das Programm auf freiem Port; der Verweis als Browser-Test in drei Zuständen; das Paket in der Kategorie `Auslieferung`.

## Abhängigkeiten

- Abhängig von: R00001 Gerüst: Programm starten (I0001, auf `main`) mit Akzeptanztest-Projekt, API- und Browser-Treiber; R00015 Release ausliefern (I0011, in Review und Entwicklertest) für das Paket und das Veröffentlichungsskript — in der WBS als `Braucht I0011`; ADR-0025, A00064–A00066.
- Blockiert: keine Interaction über `Braucht`. Jede spätere Karte, die ein NuGet-Paket oder eine Schrift hinzufügt, muss die Hinweise neu erzeugen, sonst wird das Gate rot.

## Offene Fragen

- **Fußzeile** (gestalter): Aussehen und Stelle des Verweises „Lizenzen“ legt der gestalter vor dem Bau fest (Leitplanke 3, kein Wireframe). Das Kriterium nennt nur „sichtbar auf Einrichtung, Anmeldung und Board“.
- **Ort der Werkzeug-Tests** (entwickler): Kein Testprojekt referenziert `KanbanE.Tools`, und ein siebtes Projekt bricht R1 (ADR-0009). Empfehlung: Verweis aus `KanbanE.BL.Tests` auf `KanbanE.Tools`; R2 verbietet dort nur `KanbanE.Web`.
- **`RestoreOutputPath`** (entwickler): Ob eine Wiederherstellung mit eigenem Ausgabeordner das `obj` des Web-Projekts unberührt lässt, ist nicht erprobt (A00065).
- **Begriffe** (fachspezialist): „Lizenzhinweise“ fehlt im Glossar; [Paket](../Dokumentation/Domaenenwissen/D00048-paket.md) zählt `LIZENZEN.md` noch nicht zu den Dateien des Pakets.
- **R00015 nennt eine Ausnahme**: Die Anforderung von I0011 nimmt `LIZENZEN.md` aus der Abtastung der Oberfläche aus. Die Probe in ADR-0025 widerlegt den Grund. Diese Anforderung hebt die Ausnahme im Test auf (Kriterium „Paket“); R00015 selbst bleibt unverändert.

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- Keine. Vorschlag an den Director, nicht Teil dieser Anforderung: Der Release-Lauf ruft `lizenzen --pruefen` auf, damit auch ein geänderter Lizenztext bei gleicher Version auffällt (ADR-0025, „Bewusst in Kauf genommen“).

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute nennen die Hinweise auf 513 Byte nur die MIT-Lizenz von kanbanE und die Schriften, ohne einen Lizenztext. Kein einziges der 25 NuGet-Pakete im Programm steht darin, und der Browser zeigt die Umlaute kaputt, weil der Zeichensatz fehlt. Wer das Programm weitergibt, kann die Lizenztexte nicht mitgeben, die MIT und Apache-2.0 bei der Weitergabe verlangen. Leitplanke 4 („Lizenzhinweise gehen mit“) ist damit nicht eingelöst. Wird die Datei aus der Programmbeschreibung erzeugt, kann sie nur noch enthalten, was wirklich im Programm steckt. Der Test gegen dasselbe Orakel macht jedes neue NuGet-Paket ohne Hinweis zu einem roten Gate, bevor es auf `main` landet. Der Zeichensatz macht den Text lesbar. Der Verweis auf jeder Seite und die Kopie im Paket bringen ihn zu dem, der das Programm betreibt oder weitergibt, ohne Anmeldung und ohne Start. Der Hebel ist die Programmbeschreibung als einzige Quelle; eine handgeführte Liste wäre mit dem ersten Dependabot-Lauf veraltet.

## Missing-Docs

- Die Abbildung von Lizenzausdrücken auf Standardtexte folgt SPDX; welche Ausdrücke künftig vorkommen, ist nicht belegt. Der Abbruch bei unbekanntem Ausdruck fängt das ab.
- Wie Firefox mit Fenster `text/plain` aus einer `.md`-Adresse anzeigt, ist nicht erprobt (ADR-0025, nur ohne Fenster geprobt).

## Notizen

**Verworfene Alternativen** (Umfang; die technischen Varianten stehen in ADR-0025):
- Verweis und Zeichensatz als eigenes Feature vor der Erzeugung: verworfen. Ohne Erzeugung nennen die Hinweise kein NuGet-Paket, und das Kriterium der Interaction bliebe unerfüllt. Das wäre ein Schnitt nach Schichten.
- Paket als eigene Interaction: verworfen, weil es dieselbe Datei an einem zweiten Fundort ist. Die Bubble B0238 mit `Braucht I0011` reicht (Director, Karte #165).
- Prüfung gegen die `PackageReference`-Zeilen: verworfen. Sie zeigen 9 statt 25 NuGet-Paketen, und das Transitive bliebe ungeprüft (ADR-0025, Entscheidung 4).
- Feste Zahl 25 im Kriterium: verworfen. Dependabot und spätere Karten ändern die Menge; der Test zählt aus dem Orakel.

**Außerhalb dieser Anforderung:** eine gerenderte HTML-Seite der Hinweise, ein Kommandozeilenbefehl `kanbanE lizenzen` im Programm, Prüfung von `lizenzen --pruefen` im Release-Lauf (Vorschlag oben).

**Umfang:** Lizenzhinweise mitliefern (I0165) = 12 Bubbles: 9 Standard (~2h), 3 unklar (2–4h). Rest: 18h klar + 6–12h unklar · Richtwerte (ungemessen).
