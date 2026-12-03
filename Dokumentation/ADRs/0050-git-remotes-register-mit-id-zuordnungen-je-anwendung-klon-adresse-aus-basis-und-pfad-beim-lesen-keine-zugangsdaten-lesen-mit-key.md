# ADR-0050: Git-Remotes — Register mit Id, Zuordnungen je Anwendung, Klon-Adresse aus Basis und Pfad beim Lesen, keine Zugangsdaten, Lesen mit Key

**Status**: Akzeptiert (Fragen 1–5 gelten nach Empfehlung bis zur Antwort)
**Datum**: 2026-12-03
**Entscheider**: Claude (autonom, architekt, Auftrag Director, Karte #203)
**Kontext-Anforderung**: — (Karte #203, Auftrag des Betreibers 2026-12-02; WBS I0024; Betreiber-Regel „Verweise nur per Primärschlüssel“, ADR-0049)
**Erprobt durch**: Grammatik-Probe des architekt (38 Basis-, 17 Pfad-Fälle, 3 Zusammensetzungen, grün) und Auslegung durch `git` 2.x mit einer `ssh`-Attrappe ohne Netz; Ergebnis unter „Erprobt“
**Ergänzt**: ADR-0040 (Register der Anwendungen), ADR-0049 (Anwendung mit Surrogat-Id)

## Kontext

Der Betreiber (2026-12-02, wörtlich): „Sollte man für Anwendungen vielleicht noch git-remotes konfigurieren können, also zum Beispiel man legt zwei zentrale git remotes an, github und gitnas, und bei jeder Anwendung steht dann, ob sie zu dem einen oder dem anderen Remote gehört und was sein Pfad oder Slug ist? Die Idee ist, wenn ein KI-Agent die sieht, kann er dann das richtige Repo automatisch klonen.“ Gewählt hat er die Fassung mit mehreren Zuordnungen je Anwendung, genau eine davon „klonen von“.

Bestand (`main` 4408caf):

| Ort | Bestand | Beleg |
|---|---|---|
| `dbo.Anwendung` | `Id INT IDENTITY` PK, `Kuerzel VARCHAR(8) BIN2` eindeutig, `Name`, `Repository NVARCHAR(1000) NULL` (freier Text, nie aufgerufen) | `Migrationen/0013_anwendung.sql`, `0018_verweise_per_primaerschluessel.sql:48` |
| Topic `Anwendungsregister` | Datenhoheit über `dbo.Anwendung`, eine Lesestelle `Anwendungsauskunft`; Sperrhinweis `INDEX(PK_Anwendung)` sperrt beim Anlegen die Tabelle | `KanbanE.BL/Anwendungsregister/AnwendungRepository.cs:14` |
| `GET /api/anwendungen` | **nur mit Sitzung**: der Weg trägt kein `.AuchMitKey()`, ein Key bekommt 403 `anmeldung.sitzung-erforderlich` — ADR-0040 sah „Lesen auch mit Key“ vor, I0024 hat es vertagt | `Anwendungsendpunkt.cs:24`, `Anmeldung/Anmeldepflicht.cs:44`, WBS-Notiz „Key-Kriterien heute nicht prüfbar (I0024)“ |
| Einzelabruf | gibt es nicht | `Anwendungsendpunkt.cs` |
| Entfernen in Gebrauch | `karte/108` (Nacharbeit): 409 `anwendung.verwendet` mit Zahl der Aufgaben, Zählen und Löschen unter der Zeilensperre der Anwendung, Herkunft per `AnwendungId` ohne Kaskade | `karte/108`: `AnwendungRepository.cs:136–160`, `0021_aufgabe_herkunft.sql` |
| Schemaregel | Fremdschlüssel nur auf Primärschlüssel, keine Fremdschlüsselspalte `*Kuerzel*`/`*Slug*`/`*Schluessel*`/`*Kennung*` | ADR-0049, Festlegung 4 |

Leitplanken: Vision „Ausdrücklich nicht Ziel: kein Git-Client“; ADR-0040 „kanbanE greift auf kein Repository zu“; Leitplanke 11 „nie im Protokoll: Passwörter, API-Keys“; Leitplanke 6 „ein Agent darf nie mehr als sein Benutzer“. Die Adresse wird von **Agenten** in `git clone` eingesetzt — kanbanE führt sie nie aus, aber was es ausliefert, landet in einer fremden Befehlszeile.

## Qualitätsziele und Szenarien

1. **Eine Stelle für den Ort** — Zieht `gitnas` um und der Superadmin ändert die Basis von `ssh://gitnas/srv/git/` auf `ssh://gitnas2/git/`, liefert der nächste `GET /api/anwendungen` für **jede** zugeordnete Anwendung die neue Adresse. Maß: geschriebene Zeilen beim Ändern der Basis = 1.
2. **Keine Geheimnisse im Register** — Eine Basis mit `user:pass@`, `https://<token>@` oder `benutzer:geheim@host:` wird mit 400 abgewiesen, bevor etwas gespeichert ist; kein Lese- oder Protokollweg gibt je einen solchen Wert aus. Maß: 0 gespeicherte Adressen mit Userinfo bei `https`, 0 mit `:` vor `@`.
3. **Sicher in einer fremden Befehlszeile** — Jede ausgelieferte Adresse ist für `git clone -- <adresse>` eindeutig: Schema `ssh://`, `https://` oder `benutzer@host:`, kein Transport `ext::`/`file://`/`fd::`, kein Wert, der mit `-` beginnt, kein Leerraum, kein `..`-Segment. Maß: Abtastung der Grammatik (Probe) und Socket-Probe „keine Verbindung“.
4. **Agenten lesen ohne Menschen** — Ein Agent mit API-Key ruft `GET /api/anwendungen` bzw. `GET /api/anwendungen/kd` und bekommt 200 mit `klonAdresse`; Pflegen mit Key ist 403. Maß: Abtastung aller Wege der Karte (Key: GET 200, jede Pflege 403).
5. **Integrität** — Ein Remote, dem eine Anwendung zugeordnet ist, lässt sich nicht entfernen (409 mit Zahl), auch nicht im Wettlauf mit einer gleichzeitigen Zuordnung. Maß: nach 20 Wiederholungen mit Haken zwischen Zählen und Löschen keine verwaiste Zuordnung, kein 500.

## Optionen

### Entscheidung 1 — Wo die Adresse entsteht

**A: Gespeichert werden Basis (am Remote) und Pfad (an der Zuordnung); die Klon-Adresse setzt eine reine Funktion beim Lesen zusammen: `adresse = basis + pfad`, ohne Trenner. Gewählt.**
- Stärke: Szenario 1 fällt aus dem Modell, nicht aus einer Massenänderung; eine Wahrheit je Teil; die Zusammensetzung ist eine Operation ohne Infrastruktur (erster Test).
- Schwäche: jeder Leser braucht den Join `AnwendungRemote → GitRemote`; Basis und Pfad müssen so geregelt sein, dass die Verkettung nie mehrdeutig wird (Basis endet auf `/` oder, nur in der Form `benutzer@host:`, auf `:`; Pfad beginnt nie mit `/`).

**B: Je Zuordnung die volle Adresse speichern; das Ändern der Basis schreibt alle betroffenen Zuordnungen in derselben Transaktion um.**
- Stärke: Leser lesen eine Spalte ohne Join; die Adresse einer Zuordnung ist auch ohne Remote verständlich.
- Schwäche: zwei Wahrheiten (Basis und Kopie), Szenario 1 hängt an einem Massen-`UPDATE` und an der Präfix-Erkennung „welcher Teil war die alte Basis“; eine Zuordnung, deren Adresse jemand von Hand gesetzt hätte, würde still überschrieben oder vergessen.

**C: Remote als Vorlage mit Platzhalter (`ssh://gitnas/srv/git/{pfad}.git`), gespeichert wird der Pfad.**
- Stärke: deckt Remotes, bei denen der Pfad in der Mitte steht oder ein festes Suffix trägt.
- Schwäche: eine kleine Vorlagensprache (Platzhalter, Maskierung, „Platzhalter fehlt/doppelt“), mehr Angriffsfläche in der Grammatik; kein heute bekannter Remote braucht sie (`github`, `gitnas` sind reine Präfixe).

### Entscheidung 2 — Form der Zuordnungen und „genau eine klonen von“

**A: Tabelle `dbo.AnwendungRemote (AnwendungId, RemoteId)` als Primärschlüssel, Spalten `Pfad`, `KlonenVon BIT`; gefilterter eindeutiger Index `(AnwendungId) WHERE KlonenVon = 1`; „mindestens eine, wenn es Zuordnungen gibt“ prüft die reine Regel; gepflegt wird die ganze Liste einer Anwendung auf einmal (`PUT /api/anwendungen/{kuerzel}/remotes`). Gewählt.**
- Stärke: „genau eine“ ist eine Regel über eine Liste, die als Ganzes ankommt — keine Zwischenzustände (erst neue markieren, dann alte entmarkieren); die Datenbank hält „höchstens eine“ auch gegen einen Fehler im Schreibweg; ein Remote je Anwendung höchstens einmal begrenzt die Liste durch die Zahl der Remotes.
- Schwäche: dieselbe Anwendung kann nicht zwei Repositories auf demselben Remote nennen (Frage 2 an den PO); ein Ersetzen der ganzen Liste ist bei gleichzeitigem Pflegen „letzter Schreiber gewinnt“ (wie Name und Repository-Text, ADR-0040).

**B: Spalte `Anwendung.KlonRemoteId` mit zusammengesetztem Fremdschlüssel `(Id, KlonRemoteId) → AnwendungRemote (AnwendungId, RemoteId)`; Zuordnungen einzeln über `POST`/`DELETE /api/anwendungen/{kuerzel}/remotes/{remote}`.**
- Stärke: die Datenbank hält „die markierte ist eine bestehende Zuordnung“; einzelne Wege sind für Agenten feinkörniger.
- Schwäche: Fremdschlüssel im Kreis (`Anwendung ↔ AnwendungRemote`), Entfernen braucht eine feste Reihenfolge; „mindestens eine markiert“ bleibt trotzdem Code; drei Wege statt einem, und jeder einzelne Schritt kann „genau eine“ kurz verletzen.

**C: Zuordnungen als JSON-Spalte an `dbo.Anwendung`.**
- Stärke: kein Join, eine Zeile je Anwendung, Ersetzen ist ein `UPDATE`.
- Schwäche: kein Fremdschlüssel auf den Remote — verletzt die Betreiber-Regel (Verweis über ein Kürzel oder eine Zahl im Text), Entfernen eines Remotes in Gebrauch und Zählen werden JSON-Suche; Schemaregel und Szenario 5 sind nicht zu halten.

### Entscheidung 3 — Schnitt und Datenhoheit

**A: Alles im Topic `Anwendungsregister` (A00089): Unterordner `Remotes/` für Register und Regeln der Remotes, Datenhoheit über `dbo.Anwendung`, `dbo.GitRemote` und `dbo.AnwendungRemote`. Gewählt.**
- Stärke: die Invarianten über beide Tabellen (Remote in Gebrauch, Zuordnungen fallen mit ihrer Anwendung, Klon-Adresse aus beiden) liegen in einer Hand; dieselbe Seite D0004, dasselbe Recht, dieselbe Lesestelle für Agenten.
- Schwäche: das Topic wächst um ein zweites Register; die Grenze zum Remote-Teil ist nur ein Unterordner.

**B: Eigenes Topic `Remoteregister` mit `dbo.GitRemote`; das Anwendungsregister besitzt die Zuordnungen und liest Remotes über eine Auskunft.**
- Stärke: Ein-Satz-Verantwortung je Topic; das Remote-Register ist ohne Anwendungen verständlich.
- Schwäche: „Remote in Gebrauch“ braucht die Zuordnungen des anderen Topics im selben Sperrbereich (Zählen unter Sperre, Wettlauf mit Zuordnen) — entweder liest das Remoteregister eine fremde Tabelle oder die Sperrfolge läuft über zwei Topics; die Klon-Adresse braucht beide.

**C: Remotes als Einstellung der Instanz (Schlüssel-Wert-Zeilen) ohne eigene Tabelle.**
- Stärke: kein neues Register, nur zwei Werte.
- Schwäche: kein Fremdschlüssel, keine Eindeutigkeit, kein 409 — wie ADR-0040 Frage 1 B verworfen.

### Entscheidung 4 — Prüfung von Basis und Pfad

**A: Positivliste, ASCII, drei Formen; Zugangsdaten mit eigenem Code. Gewählt.** Basis (1–500 Zeichen, nur ASCII, kein Leerraum):
- `ssh://[benutzer@]host[:port]/[segment/]*`
- `https://host[:port]/[segment/]*` — **keine** Userinfo
- `benutzer@host:[segment/]*` (scp-Form; Benutzer Pflicht, sonst wäre `c:/…` ein lokaler Pfad unter Windows)

`host` ist ein DNS-Name aus Labels `[A-Za-z0-9]([A-Za-z0-9-]{0,61}[A-Za-z0-9])?`, getrennt durch `.` (IPv4 fällt darunter), bei `ssh://`/`https://` auch `[IPv6]`; `benutzer` `[A-Za-z0-9_][A-Za-z0-9._-]{0,63}`; `port` 1–65535; `segment` `[A-Za-z0-9_~+][A-Za-z0-9._~+-]{0,99}` (beginnt nie mit `.` oder `-`, also kein `.`/`..`). Kein `?`, `#`, `%`, `\`, Anführungszeichen. Pfad (1–200 Zeichen): `segment(/segment)*`, kein führender oder endender `/`, kein `:`.
Zugangsdaten: `https://…@…` (Userinfo jeder Art) und `…:…@` vor dem ersten `/` (bei jeder Form) → 400 `remote.basis-zugangsdaten`; sonst nicht passend → 400 `remote.basis-ungueltig`.
- Stärke: alles Ausgelieferte ist in `git clone -- <adresse>` eindeutig; `ext::`, `file://`, `fd::`, `http://`, `git://`, Optionen (`-oProxyCommand=…`), Pfadausbruch und Homoglyphen sind ausgeschlossen, ohne sie einzeln zu kennen; der eigene Code sagt dem Menschen, **warum** (Szenario 2).
- Schwäche: Hostnamen mit Umlauten (IDN) und Pfade mit Nicht-ASCII-Zeichen gehen nicht (Frage 4); ein Token, das jemand als Pfadsegment einträgt, erkennt keine Regel — dagegen helfen nur Hinweistext und API-Beschreibung.

**B: Wie der Repository-Text (ADR-0040): jede Zeichenkette ohne Steuerzeichen, keine Formprüfung.**
- Stärke: nichts, was ein echter Remote braucht, wird abgewiesen; ein Weg für beide Texte.
- Schwäche: verletzt Szenario 2 und 3 — `ext::sh -c …` oder `https://token@…` würden gespeichert und an jeden Key ausgeliefert, der Agent führt sie aus.

**C: Aufteilen in Felder (Schema, Benutzer, Host, Port, Präfix) statt einer Basis-Zeichenkette.**
- Stärke: jedes Feld einzeln geprüft, keine Zerlegung nötig.
- Schwäche: die scp-Form passt schlecht in Felder, die Oberfläche bekommt fünf Eingaben für eine Adresse, die Menschen als eine kennen; die Grammatik ist am Ende dieselbe.

## Entscheidung

**Gewählt: 1-A, 2-A, 3-A, 4-A.**

Was überwiegt: die Zusammensetzung beim Lesen macht Szenario 1 strukturell wahr; die ganze Liste je Anwendung macht „genau eine“ zu einer reinen Regel ohne Zwischenzustand; ein Topic hält die Invarianten über beide Tabellen; die Positivliste schützt die fremde Befehlszeile, in der die Adresse landet.

Was ich bewusst in Kauf nehme:
- ein Join mehr beim Lesen (≤ 50 Anwendungen × ≤ 20 Remotes, eine Abfrage);
- je Remote höchstens ein Pfad je Anwendung;
- keine IDN-Hosts und keine Nicht-ASCII-Pfade;
- ein Token im Pfad ist nicht erkennbar;
- letzter Schreiber gewinnt beim Ersetzen der Liste.

## Festlegungen

### Datenmodell (Migration: nächste freie Nummer beim Bau — heute `0022`, weil `karte/108` `0021_aufgabe_herkunft.sql` bringt)

```
dbo.GitRemote
  Id                     INT IDENTITY(1,1)  PK_GitRemote (gruppiert)
  Kuerzel                VARCHAR(8)    COLLATE Latin1_General_100_BIN2      NOT NULL  UQ_GitRemote_Kuerzel
  Name                   NVARCHAR(120) COLLATE Latin1_General_100_CI_AS_SC  NOT NULL  UX_GitRemote_Name
  Basis                  VARCHAR(500)  COLLATE Latin1_General_100_BIN2      NOT NULL
  GeaendertAm            DATETIMEOFFSET NOT NULL
  GeaendertVonBenutzerId INT NOT NULL  FK → Benutzer(Id)

dbo.AnwendungRemote
  AnwendungId  INT NOT NULL  FK_AnwendungRemote_Anwendung → Anwendung(Id)   (ohne Kaskade)
  RemoteId     INT NOT NULL  FK_AnwendungRemote_GitRemote → GitRemote(Id)   (ohne Kaskade)
  Pfad         VARCHAR(200) COLLATE Latin1_General_100_BIN2 NOT NULL
  KlonenVon    BIT NOT NULL
  PK_AnwendungRemote (AnwendungId, RemoteId)
  UX_AnwendungRemote_Klon UNIQUE (AnwendungId) WHERE KlonenVon = 1
  IX_AnwendungRemote_Remote (RemoteId, AnwendungId)   -- Zählen beim Entfernen eines Remotes
  CK_… LEN(Pfad) BETWEEN 1 AND 200, CK_… Basis/Pfad ohne Leerraum (Sicherheitsnetz; die Regel lebt im Code)
```

- Verweise nur per Id (ADR-0049); die Schemaregel bleibt grün ohne neue Ausnahme. `Kuerzel` ist ein änderbares Attribut (Frage 1).
- `Basis` und `Pfad` als `VARCHAR` mit BIN2: nur ASCII ist zulässig, binärer Vergleich, keine Kollations-Überraschung.
- **Obergrenze** 20 Remotes (409 `remote.zu-viele`), Sperre wie beim Anwendungsregister (`UPDLOCK, HOLDLOCK, INDEX(PK_GitRemote)` beim Zählen).
- `dbo.Anwendung.Repository` bleibt unverändert (Frage 3).

### Reine Regeln (Operationen, Unterordner `Anwendungsregister/Remotes/`)

- `Remotekuerzel` wie `Anwendungskuerzel` (`^[a-z0-9]{1,8}$`), `Remotename` wie `Anwendungsname` (getrimmt 1–60 Codepunkte).
- `Remotebasis.Pruefe(text) → null | "remote.basis-zugangsdaten" | "remote.basis-ungueltig"` nach Entscheidung 4-A; Reihenfolge: Länge/ASCII → Zugangsdaten → Form.
- `Remotepfad.Pruefe(text) → null | "anwendung.pfad-ungueltig"`.
- `Zuordnungsliste.Pruefe(liste) → null | Code`: höchstens so viele Einträge wie Remotes (≤ 20), jeder Remote höchstens einmal (`anwendung.remote-doppelt`), bei ≥ 1 Eintrag genau einer `klonenVon` (`anwendung.klonquelle-ungueltig`); leere Liste ist gültig (keine Klon-Adresse).
- `Klonadresse.Bilde(basis, pfad) → basis + pfad` — nur über geprüfte Werte, ohne eigene Normalisierung.

### API

| Aufruf | Zugang | Antwort |
|---|---|---|
| `GET /api/git-remotes` | Sitzung **oder Key**, jeder Angemeldete | 200 `{remotes: [{kuerzel, name, basis, anwendungen}]}` nach Kürzel; `anwendungen` = Zahl der zugeordneten Anwendungen (für die Folgenwarnung) |
| `POST /api/git-remotes` `{kuerzel, name, basis}` | Superadmin, Sitzung | 201 der Remote |
| `PUT /api/git-remotes/{kuerzel}` `{kuerzel, name, basis}` | Superadmin, Sitzung | 200; Kürzel änderbar (Frage 1) |
| `DELETE /api/git-remotes/{kuerzel}` | Superadmin, Sitzung | 204; 409 `remote.verwendet` mit `{fehler, anwendungen: n}` |
| `GET /api/anwendungen` | Sitzung **oder Key** (neu: `.AuchMitKey()`) | je Anwendung zusätzlich `klonAdresse` (Text oder `null`) und `remotes: [{remote, pfad, adresse, klonenVon}]`, nach Remote-Kürzel |
| `GET /api/anwendungen/{kuerzel}` (neu) | Sitzung **oder Key** | 200 dieselbe Form für eine Anwendung; 404 `anwendung.unbekannt`, 400 `anwendung.kuerzel-ungueltig` |
| `PUT /api/anwendungen/{kuerzel}/remotes` `{remotes: [{remote, pfad, klonenVon}]}` | Superadmin, Sitzung | 200 die Anwendung in Leseform; ersetzt die ganze Liste in einer Transaktion |

- Bestehende Wege bleiben unverändert (`PUT /api/anwendungen/{kuerzel}` mit `{name, repository?}` lässt die Zuordnungen stehen — ein alter Aufrufer löscht nichts).
- Abweisungen in der Reihenfolge 401, 403, 413/415, 400, 404, 409, alle `{fehler}`: 403 `recht.fehlt` für Nicht-Superadmin, 403 `anmeldung.sitzung-erforderlich` für Key beim Pflegen (Bestand der Anmeldepflicht); 413 `anfrage.zu-gross` ab 16 KiB **vor** dem Puffern (Projektregel: Grenzprobe `Content-Length: 16385` und chunked 1 MiB je neuem Schreibweg); 400 `anfrage.ungueltig` (unbekannte Felder, falsche Typen), `remote.kuerzel-ungueltig`, `remote.name-ungueltig`, `remote.basis-ungueltig`, `remote.basis-zugangsdaten`, `anwendung.pfad-ungueltig`, `anwendung.remote-doppelt`, `anwendung.klonquelle-ungueltig`, `anwendung.remote-unbekannt` (Kürzel im Körper nicht registriert — 400 wie `xx:I0007` in I0108, nicht 404); 404 `remote.unbekannt`, `anwendung.unbekannt`; 409 `remote.kuerzel-vergeben`, `remote.name-vergeben`, `remote.zu-viele`, `remote.verwendet`.
- API-Beschreibung (`Beschreibe`) nennt den Zweck: „Klon-Adresse für Agenten; kanbanE prüft die Form, ruft sie nie auf und speichert keine Zugangsdaten. Aufruf als `git clone -- <klonAdresse>`; Zugang zum Remote über die eigenen Schlüssel des Agenten.“
- Lesen: `Cache-Control: no-cache`, `Vary: Cookie` wie Bestand.

### Abläufe (Interactor je Operation)

- **Remote anlegen/ändern**: Recht → Regeln → Transaktion (Zählen unter Sperre beim Anlegen; 2627 → `remote.kuerzel-vergeben`, 2601 → `remote.name-vergeben`, nach dem Muster `ZaehleGleichesKuerzel` des Bestands) → Protokollzeile `remote.angelegt|geaendert kuerzel=… benutzer=…`. Ändern der Basis schreibt genau die eine Zeile.
- **Remote entfernen**: Transaktion: Remote-Zeile sperren (`UPDLOCK, HOLDLOCK, FORCESEEK` über die Id, Sperrfolge Remote → Zuordnungen wie `karte/108`) → Zuordnungen zählen → > 0: 409 `remote.verwendet` mit Zahl → sonst löschen. Sicherheitsnetz: Fremdschlüssel ohne Kaskade; 547 → 409 (Zahl neu gelesen). Haken `_nachDemZaehlen` für die deterministische Probe.
- **Zuordnungen setzen**: Recht → Körper → `Zuordnungsliste` und je Eintrag `Remotepfad` (rein) → Transaktion: Anwendungs-Zeile sperren (dieselbe Sperre wie Herkunft/Entfernen aus `karte/108`), Remote-Kürzel → Ids auflösen und die Remote-Zeilen sperren (`UPDLOCK, HOLDLOCK`, aufsteigend nach Id); fehlt eines → 400 `anwendung.remote-unbekannt` → `DELETE` + `INSERT` der Liste → Lesen der Antwort in derselben Transaktion → Protokollzeile `anwendung.remotes-gesetzt kuerzel=… anzahl=…`.
- **Anwendung entfernen**: Herkunft-Prüfung aus `karte/108` zuerst (409 `anwendung.verwendet`), dann die Zuordnungen der Anwendung löschen, dann die Anwendung — eine Transaktion. Zuordnungen sind Teil der Anwendung und halten sie nicht fest.
- **Lesen**: `Anwendungsauskunft.LiesAsync()` liest Anwendungen und Zuordnungen samt Basis in **einer** Abfrage (`LEFT JOIN AnwendungRemote … JOIN GitRemote`); `Klonadresse.Bilde` im Speicher. Kein Lesen je Anwendung (N+1).

### Protokoll und Sicherheit

- Protokollzeilen nennen Kürzel, Anzahl und Code — **nie** Name, Basis oder Pfad (Fremdtext nur als Länge oder Kennung; die Basis ist nach der Regel kein Geheimnis, aber ein abgewiesener Wert könnte eines sein): `remote.abgewiesen grund=remote.basis-zugangsdaten laenge=…`.
- Kein Topic-Code auf Netz, Prozess, Dateisystem, Git (Abhängigkeitstest des Topics bleibt, gilt auch für `Remotes/`); Socket-Probe wie I0024: ein lauschender Socket auf Host und Port der Basis sieht nach Anlegen, Ändern, Zuordnen und Lesen keine Verbindung.
- Oberfläche: Basis, Pfad und Klon-Adresse als Text (`textContent`), nie als `<a href>`; „Kopieren“ ist erlaubt (Zwischenablage, keine Navigation).

### Oberfläche (Artboard D0004 vor dem Bau, gestalter, Freigabe PO)

- Neuer Abschnitt „Git-Remotes“: Liste (Kürzel in Festschrift, Name, Basis als Text, Zahl der Anwendungen), leer, lädt, Ladefehler, Anlegen/Ändern mit Hilfetext zu Form und „keine Zugangsdaten“, beim Ändern von Basis oder Kürzel der Hinweis „wirkt auf N Anwendungen“, Entfernen mit Bestätigung, 409 „von N Anwendungen verwendet“ in der Zeile, 400 je Feld (eigener Satz für `remote.basis-zugangsdaten`).
- Abschnitt „Anwendungen“: in der Liste die Klon-Adresse als Text mit „Kopieren“; im Dialog „Ändern“ (oder eigenem Dialog „Remotes“, Wahl des gestalter) die Zeilen der Zuordnungen: Remote-Auswahl, Pfad, „klonen von“ als Radiogruppe, Vorschau der zusammengesetzten Adresse als Text, Hinzufügen/Entfernen einer Zeile. Die Vorschau ist reine Verkettung; die Prüfung macht nur der Server (eine Regel, eine Sprache — keine Grenzwert-Abweichung zwischen Browser und Server).

## Erprobt

Grammatik als Wegwerf-Skript (`gemeinsam/scratchpad/arch-203/adressprobe.py` der Factory, Python-Standardbibliothek, nicht im Projekt): 38 Basis-Fälle (gültig: `ssh://gitnas/srv/git/`, `git@github.com:organisation/`, `git@github.com:`, `https://github.com/organisation/`, `ssh://git@gitnas:2222/srv/git/`, `ssh://[fe80::1]/git/`, genau 500 Zeichen; Zugangsdaten: `https://user:pass@…`, `https://ghp_token@…`, `ssh://git:geheim@…`, `git:geheim@github.com:o/`, `https://user%3Apass@…`; ungültig: `http://`, `git://`, `file:///`, `ext::sh`, `fd::3`, `ssh://-oProxyCommand=touch/`, fehlender End-`/`, `..`, `//`, `?`, `#`, `%2F`, Rand- und Binnenleerraum, `gitnäs`, U+202E, `gitnas:srv/` ohne Benutzer, `c:/repos/`, `/srv/git/`, Port 99999, Segment `-x`, leer, 504 Zeichen, Label mit 64 Zeichen), 17 Pfad-Fälle (`kanbanD.git`, `organisation/kanbanD.git`, `~stefan/repo.git`, genau 200 Zeichen gültig; `../etc/passwd`, `/x`, `a//b`, End-`/`, `-oProxyCommand=x`, Leerraum, `.hidden`, `a:b`, `a?b`, `känban`, leer, 201 Zeichen ungültig) und 3 Zusammensetzungen: alle grün. Ein erster Lauf war an zwei Stellen rot und hat die Reihenfolge geklärt: `%` allein ist „ungültig“, nicht „Zugangsdaten“; Zugangsdaten erkennt nur das `@` in der Userinfo.

Auslegung durch `git ls-remote` mit einer `ssh`-Attrappe (keine Verbindung): `ssh://gitnas/srv/git/kanbanD.git` → Host `gitnas`, Pfad `/srv/git/kanbanD.git`; `git@github.com:organisation/kanbanD.git` → `git@github.com`, `organisation/kanbanD.git`; `ssh://git@gitnas:2222/srv/git/kanbanD.git` → `-p 2222`, `git@gitnas`; `ssh://gitnas/~stefan/repo.git` → `~stefan/repo.git`. Die Zusammensetzung „Basis + Pfad“ ergibt genau die Adressen, die `git` so versteht, wie die Karte sie meint.

## Konsequenzen

**Positiv:**
- Agenten lesen die Klon-Adresse mit ihrem Key über einen Weg; ein Umzug eines Remotes ist eine Änderung.
- Die Betreiber-Regel gilt ohne Ausnahme; das Kürzel eines Remotes ist änderbar, ohne dass eine zweite Tabelle geschrieben wird.
- Die Lesestelle `Anwendungsauskunft` bleibt eine; I0078, I0108, I0122 lesen unverändert.

**Negativ / Inkauf zu nehmen:**
- `GET /api/anwendungen` wird für Keys geöffnet — damit lesen Agenten auch Name und Repository-Text (ADR-0040 Frage 3 hatte das schon so entschieden, der Bau hatte es vertagt).
- Zwei Texte nebeneinander: freier Repository-Text und Klon-Adresse (Frage 3).
- Der Bau, der zuerst nach `main` kommt (#108 oder #203), legt das Entfernen der Anwendung an; der zweite ergänzt es (Herkunft prüfen, Zuordnungen löschen).

**Durchsetzung:**
- Schemaregel (ADR-0049) prüft die beiden neuen Fremdschlüssel ohne Änderung.
- Abhängigkeitstest des Topics schließt `Remotes/` ein.
- Abtasttest „jeder Weg unter `/api/git-remotes` und `/api/anwendungen`“: Key an GET 200, an jedem schreibenden Weg 403; Liste der Wege aus der Routentabelle (`ApiWege`), nicht aus Beispielen.
- Grammatik-Tabelle aus „Erprobt“ als Einheitstest (rot gegen eine Regel ohne Zugangsdaten-Prüfung).

**Folgeentscheidungen / Aufgaben:**
- [ ] Interactions für Remote-Register, Zuordnungen samt Lesen mit Key, und die zwei Masken (Übergabe an den planer).
- [ ] Artboard D0004: Abschnitt „Git-Remotes“ und Zuordnungen im Abschnitt „Anwendungen“ (gestalter, Freigabe PO).
- [ ] Angriffsmatrix vor dem Bau (security-reviewer; Kandidaten in der Übergabe).
- [ ] Zusammenführung mit `karte/108` beim Entfernen der Anwendung (wer zweiter merged).

## Pre-Mortem

- *Gescheitert, weil* ein Agent `git clone <adresse>` ohne `--` ausführte und eine Adresse mit `-` begann. Gegenmittel: Grammatik lässt keinen Wert mit `-` beginnen (Basis beginnt mit Schema oder Benutzer, Segmente nie mit `-`); API-Beschreibung nennt `git clone --`. Früh-Indikator: ein Fall `-…` in der Grammatik-Tabelle wird grün angenommen.
- *…weil* jemand ein Token in die Basis schrieb und es an alle Keys ging. Gegenmittel: `remote.basis-zugangsdaten` mit eigenem Satz in der Maske, nie Basis im Protokoll. Rest-Risiko: Token als Pfadsegment — Hinweistext. Früh-Indikator: Fragen „wie gebe ich das Passwort mit“.
- *…weil* das Ändern der Basis still alle Agenten umleitete und keiner es merkte. Gegenmittel: Hinweis „wirkt auf N Anwendungen“ vor dem Speichern, Protokollzeile `remote.geaendert`. Früh-Indikator: Klonfehler von Agenten nach einer Änderung.
- *…weil* Browser und Server die Adresse unterschiedlich prüften. Gegenmittel: der Browser prüft nicht, er zeigt die Antwort des Servers am Feld.
- *…weil* ein Remote im Wettlauf mit einer Zuordnung verschwand (verwaiste Zuordnung oder 500). Gegenmittel: Sperrfolge Remote → Zuordnungen, Fremdschlüssel ohne Kaskade, 547 → 409, Probe mit Haken (20 Wiederholungen, Positivkontrolle).
- *…weil* der Lesepfad je Anwendung einzeln Zuordnungen nachlud. Gegenmittel: eine Abfrage mit Join; Zähler der Abfragen im Integrationstest (1 Abfrage bei 1, 10, 50 Anwendungen).

## Offene Fragen (mit Empfehlung; bis zur Antwort gilt die Empfehlung)

1. **Kürzel eines Remotes änderbar?** (product-owner) Empfehlung: ja, im selben Dialog wie Name und Basis, mit dem Hinweis „wirkt auf N Anwendungen; Agenten, die das Kürzel lesen, sehen das neue“ — alle Verweise hängen an der Id (Betreiber-Regel 2026-12-02); keine Altkürzel-Tabelle, weil nichts außerhalb von kanbanE das Remote-Kürzel als Schlüssel braucht (die Agenten nehmen `klonAdresse`).
2. **Je Remote höchstens ein Pfad je Anwendung?** (product-owner) Empfehlung: ja; eine Anwendung ist ein Repository, auf jedem Remote liegt es einmal.
3. **Repository-Text neben den Zuordnungen?** (product-owner) Empfehlung: bleibt unverändert als freie Notiz, keine Übernahme (ein freier Text lässt sich nicht verlässlich in Basis und Pfad zerlegen); die Maske ordnet ihn als „Notiz“ unter die Zuordnungen; ob er später entfällt, entscheidet der PO nach Gebrauch.
4. **Nur ASCII in Host und Pfad, kein `http://`, kein `git://`?** (security-reviewer, dann product-owner) Empfehlung: ja — unverschlüsselte Transporte und IDN-Homoglyphen sind in einer Adresse, die Agenten blind ausführen, ein Risiko ohne heutigen Bedarf.
5. **Pflege der Zuordnungen auch für Board-Administratoren?** (product-owner) Empfehlung: nein, nur Superadmin (wie das ganze Register, ADR-0040).

## Quellen / Bezüge

- Bausteine: [A00089 Anwendungsregister](../Architektur/A00089-anwendungsregister.md) (primär), [A00003 Host und API](../Architektur/A00003-host-und-api.md), [A00091 API-Keys](../Architektur/A00091-api-keys.md), Aspekte [X00006 Konfiguration und Geheimnisse](../Architektur/Aspekte/X00006-konfiguration-und-geheimnisse.md), [X00013 Darstellung fremden Textes](../Architektur/Aspekte/X00013-darstellung-fremden-textes.md), [X00007 Transaktionen und Nebenläufigkeit](../Architektur/Aspekte/X00007-transaktionen-und-nebenlaeufigkeit.md)
- Vorher: [ADR-0040](0040-register-der-anwendungen-pflegen-eigene-tabelle-kuerzel-fest-repository-text-nie-aufgerufen-lesen-fuer-jeden-pflegen-nur-superadmin-und-entfernen-nur-ohne-gebundene-boards.md), [ADR-0049](0049-verweise-per-primaerschluessel-zustaendige-per-person-id-anwendung-mit-surrogat-id-ereignisse-neu-per-id-altform-bleibt-schemaregel-als-architekturtest.md); Herkunft per Anwendungs-Id auf `karte/108` (I0108); Kürzel einer Anwendung ändern #212 (I0201) — unberührt, weil Zuordnungen per Id hängen
- Git-Dokumentation „GIT URLS“ (`git help clone`, Abschnitt GIT URLS): Formen `ssh://[user@]host[:port]/path`, scp-Form `[user@]host:path`, Transport `<transport>::<address>`; geprüft mit `git ls-remote` und `GIT_SSH`-Attrappe am 2026-12-03
