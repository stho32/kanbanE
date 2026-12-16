---
id: A00180
name: Aufgabe Verlauf
code: KanbanE.BL/Aufgaben/Verlauf
ebene: Komponente
eltern: A00031
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Aufgaben/Verlauf/
  - Source/KanbanE.BL/Ereignisse/Aufgabenverlauf/
  - Source/KanbanE.Web/Aufgaben/
verwandt:
  - A00015
  - A00026
  - A00098
  - A00120
  - A00122
  - A00144
  - A00181
domaene: []
---

# Aufgabe Verlauf

## Verantwortung

Der Baustein liest einer berechtigten Person die Spur einer Aufgabe — Anlegen, Änderungen, Bewegungen, je mit Person und fachlichem Zeitpunkt — seitenweise, neueste zuerst, aus den beiden Historientabellen und zeigt dabei nur, was sie sehen darf.

## Schnittstellen

- eingehend (Soll, I0113): `AufgabeVerlaufLesen.AusfuehrenAsync(AngemeldeterBenutzer, Aufgabenkennung, Verlaufswahl(Limit, Nach?), ct)` → `Seite(Eintraege, Anzahl, Weiter?) | NichtGefunden` aus `GET /api/aufgaben/{guid}/verlauf?limit=&nach=`; dünner Adapter in `KanbanE.Web/Aufgaben/` (Muster `Kommentarendpunkt`), `.AuchMitKey()`, Wirkung `aufgabe`, ohne Mindeststufe, `Cache-Control: no-store`; `Verlaufswahl` ist geprüft (`limit` 1–100, Vorgabe 50; `nach` = `<Ticks>.<Nr>`), jede Abweichung `400 verlauf.ungueltig` vor der Sicht ([ADR-0121](../ADRs/0121-verlauf-der-karte-ein-lesender-weg-je-aufgabe-aus-den-beiden-historientabellen-zur-lesezeit-nur-sichtbare-boards-feste-positivliste-der-felder-je-art-schluesselseiten-nach-fachlichem-zeitpunkt-neueste-zuerst.md) Festlegung 1)
- ausgehend: Sicht der Aufgabe wie [A00098](A00098-aufgabe-lesen.md) (`PlatzRepository.LiesSichtbareDerAufgabeAsync`, `SiehtDieAufgabe`); für unbekannt, nicht sichtbar und gelöscht dieselbe Antwort `404 aufgabe.nicht-gefunden`
- ausgehend (Leser, nur lesend, in [A00026](A00026-ereignisse.md)): `AufgabenverlaufRepository` (Topic Ereignisse) liest `dbo.AufgabeEreignis` und `dbo.Spaltenwechsel` mit `UNION ALL` je `AufgabeId`; Sichtprädikat, Faltung des Anlegezugangs, Sortierung `Zeitpunkt DESC, Nr DESC` und Seitenschranke stehen in **einer** Abfrage für Zählung und Seite; der Leser kennt weder Rechte noch Anzeige und gibt eigene Lesewerte (`Verlaufszeile`) zurück ([ADR-0054](../ADRs/0054-zyklenfreiheit-in-allen-topics-herkunft-im-lesen-als-eigener-lesewert-verweise-nur-ueber-typen-auf-oberster-ebene-vor-adr-0053.md): Ereignisse hängen nie von Aufgaben ab)
- ausgehend: `Sichtbarkeitsfilter` ([A00015](A00015-rechte.md)) als Quelle der sichtbaren Boards (`QuelleMitBoardrecht`, Superadmin `QuelleFuerSuperadmin`), dasselbe Prädikat wie Boardsuche und Übersicht
- ausgehend: Auflösung der Verweise je Seite, **je Verweisart eine Abfrage** (Personen samt Stilllegung, Spalten samt Board, Klassen, Signale, Anwendungen, abgelöste Kürzel nach [ADR-0049](../ADRs/0049-verweise-per-primaerschluessel-zustaendige-per-person-id-anwendung-mit-surrogat-id-ereignisse-neu-per-id-altform-bleibt-schemaregel-als-architekturtest.md)); keine Abfrage je Eintrag
- eingehend (rein): `Verlaufssicht.Beurteile(zeile, sichtbareBoards, istSuperadmin)` → `Voll | OhneOrt | Verborgen` (Festlegung 4; die eine Stelle der Regel, auch für I0043) und `Verlaufsdarstellung.Bilde(zeile, aufgeloest)` → Eintrag nach der Positivliste (Notizen); beide ohne Datenbank und Uhr
- ausgehend: `Lesemass(Abfragen, Zeilen)` wie [A00098](A00098-aufgabe-lesen.md)/`KommentareLesen` für die Zähler der Abnahme
- Antwort: `{eintraege: [{art, zeitpunkt, nachgetragen: null | {geschriebenAm}, wer: {kuerzel, name, stillgelegt}, ueber: null | {kuerzel, name}, …Felder der Art}], anzahl, weiter: null | "<Ticks>.<Nr>"}`; `anzahl` zählt nur sichtbare Einträge; Zeitpunkte mit Versatz zur UTC (Leitplanke 5)
- Protokoll: `aufgabe.verlauf-gelesen` mit Aufgaben-Id, Benutzer, `anzahl`, `limit`; nie Titel, Namen oder Werte ([A00036](A00036-protokollzeile.md), Leitplanke 11); `Pfadfeld.MengenEinerAufgabe` bekommt `verlauf`

## Abhaengigkeiten

- [A00031 Aufgaben](A00031-aufgaben.md) (Eltern), [A00026 Ereignisse](A00026-ereignisse.md) (Leser der Tabellen), [A00015 Rechte](A00015-rechte.md), [A00052 Personen](A00052-personen.md) (Person, Kürzelregister), [A00098 Aufgabe lesen](A00098-aufgabe-lesen.md) (Sicht der Aufgabe), [A00144 Sichtbarkeit der Lesewege](A00144-sichtbarkeit-der-lesewege.md) (Wirkung, Differenztest, Ausnahmeliste), [A00120 Handelnde Person](A00120-handelnde-person.md) (`ueber`)

## Entscheidungen

- [ADR-0121: Verlauf der Karte](../ADRs/0121-verlauf-der-karte-ein-lesender-weg-je-aufgabe-aus-den-beiden-historientabellen-zur-lesezeit-nur-sichtbare-boards-feste-positivliste-der-felder-je-art-schluesselseiten-nach-fachlichem-zeitpunkt-neueste-zuerst.md) — Vorgeschlagen, 2026-12-16 (Frage 1 Sichtbarkeit an den PO; Empfehlung strikt)

## Offene Fragen

- Frage 1 der ADR-0121 (verborgene Boards: strikt, anonym oder Marker), Frage 2 (Ereignisnummer im Cursor als Zeile 9 der Ausnahmeliste), Frage 3 (Beschreibung nur als „geändert“), Frage 5 (Kommentare und Fortschritt nicht im Verlauf) entscheidet der product-owner; bis zur Antwort gilt die Empfehlung.
- Die Gegenseite von `aufgabe.ausgegliedert` und `teilaufgabe.ausgegliedert` (die andere Aufgabe) steht nicht im Verlauf; sie bräuchte eine eigene Sichtprüfung der anderen Aufgabe (Folgekarte, wenn jemand sie fordert).

## Notizen / Quellen

**Ist** (`karte/113` = `main` 7ace20e5): kein Leser der Aufgabenhistorie; `Spaltenwechsel` und `AufgabeEreignis` werden von `EreignisRepository` geschrieben und nur von `VerlaufsgrenzeRepository` (Nachtragen) gelesen; ein Platzhalter im Fenster. **Soll**: ein Leser, ein Interactor, ein Weg, eine Sichtfunktion, eine Positivliste; keine Migration, kein neuer Schreibweg.

**Invarianten**: (V1) Antwort und `anzahl` entstehen aus **demselben** SQL-Prädikat; (V2) kein Feld einer Art außerhalb ihrer Zeile der Positivliste; eine Art ohne Zeile erscheint ohne Werte; (V3) der erste Zugang je (Aufgabe, Board) auf dem Anlegeboard entfällt, jeder spätere Zugang ist ein Eintrag; (V4) die Reihenfolge ist `Zeitpunkt DESC, Nr DESC` und der Cursor `(Zeitpunkt, Nr)` ist nur eine Schranke im Pfad der Aufgabe, nie ein Schlüssel; (V5) eine Altform (Kürzel, `zustaendige`) und eine Neuform (Ids) desselben Ereignisses ergeben denselben Eintrag; (V6) der Leser schreibt nie und liest für `aufgabe.beschreibung` und `aufgabe.commits` nie den Rohwert; (V7) die Person der Handlung kommt aus `PersonId` der Zeile, nur bei `NULL` (Altzeile) aus dem Benutzer.

**Positivliste je Art** (Felder außer den Grundfeldern `art`, `zeitpunkt`, `nachgetragen`, `wer`, `ueber`):

| Art | Felder |
|---|---|
| `aufgabe.angelegt` | `titel`, `zustaendige [{kuerzel, name, stillgelegt}]`, `board {slug, titel}` und `spalte {id, name}` **nur** bei sichtbarem Board; nie `schluessel` |
| `aufgabe.titel` | `alt`, `neu` (Text) |
| `aufgabe.klasse` | `alt`, `neu` (`null` oder `{schluessel}`, wie [A00098](A00098-aufgabe-lesen.md) für geerbte Klassen) |
| `aufgabe.labels` | `alt`, `neu` (Listen von Text) |
| `aufgabe.faellig` | `alt`, `neu` (`JJJJ-MM-TT` oder `null`) |
| `aufgabe.beschreibung` | `laenge` (Zeichen des neuen Textes) |
| `aufgabe.herkunft` | `gesetzt` (Wahrheitswert), `anwendung` (heutiges Kürzel), `verweis` (Text) |
| `aufgabe.commits` | `anzahl` |
| `aufgabe.signal` | `gesetzt`, `signal {schluessel, bezeichnung}` |
| `aufgabe.zustaendige` | `gesetzt`, `person {kuerzel, name, stillgelegt}` |
| `aufgabe.reserviert` | `instanz` (Text), `person`, bei Übernahme `abgeloest {instanz, person}` |
| `aufgabe.freigegeben` | `instanz`, `person` |
| `teilaufgabe.angelegt`, `.text`, `.erledigt`, `.geoeffnet`, `.entfernt`, `.wiederhergestellt`, `.verschoben` | `text` (alt und neu bei `.text`) |
| `aufgabe.ausgegliedert`, `teilaufgabe.ausgegliedert` | keine (Gegenseite siehe Offene Fragen) |
| `aufgabe.bewegt` (Spaltenwechsel mit Von) | `board {slug, titel}`, `von {id, name}`, `nach {id, name}` |
| `aufgabe.zugang` (Spaltenwechsel ohne Von, nicht der Anlegezugang) | `board`, `nach` |
| `aufgabe.board-entfernt` | `board`, nur bei sichtbarem Board (sonst verborgen) |
| jede andere Art | keine (nur Grundfelder); eine Zeile folgt mit der Karte, die die Art einführt |

Ein Name oder Text ist Fremdtext: die Oberfläche setzt ihn nur als `textContent` ([X00013](Aspekte/X00013-darstellung-fremden-textes.md), [A00181](A00181-verlauf-ansicht-der-oberflaeche.md)). Eine gelöschte Spalte erscheint als `{id, name: null}`.

**Erster Test** (Integration gegen SQL Server, `GestellteUhr`, keine Provider außer der Uhr ersetzt; Benutzer `mi` mit `bearbeiten` auf „Entwicklung“): Aufgabe #1 zur Zeit T0 angelegt (Zugang in „Zu erledigen“), T1 umbenannt („Login“ → „Login reparieren“), T2 nach „In Arbeit“, T3 nach „Erledigt“ → `Seite` mit **4** Einträgen in der Folge `aufgabe.bewegt` (T3, von „In Arbeit“ nach „Erledigt“), `aufgabe.bewegt` (T2), `aufgabe.titel` (T1, alt „Login“, neu „Login reparieren“), `aufgabe.angelegt` (T0, Titel „Login“), je `wer` = `mi`, `anzahl` 4, `weiter` `null`; Zusatzfälle: ein Eintrag nachgetragen (`zeitpunkt` früher als T0 + 1 s, `nachgetragen.geschriebenAm` = Uhr) steht an seinem fachlichen Platz; Aufgabe auch auf „Personal“ (ohne Recht für `jb`) → `jb` sieht dieselben Einträge ohne die auf „Personal“, `anzahl` ohne sie; `limit` 2 → `weiter` gesetzt, die zweite Seite hat die übrigen zwei und `weiter` `null`; Zähler `Lesemass.Abfragen` gleich bei 4 und 100 Einträgen.

**Betrieb**: kein Start- oder Gesundheitsschritt, keine Konfiguration, keine Migration. Fehlerpfad: Datenbank nicht erreichbar → 500 mit Protokollzeile ohne Werte ([X00004](Aspekte/X00004-fehlerbehandlung.md)); jeder Aufruf liest nur, kein Schloss außer dem Lesen unter RCSI. Last: Sortieren über die Zeilen **einer** Aufgabe je Seite; die Messung beim Bau steht in der ADR-0121 („Messung beim Bau“), die Reserve ist ein Index über `(AufgabeId, Zeitpunkt DESC, Nr DESC)` je Tabelle in einer Migration, ohne Änderung der Schnittstelle. Wachstum: die Historie wird nie gekürzt (Leitplanke 7); die Seite ist durch `limit` begrenzt.

**Body-Grenze**: nicht anwendbar — der Weg liest keinen Anfragekörper.

**Angriffsfläche** (Matrix nötig, Label `sicherheit`, security-reviewer **vor dem Bau**): Aufgabe auf zwei Boards, Betrachter sieht eines (Differenz und Markerscan über `eintraege`, `anzahl`, `weiter`, Nachtrag-Zeitpunkte); Zähl- und Seitenprädikat gleich (Mutant); Cursor aus fremder Aufgabe oder Zukunft (nur Schranke, keine Ausgabe fremder Zeilen); `nach` und `limit` an den Grenzen (0, 1, 100, 101, doppelt, Schreibvarianten, `+`, führende Nullen); Reihenfolge der Abweisungen byte-gleich für unbekannt und unsichtbar; Positivliste mit Markern in `schluessel`, Beschreibung, Hash; `ueber` für Key-Aufrufe (Eigentümer sichtbar für jeden mit Leserecht, PO 2026-12-11); Altform mit Kürzel; stillgelegte Person; Fremdtext mit Steuer- und Bidi-Zeichen in Titel, Label, Teilaufgabentext (Anzeige in A00181); Key ohne Rechte.
