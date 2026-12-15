---
id: X00007
name: Transaktionen und Nebenläufigkeit
art: Aspekt
geltung: Makro
befund: Einheitlich
hausantwort: ""
betrifft:
  - A00004
  - A00005
  - A00015
  - A00024
  - A00025
  - A00026
  - A00055
  - A00079
  - A00139
  - A00147
  - A00154
  - A00152
  - A00153
  - A00155
  - A00166
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Datenzugriff/
  - Dokumentation/ADRs/0002-datenzugriff-und-migrationen.md
  - Dokumentation/ADRs/0031-lesen-ohne-sperren-read-committed-snapshot-vom-laeufer-gesetzt-schreibende-lesezugriffe-behalten-ihre-sperren.md
---

# Transaktionen und Nebenläufigkeit

## Hausantwort

Keine — der Katalog lässt das je System entscheiden; entschieden ist es in [ADR-0002](../../ADRs/0002-datenzugriff-und-migrationen.md).

## Systemantwort

- Eine schreibende Aktion ist genau eine Transaktion; zusammengesetzte Aktionen (Sammeländerungen bis 5000 Einträge, „alle Karten einer Spalte archivieren", mehrere Aufgaben aus einer Liste) laufen in derselben Transaktion.
- Scheitert ein Teil, bleibt nichts liegen (I0036, I0096, I0064).
- Nummernkreise werden atomar vergeben: `UPDATE dbo.Nummernkreis SET Letzte = Letzte + @n OUTPUT inserted.Letzte` als **letzte** schreibende Anweisung der Transaktion; Rollback nimmt die Nummer mit (lückenlos), der Zähler sinkt nie (keine Wiederverwendung), eine Sammelanfrage reserviert einen Block in einer Anweisung. Zwei Aufgaben bekommen nie dieselbe Nummer (I0098; [ADR-0013](../../ADRs/0013-boards-schluessel-nummernkreis-rechte-und-anlegen.md), Probe: 1787 von 2000 Versuchen mit 213 Rollbacks ergaben `1..1787`, `SEQUENCE` ergab 213 Lücken).
- Ein neues Board entsteht in einer Transaktion aus Nummernkreis, Board, drei Spalten, Rechtezeile und Ereignis; die `UNIQUE`-Verletzung des Slugs entscheidet gleichzeitiges Anlegen (ein Board, sonst 409), eine Vorabfrage gibt es nicht.
- Karten bewegen ordnet ein Board über die Sperre seiner Zeile (`UPDLOCK, ROWLOCK`, dann Zielspalte `HOLDLOCK`, dann Platz); Anlegen nimmt sie nicht, weil es nur Werte ≤ 0 vergibt; mehrere Boards in einer Transaktion werden aufsteigend nach Id gesperrt; keine Wiederholungsschleife; **Schreiber der Spalten** (anlegen, umbenennen, ordnen, entfernen) nehmen `UPDLOCK, ROWLOCK` auf der Boardzeile und schreiben sie nie; **Entfernen** sperrt die Spaltenzeile mit `XLOCK` (nicht `UPDLOCK`: U verträgt die `HOLDLOCK`-Lesesperre der Karten-Schreiber) vor der Zählung der Plätze, Folge Board → Spalte → Platz ([ADR-0078](../../ADRs/0078-spalten-einrichten-ein-weg-je-handlung-id-bleibt-dichte-position-entfernen-nur-ohne-plaetze-obergrenze-50-nur-administrator-mit-sitzung.md)); ([ADR-0022](../../ADRs/0022-karte-bewegen-platz-zwischen-karten-sperre-je-board-historie-nur-fuer-den-spaltenwechsel-und-ziehen-per-zeiger.md), Probe: 0 Verklemmungen gegen 26 ohne Sperre).
- **Isolation:** die Datenbank liest mit `READ_COMMITTED_SNAPSHOT` (der Läufer setzt es vor dem ersten Journalzugriff); Lesen ohne Hinweis sieht die letzte bestätigte Version und nimmt keine Sperren, Leser und Schreiber verklemmen nicht (Karte #184: Boardsicht gegen Anlegen, vorher 1205 → 500; [ADR-0031](../../ADRs/0031-lesen-ohne-sperren-read-committed-snapshot-vom-laeufer-gesetzt-schreibende-lesezugriffe-behalten-ihre-sperren.md)). **Regel:** ein Lesen in einer schreibenden Transaktion, das als Wache dient, nennt `READCOMMITTEDLOCK`, `UPDLOCK` oder `HOLDLOCK` (Beispiel: Platz-Lesungen des Bewegens).
- **Idempotentes Anlegen** (`key`, I0039, [ADR-0100](../../ADRs/0100-idempotent-anlegen-ueber-einen-fremdschluessel-schluessel-an-der-karte-auf-dem-board-eigene-tabelle-mit-fremdschluessel-auf-den-platz-die-datenbank-entscheidet-den-wettlauf-wiederholung-liest-nur-und-ignoriert-den-inhalt.md)): Vorabfrage zum Antworten, `PK_AufgabeSchluessel` entscheidet den Wettlauf; der Verlierer rollt zurück, liest einmal neu und antwortet 200, keine Schleife; der Schlüssel wird nach dem Platz und **vor** der Nummer eingefügt, der Verlierer holt keine Nummer.
- Topics reichen einander die Transaktion (`SqlTransaktion`), nie SQL; Sperrreihenfolge: Board-Zeile vor Rechte-Zeilen, Zähler zuletzt.
- Schreiber der Aufgabe (Herkunft, Commit-Verweise): Zeile der Aufgabe (`UPDLOCK`) vor den Zeilen der Anwendungen, mehrere Anwendungen **aufsteigend nach Id**; `Anwendung` entfernen nimmt die Registersperre, dann die Anwendung, dann zählt es die Verweise ([ADR-0092](../../ADRs/0092-commit-verweise-hinterlegen-eigene-tabelle-je-aufgabe-mit-anwendungs-id-und-hash-ein-sammelweg-alles-oder-nichts-praefix-gilt-als-doppelt-ohne-versionssprung-mit-historienzeile-und-meldung.md)).
- Schlösser mit Frist (Reservierung, ADR-0099): der Wettlauf steht **in der Anweisung**, nicht im Lesen davor — bedingtes `UPDATE` (eigene oder abgelaufene Zeile), sonst `INSERT … WHERE NOT EXISTS (… WITH (UPDLOCK, HOLDLOCK))`, beides in einer Transaktion, der Primärschlüssel als zweite Linie; die Aufgabenzeile bleibt ungesperrt. „Jetzt“ ist immer der Parameter `@Jetzt` aus dem `TimeProvider`, nie `SYSDATETIMEOFFSET()`; abgelaufene Zeilen werden nicht gelöscht, sondern nicht mehr gelesen. Probe: zwei Sitzungen, je 1500 Runden, genau ein Gewinner.
- Sammelwege über mehrere Aufgaben ([A00152](../A00152-sammelrahmen.md), [ADR-0098](../../ADRs/0098-sammelanfragen-in-einer-transaktion-ein-rahmen-fuer-alle-sammelwege-gesammelt-aendern-ueber-patch-api-aufgaben-mengenform-mit-den-regeln-des-einzelwegs-sperren-aufsteigend-in-bloecken-fehlerfeld-eintrag-eine-meldung-je-board.md)): eine Transaktion; Körper (8 MiB) und Zählung (höchstens 5000) vor der Datenbank; Aufgabenzeilen **aufsteigend nach Id in Scheiben zu 1000 je Anweisung** vor jedem Schreiben (eine Anweisung mit rund 5000 Zeilensperren riskiert die Eskalation auf die Tabelle, Maß-Probe im ersten Bau-Schritt); Board-Zeile vor den Aufgabenzeilen, Zähler zuletzt; Prüfung je Eintrag in Anfragereihenfolge, erster Fehler beendet; Meldungen je Board einmal nach dem Commit.
- Auswahl mit Besitz („Nächste Karte ziehen“, [ADR-0110](../../ADRs/0110-naechste-karte-ziehen-board-sperre-zuerst-lock-freier-vorfilter-versuch-je-kandidat-aus-adr-0099-zustaendig-ist-der-aufrufer-204-wenn-nichts-frei-ist-ein-weg-im-topic-aufgaben.md)): Folge **Boardzeile (`UPDLOCK, ROWLOCK`) → Spalten (`HOLDLOCK`) → Aufgabenzeile (`UPDLOCK`) → Reservierung (Versuch aus ADR-0099) → Zuständige → Stand → Platz → Ereignisse**; die Wahl der Kandidaten ist ein Lesen ohne Sperre (Schlüsselfolge über `Position`), entschieden wird allein vom Versuch; **kein `READPAST`** (es überspringt Karten in Bearbeitung und kehrt die Folge um). Wer die Reservierung löscht (Archivieren, I0111) nimmt dieselbe Folge. Probe: zwei Sitzungen, je 400 Runden, eine freie Karte → genau ein Gewinner; zwei Boards mit gegenläufiger Kartenfolge → 0 × 1205.
- Auswahl mit Besitz („Nächste Karte ziehen“, [ADR-0110](../../ADRs/0110-naechste-karte-ziehen-board-sperre-zuerst-lock-freier-vorfilter-versuch-je-kandidat-aus-adr-0099-zustaendig-ist-der-aufrufer-204-wenn-nichts-frei-ist-ein-weg-im-topic-aufgaben.md)): Folge **Boardzeile (`UPDLOCK, ROWLOCK`) → Spalten (`HOLDLOCK`) → Aufgabenzeile (`UPDLOCK`) → Reservierung (Versuch aus ADR-0099) → Zuständige → Stand → Platz → Ereignisse**; die Wahl der Kandidaten ist ein Lesen ohne Sperre (Schlüsselfolge über `Position`), entschieden wird allein vom Versuch; **kein `READPAST`** (es überspringt Karten in Bearbeitung und kehrt die Folge um); Board und Recht werden **nach** der Boardsperre gelesen; die erste Aufgabensperre des Zuges wartet, **jede weitere nimmt `NOWAIT`** (1222 → nächster Kandidat), damit er nie wartend auf eine Aufgabenzeile steht, während er eine hält (Gegenstück zu den Sammelwegen, die aufsteigend nach Id sperren). Wer die Reservierung löscht (Archivieren, I0111) nimmt dieselbe Folge. Probe: zwei Sitzungen, je 400 Runden, eine freie Karte → genau ein Gewinner; zwei Boards mit gegenläufiger Kartenfolge → 0 × 1205.
- Historientabellen (`BoardEreignis`, `AufgabeEreignis`, `Spaltenwechsel`) sind nur anhängend; ein `INSTEAD OF`-Trigger sperrt `UPDATE`/`DELETE` (Leitplanke 7, „die Historie wird nie geändert"; [ADR-0014](../../ADRs/0014-historie-als-anhaengende-ereignisse-neben-dem-zustand.md)). `TRUNCATE` fängt er nicht (Probe); zweite Linie ist ein Login ohne `db_owner`.
- Ereignisse an den Live-Strom verlassen den Prozess erst **nach** dem Commit ([ADR-0007](../../ADRs/0007-rechtepruefung-und-ereignisstrom.md)).
- Lange Transaktionen über der Schwelle (Vorgabe 1000 ms) werden mit Dauer protokolliert (I0008).

## Abweichungen

Keine — geplant.

## Offene Fragen

- Keine.

## Notizen / Quellen

Durchsetzung (Makro): Integrationstest „Leser fertig, während ein früher begonnener Anleger noch offen ist, ein später begonnener bestätigt ist: keine 1205“ (Haken im Repository, ADR-0031); Läufertest „Einstellung gesetzt“; Mutationsprobe „`READCOMMITTEDLOCK` weg → Bewegen verletzt `PK_Platz`“; Integrationstest „20 gleichzeitige Board-Anlegeaufrufe mit gleichem Titel → ein Board, 19 × 409, in allen fünf Tabellen je eine Zeile“; Test „Ereignis erst nach dem Commit“ (aufzeichnender Verteiler sieht die Zeile); Zählertest am einzigen Vergabeort (ein UPDATE je Aufgabe, eines je Sammelanfrage); Integrationstest „dritte von drei Änderungen ungültig → keine geändert, kein Historieneintrag"; Test „zwei gleichzeitige Anlegeaufrufe → zwei verschiedene Nummern"; Test „UPDATE auf Historientabelle wird abgewiesen".
