# ADR-0065: Board umbenennen — nur der Titel, der Slug bleibt Adresse und Kennung des eigenen Kreises, Titel nicht eindeutig, Sperre auf der Boardzeile und letzter Schreiber gewinnt, Ereignis `board.umbenannt` mit Weckruf ohne Titel, nur Administrator mit Sitzung, `PUT /api/boards/{slug}/titel`

**Status**: Akzeptiert — Fragen an den PO unten mit Empfehlung (ohne Antwort gilt die Empfehlung)
**Datum**: 2026-12-08
**Entscheider**: Claude (autonom, architekt, Karte #83 I0083, Lauf 83-architekt-1)
**Kontext-Anforderung**: — (WBS I0083 Board umbenennen, D0008; Vision Leitplanken 3, 6, 12; ADR-0013 Schlüssel und Slug; Projektregel „Verweise per Primärschlüssel“)
**Erprobt durch**: — (Bestand per Lesen belegt; jede Festlegung ist am Bau je Test prüfbar, keine Annahme braucht eine Wegwerf-Probe)
**Ergänzt**: ADR-0013 (Slug unveränderlich, jetzt mit Grund und Folgen), ADR-0030 (Weckruf-Muster), ADR-0046 (Rechtestufen, 404/403), ADR-0049 (Werte in Ereignissen), ADR-0061 (Kreis eines Boards), ADR-0064 (Einordnung eines neuen Schreibwegs nach der Regel für Keys)

## Kontext

**Bestand (Code auf `main` ee99c894, gelesen 2026-12-08; `karte/30` und `karte/31` mitgelesen)**:

- `dbo.Board (Id, Slug, Titel NVARCHAR(200), StandardNummernkreisId, …Audit, GeloeschtAm)`; `UQ_Board_Slug`, **kein** Index auf `Titel` (`Migrationen/0003_boards.sql`). Der Slug wird beim Anlegen aus dem Titel abgeleitet (`Boardtitelpruefung.LeiteSlugAb`), danach nie mehr; `Slug` und `Titel` sind zwei Spalten, **nichts im Code leitet den Slug später wieder aus dem Titel ab**.
- Der Titel steht nur in der Boardzeile und wird bei jedem Lesen frisch gelesen (`RechteRepository`, `BoardsuchRepository`, `Boardeintrag`, `Nummernkreiszuordnung`-Liste, Boardsicht, Umschalter, Aufgabenfenster „weitere Boards“, Liste verwaister Boards). Kein Zwischenspeicher im Server; im Browser nur die Anzeige im Umschalter (`board-anlegen.js` `nenneBoard`).
- Der Slug trägt drei Dinge: die **Adresse** (`#/board/entwicklung`, `/api/boards/{slug}`, Strom `?board=`), die **Kennung des eigenen Kreises** (`dbo.Nummernkreis.Kennung = Slug`, Anzeige `entwicklung#12`) und die Meldungen des Stroms (`board` im Rahmen). Die Kennung jedes Kreises ist durch `TR_Nummernkreis_Kennung_Fest` (Migration 0032, Fehler 50002) auch gegen direktes SQL unveränderlich. Verweise **auf** das Board laufen überall per `BoardId` (ADR-0049; Aufgaben, Plätze, Rechte, Nutzung).
- Schreibwege am Board: Anlegen (`BoardAnlegen`), Info setzen (`BoardInfoSetzen`, Version, Takt, Strom `info.geaendert`), Nummernkreis zuordnen (`BoardNummernkreisSetzen`, nur Superadmin mit Sitzung, Sperre `UPDLOCK` auf der Boardzeile, Ereignis `board.nummernkreis-gesetzt`, kein Strom), Rechte (`Rechteendpunkt`, nur Sitzung, Administrator). Die Tabelle `dbo.Board` schreibt **nur** `BoardRepository` (Architekturtest R4 `…_Boardtabelle_hat_genau_ein_schreibendes_Repository`); Ereigniswerte entstehen nur an den bekannten Schreibstellen (R4-Liste in `ArchitekturTests`).
- Historie: `dbo.BoardEreignis (Nr, BoardId, Art VARCHAR(64), AlterWert, NeuerWert, …)` ohne Prüfung auf `Art`, nur anhängend (Trigger). `board.angelegt` trägt `{titel}`; der Strom (`Strommeldung.ZusatzfelderJeArt`) kennt `board.angelegt` und die Rechte, **nie** Inhalte (Angriffsmatrix I0070 R1–R3).
- Rechte: `RechteRepository.Darf(benutzer, board, Administrator)` ist wahr für `board.Recht >= Administrator` **oder** `IstSuperadmin`; nicht sichtbar → 404, sichtbar mit zu geringer Stufe → 403 `recht.fehlt` (ADR-0015, ADR-0046).
- Oberfläche: Der Titel erscheint in Kopfzeile (`#boardsicht-titel`), Seitentitel und Umschalter. Eine Maske zum Ändern gibt es nicht; die Seite „Rechte“ trägt eine Navigation „Einrichten“ mit gesperrten Einträgen (`index.html`). Für D0008 liegt **kein** Artboard (`Dokumentation/Wireframes` ohne `D0008.dc.html`; WBS nennt `BoardEinrichten.html`).
- `karte/31` (ADR-0064): Die Vorgabe jedes Wegs ist „nur Sitzung“; `.AuchMitKey()` je Weg nach einer Regel mit drei Bedingungen. `karte/30` (ADR-0063) ändert nur Key-Auflösung. Migration: `0033` ist belegt (`karte/30`); **diese Karte braucht keine** (siehe Entscheidung 3).

**Kräfte**: Kriterium: Titel „Bau“, Adresse `#/board/entwicklung` und `entwicklung#12` bleiben gültig. Ein Lesezeichen, ein Commit-Text oder ein Gespräch („`entwicklung#12`“) außerhalb des Systems lässt sich nicht nachziehen. Ein Umbenennen darf keinen Leser stören (kein halber Titel, keine Sperre fürs Lesen). Ein Angriff über den Titel (Fremdtext in Anzeige, Umschalter, Historie) darf nichts Neues eröffnen.

## Optionen

### Entscheidung 1 — Was ist umbenennbar

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Nur der Titel. Slug (Adresse und Kennung des eigenen Kreises) bleibt, wie beim Anlegen vergeben.** Gewählt | Kriterium wörtlich; keine Weiterleitung, keine Alias-Tabelle, kein Eingriff in den unveränderlichen Kreis; Strom-Abonnenten, Lesezeichen und `entwicklung#12` bleiben ohne weiteres Zutun gültig; keine Migration | Titel und Adresse können auseinanderlaufen („Bau“ unter `entwicklung`); ein neues Board „Entwicklung“ bekommt 409 `board.adresse-vergeben` (Slug nie wieder frei, ADR-0013) |
| B | Titel und Slug wechseln, der alte Slug bleibt als Alias | Adresse folgt dem Namen | Kennung des eigenen Kreises bleibt trotzdem alt (Trigger 50002) → `entwicklung#12` und neue Adresse laufen auseinander, **oder** der Trigger fällt; Alias-Tabelle, Weiterleitung für Seite, API und Strom; zwei Namen für ein Board in jedem Fremdtext |
| C | Slug nur für den Superadmin „mit Warnung“ änderbar (Muster Kürzel, PO #202) | gleiche Regel wie Kürzel | die Kürzel-Regel gilt Werten, **auf die per Wert verwiesen wird** (Anwendungskuerzel in Herkünften); den Slug nutzt kein Verweis im System, ihn nutzen Menschen und Werkzeuge außerhalb — dort hilft keine Warnung; das Ziel ist ohne Kriterium |

**Einordnung der Projektregel „Verweise per Primärschlüssel, Kürzel änderbar mit Warnung“**: Sie gilt nicht für den Slug. Der Slug ist kein Verweis (alle Verweise laufen per `BoardId`), sondern Adresse und angezeigte Kennung; ihre Stabilität ist der Zweck (ADR-0013 F33). Ein späterer Wunsch „Adresse ändern“ ist ein eigener Fall (B oder C) mit eigener Karte, nicht Teil von I0083.

### Entscheidung 2 — Was als Titel gilt

**A (gewählt)**: dieselbe Prüfung wie beim Anlegen (`Boardtitelpruefung.Pruefe`: getrimmt, 1–100 Codepunkte, Einzeiler ohne Steuerzeichen, mit mindestens einem Zeichen, das eine Adresse ergäbe), die abgeleitete Adresse wird verworfen. Stärke: eine Regel dafür, was ein Board heißen darf; kein neuer Code; Fehlercodes bleiben `board.titel-leer | -zu-lang | -ohne-adresse | -ungueltig`. Schwäche: „🚀“ ist auch als neuer Name abgewiesen, obwohl der Slug fest ist (Frage 2). **B** nur Länge und Zeichen prüfen: erlaubt Symbole-Titel, aber ein zweites Regelwerk für denselben Wert, und ein später gewünschtes Anlegen mit demselben Titel ginge nicht.

### Entscheidung 3 — Eindeutigkeit des Titels

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Nicht eindeutig. Identität ist `Id`/Slug; Listen sortieren nach Titel, dann Id (heute schon: `ORDER BY b.Titel, b.Id`).** Gewählt | keine Migration, kein neuer Fehlerfall, **kein Orakel** über nicht sichtbare Boards (ein 409 „Titel vergeben“ verriete, dass ein fremdes Board so heißt); das Anlegen prüft den Titel ohnehin nicht, nur den Slug | zwei Boards „Bau“ in derselben Liste eines Benutzers sind möglich und nur an der Adresse zu unterscheiden |
| B | Eindeutig je Instanz (UNIQUE auf `Titel`, ordinal oder CI) | Namen sind Adressen für Menschen | Migration auf Bestandsdaten (Titel gleicher Boards möglich, `Titel` ist 200 breit, Index-Grenze), Orakel auf nicht sichtbare Boards, Rennen beim Umbenennen, Anlegen müsste ebenfalls prüfen — ein Bruch von ADR-0013 |
| C | Eindeutig unter den für den Aufrufer sichtbaren Boards | kein Orakel | gilt nur für diesen Aufrufer; zwei Administratoren verschiedener Kreise erzeugen trotzdem Doppelte; eine Prüfung ohne Garantie ist schlechter als keine |

Härtung (Sollte, nicht Pflicht): zeigt eine Liste zwei sichtbare Boards mit gleichem Titel, nennt die Oberfläche den Slug als Nebenzeile (Gestalter entscheidet am Artboard).

### Entscheidung 4 — Gleichzeitigkeit

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Eine Transaktion: Boardzeile mit `UPDLOCK, ROWLOCK` sperren (Muster `BoardNummernkreisSetzen`), den **aktuellen** Titel unter der Sperre lesen, ordinal vergleichen, `UPDATE` mit `GeaendertAm`/`GeaendertVonBenutzerId`, Ereignis, Commit, dann Weckruf. Letzter Schreiber gewinnt.** Gewählt | zwei gleichzeitige Umbenennungen laufen nacheinander; die Historie ist eine lückenlose Kette (`alt₂ = neu₁`); Leser werden nicht blockiert (`UPDLOCK` blockiert nur andere Aktualisierer); kein Versionsfeld, keine neue Spalte | wer ein veraltetes Feld speichert, überschreibt eine fremde Umbenennung ohne Warnung; die Oberfläche zeigt den neuen Titel über den Weckruf, die Historie bewahrt den alten |
| B | `version` oder erwarteter alter Titel im Körper, 409 bei Abweichung (Muster Info, Aufgabe) | kein stilles Überschreiben | ein Feld von 100 Zeichen ist billig neu zu tippen und im Kopf der Seite sichtbar; neue Spalte oder Vergleich auf den alten Titel (Orakel-frei, aber eine Fehlerart mehr in Weg, Maske und Tests) für einen seltenen Fall |
| C | Optimistisch mit `WHERE Titel = @alt` ohne Sperre | keine Sperre | Rennen entscheidet die Historie nicht; zweiter Versuch nötig |

**Lesen während des Umbenennens**: der Titel ist ein Wert in einer Zeile; ein Leser sieht unter dem Standard-Lesen den alten **oder** den neuen Titel, nie einen gemischten. Ein Leser, der Titel und Karten in einer Antwort liefert, ist an keiner Stelle auf Gleichheit zwischen beiden angewiesen (Karten tragen keinen Boardtitel).
**Gleicher Titel (ordinal nach dem Trimmen)** → `Unveraendert`, 200, **kein** Ereignis, kein Weckruf, `GeaendertAm` bleibt (wie Info). Ein Wechsel nur der Groß-/Kleinschreibung ist eine Änderung.
**Board gelöscht oder Recht entzogen zwischen Prüfung und Sperre**: die Prüfung läuft **in** der Sperre (Sichtbarkeit und Stufe werden dort gelesen) → 404/403 wie beim Aufruf danach.

### Entscheidung 5 — Historie, Strom, Live

**Festlegung**: `BoardEreignis` bekommt die Art `board.umbenannt` mit `AlterWert {titel}` und `NeuerWert {titel}` — der Titel ist ein Wert, kein Verweis (wie `board.angelegt`, `aufgabe.angelegt`; ADR-0049); `BenutzerId`, `PersonId`, Zeitpunkt der Uhr. Nach dem Commit meldet `IEreignisverteiler.MeldenAsync` `board.umbenannt` in den Strom **dieses** Boards (`Strommeldung.ZusatzfelderJeArt["board.umbenannt"] = []`: Rahmen `id, art, board, zeit`, **kein Titel**). Der Slug bleibt, die offenen Ströme bleiben gültig; wer den Strom hat, holt den Titel mit dem Lesen des Boards (Rechtsprüfung wie immer, Sichtbarkeit sofort).
**Oberfläche live**: die offene Boardsicht lädt bei `board.umbenannt` nur den Titel nach (Kopfzeile, Seitentitel, Umschalter, höfliche Ansage), ohne Karten und Fokus anzufassen. Nicht live (bleibt bis zum nächsten Laden): Umschalter-Liste und Suche anderer Seiten, „weitere Boards“ im Aufgabenfenster, die Nummernkreisliste des Superadmin. Der Titel kann dort veraltet sein, **die Adresse nie**.
Verworfen: Weckruf an alle Boards des Benutzers (es gibt keinen Strom je Benutzer, Leitplanke 12 hält den Strom je Board); Titel im Weckruf (Angriffsmatrix I0070 R1–R3).

### Entscheidung 6 — Recht und Zugang

**Festlegung**: Administrator des Boards (oder Superadmin, wie `Darf`), **mit Sitzung**. Reihenfolge der Abweisung: nicht sichtbar → 404 `board.nicht-gefunden`; sichtbar mit zu geringer Stufe → 403 `recht.fehlt`; dann Typ (415), Größe (413), JSON-Form (400), Titel (400), danach 200. Das Recht liegt vor dem Körper, damit ein Unberechtigter weder liest noch prüft noch erfährt, ob ein Titel gültig wäre.
**Einordnung nach der Regel von ADR-0064** (drei Bedingungen für `.AuchMitKey()`): (1) Fachdatum unter Boardrecht — ja; (2) ein Agent braucht den Weg für die Arbeit an Karten oder zum Nachschlagen — **nein** (Agenten legen Boards an, PO #49, und setzen den Info-Text, PO #176; das Umbenennen gehört zur Pflege des Boards durch Menschen); (3) größter Schaden eines gestohlenen Keys — ein umbenanntes Board, ohne Ausweis, Rechte oder Instanz zu berühren — ja. Die Bedingungen gelten gemeinsam → **kein** `.AuchMitKey()`: mit Key 403 `anmeldung.sitzung-erforderlich` durch die Vorgabe, ohne weiteren Code. Öffnen später = eine Zeile am Weg und ein Eintrag in der festen Liste von ADR-0064; ein zweites Schloss im Baustein braucht der Weg nicht (er ist kein Instanzweg).
**Reihenfolge der Karten**: unabhängig von `karte/31`; nach dem Zusammenführen läuft die Abtastung der Zugangsgrenze (`api.endpunkt … zugangsgrenze=sitzung`, A00063) über den neuen Weg ohne Änderung.

### Entscheidung 7 — Weg und Körper

**A (gewählt)**: `PUT /api/boards/{slug}/titel` mit `{"titel": "Bau"}` → `200 {slug, titel}` (auch bei `Unveraendert`); Körper höchstens 2 KiB (100 Codepunkte, im Worst-Case als `\uXXXX`-Paare ≈ 1,2 KiB; `413 anfrage.zu-gross`), `415 anfrage.kein-json`. Stärke: idempotent, Teilressource wie `…/info`, `…/nummernkreis`; **ein Recht je Weg** (Administrator hier, Superadmin beim Nummernkreis), nichts am Weg lässt eine Verwechslung zu. **B** `PATCH /api/boards/{slug}` mit `{titel}`: erweiterbar, aber später kämen Felder mit anderem Recht hinter denselben Pfad (Nummernkreis Superadmin, Archivieren Administrator) — Rechte je Feld statt je Weg. **C** `POST …/umbenennen`: ein Verb statt Ressource, nicht idempotent im Namen.

## Entscheidung

1. Nur der Titel ist umbenennbar; der Slug bleibt Adresse und Kennung des eigenen Kreises (Entscheidung 1). Die Projektregel „Kürzel änderbar mit Warnung“ gilt dem Slug nicht, weil er kein Verweis ist.
2. Titelregel unverändert die des Anlegens (Entscheidung 2).
3. Der Titel ist nicht eindeutig; keine Migration, kein Index (Entscheidung 3).
4. Eine Transaktion mit Sperre auf der Boardzeile, Alttitel unter der Sperre gelesen, letzter Schreiber gewinnt, gleicher Titel ändert nichts (Entscheidung 4).
5. Ereignis `board.umbenannt` (`{titel}` alt und neu) in `BoardEreignis`, Weckruf `board.umbenannt` ohne Inhalt im Strom des Boards, Oberfläche lädt den Titel nach (Entscheidung 5).
6. Administrator des Boards oder Superadmin, Sitzung; kein Key (Entscheidung 6).
7. `PUT /api/boards/{slug}/titel` (Entscheidung 7).
8. Schnitt: Unterordner `Boards/Umbenennen/` (`BoardUmbenennen`, Ausgänge `Umbenannt | Unveraendert | TitelAbgewiesen | BoardUnbekannt | KeinRecht`), `BoardRepository.TitelSetzenAsync` (einzige Schreibstelle der Spalte, R4), `EreignisRepository.BoardUmbenanntAnhaengenAsync`, Strommeldung um die Art ergänzt; Web-Endpunkt `Boards/Boardtitelendpunkt.cs` (Sitzung, Muster `Rechteendpunkt`); Oberfläche: Seite „Einrichten · Allgemein“ (Artboard-Bedarf unten) und Nachladen des Titels in `strom.js`/`board-sicht.js`.

## Konsequenzen

- **Keine Migration** (`Titel` ist `NVARCHAR(200)`, `Art` ist frei). Die Nummer `0033` bleibt `karte/30`.
- Der R4-Test „Ereigniswerte entstehen nur an den bekannten Schreibstellen“ bekommt eine Zeile `Boards/Umbenennen/BoardUmbenennen.cs` (kleiner Merge-Konflikt mit parallelen Karten möglich, in derselben Liste: Reihenfolge nach Pfad).
- **Durchsetzung**: (a) Integrationstest „Titel gesetzt, Slug, Kreis-Kennung und Nummern unverändert“ (Kriterium); (b) R4: `dbo.Board` wird nur im `BoardRepository` geschrieben, die Spalte `Slug` wird **nirgends** `UPDATE`t (Architekturtest auf `SET Slug`); (c) Strom: der Rahmen von `board.umbenannt` trägt nie einen Titel (Test auf die Felderliste); (d) Zugang: mit Key 403 (Abtastung ADR-0064).
- **Neu entstehende Verwirrung**: ein neues Board „Entwicklung“ ist nach der Umbenennung unter dem Titel abgewiesen (409 `board.adresse-vergeben` mit dem belegten Slug, ADR-0013) — der Text der Oberfläche nennt die Adresse, nicht den Titel (Bestand), und ist hier ausreichend.
- Schwächen, bewusst in Kauf genommen: stilles Überschreiben bei gleichzeitigem Umbenennen (Entscheidung 4, die Historie zeigt beide); veraltete Titel in nicht gestreamten Listen bis zum nächsten Laden; kein Schreibtakt (anders als Info): ein Administrator könnte die Historie mit Wechseln füllen — Härtung, kein Muss (ein Administrator ist vertraut, die Zeile hat einen Handelnden).
- Folgearbeit: Oberfläche braucht ein Artboard (siehe Bericht); Anwendungstitel („Tab-Titel“ des Browsers) folgt dem Boardtitel schon heute (`seite.setzeTitel`).

## Pre-Mortem

1. „Das Board heißt Bau, aber alle sagen entwicklung#12“ — gewollt (Kriterium); Gegenmittel: die Seite „Allgemein“ nennt die Adresse und die Nummernform ausdrücklich.
2. Zwei Boards „Bau“ in einer Liste — möglich (Entscheidung 3); Gegenmittel: Slug als Nebenzeile bei gleichem Titel, Härtung.
3. Eine Sitzung zeigt nach dem Umbenennen noch den alten Titel — der Weckruf erreicht nur die offene Boardsicht des Boards; andere Sichten laden beim Öffnen nach. Annahme: Titel sind nicht sicherheitsrelevant, nur Anzeige.
4. Jemand schreibt einen anstößigen Titel — die Historie behält ihn unveränderlich; Titel sind Fremdtext, werden nur mit `textContent` angezeigt (Hausregel), und die Historie wird nur mit Sichtbarkeitsfilter gelesen.
5. Der neue Weg wird später still für Keys geöffnet — der Abtasttest der Zugangsgrenze (ADR-0064) zeigt jede Änderung als Diff.

## Fragen an den PO — mit Empfehlung (ohne Antwort gilt die Empfehlung)

1. Soll später auch die **Adresse** (Slug) änderbar sein? Empfehlung nein; falls doch, als eigene Karte mit Weiterleitung und Entscheidung zur Kennung des Kreises.
2. Darf ein neuer Name keine Buchstaben/Ziffern enthalten (wie beim Anlegen abgewiesen)? Empfehlung: gleiche Regel wie beim Anlegen.
3. Dürfen zwei Boards denselben Titel tragen? Empfehlung ja (Identität ist die Adresse).
4. Darf ein Agent mit Key umbenennen? Empfehlung nein; Boards anlegen und Info setzen bleibt wie entschieden.

## Quellen / Bezuege

- `Source/KanbanE.BL/Boards/BoardRepository.cs`, `Boardtitelpruefung.cs`, `Nummernkreiszuordnung/BoardNummernkreisSetzen.cs` und `NummernkreiszuordnungRepository.cs` (Sperre), `Info/BoardInfoSetzen.cs`, `Rechte/RechteRepository.cs` (`Darf`), `Ereignisse/EreignisRepository.cs`, `Strommeldung.cs`
- `Source/KanbanE.BL/Migrationen/0003_boards.sql`, `0032_nummernkreis_praefix_fest.sql`
- `Source/KanbanE.BL.Tests/Architektur/ArchitekturTests.cs` (R4)
- [ADR-0013](0013-boards-schluessel-nummernkreis-rechte-und-anlegen.md), [ADR-0030](0030-info-bereich-am-board-text-je-board-eigener-markdown-renderer-live-ueber-den-gemeinsamen-ereignisstrom-und-lage-je-betrachter.md), [ADR-0049](0049-verweise-per-primaerschluessel-zustaendige-per-person-id-anwendung-mit-surrogat-id-ereignisse-neu-per-id-altform-bleibt-schemaregel-als-architekturtest.md), ADR-0064 (auf `karte/31`, `Dokumentation/ADRs/0064-mit-api-key-aufrufen-…`)
