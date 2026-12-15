# ADR-0072: Als Agent handeln — Wer-Kopf nur mit Key, in der Anmeldepflicht aufgelöst, Kürzel exakt, eigene Person oder jeder Agent, fünf eigene Fehlercodes, handelnde Person neben dem Benutzer, Historie nennt beides

**Status**: Akzeptiert — PO-Entscheidungen 1–10 vom 2026-12-11 eingearbeitet (`AI-Team/po-entscheidungen.md`, Zeilen „#32 I0032 (1)–(10)“); Frage 6 und 7 weichen vom ersten Entwurf ab (Frage 2 „Rand-Leerraum“, Frage 8, Festlegung 1 und 9)
**Datum**: 2026-12-11
**Entscheider**: Claude (autonom, architekt, Karte #32 I0032, Lauf 32-architekt-1)
**Kontext-Anforderung**: — (WBS I0032 Als Agent handeln, Zusatz aus #202 I0199; Auftrag Abschnitte „Identität“, „Regeln für Agenten“, „Agenten“; Vision Leitplanken 2, 6, 7, 11)
**Erprobt durch**: — (Bestand per Lesen belegt; jede Festlegung ist am Bau je Test prüfbar, keine Annahme braucht eine Wegwerf-Probe)
**Ergänzt**: ADR-0064 (Key-Wege, „bis I0032 wird der Kopf nicht ausgewertet“), ADR-0063 (Person der Handlung, Vermerk), ADR-0049 (altes Kürzel abweisen statt umleiten), ADR-0067 (Fortschritt: wer hat gesetzt) Festlegung 5 („Rechte lesen `Handelnde` nie“) bleibt; ADR-0101 (I0046) fügt die Agentensperre der Board-Einstellungen als erste Agentenregel über das Prädikat `HandeltAlsAgent` hinzu.

## Kontext

**Bestand (`main` 375e7f1a, gelesen 2026-12-11)**:

- **Key und Eigentümer**: `Anmeldepflicht` (Middleware vor dem Endpunkt) löst `Authorization: Bearer kbe_…` zu einem `AngemeldeterBenutzer` auf (`Zugang = Key`, `KeyId`), prüft `.AuchMitKey()` (sonst 403 `anmeldung.sitzung-erforderlich`) und die Passwortpflicht und legt den Benutzer in `HttpContext.Items`; die Endpunkte lesen ihn mit `BenutzerAus(kontext)`. `Schluesselaufloesung` vermerkt die letzte Nutzung (ADR-0063) **innerhalb** der Auflösung, mit `Keybenutzer.PersonId` — der Person des Eigentümers. 25 Datenwege nehmen einen Key (ADR-0064, feste Liste im Abtasttest `FalscheMethode.Keys.cs`); der Kopf `X-KanbanE-Wer` wird **nirgends gelesen** (ADR-0064 benennt das als offenes Fenster, R00103 K14 prüft „Kopf ändert nichts“).
- **Wer handelt, heute in der Datenbank**: `AufgabeEreignis`, `Spaltenwechsel`, `BoardEreignis` und die Ereignisse der Benutzer tragen `BenutzerId` **und** `PersonId` (nullable); `AufgabeKommentar` und `AufgabeTeilaufgabe` (angelegt/geändert) tragen beides (`NOT NULL`); `BoardInfo` trägt `GeaendertVonBenutzerId` und `GeaendertVonPersonId`; `ApiKey.ZuletztAlsPersonId`. **Nur den Benutzer** tragen `Aufgabe.AngelegtVonBenutzerId` / `GeaendertVonBenutzerId`, `Board.AngelegtVonBenutzerId`, `AufgabeAusgliederung.BenutzerId`, `Person.AngelegtVonBenutzerId`, `BoardTranskriptwert`, **`AufgabeFortschritt.GesetztVonBenutzerId`** (ADR-0067: Anzeige „von“ löst über `Benutzer → Person` auf).
- **Woher die Person kommt, heute zwei Wege**: (a) aus dem Wert `AngemeldeterBenutzer.PersonId`, den `EreignisRepository` (rund zehn Stellen), `Aufgabenanlegeschritt`, `KarteBewegen`, `BoardAnlegen`, `BoardInfoRepository` und die Rechte-Interactors in die Spalte schreiben; (b) **aus der Tabelle `dbo.Benutzer` per `JOIN`/`SELECT b.PersonId`** innerhalb des SQL: `KommentarRepository.HaengeAn`, `TeilaufgabenRepository` (drei Statements), `FortschrittRepository`/`AufgabenleseRepository` für „von“, `BoardInfoRepository` beim Lesen (`COALESCE(GeaendertVonPersonId, b.PersonId)`). Weg (b) kennt nur die Person des Benutzers; er würde mit I0032 stillschweigend `st` für `entw` schreiben.
- **Personen**: `dbo.Person` (`Id`, `Kuerzel` BIN2, `Name`, `Art` 1 Mensch / 2 Agent, `StillgelegtAm`, `AngelegtVonBenutzerId`); `dbo.Kuerzelregister` (jedes Kürzel, das je eine Person trug, `UQ`, `AbgeloestAm`; ADR-0049, #202 gebaut); `Benutzer.PersonId` (eindeutig). Der Superadmin ist die Person `sa` der Art Mensch. Das Lesen der Personenliste ist für jeden Angemeldeten offen (ADR-0044) — Kürzel, Name und Art sind kein Geheimnis gegenüber einem Key-Inhaber.
- **Fehlerform**: einheitlich `{fehler}`, 400 Form, 401, 403, 404, 409, 503; nie 422 (WBS I0034). Abweisungen schreiben `anfrage.abgewiesen` mit `grund`; die Protokollzeile trägt nie Rumpf oder Kopf (Leitplanke 11, A00036/A00037).
- **Zusagen, die I0032 einlösen muss**: R00054 („`X-KanbanE-Wer` mit einem stillgelegten Agenten → 403 `wer.stillgelegt`“), ADR-0049 und R00052 („altes Kürzel im Wer-Kopf abweisen“), Matrix I0196 (dieselbe Kürzelauflösung wie die Zuständigen, A1–A6 gelten dort unverändert), ADR-0063 und PO #30 („zuletzt als“ ab I0032 mit der gewählten Person), R00049 und R00102 („über Key von …“), Auftrag „Die Historie nennt beides“, I0044–I0046 und I0037 (Agentenregeln und Reservierung lesen **Art** und **Person** des Handelnden).

**Kräfte**: Der Kopf ist eine Aussage des Aufrufers über sich selbst — die einzige Stelle, an der ein Key mehr als eine Person sein kann; die Rechte bleiben die des Eigentümers (Auftrag: „nie mehr als sein Benutzer“). Ein Irrtum darf nie still zugunsten des Eigentümers ausgehen („Ich dachte, ich handle als `entw`“). Ein leerer oder doppelter Kopf ist bei Skripten der häufigste Fehler (`X-KanbanE-Wer: $AGENT` mit leerer Variable) und darf nicht als „kein Kopf“ gelten. Eine Factory arbeitet mit **einem** Key und rund zehn Rollen gleichzeitig (Auftrag „Software Factory“): jede Auswertung wirkt mehrfach je Sekunde.

## Optionen

### Frage 1 — Wo und für welche Aufrufe wird der Kopf ausgewertet

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **In `Anmeldepflicht`, direkt nach Key, Freigabe und Passwortpflicht, für jeden Aufruf mit Key an einem nicht anonymen Weg (Lesen und Schreiben); das Ergebnis steht im `AngemeldeterBenutzer`.** Gewählt | eine Stelle für alle 25+ Wege; ein neuer Weg erbt die Auswertung ohne Zutun; Fehler kommen vor dem Rumpf und vor jeder Rechteprüfung; ein Agent erfährt ein umbenanntes Kürzel schon beim ersten `GET`; `GET /api/wer` und jeder andere Leseweg zeigen dieselbe Person | ein ungültiger Kopf bricht auch einen Leseweg ab (gewollt) |
| B | Nur für schreibende Methoden (`POST`, `PUT`, `PATCH`, `DELETE`) | wörtlich „bei jedem schreibenden Aufruf“ | zwei Verhalten je Methode; `GET /api/wer` (Kriterium) brauchte eine Ausnahme; Leseweg mit Kopf würde „ignoriert“, ein Agent merkt den Fehler erst am ersten Schreiben |
| C | Im Endpunkt oder Interactor je Weg | feine Schnitte | ~25 Stellen, jede vergessene schreibt `st`; keine Durchsetzung außer Handarbeit |

### Frage 2 — Form des Kopfes

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Kopf `X-KanbanE-Wer` (Name ohne Beachtung der Schreibweise, wie jeder Kopf), Wert das Kürzel der Person, exakt wie gespeichert: 1–8 Zeichen aus `a–z0–9`, ordinal verglichen (Kürzelregel, BIN2, auch die Länge); höchstens einmal; leerer Wert, Leerraum im Inneren, Großbuchstaben, Zeichen außerhalb der Regel, zweimal gesendet oder mit Komma ⇒ 400 `wer.ungueltig`.** Gewählt | gleiche Regel und gleicher Vergleich wie die Zuständigen (Matrix I0196 A1–A6); „leer“ ist nie „nicht gesendet“; kein Kürzelwert gelangt unvalidiert in SQL, Protokoll oder Antwort | `ENTW` ist ein Fehler, kein Treffer auf `entw` (ein Agent mit falscher Schreibweise wird sofort laut) |
| B | Die Person-Id statt des Kürzels | überlebt Umbenennen | der Auftrag nennt das Kürzel; Agenten wüssten ihre Id nicht ohne Nachschlagen; ADR-0049 hat die Folge für den Kopf ausdrücklich als „abweisen“ entschieden |
| C | Großschreibung und Leerraum verzeihen | freundlich für Handarbeit | zwei Schreibweisen für dieselbe Person im Protokoll der Agenten; ein Sonderfall mehr im Vergleich (`MI`-Problem aus Matrix I0196) |

**Rand-Leerraum (PO 6, 2026-12-11)**: Leerraum am Anfang oder Ende des Wertes (`entw `, ` entw`) ⇒ 400 `wer.ungueltig` **in der Einheit und über HTTP/2**; über **HTTP/1.1 schneidet Kestrel den Rand-Leerraum ab**, der Wert gilt dann als das Kürzel ohne Leerraum (`entw`) — kein Sicherheitsverlust, denn der Wert ist nach dem Abschneiden ein gültiges Kürzel, und ob der Eigentümer als diese Person handeln darf, entscheidet Frage 3 unverändert. Alle übrigen Formfälle (leer, doppelt, Komma, Großbuchstaben, 9 Zeichen, `%65ntw`, Zeichen außerhalb `a–z0–9`) bleiben über **beide** Protokolle 400. Folge für die Prüfung: ein Kriterium „Rand-Leerraum ⇒ 400“ ist über HTTP/1.1 nicht prüfbar und gehört nur in die Einheit und in einen HTTP/2-Test.

### Frage 3 — Wen darf ein Key vertreten

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Die eigene Person des Eigentümers (Kopf gleich eigenes Kürzel ist erlaubt und gleich „ohne Kopf“) und jede aktive Person der Art Agent; nie eine andere Person der Art Mensch, auch keine ohne Benutzer („abgebildeter Mensch“).** Gewählt | wörtlich der Auftrag („eine Person der Art Agent oder der Benutzer des Keys selbst; als ein anderer Mensch kann ein Key nicht handeln“); eine Factory-Instanz handelt als ihre Rollen, auch wenn ein Mensch sie angelegt hat; die Zurechenbarkeit bleibt, weil die Historie den Eigentümer immer mitträgt; die Rechte bleiben die des Eigentümers, ein fremder Agent erweitert sie nicht | jeder Key-Inhaber kann in der Historie als irgendein Agent erscheinen (Verwechslungsgefahr, nicht Rechtsausweitung); die Agentenregeln (WIP, Spalten `human`) gelten dann für ihn — sie **schränken** ein |
| B | Nur Agenten, die der Eigentümer selbst angelegt hat (`Person.AngelegtVonBenutzerId`) | kein Auftritt unter fremdem Agentennamen | eine Rolle, die ein Mensch von Hand anlegt und die die Factory dann nutzt, wäre gesperrt; `AngelegtVon` ist keine Zuordnung, sondern ein Vermerk |
| C | Ausdrückliche Zuordnung Agent ↔ Benutzer (Tabelle, Pflege) | genaue Vertretung | eigener Baustein, eigene Maske, Rechte für die Pflege; der Auftrag kennt keine; Vision: keine Rechte unterhalb des Boards |

### Frage 4 — Fehlercodes

Eine Abweisung ist immer `{fehler: <code>}` byte-gleich je Code — der Kopfwert steht nie im Körper und nie in der Protokollzeile, das neue Kürzel eines umbenannten Agenten ebenfalls nicht.

| Fall | Status | Code | Begründung |
|---|---|---|---|
| Form (leer, doppelt, Großbuchstaben, fremde Zeichen, zu lang) | 400 | `wer.ungueltig` | Eingabeform, wie jede Form |
| Kein Treffer in `Person` und im Kürzelregister | 403 | `wer.unbekannt` | der Key darf nicht als diese Person handeln; 404 hieße „Weg unbekannt“ |
| Person der Art Mensch, nicht die eigene | 403 | `wer.keine-vertretung` | Auftrag: „als ein anderer Mensch kann ein Key nicht handeln“ |
| Agent ist stillgelegt (`StillgelegtAm`) | 403 | `wer.stillgelegt` | R00054-Zusage; zurückholen macht ihn wieder wählbar |
| Kürzel steht im Register als abgelöst (die Person heißt heute anders) | 403 | `wer.umbenannt` | eigener Code, nie Umleitung (ADR-0049, I0199); sagt dem Agenten „ich bin nicht mehr eingetragen“, ohne das neue Kürzel zu nennen |

Auflösungsfolge: Form → Person mit diesem Kürzel (`Art`, `StillgelegtAm`) → bei Fehlen das Register (abgelöst ⇒ `wer.umbenannt`, sonst `wer.unbekannt`). Ein altes Kürzel kann nie wieder an eine andere Person gehen (Register, `UQ`); darum ist „Treffer in `Person`“ immer die gemeinte Person.

**Warum kein Orakel**: Kürzel, Name und Art stehen jedem Angemeldeten in `GET /api/personen` offen; die Codes zeigen nur, was die Liste zeigt. Ohne gültigen Key sieht niemand die Codes (401 zuerst, Frage 1).

### Frage 5 — Kopf bei Sitzung

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Bei einer Sitzung wird der Kopf nicht gelesen und nicht geprüft; die handelnde Person ist die eigene (Auftrag: „im Browser ist die handelnde Person der angemeldete Benutzer“). `GET /api/wer` zeigt die Wirklichkeit.** Gewählt | der Bestand bleibt gültig: Matrix-Zeilen „Kopf ohne Wirkung“ (I0102 B9, I0104 B6, I0105 B9, I0106 A9, I0199 A7 …) behalten ihr Verhalten und ihre Antwort (404 wie B1, 403 wie A1); keine Antwort ändert sich für den Browser | ein Skript mit Cookie und Kopf glaubt, als `entw` zu handeln; Gegenmittel: Skripte nutzen Keys (Auftrag), `GET /api/wer` und die Beschreibung nennen es, die Historie nennt den Benutzer |
| B | Sitzung mit Kopf ⇒ 400 `wer.nur-mit-key` | der Irrtum wird laut | die Prüfung stünde vor der Rechteprüfung: jede Matrix-Zeile mit Kopf an einem Sitzungsweg ändert ihren Status (404/403 ⇒ 400), dutzende Probe-Erwartungen; der Browser sendet den Kopf nie |

### Frage 6 — Wie die handelnde Person durch den Code getragen wird

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **`AngemeldeterBenutzer` bekommt die Eigenschaft `Handelnde` (Wert `Handelnder`: `PersonId`, `Kuerzel`, `Name`, `Art`, `IstEigene`); die bisherige Eigenschaft `PersonId` heißt `EigenePersonId` (Person des Eigentümers) — die Umbenennung zwingt den Compiler, jede Lesestelle zu entscheiden. Schreiber nehmen `Handelnde.PersonId`; SQL, das die Person aus `dbo.Benutzer` ableitet (Weg (b)), bekommt sie als Parameter.** Gewählt | Rechte, Eigentum und Zugang bleiben am Benutzer (`Id`, `IstSuperadmin`), die Person ist ein eigener Wert; das Vergessen einer Stelle ist ein Übersetzungsfehler, nicht ein stiller Fehler; Agentenregeln (I0044–I0046) lesen `Handelnde.Art` ohne weiteren Zugriff | rund 15 Lesestellen und deren Tests wechseln den Namen; vier SQL-Stellen ändern ihr Statement |
| B | `PersonId` bedeutet ab jetzt „handelnde Person“, `EigenePersonId` kommt neu | die Schreiber bleiben unverändert | derselbe Name trägt je Zugang eine andere Bedeutung; ein Leser, der „die Person des Benutzers“ meint (Eigentum, Anzeige), liest still die falsche; die SQL-Stellen (b) ändern sich trotzdem |
| C | Eigener Parameter `Handelnder` an jedem Schreiber | Übersetzungszwang an jeder Signatur | Signatur-Änderung in ~25 Interactors und ihren Tests; zwei Werte (Benutzer, Handelnder), die auseinanderlaufen können |

### Frage 7 — Was gespeichert wird und was nicht

**Festlegung**: Der **Benutzer des Keys** steht überall dort, wo er heute steht (`BenutzerId`-Spalten, `AngelegtVon`, `GeaendertVon`, `BoardTranskriptwert`, `AufgabeAusgliederung`) — er ist der, der haftet. Die **handelnde Person** steht in jeder Zeile, die schon eine `PersonId` trägt (Historie, Spaltenwechsel, Kommentar, Teilaufgabe, Board-Info, Board-Ereignisse) — dort ändert sich nur der Wert, nicht das Schema. Neu: `AufgabeFortschritt.GesetztVonPersonId` (Fortschritt melden die Agenten am häufigsten; ohne Person zeigte „von“ immer den Eigentümer, ADR-0067 Festlegung 5). Migration: Spalte `NULL` anlegen, aus `Benutzer.PersonId` füllen (vor I0032 gab es keine andere Person, die Füllung ist wahr), `NOT NULL`, Fremdschlüssel auf `Person (Id)` (`0036`, Nummer erst beim Merge). Tabellen, die nur den Benutzer tragen und zur Anzeige keine Person brauchen, bekommen **keine** Spalte (Wiederholung ohne Nutzen): `Aufgabe`, `Board`, `Person`, `AufgabeAusgliederung`, `BoardTranskriptwert` — die Person der Handlung steht im zugehörigen Ereignis.

**Lesen**: Antworten, die „wer“ nennen (Kommentare, Fortschritt, Board-Info), bekommen additiv `ueber` (`{kuerzel, name}` des Eigentümers, `null` wenn Handelnder und Eigentümer dieselbe Person sind). Der Verlauf der Aufgabe (I0113) und das Lesen der Spaltenwechsel (I0043) tragen `ueber` ab ihrer Karte; die Spalten dafür (`BenutzerId` + `PersonId`) sind vorhanden.

### Frage 8 — Letzte Nutzung (ADR-0063), PO-Entscheidungen 5 und 7

**Reihenfolge (PO 7)**: Der Zeitpunkt „zuletzt benutzt“ wird nach **gültigem Key** vermerkt, **auch wenn Freigabe, Passwortpflicht oder Kopf abweisen** — wie im Bestand (`Schluesselaufloesung.cs:61`, der Vermerk liegt vor der Freigabeprüfung). Ein Dieb, der mit einem gestohlenen Key nur Abweisungen erzeugt, bliebe sonst in der Key-Liste unsichtbar; das Aufspüren ist der Zweck des Vermerks (R00102). „Handelte zuletzt als“ ändert **nur ein zugelassener Aufruf**, nie ein abgewiesener Kopf.

**Wahl: eine Schreibung je Key und Minute.** `Anmeldepflicht` löst den Key auf (ohne Vermerk), prüft Freigabe und Passwortpflicht, löst — nur wenn beide bestanden — den Kopf auf (reines Lesen), ruft danach **genau einmal** `VermerkeNutzung(key, personId?)` und erst dann gibt sie die erste Abweisung zurück oder den Aufruf frei; `personId` ist die Person des zugelassenen Aufrufs, bei jeder Abweisung `null`. Die Anweisung:

`UPDATE dbo.ApiKey SET ZuletztBenutztAm = @Minute, ZuletztAlsPersonId = COALESCE(@PersonId, ZuletztAlsPersonId) WHERE KeyId = @KeyId AND (ZuletztBenutztAm IS NULL OR ZuletztBenutztAm < @Minute)`

Folgen: (a) abgewiesener **erster** Aufruf der Minute schreibt nur den Zeitpunkt, die Person bleibt; (b) jeder spätere Aufruf derselben Minute, zugelassen oder nicht, schreibt nicht nach (Zähler bleibt 1); (c) zugelassener erster Aufruf schreibt Zeitpunkt und Person; (d) die Bedingung „Person gewechselt“ aus ADR-0063 entfällt — sie schriebe bei zehn Rollen an einem Key bei **jedem** Aufruf (A, B, A, B …), die Annahme „durch die Zahl der Agenten je Key begrenzt“ stimmte nicht. **Obergrenze für die Tests: höchstens 1 `UPDATE` je Key und Minute in jeder Mischung** aus zugelassenen und abgewiesenen Aufrufen (K15-Zähler ≤ 1).

**Benannte Schwäche**: ist der erste Aufruf einer Minute abgewiesen, zeigt „zuletzt als“ in dieser Minute die Person einer früheren Minute (bei einem Dieb ist das gewollt, bei einem Agenten mit Tippfehler im Kopf ein kurzer Irrtum); der Hinweis in der Maske sagt bereits „erster Aufruf der letzten Nutzungsminute“ (D0005, PO 11).

**Verworfen**: *höchstens zwei Schreibungen je Minute* (abgewiesener Erster schreibt den Zeitpunkt, ein späterer zugelassener Aufruf derselben Minute schreibt die Person nach). Genauer („zuletzt als“ zeigt dann die Person des ersten **zugelassenen** Aufrufs), aber zwei Bedingungen im `UPDATE` (Zeitpunkt noch nicht Minute oder Person leer), ein zweiter Zweig im Test und die Zusage „höchstens ein Schreiben je Key und Minute“ aus ADR-0063 fiele. Der PO hat die einfachere Fassung freigegeben, wenn sie reicht; sie reicht, weil der Hinweis eine Näherung auf die Minute ist (PO 5).

### Frage 9 — `GET /api/wer`

**Festlegung**: die flachen Felder bleiben (`anmeldename`, `kuerzel` = Benutzer, die Rechte, `zugang`, `passwortWechselErforderlich`, Vorlieben); additiv `person: {kuerzel, name, art}` (`art` `human` oder `agent`) — die handelnde Person, bei Sitzung und ohne Kopf die eigene, und `ueberKey: bool` (`true`, wenn die Person nicht die eigene ist). Die Rechte-Felder bleiben die des Benutzers; sie sagen nichts über Agentenregeln (die gelten je Weg, I0044–I0046). Antwort für `GET /api/wer` mit Kopf: dieselbe wie für jeden Weg — auch hier greifen die Fehlercodes aus Frage 4 (ein Agent prüft so sein Kürzel).

## Entscheidung

**Gewählt: 1 A, 2 A, 3 A, 4 (Tabelle), 5 A, 6 A, 7 (Festlegung), 8 (Vermerk nach dem Kopf, Bedingung nur je Minute), 9 (additiv).**

### Festlegungen

1. **Ort und Reihenfolge**: `Anmeldepflicht` prüft nach dem Ausweis in dieser Reihenfolge: 401 (Ausweis) → 403 `anmeldung.sitzung-erforderlich` (Freigabe) → 403 `passwort.wechsel-erforderlich` → **Kopf** (400 `wer.ungueltig`, 403 `wer.unbekannt`/`wer.keine-vertretung`/`wer.stillgelegt`/`wer.umbenannt`) → Endpunkt. Der **Nutzungsvermerk** (Frage 8) liegt zwischen Auflösung und Antwort: einmal nach gültigem Key, auch wenn eine der Prüfungen abweist (die Abweisung wird erst danach geschickt); der Kopf wird nur aufgelöst, wenn Freigabe und Passwortpflicht bestanden sind. Ein Aufruf ohne gültigen Ausweis lernt nie etwas über den Kopf. Anonyme Wege lesen den Kopf nicht.
2. **Auflösung** (`Handelndenaufloesung` im Topic Benutzer, [A00120](../Architektur/A00120-handelnde-person.md)): `AufloesenAsync(AngemeldeterBenutzer key, StringValues kopf, ct)` → `Handelnder | Abweisung(code)`; keine Datenbank vor der Formprüfung; je Aufruf höchstens eine Abfrage auf `dbo.Person` über den eindeutigen Schlüssel und, nur bei Fehlen, eine auf `dbo.Kuerzelregister`; **kein Zwischenspeicher** (Stilllegen, Umbenennen und Zurückholen wirken am nächsten Aufruf, wie der Widerruf in ADR-0062). Der Lesezugriff auf `Person` und `Kuerzelregister` geht über eine Lesefrage des Topics Personen ([A00052](../Architektur/A00052-personen.md)); die Vergleichsfunktion Kürzel → Person ist **dieselbe**, die Zuständige und Anwendungen nutzen (eine Funktion, Matrix I0196).
3. **Wert im Aufruf**: `Handelnde` an `AngemeldeterBenutzer` (Frage 6 A); `Anmeldepflicht` setzt sie je Aufruf — für Sitzung und ohne Kopf die eigene Person, mit gültigem Kopf die gewählte. Keine Eigenschaft hat einen stillen Vorgabewert für „fremd“; die eigene Person ist die einzige Vorgabe und sie ist die sichere. `EigenePersonId` bleibt für Eigentum und Anzeige.
4. **Schreibstellen**: jede Zeile mit Personenspalte nimmt `Handelnde.PersonId`; `KommentarRepository`, `TeilaufgabenRepository` (drei Statements), `FortschrittRepository` und die Lesestelle von `AufgabenleseRepository` bekommen die Person als Parameter statt `b.PersonId`; `BoardInfoRepository` liest `GeaendertVonPersonId`. Migration `0036` für `AufgabeFortschritt` (Frage 7). **Durchsetzung (Architekturtest, Quelltextabtastung wie die Schemaregel aus ADR-0049)**: in `KanbanE.BL` außerhalb von `Benutzer`, `Benutzerverwaltung` und `Personen` kommt `b.PersonId` bzw. `benutzer.EigenePersonId` in keinem `INSERT`/`UPDATE` und in keiner Schreibanweisung vor; eine Ausnahme ist eine benannte Zeile in der Liste des Tests.
5. **Rechte und Sichtbarkeit**: unverändert. Jede Rechteprüfung liest `Benutzer.Id`, `IstSuperadmin` und die Board-Rechte des Eigentümers; die Handelnden-Person wird **nie** für Rechte, Sichtbarkeit, Mandant oder `Instanzrecht` herangezogen (Architekturtest: kein Zugriff auf `Handelnde` in `Rechte` und `Instanzrecht`). Ein Agent als Handelnder erweitert nichts; seine **Art** löst ab I0044–I0046 zusätzliche Verbote aus (409 WIP, 403 Spalte `human`, 403 Board-Einstellungen) — diese Karten lesen `Handelnde.Art`.
6. **Ereignisstrom**: der Kopf wird beim Öffnen wie bei jedem Key-Aufruf ausgewertet (ein ungültiger Kopf öffnet keinen Strom); der Herzschlag prüft nur den Ausweis (A00115) und liest den Kopf nicht neu — ein Strom liest, die Person ist ohne Wirkung. Stromplätze zählen weiter je Benutzer.
7. **Protokoll**: `api.endpunkt` trägt zusätzlich das Feld `handelnde` (die **Id** der Person, nicht das Kürzel) bei Zugang Key; Abweisungen tragen nur den Code als `grund` (`anfrage.abgewiesen`) und `key.ausgewiesen`-Felder; der Kopfwert steht nie in einer Zeile (Leitplanke 11, Test der Abweisung A00037 um den Kopf erweitert, Positivkontrolle).
8. **API-Beschreibung**: der Kopf `X-KanbanE-Wer` steht in `GET /api/endpunkte` im Kopf `ausweis` (Form, Regeln, die fünf Codes, Beispiel) und in `info.description`/der Seite; in `openapi.json` als Parameter `in: header` an jedem Weg mit Key-Freigabe (`$ref`, wie die Alternativen aus ADR-0064) und mit den Antworten 400/403 je Weg. Der Beschreibungstest (A00063) prüft Dokument, Liste und Protokollzeile gegeneinander (Dokument und Wahrheit bleiben unabhängig).
9. **Vermerk und A00110**: Frage 8; `Schluesselaufloesung.AufloesenAsync` liefert den Keybenutzer ohne Nutzungsvermerk; `VermerkeNutzung(key, personId?)` läuft genau einmal je Aufruf, nach der Kopfauflösung und vor der Abweisung (`personId` nur bei zugelassenem Aufruf); eine Schreibung je Key und Minute, `COALESCE` hält die Person bei Abweisung.
10. **Betrieb**: keine Konfiguration, kein Start- oder Gesundheitsschritt; Fehlerpfad Datenbank nicht erreichbar bei der Auflösung des Kopfes ⇒ derselbe wie bei der Auflösung des Keys (500/503 nach Bestand, kein eigener Pfad); eine Abfrage mehr je Aufruf mit Kopf, keine ohne.

## Konsequenzen

- **Neu zu planen** (Vorschlag an den planer, vier vertikale Schnitte in dieser Reihenfolge): (1) *Kopf auflösen und `GET /api/wer`* — `Handelndenaufloesung`, `Handelnde` am Benutzer (mit der Umbenennung `EigenePersonId`), Fehler 400/403 unbekannt/Mensch, `person` und `ueberKey` in `GET /api/wer`, Kopf in der Beschreibung; Abnahme: „ohne Kopf handelt `st`“, „mit dem Kürzel eines anderen Menschen 403“, „`GET /api/wer` nennt Benutzer und Person“. (2) *Die Handlung trägt die Person* — alle Schreibstellen, Migration `0036`, die vier SQL-Stellen, Architekturtest; Abnahme: „Aufgabe mit `X-KanbanE-Wer: entw` anlegen ⇒ Historie nennt `entw` und `st`“, abgetastet über **alle** 25 Key-Schreibwege (Allquantor). (3) *Stillgelegt und umbenannt* — `wer.stillgelegt`, `wer.umbenannt` (Abnahme #202: `pk` → `pko`: `pk` abgewiesen mit eigenem Code, `pko` gelingt, nie Umleitung). (4) *Zeigen und vermerken* — `ueber` in den Leseantworten und im Aufgabenfenster, „zuletzt als“ (A00110). Jeder Schnitt ist einzeln lieferbar; (1) und (2) gehören an eine Karte, (3) und (4) können folgen.
- **Bestehende Erwartungen, die mit I0032 fallen oder umgeschrieben werden**: R00103 K14 („Kopf ändert nichts“) gilt nur noch für **Sitzung**; Matrix-Zeilen „Kopf ohne Wirkung“ an Key-Wegen werden Zeilen „Kopf wirkt“; Anforderungen und WBS schreiben planer und anforderungs-Rollen, nicht diese ADR.
- **Durchsetzung**: (a) Allquantor-Akzeptanztest je Key-Schreibweg mit Kopf (Person in jeder Personenspalte der Zeile ist `entw`, in keiner `st`, `BenutzerId` überall `st`); (b) Architekturtest „Person nie aus `dbo.Benutzer` abgeleitet“ (Festlegung 4); (c) Architekturtest „Rechte lesen `Handelnde` nie“ (Festlegung 5); (d) Abtasttest der Abweisungen: jeder Fall der fünf Codes an einem Lese- und einem Schreibweg byte-gleich, Positivkontrollen je Fall.
- **Sicherheitsmatrix vor dem Bau** (security-reviewer, Identität und Vertretung sind eine Grenze): Ziele je Weg und Fall — Kopf in jeder Schreibweise (`ENTW`, `entw `, ` entw`, `entw,entw`, zweimal, leer, `sa`, `sa` mit Sitzung, `%65ntw`, Unicode-Kürzel, 9 Zeichen, NUL und Steuerzeichen), Mensch ohne Benutzer, Agent mit gleichem Kürzel wie ein abgelöstes, Wettlauf Umbenennen/Stilllegen während des Aufrufs (der Aufruf sieht den Stand der Auflösung, die Zeile schreibt die aufgelöste Id), Kopf an anonymen Wegen und am Strom, Kopf ohne gültigen Key (401 zuerst, kein Lernen über die Codes), Massenzuweisung (`person`, `autor`, `benutzerId` im Körper ohne Wirkung — Zeile A9 der Matrix I0031 bleibt), Rechte-Ausweitung (Handelnder ohne Recht, Eigentümer mit Recht ⇒ gelingt; Handelnder mit „Recht“ aus Sicht eines anderen Benutzers ⇒ ohne Wirkung), Protokoll ohne Kopfwert, Key des Superadmin mit Kopf an den Instanzwegen (403 bleibt), `Handelnde` nie in Rechteprüfung (Mutant), Last: zehn Rollen am selben Key (Schreiben je Minute, Frage 8).
- **Pre-Mortem**:
  - *Es ist gescheitert, weil* eine Schreibstelle weiter `b.PersonId` aus `dbo.Benutzer` liest und `entw` in der Historie als `st` steht. Früh-Indikator: Allquantor-Test (a) rot. Gegenmittel: Umbenennung `EigenePersonId` (Compiler), Architekturtest (b).
  - *…weil* der Kopf `X-KanbanE-Wer:` leer gesendet und als „kein Kopf“ behandelt wurde (Skriptvariable leer). Früh-Indikator: Testzeile „leerer Wert ⇒ 400“ mit Mutant („leer = nicht vorhanden“). Gegenmittel: Festlegung 2 A, `StringValues.Count`.
  - *…weil* `Handelnde` in eine Rechteprüfung geriet und ein Agent mehr durfte als sein Eigentümer. Früh-Indikator: Architekturtest (c); Allquantor „gleicher Key, Kopf ändert die Antwort der Rechteprüfung nie“ (Statuscode und Körper gleich für jeden gültigen Kopf an Wegen ohne Agentenregel). Gegenmittel: Festlegung 5.
  - *…weil* die Auflösung zwischengespeichert wurde und ein stillgelegter Agent weiterlief. Früh-Indikator: Test „Stilllegen, nächster Aufruf desselben Keys ⇒ 403“. Gegenmittel: Festlegung 2 (kein Zwischenspeicher).
  - *…weil* der Vermerk bei jedem Rollenwechsel schrieb und die Datenbank unter einer Factory mit zehn Rollen litt. Früh-Indikator: Zähler der `UPDATE`-Aufrufe je Key und Minute (≤ 1) im Test mit wechselnden Personen und mit abgewiesenem Kopf als erstem Aufruf. Gegenmittel: Frage 8.
  - *…weil* das Kürzel eines umbenannten Agenten wegen Umleitung unter dem neuen Namen weiterarbeitete. Früh-Indikator: Abnahme #202 (Frage 4, `wer.umbenannt`). Gegenmittel: Auflösung ohne Umleitung, Register nur zum Abweisen.
- **Offenes Fenster, benannt**: Skripte mit Sitzung und Kopf handeln als der Benutzer (Frage 5 A); `GET /api/wer` und die Beschreibung machen es sichtbar.
- **Kein neues Muster nötig außer einem**: Identität und Vertretung neben dem Ausweis (Person an jeder Schreibstelle; Ableitung der Person im SQL; Standardwert) — siehe Bericht, Trainer-Anfrage.

## Entscheidungen des PO (2026-12-11, alle gleich der Empfehlung, keine richtungsweisend)

Quelle: `AI-Team/po-entscheidungen.md`, Zeilen „2026-12-11 | #32 I0032 (1)–(11)“; Bericht 32-product-owner-1.

| Nr | Frage | entschieden | wirkt in |
|---|---|---|---|
| 1 | Wen darf ein Key vertreten | eigene Person und jeden aktiven Agenten der Instanz, nie einen anderen Menschen (`wer.keine-vertretung`) | Frage 3 A |
| 2 | Wer sieht „über Key von …“ | alle mit Leserecht, nur Kürzel und Name des Eigentümers, nie Anmeldename oder Key | Frage 7 „Lesen“ |
| 3 | Nennt `wer.umbenannt` das neue Kürzel | nein | Frage 4 |
| 4 | Kopf bei Sitzung | nicht lesen, nicht prüfen | Frage 5 A |
| 5 | „Zuletzt als“ | Person des ersten Aufrufs der letzten Minute | Frage 8 |
| 6 | K3 Rand-Leerraum | 400 in Einheit und HTTP/2, über HTTP/1.1 gilt das Kürzel ohne Leerraum | Frage 2 „Rand-Leerraum“ |
| 7 | Zeitpunkt bei abgewiesenem Kopf | ja vermerken, Person nur durch zugelassenen Aufruf; **ich wähle eine Schreibung je Minute** | Frage 8, Festlegung 1 und 9 |
| 8 | E3: Kopfprüfung an `GET /api/wer` bei Passwortpflicht | ja, Reihenfolge 401 → Freigabe → Passwortpflicht → Kopf | Festlegung 1, Frage 9 |
| 9 | E4: offener Strom nach Stilllegung der vertretenen Person | läuft weiter; nächster Aufruf mit Kopf ⇒ `wer.stillgelegt` | Festlegung 6 |
| 10 | E5: `wer.umbenannt` verrät frühere Vergabe | ja (nur für authentifizierte Key-Inhaber; Unterscheidung von „unbekannt“ nach #202) | Frage 4 |

Frage 11 (Artboards D0011, D0005) betrifft das Modell nicht.

## Quellen / Bezüge

`Dokumentation/Auftrag/kanbanE-auftrag.md` (Abschnitte „Personen“, „Identität“, „Regeln für Agenten“, „Agenten“, „Software Factory“), Vision Leitplanken 2, 6, 7, 11, D00018 Agent, D00019 API-Key, WBS I0032, I0031, I0133, I0199, I0044–I0046, I0037, I0113, I0043, R00033, R00049, R00052, R00054, R00102, R00103, `AI-Team/po-entscheidungen.md` (#30 2026-12-08), ADR-0014, ADR-0020, ADR-0041, ADR-0042, ADR-0044, ADR-0049, ADR-0062, ADR-0063, ADR-0064, ADR-0067, ADR-0068, Matrix I0031 (A9), I0196 (A1–A6, Hinweis 2), I0199; `Source/KanbanE.Web/Anmeldung/Anmeldepflicht.cs`, `Anmeldeendpunkt.cs`, `Source/KanbanE.BL/Benutzer/AngemeldeterBenutzer.cs`, `Keys/Schluesselaufloesung.cs`, `Keys/ApiKeyRepository.cs`, `Aufgaben/Kommentare/KommentarRepository.cs`, `Aufgaben/Teilaufgaben/TeilaufgabenRepository.cs`, `Aufgaben/Fortschritt/FortschrittRepository.cs`, `Boards/Info/BoardInfoRepository.cs`, `Ereignisse/EreignisRepository.cs`, `Personen/PersonenRepository.cs`, Migrationen `0006`, `0022`, `0023`, `0026`, `0033`, `0034`.
