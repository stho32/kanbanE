---
id: R00098
status: Neu
datum: 2026-12-08
---

# R00098: Vorgabe „Transkripte erfassen“ setzen

## Beschreibung

Der Superadmin legt für die ganze Instanz fest, ob Transkripte erfasst werden („an“ oder „aus“). Die Vorgabe gilt für jedes Board, das keinen eigenen Wert hat; ein Board mit eigenem Wert behält ihn. Jeder Angemeldete und jeder Agent kann für ein Board abfragen, welcher Wert gilt und woher er kommt (Vorgabe oder Board-Wert), damit das spätere Ablegen von Transkripten (I0125) genau diese eine Auskunft fragt. Die Änderung wirkt sofort und nicht rückwirkend: abgelegte Transkripte bleiben.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 6 „Die Arbeit hinter der Karte als Verweis“ (Transkripte an der Karte) und Speicher (Transkripte im Ablageordner); der Auftrag nennt die Vorgabe „Transkripte erfassen“ der Instanz, die der Superadmin setzt, und den Wert je Board, den ein Administrator setzt.

### Domänenbezug
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Administrator eines Boards](../Dokumentation/Domaenenwissen/D00009-administrator-eines-boards.md)
- [Instanzrecht](../Dokumentation/Domaenenwissen/D00044-instanzrecht.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)
- [Protokollzeile](../Dokumentation/Domaenenwissen/D00024-protokollzeile.md)

## User Stories

„Eingerichtete Instanz“ heißt wie in R00041: Superadmin `sa` und Ablageordner festgelegt. Die Boards „Entwicklung“ und „Personal“ gibt es, `mi` hat Leserecht auf „Entwicklung“, nicht auf „Personal“. „Board-Wert“ ist der eigene Wert eines Boards (an, aus oder ungesetzt); „Quelle“ sagt, ob der geltende Wert aus der Vorgabe oder vom Board kommt. Bis I0082 entsteht ein Board-Wert nur über eine Hilfe der Testumgebung.

### US-1

**Vorgabe ansehen und setzen**

Als Superadmin, der die Instanz betreibt, möchte ich die Vorgabe „Transkripte erfassen“ für alle Boards ohne eigenen Wert an- und ausschalten, damit ich ohne Gang durch jedes Board festlege, ob Agenten Transkripte ablegen dürfen.

**Szenario: Frische Instanz**
- **Gegeben** eine frisch eingerichtete Instanz
- **Wenn** ich die Vorgabe ansehe
- **Dann** steht sie auf „an“, und es ist kein Setzer und kein Zeitpunkt vermerkt

**Szenario: Ausschalten**
- **Gegeben** die Vorgabe steht auf „an“
- **Wenn** ich sie am 2026-12-08 um 10:00 auf „aus“ stelle
- **Dann** steht sie auf „aus“, zuletzt gesetzt von `sa` am 2026-12-08 um 10:00, auch nach Neuladen und Neustart
- **Und** das Protokoll hat genau eine Zeile `transkripte.vorgabe-gesetzt von=an nach=aus`

**Szenario: Gleicher Wert**
- **Gegeben** die Vorgabe steht auf „aus“, gesetzt um 10:00
- **Wenn** ich sie um 10:05 noch einmal auf „aus“ stelle
- **Dann** bleibt „zuletzt gesetzt um 10:00“, und es entsteht keine weitere Protokollzeile

### US-2

**Geltenden Wert je Board abfragen**

Als Agent oder Mitglied eines Boards möchte ich für ein Board abfragen, ob Transkripte erfasst werden und woher dieser Wert kommt, damit ich vor dem Ablegen weiß, ob es angenommen wird.

**Szenario: Vorgabe gilt, Board-Wert bleibt**
- **Gegeben** die Vorgabe „an“, „Entwicklung“ ohne Board-Wert, „Personal“ mit Board-Wert „an“
- **Wenn** der Superadmin die Vorgabe auf „aus“ stellt und danach beide Boards abgefragt werden
- **Dann** gilt für „Entwicklung“ „aus“ mit Quelle Vorgabe und für „Personal“ „an“ mit Quelle Board

**Szenario: Kein Leserecht**
- **Gegeben** `mi` ohne Leserecht auf „Personal“
- **Wenn** `mi` „Personal“ und ein Board `gibt-es-nicht` abfragt
- **Dann** wird beides gleich abgewiesen (nicht gefunden), ohne zu verraten, dass „Personal“ existiert

### US-3

**Nur der Superadmin setzt die Vorgabe**

Als Superadmin möchte ich, dass nur ich mit meiner Sitzung die Vorgabe ändern kann, damit kein Agent und kein anderes Mitglied die Erfassung für die ganze Instanz ein- oder ausschaltet.

**Szenario: Andere setzen**
- **Gegeben** die Vorgabe „an“, der Benutzer `mi` und ein API-Key von `sa`
- **Wenn** `mi`, der Key von `sa` oder eine Anfrage von fremder Herkunft mit der Sitzung von `sa` die Vorgabe auf „aus“ stellen will
- **Dann** wird jede Anfrage abgewiesen, die Vorgabe bleibt „an“ ohne neuen Setzer

### US-4

**Nur ein echtes an oder aus**

Als Superadmin möchte ich, dass nur ein eindeutiges „an“ oder „aus“ angenommen wird, damit ein fehlerhafter Aufruf die Vorgabe nicht versehentlich umstellt.

**Szenario: Mehrdeutiger Wert**
- **Gegeben** die Vorgabe „an“
- **Wenn** ein Aufruf den Wert als Text `"false"`, als Zahl `0`, als `null` oder gar nicht mitschickt
- **Dann** wird er als ungültige Anfrage abgewiesen, und die Vorgabe bleibt „an“

### US-5

**Vorgabe in den Einstellungen der Instanz**

Als Superadmin möchte ich die Vorgabe in den Einstellungen der Instanz unter „Transkripte erfassen“ sehen und umschalten, damit ich dafür keine API brauche.

**Szenario: Umschalten im Bereich**
- **Gegeben** die Vorgabe „an“ und ich bin in den Einstellungen der Instanz
- **Wenn** ich „Transkripte erfassen“ öffne und „aus“ wähle
- **Dann** steht „aus“ mit „zuletzt gesetzt von sa“ und Zeitpunkt, auch nach Neuladen
- **Und** ein Hinweis sagt, dass die Vorgabe nur für Boards ohne eigenen Wert gilt und abgelegte Transkripte bleiben

## Funktionale Anforderungen
- Die Instanz hat genau eine Vorgabe „Transkripte erfassen“ mit dem Anfangswert „an“.
- Die Vorgabe setzt nur der Superadmin mit Sitzung, nie ein API-Key; ein Setzen ist ein absoluter Wert, bei zwei gleichzeitigen Setzern gewinnt der letzte.
- Der geltende Wert eines Boards ist sein Board-Wert, sonst die Vorgabe; die Auskunft nennt Wert und Quelle.
- Die Vorgabe lesen darf jeder Angemeldete und jeder Key; den geltenden Wert eines Boards jeder mit Leserecht auf dem Board.
- Vermerkt werden der letzte Setzer und der Zeitpunkt; jede Änderung und jede Abweisung schreibt eine Protokollzeile ohne Text aus der Anfrage.
- Die Änderung wirkt für alle Boards ohne eigenen Wert sofort und nicht rückwirkend.

## Nicht-funktionale Anforderungen
- Sicherheit: Setzen nur mit Sitzung des Superadmins und gleicher Herkunft; strenger Wahrheitswert; Körper höchstens 16 KiB vor dem Puffern; Abweisung ohne fremden Board-Namen.
- Benutzerfreundlichkeit: Tastatur, Sendesperre während des Setzens, hell und dunkel, 320 px bis Desktop (Querschnitt A0001).

## Akzeptanzkriterien

In Klammern steht die vorgeschlagene Testebene; die endgültige nennt der entwickler im Bericht. Browser nur für Browser-Eigenes (K6); „Transkripte erfassen“ gehört nicht zum Hot Path. Alle Kriterien sind heute rot: in `Source/` gibt es zu „Transkript“ keinen Treffer in C#-Dateien (Suche auf `karte/26`, 392bbd5d), der Eintrag „Transkripte erfassen“ der Navigation „Instanz“ ist kein Link.

### Vorgabe und Auskunft je Board

- [ ] **K1** Gegeben eine frisch eingerichtete Instanz, wenn die Vorgabe gelesen wird, dann lautet sie „an“ ohne Setzer und ohne Zeitpunkt, für `sa`, für `mi` und für einen Key von `sa` gleich. (Integrationstest gegen SQL Server für die Migration; Akzeptanztest über den API-Treiber)
- [ ] **K2** Gegeben die Vorgabe „an“, „Entwicklung“ ohne Board-Wert und „Personal“ mit Board-Wert „an“, wenn `sa` die Vorgabe auf „aus“ stellt, dann gilt für „Entwicklung“ „aus“ mit Quelle Vorgabe und für „Personal“ „an“ mit Quelle Board; stellt `sa` danach wieder auf „an“, gilt für „Entwicklung“ „an“ mit Quelle Vorgabe. Rechenbeispiel über alle sechs Fälle: Vorgabe an/aus × Board-Wert an/aus/ungesetzt — ungesetzt übernimmt die Vorgabe (an→an, aus→aus, Quelle Vorgabe), ein Board-Wert gilt bei jeder Vorgabe (Quelle Board). (Unit für die Auflösung über alle sechs Fälle; Akzeptanztest über den API-Treiber, Board-Wert per Hilfe der Testumgebung bis I0082)
- [ ] **K3** Gegeben die Vorgabe „an“, wenn `sa` sie am 2026-12-08 um 10:00 auf „aus“ stellt und um 10:05 noch einmal auf „aus“, dann lautet sie „aus“, zuletzt gesetzt von `sa` um 10:00, auch nach Neustart, und das Protokoll hat genau eine Zeile `transkripte.vorgabe-gesetzt von=an nach=aus` mit der Benutzer-Id von `sa`. (Integrationstest mit gestellter Uhr und Protokolldatei; Positivkontrolle der Protokollsuche)
- [ ] **K4** Gegeben `mi` mit Leserecht auf „Entwicklung“, nicht auf „Personal“, wenn `mi` den geltenden Wert von „Entwicklung“, „Personal“ und `gibt-es-nicht` abfragt, dann bekommt `mi` für „Entwicklung“ Wert und Quelle und für die beiden anderen dieselbe Abweisung „Board nicht gefunden“ mit gleichem Körper; ein Key mit Leserecht auf „Entwicklung“ bekommt Wert und Quelle. (Akzeptanztest über den API-Treiber)

### Rechte und Eingaben beim Setzen

- [ ] **K5** Gegeben die Vorgabe „an“, wenn `mi`, ein Key von `sa`, eine Anfrage ohne Sitzung oder eine Anfrage von fremder Herkunft mit der Sitzung von `sa` die Vorgabe auf „aus“ stellen will oder `sa` den Wert als `"false"`, `0`, `null`, ohne Wert, als Liste oder mit einem Körper über 16 KiB schickt, dann wird jede Anfrage abgewiesen (kein Recht, nicht angemeldet, ungültige Anfrage bzw. zu groß), die Vorgabe bleibt „an“ ohne Setzer, und je Abweisung wegen Recht oder Wert entsteht eine Zeile `transkripte.vorgabe-abgewiesen` ohne Anfragetext; Positivkontrolle: `sa` mit Sitzung und `false` setzt, ein Körper von genau 16 KiB wird gelesen. (Akzeptanztest über den API-Treiber; Integration für die zählende Naht „kein Lesen und Schreiben ohne Recht“)

### In den Einstellungen der Instanz

- [ ] **K6** Gegeben die Vorgabe „an“ und `sa` in den Einstellungen der Instanz, wenn `sa` „Transkripte erfassen“ öffnet und „aus“ per Tastatur wählt, dann geht genau eine Änderung an den Server, die Wahl ist bis zur Antwort gesperrt, danach steht „aus“ mit `sa` und Zeitpunkt, auch nach Neuladen; antwortet der Server mit einem Fehler, steht wieder der gelesene Wert mit einer Meldung; `mi` sieht den Eintrag nicht; der Hinweis zu Boards mit eigenem Wert und zu abgelegten Transkripten steht vor der Wahl; und der Rückweg zum Board funktioniert von der neuen Seite aus (bestehender Abtasttest). (Browser, mit verzögert antwortendem Server; hell, dunkel, 320 px)

## Betroffene Verzeichnisstruktur
Logik im neuen Themenordner `Source/KanbanE.BL/Transkripterfassung/` (Auflösung, Repository, Interactors), das Recht in `Source/KanbanE.BL/Benutzer/Instanzrecht.cs`, die Migration als nächste freie Nummer in `Source/KanbanE.BL/Migrationen/`; Endpunkte in `Source/KanbanE.Web/Transkripterfassung/`, die Oberfläche in `Source/KanbanE.Web/wwwroot/`; Tests spiegeln die Themenordner in den Test- und Akzeptanztestprojekten.

## Technische Überlegungen

### Ablauf
Vorplanung aus der WBS (B0956–B0964); welche Bubbles es am Ende werden, entscheidet der entwickler.
1. **Auflösen** (B0956): `Transkriptvorgabe` + Board-Wert → `WirksamerTranskriptwert` (Erfasst, Quelle), rein.
2. **Speichern** (B0957, B0958): Migration legt `dbo.Transkriptvorgabe` (eine Zeile `Id = 1`, „an“) und `dbo.BoardTranskriptwert` (`BoardId` PK, FK kaskadierend; Zeile fehlt = ungesetzt) an; Repository liest und setzt.
3. **Setzen** (B0959): Recht → lesen → bei Änderung ein `UPDATE` mit Setzer und Zeit → Protokollzeile → Ausgang `Gesetzt | Unveraendert | KeinRecht`.
4. **Auskunft** (B0960): Liste `BoardId` → Vorgabe und Board-Werte in zwei Lesezugriffen → je Board auflösen.
5. **Wege** (B0961, B0962): `GET`/`PUT /api/transkripte/vorgabe`, `GET /api/boards/{slug}/transkripte` (Board auflösen wie `GET /api/boards/{slug}/info`).
6. **Oberfläche** (B0963): Bereich unter `#/instanz/transkripte` nach Artboard D0004.
7. **Testsprache** (B0964): Bausteine und Hilfe der Testumgebung für den Board-Wert.

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** Migration; Registrierung der Wege in `ApiWege.cs`; Navigation „Instanz“ in `index.html` (Eintrag wird Link).

- `Transkripterfassung` (Kalkulator, rein) — die einzige Stelle der Regel „Board-Wert vor Vorgabe“.
  - `static WirksamerTranskriptwert Wirksam(bool vorgabe, bool? boardwert)`
- `WirksamerTranskriptwert` (DTO, immutable) — Erfasst und Quelle (`Board`, `Vorgabe`).
- `WirksameTranskriptwerte` (benannte Collection) — Werte je `BoardId`.
- `Transkriptvorgabestand` (DTO, immutable) — Erfassen, GesetztAm, GesetztVon (Id, Kürzel) oder leer.
- `TranskripterfassungRepository` (Operation, Ressource, wirft) — Vorgabe lesen und setzen, Board-Werte für eine Menge lesen.
- `TranskriptvorgabeSetzen` (Interactor, Integration) — `Task<Transkriptvorgabeausgang> SetzeAsync(AngemeldeterBenutzer benutzer, bool erfassen, CancellationToken abbruch)`
- `TranskriptvorgabeLesen` (Interactor) — `Task<Transkriptvorgabestand> LiesAsync(CancellationToken abbruch)`
- `TranskriptAuskunft` (Interactor) — `Task<WirksameTranskriptwerte> WirksamFuerBoardsAsync(BoardIds boardIds, CancellationToken abbruch)`

Artboard: `Dokumentation/Wireframes/D0004.dc.html`, Abschnitt „Transkripte erfassen“ — fehlt heute (dort nur die Navigationseinträge); der gestalter ergänzt ihn mit den Zuständen laden, an, aus, Setzen läuft, Fehler und Ladefehler, Hinweistext; Freigabe durch den product-owner vor B0963.

### Änderungen an bestehenden Klassen
- `Instanzrecht`: `DarfTranskriptvorgabeSetzen(AngemeldeterBenutzer)` gleich `IstSuperadmin`.
- `index.html`: Eintrag „Transkripte erfassen“ der Navigation „Instanz“ wird Link auf `#/instanz/transkripte`.

## Tests
- **Unit**: `Transkripterfassung.Wirksam` über alle sechs Fälle; strenger Wahrheitswert im Adapter.
- **Integration** (SQL Server): Migration (eine Zeile, „an“, zweite Zeile scheitert, Board löschen nimmt Board-Wert mit), Setzen mit Setzer und Zeit, gleicher Wert ohne Schreiben, kein Recht ohne Datenbankzugriff, Auskunft für mehrere Boards.
- **Akzeptanz** (API-Treiber): K1–K5.
- **Browser**: K6.

## Abhängigkeiten
- Abhängig von: I0014 Anmelden und abmelden (R00005, gruen).
- Blockiert: I0082 „Transkripte erfassen“ je Board (nutzt Tabelle und Auskunft), darüber I0125 Transkript ablegen.

## Offene Fragen
An den product-owner, bis zur Antwort gilt die Empfehlung (ADR-0059):
- Anfangswert einer neuen Instanz „an“? Empfehlung: ja.
- Nennt der Bereich die Zahl der Boards mit eigenem Wert? Empfehlung: erst mit I0082.
- Genügt als Historie der letzte Setzer mit Zeitpunkt (dazu Protokollzeilen)? Empfehlung: ja.
- Umschalten ohne Bestätigung? Empfehlung: ja, mit Hinweistext.
- Das Gegeben „Board mit eigenem Wert“ (K2) entsteht bis I0082 nur über eine Hilfe der Testumgebung. Empfehlung: in I0026 durch Akzeptanztest belegt; die Abnahme durch einen Menschen prüft diesen Teil mit I0082.

## Manuelle Vorbereitungstätigkeiten
- Artboard D0004 Abschnitt „Transkripte erfassen“ (gestalter, Freigabe product-owner) vor B0963.

## Manuelle Nachbereitungstätigkeiten
- keine

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser: Der Auftrag verlangt, dass Transkripte nur abgelegt werden, wenn „Transkripte erfassen“ für alle Boards der Karte an ist, und heute gibt es weder Vorgabe noch Board-Wert noch eine Stelle, die den geltenden Wert bestimmt. Wenn die Vorgabe mit Anfangswert „an“ gespeichert und an genau einer Stelle mit dem Board-Wert verrechnet wird, dann können I0082 (Board-Wert setzen) und I0125 (Ablegen prüfen) dieselbe Auskunft fragen, statt die Regel je für sich nachzubauen. Das führt dazu, dass der Superadmin die Erfassung für alle nicht eigens eingestellten Boards mit einem Griff steuert und sich jede spätere Abweisung beim Ablegen auf genau diese eine Auskunft zurückführen lässt. Diese Anforderung ist der Hebel, weil sie vor den Transkripten liegt: ohne sie hätte I0125 keinen Wert zu prüfen, und I0082 keinen, auf den „zurück auf Vorgabe“ zurückfällt.

## Missing-Docs
- keine

## Notizen

### Verworfene Alternativen
Optionen zum Speicherort stehen in ADR-0059 (gewählt: zwei eigene Tabellen):
- Allgemeine Schlüssel/Wert-Tabelle: ungetypt, keine Fremdschlüssel, Datenhoheit verwischt.
- Spalte am Board mit `NULL` für ungesetzt: das Topic Boards besäße eine fremd geschriebene Spalte, `NULL` ist mehrdeutig.
- Konfigurationsdatei: Neustart nötig, nicht über die Oberfläche pflegbar.

Außerhalb: Board-Wert setzen und zurücksetzen (I0082), Abweisen beim Ablegen und „für alle Boards an“ (I0125), Zahl der Boards mit eigenem Wert (erst mit I0082).

### Umfang
Zählzeile I0026: 9 Bubbles (8 × Aufwand 2, 1 × 2-4) — gezählt aus der WBS; Untergrenze nach der Zählregel des Skills `work-breakdown-structure`, keine Schätzung.
