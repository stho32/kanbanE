# ADR-0088: Eingeladen heißt nur sehen — jeder Schreibweg nennt seine Wirkung als Pflichtangabe, der Start verweigert Wege ohne sie, ein Allquantor-Test fährt jeden Board- und Aufgabenweg als Eingeladener mit Sitzung und mit Key; die Rechte bleiben je Interactor unter der Sperre

**Status**: Akzeptiert — Fragen an den PO unten mit Empfehlung (ohne Antwort gilt die Empfehlung)
**Datum**: 2026-12-12
**Entscheider**: Claude (autonom, architekt, Karte #89 I0089, Lauf 89-architekt-1)
**Kontext-Anforderung**: — (WBS I0089 Eingeladen heißt nur sehen, Fertig-Kriterium: „bietet die Oberfläche keine Aktion zum Ändern an, und jeder schreibende API-Aufruf seines Keys auf dieses Board bekommt 403“; Vision Leitplanken 3, 6, 11, 12; Auftrag Abschnitt „Rechte“)
**Erprobt durch**: — (Bestand per Lesen belegt; die Entscheidung ist je Test prüfbar, keine Annahme braucht eine Wegwerf-Probe)
**Ergänzt**: ADR-0007 (Rechteprüfung an einer Stelle: hier die Durchsetzung „Test je Route“ eingelöst), ADR-0064 (Zugangsgrenze: dieselbe Bauart für die Wirkung), ADR-0046 (Rechte nur mit Sitzung, Recht unter der Sperre), ADR-0048 Entscheidung 8-A (Aufgabenrecht über alle Boards der Aufgabe)

## Kontext

**Bestand (Code im Zweig `karte/89` = `main` 8475fe4e, gelesen 2026-12-12; ADR-Nummern über `main` und alle `karte/*`: höchste 0087 in `karte/82`, A-Nummern: höchste A00142 in `karte/82`)**:

- **Die Frage „darf dieser Benutzer hier schreiben“ entscheidet je Interactor, nicht zentral.** `Anmeldepflicht`/`Wegtransformer` setzen zentral nur die **Zugangsgrenze** (anonym | auch-key | sitzung, ADR-0064: Vorgabe Sitzung, ein vergessener Weg ist zu). Das Boardrecht liest jeder Interactor selbst über `RechteRepository.Darf(…)` innerhalb seiner Transaktion unter der Sperre (X00002, A00015; Fundstellen im Inventar von A00143). Es gibt keinen Baustein, der alle Schreibwege kennt.
- **Inventar**: 66 `MapPost/MapPut/MapDelete/MapPatch` in `KanbanE.Web`, dazu der Fangweg `/api/{**rest}` (`Wegliste` kennt sie zur Laufzeit mit `methode`, `pfad`, `zugangsgrenze`). Davon wirken 13 auf ein Board über den Slug, 1 (`POST /api/aufgaben`) auf ein Board im Körper, 16 auf eine Aufgabe über die Guid, 25 auf die Instanz (`Instanzrecht`, meist Superadmin **und** Sitzung), 5 auf eigene Daten, 3 sind offen für jeden Angemeldeten und 3 laufen vor der Anmeldung. 21 Schreibwege nehmen einen Key (`FalscheMethode.Keys.cs`, feste Liste). Die vollständige Tabelle mit Rechteprüfung je Weg steht in [A00143](../Architektur/A00143-wirkung-der-schreibwege.md).
- **Befund Server**: jeder der 30 Board- und Aufgabenwege prüft heute mindestens `bearbeiten` (Board: `RechteRepository.Darf(…, Bearbeiten|Administrator)`; Aufgabe: `Bearbeitungsrecht.Gilt` über `Aenderungsentscheidung`, Nachtrag `Nachtragsrecht`) und antwortet 403 `recht.fehlt` (Ausgänge `OhneBearbeitungsrecht`, `KeinRecht`, `RechtFehlt`). **Eine Lücke ist im Code nicht zu finden — aber sie ist auch nirgends bewiesen**: es gibt je Interactor einzelne Eingeladener-Tests (Auswahl: `RechtSetzenTests`, `KarteBewegenTests`, `AufgabeAnlegenTests`, `TeilaufgabeAusgliedernRechteTests`, `BoardInfoApiTests`, Signal-, Zuständigen- und Herkunftswelten), aber keinen, der alle Wege abtastet. X00002 nennt den „Test je Route mit Board-Bezug“ als Durchsetzung (Makro); er ist nicht gebaut.
- **Ein Key erbt die Rechte des Eigentümers** (ADR-0042, ADR-0064; `AngemeldeterBenutzer` gleicher Form); seine Eingeladenen-Wirkung ist also dieselbe Frage wie bei der Sitzung — plus die Zugangsgrenze: ein Sitzungsweg antwortet dem Key mit 403 `anmeldung.sitzung-erforderlich`.
- **Befund Oberfläche** (Code gelesen: `board-sicht.js`, `karte-ziehen.js`, `spalten-menue.js`, `info-bereich.js`, `board-allgemein.js`, `board-spalten.js`, `board-rechte.js`, `board-anlegen.js`, `aufgabe-felder|kommentare|zustaendige|signale|herkunft|fortschritt|teilaufgaben|neu.js`): „Neue Aufgabe“ und „+“ je Spalte `hidden` bei `recht === "eingeladen"`; Karten tragen für Eingeladene kein `data-aufgabe` und sind nicht ziehbar; Spaltenmenü ist leer; Info-Bearbeiten, Duplizieren-Knopf und Rechte-Link folgen der Stufe; die Einrichten-Seiten (Allgemein, Spalten, Rechte) sperren bei `recht !== "administrator"`; das Aufgabenfenster schaltet alle Abschnitte über `aufgabe.darfBearbeiten` aus der Leseantwort. **Kein Weg gefunden, auf dem ein Eingeladener eine Änderung angeboten bekommt** — belegt nur durch Lesen, nicht durch Abtastung. Ein globales `[hidden]{display:none !important}` steht in `einrichtung.css` (Zeile 2), wirkt über den einen Seiteneinstieg `index.html` auf alle Sichten; ohne diese Regel würde `.btn{display:inline-flex}` jedes `hidden` an Knöpfen überstimmen.
- Drei Schreibwege mit anderer Wirkung als „Board“ stehen einem Eingeladenen offen und sind **nicht** „auf dieses Board“: `POST /api/boards/{slug}/benutzt` (eigene Nutzungsmarke), `PATCH /api/wer/vorlieben` (eigene Vorlieben), `POST /api/boards` (neues eigenes Board), und — ohne Boardbezug, ohne Superadmin-Schloss — `POST /api/personen` (Agent oder Mensch ohne Konto anlegen) sowie `PUT /api/personen/{kuerzel}/zustand` (Agenten stilllegen, mit Sitzung; Menschen nur Superadmin). Siehe Frage 1.

**Qualitätsszenarien, die den Schnitt treiben**:

1. **Neuer Weg vergessen** — Ein Entwickler fügt einen Schreibweg mit Boardbezug hinzu und vergisst das Recht: der Start der Anwendung (und damit jeder Test) verweigert den Weg, bis er seine Wirkung nennt; der Allquantor-Test wird für ihn rot, wenn die Prüfung fehlt. Maß: 0 Schreibwege ohne Wirkungsangabe; 0 Board-/Aufgabenwege, auf denen ein Eingeladener nicht 403 bekommt.
2. **Eingeladener schreibt nie** — `jb` ist auf „Entwicklung“ nur eingeladen: über Sitzung und über seinen Key bekommt jeder Board- und Aufgabenweg 403, und Ereigniszähler und Aufgabenstand sind danach unverändert. Maß: 100 % der Wege der Tabelle, je Weg eine Zeile Sitzung und, wo der Weg Keys annimmt, eine Zeile Key.
3. **Entzug wirkt sofort** (ADR-0046) — wird `jb` von „bearbeiten“ auf „eingeladen“ herabgestuft, bekommt sein nächster Aufruf 403, ohne Zwischenspeicher. Das verbietet, das Recht vor dem Interactor zu lesen und mitzuführen.
4. **Prüfbare Abdeckung** — Wer wissen will, was ein Eingeladener darf, liest eine Spalte der API-Beschreibung (`wirkung`), nicht 30 Interactors.

## Optionen

### Variante A — Zentral in der Web-Pipeline: Metadatum `NurAb(Stufe)` und ein Filter löst Board bzw. Aufgabe auf und prüft das Recht vor dem Endpunkt

| | |
|---|---|
| Stärke | ein vergessener Weg ist zu (Vorgabe ohne Metadatum = Ablehnung); eine Stelle |
| Schwäche | `KanbanE.Web` löst Board und Aufgabe auf und liest Rechte (Datenzugriff im Adapter: verstößt gegen die Adapter-Dünne, X00002, R2/R4 aus A00008); das Recht wird **vor** der Sperre gelesen, die Interactors lesen es unter der Sperre noch einmal (ADR-0046 Wettlauf) — also doppelt, oder die Sperre wandert in den Filter; die Aufgabenregel (bearbeiten auf mindestens einem Board, Nachtrag Administrator, Ausgliedern prüft Quelle **und** Zielboard) ist Fachlichkeit, die der Filter nachbilden müsste |

### Variante B — Rechte bleiben je Interactor; jeder Schreibweg **nennt** seine Wirkung als Pflichtangabe (Metadatum, sichtbar in der API-Beschreibung); der Start verweigert Wege ohne sie; ein Allquantor-Test fährt die Wirkungstabelle gegen die echten Antworten

| | |
|---|---|
| Stärke | kein Umbau der Interactors; Rechte bleiben unter der Sperre (Szenario 3); „vergessen“ scheitert beim Start, nicht erst im Review; die Wirkung wird Dokumentation (Szenario 4); Vorbild ADR-0064 (`zugangsgrenze`) und `PruefeHandlersignaturen` (Start verweigert) |
| Schwäche | die Angabe ist eine **Deklaration**: sagt ein Entwickler `eigen`, obwohl der Weg ein Board ändert, entgeht er dem Test. Gegenmittel: feste Listen für `eigen`/`offen`/`anonym` im Test (jede Änderung ein sichtbarer Diff, wie `FalscheMethode.Keys.cs`) und eine Heuristik, dass ein Weg mit `{slug}` oder `{guid}` im Pfad nie `eigen`, `offen` oder `anonym` sein darf (Ausnahme `benutzt`) |

### Variante C — Ein gemeinsamer Zugangsbaustein in der Fachlogik (`Boardzugang.PruefeAsync(benutzer, slug, Mindeststufe)`, Vorbild `Boardeinstellungszugang` aus `karte/77`), alle Board-Schreiber gehen hindurch, ein Architekturtest verbietet `RechteRepository.Darf` außerhalb

| | |
|---|---|
| Stärke | die Frage und die Sperre an einer Stelle; spart den zehnfachen Aufruf |
| Schwäche | Umbau von rund zehn Interactors für einen unbewiesenen Gewinn (der Code ist heute dicht, siehe Befund); die Aufgabenwege passen nicht in die Form (Recht über mehrere Boards); der Architekturtest ist eine Textsuche, die ein Entwickler umgeht, ohne es zu merken — er beweist nicht, dass ein Weg das Recht prüft, nur dass er nicht direkt fragt; für die Einstellungen ist C bereits unterwegs (`karte/77`, Sperrfolge) und bleibt dort |

### Variante D — Zeilenschutz in der Datenbank (Row-Level-Security oder Trigger auf Board-Tabellen mit `SESSION_CONTEXT` des Benutzers)

| | |
|---|---|
| Stärke | nicht umgehbar durch einen vergessenen Weg; Tiefenverteidigung |
| Schwäche | jede Verbindung müsste den Benutzer in den Kontext setzen (Schreibwege des Systems ohne Benutzer: Migrationen, Ereignisse, Nutzung); die Regeln „mindestens ein Board“, Agent/Person und Nachtrag sind nicht als Prädikat auf einer Tabelle auszudrücken; ein zweiter Ort für dieselbe Regel (Vision Leitplanke 12: eine Wahrheit); die Testumgebung (Datenbankvorlage, A00075) müsste den Kontext liefern |

## Entscheidung

**Gewählt: Variante B.** Wo das Recht entschieden wird, ändert sich nichts; was sich ändert, ist, dass die Menge der Schreibwege und ihre Wirkung **bekannt, pflichtig und geprüft** sind. Die Schwäche (Deklaration) nehme ich bewusst in Kauf, weil sie billig eingegrenzt ist: die Menge der Wege, die den Test verlassen dürfen, ist eine feste, kurze Liste mit Begründung. Variante A scheitert an der Sperre (Szenario 3), C an Kosten gegen Nutzen, D an der Wahrheit der Regel; C bleibt für die Boardeinstellungen, wo es schon gebaut wird.

**Festlegungen**

1. **Wirkung als Wegmetadatum.** Jeder Weg mit einer anderen Methode als `GET` (und `HEAD`/`OPTIONS`) trägt genau eine Angabe: `board` (Slug im Pfad oder `board` im Körper), `aufgabe` (Guid im Pfad), `instanz` (Superadmin-Recht nach `Instanzrecht`, auch wenn der Pfad einen Slug trägt), `eigen` (nur Daten des Aufrufers), `offen` (jeder Angemeldete, ohne Boardbezug) oder `anonym` (vor der Anmeldung). `board` und `aufgabe` nennen zusätzlich die **Mindeststufe** (`bearbeiten`, `administrator`; bei einem Weg mit zwei Stufen — Bewegen mit Nachtrag, Kommentar mit Nachtrag — die niedrigste, die Nachtragsstufe als Zusatz). Die Form folgt `.AuchMitKey()` (`Wegmetadaten`, ein Aufruf je Weg).
2. **Der Start verweigert** einen Weg mit Schreibmethode ohne Wirkung (`StartVerweigertException`, Muster `Wegmetadaten.PruefeHandlersignaturen`); der Fangweg und die Dateiausgabe sind ausgenommen (positiv geprüft, eine Zeile Positivkontrolle).
3. **Die Beschreibung zeigt sie**: Feld `wirkung` (mit `mindeststufe`) je Weg in `GET /api/endpunkte` und Spalte „Wirkung“ in der Beschreibungsseite, neben `zugangsgrenze` (A00111). Ein Agent liest dort, welche Wege ihm ein Eingeladener-Key verschlossen sind.
4. **Allquantor-Test „Eingeladener“** (Acceptance, Treiber über die echte HTTP-Grenze): Welt mit `jb` (nur eingeladen auf „Entwicklung“, mit einem Key), `mi` (Administratorin) und einer Aufgabe auf „Entwicklung“. Die Menge ist **`GET /api/endpunkte` gefiltert auf Schreibmethoden**, nicht eine Liste im Test. Je Weg mit Wirkung `board` oder `aufgabe`: Anfrage mit gültigem Körper aus der Beschreibung als `jb` mit Sitzung ⇒ 403 `recht.fehlt` (Sitzungswege auch mit Key ⇒ 403 `anmeldung.sitzung-erforderlich`; Key-Wege mit Key ⇒ 403 `recht.fehlt`); **Positivkontrolle** je Weg: dieselbe Anfrage als `mi` ist nie 403; **Zustand unverändert**: Ereigniszähler und Aufgabenstand (Version) von „Entwicklung“ vor und nach der Folge sind gleich. Wirkung `instanz`: `jb` ⇒ 403 (kein Superadmin). Wirkung `eigen`, `offen`, `anonym`: **feste Liste** (Abschnitt „Feste Listen“ in A00143), jeder Neuzugang bricht den Test.
5. **Kontrollfall gemischt** (ADR-0048 Entscheidung 8-A): `jb` ist auf Board E eingeladen, auf Board B bearbeiten, die Aufgabe steht auf beiden — Aufgabenwege sind **erlaubt**; der Test hält das als dokumentierte Ausnahme fest (damit eine „Verschärfung“ nicht still passiert), die Entscheidung gehört dem PO (Frage 2).
6. **Oberfläche**: kein neues Element, kein Artboard. Beleg per Browser-Abtastung („Klickabtastung als Eingeladener“, Abschnitt Durchsetzung): in jeder Sicht, die ein Eingeladener erreicht (Board, Aufgabenfenster mit allen Abschnitten, Boardübersicht, Einrichten-Adressen per URL, Rechte-Adresse, Archiv), wird jedes **sichtbare** (`checkVisibility()`, nicht das Attribut `hidden`) Bedienelement einmal bedient oder mit Tastatur erreicht; Netzaufruf mit Schreibmethode außer `benutzt`, `vorlieben`, `sitzung` ist ein Fehler, und kein Element mit Schreibwirkung ist sichtbar oder aktivierbar. Die Quelle der Elemente ist die Sicht, nicht eine Liste im Test.
7. **Stufenraster als zweite Stufe** (nicht Teil des Fertig-Kriteriums): dieselbe Tabelle gegen `bearbeiten` (alle Wege mit Mindeststufe `administrator` ⇒ 403). Die Spalte `mindeststufe` ist dafür schon da; die Umsetzung hängt als eigene Interaction an I0089 (Vorschlag unten).

## Konsequenzen

**Positiv:**
- Ein neuer Schreibweg ohne Wirkung startet nicht; ein neuer Boardweg ohne Rechteprüfung macht den Allquantor-Test rot — ohne Review als einzige Linie.
- X00002 bekommt seine Durchsetzung („Test je Route mit Board-Bezug“) als Test, der die Menge aus der Beschreibung zieht und nicht pflegt.
- Die Wirkung wird für Agenten und Reviewer lesbar (`GET /api/endpunkte`).
- Kein Eingriff in die Sperrfolge und kein neuer Zyklus; Recht bleibt unter der Sperre (ADR-0046).

**Negativ / in Kauf zu nehmen:**
- Rund 66 Zeilen Metadatum an den Endpunkten (mechanisch) und ein Feld im Dokument; die Angabe kann falsch sein (Deklaration) — eingegrenzt durch feste Listen und die Pfadheuristik, nicht ausgeschlossen.
- Der Test braucht für jeden Weg einen gültigen Körper; fehlt er, ist der Fall rot (Weg nicht fahrbar), nie still grün — gewollt, aber eine Pflegekosten-Quelle (Körper aus dem Beschreibungsschema erzeugen, Muster `Fuellzeichenwelt`/`Koerper`).
- Wege auf anderen Zweigen (`karte/77` Klassen, `/78` Anwendungen, `/79` Termine, `/80` und `/81` Berichte, `/82` Transkripte) tragen die Angabe erst nach ihrem Merge nach; wer zuerst merged, nimmt sie auf (Hinweis an den Director, siehe Vorschläge).
- GET-Wege mit Schreibwirkung sind **nicht** erfasst (heute keiner bekannt: `benutzt` ist POST, die letzte Nutzung eines Keys schreibt `Schluesselaufloesung`, nicht Board); ein Wächter „GET ändert Boardzähler nicht“ bleibt Sollte.

**Durchsetzung (Makro, X00002):** der Start (Pflichtangabe), der Allquantor-Test (Rechte), die feste Liste (Ausnahmen), die Klickabtastung (Oberfläche). Review-Punkt der Rolle `architektur-reviewer`: neue Wege, deren Wirkung `eigen`, `offen` oder `anonym` heißt, brauchen eine Begründung im Diff der festen Liste.

**Folgeentscheidungen / Aufgaben** (Vorschläge für Anforderungen, nicht Code dieser Karte):
- [ ] Interaction I0089 Bau: Metadatum `Wirkung`, Startprüfung, Feld in der Beschreibung, Allquantor-Test, Klickabtastung (Ziel, Bausteine A00143, A00111, A00062, A00063, Abnahme: siehe Bericht).
- [ ] Angriffsmatrix I0089 (security-reviewer, vor dem Bau): Zeilen A1–A7 siehe Bericht.
- [ ] Stufenraster (Festlegung 7) als eigene Interaction, nach I0089.

## Pre-Mortem

1. **Die Deklaration lügt.** Ein Weg heißt `eigen`, ändert aber ein Board. Früh-Indikator: ein Diff an der festen Liste ohne Begründung; die Pfadheuristik schlägt an. Gegenmittel: Review-Punkt, Heuristik, die Liste ist kurz (11 Einträge).
2. **Der Test fährt den Weg nicht wirklich.** Der Körper ist ungültig, der Server antwortet 400 vor dem Recht, der Test wertet das als „nicht 403“ oder die Positivkontrolle entfällt. Früh-Indikator: ein Weg, dessen Positivkontrolle als `mi` nicht 2xx/409 liefert. Gegenmittel: Positivkontrolle ist Pflicht je Weg und ein roter Fall, wenn sie nicht gelingt; die Reihenfolge der Abweisung (`Spaltenendpunkt`: 401 → 403 Sitzung → 400 Pfad → 404 Board → 403 Recht → 415 → 400 Körper) macht ein gültiges Ziel nötig, kein gültiger Körper genügt für Recht-vor-Körper, aber nicht für Körper-vor-Recht — beide Fälle laufen.
3. **Die Beschreibung wird zur Pflegelast.** Zu viele Werte (`board`/`aufgabe`/`instanz`/`eigen`/`offen`/`anonym` mal Stufe) und der Entwickler rät. Früh-Indikator: Fehlzuordnung im Review, die der Allquantor-Test nicht fängt (z. B. `bearbeiten` statt `administrator`). Gegenmittel: das Stufenraster (Festlegung 7); bis dahin prüft die Mindeststufe nur der Eingeladener-Test (untere Schranke).

## Fragen an den PO — mit Empfehlung (ohne Antwort gilt die Empfehlung)

1. **Dürfen Nur-Eingeladene Personen anlegen und Agenten stilllegen** (`POST /api/personen`, `PUT /api/personen/{kuerzel}/zustand`)? Beide sind Instanzdaten ohne Boardbezug, das Kriterium „auf dieses Board“ verletzen sie nicht, sie widersprechen aber dem Satz „Eingeladen heißt nur sehen“ im weiten Sinn. **Empfehlung: ja, belassen** (Personenverzeichnis ist instanzweit, ein Agent legt andere Agenten an, R00054; die Ausnahme steht in der festen Liste als `offen` mit Begründung); verschärfen wäre eine eigene Interaction „Personen nur mit Bearbeiten irgendwo“.
2. **Bleibt „bearbeiten auf mindestens einem Board der Aufgabe“** (ADR-0048 8-A) auch für Eingeladene auf dem Board, über das sie die Aufgabe sehen? **Empfehlung: ja** (die Aufgabe ist eine; wer sie auf einem Board ändern darf, ändert sie überall; das Kriterium nennt „dieses Board“ und prüft das Board, nicht die Aufgabe über ein anderes). Test hält den Fall fest (Festlegung 5).

## Quellen / Bezüge

- Code: `Source/KanbanE.Web/Api/Wegmetadaten.cs`, `Wegliste.cs`, `Wegtransformer.cs`, `Anmeldung/Anmeldepflicht.cs`, `Anmeldung/Keyfreigabe.cs`; `Source/KanbanE.BL/Boards/Rechte/RechteRepository.cs` (`Darf`, Zeilen 155, 181), `Aufgaben/Bearbeitungsrecht.cs`, `Aufgaben/Nachtragsrecht.cs`, `Aufgaben/Aendern/Aenderungsentscheidung.cs`, `Source/KanbanE.BL/Benutzer/Instanzrecht.cs`; Oberfläche `wwwroot/board-sicht.js` (Zeilen 401, 505, 614, 793, 1719), `einrichtung.css:2`; Tests `Source/KanbanE.AcceptanceTests/Testsprache/Api/FalscheMethode.Keys.cs` (feste Liste und Abtastung als Vorbild).
- Zweige: `karte/77` `Boardeinstellungszugang` (Variante C für Einstellungen), `karte/78`–`karte/82` (weitere Board-Schreibwege, noch nicht auf `main`).
- Dokumente: A00015, A00111, A00062, A00063, X00002, X00003; ADR-0007, ADR-0013, ADR-0042, ADR-0046, ADR-0048, ADR-0064, ADR-0072.
