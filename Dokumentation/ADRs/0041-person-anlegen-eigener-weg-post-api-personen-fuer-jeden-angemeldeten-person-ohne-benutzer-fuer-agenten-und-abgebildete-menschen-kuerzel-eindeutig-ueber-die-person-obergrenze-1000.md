# ADR-0041: Person anlegen — eigener Weg `POST /api/personen` für jeden Angemeldeten, Person ohne Benutzer für Agenten und abgebildete Menschen, Kürzel eindeutig über die Person, Obergrenze 1000

**Status**: Akzeptiert
**Datum**: 2026-12-01
**Entscheider**: Claude (autonom, architekt, Auftrag Director, Karte #133)
**Kontext-Anforderung**: — (WBS I0133 Person anlegen; Auftrag „Personen“ und „Identität“; Vision Leitplanken 2 und 6)
**Erprobt durch**: — (jede Festlegung ist am Bau prüfbar; keine Wegwerfprobe nötig, das Schema trägt den Fall seit Migration 0004)
**Ergänzt**: ADR-0020 (Person als eigene Tabelle, Kürzel eindeutig und fest), ADR-0040 (Form des Weges, Obergrenze, Protokollzeilen)

## Kontext

I0133 legt Personen an, die **keine Benutzer** sind: Agenten (`agent`) und abgebildete Menschen (`human` ohne Anmeldung). Der Auftrag sagt zweimal „jeder Benutzer kann sie anlegen, auch über die API“; die Factory legt je Rolle eine Agenten-Person über die API an. Bestand: `dbo.Person` mit `UQ_Person_Kuerzel`, `CK_Person_Kuerzel`, `CK_Person_Art (1, 2)`, Trigger gegen Kürzeländerung, `PersonenRepository.LegeAnAsync(tx, NeuePerson)`, `Kuerzelregel`; `Benutzer.Kuerzel` gibt es nicht mehr, **das Kürzel eines Benutzers ist das seiner Person**. I0134 (Stilllegen), I0094 (Zuständige), I0032 (Wer-Kopf), I0135 (Übersicht) lesen später dieselbe Tabelle.

Die Karte **öffnet eine Zugriffsgrenze**, aber eine bewusst weite: bisher schreibt nur der Superadmin in `dbo.Person` (über Benutzer anlegen); jetzt darf es jeder Angemeldete, auch mit einem Key. Kleine Angriffsmatrix (Entscheidung unten):

| Angriff | Wirkung | Gegenmittel |
|---|---|---|
| Kürzel besetzen (`jb`, bevor der Mensch `jb` Benutzer wird) | Benutzer anlegen bekommt 409 für ein fremdes Kürzel | Eindeutigkeit gilt über **alle** Personen (Auftrag: Kürzel gehört der Person); Folge benannt, Abhilfe: Superadmin legt den Benutzer unter anderem Kürzel an oder die Person wird stillgelegt (I0134) — Kürzel werden nie frei, auch das ist Auftrag. Kein Schutz im Code. |
| Als anderer Mensch handeln über eine abgebildete Person | Wer-Kopf nennt fremden Menschen | `X-KanbanE-Wer` (I0032) lässt nur Agenten-Personen und den Benutzer des Keys zu; eine Person ohne Benutzer der Art Mensch ist nie handelnd — Prüfpunkt an I0032 |
| Person als Mensch ausgeben, die ein Agent ist (und umgekehrt), um Agentenregeln (WIP, Spalten `human`) zu umgehen | Regeln greifen nach Art | die Art ist beim Anlegen frei wählbar und danach **nie änderbar** (I0134); ein Agent-Key kann also keine Agentenregeln abschütteln, indem er sich als `human` ausgibt, weil handelnd nur der Benutzer des Keys oder eine Agenten-Person ist |
| Vermüllung (Schleife eines Agenten, 36^8 Kürzel) | Auswahlen und Übersichten unbrauchbar, Tabelle wächst ohne Rückweg (Personen werden nie entfernt) | Obergrenze 1000 (409 `person.zu-viele`); 20 Menschen und 30 Agenten sind das Lastprofil |
| Speicher-DoS durch große Körper | Anfragekörper vor dem Puffern | Bestand `Jsonanfrage`: 16 KiB, 413 `anfrage.zu-gross`, vor dem Lesen; Grenzprobe im Gate (Content-Length und chunked) |
| Schreiben ohne Anmeldung | anonyme Anlage | 401 über die Anmeldepflicht (B0076, Abtastung aller Endpunkte) |
| Fremdtext in Name | Darstellung in Auswahl und Übersicht | Name ist Text; die Oberfläche zeigt ihn nur als Text (X00013); Protokoll nennt nie den Namen |

## Optionen

### Frage 1 — Weg der Anlage

**A: Eigener Weg `POST /api/personen` mit eigener Integration `PersonAnlegen` im Topic `Personen`. Gewählt.** Stärke: Recht („jeder Angemeldete“) und Form (Art wählbar, kein Passwort, kein Anmeldename) gehören nicht zu `POST /api/benutzer` (nur Superadmin); die späteren Wege (`GET`, `DELETE`/Stilllegen, I0134/I0135) liegen am selben Pfad; die Datenhoheit über `dbo.Person` bleibt im Topic. Schwäche: zwei Wege schreiben in `dbo.Person` (Benutzer anlegen über `Personen.Anlegen(tx, …)`, dieser über die Integration `PersonAnlegen`) — beide gehen durch dieselbe Regel `Kuerzelregel` und dasselbe Repository, nie am Topic vorbei.

**B: `POST /api/benutzer` um `art` und optionales Passwort erweitern.** Schwäche: vermischt Anmeldezugang und Identität (genau die Trennung aus ADR-0020), das Recht wäre je nach Art verschieden (Superadmin für Menschen mit Zugang, jeder für Agenten), die Antwortform trägt Anmeldenamen, die es für Agenten nicht gibt. Verworfen.

**C: Einstellungen als Ganzes ersetzen (`PUT /api/einstellungen`, wie kanbanD).** Schwäche: ersetzt Personen, Klassen und Signale in einem Aufruf; Eindeutigkeit und Wettlauf im Code statt in der Datenbank, mehrere Schreiber überschreiben einander, widerspricht den Einzelwegen von ADR-0038/0040. Verworfen.

### Frage 2 — Person ohne Anmeldung

**A: Eine Zeile in `dbo.Person` ohne Zeile in `dbo.Benutzer`. Gewählt.** Das Schema trägt es (`Benutzer.PersonId` ist Pflicht und eindeutig, die Gegenrichtung ist nicht erzwungen); keine Migration, keine neue Spalte. Schwäche: „hat Anmeldezugang“ ist nur an der Abwesenheit einer Benutzerzeile erkennbar; Leser, die es brauchen (Übersicht I0135), verbinden mit `LEFT JOIN dbo.Benutzer`, nie eine zweite Spalte, die auseinanderlaufen könnte.

**B: Benutzer ohne Anmeldemöglichkeit (gesperrter Eintrag) anlegen.** Schwäche: macht Agenten und abgebildete Menschen zu Benutzern (D00040: „haben keinen eigenen Benutzer“), braucht Pseudo-Anmeldenamen und Pseudo-Passwort, schlägt in jeder Benutzerliste auf. Verworfen.

### Entschieden ohne echte Wahl

- **Recht**: jeder angemeldete Aufrufer, Sitzung **oder** Key (sobald es Keys gibt), Mensch **und** Agent legen Agenten **und** abgebildete Menschen an (Auftrag, Abschnitt „Personen“). Keine Funktion `Instanzrecht.DarfPersonAnlegen`, die immer wahr ist; die Anmeldepflicht ist die Grenze, ein Test hält fest, dass ein Nicht-Superadmin 201 bekommt. Auch ein Agent legt an: er darf nicht mehr als sein Benutzer, und sein Benutzer darf es; „Board-Einstellungen nie“ trifft nicht zu, Personen sind keine Einstellung eines Boards.
- **Form**: `POST /api/personen` `{kuerzel, name, art}`; alle drei Pflicht, unbekannte Felder 400 `anfrage.ungueltig`. `art` genau `"human"` oder `"agent"` (klein), anderer Text 400 `art.ungueltig`, fehlend oder kein Text 400 `anfrage.ungueltig`. Das Feld `aktiv` aus kanbanD entfällt (I0134 stilllegt über eigenen Weg).
- **Kürzel**: `Kuerzelregel` (`^[a-z0-9]{1,8}$`, binär), 400 `kuerzel.ungueltig` (`Entwickler1` also 400, nicht 409); **kein Kleinschreiben, kein Trimmen** (wie ADR-0020). **Name**: nach Trimmen 1–200 UTF-16-Einheiten, dieselbe Regel wie beim Benutzer — **eine** Regel, im Topic `Personen` (`Personenname`), aus der `Benutzerangabenregel` und `PersonAnlegen` rufen (semantisch dieselbe Tatsache: Anzeigename einer Person); 400 `name.ungueltig`. Reihenfolge der Prüfung: `anfrage.ungueltig`, Kürzel, Name, Art (der erste Fehler zählt).
- **Eindeutigkeit gegen Benutzerkürzel**: kein eigener Prüfpfad nötig; `UQ_Person_Kuerzel` gilt für alle Personen, auch die der Benutzer und `sa`. `sa` anlegen → 409 `person.kuerzel-vergeben`. Zuordnung der Verletzung (2627/2601) über den Schlüsselnamen `UQ_Person_Kuerzel`, jeder andere Name ist ein echter Fehler (500), wie ADR-0020.
- **Obergrenze** 1000 Personen insgesamt (409 `person.zu-viele`), Zählen und Einfügen in einer Transaktion mit `UPDLOCK, HOLDLOCK`; die Anlage über Benutzer anlegen zählt mit, wird aber nie abgewiesen (die Obergrenze gilt nur für diesen Weg, ein Benutzer des Superadmins geht immer).
- **Audit und Protokoll**: `AngelegtAm` (Uhr über `TimeProvider`) und `AngelegtVonBenutzerId` (der Benutzer der Sitzung oder des Keys; die handelnde Agenten-Person kommt mit I0032 in die Historie, nicht in diese Spalte). Kein Ereignis in `BenutzerEreignis` und kein Eintrag im Ereignisstrom (Personen sind kein Boardinhalt; die Spalten genügen). Protokoll: `person.angelegt kuerzel=… art=…` und `person.anlegen-abgewiesen grund=<kein-json|zu-gross|ungueltig|kuerzel-vergeben|zu-viele>`; nie der Name.
- **Antwort**: 201 `{kuerzel, name, art}` (Art als `human`/`agent`), `Cache-Control: no-store`. Kein `Location`, kein `GET` (kommt mit I0094/I0135).

## Entscheidung

**Gewählt: 1 A (eigener Weg), 2 A (Person ohne Benutzer).**

### Form der Schnittstelle

| Aufruf | Antwort |
|---|---|
| `POST /api/personen` `{kuerzel, name, art}` | 201 `{kuerzel, name, art}` |

Abweisungen in der Reihenfolge 401 (`anmeldung.erforderlich`, Anmeldepflicht), 415 `anfrage.kein-json`, 413 `anfrage.zu-gross` (vor dem Lesen des Restes), 400 (`anfrage.ungueltig`, `kuerzel.ungueltig`, `name.ungueltig`, `art.ungueltig`), 409 (`person.kuerzel-vergeben`, `person.zu-viele`). Es gibt kein 403.

### Ablauf

`PersonAnlegen.AnlegenAsync(aufrufer, rohangaben, ct)` → `Angelegt | Ungueltig(code) | KuerzelVergeben | ZuViele`: Formregeln (rein) → eine Transaktion: zählen mit `UPDLOCK, HOLDLOCK`, `PersonenRepository.LegeAnAsync` → Verletzung 2627/2601 über den Schlüsselnamen zuordnen. Die Zuordnung der Schlüsselverletzung gehört ins Topic `Personen`; die Klasse `Schluesselverletzung` unter `Benutzer/Anlegen` kennt den Schlüssel `UQ_Person_Kuerzel` schon und wird beim Bau so geschnitten, dass `PersonAnlegen` das Kürzel-Stück nutzt, ohne `Benutzer` zu rufen (Bauhinweis).

### Oberfläche

Der Dialog D0015 „Personen“ hat **kein Artboard** (D0004, D0003, D0007, D0010, D0002 liegen vor); die Vorlage des Auftrags `Dokumentation/Auftrag/Wireframes/Personen.html` ist da. Entscheidung: **I0133 wird über die API abgenommen, ohne Maske**; die Maske „+ Person“ ist eine eigene Bubble nach dem Artboard D0015 (zusammen mit I0134 und I0135, die dieselbe Seite füllen). Sie braucht eine Lesestelle (`GET /api/personen`), die erst I0094/I0135 baut.

## Konsequenzen

- `Personen` bekommt die Integration `PersonAnlegen`, `Personenname` und `Personenart`-Abbildung (`human`/`agent`); neuer Host-Endpunkt `Personen/Personenendpunkt`. Kein Eintrag in `Instanzrecht`.
- `Benutzerangabenregel` ruft `Personenname.IstGueltig` statt einer eigenen Namensprüfung (gleiches Verhalten, ein Ort).
- I0134 ergänzt `StillgelegtAm` und den Weg zum Stilllegen; I0032 begrenzt den Wer-Kopf auf Agenten-Personen und den Benutzer des Keys.
- Das Kürzel ist, einmal vergeben, für immer vergeben (auch einer Person, die niemand wollte): benannte Folge von ADR-0020, mit Obergrenze und Stilllegen gemildert.
- Keine Migration, keine neue Spalte.

## Pre-Mortem

- *Es ist gescheitert, weil* zwei parallele Anlegungen desselben Kürzels 500 lieferten. Gegenmittel: 2627/2601 → 409; Wettlauftest mit 20 Aufrufen je Kürzel (1 Erfolg, 19 passende 409, genau eine Zeile).
- *…weil* ein Kürzel für `Benutzer anlegen` und für `Person anlegen` verschieden geprüft wurde (zwei Regeln). Gegenmittel: dieselbe `Kuerzelregel`; Gegenprobe-Test: ein von `PersonAnlegen` angelegtes Kürzel macht `BenutzerAnlegen` zu 409 und umgekehrt.
- *…weil* die Obergrenze unter Last überschritten wurde. Gegenmittel: Zählen und Einfügen in einer Transaktion mit `UPDLOCK, HOLDLOCK`; Test mit 20 parallelen Anlegungen bei 999 vorhandenen Personen (1 Erfolg, 19 × `person.zu-viele`).
- *…weil* ein Agent als `human` angelegt wurde und der Wer-Kopf ihn später als Mensch durchließ. Gegenmittel: Prüfpunkt an I0032 (nur Agenten-Personen und der Benutzer des Keys); eine Person ohne Benutzer der Art Mensch ist nie handelnd.
- *…weil* ein Key beim Anlegen mit 403 abgewiesen wurde (aus Gewohnheit der Instanzwege). Gegenmittel: Akzeptanztest mit Nicht-Superadmin; Key-Fall mit I0021 (Keys), bis dahin als Satz im Test vermerkt.
- *…weil* ein großer Körper den Speicher füllte. Gegenmittel: Grenzprobe im Gate (Content-Length und chunked), 413 vor dem Lesen.
- *…weil* der Name im Protokoll stand. Gegenmittel: Marke-im-Log-Test.

## Fragen an den PO (mit Empfehlung)

1. Genügt die Obergrenze 1000 Personen (409 `person.zu-viele`) als Schutz gegen Vermüllung? Empfehlung: ja.
2. Wird I0133 über die API ohne Maske abgenommen und die Maske „+ Person“ mit dem Artboard D0015 als eigene Bubble nachgezogen? Empfehlung: ja (wie bei I0019).
3. Ist es gewollt, dass ein Angemeldeter ein Kürzel besetzen kann, das ein Mensch später als Benutzer braucht (409 beim Benutzer anlegen)? Empfehlung: ja, der Superadmin vergibt dann ein anderes Kürzel; ein Schutz würde Kürzel an Rechte binden, die der Auftrag nicht vorsieht.

## Quellen / Bezuege

`Dokumentation/Auftrag/kanbanE-auftrag.md` (Personen, Identität, Regeln für Agenten, Factory als Agent), D00040 Person, D00041 Kürzel, D00018 Agent, WBS I0133/I0134/I0135/I0032/I0094, ADR-0020, ADR-0040, `Source/KanbanE.BL/Migrationen/0004_person.sql`, `Source/KanbanE.BL/Personen/`, Vorgänger `Dokumentation/Vorgaenger/kanband/herkunft.md` (H036, H037, H046).
