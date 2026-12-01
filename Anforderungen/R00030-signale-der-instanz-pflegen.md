---
id: R00030
status: Neu
datum: 2026-12-01
---

# R00030: Signale der Instanz pflegen

## Beschreibung

Der Superadmin richtet die Signale der Instanz ein, etwa „Ich habe Fragen“ mit einer Farbe aus der Palette der 16 Klassenfarben, ändert ihre Bezeichnung und Farbe und entfernt sie wieder. Die Liste der Signale ist die eine Quelle, aus der jede Aufgabe ihre Signale anbietet; `due` („Fällig“) steht immer als eingebautes Signal am Ende und lässt sich weder ändern noch entfernen. Pflegen darf nur der Superadmin, lesen jeder Angemeldete.

Zahlt ein auf: [Vision](R00000-vision.md) — Superadmin pflegt die instanzweiten Vorgaben; Auftrag „Signale sind in der Instanz definiert, z.B. ‚Ich habe Fragen‘ … je mit Farbe … Fälligkeit wirkt als eingebautes Signal (`due`)“.

### Domänenbezug
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Instanzrecht](../Dokumentation/Domaenenwissen/D00044-instanzrecht.md)
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)
- [Protokollzeile](../Dokumentation/Domaenenwissen/D00024-protokollzeile.md)

Der Begriff „Signal“ selbst fehlt im Glossar (offene Frage an den fachspezialist, siehe unten).

## User Stories

„Eingerichtete Instanz“ heißt: Superadmin und Ablageordner festgelegt (zentrale Hilfe der Testsprache aus #13), keine eigenen Signale; `mi` ist ein Benutzer ohne Superadmin-Recht.

### US-1

**Signal anlegen und umbenennen**

Als Superadmin möchte ich ein Signal „Ich habe Fragen“ mit Farbe einrichten und seine Bezeichnung später ändern, damit alle Boards der Instanz dieselben Signale mit derselben Bedeutung anbieten.

**Szenario: Anlegen, Reihenfolge, Umbenennen**
- **Gegeben** eine eingerichtete Instanz
- **Wenn** ich `fragen` („Ich habe Fragen“, violett) und danach `wartet` („Wartet auf Systemressourcen“, grau) anlege
- **Dann** nennt die Liste der Signale `fragen`, `wartet`, `due` in dieser Reihenfolge
- **Und** ändere ich bei `fragen` die Bezeichnung auf „Fragen offen“ und die Farbe auf blau, nennt die Liste `fragen` mit „Fragen offen“ und blau an derselben Stelle

### US-2

**Signal entfernen**

Als Superadmin möchte ich ein Signal entfernen, das niemand mehr braucht, damit es keiner Aufgabe mehr angeboten wird.

**Szenario: Entfernen**
- **Gegeben** die Signale `fragen` und `wartet`
- **Wenn** ich `fragen` entferne
- **Dann** nennt die Liste nur noch `wartet` und `due`
- **Und** ein zweites Entfernen von `fragen` wird als unbekannt abgewiesen

### US-3

**`due` ist eingebaut**

Als Superadmin möchte ich, dass die Fälligkeit als Signal immer da ist, damit überfällige Aufgaben auf jedem Board gleich auffallen.

**Szenario: `due` lässt sich nicht pflegen**
- **Gegeben** eine eingerichtete Instanz
- **Wenn** ich `due` entfernen, ändern oder neu anlegen will
- **Dann** wird jeder Versuch abgewiesen und `due` steht unverändert als „Fällig“ am Ende der Liste

### US-4

**Nur der Superadmin pflegt**

Als Benutzer `mi` ohne Superadmin-Recht möchte ich die Signale lesen können, damit ich weiß, was ich setzen kann — ändern darf ich sie nicht.

**Szenario: Kein Recht**
- **Gegeben** das Signal `fragen`
- **Wenn** `mi` ein Signal anlegt, `fragen` ändert oder entfernt
- **Dann** wird er wegen fehlenden Rechts abgewiesen, und die Liste ist unverändert
- **Und** die Liste selbst kann `mi` lesen

### US-5

**Im Browser pflegen**

Als Superadmin möchte ich die Signale in den Einstellungen der Instanz pflegen, damit ich dafür keine API-Aufrufe brauche.

**Szenario: Anlegen, Fehler, Entfernen im Browser**
- **Gegeben** eine eingerichtete Instanz und der angemeldete Superadmin im Browser
- **Wenn** ich im Abschnitt „Signale“ „Ich habe Fragen“ mit violett anlege
- **Dann** steht es in der Liste vor „Fällig“, und „Fällig“ trägt „eingebaut“ und bietet weder Ändern noch Entfernen an
- **Und** lege ich „ich habe fragen“ ein zweites Mal an, sehe ich in Worten, dass die Bezeichnung vergeben ist, und meine Eingabe bleibt stehen
- **Und** beim Entfernen fragt die Oberfläche nach und sagt, dass Aufgaben, die das Signal tragen, es als Text ohne Farbe behalten

## Funktionale Anforderungen

- Ein Signal hat Schlüssel, Bezeichnung und Farbe; der Schlüssel ist fest (`^[a-z]([a-z0-9-]{0,22}[a-z0-9])?$`, höchstens 24 Zeichen), „umbenennen“ heißt Bezeichnung ändern.
- Reserviert sind die Schlüssel `due` und `any`.
- Bezeichnung nach Trimmen 1–60 Zeichen, ohne Steuer- und Zeilenumbruchzeichen, eindeutig ohne Beachtung von Groß/Klein, auch gegenüber „Fällig“.
- Farbe ist einer der 16 Palettennamen aus `kd-tokens.css` (`yellow` … `grey`); freie Farben kommen erst mit I0023.
- Höchstens 50 eingerichtete Signale; `due` zählt nicht mit.
- Reihenfolge der Liste ist die Anlegereihenfolge, `due` zuletzt.
- Entfernen ändert keine Aufgabe; ein Schlüssel, den eine Aufgabe noch trägt, erscheint dort als Text ohne Farbe (I0069, I0110).
- Lesen darf jeder Angemeldete; anlegen, ändern und entfernen nur der Superadmin mit Sitzung.

## Nicht-funktionale Anforderungen

- Sicherheit: die Bezeichnung erscheint überall als Text, nie als Markup; dieselbe Rechtegrenze wie „Benutzer anlegen“ (ADR-0020, ADR-0038), keine Angriffsmatrix.
- Betrieb: Protokollzeilen `signal.angelegt`, `signal.geaendert`, `signal.entfernt` mit Schlüssel und Benutzer, `signal.abgewiesen grund=<code>`; die Bezeichnung steht nie im Protokoll.
- Anfragekörper über 16 KiB werden vor dem Lesen abgewiesen (Bestand `Jsonanfrage`).

## Akzeptanzkriterien

Vorgeschlagene Testebene je Kriterium in Klammern; die endgültige nennt der entwickler im Bericht. Alle Kriterien sind heute rot: `/api/signale` gibt es nicht.

### Pflegen

- [ ] Gegeben eine eingerichtete Instanz, wenn der Superadmin `fragen` („Ich habe Fragen“, `violet`) und danach `wartet` („Wartet auf Systemressourcen“, `grey`) anlegt, dann antwortet jedes Anlegen 201, `GET /api/signale` liefert genau `fragen`, `wartet`, `due` („Fällig“, `amber`, eingebaut) in dieser Reihenfolge; ändert er `fragen` auf „Fragen offen“ und `blue`, steht `fragen` mit diesen Werten an erster Stelle, und ein Änderungskörper, der einen `schluessel` mitschickt, wird mit 400 abgewiesen. (Integration gegen den Interactor; Akzeptanztest über den API-Treiber)
- [ ] Gegeben `fragen` und `wartet`, wenn der Superadmin `fragen` entfernt, dann antwortet kanbanE 204, die Liste nennt nur noch `wartet` und `due`, das Protokoll hat eine Zeile `signal.entfernt` mit `fragen` und ohne die Bezeichnung, und ein zweites Entfernen von `fragen` antwortet 404 `signal.unbekannt`. (Integration; Akzeptanztest über den API-Treiber)
- [ ] Gegeben eine eingerichtete Instanz, wenn der Superadmin `due` entfernen oder ändern will, dann antwortet kanbanE 409 `signal.eingebaut`; legt er `due` oder `any` an, 400 `signal.schluessel-reserviert`; danach steht `due` unverändert als „Fällig“ am Ende der Liste. (Integration)

### Abweisen

- [ ] Gegeben das Signal `fragen`, wenn `mi` ein Signal anlegt, `fragen` ändert oder entfernt, dann antwortet kanbanE jeweils 403 `recht.fehlt` und die Liste ist unverändert; `GET /api/signale` antwortet `mi` mit 200 und ohne Sitzung mit 401. (Akzeptanztest über den API-Treiber)
- [ ] Gegeben das Signal `fragen` („Ich habe Fragen“), wenn der Superadmin erneut `fragen` bzw. `nochmal` mit „ich habe fragen“ oder mit „fällig“ anlegt, dann antwortet kanbanE 409 `signal.schluessel-vergeben` bzw. `signal.bezeichnung-vergeben`; der Schlüssel `Fragen` und die Farbe `lila` werden mit 400 `signal.schluessel-ungueltig` bzw. `signal.farbe-ungueltig` abgewiesen; sind 50 Signale eingerichtet, wird das 51. mit 409 `signal.zu-viele` abgewiesen (die Liste hat dann 51 Einträge: 50 und `due`); zwei gleichzeitige Anlegungen von `neu` ergeben genau einmal 201 und einmal 409, nie 500. (Unit für die Wertregeln; Integration gegen SQL Server für Eindeutigkeit, Obergrenze und Gleichzeitigkeit)

### Im Browser

- [ ] Gegeben eine eingerichtete Instanz und der angemeldete Superadmin, wenn er in den Einstellungen der Instanz unter „Signale“ „Ich habe Fragen“ mit violett anlegt, dann steht es vor „Fällig“, „Fällig“ trägt „eingebaut“ und bietet weder Ändern noch Entfernen an; ein zweites „ich habe fragen“ zeigt in Worten, dass die Bezeichnung vergeben ist, und die Eingabe bleibt stehen; die Bezeichnung `<b>x</b>` erscheint als Text; Entfernen fragt nach und nennt, dass Aufgaben es als Text ohne Farbe behalten; `mi` sieht die Einstellungen der Instanz nicht. (Browser-E2E: Browser-Eigenes — Darstellung als Text, Fehlerpfad durch die Oberfläche; kein Hot Path)

## Betroffene Verzeichnisstruktur

- Topic `Signale`: `Source/KanbanE.BL/Signale/` — Wertregeln, Repository mit SQL, Auskunft und Interactors (A00087); Migration in `Source/KanbanE.BL/Migrationen/`.
- Topic `Benutzer`: `Source/KanbanE.BL/Benutzer/Instanzrecht.cs` (+ `DarfSignalePflegen`).
- Host: `Source/KanbanE.Web/Signale/Signaleendpunkt.cs`; Oberfläche in `Source/KanbanE.Web/wwwroot/` (Einstellungen der Instanz, Abschnitt Signale).
- Tests: `Source/KanbanE.BL.Tests/Signale/` (Unit), `Source/KanbanE.BL.IntegrationTests/Signale/`, `Source/KanbanE.AcceptanceTests/Testfaelle/Signale/` und Testsprache.

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (B0356–B0362) und ADR-0038; welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler.

1. **Endpunkt** `GET|POST /api/signale`, `PUT|DELETE /api/signale/{schluessel}` (B0360) — Sitzung, Körpergrenze, JSON an der Grenze, dann der Interactor
2. **Pflegen** (B0359), billig vor teuer:
   - 2.1 Recht (`Instanzrecht.DarfSignalePflegen`); Key → 403, sobald es Keys gibt
   - 2.2 Wertregeln (B0356): Schlüssel, Bezeichnung, Farbe; `due`/`any`
   - 2.3 eine Transaktion (B0357): Zählen und Einfügen unter `UPDLOCK, HOLDLOCK` bzw. Ändern/Löschen; Unique-Verletzung 2627/2601 → 409
   - 2.4 Protokollzeile, Ergebnis
3. **Lesen** (B0358): eingerichtete in Anlegereihenfolge, `due` angehängt
4. **Oberfläche** nach Artboard D0004, Abschnitt Signale (B0361)

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** Bindung in `Webanwendung.cs` neben `Benutzerendpunkt`; Migration; Kontomenü in `index.html` (Eintrag zu den Einstellungen der Instanz nur für den Superadmin).

- `Signalschluessel`, `Signalbezeichnung`, `Signalfarbe` (Operation, pur) — prüfen und liefern den gültigen Wert oder den Abweisungscode.
- `SignalRepository` (Ressource, wirft) — Lesen in Positionsreihenfolge, Anlegen mit Obergrenze, Ändern, Löschen; Unique-Verletzung als Ausgang.
- `SignalAuskunft` (Interactor Lesen) — `Task<Signalliste> LiesAsync()`; die eine Lesestelle für I0067, I0069, I0110.
- `SignalePflegen` (Interactor) — `AnlegenAsync`, `AendernAsync`, `EntfernenAsync` mit `AngemeldeterBenutzer`; Ergebnis als Ausgang, kein Wurf an den Endpunkt.
- `Signal` (DTO, immutable), `Signalliste` (benannte Collection).

### Änderungen an bestehenden Klassen

- `Instanzrecht`: `DarfSignalePflegen`.
- `Webanwendung`/Endpunktbindung, API-Beschreibung (`.Beschreibe/.Fehler`).
- Oberfläche: Kontomenü und neue Ansicht.

### Bauhinweise für den entwickler

- **Rebase nach #13** (I0013 Ablageordner festlegen): die Einrichtungssperre lässt `/api/signale` erst im Schritt `abgeschlossen` durch, und die zentrale Testhilfe „eingerichtete Instanz“ (B0350) ist Ausgangszustand aller Tests dieser Karte. Vor dem Bau auf `main` nach dem Merge von #13 rebasen.
- **Migrationsnummer beim Bau prüfen**: `main` endet bei `0008_benutzer_ereignis.sql`, #13 bringt `0009_ablage.sql` — voraussichtlich `0010_signal.sql`; nächste freie Nummer auf dem Stand nach dem Rebase nehmen.
- **Test zuerst**, in dieser Reihenfolge (Bauhinweis des architekt): Wertregeln (Unit; der Farbtest liest die 16 Namen aus `kd-tokens.css`) → Migration und Repository (Integration gegen SQL Server: Index ohne Groß/Klein, Obergrenze, Gleichzeitigkeit mit Haken zwischen Zählen und Einfügen, nicht nur Threads) → Interactors → Endpunkt mit Protokollzeilen (Akzeptanz) → Oberfläche (Browser).
- **Erst zeichnen, dann bauen**: B0361 erst, wenn der gestalter Artboard D0004 (Abschnitt Signale) gezeichnet hat; Texte der Fehler kommen aus dem Artboard.
- **Körpergrenze** fürs Gate: `Content-Length: 16385` und chunked 1 MiB an `POST` und `PUT` → 413 `anfrage.zu-gross`.
- Zeit über `TimeProvider`; die Bezeichnung nie ins Protokoll (Probe: Markenwort als Bezeichnung, im Log suchen).

## Tests

Nach Skill `test-pyramide` und der Regel „Interactor je Interaction, E2E nur für den Hot Path“.

**Kandidaten für Unit Tests:** `Signalschluessel`, `Signalbezeichnung`, `Signalfarbe` — reine Regeln.
**Integration:** Migration, `SignalRepository`, `SignalAuskunft`, `SignalePflegen` gegen SQL Server.
**E2E:** API-Akzeptanz für die Kriterien 1, 2 und 4; Browser für Kriterium 6 (Text statt Markup, Fehlerpfad durch die Oberfläche).

## Abhängigkeiten

- Abhängig von: R00005 Anmelden und abmelden (I0014, Sitzung); R00028 Ablageordner festlegen (I0013, Einrichtungssperre und Testhilfe — Code noch nicht auf `main`); ADR-0038, ADR-0020, ADR-0017; Architektur A00087, A00021.
- Blockiert: I0110 Signale setzen und zurücknehmen; I0069 und I0067 lesen die Liste.

## Offene Fragen

- Keine für den Bau. Entschieden (Director #22, 2026-12-01, nach Empfehlung des architekt): entfernte Signale bleiben an Aufgaben als Text ohne Farbe; nur die 16 Palettenfarben; Anlegereihenfolge genügt.
- An den fachspezialist: Begriff „Signal“ (eingerichtet, eingebaut) ins Glossar.

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser: der Auftrag verlangt instanzweit gleiche Signale mit Farbe, und heute gibt es keinen Ort, an dem sie definiert sind — I0110 (Signale setzen) hätte nichts, wogegen es prüft. Wenn der Superadmin die Signale in einer Liste pflegt, die jede Aufgabe über dieselbe Auskunft liest, dann bieten alle Boards genau dieselben Signale an, und ein Agent kann vor dem Setzen nachsehen, was es gibt. Weil der Schlüssel fest bleibt und Entfernen keine Aufgabe ändert, zerbricht weder die Filtersprache (`signal:<schlüssel>`) noch die Historie fremder Aufgaben. Weil die Farbe nur aus der Palette kommt, bleibt jede Karte in beiden Themen lesbar, ohne dass der Server Kontrast rechnet. Der Hebel liegt hier, weil die Definition vor dem Setzen kommen muss.

## Missing-Docs

- Keine.

## Notizen

**Verworfene Alternativen** (aus ADR-0038, dort mit Begründung):
- JSON-Einstellungszeile — Eindeutigkeit nur im Code, Wettlauf zweier Schreiber.
- Konfigurationsdatei — der Superadmin pflegt zur Laufzeit, nicht per Neustart.
- Entfernen verweigern, solange eine Aufgabe das Signal trägt, bzw. von allen Aufgaben abziehen — blockiert die Pflege bzw. schreibt in fremde Aufgaben.
- Freie Farbe mit Kontrastprobe — die Probe ist für eine einzelne Farbe gegen beide Seitenflächen unerfüllbar; Klärung gehört zu I0023.

**Außerhalb dieses Slices:** Signale an Aufgaben setzen (I0110), Anzeige an der Karte (I0069), Filter `signal:` (I0067), Umsortieren, freie Farbe (I0023). API-Keys gibt es noch nicht (I0028, I0031); sobald es sie gibt, bekommt ein Key beim Pflegen 403 `recht.fehlt` und liest die Liste mit 200 (ADR-0038, Frage 4) — als Kriterium heute nicht prüfbar.

**Umfang:** I0022: 7 Bubbles — 3 Standardmuster (2h), 4 unklar (2–4h): 14–22h, Hypothesen-Zählung aus der Untergrenze je Bubble, ungemessen (Richtwerte).
