---
id: A00155
name: Aufgabe Schlüssel
code: KanbanE.BL/Aufgaben/Schluessel
ebene: Komponente
eltern: A00031
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Aufgaben/Schluessel/
  - Source/KanbanE.BL/Aufgaben/AufgabeAnlegen.cs
  - Source/KanbanE.Web/Aufgaben/Aufgabenendpunkt.cs
verwandt:
  - A00003
  - A00026
  - A00032
  - A00143
  - A00182
  - A00144
domaene: []
---

# Aufgabe Schlüssel

## Verantwortung

Die Komponente besitzt den Fremdschlüssel einer Karte auf einem Board (`dbo.AufgabeSchluessel`) und entscheidet, ob ein Anlegen mit `key` eine neue Aufgabe erzeugt oder die vorhandene Karte des Boards meldet.

## Schnittstellen

- eingehend: `SchluesselRepository.SucheAsync(tx, boardId, schluessel, ct)` → Karte oder nichts; `FuegeEinAsync(tx, boardId, aufgabeId, schluessel, ct)` → eingefügt oder `SchluesselBereitsVergeben` (2627 mit dem Namen `PK_AufgabeSchluessel`, als eigenes Wort), aufgerufen von `AufgabeAnlegen` ([A00031](A00031-aufgaben.md)) innerhalb seiner einen Transaktion; später je Eintrag von Sammel-Anlegen ([A00182](A00182-aufgaben-gesammelt-anlegen.md), I0096) in der gemeinsamen Transaktion — dafür kommen die Mengenformen `SucheMengeAsync(tx, boardId, schluessel[], ct)` und `FuegeMengeEinAsync(tx, boardId, zeilen[], ct)` (Schlüssel aufsteigend, der Verlierer des Wettlaufs wirft dieselbe `SchluesselWettlaufException`); derselbe Schlüssel zweimal in einer Liste ist `sammel.doppelt` vor der Datenbank
- eingehend: `Schluesselregel.Pruefe(roh)` → Speicherform (`Einzeiler` aus dem Topic Fremdtext: NFC, Trim samt Füllzeichen, sichtbar, 1 bis 128 Codepunkte) oder ungültig; das ist die einzige Funktion, die die Form macht (Vorabfrage und Einfügen nehmen nur sie)
- ausgehend (Soll, mit I0111): `AufgabeZurueckholen.InTransaktionAsync(tx, aufgabeId, benutzer, ct)` aus dem Archiv-Topic — öffnet eine archivierte Karte, sonst ein Nichts; Ereignis `aufgabe.zurueckgeholt` und Meldung nach dem Commit; die Nummer bleibt
- ausgehend: Tabelle `dbo.AufgabeSchluessel` über [A00005 Datenzugriff](A00005-datenzugriff.md); Fremdschlüssel `(BoardId, AufgabeId)` auf `dbo.Platz` ([A00032 Platzierung](A00032-platzierung.md), Besitzer `Boards`, ohne Kaskade); Index `IX_AufgabeSchluessel_Schluessel` für den Filter `schluessel` aus I0035 (ADR-0097, Zweig `karte/35`)
- Protokoll: `aufgabe.schluessel-getroffen` und `aufgabe.schluessel-wettlauf` mit Benutzer, Board, Aufgabe — nie der Schlüssel im Wortlaut, nur seine Länge

## Abhaengigkeiten

- [A00031 Aufgaben](A00031-aufgaben.md) (Eltern, einziger Aufrufer), [A00032 Platzierung](A00032-platzierung.md) (Verweis), [A00026 Ereignisse](A00026-ereignisse.md) (`aufgabe.angelegt` trägt `key` in `Neu`)
- Archiv (I0111, geplant): `AufgabeZurueckholen` — bis dahin ohne Zweig
- Filter `schluessel` (I0035, Zweig `karte/35`, A00151): liest die Tabelle, schreibt sie nie

## Entscheidungen

- [ADR-0100: Idempotent anlegen über einen Fremdschlüssel — der Schlüssel hängt an der Karte auf einem Board, die Datenbank entscheidet den Wettlauf, eine Wiederholung liest nur](../ADRs/0100-idempotent-anlegen-ueber-einen-fremdschluessel-schluessel-an-der-karte-auf-dem-board-eigene-tabelle-mit-fremdschluessel-auf-den-platz-die-datenbank-entscheidet-den-wettlauf-wiederholung-liest-nur-und-ignoriert-den-inhalt.md) — Akzeptiert, 2026-12-14

## Offene Fragen

- Zuschnitt: Anlegen mit Schlüssel jetzt, Wiederöffnen mit I0111 (ADR-0100, Frage 1; Empfehlung gilt).
- Recht beim Wiederöffnen: Bearbeiten wie beim Anlegen oder mehr (ADR-0100, Frage 2; Empfehlung gilt).

## Notizen / Quellen

Ablauf in der Transaktion von `AufgabeAnlegen` (nur mit `key`): Board am Anlageort noch aktiv → Suche `(BoardId, Schluessel)`; Treffer → Antwort aus dem gespeicherten Stand, **nichts geschrieben**; kein Treffer → anlegen wie bisher, Schlüssel einfügen **nach** dem Platz und **vor** der Nummer (der Verlierer des Wettlaufs holt sie nie). `PK_AufgabeSchluessel` entscheidet gleichzeitige Anlagen; der Verlierer rollt zurück, liest in einer neuen Transaktion und antwortet 200, einmal wiederholen, danach 500, keine Schleife.

Erster Test (Einheit, Zeit, GUID und Verteiler ersetzt, Testrepository): Benutzer `mi` mit Recht „bearbeiten“ auf `entwicklung`, `AufgabeAnlegen` mit „Login reparieren“, `key` ` k4 ` → `AufgabeAngelegt`, im Repository `(entwicklung, "k4")`; zweiter Aufruf mit `key` `k4` und anderem Titel → `SchluesselGetroffen` mit dem Titel des ersten, kein weiteres Ereignis, Nummer unverändert; Aufruf mit `k4` auf `personal` → `AufgabeAngelegt` mit anderer GUID. Integrationstest gegen SQL Server: 20 gleichzeitige Aufrufe, ein Schlüssel → eine 201, 19 mal 200, dieselbe GUID, eine Nummer verbraucht.

Betrieb: kein Start, keine Konfiguration; Migration idempotent. Fehlerpfad: `key.ungueltig` → 400, andere Eindeutigkeitsverletzung oder Datenbankfehler → 500 mit Protokollzeile ([X00004](Aspekte/X00004-fehlerbehandlung.md)).

Durchsetzung: Architekturtest „jede Löschung von `dbo.Platz` nennt `dbo.AufgabeSchluessel`“; „nur `Aufgaben` schreibt die Tabelle“; Sichtbarkeitsprobe des Filters (ADR-0100, Nr. 5). Sicherheit: Label `sicherheit`, Angriffsmatrix `Angriffsmatrix-I0039` (Zeilen D1–D8 in ADR-0100, Konsequenzen).
