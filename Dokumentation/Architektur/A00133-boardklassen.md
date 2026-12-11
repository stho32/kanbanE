---
id: A00133
name: Klassen des Boards
code: KanbanE.BL/Klassenvorgabe/Boardklassen
ebene: Komponente
eltern: A00088
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Klassenvorgabe/
  - Source/KanbanE.BL/Aufgaben/Lesen/AufgabenleseRepository.cs
  - Source/KanbanE.BL/Boardkopie/Boardteile.cs
verwandt:
  - A00015
  - A00024
  - A00028
  - A00098
  - A00099
  - A00113
  - A00127
  - A00134
domaene:
  - D00008
blackbox: "Board und Handlung rein, Zustand der Klassenquelle (vorgabe, eigene, keine) und Liste heraus; lesend für jedes Board dieselbe wirksame Liste, gleich welcher Leser fragt."
---

# Klassen des Boards

## Verantwortung

Der Baustein hält je Board, ob es der Vorgabe der Instanz folgt, eigene Klassen führt (Beginn als Kopie der Vorgabe) oder keine, pflegt die eigene Liste und ist mit `KlassenAuskunft` die eine Stelle, die sagt, welche Klassen für ein Board gelten.

## Schnittstellen

- eingehend (je Handlung ein Einstieg über dem `Boardeinstellungszugang`, Ausgänge wie [A00127](A00127-spalten-einrichten.md) plus `VorgabeGilt | Erschoepft | ZuViele | SchluesselVergeben | BezeichnungVergeben | KlasseUnbekannt`): `KlassenquelleSetzen` (`vorgabe | eigene | keine`), `BoardklasseAnlegen`, `BoardklasseAendern`, `BoardklasseEntfernen` aus `PUT …/klassenquelle`, `POST|PUT|DELETE /api/boards/{slug}/klassen[/{schluessel}]` ([A00003](A00003-host-und-api.md)); nur Sitzung, nur Administrator oder Superadmin, 2 KiB; Fehler und Folge der Abweisung nach [ADR-0082](../ADRs/0082-klassen-des-boards-eigene-liste-als-kopie-der-vorgabe-wahltabelle-und-zeilentabelle-beim-klassen-topic-wege-je-handlung-nur-administrator-mit-sitzung-wirksam-ist-eine-lesestelle-obergrenzen-50-je-board-und-1000-schluessel.md) Entscheidung 5
- eingehend (lesend): `KlassenAuskunft.WirksamFuerBoardAsync(boardId)` → `Klassenliste` mit `Quelle` (eine Anweisung; `Quelle` aus der Spalte der Wahlzeile, `eigene` mit leerer Liste und `keine` getrennt); `KlasseFuerBoardsAsync(schluessel, boardIds)` und der SQL-Baustein „wirksame Klassen von Boards“ für [A00098](A00098-aufgabe-lesen.md) und [A00099](A00099-aufgabe-aendern.md) — beide über die für den Aufrufer sichtbaren Boards
- ausgehend: `dbo.BoardKlassenwahl (BoardId PK, Quelle eigene|keine, GesetztAm, GesetztVonBenutzerId)` (Quelle als Spalte, nie aus der Zeilenzahl; Nachtrag N1) und `dbo.BoardKlasse (BoardId, KlasseId, Bezeichnung, Farbe, Position, Audit)` über [A00005](A00005-datenzugriff.md), geschrieben nur von diesem Topic (Datenhoheit wie `dbo.Klasse`, [A00088](A00088-klassen-vorgabe.md)); Sperre der Boardzeile `UPDLOCK, ROWLOCK` zuerst, danach Schlüsselbereich von `dbo.Klasse` (neue Identität: Grenzen 1000 je Instanz, 100 je Benutzer über `dbo.Klasse.ErstmalsVonBenutzerId`, Board-Wege zusammen 900, Pflege der Vorgabe zählt nur die 1000 — tabellenweit unter `UPDLOCK, HOLDLOCK`; Nachtrag N2); Recht über `Rechte.Darf(…, Administrator)` ([A00015](A00015-rechte.md)); Ereignisse `klassen.quelle-gesetzt`, `klasse.angelegt|geaendert|entfernt` ([A00026](A00026-ereignisse.md)) und Weckruf ([A00080](A00080-ereignisverteiler.md), Rahmen ohne Inhalt)
- ausgehend (Duplizieren, [A00113](A00113-board-duplizieren.md)): `KlassenwahlKopierenAsync` (kopiert `Quelle` mit), `KlassenKopierenAsync` — je eine `INSERT … SELECT`-Anweisung, gleiche `KlasseId`, keine Abbildung
- rein: `Klassenschluessel`, `Klassenbezeichnung`, `Klassenfarbe` mit Kontrastprobe aus [A00088](A00088-klassen-vorgabe.md) — dieselben Regeln, ein Ort

## Abhaengigkeiten

- [A00088 Klassen-Vorgabe](A00088-klassen-vorgabe.md) (Eltern, Identität, Regeln), [A00015 Rechte](A00015-rechte.md), [A00024 Boards](A00024-boards.md), [A00026 Ereignisse](A00026-ereignisse.md), [A00113 Board duplizieren](A00113-board-duplizieren.md) (ruft die Kopierschritte, nie umgekehrt)
- Ring-Vorsicht ([ADR-0054](../ADRs/0054-zyklenfreiheit-in-allen-topics-herkunft-im-lesen-als-eigener-lesewert-verweise-nur-ueber-typen-auf-oberster-ebene-vor-adr-0053.md)): zeigt R6 einen Ring über den Zugang, wird er am Host eingespeist

## Entscheidungen

- [ADR-0082: Klassen des Boards](../ADRs/0082-klassen-des-boards-eigene-liste-als-kopie-der-vorgabe-wahltabelle-und-zeilentabelle-beim-klassen-topic-wege-je-handlung-nur-administrator-mit-sitzung-wirksam-ist-eine-lesestelle-obergrenzen-50-je-board-und-1000-schluessel.md) — Akzeptiert, 2026-12-11

## Offene Fragen

- Vier Fragen an den PO mit Empfehlung in ADR-0082 (Klassenwahl bei mehreren Boards, Ordnen, Obergrenzen 50 und 1000, neu: 100 neue Schlüssel je Benutzer, 900 für Board-Wege).
- Vermutung für B1249: zusammengesetzter Fremdschlüssel `BoardKlasse (BoardId, Quelle)` auf die Wahl mit persistierter Konstante `eigene` macht „Zeilen unter `keine`“ im Schema unmöglich; sonst Interactor-Invariante plus Wächtertest.
- Erster Test am Bau: eine Anweisung „Quelle und Zeilen“ liefert unter RCSI nie `vorgabe` mit eigenen Zeilen (Wechsel in zwei Sitzungen, beide Reihenfolgen).

## Notizen / Quellen

**Ist** (`main` 5c17af60): nur die Vorgabe; `WirksamFuerBoardAsync` ignoriert die Board-Id; die Karte trägt die Identität, die Oberfläche zeigt fremde Schlüssel als Text ohne Farbe. **Soll**: Migration mit zwei Tabellen, kein Rückfüllen (Boards ohne Wahlzeile folgen der Vorgabe wie bisher). **Erster Test** (Integration gegen SQL Server): Vorgabe `bug`, `feature`; Board „Entwicklung“ wählt „eigene“ → Liste `bug`, `feature` mit Bezeichnung, Farbe, Position der Vorgabe; Vorgabe ändert `bug` → eigene Liste unverändert; Karte mit `risiko` → Antwort nennt den Schlüssel, `klassen` nicht `risiko`; „keine“ → `klassen` leer, Quelle `Eigene`; zurück zu „vorgabe“ → Vorgabe wieder, Wahlzeile weg; ein zweites Board unberührt; **Nachtrag N1**: bei leerer Vorgabe Board A „eigene“, Board B „keine“ → nach Neuladen beide Listen leer, A meldet `eigene`, B `keine`; **Nachtrag N2**: ein Benutzer führt auf mehreren Boards 100 neue Schlüssel ein, der 101. → 409, der Superadmin führt über die Vorgabe weiter ein. Mutanten: Wahlzeile ignoriert (immer Vorgabe), Kopie ohne `Position`, Recht vor Sperre nicht erneut gelesen, Boardzeile nicht gesperrt, Obergrenze nach dem Einfügen gezählt, Schlüsselzählung auch bei Wiederverwendung, Quelle aus der Zeilenzahl abgeleitet, Zählung je Benutzer nur je Board oder ohne tabellenweite Sperre, Sichtbarkeit der Boards der Aufgabe nicht gefiltert (Klassen eines fremden Boards wählbar). **Betrieb**: kein Start, keine Konfiguration; Fehlerpfad sind die Codes und Protokollzeilen `boardklasse.*` ohne Bezeichnung ([X00001](Aspekte/X00001-logging-und-diagnose.md)). **Prüfpunkte für den security-reviewer**: neuer Schreibweg mit Recht (Angriffsmatrix: Key, Eingeladener, Bearbeiter, nicht sichtbares Board, archiviertes Board, fremder Schlüssel, 999/1000/1001 Schlüssel, Farbe im `style`-Attribut, Wettlauf Anlegen derselben Klasse auf zwei Boards, Wettlauf Wechsel und Duplizieren).
