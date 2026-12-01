# ADR-0043: Benutzerverwaltung im Browser — Liste (Superadmin) und Suche (jeder Angemeldete) als zwei Wege, Passwort neu setzen beendet alle Sitzungen, Löschen als Stilllegen in einer Transaktion, eigenes Topic `Benutzerverwaltung`

**Status**: Akzeptiert
**Datum**: 2026-12-01
**Entscheider**: Claude (autonom, architekt, Auftrag Director, Karte #188 gemeinsam mit #20 und #21)
**Kontext-Anforderung**: R00012 (Benutzer anlegen, Abschnitt Maske); WBS I0019, I0020, I0021, I0017, I0087, I0134; Auftrag Abschnitte „Superadmin“, „Personen“, „API-Keys“; Vision Leitplanken 2, 6, 7, 11, 12
**Erprobt durch**: — (jede Festlegung ist am Bau prüfbar; die Wettläufe belegen Integrationstests mit Haken)
**Ergänzt**: ADR-0020 (Punkt 9: ein Ereignis `benutzer.angelegt` kommt jetzt hinzu), ADR-0035 (die dort zurückgestellte Anzeige der Benutzer-Historie), ADR-0042 (Löschen: Keys werden widerrufen, nicht gelöscht), ADR-0014, ADR-0018, ADR-0019

## Kontext

Der Superadmin kann Benutzer nur über `POST /api/benutzer` anlegen; eine Maske gibt es nicht, der Eintrag „Benutzer“ der Instanz-Einstellungen steht ausgegraut (`Source/KanbanE.Web/wwwroot/index.html:224`, `:232`). Die Maske war in R00012 und A00051 „nach dem Artboard“ zurückgestellt, ohne Karte. Der Betreiber will die Benutzerverwaltung in einem Zug: Liste, Anlegen (I0019), Passwort neu setzen (I0020) und Löschen (I0021). Zusätzlich fehlt für das Einladen (I0087, Vorlage `BoardRechte.html` „Benutzer suchen“) jede Lesestelle für Benutzer. Belege:

- Es gibt **keinen** lesenden Weg an `/api/benutzer` (`Source/KanbanE.Web/Benutzer/Benutzerendpunkt.cs`: nur `MapPost`).
- Vorlage `Dokumentation/Auftrag/Wireframes/Instanz.html:333–347`: Liste mit Name, Anmeldename, Boards („12, Admin auf 5“), API-Keys, Zustand („aktiv“, „muss Passwort ändern“, „gelöscht, Person stillgelegt“), je Zeile „Passwort setzen“ und „Löschen“; der gelöschte Benutzer **bleibt in der Liste** mit dem Hinweis „Board „Altsystem“ verwaltest du, bis ein Admin benannt ist“.
- `dbo.Benutzer` wird von Fremdschlüsseln gehalten: `Aufgabe.AngelegtVon/GeaendertVon` (`0006_aufgabe.sql:16–17`), `BoardInfo`, `Ablage`, `Signal`, `Klassenvorgabe`, `BoardRecht`, `BoardNutzung`, `Person.AngelegtVon`, `Benutzer.AngelegtVon`, `Sitzung`. `BenutzerEreignis` und die Ereignisse tragen die Benutzer-Id ohne Fremdschlüssel (ADR-0014, ADR-0035).
- ADR-0042: Instanzwege des Superadmin gelten nur mit Sitzung, nie mit Key; ein gelöschter Benutzer entwertet seine Keys; Passwort ändern oder zurücksetzen lässt Keys bestehen.
- ADR-0020 Punkt 5: Erstpasswort mit `MussPasswortAendern = 1`, Durchsetzung I0017 (heute nur geschrieben, nie gelesen: `Benutzer/BenutzerRepository.cs:29–34`); Passwort wird vom Superadmin gewählt, nie vom Server erzeugt.
- ADR-0018: eigenes Passwort ändern über `PUT /api/wer/passwort` (bisheriges Passwort nötig, aufrufende Sitzung bleibt), bewusst **getrennt** vom Zurücksetzen durch den Admin (kein Weg mit zwei Rechtefragen auf einer Adresse).
- ADR-0035: `dbo.BenutzerEreignis` (nur anhängen, `BenutzerId NULL` = Server); „Historie ohne Anzeige, die kommt mit I0020/I0021“.
- Einmal-Superadmin: gefilterter Unique-Index `UX_Benutzer_EinSuperadmin` (`0002_benutzer_und_sitzung.sql:15`); es gibt nie einen zweiten Superadmin.
- Jeder Angemeldete kann ein Board anlegen und ist dann dessen Administrator (I0049): „Administrator irgendeines Boards“ trennt keine Benutzergruppe.
- Mengengerüst: Personen mit Agenten ≤ 300 (ADR-0020, I0106), 10–20 gleichzeitige Nutzer, API p95 < 300 ms (Vision Leitplanke 8, 12).

Qualitätsszenarien, die den Schnitt treiben:

1. **Zugangsentzug** — Nach dem Commit von „Passwort neu setzen“ bzw. „Löschen“ gelingt keine Anfrage mehr mit einer alten Sitzung (401), keine Anmeldung mit dem alten Passwort bzw. überhaupt, kein Key des gelöschten Benutzers (401); eine zum Zeitpunkt des Commits laufende Anmeldung erzeugt **keine** Sitzung mehr (deterministische Probe mit Haken zwischen Passwortprüfung und Sitzungsanlage); ein offener Ereignisstrom endet spätestens mit dem nächsten Herzschlag (≤ 20 s, A00081).
2. **Lesbarkeit der Spuren** — Nach dem Löschen bleiben 100 % der Aufgaben, Ereignisse und Zuständigkeiten, die den Benutzer oder seine Person nennen, mit Kürzel und Name lesbar; kein Verweis wird leer.
3. **Integrität unter Wettlauf** — 20 gleichzeitige Löschaufrufe für denselben Benutzer ergeben genau eine Löschung, 19 mal 409 `benutzer.geloescht`, keine Verklemmung (kein SQL-Fehler 1205), und Löschen gegen gleichzeitiges „Recht vergeben“ lässt kein Recht für einen Gelöschten zurück.
4. **Offenlegung** — Anmeldenamen sind die halbe Zugangsdaten; sie sehen nur der Superadmin (Liste) und der Benutzer selbst. Die Suche für das Einladen liefert nie einen Anmeldenamen, nie einen Gelöschten, nie mehr als 20 Treffer.
5. **Bedienbarkeit** — Liste mit 300 Benutzern ein Aufruf, p95 < 300 ms, 40 je Seite.

## Optionen

### Frage 1 — Lesestelle: wer liest, in welcher Form

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | **Ein Weg `GET /api/benutzer`, Antwortform nach Rolle** (Superadmin voll, andere minimal) | eine Adresse, ein Paar Tests | eine Adresse mit zwei Rechtefragen und zwei Formen — ein Fehler in der Verzweigung gibt Anmeldenamen und Zustand an jeden (derselbe Grund, aus dem ADR-0018 Passwort ändern und Zurücksetzen trennte) |
| **B** | **Zwei Wege: `GET /api/benutzer` (nur Superadmin, volle Verwaltungssicht, seitenweise) und `GET /api/benutzer-suche?q=` (jeder Angemeldete, Sitzung oder Key, nur `{kuerzel, name}`, höchstens 20)**. Gewählt | je Weg eine Rechtefrage und eine Form; die Suche hat keine Felder, die man nicht herausgeben dürfte; der Superadmin-Weg bleibt Instanzweg (nur Sitzung) | zwei Wege mit teilweise gleicher Abfrage; Suche ist ein Verzeichnis aller aktiven Benutzer, begrenzt nur durch die Trefferzahl |
| C | **Kandidatensuche am Board** (`GET /api/boards/{slug}/rechte/kandidaten?q=`, nur Administratoren des Boards) | Recht und Kontext stimmen mit dem Einladen überein | Der Schutz ist Schein: Administrator wird jeder Angemeldete durch ein eigenes Board (I0049), die Suche ließe sich über ein Wegwerf-Board nutzen; zusätzlich zwei Suchen mit Rechteprüfung und Boards-Topic liest `Benutzer` |
| D | **Wiederverwenden von `GET /api/personen` (I0135)** | ein Verzeichnis für Personen | nicht gebaut; Dialog D0015 hat kein Artboard; Personen ohne Benutzer (Agenten) sind nicht einladbar, ein Filter „hat Benutzer“ verrät, wer sich anmelden kann; Einladen wäre an eine noch ferne Karte gebunden |

Die Suche ist kein neues Geheimnis: Kürzel und Name der Personen sind instanzweit sichtbar (Zuständigenauswahl I0106, ≤ 300 Personen, ADR-0020). Sie liegt **nicht** unter `/api/benutzer/suche`, weil `suche` ein gültiges Kürzel ist (`^[a-z0-9]{1,8}$`) und `GET/PUT/DELETE /api/benutzer/{kuerzel}` die Adresse für diese Person beanspruchen würden (Wegekollision, 405 statt Treffer).

### Frage 2 — Löschen: was geschieht mit der Zeile

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | **Zeile hart löschen** (`DELETE FROM dbo.Benutzer`) | „weg ist weg“, Anmeldename wieder frei | zehn Fremdschlüssel verhindern es oder verlangen Kaskade bzw. `NULL`: „Aufgabe angelegt von …“ verliert den Urheber; widerspricht dem Fertig-Kriterium („Zeiten und Zuständigkeiten bleiben lesbar“) und dem Wireframe (Zeile bleibt in der Liste) |
| **B** | **Stilllegen: `Benutzer.GeloeschtAm` setzen, Zeile bleibt; Sitzungen gelöscht, Keys widerrufen, Boardrechte entzogen, Person stillgelegt, Ereignis angehängt — alles in einer Transaktion**. Gewählt | alle Verweise bleiben gültig und lesbar; der Zugang ist an **einer** Stelle zu (Auflösung, Anmeldung prüfen `GeloeschtAm IS NULL`); Spur nachvollziehbar; deckt Fertig-Kriterium und Wireframe | Anmeldename bleibt vergeben (Verwechslung mit späterem Namensträger ausgeschlossen, aber sichtbarer Nebeneffekt, Frage 1 an den PO); eine vergessene Prüfung `GeloeschtAm IS NULL` an einer neuen Abfrage wäre ein Fehler — dagegen der Abtasttest unten |
| C | **Anonymisieren** (Anmeldename, Name überschreiben) | Datenschutz-freundlich | zerstört die Lesbarkeit („Tom Klein“ in alten Aufgaben); die datenschutzrechtliche Frage ist eine eigene (Sammelkarte „Ohne Mensch nicht lösbar“), nicht eine Entscheidung dieser ADR |

### Frage 3 — Wo lebt die Fachlogik

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| A | **Alles im Topic `Benutzer`**; Boards und Personen als Ports (Schnittstellen in `Benutzer`, Umsetzung in `Boards`/`Personen`) | ein Topic für Benutzer | Löschen rührt `BoardRecht` (Boards), `Person` (Personen), Keys, Sitzungen: ein Aufruf von `Benutzer` in `Boards` ist ein Zyklus (ADR-0020 Entscheidung 4, B); Ports kehren die Richtung um, verstecken aber eine Abhängigkeit der Fachlogik hinter Schnittstellen, die nur eine Integration nutzt |
| **B** | **Neues Topic `Benutzerverwaltung`** (Integrationen `BenutzerLesen`, `Benutzersuche`, `PasswortSetzen`, `BenutzerLoeschen`), das `Benutzer`, `Personen`, `Boards` und `Ereignisse` ruft; jeder Eigner schreibt weiter seine Tabellen (`Benutzer.MarkiereGeloescht`, `Sitzungen.BeendeAlle`, `ApiKeys.WiderrufeAlle`, `Rechte.EntziehenAlle`, `Personen.Stilllegen`, je mit der Transaktion des Aufrufers). Gewählt | Datenhoheit unverändert; Abhängigkeitsrichtung eindeutig (`Benutzerverwaltung` kennt alle, niemand kennt sie); die Spalten „Boards“ und „API-Keys“ der Liste entstehen ohne Zyklus; ein Topic je Instanzfunktion wie `Signale`, `Klassenvorgabe`, `Ablage` | ein Topic mehr; die Operationen der Eigner müssen eine übergebene Transaktion annehmen (Muster `Personen.Anlegen(tx, …)`, ADR-0020) |
| C | **Löschfolgen asynchron über Ereignisse** (Boards und Personen reagieren) | lose Kopplung | Zeitfenster, in dem ein Gelöschter noch Rechte oder eine aktive Person hat; verletzt Leitplanke 7 (eine schreibende Aktion, eine Transaktion) |

### Frage 4 — Passwort neu setzen

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **`PUT /api/benutzer/{kuerzel}/passwort` `{neues}`, Superadmin; setzt `MussPasswortAendern = 1`, beendet alle Sitzungen des Ziels, schreibt `benutzer.passwort-gesetzt`; Keys bleiben**. Gewählt | passt zum Kriterium; Kürzel ist unveränderlich und eindeutig (ADR-0020), der Anmeldename steht nie im Pfad (Zugriffsprotokolle); getrennt vom eigenen Ändern (ADR-0018) | der Superadmin kennt das vergebene Passwort kurz (gewollt, wie beim Anlegen) |
| B | **Server erzeugt ein Passwort und zeigt es einmal an** | nie ein schwaches Passwort | Klartext in einer Antwort (ADR-0020 Variante 5 C aus demselben Grund verworfen); der Zielzustand „Passwort, das der Superadmin wählt“ ist im Kriterium gesetzt. Ein Knopf „Vorschlag erzeugen“ im Browser (Zufall aus `crypto.getRandomValues`) deckt den Bedarf ohne Serverweg |
| C | **Ein Weg für eigenes und fremdes Passwort** (ADR-0018 Variante B) | ein Weg | eine Adresse mit zwei Rechtefragen; der Superadmin könnte über seine eigene Sitzung sein Passwort ohne das bisherige setzen (Cookie-Diebstahl → Dauerzugang) |

Der Superadmin ist Ziel nur über den Notweg am Server (ADR-0035) oder das eigene Ändern (ADR-0018): `PUT /api/benutzer/sa/passwort` ergibt **409 `benutzer.superadmin-nur-notweg`**, ohne einen Hash zu rechnen.

## Entscheidung

**Gewählt: 1 B, 2 B, 3 B, 4 A.**

### Wege (alle nur mit Sitzung, außer der Suche)

| Aufruf | Wer | Antwort |
|---|---|---|
| `GET /api/benutzer?q=&seite=&proSeite=` | Superadmin, nur Sitzung | 200 `{eintraege: [{kuerzel, name, anmeldename, zustand, angelegtAm, geloeschtAm?}], seite, proSeite, gesamt}` |
| `GET /api/benutzer-suche?q=` | jeder Angemeldete, Sitzung **oder** Key (`.AuchMitKey()`, I0031 trägt sie in die Liste der Key-Wege ein) | 200 `{treffer: [{kuerzel, name}], mehr}` |
| `PUT /api/benutzer/{kuerzel}/passwort` `{neues}` | Superadmin, nur Sitzung | 204 |
| `DELETE /api/benutzer/{kuerzel}` | Superadmin, nur Sitzung | 200 `{kuerzel, verwaisteBoards: [{slug, titel}]}` |
| `GET /api/benutzer/{kuerzel}/verlauf?limit=` | Superadmin, nur Sitzung | 200 `{eintraege: [{zeitpunkt, art, durch, zusatz}]}`, neueste zuerst, `limit` 1–100, Vorgabe 20 |
| `POST /api/benutzer` | Superadmin, nur Sitzung | unverändert (ADR-0020) |

**Reihenfolge der Abweisungen** (jeder Weg, soweit er sie hat): 401 `anmeldung.erforderlich` → 403 `anmeldung.sitzung-erforderlich` (Key an Instanzweg, ADR-0042) → 403 `recht.fehlt` (`Instanzrecht.DarfBenutzerVerwalten`, **vor** dem Lesen von Körper und Abfrage) → 415 `anfrage.kein-json` → 413 `anfrage.zu-gross` → 400 (Form) → 404 `benutzer.unbekannt` → 409. Ein Hash entsteht erst nach 404/409 und nach der Formregel.

- **Liste**: `q` (Teilzeichenkette in Name, Kürzel, Anmeldename; nach Trimmen 0–64 UTF-16-Einheiten, ohne Steuerzeichen, LIKE-Zeichen `% _ [` werden maskiert; `suche.ungueltig`, 400), `seite` ≥ 1, `proSeite` 1–100, Vorgabe 40 (dieselben Grenzen und Fehlercodes wie `GET /api/boards`, A00028). Reihenfolge: aktive zuerst, dann `Name`, dann `Kürzel` (Gleichstand eindeutig). `zustand`: `aktiv` | `muss-passwort-aendern` | `geloescht`. Mit I0087 und I0028 kommen **nur neue Felder** hinzu: `boards: {anzahl, admin}` und `keys: {gueltig}` (Zahlen je Benutzer in je einer gebündelten Abfrage für die ganze Seite, keine Abfrage je Zeile). Nie ein Hash, nie ein Passwort, nie die Sitzung.
- **Suche**: `q` nach Trimmen 1–64 (leer ⇒ 400 `suche.ungueltig`: es gibt kein „alle auflisten“); trifft, wenn das Kürzel mit `q` beginnt **oder** der Name `q` enthält; Kürzel-Gleichheit zuerst, dann Name; nur Benutzer mit `GeloeschtAm IS NULL`; **höchstens 20**, die Abfrage liest `TOP 21` und meldet `mehr`. Felder nur `kuerzel` und `name`.
- **Passwort**: Regel 12–128 (A00021) **vor** jedem Hash (`passwort.zu-kurz`, `passwort.zu-lang`), Körper `{neues}` über `Jsonanfrage.LiesBegrenztAsync` (Bestand 16 KiB). Ablauf: Recht → Form → Ziel lesen (404; Superadmin ⇒ 409 `benutzer.superadmin-nur-notweg`; gelöscht ⇒ 409 `benutzer.geloescht`) → **ein** Hash → Transaktion: `UPDLOCK` auf der Benutzerzeile, Prüfung „nicht gelöscht“ unter der Sperre, `PasswortHash` ersetzen (**bedingungslos**, kein Vergleich auf den alten Hash: der Superadmin gewinnt gegen eine gleichzeitige Änderung), `MussPasswortAendern = 1`, **alle** Sitzungen des Ziels löschen (zählt `n`), `BenutzerEreignis` `benutzer.passwort-gesetzt` (`NeuerWert {"beendeteSitzungen":n}`) → Commit → danach (außerhalb der Transaktion) `Fehlversuchsbremse` für den Anmeldeschlüssel des Ziels zurücksetzen (sonst bleibt `jb` nach dem Vergessen und Raten gesperrt, obwohl der Superadmin ihm gerade ein Passwort gab). Keys bleiben (ADR-0042, Frage 1 an den PO unten).
- **Löschen**: Ziel `IstSuperadmin` ⇒ 409 `benutzer.superadmin-nicht-loeschbar` (deckt „sich selbst“ und „den letzten Superadmin“; zusätzlich `CK_Benutzer_Superadmin_nicht_geloescht` in der Datenbank). Transaktion in **dieser** Reihenfolge (Sperrreihenfolge Benutzer → Board → BoardRecht, auch für I0087): (1) `UPDLOCK` auf der Benutzerzeile, Prüfung „nicht gelöscht, nicht Superadmin“; (2) Sitzungen löschen; (3) Keys widerrufen (`WiderrufenAm`, Zeilen bleiben: „0 gültig“ im Wireframe; entfällt, solange die Tabelle fehlt); (4) `Rechte.EntziehenAlle(tx, benutzerId)` löscht die `BoardRecht`-Zeilen und liefert die betroffenen Boards, je Board ein `BoardEreignis` `recht.entzogen` (die Ereignisse des Boards nennen jeden Entzug); die **verwaisten Boards** sind die davon, die nun keine Stufe Administrator mehr haben; (5) `Personen.Stilllegen(tx, personId)` (Bau I0134, Spalte `StillgelegtAm`); (6) `GeloeschtAm = jetzt`; (7) `BenutzerEreignis` `benutzer.geloescht` (`NeuerWert {"beendeteSitzungen":n,"widerrufeneKeys":k,"entzogeneRechte":r,"verwaisteBoards":["altsystem"]}`). Nach dem Commit: Bremse zurücksetzen, `Ereignisverteiler` schließt die Ströme des Benutzers (best effort); wo das fehlt, endet jeder Strom am nächsten Herzschlag (≤ 20 s, A00081 prüft Sitzung und Sichtbarkeit). Die Antwort nennt `verwaisteBoards` für die Maske; **die Liste** zeigt in der Zeile des Gelöschten die Boards, die laut Ereignis verwaist wurden **und noch immer** keinen Administrator haben (Abfrage je Seite, ein Aufruf); der Superadmin verwaltet jedes Board ohnehin (ADR-0013: er hat keine Zeilen und sieht alles).
- **Anmeldename und Kürzel bleiben vergeben** (409 `benutzer.anmeldename-vergeben` bzw. `benutzer.kuerzel-vergeben` wie bisher); die Oberfläche erklärt es im Fehlertext des Anlegens.
- **Zugang der Gelöschten, an einer Stelle zu**: `Sitzung.Aufloesen` (Join `Benutzer`), `Schluesselaufloesung` (Join `Benutzer`), `Anmeldung` (`LiesBenutzerNachAnmeldename`: gelöscht = **unbekannt**, also Scheinhash, gleiche 401-Antwort und gleiche Zeit wie ein falscher Name) und die Sperre `SperreBenutzerWennHashUnveraendert` beim Anlegen der Sitzung prüfen `GeloeschtAm IS NULL`. Kein Zwischenspeicher der Auflösung (Keys und Sitzungen werden je Anfrage aus der Datenbank aufgelöst, ADR-0042; wer einen Zwischenspeicher einführt, ändert diese ADR).
- **Rechte an Gelöschte vergeben** verhindert I0087: `Gewaehren` sperrt die Zielzeile des Benutzers **vor** der Board-Zeile und weist einen Gelöschten ab (404 `benutzer.unbekannt`, dieselbe Antwort wie ein unbekanntes Kürzel). Die Suche liefert Gelöschte nie.
- **Historie**: `BenutzerEreignis` bekommt `benutzer.angelegt` (jetzt auch in `BenutzerAnlegen`, gleiche Transaktion wie Person und Benutzer, `BenutzerId` = Superadmin, `NeuerWert` `{"kuerzel":"jb"}`), `benutzer.passwort-gesetzt`, `benutzer.geloescht`; die Notweg-Zeile (ADR-0035) bleibt. Angezeigt wird sie über `GET /api/benutzer/{kuerzel}/verlauf` (`durch`: Kürzel und Name der handelnden Person, `null` = „Notweg am Server“; `zusatz`: nur die Zahlen aus `NeuerWert`, nie ein Hash). Nie ein Passwort.
- **Protokoll**: `benutzer.passwort-gesetzt kuerzel=<k>`, `benutzer.geloescht kuerzel=<k>`, `benutzer.verwaltung-abgewiesen grund=<kein-recht|ungueltig|unbekannt|superadmin|geloescht|kein-json|zu-gross>`; nie der Anmeldename, nie das Passwort (Probe „Markenwort im Log“).
- **Körpergrenze** (Gelerntes „Body-Grenze vor dem Bau“): nur `PUT …/passwort` liest einen Körper — Bestand `Jsonanfrage.HoechstgroesseInByte = 16 KiB` (`Source/KanbanE.Web/Jsonanfrage.cs`), erwartete Ablehnung 413 `anfrage.zu-gross`; Grenzprobe fürs Gate: `Content-Length: 16385` und ein chunked-Körper von 1 MiB als Superadmin → 413 (Speicher wächst nicht um die Körpergröße, Passwort unverändert); dieselben Körper als anderer Benutzer → 403 ohne Lesen. `DELETE` und `GET` lesen keinen Körper und ignorieren einen mitgesendeten.
- **Datenbank**: eine Migration (Nummer: nächste freie beim Bau) `ALTER TABLE dbo.Benutzer ADD GeloeschtAm DATETIMEOFFSET NULL` mit `CK_Benutzer_Superadmin_nicht_geloescht (IstSuperadmin = 0 OR GeloeschtAm IS NULL)`; `Person.StillgelegtAm` bringt I0134. Kein neuer Index (≤ 300 Zeilen).

### Datenhoheit

| Bestand | schreibt allein | `Benutzerverwaltung` ruft |
|---|---|---|
| `dbo.Benutzer` (Hash, `MussPasswortAendern`, `GeloeschtAm`) | `Benutzer` | `Benutzer.SetzePasswort(tx, …)`, `MarkiereGeloescht(tx, …)` |
| `dbo.Sitzung`, `dbo.ApiKey` | `Benutzer` (`Keys/`) | `BeendeAlle(tx, id)`, `WiderrufeAlle(tx, id, zeit)` |
| `dbo.BoardRecht`, Board-Ereignisse | `Boards` (`Rechte/`) | `EntziehenAlle(tx, benutzerId)` → betroffene Boards |
| `dbo.Person` | `Personen` | `Stilllegen(tx, personId)` |
| `dbo.BenutzerEreignis` | `Ereignisse` | `Haenge…An(tx, …)` |
| Liste, Suche, Verlauf (Lesen) | — | Lesefragen der Eigner; Zusammenstellung in `Benutzerverwaltung` |

### Oberfläche

Route `#/instanz/benutzer` (der ausgegraute Eintrag in der Navigation und in der Auswahl für schmale Fenster wird zum Link); Baustein `wwwroot/benutzer.js` und `benutzer.css` (A00093). Vorlage `Instanz.html`, Abschnitt „Benutzer“; das Artboard D0004 bekommt den Abschnitt „Benutzer“ (Liste, leer, lädt, Ladefehler, Anlegen mit Fehlern, Passwort setzen, Löschen mit Bestätigung, Zustand „gelöscht“) und die **Freigabe des PO**, bevor die Oberfläche gebaut wird. Fremder Text (Name) nur als Text (X00013); nach Erfolg wird das Passwortfeld geleert, nie im Verlauf gespeichert (`autocomplete="new-password"`).

### Schnitt in Karten und Reihenfolge

1. **#188** (zuerst nutzbar): Artboard → `GET /api/benutzer` + Liste → `GET /api/benutzer-suche` (für #87) → Maske „Benutzer anlegen“ mit `benutzer.angelegt`.
2. **#20**: `PUT …/passwort`, Maske „Passwort setzen“, `GET …/verlauf` mit Verlaufsanzeige. Braucht I0019; die Durchsetzung „muss ersetzen“ liefert I0017 (ohne I0017 prüft der Test das gesetzte Kennzeichen und den Zustand `muss-passwort-aendern` in der Liste).
3. **#21**: `DELETE …/{kuerzel}`, Maske „Löschen“ mit Zeile „gelöscht“ und Hinweis „verwaiste Boards“. Braucht I0019, I0087, I0134 und I0028 (Keys).
4. **I0087** (#87) nutzt die Suche (Braucht die Suche aus #188), nicht eine eigene.

Gründe gegen das Bündeln in eine Karte: eine einzige Karte wäre durch I0134 und I0087 gebunden und stünde erst am Ende im Browser; gegen „erst alle APIs, am Ende die Maske“: nichts Nutzbares bis zum Schluss. Jede Karte bringt ihren eigenen Teil der Maske mit; die Maske (Seitenrahmen, Liste, Dialograhmen) legt #188.

## Konsequenzen

- Neues Topic `Source/KanbanE.BL/Benutzerverwaltung/` (A00092) und Endpunkte in `Source/KanbanE.Web/Benutzerverwaltung/`; `Benutzerendpunkt` (nur Anlegen) bleibt. `Instanzrecht.DarfBenutzerVerwalten` ist die einzige Rechtefrage der Verwaltungswege; die Suche prüft nur „angemeldet“.
- `Benutzer` bekommt `SetzePasswort`, `MarkiereGeloescht`, die Filter `GeloeschtAm IS NULL` an Auflösung, Anmeldung und Sitzungssperre sowie `Sitzungen.BeendeAlle`; `Boards/Rechte` bekommt `EntziehenAlle` (und die Sperrreihenfolge für `Gewaehren`, I0087); `Personen` bekommt `Stilllegen` (I0134); `Ereignisse` bekommt drei Arten für `BenutzerEreignis`.
- A00021 verweist auf diese ADR, A00051 schließt die offene Frage zur Maske, A00052 nennt `Stilllegen` als Aufrufer, A00015 und A00003 nennen die neuen Wege, A00091 nennt „Widerruf beim Löschen“, X00003 nennt Zugangsentzug.
- Der Abtasttest „jeder Weg ist anonym, nur Sitzung oder auch Key“ (ADR-0042) deckt die fünf neuen Wege: vier nur Sitzung, die Suche mit Key.
- **Durchsetzung** (Makro für „Gelöschte haben keinen Zugang“): Architekturtest über die SQL-Texte des Topics `Benutzer` und `Benutzerverwaltung`: jede Abfrage, die `dbo.Benutzer` zur Anmeldung, Auflösung, Suche oder Auswahl liest, enthält `GeloeschtAm IS NULL`; Abfragen, die absichtlich alle lesen (Liste, Verlauf, Fremdschlüsselauflösung für Namen), stehen in einer benannten Ausnahmeliste. Ein neuer SQL-Text ohne Eintrag in einer der beiden Listen macht den Test rot.
- Offenes Fenster, benannt: ein offener Ereignisstrom lebt bis zum nächsten Herzschlag (≤ 20 s); ein gleichzeitig laufender Schreibaufruf mit gültiger Auflösung vor dem Commit endet normal (er war zum Zeitpunkt der Prüfung berechtigt).
- Bubble-Nummern: B0171 ist doppelt belegt (I0051 `Suchform` und die vorgehaltene Maske-Bubble von I0019); die Benutzermaske führt **neue** Nummern ab B0392 (Reservierung im Bericht; B0391 ist über `main` und alle `karte/*` die höchste).

## Pre-Mortem

- *Es ist gescheitert, weil* eine neue Abfrage über `dbo.Benutzer` den Filter `GeloeschtAm IS NULL` vergaß und ein Gelöschter wieder in der Suche, im Einladen oder gar in der Anmeldung auftauchte. Gegenmittel: der Abtasttest über alle SQL-Texte mit benannter Ausnahmeliste; Frühindikator: der Test ist rot, sobald jemand eine Abfrage ergänzt.
- *…weil* eine Anmeldung, deren Passwortprüfung vor dem Löschen oder Neusetzen lief, danach noch eine Sitzung bekam. Gegenmittel: `SperreBenutzerWennHashUnveraendert` prüft zusätzlich `GeloeschtAm IS NULL` unter `UPDLOCK`; deterministische Probe mit Haken zwischen Prüfung und Anlegen (nicht Threads mit Barrier).
- *…weil* ein gelöschter Name sich vom unbekannten Namen unterscheiden ließ (Antwort, Statuscode, Zeit) und Anmeldenamen erraten werden konnten. Gegenmittel: gelöscht = unbekannt (Scheinhash, eine Antwort); Abtastprobe mit Zeitvergleich als Kontrollpaar (kein Gate, Lastbeobachtung).
- *…weil* Löschen und Rechtevergabe sich verklemmten (SQL 1205) oder ein Recht für einen Gelöschten zurückließen. Gegenmittel: feste Sperrreihenfolge Benutzer → Board → BoardRecht, Wettlauftest 20 × Löschen gegen 20 × Recht vergeben mit Zählung der Zeilen von `BoardRecht` für den Gelöschten (0) und der 1205 (0).
- *…weil* der Superadmin sich oder die Instanz aussperrte (löschte sich, setzte sein Passwort ohne das bisherige). Gegenmittel: 409 für beide Fälle, `CK_Benutzer_Superadmin_nicht_geloescht`, Notweg bleibt der Weg für den Superadmin.
- *…weil* die Suche zum Verzeichnis mit Anmeldenamen wurde oder die ganze Menge in einem Aufruf lieferte. Gegenmittel: Felder `kuerzel`, `name`; `TOP 21`; Zähler der gelesenen Zeilen ≤ 21 über alle Suchtexte und Bestandsgrößen (1, 10, 300); leerer Suchtext 400.
- *…weil* ein Passwort in Protokoll, Antwort, Verlauf oder Fehlerseite stand. Gegenmittel: Markenwort-Test über alle Wege; `zusatz` des Verlaufs nur Zahlen.
- *…weil* die Maske den Namen als Markup darstellte (Name „<img onerror=…>“). Gegenmittel: X00013, Browserprobe mit Markenname in Liste, Dialog und Verlauf.

## Fragen an den PO (mit Empfehlung)

1. Bleibt der Anmeldename eines gelöschten Benutzers vergeben? Empfehlung: ja (wie das Kürzel; die Alternative, den Namen wieder freizugeben, lässt zwei Zeilen gleichen Namens zu und macht Protokolle und Verlauf mehrdeutig).
2. Soll „Passwort neu setzen“ die Keys des Benutzers widerrufen? Empfehlung: nein — „vergessen“ ist keine Kompromittierung, Keys sind Identitäten von Automatisierungen; wer Verdacht hat, löscht den Benutzer (alle Keys weg) oder widerruft einzeln (I0029); ein Superadmin-Widerruf fremder Keys wäre eine eigene Anforderung.
3. Darf jeder Angemeldete über `GET /api/benutzer-suche` Kürzel und Name aller aktiven Benutzer suchen (nicht nur Administratoren)? Empfehlung: ja — jeder wird durch ein eigenes Board Administrator, Kürzel und Name sind instanzweit sichtbar, Anmeldenamen kommen nie vor.

## Quellen / Bezüge

`Dokumentation/Auftrag/Wireframes/Instanz.html` (Abschnitt Benutzer), `BoardRechte.html`, `Anforderungen/R00012-benutzer-anlegen.md`, `Dokumentation/Planung/kanbane.md` (I0017, I0019–I0021, I0028, I0087, I0088, I0106, I0134), ADR-0007, ADR-0013, ADR-0014, ADR-0018, ADR-0019, ADR-0020, ADR-0021, ADR-0035, ADR-0042, A00015, A00021, A00028, A00051, A00052, A00081, A00091, X00002, X00003, X00013, `Source/KanbanE.BL/Benutzer/BenutzerRepository.cs`, `Source/KanbanE.BL/Migrationen/0002_benutzer_und_sitzung.sql`, `0004_person.sql`, `0006_aufgabe.sql`, `0008_benutzer_ereignis.sql`, `Source/KanbanE.Web/Benutzer/Benutzerendpunkt.cs`, `Source/KanbanE.Web/Strom/EreignisstromEndpunkt.cs:138–143`.
