---
id: R00031
status: Neu
datum: 2026-12-01
---

# R00031: Klassen-Vorgabe der Instanz pflegen

## Beschreibung

Der Superadmin richtet die Klassen der Instanz als Vorgabe ein, etwa `bug` („Fehler“) und `feature` („Funktion“), jede mit einer Farbe: einem der 16 Palettennamen oder einer frei gewählten Farbe `#rrggbb`. Er ändert Bezeichnung und Farbe und entfernt Klassen wieder. Jedes Board ohne eigene Klassen zeigt genau diese Vorgabe; eine Änderung wirkt sofort. Eine freie Farbe muss die Kontrastprobe bestehen: der Kartentext muss auf der Kartenfläche, die aus der Farbe abgeleitet wird, in beiden Themen mindestens 4,5:1 erreichen. Pflegen darf nur der Superadmin, lesen jeder Angemeldete.

Zahlt ein auf: [Vision](R00000-vision.md) — Superadmin pflegt die instanzweiten Vorgaben; Auftrag „Eine Klasse hat Schlüssel, Bezeichnung und Farbe. Ein Board ohne eigene Klassen zeigt die Klassen der Instanz als Vorgabe“ und Barrierefreiheit „Kontrast 4,5:1 in beiden Themen“.

### Domänenbezug
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Instanzrecht](../Dokumentation/Domaenenwissen/D00044-instanzrecht.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)
- [Protokollzeile](../Dokumentation/Domaenenwissen/D00024-protokollzeile.md)

Der Begriff „Klasse“ fehlt im Glossar (offene Frage an den fachspezialist, siehe unten).

## User Stories

„Eingerichtete Instanz“ heißt: Superadmin und Ablageordner festgelegt (zentrale Hilfe der Testsprache aus #13), leere Klassen-Vorgabe, die Boards „Entwicklung“ und „Betrieb“ angelegt; `mi` ist ein Benutzer ohne Superadmin-Recht.

### US-1

**Vorgabe setzen und ändern**

Als Superadmin möchte ich die Klassen `bug` und `feature` mit Bezeichnung und Farbe als Vorgabe setzen und später ändern, damit alle Boards ohne eigene Klassen dieselben Klassen mit derselben Bedeutung zeigen.

**Szenario: Setzen, Reihenfolge, Ändern**
- **Gegeben** eine eingerichtete Instanz; beide Boards zeigen keine Klassen
- **Wenn** ich `bug` („Fehler“, rot) und danach `feature` („Funktion“, eigene Farbe `#B04A8C`) anlege
- **Dann** zeigen „Entwicklung“ und „Betrieb“ genau `bug` und `feature` in dieser Reihenfolge, `feature` mit der Farbe `#b04a8c`
- **Und** ändere ich `bug` auf „Fehler im Betrieb“ und blau, zeigen beide Boards sofort `bug` mit diesen Werten an erster Stelle

### US-2

**Klasse entfernen**

Als Superadmin möchte ich eine Klasse aus der Vorgabe entfernen, die niemand mehr braucht, damit die Boards sie nicht mehr anbieten.

**Szenario: Entfernen**
- **Gegeben** die Vorgabe `bug` und `feature`
- **Wenn** ich `bug` entferne
- **Dann** zeigen beide Boards nur noch `feature`
- **Und** ein zweites Entfernen von `bug` wird als unbekannt abgewiesen

### US-3

**Nur lesbare Farben**

Als Superadmin möchte ich eine eigene Farbe wählen können, aber keine, auf der Kartentext schlecht lesbar wäre, damit jede Karte in hell und dunkel lesbar bleibt.

**Szenario: Farbform und Kontrast**
- **Gegeben** eine eingerichtete Instanz
- **Wenn** ich eine Klasse mit `#12345`, `lila` oder `#ff0000;x` anlege
- **Dann** wird jede Anlage wegen ungültiger Farbe abgewiesen, und die Vorgabe bleibt leer
- **Und** eine Farbe der richtigen Form, auf deren abgeleiteter Kartenfläche der Kartentext in einem Thema unter 4,5:1 fällt, wird wegen zu geringen Kontrasts abgewiesen

### US-4

**Nur der Superadmin pflegt**

Als Benutzer `mi` ohne Superadmin-Recht möchte ich die Vorgabe lesen können, damit ich weiß, welche Klassen die Boards zeigen — ändern darf ich sie nicht.

**Szenario: Kein Recht**
- **Gegeben** die Vorgabe `bug`
- **Wenn** `mi` eine Klasse anlegt, `bug` ändert oder entfernt
- **Dann** wird er wegen fehlenden Rechts abgewiesen, und die Vorgabe ist unverändert
- **Und** die Vorgabe selbst kann `mi` lesen

### US-5

**Im Browser pflegen**

Als Superadmin möchte ich die Klassen-Vorgabe in den Einstellungen der Instanz pflegen und die Wirkung der Farbe vorher sehen, damit ich dafür keine API-Aufrufe brauche.

**Szenario: Anlegen, Fehler, Entfernen im Browser**
- **Gegeben** eine eingerichtete Instanz und der angemeldete Superadmin im Browser
- **Wenn** ich im Abschnitt „Klassen-Vorgabe“ „Fehler“ mit rot aus der Palette und „Funktion“ mit der eigenen Farbe `#b04a8c` anlege
- **Dann** stehen beide in dieser Reihenfolge in der Liste, je mit Farbfeld
- **Und** gebe ich als eigene Farbe `#12345` ein, sehe ich in Worten, dass die Farbe ungültig ist, und meine Eingabe bleibt stehen
- **Und** beim Entfernen fragt die Oberfläche nach und sagt, dass Karten mit dieser Klasse sie auf Boards ohne eigene Klassen als Text ohne Farbe zeigen

## Funktionale Anforderungen

- Eine Klasse hat Schlüssel, Bezeichnung und Farbe; der Schlüssel ist fest (`^[a-z]([a-z0-9-]{0,22}[a-z0-9])?$`, höchstens 24 Zeichen), „umbenennen“ heißt Bezeichnung ändern. Reserviert ist `none` (Filter „ohne Klasse“).
- Bezeichnung nach Trimmen 1–60 Zeichen, ohne Steuer- und Zeilenumbruchzeichen, eindeutig ohne Beachtung von Groß/Klein.
- Farbe ist einer der 16 Palettennamen aus `kd-tokens.css` (`yellow` … `grey`) oder `#` mit sechs Hexziffern in beliebiger Schreibung, gespeichert und ausgegeben klein. Alles andere ist ungültig (keine Kurzform, kein `rgb()`, keine anderen Namen, kein Alphakanal).
- Kontrastprobe für `#rrggbb`: je Thema Kontrastverhältnis (WCAG 2.x) von `--kd-text` gegen die Mischung aus Farbe und `--kd-surface` mit dem Anteil `--kd-klasse-anteil` (hell 14 %, dunkel 30 %, gemischt wie `color-mix(in srgb, …)`) ≥ 4,5 in beiden Themen; der Vergleich rundet nicht. Palettennamen sind ausgenommen.
- Höchstens 50 Klassen in der Vorgabe; Reihenfolge ist die Anlegereihenfolge.
- Eine neue Instanz hat eine leere Vorgabe (nichts vorbelegt).
- Jedes Board ohne eigene Klassen zeigt die Vorgabe; Ändern und Entfernen wirken sofort. Heute hat kein Board eigene Klassen (I0077).
- Lesen darf jeder Angemeldete; anlegen, ändern und entfernen nur der Superadmin mit Sitzung.

## Nicht-funktionale Anforderungen

- Sicherheit: die Bezeichnung erscheint überall als Text, nie als Markup; der Farbwert gelangt in ein `style`-Attribut, deshalb ist die strenge Form eine Sicherheitsgrenze und wird zusätzlich in der Oberfläche vor dem Einsetzen geprüft. Rechtegrenze wie „Signale der Instanz pflegen“ (ADR-0038, ADR-0039), keine Angriffsmatrix.
- Betrieb: Protokollzeilen `klasse.angelegt`, `klasse.geaendert`, `klasse.entfernt` mit Schlüssel und Benutzer, `klasse.abgewiesen grund=<code>`; die Bezeichnung steht nie im Protokoll.
- Anfragekörper über 16 KiB werden vor dem Lesen abgewiesen (Bestand `Jsonanfrage`).

## Akzeptanzkriterien

Vorgeschlagene Testebene je Kriterium in Klammern; die endgültige nennt der entwickler im Bericht. Alle Kriterien sind heute rot: `/api/klassen` gibt es nicht, und `GET /api/boards/{slug}` hat kein Feld `klassen`.

### Pflegen

- [ ] Gegeben eine eingerichtete Instanz mit den Boards „Entwicklung“ und „Betrieb“, deren Antwort `GET /api/boards/{slug}` je `klassen: []` nennt, wenn der Superadmin `bug` („Fehler“, `red`) und danach `feature` („Funktion“, `#B04A8C`) anlegt, dann antwortet jedes Anlegen 201, `GET /api/klassen` und die Antwort beider Boards nennen genau `bug` („Fehler“, `red`) und `feature` („Funktion“, `#b04a8c`) in dieser Reihenfolge; ändert er `bug` auf „Fehler im Betrieb“ und `blue`, nennen beide Boards beim nächsten Lesen `bug` mit diesen Werten an erster Stelle. (Integration gegen den Interactor; Akzeptanztest über den API-Treiber)
- [ ] Gegeben die Vorgabe `bug` und `feature`, wenn der Superadmin `bug` entfernt, dann antwortet kanbanE 204, `GET /api/klassen` und beide Boards nennen nur noch `feature`, das Protokoll hat eine Zeile `klasse.entfernt` mit `bug` und ohne die Bezeichnung, und ein zweites Entfernen von `bug` antwortet 404 `klasse.unbekannt`. (Integration; Akzeptanztest über den API-Treiber)

### Farbe

- [ ] Gegeben eine eingerichtete Instanz, wenn der Superadmin eine Klasse mit der Farbe `#abc`, `#12345`, `#1234567`, `lila`, `rgb(0,0,0)`, `#ff0000;x`, `#１２３４５６` (breite Ziffern) oder leer anlegt, dann antwortet kanbanE jeweils 400 `klasse.farbe-ungueltig` und die Vorgabe bleibt leer; jeder der 16 Palettennamen und `#B04A8C` (gespeichert als `#b04a8c`) werden angenommen. (Unit für die Wertregel über alle 16 Namen und alle ungültigen Formen; Akzeptanztest über den API-Treiber für `#12345`, `#ff0000;x` und `#B04A8C`)
- [ ] Gegeben die Kontrastprobe mit den Themenwerten der Instanz, wenn `#ffffff` und `#000000` geprüft werden, dann bestehen beide (`#ffffff` dunkel 4,68:1); mit dem Anteil 100 % in beiden Themen wird `#808080` abgewiesen (hell 4,16:1, dunkel 3,12:1) und das Anlegen über den Interactor endet mit `klasse.farbe-kontrast`, ohne dass die Klasse gespeichert ist; ein Verhältnis von 4,49:1 fällt, 4,50:1 besteht; die Themenwerte des Servers stimmen mit `kd-tokens.css` auf ±1/255 je Kanal überein. (Unit mit Themenwerten als Daten; Integration gegen den Interactor mit ausgetauschten Themenwerten — über die API mit den echten Tokens nicht erreichbar)

### Abweisen

- [ ] Gegeben die Vorgabe `bug` („Fehler“), wenn `mi` eine Klasse anlegt, `bug` ändert oder entfernt, dann antwortet kanbanE jeweils 403 `recht.fehlt` und die Vorgabe ist unverändert, `GET /api/klassen` antwortet `mi` mit 200 und ohne Sitzung mit 401; legt der Superadmin erneut `bug` bzw. `fehler2` mit „fehler“ an, antwortet kanbanE 409 `klasse.schluessel-vergeben` bzw. `klasse.bezeichnung-vergeben`, `Bug` und `none` werden mit 400 `klasse.schluessel-ungueltig` bzw. `klasse.schluessel-reserviert` abgewiesen; sind 50 Klassen eingerichtet, wird die 51. mit 409 `klasse.zu-viele` abgewiesen; zwei gleichzeitige Anlegungen von `neu` ergeben genau einmal 201 und einmal 409, nie 500. (Unit für die Wertregeln; Integration gegen SQL Server für Eindeutigkeit, Obergrenze und Gleichzeitigkeit; Akzeptanztest über den API-Treiber für das Recht)

### Im Browser

- [ ] Gegeben eine eingerichtete Instanz und der angemeldete Superadmin, wenn er in den Einstellungen der Instanz unter „Klassen-Vorgabe“ „Fehler“ mit rot aus der Palette und „Funktion“ mit der eigenen Farbe `#b04a8c` anlegt, dann stehen beide in dieser Reihenfolge mit Farbfeld in der Liste; die eigene Farbe `#12345` zeigt in Worten, dass die Farbe ungültig ist, und die Eingabe bleibt stehen; die Bezeichnung `<b>x</b>` erscheint als Text; Entfernen fragt nach und nennt, dass Karten mit dieser Klasse sie auf Boards ohne eigene Klassen als Text ohne Farbe zeigen. (Browser-E2E: Browser-Eigenes — Farbwert im `style`, Darstellung als Text, Fehlerpfad durch die Oberfläche; kein Hot Path)

## Betroffene Verzeichnisstruktur

- Topic `Klassenvorgabe`: `Source/KanbanE.BL/Klassenvorgabe/` — Wertregeln, Kontrastprobe, Repository mit SQL, Auskunft und Interactors (A00088); Migration in `Source/KanbanE.BL/Migrationen/`; gemeinsame `Farbpalette` (aus `Signalfarbe` gehoben, #22).
- Topic `Benutzer`: `Source/KanbanE.BL/Benutzer/Instanzrecht.cs` (+ `DarfKlassenvorgabePflegen`).
- Host: `Source/KanbanE.Web/Klassenvorgabe/Klassenendpunkt.cs`; `Source/KanbanE.Web/Boards/Boardsichtantwort.cs` und `Boardleseendpunkt.cs` (Feld `klassen`); Oberfläche in `Source/KanbanE.Web/wwwroot/` (Einstellungen der Instanz, Abschnitt Klassen-Vorgabe).
- Tests: `Source/KanbanE.BL.Tests/Klassenvorgabe/` (Unit), `Source/KanbanE.BL.IntegrationTests/Klassenvorgabe/`, `Source/KanbanE.AcceptanceTests/Testfaelle/Klassenvorgabe/` und Testsprache.

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (B0363–B0370) und ADR-0039; welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler.

1. **Endpunkte** `GET|POST /api/klassen`, `PUT|DELETE /api/klassen/{schluessel}`, Feld `klassen` in `GET /api/boards/{slug}` (B0368) — Sitzung, Körpergrenze, JSON an der Grenze, dann der Interactor
2. **Pflegen** (B0367), billig vor teuer:
   - 2.1 Recht (`Instanzrecht.DarfKlassenvorgabePflegen`)
   - 2.2 Wertregeln (B0364) mit Kontrastprobe (B0363)
   - 2.3 eine Transaktion (B0365): Zählen und Einfügen unter `UPDLOCK, HOLDLOCK` bzw. Ändern/Löschen; Unique-Verletzung 2627/2601 → 409
   - 2.4 Protokollzeile, Ergebnis
3. **Lesen** (B0366): `KlassenAuskunft.LiesVorgabeAsync()` und `WirksamFuerBoardAsync(boardId)` (heute = Vorgabe)
4. **Oberfläche** nach Artboard D0004, Abschnitt Klassen-Vorgabe (B0369)

Artboard: `Dokumentation/Wireframes/D0004.dc.html`, Abschnitt „Klassen-Vorgabe“ — fehlt noch, der gestalter ergänzt ihn vor dem Bau der Oberfläche (Liste mit Farbfeld und Vorschau je Thema, Palette und eigene Farbe, Zustände 400 Form, 400 Kontrast, 403, 409, Entfernen-Bestätigung).

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** Bindung in `Webanwendung.cs` neben `Signaleendpunkt`; Migration; `Boardleseendpunkt`.

- `Kontrastprobe` (Operation, pur) — Farbe und Themenwerte → besteht oder nicht, je Thema das Verhältnis.
- `Klassenschluessel`, `Klassenbezeichnung`, `Klassenfarbe` (Operation, pur); `Farbpalette` gemeinsam mit `Signalfarbe`.
- `KlassenRepository` (Ressource) — Lesen in Positionsreihenfolge, Anlegen mit Obergrenze, Ändern, Löschen; Unique-Verletzung als Ausgang.
- `KlassenAuskunft` (Interactor Lesen) — die eine Lesestelle für I0077, I0069, I0099.
- Interactor je Operation (Anlegen, Ändern, Entfernen) mit `AngemeldeterBenutzer`; Ergebnis als Ausgang, kein Wurf an den Endpunkt.
- `Klasse` (DTO, immutable), `Klassenliste` (benannte Collection).

### Änderungen an bestehenden Klassen

- `Instanzrecht`: `DarfKlassenvorgabePflegen`.
- `Boardsichtantwort`/`Boardleseendpunkt`: Feld `klassen` aus `KlassenAuskunft.WirksamFuerBoardAsync` (keine Auswahl im Endpunkt).
- `Signalfarbe` (#22): Palette nach `Farbpalette` heben.
- Endpunktliste und API-Beschreibung (`/api/endpunkte`, `.Beschreibe/.Fehler`).

### Bauhinweise für den entwickler

- **Rebase nach #13 und #22** vor dem Bau: #13 bringt die Einrichtungssperre (`/api/klassen` erst im Zustand `abgeschlossen`) und die zentrale Testhilfe „eingerichtete Instanz“ (B0350), Ausgangszustand aller Tests dieser Karte; #22 bringt `Instanzrecht`-Erweiterung, `Signalfarbe` (daraus `Farbpalette` heben) und das Muster `Signaleendpunkt`.
- **Migrationsnummer beim Bau prüfen**: `main` endet bei `0008_benutzer_ereignis.sql`, #13 und #22 bringen je eine — nächste freie Nummer auf dem Stand nach dem Rebase nehmen.
- **Test zuerst**, in dieser Reihenfolge (Bauhinweis des architekt): `Kontrastprobe` (Unit; Referenzzahlen aus der Wegwerfrechnung `Software-Factory/gemeinsam/scratchpad/arch-23/kontrast.py`, vom planer nachgerechnet) → Wertregeln → Migration und Repository (Integration gegen SQL Server: Index ohne Groß/Klein, Obergrenze, Gleichzeitigkeit mit Haken zwischen Zählen und Einfügen, nicht nur Threads) → Interactors → Endpunkte und Board-Antwort mit Protokollzeilen (Akzeptanz) → Oberfläche (Browser).
- **Die Kontrastprobe muss rot werden können**: mit den echten Tokens weist sie keine Farbe ab; der Test tauscht die Themenwerte aus (Anteil 100 %) — sonst ist die Wache ohne Zähne.
- **Erst zeichnen, dann bauen**: B0369 erst, wenn der gestalter Artboard D0004 um den Abschnitt Klassen-Vorgabe ergänzt hat; Texte der Fehler kommen aus dem Artboard.
- **Körpergrenze** fürs Gate: `Content-Length: 16385` und chunked 1 MiB an `POST` und `PUT` → 413 `anfrage.zu-gross`.
- Zeit über `TimeProvider`; die Bezeichnung nie ins Protokoll (Probe: Markenwort als Bezeichnung, im Log suchen).

## Tests

Nach Skill `test-pyramide` und der Regel „Interactor je Interaction, E2E nur für den Hot Path“.

**Kandidaten für Unit Tests:** `Kontrastprobe`, `Klassenschluessel`, `Klassenbezeichnung`, `Klassenfarbe`, `Farbpalette` — reine Regeln.
**Integration:** Migration, `KlassenRepository`, `KlassenAuskunft`, Interactors gegen SQL Server.
**E2E:** API-Akzeptanz für die Kriterien 1, 2, 3 (Auswahl) und 5 (Recht); Browser für Kriterium 6 (Farbwert im `style`, Text statt Markup, Fehlerpfad durch die Oberfläche).

## Abhängigkeiten

- Abhängig von: R00005 Anmelden und abmelden (I0014, Sitzung); R00028 Ablageordner festlegen (I0013, Einrichtungssperre und Testhilfe — Code noch nicht auf `main`); R00030 Signale der Instanz pflegen (I0022, Palette, Muster, Rahmen der Einstellungen — Code noch nicht auf `main`); ADR-0039, ADR-0038, ADR-0020; Architektur A00088, A00021, A00028.
- Blockiert: I0077 Klassen des Boards; I0069, I0099 und I0101 lesen die Klassen über `KlassenAuskunft`.

## Offene Fragen

- Keine für den Bau. Entschieden (Director #23, 2026-12-01, nach Empfehlung des architekt): die Kontrastprobe gegen die abgeleitete Kartenfläche genügt als Wache; eine neue Instanz hat eine leere Vorgabe; Ändern und Entfernen wirken sofort auf Boards ohne eigene Klassen, die Entfernen-Bestätigung weist darauf hin.
- An den fachspezialist: Begriff „Klasse“ (Vorgabe der Instanz, eigene des Boards) ins Glossar.

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser: der Auftrag verlangt Klassen mit Farbe, die jedes Board ohne eigene Klassen gleich zeigt, und heute gibt es keinen Ort, an dem sie definiert sind — I0077 (Klassen des Boards) hätte nichts, wovon es kopiert. Wenn der Superadmin die Vorgabe in einer Liste pflegt, die jedes Board über dieselbe Auskunft liest, dann zeigen alle Boards dieselben Klassen, und eine Änderung erreicht sie ohne Nacharbeit je Board. Weil die freie Farbe nur in der strengen Form `#rrggbb` angenommen wird und die Kontrastprobe gegen die Fläche rechnet, auf der der Kartentext wirklich steht, bleibt jede Karte in beiden Themen lesbar und kein Farbwert kann Markup einschleusen. Der Hebel liegt hier, weil die Vorgabe vor jeder Board-eigenen Klasse und vor dem Setzen an Aufgaben kommen muss.

## Missing-Docs

- Keine.

## Notizen

**Verworfene Alternativen** (aus ADR-0039, dort mit Begründung):
- Ganze Liste in einem Aufruf ersetzen — Wettlauf zweier Fenster, zweites Muster neben den Signalen.
- JSON-Einstellungszeile — Eindeutigkeit nur im Code.
- Entfernen verweigern bzw. von Aufgaben abziehen — blockiert die Pflege bzw. schreibt in fremde Aufgaben.
- Nur Palette — verletzt „oder frei gewählt“; Linie 3:1 gegen die Seitenfläche — über das Kriterium hinaus; Probe gegen die Seitenfläche — unerfüllbar.

**Außerhalb dieses Slices:** eigene Klassen eines Boards (I0077), Klasse an Aufgaben setzen (I0099, I0101), Anzeige an der Karte und unbekannter Schlüssel als Text ohne Farbe (I0069), Filter `class:none` (I0067), Umsortieren. Dass Entfernen keine Aufgabe ändert, ist heute nicht prüfbar — Aufgaben tragen noch keine Klasse; ADR-0039 sieht keinen Fremdschlüssel vor. API-Keys gibt es noch nicht (I0028, I0031); sobald es sie gibt, bekommt ein Key beim Pflegen 403 `recht.fehlt` und liest mit 200 (ADR-0039) — als Kriterium heute nicht prüfbar.

**Umfang:** I0023: 8 Bubbles — 3 Standardmuster (2h), 5 unklar (2–4h): 16–26h, Hypothesen-Zählung aus der Untergrenze je Bubble, ungemessen (Richtwerte).
