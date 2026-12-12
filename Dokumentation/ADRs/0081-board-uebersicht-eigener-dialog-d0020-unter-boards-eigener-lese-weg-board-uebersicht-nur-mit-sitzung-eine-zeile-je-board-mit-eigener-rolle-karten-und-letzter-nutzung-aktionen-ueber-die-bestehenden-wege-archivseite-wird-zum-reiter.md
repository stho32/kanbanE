# ADR-0081: Boardübersicht — eigener Dialog D0020 unter `#/boards`, ein neuer Lese-Weg `GET /api/board-uebersicht` nur mit Sitzung, eine Zeile je Board mit eigener Rolle, Karten und letzter Nutzung, Aktionen nur über die bestehenden Schreib-Wege, die Archivseite wird zum Reiter

**Status**: Akzeptiert — Fragen an den PO unten mit Empfehlung (ohne Antwort gilt die Empfehlung); Messung der Kartenzählung (Entscheidung 4) ist eine Probe im Bau
**Datum**: 2026-12-11
**Entscheider**: Claude (autonom, architekt, Karte #268, Lauf 268-architekt-1)
**Kontext-Anforderung**: — (Planlücke, Hinweis des Betreibers: „Ist eigentlich eine Übersicht über alle Boards geplant? Da würde auch die Funktion zum Archivieren und so Sinn machen.“; Vision Leitplanken 3, 6, 12)
**Erprobt durch**: — (Bestand per Lesen belegt; Entscheidung 4 hat eine Messprobe im ersten Slice)
**Ergänzt**: ADR-0021 (Sichtbarkeit als Quelle), ADR-0069 (Archiv: Seite und Recht), ADR-0071 (Löschen), ADR-0065/0066 (Umbenennen, Duplizieren), ADR-0064 (Zugangsgrenze „Sitzung“)

## Kontext

**Bestand (Code auf `main` 5c17af60, gelesen 2026-12-11; höchste Nummern über `main` und alle `karte/*`: ADR-0080, A00130, D0019)**:

- Boards erreicht man heute nur über den **Umschalter** (D0007, `board-wechsel.js`): `GET /api/boards?sortierung=zuletzt&proSeite=10` bzw. `?q=`; Antwort je Eintrag nur `{slug, titel}` plus `weiter` und (ab I0085) `archivierte` (`Boardauswahlantwort.cs`). Sichtbarkeit: `Sichtbarkeitsfilter` (aktive Boards mit `BoardRecht.Stufe >= Eingeladen`; der Superadmin über `QuelleFuerSuperadmin` alle aktiven) — ADR-0021, I0090 „Nur Sichtbares, überall“.
- **Archivseite** `#/archiv` (`archiv.js`, A00117, ADR-0069 Entscheidung 7): `GET /api/archivierte-boards` (Administratoren und Superadmin, seitenweise 20, je Zeile Titel, Adresse, archiviert am/von, `karten`), „Zurückholen“ und „Löschen …“ je Zeile; Einstieg letzte Zeile im Umschalter. Karten = `COUNT(*)` über `dbo.Platz` des Boards (`ArchivierteBoardsRepository.cs`).
- **Einrichten · Allgemein** (`#/board/<slug>/allgemein`, `board-allgemein.js`): Umbenennen (ADR-0065, `PUT …/titel`), Duplizieren (ADR-0066, `POST /api/boards/{slug}/kopie`, Dialog `board-duplizieren.js`), „Board archivieren …“ (`PUT …/archivierung`, Dialog `archiv-dialog.js`), Löschen (`board-loeschen.js`, `oeffne(slug, titel, ausloeser, beiErfolg, …)`).
- **Board anlegen** (`POST /api/boards`, ADR-0013, jeder Angemeldete): einzig im Popover des Umschalters (`board-anlegen.js`, Knopf „board-neu“).
- **Portfolio** (D0017, Fever) und die Hauptnavigation (I0161) sind **nicht gebaut**: `index.html` Zeile 86–88 zeigt `Board`, `Berichte`, `Portfolio`, `Mehr` als Platzhalter (`span`). Es gibt keinen Einstieg „alle Boards“, kein Mensch sieht seine Rolle je Board, keine Kartenzahl, keinen Nummernkreis außer in der Nummernkreis-Verwaltung des Superadmins (A00109).
- Router (`board-sicht.js` `bestimmeZiel`): `#/`, `#/board/<slug>[/aufgabe/<id>]`; weitere Seiten (`#/archiv`, `#/benutzer`, …) hängen eigene Router an. A00030: „`#/boards/…` ist keine Route“ (Unterpfade des Plurals); `#/boards` selbst ist frei.
- Gleiche Titel: `board-eintrag.js` (A00118, #265) zeigt die Adresse nur bei Gleichheit in Umschalter-Listen, in Verwaltungslisten (Archiv, Nummernkreise) immer.
- Lastprofil (Vision Leitplanke 12, `AI-Team/factory.md`): Messbestand 1000 Boards, 100 000 Aufgaben, Abschlussspalte mit 10 000 Karten; API p95 unter 300 ms; grobe Schranken. Suche über 10 000 Boards: 58 ms (A00053).

**Kräfte**: Der Betreiber vermisst einen Ort, an dem er seine Boards **verwaltet** statt nur wechselt; der Umschalter ist eine Combobox mit Tastaturvertrag (A00054) und trägt keine Schaltflächen je Zeile (ADR-0069 Entscheidung 7, Variante B verworfen). Jede neue Liste muss „nur Sichtbares“ halten (I0090) und darf keine Auskunft über Unsichtbares geben (ADR-0021). Rechte werden am Server durchgesetzt, die Oberfläche zeigt nur Angebote. Je Board einmal gezählte Karten bei 1000+ Boards dürfen die Seite nicht langsam machen.

## Optionen

### Entscheidung 1 — Wo wohnt die Übersicht (Dialog, Adresse, Einstieg)

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | Teil von D0007 (Board): Umschalter wird breiter, Zeilen bekommen ein Menü | kein neuer Dialog | Combobox-Vertrag, 5,5 Zeilen Höhe und 360 px tragen Spalten und Aktionen nicht (ADR-0069 E7 B) |
| B | Teil von D0008 „Board einrichten“ als Reiter | „Einrichten“ ist ein vorhandener Ort | „Einrichten“ gehört **einem** Board (ADR-0069 E7 C); die Übersicht geht über alle |
| **C** | **Eigener Dialog D0020 „Boardübersicht“, Seite `#/boards`**; Einstieg: letzte Zeile des Umschalters „Alle Boards“ (löst „Archivierte Boards (n)“ ab), Eintrag im Menü „Mehr“ der Hauptnavigation (I0161) mit Kürzel `g b`. Gewählt | eigene Zeilen mit Aktionen, Suche, Reiter, 360 px frei gestaltbar; ohne geöffnetes Board erreichbar; Adresse folgt `/api/boards` | ein neues Artboard, eine neue Route (A00030 ergänzt) |
| D | In Portfolio (D0017) aufgehen lassen | ein Ort für „alle Boards“ | Portfolio ist ein Bericht (Fever), rot und ungebaut; verwaltet nicht; macht #268 von einem großen Brocken abhängig |

Adresse: `#/boards` (Reiter „Aktiv“), `#/archiv` bleibt gültig als Adresse des Reiters „Archiviert“ (Entscheidung 3). `#/boards/…` bleibt keine Route.

### Entscheidung 2 — Server: woher kommen Rolle, Karten, letzte Nutzung

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | `GET /api/boards` um Felder erweitern (`rolle`, `karten`, …) | kein neuer Weg | der Umschalter zahlt bei jedem Öffnen die Kartenzählung; die Antwort gilt auch für Keys (`AuchMitKey`), Agenten bekämen Bedienzustand; ändert einen Vertrag, den vier Bausteine lesen |
| B | Oberfläche setzt zusammen: `GET /api/boards` + `GET /api/archivierte-boards` + je Board `GET /api/boards/{slug}` | kein neuer Server-Weg | N+1 Anfragen, Boardsicht lädt Karten, keine Rolle in der Antwort, Sortierung nach „zuletzt benutzt“ nicht über Seiten |
| **C** | **Neuer Lese-Weg `GET /api/board-uebersicht`** (`zustand=aktiv\|archiviert`, `sortierung=zuletzt\|titel`, `q`, `seite`, `proSeite`), **nur Sitzung** (kein `.AuchMitKey()`), eigene Antwortform; Sichtbarkeit aus **denselben** Quellen (`Sichtbarkeitsfilter`, `Boardzustand`, `QuelleArchivierteVerwaltbar`), Suche mit demselben Prädikat wie `BoardsSuchen`. Gewählt | ein Aufruf je Seite; Zählung nur für die Zeilen der Seite; bestehende Verträge unberührt; Agenten bleiben bei `/api/boards` | ein neuer Weg mit eigener Angriffsfläche (klein: nur Lesen, Sitzung, Sichtbarkeit wie bisher) |
| D | `GET /api/archivierte-boards` zu einer allgemeinen Liste verallgemeinern | ein Weg weniger | der Name lügt; die Antwortform der Archivseite (`archiviertVon`) passt nicht zu aktiven Boards; Bruch eines gebauten Vertrags |

Antwort: `{ boards: [{ slug, titel, rolle, ueberSuperadmin, karten, kennung, zuletztBenutztAm, archiviertAm?, archiviertVon?: {kuerzel, name} }], weiter, archivierte }`.
- `rolle` = wirksame Stufe des Benutzers auf dem Board: `eingeladen | bearbeiten | administrator`; `ueberSuperadmin` = `true`, wenn der Superadmin kein eigenes Recht auf dem Board hat (er wirkt dort als Administrator, I0093) — so sieht er in der Zeile, **warum** er Aktionen hat.
- `karten` = `COUNT(*)` über `dbo.Platz` (gleiche Definition wie die Archivliste); `kennung` = Kennung des Nummernkreises des Boards (steht in jeder Kartenbezeichnung, keine zusätzliche Auskunft; **keine** Mitglieder des Kreises); `zuletztBenutztAm` = nur die **eigene** Nutzung (`BoardNutzung`), `null` wenn nie.
- `archivierte` = Zahl der Archivierten, die der Benutzer verwaltet (Bestand `BoardarchivAnzahlRepository`), für die Reiterbeschriftung; **keine Gesamtzahl der aktiven** (wie A00053: `weiter` aus einer Zeile mehr).
- `zustand=archiviert` liefert nur für Administratoren und den Superadmin Zeilen (ADR-0069 E4, Frage 1 dort), sonst leer.

### Entscheidung 3 — Verhältnis zur Archivseite

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | Archivseite bleibt unverändert neben der Übersicht | nichts wird angefasst | zwei Listen mit fast gleichen Zeilen und doppelter Aktionslogik (Zurückholen, Löschen) |
| **B** | **Die Übersicht hat zwei Reiter „Aktiv“ und „Archiviert (n)“; `#/archiv` ist die Adresse des zweiten Reiters** (bestehende Verweise, Umschalter-Zeile und Tests bleiben gültig, bis der Umschalter umgestellt ist). `archiv.js` wird in die Übersicht überführt: Zeilenbau, „Zurückholen“, „Löschen …“ und Hinweis bleiben, die Quelle wechselt von `/api/archivierte-boards` auf `/api/board-uebersicht?zustand=archiviert`. Gewählt | eine Liste, eine Zeile, eine Aktionslogik; Archivieren und Zurückholen liegen an einem Ort, wie der Betreiber es erwartet | `/api/archivierte-boards` hat danach keinen Aufrufer mehr (bleibt, bis die Karte „Rückbau“ es entfernt; Vertrag ist gebaut und getestet) |
| C | Nur Filter statt Reiter | weniger Oberfläche | Archivierte unterscheiden sich in Zeile und Aktionen (Zurückholen statt Archivieren, „archiviert am/von“); ein Filter mischt die Aktionsleisten |

### Entscheidung 4 — Viele Boards: Seiten, Sortierung, Zählung

- **Seiten**: Standard 25, höchstens **50** je Seite (der Umschalter erlaubt 100, die Kartenzählung je Zeile macht 50 hier die Schranke), `weiter` aus einer Zeile mehr, „Mehr laden“ in der Oberfläche (Muster Archivseite). Ungültige Werte → 400 mit denselben Gründen wie `Leseformpruefung` (A00028, ADR-0053), kein neuer Code nötig außer dem Zustand (`lesen.zustand-ungueltig`).
- **Sortierung**: `zuletzt` (Standard: eigene Nutzung absteigend, nie Benutzte danach nach Titel, dann `Id`) und `titel` (Titel, dann `Id`); **keine** Sortierung nach `karten` (bräuchte die Zählung über alle Boards: Verlust der Seitenzählung, bei 10 000 Boards teuer). Mit Suchtext gilt wie beim Umschalter nur die Treffer-Reihenfolge (Anfang, Titel, `Id`; `lesen.sortierung-mit-suche` bleibt).
- **Filter**: Reiter (aktiv/archiviert) und Suche (Titel oder Adresse, 1–100 Codepunkte, getrimmt) — kein Rollenfilter in der ersten Fassung (Frage 5).
- **Zählung**: erst Fenster (`TOP`/`OFFSET … FETCH` mit `@Proseite+1`), dann `CROSS APPLY (SELECT COUNT(*) FROM dbo.Platz WHERE BoardId = …)` nur für die Zeilen der Seite (Muster `ArchivierteBoardsRepository`); kein neuer Index, keine vorgehaltene Zahl (keine zweite Wahrheit; ein Zähler am Board wäre Datenhoheit-Streit mit `Platz`).
- **Messung (Probe im Bau, Slice 1)**: (a) Messbestand 1000 Boards, Superadmin, erste Seite 25: p95 < 300 ms; (b) Sonderprobe 10 000 Boards, Titelsortierung, Seite 50: p95 < 300 ms; (c) Seite mit 50 Boards, von denen 5 je 10 000 Karten tragen: p95 < 300 ms. Reißt (c), ist die Schranke `proSeite` auf 25 zu senken oder die Zählung als Näherung zu kennzeichnen — **vor** dem Bau der Oberfläche entscheiden.

### Entscheidung 5 — Aktionen je Zeile: nur bestehende Wege

| Aktion | Sichtbar für | Weg (unverändert) | In der Übersicht |
|---|---|---|---|
| Öffnen | jede Zeile aktiver Boards | Adresse `#/board/<slug>` | Titel ist der Link |
| Umbenennen | `administrator` | `#/board/<slug>/allgemein` (Seite A00112) | Verweis „Einrichten“, **kein** neues Eingabefeld in der Liste (die Prüfungen des Titels bleiben an einer Stelle) |
| Duplizieren | ~~jede Rolle (Sehen genügt, ADR-0066)~~ **berichtigt 2026-12-12: `administrator` und Superadmin** (Ergänzung unten) | `board-duplizieren.js` (Dialog, `POST …/kopien`) | Dialog wird mit dem Slug der Zeile geöffnet; danach Verweis auf die Kopie |
| Archivieren | `administrator` | `archiv-dialog.js`, `PUT …/archivierung` | Rückfrage-Dialog; Zeile verschwindet aus „Aktiv“, Zähler `archivierte` wächst, Hinweis mit „Rückgängig“ |
| Zurückholen | `administrator` (Reiter Archiviert) | `DELETE …/archivierung` | wie auf der Archivseite |
| Löschen | `administrator` | `board-loeschen.js` (`oeffne(slug, titel, …)`), ADR-0071 (aktiv direkt löschbar, Adresse eintippen) | im Zeilenmenü, abgesetzt von den anderen; nach Erfolg Zeile fort |

- Die Rolle in der Antwort ist ein **Angebot**: die Oberfläche blendet Aktionen aus, der Server entscheidet bei jedem Aufruf (403 `recht.fehlt`, 404 für Unsichtbares). Die Abbildung Rolle → Aktion steht an **einer** Stelle der Oberfläche (`boards.js`, Tabelle) und wird durch einen Allquantor-Test gegen den Server geprüft (für jede Rolle × Aktion: angeboten ⇔ Server antwortet nicht 403/404). Das nimmt die benannte Schwäche (Rechtematrix an zwei Stellen) in Kauf.
- **Anlegen**: „Neues Board“ oben auf der Seite öffnet dasselbe Formular wie im Popover (`POST /api/boards`, ADR-0013, Titel-Prüfungen des Servers, `board.adresse-vergeben` mit Verweis); der Formular-Baustein wird aus `board-anlegen.js` herausgelöst und von beiden Orten genutzt; nach 201 öffnet sich das neue Board wie bisher.
- **Superadmin**: sieht alle aktiven Boards (Quelle `QuelleFuerSuperadmin`) und alle archivierten; Zeilen ohne eigenes Recht tragen den Hinweis „über Superadmin“. Abgrenzung zu I0093 „Superadmin sieht alle Boards“ (rot): die Übersicht **nutzt** diese Sicht, sie ersetzt sie nicht; I0093 bleibt die Interaction, die Umschalter und Board für den Superadmin abdeckt.

### Entscheidung 6 — Nicht in diesem Schnitt

Nicht enthalten, weil keine Nachfrage belegt und billig nachrüstbar: Mehrfachauswahl und Sammelaktionen (z. B. fünf Boards archivieren), Sortierung nach Karten oder letzter Aktivität des **Boards** (nicht des Benutzers), Rollenfilter, Spaltenwahl, Vorlagen-Boards, Export. Sammelaktionen würden eine Teilerfolgs-Semantik (Server-Weg mit Teilfehlern) brauchen und gehören bei Bedarf in eine eigene Entscheidung.

## Entscheidung

1. Eigener Dialog **D0020 „Boardübersicht“**, Seite `#/boards` (Reiter „Aktiv“) und `#/archiv` (Reiter „Archiviert (n)“); Einstieg: Umschalter-Zeile „Alle Boards“, Menü „Mehr“ (I0161), `g b`.
2. Neuer Lese-Weg `GET /api/board-uebersicht` nur mit Sitzung; Antwortform nach Entscheidung 2; Sichtbarkeit und Archivrecht aus den bestehenden Quellen.
3. Seiten 25/50, Sortierung `zuletzt`/`titel`, Suche, Reiter; Kartenzählung nur für die Seite; Messprobe vor dem Bau der Oberfläche.
4. Aktionen nur über die bestehenden Schreib-Wege und Dialoge; Rolle in der Antwort als Angebot; Anlegen mit dem Formular des Popovers.
5. Archivseite geht im Reiter „Archiviert“ auf; `/api/archivierte-boards` wird nach dem Umbau ohne Aufrufer von einer eigenen Rückbau-Karte entfernt.
6. Kein neues Schreibrecht, keine Migration, kein Ereignis, kein Weckruf.

## Konsequenzen

- **Neu im Modell**: A00131 (Server, `KanbanE.BL/Boards/Uebersicht`, Endpunkt `Boards/Uebersichtsendpunkt.cs`) und A00132 (Oberfläche `boards.js`, `boards.css`); A00117, A00054, A00030 nennen das Soll.
- **Durchsetzung**: (a) Integrationstest „Sichtbarkeit“: 1000 Boards, `mi` sieht 40, kein Titel, Slug, Kennung oder Zähler eines der 960 erscheint, auch nicht über `q`, `zustand=archiviert` oder Seitengrenzen; Positivkontrolle Superadmin; (b) `BoardzustandFilterSqlTests` (ADR-0069) deckt die neue Abfrage über `Boardzustand`; (c) Zugangsgrenze `sitzung` in der Abtastung (ADR-0064): Key → 403 `anmeldung.sitzung-erforderlich`; (d) Allquantor-Test Rolle × Aktion (Entscheidung 5); (e) Messprobe Entscheidung 4; (f) Browser-Test: Archivieren aus der Zeile → Reiter-Zähler, Rückgängig, Zurückholen, Löschen, Neues Board; (g) Fremdtext: Titel nur `textContent` (A00101).
- **Zugangsgrenze/Angriffsfläche**: neuer Server-Weg ⇒ **Angriffsmatrix nötig** (Auskunft über Unsichtbares, Seitengrenze, Suche, Archivrecht, Key, Überlauf der Parameter, Antwortgröße, Zählung als Zeitkanal: die Kartenzahl eines Boards, das man sieht, ist erlaubt; die Zeit der Antwort darf nicht mit Unsichtbarem wachsen — die Zählung läuft nur für sichtbare Zeilen der Seite).
- **Body-Grenze**: der Weg liest keinen Körper (GET); Abfrageparameter prüft `Leseformpruefung`; keine neue Byte-Grenze nötig (Kontrolle im Gate: `proSeite=1000000` → 400).
- **Betrieb**: keine Konfiguration; Protokollzeile `boards.uebersicht benutzerId zustand seite proSeite zeilen suche_laenge`, nie Titel; Fehlerpfad 5xx → Meldung mit „Erneut versuchen“ in der Seite.
- **Rückbau-Pfad**: Entscheidung 3 ist billig umkehrbar (Reiter → eigene Seite), solange `/api/archivierte-boards` nicht entfernt ist; die Rückbau-Karte kommt erst nach der Abnahme von Slice 4.

## Pre-Mortem

| Ausfall in sechs Monaten | Frühzeichen | Gegenmaßnahme |
|---|---|---|
| Übersicht wird langsam, weil Zählung über große Boards bei jedem Öffnen läuft | p95 der Messprobe (c) knapp unter 300 ms | `proSeite` senken; nur bei Messbeleg einen Zähler als eigene Entscheidung (Datenhoheit `Platz`) |
| Oberfläche bietet Aktionen, die der Server verweigert (Rechtematrix geändert) | Allquantor-Test rot | Test ist Pflicht im Gate; Tabelle an einer Stelle |
| Die Antwort leakt Unsichtbares (Kennung, Zähler, Suche) | Integrationstest (a) | Quelle nur über `Sichtbarkeitsfilter`; Test mit 960 Unsichtbaren |
| Zwei Listen (Umschalter, Übersicht) driften in Sortierung und Suche | unterschiedliche Treffer für denselben Suchtext | Suchprädikat und Leseform aus `BoardsSuchen`/`Leseformpruefung` gemeinsam nutzen, Vergleichstest „gleiche Treffer wie `GET /api/boards?q=`“ für aktive Boards |
| Der Wunsch nach Sammelaktionen kommt | Anfrage des Betreibers | eigene Entscheidung (Teilerfolgs-Weg), nicht in die Liste schmuggeln |

## Fragen an den PO — mit Empfehlung (ohne Antwort gilt die Empfehlung)

1. Einstieg und Adresse: `#/boards`, Umschalter-Zeile „Alle Boards“ (ersetzt „Archivierte Boards (n)“), Menü „Mehr“, `g b`? **Ja (Empfehlung)**.
2. Archivseite als Reiter der Übersicht, `#/archiv` bleibt Adresse des Reiters? **Ja (Empfehlung)**.
3. Zeile zeigt eigene Rolle, Kartenzahl, zuletzt benutzt (eigene Nutzung), Kennung des Nummernkreises, Adresse (immer)? **Ja (Empfehlung)**; ohne Kennung wäre die Zeile kürzer, aber der Nummernkreis bleibt dem Superadmin vorbehalten.
4. „Löschen …“ in der Übersicht (Zeilenmenü, nur Administratoren) oder nur in „Einrichten · Allgemein“ und auf dem Reiter „Archiviert“? **Zeilenmenü für beide Reiter (Empfehlung)**, passend zu ADR-0071 (aktiv direkt löschbar).
5. Rollenfilter („Ich verwalte“) und Sortierung nach Kartenzahl in der ersten Fassung? **Nein (Empfehlung)**, nachrüsten nach Bedarf.
6. Sammelaktionen (mehrere Boards auf einmal archivieren)? **Nein (Empfehlung)**, eigene Entscheidung bei Bedarf.

## Ergänzung 2026-12-12 (Karte #277, Lauf 277-architekt-1): Duplizieren nur Administrator und Superadmin

**Berichtigung** von Entscheidung 5, Zeile „Duplizieren“, und von Entscheidung 4 der Entscheidungsliste („Aktionen nur über die bestehenden Wege“ bleibt, die Rollenzuordnung ändert sich). Die erste Fassung schrieb „jede Rolle (Sehen genügt, ADR-0066)“; das war ein Irrtum über den Bestand: PO #84 (1) hat „Sehen genügt“ der ersten Fassung von ADR-0066 verworfen (Dateiname von ADR-0066 trägt die erste Fassung noch), und PO #268 (9) bestätigt: **Duplizieren dürfen nur Administrator des Boards und Superadmin**. Der Weg heißt `POST /api/boards/{slug}/kopien` (nicht `…/kopie`).

- Rolle → Aktion in der Übersicht: `administrator` (auch der Superadmin, der dort als Administrator wirkt, `ueberSuperadmin`) bekommt Öffnen, Einrichten, Duplizieren, Archivieren, Löschen; `bearbeiten` und `eingeladen` nur den Titellink, **kein** Zeilenmenü (kein leeres Menü, PO #268 (8)).
- Der Server entscheidet weiter bei jedem Aufruf: sichtbares Board ohne Stufe → 403 `recht.fehlt`, nicht sichtbar → 404 `board.nicht-gefunden`.
- Der Allquantor-Test (Rolle × Aktion gegen den Server) prüft jetzt für Duplizieren: Eingeladener und Bearbeiter kein Angebot und 403; Administrator und Superadmin Angebot und 201.
- Folge für das Modell: A00132 (Schnittstellen, Rolle → Aktion) berichtigt; A00113 stimmte schon.

**Antwort auf die Frage des planer (WBS, Offene Frage Boardübersicht (1)):** Der gebaute Stand (#268, `BoarduebersichtRepository`) setzt `ueberSuperadmin = Superadmin && Stufe ≠ Administrator` und `rolle = administrator` dann; das ist die Empfehlung des planer und trägt jede Aktion, die nicht aus dem eigenen Recht stammt. Gilt; ADR-0081 Entscheidung 2 („nur ohne eigenes Recht“) wird in diesem Punkt so gelesen.

**Schnitt der Oberfläche in zwei Features** (Umsetzungsreihenfolge nach PO #268 (7): lesend zuerst, Aktionen unmittelbar danach; A00132 zeigt die Bausteine):

1. *Lesend*: Route `#/boards` mit Reitergerüst (Reiter „Archiviert“ bis I0248 nur Platzhalter ohne Aufruf), Zeile, Suche, Sortierung, „Mehr laden“, Zustände lädt/leer/Suche ohne Treffer/Fehler/401, Zeile „Alle Boards“ im Umschalter (neben „Archivierte Boards (n)“, das bis I0248 bleibt). Nur `GET /api/board-uebersicht`.
2. *Aktionen und Anlegen*: Tabelle Rolle → Aktion mit Allquantor-Test, Zeilenmenü, Archivieren mit „Rückgängig“, Duplizieren, Löschen, „Neues Board“ mit dem aus `board-anlegen.js` herausgelösten Formular. Nur bestehende Schreib-Wege; kein neuer Server-Weg.

## Quellen / Bezuege

Code (`main` 5c17af60): `Source/KanbanE.Web/Boards/Boardleseendpunkt.cs`, `Boardauswahlantwort.cs`, `Archivierungsendpunkt.cs`; `Source/KanbanE.BL/Boards/Rechte/Sichtbarkeitsfilter.cs`, `Boardstufe.cs`; `Archivierung/ArchivierteBoardsRepository.cs`; `wwwroot/board-anlegen.js`, `board-wechsel.js`, `archiv.js`, `board-loeschen.js`, `board-sicht.js` (`bestimmeZiel`), `index.html` (Hauptnavigation, Zeilen 86–88). Modell: A00024, A00028, A00029, A00030, A00053, A00054, A00112, A00113, A00116, A00117, A00118, A00119. WBS: I0007 Umschalter (I0051), I0083–I0086, I0090, I0093, I0161, I0240 (#265). ADR-0013, 0021, 0053, 0064, 0065, 0066, 0069, 0071.

## Ergänzung 2026-12-12 (Karte #278, Lauf 278-architekt-1): Schnitt des Reiters „Archiviert“ (Entscheidung 3 und 5 bleiben)

Keine neue Entscheidung, sondern der Schnitt zu Entscheidung 3 (Archivseite wird Reiter) für Slice I0248; Einzelheiten in [A00132](../Architektur/A00132-board-uebersicht-seite-der-oberflaeche.md), Abschnitt „Reiter „Archiviert““.

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | `archiv.js` bleibt als zweite Seite, nur die Quelle wechselt auf `board-uebersicht` und die Reiter verlinken | kleinster Eingriff | zwei Zeilenbauer, zwei Sende-, Fokus- und Fehlerlogiken — die Schwäche, die Entscheidung 3 Variante A schon benannte |
| **B** | **Ein Zeilenbau und Lesepfad in `boards.js` mit Parameter `zustand`; die Route (`#/boards`, `#/archiv`) wählt den Reiter; `archiv.js` verliert die Liste und behält den Hinweis auf der Startseite. Gewählt** | eine Liste, eine Tabelle Rolle → Aktion, ein Allquantor-Test; `#/archiv`-Lesezeichen laufen weiter (PO #268 (2)) | `boards.js` wächst um die Zustandsachse; I0248 hängt an I0250 (Zeilenmenü) |
| C | Reiterwechsel hält beide Listen im Speicher | kein Nachladen | zweite Wahrheit; Zurückgeholtes steht falsch einsortiert (Reihenfolge `zuletzt`), Zähler und Seiten driften |

- Gewählt B. Reiterwechsel lädt neu ab Seite 1; der Reiterzähler kommt aus `archivierte` der Antwort, lokal nur ±1.
- Im Reiter „Archiviert“ nur „Zurückholen“ und „Löschen …“ für Administrator und Superadmin (PO #268 (4)); die Tabelle Rolle → Aktion bekommt die Achse `zustand`.
- Die Umschalter-Zeile „Archivierte Boards (n)“ entfällt mit I0248; der Rückfragetext des Archivierens nennt „Boardübersicht → Archiviert“. Danach hat `/api/archivierte-boards` keinen Aufrufer in `wwwroot`; Entfernen bleibt I0249 (Entscheidung 5).
- Pre-Mortem: (1) Archivieren aus der Zeile bleibt unbemerkt falsch gezählt — jede Antwort setzt `archivierte` neu; (2) Hinweis von „Einrichten · Allgemein“ (`archiv.zeigeArchiviert`) bricht, weil `archiv.js` zerlegt wird — der Browser-Test der bestehenden Archivierung bleibt grün Pflicht; (3) tote Reste von `archiv-seite` in HTML/CSS und in der Sperrliste der Senken-Tests (`HtmlSenkenTests`) — Abnahme prüft Netzprotokoll und Senken.

