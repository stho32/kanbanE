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

Der Baustein liest einer berechtigten Person die Spur einer Aufgabe — Anlegen, Änderungen, Bewegungen, je mit Person und fachlichem Zeitpunkt — seitenweise, neueste zuerst, aus den beiden Historientabellen und zeigt dabei nur, was sie sehen darf — eine Bewegung auf einem Board, das sie nicht sehen darf, als anonymen Eintrag ohne Ort.

## Schnittstellen

- eingehend (Soll, I0113): `AufgabeVerlaufLesen.AusfuehrenAsync(AngemeldeterBenutzer, Aufgabenkennung, Verlaufswahl(Limit, Nach?), ct)` → `Seite(Eintraege, Anzahl, Weiter?) | NichtGefunden` aus `GET /api/aufgaben/{guid}/verlauf?limit=&nach=`; dünner Adapter in `KanbanE.Web/Aufgaben/` (Muster `Kommentarendpunkt`), `.AuchMitKey()`, Wirkung `aufgabe`, ohne Mindeststufe, `Cache-Control: no-store`; `Verlaufswahl` ist geprüft (`limit` 1–100, Vorgabe 50; `nach` = `<Ticks>.<Nr>`), jede Abweichung `400 verlauf.ungueltig` vor der Sicht ([ADR-0121](../ADRs/0121-verlauf-der-karte-ein-lesender-weg-je-aufgabe-aus-den-beiden-historientabellen-zur-lesezeit-nur-sichtbare-boards-feste-positivliste-der-felder-je-art-schluesselseiten-nach-fachlichem-zeitpunkt-neueste-zuerst.md) Festlegung 1)
- ausgehend: Sicht der Aufgabe wie [A00098](A00098-aufgabe-lesen.md) (`PlatzRepository.LiesSichtbareDerAufgabeAsync`, `SiehtDieAufgabe`); für unbekannt, nicht sichtbar und gelöscht dieselbe Antwort `404 aufgabe.nicht-gefunden`
- ausgehend (Leser, nur lesend, in [A00026](A00026-ereignisse.md)): `AufgabenverlaufRepository` (Topic Ereignisse) liest `dbo.AufgabeEreignis` und `dbo.Spaltenwechsel` mit `UNION ALL` je `AufgabeId`; Sichtprädikat, Faltung des Anlegezugangs, Sortierung `Zeitpunkt DESC, Nr DESC` und Seitenschranke stehen in **einer** Abfrage für Zählung und Seite; der Leser kennt weder Rechte noch Anzeige und gibt eigene Lesewerte (`Verlaufszeile`) zurück ([ADR-0054](../ADRs/0054-zyklenfreiheit-in-allen-topics-herkunft-im-lesen-als-eigener-lesewert-verweise-nur-ueber-typen-auf-oberster-ebene-vor-adr-0053.md): Ereignisse hängen nie von Aufgaben ab)
- ausgehend: `Sichtbarkeitsfilter` ([A00015](A00015-rechte.md)) als Quelle der sichtbaren Boards (`QuelleMitBoardrecht`, Superadmin `QuelleFuerSuperadmin`), dasselbe Prädikat wie Boardsuche und Übersicht
- ausgehend: Auflösung der Verweise je Seite, **je Verweisart eine Abfrage** (Personen samt Stilllegung, Spalten samt Board, Klassen, Signale, Anwendungen, abgelöste Kürzel nach [ADR-0049](../ADRs/0049-verweise-per-primaerschluessel-zustaendige-per-person-id-anwendung-mit-surrogat-id-ereignisse-neu-per-id-altform-bleibt-schemaregel-als-architekturtest.md)); keine Abfrage je Eintrag
- eingehend (rein): `Verlaufssicht.Beurteile(zeile, sichtbareBoards, istSuperadmin)` → `Voll | OhneOrt | Anonym | Verborgen` (Festlegung 4; die eine Stelle der Regel, auch für I0043; `Anonym` = Bewegung auf einem nicht sichtbaren Board, Zeile 10 der Ausnahmeliste) und `Verlaufsdarstellung.Bilde(zeile, aufgeloest)` → Eintrag nach der Positivliste (Notizen); beide ohne Datenbank und Uhr
- ausgehend: `Lesemass(Abfragen, Zeilen)` wie [A00098](A00098-aufgabe-lesen.md)/`KommentareLesen` für die Zähler der Abnahme
- Antwort: `{eintraege: [{art, zeitpunkt, nachgetragen: null | {geschriebenAm}, wer: {kuerzel, name, stillgelegt}, ueber: null | {kuerzel, name}, …Felder der Art}], anzahl, weiter: null | "<Ticks>.<Nr>"}`; `anzahl` zählt die Einträge `Voll`, `OhneOrt` und `Anonym`, nie `Verborgen`; Zeitpunkte mit Versatz zur UTC (Leitplanke 5)
- Protokoll: `aufgabe.verlauf-gelesen` mit Aufgaben-Id, Benutzer, `anzahl`, `limit`; nie Titel, Namen oder Werte ([A00036](A00036-protokollzeile.md), Leitplanke 11); `Pfadfeld.MengenEinerAufgabe` bekommt `verlauf`

## Abhaengigkeiten

- [A00031 Aufgaben](A00031-aufgaben.md) (Eltern), [A00026 Ereignisse](A00026-ereignisse.md) (Leser der Tabellen), [A00015 Rechte](A00015-rechte.md), [A00052 Personen](A00052-personen.md) (Person, Kürzelregister), [A00098 Aufgabe lesen](A00098-aufgabe-lesen.md) (Sicht der Aufgabe), [A00144 Sichtbarkeit der Lesewege](A00144-sichtbarkeit-der-lesewege.md) (Wirkung, Differenztest, Ausnahmeliste), [A00120 Handelnde Person](A00120-handelnde-person.md) (`ueber`)

## Entscheidungen

- [ADR-0121: Verlauf der Karte](../ADRs/0121-verlauf-der-karte-ein-lesender-weg-je-aufgabe-aus-den-beiden-historientabellen-zur-lesezeit-nur-sichtbare-boards-feste-positivliste-der-felder-je-art-schluesselseiten-nach-fachlichem-zeitpunkt-neueste-zuerst.md) — Akzeptiert, 2026-12-16 (Frage 1 vom PO: B eng, anonyme Bewegung)

## Offene Fragen

- keine. Die Fragen 1 bis 5 der ADR-0121 sind vom product-owner entschieden (2026-12-16): Frage 1 B eng, Frage 2 Zeile 9 (Cursor), Frage 3 nur „geändert“ mit Länge, Frage 5 Kommentare und Fortschritt nicht im Verlauf. Die Gegenseite der Ausgliederung ist beantwortet (Positivliste, Notizen).

## Notizen / Quellen

**Ist** (`karte/113` = `main` 7ace20e5): kein Leser der Aufgabenhistorie; `Spaltenwechsel` und `AufgabeEreignis` werden von `EreignisRepository` geschrieben und nur von `VerlaufsgrenzeRepository` (Nachtragen) gelesen; ein Platzhalter im Fenster. **Soll**: ein Leser, ein Interactor, ein Weg, eine Sichtfunktion, eine Positivliste; keine Migration, kein neuer Schreibweg.

**Invarianten**: (V0) Der anonyme Eintrag trägt genau Art, Zeitpunkt, Nachtrag und Person und ist für Bewegen und Zugang gleich; (V1) Antwort und `anzahl` entstehen aus **demselben** SQL-Prädikat; (V2) kein Feld einer Art außerhalb ihrer Zeile der Positivliste; eine Art ohne Zeile erscheint ohne Werte; (V3) der erste Zugang je (Aufgabe, Board) auf dem Anlegeboard entfällt, jeder spätere Zugang ist ein Eintrag; (V4) die Reihenfolge ist `Zeitpunkt DESC, Nr DESC` und der Cursor `(Zeitpunkt, Nr)` ist nur eine Schranke im Pfad der Aufgabe, nie ein Schlüssel; (V5) eine Altform (Kürzel, `zustaendige`) und eine Neuform (Ids) desselben Ereignisses ergeben denselben Eintrag; (V6) der Leser schreibt nie und liest für `aufgabe.beschreibung` und `aufgabe.commits` nie den Rohwert; (V7) die Person der Handlung kommt aus `PersonId` der Zeile, nur bei `NULL` (Altzeile) aus dem Benutzer.

**Positivliste je Art** (Felder außer den Grundfeldern `art`, `zeitpunkt`, `nachgetragen`, `wer`, `ueber`):

| Art | Felder |
|---|---|
| `aufgabe.angelegt` | `titel`, `zustaendige [{kuerzel, name, stillgelegt}]`, `board {slug, titel}` und `spalte {id, name}` **nur** bei sichtbarem Board; nie `schluessel` |
| `aufgabe.titel` | `alt`, `neu` (Text) |
| `aufgabe.klasse` | `alt`, `neu` (`null` oder `{schluessel}`, wie [A00098](A00098-aufgabe-lesen.md) für geerbte Klassen) |
| `aufgabe.labels` | `alt`, `neu` (Listen von Text) |
| `aufgabe.faellig` | `alt`, `neu` (`JJJJ-MM-TT` oder `null`) |
| `aufgabe.beschreibung` | `laenge` (Zeichen des neuen Textes; 0 = „entfernt“) |
| `aufgabe.herkunft` | `gesetzt` (Wahrheitswert), `anwendung` (heutiges Kürzel), `verweis` (Text) |
| `aufgabe.commits` | `anzahl` |
| `aufgabe.signal` | `gesetzt`, `signal {schluessel, bezeichnung}` |
| `aufgabe.zustaendige` | `gesetzt`, `person {kuerzel, name, stillgelegt}` |
| `aufgabe.reserviert` | `instanz` (Text), `person`, bei Übernahme `abgeloest {instanz, person}` |
| `aufgabe.freigegeben` | `instanz`, `person` |
| `teilaufgabe.angelegt`, `.text`, `.erledigt`, `.geoeffnet`, `.entfernt`, `.wiederhergestellt`, `.verschoben` | `text` (alt und neu bei `.text`) |
| `teilaufgabe.ausgegliedert` (Quelle) | `text` (Teilaufgabentext, ≤ 500 Zeichen), `neueAufgabeId` (Guid der neuen Aufgabe) und `neueAufgabeNummer` (Text in der Anzeigeform, `entwicklung#2`; eigenes Feld, Nachtrag 2026-12-16) **nur, wenn der Betrachter die neue Aufgabe sehen darf**, sonst **beide** `null`; die Sichtprüfung ist **eine** Abfrage je Seite über alle ausgegliederten Aufgaben (`SiehtDieAufgabe`-Prädikat, A00098), nie je Eintrag |
| `aufgabe.ausgegliedert` (die neue Aufgabe) | keine; nie Titel, Nummer oder Guid der Quelle |
| `aufgabe.archiviert`, `aufgabe.zurueckgeholt` | keine (auch kein Board) |
| `aufgabe.bewegt` (Spaltenwechsel mit Von, `Voll`) | `board {slug, titel}`, `von {id, name}`, `nach {id, name}` |
| `aufgabe.zugang` (Spaltenwechsel ohne Von, nicht der Anlegezugang, `Voll`) | `board`, `nach` |
| `aufgabe.bewegt-anonym` (jede Zeile der Spaltenwechsel auf einem nicht sichtbaren Board, Bewegen **und** Zugang, byte-gleich) | keine; nur Grundfelder (`art`, `zeitpunkt`, `nachgetragen`, `wer`, `ueber`); nie `board`, `von`, `nach`, Slug, Id, Spalte |
| `aufgabe.board-entfernt` | `board`, nur bei sichtbarem Board (sonst `Verborgen`, nie anonym) |
| jede andere Art | keine (nur Grundfelder); eine Zeile folgt mit der Karte, die die Art einführt |

Ein Name oder Text ist Fremdtext: die Oberfläche setzt ihn nur als `textContent` ([X00013](Aspekte/X00013-darstellung-fremden-textes.md), [A00181](A00181-verlauf-ansicht-der-oberflaeche.md)). Eine gelöschte Spalte erscheint als `{id, name: null}`.

**Erster Test** (Integration gegen SQL Server, `GestellteUhr`, keine Provider außer der Uhr ersetzt; Benutzer `mi` mit `bearbeiten` auf „Entwicklung“): Aufgabe #1 zur Zeit T0 angelegt (Zugang in „Zu erledigen“), T1 umbenannt („Login“ → „Login reparieren“), T2 nach „In Arbeit“, T3 nach „Erledigt“ → `Seite` mit **4** Einträgen in der Folge `aufgabe.bewegt` (T3, von „In Arbeit“ nach „Erledigt“), `aufgabe.bewegt` (T2), `aufgabe.titel` (T1, alt „Login“, neu „Login reparieren“), `aufgabe.angelegt` (T0, Titel „Login“), je `wer` = `mi`, `anzahl` 4, `weiter` `null`; Zusatzfälle: ein Eintrag nachgetragen (`zeitpunkt` früher als T0 + 1 s, `nachgetragen.geschriebenAm` = Uhr) steht an seinem fachlichen Platz; Aufgabe auch auf „Personal“ (ohne Recht für `jb`; dort ein Zugang und eine Bewegung, dazu eine Titeländerung und `board-entfernt`) → `jb` sieht dieselben Einträge wie ohne „Personal“ plus **zwei** anonyme Einträge „Auf einem anderen Board bewegt.“ (Zugang und Bewegung, byte-gleich bis auf Zeit und Person, ohne Marker), **die Titeländerung** (Feldänderungen sind aufgabenweit sichtbar; berichtigt 2026-12-16, Lauf 113-architekt-3, nach Matrix E1 und PO-Zeile 589 — vorher stand hier „keine Titeländerung“), kein `board-entfernt`; `anzahl` zählt die anonymen mit, `mi` sieht alles mit Ort; `limit` 2 → `weiter` gesetzt, die zweite Seite hat die übrigen zwei und `weiter` `null`; Zähler `Lesemass.Abfragen` gleich bei 4 und 100 Einträgen.

**Betrieb**: kein Start- oder Gesundheitsschritt, keine Konfiguration, keine Migration. Fehlerpfad: Datenbank nicht erreichbar → 500 mit Protokollzeile ohne Werte ([X00004](Aspekte/X00004-fehlerbehandlung.md)); jeder Aufruf liest nur, kein Schloss außer dem Lesen unter RCSI. Last: Sortieren über die Zeilen **einer** Aufgabe je Seite; die Messung beim Bau steht in der ADR-0121 („Messung beim Bau“), die Reserve ist ein Index über `(AufgabeId, Zeitpunkt DESC, Nr DESC)` je Tabelle in einer Migration, ohne Änderung der Schnittstelle. Wachstum: die Historie wird nie gekürzt (Leitplanke 7); die Seite ist durch `limit` begrenzt.

**Body-Grenze**: nicht anwendbar — der Weg liest keinen Anfragekörper.

**Angriffsfläche** (Matrix nötig, Label `sicherheit`, security-reviewer **vor dem Bau**): Aufgabe auf zwei Boards, Betrachter sieht eines (Differenz und Markerscan über `eintraege`, `anzahl`, `weiter`, Nachtrag-Zeitpunkte); Zähl- und Seitenprädikat gleich (Mutant); Anonymer Eintrag: Marker in Board, Slug, Spalten (Von und Nach), Unterscheidung von Bewegen und Zugang (byte-gleich), Anlegezugang auf verborgenem Board gefaltet, `board-entfernt` auf verborgenem Board nicht sichtbar, Feldänderung **sichtbar** (`Voll`, aufgabenweit; berichtigt 2026-12-16: vorher „nicht sichtbar“, Matrix E1/D3, PO-Zeile 589), nie mit Ort, Nachtrag und `ueber` am anonymen Eintrag, `anzahl` und Cursor zählen ihn, Mutant „anonymer Eintrag trägt Board“ rot, Mutanten „Feldänderung als anonym“ und „Feldänderung als verborgen“ rot, Mutant „neue Art mit Ort ohne Regel → `Voll`“ rot, archiviertes und gelöschtes Board (Zugang und Bewegung anonym, nach dem Zurückholen `Voll`), Sicht zur Lesezeit (Recht erteilt oder entzogen wirkt rückwirkend, auch zwischen zwei Seiten); `teilaufgabe.ausgegliedert` mit nicht sichtbarer neuer Aufgabe → `neueAufgabeId` und `neueAufgabeNummer` `null` (kein Unterschied zu nicht vorhanden); Cursor aus fremder Aufgabe oder Zukunft (nur Schranke, keine Ausgabe fremder Zeilen); `nach` und `limit` an den Grenzen (0, 1, 100, 101, doppelt, Schreibvarianten, `+`, führende Nullen, Zeit außerhalb des Bereichs, alle `400 verlauf.ungueltig`, nie 500); Route `/api/aufgaben/{guid}/verlauf` fällt nicht in `{kreis}/{nummer}` (Probe A8); `anzahl` ist die Gesamtzahl auf jeder Seite (E5); Reihenfolge der Abweisungen byte-gleich für unbekannt und unsichtbar; Positivliste mit Markern in `schluessel`, Beschreibung, Hash; `ueber` für Key-Aufrufe (Eigentümer sichtbar für jeden mit Leserecht, PO 2026-12-11); Altform mit Kürzel; stillgelegte Person; Fremdtext mit Steuer- und Bidi-Zeichen in Titel, Label, Teilaufgabentext (Anzeige in A00181); Key ohne Rechte.

**Nachtrag 2026-12-16 (Lauf 113-architekt-3, nach Angriffsmatrix I0113 und PO-Zeilen 586–593; [ADR-0121](../ADRs/0121-verlauf-der-karte-ein-lesender-weg-je-aufgabe-aus-den-beiden-historientabellen-zur-lesezeit-nur-sichtbare-boards-feste-positivliste-der-felder-je-art-schluesselseiten-nach-fachlichem-zeitpunkt-neueste-zuerst.md) Nachtrag zu Festlegung 4):** `Verlaufssicht.Beurteile` liefert für Feldänderungen (`BoardId` NULL) immer `Voll`, für `aufgabe.angelegt` `OhneOrt`, für Spaltenwechsel auf einem nicht sichtbaren (auch archivierten oder gelöschten) Board `Anonym`, für `aufgabe.board-entfernt` `Verborgen`, für eine neue Art mit Board-Bezug ohne Regel `Verborgen`. Die Sicht wird zur Lesezeit gerechnet, `anzahl` ist die Gesamtzahl, Fehler heißen `verlauf.ungueltig` (Cursor nur kanonisch), Reihenfolge 401 → `aufgabe.ungueltig` → `verlauf.ungueltig` → 404 → 200. Nie hinaus: `schluessel` (Idempotenzschlüssel bei `aufgabe.angelegt`), `quelleAufgabeId`, `teilaufgabeId`, `boardId`, `spalteId`, der Beschreibungstext. Benannte Schwäche: ein später Berechtigter sieht frühere Feldwerte (z. B. den früheren Titel) aus der Zeit auf einem verborgenen Board. Endpunktbeschreibung: Kurzform ≤ 24 576 B, Vollform ≤ 49 152 B, nie angehoben.
