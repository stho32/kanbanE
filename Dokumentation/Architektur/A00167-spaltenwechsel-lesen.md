---
id: A00167
name: Spaltenwechsel lesen
code: KanbanE.BL/Ereignisse/Wechsel
ebene: Komponente
eltern: A00026
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Migrationen/0006_aufgabe.sql
  - Source/KanbanE.BL/Ereignisse/EreignisRepository.cs
  - Source/KanbanE.BL/Ereignisse/Nachtragen/VerlaufsgrenzeRepository.cs
  - Source/KanbanE.BL/Aufgaben/Liste/Aufgabencursor.cs
  - Source/KanbanE.BL/Boards/Platzierung/Aufgabensichtbarkeit.cs
  - Source/KanbanE.Web/Aufgaben/Kommentarantwort.cs
verwandt:
  - A00015
  - A00031
  - A00052
  - A00062
  - A00102
  - A00111
  - A00122
  - A00144
  - A00151
domaene: []
---

# Spaltenwechsel lesen

## Verantwortung

Die Komponente liefert einer Person, die ein Board sieht, die Spaltenwechsel dieses Boards seitenweise in der zeitlichen Folge, mit Namen aufgelöst und nur mit dem, was sie sehen darf.

## Schnittstellen

- eingehend (Soll, I0043, ADR-0111): `SpaltenwechselLesen.AusfuehrenAsync(AngemeldeterBenutzer, Boardslug, Wechselabfrage{Aufgabe?, Ab?, Bis?, NachSpalte?, Nach?, Limit}, ct)` → `Seite{Wechsel, Weiter} | FormFalsch(Grund) | BoardUnbekannt` aus `GET /api/boards/{slug}/spaltenwechsel` (dünner Adapter `Spaltenwechselendpunkt` in `KanbanE.Web/Boards/`, Wirkung `board`, `.AuchMitKey()`, `Cache-Control: no-store`); Parameter über `Abfragewert` und `Ziffernspanne` ([A00102](A00102-abfragen.md)), jeder höchstens einmal, Namen aus der Positivliste (`aufgabe`, `ab`, `bis`, `nachSpalte`, `nach`, `limit`), unbekannter Name 400 `lesen.filter-ungueltig`, Rangfolge Form → `nach` → `limit` → Board (X00015)
- Seitenform: Folge `(Zeitpunkt, Nr)` aufsteigend, `limit` 1–200 (Vorgabe 50), Cursor `Wechselcursor(Zeitpunkt, Nr)` als versionierter Base64Url-Text über UTC-Ticks und Nummer (Hülle `Cursortext` im Topic Abfragen), `weiter` genau dann, wenn nach der Seite noch eine passende Zeile folgt (`limit + 1` gelesen)
- Element: `nr`, `aufgabe {id, nummer?, titel?}` (Nummer und Titel nur für eine Aufgabe, die der Aufrufer sieht), `von` (`null` = Zugang) und `nach` je `{id, name, entfernt}`, `zeitpunkt`, `geschriebenAm`, `nachgetragen`, `person`, `ueber` (Agent über den Key eines Menschen, sonst `null`); nie Anmeldename, nie Benutzer-Id
- ausgehend: `dbo.Spaltenwechsel` über [A00005 Datenzugriff](A00005-datenzugriff.md), ein Lesezugriff auf den Index `IX_Spaltenwechsel_Board_Zeitpunkt` (keine Migration); je **ein** Port des besitzenden Topics für die ganze Seite: Boardsichtbarkeit ([A00015](A00015-rechte.md)), Spaltennamen des Boards (Boards, auch entfernte Spalten), Köpfe und Sichtbarkeit der Aufgaben der Seite (`Aufgabensichtbarkeit`, [A00151](A00151-aufgabenliste-lesen.md)), Namen der Personen ([A00052](A00052-personen.md)); die Zahl der Abfragen ist von `limit` unabhängig
- nicht Sache dieser Komponente: das Schreiben der Zeilen ([A00026](A00026-ereignisse.md), `WechselAnhaengen`, [A00122](A00122-nachtragen.md)); die Ereignisse der Boards und der Aufgaben (eigene Karte, Folge `Nr`, Alt- und Neuform, `recht.*` nur für Administratoren); der Verlauf einer Karte (I0113); die Anzeige in der Oberfläche (eigene Karte); die Berichte (I0141 rechnet im Server aus derselben Tabelle)

## Abhaengigkeiten

- [A00026 Ereignisse](A00026-ereignisse.md) (Eltern, Besitzer der Tabelle), [A00015 Rechte](A00015-rechte.md), [A00102 Abfragen](A00102-abfragen.md), [A00144 Sichtbarkeit der Lesewege](A00144-sichtbarkeit-der-lesewege.md), [A00151 Aufgabenliste lesen](A00151-aufgabenliste-lesen.md) (Prädikat `Aufgabensichtbarkeit`), [A00052 Personen](A00052-personen.md), [A00111 Key-Zugang an den Datenwegen](A00111-key-zugang-an-den-datenwegen.md)

## Entscheidungen

- [ADR-0111: Spaltenwechsel lesen](../ADRs/0111-spaltenwechsel-lesen-ein-weg-je-board-zeitliche-folge-mit-ereignisnummer-als-tie-break-cursor-aus-zeitpunkt-und-nummer-aufloesung-je-besitzer-board-ereignisse-und-oberflaeche-als-eigene-schritte.md) — Akzeptiert, 2026-12-15

## Offene Fragen

- Ausnahme 9 der Sichtbarkeitsliste (`nr`, `weiter`, `nach` tragen die globale Ereignisnummer): Frage 1 der ADR-0111 an den product-owner; bis zur Antwort gilt die Empfehlung (ja, eng gebunden an Weg und Felder).
- Zuschnitt (Board- und Aufgabenereignisse, Oberfläche als eigene Karten): Frage 2 der ADR-0111; bis zur Antwort gilt die Empfehlung.

## Notizen / Quellen

Erster Test (Integration gegen SQL Server, Interactor in-process, Treiber ohne HTTP): Board „Entwicklung“ mit Aufgabe #1; drei Bewegungen (Offen → In Arbeit → Prüfung → Erledigt, davon eine mit Key des Agenten `entw` über `st`) und ein Nachtrag mit Zeitpunkt vor den anderen; `mi` sieht „Entwicklung“, nicht „Personal“ (dort zwei Wechsel derselben Aufgabe). `AusfuehrenAsync(mi, entwicklung, limit 2)` → zwei Wechsel in der Folge der Zeit (der Nachtrag an seinem Platz, `nachgetragen: true`), `weiter` gesetzt; mit dem Cursor die Rest-Seite, `weiter` leer; `person` `entw`, `ueber` `st`; `aufgabe` trägt Nummer und Titel; dieselbe Abfrage für „Personal“ als `mi` → `BoardUnbekannt`, gleich der für ein Board, das es nicht gibt; die Aufgabe auf ein unsichtbares Board gezogen → ihre Wechsel auf „Entwicklung“ nennen nur `aufgabe.id`. Ersetzte Provider: Uhr (Zeitpunkte), nichts sonst. Ebene: Integration gegen den Interactor; ein Akzeptanztest über den echten Einstieg für Sitzung und Key; kein Browser.

Betrieb: kein Start, keine Konfiguration, keine Migration; Fehlerpfad 500 mit Protokollzeile (Zahl der Zeilen, Namen der Filter, nie Werte). Body-Grenze: nicht anwendbar (nur `GET`).
