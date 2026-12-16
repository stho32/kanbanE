---
id: A00151
name: Aufgabenliste lesen
code: KanbanE.BL/Aufgaben/Liste
ebene: Komponente
eltern: A00031
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Boards/Platzierung/SichtbarePlaetze.cs
  - Source/KanbanE.BL/Boards/Platzierung/PlatzRepository.cs
  - Source/KanbanE.BL/Boards/Rechte/Sichtbarkeitsfilter.cs
  - Source/KanbanE.BL/Boards/Ansicht/Kartencursor.cs
verwandt:
  - A00183
  - A00015
  - A00098
  - A00102
  - A00028
  - A00144
  - A00111
domaene: []
---

# Aufgabenliste lesen

## Verantwortung

Die Komponente liefert einer berechtigten Person die sichtbaren Aufgaben der Instanz als gefilterte, seitenweise Liste.

## Schnittstellen

- eingehend (Soll, I0035): `AufgabenSeiteLesen.AusfuehrenAsync(AngemeldeterBenutzer, Aufgabenabfrage{Board?, Spalte?, Klasse?, Signal?, Zustaendige?, Label?, Nach?, Limit}, ct)` → `Seite{Aufgaben, Weiter} | FormFalsch(Grund) | BoardUnbekannt | SpalteUnbekannt | WertUnbekannt` aus `GET /api/aufgaben` (dünner Adapter `Aufgabenlisteendpunkt` in `KanbanE.Web/Aufgaben/`, Wirkung `sichtbare`, `.AuchMitKey()`); Parameter über `Abfragewert` und `Ziffernspanne` ([A00102](A00102-abfragen.md)), jeder höchstens einmal, Namen aus der Positivliste (`board`, `spalte`, `klasse`, `signal`, `zustaendige`, `label`, `nach`, `limit`), unbekannter Name 400 `lesen.filter-ungueltig`
- Seitenform: Reihenfolge `Eingang` absteigend, `limit` 1–200 (Vorgabe 50), Cursor `Aufgabencursor(Eingang)` als versionierter Base64Url-Text, `weiter` genau dann, wenn nach der Seite noch eine sichtbare, passende Zeile folgt (`limit + 1` gelesen); nie der Cursor einer nicht gelieferten Zeile
- ausgehend: Prädikat `Aufgabensichtbarkeit` neben `SichtbarePlaetze` (Topic `Boards/Platzierung`) — dieselbe Regel wie `SiehtDieAufgabe`, als SQL für Mengen; die Liste liest nur, was es erfüllt ([A00015](A00015-rechte.md))
- ausgehend: Lese-Repository im Topic über [A00005 Datenzugriff](A00005-datenzugriff.md): `Aufgabe` (neue Spalte `Eingang`, Folge `dbo.AufgabeEingang`), `Platz`, `Board`, `Spalte`, `AufgabeLabel`, `AufgabeSignal`, `AufgabeZustaendige` mit `Person`, `Klasse`; je Seite eine Schlüsselabfrage und höchstens vier Zusatzabfragen für die ganze Seite, unabhängig von `limit`; eigene Lesewerte, keine Abhängigkeit zu Schreibkomponenten (ADR-0054)
- Soll (mit I0039, I0037, I0111): weitere Filter `schluessel`, `reserviert`, `archiv` als Gleichheit gegen die Tabelle ihres Schreibers; Namen und Wertevorrat stehen in ADR-0097, Entscheidung 7
- Soll (I0128, ADR-0123): Filter `ohneboard=ja` (nur Aufgaben ohne Platz, die der Aufrufer sehen darf; zusammen mit `board` oder `spalte` 400) und `gesamt=ja` (Feld `gesamt` in der Antwort, nie zusammen mit `nach`); `archiv` mit F0115 (siehe oben)
- Soll (I0128, ADR-0123): **Sichtbarkeit der Aufgabe ohne Board**: Superadmin oder Anleger (`Aufgabe.AngelegtVonBenutzerId`), der Anleger darf sie bearbeiten; eine Regel an den zwei Stellen `Aufgabensichtbarkeit.IstSichtbar` und `PlatzRepository` (verwaiste Aufgaben, Einzel und Menge) sowie `Bearbeitungsrecht.Gilt`; Zuständige sehen nicht (Frage 2 der ADR-0123)
- Soll (I0128, ADR-0123): **Seitenabfrage mit zwei Zweigen** (`UNION ALL`, je `TOP (limit + 1)`, außen `TOP (limit + 1)` nach `Eingang` absteigend): Zweig 1 Platz auf sichtbarem Board, Zweig 2 kein Platz und (Superadmin oder Anleger); alle Filter als dasselbe Fragment an beiden; `OPTION (RECOMPILE)` an Seite und Zahl; die Zahl wird aus den Boardrechten heraus gezählt (Rechte → Board → Platz → je Aufgabe einmal, plus eigene ohne Platz), nicht über die Menge aller Aufgaben
- nicht Sache dieser Komponente: Schreiben (nichts), Textsuche (Boardsicht, I0066; Suche über alle Boards I0132), die Oberfläche ([A00183](A00183-aufgabenliste-seite-der-oberflaeche.md))

## Abhaengigkeiten

- [A00031 Aufgaben](A00031-aufgaben.md) (Eltern), [A00015 Rechte](A00015-rechte.md) (`Sichtbarkeitsfilter`, `Boardzustand`), [A00032 Platzierung](A00032-platzierung.md) (Prädikat und Index auf `Platz`), [A00102 Abfragen](A00102-abfragen.md), [A00098 Aufgabe lesen](A00098-aufgabe-lesen.md) (Aufgabenbild des Direktwegs, Kreis und Nummer als zweite Eingabe)

## Entscheidungen

- [ADR-0123: Aufgabenliste der Oberfläche](../ADRs/0123-aufgabenliste-der-oberflaeche-ein-weg-mit-reitern-als-filter-eigene-aufgaben-ohne-board-ueber-einen-zweiten-zweig-der-seitenabfrage-zahl-nur-auf-wunsch-rechtsgetrieben-reihenfolge-der-anlage-bleibt.md) — Akzeptiert, 2026-12-16 (Entscheidungen 1 bis 5: Reiter als Filter, Aufgaben ohne Board, zwei Zweige, Zahl auf Wunsch, Reihenfolge)
- [ADR-0097: Aufgaben seitenweise lesen und filtern](../ADRs/0097-aufgaben-seitenweise-lesen-und-filtern-schluessel-cursor-ueber-eine-unveraenderliche-anlagefolge-eingang-eine-sichtbarkeitsregel-an-einer-stelle-gleichheitsfilter-mit-positivliste-direktweg-ueber-kreis-und-nummer.md) — Akzeptiert, 2026-12-14

## Offene Fragen

- Zuschnitt von I0035 (sechs Filter jetzt, drei mit I0039, I0037, I0111): Frage 1 der ADR-0097 an den product-owner; bis zur Antwort gilt die Empfehlung (Variante B).
- `signal=due` und Herkunftsfilter: mit I0066 klären (Regel „fällig“ nur einmal).

- Fragen 1 bis 3 der ADR-0123 an den product-owner (Reihenfolge und Spalte „Geändert“; Zuständige und Aufgaben ohne Board; Archiv-Reiter, Reiterzahlen, `label` als Textfeld); bis zur Antwort gilt die Empfehlung.
- Befund am Bestand (Messung ADR-0123): die Seitenabfrage trägt kein `OPTION (RECOMPILE)`; ein geteilter Plan des ersten Aufrufers machte sie in der Probe für Benutzer mit wenigen Boards 4- bis 10-mal langsamer. Der Bau von I0128 setzt es und misst mit Superadmin zuerst.

## Notizen / Quellen

Erster Test (Integration gegen SQL Server, 250 Aufgaben auf „Entwicklung“ und „Personal“, `mi` sieht nur „Entwicklung“ mit 120 davon, dazu 5 Aufgaben ohne Platz und eine auf einem archivierten Board): `GET /api/aufgaben?limit=50` als `mi` → 50 Aufgaben mit `boards` nur „Entwicklung“, `weiter` gesetzt; über alle Cursor 120 Aufgaben, jede genau einmal, absteigend nach Anlage; `label=ui` → nur Aufgaben mit Label; `board=personal` als `mi` → 404 `board.nicht-gefunden`, byte-gleich zu `board=gibt-es-nicht`; als Superadmin 255 plus die verwaisten, die archivierte nicht. Ersetzte Provider: keine (Uhr nur für die Testdaten, GUID aus dem echten Weg). Ebene: Integration gegen den Interactor, ein Akzeptanztest über den echten Einstieg für Sitzung und Key; kein Browser.

Betrieb: kein Start, keine Konfiguration; die Migration (Spalte `Eingang`, Folge, zwei Indizes) läuft beim Start, idempotent. Fehlerpfad: Datenbankfehler → 500 mit Protokollzeile (Benutzer, Zahl der Zeilen, Namen der Filter, nie Werte).

Body-Grenze: nicht anwendbar (nur `GET`); Abfragegrenzen in ADR-0097, Konsequenzen.

Messung der Probe (SQL, 100 000 Aufgaben): größte Ausführungszeit 120 ms, Median 28,5 ms — Wiederholung am Programm Teil des Baus.
