---
id: R00059
status: Neu
datum: 2026-12-03
---

# R00059: Anmeldung für einen abgebildeten Menschen einrichten

## Beschreibung

Ein abgebildeter Mensch (Person der Art Mensch ohne Anmeldung) soll selbst in kanbanE arbeiten. Der Superadmin richtet ihm auf der Seite „Personen“ eine Anmeldung ein: Anmeldename und Erstpasswort. Danach ist dieselbe Person mit demselben Kürzel ein Benutzer; ihre Zuständigkeiten bleiben unverändert an ihr, und beim ersten Anmelden muss sie ein eigenes Passwort wählen. Agenten, Personen mit Benutzer und stillgelegte Personen bekommen auf diesem Weg keine Anmeldung.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 2 „Benutzer mit Rechten je Board … ein Superadmin für die Instanz“ und Leitplanke 7 „die Historie wird nie geändert“: „Umwandeln“ verschiebt keine Daten, es legt nur die Anmeldung an die bestehende Person.

**Umwandeln heißt anmelden, nicht umziehen.** Die Benutzerzeile ist nur die Anmeldung an einer Person (ADR-0051). Alles, was an der Person hängt — Kürzel, Name, Zuständigkeiten, Verlauf —, bleibt an denselben Ids. Die Gegenrichtung („Anmeldung entziehen“) und die Wiedereinrichtung nach einem Entzug bringt Karte #200 mit eigenen Interactions; diese Anforderung deckt nur die Ersteinrichtung.

### Domänenbezug
- [Person](../Dokumentation/Domaenenwissen/D00040-person.md)
- [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md)
- [Anmeldename](../Dokumentation/Domaenenwissen/D00014-anmeldename.md)
- [Kürzel](../Dokumentation/Domaenenwissen/D00041-kuerzel.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)

## User Stories

### US-1
**Aus dem abgebildeten Menschen wird ein Benutzer**

Als Superadmin möchte ich der abgebildeten Kollegin `pk` „Paula Koch“, die bisher nur als Zuständige geführt wird, eine Anmeldung einrichten, damit sie ihre Aufgaben selbst bearbeitet und ihre bisherige Spur unter ihrem Kürzel bleibt.

**Szenario: Anmeldung einrichten**
- **Gegeben** der abgebildete Mensch `pk` „Paula Koch“ ist zuständig an „Login reparieren“ und „Testfall schreiben“ auf „Entwicklung“
- **Wenn** der Superadmin auf der Seite „Personen“ bei „Paula Koch“ „Anmeldung einrichten“ wählt, den Anmeldenamen `pkoch` einträgt, „Vorschlag“ für das Erstpasswort nimmt, es kopiert und einrichtet
- **Dann** ist der Dialog zu, die Zeile „Paula Koch“ trägt den Chip „Mensch“ statt „abgebildet“, und die Statuszeile nennt „Paula Koch“ und `pk`
- **Und** die Personenliste hat dieselbe Zahl Personen wie vorher, und der Verlauf von `pk` in der Benutzerverwaltung nennt „Anmeldung eingerichtet“ durch den Superadmin

### US-2
**Die neue Benutzerin findet ihre Arbeit wieder**

Als Paula Koch (`pkoch`) möchte ich mich mit dem Erstpasswort anmelden, ein eigenes Passwort wählen und danach meine Aufgaben sehen, damit ich ohne Neuanlage weiterarbeite.

**Szenario: Erstes Anmelden**
- **Gegeben** die Anmeldung aus US-1, und `mi`, Administratorin von „Entwicklung“, hat `pk` dort das Recht „bearbeiten“ gegeben
- **Wenn** `pkoch` sich mit dem Erstpasswort anmeldet
- **Dann** verlangt kanbanE zuerst ein eigenes Passwort, bevor es eine andere Seite zeigt
- **Und** nach dem Wechsel sieht `pkoch` auf „Entwicklung“ „Login reparieren“ und „Testfall schreiben“ mit `pk` als zuständig, und das Erstpasswort gilt nicht mehr

**Szenario: Nicht jede Person bekommt eine Anmeldung**
- **Gegeben** der Agent `entw` „Entwickler“, der Benutzer `jb` „Jonas Bauer“ und der stillgelegte abgebildete Mensch `hk` „Hanna Kurz“
- **Wenn** der Superadmin die Seite „Personen“ öffnet
- **Dann** trägt keine dieser drei Zeilen „Anmeldung einrichten“, die Zeile „Paula Koch“ (vor US-1) schon
- **Und** direkt gerufen kommen „ist ein Agent“, „hat einen Benutzer“ bzw. „ist stillgelegt“, und keine Anmeldung entsteht

### US-3
**Nur der Superadmin richtet ein, und Fehler stehen am Feld**

Als Benutzerin `mi` (kein Superadmin) darf ich niemandem eine Anmeldung einrichten; als Superadmin möchte ich bei falscher Eingabe sehen, was fehlt, damit ich ohne Neuanfang korrigiere.

**Szenario: `mi` darf nicht**
- **Gegeben** `pk` ist abgebildet
- **Wenn** `mi` die Seite „Personen“ öffnet
- **Dann** trägt keine Zeile „Anmeldung einrichten“
- **Und** ruft `mi` den Weg direkt, kommt „Recht fehlt“, und `pk` bleibt abgebildet

**Szenario: Anmeldename vergeben**
- **Gegeben** der Benutzer `jb` hat den Anmeldenamen `jbauer`
- **Wenn** der Superadmin für `pk` den Anmeldenamen `jbauer` einrichten will
- **Dann** steht am Feld „Anmeldename“ die Meldung, dass der Name vergeben ist, die Eingaben bleiben stehen, und `pk` bleibt abgebildet

**Szenario: Ausweg in „Benutzer anlegen“**
- **Gegeben** `pk` ist abgebildet
- **Wenn** der Superadmin in der Benutzerverwaltung einen Benutzer mit dem Kürzel `pk` anlegen will
- **Dann** nennt die Meldung „Kürzel vergeben“ den Ausweg, die Anmeldung auf der Seite „Personen“ einzurichten

### US-4
**Zweimal einrichten ergibt einen Benutzer**

Als Superadmin, der versehentlich in zwei Fenstern einrichtet, möchte ich, dass genau eine Anmeldung entsteht, damit `pk` nie zwei Zugänge hat.

**Szenario: Gleichzeitig eingerichtet**
- **Gegeben** `pk` ist abgebildet
- **Wenn** der Superadmin gleichzeitig `pkoch` und `paula` für `pk` einrichtet
- **Dann** gelingt genau eine Einrichtung, die andere meldet „hat einen Benutzer“, und es gibt genau einen Benutzer für `pk`

## Funktionale Anforderungen

- Der Superadmin richtet für eine aktive Person der Art Mensch ohne Benutzer eine Anmeldung mit Anmeldename und Erstpasswort ein; die Person behält Id, Kürzel, Name und Zuständigkeiten.
- Die neue Anmeldung trägt die Pflicht zum Passwortwechsel (R00039); ein Ereignis „Anmeldung eingerichtet“ nennt Benutzer und Superadmin per Id.
- Der Anmeldename folgt derselben Regel wie „Benutzer anlegen“ und ist über alle Benutzer eindeutig; das Erstpasswort folgt der Passwortregel (12 bis 128 Zeichen).
- Agenten, Personen mit Benutzer (auch der Superadmin), Personen mit gelöschtem Benutzer und stillgelegte Personen werden abgewiesen, ohne Änderung.
- Die Seite „Personen“ bietet die Einrichtung nur dem Superadmin und nur bei aktiven abgebildeten Menschen an; die Benutzerverwaltung nennt sie als Ausweg, wenn „Benutzer anlegen“ an einem vergebenen Kürzel scheitert. Der Ausweg lautet: „… richte seine Anmeldung auf der Seite „Personen“ ein.“ (Seitenname in Anführungszeichen wie überall).
- Nach einer Abweisung im Dialog, die den Stand der Person betrifft (hat Benutzer, stillgelegt, gelöscht, unbekannt, nicht bestätigt), lädt „Schließen“ die Liste neu, damit die Zeile den wahren Stand zeigt.
- Drei Wortlaute sind vom PO geändert (Artboards D0015 und D0004, ohne Nachzeichnen): `#anmeldung-einrichten-fehlgeschlagen` „Die Einrichtung konnte nicht bestätigt werden. Schließe den Dialog und prüfe in der Liste, ob die Anmeldung eingerichtet wurde.“; `#anmeldung-einrichten-stillgelegt` „Diese Person ist stillgelegt. Schließe den Dialog und prüfe ihren Status in der Liste.“; D0004 `#benutzer-409-kuerzel` mit dem Ausweg wie oben. Alle übrigen Wortlaute gelten wie gezeichnet (Zeilenaktion „Anmeldung einrichten“, Dialogtitel, Felder „Anmeldename“ und „Erstpasswort“, „Vorschlag erzeugen“, „Kopieren“, „Kopiert.“, Hinweis auf den Passwortwechsel, „Abbrechen“, „Einrichten“, bei Abweisung „Schließen“, „Anmeldung wird eingerichtet …“, die Texte für vergeben, hat Benutzer, Agent, zu kurz, zu lang, gelöscht, unbekannt, 403, 400/413/415, Kopierfehler, Erfolg „Anmeldung für <Name> (<kürzel>) eingerichtet.“, Verlaufseintrag „Anmeldung eingerichtet“).

## Nicht-funktionale Anforderungen

- Sicherheit: nur Superadmin, nur mit Sitzung und eigener Herkunft, nie mit Key; Recht vor dem Lesen des Körpers; Körper höchstens 16 KiB; ein Passwort-Hash entsteht erst nach allen Abweisungen der Vorprüfung; Protokoll, Antwort, Ereignis und Verlauf nennen nie Anmeldename, Passwort oder Name.
- Integrität: Prüfung und Anlage in einer Transaktion unter der Sperre der Personenzeile am ersten Lesen (READ_COMMITTED_SNAPSHOT); Wettläufe enden ohne Fehler 500 und ohne SQL-Fehler 1205.
- Darstellung: per Tastatur bedienbar, hell, dunkel, 360 und 320 px ohne waagerechtes Scrollen; Prüfliste Oberfläche aus `AI-Team/entwickler.md` (Senden genau einmal, Fokus, Fehlermeldungen am Feld, veraltete Antworten); Wortlaute nach freigegebenem Artboard D0015 bzw. D0004.

## Akzeptanzkriterien

Je Kriterium steht in Klammern die vorgeschlagene Testebene; der entwickler nennt die gewählte im Bericht.

### Einrichten
- [x] Gegeben der abgebildete Mensch `pk` „Paula Koch“, zuständig an „Login reparieren“ und „Testfall schreiben“ auf „Entwicklung“, und 12 Personen insgesamt, wenn der Superadmin für `pk` die Anmeldung mit dem Anmeldenamen `pkoch` und einem Erstpasswort von 16 Zeichen einrichtet, dann antwortet der Weg 201 `{kuerzel: "pk", anmeldename: "pkoch", wiedereingerichtet: false}`, die Personenliste führt `pk` mit Benutzer bei weiter 12 Personen (12 vorher, 12 nachher — keine neue Person), beide Aufgaben nennen weiter `pk` als zuständig, und der Verlauf von `pk` hat genau einen Eintrag „Anmeldung eingerichtet“ mit dem Superadmin. (Interactor, API-Akzeptanz; Browser für den Ablauf auf der Seite „Personen“ — Hot Path)
- [x] Gegeben die Anmeldung `pkoch` aus dem ersten Kriterium und `mi`, Administratorin von „Entwicklung“, hat `pk` dort „bearbeiten“ gegeben, wenn `pkoch` sich mit dem Erstpasswort anmeldet, dann verlangt kanbanE zuerst ein eigenes Passwort (jeder andere Weg 403 `passwort.wechsel-erforderlich`), und nach dem Wechsel zeigt „Entwicklung“ für `pkoch` beide Aufgaben mit `pk` als zuständig; eine Anmeldung mit dem Erstpasswort scheitert danach. (API-Akzeptanz, Browser für die Pflichtseite)

### Wer eine Anmeldung bekommt
- [x] Gegeben der Agent `entw`, der Benutzer `jb`, der Superadmin, die Person `tk` mit gelöschtem Benutzer und der stillgelegte abgebildete Mensch `hk`, wenn der Superadmin für jede eine Anmeldung einrichten will, dann kommt 409 `person.ist-agent`, `person.hat-benutzer` (für `jb` und den Superadmin), `benutzer.geloescht` bzw. `person.stillgelegt`, für ein unbekanntes Kürzel und für `PK` statt `pk` 404 `person.unbekannt`; in keinem Fall entsteht eine Benutzerzeile, und es wird kein Passwort-Hash berechnet — abgetastet über alle Zustände der Tabelle in ADR-0051, die es ohne #200 gibt (1, 2, 3, 6, 7). (Interactor; API-Akzeptanz für je einen Code)

### Eindeutigkeit
- [x] Gegeben `jb` mit dem Anmeldenamen `jbauer`, wenn der Superadmin für `pk` `jbauer` einrichten will, dann 409 `benutzer.anmeldename-vergeben` und `pk` bleibt ohne Benutzer; richtet er 20-mal gleichzeitig für `pk` ein (20 verschiedene Anmeldenamen), dann 1 × 201 und 19 × 409 `person.hat-benutzer` (1 + 19 = 20) und genau eine Benutzerzeile für `pk`; laufen „Anmeldung einrichten“ und „Benutzer anlegen“ mit demselben Anmeldenamen `pkoch` gleichzeitig, dann gelingt genau einer, der andere bekommt 409, und kein Aufruf endet mit 500. (Interactor mit Haken zwischen Prüfung und Schreiben)

### Recht, Form und Grenzen
- [x] Gegeben `pk` ist abgebildet, wenn der Weg ohne Sitzung, mit einem Key (auch des Superadmin), von fremder Herkunft oder von `mi` gerufen wird, dann 401 `anmeldung.erforderlich` bzw. 403 `anmeldung.sitzung-erforderlich`, `herkunft.unzulaessig`, `recht.fehlt` — `mi` auch bei einem Körper von 1 MiB, ohne ihn zu lesen; der Superadmin bekommt für `Content-Length: 16385` 413 `anfrage.zu-gross`, für den Anmeldenamen `p koch` 400 `anmeldename.ungueltig`, für ein Passwort aus 11 Zeichen 400 `passwort.zu-kurz` (12 und 128 gelingen, 129 ist `passwort.zu-lang`) und für ein unbekanntes Feld 400 `anfrage.ungueltig`; `pk` bleibt jeweils ohne Benutzer, und ein Markenwort als Anmeldename oder Passwort steht weder im Protokoll noch in Antwort, Ereignis oder Verlauf. (API-Akzeptanz, Interactor für die Formgrenzen)

### Seiten „Personen“ und Benutzerverwaltung
- [x] Gegeben die Personen `pk` (abgebildet), `entw` (Agent), `jb` (Benutzer) und `hk` (stillgelegt), wenn der Superadmin die Seite „Personen“ öffnet, dann trägt nur `pk` die Zeilenaktion „Anmeldung einrichten“, bei `mi` keine Zeile; der Dialog nennt Name und Kürzel, sendet bei Doppelklick genau einmal, Esc und Abbrechen senden nichts, eine Abweisung steht in Worten am Feld bzw. im Dialog (abgetastet über alle Codes des Wegs, die Eingaben bleiben), nach Erfolg ist das Passwortfeld geleert, die Liste neu geladen und der Fokus auf der Zeile; nach einer Abweisung, die den Stand der Person betrifft (`person.hat-benutzer`, `person.stillgelegt`, `benutzer.geloescht`, `person.unbekannt`, nicht bestätigt), lädt „Schließen“ die Liste neu und die Zeile zeigt den wahren Stand; die Texte für „nicht bestätigt“ und „stillgelegt“ senden in die Liste („… prüfe in der Liste …“, nicht auf die Seite „Personen“); in „Benutzer anlegen“ nennt die Meldung zu `benutzer.kuerzel-vergeben` den Ausweg „… richte seine Anmeldung auf der Seite „Personen“ ein.“. (Browser)

## Betroffene Verzeichnisstruktur

- Logik: `Source/KanbanE.BL/Benutzerverwaltung/Anmeldung/` (Regeln, Interactor `AnmeldungEinrichten`), Schreiben der Benutzerzeile in `Source/KanbanE.BL/Benutzer/` (Eigner `dbo.Benutzer`), Sperr-Lesen der Person in `Source/KanbanE.BL/Personen/`.
- Adapter: `Source/KanbanE.Web/Personen/Personenendpunkt.cs`, Bindung in `ApiWege`.
- Oberfläche: `Source/KanbanE.Web/wwwroot/personen.js` (Zeilenaktion), ein eigener Dialog-Baustein nach dem Muster `benutzer-passwort.js`, `benutzer-verlauf.js`, `benutzer.js`.
- Tests: Unit `KanbanE.BL.Tests/Benutzerverwaltung/Anmeldung/`, Integration `KanbanE.BL.IntegrationTests/Benutzerverwaltung/Anmeldung/`, Akzeptanz `KanbanE.AcceptanceTests/Testfaelle/Personen/`.
- Keine Migration.

## Technische Überlegungen

### Ablauf

Vorplanung nach ADR-0051 — welche Bubbles es am Ende werden, entscheidet der entwickler.

1. **Weg** `POST /api/personen/{kuerzel}/anmeldung {anmeldename, passwort}`
   - 1.1 Sitzung → keine Keys → Herkunft → Recht `Instanzrecht.DarfBenutzerVerwalten` (vor dem Körper) → Passwortpflicht des Aufrufers
   - 1.2 Körper über `Jsonanfrage.LiesBegrenztAsync` (16 KiB), unbekanntes Feld 400
2. **Interactor** `AnmeldungEinrichten`
   - 2.1 Form: Anmeldename (Regel aus `Benutzerangabenregel`), Passwort (`Passwortregel`)
   - 2.2 Vorprüfung ohne Sperre (nur damit kein Hash für einen sicheren 404/409 entsteht) → **ein** Hash
   - 2.3 Transaktion: erstes Lesen `dbo.Person WITH (UPDLOCK, ROWLOCK)` per Kürzel (binär) `LEFT JOIN dbo.Benutzer` → Entscheidung erneut unter der Sperre
     - 2.3.1 einrichten: `INSERT dbo.Benutzer` mit `MussPasswortAendern = 1`; 2627/2601 nach Schlüsselname
     - 2.3.2 `BenutzerEreignis` `benutzer.anmeldung-eingerichtet` mit `{"wiedereingerichtet":false}`, per Id
   - 2.4 nach dem Commit: Fehlversuchsbremse für den Anmeldenamen zurücksetzen; kein Strom-Ereignis
   - 2.5 Protokollzeile `benutzer.anmeldung-eingerichtet benutzerId=… personId=… wieder=false` bzw. `benutzer.anmeldung-abgewiesen grund=…`
3. **Oberfläche**: Zeilenaktion bei `art = human`, `mitBenutzer = false`, aktiv, nur für den Superadmin (`istSuperadmin`); Dialog; Liste neu laden
4. **Benutzerverwaltung**: Verlaufstext der neuen Ereignisart; Ausweg im Fehlertext von „Benutzer anlegen“

Datenfluss der WBS (I0206, Vorplanung):

| Bubble | Eingabe → Ausgabe |
|---|---|
| B0674 Angaben der Anmeldung prüfen | Anmeldename + Passwort → `Anmeldungsangaben` oder `Ungueltig(code)` |
| B0675 Einrichtung nach dem Zustand der Person entscheiden | `Personenmerkmale` → einrichten oder Abweisung(code) |
| B0676 Person unter Sperre lesen und Anmeldung anlegen | Transaktion + Kürzel → `Personenmerkmale`; `NeueAnmeldung` → Angelegt, AnmeldenameVergeben, HatBenutzer |
| B0677 Anmeldung einrichten (Interactor) | `AngemeldeterBenutzer` + Kürzel + Rohangaben → Ausgang |
| B0678 Endpunkt `POST /api/personen/{kuerzel}/anmeldung` | HTTP → B0677 → 201 bzw. `{fehler}` |
| B0679 Personenseite: Anmeldung einrichten in der Zeile | Liste + Superadmin → Dialog → `POST` → Liste neu |
| B0680 Verlauf und Ausweg in der Benutzerverwaltung | Ereignisart → Verlaufstext; Fehlercode → Meldung mit Ausweg |
| B0681 Testsprache, Treiber und Testfälle | Bausteine → Interactor-, API-, Browser-Treiber |

Artboards: `Dokumentation/Wireframes/D0015.dc.html` (Zeilenaktion, Dialog „Anmeldung einrichten“ mit Lade-, Fehler- und Erfolgszustand) und `Dokumentation/Wireframes/D0004.dc.html` (Meldung „Kürzel vergeben“ in „Benutzer anlegen“, Verlaufseintrag) — beide ergänzt (gestalter, Commit 8d2961e) und vom product-owner freigegeben mit drei geänderten Wortlauten (PO 2026-12-03).

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** `ApiWege` bindet den neuen Weg im `Personenendpunkt`; `AnmeldungEinrichten` im Topic `Benutzerverwaltung` ruft `Personen` (Sperr-Lesen), `Benutzer` (Anlage), `Ereignisse` (Anhängen); `personen.js` bekommt die Zeilenaktion.

- `Anmeldungsangaben` (DTO, immutable) — geprüfter Anmeldename und Passwort.
- `Anmeldungsangabenregel` (Operation, pur) — Form beider Felder, erster Fehler gewinnt.
  - `Anmeldungsangabenpruefung Pruefe(string anmeldename, string passwort)`
- `Anmeldungseinrichtungsregel` (Operation, pur) — Entscheidung aus den Personenmerkmalen.
  - `Anmeldungseinrichtungsentscheid Entscheide(Personenmerkmale person)`
- `BenutzerRepository` (Ressource, bestehend) — neu `RichteAnmeldungEinAsync(tx, NeueAnmeldung anmeldung)`.
- `AnmeldungEinrichten` (Interactor, Integration) — Recht, Form, Vorprüfung, Hash, Transaktion, Bremse, Protokoll; kein Wurf über die Grenze.
  - `Task<Anmeldungseinrichtung> AusfuehrenAsync(AngemeldeterBenutzer aufrufer, string kuerzel, string anmeldename, string passwort, CancellationToken ct)`
- `Anmeldungseinrichtung` (Ergebnis-Union) — `Eingerichtet`, `KeinRecht`, `Ungueltig`, `Unbekannt`, `Abgewiesen(code)`.

### Änderungen an bestehenden Klassen

- `Personenendpunkt`, `ApiWege`, API-Beschreibung: neuer Weg samt Fehlern.
- `PersonenRepository`: Sperr-Lesen per Kürzel mit Benutzerstand (Bestand von #21/#134 mitnutzen).
- `benutzer-verlauf.js`: Ereignisart `benutzer.anmeldung-eingerichtet` → „Anmeldung eingerichtet“.
- `benutzer.js`: Meldung zu `benutzer.kuerzel-vergeben` mit Ausweg.
- Abtasttests: Ereigniswerte (ADR-0049) und Wege (ADR-0042, Instanzweg nur mit Sitzung) nehmen den neuen Weg bzw. die Ereignisart auf.

### Bauhinweise für den entwickler

- **Reihenfolge**: nach #134 (I0134, `karte/134`) und #202 (I0199, `karte/202`) bauen — alle drei ändern `personen.js` (Zeilenaktionen rechts), `Personenendpunkt`, `PersonenRepository` und das Artboard D0015; von #202 kommt `istSuperadmin` in `GET /api/wer`, von #134 `SperreNachKuerzelAsync`/`Personenmerkmale` und der stillgelegte abgebildete Mensch als herstellbarer Zustand. Liegt eines davon beim Bau noch nicht auf `main`: spätestens vor B0679 rebasen; wer zuerst merged, legt das gemeinsame Stück an, der andere übernimmt es.
- **Keine Migration**: das Schema trägt die Ersteinrichtung (`dbo.Benutzer.PersonId` Pflicht und eindeutig). Die Umbenennung `GeloeschtAm` → `ZugangEndeteAm` gehört zu #200, nicht hierher.
- **Namen**: `Einrichtung…` ist durch die Ersteinrichtung der Instanz belegt (`Benutzer/Einrichtung.cs`); neue Typen heißen `Anmeldung…`.
- **Superadmin nie am Kürzel**: Recht über `Instanzrecht`, in der Oberfläche über `istSuperadmin`, nie über `sa` (ADR-0049, Betreiber-Regel „Verweise per Primärschlüssel“).
- **Prüfen-dann-Handeln**: die Vorprüfung entscheidet nichts; Wettläufe über einen Haken zwischen Prüfung und Schreiben, nicht nur über Threads (Gelerntes).
- **Kein neuer Leseweg**: der Dialog nennt Name und Kürzel aus der Liste; „angelegt von“ und Zuständigkeiten zeigt er nicht (PO 2026-12-03, Protokoll Zeile 146).
- **Reihenfolge der Zeilenaktionen** auf „Personen“: „Kürzel ändern“ → „Anmeldung einrichten“ → „Stilllegen“ bzw. „Zurückholen“; nur die jeweils zulässigen stehen, schmal umbrechen, ohne die Tab-Reihenfolge zu ändern. Gilt gemeinsam für #134, #202 und #199 (PO 2026-12-03, Zeile 150); beim Zusammenführen die Reihenfolge prüfen.
- **Liste neu laden**: nach jeder Abweisung im Dialog, die den Stand der Person betrifft, lädt „Schließen“ die Liste neu (Funktionale Anforderungen).

## Tests

Nach `~/.claude/skills/test-pyramide/SKILL.md`; Akzeptanzkriterien als Integrationstests gegen den Interactor bzw. als API-Akzeptanz, Browser nur für den Hot Path (erstes Kriterium), die Pflichtseite und die Seite „Personen“.

**Kandidaten für Unit Tests (pure Logik nach IOSP):**
- `Anmeldungsangabenregel` — Grenzwerte beider Felder, Reihenfolge der Fehler.
- `Anmeldungseinrichtungsregel` — Abtastung aller Merkmalssätze der Zustandstabelle.

**Integration:** Sperr-Lesen und Anlage gegen SQL Server (Haken, Rollback, Schlüsselverletzungen), `AnmeldungEinrichten` (alle Ausgänge, Hash-Zähler, Wettläufe, Protokoll).
**E2E:** US-1 und US-2 „Erstes Anmelden“ als Ablauf, US-3 „`mi` darf nicht“ und die Meldungen auf der Seite „Personen“.

## Abhängigkeiten

- Abhängig von: R00033 Person anlegen (I0133), R00038 Personen im Browser (I0190, I0192), R00039 Vergebenes Passwort ersetzen (I0017) — Code jeweils auf `main`, in der WBS noch `rot`; R00012 Benutzer anlegen (I0019, gruen, Anmeldename-Regel). Reihenfolge nach R00054 (I0134, `karte/134`) und R00052 (I0199, `karte/202`).
- Blockiert: Karte #200 „Anmeldung entziehen“ (Wiedereinrichtung als weiterer Ausgang von `AnmeldungEinrichten`).

## Entschieden (PO 2026-12-03)

Protokoll `AI-Team/po-entscheidungen.md`, Zeilen 143–150; Bericht `199-product-owner-1`.

- Abnahme-Probe der Karte: Zuständigkeiten statt „erfasster Zeiten“ (ADR-0051 Frage 5); das Zeiten-Kriterium bleibt Notiz an I0114. Ja (Zeile 144).
- Ersteinrichtung nur auf der Seite „Personen“, in „Benutzer anlegen“ nur der Ausweg im Fehlertext (ADR-0051 Frage 3). Ja (Zeile 145).
- Dialog zeigt nur Name und Kürzel, kein „angelegt von“, keine Zuständigkeiten; kein neuer Leseweg, keine eigene Bubble. Nein zur Erweiterung (Zeile 146).
- Wortlaute und Artboards D0015 und D0004: frei mit Änderung (drei Wortlaute, ohne Nachzeichnen; ADR-0051 Frage 6), dazu das Neuladen der Liste nach Abweisung (Zeile 143); Reihenfolge der Zeilenaktionen (Zeile 150).
- Für #200 (nicht hier gebaut, Knoten von #200): Wiedereinrichtung ohne Board-Rechte (Zeile 147), entzogener Benutzer endgültig löschbar (Zeile 148), Anmeldename bei der Wiedereinrichtung fest (Zeile 149).

## Manuelle Vorbereitungstätigkeiten

- Erledigt: Artboards D0015 und D0004 ergänzt (gestalter, Commit 8d2961e) und vom product-owner freigegeben mit Änderung (drei Wortlaute, Protokollzeile 143).

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser ist ein abgebildeter Mensch, der später selbst arbeiten soll: heute scheitert „Benutzer anlegen“ an seinem Kürzel (`benutzer.kuerzel-vergeben`, gemeinsamer Namensraum ADR-0041), und eine neue Person mit anderem Kürzel ließe seine Zuständigkeiten an der alten hängen. Wenn der Superadmin stattdessen der bestehenden Person eine Anmeldung anlegt, dann verweist die neue Benutzerzeile auf dieselbe Person, und alles, was per Id an der Person hängt, bleibt ohne Umzug sichtbar — `pkoch` sieht `pk` an seinen Aufgaben. Die Passwortpflicht sorgt dafür, dass das Erstpasswort des Superadmin nur einmal gilt. Der Hebel sitzt an der Anmeldung und nicht an der Person, weil die Person der Träger aller Verweise ist; ein Kopieren von Zuständigkeiten oder ein Ändern der Art würde die unveränderliche Historie berühren, die die Vision schützt.

## Missing-Docs

- Das Glossar hat keinen Eintrag „abgebildeter Mensch“; D00040 „Person“ beschreibt ihn nur im Abschnitt „Beziehungen“. Ein eigener Eintrag (oder ein Abschnitt in D00040) würde die Zustände aus ADR-0051 fachlich benennen.

## Notizen

**Verworfene Alternativen** (Schnitt dieser Anforderung; die Optionen zu Datenmodell, Rechten und Weg stehen in ADR-0051):
- Weg und Maske als zwei Interactions (wie I0133 und I0192): verworfen — der Weg allein ist für den Superadmin nicht bedienbar, die Maske ohne Weg leer; beide zusammen bleiben bei acht Bubbles.
- Wiedereinrichtung nach Entzug gleich mitbauen: verworfen — sie braucht das Zugangstor aus #200 (Migration) und gehört dorthin.
- „Benutzer anlegen“ um eine bestehende Person erweitern: verworfen in ADR-0051 Frage 3 B (zwei Körperformen an einem Weg).

## Ergänzung 2026-12-07 (PO, #199)

Anlass: Seit #238 (ADR-0057, Variante A, vom Betreiber am 2026-12-05 gewählt) gibt es die gemeinsame Seite „Benutzer“; die Seite „Personen“ und die alte Benutzerverwaltung (I0236) sind entfallen. Die Anforderung oben bleibt unverändert stehen; folgende Lesart gilt ab diesem Datum und ersetzt die Wortlaute oben, wo sie abweichen (Protokoll: `AI-Team/po-entscheidungen.md`, vier Zeilen vom 2026-12-07):

- **Ort**: „Anmeldung einrichten“ ist eine Zeilenaktion der Seite „Benutzer“ (nicht „Personen“); sie steht nur für den Superadmin (Feld `darfBenutzerVerwalten` in `GET /api/wer`, additiv, Recht am Server erneut geprüft) und nur bei aktiven Menschen ohne Anmeldung. Reihenfolge der Zeilenaktionen: „Kürzel ändern“ → „Anmeldung einrichten“ (in Zeilen mit Anmeldung stattdessen „Passwort setzen“, „Löschen“, „Verlauf“) → „Stilllegen“ bzw. „Zurückholen“. Beide Gruppen kommen nie in derselben Zeile vor.
- **Erfolg**: Die Spalte „Anmeldung“ der Zeile wechselt von „ohne“ auf „mit“ (statt Chip „Mensch“ statt „abgebildet“); die Statuszeile nennt „Paula Koch“ und `pk`; die Zahl der Zeilen bleibt gleich.
- **Verlauf**: „Anmeldung eingerichtet“ durch den Superadmin steht im Verlauf über die Zeilenaktion „Verlauf“ der Zeile `pk`.
- **Ausweg** im Dialog „+ Benutzer“, nur bei `benutzer.kuerzel-vergeben`, am Feld Kürzel hinter dem bestehenden Satz: „Gehört das Kürzel einem Menschen ohne Anmeldung, richte die Anmeldung in seiner Zeile mit „Anmeldung einrichten“ ein.“
- Gleichwertig gelesen werden die Kriterien zu „Personenliste“, „Seite Personen“ und „Benutzerverwaltung“ oben als Seite „Benutzer“, Spalte „Anmeldung“ und Dialog „+ Benutzer“. Artboards: D0015 und D0004 werden vom gestalter auf die Zeilenaktion der Seite „Benutzer“ und den Ausweg nachgezeichnet (Voraussetzung für B0679 und B0680).
