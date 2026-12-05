---
id: R00093
status: Neu
datum: 2026-12-05
---

# R00093: Eine Seite „Benutzer“ — alle Personen mit Art und Anmeldung, Anmeldeangaben nur für den Superadmin

## Beschreibung

Jeder angemeldete Benutzer findet alle, die in der Instanz mitarbeiten — Menschen mit Anmeldung, Menschen ohne Anmeldung und Agenten —, auf einer Seite „Benutzer“ im Kontomenü. Die Liste zeigt je Zeile Name, Kürzel, Art und Anmeldung und lässt sich nach „Mit Anmeldung“, „Ohne Anmeldung“, „Agenten“ und „Stillgelegte“ eingrenzen. Der Superadmin sieht in derselben Liste zusätzlich Anmeldename, Zustand und Anlegedatum jeder Anmeldung und findet eine Person auch über ihren Anmeldenamen; niemand sonst sieht diese Angaben.

Die Anforderung setzt die Betreiber-Entscheidung vom 2026-12-05 (Karte #238, ADR-0057 Variante A) für das Lesen um: eine Seite statt „Personen“ und „Einstellungen der Instanz › Benutzer“, **das Datenmodell bleibt, keine Migration**. Verwalten und Anlegen auf der gemeinsamen Seite sowie das Ende der alten Benutzerverwaltung regelt R00094.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 2 (Benutzer mit Rechten, ein Superadmin für die Instanz), Leitplanke 3 (Oberfläche spricht nur über die REST-API) und 6 (Mensch und Agent gleichberechtigt). Kein Widerspruch zur Vision.

### Domänenbezug
- [Person](../Dokumentation/Domaenenwissen/D00040-person.md)
- [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md) — Achtung: das Glossar meint den Anmeldezugang; die Seite „Benutzer“ führt alle Personen (offene Frage an den fachspezialist)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)
- [Anmeldename](../Dokumentation/Domaenenwissen/D00014-anmeldename.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)

## User Stories

„Die sechs Personen“ heißt in allen Stories: eine eingerichtete Instanz mit `sa` „Superadmin“ (Anmeldename `superadmin`), `mi` „Mira Imhof“ (`mira`, kein Superadmin), `jb` „Jonas Bauer“ (`jbauer`, muss sein Passwort ändern), dem Menschen ohne Anmeldung `pk` „Paula Koch“, dem Agenten `entw` „Entwickler“ und `al` „Alma Lind“ (`alind`), deren Benutzer der Superadmin gelöscht hat (ihre Person ist dadurch stillgelegt). Alle entstehen über die Anwendung (Benutzer anlegen, Person anlegen, Benutzer löschen).

### US-1

**Mira findet alle, die mitarbeiten, an einem Ort**

Als Mitarbeiterin `mi`, die wissen will, ob „Paula Koch“ sich selbst anmelden kann oder nur abgebildet ist, möchte ich alle Menschen und Agenten auf einer Seite „Benutzer“ mit ihrer Art und ihrer Anmeldung sehen, damit ich nicht zwischen zwei Seiten suchen muss.

**Szenario: Liste und Filter**
- **Gegeben** die sechs Personen
- **Wenn** `mi` im Kontomenü „Benutzer“ wählt
- **Dann** zeigt die Seite alle sechs mit Name, Kürzel, Art und Anmeldung: „mit“ bei `sa`, `mi`, `jb`; „ohne“ bei `pk`; „gelöscht“ bei `al`; keine bei `entw`
- **Und** „Mit Anmeldung“ zeigt 3 Zeilen, „Ohne Anmeldung“ 1, „Agenten“ 1, „Stillgelegte“ 1 (6 = 3 + 1 + 1 + 1)

**Szenario: Altes Lesezeichen**
- **Gegeben** `mi` hat das Lesezeichen `#/personen?art=agent`
- **Wenn** sie es öffnet
- **Dann** zeigt kanbanE die Seite „Benutzer“ mit dem Filter „Agenten“ und „Entwickler“

### US-2

**Der Superadmin sieht die Anmeldung in derselben Liste**

Als Superadmin, der prüfen will, wer noch sein Passwort ändern muss, möchte ich in der Liste je Anmeldung Anmeldename, Zustand und Anlegedatum sehen und nach dem Anmeldenamen suchen, damit ich dafür nicht in die Einstellungen der Instanz wechseln muss.

**Szenario: Angaben und Suche**
- **Gegeben** die sechs Personen; ich bin als Superadmin angemeldet
- **Wenn** ich die Seite „Benutzer“ öffne
- **Dann** tragen `sa`, `mi`, `jb` und `al` Anmeldename, Zustand („aktiv“, „aktiv“, „muss Passwort ändern“, „gelöscht“) und Anlegedatum; `pk` und `entw` tragen keine
- **Und** der Suchtext „jbauer“ lässt nur „Jonas Bauer“ übrig

### US-3

**Andere sehen keine Anmeldeangaben**

Als Mitarbeiterin `mi` (oder als Agent mit einem Key) darf ich keinen Anmeldenamen erfahren, damit niemand Anmeldenamen sammeln kann, um Passwörter zu erraten.

**Szenario: Nicht-Superadmin sucht nach einem Anmeldenamen**
- **Gegeben** die sechs Personen; `mi` ist angemeldet
- **Wenn** sie die Seite „Benutzer“ öffnet und „jbauer“ sucht
- **Dann** steht in keiner Zeile ein Anmeldename, ein Zustand der Anmeldung oder ein Anlegedatum, und die Suche zeigt „keine Personen gefunden“
- **Und** dasselbe gilt für einen Key von `mi` und für einen Key des Superadmin

## Funktionale Anforderungen

- Die Seite liegt unter `#/benutzer`; das Kontomenü trägt genau einen Eintrag „Benutzer“ (bisher „Personen“) für jeden Angemeldeten.
- Je Zeile: Name, Kürzel, Art (Mensch, Agent), Anmeldung („mit“ = Mensch mit offener Anmeldung, „ohne“ = Mensch ohne Anmeldung, „gelöscht“ = Benutzer gelöscht, Agent ohne Wert), Zustand „stillgelegt“ wie bisher.
- Filter „Alle“, „Mit Anmeldung“, „Ohne Anmeldung“, „Agenten“, „Stillgelegte“; Stillgelegte stehen nur unter „Stillgelegte“, jede Person in genau einem der vier Filter. Der Filter wird am Server angewendet (Seiten und `gesamt` stimmen).
- Filter, Suchtext und Seite stehen in der Adresse; `#/personen…` leitet auf `#/benutzer…` um (`art=agent` → Filter „Agenten“, `art=human` → „Alle“).
- Alle Aktionen der bisherigen Seite „Personen“ (Person anlegen, Kürzel ändern, Stilllegen, Zurückholen) stehen auf der neuen Seite unverändert.
- `GET /api/personen` liefert dem Superadmin mit Sitzung je Eintrag mit Benutzer zusätzlich `anmeldung` mit genau `anmeldename`, `zustand` (`aktiv`, `muss-passwort-aendern`, `geloescht`), `angelegtAm` und `istSuperadmin`; sonst fehlt das Feld (nicht `null`). Für den Superadmin mit Sitzung trifft der Suchtext auch den Anmeldenamen.
- `GET /api/benutzer` und `GET /api/benutzer-suche` bleiben unverändert.

## Nicht-funktionale Anforderungen

- Sicherheit: neue Zugriffsgrenze an einem für alle offenen Weg — Anmeldeangaben nur für den Superadmin mit Sitzung, fail-closed bei unbekanntem Zugang; Suche über den Anmeldenamen nur für ihn (sonst Existenzorakel). security-reviewer prüft.
- Arbeit begrenzt: das Lesen einer Seite kostet höchstens drei Abfragen, unabhängig von der Seitengröße (gezählt am Lesepunkt, keine Wanduhr).
- Protokoll: `personen.gelesen` nennt Filter und Zahlen, nie Suchtext, Name oder Anmeldename (Leitplanke 11).
- Darstellung: Tastatur, hell und dunkel, 360 und 320 px ohne waagerechtes Scrollen; Wortlaute aus dem Artboard D0015, Abschnitt „Benutzer“.

## Akzeptanzkriterien

In Klammern die vorgeschlagene Testebene; die endgültige nennt der entwickler. Heute rot: Seite, Filter und Feld gibt es nicht.

### Liste für jeden Angemeldeten (I0232)
- [ ] **K1** Gegeben die sechs Personen, wenn `mi` die Liste liest, dann stehen alle sechs mit Art und Anmeldung wie in US-1 da, und „Mit Anmeldung“, „Ohne Anmeldung“, „Agenten“, „Stillgelegte“ ergeben 3, 1, 1 und 1 Personen (6 = 3 + 1 + 1 + 1), je mit passender Gesamtzahl. (Integration über `PersonenLesen` gegen SQL Server; Akzeptanztest über den API-Treiber)
- [ ] **K2** Gegeben eine eingerichtete Instanz, wenn ohne Anmeldung gelesen wird, dann kommt 401; ein unbekannter Filter ergibt 400 `lesen.filter-ungueltig`, ohne dass die Datenbank liest. (API)
- [ ] **K3** Gegeben die sechs Personen, wenn `mi` im Kontomenü „Benutzer“ wählt, den Filter „Agenten“ und den Suchtext „ent“ setzt und neu lädt, dann steht dieselbe Ansicht mit „Entwickler“ da; das Lesezeichen `#/personen?art=agent` führt auf dieselbe Seite mit Filter „Agenten“. (Browser)
- [ ] **K4** Gegeben die neue Seite, wenn `mi` einen Agenten anlegt und stilllegt und der Superadmin ein Kürzel ändert, dann verhalten sich diese Aktionen wie bisher auf der Seite „Personen“ (die Tests von R00038, R00052, R00054, R00085 laufen auf der neuen Seite grün). (Browser, Bestand)

### Anmeldeangaben nur für den Superadmin (I0233)
- [ ] **K5** Gegeben die sechs Personen, wenn der Superadmin mit Sitzung liest, dann tragen `sa`, `mi`, `jb`, `al` Anmeldename, Zustand („aktiv“, „aktiv“, „muss Passwort ändern“, „gelöscht“), Anlegedatum und das Merkmal Superadmin (nur `sa`), und `pk`, `entw` tragen keine. (Akzeptanztest über den API-Treiber)
- [ ] **K6** Gegeben die sechs Personen, wenn anonym, als `mi` mit Sitzung, als `mi` mit Key und als Superadmin mit Key gelesen wird, dann steht in keiner der sechs Zeilen eine Anmeldeangabe — abgetastet je Feld über alle vier Zugänge, Positivkontrolle K5. (Akzeptanztest, Matrix)
- [ ] **K7** Gegeben die sechs Personen, wenn „jbauer“ gesucht wird, dann findet der Superadmin mit Sitzung „Jonas Bauer“ (Gesamtzahl 1) und jeder andere Zugang niemanden (Gesamtzahl 0); „bauer“ findet „Jonas Bauer“ für alle. (Integration gegen SQL Server; API)
- [ ] **K8** Gegeben die sechs Personen, wenn der Superadmin die Seite öffnet, dann sieht er Anmeldename, Zustand und Anlegedatum in den vier Zeilen mit Benutzer; `mi` sieht diese Spalten nicht, auch nicht leer. (Browser)

## Betroffene Verzeichnisstruktur
- Lesen und Filter: `Source/KanbanE.BL/Personen/Verzeichnis/` (Form, Repository); Lese-Integration mit Anmeldeangaben im Topic `Source/KanbanE.BL/Benutzerverwaltung/`.
- Adapter: `Source/KanbanE.Web/Personen/Personenendpunkt.cs`; Oberfläche `Source/KanbanE.Web/wwwroot/` (neue Seite aus `personen.js`, `index.html`, Routing in `seite.js`).
- Tests: `KanbanE.BL.IntegrationTests/Personen/`, `…/Benutzerverwaltung/`, `KanbanE.AcceptanceTests/Testfaelle/Personen/`.

## Technische Überlegungen

### Ablauf
1. **Lesen** (`GET /api/personen?filter=…&q=…&seite=…&proSeite=…`)
   - 1.1 Form prüfen (Filter neu, `art` bleibt für Bestandsclients; beides zusammen ist 400)
   - 1.2 Zugang bestimmen: Superadmin mit Sitzung oder nicht
   - 1.3 Seite lesen (Filter, Suchtext; Anmeldename nur bei 1.2 = Superadmin) — Seite + Gesamt
   - 1.4 nur bei Superadmin mit Sitzung: Anmeldungen der Seite per PersonId in einer Abfrage
   - 1.5 Antwort: Einträge, `anmeldung` nur bei 1.4
2. **Seite** `#/benutzer`: Rechte aus `GET /api/wer`, Spalten des Superadmin nur, wenn die Antwort `anmeldung` trägt.

### Grobentwurf (Vorplanung, Entscheidung des entwickler)
**Wichtige Einstiegsstellen:** `Personenendpunkt.LiesListeAsync`; Filter-Konstante in `PersonenverzeichnisRepository`; Kontomenü in `index.html`.
- `Personenfilter` (Wertetyp) — Alle, MitAnmeldung, OhneAnmeldung, Agenten, Stillgelegte
- `Anmeldungen` (benannte Collection, je PersonId) — Anmeldeangaben einer Seite
- `BenutzerseiteLesen` (Interactor im Topic `Benutzerverwaltung`, Integration) — ruft `PersonenLesen` und, nur für den Superadmin mit Sitzung, die Anmeldungen
  - `Task<Personenleseergebnis> AusfuehrenAsync(AngemeldeterBenutzer aufrufer, Personenlistenrohform form, CancellationToken ct)`

### Vorplanung der Bubbles (WBS)
- I0232: B0905 Filter der Seite lesen · B0906 Liste nach Anmeldung und Zustand eingrenzen · B0907 `GET /api/personen` nimmt den Filter · B0908 Seite `#/benutzer` · B0909 Kontomenü und Weiterleitung · B0910 Testfälle
- I0233: B0911 Anmeldungen einer Seite lesen · B0912 Anmeldung nach Aufrufer zuschneiden · B0913 Suchtext trifft den Anmeldenamen nur für den Superadmin · B0914 Lese-Integration und Endpunkt · B0915 Spalten des Superadmin · B0916 Matrix je Feld

Artboard: `Dokumentation/Wireframes/D0015.dc.html`, neuer Abschnitt „Benutzer“ (gestalter, vor B0908): Liste mit Art und Anmeldung, Filterleiste, Sicht `mi` und Sicht Superadmin, Leer-, Lade- und Fehlerzustand, 360/320 px.

### Änderungen an bestehenden Klassen
- `PersonenverzeichnisRepository`: Filter um Anmeldung und Zustand; Anmeldename im Suchtext nur auf Anforderung.
- `Personenlistenantwort.Eintrag`: optionales `anmeldung` (fehlt bei null).
- `personen.js`: zieht auf `#/benutzer`, Spalten Art und Anmeldung, Filterleiste.

## Tests
- **Unit:** Formregel des Filters (B0905), Zuschnitt nach Zugang (B0912) — pure Logik.
- **Integration:** K1, K7 gegen SQL Server über den Interactor; Abfragezähler bei 1, 40, 100 je Seite.
- **API:** K2, K5, K6 (Matrix je Feld × Zugang) über den API-Treiber.
- **Browser (Browser-Eigenes, kein Hot Path):** K3 (Adresse, Neuladen, Weiterleitung), K4 (Bestand), K8 (Spalten je Sicht, Markup).

## Abhängigkeiten
- Abhängig von: R00038 Personen im Browser (I0190, grün), R00054 Person stilllegen (I0134, grün), R00035 Benutzer auflisten (I0185, grün).
- Blockiert: R00094 (I0234 braucht I0233; I0235 braucht I0232); Karte #199 „Anmeldung einrichten“ (I0206 auf `karte/199`) wird nach I0232 als Zeilenaktion dieser Seite gebaut.

## Offene Fragen
- Filter zerlegen die Menge (Stillgelegte nur unter „Stillgelegte“)? Empfehlung: ja. Frage an den product-owner; bis zur Antwort gilt die Empfehlung.
- Spalte „Anmeldung“ beim Agenten leer, beim gelöschten Benutzer „gelöscht“? Empfehlung: ja; ab #200 kommt „entzogen“ dazu. Frage an den product-owner.
- Key des Superadmin ohne Anmeldeangaben? Empfehlung: ja, wie `GET /api/benutzer` heute nur mit Sitzung. Frage an den product-owner.
- Zahl der Boards und Keys je Benutzer (ADR-0057 Festlegung 2)? Empfehlung: nicht in dieser Anforderung, die heutige Benutzerliste zeigt sie auch nicht; auf Wunsch eigene Ausbaustufe. Frage an den product-owner.
- Begriff „Benutzer“ im Glossar (D00042 = Anmeldezugang) gegen die Seite „Benutzer“ (alle Personen). Frage an den fachspezialist.

## Manuelle Vorbereitungstätigkeiten
- Artboard D0015, Abschnitt „Benutzer“ (gestalter).

## Manuelle Nachbereitungstätigkeiten
- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser war der Test von #194: der Betreiber suchte Personen unter „Einstellungen der Instanz“ und fand sie nicht, weil Personen im Kontomenü und Benutzer in den Einstellungen zwei Seiten sind, obwohl eine Person mit Anmeldung im Modell schon ein Benutzer ist. Wenn alle Personen auf einer Seite „Benutzer“ mit der Spalte „Anmeldung“ stehen, dann findet jeder Mensch und Agent dort, wo er ihn sucht, und erkennt an einer Spalte, ob jemand sich anmelden kann. Weil der Superadmin auf derselben Seite die Anmeldeangaben sieht, entfällt sein zweiter Ort zum Nachsehen; damit kann R00094 die Verwaltung dorthin ziehen und die alte Seite entfernen. Der Hebel ist das Lesen, nicht das Schema: das Modell trägt die Lesart schon (ADR-0057), eine Migration brächte dem Betreiber nichts Sichtbares mehr.

## Missing-Docs
- Glossar: Lesart „Seite Benutzer“ gegen D00042 „Benutzer“ (Anmeldezugang).

## Notizen
- Verworfene Alternativen (ADR-0057): C Querverweis (Ursache bleibt), B Tabellen verschmelzen (20–30 Slices, Bruch der API), D Umbenennen im Schema (kein Verhaltensgewinn).
- Schnitt: Liste für alle (I0232) und Angaben des Superadmin (I0233) sind zwei Slices nach Rolle; I0233 öffnet die Zugriffsgrenze und kann getrennt geprüft werden.
- Umfang (gezählt, `/planung zaehlen`): I0232 6 Bubbles (4 Standard, 2 unklar), I0233 6 Bubbles (4 Standard, 2 unklar) — 12 Bubbles; mit dem Richtwert 2 h je Standard- und 2–4 h je unklarer Bubble 24–32 h (8 × 2 + 4 × 2 bis 8 × 2 + 4 × 4); der Richtwert ist ungemessen.
