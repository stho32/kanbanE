# ADR-0051: Anmeldung einrichten und entziehen — dieselbe Benutzerzeile an der bestehenden Person, ein Zugangstor mit Grund (`gelöscht` | `entzogen`), Rechte und Keys enden beim Entzug, die Person bleibt aktiv

**Status**: Akzeptiert (Fragen an den PO gelten nach Empfehlung bis zur Antwort)
**Datum**: 2026-12-03
**Entscheider**: Claude (autonom, architekt, Auftrag Director, Karten #199 und #200, Lauf 199-architekt-1)
**Kontext-Anforderung**: — (Karten #199 „Anmeldung einrichten“ und #200 „Anmeldung entziehen“, Auftrag des Betreibers 2026-12-02 „Person in Benutzer umwandeln und umgekehrt“ → beide Richtungen; WBS I0133, I0134, I0190, I0021)
**Erprobt durch**: — (jede Festlegung ist am Bau prüfbar; das Schema trägt die Ersteinrichtung ohne Migration, siehe Kontext)
**Ergänzt**: ADR-0041 (Abhilfe „Kürzel besetzt“: jetzt Anmeldung einrichten), ADR-0043 (Löschen bleibt; neuer Zustand neben `gelöscht`), ADR-0045 (Passwortpflicht nach Einrichtung), ADR-0049 (Ereignisse per Id)

## Kontext

Ein abgebildeter Mensch (Person der Art `human` ohne Benutzer, ADR-0041 Frage 2 A) soll später selbst arbeiten — und ein Mensch mit Benutzer soll seine Anmeldung verlieren können, ohne als Person aus der Planung zu verschwinden. Heute geht beides nicht. Belege (Stand `main` 4408caf):

- **Schema**: `dbo.Benutzer.PersonId` ist Pflicht und eindeutig (`UQ_Benutzer_Person`, `FK_Benutzer_Person`, `0004_person.sql`); die Gegenrichtung ist nicht erzwungen. Eine Person ohne Benutzerzeile **ist** der abgebildete Mensch. Kürzel und Name gehören der Person; die Benutzerzeile trägt nur Anmeldename, Hash, `IstSuperadmin`, `MussPasswortAendern`, `GeloeschtAm`.
- **Benutzer anlegen** (ADR-0020) legt Person und Benutzer zusammen an; für ein vergebenes Kürzel kommt 409 `benutzer.kuerzel-vergeben` — ein abgebildeter Mensch kann also heute nie Benutzer werden. ADR-0041 nennt als einzige Abhilfe ein anderes Kürzel oder das Stilllegen.
- **Alles hängt per Id an der Person** (ADR-0049): Zuständigkeiten (`AufgabeZustaendige.PersonId`), Info-Bereich (`GeaendertVonPersonId`); was am **Benutzer** hängt, ist Urheberschaft (`Aufgabe.AngelegtVon`, `Person.AngelegtVonBenutzerId`, …), Sitzungen, Keys, Board-Rechte, Board-Nutzung, `BenutzerEreignis`. Eine Zeiterfassung gibt es im Code **nicht** (Abtastung `Source/` nach `Zeit*`/`Timer`, kein Treffer) — die „erfassten Zeiten“ der Abnahme-Probe von #199 sind heute nicht prüfbar.
- **Zugangstor**: der Zugang eines Benutzers ist an **einer** Spalte zu — `GeloeschtAm IS NULL` steht an 39 Stellen in 17 Dateien der Produktion (Anmeldung, Sitzungsauflösung, Keyauflösung und -anlage, Rechte, Sichtbarkeit, Platzierung, Board-Nutzung, Suche); der Abtasttest `GeloeschtFilterSqlTests` erzwingt es für jeden SQL-Text über `dbo.Benutzer` mit benannter Ausnahmeliste (15 Einträge). `CK_Benutzer_Superadmin_nicht_geloescht` schützt den Superadmin in der Datenbank.
- **Löschen** (#21, `BenutzerLoeschen.cs`): eine Transaktion — Ziel per Kürzel sperren (`Person` dann `Benutzer`, `UPDLOCK, ROWLOCK`), Sitzungen löschen, Keys widerrufen, `AlleRechteEntziehen` (je Board `recht.entzogen`, verwaiste Boards), Person stilllegen, `GeloeschtAm`, `benutzer.geloescht` per Id; danach Bremse zurücksetzen, Ströme melden. Löschen ist endgültig (`person.benutzer-geloescht` bei #134).
- **Person stilllegen** (#134, geplant auf `karte/134`, R00054): Recht nach Art; Person mit aktivem Benutzer 409 `person.hat-benutzer`, mit gelöschtem 409 `person.benutzer-geloescht`; Sperre der Personenzeile vor dem Lesen.
- **Kürzel ändern** (#202, geplant auf `karte/202`, R00052): Register der abgelösten Kürzel, Superadmin über `istSuperadmin`, nie über `sa`; Wechsel unter Sperre der Personenzeile.
- **Nebenläufigkeit**: die Datenbank liest mit `READ_COMMITTED_SNAPSHOT` (ADR-0031, X00007). Ein Lesen ohne Hinweis in einer schreibenden Transaktion sieht einen alten Stand und sperrt nichts; jede Wache braucht `UPDLOCK`/`HOLDLOCK`/`READCOMMITTEDLOCK` **am ersten Lesen** (Lehre aus #134 und #202).

Qualitätsszenarien, die den Schnitt treiben:

1. **Zugangsentzug** — Nach dem Commit von „Anmeldung entziehen“ gelingt keine Anfrage mit einer alten Sitzung (401), kein Key (401), keine Anmeldung (Antwort und Zeit wie ein unbekannter Name); eine zum Commit laufende Anmeldung erzeugt keine Sitzung (Haken zwischen Passwortprüfung und Sitzungsanlage). Maß: 0 neue Filterstellen, die vergessen werden können.
2. **Kontinuität der Person** — Nach Einrichten und nach Entziehen sind 100 % der Zuständigkeiten, Verlaufseinträge und Urheberangaben unverändert und unter demselben Kürzel lesbar; die Person bleibt in der Auswahl der Zuständigen. Maß: geschriebene Zeilen außerhalb `dbo.Benutzer`, `dbo.Sitzung`, `dbo.ApiKey`, `dbo.BoardRecht` und den Ereignistabellen = 0.
3. **Kein stilles Wiederaufleben** — Eine Wiedereinrichtung nach Entzug gibt weder alte Keys noch alte Sitzungen noch alte Board-Rechte zurück. Maß: nach Wiedereinrichtung 0 gültige Keys, 0 Sitzungen, 0 `BoardRecht`-Zeilen des Benutzers.
4. **Integrität unter Wettlauf** — 20 gleichzeitige Einrichtungen derselben Person (auch mit verschiedenen Anmeldenamen) ergeben genau eine Benutzerzeile und 19 × 409; Einrichten gegen gleichzeitiges Stilllegen (#134), Kürzel ändern (#202), Benutzer anlegen mit demselben Anmeldenamen und Entziehen gegen Recht vergeben enden ohne SQL-Fehler 1205 und ohne 500.

## Optionen

### Frage 1 — Datenmodell: wo lebt „hat eine Anmeldung“

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | **Eigene Spalte `Benutzer.AnmeldungEntzogenAm`** neben `GeloeschtAm`; Entzug setzt sie, Wiedereinrichtung leert sie; jede Zugangsprüfung prüft beide | jede Spalte sagt genau eine Sache, der Name lügt nie | 39 Filterstellen in 17 Dateien bekommen eine zweite Bedingung; eine vergessene Stelle lässt einen Entzogenen **still** herein (Fehler öffnet); der Abtasttest muss zwei Bedingungen je Alias erkennen; jeder künftige Leser muss beide kennen |
| **B** | **Ein Zugangstor mit Grund: `GeloeschtAm` wird zu `ZugangEndeteAm`, dazu `Zugangsende TINYINT NULL` (1 = gelöscht, 2 = entzogen) mit `CHECK` „beide oder keine“**; Entzug und Löschen schließen dasselbe Tor, Wiedereinrichtung öffnet es nur bei `Zugangsende = 2`. Gewählt | alle 39 Prüfungen wirken unverändert auch für Entzogene (Zugang ist an **einer** Stelle zu, wie ADR-0043 es wollte); eine übersehene Umbenennung scheitert laut (SQL-Fehler „ungültige Spalte“ in jedem Integrationstest dieses Weges), nicht still; Gelöscht und Entzogen bleiben unterscheidbar, auch wenn die Person später stillgelegt wird | eine mechanische Umbenennung über 17 Dateien und den Abtasttest; Konflikte mit offenen Zweigen, die dieselben SQL-Texte ändern (#134, #202) — darum Reihenfolge unten; Lesestellen, die Gelöscht und Entzogen **unterscheiden** müssen (Liste, Personenliste, Löschen, #134), lesen `Zugangsende` |
| C | **Benutzerzeile je Anmeldungsperiode**: Entzug schließt die Zeile, Wiedereinrichtung legt eine **neue** an (`UQ_Benutzer_Person` gefiltert auf offene Zeilen) | jede Anmeldung eine eigene Identität, nichts Altes kann wiederaufleben | eine Person hat mehrere Benutzer-Ids: Urheberschaft, Verlauf und Board-Nutzung spalten sich; jeder Weg `…/benutzer/{kuerzel}` wird mehrdeutig; Abfragen, die absichtlich ungefiltert `Person JOIN Benutzer` lesen (Ausnahmeliste: Personenliste, Namensauflösung), liefern Doppelzeilen; der Anmeldename der alten Zeile bleibt vergeben und zwingt einen neuen Namen |
| D | **Benutzerzeile beim Entzug hart löschen**, beim Einrichten neu anlegen | Schema bleibt, „abgebildet“ heißt wieder „keine Zeile“ | zehn Fremdschlüssel auf `Benutzer.Id` (ADR-0043 Kontext) verhindern es oder löschen Urheberschaft; Verlauf (`BetroffenerBenutzerId` ohne FK) zeigte ins Leere; verletzt Szenario 2 |

Unter-Wahl zu B: **ohne Umbenennung** (`GeloeschtAm` bleibt Name des Tors) spart die mechanische Änderung, lässt aber an 39 Stellen „gelöscht“ lesen, wo „kein Zugang“ gemeint ist, und an jedem Entzogenen ein `GeloeschtAm` stehen — ein Name, der lügt, kostet jede künftige Karte Nachdenken. Verworfen.

### Frage 2 — Board-Rechte beim Entzug

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Entziehen** wie beim Löschen (`AlleRechteEntziehen`, je Board `recht.entzogen`, verwaiste Boards in der Antwort); Wiedereinrichtung beginnt ohne Rechte. Gewählt | jeder Board-Administrator sieht und steuert, wer auf seinem Board ist; kein Recht kommt ohne Board-Administrator zurück; Baustein und Wettlauf-Tests aus #21 wiederverwendet | wer nach einer Pause zurückkommt, muss neu eingeladen werden; der Verlauf nennt die betroffenen Boards per Id (`verwaisteBoardIds`, Zahl der entzogenen Rechte), aber nicht je Board die Stufe |
| B | **Behalten, ruhen lassen** (die Filter am Zugangstor blenden sie aus), Wiedereinrichtung belebt sie | Rückkehr ohne Neueinladung | ein ruhendes Recht ist für den Board-Administrator unsichtbar (Rechte-Seite filtert am Tor) und damit nicht entziehbar; es zählt nicht als Administrator, das Board wirkt verwaist, erhält ihn aber bei Wiedereinrichtung still zurück — Rechte entstehen ohne Entscheidung dessen, der das Board verantwortet (Leitplanke Rechte je Board, ADR-0046) |
| C | **Behalten und sichtbar als „ruhend“ führen** | Board-Administrator kann ruhende Rechte entziehen | neuer Zustand in `BoardRecht`, in Rechte-Seite, Zählung „letzter Administrator“ und Sichtbarkeitsfilter; viel Fläche für einen seltenen Fall |

### Frage 3 — Weg und Ort der Logik

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Ressource „Anmeldung einer Person“: `POST /api/personen/{kuerzel}/anmeldung` (einrichten, auch wieder) und `DELETE /api/personen/{kuerzel}/anmeldung` (entziehen)**; Interactors `AnmeldungEinrichten` und `AnmeldungEntziehen` im Topic `Benutzerverwaltung`. Gewählt | der Pfad nennt, was sich ändert (die Anmeldung), und funktioniert für Personen ohne Benutzer; Topic-Richtung wie ADR-0043 (`Benutzerverwaltung` kennt `Benutzer`, `Personen`, `Boards`, `Ereignisse`, niemand kennt es); beide Masken (Personen D0015, Benutzer D0004) rufen denselben Weg | ein Superadmin-Weg unter `/api/personen`, wo sonst jeder Angemeldete arbeitet — das Recht hängt am Weg, nicht am Pfadpräfix (Abtasttest „anonym, Sitzung, Key“ zählt ihn als Instanzweg) |
| B | **`POST /api/benutzer` um `person` erweitern**, Entzug als `PUT /api/benutzer/{kuerzel}/anmeldung` | Anlegen und Einrichten am selben Ort | vermischt „neue Person“ und „bestehende Person“ in einem Körper mit zwei Formen (der Grund, aus dem ADR-0041 Variante B verwarf); `…/benutzer/{kuerzel}` für eine Person ohne Benutzer ist 404-Gebiet aller anderen Benutzerwege |
| C | **Ein Zustandsweg `PUT /api/personen/{kuerzel}/anmeldung {"aktiv": true|false, …}`** | ein Weg, idempotent | Einrichten braucht Anmeldename und Passwort, Entziehen nichts — zwei Formen hinter einem Feld; ein Fehler in der Verzweigung richtet ein, wo entzogen werden sollte |

## Entscheidung

**Gewählt: 1 B (ein Zugangstor mit Grund, mit Umbenennung), 2 A (Rechte entziehen), 3 A (Ressource Anmeldung, Topic `Benutzerverwaltung`).**

Was überwiegt: Zugangsentzug bleibt eine Spalte — kein Entzogener kommt durch eine vergessene zweite Bedingung herein, und die Umbenennung scheitert laut statt still. Rechte kommen nie ohne den zurück, der das Board verantwortet. Die Person ist Träger aller Verweise; die Benutzerzeile ist nur die Anmeldung an ihr — darum ist „umwandeln“ in beiden Richtungen das Anlegen bzw. Schließen dieser einen Zeile, nie ein Umzug von Daten.

Was ich bewusst in Kauf nehme: eine mechanische Umbenennung über 17 Dateien mit Konfliktgefahr zu offenen Zweigen; Rückkehrer werden neu eingeladen; der Anmeldename eines Entzogenen ist bei der Wiedereinrichtung fest (kein Namenswechsel ohne eigene Anforderung).

### Zustände und Übergänge

Begriffe: **abgebildet** = Mensch ohne offenen Zugang (keine Benutzerzeile **oder** Zugang entzogen); **Benutzer** = Benutzerzeile mit offenem Tor. Spalten: was die fünf Wege im jeweiligen Zustand tun.

| Zustand (Art · Person · Benutzerzeile) | Personenliste | als Zuständige wählbar | Anmeldung einrichten (#199) | Anmeldung entziehen (#200) | Benutzer löschen (#21) | Person stilllegen (#134) | Person zurückholen (#134) |
|---|---|---|---|---|---|---|---|
| 1 Mensch · aktiv · keine | abgebildet | ja | **✓ → 3** | 409 `anmeldung.keine` | 404 `benutzer.unbekannt` | ✓ nur SA → 2 | unverändert |
| 2 Mensch · stillgelegt · keine | abgebildet, stillgelegt | nein | 409 `person.stillgelegt` | 409 `anmeldung.keine` | 404 `benutzer.unbekannt` | unverändert | ✓ nur SA → 1 |
| 3 Mensch · aktiv · offen | mit Benutzer | ja | 409 `person.hat-benutzer` | **✓ → 4** (SA: 409 `benutzer.superadmin-ausgeschlossen`) | ✓ → 6 (SA: 409, Bestand) | 409 `person.hat-benutzer` | — |
| 4 Mensch · aktiv · entzogen | abgebildet | ja | **✓ → 3** (Wiedereinrichtung) | 409 `anmeldung.entzogen` | ✓ → 6 (endgültig, Frage 2 an den PO) | ✓ nur SA → 5 | unverändert |
| 5 Mensch · stillgelegt · entzogen | abgebildet, stillgelegt | nein | 409 `person.stillgelegt` | 409 `anmeldung.entzogen` | ✓ → 6 | unverändert | ✓ nur SA → 4 |
| 6 Mensch · stillgelegt · gelöscht | stillgelegt | nein | 409 `benutzer.geloescht` | 409 `benutzer.geloescht` | 409 `benutzer.geloescht` | 409 `person.benutzer-geloescht` | 409 `person.benutzer-geloescht` |
| 7 Agent · aktiv/stillgelegt · keine | Agent | wenn aktiv | 409 `person.ist-agent` | 409 `anmeldung.keine` | 404 `benutzer.unbekannt` | ✓ jeder → 7 | ✓ jeder → 7 |

Der Superadmin ist immer Zustand 3 (`CK` am Tor); seine eigene Anmeldung ändert nur der Notweg (ADR-0035). Agenten bekommen nie eine Benutzerzeile (D00040: Agenten handeln über Keys ihres Benutzers). Für #134 heißt „Benutzerstand“ künftig `keiner | offen | entzogen | geloescht`; `entzogen` wird wie `keiner` behandelt (Zustände 4 und 5 sind abgebildete Menschen).

### Wege (beide nur Superadmin, nur Sitzung, eigene Herkunft)

| Aufruf | Antwort |
|---|---|
| `POST /api/personen/{kuerzel}/anmeldung` `{anmeldename, passwort}` | 201 `{kuerzel, anmeldename, wiedereingerichtet}` |
| `DELETE /api/personen/{kuerzel}/anmeldung` | 200 `{kuerzel, verwaisteBoards: [{slug, titel}]}` |

**Reihenfolge der Abweisungen**: 401 `anmeldung.erforderlich` → 403 `anmeldung.sitzung-erforderlich` (Key) → 403 `herkunft.unzulaessig` → 403 `recht.fehlt` (`Instanzrecht.DarfBenutzerVerwalten`, **vor** dem Lesen des Körpers) → 415 `anfrage.kein-json` → 413 `anfrage.zu-gross` → 400 (Form: unbekanntes Feld `anfrage.ungueltig`, `anmeldename.ungueltig`, `passwort.zu-kurz`/`passwort.zu-lang`) → 404 `person.unbekannt` (auch formfalsches Kürzel; `PK` trifft `pk` nicht) → 409 in der Reihenfolge der Zustandstabelle, dann `benutzer.anmeldename-vergeben` bzw. `anmeldung.anmeldename-fest`. Ein Hash entsteht erst nach allen 4xx-Prüfungen der Vorprüfung.

**Einrichten** (`AnmeldungEinrichten`, Topic `Benutzerverwaltung`):
1. Formregeln rein: Anmeldename nach **derselben** Regel wie Benutzer anlegen (`Benutzerangabenregel`, A00051 — ein Ort), Passwort 12–128 (A00021); Körper über `Jsonanfrage.LiesBegrenztAsync` (Bestand 16 KiB).
2. Vorprüfung **ohne** Sperre (nur damit kein Hash für einen sicheren 404/409 entsteht) → **ein** Hash.
3. Transaktion: **erstes Lesen** `dbo.Person WITH (UPDLOCK, ROWLOCK)` per Kürzel (`Latin1_General_100_BIN2`) `LEFT JOIN dbo.Benutzer WITH (UPDLOCK, ROWLOCK)` → alle Prüfungen der Zustandstabelle **erneut unter der Sperre** (die Vorprüfung entscheidet nichts) →
   - Zustand 1: `INSERT dbo.Benutzer (Anmeldename, PasswortHash, IstSuperadmin = 0, MussPasswortAendern = 1, PersonId, AngelegtAm, AngelegtVonBenutzerId = Aufrufer)`; Verletzung 2627/2601 über den Schlüsselnamen: `UQ_Benutzer_Anmeldename` → 409 `benutzer.anmeldename-vergeben`, `UQ_Benutzer_Person` → 409 `person.hat-benutzer` (Netz für einen Wettlauf, den die Sperre schon ausschließt), jeder andere Name 500.
   - Zustand 4: Anmeldename fehlt oder ist binär gleich dem gespeicherten, sonst 409 `anmeldung.anmeldename-fest`; `UPDATE dbo.Benutzer SET PasswortHash, MussPasswortAendern = 1, ZugangEndeteAm = NULL, Zugangsende = NULL WHERE Id = @Id AND Zugangsende = 2` (Zeilenzahl 1, sonst Abbruch). Keys bleiben widerrufen, es gibt keine Sitzungen und keine Rechte.
   - `BenutzerEreignis` `benutzer.anmeldung-eingerichtet` (`BetroffenerBenutzerId` = Zielbenutzer, `BenutzerId` = Superadmin, `NeuerWert {"wiedereingerichtet":true|false}`; nie Kürzel, Anmeldename, Name oder Hash — ADR-0049).
4. Nach dem Commit: `Fehlversuchsbremse` für den Zielbenutzer zurücksetzen. Kein Strom-Ereignis (keine Boardänderung).

**Entziehen** (`AnmeldungEntziehen`, Topic `Benutzerverwaltung`) — wie `BenutzerLoeschen`, ohne Person und mit anderem Grund:
1. Transaktion, **erstes Lesen** Ziel sperren (`Person` → `Benutzer`, `UPDLOCK, ROWLOCK`; Bestand `SperreNachKuerzelAsync`, erweitert um `Zugangsende`); Prüfungen der Zustandstabelle; Superadmin über `IstSuperadmin`, nie am Kürzel.
2. Sitzungen löschen → Keys widerrufen (`WiderrufenAm`, Zeilen bleiben) → `AlleRechteEntziehen` (Sperrreihenfolge Person → Benutzer → Board → BoardRecht, wie ADR-0043; je Board `recht.entzogen`) → `ZugangEndeteAm = jetzt, Zugangsende = 2` (`WHERE … AND ZugangEndeteAm IS NULL`, Zeilenzahl 1) → `BenutzerEreignis` `benutzer.anmeldung-entzogen` (`NeuerWert {"beendeteSitzungen","widerrufeneKeys","entzogeneRechte","verwaisteBoardIds"}`, wie `benutzer.geloescht`). **Person bleibt unberührt** (kein `StillgelegtAm`).
3. Nach dem Commit: Bremse zurücksetzen, `Ereignisverteiler` meldet die Rechte-Ereignisse und schließt die Ströme des Benutzers (best effort; spätestens am nächsten Herzschlag, ≤ 20 s, A00081).

**Löschen eines Entzogenen** (Zustände 4, 5): `BenutzerLoeschen` nimmt `Zugangsende = 2` an, legt die Person still (falls noch aktiv), setzt `Zugangsende = 1` (`ZugangEndeteAm` bleibt der Zeitpunkt des Entzugs) und schreibt `benutzer.geloescht` mit Nullzählern. Bisheriges `BereitsGeloescht` gilt nur für `Zugangsende = 1`.

**Anmeldename**: bleibt bei Entzug und Löschen vergeben (er bleibt in der Zeile; `UQ_Benutzer_Anmeldename` gilt über alle Zeilen, wie ADR-0043). Eine Anmeldung mit dem Namen eines Entzogenen ist **unbekannt** (Scheinhash, gleiche 401, gleiche Zeit) — das leistet das bestehende Tor in `LiesBenutzerNachAnmeldename` ohne Änderung.

**Datenbank** — eine Migration (Nummer beim Bau: nächste freie über `main` und alle `karte/*`; heute ist `0021` auf `karte/108` die höchste, #134 und #202 bringen je eine), Muster der Läufer-Transaktion ohne `GO`, Spalten-Neuzugriffe über `EXEC`:
- `EXEC sp_rename 'dbo.Benutzer.GeloeschtAm', 'ZugangEndeteAm', 'COLUMN'`;
- `ALTER TABLE dbo.Benutzer ADD Zugangsende TINYINT NULL`; Bestand: `UPDATE … SET Zugangsende = 1 WHERE ZugangEndeteAm IS NOT NULL`;
- `CK_Benutzer_Zugangsende CHECK ((ZugangEndeteAm IS NULL AND Zugangsende IS NULL) OR (ZugangEndeteAm IS NOT NULL AND Zugangsende IN (1, 2)))`;
- `CK_Benutzer_Superadmin_nicht_geloescht` umbenennen in `CK_Benutzer_Superadmin_mit_Zugang` (Definition folgt der Spalte).
Kein neuer Index (≤ 1000 Personen). Ersteinrichtung braucht keine Migration.

### Datenhoheit

| Bestand | schreibt allein | `Benutzerverwaltung` ruft |
|---|---|---|
| `dbo.Benutzer` (Anmeldename, Hash, `MussPasswortAendern`, `ZugangEndeteAm`, `Zugangsende`) | `Benutzer` | `RichteAnmeldungEinAsync(tx, personId, …)`, `RichteAnmeldungWiederEinAsync(tx, benutzerId, hash)`, `SchliesseZugangAsync(tx, benutzerId, grund, zeit)` |
| `dbo.Sitzung`, `dbo.ApiKey` | `Benutzer` (`Keys/`) | `BeendeAlleSitzungenAsync`, `WiderrufeAlleAsync` (Bestand) |
| `dbo.BoardRecht`, Board-Ereignisse | `Boards` (`Rechte/`) | `AlleRechteEntziehen` (Bestand) |
| `dbo.Person` | `Personen` | nur Lesen unter Sperre (Art, `StillgelegtAm`); beim Entziehen **kein** Schreiben |
| `dbo.BenutzerEreignis` | `Ereignisse` | `AnhaengenAsync` (Bestand) |

### Oberfläche

- **Personenseite** (D0015, nur Superadmin): Zeilenaktion „Anmeldung einrichten“ bei Zuständen 1 und 4; Dialog mit Anmeldename (bei 4 fest, nur angezeigt), Erstpasswort mit „Vorschlag“ und „Kopieren“ (Bestand aus #188), Hinweis „muss beim ersten Anmelden ein eigenes Passwort wählen“. Nach Erfolg: Zeile zeigt „mit Benutzer“, Statuszeile, Fokus auf der Zeile.
- **Benutzerverwaltung** (D0004): Zeilenaktion „Anmeldung entziehen“ bei aktiven Benutzern außer dem Superadmin (erkannt über `istSuperadmin`, #202), Bestätigung mit den Folgen (Sitzungen enden, Keys werden widerrufen, Board-Rechte entfallen, Person bleibt zuständig); Zustand `anmeldung-entzogen` in der Liste mit Zeilenaktionen „Anmeldung einrichten“ und „Löschen“.
- Der Fehlertext von „Benutzer anlegen“ bei `benutzer.kuerzel-vergeben` nennt den Ausweg „Gehört das Kürzel einem abgebildeten Menschen, richte seine Anmeldung auf der Seite Personen ein.“ (Wortlaut beim PO).
- Artboards D0015 und D0004 werden vor dem Bau ergänzt und vom product-owner freigegeben (Ablauf wie #134/#202). Fremder Text nur als Text (X00013); Passwortfelder `autocomplete="new-password"`, nach Erfolg geleert.

### Protokoll

`benutzer.anmeldung-eingerichtet benutzerId=<id> personId=<id> wieder=<bool>`, `benutzer.anmeldung-entzogen benutzerId=<id>`, `benutzer.anmeldung-abgewiesen grund=<kein-recht|ungueltig|unbekannt|agent|stillgelegt|hat-benutzer|keine|entzogen|geloescht|superadmin|anmeldename-vergeben|anmeldename-fest|kein-json|zu-gross>`; nie Anmeldename, Passwort oder Name (Probe „Markenwort im Log“).

### Körpergrenze

Nur `POST …/anmeldung` liest einen Körper — Bestand `Jsonanfrage.HoechstgroesseInByte = 16 KiB`, Ablehnung 413 `anfrage.zu-gross` vor dem Puffern; Grenzprobe fürs Gate: `Content-Length: 16385` und chunked 1 MiB als Superadmin → 413, keine Benutzerzeile, Speicher wächst nicht um die Körpergröße; dieselben Körper als Nicht-Superadmin → 403 ohne Lesen. `DELETE` liest keinen Körper und ignoriert einen mitgesendeten.

## Konsequenzen

**Positiv:**
- „Umwandeln“ verschiebt keine Daten: Zuständigkeiten, Verlauf, Urheberschaft und Kürzel bleiben an denselben Ids; die Abnahme „sieht unter `pk` dieselben Zuständigkeiten“ ist strukturell wahr.
- Zugang bleibt an einer Spalte zu; die bestehenden 39 Prüfungen und ihr Abtasttest decken den Entzug ohne neue Bedingung.
- ADR-0041 bekommt den fehlenden Ausweg für „Kürzel besetzt durch einen abgebildeten Menschen“.

**Negativ / Inkauf zu nehmen:**
- Mechanische Umbenennung `GeloeschtAm` → `ZugangEndeteAm` in 17 Dateien, im Abtasttest (`GeloeschtFilterSqlTests` → `ZugangFilterSqlTests`, Regex und 14 Fall-Texte) und in Tests mit SQL-Text; bei offenen Zweigen mit denselben Texten Konflikte.
- Lesestellen, die Gelöscht und Entzogen unterscheiden: Benutzerliste (`zustand`), Personenliste (`mitBenutzer` = Tor offen), `BenutzerLoeschen`, `Passwortsetzung` (Entzogene: 409 `anmeldung.entzogen` statt `benutzer.geloescht`), #134 (`Benutzerstand`).
- Rückkehrer haben keine Rechte und keine Keys; der Verlauf nennt nur Zahlen und Board-Ids.

**Durchsetzung** (Makro „kein Zugang ohne offenes Tor“, X00003): der umbenannte Abtasttest über alle SQL-Texte über `dbo.Benutzer` (Filter `ZugangEndeteAm IS NULL` oder Ausnahme mit Grund); der Abtasttest der Ereigniswerte (ADR-0049 Festlegung 5) nimmt `benutzer.anmeldung-eingerichtet` und `benutzer.anmeldung-entzogen` in die Liste der Schreibstellen auf; der Abtasttest der Wege (ADR-0042) zählt beide Wege als Instanzwege (nur Sitzung).

**Reihenfolge der Karten:**
1. **#199 zuerst** — Ersteinrichtung (Zustand 1 → 3) braucht **keine** Migration und keine Umbenennung; der Interactor wird so geschnitten, dass #200 die Wiedereinrichtung (4 → 3) als weiteren Ausgang ergänzt.
2. **#200 danach**, und **nach** dem Merge von #134 und #202 (beide ändern SQL-Texte über `dbo.Benutzer`/`dbo.Person`): erste Bubble ist die Migration samt Umbenennung (grün, bevor ein Verhalten dazukommt), dann Entziehen, dann Wiedereinrichtung, Löschen eines Entzogenen, #134-Benutzerstand.
3. Ist #134 bei Bau von #200 noch nicht auf `main`, nimmt #134 beim Rebase `entzogen` in seine `Zustandsregel` auf (Kriterium an #134 über den planer).

## Pre-Mortem

- *Es ist gescheitert, weil* eine Abfrage nach der Umbenennung noch `GeloeschtAm` las. Gegenmittel: der Fehler ist laut (ungültige Spalte); der umbenannte Abtasttest verlangt `ZugangEndeteAm` und findet ≥ 17 Fundstellen (Positivkontrolle); voller Lauf der Integrationstests ist Gate der Umbenennungs-Bubble.
- *…weil* ein Entzogener sich anmelden oder per Key arbeiten konnte. Gegenmittel: ein Tor; Abnahme-Probe der Karte (Sitzung 401, zwei Keys 401, Anmeldung wie unbekannt); deterministische Haken-Probe zwischen Passwortprüfung und Sitzungsanlage gegen Entziehen.
- *…weil* die Wiedereinrichtung alte Keys, Sitzungen oder Rechte belebte. Gegenmittel: Keys bleiben widerrufen (`WiderrufenAm`), Sitzungen und Rechte sind gelöscht; Probe: nach Entziehen → Wiedereinrichten sind alle alten Keys 401, 0 Rechte, die Rechte-Seite der Boards nennt ihn nicht.
- *…weil* zwei Einrichtungen derselben Person zwei Benutzer erzeugten oder eine Einrichtung gegen Stilllegen/Kürzel ändern eine stillgelegte oder falsche Person traf. Gegenmittel: Sperre der Personenzeile **am ersten Lesen** der Transaktion (RCSI), alle Prüfungen danach; `UQ_Benutzer_Person` als Netz; Haken zwischen Prüfung und Schreiben, 20 Wiederholungen, Positivkontrolle ohne Sperre rot.
- *…weil* ein Agent oder der Superadmin umgewandelt wurde. Gegenmittel: Art und `IstSuperadmin` unter der Sperre geprüft; `CK_Benutzer_Superadmin_mit_Zugang`; Kriterium je Fall.
- *…weil* Entziehen und Recht vergeben sich verklemmten. Gegenmittel: Sperrreihenfolge Person → Benutzer → Board → BoardRecht (Recht vergeben sperrt Benutzer vor Board, kein Kreis); Wettlauf 20 × Entziehen gegen 20 × Recht vergeben: 0 × 1205, 0 Rechte für den Entzogenen.
- *…weil* ein beliebiger Angemeldeter eine Person mit dem Namen eines Kollegen anlegte und der Superadmin ihr eine Anmeldung einrichtete. Gegenmittel: die Maske zeigt Kürzel, Name, Art, „angelegt von“ und Zuständigkeiten vor dem Bestätigen; Einrichten ist Superadmin-Entscheidung (Angriffsmatrix-Kandidat, kein Code-Schutz).
- *…weil* Anmeldename oder Passwort in Protokoll, Antwort, Verlauf oder Ereignis stand. Gegenmittel: Markenwort-Test über beide Wege; Ereigniswerte nur Booleans und Zahlen.

## Fragen an den PO (mit Empfehlung; bis zur Antwort gilt die Empfehlung)

1. Beginnt eine Wiedereinrichtung ohne Board-Rechte (Neueinladung nötig)? Empfehlung: ja — Rechte gehören dem Board-Administrator; ruhende, unsichtbare Rechte, die still zurückkehren, wären eine Entscheidung ohne ihn.
2. Darf der Superadmin einen Benutzer mit entzogener Anmeldung noch „löschen“ (endgültig, Person stillgelegt)? Empfehlung: ja — „Löschen“ bleibt der eine endgültige Weg; Entziehen ist umkehrbar.
3. Wird die Erst-Einrichtung nur auf der Seite „Personen“ angeboten (die Benutzerliste kennt keine Personen ohne Benutzer), die Wiedereinrichtung auf beiden Seiten? Empfehlung: ja.
4. Bleibt der Anmeldename bei der Wiedereinrichtung fest? Empfehlung: ja — ein Namenswechsel gäbe den alten Namen frei oder bräuchte ein Register; wer einen anderen Namen will, bekommt eine eigene Anforderung.

## Quellen / Bezüge

- Bausteine: [A00092 Benutzerverwaltung](../Architektur/A00092-benutzerverwaltung.md) (primär), [A00021 Benutzer](../Architektur/A00021-benutzer.md), [A00052 Personen](../Architektur/A00052-personen.md), [A00015 Rechte](../Architektur/A00015-rechte.md), Aspekt [X00003 Authentifizierung und Sitzung](../Architektur/Aspekte/X00003-authentifizierung-und-sitzung.md), [X00007 Transaktionen und Nebenläufigkeit](../Architektur/Aspekte/X00007-transaktionen-und-nebenlaeufigkeit.md)
- ADRs: [ADR-0020](0020-benutzer-anlegen-person-kuerzel-anmeldename-und-erstpasswort.md), [ADR-0031](0031-lesen-ohne-sperren-read-committed-snapshot-vom-laeufer-gesetzt-schreibende-lesezugriffe-behalten-ihre-sperren.md), [ADR-0035](0035-superadmin-passwort-per-befehl-neu-setzen-eingabe-ohne-echo-alle-sitzungen-enden-benutzerereignis-notweg.md), [ADR-0041](0041-person-anlegen-eigener-weg-post-api-personen-fuer-jeden-angemeldeten-person-ohne-benutzer-fuer-agenten-und-abgebildete-menschen-kuerzel-eindeutig-ueber-die-person-obergrenze-1000.md), [ADR-0042](0042-api-key-anlegen-bearer-schluessel-mit-praefix-nur-sha-256-in-der-datenbank-einmalige-anzeige-key-pflege-und-instanzwege-nur-mit-sitzung-eigener-weg-unter-api-wer-keys.md), [ADR-0043](0043-benutzerverwaltung-im-browser-liste-und-suche-getrennt-passwort-neu-setzen-loeschen-als-stilllegen-eigenes-topic-benutzerverwaltung.md), [ADR-0045](0045-vergebenes-passwort-ersetzen-sperre-fuer-jeden-weg-in-der-anmeldepflicht-freigabe-je-weg-403-passwort-wechsel-erforderlich-pflichtseite-statt-dialog-und-gesperrte-keys.md), [ADR-0046](0046-rechte-vergeben-und-entziehen-ein-weg-je-berechtigtem-nur-mit-sitzung-letzter-administrator-unter-der-boardsperre-ereignisse-recht-und-strom-endet-sofort-eigenes-artboard-d0009.md), [ADR-0049](0049-verweise-per-primaerschluessel-zustaendige-per-person-id-anwendung-mit-surrogat-id-ereignisse-neu-per-id-altform-bleibt-schemaregel-als-architekturtest.md)
- Code: `Source/KanbanE.BL/Benutzerverwaltung/Loeschen/BenutzerLoeschen.cs`, `Source/KanbanE.BL/Benutzer/BenutzerRepository.Stilllegung.cs`, `Source/KanbanE.BL/Benutzer/Keys/ApiKeyRepository.cs:10–15`, `Source/KanbanE.BL.Tests/Architektur/GeloeschtFilterSqlTests.cs`, `Source/KanbanE.BL/Migrationen/0002_benutzer_und_sitzung.sql`, `0004_person.sql`, `0008_benutzer_ereignis.sql`, `0016_benutzer_geloescht_person_stillgelegt.sql`
- Zweige: `karte/134` (R00054 Person stilllegen und zurückholen), `karte/202` (R00052 Kürzel ändern mit Folgenwarnung)
- Domäne: D00040 Person, D00042 Benutzer, D00014 Anmeldename, D00018 Agent, D00008 Superadmin
