# ADR-0020: Benutzer anlegen — Person als eigene Tabelle, Kürzel eindeutig und unveränderlich, Anmeldename mit enger Form, Erstpasswort mit Pflicht zum Ersetzen

**Status**: Akzeptiert
**Datum**: 2026-11-28
**Entscheider**: Claude (autonom, architekt, Auftrag Betreiber, Karte #19)
**Kontext-Anforderung**: — (WBS I0019 Benutzer anlegen; Vision Leitplanken 6, 7, 12, 15; Auftrag Abschnitte Anmeldung → Benutzer, Superadmin, Personen)
**Erprobt durch**: zwei Proben gegen die lokale SQL-Server-Instanz, Wegwerf-Datenbanken `kanbanE_Test_arch19_*` (gelöscht), Skripte unter `gemeinsam/scratchpad/arch-19/` der Factory-Ablage; Ergebnisse im Abschnitt „Erprobt“

## Kontext

I0019 legt den ersten Benutzer neben dem Superadmin an und entscheidet damit vier Dinge, auf die spätere Karten bauen: wo die **Person** eines Benutzers lebt (I0133 Person anlegen, I0134 stilllegen, I0094 Zuständige, I0032 Wer-Kopf, I0021 Benutzer löschen), wie **Kürzel** und **Anmeldename** eindeutig und stabil sind, wer das darf, und was beim **vergebenen Passwort** gilt (I0017 verlangt das Ersetzen, I0020 setzt neu). Belege:

- Kriterium: Der angemeldete Superadmin legt „jb“ (Kürzel `jb`, Name „Jonas Bauer“, Passwort) an; danach kann sich `jb` anmelden, eine Person `jb` der Art Mensch besteht, ein zweiter Benutzer mit gleichem Anmeldenamen **oder** Kürzel bekommt 409, jeder andere Benutzer 403 (WBS I0019).
- Auftrag: „Jeder Benutzer ist zugleich eine Person der Art Mensch“; Personen gelten für die ganze Instanz, haben Kürzel, Name, Art (`human`/`agent`), werden stillgelegt, nie entfernt; „Ein vom Superadmin vergebenes Passwort muss der Benutzer bei der nächsten Anmeldung ändern“; nur der Superadmin pflegt Benutzer.
- Bestand: `dbo.Benutzer` trägt `Kuerzel NVARCHAR(8)` und `Name` ohne Eindeutigkeit des Kürzels, `UQ_Benutzer_Anmeldename`, `MussPasswortAendern` (wird heute nur geschrieben, nie gelesen); der Superadmin hat Anmeldename `superadmin`, Kürzel `sa`, Name `Superadmin` (`Superadmin.cs`). Datenbank-Kollation `Latin1_General_100_CI_AS_SC_UTF8` ([ADR-0002](0002-datenzugriff-und-migrationen.md)).
- ADR-0016 (Karte #94) prüft Zuständige gegen `Benutzer.Kuerzel` als Zwischenform und kündigt den Wechsel auf `Person` mit I0019/I0133 an; dazu die Frage, ob das Kürzel unveränderlich ist (Empfehlung ja). [ADR-0013](0013-boards-schluessel-nummernkreis-rechte-und-anlegen.md) Punkt 5: die handelnde Person kommt mit dem Topic der Personen. [ADR-0014](0014-historie-als-anhaengende-ereignisse-neben-dem-zustand.md) führt `PersonId` in den Ereignissen.
- [ADR-0010](0010-superadmin-einrichtung-passwort-und-sitzung.md) und [ADR-0012](0012-anmelden-und-abmelden.md): PBKDF2 mit 210 000 Runden (≈ 166 ms je Hash), Passwortregel 12–128 Zeichen; ADR-0018: Fehlercodes `passwort.zu-kurz`/`passwort.zu-lang`, Regel **vor** jedem Hash; Anmeldepflicht als Vorgabe unter `/api/`, Reihenfolge 401 vor 403 vor 409 ([X00002](../Architektur/Aspekte/X00002-benutzerrechte.md)).
- Gelerntes „Body-Grenze vor dem Bau“, „Identität durch das Speicherformat rundlaufen lassen“ (Eindeutigkeit an die Tür, 400), „Regel in zwei Sprachen — Grenzwerte abgleichen“, „Benutzereingaben im Log nur als Länge oder Kennung“.
- Lastprofil: API p95 < 300 ms; das Anlegen ist selten (nur der Superadmin, von Hand) — der eine Hash dominiert die Zeit, kein Durchsatzziel.

Qualitätsszenarien, die den Schnitt treiben:

1. **Integrität unter Wettlauf** — 20 gleichzeitige Anlegeaufrufe mit gleichem Kürzel oder gleichem Anmeldenamen ergeben genau einen Benutzer und eine Person, 19 mal 409 mit dem richtigen Code, keine Verklemmung, keine Person ohne Benutzer.
2. **Identitätsstabilität** — Ein Kürzel, das einmal vergeben ist, bezeichnet bis ans Ende dieselbe Person: kein Weg, keine Migration und kein SQL-Update ändert es unbemerkt; Zuständigkeiten, Historie und Filter (`@jb`) bleiben lesbar.
3. **Sicherheit** — Kein Passwort in Antwort, Protokoll oder Fehler; ein Nicht-Superadmin bekommt 403, **bevor** der Körper gelesen oder ein Hash gerechnet wird; ein vergebenes Passwort ist nur bis zur ersten Anmeldung brauchbar (Durchsetzung I0017).
4. **Verwechslungssicherheit** — Zwei Anmeldenamen, die der Kollation als gleich gelten, sind für Mensch und Datenbank dasselbe: die Menge der zulässigen Zeichen lässt keine Zeichen zu, die die Kollation heimlich gleichsetzt.

## Optionen

### Entscheidung 1: Wo lebt die Person eines Benutzers?

**A: Person als Sicht (`VIEW dbo.Person` über `Benutzer`), Agenten später als zweite Tabelle.** Stärke: keine Migration jetzt, `Kuerzel`/`Name` bleiben, wo sie sind. Schwäche: Eindeutigkeit des Kürzels über zwei Tabellen (Benutzer und Agenten) lässt sich nicht mit einem Schlüssel erzwingen; I0133 müsste die Sicht in eine Tabelle umbauen — dieselbe Migration, nur später und mit mehr Code, der `Benutzer.Kuerzel` kennt.
**B: Eigene Tabelle `dbo.Person (Id, Kuerzel UNIQUE, Name, Art, …)`; `Benutzer.PersonId` (Pflicht, eindeutig) verweist darauf; `Kuerzel` und `Name` wandern aus `Benutzer` in `Person`.** Stärke: genau ein Ort je Tatsache; das Kürzel ist über Menschen und Agenten mit **einem** `UNIQUE` eindeutig; I0133, I0134, I0094 und die Ereignisse (`PersonId`) bauen auf die Zielgestalt. Schwäche: Migration mit Umzug der Spalten; alles, was heute `Benutzer.Kuerzel` liest (Test-Anlage, Repository-Einfügung, ADR-0016 der Karte #94), braucht eine Verbindung auf `Person`.
**C: Expand/Contract — Person-Tabelle anlegen, `Benutzer.Kuerzel`/`Name` vorerst behalten und doppelt schreiben, später entfernen.** Stärke: Karten, die heute `Benutzer.Kuerzel` lesen, laufen unverändert weiter. Schwäche: zwei Quellen für dieselbe Tatsache bis zur zweiten Migration (ein Test muss ihre Gleichheit halten); vor einer Auslieferung an Nutzer gibt es keinen Bestand, den das schützen müsste.
**D: Die Person-Tabelle erst mit I0133; I0019 prüft nur die Eindeutigkeit auf `Benutzer` (`UNIQUE (Kuerzel)`).** Stärke: kleinster Schritt. Schwäche: das Kriterium „eine Person `jb` der Art Mensch besteht“ wäre nur eine Behauptung, die Zuständigkeiten aus #94 hängen weiter an einer Zwischenform, und die Eindeutigkeit müsste mit I0133 über zwei Tabellen neu gebaut werden.

### Entscheidung 2: Form und Eindeutigkeit von Kürzel und Anmeldename; Unveränderlichkeit des Kürzels

**Kürzel.**
**A: 1–8 Kleinbuchstaben oder Ziffern (`^[a-z0-9]{1,8}$`), eindeutig durch `UNIQUE`, abgesichert durch `CHECK` mit Binärkollation.** Stärke: dieselbe Regel wie I0133 („`Entwickler1` bekommt 400“); ein Zeichenvorrat ohne Sonderfälle; der `CHECK` fängt, was die Anwendung vergisst. Schwäche: keine Bindestriche, keine Umlaute; Kürzel wie `m.s` sind nicht möglich.
**B: Beliebiger Text bis 8 Zeichen, nur Eindeutigkeit.** Stärke: freier. Schwäche: Filter `@kürzel` und Schnelleingabe (`@mi class:bug …`) brauchen ein Ende des Kürzels; Leerzeichen und Satzzeichen machen das mehrdeutig.
**C: Kürzel aus dem Anmeldenamen ableiten.** Stärke: eine Eingabe weniger. Schwäche: widerspricht F07 (Anmeldename und Kürzel getrennt) und dem Kriterium, das beide nennt.

**Anmeldename.**
**D: Gleiche Form wie das Kürzel (1–8).** Stärke: eine Regel. Schwäche: Anmeldename und Kürzel würden praktisch dasselbe; `superadmin` (10 Zeichen) wäre selbst ungültig.
**E: Frei, 1–64 Zeichen ohne Steuerzeichen und Leerraum, Vergleich nach Kollation.** Stärke: Umlaute, Bindestriche, E-Mail-ähnliche Namen. Schwäche: die Kollation setzt `ß` = `ss` (Probe) und ähnliche Zeichen gleich — „Strauß“ und „Strauss“ wären **ein** Name, und die 409-Meldung wäre für den Menschen nicht zu verstehen; Normalisierungsformen (zusammengesetzt/zerlegt) vergrößern das.
**F: ASCII-Buchstaben, Ziffern, `.`, `_`, `-`, 1–64 Zeichen, Anfang und Ende ein Buchstabe oder eine Ziffer; Vergleich ohne Unterscheidung von Groß- und Kleinschreibung (Kollation, wie [D00014](../Domaenenwissen/D00014-anmeldename.md)).** Stärke: die Kollation kann nichts heimlich gleichsetzen außer Groß/Klein, was dem Menschen einleuchtet; `superadmin` und `jb` gültig; kein Rundlaufproblem. Schwäche: ein Mensch mit Umlaut im Namen tippt `mueller`; das ist eine Anmeldekennung, kein Anzeigename (der steht in `Name`).

**Kürzel unveränderlich — wodurch?**
**G: Nur Konvention** (kein Weg zum Ändern gebaut). Stärke: nichts zu bauen. Schwäche: ein Skript, eine Migration oder ein späteres „Person bearbeiten“ ändert es unbemerkt.
**H: Trigger `AFTER UPDATE` auf `Person`, der jede Änderung von `Kuerzel` (auch der Schreibweise) mit Fehler 51000 `person.kuerzel-fest` abweist.** Stärke: hält auch gegen Wartungsskripte; dasselbe Muster wie die anhängenden Tabellen ([ADR-0014](0014-historie-als-anhaengende-ereignisse-neben-dem-zustand.md)). Schwäche: eine bewusste Umbenennung (Notfall) braucht `DISABLE TRIGGER` — eine sichtbare Handlung, gewollt.
**I: Kürzel als Primärschlüssel von `Person`, alle Verweise per Fremdschlüssel auf das Kürzel.** Stärke: ändern scheitert an verweisenden Zeilen. Schwäche: ein noch unverwendetes Kürzel ließe sich ändern; alle Verweisspalten tragen `NVARCHAR(8)` statt `INT`; widerspricht `PersonId INT` in ADR-0014.

### Entscheidung 3: Weg, Form der Anfrage und Reihenfolge der Abweisungen

**A: `POST /api/benutzer` mit `{anmeldename, kuerzel, name, passwort}`; Antwort 201 mit `{anmeldename, kuerzel, name, art: "human"}`, kein `Location`.** Stärke: der Benutzer ist die Ressource; I0020 (Passwort neu setzen) und I0021 (Löschen) hängen sich als `…/benutzer/{kuerzel}/…` an; die Oberfläche (Dialog Benutzer) ruft denselben Weg. Schwäche: kein `Location`, bis ein Lesen existiert (eine tote Adresse ist schlechter als keine, wie ADR-0016).
**B: `POST /api/personen` mit optionalem `anmeldename` und `passwort`.** Stärke: ein Weg für Menschen und Agenten (I0133). Schwäche: zwei Rechtefragen auf einer Adresse (Agent: jeder Benutzer; Mensch mit Anmeldung: nur Superadmin) und ein Körper, dessen Pflichtfelder von der Art abhängen — ein Fehler in der Verzweigung gäbe jedem Benutzer das Anlegen von Konten.
**C: `PUT /api/benutzer/{anmeldename}`** (idempotent, Name im Pfad). Stärke: Wiederholen schadet nicht. Schwäche: ein zweites Anlegen mit gleichem Namen wäre kein 409 mehr, das Kriterium verlangt es; der Anmeldename stünde im Pfad und damit in Zugriffsprotokollen anderer Systeme.

Reihenfolge der Abweisungen (alle Varianten): 401 (Anmeldepflicht) → 403 → 415 → 413 → 400 → 409. Das Recht kommt **vor** dem Lesen des Körpers: ein Nicht-Superadmin kostet weder Puffer noch Hash.

### Entscheidung 4: Wer entscheidet „Benutzer verwalten“?

**A: Die Integration prüft selbst `benutzer.IstSuperadmin`.** Stärke: eine Zeile. Schwäche: streut die Regel; I0020, I0021 und alles Instanzweite wiederholen sie (X00002: eine Stelle).
**B: [A00015 Rechte](../Architektur/A00015-rechte.md) (`Boards/Rechte`) bekommt `DarfBenutzerVerwalten`.** Stärke: alle Rechtefragen an einem Ort. Schwäche: `Rechte` liegt im Topic `Boards` und hängt vom Benutzertyp ab; `Benutzer` würde `Boards` rufen — ein Zyklus.
**C: Eine reine Regel `Instanzrecht.DarfBenutzerVerwalten(benutzer)` im Topic `Benutzer`; `Rechte` ruft für „Superadmin darf alles“ dieselbe Quelle (`IstSuperadmin`) und bleibt dort die einzige Stelle für Board-Rechte.** Stärke: kein Zyklus; Instanzrechte (Benutzer, Register, Ablageordner, boardübergreifende Nummernkreise) bekommen **einen** Ort, an dem der Superadmin definiert ist. Schwäche: zwei Orte heißen „Rechte“ — Board-Rechte und Instanzrechte; das Modell muss die Grenze nennen.

### Entscheidung 5: Das vergebene Passwort

**A: `MussPasswortAendern = 1` immer beim Anlegen; I0017 erzwingt es bei der Anmeldung.** Stärke: die Regel des Auftrags gilt ab dem ersten Tag; der Superadmin kennt danach ein Passwort, das nicht mehr gilt. Schwäche: bis I0017 gebaut ist, bleibt das Passwort gültig (die Anmeldung liest die Spalte nicht) — Kriterium von I0019 bleibt trotzdem erfüllt.
**B: Ein Feld `mussAendern` im Körper (Vorgabe true).** Stärke: der Superadmin kann es auslassen. Schwäche: eine Möglichkeit, die der Auftrag nicht vorsieht; Weg zu einem dauerhaft geteilten Passwort.
**C: Der Server erzeugt das Passwort und gibt es einmal zurück.** Stärke: nie ein schwaches Passwort. Schwäche: das Kriterium nennt ein vom Superadmin gewähltes Passwort („mit Passwort anlegt“); das Klartextpasswort stünde in einer Antwort, ein Verstoß gegen „Passwort in keiner Antwort“.

### Entscheidung 6: Wie wird die Eindeutigkeit durchgesetzt?

**A: Zuerst lesen (`EXISTS`), dann einfügen.** Stärke: lesbare Fehlerlage. Schwäche: Prüfen-dann-Handeln — zwei gleichzeitige Aufrufe passieren beide die Prüfung; die Datenbank muss ohnehin das letzte Wort haben.
**B: Einfügen und die Verletzung des benannten `UNIQUE` auswerten (Person zuerst, dann Benutzer, eine Transaktion).** Stärke: nur ein Pfad, immer richtig, auch im Wettlauf; der Fehlertext nennt den Schlüssel. Schwäche: Zuordnung über den Namen des Schlüssels im Fehlertext (Zeichenkette); ein unbekannter Name darf nie als „vergeben“ gelten.
**C: `INSERT … SELECT … WHERE NOT EXISTS` unter `HOLDLOCK`.** Stärke: kein Ausnahmepfad. Schwäche: Bereichssperren verklemmen unter Last (ADR-0016, Probe zu Variante A der Plätze); die Datenbank-Eindeutigkeit bräuchte man trotzdem.

## Entscheidung

**Gewählt: 1 B, 2 A + F + H, 3 A, 4 C, 5 A, 6 B.**

1. **Person als eigene Tabelle.** `dbo.Person (Id INT IDENTITY, Kuerzel NVARCHAR(8), Name NVARCHAR(200), Art TINYINT 1 = Mensch / 2 = Agent, AngelegtAm, AngelegtVonBenutzerId INT NULL)` mit `UQ_Person_Kuerzel`, `CK_Person_Art`, `CK_Person_Kuerzel`. `dbo.Benutzer` bekommt `PersonId INT NOT NULL` (Fremdschlüssel, `UQ_Benutzer_Person`: eine Person gehört höchstens einem Benutzer) und `AngelegtVonBenutzerId INT NULL`; **`Benutzer.Kuerzel` und `Benutzer.Name` entfallen** (eine Quelle). Die Migration (nächste freie Nummer beim Bau) legt für den vorhandenen Superadmin die Person `sa` / „Superadmin“ / Mensch an und verknüpft sie; `Einrichtung` (`LegeSuperadminMitSitzungAn`) legt sie von jetzt an in seiner Transaktion mit an. **Der Superadmin ist damit eine Person der Art Mensch** (Antwort auf die offene Frage in A00021). `AngelegtVonBenutzerId` ist beim Superadmin und seiner Person `NULL` (Einrichtung, kein handelnder Benutzer). Die Datenhoheit: nur das neue Topic `Personen` schreibt in `dbo.Person`; `Benutzer` ruft `Personen.Anlegen(tx, …)` in der eigenen Transaktion und schreibt nie selbst in die Tabelle. `Personen` kennt `Benutzer` nicht (keine Rückrichtung, kein Zyklus); die Spalte `AngelegtVonBenutzerId` ist eine bloße Zahl mit Fremdschlüssel, kein Aufruf.
   Die API nennt `art` als `human`/`agent` (Auftrag); die Zahl bleibt in der Datenbank.
2. **Formen und Eindeutigkeit.**
   - **Kürzel:** `^[a-z0-9]{1,8}$`, Prüfung in der Anwendung (`kuerzel.ungueltig`, 400) **und** als `CHECK (LEN(Kuerzel) > 0 AND Kuerzel COLLATE Latin1_General_BIN2 NOT LIKE '%[^a-z0-9]%')` — die Binärkollation ist nötig, weil unter der Kollation der Datenbank `[a-z]` auch Großbuchstaben trifft (Probe). Eindeutig über `UQ_Person_Kuerzel` (ohne Unterscheidung von Groß- und Kleinschreibung durch die Kollation, durch die Form ohnehin klein). Das Kürzel ist **unveränderlich**: Trigger `TR_Person_KuerzelFest` (`AFTER UPDATE`, Vergleich in `BIN2`) wirft 51000 `person.kuerzel-fest`; Änderungen anderer Spalten bleiben möglich (Probe). Es gibt keinen Weg, der es ändert; eine Umbenennung bräuchte eine neue ADR.
   - **Anmeldename:** `^[A-Za-z0-9]([A-Za-z0-9._-]{0,62}[A-Za-z0-9])?$` (1–64 Zeichen), Fehler `anmeldename.ungueltig` (400). Eindeutig über den bestehenden `UQ_Benutzer_Anmeldename` ohne Unterscheidung von Groß- und Kleinschreibung. Der Anmeldename ist in dieser Version nicht änderbar (kein Weg gebaut; eine Änderung bräuchte eine eigene Karte, die Sitzungen und Protokolle bedenkt).
   - **Name** (Anzeigename): am Rand von Leerraum befreit, danach 1–200 UTF-16-Einheiten, ohne Steuerzeichen (`name.ungueltig`). Die Länge zählt in UTF-16-Einheiten, damit sie mit `NVARCHAR(200)` übereinstimmt und die Datenbank nie abschneidet oder 2628 meldet; die Passwortregel zählt weiter in Codepunkten (A00021) — verschiedene Felder, je eigener Maßstab, im Test festgehalten.
   - **Passwort:** die Regel aus A00021 auf `passwort` **vor** dem Hash (`passwort.zu-kurz`, `passwort.zu-lang`).
3. **Weg.** `POST /api/benutzer`, JSON `{anmeldename, kuerzel, name, passwort}` (alle Pflicht, alle Text), Antwort `201 {anmeldename, kuerzel, name, art: "human"}`; **kein** Hash, kein Passwort, keine Id, kein `Location` (bis ein Lesen existiert). Abweisungen:

   | Status | Code | Wann |
   |---|---|---|
   | 401 | `anmeldung.erforderlich` | keine Sitzung (Vorgabe) |
   | 403 | `recht.fehlt` | angemeldet, aber nicht Superadmin — **ohne** den Körper zu lesen |
   | 415 | `anfrage.kein-json` | Inhaltstyp nicht JSON/UTF-8 |
   | 413 | `anfrage.zu-gross` | Körper über 16 KiB (Punkt 8) |
   | 400 | `anfrage.ungueltig` | kein JSON-Objekt, Feld fehlt oder ist kein Text |
   | 400 | `anmeldename.ungueltig`, `kuerzel.ungueltig`, `name.ungueltig`, `passwort.zu-kurz`, `passwort.zu-lang` | Form verletzt; Feldreihenfolge Anmeldename, Kürzel, Name, Passwort; je Anfrage der **erste** Fehler |
   | 409 | `benutzer.kuerzel-vergeben`, `benutzer.anmeldename-vergeben` | Schlüssel vergeben; sind beide vergeben, kommt `kuerzel` (Person wird zuerst eingefügt) |

   Die Anmeldepflicht der Vorgabe (ADR-0012) greift ohne Kennzeichnung; der Weg ist nicht anonym. Die Herkunftsprüfung für schreibende Anfragen gilt unverändert.
4. **Instanzrecht.** Neue reine Regel `Benutzer/Instanzrecht.DarfBenutzerVerwalten(AngemeldeterBenutzer)` → `IstSuperadmin`. Die Integration `BenutzerAnlegen` ruft sie als **erste** Handlung und liefert `KeinRecht`, bevor irgendetwas anderes geschieht; der Endpunkt ruft dafür **vor** dem Lesen des Körpers eine Vorprüfung derselben Regel (der Endpunkt prüft das Recht nicht selbst, er stellt die Frage an die Regel, damit die Reihenfolge 403 vor Körper gilt). A00015 verweist für instanzweite Rechte auf dieses Muster; die Board-Rechte bleiben dort.
5. **Erstpasswort.** Beim Anlegen steht `MussPasswortAendern = 1`; die Anmeldung wird dadurch **nicht** verändert (das erzwingt I0017). Der Weg setzt die Spalte nie auf 0; der Superadmin selbst bleibt bei 0 (Bestand).
6. **Ablauf der Integration `BenutzerAnlegen`** in dieser Reihenfolge, ohne Wiederholungsschleife: (1) Instanzrecht → `KeinRecht`; (2) Formregeln der vier Felder (reine Operationen, ein Test je Regel) → `Ungueltig(feld, code)`; (3) **ein** Hash (`Passworthash`, außerhalb der Transaktion — der Hash hält keine Sperre); (4) `InTransaktionAsync`: `Personen.Anlegen(tx, kuerzel, name, Mensch, vonBenutzerId)` → `INSERT dbo.Person … OUTPUT inserted.Id`, dann `INSERT dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin = 0, MussPasswortAendern = 1, AngelegtAm, AngelegtVonBenutzerId)`; (5) eine Verletzung 2627 oder 2601 wird über den **Namen des Schlüssels** im Fehlertext zugeordnet (`UQ_Person_Kuerzel` → `KuerzelVergeben`, `UQ_Benutzer_Anmeldename` → `AnmeldenameVergeben`); **jeder andere** Name, jede andere Fehlernummer ist ein echter Fehler (Ausnahme, 500, Protokoll), nie ein stilles 409. Die Transaktion rollt bei jeder Ausnahme zurück: weder Person noch Benutzer bleiben. Rückgabe ein Ergebnis `Angelegt | KeinRecht | Ungueltig | KuerzelVergeben | AnmeldenameVergeben`, keine Ausnahme über die Grenze. Zeit (`AngelegtAm`) über den Provider.
7. **Datenhoheit.**

   | Bestand | schreibt allein | Aufruf anderer |
   |---|---|---|
   | `dbo.Person` | `Personen` (`Anlegen`) | `Benutzer` ruft in seiner Transaktion |
   | `dbo.Benutzer`, `dbo.Sitzung` | `Benutzer` | liest `Person` nie selbst; fragt `Personen` nach Kürzel und Name (Lesefrage) |
   | Kürzel einer Person für Zuständige (#94), Wer-Kopf (I0032), Ereignisse (`PersonId`) | — | lesen über `Personen` bzw. `PersonId`; kein Topic liest `Benutzer.Kuerzel` (die Spalte gibt es nicht mehr) |

   `AngemeldeterBenutzer` wird zu `(Id, Anmeldename, Kuerzel, IstSuperadmin)`; `Sitzung.Aufloesen` liest `Kuerzel` über die Verbindung zur Person (ein Join in der vorhandenen Abfrage, kein zweiter Weg). `Id` und `Kuerzel` verlangen auch I0049 und die Karte #94; **eine** Änderung am Datensatz genügt, wer sie als zweiter braucht, übernimmt sie.
8. **Körpergrenze** (Gelerntes „Body-Grenze vor dem Bau“). Der Weg liest einen Anfragekörper, nur für den Superadmin (403 vorher). Wirksame Grenze: der **Bestand** `Jsonanfrage.HoechstgroesseInByte = 16 KiB` (`Source/KanbanE.Web/Jsonanfrage.cs`, gesetzt vor dem Puffern über `IHttpMaxRequestBodySizeFeature` und am `Content-Length`-Kopf); ein legaler Körper hat unter 1 KiB (vier Felder: 64 + 8 + 200 + 128 Zeichen). Erwartung: `413 {fehler: "anfrage.zu-gross"}`, wie `POST /api/sitzung`. Grenzprobe fürs Gate: `Content-Length: 16385` und ein chunked-Körper von 1 MiB, beide als Superadmin gegen `POST /api/benutzer` → 413, Prozessspeicher wächst nicht um die Körpergröße, kein Benutzer entsteht; ein Körper knapp unter der Grenze (nicht der Form nach gültig) → 400, nicht 413; **als anderer Benutzer** dieselben Körper → 403 ohne Lesen. Der Weg verwendet nur `Jsonanfrage.LiesBegrenztAsync`, kein eigenes Lesen.
9. **Protokoll und Historie.** Protokoll: `benutzer.angelegt kuerzel=<kuerzel>` (Kennung, nicht Name, nicht Passwort) und `benutzer.anlegen-abgewiesen grund=<kein-recht|kein-json|zu-gross|ungueltig|kuerzel-vergeben|anmeldename-vergeben>`; nie ein Anmeldename im Wortlaut bei Fehlern, nie das Passwort (Probe „Markenwort im Log“). **Historie:** die Audit-Spalten (`AngelegtAm`, `AngelegtVonBenutzerId`) sind der Nachweis; ein Ereignis im Ereignisstrom gibt es nicht, weil `AufgabeEreignis`/`BoardEreignis` an Aufgaben und Boards hängen und der Strom nach Board-Rechten filtert (ADR-0007) — für Benutzer gibt es keinen sichtbaren Empfängerkreis. Wollte der Betreiber später ein Benutzer-Protokoll, ist es eine eigene anhängende Tabelle nach dem Muster von ADR-0014, nicht eine Umdeutung der Board-Ereignisse.
10. **Mengengerüst und Indizes.** `Person` und `Benutzer`: einige zehn bis wenige hundert Zeilen (Lastprofil: Personen mit Agenten ≤ 300 bei der Zuständigenauswahl, I0106); `UQ_Person_Kuerzel` ist zugleich der Index für „Person nach Kürzel“; die Suche nach Name (I0106) bekommt ihren Index mit ihrer Karte. Kein Zusatzindex jetzt.

Bewusst in Kauf genommen:
- **Die Migration verschiebt Spalten.** Wer heute `Benutzer.Kuerzel`/`Name` liest oder einfügt (Test-Anlage in `KanbanE.AcceptanceTests`, drei Integrationstests, `LegeSuperadminMitSitzungAn`, die Prüfung der Zuständigen in #94), muss mit. Vor Auslieferung gibt es keinen Bestand zu schonen; der Umbau ist mechanisch und ein Test (Migration auf Stand 0002 mit Superadmin-Zeile) hält ihn fest.
- **Das Passwort bleibt bis I0017 über die erste Anmeldung hinaus gültig.** Die Spalte ist gesetzt, die Durchsetzung fehlt; keine Karte, die I0019 ohne I0017 ausliefert, darf behaupten, das vergebene Passwort sei „einmalig“.
- **Der Anmeldename lässt keine Umlaute zu.** `mueller` statt `müller`; der Anzeigename trägt den richtigen.
- **Der Trigger macht jede Kürzel-Korrektur zu einer bewussten Handlung** (`DISABLE TRIGGER`), auch bei einem Tippfehler des Superadmins: in der Oberfläche wird das Kürzel vor dem Absenden angezeigt (Frage unten).
- **Die Zuordnung der Verletzung über den Schlüsselnamen** hängt am Fehlertext; ein Test über das Schema stellt sicher, dass die Namen existieren, ein Test über den Weg, dass beide 409 entstehen.

## Erprobt

Zwei Läufe gegen die lokale SQL-Server-Instanz (Docker `mssql-lokal`), Wegwerf-Datenbanken mit der Kollation aus ADR-0002, danach gelöscht; Skripte `probe.sh` und `probe2.sh` in der Factory-Ablage `gemeinsam/scratchpad/arch-19/`; Größenordnung auf der Entwicklungsinstanz bei Rechnerlast ≈ 2, kein Gate.

| Frage | Ergebnis |
|---|---|
| `Person` + `Benutzer`, Kürzel `SA` gegen `sa` | `2627` auf `UQ_Person_Kuerzel`, Fehlertext nennt den Schlüssel und den Wert |
| Anmeldename `JB` gegen `jb` | verletzt `UQ_Benutzer_Anmeldename` (Kollation ohne Groß/Klein) |
| 20 gleichzeitige Anlegeaufrufe, gleiches Kürzel `c1`, verschiedene Anmeldenamen | 1 × Erfolg, 19 × `2627`; keine Verklemmung (`1205` kam nicht vor) |
| 20 gleichzeitige, gleicher Anmeldename, verschiedene Kürzel | 1 × Erfolg, 19 × `2627`; **keine Person ohne Benutzer**, Zahlen stimmen (mit `XACT_ABORT`) |
| Ohne `XACT_ABORT` und ohne Rollback | die Person des gescheiterten Aufrufs **bleibt** (Waise) — das Zurückrollen ist Pflicht der Integration (`InTransaktionAsync` rollt bei Ausnahme), kein Verhalten der Datenbank |
| Trigger `TR_Person_KuerzelFest` | `UPDATE … SET Name` ok; `SET Kuerzel = Kuerzel` ok; `SET Kuerzel = N'jb2'` und `SET Kuerzel = N'JB'` → 51000 `person.kuerzel-fest` |
| `CK_Person_Kuerzel` | `JB`, `j b`, `jb!`, `ä1` → 547; neun Zeichen → 2628 (Länge, vor dem `CHECK`); `jb1` ok |
| Kollation | `ß` = `ss` **gleich**; `ä` = `a` und `ı` = `i` verschieden (Latin1_General_100_CI_AS_SC_UTF8) |
| Migration auf Stand 0002 mit Superadmin-Zeile | in einer Transaktion ohne `GO`: Person `sa` entsteht, `PersonId` gesetzt, `Kuerzel`/`Name` entfernt; `ALTER … ADD` und `UPDATE` auf die neue Spalte nur über `EXEC(N'…')` (sonst Übersetzungsfehler in derselben Charge), ebenso `CREATE TRIGGER` |

- **Grenzen der Probe:** `sqlcmd`, keine HTTP-Schicht, keine Hash-Zeit; die Abnahme ist der Zählertest unten, nicht die Wanduhr. Die Zuordnung per Schlüsselname in .NET (`SqlException.Message`) wurde nicht gemessen, der Text steht aber in der Probe.

## Konsequenzen

**Positiv:**
- Eine Person, eine Tabelle, ein Eindeutigkeitsschlüssel — I0133 (Agenten, abgebildete Menschen), I0134 (Stilllegen) und #94 (Zuständige) bauen auf die Zielgestalt, ohne dass Eindeutigkeit über Tabellen erzwungen werden muss.
- Unveränderlichkeit des Kürzels hält gegen Skripte und gegen eine spätere „Person bearbeiten“-Karte, die es übersieht.
- Das Anlegen ist eine Transaktion von oben nach unten; die Datenbank hat das letzte Wort; ein Hash (166 ms) außerhalb der Sperre; kein Nicht-Superadmin kostet einen Hash.
- Anmeldename ohne Zeichen, die die Kollation heimlich gleichsetzt.

**Negativ / Inkauf zu nehmen:** siehe oben.

**Durchsetzung (Makro):**
- Integrationstest gegen SQL Server: 20 parallele `BenutzerAnlegen` mit gleichem Kürzel (verschiedene Anmeldenamen) und 20 mit gleichem Anmeldenamen (verschiedene Kürzel) → je genau 1 `Angelegt`, 19 passende Ergebnisse, **keine Ausnahme**, `COUNT(Person)` = `COUNT(Benutzer)` + Personen ohne Benutzer aus der Testumgebung (Superadmin eingeschlossen), keine Person ohne Benutzer. Positivkontrolle: derselbe Lauf mit verschiedenen Schlüsseln liefert 20 × `Angelegt`. Der Test muss rot werden können (Mutant: Rollback entfernt → Waise).
- Test je Abweisung über den echten Weg (Acceptance, API): `401` ohne Sitzung, `403` für `mi` (kein Superadmin), `415`, `413`, `400` je Feld und Grenze (Kürzel 8/9 Zeichen, `JB`, `j b`, `ä1`; Anmeldename 1/64/65 Zeichen, mit Umlaut, mit Leerzeichen, Anfang `.`; Name leer, 200/201 UTF-16-Einheiten **auch** mit zwei Zeichen außerhalb der Basisebene; Passwort 11/12/128/129 Codepunkte), `409` je Schlüssel und beide zugleich (Antwort `kuerzel`).
- **Reihenfolge 403 vor Körper**: als `mi` einen Körper von 1 MiB (chunked) an `POST /api/benutzer` → 403, ohne dass der Körper gepuffert wird; Zähler am einzigen Lesepunkt `Jsonanfrage.LiesBegrenztAsync` = 0 (gleiche Form wie die Zählertests der Grenzen, `gemeinsam/gelerntes.md`).
- **Ein Hash je Anlegen**: Zähler am Passwortverfahren = 1 bei `Angelegt`, = 1 bei 409, = 0 bei 400/401/403/413/415.
- **Kriterium über die Oberfläche der Tür**: nach dem Anlegen meldet sich `jb` mit dem vergebenen Passwort an (200), `GET /api/wer` nennt `jb`; die Person `jb` mit Art Mensch steht in der Testumgebung (Zählung `Person` mit Kürzel `jb`, Art 1).
- **Kein Geheimnis**: Marke als Passwort, Anmeldename und Name → steht in keiner Antwort (außer `anmeldename` und `name` der 201-Antwort), in keiner Protokollzeile; Antwort enthält kein Feld `passwort`/`hash`.
- **Trigger-Probe** als Integrationstest: `UPDATE dbo.Person SET Kuerzel = …` scheitert mit 51000, `SET Name = …` nicht; **Migrationstest**: Stand 0002 mit Superadmin-Zeile → danach Person `sa` (Mensch), `Benutzer.PersonId` gesetzt, Spalten `Kuerzel`/`Name` fehlen in `Benutzer`.
- **Schematest**: die Schlüsselnamen `UQ_Person_Kuerzel` und `UQ_Benutzer_Anmeldename` existieren (sonst bricht die Zuordnung der 409 still).
- Architekturtest R4: SQL nur in Repositories; `dbo.Person` schreibt nur `Personen`.
- Einheitstests (Test zuerst): vier Formregeln mit Grenzwerten, Instanzrecht, Ergebnis-Abbildung auf Statuscode und Code.

**Festlegungen für den Bau (Richtung):**
- Migration `00NN_person.sql` (Nummer nach dem Stand beim Merge; Karte #49 belegt 0003): `dbo.Person`, Umzug von `Kuerzel`/`Name` samt Fremdschlüsseln, `CK_Person_Kuerzel`, Trigger (`EXEC`), alles in der Transaktion des Migrationsläufers, **ohne `GO`** ([ADR-0011](0011-start-verweigern-exit-codes-und-reihenfolge.md)).
- Neue Dateien: `KanbanE.BL/Personen/` (`Personen`, `Personenrepository`, `Kuerzelregel`, `Personenart`), `KanbanE.BL/Benutzer/` (`BenutzerAnlegen`, `Benutzerangaben` mit den drei Formregeln, `Instanzrecht`, `Anlegeergebnis`), `KanbanE.Web/Benutzer/Benutzerendpunkt.cs`; Anmeldename-, Kürzel- und Namensregel als reine Operationen mit je eigenem Einheitstest.
- Die Testumgebung (`Benutzeranlage.cs`) legt `jb`, `mi` … weiter **direkt** an, jetzt Person und Benutzer; die Testsprache bekommt zusätzlich den echten Weg „Wenn der Superadmin `jb` anlegt“. Sie darf `Benutzer.Kuerzel` nicht mehr voraussetzen.
- `AngemeldeterBenutzer` bekommt `Id` und `Kuerzel`; `Werantwort` nennt `kuerzel` (I0032 erweitert um `person`).

## Pre-Mortem

| Wir sind gescheitert, weil … | Früh-Indikator | Gegenmaßnahme im Entwurf |
|---|---|---|
| zwei Karten (#94 und diese) die Verbindung auf das Kürzel gegeneinander bauen und eine Zwischenform bleibt | Merge-Konflikt in `Sitzung.Aufloesen`/`AngemeldeterBenutzer`; Test #94 liest `Benutzer.Kuerzel` | Datenhoheitstabelle (kein Topic liest `Benutzer.Kuerzel`); der zweite Merger übernimmt die Anpassung, der Datensatz ist eine Zeile |
| das Kürzel doch geändert werden soll (Tippfehler des Superadmins) | Wunsch bei I0019-Abnahme, Meldung „kuerzel-fest“ im Betrieb | Trigger macht die Handlung sichtbar; Anzeige vor dem Absenden in der Oberfläche; Änderung als eigene ADR mit Migration der Zuständigkeiten |
| die Zuordnung der 409 am Schlüsselnamen still bricht (Umbenennung des Schlüssels) | Schematest rot, 500 statt 409 | unbekannter Name ist ein Fehler, nie „vergeben“ |
| eine Waise (Person ohne Benutzer) entsteht bei einem Fehler zwischen den Einfügungen | Zähler im Wettlauftest, Haken-Test mit Ausnahme zwischen den zwei `INSERT` | Rollback bei jeder Ausnahme in `InTransaktionAsync`; Mutant ohne Rollback muss den Test rot machen |
| das vergebene Passwort wegen fehlendem I0017 dauerhaft gilt | Karte I0017 in der Reihenfolge hinter einer Auslieferung | Spalte ist gesetzt; WBS-Reihenfolge I0017 hängt an I0019; keine Auslieferung vor beiden (Frage an den Director unten) |
| der Anmeldename mit Umlaut abgelehnt wird und der Superadmin das nicht versteht | Meldung `anmeldename.ungueltig` ohne Hinweis | Oberfläche und API-Beschreibung nennen die Regel im Wortlaut; Fehlertext der Oberfläche in der Karte der Maske |
| `GET /api/wer` und die Anzeige zeigen den Namen nicht mehr (Spalte weg) | Test `Werantwort` rot | `AngemeldeterBenutzer` trägt nur Kürzel; Name ist nicht Teil der Antwort |

## Offene Fragen (mit Empfehlung)

- **Hat I0019 eine Oberfläche?** Das WBS führt die Interaction im Dialog D0004 „Benutzer“; ein Artboard `D0004` fehlt unter `Dokumentation/Wireframes/`, das Kriterium nennt nur die API-Wirkung. Empfehlung: I0019 als Weg und Fachlogik ohne Maske abnehmen; die Maske (Liste, „Benutzer anlegen“) wird eine Bubble nach dem Artboard des `gestalter`. Frage an product-owner.
- **Zeigt die Maske das Kürzel vor dem Absenden mit dem Hinweis „nicht änderbar“?** Empfehlung ja (Trigger und Frage nach Tippfehlern).
- **Ist der Anmeldename änderbar?** Empfehlung nein in dieser Version (Sitzungen, Protokolle, Kollation); Frage an product-owner, falls der Wunsch kommt.
- **Muss I0017 vor einer Auslieferung an Nutzer gebaut sein?** Empfehlung ja: ein vergebenes Passwort, das nicht ersetzt werden muss, widerspricht dem Auftrag; Sache des Directors (Reihenfolge der Karten).

## Quellen / Bezuege

- Vision Leitplanken 6, 7, 12, 15; Auftrag `Dokumentation/Auftrag/kanbanE-auftrag.md` (Anmeldung → Benutzer, Superadmin, Benutzer löschen, Personen, Identität); Vorgänger F07 (`Dokumentation/Vorgaenger/kanband/offene-fragen.md`); WBS I0019, I0017, I0020, I0021, I0032, I0049, I0094, I0106, I0133, I0134; `AI-Team/architekt.md` (Body-Grenze vor dem Bau); `gemeinsam/gelerntes.md` der Factory (Identität durch das Speicherformat, Grenzwerte in zwei Sprachen, Prüfen-dann-Handeln)
- Verwandt: [ADR-0002](0002-datenzugriff-und-migrationen.md), [ADR-0007](0007-rechtepruefung-und-ereignisstrom.md), [ADR-0010](0010-superadmin-einrichtung-passwort-und-sitzung.md), [ADR-0011](0011-start-verweigern-exit-codes-und-reihenfolge.md), [ADR-0012](0012-anmelden-und-abmelden.md), [ADR-0013](0013-boards-schluessel-nummernkreis-rechte-und-anlegen.md), [ADR-0014](0014-historie-als-anhaengende-ereignisse-neben-dem-zustand.md), ADR-0016 und ADR-0018 (beide auf anderen Zweigen, noch nicht auf `main`); Modell [A00021](../Architektur/A00021-benutzer.md), [A00051](../Architektur/A00051-benutzer-anlegen.md), [A00052](../Architektur/A00052-personen.md), [A00015](../Architektur/A00015-rechte.md), [A00003](../Architektur/A00003-host-und-api.md), [X00002](../Architektur/Aspekte/X00002-benutzerrechte.md), [X00003](../Architektur/Aspekte/X00003-authentifizierung-und-sitzung.md)
