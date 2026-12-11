---
id: R00120
status: Neu
datum: 2026-12-11
---

# R00120: Kommentar mit früherem Zeitpunkt nachtragen

## Beschreibung

Ein Administrator eines Boards überträgt die Kommentare einer Aufgabe aus einem Altsystem (kanbanD) über die API und gibt je Kommentar den Zeitpunkt mit, zu dem er damals geschrieben wurde. Der Kommentar trägt diesen fachlichen Zeitpunkt, daneben immer die wahre Schreibzeit, den Vermerk „nachgetragen“, Benutzer und Person; er steht trotzdem in der Eingangsreihenfolge, und die Oberfläche kennzeichnet ihn mit der Marke „nachgetragen“. Wer kein Administrator ist oder einen ungültigen, zukünftigen oder vor der Anlage der Aufgabe liegenden Zeitpunkt schickt, wird ausdrücklich abgewiesen — nie still „jetzt“ eingetragen.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 4 „Ein vollständiges Archiv in der Datenbank: … unveränderliche Historie, Nachtragen mit früherem Zeitpunkt für Übernahmen“.

Ergänzt [R00113](R00113-mit-frueherem-zeitpunkt-nachtragen.md) (Anlegen und Bewegen) um den dritten Weg; Regel, Formtabelle und Fehlercodes von dort gelten unverändert (ADR-0074, ADR-0080). Nicht Umfang: Kommentare bearbeiten oder löschen (es gibt keinen Weg), eine Eingabe des Zeitpunkts in der Oberfläche (die Oberfläche sendet ihn nie), andere Leser (Verlauf der Karte I0113, Berichte) — sie lesen dieselben Felder, wenn sie gebaut werden.

### Domänenbezug
- [Nachtragen](../Dokumentation/Domaenenwissen/D00017-nachtragen.md)
- [Historie](../Dokumentation/Domaenenwissen/D00015-historie.md)
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md)
- [Administrator eines Boards](../Dokumentation/Domaenenwissen/D00009-administrator-eines-boards.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Person](../Dokumentation/Domaenenwissen/D00040-person.md)
- [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)
- [Protokollzeile](../Dokumentation/Domaenenwissen/D00024-protokollzeile.md)

## User Stories

Personen und Daten wie in R00113: Board `entwicklung` „Entwicklung“; `mi` Mira Imhof (Administratorin von „Entwicklung“, Agent mit ihrem API-Key), `tk` Tom Kraus (bearbeiten), `jb` Jonas Bauer (eingeladen), `ab` Anna Berg (kein Recht), der Superadmin ohne eigenes Recht auf dem Board. Die Uhr des Servers steht im Test auf `2026-12-11T10:00:00Z`. `entwicklung#20` wurde von `mi` über die API mit `zeitpunkt: 2026-02-01T09:00:00+01:00` angelegt (`aufgabe.angelegt` = `2026-02-01T08:00:00Z`, herstellbar über R00113) und trägt die heute geschriebenen Kommentare „Erster“ und „Zweiter“.

### US-1

**Kommentar mit früherem Zeitpunkt anhängen**

Als `mi`, Administratorin von „Entwicklung“, die mit einem Agenten die Aufgaben aus kanbanD samt ihren Kommentaren übernimmt, möchte ich je Kommentar seinen ursprünglichen Zeitpunkt mitgeben, damit die Diskussion ihre wahren Tage behält und trotzdem sichtbar bleibt, dass sie heute übertragen wurde.

**Szenario: Nachtrag**
- **Gegeben** `entwicklung#20` mit „Erster“ und „Zweiter“
- **Wenn** `mi` „Aus kanbanD übernommen“ mit Zeitpunkt `2026-03-01T09:00:00+01:00` anhängt
- **Dann** liefert das Lesen der Kommentare ihn mit Zeitpunkt `2026-03-01T08:00:00Z`, Schreibzeit `2026-12-11T10:00:00Z`, „nachgetragen“, Benutzer und Person von `mi`
- **Und** er steht als dritter nach „Erster“ und „Zweiter“ (Eingangsreihenfolge, nicht nach Zeitpunkt)

**Szenario: genau zur Anlage der Aufgabe**
- **Gegeben** `entwicklung#20` wurde zum Zeitpunkt `2026-02-01T08:00:00Z` angelegt
- **Wenn** `mi` einen Kommentar mit Zeitpunkt `2026-02-01T08:00:00Z` anhängt
- **Dann** wird er angenommen und trägt diesen Zeitpunkt

**Szenario: Uhr des Absenders geht 30 s vor**
- **Gegeben** die Uhr steht auf `2026-12-11T10:00:00Z`
- **Wenn** `mi` mit Zeitpunkt `2026-12-11T10:00:30Z` anhängt
- **Dann** trägt der Kommentar Zeitpunkt = Schreibzeit = `2026-12-11T10:00:00Z` und ist nicht „nachgetragen“

### US-2

**Nachtrag ohne Recht oder mit unmöglichem Zeitpunkt wird abgewiesen**

Als `mi`, die Board-Administratorin, möchte ich, dass nur Administratoren Kommentare nachtragen und ein unmöglicher Zeitpunkt ausdrücklich abgewiesen wird, damit kein Kommentar mit falscher Zeit oder still mit „jetzt“ im Archiv landet.

**Szenario: Bearbeiter trägt nach**
- **Gegeben** `tk` darf „Entwicklung“ bearbeiten
- **Wenn** er an `entwicklung#20` einen Kommentar mit Zeitpunkt `2026-03-01T09:00:00+01:00` anhängt
- **Dann** bekommt er 403 `zeitpunkt.recht-fehlt`
- **Und** es entsteht kein Kommentar und kein Weckruf

**Szenario: vor der Anlage der Aufgabe**
- **Gegeben** `entwicklung#20` wurde zum Zeitpunkt `2026-02-01T08:00:00Z` angelegt
- **Wenn** `mi` einen Kommentar mit Zeitpunkt `2026-02-01T07:59:59Z` anhängt
- **Dann** bekommt sie 409 `zeitpunkt.vor-verlauf` und es entsteht kein Kommentar

**Szenario: Zukunft**
- **Gegeben** die Uhr steht auf `2026-12-11T10:00:00Z`
- **Wenn** `mi` mit Zeitpunkt `2026-12-11T10:01:01Z` anhängt
- **Dann** bekommt sie 400 `zeitpunkt.zukunft` und es entsteht kein Kommentar

### US-3

**Nachgetragene Kommentare in der Oberfläche erkennen**

Als `tk`, der die Aufgabe nach der Übernahme liest, möchte ich einen nachgetragenen Kommentar an der Marke „nachgetragen“ und seiner Schreibzeit erkennen, damit ich ihn nicht für einen damals geschriebenen Eintrag halte.

**Szenario: Marke am Nachtrag**
- **Gegeben** `entwicklung#20` trägt „Erster“ (heute geschrieben) und den nachgetragenen „Aus kanbanD übernommen“
- **Wenn** `tk` die Aufgabe öffnet
- **Dann** steht am nachgetragenen Kommentar neben dem Zeitpunkt „nachgetragen“ und als Hinweis die Schreibzeit
- **Und** „Erster“ trägt keine Marke, die Reihenfolge bleibt „Erster“ vor „Aus kanbanD übernommen“

## Funktionale Anforderungen

- Der Kommentarweg nimmt neben `text` das Feld `zeitpunkt` (RFC 3339 mit Versatz) mit derselben Lesart wie Anlegen und Bewegen an; `null` heißt „kein Nachtrag“.
- Gesetzt verlangt `zeitpunkt` die Stufe Administrator auf mindestens einem für den Benutzer sichtbaren, nicht archivierten Board der Aufgabe oder den Superadmin (PO #269 I0241 (2)).
- Der Zeitpunkt darf nicht vor der Anlage der Aufgabe liegen, Gleichheit erlaubt; gegen frühere Kommentare gilt keine Zeitfolge (PO #269 I0241 (1)).
- Schreibzeit, „nachgetragen“, Benutzer und Person setzt allein der Server; der Kommentar bleibt unveränderlich.
- Lesen, Blättern und Oberfläche ordnen nach Eingang; jede Leseantwort nennt Zeitpunkt, Schreibzeit und „nachgetragen“.
- Die Oberfläche zeigt die Marke „nachgetragen“ mit der Schreibzeit als Hinweis und sendet `zeitpunkt` nie (PO #269 I0241 (3)).

## Nicht-funktionale Anforderungen

- Sicherheit: Prüfreihenfolge Form → Text → Sicht → Bearbeitungsrecht → Nachtragsrecht → Zeitinhalt → Zeitgrenze (ADR-0080 Festlegung 5); ein Nichtadministrator erfährt nichts über Uhr oder Verlauf. Protokoll ohne Zeitwert und ohne Kommentartext.
- Datenbestand: vorhandene Kommentare bleiben nach der Migration unverändert lesbar (Schreibzeit = bisheriger Zeitpunkt, nicht nachgetragen); die Unveränderlichkeit gilt danach weiter.
- Benutzerfreundlichkeit: die Marke ist Text, nicht nur Farbe; 360 px ohne waagrechtes Scrollen, hell und dunkel mit Kontrast 4,5:1.

## Akzeptanzkriterien

Vorgeschlagene Testebene je Kriterium in Klammern; die endgültige Ebene nennt der entwickler im Bericht. Kriterien laufen gegen den Interactor bzw. über den API-Treiber; Browser nur für die Marke (DOM-Sicherheit, Darstellung). Nachtragen ist kein Hot Path. Die Uhr ist in jedem Test gestellt (`2026-12-11T10:00:00Z`).

### Kommentar mit Zeitpunkt anhängen (F0082)

- [ ] Gegeben `entwicklung#20` (angelegt `2026-02-01T08:00:00Z`) mit „Erster“ und „Zweiter“, wenn `mi` „Aus kanbanD übernommen“ mit `zeitpunkt: 2026-03-01T09:00:00+01:00` anhängt, dann liefert das Lesen ihn mit Zeitpunkt `2026-03-01T08:00:00Z`, `geschriebenAm 2026-12-11T10:00:00Z`, `nachgetragen: true`, Benutzer und Person von `mi` als dritten nach „Erster“ und „Zweiter“; „Erster“ und „Zweiter“ tragen `nachgetragen: false` und `geschriebenAm` = Zeitpunkt. (Akzeptanztest über den API-Treiber — Kriterium von I0241)
- [ ] Gegeben drei Kommentare, deren letzter mit dem frühesten Zeitpunkt nachgetragen wurde, wenn die erste Seite mit `limit` 2 gelesen wird, dann enthält sie den Nachtrag und „Zweiter“, die nächste Seite „Erster“ — Rechenbeispiel: Eingang 1 „Erster“, 2 „Zweiter“, 3 Nachtrag; neueste zuerst 3, 2 | 1. (Integrationstest gegen den Interactor)
- [ ] Gegeben `entwicklung#20` (angelegt `2026-02-01T08:00:00Z`), wenn `mi` mit `2026-02-01T08:00:00Z` bzw. `2026-02-01T07:59:59Z` anhängt, dann wird der erste angenommen, der zweite mit 409 `zeitpunkt.vor-verlauf` ohne Kommentar abgewiesen; ein Kommentar mit `2026-06-01T00:00:00Z` und danach einer mit `2026-03-01T00:00:00Z` werden beide angenommen. (Integrationstest gegen den Interactor)
- [ ] Gegeben die Uhr `T = 2026-12-11T10:00:00Z`, wenn `mi` mit `T + 61 s`, `T + 60 s`, `T − 1 s` und `1999-12-31T23:59:59Z` anhängt, dann: 400 `zeitpunkt.zukunft`; angenommen mit Zeitpunkt `T`, nicht nachgetragen; angenommen, nachgetragen; 400 `zeitpunkt.zu-frueh`. (Integrationstest gegen den Interactor)
- [ ] Gegeben `entwicklung#20`, wenn ein Kommentar mit gesetztem `zeitpunkt` angehängt wird, dann gilt diese Rechte-Matrix: `mi`, Key von `mi` und Superadmin → angenommen; `tk`, Key von `tk` und Key von `tk` mit Wer-Person `mi` → 403 `zeitpunkt.recht-fehlt`, auch mit dem Wert „jetzt“; `jb` → 403 wie ohne Feld; `ab` → 404 wie ohne Feld; dieselben Aufrufe ohne Feld unverändert. (Akzeptanztest über den API-Treiber)
- [ ] Gegeben eine Aufgabe auf „Entwicklung“ und „Personal“, wenn ein Benutzer, der nur „Personal“ administriert und „Entwicklung“ bearbeitet, mit Zeitpunkt anhängt, dann wird angenommen; ist „Personal“ archiviert, bekommt er 403 `zeitpunkt.recht-fehlt`. (Integrationstest gegen den Interactor)
- [ ] Gegeben `ab` (Aufgabe unsichtbar) und `tk`, wenn sie einen Kommentar mit ungültigem Zeitpunkt (`2026-03-01T09:00:00` ohne Versatz, doppelter Schlüssel `zeitpunkt`, Name `Zeitpunkt`) anhängen, dann je 400 `zeitpunkt.ungueltig`, für `ab` byte-gleich zu derselben Anfrage an eine nicht vorhandene Aufgabe; mit gültigem Wert bekommt `ab` 404 wie ohne Feld. (Integrationstest gegen den Interactor)
- [ ] Gegeben `mi`, wenn der Körper neben `text` die Felder `geschriebenAm`, `nachgetragen` oder `person` trägt, dann 400 `anfrage.ungueltig` ohne Kommentar. (Akzeptanztest über den API-Treiber; schärft `KommentareUeberDieApiTests` Zeile 76 und Angriffsmatrix-I0105 B8/C6)
- [ ] Gegeben die Wegeliste der API-Beschreibung, wenn jeder schreibende Weg außer Anlegen, Bewegen und Kommentieren mit `zeitpunkt` gerufen wird, dann 400 `anfrage.ungueltig`; die drei Wege nennen die Codes `zeitpunkt.*` in ihrer Beschreibung (Abtastung: Fälle = 3 × (schreibende Wege mit Körper − 3)). (Architektur- bzw. Akzeptanztest)
- [ ] Gegeben ein Nachtrag von `mi`, wenn der Strom und das Protokoll gelesen werden, dann trägt der Weckruf `aufgabe.kommentiert` `zeit` = Schreibzeit und kein Zeitfeld, die Protokollzeile `nachgetragen=1`, aber weder den Zeitwert noch den Text. (Integrationstest)
- [ ] Gegeben zwei Kommentare vor der Migration, wenn sie läuft, dann tragen beide Schreibzeit = bisheriger Zeitpunkt und „nicht nachgetragen“, und ein Kommentar lässt sich danach weiterhin nicht ändern. (Integrationstest gegen SQL Server)

### „nachgetragen“ im Kommentarabschnitt (F0083)

- [ ] Gegeben `entwicklung#20` mit „Erster“ und dem nachgetragenen „Aus kanbanD übernommen“ (Zeitpunkt `2026-03-01T08:00:00Z`, geschrieben `2026-12-11T10:00:00Z`), wenn `tk` die Aufgabe öffnet, dann trägt genau der nachgetragene Kommentar die Marke „nachgetragen“ mit der Schreibzeit als Hinweis, „Erster“ keine; Reihenfolge „Erster“, dann der Nachtrag. (Browsertest)
- [ ] Gegeben `tk` schreibt in der Oberfläche einen Kommentar, wenn er sendet, dann enthält die Anfrage nur den Text, nie einen Zeitpunkt. (Browsertest, Anfrage gezählt)

## Betroffene Verzeichnisstruktur

Migration in `Source/KanbanE.BL/Migrationen/`; Regel und Grenze in `Source/KanbanE.BL/Ereignisse/Nachtragen/`; Kommentarweg in `Source/KanbanE.BL/Aufgaben/Kommentare/` und `Source/KanbanE.Web/Aufgaben/`; Recht in `Source/KanbanE.BL/Boards/Platzierung/`; Oberfläche `Source/KanbanE.Web/wwwroot/aufgabe-kommentare.js`; Tests spiegeln die Themenordner in Einheits-, Integrations- und Akzeptanztests.

## Technische Überlegungen

### Ablauf
1. **Lesen** (Adapter): `Kommentaranfrageleser` hinter `Jsonanfrage.LiesObjektMitNachtrag` → `Kommentareingabe(Text, Nachtragswunsch)`
2. **Textregel** (400 `kommentar.*`)
3. **Transaktion unter der Sperre der Aufgabe** (`Kommentieren`)
   - 3.1 Sicht (404), Bearbeitungsrecht (403 `recht.fehlt`)
   - 3.2 `darfAdministrieren` aus den sichtbaren Plätzen → `Nachtragsentscheidung.Treffe(wunsch, Uhr, darfAdministrieren)`
   - 3.3 Zeitgrenze der Aufgabe (409)
   - 3.4 `KommentarRepository.HaengeAn(Zeitangabe)` → Weckruf mit Schreibzeit, Protokollzeile `nachgetragen=0|1`
4. **Lesen**: `Kommentar`, `Kommentarantwort`, Leseseiten mit `geschriebenAm`, `nachgetragen`, Reihenfolge `Id`

### Grobentwurf

Vorplanung aus der WBS (Bubbles B1225–B1232) — welche Bubbles es am Ende werden, entscheidet der entwickler:

- B1225 Migrationsdatei → `AufgabeKommentar` mit `GeschriebenAm`, `Nachgetragen`, `CHECK`, Trigger zurück (`0038`, Nummer am Bauzeitpunkt prüfen)
- B1226 Körper → `Kommentareingabe(Text, Nachtragswunsch)`; Abbildung `Nachtragsergebnis` → Abweisung an einer Stelle
- B1227 sichtbare Plätze → `darfAdministrieren` (`SichtbarerPlatz.Administrierbar`)
- B1228 Aufgabe + Zeitpunkt → ok oder `VorVerlauf`
- B1229 `Kommentieren` schreibt und liest mit `Zeitangabe`
- B1230 Allquantor: Ausnahmeliste als eine Konstante mit drei Wegen; Architekturtest über `INSERT` mit `GeschriebenAm`
- B1231 Testfälle US-1, US-2 über den API-Treiber
- B1232 Leseantwort → Eintrag mit Marke „nachgetragen“ (`baueEintrag`)

Wireframe: [D0011](../Dokumentation/Wireframes/D0011.dc.html), Abschnitt „Kommentare“ — gilt für F0083 (Marke, Hinweistext, hell/dunkel, 360 px); wird vom gestalter nachgezeichnet und vom product-owner freigegeben, bevor B1232 gebaut wird.

### Änderungen an bestehenden Klassen
- `Kommentaranfrageleser`, `Kommentieren`, `KommentarRepository`, `KommentarleseRepository`, `Kommentar`, `Kommentarantwort`, `Kommentarendpunkt` (Beschreibung `.Fehler(…)`), `SichtbarerPlatz`, `AufgabeAnlegen`/`KarteBewegen` (Abweisungsabbildung herausziehen), `Beschreibungspruefung.TasteDenNachtragAb`, `JsonleserTests`, `KommentareUeberDieApiTests`, `aufgabe-kommentare.js`

## Tests

**Unit:** Leser (Formtabelle, Fremdfelder), Abbildung Ergebnis → Abweisung.
**Integration:** Migration mit Vorbestand und Mutanten; Recht über mehrere Boards; Zeitgrenze; Interactor mit Prüfreihenfolge, Lesereihenfolge, Strom, Protokoll; Architekturtest über Schreibstellen.
**Akzeptanz/E2E:** API-Treiber für US-1, US-2 und die Rechte-Matrix; Browsertest nur für die Marke (US-3).

## Abhängigkeiten
- Abhängig von: R00113 I0041 Mit früherem Zeitpunkt nachtragen (gruen, Regelklasse auf `main`), I0105 Kommentieren (gruen)
- Intern: F0083 braucht F0082 (Felder im Lesen) und das freigegebene Artboard D0011 „Kommentare“
- Blockiert: —

## Offene Fragen
- keine; PO #269 I0241 (1)–(3) entschieden (`AI-Team/po-entscheidungen.md`).

## Manuelle Vorbereitungstätigkeiten
- Angriffsmatrix-I0241 durch den security-reviewer vor dem Bau (`Dokumentation/Sicherheit/Angriffsmatrix-I0241.md`).
- Artboard D0011 „Kommentare“ nachzeichnen (gestalter) und freigeben (product-owner) vor B1232.

## Manuelle Nachbereitungstätigkeiten
- keine (Migration läuft beim Start).

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser: Beim Übernehmen aus kanbanD tragen Aufgabe und Spaltenwechsel ihre alten Zeitpunkte (R00113), die Kommentare aber würden heute datiert — die Diskussion einer Aufgabe von März stünde mit Dezember-Datum im Archiv. Wenn der Kommentarweg denselben Zeitpunkt annimmt wie Anlegen und Bewegen, dann trägt jeder übertragene Kommentar seinen wahren Tag, und weil Schreibzeit, Marke und Person immer daneben stehen, bleibt erkennbar, was nachgetragen ist. Daraus folgt ein vollständiges, ehrliches Archiv (Zielbild 4) ohne zweite Regel: dieselbe Regelklasse, derselbe Fehlercode, dieselbe Prüfreihenfolge. Der Hebel liegt am Kommentarweg selbst, weil nur dort der Zeitpunkt entsteht; ein Umschreiben nach dem Speichern verbietet die Unveränderlichkeit.

## Missing-Docs
- keine

## Notizen

Optionen (ADR-0080): Recht A „ein sichtbares Board der Aufgabe“ gewählt; verworfen B „alle Boards“ (Orakel oder praktisch nur Superadmin), C „nur Superadmin“ (verletzt das Kriterium mit `mi`), D „Board mitschicken“ (neues Pflichtfeld an einem board-losen Weg). Zeitgrenze E2 gewählt; verworfen E1 „nur 2000-01-01“ (Kommentar vor seiner Aufgabe). Migration M1 gewählt; verworfen M2 „Tabelle neu bauen“ (mehr Risiko, gleiche Wirkung), M3 „Altzeilen ohne Schreibzeit“ (bricht `CHECK` und jeden Leser).

Umfang (`/planung zaehlen I0241`, gezählt aus der WBS): 8 Bubbles, Aufwand 5 × `2` + 3 × `2-4` = 16–22 h als Untergrenze je Bubble; Hypothese, nicht gemessen.
