# ADR-0066: Board duplizieren — Struktur ohne Aufgaben und Rechte, eigener Kreis und eigene Adresse, eine Transaktion unter Sperre der Vorlagenzeile, neues Topic `Boardkopie` mit einem Kopierschritt je Teil bei seinem Besitzer und einem Schemawächter, Sehen genügt, nur Sitzung

**Status**: Akzeptiert — Fragen an den PO unten mit Empfehlung (ohne Antwort gilt die Empfehlung)
**Datum**: 2026-12-08
**Entscheider**: Claude (autonom, architekt, Karte #84 I0084, Lauf 84-architekt-1)
**Kontext-Anforderung**: — (WBS I0084 Board duplizieren, D0008; „Boardvorlage ist ein gewöhnliches Board“; ADR-0013 Boards, ADR-0049 Verweise per Primärschlüssel, ADR-0054 Zyklenfreiheit der Topics, ADR-0061 Nummernkreise, ADR-0064 Zugang mit Key)
**Erprobt durch**: — (Bestand per Lesen belegt; die Festlegungen sind am Bau je Test prüfbar, keine Annahme braucht eine Wegwerf-Probe; die Dauer bei großer Vorlage ist als Abnahme-Probe gefordert, nicht vermutet)
**Ergänzt**: ADR-0013 (Anlegen als eine Transaktion, Datenhoheit je Tabelle), ADR-0061 (Zuordnung zum Kreis nur Superadmin), ADR-0064 (Einordnung eines neuen Schreibwegs nach der Regel für Keys), ADR-0065 (Titelregel und Slug; Karte #83, noch nicht auf `main`)

## Kontext

**Bestand (`main` 8e4a602a, gelesen 2026-12-08; `karte/83` mitgelesen)** — das Kriterium nennt neun Teile; **gebaut sind drei**:

| Teil im Kriterium | Tabelle / Ort heute | Stand |
|---|---|---|
| Spalten | `dbo.Spalte` (`Id`, `BoardId`, `Name`, `Position`, Audit, `EntferntAm`), Besitzer `Boards/BoardRepository` | gebaut (I0049) |
| Spalteneinstellungen (WIP, Notiz, Farbe, Eigentümer, Datums-Trenner) | — | **geplant** (I0076) |
| Klassen des Boards | nur `dbo.Klasse` und `dbo.Klassenvorgabe` der **Instanz**; nichts je Board | **geplant** (I0077) |
| Bindung an Anwendungen | `dbo.Anwendung` (Register) gebaut; die Bindung des Boards nicht | **geplant** (I0078) |
| Termine | — | **geplant** (I0079) |
| „Rechnen ab“, „Erledigt heißt“ | — | **geplant** (I0080) |
| Fever-Einstellungen | — | **geplant** (I0081) |
| Berichtsfilter (gemeinsame Filterleiste, Achsen) | — | **geplant** (I0137, I0149; D0016 ist rot) |
| zwei weitere Berechtigte | `dbo.BoardRecht` | gebaut — wird **nicht** kopiert |
| 5 Aufgaben | `dbo.Aufgabe` samt `Platz` | gebaut — wird **nicht** kopiert |

Weitere Teile eines Boards, die das Kriterium nicht nennt: `dbo.BoardInfo` (Text mit Version, I0176), `dbo.BoardTranskriptwert` (Einstellung „Transkripte erfassen“ je Board, I0026, ADR-0059), `Board.StandardNummernkreisId` (ADR-0013, ADR-0061), `dbo.BoardNutzung` (je Benutzer), die Historien `dbo.BoardEreignis`, `dbo.Spaltenwechsel`, `dbo.AufgabeEreignis`.

Weitere Bestandsfakten:
- Anlegen (`BoardAnlegen`) ist eine Transaktion: Anleger sperren und auf aktiv prüfen (ADR-0043), eigenen Kreis anlegen, Board einfügen (`UQ_Board_Slug` entscheidet 409), Standardspalten, Administratorrecht, Ereignis `board.angelegt`, Commit, Verteiler. `BoardRepository` ist der einzige Schreiber von `dbo.Board` und `dbo.Spalte`; jeder Teil hat genau einen Schreiber (R4-Test).
- Die Topics bilden keinen Ring (R6, ADR-0054). **`Transkripterfassung` kennt `Boards`** (`BoardTranskriptLesen`), `Nummernkreise` kennt keine Boards. `Boards` darf also weder die Transkripterfassung noch spätere Teile rufen, die ihrerseits `Boards` lesen.
- Die Zuordnung eines Boards zu einem globalen Kreis darf nur der Superadmin mit Sitzung setzen (ADR-0061).
- Ein Agent darf Boards anlegen (PO #49) und den Info-Text setzen (PO #176), aber keine Board-Einstellungen ändern (WBS I0046: Spalten, Klassen, Termine, Rechte → 403).
- RCSI ist an (ADR-0031): jede Anweisung sieht einen eigenen Stand; mehrere Lesungen derselben Transaktion sind untereinander nicht aus einem Guss.
- Titel und Slug: Prüfung `Boardtitelpruefung.Pruefe` (1–100 Codepunkte), der Slug wird aus dem Titel abgeleitet und ist danach fest (ADR-0013); der Titel ist nicht eindeutig (ADR-0065, `karte/83`).

**Kräfte**: Die Kopie soll „dieselbe Struktur“ tragen, nichts, was Menschen oder Arbeit gehört (Aufgaben, Rechte, Verlauf), und sofort benutzbar sein. Künftige Board-Teile (I0076–I0082, I0137, I0149) dürfen beim Duplizieren **nicht still fehlen**: ein Fehler fällt erst auf, wenn jemand ein „Vorlage Projekt“ kopiert und drei Wochen später die Fever-Zielspalte vermisst. Jeder Teil hat einen Besitzer (Datenhoheit), und der Duplizierer darf keinen Ring bauen.

Szenarien, die den Schnitt treiben:
1. **Vollständigkeit über die Zeit** — kommt mit I0079 eine Tabelle `BoardTermin`, wird der Bau rot, bis ihr Kopierschritt oder ihre Ausnahme mit Grund da ist.
2. **Atomarität** — scheitert der letzte Teil (z. B. Anwendung zwischenzeitlich entfernt), besteht nirgends eine Zeile der Kopie; Kreis und Slug bleiben frei.
3. **Gleichzeitigkeit** — benennt jemand eine Spalte der Vorlage um, während sie kopiert wird, trägt die Kopie den Stand vor **oder** nach der Änderung ganz, nie Spalten von vorher und eine Fever-Zielspalte von nachher.
4. **Größe** — eine Vorlage mit 100 Spalten (Annahme, die Obergrenze legt I0075 fest) wird in unter 1 s dupliziert, mit höchstens einer Anweisung je Teil (nicht je Zeile).

## Optionen

### Entscheidung 1 — Was gehört zur Kopie

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Struktur und Einstellungen des Boards; nichts, was Menschen, Arbeit oder Verlauf gehört.** Kopiert: aktive Spalten (samt Einstellungen), `BoardInfo`, `BoardTranskriptwert` (nur wenn gesetzt), und künftig Klassen, Bindung, Termine, „Rechnen ab“/„Erledigt heißt“, Fever-Einstellungen, Berichtsfilter. Nicht kopiert: Aufgaben, Plätze, Rechte, Nutzung, jede Historie, Verlaufswerte (Fever-Punkte je Tag, I0146), entfernte Spalten, Zuordnung zum globalen Kreis. Gewählt | Kriterium wörtlich; „Vorlage“ ist ein gewöhnliches Board; Kopie ist sofort benutzbar und trägt nichts Fremdes | die Grenze „Einstellung oder Verlauf“ ist je künftigem Teil zu ziehen (das tut der Wächter, Entscheidung 4) |
| B | Alles außer Aufgaben (auch Rechte, Nutzung) | „Klon“ | verletzt das Kriterium („keine anderen Rechte“); Rechte-Weitergabe ohne Absicht |
| C | Nur Spalten, Einstellungen später | kleinster Schnitt | Info und Transkriptwert fehlen in der Kopie, obwohl sie Einstellungen sind; ein Nachziehen je Teil bleibt jedem Teil überlassen und wird vergessen |

**Festlegungen zu A**:
- **Spalten**: nur die aktiven (`EntferntAm IS NULL`) mit Name und Position der Vorlage; neue Ids; Audit mit dem Kopierer und dem Zeitpunkt der Kopie. Die Zuordnung alt→neu (Position ist unter aktiven Spalten eindeutig, `UX_Spalte_AktivePosition`) liefert der Spaltenschritt an alle Folgeschritte, damit **Verweise auf Spalten** (Zielspalte des Fever-Charts, „Erledigt heißt“, Von-Spalte, Einstellungen je Spalte) in der Kopie auf die **neuen** Spalten zeigen (ADR-0049: Verweise per Primärschlüssel, also Abbildung statt Namenssuche).
- **Klassen** (I0077): hat die Vorlage eigene Klassen, kopiert die Kopie diese Zeilen (die Klasse ist eine instanzweite Identität `dbo.Klasse`, die Kopie zeigt auf dieselben Ids); hat sie **keine eigenen**, bleibt die Kopie ebenfalls ohne eigene und folgt weiter live der Vorgabe der Instanz — die Vorgabe wird nie in die Kopie ausgeschrieben.
- **Bindung** (I0078): die `AnwendungId` wird übernommen.
- **Transkriptwert**: gesetzt → gleicher Wert mit `GesetztVon` = Kopierer, `GesetztAm` = Zeitpunkt der Kopie; ungesetzt → ungesetzt (die Kopie folgt der Instanzvorgabe).
- **Info**: Text kopiert, `Version = 1`, `GeaendertVon` = Kopierer (Frage 2 an den PO).
- **Titel**: der Aufrufer nennt ihn; die Oberfläche schlägt „<Titel> (Kopie)“ vor (wie I0097 bei Aufgaben), gekürzt auf 100 Codepunkte. Der Server hat **keinen Standardtitel**: ein Weg, ein Titelregelwerk (`Boardtitelpruefung`, wie Anlegen und Umbenennen). Der Slug wird daraus nach der Anlegeregel abgeleitet und ist fest.
- **Nummernkreis**: die Kopie bekommt einen **eigenen** Kreis `eigen`/<neuer Slug> ab 1 (wie Anlegen, R00006). Sie übernimmt nie die Zuordnung der Vorlage zu einem globalen Kreis — die Zuordnung ist dem Superadmin vorbehalten (ADR-0061), Duplizieren wäre sonst ein Umweg um dieses Recht. Der Superadmin ordnet die Kopie danach zu (Frage 4).

### Entscheidung 2 — Schnitt: wer kopiert

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Neues Topic `Boardkopie` (Integrator oberhalb der Besitzer): `BoardDuplizieren` ruft je Teil einen Kopierschritt in dessen Besitzer — `Boards` (Board, Spalten, Info), `Nummernkreise`, `Transkripterfassung`, Rechte, `Ereignisse`, später die Besitzer der neuen Teile — in einer Transaktion, in einer lesbaren festen Reihenfolge.** Gewählt | Datenhoheit gewahrt (jeder Schreiber bleibt allein in seiner Tabelle, R4); kein Ring (`Boardkopie` wird von keinem Topic gerufen, nur vom Host; `Transkripterfassung` → `Boards` bleibt einseitig); Reihenfolge und Abbildung der Spalten stehen an einem Ort; ein neuer Teil = ein Schritt beim Besitzer + eine Zeile im Integrator | ein Topic mehr (ein Interactor, kleiner Umfang); jeder neue Teil muss den Schritt bauen (der Wächter erzwingt es) |
| B | Ein zentraler Kopierer mit eigenem SQL über alle Boardtabellen | ein Ort, eine Datei | **ein zweiter Schreiber** in jeder Tabelle (bricht R4 und ADR-0013 Punkt 7); er kennt jedes Schema und bricht bei jeder Spaltenänderung eines fremden Topics |
| C | Anwendungsschicht: Vorlage lesen, dann `BoardAnlegen`, `InfoSetzen`, `TranskriptSetzen`, … nacheinander rufen | jede Validierung wiederverwendet | **keine Atomarität** (mehrere Transaktionen, ein Fehler in der Mitte lässt ein halbes Board); je Teil ein Ereignis `…gesetzt` im Verlauf der Kopie, das nie jemand gemacht hat; Rechte je Setzer (I0046 sperrt Agenten für Einstellungen) |
| D | `Boards` ruft die Teile selbst (Unterordner `Boards/Duplizieren`) | kein neues Topic | **Ring** `Boards` → `Transkripterfassung` → `Boards` (ADR-0054, R6 rot) |
| E | Datenbankprozedur kopiert alles | schnell, eine Anweisungsfolge | Fachlogik in SQL gegen die Hausregel; ADR-0013 hält die Fachlogik in der BL; ein Schreiber je Tabelle gilt nicht mehr |
| F | Schemagetrieben: der Kopierer liest `INFORMATION_SCHEMA` und kopiert jede Tabelle mit `BoardId` | neue Teile „von selbst“ | kopiert Plätze, Historien, Rechte mit (nicht alles, was `BoardId` trägt, gehört in die Kopie); Spalten-Abbildung und Verweise lassen sich nicht erraten; Schema ist kein Vertrag über Bedeutung |

**Festlegung**: A. Ordner `KanbanE.BL/Boardkopie/` mit `BoardDuplizieren` (Einstieg) und `Boardteile` (die geordnete Liste der Schritte). Ein Kopierschritt hat die Form `KopiereAsync(tx, vonBoardId, nachBoardId, Spaltenabbildung, kopierer, jetzt, ct)` und liegt im **Repository des Besitzers** der Tabelle; er ist eine einzelne mengenorientierte Anweisung (`INSERT … SELECT`), keine Schleife je Zeile. Ein Interface dafür gibt es nicht (Hausregel: nur bei mehreren Implementationen hinter einer Naht; hier ruft der Integrator jeden Schritt beim Namen).

### Entscheidung 3 — Atomarität, Sperre, Reihenfolge

**A (gewählt)**: eine `InTransaktionAsync`; Reihenfolge:

1. Kopierer sperren und auf aktiv prüfen (`SperreAktivenAsync`, ADR-0043) → sonst `OhneZugang` (kein Board).
2. **Boardzeile der Vorlage** mit `UPDLOCK, ROWLOCK` lesen; Sichtbarkeit und Gelöschtsein **in** der Sperre prüfen → 404 `board.nicht-gefunden` (nicht sichtbar, unbekannt, gelöscht) — Muster ADR-0065 Entscheidung 4.
3. Kreis (`EigenenAnlegenAsync`), Board (`UQ_Board_Slug` → `SlugVergeben`), Spalten samt Abbildung, dann je Teil sein Schritt in der Reihenfolge der Liste, Administratorrecht für den Kopierer, Ereignis `board.dupliziert`.
4. Commit, danach `IEreignisverteiler.MeldenAsync`.

**Sperre**: Sie macht die Lesungen der Vorlage untereinander gleich alt, **sofern jeder Schreiber, der Spalten oder Spaltenverweise ändert, dieselbe Zeile sperrt**. Das wird Regel für die Interactions I0075–I0082 (steht in A00113 und gilt als Prüfpunkt im Review): *Wer Spalten ändert (I0075) oder Einstellungen, die auf Spalten verweisen (I0080, I0081), nimmt `UPDLOCK, ROWLOCK` auf der Boardzeile — wie `BoardNummernkreisSetzen` und `BoardUmbenennen` es bereits tun.* Kartenbewegungen, Info und Rechte sperren die Boardzeile nicht und werden nicht blockiert (Info ist eine Zeile mit Text und Version, in sich gleich alt; Plätze und Rechte werden nicht kopiert). Ein Deadlock ist ausgeschlossen: die Transaktion hält die Vorlagenzeile und fügt nur **neue** Zeilen ein, die niemand sonst kennt.

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Sperre der Vorlagenzeile (gewählt)** | einfache Regel, Muster im Bestand, dauert Millisekunden | Schreiber ohne Sperre könnten die Gleich-Alt-Zusicherung brechen — daher die Regel und ein Test je Schreiber |
| B | `SNAPSHOT`-Isolation für diese Transaktion | echte Gleichzeitigkeit ohne Sperre | `ALLOW_SNAPSHOT_ISOLATION` ist nicht gesetzt (nur RCSI, ADR-0031); neue Datenbankeinstellung für einen Fall |
| C | `REPEATABLE READ` auf jede Lesung | keine zusätzliche Regel | blockiert Bearbeiter von Spalten der Vorlage länger und nach Teil; deadlockanfälliger |
| D | Keine Sperre, „am Ende prüfen“ | schnell | Stand zerrissen möglich (Szenario 3) |

**Eigenschaft**: scheitert ein Schritt (Fremdschlüssel, Zeitüberschreitung), rollt alles zurück — auch Kreis und Slug sind frei. Ein Fehler gibt `500` mit Protokollzeile (X00004), nie ein halbes Board.

### Entscheidung 4 — Erweiterungspunkt: der Schemawächter

Damit kein künftiger Teil beim Duplizieren vergessen wird, gilt:

1. `Boardteile` führt für **jede** Tabelle mit einer Spalte `BoardId` oder einem Fremdschlüssel auf `dbo.Board` genau einen Eintrag: `Kopiert` (mit Schritt und Spaltenliste) oder `Nicht kopiert` (mit Grund in einem Satz).
2. **Schemawächter** (Integrationstest gegen die migrierte Testdatenbank, Fehlermeldung nennt die Tabelle und den Satz „Eintrag in `Boardteile` fehlt — kopieren oder Grund nennen“): jede Tabelle mit `BoardId`-Spalte oder FK auf `dbo.Board` steht in `Boardteile`; jeder Eintrag nennt eine bestehende Tabelle.
3. **Spaltenwächter** je kopierter Tabelle (derselbe Test): die Spalten der Tabelle = die Spalten, die der Schritt kopiert **plus** die ausdrücklich ersetzten (Schlüssel, `BoardId`, Audit, Version). Eine neue Spalte in `dbo.Spalte` (Einstellung I0076!) ohne Anpassung des Schritts macht den Bau rot — ohne Fixture mit Werten.
4. **Kopierprobe** (Integration, Zählung): eine Vorlage mit nicht leeren Zeilen in **jeder** kopierten Tabelle wird dupliziert; die Kopie trägt je Tabelle gleich viele Zeilen mit gleichen Werten (ohne Schlüssel, Audit, Verweise-Abbildung) und in **jeder** nicht kopierten Tabelle keine.

**Definition of Done für I0076–I0082, I0137, I0149** (und jeden künftigen Board-Teil): Eintrag in `Boardteile`, Kopierschritt beim Besitzer, Zeile im Wächter-Fixture, Abnahmezeile im Akzeptanztest („Kopie trägt die Einstellung“). Das ist die Vorsorge dafür, dass das Kriterium von I0084 mit dem **letzten** dieser Teile vollständig erfüllt ist (siehe Aufteilung im Bericht).

Verworfen: nur eine Checkliste in der WBS (Menschen vergessen), reflexionsbasiertes Kopieren aller Spalten (Variante F oben).

### Entscheidung 5 — Recht und Zugang

**A (gewählt)**: Wer die Vorlage **sehen** darf (jede Stufe, Superadmin; `Sichtbarkeitsfilter` wie beim Lesen), darf sie duplizieren; die Kopie gehört ihm als Administrator, sonst niemandem. Nicht sichtbar → 404 `board.nicht-gefunden` (nie 403, kein Orakel). Zugang: **nur Sitzung** (Vorgabe der Zugangsgrenze, ADR-0064). Das Original wird nicht verändert: kein Ereignis, keine Version, keine Sperre über den Aufruf hinaus.

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Sehen genügt** (Frage 1 an den PO, Empfehlung) | „Boardvorlage ist ein gewöhnliches Board“: jeder, der „Vorlage Projekt“ sieht, kann Projekte daraus anlegen; die Kopie macht nichts sichtbar, was der Aufrufer nicht schon sieht (Spalten, Info, Einstellungen sind lesbar); keine Rechte werden verändert | ein Eingeladener bekommt eine Kopie, die er bearbeiten darf — folgerichtig: sie ist ein neues Board |
| B | Bearbeiten | „wer an der Vorlage arbeitet“ | dieselbe Information, ein höheres Recht ohne Gewinn an Schutz |
| C | Administrator der Vorlage | Vorlage bleibt Sache ihrer Verwalter | Vorlagen für viele sind unbrauchbar (jeder müsste Administrator sein); auf der Seite „Einrichten“ nur für Administratoren erreichbar (D0008) |

**Zugang nach der Regel von ADR-0064** (drei Bedingungen für `.AuchMitKey()`, gemeinsam): (1) Fachdatum unter Boardrecht — ja; (2) ein Agent braucht den Weg für die Arbeit an Karten — **nicht belegt**: PO #49 erlaubt Anlegen, aber das Kopieren von Einstellungen ist die Art Handlung, die I0046 dem Agenten verwehrt (Spalten, Klassen, Termine, Rechte setzen); (3) größter Schaden eines gestohlenen Keys — ein Board je Aufruf mit der Größe der Vorlage, begrenzt durch I0047. Ergebnis: **kein** `.AuchMitKey()` (Frage 3 an den PO); mit Key 403 `anmeldung.sitzung-erforderlich` durch die Vorgabe. Öffnen später = eine Zeile am Weg und ein Eintrag in der festen Liste von ADR-0064.

### Entscheidung 6 — Weg, Körper, Antwort, Ereignis

- Weg: **`POST /api/boards/{slug}/kopien`** mit `{"titel": "Projekt Alpha"}` → `201`, `Location: /api/boards/<neuer-slug>`, Rumpf wie `POST /api/boards` (`{slug, titel, spalten: [{id, name, abschluss}], nummernkreis: {art, kennung, naechste}, recht}`) plus `vorlage: <slug>`. Eine Ressource „Kopie“ unter der Vorlage, `POST` ist nicht idempotent (zweimal mit gleichem Titel = zweites `409`, weil der Slug fest ist). Verworfen: `PUT …/duplikat` (Idempotenz ohne Schlüssel gibt es nicht), `POST /api/boards {titel, vorlage}` (mischt zwei Rechte- und Fehlerbilder in einem Weg).
- Reihenfolge der Abweisung: Anmeldung (401) → Typ `415 anfrage.kein-json` → Größe `413 anfrage.zu-gross` → JSON-Form `400 anfrage.ungueltig` → Titel `400 board.titel-leer | -zu-lang | -ohne-adresse | -ungueltig` → in der Sperre: nicht sichtbar `404 board.nicht-gefunden` → `409 board.adresse-vergeben` (Slug, wie Anlegen). Der Titel wird vor dem Lesen der Vorlage geprüft: seine Prüfung trägt keine Information über fremde Boards, und ein Unberechtigter bekommt für jeden gültigen Titel dasselbe `404`.
- **Körpergrenze** (Body-Grenze vor dem Bau, Projektregel `AI-Team/architekt.md`): höchstens **2 KiB** vor dem Puffern (100 Codepunkte, im Worst-Case als `\uXXXX`-Paare ≈ 1,2 KiB), `413 anfrage.zu-gross` bei `Content-Length` darüber **und** bei `chunked` über der Grenze, wie ADR-0065. Grenzprobe fürs Gate: Körper von 2 KiB + 1 Byte mit und ohne `Content-Length`.
- Ereignis: `BoardEreignis` bekommt die Art **`board.dupliziert`** im Verlauf der **Kopie** (nicht der Vorlage): `NeuerWert {titel, vorlageBoardId}` (der Bezug steht als Id, ADR-0049), `AlterWert` leer, Handelnder der Aufrufer. Die Vorlage bekommt nichts. Nach dem Commit meldet der Verteiler `board.dupliziert` in den Strom des **neuen** Boards (Rahmen ohne Inhalt, `Strommeldung.ZusatzfelderJeArt["board.dupliziert"] = []`; wie `board.angelegt`).

### Entscheidung 7 — Oberfläche

Duplizieren ist eine Aktion am **geöffneten Board** („Duplizieren …“ im Umschalter-Popover neben „Board anlegen“, weil der Aufrufer die Vorlage nur sehen muss und nicht Administrator ist, und als Zeile in „Einrichten · Allgemein“ für Administratoren) mit einem kleinen Dialog: Titel (vorbefüllt „<Titel> (Kopie)“, markiert), die Liste „wird übernommen: Spalten, Einstellungen, Info … / nicht übernommen: Aufgaben, Rechte, Verlauf“, Fehlerzeile bei `409` mit der belegten Adresse (Eingabe und Fokus bleiben), nach `201` öffnet das neue Board (`#/board/<neu>`). **Artboard nötig** (Gestalter, auf `D0008.dc.html` von Karte #83 aufbauen und den Dialog in `D0007` ergänzen). Die API-Interaction ist ohne Oberfläche abnehmbar (Aufteilung im Bericht).

## Entscheidung (Zusammenfassung)

1. Kopie = Struktur und Einstellungen; nie Aufgaben, Plätze, Rechte, Nutzung, Historien, Verlaufswerte, entfernte Spalten, globale Kreiszuordnung (Entscheidung 1).
2. Neues Topic `Boardkopie` als Integrator; je Teil ein Kopierschritt bei seinem Besitzer; Reihenfolge fest und lesbar (Entscheidung 2).
3. Eine Transaktion; Sperre der Vorlagenzeile; Regel für Schreiber von Spalten und Spaltenverweisen (Entscheidung 3).
4. Schemawächter, Spaltenwächter und Kopierprobe als Erweiterungspunkt; Definition of Done für künftige Board-Teile (Entscheidung 4).
5. Sehen genügt; nur Sitzung; 404 für nicht Sichtbare (Entscheidung 5).
6. `POST /api/boards/{slug}/kopien`, Titel im Körper ≤ 2 KiB, Ereignis `board.dupliziert` in der Kopie (Entscheidung 6).
7. Oberfläche: Dialog am Board, Artboard nötig (Entscheidung 7).
8. Eigener Kreis `eigen`/<neuer Slug>, Slug aus dem Titel nach der Anlegeregel, Kollision `409 board.adresse-vergeben`.

## Konsequenzen

- **Keine Migration** (kein neues Objekt; `Art` der Historie ist frei). Die nächste freie Migration bleibt `0034` (`0033` belegt `karte/30`).
- **Neue Bausteine**: `KanbanE.BL/Boardkopie/` ([A00113](../Architektur/A00113-board-duplizieren.md)); `BoardRepository.SpaltenKopierenAsync` (liefert die Abbildung), `BoardInfoRepository.KopierenAsync`, `TranskripterfassungRepository.WertKopierenAsync`, `EreignisRepository.BoardDupliziertAnhaengenAsync`; Web `Boards/Boardkopieendpunkt.cs`; `BoardRepository.BoardEinfuegenAsync` und `RechteRepository.GewaehrenAsync` werden unverändert wiederverwendet.
- **Architekturtests**: R5 (Testordner `KanbanE.BL.Tests/Boardkopie`), R6 (`Boardkopie` ruft, wird nicht gerufen — der Ring-Test läuft ohne Ausnahme), R4 (`board.dupliziert` in der Liste der Ereignisorte), die R4-Liste „Boardtabelle hat genau ein schreibendes Repository“ bekommt `BoardTranskriptwert` (heute nur `Transkriptvorgabe`), und der Schemawächter selbst (Entscheidung 4).
- **Regeln für die Interactions I0075–I0082** (siehe A00113): Sperre der Boardzeile bei Spalten und Spaltenverweisen; Eintrag in `Boardteile`; Kopierschritt beim Besitzer; Akzeptanzzeile „Kopie trägt die Einstellung“.
- **Schwächen, bewusst in Kauf genommen**: ein Eingeladener kopiert die Info der Vorlage (er sieht sie ohnehin); zwei Kopien mit gleichem Titel scheitern (`409`, der Slug ist fest) — der Nutzer wählt einen anderen Titel, ein Zähler-Suffix wird nicht geraten (keine heimliche Adresse); ein Superadmin, der eine Kopie macht, hat sie als Administrator wie bei `BoardAnlegen`; ein Board mit sehr vielen Spalten blockiert Schreiber der Spalten der Vorlage für die Dauer einer mengenorientierten Anweisung je Teil (Millisekunden).
- **Größe**: je Teil eine Anweisung; keine Antwort enthält die Vorlage (nur die Kopie, wie Anlegen). Abnahme-Probe: Vorlage mit der Obergrenze der Spalten aus I0075 (Annahme 100) und dem Messbestand an Terminen, Duplizieren in unter 1 s, `GET` der Kopie in der Zeit des Boardlesens.
- **Sicherheit**: Keine neue Zugriffsgrenze (gleiche Anmeldepflicht, gleiche Sichtbarkeit wie das Lesen, gleiche Eingabe wie das Anlegen, nur Sitzung); eine Angriffsmatrix ist nicht nötig. Zu prüfen im Review: 404 byte-gleich für „unbekannt“ und „nicht sichtbar“; die Kopie enthält nie etwas, das der Aufrufer in der Vorlage nicht lesen darf (heute: Info, Spalten, Transkriptwert sind lesbar; **jeder neue Teil prüft in seinem Eintrag in `Boardteile`, ob er für Eingeladene lesbar ist** — sonst Frage an den PO vor dem Kopieren); Verstärkung (ein Aufruf, viele Zeilen) ist auf die Größe der Vorlage begrenzt und über I0047 abgefangen.

## Pre-Mortem

1. „Die Kopie hat die Fever-Zielspalte der **Vorlage**.“ — der Schritt kopiert den Verweis ohne Abbildung. Gegenmittel: Verweise auf Spalten laufen nur über die Abbildung, Probe in der Kopierprobe („Zielspalte der Kopie ∈ Spalten der Kopie“); Spaltenwächter.
2. „Mit I0079 fehlen die Termine in der Kopie, niemand merkt es.“ — Schemawächter wird rot, bis `BoardTermin` in `Boardteile` steht.
3. „Eine Spalte wird umbenannt, während kopiert wird.“ — Sperre der Boardzeile (Regel für I0075), Test je Schreiber.
4. „Duplizieren ist plötzlich der schnellste Weg zum Zuordnen eines globalen Kreises.“ — ausgeschlossen: eigener Kreis, nie die Zuordnung der Vorlage (Entscheidung 1).
5. „Ein Agent legt 10 000 Kopien an.“ — mit Key zu (Entscheidung 5); mit Sitzung begrenzt I0047.
6. „Jemand benennt die Vorlage um, die Kopie trägt `vorlageBoardId` und zeigt auf den neuen Titel.“ — gewollt: Verweis per Id, nie per Titel (ADR-0049).
7. „Das Topic `Boardkopie` wächst zur Sammelstelle.“ — es besitzt keine Tabelle und keine Fachregel außer der Reihenfolge; ein Schritt, der Fachregeln braucht, gehört in seinen Besitzer (Prüfpunkt im Review).

## Fragen an den PO — mit Empfehlung (ohne Antwort gilt die Empfehlung)

1. Wer darf eine Vorlage duplizieren? Empfehlung: jeder, der das Board sieht (auch „eingeladen“); Alternative: nur Administratoren der Vorlage.
2. Wird der Info-Text des Boards mitkopiert? Empfehlung ja (Anleitung und Arbeitsregeln einer Vorlage); Alternative: leer lassen.
3. Darf ein Agent mit Key duplizieren? Empfehlung nein (die Regel von I0046: Einstellungen setzt ein Mensch); öffnen, sobald ein Ablauf es braucht.
4. Soll die Kopie den globalen Nummernkreis der Vorlage übernehmen? Empfehlung nein (eigener Kreis ab 1; der Superadmin ordnet bei Bedarf zu, ADR-0061).

## Quellen / Bezüge

- `Source/KanbanE.BL/Boards/BoardAnlegen.cs`, `BoardRepository.cs`, `Boardtitelpruefung.cs`, `Info/BoardInfoRepository.cs`, `Rechte/RechteRepository.cs` (`SperreBoardzeile`), `Nummernkreiszuordnung/BoardNummernkreisSetzen.cs`
- `Source/KanbanE.BL/Transkripterfassung/BoardTranskriptLesen.cs`, `TranskripterfassungRepository.cs`; `Source/KanbanE.BL/Ereignisse/EreignisRepository.cs`, `Strommeldung.cs`
- `Source/KanbanE.BL/Migrationen/0003_boards.sql`, `0005_board_ansehen.sql`, `0006_aufgabe.sql`, `0007_board_info.sql`, `0030_transkripterfassung.sql`
- `Source/KanbanE.BL.Tests/Architektur/ArchitekturTests.cs` (R4, R5, R6)
- [ADR-0013](0013-boards-schluessel-nummernkreis-rechte-und-anlegen.md), [ADR-0049](0049-verweise-per-primaerschluessel-zustaendige-per-person-id-anwendung-mit-surrogat-id-ereignisse-neu-per-id-altform-bleibt-schemaregel-als-architekturtest.md), [ADR-0054](0054-zyklenfreiheit-in-allen-topics-herkunft-im-lesen-als-eigener-lesewert-verweise-nur-ueber-typen-auf-oberster-ebene-vor-adr-0053.md), [ADR-0061](0061-boarduebergreifende-nummernkreise-praefix-fest-und-nie-wieder-frei-board-zeigt-per-id-auf-den-kreis-umstellen-wirkt-nur-auf-neue-aufgaben-eine-zaehlerzeile-je-kreis-anzeige-nach-art-pflegen-nur-superadmin-mit-sitzung.md), [ADR-0064](0064-mit-api-key-aufrufen-datenwege-einzeln-per-auchmitkey-nach-regel-rechte-des-eigentuemers-key-schema-und-zugangsgrenze-in-der-beschreibung-strom-eigene-interaction.md); ADR-0065 (auf `karte/83`, `Dokumentation/ADRs/0065-board-umbenennen-…`)
