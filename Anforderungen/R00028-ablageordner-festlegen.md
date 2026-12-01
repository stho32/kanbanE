---
id: R00028
status: Neu
datum: 2026-12-01
---

# R00028: Ablageordner festlegen

## Beschreibung

Nach dem Passwort fragt die Einrichtung den Superadmin nach dem Ablageordner: einem vorhandenen Ordner auf dem Server, in den kanbanE später Anhänge schreibt. Ein Pfad, in den kanbanE anlegen, schreiben, lesen und löschen kann und der keinen geschützten Ort trifft, wird als aufgelöster Pfad genau einmal in der Datenbank vermerkt; erst dann beginnt der normale Betrieb. Jeder andere Pfad wird mit Grund abgewiesen, und die Frage bleibt stehen.

Zahlt ein auf: [Vision](R00000-vision.md) — Superadmin betreibt die Instanz; Auftrag „In der Datenbank ist ein lokaler Ordner vermerkt, in dem kanbanE Anhänge ablegt … Den Ablageordner legt der Superadmin fest“; Leitplanke 11 (Protokolle nicht im Ablageordner, eindeutiger Zustand).

### Domänenbezug
- [Einrichtung](../Dokumentation/Domaenenwissen/D00012-einrichtung.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [Instanzrecht](../Dokumentation/Domaenenwissen/D00044-instanzrecht.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)
- [Protokollzeile](../Dokumentation/Domaenenwissen/D00024-protokollzeile.md)

## User Stories

Als Superadmin, der eine neue Instanz einrichtet und sein Passwort schon festgelegt hat,
möchte ich den Ordner nennen, in dem kanbanE Anhänge ablegt,
damit die Instanz einen festen, geprüften Ablageort hat, bevor das Team mit ihr arbeitet.

„Wegwerf-Ordner“ heißt in dieser Anforderung: ein frischer Ordner `<w>` des Tests außerhalb von Zertifikats- und Log-Ordner der Instanz; „Superadmin ohne Ablageordner“ heißt: Einrichtung mit `korrekt-pferd-42` festgelegt, kein Ordner vermerkt.

### US-1

**Ordner festlegen**

- **Gegeben** ein Superadmin ohne Ablageordner und der leere, beschreibbare Ordner `<w>/ablage`
- **Wenn** ich `<w>/ablage` als Ablageordner nenne
- **Dann** ist `<w>/ablage` vermerkt, die Einrichtung abgeschlossen und der Ordner weiterhin leer
- **Und** ich komme zur Startseite und kann Boards anlegen

### US-2

**Ungeeigneter Pfad wird mit Grund abgewiesen**

- **Gegeben** ein Superadmin ohne Ablageordner
- **Wenn** ich `<w>/fehlt` nenne, den es nicht gibt
- **Dann** sehe ich, dass der Ordner nicht vorhanden ist, und die Frage nach dem Ablageordner bleibt stehen
- **Und** nenne ich danach `<w>/ablage`, wird er angenommen

### US-3

**Geschützte Orte sind tabu**

- **Gegeben** ein Superadmin ohne Ablageordner und der Zertifikatsordner der Instanz
- **Wenn** ich den Zertifikatsordner nenne oder einen Verweis `<w>/link`, der auf ihn zeigt
- **Dann** wird der Pfad als nicht erlaubt abgewiesen, ohne dass die Antwort nennt, welcher geschützte Ort getroffen wurde

### US-4

**Vor dem Ordner kein normaler Betrieb, danach kein Rückfall**

- **Gegeben** ein Superadmin ohne Ablageordner
- **Wenn** ein angemeldeter Client die Boards abruft
- **Dann** wird er abgewiesen, weil der Ablageordner fehlt; Anmelden und die Frage nach dem Ordner gehen weiter
- **Und** ist der Ordner vermerkt und wird er danach vom Server entfernt, bleibt die Einrichtung abgeschlossen und die Boards antworten

### US-5

**Schritt 2 im Browser**

- **Gegeben** ein Superadmin ohne Ablageordner, der seinen Browser geschlossen hat
- **Wenn** ich mich in einem neuen Browser als `superadmin` anmelde
- **Dann** sehe ich die Frage nach dem Ablageordner statt der Startseite
- **Und** nach einem angenommenen Ordner sehe ich die Startseite, auch nach dem Neuladen

## Funktionale Anforderungen

- Festlegen darf nur der Superadmin mit Cookie-Sitzung; der Ordner wird genau einmal vermerkt und ist in dieser Fassung nicht änderbar.
- Der Ordner muss vorhanden sein; kanbanE legt ihn nicht an. Ein nicht leerer Ordner ist erlaubt.
- Verweise im Pfad werden aufgelöst; vermerkt und zurückgemeldet wird der aufgelöste Pfad.
- Nicht erlaubt sind die Wurzel, Zertifikats- und Log-Ordner (gleich oder darin), Ordner, die Zertifikats- oder Log-Ordner, Konfigurationsdatei oder Programmordner enthalten, und feste Systemordner; geprüft wird vor und nach dem Auflösen der Verweise.
- Die Schreibprobe legt eine Datei mit nicht erratbarem Namen neu an, schreibt, liest und löscht sie; misslingt ein Schritt oder dauert sie über 10 s, gilt der Ordner als nicht beschreibbar.
- Der Zustand der Einrichtung hat drei Schritte: `offen` (kein Superadmin), `ablage` (Superadmin, kein Ordner), `abgeschlossen` (beides); er hängt am Vermerk, nie an der Erreichbarkeit des Ordners.
- Keine Historienzeile; Nachweis sind Protokollzeile und Vermerk (Zeitpunkt, festlegender Benutzer).

## Nicht-funktionale Anforderungen

- Sicherheit: Eingabe von außen an der Dateisystemgrenze — die Antwort nennt nie den Ausnahmetext des Betriebssystems, nie den getroffenen geschützten Ort und keinen Pfad außer dem aufgelösten bei Erfolg; ein ungültiger Pfad (Steuerzeichen, Überlänge) erscheint nie im Protokoll. Angriffsmatrix `Dokumentation/Sicherheit/Angriffsmatrix-I0013.md` (security-reviewer, vor dem Bau).
- Betrieb: jede Abweisung schreibt eine Protokollzeile mit dem Grund (ADR-0017).

## Akzeptanzkriterien

Vorgeschlagene Testebene je Kriterium in Klammern; die endgültige Ebene nennt der entwickler im Bericht. „Superadmin ohne Ablageordner“ und „Wegwerf-Ordner `<w>`“ wie oben; „eingerichtete Instanz“ heißt: Superadmin und Ablageordner auf einem Wegwerf-Ordner festgelegt (zentrale Hilfe der Testsprache).

### Festlegen

- [ ] Gegeben ein Superadmin ohne Ablageordner und der leere Ordner `<w>/ablage` (bzw. ein Verweis `<w>/link` auf ihn), wenn der Superadmin mit seiner Sitzung `<w>/ablage` (bzw. `<w>/link`) festlegt, dann ist die Antwort 200 mit dem aufgelösten Pfad `<w>/ablage`, `GET /api/instanz` nennt `einrichtung: "abgeschlossen"`, `GET /api/boards` antwortet nicht mehr mit 409, `<w>/ablage` enthält keine Datei, und das Protokoll hat genau eine Zeile `einrichtung.ablage-festgelegt` mit `<w>/ablage`. (Akzeptanztest über den API-Treiber; Verweis als Integrationstest auf Wegwerf-Ordnern)
- [ ] Gegeben ein Superadmin ohne Ablageordner, wenn er nacheinander `ablage/relativ`, `<w>/fehlt` (nicht vorhanden), `<w>/datei.txt` (eine Datei) und `<w>/nur-lesen` (Modus 0500) festlegen will, dann antwortet kanbanE jeweils 400 mit `ablage.pfad-ungueltig`, `ablage.nicht-vorhanden`, `ablage.kein-ordner` bzw. `ablage.nicht-schreibbar`, `einrichtung` bleibt `"ablage"`, je Versuch steht eine Zeile `einrichtung.abgewiesen` mit dem Grund im Protokoll (beim relativen Pfad ohne den Pfad), und danach wird `<w>/ablage` angenommen. (Akzeptanztest über den API-Treiber; 0500 übersprungen, wenn der Testprozess Wurzelrechte hat, mit Positivkontrolle im Nachbarordner)

### Geschützte Orte

- [ ] Gegeben ein Superadmin ohne Ablageordner, wenn er den Zertifikatsordner der Instanz, `<konfig>/zertifikate/unter`, den Log-Ordner, den Ordner der Konfigurationsdatei, `/`, `/etc`, `<konfig>/x/../zertifikate` (Zertifikatsordner `<konfig>/zertifikate`) oder einen Verweis `<w>/link-zert` auf den Zertifikatsordner festlegen will, dann antwortet kanbanE jeweils 400 `ablage.nicht-erlaubt`, die Antwort enthält keinen der Pfade, und kein Ordner ist vermerkt; der Geschwisterordner `<konfig>/zertifikate-alt` wird angenommen. (Unit „geschützte Orte“ für alle Fälle; Akzeptanztest über den API-Treiber für Zertifikatsordner und Verweis)

### Zugriff und Einmaligkeit

- [ ] Gegeben ein Superadmin ohne Ablageordner, wenn `<w>/ablage` ohne Sitzung bzw. mit fremdem `Origin` festgelegt werden soll, dann ist die Antwort 401 `anmeldung.erforderlich` bzw. 403 und nichts ist vermerkt; gegen eine leere Datenbank antwortet derselbe Aufruf 409 `einrichtung.offen`; gegeben eine eingerichtete Instanz, antwortet ein zweites Festlegen mit `<w>/anders` 409 `ablage.bereits-festgelegt` und der Benutzer `mi` 403 `recht.fehlt`, und vermerkt bleibt der erste Ordner; zwei gleichzeitige Festlegungen ergeben genau einen Vermerk und genau eine 200. (Akzeptanztest über den API-Treiber; Wettlauf als Integrationstest mit Haken zwischen Prüfung und Vermerk, nicht mit Threads)

### Sperre bis zum Ordner

- [ ] Gegeben ein Superadmin ohne Ablageordner, wenn ein Client mit Sitzung die Abtastung aller registrierten Wege unter `/api/` sendet, dann antwortet jeder mit 409 `{"fehler": "einrichtung.ablage-fehlt"}` außer Anmelden, Abmelden, `GET /api/wer`, `GET /api/instanz`, der API-Beschreibung und dem Festlegen des Ablageordners; nach einem Neustart des Programms gilt dieselbe Sperre; gegeben eine eingerichtete Instanz, deren Ablageordner danach gelöscht wird, nennt `GET /api/instanz` weiter `einrichtung: "abgeschlossen"`, und `GET /api/boards` antwortet 200, auch nach einem Neustart. (Akzeptanztest über den API-Treiber)

### Im Browser

- [ ] Gegeben ein Superadmin ohne Ablageordner, wenn er sich in einem neuen Browser anmeldet bzw. direkt nach dem Festlegen seines Passworts, dann sieht er die Frage nach dem Ablageordner und keine andere Ansicht; nennt er `<w>/fehlt`, sieht er den Grund „nicht vorhanden“ in Worten und seine Eingabe bleibt stehen; nennt er dann `<w>/ablage`, sieht er die Startseite, und nach dem Neuladen bleibt er dort. (Browser-E2E: Hot Path des ersten Starts, Fehlerpfad durch die Oberfläche)

## Betroffene Verzeichnisstruktur

- Topic `Ablage`: `Source/KanbanE.BL/Ablage/` — Einstieg `Ablageordner`, `Ablagepfad`, `GeschuetzteOrte`, `IAblagedateisystem` und Umsetzung, Repository mit SQL (A00086); Migration in `Source/KanbanE.BL/Migrationen/`.
- Topic `Instanz`: `Source/KanbanE.BL/Instanz/` — `Einrichtungsstand`, Feld `einrichtung` mit drei Werten; Topic `Benutzer`: `Instanzrecht.DarfAblageFestlegen`.
- Host: `Source/KanbanE.Web/Einrichtung/` (Sperre je Schritt, Endpunkt `POST /api/einrichtung/ablage`), Bildung von `GeschuetzteOrte` am Start; Oberfläche `Source/KanbanE.Web/wwwroot/einrichtung.js` und `.css`.
- Tests: `Source/KanbanE.BL.Tests/Ablage/` (Unit), `Source/KanbanE.BL.IntegrationTests/Ablage/` (Dateisystem, Repository, Interactor), `Source/KanbanE.AcceptanceTests/` (Testfälle „Ablageordner festlegen“, zentrale Hilfe „eine eingerichtete Instanz“).

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (B0341–B0350) und ADR-0036; welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler.

1. **Endpunkt** `POST /api/einrichtung/ablage {pfad}` (B0348) — Sitzung und Herkunft an der Grenze, dann der Interactor
2. **Festlegen** (`Ablageordner.FestlegenAsync`, B0345), billig vor teuer:
   - 2.1 Recht (`Instanzrecht.DarfAblageFestlegen`)
   - 2.2 Zeichen, Länge, absolut, Normalisierung (B0341)
   - 2.3 geschützte Orte gegen den normalisierten Pfad (B0342)
   - 2.4 vorhanden und Ordner → Verweise auflösen (B0344) → geschützte Orte gegen den aufgelösten Pfad (B0342)
   - 2.5 Schreibprobe mit Zeitgrenze 10 s (B0344), außerhalb jeder Transaktion
   - 2.6 Vermerk `INSERT dbo.Ablage`; Fehler 2627 → abgeschlossen (B0343)
3. **Zustand** `Einrichtungsstand` im Topic `Instanz` (B0346) → Sperre je Schritt (B0347) und `GET /api/instanz`
4. **Oberfläche** Schritt 2 nach Artboard D0002 (B0349)

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** `Einrichtungssperre` (fragt künftig `Einrichtungsstand`), neuer Endpunkt neben `Einrichtungsendpunkt`, Programmstart (bildet `GeschuetzteOrte`), `InstanzInteractor`, `einrichtung.js`.

- `Ablageordner` (Interactor, Integration) — Recht, Pfadregeln, Dateisystem, Vermerk; serialisiert im Prozess.
  - `Task<Ablagefestlegung> FestlegenAsync(AufgeloesterBenutzer benutzer, string pfad)`
  - `Task<string?> LiesAsync()`
- `Ablagefestlegung` (DTO, immutable) — festgelegt mit aufgelöstem Pfad oder Ausgang `PfadUngueltig | NichtVorhanden | KeinOrdner | NichtErlaubt | NichtSchreibbar | Abgeschlossen | RechtFehlt`.
- `Ablagepfad` (Operation, pur) — prüft und normalisiert.
- `GeschuetzteOrte` (DTO mit Prüfung, pur) — die Orte aus der Startkonfiguration; `bool Erlaubt(Ablagepfad pfad)` über ganze Pfadteile.
- `IAblagedateisystem` (Ressource, Fake im Test) — vorhanden/Ordner, Verweise auflösen, Schreibprobe mit Zeitgrenze.
- `Einrichtungsstand` (Operation im Topic `Instanz`) — `Superadmin | Ablage | Abgeschlossen`, positives Ergebnis gemerkt.

### Änderungen an bestehenden Klassen

- `Einrichtungssperre`: Freigaben je Schritt; 409 `einrichtung.ablage-fehlt`.
- `InstanzInteractor` / `Instanzauskunft`: Wert `ablage`.
- `Instanzrecht`: `DarfAblageFestlegen`.
- `einrichtung.js`: dritter Zustand, Schritt 2 aktiv.
- Testsprache `SuperadminFestlegen` und alle Bausteine, die einen Superadmin anlegen: über die zentrale Hilfe „eine eingerichtete Instanz“.

### Bauhinweise für den entwickler

- **Erst zeichnen, dann bauen**: B0349 erst, wenn der gestalter Artboard D0002 Schritt 2 ergänzt hat (Feld, Hinweis „Ordner muss vorhanden und beschreibbar sein“, Grund je Code, „sendet“, Erfolg, Fall Anmeldung im Schritt `ablage`); Texte der Gründe kommen aus dem Artboard.
- **Test zuerst** je Bubble, in dieser Reihenfolge (Bauhinweis des architekt): `Ablagepfad` (Unit) → `GeschuetzteOrte` (Unit, `/srv/zertifikate-alt` als Positivkontrolle) → Migration und Repository mit Haken (Integration) → `IAblagedateisystem` auf Wegwerf-Ordnern (Integration) → `Ablageordner.FestlegenAsync` (Integration) → `Einrichtungsstand` und Instanzauskunft → Sperre und Endpunkt mit Protokollzeilen (Akzeptanz) → Oberfläche (Browser).
- **Testsprache „eingerichtete Instanz“ zentral und früh**: sobald die Sperre greift, werden alle Akzeptanztests mit Superadmin rot (heute 10 Dateien, gezählt); eine Hilfe legt Superadmin und Ablage auf einem Wegwerf-Ordner je Testinstanz an und räumt ihn auf; ein eigener Test belegt die Hilfe. `SuperadminFestlegenTests` erwartet nach dem Passwort `ablage` statt `abgeschlossen`.
- **Migrationsnummer** beim Bau: nächste freie auf dem Stand; `0008` ist an #10 vergeben.
- **Zeitgrenze** der Probe mit gestellter Uhr und gestelltem hängendem Dateisystem prüfen, nicht mit Wartezeit (Wanduhr ist kein Gate).
- **Positivkontrollen**: Protokollsuche findet ein gezielt gesetztes Markenwort; der 0500-Test schreibt im Nachbarordner erfolgreich.
- Prüfpunkte für den code-reviewer: Adapter dünn; kein Dateizugriff außerhalb `IAblagedateisystem`; kein Dateizugriff in einer Transaktion; Pfadvergleich nie per Zeichenkettenanfang.

## Tests

Nach Skill `test-pyramide` und der Regel „Interactor je Interaction, E2E nur für den Hot Path“: Pfadregeln und geschützte Orte sind pure Logik (Unit); Dateisystem, Repository und Interactor laufen gegen Wegwerf-Ordner und SQL Server (Integration, Treiber in-process); Festlegen, Abweisungen, Zugriff und Sperre gegen das echte Programm über den API-Treiber; ein Browser-Fall für Schritt 2 (Hot Path des ersten Starts).

**Kandidaten für Unit Tests:** `Ablagepfad`, `GeschuetzteOrte`, `Einrichtungsstand` (mit gestellten Einstiegen).
**Integration:** Migration und Repository (Wettlauf mit Haken), `IAblagedateisystem` (Verweis, Schleife, 0500, Datei, Zeitgrenze), `Ablageordner`.
**E2E:** API-Akzeptanz für die Kriterien 1, 2, 4, 5 und Teile von 3; Browser für Kriterium 6.

## Abhängigkeiten

- Abhängig von: R00003 Superadmin-Passwort festlegen (I0012 — Code auf `main`); R00005 Anmelden und abmelden (Sitzung, Herkunftsprüfung); ADR-0036, ADR-0010, ADR-0017, ADR-0033; Architektur A00086, A00016, A00021, A00022.
- Blockiert: I0009 Zustand von Datenbank und Ablageordner melden, I0027 Ablage überblicken, I0107 Anhänge hochladen, laden und entfernen.
- Ändert die Bedeutung eines Kriteriums von R00003: nach dem Passwort nennt `GET /api/instanz` künftig `einrichtung: "ablage"`, `abgeschlossen` erst nach dem Ordner (ADR-0036, Konsequenzen); „eingerichtete Instanz“ in R00006 ff. heißt künftig: beide Schritte erledigt.

## Offene Fragen

- Keine für den Bau. Entschieden (Director #13, 2026-12-01, nach Empfehlung): der Ordner ist in dieser Fassung nicht änderbar (Umzug über den Betrieb); kanbanE legt keinen fehlenden Ordner an.

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- Bestehende Instanzen mit Superadmin (Entwicklung, Demo `kanbanE_Demo`) stehen nach dem Ausrollen im Schritt `ablage`: der Superadmin meldet sich an und legt den Ordner einmal fest (Demo: unter `~/Projekte/Demos/kanbanE/`).
- LIESMICH (I0011): Ordner vorher anlegen und für den Benutzer des Programms beschreibbar machen; kanbanE nie mit Wurzelrechten betreiben.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser: Anhänge und Sicherung („Datenbank und Ablageordner“) brauchen einen festen Ort, und heute weiß die Instanz nicht, wo er ist. Wenn der Superadmin den Ordner im Schritt nach dem Passwort nennt und kanbanE ihn mit einer echten Schreibprobe prüft, dann steht in der Datenbank nur ein Ort, an dem alle späteren Dateizugriffe wirklich gelingen. Weil die Prüfung den aufgelösten Pfad gegen Zertifikats-, Log- und Systemordner hält, wird eine gekaperte Sitzung oder ein Versehen nicht zum Werkzeug, das neben dem CA-Schlüssel schreibt. Weil die Sperre bis zum Vermerk gilt und danach am Vermerk statt an der Erreichbarkeit hängt, darf jede spätere Interaction einen Ordner voraussetzen, und ein ausgehängter Datenträger legt den Betrieb trotzdem nicht lahm. Der Hebel liegt in der Einrichtung, weil sie der einzige Moment ist, in dem der Ort ohne vorhandene Dateien festgelegt werden kann.

## Missing-Docs

- Auflösen einer ganzen Verweiskette in .NET (`FileSystemInfo.ResolveLinkTarget(returnFinalTarget: true)`) samt Verhalten bei Schleifen und Verweisen in Elternordnern ist im Projekt nicht erprobt.

## Notizen

**Verworfene Alternativen** (aus ADR-0036, dort mit Begründung):
- Vermerk in der Konfigurationsdatei oder als Vorgabe daraus — widerspricht „legt der Superadmin fest“, zweiter ungeprüfter Weg.
- Weiche Sperre nur für Dateiwege — „der normale Betrieb beginnt“ würde falsch, jeder Dateiweg bräuchte den Fall „nie festgelegt“.
- Passwort und Ordner in einer Anfrage — ein falscher Pfad verhinderte das Passwort.
- Verweise abweisen bzw. ungeprüft lassen — sperrt übliche Aufbauten aus bzw. öffnet `zertifikate/`.
- Wegfall sperrt wieder bzw. verweigert den Start — ein ausgehängter Datenträger legte die Instanz lahm.

**Außerhalb dieses Slices:** Zustand des Ordners in `GET /api/instanz` (I0009, Feld `ablageordner`); Ordner ändern (eigene Interaction in D0004 nach I0107); API-Keys (I0028) — sobald es sie gibt, bekommt ein Key beim Festlegen 403.

**Umfang:** I0013: 10 Bubbles — 7 Standardmuster (2h), 3 unklar (2–4h): 20–26h, ungemessen (0 von 10 Werten belegt, Richtwerte).
