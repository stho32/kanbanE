---
id: R00001
status: Neu
datum: 2026-11-28
---

# R00001: Gerüst: Programm starten

## Beschreibung

Der Betreiber startet kanbanE von Hand mit einer Konfiguration, die Datenbank, Adresse und Port nennt. Das Programm spielt auf einer leeren Datenbank alle Migrationen ein, bevor es die erste Anfrage annimmt, meldet über `GET /api/instanz` Adresse und Version, liefert unter `/` die eingebettete Oberfläche und öffnet keinen Browser. Mit diesem Slice entsteht auch das Akzeptanztest-Projekt, dessen erster Testfall genau diesen Start gegen das echte Programm auf einer eigenen Test-Datenbank prüft.

Zahlt ein auf: [Vision](R00000-vision.md) — Leitplanken 1 (ein Prozess, eingebettete Oberfläche, kein Browser), 2 (SQL Server, Migrationen beim Start), 10 (ATDD mit eigenem Akzeptanztest-Projekt) und 14 (MIT); Walking Skeleton für Zielbild 1.

## User Stories

Als Betreiber, der kanbanE auf einem Server im LAN von Hand startet,
möchte ich das Programm mit einer Konfiguration aus Datenbank, Adresse und Port starten,
damit die Instanz mit eingespieltem Schema erreichbar ist, ohne dass sich ein Browser öffnet.

### US-1

**Erster Start auf einer leeren Datenbank**

- **Gegeben** eine leere Test-Datenbank und eine Konfigurationsdatei mit dieser Datenbank, Adresse `127.0.0.1` und einem freien Port, z. B. 51234
- **Wenn** ich `kanbanE --konfiguration <datei>` starte und danach `GET http://127.0.0.1:51234/api/instanz` rufe
- **Dann** antwortet die Instanz 200 mit Adresse `http://127.0.0.1:51234` und der Version aus der Startzeile, und das Journal der Datenbank nennt jede Migration des Programms mit einem Zeitpunkt vor dieser Antwort

### US-2

**Zweiter Start auf derselben Datenbank**

- **Gegeben** die Datenbank aus US-1, nachdem ich kanbanE beendet habe
- **Wenn** ich kanbanE mit derselben Konfiguration erneut starte
- **Dann** antwortet die Instanz wie in US-1, und das Journal hat dieselben Zeilen mit denselben Zeitpunkten wie vorher

### US-3

**Oberfläche im Browser**

- **Gegeben** kanbanE läuft wie in US-1
- **Wenn** ich `http://127.0.0.1:51234/` in einem Browser öffne
- **Dann** sehe ich die Startseite „kanbanE“ in IBM Plex Sans, und alle Dateien der Seite kommen von der Instanz

### US-4

**Kein Browser beim Start**

- **Gegeben** ein Rechner, auf dem kein Browser läuft
- **Wenn** ich kanbanE starte
- **Dann** öffnet sich kein Browserfenster, und die Konsole nennt als letzte Startzeile Adresse und Port

### US-5

**Unbekannter API-Pfad**

- **Gegeben** kanbanE läuft wie in US-1
- **Wenn** ich `GET http://127.0.0.1:51234/api/gibt-es-nicht` rufe
- **Dann** antwortet die Instanz 404 und liefert nicht die Startseite

## Funktionale Anforderungen

- kanbanE liest die Konfiguration aus Datei, Umgebungsvariablen und Argumenten, mit Vorrang Argument vor Umgebung vor Datei (ADR-0004).
- Vor dem Öffnen des Ports spielt kanbanE jede noch nicht eingespielte Migration ein und vermerkt sie im Journal der Datenbank.
- `GET /api/instanz` nennt die Adresse, unter der die Instanz erreichbar ist, und die Version des Programms.
- `GET /` liefert die eingebettete Startseite; alle Dateien der Oberfläche kommen aus dem Programm.
- Pfade unter `/api/` werden nie von Dateien der Oberfläche bedient.
- kanbanE öffnet keinen Browser und nennt beim Start Adresse und Port in der Konsole.
- Das Repository trägt die MIT-Lizenz; übernommene Schriften tragen ihren Lizenztext.

## Nicht-funktionale Anforderungen

- Betrieb: von Hand gestartetes CLI-Programm, kein Dienst (Leitplanke 13).
- Sicherheit: die Verbindungszeichenkette steht nie im Repository, in einer Antwort oder in der Konsole.
- HTTP ohne TLS nur bis I0003 Nur HTTPS mit eigener Zertifizierungsstelle (WBS, „Gerüst vor HTTPS“, entschieden 2026-11-28).

## Akzeptanzkriterien

Vorgeschlagene Testebene je Kriterium in Klammern; die endgültige Ebene nennt der entwickler im Bericht.

### Start und Migrationen

- [ ] Gegeben eine leere Test-Datenbank und eine Konfiguration mit dieser Datenbank, Adresse `127.0.0.1` und einem freien Port P, wenn kanbanE von Hand gestartet wird, dann steht im Journal der Datenbank jede Migration des Programms mit Name und Prüfsumme, und jede trägt einen Zeitpunkt vor der ersten beantworteten Anfrage. (Akzeptanztest, echtes Programm; Einspielwerk zusätzlich als Integrationstest)
- [ ] Gegeben eine Datenbank, auf der kanbanE schon einmal gestartet ist, wenn kanbanE erneut startet, dann startet es, und das Journal hat dieselbe Zahl Zeilen mit denselben Zeitpunkten wie vorher. (Integrationstest Einspielwerk, ein Akzeptanzlauf mit zwei Starts)
- [ ] Gegeben die Konfigurationsdatei nennt Port P1, die Umgebung `KANBANE_PORT` = P2 und das Argument `--port` P3, wenn kanbanE startet, dann antwortet es auf P3 und nicht auf P1 oder P2; fehlt das Argument, antwortet es auf P2. (Integrationstest Konfiguration)

### Instanz

- [ ] Gegeben kanbanE läuft mit Adresse `127.0.0.1` und Port 51234 in Version 0.1.0, wenn `GET /api/instanz` gerufen wird, dann ist die Antwort 200 mit Adresse `http://127.0.0.1:51234` und Version `0.1.0`; die Version ist dieselbe, die die Startzeile in der Konsole nennt. (Integrationstest Interactor; Akzeptanztest über den API-Treiber)
- [ ] Gegeben kanbanE läuft, wenn `GET /api/gibt-es-nicht` gerufen wird, dann ist die Antwort 404 und enthält nicht die Startseite. (Akzeptanztest über den API-Treiber)

### Oberfläche

- [ ] Gegeben kanbanE läuft, wenn ein Browser die Adresse aus `GET /api/instanz` öffnet, dann zeigt die Seite den Titel „kanbanE“ in der Schrift IBM Plex Sans, jede geladene Datei kommt von der Instanz selbst mit 200, und die Browser-Konsole zeigt keinen Fehler. (Browser-E2E: Darstellung und Schrift sind Browser-Eigenes)
- [ ] Gegeben kanbanE ist gestartet und antwortet auf `GET /api/instanz`, wenn die Prozesse des Rechners gezählt werden, dann hat kanbanE 0 Kindprozesse gestartet, und die letzte Startzeile der Konsole nennt Adresse und Port. (Akzeptanztest, echtes Programm; Positivkontrolle: die Testumgebung selbst ist als Elternprozess von kanbanE sichtbar)

### Gerüst

- [ ] Gegeben ein frischer Klon des Repositorys und ein erreichbarer SQL Server, wenn `dotnet test Source/KanbanE.Akzeptanztests` läuft, dann läuft der Testfall „Gerüst: Programm starten“ gegen das gestartete Programm auf einer eigenen Datenbank `kanbanE_Test_<guid>`, und nach dem Lauf besteht keine Datenbank dieses Laufs mehr; `kanbanE_Demo` ist unverändert. (Akzeptanztest-Projekt selbst; vom entwickler mit Datenbankliste vor und nach dem Lauf belegt)
- [ ] Gegeben das Repository, wenn der Wurzelordner und die Schriften der Oberfläche angesehen werden, dann liegt im Wurzelordner `LICENSE` mit dem MIT-Lizenztext, und neben den Schriften liegt ihr OFL-Lizenztext. (Durchsicht im Entwicklertest, kein automatischer Test)

## Betroffene Verzeichnisstruktur

- Einstieg und Endpunkte: `Source/KanbanE.Host/` (`Program.cs`, Themenordner `Konfiguration/`, `Instanz/`), Oberfläche unter `Source/KanbanE.Host/wwwroot/`.
- Interactor der Interaction: `Source/KanbanE.Kern/Instanz/`.
- Einspielwerk und Migrationen: `Source/KanbanE.Datenzugriff/Migrationen/` (`NNNN_name.sql` als eingebettete Ressourcen).
- Tests: `Source/KanbanE.Einheitstests/`, `Source/KanbanE.Integrationstests/`, `Source/KanbanE.Akzeptanztests/` mit `Testfaelle/`, `Testsprache/`, `Treiber/`, `Testumgebung/`; Browser-Installation über `Source/KanbanE.Werkzeuge/`.
- Wurzel: `LICENSE`.

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (B0001–B0015); welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler.

1. **Programmstart** (`Program.cs`, Integration, B0010)
   - 1.1 Konfiguration lesen: Datei, `KANBANE_*`, Argumente → `Konfiguration` (B0002)
   - 1.2 Migrationen einspielen, bevor der Port offen ist (B0005)
     - 1.2.1 eingebettete Dateien + Journal → ausstehende Migrationen in Nummernfolge (B0003)
     - 1.2.2 je Migration: Datei und Journalzeile in einer Transaktion (B0004)
   - 1.3 Port öffnen, Endpunkte und Oberfläche anbinden (B0007, B0008)
   - 1.4 Startzeile mit Adresse und Port; kein Browser
2. **`GET /api/instanz`**: Endpunkt (dünner Adapter) → Interactor `Instanzauskunft` aus Konfiguration und Programmversion (B0006)
3. **`GET /`**: Manifest-Dateianbieter liefert `index.html` und die Dateien der Startseite (B0008, B0009)
4. **Akzeptanztest** (B0011–B0015)
   - 4.1 Test-Datenbank `kanbanE_Test_<guid>` anlegen
   - 4.2 freier Port, Konfigurationsdatei schreiben, `KanbanE.Host.dll --konfiguration <datei>` als Kindprozess starten, auf die Instanz warten
   - 4.3 Testfall über die Testsprache, Instanz über den API-Treiber, Startseite über den Browser-Treiber
   - 4.4 Teardown: Prozess beenden, Datenbank löschen

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** `Program.cs` im Host (Startreihenfolge Konfiguration → Migrationen → Port, A00003); Migrationen als eingebettete Ressourcen im Datenzugriff (ADR-0002); Testfixture des Akzeptanztest-Projekts (A00014).

- `Konfiguration` (DTO, immutable) — Datenbank, Adresse, Port und die übrigen Schlüssel aus ADR-0004, nach Vorrang zusammengeführt.
- `Instanzauskunft` (DTO, immutable) — Adresse und Version.
- `InstanzInteractor` (Integration) — bildet die Instanzauskunft.
  - `Instanzauskunft Auskunft()`
- `Migrationen` (Integration, Ressourcenzugriff über `SqlZugriff`) — spielt alle ausstehenden Migrationen ein.
  - `Task<Einspielbericht> EinspielenAsync(string verbindung)`
- `AusstehendeMigrationen` (benannte Collection) — die fehlenden Migrationen in Nummernfolge, mit Prüfsumme.
- `ITreiber` (Interface, Ableitungen `ApiTreiber`, `BrowserTreiber`) — fachliche Aufträge der Testsprache.
  - `Task<Instanzauskunft> RufeInstanzAsync()`, `Task<Startseite> OeffneOberflaecheAsync()`

Vorschlag für die erste Migration: `0001_schemamigration.sql` legt das Journal `dbo.Schemamigration` (ADR-0002) selbst an; das Einspielwerk behandelt ein fehlendes Journal als „nichts eingespielt“. Die Entscheidung trifft der entwickler.

Startseite: minimale `index.html` mit `kd-tokens.css`, `kd-base.css` und `fonts/` aus `~/Projekte/kanbanD/web/` (nur Tokens und Schriften, kein Funktionsumfang); `LIZENZEN.md` und `LICENSE-OFL.txt` gehen mit.

Version: an einer Stelle der Solution (z. B. `Directory.Build.props`, `0.1.0`), aus der Assembly gelesen; I0011 Release ausliefern setzt sie später aus dem Tag.

### Änderungen an bestehenden Klassen

Keine — es gibt noch keinen Code.

## Tests

Nach Skill `test-pyramide` und der Regel „Interactor je Interaction, E2E nur für den Hot Path“ (`gemeinsam/regeln.md` der Factory): Programmstart, Endpunkte und Oberfläche sind dünne Adapter; für I0001 ist der Programmstart selbst das Verhalten, deshalb läuft der Akzeptanztest gegen das echte Programm.

**Kandidaten für Unit Tests (pure Logik nach IOSP):**
- Bestimmung der ausstehenden Migrationen (Dateien + Journal → Liste) — ohne Außenkontakt.
- Bildung der Instanzauskunft (Konfiguration + Version → Adresse, Version).

**Integration:** Einspielwerk gegen eine eigene `kanbanE_Test_`-Datenbank (leer, zweiter Lauf); Konfiguration mit drei Quellen.
**E2E:** der Testfall „Gerüst: Programm starten“ über API- und Browser-Treiber gegen das gestartete Programm.

## Abhängigkeiten

- Abhängig von: keine (erste Karte des Projekts); ADR-0001 bis ADR-0004, Architektur A00002–A00006, A00010–A00014.
- Blockiert: I0002 Start verweigern bei Fehler, I0003 Nur HTTPS mit eigener Zertifizierungsstelle, I0006 Protokoll schreiben, I0011 Release ausliefern, I0012 Superadmin-Passwort festlegen, I0033 API-Beschreibung lesen, I0165 Lizenzhinweise mitliefern.

## Offene Fragen

- Keine. Die Frage „Gerüst vor HTTPS“ der WBS ist entschieden (Betreiber 2026-11-28): HTTP bis I0003.

## Manuelle Vorbereitungstätigkeiten

- SQL Server `mssql-lokal` auf 127.0.0.1:14330 erreichbar; Zugang aus der Umgebung (`~/.config/mssql-lokal/sa.env`), nie aus dem Repository.

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Es gibt noch keinen Code, und jede der 166 Interactions setzt einen startbaren Prozess, ein Schema und einen Akzeptanztest gegen das echte Programm voraus. Wenn der Start einmal über alle Schichten bewiesen ist — Konfiguration, Migrationen, Endpunkt, eingebettete Oberfläche —, dann kann jeder folgende Slice nur noch sein eigenes Verhalten bauen, statt Infrastruktur nebenbei zu erfinden. Weil der erste Akzeptanztest hier schon über beide Treiber und eine eigene Test-Datenbank läuft, erben alle späteren Testfälle diese vier Schichten (Leitplanke 10), und ein späterer Umbau der Testumgebung entfällt. Ein Gerüst ohne Akzeptanztest wäre billiger, verschöbe aber genau die riskanteste Frage — echter Prozess, echte Datenbank, echter Browser — auf eine Fachkarte.

## Missing-Docs

- `ManifestEmbeddedFileProvider` mit Rückfall auf `index.html` unter .NET 10: im Projekt noch nicht erprobt (ADR-0003 ohne Probe).

## Notizen

**Verworfene Alternativen:**
- Gerüst ohne Akzeptanztest-Projekt, Tests später: verworfen, weil dann die zweite Karte das Gerüst umbaut und Leitplanke 10 erst nachträglich greift.
- Akzeptanztest über `WebApplicationFactory` statt echtem Prozess: verworfen, weil Start, Migrationen und Konfiguration dann nicht mitgeprüft werden (ADR-0001).
- Oberfläche aus kanbanD vollständig übernehmen: verworfen, weil sie ohne die API der späteren Slices nur Fehler zeigte; I0001 übernimmt Tokens und Schriften.

**Außerhalb dieses Slices:** Start verweigern bei Fehler und Exit-Codes (I0002), HTTPS (I0003), Protokoll (I0006), Release (I0011), Lizenzhinweise in der Oberfläche (I0165).

**Umfang:** I0001: 15 Bubbles — 11 Standardmuster (2h), 4 unklar (2–4h): 30–38h, ungemessen (0 von 15 Werten belegt, Richtwerte).
