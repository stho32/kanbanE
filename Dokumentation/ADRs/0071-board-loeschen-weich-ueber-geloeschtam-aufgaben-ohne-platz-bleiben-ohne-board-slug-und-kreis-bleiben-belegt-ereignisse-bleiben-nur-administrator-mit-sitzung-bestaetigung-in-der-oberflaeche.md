# ADR-0071: Board löschen — weich über `GeloeschtAm`, Aufgaben ohne Platz bleiben ohne Board, Adresse und Kreis bleiben belegt, Ereignisse bleiben, nur Administrator mit Sitzung, Bestätigung in der Oberfläche

**Status**: Akzeptiert — Fragen an den PO unten mit Empfehlung (ohne Antwort gilt die Empfehlung)
**Datum**: 2026-12-11
**Entscheider**: Claude (autonom, architekt, Karte #86 I0086, Lauf 86-architekt-1)
**Kontext-Anforderung**: — (WBS I0086 Board löschen, D0008; Vision Leitplanken 3, 4 (Historie), 6, 12)
**Erprobt durch**: — (Bestand per Lesen belegt; jede Festlegung ist am Bau je Test prüfbar; keine Annahme braucht eine Wegwerf-Probe)
**Ergänzt**: ADR-0069 (Zustand „gelöscht“ gewinnt, `Boardzustand`), ADR-0066 (Schemawächter `Boardteile`), ADR-0013 (Slug nie wieder frei), ADR-0021 (Sichtbarkeit), ADR-0046 (Strom endet), ADR-0064 (Zugangsgrenze `sitzung`), ADR-0065 (Sperre und Ereignis ohne Titel im Weckruf)

## Kontext

**Bestand (`main` 9fa3b3b1, gelesen 2026-12-11; höchste Nummern über `main` und alle `karte/*`: ADR-0070, A00118, Migration 0035)**:

- `dbo.Board.GeloeschtAm` besteht seit Migration 0003, wird **nirgends gesetzt** und an 17 Fundstellen gelesen; `Boardzustand.Aktiv/Archiviert` schließen „gelöscht“ schon aus, `BoardzustandFilterSqlTests` erzwingt es je SQL-Text über `dbo.Board`. Die Ausnahmen mit Grund (verwaiste Boards, Rechteentzug beim Löschen eines Benutzers, Zuordnungslisten der Kreise) filtern `GeloeschtAm IS NULL` selbst.
- **Fremdschlüssel auf `dbo.Board`**: `Spalte`, `BoardRecht`, `BoardInfo`, `BoardTranskriptwert`, `Platz`, `BoardNutzung`. **Ohne Fremdschlüssel, nur Spalte `BoardId`**: `BoardEreignis`, `AufgabeEreignis`, `Spaltenwechsel` (anhängend, `INSTEAD OF`-Trigger gegen Ändern und Löschen). Ein hartes `DELETE` müsste also sechs Tabellen leeren und ließe drei Historien auf eine Id zeigen, die es nicht mehr gibt.
- **`dbo.Aufgabe` hat keine `BoardId`.** Eine Aufgabe gehört keinem Board; ihre Plätze (`dbo.Platz`, `UNIQUE (BoardId, AufgabeId)`) verbinden sie mit Boards. Die Zahl „liegt auf n Boards“ ist die Zahl der Plätze auf nicht gelöschten Boards. Das Fertig-Kriterium („bestehen weiter, liegen auf einem Board weniger“) ist damit ohne Verschieben erfüllbar.
- **Sichtbarkeit einer Aufgabe**: nur über `PlatzRepository.LiesSichtbareDerAufgabeAsync` (Plätze auf aktiven, sichtbaren Boards); der Superadmin sieht jede Aufgabe, auch ohne Platz, außer sie liegt auf einem **archivierten** Board (R00108). Wer eine Aufgabe **ohne Board** sonst sieht, ist offen und gehört I0128 (A00098; Empfehlung dort: Anleger und Superadmin).
- `dbo.ApiKey` hat **keinen Boardbezug** (Schlüssel gehören einem Benutzer und erben seine Rechte). `dbo.Nummernkreis` (`eigen`/Slug) hängt am Board über `StandardNummernkreisId`; Aufgaben tragen ihren Kreis selbst (`NummernkreisId`, `Nummer`), die Bezeichnung `entwicklung#12` kommt aus dem Kreis, nicht aus dem Board. Zeiten, Kosten, Reservierungen, Signale hängen an der Aufgabe, nicht am Board (Zeiten und Reservierungen sind noch nicht gebaut: I0074, Zeiterfassung).
- Ereignisse: `BoardEreignis` (Art, Alt/Neuwert), `AufgabeEreignis` (trägt `BoardId`), Weckruf nach dem Commit; der Strom prüft bei einem Weckruf sofort die Sichtbarkeit und endet mit `zugriff.beendet` (ADR-0069 Entscheidung 6). Ein Lesepfad für Board-Ereignisse in der Oberfläche gibt es nicht; „nachvollziehbar“ heißt: die Zeilen bestehen, lesbar für Tests und Betreiber, und die Berichte (Historie, Leitplanke 4) finden sie.
- Sperre der Boardzeile: `SperreFuerArchivierungAsync` liest `GeloeschtAm` und `ArchiviertAm` ohne Aktivfilter (Ausnahmeliste des Wächters); Kartenbewegen, Rechte, Umbenennen, Duplizieren und (seit I0085) Anlegen einer Aufgabe laufen gegen dieselbe Zeile.
- Wächter von ADR-0066 (`BoardteileTests`): findet Tabellen mit Spalte `BoardId` und mit Fremdschlüssel auf `dbo.Board`, **nicht** Tabellen, die nur über `dbo.Spalte` an einem Board hängen (Befund des Code-Reviews zu #84, Sollte) und nicht Spalten mit anderem Namen als `BoardId`.

**Kräfte**: Kriterium: Board „weg“, Aufgaben bleiben, Ereignisse nachvollziehbar. Ein Löschen, das nichts zerstört, was das Kriterium bewahren soll, ist billiger zu verantworten als ein hartes. Der Preis des weichen Weges ist derselbe wie beim Archivieren: jede Lesung muss den Zustand kennen — dafür gibt es die eine Quelle und den Wächter. Slug nie wieder frei (ADR-0013, F33) und `slug#nr` als dauerhafte Bezeichnung (Agenten verwenden sie als Branch-Namen) sprechen gegen ein Freigeben.

## Optionen

### Entscheidung 1 — Was „gelöscht“ heißt

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Weich**: `GeloeschtAm` setzen, nichts anderes anfassen (Plätze, Rechte, Spalten, Info, Nutzung bleiben). Gewählt | kein Verlust, Ereignisse behalten ihre Anker, Slug und Kreis bleiben belegt, keine Migration, ein `UPDATE` in einer Transaktion; Betreiber kann per SQL zurückholen; die Quelle der Aktivität gilt schon | Daten bleiben liegen (Personenbezug in Titel, Info-Text, Spaltennamen, Kommentaren: Löschkonzept ist eine Frage an den Auftraggeber, siehe Karten); Wächter-Last: jede Lesung über Kindtabellen muss den Board-Join tragen |
| B | **Hart**: Kindtabellen leeren, `Board` löschen | wirklich weg, kein Filter nötig | zerstört `BoardRecht` (Rechte-Verlauf nur noch in Ereignissen), Slug würde frei (F33 verletzt, `entwicklung#12` könnte später auf eine fremde Aufgabe zeigen), `Spaltenwechsel`/`AufgabeEreignis` zeigen auf Nichts, Berichte über frühere Zeiträume (Leitplanke 4) verlieren das Board; nicht umkehrbar; sechs Tabellen in einer Transaktion |
| C | Weich plus **Leeren des Inhalts** (Info-Text, Spaltennamen) | weniger Personenbezug | Spaltennamen verankern frühere Wechsel (Berichte), Info-Text ist Inhalt von Menschen; Teilzerstörung ohne klare Grenze; Frage des Löschkonzepts, nicht dieser Karte |

**Festlegung A.** `GeloeschtAm` wird vom Löschen gesetzt, `GeaendertAm`/`GeaendertVonBenutzerId` mit; `ArchiviertAm` und `ArchiviertVonBenutzerId` bleiben unberührt (ein archiviertes Board lässt sich löschen; „gelöscht gewinnt“, ADR-0069). **Wer** löscht, steht im Ereignis (`BenutzerId`) und in `GeaendertVonBenutzerId`; **keine Migration**, keine neue Spalte. Die Oberfläche kennt **kein Zurückholen** eines gelöschten Boards (Frage 4); der Betreiber kann es per SQL (`GeloeschtAm = NULL`), weil nichts sonst verändert wurde.

### Entscheidung 2 — Aufgaben, die nur auf diesem Board liegen

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Bleiben ohne Board**: ihr Platz bleibt (verborgen), kein Zielboard; die Aufgabe besteht, `boards: []`. Gewählt | erfüllt das Kriterium wörtlich, kein neuer Schreibweg, keine Rechteprüfung auf einem Zielboard, nichts geht verloren; deckt sich mit „Aufgabe ohne Board“ in I0128 | die Aufgabe ist für Nicht-Superadmins unsichtbar, bis I0128 die Sicht regelt (Anleger; Zuständige als Frage); das Löschen sagt das vorher |
| B | Beim Löschen ein **Zielboard wählen**, auf das die nur-hier-Aufgaben in die erste Spalte wandern | Aufgaben bleiben im Arbeitsfluss sichtbar | eigener Schreibweg (Platz setzen, Nummer unverändert), Rechte des Löschenden auf dem Ziel, Spaltenwahl, Massenereignisse, Ziel selbst gelöscht oder archiviert beim Absenden, Obergrenze der Menge; ein Dialog mit Entscheidung je Gruppe |
| C | **Verweigern**, solange Aufgaben nur hier liegen (409) | nichts wird unsichtbar | widerspricht dem Kriterium (drei Aufgaben, zwei nur hier); der Administrator müsste vorher jede Karte anderswohin legen |
| D | Ein **Ablageboard** je Instanz | alles bleibt sichtbar | neue Entität mit Rechtefrage („wer darf die Ablage sehen“), Spalten, Verwaltung; ein verstecktes System-Board bricht die Annahme „Board = Arbeit eines Teams“ |

**Festlegung A** (Frage 1 an den PO). Die Antwort der Löschfolgen und der Dialog nennen die Zahl (`nurHier`), damit der Administrator es vorher weiß. B bleibt als spätere Interaction offen (Vorschlag für die WBS), C und D sind verworfen. **Plätze werden nicht gelöscht**: `Platz` bleibt, jede Lesung über Plätze geht über das Board (Wächter, Entscheidung 4), und ein Zurückholen durch den Betreiber findet alles wieder.

**Aufgaben auf mehreren Boards** verlieren nur die Platzierung auf dem gelöschten Board: sie erscheinen dort nicht mehr, ihr Fenster nennt „weitere Boards“ ohne das gelöschte (Filter besteht), ihre Nummer bleibt.

### Entscheidung 3 — Voraussetzung, Recht, Bestätigung, Zugang

**Festlegung**:

- **Voraussetzung**: keine; ein aktives **und** ein archiviertes Board lassen sich löschen (der Administrator sieht das archivierte in der Archivliste). Ein Zwang „erst archivieren“ hätte keinen Wert, den der Dialog nicht schon liefert, und widerspräche dem Wortlaut des Kriteriums (Frage 3).
- **Recht**: Administrator des Boards oder Superadmin, **nur mit Sitzung**; mit Key `403 anmeldung.sitzung-erforderlich` (Agenten löschen keine Boards; wie Archivieren, ADR-0064/0046). Reihenfolge: 401 → 403 `anmeldung.sitzung-erforderlich` → 404 `board.nicht-gefunden` (unbekannt, bereits gelöscht, nicht sichtbar, archiviert für Nicht-Administratoren) → 403 `recht.fehlt` (sichtbar, aber nicht Administrator) → Wirkung. **Kein Körper gelesen.**
- **Bestätigung** liegt in der Oberfläche: der Administrator tippt die **Adresse** (Slug) ein; der Titel ist nicht eindeutig. Die API verlangt keine Bestätigung (nur Sitzung, nur Administratoren; eine Zusatzangabe schützt gegen den Klick, nicht gegen den Angreifer mit Sitzung). Schwäche benannt.
- **Zweiter Aufruf** auf ein gelöschtes Board: `404` (es ist weg), kein `200 unverändert` wie beim Archivieren — sonst ließe sich ein gelöschtes Board von Nicht-Administratoren nicht von einem unbekannten unterscheiden, und für Administratoren ist „weg“ die Aussage.

### Entscheidung 4 — Wächter: Kindtabellen und Spaltenverweise

**Festlegung**: Zwei Wächter, beide aus den Lehren von #84/#85:

1. **`Boardteile` wird schemagetrieben und transitiv** (`BoardteileTests`): ein Boardteil ist jede Tabelle, die (a) eine Spalte mit Namen `…BoardId` trägt, (b) einen Fremdschlüssel auf `dbo.Board` trägt oder (c) einen Fremdschlüssel auf `dbo.Spalte` oder eine andere schon gefundene Boardtabelle trägt (Hülle über `sys.foreign_keys`). Jeder Eintrag in `Boardteile` bekommt zusätzlich **„Beim Löschen“** (`Bleibt` mit Grund; `Entfaellt` gäbe es nur bei hartem Löschen) — die heute 10 Zeilen werden um diese Angabe ergänzt; eine neue Boardtabelle ohne Eintrag macht den Wächter rot (Probe wie `BoardProbe`, `FremdschluesselProbe`, plus **`SpaltenverweisProbe`**: Tabelle mit Fremdschlüssel nur auf `dbo.Spalte`).
2. **`BoardzustandFilterSqlTests` wächst auf die Kindtabellen**: jede SQL-Anweisung, die `dbo.Platz`, `dbo.Spalte`, `dbo.BoardRecht`, `dbo.BoardInfo`, `dbo.BoardTranskriptwert` oder `dbo.BoardNutzung` **liest**, enthält den Join auf `dbo.Board` mit `Boardzustand.Aktiv/Archiviert` oder steht mit Grund in der Ausnahmeliste (Muster der Datei). Das ist die Absicherung des weichen Löschens: ein Platz ohne Board-Join wäre die Lücke. Anfangsbestand: der Bau zählt die Lesungen (Positivkontrolle), vermutlich Rechte-, Platz-, Spalten- und Nutzungsrepositories.

### Entscheidung 5 — Transaktion, Sperre, Ereignisse, Strom

**Festlegung**: Eine Transaktion unter `UPDLOCK, ROWLOCK` auf der Boardzeile (Muster `SperreFuerArchivierungAsync`, nach Slug, ohne Aktivfilter, liest Zustand und Titel): Benutzer prüfen (aktiv) → Boardzeile sperren → in der Sperre 404/403 prüfen → die Folgen zählen (`karten` = Plätze, `nurHier` = Aufgaben mit genau diesem Platz; unter der Sperre stabil, weil Kartenbewegen und Anlegen die Zeile sperren) → `UPDATE dbo.Board SET GeloeschtAm …` → `BoardEreignis` `board.geloescht` (`AlterWert {slug, titel, archiviert}`, `NeuerWert {karten, nurHier}`; Titel steht im Ereignis wie bei `board.angelegt`) → je Platz eine Zeile `AufgabeEreignis` `aufgabe.board-entfernt` (`BoardId`, `NeuerWert {verbleibend}`) als **eine** `INSERT … SELECT`-Anweisung → Commit → Weckruf (`board.geloescht`, ohne Titel; der Strom prüft sofort die Sichtbarkeit und endet mit `zugriff.beendet`, wie beim Archivieren, ohne Grund im Rahmen).

- **Warum je Aufgabe ein Ereignis**: der Verlauf einer Aufgabe soll erklären, warum sie von einem Board verschwand; ohne Zeile sähe sie wie eine Panne aus. Grenze: eine Anweisung, Menge = Plätze des Boards (Mengengerüst 10 000 Karten je Board: eine `INSERT … SELECT`-Anweisung, Abnahme-Probe unter 2 s).
- **Gleichzeitigkeit**: Löschen und Archivieren, Löschen und Löschen: serialisiert über die Sperre; der Zweite findet `GeloeschtAm` gesetzt → 404. **Aufgabe anlegen** wartet mit seiner gemeinsamen Sperre (ADR-0069 Entscheidung 5), es entsteht keine Aufgabe auf einem Board, dessen Löschung vorher committet war. Nicht serialisierte Aufgabenschreiber (Ändern, Kommentieren …) wie beim Archivieren: benannte Schwäche.
- **Meldung an die Rest-Boards**: Aufgaben, die auf einem **zweiten** Board liegen („Bau“), ändern dort ihre Anzeige „weitere Boards“. Empfehlung: nach dem Commit **ein** Weckruf je betroffenem Rest-Board (nicht je Aufgabe), den das Aufgabenfenster zum Neuladen nutzt; die Form legt der Bau nach [A00080](../Architektur/A00080-ereignisverteiler.md) fest. **Sollte**, nicht Bedingung des Kriteriums.
- **Slug und Kreis**: `UQ_Board_Slug` hält die Adresse belegt; `POST /api/boards` mit derselben Adresse → `409 board.adresse-vergeben` (der Titel „Entwicklung“ ergibt dieselbe Adresse; die Meldung sagt, dass die Adresse vergeben ist, nicht von wem). Der eigene Kreis bleibt; Aufgaben behalten `slug#nr`. Die Zuordnungslisten der Kreise (A00109) zeigen gelöschte Boards nicht mehr; ein Kreis, den nur gelöschte Boards nutzen, bleibt bestehen (Aufgaben tragen ihn).
- **Rechte, Nutzung, Info, Spalten**: bleiben als Zeilen; wirksam sind sie nicht (Quelle der Aktivität). Beim Löschen eines **Benutzers** bleiben Rechtezeilen an gelöschten Boards bestehen und ein gelöschtes Board gilt nie als verwaist (`LiesBoardsOhneAdministrator` und `VerwaisteBoardsRepository` filtern `GeloeschtAm IS NULL`); der Bau prüft, dass `SperreBoardsMitRechtDesBenutzers` daran nichts ändert.

### Entscheidung 6 — Oberfläche

**Festlegung**: „Einrichten · Allgemein“ bekommt unterhalb von „Board archivieren …“ eine **Gefahrenzone** mit „Board löschen …“; die Archivseite (`#/archiv`) bekommt je Zeile „Löschen …“ neben „Zurückholen“. Beide öffnen dieselbe Maske (Artboard nötig): nennt Titel und Adresse, die Zahl der Karten und **wie viele Aufgaben danach auf keinem Board liegen**, sagt „Das Board verschwindet für alle; es lässt sich in der Oberfläche nicht zurückholen. Seine Ereignisse bleiben erhalten“ und verlangt das Eintippen der Adresse; Sendesperre (A00105). Die Zahlen liefert `GET /api/boards/{slug}/loeschfolgen` (nur Sitzung, nur Administrator, 404/403 wie oben) → `200 {karten, nurHier}` — dieselbe Zählung wie im Löschen, ohne Wirkung. Nach `200 {slug, titel, karten, nurHier}`: Adresse `#/`, Hinweis „Board „<Titel>“ gelöscht.“, **ohne „Rückgängig“**. Der Eintrag „Archivierte Boards (n)“ im Umschalter berücksichtigt gelöschte nicht (`Archiviert` schließt sie aus). Die Karte #268 „Boardübersicht“ nutzt `Boardzustand.Aktiv`; ein Löschen von dort ist **nicht** Teil dieser Entscheidung.

## Entscheidung

1. **Weich**: Löschen setzt `GeloeschtAm` am Board, nichts sonst; keine Migration; Wer im Ereignis und in `GeaendertVonBenutzerId`; ein Zurückholen gibt es nur für den Betreiber per SQL (Entscheidung 1).
2. **Aufgaben, die nur dort liegen, bleiben ohne Board**; Aufgaben auf mehreren Boards verlieren nur die Platzierung; Plätze, Rechte, Spalten, Info, Nutzung und Kreis bleiben als Zeilen; die Zahl der Betroffenen steht vorher im Dialog (Entscheidung 2).
3. **Nur Administrator oder Superadmin mit Sitzung**, `DELETE /api/boards/{slug}`; kein Körper; zweiter Aufruf 404; Bestätigung durch Eintippen der Adresse nur in der Oberfläche; keine Voraussetzung „archiviert“ (Entscheidung 3).
4. **Wächter**: `Boardteile` schemagetrieben und transitiv (Spaltenverweise) mit Angabe „Beim Löschen“; `BoardzustandFilterSqlTests` auf die Kindtabellen (Entscheidung 4).
5. **Eine Transaktion unter Sperre der Boardzeile**: Zählen, `UPDATE`, `board.geloescht`, je Platz `aufgabe.board-entfernt`, Commit, Weckruf; der Strom endet sofort (Entscheidung 5).
6. **Oberfläche**: Gefahrenzone in „Einrichten · Allgemein“ und „Löschen …“ in der Archivseite, eine Maske mit den Folgen aus `GET …/loeschfolgen` (Entscheidung 6).

## Konsequenzen

- **Durchsetzung**: (a) `BoardteileTests` mit `Beim Löschen` und `SpaltenverweisProbe` (Entscheidung 4.1); (b) `BoardzustandFilterSqlTests` über die Kindtabellen mit Positivkontrolle (4.2); (c) Integrationstest des Fertig-Kriteriums (Aufgaben: drei, eine auch auf „Bau“; nach dem Löschen: `GET /api/boards/…` 404 für Administrator, Bearbeiter, Eingeladenen, Superadmin und Key, `GET /api/aufgaben/<guid>` der Aufgabe auf „Bau“ nennt nur „Bau“, die beiden anderen bestehen (Superadmin liest sie mit `boards: []`), `board.geloescht` und drei `aufgabe.board-entfernt` bestehen, `board.angelegt` und alle früheren Zeilen unverändert); (d) Zugangsgrenze `sitzung` in der Abtastung (ADR-0064); (e) Strom: offener Strom endet in unter 1 s; (f) Sperrenprobe: Aufgabe anlegen gegen Löschen in beiden Reihenfolgen; (g) Adresse bleibt belegt, `POST /api/boards` → 409.
- **Schwächen, bewusst in Kauf genommen**: Daten bleiben liegen (Löschkonzept offen, siehe Karten); kein Zurückholen in der Oberfläche; nur-hier-Aufgaben sind für Nicht-Superadmins unsichtbar, bis I0128 die Sicht regelt; nicht serialisierte Aufgabenschreiber; die Adresse eines gelöschten Boards bleibt belegt und ist nicht frei zu bekommen.
- **Folgearbeit**: Artboard „Board löschen“ (gestalter, Maske und Gefahrenzone, Zustand in D0008 und Archivseite); Angriffsmatrix (security-reviewer, schmal); I0128 entscheidet die Sicht der Aufgabe ohne Board; die API-Beschreibung nennt die zwei Wege; Glossar „gelöscht (Board)“ beim fachspezialisten.

## Fragen an den PO (Empfehlung gilt ohne Antwort)

1. Aufgaben, die nur auf dem gelöschten Board liegen: **ohne Board lassen (Empfehlung)** — oder beim Löschen ein Zielboard wählen lassen (spätere Interaction)?
2. Zuständige einer Aufgabe ohne Board: sollen sie sie sehen? Gehört zu I0128; Empfehlung: Anleger, Zuständige und Superadmin.
3. Ein aktives Board direkt löschen können, ohne vorheriges Archivieren? **Ja (Empfehlung)**, Bestätigung durch die Adresse.
4. Gelöschte Boards in der Oberfläche **nicht** zurückholbar? **Ja (Empfehlung)**; ein Papierkorb für den Superadmin wäre eine spätere Interaction.
5. Wortlaut „Board löschen …“ trotz weicher Ausführung, Hinweis „lässt sich nicht zurückholen“? **Ja (Empfehlung)**.
