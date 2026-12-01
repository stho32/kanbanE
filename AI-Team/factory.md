---
name: factory
projekt: /home/shoff/Projekte/kanbanE
kanband:
  ordner: /home/shoff/Projekte/Kanban-Boards/kanbanE-Kanbanboard
  board: kanbane
chat:
  ordner: ~/Projekte/Kanban-Boards/Fabriken-Chat
  channel: fabriken
betreiber: sh
director: dir
empfaenger: betreiber
anwendung: ke
realist: vorschlagen
last:
  grenze_prozent: 75
transkripte:
  ohne:
angelegt: 2026-11-28
---

# Fabrik — kanbanE

Angelegt über `/factory start` am 2026-11-28, nach dem Vorbild der Fabrik von kanbanD (Betreiber: Spalten und Aufstellung wie kanbanD). Prüfen: `python3 werkzeuge/fabrik.py pruefen <diese Datei>`.

## Auftrag

Aktiviert über `/factory start` aus der Software-Factory (`/home/shoff/Projekte/Software-Factory`). Ein Director, ein Projekt.

### Ziel

kanbanE ist der Nachfolger von kanbanD: dasselbe Kanban für Menschen und Agenten, aber als langlaufende Instanz auf einem Server im LAN, mit einer SQL-Server-Datenbank statt Ordner und Git, mit Benutzern und Rechten je Board und mit einem vollständigen Archiv, aus dem Verlauf und Berichte bis zum Portfolio gerechnet werden (`Anforderungen/R00000-vision.md`).

### Einsatz des realist-consultant

Wie bei kanbanD (Betreiber 2026-11-28), ergänzt `realist: vorschlagen`:

- **Wann**: bei jedem neuen inhaltlichen Auftrag an den `product-owner` (neue Anforderung, Kurskorrektur, neuer Umfang) und als Schleifenbremse.
- **Wer entscheidet**: der `product-owner`, nach der Vision, Protokoll in `AI-Team/po-entscheidungen.md`.
- **Strittig**: Karte „Besprechen: <Frage>“ ins **Backlog**, Optionen beider Seiten mit Empfehlung, zuständig `sh`.

## Umgebung

Wie die Dienste des Projekts starten und geprüft werden. Gilt für den Director und jede Rolle. Die Technik (Solution, Projekte, Test-Framework) legt die erste Karte in „Architektur“ fest; der architekt schreibt danach die genauen Befehle hierher.

- **SDK und Solution** (architekt #1, ADR-0001): .NET 10 (`10.0.100`), Solution `Source/kanbanE.sln`, NUnit 4; `pwsh` ist nicht installiert.
- **Solution-Schnitt nach Hausvorlage** (Betreiber 2026-11-28: Testprojekt „KanbanE.Tests“, „Die Projektnamen englisch bitte“, dann Schnitt nach `~/.claude/app-architectures/dotnet-server-side-blazor/` und `dotnet-cli-tool/`, ohne Blazor): `Source/KanbanE.Web/` (Host: REST-API, Ereignisstrom, eingebettete Oberfläche, `Program.cs`), `Source/KanbanE.BL/` (Logik nach IOSP, geordnet nach fachlichen Topics wie `Instanz/`, `Konfiguration/`, `Migrationen/`, `Datenzugriff/` — keine technischen Ordner `Operations/`, `Integrations/`, `Interfaces/`, `Models/` oben, ADR-0009), `Source/KanbanE.BL.Tests/` (Unit), `Source/KanbanE.BL.IntegrationTests/`, `Source/KanbanE.AcceptanceTests/` (vier Schichten, API- und Browser-Treiber, Leitplanke 10), `Source/KanbanE.Tools/` (Playwright-Installation ohne `pwsh`). Innerhalb von `KanbanE.BL` (und gespiegelt in Web und Tests) nach fachlichen Topics ordnen, nicht nach technischer Schicht (Betreiber: „BL nach Topics und so, nicht nach technischen Kriterien sortieren“; `/architektur`, Prinzip „Fachlich vor technisch“). Ersetzt ADR-0001 im Schnitt. **Umstellung über eine eigene Vorrang-Karte direkt nach #1** (Betreiber: „bau dann früh eine Karte die die Arch umstellt“): #1 baut fertig im alten Schnitt (Host/Kern/Datenzugriff/Einheitstests/…); mit #167 umgestellt (ADR-0009); die Befehle unten gelten mit diesen Namen.
- **Bauen ohne Rückstände**: je Rolle `--artifacts-path <eigenes Build-Ziel aus dem Auftragskopf>` (legt `bin`/`obj` außerhalb des Worktrees ab); NuGet-Cache gemeinsam. Vorher `uptime` ≤ 6,0, immer `nice -n 10`.
- **Gate** (ab #173, ADR-0026; Betreiber 2026-11-30: „Es kann einen vollständigen Testlauf geben, aber das Gate sollte nur max. 30 Minuten laufen. Die Tests dafür sollten klug gewählt werden je nach Änderung.“): 0. Grad `n` einmal festlegen (Tag 3 nach Lastfreigabe, Nacht 2; Tag auf 2 bei Stationärlast > 6,0 oder CPU > 75 %, ADR-0027) und unverändert an alle drei Aufrufe geben (factory-optimizer kanbanE #170). 1. `python3 Werkzeuge/Testauswahl/testauswahl.py waehle --basis <basis> --worker "$n" --ausgabe <ablage>/gate` — Basis auf `main` ist die Marke `refs/gate/gruen` (setzt der Director nach jedem grünen Gate mit `git update-ref refs/gate/gruen HEAD`), im Worktree `$(git merge-base HEAD main)`; Ausgang 0 im Budget, 10 gekappt (zurückgestellte Klassen stehen mit Dauer in `auswahl.md` — melden, nicht still hinnehmen), 11 Muss-Menge allein über 30 min (melden), 2 Fehler. Direkt danach `python3 Werkzeuge/Testauswahl/testauswahl.py pruefen` — Ausgang 1 (z. B. „Testdatei ohne erkannte Testklasse“) stoppt das Gate, bis die Zuordnung stimmt oder die übersehene Klasse ausdrücklich mitläuft (Befund #62/#177). 2. `dotnet build Source/kanbanE.sln --warnaserror --artifacts-path /home/shoff/.cache/software-factory/kanbanE/target-main`. 3. `dotnet test Source/kanbanE.sln --no-build --artifacts-path /home/shoff/.cache/software-factory/kanbanE/target-main --filter "$(cat <ablage>/gate/auswahl.filter)" --logger trx --results-directory <ablage>/gate/trx -- NUnit.NumberOfTestWorkers="$n"` (im Worktree der Collector davor), dazu `python3 -m unittest discover -s Werkzeuge/Testauswahl/tests` und jeder `zusatz`-Befehl aus `auswahl.md` (z. B. `vertrag.sh`, `actionlint`). 4. `python3 Werkzeuge/Testauswahl/testauswahl.py abgleichen --auswahl <ablage>/gate/auswahl.json --trx <ablage>/gate/trx --sekunden <Wanduhr>` — Ausgang 1 (Klasse ohne Ergebnis oder rot) ist rotes Gate; danach `lernen --trx <ablage>/gate/trx --worker "$n"` und Commit von `laufzeiten.json` nur mit dem nächsten Kartencommit, nicht eigens. `--no-build` prüft genau die Artefakte des Warnungsbuilds (factory-optimizer kanbanE #15), `--logger trx` hält die Namen roter Tests fest (Ausgabe nie so filtern, dass sie verloren gehen). Der vollständige Testlauf ohne Filter läuft nur einmal am Ende der Gesamtentwicklung als eigene Karte #174 (Betreiber 2026-11-30: „Der vollständige Testlauf sollte am Ende der Gesamtentwicklung laufen. Also als eigene Aufgabe“); #170 (parallel), #171 (Vorlagen-Datenbank), #172 (Browser-Varianten ausdünnen) verkürzen ihn und die Auswahl.
- **Gate im Worktree**: dieselben Schritte mit dem eigenen Build-Ziel aus dem Auftragskopf statt `target-main` und `--basis $(git merge-base HEAD main)`; ein voller Lauf im Worktree nur auf ausdrückliche Anweisung des Directors.
- **Coverage** (Betreiber 2026-11-28: „Coverage gerne aktivieren“): Suchwerkzeug, keine Schranke im Gate. Ab #173 gilt sie für den eigenen Diff im Gate-Lauf der Auswahl (`--collect:"XPlat Code Coverage"` an den Auswahl-Lauf im Worktree); die Gesamtzahl über alle Ebenen kommt nur aus dem vollständigen Lauf #174. Der entwickler misst die Coverage **im letzten Gate-Lauf** desselben Standes: Schritt 3 des Gates (gefilterter `dotnet test` mit TRX) bekommt `--collect:"XPlat Code Coverage"` angehängt, Filter, TRX-Logger und Ergebnisordner bleiben **(factory-optimizer kanbanE #173)** — kein zweiter voller Lauf nur für die Coverage; das Gate auf `main` läuft ohne `--collect` (factory-optimizer kanbanE #1). Paket `coverlet.collector` in jedem Testprojekt. Er nennt im Bericht die Line Coverage je Testprojekt und über alle Ebenen zusammen, dazu die ungedeckten Stellen des eigenen Diffs mit einem Satz, warum sie offen bleiben. Ziel etwa 90 % über alle Ebenen (Skill `test-pyramide`). Der code-reviewer liest die ungedeckten Pfade des Diffs: ein ungeprüftes Akzeptanzkriterium ist Muss, sonst ist unter 90 % ein Hinweis, kein Muss.
- **Installieren**: `dotnet restore Source/kanbanE.sln`; Browser ohne `pwsh`: `PLAYWRIGHT_BROWSERS_PATH=/home/shoff/.cache/software-factory/kanbanE/pw-browser dotnet run --project Source/KanbanE.Tools -- install chromium`.
- **Datenbank für Tests**: lokale SQL-Server-Instanz, Docker-Container `mssql-lokal` auf `127.0.0.1:14330`; Zugang `sa`, Passwort und Port in `~/.config/mssql-lokal/sa.env` (nie in Repo, Auftrag oder Log schreiben). Jeder Test legt seine eigene Test-Datenbank mit eindeutigem Namen an und löscht sie wieder (Leitplanke 10). Test-Datenbanken, Test-Boards und Wegwerf-Instanzen dürfen jederzeit verworfen, gelöscht und neu gebaut werden — **außer der Demo**: die Datenbank `kanbanE_Demo` und der Ordner `~/Projekte/Demos/kanbanE/` werden von keinem Test, keiner Aufräumroutine und keiner Rolle angefasst; Aufräumen löscht nur Datenbanken mit dem Präfix der Tests, nie `kanbanE_Demo`.
- **Demo-Instanz** (Betreiber 2026-11-28): läuft immer mit, nur der Director pflegt sie (siehe „Github und Demo bei Erledigt“). Datenbank `kanbanE_Demo` auf `mssql-lokal`, Programm unter `~/Projekte/Demos/kanbanE/programm/` (aus `main` veröffentlicht), Ablageordner `~/Projekte/Demos/kanbanE/ablage/`, Log-Ordner `~/Projekte/Demos/kanbanE/log/`, fester Port `46780`, PID in `~/Projekte/Demos/kanbanE/demo.pid`.
- **Dienste starten**: kanbanE als CLI-Programm auf freiem Port mit eigener Test-Datenbank und eigenem Ablageordner (Skill `freier-port`); nie gegen die Board-Instanz. `set -a; . ~/.config/mssql-lokal/sa.env; set +a` und `dotnet run --project Source/KanbanE.Web -- --datenbank "Server=127.0.0.1,${MSSQL_PORT};Database=kanbanE_Test_<guid>;User Id=sa;Password=${MSSQL_SA_PASSWORD};TrustServerCertificate=true" --adresse 127.0.0.1 --port <frei> --ablage <tmp>/ablage --log-ordner <tmp>/log --log-stufe Information` (belegter Port → Exit 4). Ports 46767 (Board) und 46780 (Demo) nie für Tests.
- **Test-Datenbanken**: Präfix `kanbanE_Test_` + GUID, vom Test angelegt und gelöscht; Aufräumen nur mit diesem Präfix.
- **Veröffentlichen (Demo)**: `dotnet publish Source/KanbanE.Web -c Release -o ~/Projekte/Demos/kanbanE/programm` (framework-dependent; selbstständige Programme ab I0011).
- **Health-Check**: `curl -s http://127.0.0.1:<port>/api/instanz` → JSON mit `adresse`, `version`; ab I0003 `curl --cacert <ca.pem> https://…`.
- **Pfade**: Board der Factory `http://127.0.0.1:46767` (kanbanD), Ordner `/home/shoff/Projekte/Kanban-Boards/kanbanE-Kanbanboard`; Vorlage für die Oberfläche `~/Projekte/kanbanD/web/` (nur lesen).

## Rechnerlast

- Höchstens etwa 75 % Systemlast, immer; vor jedem Start einer Rolle, eines Builds oder des Gates prüfen.
- Rollen gleichzeitig: 1 entwickler; daneben 1 Vorlauf-Rolle (architekt oder planer) und die prüfenden Rollen des Betriebs, solange die Lastgrenze hält
- **Tagbetrieb**: zeit: 7–21 Uhr; entwickler: 1; pruefende rollen: bis 3 parallel (Auto-Reviews); job grenze: 2; nice: 10; test worker: 3 (nach Lastfreigabe, sonst 2); lasttests: auf Ansage
- **Nachtbetrieb**: zeit: 21–7 Uhr; entwickler: 1; pruefende rollen: 1; job grenze: 1; nice: 19; test worker: 2; lasttests: nie

| Betrieb | Zeit | Entwickler | prüfende Rollen | Job-Grenze | nice | Test-Worker | Lasttests |
|---|---|---|---|---|---|---|---|
| Tag | 7–21 Uhr | 1 | bis 3 parallel (Auto-Reviews) | 2 | 10 | 3 (nach Lastfreigabe, sonst 2) | auf Ansage |
| Nacht | 21–7 Uhr | 1 | 1 | 1 | 19 | 2 | nie |

Rechner: 8 Kerne, 31 GB; der SQL-Server-Container ist auf 2 CPUs und 3 GB begrenzt.

## Wissen

### Lastprofil

Leitplanke 12 der Vision: 20 Menschen und bis zu 30 Agenten, Spitze rund 50 Anfragen/s; Messbestand 1000 Boards, 100 000 Aufgaben, Abschlussspalte mit 10 000 Karten; Board unter 1 s bedienbar, API p95 unter 300 ms, Live unter 1 s, Board-Berichte unter 3 s, Portfolio mit 100 Boards unter 5 s; grobe Schranken, keine engen Margen.

### Logging

Leitplanke 11 der Vision: Konsole und JSON-Zeilen im Log-Ordner aus der Konfiguration (nicht im Ablageordner), Rotation täglich und ab 50 MB, 30 Tage; Standardstufe Information; nie Passwörter, API-Keys, Inhalte von Aufgaben und Anhängen.

### Baureihenfolge

Gerüst zuerst (WBS, Notizen): I0001 Gerüst → I0003 HTTPS mit eigener Zertifizierungsstelle → I0012 Superadmin-Passwort → I0014 Anmelden → I0049 Board anlegen → I0050 Board ansehen → I0094 Aufgabe anlegen → I0062 Karte bewegen. Freigegeben wird durch einen Zug nach „Architektur“.

### Schlank arbeiten (Betreiber 2026-11-15)

Übernommen aus kanbanD (Betreiber 2026-11-28). Diese Regeln **gehen den älteren Abschnitten vor**, wo sie ihnen widersprechen (Sparbetrieb, Befunde aus Reviews und Tests, Ablauf).

**Vorrang vor allem Folgenden — Zügig bauen (Betreiber 2026-11-15, abends):** „Ich möchte, dass die Architektur-Karten zügig implementiert werden. Bitte nur die kritischsten Muss Befunde (Sicherheit / Nutzer bedroht) gelten lassen. Alles andere ist nicht notwendig.“
- **Muss ist nur noch**, was die Sicherheit verletzt (Zugriffsgrenze umgangen, Eingabe von außen richtet Schaden an, Geheimnis offen) oder den Nutzer schädigt (Datenverlust oder falscher Stand in der Datenbank, Programm nicht mehr bedienbar, Absturz). Nur das löst eine Nacharbeit aus.
- **Alles andere** — verletzter Wortlaut eines Kriteriums ohne Schaden, fehlende Probe, Barrierefreiheit ohne Sperre, Texte, Stil, Architektur-Drift, Wackler — steht als eine Zeile im Kartenkommentar und hält nichts auf. Keine Rückfrage dazu an den product-owner.
- **Karten aus „Architektur“ gehen auf dem kürzesten Weg in den Bau**: Architektur und Detailplanung in je einem kurzen Lauf, die Anforderung mit wenigen beobachtbaren Kriterien; kein Lauf des realist-consultant und keine Angriffsmatrix vor dem Bau, außer die Karte öffnet eine Zugriffsgrenze.
- **Reviews**: `code-reviewer` immer, `security-reviewer` nur bei Zugriffsgrenze oder Eingabe von außen, `ux-reviewer` nur bei neuer sichtbarer Bedienung. Entwicklertest nur, wenn die Karte Verhalten für den Nutzer ändert. Die prüfenden Rollen bekommen diese Muss-Schwelle wörtlich in den Auftrag.

**A. Schlank planen**
- **Höchstens etwa zehn Akzeptanzkriterien je Anforderung**, alle für Mensch oder Agent beobachtbar (was er sieht, was in der Datenbank steht, was die API antwortet). Braucht eine Karte mehr, ist sie zu groß und wird geschnitten. Grenzfälle, Mutanten, Reihenfolgen im Code und Testmittel gehören dem entwickler, nicht in die Anforderung; die Anforderung nennt keine Mutantenliste.
- **Probe vor dem Kriterium**: Ist eine Technik entschieden, aber nicht am laufenden Programm ausprobiert, fährt der entwickler zuerst eine Probe von höchstens einer halben Stunde am Programm und berichtet, bevor der planer Kriterien schreibt. Aussagen „am Code gelesen, nicht gefahren“ sind kein tragfähiger Grund für ein Kriterium.
- **Wer entscheidet, schreibt auf**: Der product-owner arbeitet seine Entscheidung selbst in Anforderung und User Story ein (`/anforderung abschliessen`, im Worktree der Karte; `beginne` dann ohne `--ohne-worktree`) und protokolliert sie in `po-entscheidungen.md`. Ein eigener Lauf des planers nur dafür entfällt; der planer kommt nur, wenn sich WBS-Knoten oder der Zuschnitt ändern.
- **Fragen sammeln**: Der Director bündelt die Fragen einer Karte zu einem Lauf des product-owner je Station, statt je Frage einen Lauf zu starten; Bestätigungsfragen mit Empfehlung, die nichts aufhalten, entscheidet der Director nach der Empfehlung und nennt sie im Kartenkommentar.

**B. Prüfen nach Risiko**
- **Auswahl nach dem Diff**: In den Auto-Reviews läuft der `code-reviewer` immer. Jede weitere prüfende Rolle wählt der Director nach dem, was der Diff tatsächlich ändert — neue oder geänderte sichtbare Bedienung (Bedienelement, Zustand, Layout, Stil) → `ux-reviewer` — korrigiert der Diff nur das Verhalten bestehender Bedienung, tragen die Vorprüfung der Detailplanung und der Entwicklertest den Oberflächenblick; Zugriffsgrenze, Eingabe von außen oder Abhängigkeit → `security-reviewer`; mehr als eine Handvoll neuer sichtbarer Texte → `rechtschreib-reviewer`; Server schreibt neue Fehlerpfade oder Protokollzeilen → `observability-reviewer`; neuer Schnitt, neue Abhängigkeitsrichtung oder ADR-Verstoß möglich → `architektur-reviewer`. Die Labels aus der Planung sind Hinweis, nicht Auslöser. Die Auswahl mit Grund steht im Zugkommentar.
- **Wiederholung nach einer Nacharbeit prüft genau zwei Dinge**: Ist der eigene Befund geschlossen (Abnahme-Probe wörtlich erfüllt), und hat die Nacharbeit etwas kaputt gemacht, das der Nutzer bemerkt? Keine neue Durchsicht des ganzen Pakets, keine neuen Sollte.
- **Ein Kriterium aus der Nacharbeit löst kein neues Muss aus**: Weicht das Programm vom Wortlaut eines Kriteriums ab, das erst während der Nacharbeit dieser Karte geschrieben wurde, ist das nur dann ein Muss, wenn dem Nutzer daraus ein Schaden entsteht (Datenverlust in der Datenbank, falscher angezeigter Stand, Sperre, Sicherheitslücke). Sonst berichtigt der product-owner den Satz, und die Karte läuft weiter.
- **Muss bleibt Muss**: Was über Oberfläche oder API im normalen Betrieb einen Fehler zeigt oder ein Kriterium der ursprünglichen Anforderung verletzt, geht wie bisher in die Nacharbeit.

**C. Kleiner schneiden, früher fragen**
- **Pakete höchstens drei Karten**, und nur, wenn sie dieselbe Stelle im Code ändern. Ein fertiges, für sich prüfbares Mitglied wird einzeln zusammengeführt und ausgeliefert, sobald es die Reviews bestanden hat; es wartet nicht auf die übrigen.
- **Zum Betreiber, bevor geplant wird**: jede Karte mit „Besprechen:“ im Titel; jede Auslegung einer Entscheidung des Betreibers (insbesondere, wenn seine Begründung allgemeiner ist als seine Anweisung); jeder Widerspruch zwischen einer Betreiber-Entscheidung und der Vision; jede Lesart, bei der dem Nutzer etwas still verloren geht. Der product-owner darf eine Empfehlung dazuschreiben, aber nicht abschließen. Eine Frage je Runde, mit einem Beispiel in Alltagssprache.
- **Erst zeichnen, dann direkt bauen** (Betreiber 2026-11-16, wörtlich: „Erst zeichnen, aber dann direkt fortfahren. Bitte als generelle Richtlinie merken.“): Bekommt eine Karte neue sichtbare Bedienung, zeichnet der `gestalter` den Zustand zuerst am Artboard des Dialogs (`Dokumentation/Wireframes/D….dc.html`, in einem kurzen Lauf). Danach geht die Karte ohne Vorlage beim Betreiber, ohne Freigabe-Halt durch den product-owner und ohne Signal `frage` direkt in den Bau; die Zeichnung ist Vorgabe für den entwickler. Der Director nennt Datei und Anker im Bericht.
- **Kostengrenze je Karte: 75 $** (Betreiber 2026-11-29: „Wir können die Geldgrenze pro Aufgabe auf 75$ setzen“; vorher 50 $, „50-Dollar-Regel“ vom 2026-11-15, abends; ersetzt die Kostenbremse des Directors; das Zitat nennt den damaligen Betrag, es gilt 75 $): „Alle Aufgaben, die mehr als 50 $ gekostet haben, werden zielstrebig gegated und abgeschlossen, es werden keine weiteren Befunde aufgenommen. Sollte das Gate nicht klappen und fehlschlagen, werden diese Aufgaben nach ‚Mensch benötigt‘ verschoben, der Worktree wird bestehen gelassen, es wird mit anderen Aufgaben fortgefahren. Anscheinend liegt bei diesen Aufgaben ein schwereres Problem vor und ein Mensch sollte gucken.“ So wird sie angewandt:
  - **Maß** ist die Summe auf dem Preisetikett der Karte (`board.py karte <nr>`, „Kosten“); der Director prüft sie nach jedem `beende`. Bei einem Paket zählt die führende Karte.
  - **Über 75 $**: Der laufende Rollenlauf arbeitet bis zu einem sauberen, committeten Stand zu Ende; danach startet keine weitere prüfende, planende oder beratende Rolle mehr an der Karte. Offene und neue Befunde werden nicht mehr aufgenommen — auch kein Muss; sie stehen als eine Zeile im Kartenkommentar. Der Director geht direkt in die Merge-Wache (vorbereiten, Diff auf Fremdes und Secrets, zusammenführen) und fährt das volle Gate auf `main`.
  - **Gate grün** → Auslieferung und „Erledigt“ wie sonst.
  - **Gate rot** (auch nach einem zweiten vollen Lauf bei ruhiger Last, um einen Wackler auszuschließen) → `wache <nr> zurueck`, `main` steht wieder auf dem Stand davor; die Karte geht nach **„Ohne Mensch nicht lösbar“** mit Signal `frage` und einem Kommentar: Kosten, was gebaut ist, was am Gate rot war, wo der Worktree liegt. Der Worktree und der Zweig bleiben stehen. Keine Nacharbeit, kein weiterer Versuch. Der Director fährt mit der nächsten Karte fort.
  - **Ist der Bau über 75 $ noch nicht fertig** (Bubbles offen) und ein grünes Gate im Worktree nicht mit dem laufenden Lauf zu erreichen, gilt das wie ein rotes Gate: nach „Ohne Mensch nicht lösbar“, Worktree bleibt.

### Github und Demo bei Erledigt (Betreiber 2026-11-28)

Wörtlich: „Bei jeder abgeschlossenen Aufgabe pusht du nach github (dort wie kanbanD ein öffentliches projekt führen). Das Projekt soll wieder ein gitNas-Repo haben und eine github freigabe. aber gitnas wird nur manuell gepusht. […] Die Demo ist nur dazu da, damit ich parallel die Ergebnisse beim Eintreffen sehen kann.“ Der Director fährt in der Spalte „Github + Demo aktualisieren“ nacheinander:

1. **Push nach GitHub**: nach grünem Gate auf `main` `git push github main` (öffentlich, `https://github.com/stho32/kanbanE`). Kein Force-Push, keine `karte/*`-Zweige. Vorher Diff seit dem letzten Push auf Geheimnisse prüfen (SA-Passwort, Keys). Läuft ein Workflow unter `.github/workflows/`, seinen Lauf abwarten (`gh run list -R stho32/kanbanE`); schlägt er fehl: Vorrang-Karte, kein weiterer Push.
2. **GitNAS nur von Hand**: `origin` (`/home/shoff/GitNAS/Kanban-Boards/kanbanE`) wird nur auf ausdrückliche Ansage des Betreibers gepusht, nie automatisch.
3. **Demo aktualisieren** (ab I0001 Gerüst, sobald es ein startbares Programm gibt): alte Demo-PID beenden, `main` nach `~/Projekte/Demos/kanbanE/programm/` veröffentlichen (`dotnet publish`, genauer Befehl vom architekt unter „Umgebung“), losgelöst auf Port `46780` mit Datenbank `kanbanE_Demo`, Ablage- und Log-Ordner der Demo starten (Migrationen spielt das Programm beim Start ein, der Bestand bleibt erhalten), Health-Check `GET /api/instanz` muss antworten, dann die Anmeldeseite im Browser öffnen (`xdg-open`). Die Demo wird nie gelöscht oder neu aufgesetzt; braucht ein Schemaschritt das doch, fragt der Director vorher den Betreiber.
4. **Testaufgabe im Board „Zum Test“** (sobald Board anlegen und Aufgabe anlegen über die API gehen, also ab I0049 und I0094): in der Demo gibt es ein Board „Zum Test“ mit der Spalte „Backlog“; der Director legt es einmal über die API an. Für jede erfolgreich abgeschlossene Karte **mit sichtbarer Änderung in der Oberfläche** legt er dort eine Aufgabe an (Betreiber 2026-11-29: „Test-Aufforderungen für API commands kannst du glaube ich einsparen. Die teste ich nicht manuell, da bist du besser“ — Karten, die nur API, Protokoll, Start oder Architektur ändern, bekommen keine Testaufgabe; den Bedienweg vorher in `wwwroot/` bzw. der Anforderung nachsehen, nie raten): Titel „Testen: <Karte> — <Interaction>“, Text mit was neu ist, wo es zu finden ist (Seite, Menü, Taste oder API-Route), Schritte zum Ausprobieren in Alltagssprache, was zu sehen sein soll, Kartennummer und Commit. Karten, die vorher fertig werden, sammelt er bis dahin im Logbuch und trägt sie beim ersten möglichen Mal nach. **Stand 2026-11-29:** Board „Zum Test“ (`zum-test`) angelegt, #1 bis #94 nachgetragen (zum-test#1–#12). Bis Spalten und Aufgabentext über die API gehen: Spalte „Zu erledigen“ statt „Backlog“, alles Nötige im Titel (≤ 200 Zeichen). Zugang: `~/.config/kanbanE-demo/director.env` (Superadmin, Betreiber 2026-11-29; nur dort lesen, nie ausgeben oder kopieren), Anmeldung `POST /api/sitzung` mit `Origin: https://127.0.0.1:46780`, Aufgabe `POST /api/aufgaben` mit `board`, `titel`, `spalte` (ID), `zustaendige`.
5. **Logbuchzeile** mit Commit, Push und Demo-Stand. Fehlschlag von Demo oder Testaufgabe blockiert „Erledigt“ nicht, wird gemeldet und als Kommentar vermerkt; ein fehlgeschlagener Push hält die Karte in der Spalte.

### Modellverteilung (Betreiber 2026-11-28)

- **(beendet 2026-11-29 16:00)** **Modellvergleich DeepSeek gegen GPT-6.2 Sol** (Betreiber 2026-11-28, wörtlich: „Hätte gerne, dass wir statt deepseek mal GPT-6.2 Sol ausprobieren. Löse damit 10 Aufgaben und gib mir dann eine HTML Übersicht wie du die Leistungsqualität von Deepseek und Sol gegenüberstellst.“): alle Rollen, die bisher auf `openrouter/deepseek/deepseek-v4.1-flash-1017` liefen, laufen ab jetzt über opencode mit `openrouter/openai/gpt-6.2-sol` (der direkte OpenAI-Key hat keinen Zugriff, OpenRouter schon; Probe 2026-11-28). Gilt für die nächsten 10 Karten, die mit Sol-Läufen Erledigt erreichen; danach Bericht (Lauftabelle und HTML) unter `~/Projekte/Factory-Optimierungen/modellvergleich-kanbane/` (Betreiber: „Als Arbeitsverzeichnis kannst du /home/shoff/Projekte/Factory-Optimierungen nehmen für diese Subaufgabe“) und Entscheidung des Betreibers. Bis dahin gilt die Zeile unten mit Sol statt DeepSeek. Läufe, die vor der Umstellung auf DeepSeek begonnen wurden, laufen zu Ende und zählen für DeepSeek.
- **(beendet 2026-11-29 16:00)** **Versuchsplan für den Vergleich** (Betreiber 2026-11-28: „Teste genauso wie du Sol testest gerne auch die anderen Modelle, je nach dem wie viele Daten du für eine Beurteilung brauchst.“): Für die Dauer des Vergleichs gilt (1) **Paarlauf** — der `code-reviewer` jeder Karte läuft zweimal am selben Stand mit demselben Auftrag: einmal Sol, einmal reihum DeepSeek → Sonnet → Opus; beide Berichte gehen in den Phasenkommentar, ein Muss aus einem der beiden zählt; so entstehen direkt vergleichbare Paare (gleiche Eingabe, gleiche Aufgabe). (2) **Rotation** — die übrigen prüfenden und zeichnenden Rollen (ux-, observability-, rechtschreib-, architektur-reviewer, entwicklertester, gestalter, fachspezialist, factory-optimizer) laufen reihum Sol, Sol, DeepSeek, Sonnet, Opus (Sol doppelt, weil es das Prüfmodell ist); Sonnet und Opus über Treiber `claude`. (3) Ziel je Modell mindestens 6 Paarläufe und je Rolle mindestens 2 Läufe; reicht das nach 10 Karten nicht, laufen weitere Karten mit, bis es reicht. Bau, Planung, Nacharbeit, product-owner und security-reviewer bleiben bei ihren festen Modellen (ihre Läufe gehen trotzdem in den Vergleich). Die Rotation steht im Zugkommentar. **Zweites Paar** (Betreiber 2026-11-28 abends: „1“ auf die Frage nach dem Abschluss): ab #19 läuft je Karte zusätzlich ein zweiter Paarlauf — der `security-reviewer` (Label `sicherheit`, feste Seite Sonnet) bzw. ohne Label der `ux-reviewer` — gegen das Modell mit den wenigsten Paarläufen (heute Opus, dann Sonnet/DeepSeek), damit die Mindestmenge von 6 Paarläufen je Modell mit den 10 Karten erreicht wird.
- **Ende des Modellvergleichs** (Betreiber 2026-11-29: „ich möchte gerne, dass der Modelltest zu heute 16 Uhr abgeschlossen wird, egal wie viele Karten noch übrig sind. Danach aktualisiere den Bericht und dann übernimm die Empfehlungen in die echten Rollen in der Fabrik.“): 29.11. 16:00 endgültiger Bericht, danach die Empfehlung je Rolle als Modellwahl in die Rollentabelle; bis dahin weiter Rotation und Paare. **Erledigt 29.11. 16:00:** Bericht `~/Projekte/Factory-Optimierungen/modellvergleich-kanbane/modellvergleich-kanbane.html` (Abschluss, 210 Läufe, 5 Duelle), Empfehlung als „Modellwahl nach dem Vergleich“ unten und in der Rollentabelle; kein Label `modelltest` mehr für neue Läufe, keine Paarläufe, keine Rotation. Läufe, die vor 16:00 begannen, zählen noch mit.
- **User Stories in der Anforderung** (Betreiber 2026-11-29: „Sie … sollen direkt in den Anforderungsdateien vermerkt werden statt separat. Statt ‚Geschäftlicher Nutzen‘ …“; „Bitte korrigiere alle bereits im kanbanE-Repo enthaltenen Anforderungen auf das neue Format“): Anforderungen auf main sind umgestellt (Abschnitt `## User Stories`, kein `user-stories/`). Anforderungen auf Kartenzweigen (R00007, R00008, R00009, R00011, R00013) faltet der Director nach dem Merge der Karte auf main mit demselben Skript ein, damit kein Zweig in Konflikt gerät.
- **(beendet 2026-11-29 16:00)** **Kennzeichnung** (Betreiber 2026-11-28: „Kannst du alle Karten markieren, die am Modell-Test beteiligt sind und bescheid geben, wenn der Test durch ist?“): jede Karte, an der ein Lauf nach dem Versuchsplan oder ein Duell läuft, trägt das Label `modelltest`, ab dem ersten solchen Lauf. Der Test ist durch, wenn 10 Karten mit Sol-Läufen Erledigt sind, die 5 Duelle entschieden sind und die Mindestzahlen (je Modell 6 Paarläufe, je Rolle 2 Läufe) erreicht sind; dann meldet der Director dem Betreiber das Ende mit dem HTML-Bericht und öffnet ihn direkt im Browser (`xdg-open`, Betreiber: „öffne den Bericht dann direkt im Browser“).
- **(beendet 2026-11-29 16:00)** **Entwickler-Duell** (Betreiber 2026-11-28: „Vielleicht kann man die unterschiedlichen Modelle auch mal beim Entwickler gegeneinander antreten lassen bei jeweils 5 Aufgaben, also 2 git worktrees, parallele Entwickler in unterschiedlicher Modellauswahl, danach beurteilung über einen eigenen Vergleichs-Review (Opus 5.5)“): die nächsten 5 Baukarten baut je ein Paar zweier Modelle parallel am selben Auftrag — Duell 1 Opus gegen Sol, 2 Sonnet gegen Sol, 3 Opus gegen Sonnet, 4 Sol gegen DeepSeek, 5 Sonnet gegen DeepSeek (jedes Modell mindestens zweimal, jedes Paar mit Sol oder einem Claude-Modell). Seite A baut im Worktree der Karte (`board.py beginne`, Zweig `karte/<nr>`), Seite B im zweiten Worktree `<elternordner>/.worktrees/kanbanE/karte-<nr>-b` (Zweig `karte/<nr>-b` ab demselben Stand, vom Director angelegt; Lauf ohne Board-Journal, Kosten aus dem Protokoll mit `werkzeuge/token_kosten.py`, als Kommentar und im Modellvergleich). Danach beurteilt ein **Vergleichs-Review** mit Claude Opus 5.5 (Rolle `code-reviewer` als Subagent, Auftrag „Vergleich“) beide Stände blind (A/B ohne Modellnamen): Kriterien der Anforderung erfüllt, Gate und Tests, Testehrlichkeit, Stil und Schnitt nach ADR, Risiken; er wählt den besseren Stand mit Begründung. Nur der gewählte Stand läuft durch Auto-Reviews und Merge-Wache; der Verlierer wird verworfen (Betreiber: „Der Gewinner wird dann weiterverfolgt in der Fabrik und der verlierer verworfen.“) — vorher sichert der Director seinen Diff als Beleg für den Vergleich (`git diff main...<zweig> > ~/Projekte/Factory-Optimierungen/modellvergleich-kanbane/duell-<n>-verlierer.patch`), dann werden sein Zweig und sein Worktree gelöscht. Die Opus-33-%-Regel ist während der Duelle ausgesetzt. Während eines Duells laufen zwei entwickler gleichzeitig; die Lastgrenze bleibt Schutz (über der Grenze startet die zweite Seite erst, wenn Last frei ist).

- **Modellwahl nach dem Vergleich** (ab 2026-11-29 16:00; Betreiber 2026-11-29: „übernimm die Empfehlungen in die echten Rollen in der Fabrik“; Grundlage: Abschnitt „Empfehlung je Rolle“ im Abschlussbericht): Sol = `opencode` mit `openai/gpt-6.2-sol` über das ChatGPT-Pro-Abo (ab 2026-11-30; Ersatz bei erschöpftem Wochenkontingent `openrouter/openai/gpt-6.2-sol`, gebucht wird der Listenpreis), DeepSeek = `opencode` mit `openrouter/deepseek/deepseek-v4.1-flash-1017`, Sonnet/Opus = Treiber `claude` mit `sonnet`/`opus` — **nie mehr über `opencode` mit `anthropic/…`** (Betreiber 2026-12-01: „Nutze nicht mehr die Claude Platform (API Key über opencode) für Claude Modelle da haben wir kein Budget mehr“) — Sonnet/Opus nur über Treiber `claude` (Abo).
  - **entwickler Bau** (Spalte Entwicklung): Sol (gewann alle drei Duelle) — ersetzt die 33-%-Regel Opus/Sonnet; Ersatz Sonnet.
  - **entwickler Nacharbeit und Rebase**: Sonnet; Ersatz Sol.
  - **planer** (Detailplanung): Opus; Ersatz Sonnet.
  - **architekt**, **product-owner**: Sonnet; Ersatz DeepSeek bzw. Opus.
  - **code-reviewer**: Sol; Ersatz Sonnet; DeepSeek nie als alleiniger Code-Reviewer. Weil Sol auch baut, gilt „anderes Modell als der Erbauer“: baut Sol, prüft Sonnet den Code.
  - **security-reviewer**: Sonnet; Opus bei Zugriffsgrenze oder Geheimnis (Label `sicherheit` mit neuer Grenze).
  - **ux-reviewer**, **observability-reviewer**, **entwicklertester**, **factory-optimizer**, **realist-consultant**: Sol.
  - **architektur-reviewer**, **rechtschreib-reviewer**, **gestalter**, **fachspezialist**: DeepSeek; Ersatz Sol.
  - Fällt ein Modell aus (Route, Zeitgrenze ohne Ergebnis), läuft derselbe Auftrag einmal mit dem Ersatz; Grund im Zugkommentar.
- **(ersetzt 2026-11-29 16:00 durch „Modellwahl nach dem Vergleich“)** **Wie kanbanD und gitreviewA**, Fassung 1017: alle Rollen außer dem Director über Treiber `opencode` mit `openrouter/openai/gpt-6.2-sol` (bis 2026-11-28 mittags `openrouter/deepseek/deepseek-v4.1-flash-1017`, siehe Modellvergleich); Ausnahmen über Treiber `claude`: `product-owner` immer mit Sonnet; `architekt` immer mit Sonnet (Betreiber 2026-11-28: „architekt gerne auch sonnet“); `security-reviewer` bei Label `sicherheit` mit Sonnet; `planer` in der Detailplanung immer mit Opus (Betreiber 2026-11-28: „detail planer gerne opus“); `entwickler` beim Bau (Spalte Entwicklung) in den **ersten 33 % des Projekts mit Opus, danach mit Sonnet** (Betreiber 2026-11-28: „Fahre bitte die ersten 33% des Projektes auf Opus, dann auf Sonnet“; Maß: erledigte Karten mit WBS-Herkunft ≥ ein Drittel der Interactions der WBS, heute 166 → ab der 56. erledigten Interaction Sonnet; `beginne <nr> --rolle entwickler --treiber claude --modell opus|sonnet`, Stand im Zugkommentar); `entwickler` in der Spalte Nacharbeit immer mit Sonnet (Betreiber 2026-11-28: „Nacharbeit auch sonnet“; `beginne <nr> --rolle entwickler --treiber claude --modell sonnet`). Ein einzelner Lauf kann mit `beginne --treiber claude` abweichen, Grund im Zugkommentar.
- **(beendet nach fünf Karten #3, #12, #2, #14, #14-Bau — 2026-11-28)** **Vorübergehend Opus und Sonnet über opencode** (Betreiber 2026-11-28: „Du kannst bitte Opus und Sonnet vorübergehend auch über opencode ausführen (zum Teil), dass liegt daran, dass ich da noch kostenloses guthaben herumliegen habe … nach 4-5 Aufgaben“; Anbieter: Anthropic in opencode): Läufe, die auf Opus oder Sonnet stehen (entwickler Bau und Nacharbeit, planer, architekt), laufen für die nächsten etwa 4–5 Karten über `beginne … --treiber opencode --modell anthropic/claude-opus-5-5` bzw. `anthropic/claude-sonnet-5-5`; product-owner und security-reviewer bleiben auf Claude Code. Meldet opencode, dass das Guthaben verbraucht ist (Störung des Treibers), wechselt der Director ohne Rückfrage zurück auf Treiber `claude` und setzt den Lauf dort fort; danach entfällt diese Ausnahme.
- **(beendet 2026-12-01 00:19: Guthaben verbraucht — „Your credit balance is too low“; seitdem Treiber `claude` über das Abo für Sonnet/Opus)** **Claude-Modelle über opencode bis das Guthaben verbraucht ist** (Betreiber 2026-11-29: „Bitte beachte, dass wir noch >180$ in opencode-claude-modell herumliegen haben, die wir verwenden sollten bevor wir bei den Modellen wieder auf das Abo … zurückwechseln.“): Ab sofort läuft jeder Lauf, der auf Opus oder Sonnet steht (alle Rollen, auch product-owner und security-reviewer), über `beginne … --treiber opencode --modell anthropic/claude-opus-5-5` bzw. `anthropic/claude-sonnet-5-5`. Der Director summiert die Kosten dieser Läufe aus `beende` (Start 2026-11-29 06:30, Budget 180 $). Meldet opencode, dass das Guthaben verbraucht ist, oder ist das Budget erreicht, wechselt der Director ohne Rückfrage auf Treiber `claude` (Abo) zurück und setzt den Lauf dort fort; danach entfällt diese Ausnahme. Ergänzung (Betreiber 2026-11-29 nachmittags: „Wenn die Modell-Tests durch sind können wir die Rollen-Aufrufe von claude erstmal auf claude platform / opencode über API Key umleiten, damit dieses Guthaben verbraucht wird, weil es eh am 6.12. verfällt ansonsten. Das wird nicht weiter aufgeladen dann. Und danach machen wir über das Abo mit Claude Modellen weiter, Open Router bleibt für die nicht-Claude Modelle dann“): Das Guthaben verfällt am **2026-12-06** und wird nicht aufgeladen; die Regel gilt auch nach dem Ende des Modellvergleichs für jede Rolle, die laut Rollentabelle auf Opus oder Sonnet steht, bis das Guthaben aufgebraucht oder verfallen ist — danach Treiber `claude` (Abo). Rollen auf Sol oder DeepSeek bleiben auf OpenRouter (lädt sich unter 5 $ selbst auf). Stand prüfen: `python3 ~/Projekte/KiFuelDash/kifueldash.py --einmal` (Claude API braucht `ANTHROPIC_ADMIN_KEY` in der Umgebung des Betreibers; sonst Summe aus `beende`).

### Befunde aus Reviews und Tests (Betreiber 2026-11-12)

Übernommen aus kanbanD (Betreiber 2026-11-28): Die Regeln verhindern, dass Befunde ohne Nutzerwirkung geparkt werden.

- **Muss** geht wie bisher in die Nacharbeit derselben Karte.
- **Sollte und Optional** entscheidet die Nacharbeit derselben Karte: beheben oder verwerfen, mit einem Satz Grund im Kartenkommentar. Es gibt keine Härtungskarten mehr.
- **Akzeptanzkriterium ohne Probe** (gilt für Kriterien der ursprünglichen Anforderung; für Kriterien aus der Nacharbeit siehe „Schlank arbeiten“, Abschnitt B): Meldet eine Rolle, dass ein Akzeptanzkriterium der Karte keine Probe hat, ist das ein Muss derselben Karte, kein Sollte.
- **Neue Karte nur mit Nutzerwirkung**: Ein Befund außerhalb des Pakets (Vorbestand) wird nur dann Karte, wenn er für Mensch oder Agent beobachtbar ist — sichtbarer Fehler, Datenverlust, Bruch des API-Kontrakts, Sicherheit. Vorher gleicht der Director mit dem Backlog ab: Passt der Befund zu einer offenen Karte, wird er dort ein Kommentar.
- **Nie eine Karte** (verwerfen, im Bericht genügt eine Zeile): überlebende Mutanten und Lücken in Wächtern ohne beobachtbaren Fehler, Stil und Benennung, Zeilen- und SHA-Verweise in Doku, Rechtschreibung in Anforderungen, WBS und `Gelerntes.md`, Drift in Architektur-Modell und ADRs (die nimmt `/architektur pruefen` mit).
- **Keine Härtung der Härtung**: Reviews einer Karte, die selbst aus Befunden entstanden ist, melden nur Muss.
- **Wackler**: ein neuer Wackler wird Kommentar an einer Sammelkarte „Wackler“, keine eigene Karte. Ein Test, der unter einer benennbaren Bedingung immer scheitert (Wochentag, Uhrzeit), ist kein Wackler, sondern ein Bug. Bei Browser-Rot an einem asynchronen Schreibweg nennt der Sammelkommentar den Messpunkt (Anfrage, Antwort oder gespeicherter Zustand); ohne Ursachenbeleg bleibt die Ursache offen — ein grüner Nachlauf bei ruhiger Last beweist keine Lastursache (factory-optimizer kanbanE #185).
- **Prüfende Rollen** bekommen im Auftrag die Liste oben mit. Was dort schon steht oder hier verworfen ist, melden sie nicht erneut.

### Signal „Ich habe Fragen“ (Betreiber 2026-10-31)

Hat der Director eine Frage, die der Betreiber entscheiden muss (richtungsweisend laut product-owner, Konflikt mit der Vision), setzt er auf der betroffenen Karte das Signal `frage` („Ich habe Fragen“, orange; steht in der Reihenfolge der Signale vorn, die Karte trägt also seine Farbe) und schreibt die Frage als Kartenkommentar: ein Satz Kontext, nummerierte Optionen, Empfehlung zuerst. Dieselbe Frage stellt er auch in der Session. Ist sie beantwortet, nimmt er das Signal zurück und vermerkt die Antwort als Kommentar. Fragen ohne Karte bekommen eine Karte „Frage: …“ oben im Backlog.

### Kosten messen: Einzel- und Gemeinkosten (Betreiber 2026-10-31)

- **Einzelkosten** einer Karte werden gemessen, nicht geschätzt: `python3 werkzeuge/token_kosten.py <Protokolle der Subagents dieser Karte>` (Factory); die Protokolle liegen unter `<scratchpad-elternordner>/tasks/<agent-id>.output`, die Agent-ID steht in der Logbuchzeile. Ergebnis ist eine Spanne (Cache-Schreiben 5 oder 8 $ je Mio.). Ein fortgesetzter Subagent, der mehrere Karten bedient, wird nach seinen Läufen geteilt, sonst als „einschließlich …“ genannt.
- **Gemeinkosten** (Director-Session, einmalige Aufträge für das ganze Board) stehen auf der Sammelkarte „Gemeinkosten: Director und Einmaliges“, je Tag fortgeschrieben; die Director-Session wird über ihr Protokoll `~/.claude/projects/-home-shoff-Projekte-Software-Factory/<session>.jsonl` gemessen.
- **Preis-Kommentar** beim Zug nach „Erledigt“: „Preis: <von>–<bis> USD · Basis: …“ mit den Einzelkosten je Rolle, dazu getrennt „Gemeinkostenanteil: … USD (Zuschlag … % nach Einzelkosten)“.
- Die Abschlussmeldungen der Subagents (Token-Summe) zählen das Cache-Lesen nicht und unterschätzen stark; sie werden nicht mehr für Preise benutzt.

### Freigabe von Artboards (Betreiber 2026-11-07)

Artboards und Skizzen gibt der product-owner frei, bevor gebaut wird (Vision R00000, Leitplanke „Jede Gestaltung wird freigegeben“). Der Director legt sie ihm vor, nicht dem Betreiber; der PO protokolliert die Freigabe in `po-entscheidungen.md`. Der Betreiber darf weiterhin selbst freigeben, muss es aber nicht.

## Rollen

| Rolle | Kürzel | Treiber | Modell | Einsatz |
|---|---|---|---|---|
| product-owner | po | claude | sonnet | Rückfragen der Rollen im Sinne der Vision entscheiden, Protokoll `AI-Team/po-entscheidungen.md`; vertritt den Betreiber auch gegenüber dem realist-consultant (`auftrag.md`, „Einsatz des realist-consultant“) (Claude Sonnet wie gitreviewA: mit Flash bestätigte der PO dort jede Empfehlung ungeprüft) |
| realist-consultant | real | opencode | openai/gpt-6.2-sol | berät den PO bei jedem neuen inhaltlichen Auftrag; Schleifenbremse |
| factory-optimizer | fopt | opencode | openai/gpt-6.2-sol | Spalte „Factory-Optimizer“: je ausgelieferter Karte ein Optimierungsschritt der Factory nach ausgeloster Eigenschaft (Cheaper, Safer, Faster), höchstens 30 Minuten, ohne Verschlechterung der anderen (Betreiber 2026-11-26) |
| planer | plan | claude | opus | Detailplanung: Interaction bis Bubble verfeinern, Anforderung schreiben; Befunde einplanen **Detailplanung: immer Treiber `claude`, Modell `opus`** (Betreiber 2026-11-28: „detail planer gerne opus“); Folgearbeit außerhalb der Detailplanung bleibt bei Flash |
| architekt | arch | claude | sonnet | erste Karte: Technikwahl als Architektur-Modell und ADRs (.NET-10-Solution, eingebettete Oberfläche aus kanbanD/web, SQL-Migrationen, Transaktionen und Historie, Rechteprüfung an einer Stelle, Ereignisstrom, HTTPS mit eigener CA, Akzeptanztest-Projekt mit API- und Browser-Treiber, Logging); schreibt danach die Befehle unter „Umgebung“ |
| architektur-reviewer | arev | opencode | openrouter/deepseek/deepseek-v4.1-flash-1017 | Pakete gegen Modell und ADRs, nur wenn sie Schreibweg, Rechteprüfung oder Modell berühren |
| entwickler | entw1 | opencode | openai/gpt-6.2-sol | Interactions bauen (Bau Sol, Nacharbeit und Rebase Sonnet — „Modellwahl nach dem Vergleich“, ab 2026-11-29 16:00; vorher erste 33 % Opus, danach Sonnet), Akzeptanztest zuerst im eigenen Akzeptanztest-Projekt, Gate; WIP 1; entw2 (Nacharbeit): Muss-Befunde im Worktree der Karte, **Nacharbeit über Treiber `claude`, Modell `sonnet`**; im Sparbetrieb nur, wenn entw1 nicht baut |
| code-reviewer | crev | opencode | openai/gpt-6.2-sol | Korrektheit, Tests, Wartbarkeit je Paket; anderes Modell als der Erbauer (Modellverteilung, Betreiber 2026-11-14) |
| security-reviewer | srev | claude | sonnet | Anmeldung, Passwörter, API-Keys, Rechte je Board, `X-KanbanE-Wer`, Regeln für Agenten, HTTPS/CA, neue 401/403/409-Grenzen, Eingaben von außen (Routen, Anhänge, Markdown-Darstellung, SQL) **Karten mit Label `sicherheit`: Treiber `claude`, Modell `sonnet`** |
| entwicklertester | etst | opencode | openai/gpt-6.2-sol | User Story im echten Programm (Browser und API) auf einer Wegwerf-Instanz mit eigener Test-Datenbank |
| ux-reviewer | ux | opencode | openai/gpt-6.2-sol | Oberfläche gegen die Wireframes des Auftrags (`Dokumentation/Auftrag/Wireframes/`), Tastatur, Barrierefreiheit, Handy; Vorprüfung in der Detailplanung |
| rechtschreib-reviewer | rsr | opencode | openrouter/deepseek/deepseek-v4.1-flash-1017 | deutsche Oberfläche, Fehlermeldungen, API-Beschreibung, Anforderungen |
| observability-reviewer | obs | opencode | openai/gpt-6.2-sol | Logging gegen Leitplanke 11 der Vision, nur bei neuen Fehlerpfaden oder Protokollzeilen |
| fachspezialist | fach | opencode | openrouter/deepseek/deepseek-v4.1-flash-1017 | Glossar unter `Dokumentation/Domaenenwissen/` anlegen und pflegen, Benennung neuer Begriffe |
| gestalter | ges | opencode | openrouter/deepseek/deepseek-v4.1-flash-1017 | Dialog-Artboards unter `Dokumentation/Wireframes/` aus den Wireframes des Auftrags verfeinern (`/wireframe verfeinern`), vor dem Bau; der product-owner gibt frei |

## Spalten

| Spalte | Art | Beschreibung |
|---|---|---|
| Ohne Mensch nicht lösbar | Mensch | Schleifen und Entscheidungen, die der Betreiber treffen muss |
| Backlog | Mensch | Sammlung; der Betreiber gibt frei, indem er Karten nach „Architektur“ legt; hier liegen auch die Karten „Besprechen: …“ aus PO und realist-consultant |
| Architektur | Team | prüfen, ob die Karte eine Technikfrage aufwirft; wenn ja entscheiden und als ADR festhalten, sonst sofort weiter; die erste Karte bringt das Architektur-Modell |
| Detailplanung | Team | WBS-Knoten anlegen bzw. Interaction bis Bubble verfeinern, Anforderung schreiben oder abgleichen; ux-reviewer nur als Vorprüfung bei Oberfläche; fachspezialist auf Abruf bei neuen Begriffen; der planer setzt die zutreffenden Labels der Karte: „oberflaeche“ (sichtbare Änderung der Oberfläche → ux-reviewer), „text“ (neuer oder geänderter sichtbarer Text, API-Beschreibung → rechtschreib-reviewer), „sicherheit“ (Anmeldung, API-Keys, Rechte je Board, `X-KanbanE-Wer`, neue 401/403/409-Grenzen, Eingaben von außen → security-reviewer), „fehlerpfad“ (neue Fehlerpfade oder Protokollzeilen → observability-reviewer), „architektur“ (Schreibweg oder Modell → architektur-reviewer), „begriffe“ (neue Fachbegriffe → fachspezialist) — nur danach laufen die Prüfer dieser Themen |
| Entwicklung | Team | bauen, Akzeptanztest zuerst (eigenes Akzeptanztest-Projekt), Gate nach „Umgebung“ (Auswahl nach Diff) |
| Nacharbeit | Team | Muss-Befunde aus Auto-Reviews und Entwicklertest beheben, Sollte/Optional entscheiden (beheben oder verwerfen, siehe „Befunde aus Reviews und Tests“) (`entw2`, im Worktree der Karte), danach zurück in die Auto-Reviews, nur Rollen mit Befund wiederholen |
| Auto-Reviews | Team | Reviews parallel am selben Stand, je Rolle eine Teilaufgabe; code-reviewer immer, die übrigen nur, wenn die Karte ihr Thema berührt (Auswahl im Kommentar des Directors beim Zug) |
| Entwicklertest | Team | User Story wörtlich im echten Programm auf einer Wegwerf-Instanz mit eigener Test-Datenbank |
| Factory-Optimizer | Team | nach der Auslieferung, vor „Erledigt“: der Director lost eine Eigenschaft aus Cheaper, Safer, Faster, die Rolle factory-optimizer ermittelt dafür einen Optimierungsschritt für die Factory (höchstens 30 Minuten), gestützt auf Transkripte und Commits der Karte; Eintrag mit erhofftem Gewinn in `~/Projekte/Factory-Optimierungen/factory-optimizer.log` (Betreiber 2026-11-26) |
| Github + Demo aktualisieren | Team | der Director pusht `main` nach GitHub, aktualisiert die Demo-Instanz (Port 46780, Datenbank `kanbanE_Demo`), öffnet sie im Browser und legt in der Demo im Board „Zum Test“ eine Testaufgabe an (siehe „Github und Demo bei Erledigt“); GitNAS nur von Hand (Betreiber 2026-11-28) |
| Erledigt | Mensch | fertig: nach bestandenem Entwicklertest, dem Factory-Optimizer und „Github + Demo aktualisieren“ hierher, ohne Abnahme-Spalte; letzte Spalte, Abschlussspalte der Berichte |

## Ablauf

Je Team-Spalte: was ausgelöst wird, wenn eine Karte sie betritt, und wie danach entschieden wird. Für alle Spalten gilt:

- **Frage einer Rolle** → product-owner entscheidet (höchstens 2 Runden, blockiert die Karte so lange); nur Richtungsweisendes und danach noch Offenes → „Ohne Mensch nicht lösbar“ mit Signal `frage`.
- **Schleifenbremse**: steht bei einer Entscheidung „höchstens n×“, geht die Karte danach nach „Ohne Mensch nicht lösbar“ — vorher ein Vorschlag des realist-consultant auf die Karte.
- **Ein Worktree je Karte** für alle Phasen (R00013): `board.py beginne` legt ihn an (`~/Projekte/.worktrees/<projekt>/karte-<nr>`, Zweig `karte/<nr>`) und nennt ihn im Auftragskopf; Worktrees je Rolle und die Zweige `vorlauf/…`, `nacharbeit/…` gibt es nicht mehr.
- **Zusammenführen** heißt immer: Merge-Wache des Directors — Dokumente nach bestandener Detailplanung ohne Gate (`board.py dokumente`), der Code **einmal am Ende**, bevor die Karte die Team-Spalten verlässt: Rebase, Diff-Prüfung, Stand von `main` festhalten, Fast-Forward, volles Gate auf `main`; grün → Worktree und Zweig löschen, rot → `main` zurück auf den festgehaltenen Stand und Nacharbeit.
- **Rechnerlast**: über der Grenze (`last.grenze_prozent`) beginnt kein Lauf; die Karte trägt dann „Wartet auf Systemressourcen“, die Wartezeit wird aufgezeichnet (`board.py wartezeit`).
- **Störung des Treibers** (Anmeldung, Kontingent, Dienst) ist kein Ergebnis der Rolle: der Lauf hält an, die Karte bleibt, wo sie ist.
- **Prüfende Rollen wählt der Director nach dem Diff** (Wissen „Schlank arbeiten“, Abschnitt B); die Labels sind dafür Hinweis, nicht Auslöser.
- **Vor der Planung zum Betreiber** geht, was „Schlank arbeiten“, Abschnitt C, nennt.
- **Labels der Karte** setzt der planer in der Detailplanung: `oberflaeche`, `text`, `sicherheit`, `fehlerpfad`, `architektur`, `begriffe`. Nur danach laufen die Rollen dieser Themen (Sparbetrieb).

### Architektur
- **Betritt die Karte die Spalte**: architekt prüft, ob die Karte eine Technikfrage aufwirft; wenn ja, entscheidet er und hält es als ADR fest, sonst sofort weiter. Wissen im Auftrag: Lastprofil.
- **Entscheidung**
  - bestanden → Detailplanung
  - Muss offen → Ohne Mensch nicht lösbar („Architektur: Muss offen“)

### Detailplanung
- **Betritt die Karte die Spalte**, nacheinander. Wissen im Auftrag: Freigabe von Artboards; hat der architekt für denselben Bibliotheksstand eine Wegwerfprobe gebaut, nennt der Auftrag ihren Quelltextpfad — der planer übernimmt den passenden Aufbau in die eigene Ablage und fährt nur seine eigenen Fälle (factory-optimizer kanbanE #7).
  - planer verfeinert bis Bubble, schreibt die Anforderung und setzt die Labels — immer `beginne … --treiber claude --modell opus` (Betreiber 2026-11-28), nicht Flash (factory-optimizer #272: planer-1 auf Flash entartete, 3,10 $)
  - fachspezialist klärt neue Begriffe, wenn Label `begriffe`
  - ux-reviewer als Vorprüfung der Anforderung, wenn Label `oberflaeche`
- **Entscheidung**
  - Vorprüfung bestanden oder nicht nötig → Entwicklung
  - Muss der Vorprüfung → bei sichtbarer Gestaltung zeichnet der gestalter, der product-owner gibt frei (Betreiber 2026-11-13, #138); dann arbeitet der planer die Befunde samt Freigabe ein, danach prüft nur der ux-reviewer nach; höchstens 2×

### Entwicklung
- **Betritt die Karte die Spalte**: Vor dem ersten Entwicklerlauf bringt der Director den Kartenzweig auf den aktuellen `main`; ist eine Angriffsmatrix vorgeschrieben, startet der Lauf erst, wenn sie abgenommen ist und der Auftrag sie mit Pfad und Commit nennt — fehlt eine Voraussetzung, bereitet der Director sie vor, statt dafür einen Entwicklerlauf zu starten (factory-optimizer kanbanE #176). Dann baut der entwickler im Worktree der Karte (Zweig `karte/<nr>`), Akzeptanztest zuerst, und fährt dort das Worktree-Gate nach „Umgebung“.
- **Entscheidung**
  - bestanden (Gate im Worktree grün, Zahlen im Bericht) → Auto-Reviews
  - Bau nicht bestanden oder Gate im Worktree rot → Nacharbeit; höchstens 2× („Gate bleibt rot nach zwei Nacharbeiten“)

### Nacharbeit
- **Betritt die Karte die Spalte**: entwickler (Treiber `claude`, Modell `sonnet`, Betreiber 2026-11-28) behebt nur die Muss-Befunde, die wörtlich auf der Karte stehen, im Worktree der Karte. Wissen im Auftrag: Befunde aus Reviews und Tests. Ändert oder ergänzt die Nacharbeit ein Board-Leseereignis im Protokoll, lautet ihr Abnahmepunkt: „Die erwartete Zeile erscheint auf der vorgesehenen Stufe; Titel und konkreter Slug fehlen in der ganzen Zeile.“ Ein Sollwert mit Rohpfad ist kein Abnahmebeleg (factory-optimizer #50).
- **Entscheidung**
  - bestanden → zurück in die Spalte, aus der die Karte kam — dort wiederholen nur die Rollen mit Befund
  - Gate nach der Nacharbeit rot → Ohne Mensch nicht lösbar

### Auto-Reviews
- **Betritt die Karte die Spalte**: parallel am Stand des Kartenzweigs (Diff `main...karte/<nr>`, im Worktree nur lesend), je Rolle eine Teilaufgabe, abgehakt, wenn sie bestanden hat. Wissen im Auftrag: Befunde aus Reviews und Tests.
  - code-reviewer immer
  - security-reviewer, wenn Label `sicherheit`
  - ux-reviewer, wenn der Diff sichtbare Bedienung hinzufügt oder ändert (Label `oberflaeche` ist Hinweis; Auswahl nach dem Diff, Wissen B)
  - rechtschreib-reviewer, wenn Label `text`
  - architektur-reviewer, wenn Label `architektur`
  - observability-reviewer, wenn Label `fehlerpfad`
- **Entscheidung**
  - alle bestanden → Entwicklertest
  - Muss → Nacharbeit; höchstens 2×
  - `anforderung_falsch` oder `kriterium_fehlt` → Detailplanung
  - Sollte und Optionales → nie Karte, hält nichts auf; die Nacharbeit derselben Karte entscheidet: beheben oder verwerfen, mit Grund (siehe „Befunde aus Reviews und Tests“)

### Entwicklertest
- **Betritt die Karte die Spalte**: entwicklertester fährt die User Story wörtlich im echten Programm, am reviewten Stand des Kartenzweigs, mit eigener Test-Datenbank. Wissen im Auftrag: Befunde aus Reviews und Tests. Bei Label `fehlerpfad` oder wenn der Diff Startabbruch oder Fehlerpfade berührt, nennt der Auftrag zusätzlich angrenzende Fehlerfälle (belegter Port, unlesbarer Ordner, fehlende Datei, fremdes Zertifikat); die Proben laufen im Explorationsbudget desselben Laufs, der Bericht nennt sie unter „Explorativ“ (factory-optimizer kanbanE #3).
- **Entscheidung**
  - bestanden → Zusammenführen (Gate auf `main`; rot → Nacharbeit); grün → Factory-Optimizer (sein Lauf startet schon nach dem Fast-Forward, parallel zum Gate; Erledigt erst nach grünem Gate und Eintrag — Director-Regeln „Merge-Wache“)
  - Muss → Nacharbeit; höchstens 2×
  - `anforderung_falsch` oder `kriterium_fehlt` → Detailplanung

### Factory-Optimizer
- **Betritt die Karte die Spalte** (Betreiber 2026-11-26, „Cheaper, Safer, Faster“): der Director lost eine der drei Eigenschaften aus, gleich verteilt, mit `python3 -c "import random; print(random.choice(['Cheaper','Safer','Faster']))"`, und nennt das Los im Kommentar. Dazu die **Ebene** reihum (Betreiber 2026-11-27): Projekt → Skills/Commands/Rollen → Factory-Vorgehen → Projekt …, bestimmt aus der Ebene des letzten Eintrags im Log (Einträge ohne Ebene zählen als Skills/Commands/Rollen); auch sie steht im Kommentar und im Auftrag. Unabhängig vom Los prüft er den Lastverlauf der Karte gegen die Grenze 6,0 (75 % von 8 Kernen) und nennt jede Spitze mit Verursacher (Betreiber 2026-11-27: der Rechner pfeift, Wartezeiten stören automatische Tests). Dann ermittelt der **factory-optimizer** (eigener Lauf mit `beginne --ohne-worktree` — er schreibt nichts, und ein neuer Worktree nach `wache gruen` bliebe liegen —, höchstens 30 Minuten, Los und Orte der Ablaufdaten im Auftrag) **einen** Optimierungsschritt für die Factory, der diese Eigenschaft verbessert.
  - Grundlage sind die Ablaufinformationen der gerade ausgelieferten Karte: die Transkripte und Berichte ihrer Läufe (`.factory/laeufe/<nr>-*`, abgelegte Transkripte), das Logbuch und die Kosteneinträge, die Commits der Karte auf `main`, die Kommentare, Wartezeiten und Gates.
  - Vorher liest der factory-optimizer `~/Projekte/Factory-Optimierungen/factory-optimizer.log` ganz: was schon vorgeschlagen oder umgesetzt wurde und was es gebracht hat. Er schlägt nichts doppelt vor und bewertet im selben Zug frühere Einträge, wenn die Karte dazu Messwerte liefert (Spalte „Ergebnis“).
  - **Keine Verschlechterung** (Betreiber 2026-11-26): Der Schritt verbessert die ausgeloste Eigenschaft, ohne eine der beiden anderen zu verschlechtern. Billiger oder schneller durch Weglassen von Prüfungen (Reviews, Gate, Tests, Proben) oder durch schwächere Modelle an prüfenden Stellen geht nicht; sicherer durch zusätzliche teure oder langsame Läufe ebenso wenig. Gesucht sind Schritte, die Verschwendung entfernen: doppelte Arbeit, Warten, Fehlversuche, Nacharbeit, zu breite Lektüre, falsch geschnittene Läufe. Der Eintrag nennt je Eigenschaft die erwartete Wirkung (besser / gleich) mit Begründung; wer „schlechter“ nicht ausschließen kann, schlägt den Schritt nicht vor.
  - Der Schritt ist konkret (Ort, Änderung, Messgröße) und in höchstens 30 Minuten umsetzbar. Der factory-optimizer schreibt nichts, er liefert den Log-Eintrag im Bericht. Nach der Nachprüfung hängt der Director den Eintrag an. Gilt der Schritt der Projektschicht (`AI-Team/`) oder Commands, Rollendefinitionen, Rollenwissen, `gemeinsam/` und Werkzeugen der Factory, setzt der Director ihn gleich um (Factory: eigener Commit `[Factory] <ziel>: <was> (factory-optimizer #<nr>)`, Ergänzungshistorie, `proben/alle.sh` grün) — Freigabe des Betreibers 2026-11-26. Modellwahl nur als Vorschlag an den Betreiber. Was nach `~/.claude` gehört oder unsicher ist, kommt als Idee nach `~/Projekte/Factory-Optimierungen/ideen.md`.
  - **Schlank und selbstkritisch** (Betreiber 2026-11-27): Pflegeschritte (Gelerntes und Regeln bereinigen, verwerfen, verdichten) zählen als Schritt. Jeder Schritt ist eine Hypothese: Bewertet der Rückblick einen früheren Schritt als „nicht gebracht“ (nach mindestens drei Karten) oder „geschadet“, rollt der Director ihn zurück (`git revert`, Eintrag „zurückgerollt“). Die „Weiteren Ideen“ des Berichts legt der Director dem Betreiber in der Meldung vor.
  - **Ausblick** (Betreiber 2026-11-26): Ein Schritt darf auf kommende Karten wirken — ein Hinweis an eine unmittelbar folgende Karte (z. B. für den architekt: viele Playwright-Wackler gesehen) als Kartenkommentar, oder eine eigene Karte im Backlog, die die Ursache im ganzen System beseitigt.
  - Eintrag: genau ein Block am Ende von `~/Projekte/Factory-Optimierungen/factory-optimizer.log` (Format im Kopf der Datei; der Ordner liegt bewusst außerhalb der Factory, Betreiber 2026-11-26): Datum, Karte, Eigenschaft, Befund mit Beleg, Schritt, erhoffter Gewinn mit Messgröße, Status, Ergebnis; kein Commit im Factory-Repo.
- **Entscheidung**
  - Eintrag geschrieben → Github + Demo aktualisieren
  - findet sich in 30 Minuten kein belegbarer Schritt → trotzdem ein Eintrag „kein Schritt“ mit dem, was geprüft wurde, → Github + Demo aktualisieren

### Github + Demo aktualisieren
- **Betritt die Karte die Spalte**: der Director selbst, keine Rolle: Push nach GitHub, Demo aktualisieren und öffnen, Testaufgabe im Demo-Board „Zum Test“ (Wissen „Github und Demo bei Erledigt“).
- **Entscheidung**
  - Push gelungen → Erledigt (Demo- oder Testaufgaben-Fehlschlag nur als Kommentar und Meldung, Retrospektive)
  - Push oder GitHub-Workflow fehlgeschlagen → bleibt in der Spalte, Vorrang-Karte, kein weiterer Push
