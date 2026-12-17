---
id: A00144
name: Sichtbarkeit der Lesewege
code: KanbanE.Web/Api/Wegmetadaten.cs
ebene: Komponente
eltern: A00003
repo: kanbanE
status: Geplant
herkunft: code
quellen:
  - Source/KanbanE.Web/Api/Wegmetadaten.cs
  - Source/KanbanE.Web/Api/Wegliste.cs
  - Source/KanbanE.BL/Boards/Rechte/Sichtbarkeitsfilter.cs
  - Source/KanbanE.BL/Boards/Rechte/RechteRepository.cs
  - Source/KanbanE.BL/Boards/Platzierung/PlatzRepository.cs
  - Source/KanbanE.BL/Aufgaben/Lesen/AufgabeLesen.cs
  - Source/KanbanE.BL.Tests/Architektur/BoardzustandFilterSqlTests.cs
verwandt:
  - A00015
  - A00053
  - A00081
  - A00131
  - A00167
domaene: []
---

# Sichtbarkeit der Lesewege

## Verantwortung

Der Baustein macht die Reichweite jedes Lesewegs der API (Board, Aufgabe, Menge der sichtbaren Boards, Instanz, jeder Angemeldete, eigene Daten, anonym) zur Pflichtangabe des Wegs und prüft an der Ausgabe, dass ein Benutzer ohne Recht nichts von einem verborgenen Board erfährt; entschieden wird weiter allein in den Interactors über [A00015 Rechte](A00015-rechte.md).

## Schnittstellen

- eingehend (Soll, I0090, [ADR-0089](../ADRs/0089-nur-sichtbares-ueberall-jeder-weg-auch-jeder-lesende-nennt-seine-wirkung-nicht-sichtbar-heisst-404-wie-nicht-vorhanden-ein-sichtbarkeitstest-liest-jede-ausgabe-mit-marker-und-differenz.md)): dieselbe Pflichtangabe `wirkung` wie bei den Schreibwegen (Soll aus I0089, ADR-0088, Baustein A00143 im Zweig `karte/89`), ausgedehnt auf `GET` mit den Werten `board`, `aufgabe`, `sichtbare`, `instanz`, `offen`, `eigen`, `anonym`; `GET /api/endpunkte` nennt sie je Weg (Kurzform nach [ADR-0090](../ADRs/0090-endpunkte-als-kurzform-ohne-freitext-einzelheiten-eines-wegs-mit-weg-die-bisherige-liste-mit-format-voll-eigene-grenzen-je-form.md): `wirkung` und `mindeststufe` sind statisch je Weg, nur wo belegt, nie `null`; der Wertevorrat kommt in die Positivliste `Kurzformfelder.Vorrat`)
- eingehend (Soll, [ADR-0112](../ADRs/0112-kreis-eines-nicht-sichtbaren-boards-wird-nie-genannt-die-nummer-fehlt-fuer-diesen-leser-der-direktweg-antwortet-404-eine-sichtbarkeitsregel-fuer-den-kreis-in-sql.md)): das Prädikat `Kreissichtbarkeit.IstSichtbar` (Topic `Boards/Platzierung`, neben `Aufgabensichtbarkeit`) entscheidet an allen Ausgabestellen von `nummer` (Aufgabe lesen samt `quelle`, Boardkarten, Aufgabenliste) und am Direktweg `GET /api/aufgaben/{kreis}/{nummer}`: ein eigener Kreis, dessen Board der Leser nicht sieht, wird nie genannt (`nummer: null`, Direktweg 404 byte-gleich zu unbekanntem Kreis); globale Kreise unberührt
- ausgehend (Soll): Startprüfung — ein Weg ohne Wirkung verweigert den Start; Fangweg und Dateiausgabe sind ausgenommen
- Test (Soll): Sichtbarkeitstest S1–S6 (Adresse gleich nicht vorhanden, Mengen und Zähler, Strom, Markerscan über alle `GET`, Differenz mit und ohne verborgenes Board, Entzug; Welt-Regeln E8 Reihenfolge, E9 Sentinelwerte für Zahl- und Datumsfelder, E10 Zeile 6 eng; geerbte Klasse) und Browserprobe mit Markerscan der Seite; feste Liste der bewussten Ausnahmen (unten)
- nicht Sache dieses Bausteins: die Sichtbarkeit selbst (`Sichtbarkeitsfilter`, `RechteRepository.FindeSichtbaresAsync`, `PlatzRepository.LiesSichtbareDerAufgabeAsync`), der Strom ([A00081](A00081-ereignisstrom-endpunkt.md)), die Zugangsgrenze Sitzung/Key ([A00111](A00111-key-zugang-an-den-datenwegen.md))

## Abhaengigkeiten

- [A00015 Rechte](A00015-rechte.md)
- [A00003 Host und API](A00003-host-und-api.md)
- [A00062 API-Beschreibung](A00062-api-beschreibung.md)

## Entscheidungen

- [ADR-0112: Kreis eines nicht sichtbaren Boards wird nie genannt](../ADRs/0112-kreis-eines-nicht-sichtbaren-boards-wird-nie-genannt-die-nummer-fehlt-fuer-diesen-leser-der-direktweg-antwortet-404-eine-sichtbarkeitsregel-fuer-den-kreis-in-sql.md) — Akzeptiert, 2026-12-15 (Nummer fehlt für diesen Leser, Direktweg 404, ein Prädikat `Kreissichtbarkeit` in SQL; Soll, nicht gebaut)
- [ADR-0089: Nur Sichtbares, überall](../ADRs/0089-nur-sichtbares-ueberall-jeder-weg-auch-jeder-lesende-nennt-seine-wirkung-nicht-sichtbar-heisst-404-wie-nicht-vorhanden-ein-sichtbarkeitstest-liest-jede-ausgabe-mit-marker-und-differenz.md) — Akzeptiert, 2026-12-12 (Wirkung für jeden Weg; nicht sichtbar heißt 404; Sichtbarkeitstest mit Marker und Differenz)
- [ADR-0121: Verlauf der Karte](../ADRs/0121-verlauf-der-karte-ein-lesender-weg-je-aufgabe-aus-den-beiden-historientabellen-zur-lesezeit-nur-sichtbare-boards-feste-positivliste-der-felder-je-art-schluesselseiten-nach-fachlichem-zeitpunkt-neueste-zuerst.md) — Akzeptiert, 2026-12-16 (Ausnahmen Zeile 9 Cursor und Zeile 10 anonyme Bewegung; ADR-0089 Nachtrag 2026-12-16)

## Offene Fragen

- keine. Frage 1 (404 statt 403) und Frage 2 (Seitenkanäle) sind vom PO nach Empfehlung entschieden (`AI-Team/po-entscheidungen.md`, 2026-12-12); E3, E4 und die Termin-Id (2026-12-13) erweiterten die Liste auf sechs Zeilen, Kommentar-Id und Spalten-Id (2026-12-14) auf sieben, der Cursor `Eingang` von `GET /api/aufgaben` (#35, 2026-12-14) auf acht, `nr` und `weiter` von `GET /api/boards/{slug}/spaltenwechsel` (#43, 2026-12-15) auf neun.
- keine. Frage 1 (404 statt 403) und Frage 2 (Seitenkanäle) sind vom PO nach Empfehlung entschieden (`AI-Team/po-entscheidungen.md`, 2026-12-12); E3, E4 und die Termin-Id (2026-12-13) erweiterten die Liste auf sechs Zeilen, Kommentar-Id und Spalten-Id (2026-12-14) auf sieben, der Cursor `Eingang` von `GET /api/aufgaben` (#35, 2026-12-14) auf acht; die Ereignisnummer im Cursor des Verlaufs (Zeile 9) und die anonyme Bewegung (Zeile 10) auf zehn (PO #113, 2026-12-16; Differenztest nimmt genau diese Felder und Einträge aus, sonst nichts).

## Notizen / Quellen

**Inventur der Lesewege (Bestand, Stand `main` mit #77, #79, #80, #81 und #287, 38 `MapGet` in `KanbanE.Web`: 10 board, 2 aufgabe, 3 sichtbare, 6 instanz, 9 offen, 2 eigen, 6 anonym; danach I0035 +2, I0043 +1 board, I0113 +1 aufgabe: im Programm 42, ohne die Startseite 41 — 11 board, 4 aufgabe, 4 sichtbare, 6 instanz, 9 offen, 2 eigen, 5 anonym, Inventar `Beschreibungspruefung.LesewegeJeWirkung`; Sichtbarkeit belegt durch Lesen, nicht durch Abtastung)**

| Gruppe | Weg | Sichtbarkeit entschieden in | Nicht sichtbar |
|---|---|---|---|
| board | `GET /api/boards/{slug}` | `BoardAnsehen.cs:21` → `RechteRepository.FindeSichtbaresAsync` | 404 `board.nicht-gefunden` |
| board | `GET /api/boards/{slug}/spalten/{id}/karten` | `KartenSeiteLesen.cs:29` | 404 `board.nicht-gefunden` |
| board | `GET /api/boards/{slug}/info` | `BoardInfoLesen.cs:13` | 404 |
| board | `GET /api/boards/{slug}/termine` (#79), `/berichtsbasis` (#80), `/fever` (#81) | je Endpunkt zuerst `RechteRepository.FindeSichtbaresAsync` (nur aktive Boards), Termine immer mit BoardId und Id gesucht | 404 `board.nicht-gefunden` |
| board | `GET /api/boards/{slug}/transkripte` | `BoardTranskriptLesen.cs:22` | 404 |
| board (Stufe Administrator) | `GET /api/boards/{slug}/rechte` | `RechteLesen.cs:14`, Stufe `:20` | 404 `board.unbekannt`; sichtbar, aber kein Administrator: 403 |
| board (Stufe Administrator) | `GET /api/boards/{slug}/loeschfolgen` | `Boardloeschzugang.cs:57-66` unter der Sperre | 404 `board.unbekannt`; sichtbar, kein Administrator: 403 |
| board (Strom) | `GET /api/ereignisse?board=` | `BoardstromAbonnieren.cs:27` (zweimal: vor und nach dem Abonnieren), Herzschlag und `recht.*` | 404 ohne Strom; Entzug: Schlussrahmen `zugriff.beendet` |
| aufgabe | `GET /api/aufgaben/{guid}` | `AufgabeLesen.cs:50` → `PlatzRepository.LiesSichtbareDerAufgabeAsync`; Rückverweis `:75-82` | 404 `aufgabe.nicht-gefunden` (auch Adresse im eigenen Kreis) |
| aufgabe (Soll, I0035, [ADR-0097](../ADRs/0097-aufgaben-seitenweise-lesen-und-filtern-schluessel-cursor-ueber-eine-unveraenderliche-anlagefolge-eingang-eine-sichtbarkeitsregel-an-einer-stelle-gleichheitsfilter-mit-positivliste-direktweg-ueber-kreis-und-nummer.md)) | `GET /api/aufgaben/{kreis}/{nummer}` | `AufgabeLesen` mit Kreis und Nummer, Prädikat `Aufgabensichtbarkeit` | 404 `aufgabe.nicht-gefunden`, byte-gleich für unbekannt, falschen Kreis und nicht sichtbar |
| sichtbare (Soll, I0035) | `GET /api/aufgaben` (Seite, sechs Filter) | `Aufgabensichtbarkeit` (dieselbe Regel wie `SiehtDieAufgabe`, [A00151](A00151-aufgabenliste-lesen.md)); `board` und `spalte` fragen die Sichtbarkeit des Boards | nicht in der Menge; `board`/`spalte` unbekannt oder unsichtbar: 404, byte-gleich |
| board (Soll, I0043, [ADR-0111](../ADRs/0111-spaltenwechsel-lesen-ein-weg-je-board-zeitliche-folge-mit-ereignisnummer-als-tie-break-cursor-aus-zeitpunkt-und-nummer-aufloesung-je-besitzer-board-ereignisse-und-oberflaeche-als-eigene-schritte.md)) | `GET /api/boards/{slug}/spaltenwechsel` | zuerst `RechteRepository.FindeSichtbaresAsync` (nur aktive Boards, [A00167](A00167-spaltenwechsel-lesen.md)); Titel und Nummer der Aufgabe nur bei `Aufgabensichtbarkeit`, jeder Filterwert eines unsichtbaren Bestands ergibt eine leere Seite | 404 `board.nicht-gefunden`, byte-gleich |
| aufgabe (Soll, I0113, [ADR-0121](../ADRs/0121-verlauf-der-karte-ein-lesender-weg-je-aufgabe-aus-den-beiden-historientabellen-zur-lesezeit-nur-sichtbare-boards-feste-positivliste-der-felder-je-art-schluesselseiten-nach-fachlichem-zeitpunkt-neueste-zuerst.md)) | `GET /api/aufgaben/{guid}/verlauf` | `AufgabeVerlaufLesen` ([A00180](A00180-aufgabe-verlauf.md)): Sicht der Aufgabe wie der Direktweg, Ereignisse eines nicht sichtbaren Boards fehlen in Seite und `anzahl` (ein Prädikat); Cursor mit Ereignisnummer erst nach PO-Antwort als Zeile 9 | 404 `aufgabe.nicht-gefunden` |
| aufgabe (Soll, I0113, [ADR-0121](../ADRs/0121-verlauf-der-karte-ein-lesender-weg-je-aufgabe-aus-den-beiden-historientabellen-zur-lesezeit-nur-sichtbare-boards-feste-positivliste-der-felder-je-art-schluesselseiten-nach-fachlichem-zeitpunkt-neueste-zuerst.md)) | `GET /api/aufgaben/{guid}/verlauf` | `AufgabeVerlaufLesen` ([A00180](A00180-aufgabe-verlauf.md)): Sicht der Aufgabe wie der Direktweg, Ereignisse eines nicht sichtbaren Boards fehlen in Seite und `anzahl` (ein Prädikat); Seite und `anzahl` ein Prädikat, Cursor mit Ereignisnummer als Zeile 9 (PO 2026-12-16), Bewegung eines verborgenen Boards als anonymer Eintrag, Zeile 10 | 404 `aufgabe.nicht-gefunden` |
| aufgabe | `GET /api/aufgaben/{guid}/kommentare` | `KommentareLesen.cs:45` | 404 `aufgabe.nicht-gefunden` |
| sichtbare | `GET /api/boards` (Liste, `q`, Sortierung, Seite) | `Sichtbarkeitsfilter.QuelleFuerSuperadmin` / `QuelleMitBoardrecht` (`BoardsuchRepository.cs:32-33`); „zuletzt benutzt“ `BoardnutzungRepository.cs:29` | nicht in der Menge, `gesamt` zählt nur Sichtbare |
| sichtbare | `GET /api/board-uebersicht` (Rolle, Kartenzahl, Archivzahl) | `BoarduebersichtRepository.cs:82-84`, `BoardarchivAnzahlRepository.cs:10` | nicht in der Menge |
| sichtbare | `GET /api/archivierte-boards` | `ArchivierteBoardsRepository.cs:14` (Administrator oder Superadmin) | nicht in der Menge |
| instanz (Superadmin) | `GET /api/benutzer`, `/api/benutzer/{kuerzel}/verlauf`, `/api/nummernkreise` (nennt alle Boardtitel), `/api/ablage`, `/api/personen/{kuerzel}/kuerzel-folgen`, `/api/anwendungen/{kuerzel}/kuerzel-folgen` (zählt Aufgaben aller Boards) | `Instanzrecht` vor dem Lesen | 403 `recht.fehlt` |
| offen (jeder Angemeldete, keine Boardinhalte) | `GET /api/benutzer-suche`, `/api/personen`, `/api/personen-suche`, `/api/signale`, `/api/klassen`, `/api/anwendungen` (Liste und Einzel), `/api/git-remotes`, `/api/transkripte/vorgabe` | Verzeichnisse der Instanz | — |
| eigen | `GET /api/wer`, `GET /api/wer/keys` | Aufrufer | — |
| anonym | `GET /`+Dateien, `/api/endpunkte` (3 Wege), `/api/instanz`, `/api/zertifikat` | — | — |

Klassen des Boards (#77) sind kein neuer Weg: ihre Bezeichnungen stehen in `GET /api/boards/{slug}` und tragen den Marker; die Klasse einer Aufgabe auf zwei Boards erscheint für einen Benutzer, der nur ein Board sieht, nur als Schlüssel, ohne Bezeichnung und Farbe (R00136, geerbte Klasse). Der Archiv-Reiter (#278) ist reine Oberfläche, `GET /api/archivierte-boards` unverändert. Noch nicht gemergt: `karte/78` (Anwendungen je Board, Feld in `GET /api/boards/{slug}`, kein neuer Weg) und `karte/82` (Transkripte je Board): wer nach I0090 merged, trägt Wirkung und Marker der eigenen Textfelder nach.

**Feste Liste der bewussten Ausnahmen (geschlossen, neun Zeilen, die Zahl „sieben“ in R00136 und R00143 zieht der Anforderungsweg nach; PO #90 Frage 2, E3, E4, Termin-Id, Kommentar-Id, Spalten-Id, Cursor `Eingang` (#35) und Ereignisnummer der Spaltenwechsel (#43); Erweiterung nur mit eigener PO-Zeile; je Zeile nur die Zahl, nie Titel, Text, Slug, Name oder Benutzer):**
**Feste Liste der bewussten Ausnahmen (geschlossen, zehn Zeilen, die Zahl „sieben“ in R00136 und R00143 zieht der Anforderungsweg nach; PO #90 Frage 2, E3, E4, Termin-Id, Kommentar-Id, Spalten-Id, Cursor `Eingang` (#35), Cursor des Verlaufs und anonyme Bewegung (#113); Erweiterung nur mit eigener PO-Zeile; je Zeile nur die Zahl, nie Titel, Text, Slug, Name oder Benutzer — **ausgenommen Zeile 10**, die Art, Zeitpunkt und Person nennt, nie Ort):**

| Nr | Ausnahme | Grund |
|---|---|---|
| 1 | Ereignisnummer `data.id` im Strom | globale Sequenz `dbo.EreignisNr`; Lücken zeigen Schreibaktivität anderswo, keinen Inhalt |
| 2 | Nummer einer Aufgabe in einem **globalen** Nummernkreis (R00100) | der Kreis läuft über mehrere Boards; Lücken zeigen Aufgaben fremder Boards, keinen Titel |
| 3 | Personen, Benutzer-Suche, Klassen-Vorgabe (`GET /api/klassen`), Signale, Anwendungen, Remotes, Transkriptvorgabe | instanzweite Verzeichnisse für jeden Angemeldeten (R00054); ohne Bezug zu einem Board |
| 4 | `nurHier` von `GET /api/boards/{slug}/loeschfolgen` (Mindeststufe Administrator) | zählt Aufgaben, die nach dem Löschen auf keinem Board liegen, über alle nicht gelöschten Boards, auch unsichtbare; die Löschwarnung muss wahr sein; nur der Zähler, nie Name, Slug, Id oder Zahl weiterer Boards |
| 5 | Spaltennummer (`spalte`/`vonSpalte`) eines fremden Boards im Strom bei einer gemeinsamen Aufgabe | globale Folge ohne Inhalt; nur die Zahl, nie Spaltenname, Reihenfolge oder Zugehörigkeit; die Oberfläche darf eine unbekannte Spaltennummer nicht als Fehler zeigen |
| 6 | Termin-Id: nur das Feld `id` der Einträge von `GET /api/boards/{slug}/termine`, an keinem anderen Weg | `IDENTITY`, instanzweite Folge; eine Lücke zeigt nur, dass irgendwo ein Termin angelegt wurde; nie Name, Datum, Farbe, Linie, Stärke oder Board; Zeile 6 eng (Matrix E10): weicht ein anderer Weg oder ein anderes Feld ab, ist der Test rot und die Frage neu an den product-owner |
| 7 | Kommentar-Id und Spalten-Id: nur diese beiden Felder in den Antworten der lesenden Wege | die laufende Nummer eines Kommentars oder einer Spalte stammt aus einer instanzweiten Folge; eine Lücke zeigt nur, dass irgendwo ein Kommentar oder eine Spalte angelegt wurde; nur die Zahl, nie Text, Autor, Zeitpunkt, Name, Reihenfolge oder Board; der Differenztest nimmt genau diese beiden Felder aus, sonst keines; Zeile 5 (Spaltennummer im Strom) bleibt unberührt |
| 8 | `Eingang` als Zahl: nur in den Feldern `weiter` und `nach` von `GET /api/aufgaben` (Cursor der Seite) | `Eingang` ist eine globale Anlagefolge; Lücken zwischen Cursorwerten zeigen nur, dass irgendwo eine Aufgabe angelegt wurde; nur die Zahl, nie Titel, Text, Board oder Person; **Muss:** `Eingang` steht in keinem anderen Feld (nicht im Element, nicht in `boards`, nicht im Direktweg); der Differenztest nimmt genau `weiter` und `nach` aus, sonst nichts (PO #35, Matrix F5) |
| 9 | `nr` je Wechsel und `weiter` (und als Eingabe `nach`): nur an `GET /api/boards/{slug}/spaltenwechsel` | die Ereignisnummer stammt aus der globalen Sequenz `dbo.EreignisNr` (wie Zeile 1 und 8); eine Lücke zeigt nur, dass irgendwo ein Wechsel geschrieben wurde; nur die Zahl, nie Aufgabe, Board, Spalte oder Person; `nr` steht in keinem anderen Feld und an keinem anderen Lese-Weg (PO #43 Frage 1, 2026-12-15) |

Zeile 2 deckt nur **globale** Kreise: der Kreis eines eigenen Kreises ist der Slug eines Boards und wird keinem Leser genannt, der dieses Board nicht sieht ([ADR-0112](../ADRs/0112-kreis-eines-nicht-sichtbaren-boards-wird-nie-genannt-die-nummer-fehlt-fuer-diesen-leser-der-direktweg-antwortet-404-eine-sichtbarkeitsregel-fuer-den-kreis-in-sql.md), Soll; Bestand bis zum Bau: `nummer.kreis` einer auf „Personal“ angelegten, mit „Entwicklung“ geteilten Aufgabe nennt `personal`, auch der Direktweg ist ein Orakel für Slugs — Angriffsmatrix-I0043 C3, Karte #309).

**Zeile 9 (ADR-0111, PO #43 Frage 1, Soll mit dem Bau von #43):** Wo die Zeile gilt, steht in der Tabelle; im Differenztest nimmt `Ausnahmeliste.Bereinige` am Weg `GET /api/boards/{slug}/spaltenwechsel` genau `weiter` und je Wechsel `nr` heraus, nichts sonst (das Objekt `nach` des Elements ist die Zielspalte, nicht der Cursor). Dieselbe Abweichung an einem anderen Feld oder Weg macht ihn rot. Die späteren Wege „Board-Ereignisse lesen“ und I0113 brauchen eine eigene PO-Zeile.
| 9 | Ereignisnummer im Cursor des Verlaufs: nur die Felder `weiter` und `nach` von `GET /api/aufgaben/{guid}/verlauf` | globale Sequenz `dbo.EreignisNr`; Lücken zeigen nur Schreibaktivität anderswo, keinen Inhalt; wie Zeile 1 und 8; **Muss:** die Nummer steht in keinem anderen Feld und keinem anderen Weg; der Differenztest nimmt genau `weiter` und `nach` dieses Wegs aus, sonst nichts (PO #113 Frage 2, 2026-12-16, ADR-0121 Festlegung 8; ergänzt 2026-12-16, Lauf 113-architekt-2) |
| 10 | **Anonyme Bewegung** im Verlauf einer Aufgabe (`GET /api/aufgaben/{guid}/verlauf`) und in der Board-Folge von I0043 (dieselbe Sichtfunktion `Verlaufssicht.Beurteile`): ein Eintrag je Zeile der Tabelle der Spaltenwechsel (Bewegen und Zugang) auf einem Board, das der Betrachter nicht sehen darf, **mit Inhalt**: Art (fest `aufgabe.bewegt-anonym`), `zeitpunkt`, `nachgetragen`, `wer`, `ueber`; Satz „Auf einem anderen Board bewegt.“ | der Auftrag verlangt Bewegungen auf verborgenen Boards „ohne den Namen des Boards“ (Auftrag Z. 392), spezieller als „nur Sichtbares“; die Person ist instanzweit sichtbar (Zeile 3); **einzige Ausnahme mit Inhalt, eng**: nie Board, Slug, Titel, Id, Spalte, Von, Nach; Bewegen und Zugang **byte-gleich**; zählt in `anzahl` und im Cursor; `aufgabe.board-entfernt` und jede Feldänderung des verborgenen Boards bleiben strikt weg, `aufgabe.angelegt` bleibt ohne `board` und `spalte`; der Differenztest nimmt genau diese Einträge aus (Zahl und Reihenfolge) und prüft Markerfreiheit und Gleichheit von Bewegen und Zugang (PO #113 Frage 1, B eng, 2026-12-16, ADR-0121 Festlegung 14) |

Jede Zeile ist im Differenztest an Weg **und** Feld gebunden; dieselbe Abweichung an einem anderen Feld oder Weg macht den Test rot (Gegenprobe je Zeile, Matrix F13).

**Erster Test (Acceptance, echtes Programm, eigene Test-Datenbank):** Welt „Entwicklung“ (`jb` eingeladen) und „Personal“ (`jb` ohne Recht) mit einem Marker in jedem Textfeld, eine Aufgabe auf beiden Boards; `GET /api/boards?q=<Marker>` als `jb` ⇒ 200 mit `eintraege` leer und `gesamt` 0, derselbe Aufruf als `mi` ⇒ ein Eintrag; `GET /api/boards/personal` als `jb` ⇒ Antwort byte-gleich der für `/api/boards/gibt-es-nicht` (bis auf Datum und Anfragekennung). Ersetzte Provider: keine, echter Einstieg.

**Betrieb:** Start verweigert einen Weg ohne Wirkung (Fehlerpfad: `StartVerweigertException` mit dem Namen des Wegs); kein neuer Container, keine Konfiguration.

**Body-Grenze:** nicht anwendbar — die Lesewege lesen keinen Anfragekörper; die Wirkung ist Metadatum, keine neue Eingabe.
