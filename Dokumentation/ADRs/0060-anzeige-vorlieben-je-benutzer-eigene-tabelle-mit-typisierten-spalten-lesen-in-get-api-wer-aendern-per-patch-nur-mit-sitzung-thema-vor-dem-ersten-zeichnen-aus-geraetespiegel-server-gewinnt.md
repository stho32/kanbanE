# ADR-0060: Anzeige-Vorlieben je Benutzer — eigene Tabelle mit typisierten Spalten, Lesen in `GET /api/wer`, Ändern per `PATCH /api/wer/vorlieben` nur mit Sitzung, Thema vor dem ersten Zeichnen aus einem Gerätespiegel, der Server gewinnt

**Status**: Akzeptiert — Fragen an den PO unten mit Empfehlung (ohne Antwort gilt die Empfehlung)
**Datum**: 2026-12-08
**Entscheider**: Claude (autonom, architekt, Karte #163, Lauf 163-architekt-1)
**Kontext-Anforderung**: — (WBS I0163, Feature F20 der Vision; PO #176 und PO #233 haben „je Benutzer in der Datenbank“ ausdrücklich auf I0163 vertagt)
**Erprobt durch**: — (am Code von `main` 6d770200 geprüft: Tokens, Startseite, CSP, `GET /api/wer`; Mechanik ist am Bau je Test prüfbar, keine Annahme braucht eine Wegwerf-Probe)
**Ergänzt**: ADR-0012 (Anmelden und Abmelden), ADR-0015 (Bedienzustand in der Datenbank ohne Ereignis), ADR-0030 (Lage je Betrachter)

## Ergänzungsvermerk 2026-12-08 (PO-Entscheidungen zu Frage 1–3, Z. 296–298 in `AI-Team/po-entscheidungen.md`)

- **„Signale oben“ ist aus I0163 herausgelöst** und entsteht samt Spalte `SignaleOben`, API-Feld `signaleOben`, Schalter und Wirkung in **I0069** (I0069 braucht I0110 und I0163). Wo dieser ADR „Signale oben“ als Teil von I0163 beschreibt (Kontext, Entscheidung 2, API-Form, Schalter, Konsequenzen, Pre-Mortem, Frage 2), gilt das ab hier als Vorgabe für I0069; I0163 liefert nur `Thema`.
- **Tabelle per späterer Spalte erweiterbar**: I0163 legt `dbo.Benutzervorliebe` mit `BenutzerId`, `Thema`, `GeaendertAm` an; I0069 ergänzt `SignaleOben BIT NOT NULL DEFAULT 0` per Migration, `GET /api/wer` und `PATCH /api/wer/vorlieben` kennen das Feld erst dann (bis dahin `400 anfrage.ungueltig` bei unbekanntem Feld).
- Frage 1 (Info-Lage und Ausblenden bleiben je Gerät) und Frage 3 (Anmeldeseite im zuletzt benutzten Thema) sind wie empfohlen entschieden.
- **Aus der Angriffsmatrix** (`Dokumentation/Sicherheit/Angriffsmatrix-I0163.md`): (a) das Upsert läuft mit `UPDLOCK, HOLDLOCK` (zwei erste Schreibvorgänge gleichzeitig: beide 200, genau eine Zeile, nie 500; Matrix G1, Mutant M8); (b) `data-theme` hängt nur am Wurzelelement (`document.documentElement`), nie an `.klasse-vorschau[data-theme]` — `thema-start.js` und `vorlieben.js` setzen oder entfernen es dort nicht (Matrix I14).

## Kontext

Bestand (am Code gelesen):

- **Das dunkle Thema gibt es schon** (R00070). `Source/KanbanE.Web/wwwroot/kd-tokens.css` trägt `:root` (hell), einen Block `@media (prefers-color-scheme:dark){:root:not([data-theme="light"]){…}}` und einen Block `:root[data-theme="dark"],.klasse-vorschau[data-theme="dark"]{…}` mit denselben dunklen Werten. Kein Skript setzt `data-theme` am Wurzelelement (nur die Klassenvorschau und der Feldkontrast-Test). „System“ ist heute das Verhalten ohne Attribut; es folgt dem System **live**, weil es eine Medienabfrage ist.
- **Es gibt keine Anzeige-Vorlieben je Benutzer.** Zwei Gerätespeicher: `kanbanE.info.<slug>` (Sichtbarkeit, Seite, Größe; `Infolage`, ADR-0030) und `kanbanE.teilaufgaben.ausgeblendet` (bis zu 200 Aufgabenkennungen; `Teilaufgabenlage`, ADR-0055). Beide hat der PO bewusst je Gerät gelassen und die Umstellung auf I0163 vertagt.
- **„Signale oben“ gibt es als Anzeigeoption nicht.** Es steht nur im Fertig-Kriterium von I0069 („ordnet nur die Anzeige“) und im Domänenwissen D00021 (ändert die Board-Reihenfolge nicht). Die Wirkung gehört zu I0069 (rot, braucht I0110). I0163 liefert den **Wert** je Benutzer, nicht die Sortierung.
- Startseite: `index.html` wird einmal gepuffert und anonym ausgeliefert (`Startseite.cs`); die CSP erlaubt `script-src 'self'` — **kein Inline-Skript**. Der Body hat `data-zustand="laedt"` bis die Sitzung geklärt ist.
- Sitzung und Benutzer: `GET /api/wer` (Sitzung oder Key) nennt Anmeldename, Kürzel, Rechte, Zugang; `PUT /api/wer/passwort` ist das Muster eines Weges „nur der eigene Benutzer“; `DELETE /api/sitzung` lässt das Cookie ablaufen. `dbo.Benutzer` hat Stilllegen statt Löschen (ADR-0043).
- Strom: `GET /api/ereignisse?board=` ist je Board; es gibt keinen Strom je Benutzer.

Qualitätsszenarien:

1. **Gleiches Bild an jedem Gerät** — `mi` wählt „Dunkel“ und „Signale oben“, meldet sich in einem zweiten Browser an: dort gelten beide, ohne dass sie etwas einstellt.
2. **Kein Aufblitzen** — wer „Dunkel“ gewählt hat, sieht beim Neuladen nie einen hellen Zug, auch nicht bei 4× CPU-Drosselung; wer „System“ gewählt hat und das System auf dunkel stellt, sieht sofort dunkel, ohne Neuladen.
3. **Nur das Eigene** — es gibt keinen Weg, die Vorlieben eines anderen Benutzers zu lesen oder zu setzen; ein Key kann sie nicht setzen.
4. **Erweiterbar ohne tote Flexibilität** — eine dritte Vorliebe kostet eine Spalte, einen Wert im Weg und einen Test, aber keinen Umbau und keinen ungeprüften Schlüsselraum.
5. **Lesbar** — beide Themen halten 4,5:1 für jeden Text auf seiner Fläche; ein Token, das das bricht, macht den Test rot.

## Optionen

### Entscheidung 1: Wo liegen die Vorlieben

| | A Spalten an `dbo.Benutzer` | B Schlüssel-Wert-Tabelle `(BenutzerId, Schluessel, Wert)` | **C eigene Tabelle `dbo.Benutzervorliebe`, eine Zeile je Benutzer, typisierte Spalten** | D nur Gerätespeicher |
|---|---|---|---|---|
| Szenario 1 | ja | ja | ja | **nein** (Kriterium verletzt) |
| Szenario 4 | Spalte + Migration an der Kerntabelle | kein Umbau, aber Schlüsselraum ungeprüft | Spalte + Migration an einer Randtabelle | — |
| Datenhoheit | `dbo.Benutzer` gehört dem Topic Benutzer; Vorlieben wären dessen Fachlichkeit | Topic Vorlieben | Topic Vorlieben | — |
| Schwäche | Kerntabelle (Sitzung, Anmeldung, Superadmin-Indizes) bei jeder Anzeigelaune angefasst | Werte untypisiert, Prüfung nur im Code, `CHECK` je Schlüssel unmöglich = tote Flexibilität | eine weitere Tabelle und ein Join beim Lesen | gerätegebunden |

Gewählt **C**. Spalten `Thema` (`'system' | 'hell' | 'dunkel'`, `CHECK`, Vorgabe `system`) und `SignaleOben` (`BIT`, Vorgabe 0), dazu `GeaendertAm`. **Keine Zeile = Vorgabe** (angelegt wird beim ersten Setzen per `MERGE`/Upsert). Primärschlüssel ist `BenutzerId` (Fremdschlüssel auf `dbo.Benutzer.Id`, Verweis per Primärschlüssel nach ADR-0043). Stillgelegte Benutzer behalten die Zeile. Verworfen: **B** (Anzeigewerte sind wenige und typisiert; ein offener Schlüsselraum bringt Fremdwerte in die Datenbank, die nie ein Weg prüft), **A** (zieht Anzeige in die Anmelde-Tabelle), **D** (verletzt das Kriterium).

### Entscheidung 2: Wie wirken die Vorlieben vor dem ersten Zeichnen

Randbedingung: kein Inline-Skript (CSP), die Startseite ist statisch und anonym, der Server kennt beim Ausliefern der Startseite den Benutzer nicht aus der Datei.

| | A `GET /api/wer` abwarten, dann anwenden | **B Gerätespiegel in `localStorage`, von einem synchronen Skript im `<head>` angewendet; der Server bleibt die Quelle** | C Cookie `thema`, Server schreibt `data-theme` in die Startseite | D Startseite nicht mehr zwischenspeichern, je Benutzer ausliefern |
|---|---|---|---|---|
| Szenario 2 | **nein** (mindestens eine Anfrage hell) | ja | ja | ja |
| Schnitt | gar keiner | ein Skript (~15 Zeilen), ein Schlüssel | Antwort der Startseite hängt am Cookie; `Startseite.cs` (gepuffert, anonym) wird zustandsbehaftet; Cookie-Regeln, `Vary` | Cache-Vorteil weg, Auslieferungsprüfung ändert sich |
| Schwäche | Aufblitzen | zwei Stände (Spiegel, Server) — Regel nötig, wer gewinnt | zweites Cookie als Datenträger der Vorlieben | Last und Komplexität für einen Farbwert |

Gewählt **B**. `wwwroot/thema-start.js`, **als erstes Skript im `<head>`, ohne `defer`/`async`** (blockiert das Zeichnen, bis es gelaufen ist; liegt unter `script-src 'self'`). Es liest `localStorage["kanbanE.anzeige"]` (`{"thema":"hell|dunkel|system"}`), prüft Länge vor `JSON.parse` und den Wert gegen die drei erlaubten, setzt `documentElement.dataset.theme` auf `light` bzw. `dark` und lässt es bei `system`, fehlendem, kaputtem oder nicht lesbarem Speicher **weg**. Weg lassen heißt „System“ und wird von der bestehenden Medienabfrage geleistet — der Live-Wechsel beim Umstellen des Systems braucht deshalb **keinen JavaScript-Beobachter**. `<meta name="color-scheme" content="light dark">` fehlt heute; es kommt dazu, damit Browser-Ränder und Formularelemente im ersten Zug mitziehen. Der Spiegel enthält nur das Thema (Signale oben wirkt erst nach der Anmeldung, der erste Zug hängt nicht daran).

### Entscheidung 3: Wer gewinnt, was beim Abmelden

- **Der Server gewinnt.** Nach jedem erfolgreichen `GET /api/wer` (Start der Sicht, nach dem Anmelden) schreibt `vorlieben.js` den Satz des Servers in den Spiegel und wendet ihn an; weicht er vom Spiegel ab, wird ohne Neuladen umgestellt. Die Sicht zeigt die App erst nach dieser Antwort (`data-zustand="laedt"` besteht).
- **Eine Wahl wirkt sofort und wird dann gesichert**: anwenden, Spiegel schreiben, `PATCH`. Schlägt der `PATCH` fehl (Netz, 5xx), nimmt die Sicht auf den letzten Serverstand zurück und meldet „Nicht gespeichert“ (Frage 4).
- **Abmelden und 401 lassen den Spiegel stehen.** Er enthält keinen Personenbezug, nur ein Farbschema, und die Anmeldeseite im zuletzt benutzten Thema ist erwünscht (Frage 3). Meldet sich auf demselben Gerät ein anderer Benutzer an, überschreibt dessen Serversatz den Spiegel; der Wechsel passiert vor dem ersten Zeichnen der App.
- **Mehrere Tabs desselben Browsers** folgen über das `storage`-Ereignis auf dem Spiegel (drei Zeilen, kein Netz).
- Die Gerätespeicher `kanbanE.info.<slug>` und `kanbanE.teilaufgaben.ausgeblendet` bleiben **unberührt** und je Gerät (Entscheidung 5).

### Entscheidung 4: Lese- und Schreibweg

- **Lesen**: `GET /api/wer` bekommt in der Antwort `vorlieben: { thema, signaleOben }`; fehlende Zeile liefert die Vorgabe. Kein neuer Lesewert, kein zweiter Aufruf beim Start. Sitzung **und** Key dürfen lesen (wie heute).
- **Schreiben**: `PATCH /api/wer/vorlieben`, Körper `{ "thema"?: "system|hell|dunkel", "signaleOben"?: true|false }`. Mindestens ein Feld, **nur diese Felder** (unbekanntes Feld → 400 `anfrage.ungueltig`), ungültiger Wert → 400 `vorlieben.ungueltig`. Teilweises Ändern, damit zwei Browser mit altem Stand sich nicht gegenseitig das andere Feld zurücksetzen; **letzter Schreiber gewinnt** je Feld, keine Version (Anzeigewerte eines Menschen, kein Mehrbenutzerkonflikt). Antwort 200 mit dem vollständigen Satz.
- **Nur der eigene Benutzer, nur mit Sitzung**: das Ziel ist ausschließlich der Benutzer der Sitzung; es gibt keine Kennung in Pfad oder Körper, also keinen fremden Zugriff durch Konstruktion. Ein Key bekommt 403 `anmeldung.sitzung-erforderlich` (dieselbe Antwort wie `DELETE /api/sitzung`). Nicht `AuchBeiPasswortpflicht` (wer das Passwort ändern muss, tut das zuerst), nicht in der Ausnahmeliste der Einrichtungssperre (vor der Einrichtung ohnehin keine Sitzung). Die Herkunftsprüfung für Cookie-Schreibzugriffe gilt wie bei den übrigen Wegen.
- **Körpergrenze** (Auflage der Rolle): der Weg liest den Körper mit `Jsonanfrage.LiesBegrenztAsync` (Bestand, `HoechstgroesseInByte = 16 KiB`, `Source/KanbanE.Web/Jsonanfrage.cs:13`) **vor** dem Puffern begrenzt; Überschreitung → 413 `anfrage.zu-gross`. Kein neues Limit. Grenzprobe im Gate: Körper mit 16 KiB + 1 über `Content-Length` und chunked → 413, beide.
- **Kein Ereignis, keine Historie** (Bedienzustand nach dem Muster ADR-0015 `BoardNutzung`): keine Zeile in `Benutzerereignis`, keine Meldung an den Verteiler. Protokollzeile `vorlieben.gesetzt benutzer=<id> felder=<namen>` (kein Wert nötig, keine Geheimnisse).

### Entscheidung 5: Was „je Benutzer“ umfasst — und was Gerät bleibt

I0163 nimmt in den Umfang auf: **Thema** und **Signale oben**. Die Lage des Info-Bereichs (Sichtbarkeit, Seite, Größe je Board) und das Ausblenden erledigter Teilaufgaben (je Aufgabe) **bleiben je Gerät**. Gründe: (a) das Fertig-Kriterium nennt nur die beiden; (b) beides hat einen Bezug auf ein Board bzw. eine Aufgabe, brauchte eine Kindtabelle oder wachsende Listen mit Obergrenze und Aufräumen — das ist keine „Vorliebe“, sondern Betrachterzustand mit eigenem Lebenszyklus; (c) die Größe in Pixeln ist ohnehin gerätegebunden. Wer es einmal je Benutzer will, bekommt eine **eigene Interaction mit eigener Tabelle je Board** hinter den bestehenden Zugriffsfunktionen (`Infolage`, `Teilaufgabenlage` sind die einzigen Stellen, die umzustellen wären). Das ist der Entscheid, den PO #176 an I0163 gegeben hat; er steht als Frage 1 zur Bestätigung.

### Entscheidung 6: Andere offene Sitzungen derselben Person

**Keine Meldung.** Der Strom ist je Board; ein Benutzerstrom wäre ein neuer Kanal (Abo je Benutzer, Grenzen, Herzschlag) für einen Farbwert. Eine zweite offene Sicht übernimmt den Stand beim nächsten Seitenstart oder Anmelden; Tabs desselben Browsers folgen über `storage` (Entscheidung 3). Verworfen: Ereignis `vorlieben.geaendert` (Aufwand und Betriebsfläche ohne Kriterium), Nachlesen bei `visibilitychange` (Last für einen seltenen Fall). Kommt der Benutzerstrom aus anderem Anlass, hängt sich diese Meldung dort an.

### Entscheidung 7: Kontrastnachweis 4,5:1 für beide Themen

Die Farben liegen **ausschließlich** in `kd-tokens.css` (Token-Sheet, einziger Ort der Gestaltungswerte). Der Nachweis hat zwei Schichten:

1. **Tokenpaare ohne Browser** (Einheitstest, schnell): ein Test liest `kd-tokens.css`, zerlegt die Blöcke `:root` (hell) und `:root[data-theme="dark"]` (dunkel), löst `var()` und `oklch()` zu sRGB auf und prüft eine **Paarliste als Daten** (Vordergrund, Grund, Mindestwert): Text auf Grund, Fläche und Mulde (`--kd-text`, `--kd-muted`), `--kd-head-text`/`-muted`/`-link` auf `--kd-head`, `--kd-accent-ink` auf `--kd-accent-weak`, `--kd-on-accent` auf `--kd-accent`, `--kd-modus-text` auf `--kd-modus`, `--kd-on-mensch`/`-agent`/`-still` auf ihre Flächen, `--kd-status-*-ink` auf `--kd-status-*-bg`, `--kd-fehler-text` auf `--kd-fehler-flaeche`, `--kd-link-hover` auf `--kd-surface`, die Syntaxfarben `--kd-tk-*` auf `--kd-surface`, `--kd-warn`; ≥ 4,5 (Textrollen) bzw. ≥ 3 (Linien und Zeichen, wo das Artboard 3:1 sagt: `--kd-feld-rand`, `--kd-wl-*`). **Zusatzprobe Drift**: der dunkle Medienabfrage-Block und der Block `[data-theme="dark"]` müssen dieselben Deklarationen haben (heute doppelt geschrieben).
2. **Gerenderte Probe im Browser** (Muster `FeldkontrastImBrowser`): in drei Darstellungen — hell, `data-theme="dark"`, System mit emuliertem Dunkel — misst die echte Seite für Kopfzeile, Board (Spaltenkopf, Karte), Aufgabenfenster, Kontomenü und Anmeldeseite den berechneten Text-Grund-Kontrast der sichtbaren Textknoten (Stichprobe je Fläche, nicht alle).

Auflage: Zeigt die Messung eine Lücke im Bestand, ist das Beheben (Token anpassen) **Teil von I0163**, denn das Kriterium verlangt beide Themen mit 4,5:1. `--kd-faint` und `--kd-line*` sind keine Textrollen und kommen nicht in die 4,5-Liste (heute trägt keine Regel `color:var(--kd-faint)`; der Test hält das mit einer Zählprobe fest).

## Entscheidung

Entscheidungen 1–7 wie gewählt. Bausteine siehe [A00107 Vorlieben](../Architektur/A00107-vorlieben.md) (Server) und [A00108 Anzeige-Vorlieben der Oberfläche](../Architektur/A00108-anzeige-vorlieben-der-oberflaeche.md) (Browser).

### Test zuerst (je einmal rot gewesen)

- Einheit (Topic): fehlende Zeile → `system`/`false`; Setzen eines Feldes lässt das andere; ungültiger Wert → abgelehnt; zwei Benutzer sehen nie den Satz des anderen (Mutant: `WHERE BenutzerId` entfernt → rot).
- Integration gegen echte Datenbank: `PATCH` → `GET /api/wer` liefert den Satz; zweite Sitzung desselben Benutzers (anderes Cookie) sieht ihn; Sitzung von `jb` sieht ihn nicht; Key → 403; ohne Sitzung → 401; 413 (Content-Length und chunked); Körper `{}`, `{"thema":"x"}`, `{"andere":1}` → 400; stillgelegter Benutzer behält die Zeile.
- Browser (Kriterium): `mi` wählt „Dunkel“ und „Signale oben“, neuer Browserkontext, Anmeldung → `data-theme="dark"`, Schalter an; „System“ + emuliertes Dunkel → dunkel, Emulation auf hell ohne Neuladen → hell; Neuladen mit „Dunkel“ und 4× CPU-Drosselung: das erste Zeichnen (`first-contentful-paint`-Beobachtung oder Bildschirmprobe des ersten Frames) ist nie hell (Mutant: `thema-start.js` mit `defer` → rot).
- Kontrast: beide Schichten aus Entscheidung 7; Mutant: `--kd-muted` dunkel auf 0.55 → Paartest rot.

### Betrieb

Keine Konfiguration. Migration `00NN_benutzervorliebe.sql` (Nummer = höchste auf `main` und allen `karte/*` plus eins, beim Bau). Fehlerpfad: Datenbank nicht erreichbar beim Lesen → `GET /api/wer` bleibt wie heute (503-Pfad der Anmeldung), der Spiegel trägt die Darstellung; Schreiben → 503 `vorlieben.ueberlastet` wie die übrigen Schreibwege, Sicht nimmt zurück. Gesundheit: unverändert (kein eigener Zustand).

## Konsequenzen

- Anzeige-Vorlieben haben eine Heimat; weitere (Dichte, Sprache, …) sind Spalte + Wert + Test.
- Zwei Stände (Spiegel, Server) mit einer Regel — der Server gewinnt; der Spiegel ist nur für den ersten Zug da und darf fehlen.
- Die doppelte Dunkel-Deklaration in `kd-tokens.css` bekommt eine Driftprobe; sie zusammenzulegen (ein Block, in der Medienabfrage und im Attribut genutzt) ist technisch nicht ohne Wiederholung möglich (CSS kennt keinen gemeinsamen Selektor mit Medienbedingung) — die Probe ersetzt den Umbau.
- „Signale oben“ ist bis zum Bau von I0069 gespeichert, aber ohne sichtbare Wirkung (Frage 2).
- Die Info-Lage und das Ausblenden bleiben je Gerät; die Frage „Warum sieht mein Tablet den Info-Bereich anders?“ bleibt bestehen und ist hier bewusst nicht gelöst.

## Pre-Mortem

| Wie scheitert es | Frühzeichen | Gegenmaßnahme |
|---|---|---|
| Aufblitzen trotz Skript (Skript lädt asynchron, Fremdwert im Spiegel) | Browser-Probe mit Drosselung rot | `thema-start.js` zuerst im `<head>`, ohne `defer`; Wertprüfung; Mutant `defer` |
| Server und Spiegel laufen auseinander (Spiegel zeigt `dunkel`, Server `hell`) | App zeigt nach Anmeldung kurz das falsche Thema | Server gewinnt nach jedem `GET /api/wer`; Test „Spiegel `dunkel`, Server `hell` → hell“ |
| Ein Kontrastpaar im Bestand liegt unter 4,5 und bricht den Bau | Paartest rot am ersten Lauf | Token anpassen ist Teil der Karte; Paarliste als Daten, nicht als Wunschwert |
| `PATCH` als Weg zu fremden Benutzern missverstanden | Prüfer sucht Kennung im Pfad | keine Kennung im Weg; Test mit zwei Benutzern, Mutant `WHERE BenutzerId` |
| Drift der beiden dunklen Blöcke | Medienabfrage zeigt anderes Dunkel als „Dunkel“ | Driftprobe im Einheitstest |
| Schalter „Signale oben“ ohne Wirkung verwirrt | Betreiber meldet „tut nichts“ | Frage 2; sonst Hinweis am Schalter |

## Fragen an den PO (mit Empfehlung)

1. Bleiben die Lage des Info-Bereichs und das Ausblenden erledigter Teilaufgaben je Gerät, und nimmt I0163 nur Thema und „Signale oben“ je Benutzer auf? Empfehlung: ja (Entscheidung 5); die Umstellung wäre eine eigene Interaction mit Kindtabelle.
2. „Signale oben“ hat bis zu I0069 keine sichtbare Wirkung. Schalter schon in I0163 zeigen (Kriterium) oder I0069 vor I0163 bauen? Empfehlung: I0069 vor I0163 bauen lassen (Kante `Braucht` ergänzen), sonst steht ein wirkungsloser Schalter im Release; geht das nicht, den Schalter mit I0163 zeigen und die Wirkung mit I0069 nachliefern.
3. Soll die Anmeldeseite nach dem Abmelden im zuletzt benutzten Thema stehen (Spiegel bleibt) oder immer im Systemthema? Empfehlung: zuletzt benutztes Thema.
4. Bei fehlgeschlagenem Sichern: sofort umstellen und bei Fehler zurücknehmen mit „Nicht gespeichert“, oder erst nach der Antwort umstellen? Empfehlung: sofort umstellen, bei Fehler zurücknehmen (Rückmeldung unter 100 ms).

## Quellen / Bezuege

- WBS `Dokumentation/Planung/kanbane.md` I0163, I0069, I0176 (B0303), F0026 (B0841); PO #176 und #233 in `AI-Team/po-entscheidungen.md`; Vision Zielbild 7 („hell und dunkel“) und F20
- [ADR-0012](0012-anmelden-und-abmelden.md), [ADR-0015](0015-board-ansehen-lese-api-zuletzt-benutztes-board-und-adresse.md), [ADR-0030](0030-info-bereich-am-board-text-je-board-eigener-markdown-renderer-live-ueber-den-gemeinsamen-ereignisstrom-und-lage-je-betrachter.md), [ADR-0055](0055-teilaufgaben-entfernen-als-mengenoperation-in-einer-transaktion-wiederherstellen-aus-der-historie-ausblenden-erledigter-als-betrachterzustand.md)
- [A00021 Benutzer](../Architektur/A00021-benutzer.md), [A00082 Info-Bereich](../Architektur/A00082-info-bereich-der-oberflaeche.md), [X00003 Authentifizierung und Sitzung](../Architektur/Aspekte/X00003-authentifizierung-und-sitzung.md)
- Beleg im Code: `Source/KanbanE.Web/wwwroot/kd-tokens.css` (Blöcke `:root`, `@media (prefers-color-scheme:dark)`, `:root[data-theme="dark"]`), `Source/KanbanE.Web/Anmeldung/Anmeldeendpunkt.cs`, `Source/KanbanE.Web/Anmeldung/Passwortendpunkt.cs`, `Source/KanbanE.Web/Jsonanfrage.cs:13`, `Source/KanbanE.Web/Start/Webanwendung.cs:112`, `Source/KanbanE.Web/wwwroot/info-lage.js`, `Source/KanbanE.AcceptanceTests/Treiber/FeldkontrastImBrowser.cs`
