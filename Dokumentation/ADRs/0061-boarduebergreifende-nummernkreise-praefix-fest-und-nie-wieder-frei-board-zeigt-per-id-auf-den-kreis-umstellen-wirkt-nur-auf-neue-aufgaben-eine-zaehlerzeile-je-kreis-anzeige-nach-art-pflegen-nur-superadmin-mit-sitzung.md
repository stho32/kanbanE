# ADR-0061: Boardübergreifende Nummernkreise — Präfix fest und nie wieder frei, Board zeigt per Id auf den Kreis, Umstellen wirkt nur auf neue Aufgaben, eine Zählerzeile je Kreis, Anzeige nach Art, Pflegen nur Superadmin mit Sitzung

**Status**: Akzeptiert
**Datum**: 2026-12-08
**Entscheider**: Claude (autonom, architekt, Karte #25); Fragen 1–4 gelten mit Empfehlung bis zur Antwort des PO
**Kontext-Anforderung**: — (WBS I0025 Boardübergreifende Nummernkreise, D0004; Vision Leitplanken 3, 7, 12; baut auf [ADR-0013](0013-boards-schluessel-nummernkreis-rechte-und-anlegen.md) Entscheidung 2, [ADR-0016](0016-aufgabe-anlegen-aufgabe-platz-oben-zustaendige-und-dialog.md), [ADR-0049](0049-verweise-per-primaerschluessel-zustaendige-per-person-id-anwendung-mit-surrogat-id-ereignisse-neu-per-id-altform-bleibt-schemaregel-als-architekturtest.md))
**Erprobt durch**: Bestand (Code und Migrationen von main 6d770200, ADR-0013-Probe: ein Kreis, 50 Schreiber, jeder zehnte Rollback → `1..n` ohne Lücke); keine neue Probe, weil sich der Mechanismus nicht ändert — nur die Zahl der Boards je Kreis. Die Mehr-Board-Probe ist ein Test des Baus (siehe Durchsetzung).

## Kontext

Der Bestand trägt die Grundlage schon: `dbo.Nummernkreis (Id, Art 'eigen'|'global', Kennung, Letzte)` mit `UQ_Nummernkreis_Art_Kennung`, `Board.StandardNummernkreisId` (FK, `NOT NULL`), `Aufgabe (NummernkreisId, Nummer)` mit gefiltertem `UX_Aufgabe_Nummer`, ein einziger Vergabeort (`Aufgabenanlegeschritt.NummeriereAsync` → `NummernkreisRepository.NaechsteAsync`) und der Anlageort liest den Kreis des Zielboards (`PlatzRepository`: `JOIN Nummernkreis k ON k.Id = b.StandardNummernkreisId`). Anlegen, Ausgliedern (ADR-0056) und jeder künftige Weg nummerieren über dieselbe Stelle. Was fehlt: ein Weg, einen globalen Kreis anzulegen, ein Weg, ein Board darauf umzustellen, die Anzeige `NUM-1` (heute baut `Nummernantwort.Aus` immer `kreis#nummer`; die Leser holen nur `Kennung`, nicht `Art`) und eine Maske im Dialog D0004.

Fertig-Kriterium I0025: Der Superadmin legt „NUM“ an, stellt ihn für „Einkauf“ und „Vertrieb“ ein; je eine neue Aufgabe trägt `NUM-1` und `NUM-2`; vorhandene Aufgaben behalten ihre Nummern; ein zweites „NUM“ und eine Präfixänderung werden abgewiesen.

Szenarien, die den Schnitt treiben:

1. **Eindeutigkeit** — 20 gleichzeitige Anlegungen von „NUM“ ergeben genau einen Kreis, 19 Antworten sind 409.
2. **Nebenläufigkeit** — 50 Schreiber legen auf 5 Boards desselben Kreises Aufgaben an, jeder zehnte Versuch wird zurückgerollt: Nummern `1..n` ohne Doppel und Lücke, p95 des Anlegens bleibt < 300 ms (Leitplanke 12).
3. **Stabilität der Bezeichnung** — `NUM-2` bezeichnet nach Umstellen, Umbenennen und Löschen von Boards weiter dieselbe Aufgabe; das Präfix wird nie anders vergeben.
4. **Umstellen ohne Folgeschäden** — Wird ein Board mit 300 Aufgaben umgestellt, behalten alle 300 ihre Nummer; die nächste neue Aufgabe trägt `NUM-n+1`.

## Optionen

### Entscheidung 1: Wie ein Board seinen Kreis bekommt

**A: `Board.StandardNummernkreisId` bleibt die Zuordnung; der Superadmin ändert sie, der Kreis des Anlageorts wirkt nur auf neue Aufgaben.** Vorteile: nichts Neues im Schema; die Aufgabe trägt ihre Nummer samt Kreis-Id selbst, also bleibt Altes unberührt; der Anlageort liest den Kreis schon heute aus dieser Spalte. Nachteil: keine Historie der Zuordnung in der Zeile (die Board-Historie ADR-0014 fängt das mit einem Ereignis).
**B: Zuordnungstabelle `BoardKreis (BoardId, KreisId, GueltigAb)`.** Vorteil: Historie und „ab Datum“ im Schema. Nachteil: eine Verbindung mehr in jedem Anlegen, zwei Wahrheiten neben der Spalte; Vorrat ohne Szenario, die Historie leistet das Ereignis.
**C: Der Kreis nennt seine Boards (`Nummernkreis.BoardIds` bzw. Tabelle Kreis→Boards).** Nachteil: das Board hätte keinen Pflicht-Default mehr (ein eigener Kreis je Board bleibt Regel), Zyklus Boards ↔ Nummernkreise.

### Entscheidung 2: Vergabe über mehrere Boards

**A: Eine Zählerzeile je Kreis, `UPDATE … OUTPUT` als letzte schreibende Anweisung (Bestand).** Vorteile: Lückenlosigkeit unverändert, kein neuer Mechanismus; die Sperre hält nur bis zum Commit des kurzen Anlegens. Nachteil: alle Boards eines Kreises serialisieren auf einer Zeile; eine Sammelanfrage (bis 5000, `Naechste(kreis, 5000)`) hält den Kreis bis zu ihrem Commit.
**B: `SEQUENCE` je globalem Kreis.** Vorteil: keine Sperre. Nachteil: Lücken bei Rollback (ADR-0013 Probe: 213 von 2000), DDL zur Laufzeit.
**C: Nummernblöcke je Board aus dem Kreis reservieren.** Vorteil: weniger Sperrdruck. Nachteil: Nummern eines Kreises wären nicht mehr zeitlich fortlaufend (`NUM-1`, `NUM-2` im Kriterium verlangt Fortlauf über die Boards) — verletzt das Kriterium.

### Entscheidung 3: Auflösung und Anzeige

**A: Gespeichert wird nur `(NummernkreisId, Nummer)`; die Anzeige entsteht beim Lesen aus `Art` und `Kennung`: eigen `slug#n`, global `PRAEFIX-n`; die Antwort bekommt `art`.** Vorteile: Verweise per Primärschlüssel (Projektregel, ADR-0049); `UX_Aufgabe_Nummer` macht `PRAEFIX-n` instanzweit eindeutig, `slug#n` ebenso; ein Präfix ändert sich nie, also bleibt jede Zeichenkette in Texten gültig. Nachteil: alle Leser joinen `Art` mit (kleine Anpassung an vier Stellen).
**B: Die fertige Anzeige als Spalte an der Aufgabe.** Nachteil: Kopie, die bei jeder Umbenennung des Kreises (hier nie) oder Fehler abweicht; widerspricht ADR-0049.
**C: Globaler Kreis ohne `-`-Form, Anzeige wie eigen (`num#1`).** Nachteil: weicht vom Auftrag und Kriterium (`NUM-1`) ab.

### Entscheidung 4: Unveränderlichkeit des Präfixes

**A: Kein Weg schreibt `Kennung`; zusätzlich Trigger `AFTER UPDATE`, der eine echte Änderung von `Art` oder `Kennung` abweist, und ein Weg `PUT /api/nummernkreise/{praefix}`, der ein abweichendes Präfix mit 409 abweist.** Vorteile: das Kriterium „Änderung wird abgewiesen“ ist über die API prüfbar; die Datenbank hält die Regel auch gegen künftigen Code (Muster `TR_BoardEreignis_Unveraenderlich`, Migration 0003; `AFTER` statt `INSTEAD OF`, damit `UPDATE … OUTPUT INSERTED.Letzte INTO` der Vergabe unberührt bleibt). Nachteil: ein Weg, der nichts ändern kann.
**B: Nur fehlender Weg (404/405).** Nachteil: „abgewiesen“ ist dann kein benannter Fehler, die Maske kann kein „nicht änderbar“ erklären; die Abnahme prüft Abwesenheit statt Verhalten.
**C: Präfix änderbar mit Folgenwarnung (wie Kürzel einer Anwendung, I0201).** Nachteil: widerspricht dem Kriterium und D00005; Nummern in Texten und Commits würden ins Leere laufen.

## Entscheidung

**Gewählt: 1 A, 2 A, 3 A, 4 A.**

1. **Modell.** Ein globaler Kreis ist eine Zeile `dbo.Nummernkreis` mit `Art = 'global'`, `Kennung` = Präfix, `Letzte` = Zähler. Präfixform: 2–8 Zeichen aus `A–Z0–9`, erstes Zeichen ein Buchstabe, Prüfung in der Operation ordinal und ASCII (Bereiche `A–Z`, `0–9`; nicht `\d`, `\w`, `IsLetter`, kein `$`-Anker mit Zeilenumbruch) und als `CHECK` nur für `Art = 'global'` mit `COLLATE Latin1_General_100_BIN2` und `DATALENGTH` statt `LEN` (die Kollation der Datenbank ist CI/PAD SPACE: `NUM` = `num` = `NUM␠`). Kleinbuchstaben werden abgewiesen, nicht umgedeutet. Das Präfix ist nie änderbar und nie wieder frei: es gibt kein Löschen eines Kreises. Zusatz in einer Migration: `CK_Nummernkreis_Praefix` und `TR_Nummernkreis_Kennung_Fest` (`AFTER UPDATE`, mengenbasiert: wirft nur bei echter Änderung von `Art` oder `Kennung` (Vergleich `inserted` gegen `deleted` über die Id), nicht schon bei `UPDATE(Kennung)` — ein Werkzeug, das Vollzeilen mit gleichem Wert schreibt, bricht die Vergabe nicht; bewusst kein `INSTEAD OF`, damit `UPDATE … OUTPUT INSERTED.Letzte INTO` der Vergabe unverändert bleibt; der Trigger fasst `Letzte` nicht an und kostet auf der heißen Zeile nur die Spaltenprüfung — der Zählertest des Baus misst es). Keine Datenmigration: es gibt keine globalen Kreise; jedes Board behält seinen eigenen Kreis. Zweiter Trigger `TR_Nummernkreis_Global_Bleibt` (`AFTER DELETE`, wirft, wenn eine gelöschte Zeile `Art = 'global'` trägt; liegt nicht auf dem heißen Pfad): „nie wieder vergeben“ gilt so auch gegen direktes SQL und künftigen Code (Empfehlung E5 der Angriffsmatrix; der PO entscheidet parallel, ohne Gegenentscheid gilt sie). Vergleich und Auflösung eines Präfixes sind überall ordinal (`StringComparison.Ordinal` im Code, BIN2 in SQL); die Auflösung eines Präfixes zu einer Kreis-Id sucht nur unter `Art = 'global'`, nie unter dem eigenen Kreis eines Boards. `EIGEN` bleibt ein erlaubtes Präfix; nur das Wort `eigen` (genau klein) bedeutet im Körper von `PUT /api/boards/{slug}/nummernkreis` „zurück auf den eigenen Kreis“ (E2, Empfehlung gilt bis zur Antwort des PO).
2. **Zuordnung.** `Board.StandardNummernkreisId` ist die Zuordnung. Der Superadmin stellt ein Board auf einen globalen Kreis oder zurück auf den eigenen Kreis des Boards (`Art 'eigen'`, `Kennung = Slug`; er wird weder gelöscht noch zurückgesetzt, sein Zähler läuft bei Rückkehr weiter, damit nichts doppelt vorkommt). Das Umstellen gilt für Aufgaben, deren Anlegen danach beginnt; jede Aufgabe trägt Kreis-Id und Nummer selbst und behält sie, auch beim Verschieben auf ein anderes Board. Die Umstellung nimmt keine Sperre über das Anlegen hinaus: Der Anlageort liest den Kreis einmal; ein Anlegen, das vor dem Commit der Umstellung seinen Ort gelesen hat, zieht aus dem alten Kreis — das ist eine zulässige Reihenfolge und konsistent, weil Nummer, Ereignis und Antwort denselben `ort.KreisId` verwenden.
3. **Vergabe.** Unverändert: ein Vergabeort, `Naechste(tx, kreis, n)` als letzte schreibende Anweisung. Über Boards hinweg trägt das, weil die Zeile die einzige Serialisierung ist und die Sperre nur bis zum Commit des Anlegens (eine Aufgabe) hält. Sperrreihenfolge für die Umstellung: Board-Zeile zuerst, danach nur lesend der Kreis (`Art`-Prüfung) — kein Zyklus mit dem Anlegen (Spalte, …, Zähler zuletzt). Lückenlosigkeit und Nie-Wiederverwenden bleiben; Rollback nimmt die Nummer mit. Zusatz: Sammelanfragen mit einem globalen Kreis halten den Zähler bis zu ihrem Commit; die Obergrenze 5000 gilt weiter, ein Test misst die Wartezeit der Nachbarboards.
4. **Auflösung und Anzeige.** Gespeichert wird nie eine Anzeige. Lesen liefert `Nummernantwort(art, kreis, nummer, anzeige)`, Anzeige `NUM-1` für global, `slug#n` für eigen; `art` ist neu und additiv. `Kartennummer`, `Anlageort`, `AngelegteAufgabe` und `LiesKopf` tragen `Art` mit. Eindeutig instanzweit sind `(Art, Kennung, Nummer)`; da `Kennung` je Art eindeutig ist und die Formen `slug#n` und `PRAEFIX-n` sich im Trennzeichen unterscheiden (Slug enthält nie `#`, Präfix nie `-`), ist jede Anzeige genau einer Aufgabe zugeordnet. Einen Weg „Aufgabe über ihre Nummer finden“ gibt es heute nicht (Adresse trägt die GUID, R00042) und kommt nicht mit dieser Karte; kommt er (Suche, Links in Texten), löst er `Art`+`Kennung`+`Nummer` über `UX_Aufgabe_Nummer` auf, prüft die Sichtbarkeit wie jedes Lesen der Aufgabe (nicht sichtbar → 404 wie nicht vorhanden) und verweist weiter per Id.
5. **Wege und Recht.** Pflegen nur Superadmin mit Sitzung (wie Git-Remotes: kein `.AuchMitKey()`, ein Key bekommt 403 vor dem Weg; `Instanzrecht.DarfNummernkreisePflegen` ist ein reines Prädikat `IstSuperadmin ∧ Zugang = Sitzung` — zweite Schicht neben der fehlenden Key-Markierung, wie `DarfKuerzelAendern`; ein Architekturtest sichert beides: kein `.AuchMitKey()` an den vier Wegen und die Sitzungsprüfung im Prädikat. Reihenfolge der Abweisung an jedem Weg: Recht → Typ (415) → Größe (413) → JSON-Form (400) → Präfix-Form (400) → Existenz (404) → Gleichheit oder Vergeben (200/409); „Recht vor Existenz“ heißt: ein Nicht-Superadmin bekommt für Unbekanntes, Papierkorb und Vorhandenes dieselbe 403):
   - `POST /api/nummernkreise` `{ "praefix": "NUM" }` → 201 mit dem Kreis; 400 `nummernkreis.praefix-ungueltig`; 409 `nummernkreis.praefix-vergeben`; 403 `recht.fehlt | anmeldung.sitzung-erforderlich`.
   - `GET /api/nummernkreise` (nur Superadmin, Sitzung) → globale Kreise mit `praefix`, `letzte`, zugeordnete Boards (Slug, Titel; Zahl, bei vielen Boards seitenweise) und die Zahl der Aufgaben.
   - `PUT /api/nummernkreise/{praefix}` `{ "praefix": "…" }` → 200, wenn gleich (nichts geändert), 409 `nummernkreis.praefix-unveraenderlich`, wenn abweichend, 404 `nummernkreis.unbekannt`.
   - `PUT /api/boards/{slug}/nummernkreis` `{ "kreis": "NUM" }` oder `{ "kreis": "eigen" }` → 200 mit `Kreisantwort(art, kennung, naechste)`; 404 `board.unbekannt` / `nummernkreis.unbekannt`; 403 wie oben. Der Körper nennt das Präfix; der Weg löst es am Rand einmal in die Id auf, gespeichert wird die Id (ADR-0049). Ein Board im Papierkorb (`GeloeschtAm`) wird mit 404 abgewiesen.
   - Jeder Körper: Byte-Grenze, `anfrage.zu-gross` 413 und `anfrage.kein-json` 415 wie die Pflegewege des Anwendungsregisters (Grenzprobe fürs Gate: Content-Length und chunked; kein neues Limit, die bestehende kleine Grenze der Pflegewege).
6. **Topics und Datenhoheit.** `Nummernkreise` schreibt `dbo.Nummernkreis` allein (neu: `GlobalenAnlegen(tx, praefix)`, `PraefixPruefen`, lesend `LiesGlobale`). `Boards` schreibt `Board.StandardNummernkreisId` allein: neuer Unterordner `Boards/Nummernkreiszuordnung` ([A00109](../Architektur/A00109-boarduebergreifende-nummernkreise.md)) mit `BoardNummernkreisSetzen` (Integration, eine Transaktion: Board sperren, Kreis lesen, Spalte setzen, `GeaendertAm/-VonBenutzerId`, Ereignis `board.nummernkreis-gesetzt` mit alter und neuer Kreis-Id, Commit) und dem Lese-Repository der Liste (Boardzahl und Zuordnungen: `Boards` joint lesend `Nummernkreis`, nie umgekehrt — die Abhängigkeit bleibt Boards → Nummernkreise, kein Zyklus nach ADR-0054). Kein Fremdschlüssel neu; `FK_Board_Nummernkreis` besteht.
7. **Ereignisse und Protokoll.** Board-Historie: `board.nummernkreis-gesetzt` (Ids, keine Texte; Anzeige beim Lesen). Der Strom meldet nichts (die Karten ändern sich nicht). Kreis anlegen: Protokollzeile `nummernkreis.angelegt` mit Präfix und Benutzer-Id (Präfix ist kein Inhalt einer Aufgabe, Leitplanke 11).
8. **Oberfläche.** Neuer Abschnitt „Nummernkreise“ in D0004 (die Navigation führt ihn schon als Eintrag; im Artboard fehlen Abschnitt und Zustände). Ablauf: Liste der Kreise (Präfix, aktueller Stand, Zahl der Boards, Beispiel „nächste: NUM-3“), „Nummernkreis anlegen“ als Dialog (Präfix-Feld, Hinweis „Das Präfix lässt sich später nicht ändern und wird nie wieder vergeben“, Fehler in Worten), je Kreis „Boards zuordnen“ mit der Boardsuche (A00053; 1000 Boards, nie die ganze Liste auf einmal) und je Zeile „auf eigenen Kreis zurück“; Vorab-Hinweis vor dem Bestätigen („Vorhandene Aufgaben behalten ihre Nummern; neue Aufgaben auf ‚Einkauf‘ bekommen ab jetzt NUM-n.“). Boardadministratoren sehen den Kreis ihres Boards nur lesend (Info, kein Schalter). Pflichtzustände: leer, lädt, Ladefehler, Fehler je Feld, sendet (Sperre gegen Doppelklick), nicht änderbares Präfix (gesperrtes Feld), 360 px.

**Verworfen:** Zuordnungstabelle mit Gültigkeit (1 B), Kreis→Boards (1 C), SEQUENCE und Blockreservierung (2 B/C), Anzeige als Spalte (3 B), Kreis löschbar oder Präfix wiederverwendbar, änderbares Präfix (4 C).

## Konsequenzen

**Positiv:**
- Kaum neuer Mechanismus: Zähler, Anlageort, Vergabeort und `UX_Aufgabe_Nummer` bleiben; neu sind Pflegewege, Anzeige nach Art und ein Trigger.
- Jede Aufgabe trägt ihre Nummer selbst; Umstellen, Umbenennen und Löschen eines Boards lassen `NUM-2` bestehen.
- Das Präfix ist durch API, Operation und Datenbank dreifach fest.

**Negativ / Inkauf zu nehmen:**
- Eine Zählerzeile je globalem Kreis serialisiert alle seine Boards; bei Lastprofil (10–20 Nutzer) ist das ohne Wirkung (ADR-0013: 157 Vergaben/s auf einer Zeile), und die Richtungsfrage `SEQUENCE` (Preis: Lücken) bleibt wie in A00025 benannt.
- Ein Board kann Karten mit gemischten Bezeichnungen tragen (`einkauf#5`, `NUM-1`); das ist gewollt (vorhandene Nummern bleiben).
- Die Zahl der Kreise wächst nur; kein Entfernen. Fehlbelegte Präfixe bleiben vergeben.
- Zählerlücken sind für Nutzer anderer Boards sichtbar (`NUM-1`, `NUM-3`): sie ahnen Aktivität anderswo, nie Inhalt (Seitenkanal gering, siehe Sicherheitshinweis in A00109).

**Durchsetzung (Makro):**
- Integrationstest: 20 parallele `POST /api/nummernkreise` mit „NUM“ → eine 201, 19 × 409 `praefix-vergeben`, eine Zeile.
- Integrationstest: 50 parallele Aufgaben auf 5 Boards desselben Kreises mit jedem zehnten Rollback → `1..n`; Zähler-UPDATEs je Aufgabe = 1 (je Sammelanfrage = 1).
- Integrationstest: Board mit 3 Aufgaben (`einkauf#1..3`) wird umgestellt → die drei Nummern unverändert, die vierte Aufgabe trägt `NUM-1`; zurückgestellt → `einkauf#4` (Zähler läuft weiter, nichts doppelt).
- Integrationstest: Aufgabe auf `vertrieb` angelegt, `vertrieb` umgestellt, Aufgabe auf anderes Board verschoben → Nummer bleibt.
- Integrationstest: `UPDATE dbo.Nummernkreis SET Kennung = …` scheitert am Trigger, `SET Letzte = Letzte + 1` nicht (nur Test mit direktem SQL).
- Akzeptanztest (Treiber, Wortlaut des Kriteriums): „NUM“ anlegen, `einkauf` und `vertrieb` einstellen, je eine Aufgabe → `NUM-1`, `NUM-2`; zweites „NUM“ → 409; `PUT /api/nummernkreise/NUM` mit „NEU“ → 409; alle vier Pflegewege mit API-Key und mit `mi` → 403; Anzeige nach Art in `GET`-Antworten von Karte und Aufgabe.
- Architekturtest R4: kein Topic außer `Boards` schreibt `Board.StandardNummernkreisId`, kein Topic außer `Nummernkreise` schreibt `Nummernkreis`; `Nummernkreise` verweist nie auf `Boards` (Zyklus).
- Integrationstest Trigger (direktes SQL): `SET Art = Art, Kennung = Kennung, Letzte = Letzte + 1` geht, `SET Kennung = 'NEU'` scheitert; die echte Vergabeanweisung (`UPDATE … OUTPUT INSERTED.Letzte INTO`) läuft mit Trigger; `DELETE` einer ungenutzten globalen Zeile scheitert, eine `eigen`-Zeile ohne Verweise nicht anders als heute.
- Integrationstest Vergleich: `PUT /api/nummernkreise/num` und `…/NUM%20` → 404 (nicht 200 „gleich“); `{"kreis":"vertrieb"}` an `einkauf` → 404 (Auflösung nur `Art = global`); `CHECK` weist `NUM␠` und `ＮＵＭ` ab.
- Architekturtest R13: `DarfNummernkreisePflegen` verlangt Sitzung und Superadmin, die vier Wege tragen kein `.AuchMitKey()`; Wegtest: Reihenfolge Recht → Typ → Größe → Form → Existenz, `mi` bekommt für `xy` und vorhandenes Präfix byte-gleich 403.
- Unit-Test `Praefix`: `NUM`, `A1`, `AB12CD34` gültig; `num`, `N`, `1AB`, `NUM-1`, `NU M`, `N#M`, 9 Zeichen, leer ungültig.

## Pre-Mortem

| Wir sind gescheitert, weil … | Früh-Indikator | Gegenmaßnahme im Entwurf |
|---|---|---|
| ein globaler Kreis mit vielen aktiven Boards das Anlegen verlangsamt | Lock-Wartezeit der Zähler-Anweisung, p95 des Anlegens > 150 ms | Zähler zuletzt, kurze Transaktion; Richtungsfrage `SEQUENCE` aus A00025 bleibt der Rückweg |
| die Maske beim Zuordnen von 300 Boards 300 Einzelrufe schickt | Zahl der Rufe je Zuordnung | Maske ordnet Boards einzeln und sichtbar zu, Boardsuche begrenzt; ein Sammelweg erst bei Bedarf (Frage 4) |
| ein Leser `Art` vergisst und `NUM#1` oder `num-1` zeigt | Test „Anzeige je Art“ rot in Karte, Aufgabe, Quellverweis, Anlegeantwort | `Nummernantwort.Aus(art, kreis, nummer)` ist die einzige Bauform; Architekturtest „kein `$"{…}#{…}"` außerhalb“ |
| ein Präfix kollidiert mit künftigen Wörtern in Texten („OK-1“) | Beschwerden, falsche Treffer einer späteren Verlinkung | Präfixform schränkt nicht ein; eine künftige Verlinkung löst nur bekannte Präfixe aus `dbo.Nummernkreis` auf, nie ein Muster |
| zwei Superadmins stellen dasselbe Board gleichzeitig um | zwei `board.nummernkreis-gesetzt` mit unterschiedlichem Ziel | Board-Zeile gesperrt; letzte Wahl gilt, beide Ereignisse stehen in der Historie |
| der `AFTER UPDATE`-Trigger die Vergabe auf der heißen Zeile verlangsamt oder `OUTPUT INTO` stört | 157 Vergaben/s aus ADR-0013 sinken im Zählertest um mehr als die Hälfte | `AFTER` statt `INSTEAD OF`; fällt der Test, entfällt der Trigger, die Abwesenheit eines Schreibwegs und Architekturtest R4 bleiben |
| ein Rollback beim Umstellen lässt die Spalte halb gesetzt | Zeilenzahl-Test nach Fehlerhaken | Spalte, `Geaendert*` und Ereignis in einer Transaktion |

## Offene Fragen (mit Empfehlung)

1. **Präfixform** — 2–8 Zeichen `A–Z0–9`, mit Buchstabe beginnend? Empfehlung: ja (lesbar neben `slug#n`, Trennzeichen eindeutig). PO.
2. **Zurück auf den eigenen Kreis erlaubt?** Empfehlung: ja, Zähler läuft weiter. PO.
3. **Kreis später entfernbar, wenn nie benutzt (`Letzte = 0`, keine Boards)?** Empfehlung: nein in dieser Karte (Präfix bleibt vergeben); später nur als eigene Anforderung. PO.
4. **Sammelzuordnung („alle Boards der Anwendung X“)?** Empfehlung: nein, Einzelzuordnung mit Boardsuche genügt für 1000 Boards und seltene Pflege. PO.
5. **Darf ein Boardadministrator den Kreis seines Boards umstellen?** Der Auftrag nennt nur den Superadmin; Empfehlung: nein. PO.

## Ergänzungsvermerk

**2026-12-08 (architekt, Karte #25, Abgleich mit [Angriffsmatrix-I0025](../Sicherheit/Angriffsmatrix-I0025.md) und Bericht 25-security-reviewer-1):** bindend aufgenommen: E1 Reihenfolge der Abweisung (Entscheidung 5), E4 Trigger mengenbasiert und nur bei echter Änderung, `AFTER UPDATE` auch in Option A der Entscheidung 4 (Hinweis des planers, Entscheidung 1), E7 Recht als Prädikat `IstSuperadmin ∧ Sitzung` mit Architekturtest (Entscheidung 5), ordinaler Vergleich und Auflösung nur unter `Art = 'global'`, `CHECK` mit BIN2 und `DATALENGTH` (Entscheidung 1, E2 vom PO entschieden). E5 `AFTER DELETE`-Schutz globaler Kreise aufgenommen; der PO hat E2 und E5 am selben Tag wie empfohlen entschieden (`AI-Team/po-entscheidungen.md`, Commit 8bb234ee). Die Entscheidung selbst (1 A, 2 A, 3 A, 4 A) ist unverändert.

## Quellen / Bezuege

- WBS `Dokumentation/Planung/kanbane.md`, I0025 (Zeile 289), I0049, I0094; Vision Leitplanken 3, 7, 11, 12; Domänenwissen D00005 Nummernkreis
- Code (main 6d770200): `KanbanE.BL/Nummernkreise/NummernkreisRepository.cs`, `Aufgaben/Aufgabenanlegeschritt.cs`, `Boards/Platzierung/PlatzRepository.cs`, `Migrationen/0003_boards.sql`, `0006_aufgabe.sql`, `KanbanE.Web/Nummernantwort.cs`, `Anwendungsregister/Remoteendpunkt.cs` (Pflegen nur mit Sitzung)
- Verwandt: [ADR-0013](0013-boards-schluessel-nummernkreis-rechte-und-anlegen.md), [ADR-0016](0016-aufgabe-anlegen-aufgabe-platz-oben-zustaendige-und-dialog.md), [ADR-0049](0049-verweise-per-primaerschluessel-zustaendige-per-person-id-anwendung-mit-surrogat-id-ereignisse-neu-per-id-altform-bleibt-schemaregel-als-architekturtest.md), [ADR-0056](0056-teilaufgabe-ausgliedern-ein-weg-an-der-teilaufgabe-anlegen-und-entfernen-in-einer-transaktion-rechte-am-zielboard-verweis-per-primaerschluessel-ohne-rueckgaengig.md), [A00025](../Architektur/A00025-nummernkreise.md), [A00109](../Architektur/A00109-boarduebergreifende-nummernkreise.md)
