# ADR-0014: Historie — anhängende Ereignistabellen neben dem Zustand, Nachtragen mit zwei Zeitpunkten, Ereignis nach dem Commit

**Status**: Akzeptiert
**Datum**: 2026-11-28
**Entscheider**: Claude (autonom, architekt, Auftrag Betreiber)
**Kontext-Anforderung**: — (WBS I0049, später I0036, I0041, I0043, I0062, I0070, I0113; Vision Leitplanke 7; Auftrag Abschnitt Historie)
**Erprobt durch**: Probe gegen die lokale SQL-Server-Instanz (Trigger in einer Migration ohne `GO`, `UPDATE`/`DELETE`/`TRUNCATE`), Programm unter `gemeinsam/scratchpad/arch-49/probe/` der Factory-Ablage

## Kontext

Die Historie prägt alles bis zum Portfolio-Bericht: Der Karten-Verlauf, die Board-Berichte (Burndown, Durchsatz, Fever-Chart) und die Auskunft „wer hat wann was geändert“ rechnen aus ihr, und sie darf nach dem Schreiben nie wieder anders aussehen (Leitplanke 7). Belege aus dem Auftrag (Abschnitt Historie):

- Jede schreibende Aktion ist eine Transaktion; scheitert sie, bleibt nichts liegen — auch kein Historieneintrag (Szenario 3 der Wurzel).
- Audit-Spalten an jeder fachlichen Tabelle; eine Tabelle der Spaltenwechsel; eine der Ereignisse je Aufgabe; eine der Ereignisse je Board; gelöschte Aufgaben und Boards bleiben nachvollziehbar.
- „Diese Tabellen sind das vollständige Archiv; Verlauf und Berichte werden daraus gerechnet, nicht aus einem Abgleich alter Stände.“ Einträge werden nie geändert oder gelöscht.
- Nachtragen: Ein Administrator des Boards darf beim Anlegen, Bewegen, Kommentieren und Archivieren einen früheren Zeitpunkt mitgeben; die Zukunft wird abgewiesen; die Historie trägt den mitgegebenen Zeitpunkt, vermerkt „nachgetragen“ und nennt, wann und von wem wirklich geschrieben wurde; Berichte rechnen mit dem mitgegebenen Zeitpunkt (I0041).
- Lastprofil: 100 000 Aufgaben, ein Jahr Historie, Berichte < 3 s (Leitplanke 12).

Qualitätsszenarien:

1. **Unveränderlichkeit** — Ein `UPDATE` oder `DELETE` auf eine Historientabelle wird abgewiesen, auch aus Versehen im Code.
2. **Integrität** — Scheitert eine Sammeländerung, steht kein Ereignis von ihr in der Historie.
3. **Nachtragen** — Eine am 01.03.2026 nachgetragene Bewegung zählt in Burndown und Durchsatz für den 01.03., die Historie zeigt daneben den wahren Schreibzeitpunkt und den Schreiber.
4. **Berichtszeit** — Der Durchsatz eines Boards über ein Jahr (bis 10 000 Karten in der Abschlussspalte) rechnet aus einer schmalen, nach `(BoardId, Zeitpunkt)` geordneten Tabelle, nicht aus allen Ereignissen.

## Optionen

**A: Zustandstabellen mit Audit-Spalten, daneben anhängende Ereignistabellen (typisiert je Gegenstand).** `BoardEreignis`, `AufgabeEreignis`, `Spaltenwechsel`; Zustand und Ereignis schreibt dieselbe Transaktion. Stärke: der Zustand ist direkt abfragbar (Board < 1 s), die Berichte lesen die schmale Wechseltabelle; der Auftrag beschreibt genau dies.
**B: Event Sourcing** — die Ereignisse sind die Wahrheit, der Zustand eine Projektion. Stärke: nur eine Wahrheit, jeder Stand rekonstruierbar. Schwäche: jede Lese-Ansicht braucht Projektionen mit eigenem Aktualisierungsweg, die Schemaentwicklung der Ereignisse ist dauerhaft teuer (`muster-katalog.md`), die Hälfte des Auftrags (Rechte, Sichtbarkeit, Suche) liest Zustand.
**C: Temporale Tabellen von SQL Server** (`SYSTEM_VERSIONING`). Stärke: der Datenbank überlassen, kein Schreibcode. Schwäche: die Zeit ist die Systemzeit — ein Nachtragen mit frühem Zeitpunkt ist nicht ausdrückbar; kein Handelnder, keine Art der Änderung; ein Bericht müsste Stände vergleichen statt Ereignisse zählen, was der Auftrag ausdrücklich ausschließt.
**D: Eine generische Ereignistabelle** (Gegenstandsart, Gegenstands-Id, JSON). Stärke: ein Schreibweg, eine Tabelle. Schwäche: der Spaltenwechsel — Grundlage aller Board-Berichte — hätte keine eigenen Spalten und Indizes; Berichte parsten JSON über Millionen Zeilen.

## Entscheidung

**Gewählt: A.**

Der Auftrag fordert Archiv und Zustand nebeneinander, die Berichte sind Zählungen über Wechsel, und der Zustand muss in unter einer Sekunde ein Board liefern. B macht den Lesepfad zum Hauptdarsteller, C kann das Nachtragen nicht, D verschlechtert den heißesten Berichtspfad. Bewusst in Kauf genommen: **zwei Orte, die dasselbe wissen** (Zustand und Ereignis) können auseinanderlaufen, wenn ein Schreibweg das Ereignis vergisst — das ist die eine Schwäche von A, und die Durchsetzung unten gilt ihr.

## Konsequenzen

**Festlegungen (Richtung; die Spalten im Einzelnen legt der Slice fest, der die Tabelle zuerst braucht):**

1. **Drei Tabellen, ein Schreiber.** `BoardEreignis` (mit I0049), `AufgabeEreignis` und `Spaltenwechsel` (mit den Aufgaben). Der Baustein `Ereignisse` ([A00026](../Architektur/A00026-ereignisse.md)) ist der einzige, der in sie schreibt: `Anhaengen(tx, ereignis)`. Ein Fachtopic fügt nie selbst ein.
2. **Eine Bewegung ist genau eine Zeile in `Spaltenwechsel`**, kein zweites Aufgabenereignis; der Karten-Verlauf ist die Vereinigung von `AufgabeEreignis` und `Spaltenwechsel`, geordnet nach `(Zeitpunkt, Nr)`.
3. **Gemeinsame Kopfspalten jeder Ereigniszeile:** `Nr BIGINT` (aus einer gemeinsamen `SEQUENCE dbo.EreignisNr`, Primärschlüssel; ordnet über alle drei Tabellen und ist zugleich die `id` des Ereignisstroms nach ADR-0007), `Zeitpunkt` (der **fachliche**, Berichte rechnen damit), `GeschriebenAm` (immer der Zeit-Provider der Anwendung, nie ein Aufrufer-Wert), `Nachgetragen BIT`, `BenutzerId` (wer **wirklich** schrieb: Sitzung oder Besitzer des Keys), `PersonId NULL` (die handelnde Person; kommt mit I0019/I0032), `Art`, bei Boards und Aufgaben die Bezugs-Ids **ohne Fremdschlüssel** (die Zeile muss ein gelöschtes Board oder eine gelöschte Aufgabe überleben) und bei Änderungen alter und neuer Wert (`NVARCHAR(MAX)`, JSON). `CHECK (Zeitpunkt <= GeschriebenAm)`; `Nachgetragen = 1`, wenn ein Administrator einen früheren Zeitpunkt mitgab. Eine Lücke in `Nr` nach einem Rollback ist erlaubt — `Nr` ist eine Ordnung, keine Nummer für Menschen.
4. **Gelöschte Gegenstände.** Beim endgültigen Löschen schreibt dieselbe Transaktion ein Ereignis, das die lesbaren Daten festhält (Board: Slug, Titel; Aufgabe: Nummernkreis, Nummer, Titel) — die Zeile verweist nicht in die Leere, sie trägt, was man später lesen will.
5. **Unveränderlich durch einen `INSTEAD OF UPDATE, DELETE`-Trigger mit `THROW`** je Tabelle, angelegt mit der Tabelle. Er steht in der Migration als `EXEC(N'CREATE TRIGGER …')`, weil `CREATE TRIGGER` allein in einem Batch stehen muss und Migrationsdateien kein `GO` enthalten ([ADR-0002](0002-datenzugriff-und-migrationen.md)). Die Probe belegt: die Migration läuft als ein Batch mit dem Trigger, `UPDATE` und `DELETE` enden mit 50001. **Grenzen, offen benannt:** `TRUNCATE TABLE` löst keinen Trigger aus — die Probe ließ es durch —, und wer `dbo` ist, kann den Trigger löschen. Der Schutz gilt dem Fehler im Code, nicht dem Betreiber der Datenbank; ein Anwendungs-Login ohne `db_owner` mit `DENY UPDATE, DELETE, ALTER` auf den Historientabellen ist die zweite Linie und Empfehlung an den Betrieb, nicht Voraussetzung.
6. **Nachtragen** (I0041) läuft über denselben `Anhaengen`-Aufruf mit einem `Zeitpunkt`, den die Integration nach der Prüfung (Administrator des Boards über `Rechte`, nicht in der Zukunft) mitgibt; der Endpunkt reicht den Wunsch durch, entscheidet nicht. Für `board.angelegt` gibt es kein Nachtragen.
7. **Zustandstabellen tragen Audit-Spalten** (angelegt und geändert, je Zeitpunkt und Benutzer); sie sind Bequemlichkeit für die Anzeige, **nicht** Quelle der Berichte. Die Berichte lesen Wechsel und Ereignisse; was nur in einer Audit-Spalte steht, gehört nicht in einen Bericht.
8. **Ereignis nach dem Commit.** `Ereignisse.Anhaengen` schreibt in die Transaktion und gibt das Ereignis zurück; die Integration meldet es dem Verteiler ([ADR-0007](0007-rechtepruefung-und-ereignisstrom.md)) erst nach dem Commit. Stürzt der Prozess dazwischen ab, fehlt der Push, nicht die Historie; die Sicht lädt nach (ADR-0007, „kein Nachspielen“).
9. **Indizes als Richtung:** `Spaltenwechsel (BoardId, Zeitpunkt) INCLUDE (AufgabeId, VonSpalteId, NachSpalteId)` für die Board-Berichte und das Portfolio; `AufgabeEreignis (AufgabeId, Nr)` für den Verlauf; `BoardEreignis (BoardId, Nr)`. Bei einem Jahr, 100 000 Aufgaben und rund fünf Wechseln je Aufgabe liegen die Wechsel bei einer halben Million Zeilen, die Aufgabenereignisse bei einigen Millionen — im Maß der Schranken.
10. **Berichte rechnen nie aus gespeicherten Zwischenständen über den Schreibzeitpunkt hinaus**: Ein Nachtrag ändert Vergangenes, also dürfen berechnete Berichtsstände nicht „auf Dauer“ gecacht werden. Ein Cache hängt an `Nr`.

**Durchsetzung (Makro, `X00007`):**
- Integrationstest: `UPDATE` und `DELETE` auf jede Historientabelle → Fehler 50001; Positivkontrolle, dass `INSERT` geht (der Test muss rot werden können).
- Integrationstest je Schreibweg: nach der Aktion steht **genau ein** Ereignis der erwarteten `Art` in der erwarteten Tabelle — wer das Ereignis vergisst, ist rot; und je gescheiterter Aktion (Haken am Repository) steht **keines** da, mit Positivkontrolle.
- Ein Konsistenzabfrage-Test (später für jeden Gegenstand): je Board in `Board` genau ein `board.angelegt`-Ereignis; je Aufgabe genau ein `aufgabe.angelegt`.
- Architekturtest R4: Einfügen in Historientabellen nur im Repository des Topics `Ereignisse`.
- Probe `TRUNCATE`: ein Test dokumentiert den Befund (Trigger greift nicht), damit er nicht als Lücke übersehen wird.
- Reihenfolge der Verteileraufrufe: Test mit aufzeichnendem Verteiler, der beim Aufruf die Zeile in der Datenbank sieht („Ereignis erst nach dem Commit“).

## Pre-Mortem

| Wir sind gescheitert, weil … | Früh-Indikator | Gegenmaßnahme im Entwurf |
|---|---|---|
| ein Schreibweg das Ereignis vergisst und Berichte falsch zählen | Konsistenzabfrage „Zustand ohne Ereignis“ rot; Bericht weicht von der Anzeige ab | nur `Ereignisse.Anhaengen`, Test je Schreibweg, Konsistenzabfrage im Gate |
| die Historie doch geändert wurde (Trigger gelöscht, `TRUNCATE`, Login mit `db_owner`) | Zeilenzahl sinkt, Lücken in `Nr` ohne Rollback-Anlass | zweite Linie `DENY`; Hinweis an den Betrieb; die Lücken in `Nr` lassen sich zählen |
| Nachtragen Berichte im Rückblick verändert und niemand merkt es | Berichtszahlen einer vergangenen Woche ändern sich | `Nachgetragen` ist sichtbar und filterbar; Berichte nennen „davon nachgetragen“ (I0041, Berichtsslice) |
| die JSON-Werte der Änderungen mit dem Schema der Aufgabe auseinanderlaufen (altes Feld, neue Bedeutung) | Verlaufsansicht zeigt unlesbare Einträge | je Ereignis ein `Art`-Schlüssel mit stabiler Bedeutung; neue Bedeutung = neue `Art`, nie Umdeuten |

## Offene Fragen

- Keine für I0049; die Spalten von `AufgabeEreignis` und `Spaltenwechsel` legt die erste Aufgabenkarte fest, der Rahmen steht hier.

## Quellen / Bezuege

- Vision Leitplanke 7, 12; Auftrag `Dokumentation/Auftrag/kanbanE-auftrag.md`, Abschnitte „Historie“ und „Aufgabe → Verlauf“; WBS I0036, I0041, I0043, I0062, I0070, I0113
- Muster-Katalog des Architekten (Event Sourcing und CQRS mit Einsatzgrenzen), Factory `rollen/architekt/muster-katalog.md`
- Verwandt: [ADR-0002](0002-datenzugriff-und-migrationen.md) (Historientabellen nur anhängend, Trigger), [ADR-0007](0007-rechtepruefung-und-ereignisstrom.md), [ADR-0013](0013-boards-schluessel-nummernkreis-rechte-und-anlegen.md); Modell [A00026](../Architektur/A00026-ereignisse.md), Aspekt [X00007](../Architektur/Aspekte/X00007-transaktionen-und-nebenlaeufigkeit.md)
