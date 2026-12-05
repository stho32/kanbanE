# ADR-0057: Benutzer und Personen zusammenlegen — eine Seite „Benutzer“ mit Art und Anmeldung, Datenmodell bleibt, Verschmelzen der Tabellen erst bei Nachweis

**Status**: Angenommen (Betreiber 2026-12-05, Karte #238: Variante A; siehe „Entscheidung“)
**Datum**: 2026-12-05
**Entscheider**: Betreiber (Entscheidungsfrage im Bericht); Entwurf Claude (architekt, Lauf 238-architekt-1)
**Kontext-Anforderung**: — (Karte #238, Auftrag des Betreibers 2026-12-05)
**Erprobt durch**: — (Variante A ist reine Oberfläche plus ein additives Feld und damit am Bau prüfbar; Variante B bräuchte eine Probe der Migration gegen die Demo-Datenbank, siehe „Auslöser für B“)
**Ergänzt**: ADR-0041, ADR-0043, ADR-0044 (Oberfläche), ADR-0051 (Ort der Aktionen)

## Kontext

Der Betreiber sucht Personen unter „Einstellungen der Instanz“ und findet sie nicht; Personen (Kontomenü, jeder Angemeldete) und Benutzer (Instanz-Einstellungen, nur Superadmin) sind zwei Seiten. Er sieht die Person als „Abwandlung des Benutzerkonzepts“, weil sich beide ineinander umwandeln lassen (#199, #200).

Belege (Stand `main` 0452fa08, `karte/199` für ADR-0051):

- **Das Modell trägt die Lesart schon**: `dbo.Person` ist die Identität (Kürzel, Name, Art Mensch/Agent), `dbo.Benutzer` ist nur der Anmeldezugang an einer Person (`PersonId` Pflicht, eindeutig; Anmeldename, Hash, `IstSuperadmin`, `MussPasswortAendern`, `GeloeschtAm`). ADR-0051 macht „Anmeldung einrichten/entziehen“ zum Anlegen bzw. Schließen genau dieser einen Zeile. „Mensch ohne Anmeldung“ heißt heute „abgebildet“ (Person ohne offene Benutzerzeile).
- **Zwei Bezüge, die nicht dasselbe sind**: Urheberschaft und Rechte hängen am **Benutzer** (24 Fremdschlüssel auf `dbo.Benutzer (Id)`: `BoardRecht`, `ApiKey`, `Sitzung`, `Aufgabe.AngelegtVon` …), Zuständigkeit, Kommentare, Kürzel hängen an der **Person** (9 Fremdschlüssel auf `dbo.Person (Id)`). Ein Agent handelt als Person (`X-KanbanE-Wer`) mit dem Key eines **anderen** Benutzers (D00018, Leitplanke 6 „ein Agent darf nie mehr als sein Benutzer“); darum tragen z. B. `Aufgabe`-Teilaufgaben beide Spalten (`AngelegtVonBenutzerId` und `AngelegtVonPersonId`).
- **Rechte heute**: Personen lesen, Agenten und abgebildete Menschen anlegen, Agenten stilllegen: jeder Angemeldete (ADR-0041, ADR-0044, #134); Menschen stilllegen, Kürzel ändern (#202): Superadmin; Benutzer anlegen, Passwort setzen, löschen, Verlauf, Liste mit Anmeldename, Boards, Keys: nur Superadmin (ADR-0043). Anmeldenamen sind für Nicht-Superadmins nie sichtbar (A00094).
- **Oberfläche**: `personen.js` 844 Zeilen, `benutzer.js` 608 Zeilen plus drei Aktionsdateien; 3 Testdateien auf `#/personen`, 3 auf `#/instanz/benutzer`, 27 auf `/api/personen`, 33 auf `/api/benutzer`; 18 Produktionsdateien in `KanbanE.BL` nennen `dbo.Benutzer`, 17 `dbo.Person`.

Qualitätsszenarien, die den Schnitt treiben:

1. **Auffindbarkeit** — Ein Betreiber findet jede Art von „wer arbeitet hier mit“ an einem Ort; Maß: 1 Seite, 0 Wechsel zwischen Seiten für Suchen, Anlegen, Anmeldung einrichten.
2. **Rechte ohne Leck** — Ein Nicht-Superadmin sieht nie Anmeldename, Boards, Keys; Maß: Matrix „anonym, Nicht-SA, SA“ je Feld im Gate, 0 Treffer außerhalb SA.
3. **Zugangssicherheit** — Eine Zeile ohne Anmeldung kann nie angemeldet werden oder einen Key besitzen; Maß: 0 Filterstellen, die ein Entwickler vergessen kann.
4. **Änderbarkeit** — Ein künftiger Wunsch (z. B. Agent mit eigenem Zugang) ist ohne Umbau der Verweise möglich; Maß: 0 Migrationen von Fremdschlüsseln.

## Optionen

| | Variante | Schema | Migration | Rechte | Oberfläche | API | Aufwand (gezählt) | Risiko / benannte Schwäche |
|---|---|---|---|---|---|---|---|---|
| C | **Heute plus Querverweis**: zwei Seiten, je ein Link und ein Satz („Anmeldungen: Instanz → Benutzer“) | keins | keine | unverändert | 2 Links, Texte; 1 Slice | keiner | **1 Slice** | Die Ursache bleibt: zwei Wörter für eine Sache; #199/#200 brauchen weiter zwei Orte für „Anmeldung einrichten“ |
| **A** | **Eine Seite „Benutzer“ (alle Arten), Modell bleibt**: Filter Alle · Mit Anmeldung · Ohne Anmeldung · Agenten; Zeilenaktionen nach Recht; Anlegen als ein Dialog mit Art; alte Adressen leiten um | keins | keine | unverändert, je Zeile und je Feld am Server entschieden | eine Seite, Dialoge aus beiden zusammengeführt | additiv: `GET /api/personen` liefert dem Superadmin zusätzlich `anmeldung` (Anmeldename, Boards, Keys, Passwortpflicht); sonst nichts | **5–7 Slices** (Leseweg 1, Artboard 1, Seite mit Liste und Filtern 2, Zeilenaktionen 1–2, Anlegen-Dialog 1, Navigation und Weiterleitungen 1; Tests der sechs Dateien ziehen um) | Wortwahl: ein Agent heißt „Benutzer ohne Anmeldung“, obwohl er nie ein Benutzer im Sinn der Rechte ist (Keys gehören Menschen); ein Feld mit Aufruferabhängigkeit ist ein Leck-Risiko (Matrixtest) |
| B | **Ein Modell**: `dbo.Person` wird zu `dbo.Benutzer` mit optionaler Anmeldung (Anmeldename, Hash, `IstSuperadmin`, … nullbar, `CHECK` je Art); alle Verweise auf eine Id | eine Tabelle, ~8 nullbare Spalten, Prüfbedingungen je Art | Id-Zuordnung für 24 + 9 Fremdschlüssel, Spalten in `Sitzung`, `ApiKey`, `BoardRecht`, 2 Ereignistabellen; Umbenennen in 35 Produktionsdateien | Zugang hängt an „Anmeldename vorhanden“; Keys dürften formal einer Zeile ohne Anmeldung gehören | wie A | `/api/personen` und `/api/benutzer` fallen zusammen: Bruch für Clients (Factory!) oder Doppelbetrieb | **~20–30 Slices** (Migration mit Probe 3, Verweise je Topic 8–10, Rechte/Sitzung/Keys 4, Ereignisse 2, API 3, Oberfläche 5–7, Tests über 168 + 117 Dateien) | Ersetzt ADR-0049, ADR-0051 Frage 1 und 3; `X-KanbanE-Wer` (Akteur) und Key-Besitzer sind zwei Rollen derselben Tabelle und bleiben zwei Spalten — der Gewinn ist kleiner als er aussieht; jede Zugangsprüfung gewinnt eine Bedingung („hat Anmeldung“), eine vergessene öffnet still |
| D | **A plus Wortwechsel im Schema** (Person → Benutzer, Benutzer → Anmeldung, nur Namen) | Umbenennen von 2 Tabellen und ~33 Spalten/Constraints | Umbenennungs-Migration | wie A | wie A | Pfade bleiben | **~12–15 Slices** | Reiner Namenswechsel ohne Verhaltensgewinn über A hinaus; `AngelegtVonBenutzerId` vs `AngelegtVonPersonId` würden beide „Benutzer“ heißen und sich nicht mehr unterscheiden lassen |

Lesart (nicht geprüft, `vermutet`): Betriebssysteme führen Konten ohne Anmeldung (`nologin`) in derselben Liste; Atlassian und Slack führen Menschen ohne Zugang und Bots als Zeilen mit Zustand neben den Anmeldenden; GitHub trennt Konto und Berechtigungsträger (App, Token) — alle drei zeigen eine Liste mit Zustand, keine nennt die Zeile ohne Anmeldung anders als die mit.

## Entscheidung

**Angenommen durch den Betreiber am 2026-12-05 (Karte #238, Kommentar des Directors 13:39: „Betreiber wählt Variante A (eine Seite „Benutzer“ mit Art und Anmeldung, Datenmodell bleibt)“).** Umsetzung geplant als I0232–I0236 (R00093, R00094).

**Variante A.** Eine Seite `#/benutzer` für alle Arten, das Modell bleibt, die Anmeldung ist eine Eigenschaft der Zeile.

Was überwiegt: Der Betreiber bekommt, was er sucht (eine Liste, Art als Spalte, Aktionen nach Recht), und zahlt dafür keine Migration. Das Modell ist bereits „Person trägt die Identität, Benutzer ist die Anmeldung daran“ — dasselbe, was der Betreiber als Gedanken formuliert. B zahlt 4–5-fach für einen Gewinn, den A sichtbar schon liefert, und löst den Unterschied „Akteur ↔ Besitzer des Keys“ nicht auf.

Was ich bewusst in Kauf nehme: zwei Tabellen hinter einer Seite; der Begriff „Benutzer ohne Anmeldung“ deckt in der Oberfläche den Agenten, obwohl der Agent im Rechtemodell nie Benutzer ist (Hilfetext: „Agenten handeln mit dem Key eines Benutzers“).

### Festlegungen für A

1. **Seite** `#/benutzer` im Kontomenü für jeden Angemeldeten (Eintrag „Personen“ wird „Benutzer“); in „Einstellungen der Instanz“ führt der Eintrag „Benutzer“ auf dieselbe Seite; `#/personen` und `#/instanz/benutzer` leiten um (Lesezeichen bleiben gültig).
2. **Spalten**: Kürzel, Name, Art (Mensch · Agent), Anmeldung (`mit` · `ohne` · `entzogen` ab #200); nur Superadmin zusätzlich Anmeldename, Boards, Keys, Passwortpflicht. **Filter** Alle · Mit Anmeldung · Ohne Anmeldung · Agenten · Stillgelegte.
3. **Leseweg**: `GET /api/personen` bleibt; neues additives Feld `anmeldung` nur für den Superadmin (fehlt sonst, nicht `null`); `GET /api/benutzer` bleibt für Bestandsclients, die Seite braucht ihn nicht mehr. Matrixtest je Feld (anonym, Nicht-SA, SA, Key).
4. **Zeilenaktionen nach Recht, am Server entschieden** (`GET /api/wer` nennt die Rechte, nie das Kürzel): Superadmin: Anmeldung einrichten/entziehen (#199/#200), Passwort setzen, löschen, Verlauf, Kürzel ändern, Mensch stilllegen/zurückholen; jeder Angemeldete: Agent stilllegen/zurückholen.
5. **Anlegen**: ein Dialog „+ Benutzer“ mit Art: Mensch mit Anmeldung (nur Superadmin sieht sie), Mensch ohne Anmeldung, Agent; er ruft die bestehenden Wege (`POST /api/benutzer`, `POST /api/personen`).
6. **Bausteine**: `Personen` und `Benutzerverwaltung` bleiben getrennte Topics (Datenhoheit unverändert, Richtung ADR-0043 unverändert); keine neue Abhängigkeit zwischen ihnen — das Zusammenführen der Felder geschieht im Lesen der Oberfläche-Ebene des Hosts oder in einer Lese-Integration im Topic `Benutzerverwaltung` (kennt beide).

### Auslöser für B (sonst nicht)

Verschmelzen der Tabellen nur, wenn eines davon eintritt: (1) Agenten sollen **eigene** Anmeldung, eigene Keys oder eigene Board-Rechte bekommen; (2) die Doppel-Spalten `…BenutzerId`/`…PersonId` verursachen mehr als zweimal denselben Fehler (Lehre in `Dokumentation/Gelerntes.md`); (3) ein externer Client verlangt eine einzige Id. Vorher eine Migrationsprobe gegen die Demo-Datenbank (Id-Zuordnung, 33 Fremdschlüssel, Zeitmessung).

## Folgen für laufende und geplante Karten

| Karte | Vorher | Nachher (A) | Nach B |
|---|---|---|---|
| #199 Anmeldung einrichten (ADR-0051, Detailplanung) | Aktion auf Personenseite D0015 und in Benutzerverwaltung D0004 | Backend und ADR-0051 unverändert; die Aktion wird **eine** Zeilenaktion der gemeinsamen Seite — Artboard dafür zeichnen, **nach** der Seite bauen (sonst zweimal gebaut) | Frage 1 und 3 von ADR-0051 entfallen („Zugangstor mit Grund“ wird Spaltenwert), Karte neu zu schneiden |
| #200 Anmeldung entziehen (ADR-0051) | wie #199 | wie #199 | wie #199 |
| #201 Verweise per Primärschlüssel | erledigt (Migration 0018) | unverändert | Regel gilt weiter; 33 Fremdschlüssel werden neu gesetzt |
| #106 Zuständige setzen | nutzt `GET /api/personen-suche` mit `mitBenutzer` | unverändert, nicht blockiert, kann vor der Seite laufen | Suchvertrag ändert sich (Benutzersuche) |
| #134, #194 | erledigt | unverändert | — |

## Fragen

1. Variante A, wie beschrieben, umsetzen? Wer: Betreiber. Empfehlung: ja.
