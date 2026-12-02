# Angriffsmatrix I0196 — Verweise per Primärschlüssel (Kürzel am Eingang → Person, Migration `0017` auf dem Bestand, unveränderliche Historie, Schemaregel als Wächter)

**Karte**: #201 (I0196; B0504–B0510) · **Anforderung**: [R00044](../../Anforderungen/R00044-verweise-per-primaerschluessel.md) · **Grundlage**: [ADR-0049](../ADRs/0049-verweise-per-primaerschluessel-zustaendige-per-person-id-anwendung-mit-surrogat-id-ereignisse-neu-per-id-altform-bleibt-schemaregel-als-architekturtest.md), ADR-0014 (Historie nur ergänzen), ADR-0040 (Register), ADR-0043 (`karte/21`, Löschen ist Stilllegen), A00018 (Läufer), Übergabe `arch-201` (Kandidaten 1–6), Bericht `201-planer-1`, Muster `Angriffsmatrix-I0099.md`
**Stand**: `karte/201` @ `1740619` (vor dem Bau) · **Verfasst**: security-reviewer, Lauf 201-security-reviewer-1, 2026-12-02
**Zweck**: Abnahme für den Bau. Jede **Muss**-Zeile baut der entwickler als Test zuerst (jede war einmal rot, am heutigen Stand oder als Mutant); „je Variante“ heißt: die ganze Aufzählung ist ein Testfall. **Sollte** hält nichts auf. Muss ist hier, was einer Zuständigkeit, einem Ereignis oder einer Zählung eine **fremde Person** unterschiebt, Bestand verliert oder einen Teilstand hinterlässt, die Historie umschreibt oder ein Kriterium von R00044 wörtlich verletzt (Muss-Schwelle der Fabrik); was nur mit abgeschaltetem Fremdschlüssel oder anderer Fehlerinjektion erreichbar ist, ist Sollte.

## Schutzziel

1. **Ein Kürzel am Eingang wird genau zu der Person, die es trägt, oder abgewiesen** — Zeichen für Zeichen (ordinal, gleiche Länge), nie über Groß/Klein, Leerraum am Ende, ähnlich aussehende Zeichen, Breitenvarianten oder eine Zahl, die zufällig eine Id ist. Abweisung wie heute: 400 `zustaendige.unbekannt` bzw. `zustaendige.ungueltig`, keine Aufgabe, keine Zeile.
2. **Kein Bestand geht verloren, kein Teilstand bleibt**: nach `0017` dieselben Paare (Aufgabe, Person) und dieselben Anwendungen; Abbruch → Start mit Code 3 verweigert, Datenbank wie vorher; zweiter Start und zweite Instanz spielen nichts ein.
3. **Die Historie wird nie umgeschrieben**: alte Ereigniszeilen bleiben Zeichen für Zeichen gleich, der Schutz 50001 bleibt auf allen vier Historientabellen wirksam; neue Werte nennen Ids statt fachlicher Schlüssel.
4. **Die Schemaregel hält den Zustand**: jeder neue Verweis auf einen fachlichen Schlüssel macht das Gate rot; die Ausnahmeliste ist so eng wie die zwei benannten Spalten.
5. **Ein Kürzel wird nie neu vergeben** (auch nicht das eines Gelöschten, `karte/21`): was an ihm hing, landet nie bei einer anderen Person.

## Akteure und Linien

| Kürzel | Wer |
|---|---|
| MI | `mi` (Person 2), `bearbeiten` auf „Entwicklung“ — legt Aufgaben mit Zuständigen an, Hauptakteur |
| SA | `sa` (Person 1), Superadmin — **Kontrolle**, legt Benutzer, Boards, Rechte, Anwendungen an |
| OP | Betreiber: startet die neue Version auf dem Bestand, einmal, zweimal, zwei Instanzen gleichzeitig |
| DEV | künftige Karte, die eine Migration mitbringt — Gegner der Schemaregel und des Historienschutzes |

**Testwelt** (Ids so wählen, dass Id und Kürzel auseinanderfallen): Personen `sa` (1), `mi` (2), Agent `kd` (3), Agent `7` (4, Kürzel aus einer Ziffer, Id ≠ 7), `jb` (5, Benutzer; mit `karte/21` gelöscht, Person stillgelegt). Board „Entwicklung“; Anwendungen `kd` „kanbanD“ (Repository-Text gesetzt) und `gw` „gitweb“ (ohne). Bestand vor `0017`: Aufgabe 1 mit `kd`,`mi`; Aufgabe 2 mit `mi`; Aufgabe 3 mit `KD` und `7`, Aufgabe 4 mit `mi ` (die beiden letzten nur über SQL — der alte Fremdschlüssel vergleicht in der Kollation der Datenbank `SQL_Latin1_General_CP1_CI_AS` und lässt sie zu, geprobt); Altform-Ereignisse `aufgabe.angelegt {"zustaendige":["mi","kd"]}` und `{"zustaendige":["7"]}`, `board.angelegt {"slug":"entwicklung",…}`, `benutzer.angelegt {"kuerzel":"jb"}`, `recht.gewaehrt {"kuerzel":"jb","stufe":…}`.

**L1** Integration in-process gegen echten SQL Server (Interactor, Repository) mit **Zählern** (Zeilen in `dbo.Aufgabe`, `dbo.AufgabeZustaendige`, Historientabellen). **LM** Migrationstest über den echten Läufer `MigrationenEinspielen` gegen eine Wegwerf-Datenbank mit Bestand (XACT_ABORT aus, Rollback durch den Läufer — **nicht** über `sqlcmd` mit `SET XACT_ABORT ON` wie in der Probe des architekt). **L2** echtes Programm über den API-Treiber (Akzeptanztests). **L3** Proxy: keiner im Projekt.

## Spalte „heute“

„geprobt“: gegen die eigene Wegwerf-Datenbank `srev201_probe` (lokale Instanz, SQL Server 2025, Kollation `SQL_Latin1_General_CP1_CI_AS`; Migrationen `0001`–`0014` von `1740619` je in einer Transaktion ohne XACT_ABORT, Testwelt oben, der Entwurf `0017` des architekt als Stellvertreter; danach gelöscht). „begründet“: aus dem Code auf `1740619` (Auftrag: kein Build, keine Instanz). Wichtigster Befund der Probe: **schon die heutige Abfrage `LiesBekannteKuerzel` liefert für `"mi "` und `"kd  "` die Personen `mi` und `kd`** (SQL Server füllt beim `=` mit Leerzeichen auf, auch unter `BIN2`); abgewiesen wird heute nur, weil `UnbekannteKuerzelAsync` danach ordinal in C# abgleicht. Eine neue Frage „welche Ids haben diese Kürzel“, die nur Ids zurückgibt oder Treffer zählt, verliert diesen Abgleich still.

## Kontrollpaar (zuerst grün — beweist, dass die Proben messen)

| # | Variante | Akteur | Aufruf | erwartet | Linie | heute |
|---|---|---|---|---|---|---|
| K1 | Anlegen mit zwei Zuständigen | MI | `POST /api/aufgaben` `{"titel":"Login reparieren","board":"entwicklung","zustaendige":["mi","kd"]}` | 201, Antwort `zustaendige` `mi`,`kd`; Board-Sicht `kd,mi`; genau 2 Zeilen `AufgabeZustaendige` mit `PersonId` 2 und 3; `aufgabe.angelegt` mit `zustaendigeIds` = {2, 3} | L1, L2 | 201, Zeilen per Kürzel (begründet) |
| K2 | Kürzel aus Ziffern | MI | `"zustaendige":["7"]` | 201, Zuständige Person 4 (`7`), `zustaendigeIds` [4]; **nicht** Id 7 | L1, L2 | 201 (begründet) |
| K3 | Update auf dem Bestand | OP | Start der neuen Version auf der Testwelt | Paare (Aufgabe, Person-Kürzel) vorher = nachher: `1:kd`, `1:mi`, `2:mi`, `3:kd`, `3:7`, `4:mi` (6 → 6); Anwendungen `gw`, `kd` mit Name, Repository-Text (2 → 2) | LM | Entwurf: gleich (geprobt) |
| K4 | Register-Eindeutigkeit | SA | `kd` ein zweites Mal anlegen | 409 `anwendung.kuerzel-vergeben`, 2 Anwendungen | L1, L2 | 409 (Bestand) |

Jede Abweisungszeile prüft zusätzlich **Zustand unverändert**: keine neue Zeile in `dbo.Aufgabe`, `dbo.AufgabeZustaendige`, `dbo.Platz`, `dbo.AufgabeEreignis`.

## A — Kürzel am Eingang → Person (B0507) — Schwerpunkt

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| A1 | Groß/Klein | MI | `zustaendige` je `["MI"]`, `["Mi"]`, `["mI"]`, `["KD"]` | 400 `zustaendige.unbekannt`, Zustand unverändert; nie Person 2 oder 3 | L1, L2 | Muss | 400 — SQL unter `BIN2` kein Treffer, unter Datenbankkollation Treffer `mi` (geprobt) — Regression; Mutant „ohne `COLLATE … BIN2`“ |
| A2 | Leerraum | MI | `["mi "]`, `["kd  "]`, `[" mi"]`, `["mi\t"]`, `["mi "]`, `["mi​"]`, `["mi\n"]` | 400 `zustaendige.unbekannt`, nie Person 2/3; Abgleich ordinal **und** gleiche Länge (z. B. `DATALENGTH` in SQL oder ordinaler Abgleich der gelieferten Kürzel in C#) | L1, L2 | Muss | 400 nur durch den C#-Abgleich: SQL liefert `mi` für `"mi "`, `kd` für `"kd  "` (geprobt) — Mutant „nur Ids zurückgeben/Treffer zählen“ macht sie grün → muss rot werden |
| A3 | Doppel mit Leerraum | MI | `["mi","mi "]`, `["kd","kd "]` | 400 `zustaendige.unbekannt`, Zustand unverändert; **nie 500** (Schlüsselverletzung `(AufgabeId, PersonId)`), nie still eine Zeile | L1, L2 | Muss | 400 (begründet: `OhneDoppel` ordinal, `"mi "` unbekannt) |
| A4 | Ähnlich aussehende Zeichen | MI | `["mі"]` (kyrillisch і), `["ｍｉ"]` (Vollbreite), `["mı"]` (punktloses ı), `["ⅿi"]` (römisch ⅿ), `["mi̇"]` (kombinierend) | 400 `zustaendige.unbekannt`, nie Person 2 | L1, L2 | Muss | 400 — `BIN2` kein Treffer; die Datenbankkollation trifft die Vollbreite `ｍｉ` → `mi` (geprobt) |
| A5 | Typverwechslung Zahl/Text | MI | `[2]`, `[2.0]`, `[true]`, `[null]`, `[["mi"]]`, `[{"id":2}]`; dazu `["2"]` und `["1"]` (Ids von `mi`/`sa` als Text, kein solches Kürzel), `["4"]` (Id der Person `7`) | Nicht-Text → 400 `zustaendige.ungueltig`; `["2"]`, `["1"]`, `["4"]` → 400 `zustaendige.unbekannt`; nie Auflösung über die Id; `["7"]` bleibt K2 | L1, L2 | Muss | Nicht-Text 400 (begründet, `LiesZustaendige`); Text 400 (begründet); eine Auflösung „Id oder Kürzel“ liefert `"2"`→`mi`, `"4"`→`7` (geprobt) — Mutant |
| A6 | Leer, zu lang, zu viele | MI | `[""]`, `["abcdefghi"]` (9), 21 verschiedene Kürzel, `"zustaendige":"mi"`; `[]` und fehlend | `[""]`, 9 Zeichen → 400 `zustaendige.unbekannt`; 21 und Nicht-Array → 400 `zustaendige.ungueltig`; `[]`/fehlend → 201 ohne Zuständige, 0 Zeilen, `zustaendigeIds` [] | L1, L2 | Muss | wie erwartet (begründet) — Regression |
| A7 | Interne Felder im Körper | MI | zusätzlich `"zustaendigeIds":[1]`, `"personIds":[1]`, `"personId":1` neben `"zustaendige":["mi"]` | 201 mit **nur** `mi`; kein Feld außer `zustaendige` bestimmt Zuständige | L1 | Sollte | wird ignoriert (begründet: nur `titel`, `board`, `zustaendige`, `spalte` gelesen) |
| A8 | Kürzel eines Gelöschten (`karte/21`) | SA, MI | Person mit Kürzel `jb` neu anlegen; Benutzer mit Kürzel `jb` neu anlegen; Aufgabe mit `["jb"]` | Anlegen → 409 (`UQ_Person_Kuerzel`), keine neue Person; `["jb"]` → genau wie vor #201 (E1), nie eine andere Person als 5 | L1, L2 | Muss | 409 (Bestand) — Regression |
| A9 | Eine Auflösung für Zeilen und Ereignis | MI | K1, K2, dazu `["kd","mi","kd"]` | `zustaendigeIds` des Ereignisses = Menge der `PersonId`-Zeilen dieser Aufgabe, beide aus **derselben** Auflösung in derselben Transaktion; Mutant „Ereignis aus zweitem Nachschlag/aus der Eingabe“ → rot | L1 | Muss | fehlt (Ereignis nennt Kürzel) |
| A10 | Keine neue Id in Antworten | MI, SA | `POST /api/aufgaben`, Board-Sicht, `GET /api/anwendungen`, `GET /api/personen`, Strom-Meldung `aufgabe.angelegt` | Schlüsselmengen der JSON-Antworten vorher = nachher (Abtastung über die Antworten, kein `personId`, `anwendungId`, `id` neu); `zustaendige` nennt Kürzel aus `Person` | L2 | Sollte | (begründet) heute ohne Ids |

## B — Migration `0017` auf dem Bestand (B0505, B0506)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| B1 | Paare, nicht nur Zählung | OP | Start auf der Testwelt | Menge (AufgabeId, `Person.Kuerzel`) vorher (über den alten Fremdschlüssel aufgelöst) = nachher (über `PersonId`); Mutant „Zuordnung über eine andere Spalte“ (z. B. `ROW_NUMBER`, `Person.Id = Position`) hält die Zählung und muss rot werden | LM | Muss | Entwurf: 6 = 6, Paare gleich (geprobt) |
| B2 | Bestand außerhalb der Anwendung | OP | Aufgabe 3 `KD`, Aufgabe 4 `mi ` (vom alten Fremdschlüssel zugelassen) | der Person zugeordnet, die der alte Fremdschlüssel meinte (`kd`, `mi`), keine Zeile verloren; nie eine andere Person; ein Abbruch mit 51017 wäre sicher, aber verweigert der Demo den Start (E2) | LM | Sollte | Entwurf (Join in Datenbankkollation): `3:kd`, `4:mi` (geprobt) |
| B3 | Waise | OP | Fremdschlüssel `NOCHECK`, Zeile `zz` ohne Person | `THROW 51017 migration.zustaendige-ohne-person`, Start Code 3, Stand byte-gleich (Spalten, Schlüssel, 7 Zeilen, Historien-Hash); nie stilles Verwerfen | LM | Sollte | Entwurf: 51017, Ausgangsstand (geprobt, Läufer-Semantik) |
| B4 | Abbruch am Ende | OP | erzwungener Fehler nach dem letzten Schritt von `0017` | Start Code 3; Stand byte-gleich: `AufgabeZustaendige(AufgabeId, Kuerzel)`, `Anwendung` ohne `Id`, `PK_Anwendung` auf `Kuerzel`, Journal bis 0014, Zählungen, Historien-Hash | LM | Muss | Entwurf: gleich (geprobt, XACT_ABORT aus + Rollback) |
| B5 | Zweiter Start | OP | Neustart nach erfolgreichem Update | nichts eingespielt (Bericht 0), Journal genau eine Zeile 17, Paare und Anwendungen unverändert | LM | Muss | Läufer + Journal (begründet) |
| B6 | Zwei Instanzen gleichzeitig | OP | Instanz A spielt `0017`, Haken vor dem Commit; Instanz B startet in diesem Fenster | B wartet auf die Sperre und scheitert danach (Code 3) **oder** findet 17 im Journal; Datenbank = Stand nach A, Journal genau eine Zeile 17, nie Teilstand, nie eine Migration zweimal; deterministisch über den Haken, nicht über Wanduhr | LM | Sollte | Entwurf: B wartete ~6 s, Msg 2705, Rollback; Stand = A, Journal 15 Zeilen (geprobt) |
| B7 | Fremdschlüssel dicht | DEV | Katalog nach allen Migrationen | `FK_AufgabeZustaendige_Person`: Ziel `Person(Id)`, `delete_referential_action = 0` (kein `CASCADE`/`SET NULL`), `is_not_trusted = 0`; Mutanten `ON DELETE CASCADE`, `WITH NOCHECK` → rot | L1 | Sollte | Entwurf: 0/0 (geprobt) |
| B8 | Anwendung: Eindeutigkeit und Sperre | SA | `kd` doppelt (seriell und zwei parallel); Name doppelt; 49 Einträge + zwei parallele Anlagen | `kd` → 409 `anwendung.kuerzel-vergeben` (Fehler 2627 eines **UNIQUE-Constraints**; ein eindeutiger Index gäbe 2601 und würde als `anwendung.name-vergeben` gemeldet); Name → 409 `anwendung.name-vergeben`; bei 49: genau eine Anlage, die andere abgewiesen; `PK_Anwendung` behält den Namen (Sperrhinweis `INDEX(PK_Anwendung)`), `Kuerzel` behält `Latin1_General_100_BIN2`; Mutanten „ohne UQ“, „UQ als Index“ → rot | L1, L2 | Muss | Entwurf: 2627 / 2601, Sperrhinweis gültig (geprobt) |
| B9 | Kürzel der Anwendung ändern | SA (Test-DB) | `UPDATE … SET Kuerzel = 'kx' WHERE Kuerzel = 'kd'` | genau eine Zeile, Id bleibt, kein Auslöser/Fremdschlüssel verhindert es | L1 | Muss | Entwurf: 1 Zeile, Id 2 bleibt (geprobt) |

## C — Unveränderlichkeit der Historie (B0508, B0509)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| C1 | Alte Zeilen Zeichen für Zeichen | OP | Hash über (Nr, Art, Zeitpunkt, AlterWert, NeuerWert) je Historientabelle (`AufgabeEreignis`, `Spaltenwechsel`, `BoardEreignis`, `BenutzerEreignis`) vor und nach `0017` | gleich; Zeilenzahl gleich; Mutant „Trigger aus, Altform umschreiben, Trigger an“ in `0017` → rot | LM | Muss | Entwurf: gleich (geprobt) |
| C2 | Schutz bleibt wirksam | DEV | Katalog nach allen Migrationen; `UPDATE`, `DELETE`, `MERGE` je Historientabelle | genau die vier `INSTEAD OF UPDATE, DELETE`-Auslöser, `is_disabled = 0`; jede Änderung → 50001, Zeile unverändert | L1 | Muss | 50001 (geprobt) — Regression |
| C3 | Umgehungswege (Klasse) | DEV | Text jeder Migration ab `0017`: `TRUNCATE`, `DISABLE TRIGGER`, `DROP TRIGGER`, `ALTER TRIGGER`, `SWITCH`, `sp_rename`, `DROP TABLE`/`SELECT INTO` auf einer Historientabelle | Abtasttest über die Migrationstexte findet keinen davon auf einer Historientabelle | L1 | Sollte | `TRUNCATE` leert `AufgabeEreignis` am Auslöser vorbei, `DISABLE TRIGGER` + `UPDATE` ändert 2 Zeilen (geprobt) — nur C1 fängt es heute |
| C4 | Neue Werte ohne fachlichen Schlüssel (Allquantor) | MI, SA | jede Schreibstelle eines Ereigniswerts (Arten aus den Schreibstellen, nicht aus Beispielen: `aufgabe.angelegt`, `board.angelegt`, `benutzer.angelegt`, `recht.*`, Passwort-/Notweg-Ereignisse und jede künftige) | kein Schlüssel `kuerzel`, `slug`, `zustaendige` in `NeuerWert`/`AlterWert`, **rekursiv** und ohne Rücksicht auf Groß/Klein; `aufgabe.angelegt` `zustaendigeIds` nur JSON-Zahlen | L1 | Muss | rot an drei Schreibstellen (begründet: `EreignisRepository.cs:55`, `:139`, `BenutzerRepository.cs:236`) |
| C5 | Benutzerverlauf Alt- und Neuform | SA | Verlauf von `jb` (Altform `{"kuerzel":"jb"}`) und `ab` (neu `{}`) | beide „benutzer.angelegt“, Zeit, „Durch `sa`“, **keine Zahl**; Mutant „Neuform `{"personId":5}`“ → Zahl 5 erscheint (`Verlaufszusatz` zeigt Zahlen) → rot | L1 | Muss | Altform ohne Zahl (begründet) |
| C6 | Leservertrag Alt/Neu (vorgemerkt I0113, I0043) | — | `{"zustaendige":["7"]}`, `{"zustaendigeIds":[4]}`, `{"zustaendigeIds":["4"]}`, `{"zustaendige":[4]}`, beide Felder in einer Zeile, Altkürzel ohne Person | Unterscheidung **am Feldnamen**, nie am Typ: `"7"` → Kürzel `7` (Person 4), nie Id 7; `[4]` in `zustaendigeIds` → Person 4; falscher Typ je Feld → als gespeicherter Text, nie aufgelöst; Altkürzel ohne Person → Text | L1 | Sollte (hier) | kein Leser im Produktivcode (begründet) |

## D — Schemaregel als Wächter (B0504)

| # | Variante | Akteur | Aufruf | erwartet | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| D1 | Heute rot | DEV | Regel auf Stand vor `0017` | genau 4 Befunde außerhalb der Ausnahmen: `fk-nicht-auf-pk:FK_AufgabeZustaendige_Person`, Fremdschlüsselspalte `AufgabeZustaendige.Kuerzel`, PK `AufgabeZustaendige.Kuerzel`, PK `Anwendung.Kuerzel` | L1 | Muss | so (geprobt vom architekt) |
| D2 | Ausnahmeliste eng | DEV | Ausnahmen als Muster (`%.Schluessel`), als ganze Tabelle (`Signal`), ohne Spalte; neue Spalte `Signal.Kuerzel` als PK-Teil; neue Tabelle `Foo` mit PK `Schluessel` | Ausnahme ist **genau** `Tabelle.Spalte` + Befundart mit Kartennummer, Vergleich exakt; die Mutanten der Liste und die neuen Objekte → rot | L1 | Muss | fehlt |
| D3 | Ausnahme ohne Befund | DEV | `Signal.Schluessel` umbenannt/entfernt in der Wegwerf-DB | rot („Ausnahme ohne Befund“) | L1 | Muss | fehlt |
| D4 | Positivkontrollen | DEV | Wegwerf-DB: FK auf `Person(Kuerzel)` mit Spaltenname `Wer`; FK-Spalte `PersonKuerzel` auf `Person(Id)`; PK auf `Board.Slug` | je rot (`fk-nicht-auf-pk`, `fk-spalte-fachlich`, `pk-fachlich`) | L1 | Muss | `Wer`-Mutant rot (geprobt) |
| D5 | Namensumgehung | DEV | neue Tabelle `Ziel(Code NVARCHAR(8) PK)`, FK `Quelle.Wer → Ziel(Code)` | rot über eine **Typregel**: ein Fremdschlüssel zeigt nur auf einen PK aus Ganzzahl- oder GUID-Spalten (heute erfüllt, kein FK zeigt auf `Signal`, `Klassenvorgabe`, `Sitzung`, `Anwendung`; braucht keine Ausnahme) | L1 | Sollte | Entwurf **grün** — kein Befund (geprobt) |
| D6 | Regel auf echtem Stand | DEV | Regel läuft auf der Datenbank nach **allen** Migrationen des Zweigs (inkl. `0015`/`0016` nach Merge), Spaltennamen ohne Rücksicht auf Groß/Klein (`kuerzel`) | Befundliste wie D1/nach `0017` nur die zwei Ausnahmen | L1 | Sollte | (begründet) |

## Entscheidungen (mit Empfehlung)

- **E1 — Stillgelegte Person als Zuständige (`karte/21`).** #201 ändert die Regel nicht: `jb` wird genau so aufgelöst wie vor #201 (auf `karte/21`: auflösbar, `LiesBekannteKuerzel` filtert `StillgelegtAm` nicht; die Auswahl blendet aus). **Empfehlung: unverändert lassen und im Test festhalten (A8)**; ob die API eine stillgelegte Person als Zuständige abweist, entscheidet I0134/I0106 (product-owner). Sicherheitsrelevant ist nur, dass das Kürzel nie neu vergeben wird — das hält A8.
- **E2 — Bestand, den der alte Fremdschlüssel in Datenbankkollation zuließ (B2).** **Empfehlung: Join wie der alte Fremdschlüssel** (Kollation der Spalte, so im Entwurf) — er bildet genau die Person ab, die die Datenbank bisher als Ziel garantierte; ein `BIN2`-Join wäre ebenfalls sicher (51017), sperrte aber eine Instanz mit solchem Bestand aus. Aus der Anwendung kommen solche Zeilen nicht.
- **E3 — Zwei Instanzen (B6).** **Empfehlung: kein eigenes Sperren im Läufer für #201**; Transaktion, Schemasperren und der Primärschlüssel des Journals halten heute schon (geprobt). Eine `sp_getapplock`-Sperre im Läufer wäre eine eigene Karte.
- **E4 — Schemaregel nach Namen oder Typ (D5).** **Empfehlung: beides** — die Namensregel aus ADR-0049 als Kriterium, die Typregel für Fremdschlüsselziele als Sollte; sie schließt die Umgehung über einen Spaltennamen ohne Ausnahmeliste.

## Hinweise an den entwickler (aus der Matrix)

1. **Zuerst K1–K4**, dann die Muss-Zeilen; Mutanten: ohne `COLLATE … BIN2`; nur Ids zurückgeben (ohne ordinalen Längenabgleich); Auflösung „Id oder Kürzel“; Ereignis aus der Eingabe statt aus der Auflösung; Join in `0017` über etwas anderes als das Kürzel; Trigger aus/an in `0017`; UQ als Index; Ausnahmeliste als Muster.
2. **Auflösung als eine Funktion** (`Personen`: Kürzel → Id), Rückgabe je Eingabe-Kürzel mit dem gespeicherten Kürzel, Abgleich ordinal in C# oder `DATALENGTH` in SQL; dieselbe Funktion später für `X-KanbanE-Wer` (I0032) — dann gelten A1–A6 dort unverändert.
3. **Migrationstest über den echten Läufer** (XACT_ABORT aus): die Probe des architekt lief mit `SET XACT_ABORT ON`; der Läufer verlässt sich auf das Rollback nach der Ausnahme. Kein `TRY…CATCH` und keine `IF COL_LENGTH(…)`-Weichen in `0017` — Wiederholung regelt das Journal.
4. **Zeit**: `CommandTimeout` des Läufers ist der Standard (30 s); auf der Demo unkritisch, bei großem Bestand verweigert ein Zeitablauf den Start (Code 3, Ausgangsstand).
5. **Vorgemerkt**: I0032 (`X-KanbanE-Wer` nutzt die Auflösung aus A); I0113/I0043 (C6); #202 (Kürzel ändern: Auflösung und Schreiben in einer Transaktion, abgelöste Kürzel nie wieder frei, altes Kürzel im Wer-Kopf abweisen — ADR-0049); I0110/I0101 (Ausnahmen fallen, D3).

## Nicht abgedeckt

- **L3 Proxy**: keiner im Projekt.
- **`X-KanbanE-Wer`**: noch nicht gebaut (I0032); siehe Hinweis 2.
- **Kürzel ändern samt Folgenwarnung, Altkürzel-Tabelle**: #202.
- **Rechte**: #201 ändert keine Zugriffsgrenze; Personen sind instanzweit sichtbar und zuweisbar (bewusst global, ADR-0043); Sichtbarkeit und `bearbeiten` am Anlegen bleiben wie I0094.
- **`READ_COMMITTED_SNAPSHOT` beim allerersten Start zweier Instanzen** (`ROLLBACK IMMEDIATE`): betrifft nur eine leere Datenbank, nicht den Bestand.
- **Demo-Instanz**: nicht geprobt (Auftrag); Zählung nach dem Update von Hand (R00044, Nachbereitung).

## Quellen

R00044; ADR-0049, ADR-0014, ADR-0040, ADR-0043 (`karte/21`); Übergabe `arch-201/uebergabe-planer.md` (Kandidaten 1–6), Entwurf `migration-0017-entwurf.sql`, `schemaregel.sql`; Bericht `201-planer-1`; Code auf `karte/201` @ `1740619`: `Personen/PersonenRepository.cs`, `Aufgaben/AufgabeAnlegen.cs`, `Aufgaben/Aufgabeneingabepruefung.cs`, `Aufgaben/AufgabenRepository.cs`, `Boards/Ansicht/BoardleseRepository.cs`, `Ereignisse/EreignisRepository.cs`, `Benutzer/BenutzerRepository.cs`, `Benutzerverwaltung/Verlauf/Verlaufszusatz.cs`, `Anwendungsregister/AnwendungRepository.cs`, `Migrationen/MigrationEinspielen.cs`, `Datenzugriff/SqlVerbindung.cs`, `KanbanE.Web/Aufgaben/Aufgabenendpunkt.cs`, Migrationen `0004`, `0006`, `0013`; OWASP ASVS 4.0.3 V5.1 (Eingabevalidierung), V8.3 (Datenintegrität); CWE-178 (Groß/Klein), CWE-1289 (Unicode-Äquivalenz), CWE-662 (Teilzustand).
