# ADR-0021: Board wechseln — Suche über sichtbare Boards (Teilwort, Umlaute, Seiten), Sichtbarkeit als Quelle der Abfrage, Combobox im Popover

**Status**: Akzeptiert
**Datum**: 2026-11-29
**Entscheider**: Claude (autonom, architekt, Auftrag Betreiber, Karte #51)
**Kontext-Anforderung**: — (WBS I0051 Board wechseln; Vision Leitplanken 3, 7, 8, 12; Auftrag Abschnitte Board → Umschalter, Rechte; baut auf [ADR-0015](0015-board-ansehen-lese-api-zuletzt-benutztes-board-und-adresse.md))
**Erprobt durch**: Proben gegen die lokale SQL-Server-Instanz, Wegwerf-Datenbanken `kanbanE_Test_arch51_<guid>` (gelöscht), Programme und Rohausgaben unter `gemeinsam/scratchpad/arch-51/` der Factory-Ablage; Ergebnisse im Abschnitt „Erprobt“. Die Tastaturbedienung (Entscheidung 4) ist **nicht** im Browser erprobt, sie wird durch das Kreuzprodukt-Testgitter gebaut.

## Kontext

I0051 macht aus dem Umschalter-Popover von I0049 eine Auswahl: „Gegeben 1000 Boards, von denen `mi` 40 sieht, wenn er den Umschalter öffnet, dann zeigt er die zuletzt benutzten, findet die übrigen sichtbaren über die Suche und zeigt keines der 960 anderen“ (WBS). Belege:

- Auftrag: „Der Board-Umschalter zeigt die zuletzt benutzten Boards und sucht nach den übrigen“; „Der Board-Umschalter, die Suche, … und die API zeigen nur, worauf der Benutzer Zugriff hat“; Mengengerüst 1000 Boards, API p95 < 300 ms (Leitplanke 12, `AI-Team/factory.md` „Wissen“).
- Bestand nach #50 ([ADR-0015](0015-board-ansehen-lese-api-zuletzt-benutztes-board-und-adresse.md), Zweig `karte/50`, noch nicht auf `main`): `GET /api/boards?sortierung=zuletzt&proSeite=&seite=` → `{boards: [{slug, titel}], weiter}` aus `dbo.BoardNutzung` mit dem Sichtbarkeitsprädikat `Sichtbarkeitsfilter.BoardBIstSichtbar` (`EXISTS` auf `BoardRecht`, Superadmin ohne Einschränkung); `weiter` kommt aus einer Zeile mehr als `proSeite` (kein Gesamtwert); `Leseformpruefung` prüft Rohwerte; jede API-Antwort trägt `Cache-Control: no-store` (`Anmeldepflicht`). A00003 nennt schon „`GET /api/boards?q=&seite=`“, A00028 „I0051 ergänzt `q`“.
- Bestand `main`: `dbo.Board (Id, Slug VARCHAR(40) UNIQUE, Titel NVARCHAR(200), GeloeschtAm)`, `dbo.BoardRecht` mit Schlüssel `(BoardId, BenutzerId)` und Index `(BenutzerId) INCLUDE (BoardId, Stufe)`; Datenbank-Kollation `Latin1_General_100_CI_AS_SC_UTF8` ([ADR-0002](0002-datenzugriff-und-migrationen.md)); der Titel ist 1–100 Zeichen, der Slug nach dem Anlegen fest.
- Popover von I0049: `role="dialog"`, Schließwege Tab, Klick daneben, Kontoknopf, Escape; Regel „Kreuzprodukt für flüchtige Behälter“ in `AI-Team/entwickler.md` gilt ausdrücklich auch für I0051; Gelerntes „Benutzereingaben im Log nur als Länge“, „Grenzen, die Arbeit begrenzen“ (beide Seiten einer Suche begrenzen), „Regel in zwei Sprachen“, „UI-Tests mit verzögert antwortendem Fake“, „Timing: Urteil hängt am beobachtbaren Ergebnis“.
- Das Protokoll schreibt nur den Pfad, nie die Abfragezeichenfolge (`Anfragekontext`: `anfrage.Path.Value`; `builder.Logging.ClearProviders()`), der Suchtext erscheint also im Protokoll nicht von selbst.

Qualitätsszenarien, die den Schnitt treiben:

1. **Keine Auskunft über Unsichtbares** — `mi` sucht den Titel oder die Adresse eines der 960 Boards, das er nicht sieht: die Antwort ist Byte für Byte dieselbe wie bei einem Suchtext ohne Treffer; weder `weiter` noch die Zahl der Zeilen noch die Antwortzeit hängen an unsichtbaren Boards (Maß: Antwortzeit bei 10 000 statt 1000 Boards und gleicher Sichtbarkeit um weniger als Faktor 2 verändert).
2. **Antwortzeit** — Suche und Liste bei 1000 Boards, p95 < 300 ms über HTTP; gemessen wird die Datenbank, sie muss hier unter 10 ms bleiben (Spielraum für Netz, JSON, Zeichnen).
3. **Findbarkeit** — „kase“ findet „Käse“, „strasse“ findet „Straße“, „ENT“ findet „Entwicklung“, die Adresse eines umbenannten Boards findet es weiter; `%`, `_` und `[` sind gewöhnliche Zeichen.
4. **Bedienung ohne Fokusraub** — jemand tippt, drückt ↓ und Enter, ohne dass der Fokus je von selbst aus dem Suchfeld oder aus dem Popover springt, auch wenn Antworten spät, doppelt oder gar nicht kommen.

## Optionen

### Entscheidung 1: Wie wird geprüft, ob ein Board zum Suchtext passt?

**A: `CHARINDEX(@q, Titel COLLATE Latin1_General_100_CI_AI_SC) > 0 OR CHARINDEX(@q, Slug COLLATE …) > 0`**, Teilwort, Groß-/Kleinschreibung und Akzente unerheblich. Vorteil: keine Platzhalterzeichen, also keine Maskierung und keine Fehlerklasse „`%` trifft alles“; die Kollation steht im Ausdruck, nicht in der Datenbank-Vorgabe. Schwäche: kein Index nutzbar, jede Suche prüft alle in Frage kommenden Zeilen; ‚ä‘ und ‚ae‘ gelten im Titel nicht als gleich (nur über den Slug).
**B: `LIKE N'%' + @q + N'%' ESCAPE …`** mit selbst maskiertem Suchtext. Vorteil: vertraut, gleiche Geschwindigkeit. Schwäche: eine Maskierung, die jemand vergisst, macht `%` zum Treffer-für-alles (Probe: `%` trifft 12 von 12 Titeln); `[` ist eine eigene Klasse.
**C: Nur Präfix, `LIKE @q + N'%'`.** Vorteil: Indexsuche möglich (Probe: 0,9 ms). Schwäche: „ent“ findet „Planung Entwicklung“ nicht — verletzt Teilwort; der Index auf `Titel` beschleunigt nur diese Form.
**D: Volltextindex (`CONTAINS`).** Vorteil: skaliert über Zehntausende. Schwäche: eigener Katalog, Wortgrenzen statt Teilwort, Betrieb und Einspielen von Migrationen komplizierter — für 1000 Zeilen ohne Befund.
**E: Alle sichtbaren Boards laden, im Browser filtern.** Vorteil: keine Anfrage je Taste. Schwäche: der Superadmin lädt alle Boards (wächst mit dem Mengengerüst), Listen kommen laut Auftrag seitenweise, die Regel „Suchtext ≤ 100 Zeichen“ gäbe es nur im Browser.

### Entscheidung 2: Woher kommt die Menge der sichtbaren Boards in der Abfrage?

**A: das bestehende Prädikat `BoardBIstSichtbar` (`WHERE … EXISTS (BoardRecht …)`) wiederverwenden.** Vorteil: eine Fassung der Sichtbarkeit, #50 prüft sie schon. Schwäche: der Optimierer liest alle Boards und fragt je Zeile `BoardRecht`; die Kosten wachsen mit der **Gesamtzahl** der Boards, also auch mit den unsichtbaren (Probe: 3,3 ms bei 1000, 17–18 ms bei 10 000 Boards, gleiche 40 sichtbare).
**B: die Sichtbarkeit treibt die Abfrage — für Nicht-Superadmins `FROM dbo.BoardRecht r JOIN dbo.Board b ON b.Id = r.BoardId WHERE r.BenutzerId = @BenutzerId AND r.Stufe >= @Eingeladen`, für den Superadmin `FROM dbo.Board b`.** Vorteil: Arbeit und Zeit hängen nur an den sichtbaren Boards (Probe: 0,7 ms bei 1000 und 0,5 ms bei 10 000 Boards), zwei getrennte Pläne für Superadmin und andere. Schwäche: eine zweite Form von „sichtbar“ neben dem Prädikat; beide müssen dieselbe Menge liefern.
**C: eine Quelle per `UNION` (Rechtezeilen des Benutzers, alle Boards für den Superadmin) mit `JOIN`.** Vorteil: ein Text für beide Fälle. Schwäche: der Optimierer liest trotzdem alle Boards (Probe: 30 ms bei 10 000 Boards) — der Gewinn von B bleibt aus.
**D: zusätzlich eine zwischengespeicherte Sichtbarkeitsliste je Benutzer.** Vorteil: schnellste Antwort. Schwäche: ein zweiter Stand neben `BoardRecht`, der bei jeder Rechteänderung (I0087, I0090) zu pflegen ist und driften kann.

### Entscheidung 3: Form der API

**A: Parameter `q` an der Sammlung `GET /api/boards?q=…&seite=&proSeite=`**, Antwortform wie in ADR-0015 (`{boards: [{slug, titel}], weiter}`), `sortierung` und `q` schließen sich aus. Vorteil: eine Sammlung, Felder kommen nur dazu. Schwäche: zwei Bedeutungen der Sammlung (zuletzt benutzte, Treffer), getrennt durch eine Regel.
**B: eigener Weg `GET /api/boards/suche?q=`.** Vorteil: klar getrennt. Schwäche: `suche` ist ein gültiger Slug; `GET /api/boards/{slug}` und der neue Weg kollidieren, ein Board mit dem Titel „Suche“ wäre unter seinem Slug nicht lesbar.
**C: `POST /api/boards/suche {q}`.** Vorteil: der Suchtext steht nicht in der Adresse. Schwäche: ein lesender Weg mit Körper (Körpergrenze, Prüfung auf Content-Type), ohne Gewinn — das Protokoll schreibt die Abfragezeichenfolge nicht, `no-store` gilt.

### Entscheidung 4: Tastaturbedienung und Fokus im Popover

**A: Combobox — Eingabefeld `role="combobox"` mit `aria-activedescendant` auf eine Liste `role="listbox"`; der Fokus bleibt im Eingabefeld, Pfeile bewegen nur die aktive Option.** Vorteil: der Fokus kann beim Neuzeichnen der Liste nicht verloren gehen, weil er nie in der Liste ist; „tippen, Enter“ öffnet den ersten Treffer. Schwäche: mehr Eigenbau (aktive Option, Rolle, Ansagen); Einträge sind keine Verweise (kein „in neuem Tab öffnen“).
**B: Eingabefeld und eine Liste echter Verweise `<a href="#/board/<slug>">`; ↓ setzt den echten Fokus in die Liste, ↑ am ersten Eintrag zurück.** Vorteil: Verweise, Standardverhalten des Browsers. Schwäche: der Fokus steht in Knoten, die ein Neuzeichnen entfernt (Fokus fällt auf `body`); Tippen auf einem Verweis erreicht das Feld nicht.
**C: nur Tab durch die Verweise.** Vorteil: am wenigsten Code. Schwäche: bei 40 Treffern 40 Tabstopps, keine Pfeile.
**D: natives `<datalist>` am Eingabefeld.** Vorteil: kein Eigenbau. Schwäche: Aussehen, Umfang (Seiten, „zuletzt“ getrennt von Treffern) und Verhalten der Screenreader nicht steuerbar.

## Entscheidung

**Gewählt: 1 A, 2 B, 3 A, 4 A.**

1. **Treffer.** Ein Board passt, wenn der Suchtext im Titel **oder** im Slug vorkommt (`CHARINDEX` mit `Latin1_General_100_CI_AI_SC` im Ausdruck). Der Slug zählt mit, weil ein umbenanntes Board (I0083) unter seiner alten Adresse weiter gefunden werden soll und ‚ae‘/‚oe‘ so zu ‚ä‘/‚ö‘ führen. Suchtext: ohne Anfangs- und Endleerzeichen, 1–100 Unicode-Codepunkte (die Obergrenze des Titels; Eingabefeld `maxlength=100` zählt UTF-16-Einheiten, ist also nie großzügiger als der Server), keine Normalisierung innerer Leerzeichen; leer nach dem Kürzen heißt „keine Suche“. Reihenfolge der Treffer: zuerst Boards, deren Titel **oder** Slug mit dem Suchtext beginnt, dann nach Titel (dieselbe Kollation), dann `Id` — vollständig bestimmt, damit Seiten sich nicht überlappen. Gemeint sind nur nicht gelöschte Boards (`GeloeschtAm IS NULL`; I0085 ergänzt „nicht archiviert“ an **beiden** Listenabfragen). Der Suchtext geht als Parameter `NVARCHAR(100)`, nie in den SQL-Text. **Keine neue Migration, kein neuer Index**: ein Index auf `Titel` hilft keinem Teilwort (Variante C/D), das Mengengerüst braucht ihn nicht.
2. **Sichtbarkeit als Quelle.** Die Abfrage der Suche beginnt bei der Menge der sichtbaren Boards: für Benutzer ohne Superadmin-Recht bei `BoardRecht` (Index `(BenutzerId) INCLUDE (BoardId, Stufe)`), für den Superadmin bei `Board`. Beide Formen stehen **in derselben Datei** wie das Prädikat (`Sichtbarkeitsfilter`), werden aus denselben Bausteinen gebaut (`Eingeladen`, Superadmin) und haben einen **Äquivalenztest**: für Bestand mit Boards ohne Recht, mit Recht der Stufen 1–3, gelöschten und Superadmin liefern Prädikat und Quelle dieselbe Menge. Das Prädikat bleibt für die Einzelabfragen (Board nach Slug, zuletzt benutzte), wo es genügt. Fällt der Äquivalenztest je rot aus, gilt das Prädikat (Variante A) als Rückfall: es besteht den Lastbereich ebenfalls (7 ms p95 bei 1000), nur der Zeitkanal über die Gesamtzahl bliebe.
3. **API.** `GET /api/boards?q=<text>&seite=&proSeite=` → 200 `{boards: [{slug, titel}], weiter}`; `seite` ab 1, `proSeite` 1–100 (Vorgabe 40) wie in ADR-0015; `weiter` aus einer Zeile mehr als `proSeite`; **keine Gesamtzahl, kein Treffer-Zähler**. Ohne `q` (oder leer nach dem Kürzen) gilt unverändert die Sammlung der zuletzt benutzten aus ADR-0015 (nur Boards mit `BoardNutzung`-Zeile, jüngstes zuerst). Mit `q` sind es **alle** sichtbaren Treffer, auch nie benutzte. `q` zusammen mit `sortierung` ist 400, ebenso ein Suchtext über 100 Codepunkte — beide mit `{fehler}` nach dem Schema der Leseformen (`lesen.suche-ungueltig`, `lesen.sortierung-mit-suche`), vor jedem Datenbankzugriff; Abweisung im Protokoll mit Grund, nie mit Suchtext. Das Lesen setzt wie bisher Anmeldung voraus (401 vor allem); ein unsichtbares Board erscheint nie, die Antwort für „nichts gefunden“ und „nur Unsichtbares gefunden“ ist `{"boards":[],"weiter":false}`. **Körpergrenze** (Gelerntes „Body-Grenze vor dem Bau“): der Weg ist ein `GET` ohne Körper, wie die anderen Lesewege aus ADR-0015 — es entsteht kein Weg, der einen Körper liest; keine Grenzprobe nötig. **Protokoll**: die Zeile `boards.gelesen` bekommt `suche_laenge` (Zahl der Codepunkte, 0 ohne Suche), nie den Wortlaut.
4. **Oberfläche (Popover, Pfeile, Fokus).** Das Popover enthält, in dieser Reihenfolge: das Suchfeld (Combobox), die Liste, die Aktion „Board anlegen“ (I0049). Festlegungen:
   - **Öffnen**: Fokus ins Suchfeld (erster bedienbarer Eintrag, vgl. Regel Fokusziel in `AI-Team/entwickler.md`). Bei **jedem** Öffnen und bei leerem Suchfeld lädt die Liste die zuletzt benutzten (`sortierung=zuletzt&proSeite=10`); `weiter` wird als Hinweis „Weitere über die Suche“ gezeigt, nicht als Blättern.
   - **Suchen**: jede Änderung des Suchtextes fragt `q` an (`proSeite=20`); „Weitere Treffer“ ruft `seite + 1` und hängt an, der Fokus bleibt, wo er war. Die Kürzung des Suchtextes ist ein einziger Ort in der Oberfläche; die Verzögerung zwischen Taste und Anfrage (Anfangswert 150 ms) trägt kein Urteil.
   - **Neueste gewinnt**: jede Anfrage trägt eine Laufnummer; eine Antwort wird nur gezeichnet, wenn ihre Nummer die jüngste ist **und** das Popover seit der Anfrage nicht geschlossen wurde. Schließen erhöht die Nummer; eine späte Antwort öffnet nie das Popover (anders als der Anlegeausgang aus I0049) und setzt nie den Fokus.
   - **Tasten**: ↓/↑ bewegen die aktive Option (am Ende kein Umbruch), Enter öffnet die aktive Option, Escape schließt das Popover wie bisher (kein Zweitverhalten „erst Text löschen“), Tab verlässt es. Nach jedem Zeichnen ist die **erste** Option aktiv. Alle Schließwege bleiben an **einer** Stelle (der Besitzer des Popovers), die Liste meldet sich dort nur an.
   - **Wählen**: Adresse `#/board/<slug>` setzen (nur nach der bestehenden Slug-Prüfung), Popover ohne Fokusziel schließen — der Fokus folgt dem neuen Inhalt der Sicht (ADR-0015, #50); ist es dasselbe Board, kein Adresswechsel: Popover schließen und den Fokus an den Umschalter zurückgeben.
   - **Inhalt**: Titel nur über `textContent`, nie als HTML; die Liste ist `role="listbox"`, eine Statusregion (`role="status"`) sagt „n Treffer“, „Keine Treffer“, „Suche fehlgeschlagen“ an (nie eine Gesamtzahl).
   - **Fehler**: 401 → Anmeldeseite wie bisher; 5xx und Netzabbruch → Meldung in der Liste mit „Erneut versuchen“, der Fokus bleibt im Suchfeld.
   - **Leerer Zustand**: ohne benutzte Boards und ohne Suchtext steht ein Hinweis „Noch kein Board benutzt. Suche nach einem Namen.“; es wird **nicht** aufgefüllt (die Sammlung der zuletzt benutzten bleibt, was ADR-0015 für den Start verlangt: leer heißt „Kein Board“).

Bewusst in Kauf genommen:
- **Suche prüft alle Boards des Benutzers**: ohne Index wächst die Zeit linear mit der Zahl der sichtbaren Boards (Superadmin: alle). Gemessen sind es 7 ms (p95) bei 1000 und 58 ms bei 10 000 Boards für den Superadmin; ab p95 > 100 ms am Messbestand ist ein Zwischenspeicher je Prozess oder eine Spalte mit normalisiertem Titel zu erwägen, nicht vorher.
- **‚ä‘ ≠ ‚ae‘ im Titel**: „kaese“ findet „Käse & Öl“ nur, weil der Slug `kaese-oel` heißt. Ein Board „Käse“ mit Slug `kaese` ist über beide Schreibweisen zu finden; ein umbenanntes mit fremdem Slug nicht über ‚ae‘.
- **Zwei Formen von „sichtbar“** in einer Datei, abgesichert durch einen Test statt durch eine Form.
- **Der Suchtext steht in der Adresse** der Anfrage (Browser-Verlauf des Entwicklerwerkzeugs, Proxy): das Protokoll des Servers schreibt ihn nicht, `no-store` gilt; ein Dritter mit Zugang zum Rechner sieht ohnehin mehr.
- **Kein Treffer-Zähler**: „n von m“ gibt es nicht, weil `m` zu zählen kostet und für die Benutzer nichts bringt; wer mehr braucht, tippt weiter.

## Erprobt

Probe gegen die lokale SQL-Server-Instanz (Kollation der Datenbank aus ADR-0002), Wegwerf-Datenbanken, danach gelöscht. Tabellen `Board`, `BoardRecht` (Index wie in `0003_boards.sql`), `BoardNutzung` (Index aus `0005`). Titel gemischt aus 16 Wörtern, darunter Umlaute; Bestände 1000 Boards (`mi` sieht 40, 20 davon benutzt) und 10 000 Boards (`mi` sieht 40 bzw. 400). Je Abfrage 60 Läufe nach Vorlauf, Verbindung je Lauf aus dem Pool, Seite zu 40 Zeilen (41 gelesen); Rechnerlast 2 bis 4. Rohausgaben: `gemeinsam/scratchpad/arch-51/probe-ausgabe*.txt`, Quelltext `probe/` und `probe3/`.

**Kollation und Zeichen** (`CHARINDEX`, `Latin1_General_100_CI_AI_SC`, Titel und Slug): „kase“ und „KÄSE“ finden „Käse & Öl“; „strasse“, „straße“ und „ss“ finden „Straße“; „oe“ findet „Cœur“ und „Käse & Öl“ (über den Slug); „coeur“ findet „Cœur“; „Ka\u0308se“ (zerlegte Eingabe, a + U+0308) findet „Käse“; ein Zeichen aus der UTF-16-Ersatzpaarung („🚀“) wird gefunden; `%`, `_`, `[` und `[neu]` treffen nur Titel, die sie enthalten (`%` → „100% Ziel“); das leere Muster trifft nie (`CHARINDEX('', x) = 0`); zwei Leerzeichen im Titel werden nicht mit einem im Suchtext gleichgesetzt. Gegenprobe `LIKE '%' + @q + '%'` ohne Maskierung: `%` trifft 12 von 12 Titeln. Die UTF8-Variante der Kollation liefert dieselben Treffer.

**Zeiten in ms (p50 / p95), 1000 Boards, `mi` sieht 40:**

| Abfrage | Zeilen | p50 | p95 |
|---|---|---|---|
| Prädikat (Variante 2 A), `mi`, „ent“ | 17 | 4,3 | 6,5 |
| Prädikat, Superadmin (alle 1000), „ent“ | 41 | 4,6 | 7,0 |
| `LIKE '%q%' ESCAPE` statt `CHARINDEX`, `mi` / Superadmin | 17 / 41 | 4,6 / 4,9 | 6,5 / 7,3 |
| **Quelle `BoardRecht` (2 B)**, `mi`, „ent“ | 17 | 0,65 | 0,89 |
| `UNION`-Quelle (2 C), `mi` / Superadmin | 17 / 41 | 0,95 / 6,3 | 1,2 / 7,4 |
| nur Präfix (1 C), `mi` | 2 | 0,87 | 1,1 |
| zuletzt benutzte (aus #50), 11 Zeilen | 11 | 0,45 | 0,53 |

**10 000 Boards, `mi` sieht 40:** Prädikat 33 / 54; Superadmin 34 / 58; **Quelle 0,70 / 1,24**; `UNION`-Quelle 30 / 72 (Superadmin 44 / 73); zuletzt benutzte 0,50 / 0,61. **10 000 Boards, `mi` sieht 400:** Prädikat 33 / 55, Quelle 1,6 / 2,5.

**Zeitkanal** (abwechselnd gemessen, 150 Wiederholungen je Suchtext, `mi` sieht 40): ein Suchtext, der **nur Unsichtbare** trifft, gegen einen, der **nichts** trifft — Prädikat 3,5 / 3,2 ms (1000) und 17,4 / 18,3 ms (10 000); Quelle 0,76 / 0,69 ms (1000) und 0,47 / 0,47 ms (10 000); Antworten beider: leer. Kein Unterschied zwischen den Suchtexten in keiner Form. Der Zeitkanal liegt in der **Gesamtzahl**: das Prädikat braucht bei zehnfacher Boardzahl das Fünffache (3,2 → 18 ms), die Quelle ändert sich nicht (0,7 → 0,5 ms). Eine erste, nicht abwechselnde Messung zeigte für das Prädikat einen Vorsprung des „nur Unsichtbare“-Suchtextes; er verschwand bei abwechselnder Reihenfolge und war Messordnung.

**Mengenzähler** (logische Lesevorgänge je Sitzung, grob, nur zur Richtung): Prädikat 89 (1000 Boards) → 152 (10 000), Quelle 112 → 82. Das Maß ist schwach (Sitzungszähler, Übersetzungskosten); gebucht wird im Test über den Zeilenzähler der Verbindung (`SelectRows`).

**Gleichheit**: für 1000 und 10 000 Boards, `mi`, „ent“: Prädikat und Quelle liefern dieselben 40 Zeilen.

**Grenzen der Probe:** ein Lauf auf der Entwicklungsinstanz, nur Datenbankzeiten ohne HTTP, JSON und Oberfläche; die Wanduhr ist Lastbeobachtung, kein Gate. Nicht erprobt: Tastatur, Fokus und späte Antworten im Browser (Entscheidung 4), Nutzung mit einer anderen Datenbank-Kollation als der Vorgabe (der Ausdruck nennt die Kollation ausdrücklich).

## Konsequenzen

**Positiv:**
- I0051 braucht keine Migration; die Antwortform der Sammlung wächst nicht, `q` kommt als Parameter dazu.
- Suche und Liste hängen kostenmäßig nur an den **sichtbaren** Boards: keine Auskunft über Zahl oder Zeit der unsichtbaren (Szenario 1), und gegenüber dem Prädikat 6 mal schneller bei 1000 und rund 45 mal bei 10 000 Boards.
- Keine Fehlerklasse „Platzhalter im Suchtext“; die Kollation ist im Ausdruck, nicht im Gedächtnis des Betreibers.
- Der Fokus kann nicht von selbst springen, weil er das Suchfeld nie verlässt.

**Negativ / Inkauf zu nehmen:** siehe oben (lineare Suche, ‚ä‘ ≠ ‚ae‘, zwei Formen von „sichtbar“, Suchtext in der Adresse, keine Gesamtzahl).

**Durchsetzung (Makro):**
- Integrationstest gegen SQL Server auf einem Bestand von 1000 Boards (`mi` sieht 40, 20 davon benutzt, Superadmin sieht alle, `jb` ohne Recht an „Personal“): jeder Titel und jeder Slug eines der 960 Unsichtbaren als Suchtext liefert `{"boards":[],"weiter":false}`, Byte für Byte gleich der Antwort auf einen Suchtext ohne Treffer; **Positivkontrolle**: derselbe Suchtext trifft für den Superadmin und für einen Benutzer mit Recht. `weiter` zählt nur Sichtbare (21 sichtbare Treffer bei `proSeite=20` → wahr, 20 → falsch; Seite 2 → ein Treffer, falsch). Zähler: gelieferte Zeilen ≤ `proSeite` + 1 (`SelectRows`), nie die Zahl der Boards.
- Äquivalenztest Prädikat ↔ Quelle (Entscheidung 2), Bestand mit Stufen 1–3, gelöschtem Board, Superadmin, Benutzer ohne Rechtezeile: gleiche Menge.
- Kollationsgitter (Entscheidung 1) als Tabelle: „kase“ ↔ „Käse“, „KÄSE“, „strasse“ ↔ „Straße“, „ss“ ↔ „Straße“, „oe“ ↔ „Cœur“, zerlegtes „ä“, `%`, `_`, `[`, `100%`, Emoji, ein Leerzeichen am Rand (gekürzt), nur Leerzeichen (keine Suche); Länge 100 / 101 Codepunkte, 100 Emoji (200 UTF-16-Einheiten, gültig); `q` mit `sortierung` 400.
- Mutantenprobe Zeilengrenze: `proSeite` ignorieren → Zeilenzähler-Test rot; Suchtext in die SQL-Zeichenfolge setzen → Gitterfall mit `'` rot (Positivkontrolle durch den Fall ohne `'`).
- Protokoll: ein Markenwort als Suchtext erscheint nirgends in der Protokolldatei, `suche_laenge` steht dort (Probe „Markenwort eingeben, im Log suchen“).
- Browser (Tastatur und Fokus sind Browser-Eigenes, Kreuzprodukt wie im Gelerntes „Formular in einem flüchtigen Behälter“, aus Aufzählungen erzeugt, nicht von Hand): **Ausgang** {Treffer, keine Treffer, 5xx, Netzabbruch, 401, späte Antwort einer älteren Suche, Antwort nach dem Schließen} × **Schließweg** {Tab, Klick daneben, Kontoknopf, Escape, Enter auf einer Option, Klick auf eine Option} × **Rolle** {`mi`, `superadmin`}; je Fall: der Fokus ist nach dem Ausgang dort, wo der Nutzer ihn hingesetzt hat (im Suchfeld, solange das Popover offen ist), die späte Antwort öffnet nichts und zeichnet nichts nach dem Schließen, und das wiedergeöffnete Popover hat sein Fokusziel (das Suchfeld) sichtbar und anklickbar (`elementFromPoint` am Mittelpunkt). Der verzögert antwortende Fake liefert „e“ langsam und „en“ schnell: die Liste zeigt „en“. Tastenablauf „tippen, ↓, Enter“ öffnet das zweite Board; „tippen, Enter“ das erste. Gewartet wird auf das beobachtbare Ergebnis (Inhalt der Liste, Statusregion), nie auf die Verzögerung.
- Die Hot-Path-Probe (Anmelden → Board öffnen, ADR-0015) bleibt unberührt; I0051 ergänzt keinen eigenen Hot-Path-Test, sondern das Kreuzprodukt oben.

## Pre-Mortem

| Wir sind gescheitert, weil … | Früh-Indikator | Gegenmaßnahme im Entwurf |
|---|---|---|
| die Suche ein unsichtbares Board verrät (Titel, Adresse, Anzahl, Zeit) | Test „960 Unsichtbare → leere Antwort, gleich Byte für Byte“ rot; Zeit bei 10 000 Boards gleicher Sichtbarkeit steigt um mehr als Faktor 2 | die Abfrage beginnt bei den sichtbaren Boards (2 B), kein Zähler in der Antwort, Äquivalenztest, Positivkontrolle |
| ein später Treffer den Fokus raubt oder das Popover wieder öffnet | Kreuzprodukt-Fall „Antwort nach dem Schließen“ rot | Laufnummer, Schließen erhöht sie, Antworten setzen nie Fokus; Fokus verlässt das Suchfeld nur durch Tasten des Nutzers |
| `%`, `_` oder `[` im Suchtext trifft alles oder wirft | Gitterfall rot | `CHARINDEX`, kein `LIKE`; Suchtext nur als Parameter |
| die Suche bei einem Superadmin mit 10 000 Boards zu langsam wird | p95 am Messbestand > 100 ms | Obergrenze dokumentiert; spätere Karte: Zwischenspeicher oder normalisierter Titel; der Aufruf ist durch 100 Codepunkte und 100 Zeilen begrenzt |
| I0085 (archivieren) oder I0083 (umbenennen) das Listenprädikat an nur einer der beiden Abfragen ändert | Test „archiviertes Board fehlt in Liste **und** Suche“ rot | derselbe Test für beide Abfragen, die Teilbedingung `GeloeschtAm IS NULL` steht in beiden Texten und wird gemeinsam geändert |
| ein neuer Benutzer ohne benutzte Boards einen leeren Umschalter sieht und nichts findet | Nutzertest, Leerzustand | Hinweis „Suche nach einem Namen“ (Entscheidung 4); Frage an product-owner unten |

## Offene Fragen (mit Empfehlung)

- **Ein neuer Benutzer hat noch kein Board benutzt, sieht aber 3 Boards. Soll die Liste auffüllen?** Empfehlung nein: das Kriterium sagt „zuletzt benutzte, die übrigen über die Suche“, und eine Auffüllung ließe `#/` ein Board öffnen, das niemand gewählt hat; stattdessen der Hinweis im leeren Zustand. Entscheidet der product-owner mit dem Artboard.
- **Seitengrößen 10 (zuletzt) und 20 (Treffer).** Anfangswerte; der gestalter prüft sie an 360 px, die Obergrenze der API bleibt 100.
- **Soll der Treffer im Titel hervorgehoben werden?** Empfehlung ja, wenn billig (Teilzeichenkette mit `<mark>` über `textContent`-Knoten, nie als HTML); sonst weglassen. Gestalter und ux-reviewer.
- **Doppelte Leerzeichen im Titel** finden sich mit einem Leerzeichen nicht. Empfehlung: so lassen; ein Titel mit doppelten Leerzeichen ist selten, die Normalisierung gehörte dann an `Boardtitel` (I0049), nicht in die Suche.
- **Kürzel `b` (I0161)** öffnet später den Umschalter: das Suchfeld bekommt dabei den Fokus (Entscheidung 4, „Öffnen“); I0161 ändert nichts an dieser ADR.

## Quellen / Bezuege

- Vision Leitplanken 3, 7, 8, 12; Auftrag `Dokumentation/Auftrag/kanbanE-auftrag.md` (Board → Umschalter, Rechte, Mengengerüst); WBS I0049, I0050, I0051, I0083, I0085, I0090, I0093, I0161; PO-Entscheidung #49 (404 für Unsichtbares) in `AI-Team/po-entscheidungen.md`; `AI-Team/entwickler.md` („Formular in einem flüchtigen Behälter“, „Kreuzprodukt“, Fokusziel); `AI-Team/architekt.md` (Body-Grenze vor dem Bau)
- Verwandt: [ADR-0002](0002-datenzugriff-und-migrationen.md), [ADR-0007](0007-rechtepruefung-und-ereignisstrom.md), [ADR-0013](0013-boards-schluessel-nummernkreis-rechte-und-anlegen.md), [ADR-0015](0015-board-ansehen-lese-api-zuletzt-benutztes-board-und-adresse.md), [ADR-0017](0017-protokollzeile-ereignisname-abweisung-und-geheimnisse.md); Modell [A00053](../Architektur/A00053-boardsuche.md), [A00054](../Architektur/A00054-board-umschalter.md), [A00015](../Architektur/A00015-rechte.md), [A00003](../Architektur/A00003-host-und-api.md)
- Fundstelle zum Combobox-Muster: W3C WAI-ARIA Authoring Practices, „Combobox Pattern“ und „Editable Combobox With List Autocomplete“ (https://www.w3.org/WAI/ARIA/apg/patterns/combobox/, nicht abgerufen — Kenntnis aus dem Gedächtnis; die ux-Rollen prüfen gegen die Fassung vom Tag des Baus)
