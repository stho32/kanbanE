---
id: R00057
status: Neu
datum: 2026-12-03
---

# R00057: Anwendungen Git-Remotes zuordnen, Klon-Adresse lesen

## Beschreibung

Der Superadmin ordnet jeder Anwendung null bis mehrere Git-Remotes zu, je mit dem Pfad des Repositories auf diesem Remote, und markiert genau eine Zuordnung als „klonen von“. Ein Agent liest mit seinem API-Key die Liste der Anwendungen oder eine einzelne Anwendung und bekommt je Zuordnung die zusammengesetzte Adresse (Basis des Remotes + Pfad) und die markierte Klon-Adresse. Ändert der Superadmin die Basis eines Remotes, liefert der nächste Abruf für jede zugeordnete Anwendung die neue Adresse. Ein Remote, dem eine Anwendung zugeordnet ist, lässt sich nicht entfernen.

Auslöser ist der Auftrag des Betreibers vom 2026-12-02 (Karte #203), Fassung mit mehreren Zuordnungen: „bei jeder Anwendung steht dann, ob sie zu dem einen oder dem anderen Remote gehört und was sein Pfad oder Slug ist … wenn ein KI-Agent die sieht, kann er dann das richtige Repo automatisch klonen.“ Dazu holt diese Anforderung ein Kriterium nach, das R00032 (I0024) vertagt hat: `GET /api/anwendungen` ist heute nur mit Sitzung lesbar, ein Key bekommt 403 (`Anwendungsendpunkt.cs:24`), obwohl ADR-0040 „Lesen auch mit Key“ entschieden hat. Das Lesen mit Key liefert nur, was ein Agent zum Klonen braucht; die freie Notiz (Repository-Text) bleibt der Sitzung vorbehalten.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 (Agenten arbeiten über die API gleichberechtigt mit Menschen) und „Ausdrücklich nicht Ziel: kein Git-Client“ (kanbanE liefert die Adresse, klont aber nie selbst).

Die Anforderung klammert **I0203** „Anwendungen Git-Remotes zuordnen, Klon-Adresse lesen“ (D0004). Entscheidungen: [ADR-0050](../Dokumentation/ADRs/0050-git-remotes-register-mit-id-zuordnungen-je-anwendung-klon-adresse-aus-basis-und-pfad-beim-lesen-keine-zugangsdaten-lesen-mit-key.md), Baustein [A00089 Anwendungsregister](../Dokumentation/Architektur/A00089-anwendungsregister.md).

### Domänenbezug
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md), [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md), [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md), [Protokollzeile](../Dokumentation/Domaenenwissen/D00024-protokollzeile.md), [API-Beschreibung](../Dokumentation/Domaenenwissen/D00053-api-beschreibung.md)

Die Begriffe „Anwendung“, „Git-Remote“, „Zuordnung“ und „Klon-Adresse“ fehlen im Glossar (offene Frage an den fachspezialist).

## User Stories

Gegeben in allen Szenarien, wenn nicht anders gesagt: eingerichtete Instanz; Remotes `github` = `git@github.com:organisation/` und `gitnas` = `ssh://gitnas/srv/git/` (R00056); Anwendungen `kd` „kanbanD“ und `gw` „gitreviewA“ (R00032); `mi` ohne Superadmin-Recht; „Agent“ heißt ein Aufruf mit einem API-Key von `mi`.

### US-1
**Klon-Adresse für den Agenten**

Als Agent, der an einer Karte der Anwendung `kd` arbeiten soll, möchte ich die Klon-Adresse von `kd` mit meinem Key lesen, damit ich das richtige Repository ohne Rückfrage klone.

**Szenario: Abnahme-Probe der Karte**
- **Gegeben** `kd` mit den Zuordnungen `gitnas` + `kanbanD.git` (klonen von) und `github` + `kanbanD.git`
- **Wenn** der Agent die Liste der Anwendungen und die Anwendung `kd` liest
- **Dann** nennt `kd` die Klon-Adresse `ssh://gitnas/srv/git/kanbanD.git`
- **Und** die Zuordnungen `github` mit `git@github.com:organisation/kanbanD.git` und `gitnas` mit `ssh://gitnas/srv/git/kanbanD.git` (klonen von), in dieser Reihenfolge
- **Und** `gw` ohne Zuordnung nennt keine Klon-Adresse und keine Zuordnung

**Szenario: Remote zieht um**
- **Gegeben** dieselben Zuordnungen
- **Wenn** der Superadmin die Basis von `gitnas` auf `ssh://gitnas2/git/` ändert und der Agent danach `kd` liest
- **Dann** lautet die Klon-Adresse `ssh://gitnas2/git/kanbanD.git`

### US-2
**Zuordnungen setzen**

Als Superadmin möchte ich für eine Anwendung ihre Remotes mit Pfad festlegen und eine Klonquelle wählen, damit Agenten wissen, woher sie klonen und wohin es sonst gespiegelt ist.

**Szenario: Liste ersetzen**
- **Gegeben** `kd` mit beiden Zuordnungen
- **Wenn** der Superadmin für `kd` nur noch `github` + `kanbanD.git` als „klonen von“ festlegt
- **Dann** nennt `kd` nur diese Zuordnung und die Klon-Adresse `git@github.com:organisation/kanbanD.git`

**Szenario: Ungültige Liste**
- **Gegeben** `kd` mit beiden Zuordnungen
- **Wenn** der Superadmin eine Liste mit zwei Klonquellen, ohne Klonquelle, mit dem Pfad `../x` oder mit dem Remote `xx` sendet
- **Dann** wird sie mit 400 abgewiesen (`anwendung.klonquelle-ungueltig`, `anwendung.pfad-ungueltig`, `anwendung.remote-unbekannt`), und `kd` behält beide Zuordnungen

### US-3
**Verwendeter Remote bleibt**

Als Superadmin möchte ich keinen Remote entfernen können, aus dem noch eine Anwendung klont, damit kein Agent plötzlich ohne Adresse dasteht.

**Szenario: Entfernen in Gebrauch**
- **Gegeben** `kd` mit der Zuordnung zu `gitnas`
- **Wenn** der Superadmin `gitnas` entfernen will
- **Dann** wird das mit 409 `remote.verwendet` und der Zahl 1 abgewiesen, und `gitnas` bleibt

**Szenario: Anwendung entfernen nimmt ihre Zuordnungen mit**
- **Gegeben** `gw` mit der Zuordnung `github` + `gitreviewA.git`, ohne Herkunft an einer Aufgabe
- **Wenn** der Superadmin `gw` entfernt
- **Dann** ist `gw` weg, und `github` zählt 0 Anwendungen

## Funktionale Anforderungen
- Je Anwendung 0 bis 20 Zuordnungen, jeder Remote höchstens einmal, bei mindestens einer Zuordnung genau eine „klonen von“; eine leere Liste ist gültig.
- Der Pfad hat 1–200 ASCII-Zeichen aus Segmenten nach ADR-0050 (kein führender oder endender `/`, kein `..`, kein `:`, kein Segment mit `-` am Anfang).
- Die Adresse einer Zuordnung ist Basis + Pfad ohne Trenner und ohne Normalisierung; sie wird beim Lesen gebildet, nie gespeichert.
- Der Superadmin ersetzt die ganze Liste einer Anwendung auf einmal (`PUT /api/anwendungen/{kuerzel}/remotes`); der bestehende Weg zum Ändern von Name und Repository-Text lässt die Zuordnungen stehen.
- Lesen der Liste und der einzelnen Anwendung (neu: `GET /api/anwendungen/{kuerzel}`) mit Sitzung oder Key, für jeden Angemeldeten.
- Antworten an einen Key (`GET /api/anwendungen` und `GET /api/anwendungen/{kuerzel}`) enthalten `repository` (die freie Notiz) nicht, nur `kuerzel`, `name`, `klonAdresse` und `remotes` (je Zuordnung `remote`, `pfad`, `adresse`, `klonenVon`); mit Sitzung bleibt die Antwort unverändert. Grund: Keys liegen in Agenten-Konfigurationen und Transkripten, eine alte Notiz mit Passwort ginge sonst an jeden Agenten. Die Notiz wird nicht verändert und bekommt keine Zugangsdaten-Regel (PO, Angriffsmatrix E1/L3).
- Die Liste der Remotes (R00056) nennt je Remote die Zahl der zugeordneten Anwendungen.
- Ein Remote mit Zuordnungen wird mit 409 `remote.verwendet` und `anwendungen: n` abgewiesen, auch im Wettlauf mit einer gleichzeitigen Zuordnung.
- Eine Anwendung wird samt ihren Zuordnungen in einer Transaktion entfernt; eine Herkunft an Aufgaben (#108) hält sie weiter mit 409 `anwendung.verwendet` fest.
- Die API-Beschreibung nennt den Zweck für Agenten und den Aufruf `git clone -- <klonAdresse>`.

## Nicht-funktionale Anforderungen
- Sicherheit: keine Verbindung zu einem Remote beim Zuordnen und Lesen; Protokollzeilen nennen Kürzel und Anzahl, nie Pfad oder Basis; Körpergrenze 16 KiB vor dem Puffern; Zuordnen nur Superadmin mit Sitzung, Key 403. Angriffsmatrix durch den security-reviewer vor dem Bau.
- Performance: das Lesen der Liste ist eine Abfrage, unabhängig von der Zahl der Anwendungen (Abfragezähler, kein Wanduhr-Assert im Gate).

## Akzeptanzkriterien

In Klammern die vorgeschlagene Testebene; die endgültige nennt der entwickler im Bericht. Kein Hot Path, kein Browser in dieser Anforderung.

### Anwendungen Git-Remotes zuordnen, Klon-Adresse lesen (I0203)
- [ ] **K1** Gegeben `kd` mit `gitnas` + `kanbanD.git` (klonen von) und `github` + `kanbanD.git` und `gw` ohne Zuordnung, wenn ein Agent mit API-Key die Liste der Anwendungen und `kd` einzeln liest, dann nennt `kd` die Klon-Adresse `ssh://gitnas/srv/git/kanbanD.git` und die Zuordnungen `github` (`git@github.com:organisation/kanbanD.git`) und `gitnas` (`ssh://gitnas/srv/git/kanbanD.git`, klonen von) in dieser Reihenfolge, `gw` keine Klon-Adresse und keine Zuordnung; `xx` einzeln → 404 `anwendung.unbekannt`. Abgenommen über eine Abtastung aller Wege unter `/api/anwendungen` und `/api/git-remotes` aus der Routentabelle: mit Key jedes Lesen 200, jedes Schreiben 403 `anmeldung.sitzung-erforderlich`. Heute rot: die Liste antwortet dem Key 403, den Einzelabruf gibt es nicht. (US-1; Akzeptanztest API mit Key)
- [ ] **K2** Gegeben dieselben Zuordnungen, wenn der Superadmin die Basis von `gitnas` auf `ssh://gitnas2/git/` ändert, dann liefert der nächste Abruf von `kd` `ssh://gitnas2/git/kanbanD.git`, ohne dass eine Zuordnung geschrieben wurde; ändert er das Kürzel `gitnas` in `nas`, nennt die Zuordnung `nas` bei gleicher Adresse. Das Lesen der Liste ist bei 1, 10 und 50 Anwendungen mit je zwei Zuordnungen genau 1 Datenbankabfrage. (US-1; Integration gegen eine echte Datenbank mit Abfragezähler)
- [ ] **K3** Gegeben `kd` mit beiden Zuordnungen, wenn der Superadmin für `kd` nur `github` + `kanbanD.git` als „klonen von“ festlegt, dann nennt `kd` nur diese Zuordnung und die Klon-Adresse `git@github.com:organisation/kanbanD.git`; mit leerer Liste nennt `kd` keine Klon-Adresse; ändert der Superadmin danach den Namen von `kd` über den bestehenden Weg, bleiben die Zuordnungen. `mi` → 403 `recht.fehlt`, nichts geändert. (US-2; Integration über den Interactor, API für 403)
- [ ] **K4** Gegeben `kd` mit beiden Zuordnungen, wenn der Superadmin eine Liste mit zwei Klonquellen oder ohne Klonquelle (400 `anwendung.klonquelle-ungueltig`), mit dem Pfad `../x`, `/x` oder `-oProxyCommand=x` (400 `anwendung.pfad-ungueltig`), mit `gitnas` zweimal (400 `anwendung.remote-doppelt`) oder mit dem Remote `xx` (400 `anwendung.remote-unbekannt`) sendet, dann behält `kd` beide Zuordnungen; Grenze: ein Pfad mit genau 200 Zeichen wird angenommen, mit 201 abgewiesen; für die Anwendung `zz` kommt 404. Wettlauf: wird `gitnas` in `nas` umbenannt, während eine Liste mit `gitnas` ankommt, endet das mit 400 `anwendung.remote-unbekannt`, nie mit einer Zuordnung an einen anderen Remote. (US-2; Unit für Pfad und Liste mit den 17 Pfad-Fällen aus ADR-0050, Integration für den Wettlauf mit Haken)
- [ ] **K5** Gegeben `kd` mit der Zuordnung zu `gitnas`, wenn der Superadmin `gitnas` entfernen will, dann kommt 409 `remote.verwendet` mit `anwendungen: 1`, `gitnas` und die Zuordnung bleiben, und die Liste der Remotes nennt `gitnas` mit 1 und einen ungenutzten Remote mit 0. Wettlauf: Entfernen von `gitnas` gegen ein gleichzeitiges Zuordnen an `gitnas`, mit Haken zwischen Zählen und Löschen, 20 Wiederholungen → nie 500, nie eine Zuordnung ohne Remote; Positivkontrolle ohne Haken. (US-3; Integration gegen eine echte Datenbank, API für das 409)
- [ ] **K6** Gegeben `gw` mit der Zuordnung `github` + `gitreviewA.git` ohne Herkunft, wenn der Superadmin `gw` entfernt, dann antwortet kanbanE 204, `gw` und seine Zuordnung sind weg, `github` zählt 0 Anwendungen; mit einer Herkunft an einer Aufgabe (nach #108) bleibt es bei 409 `anwendung.verwendet`, und die Zuordnung bleibt. Ein lauschender Socket auf Host und Port einer zugeordneten Basis sieht bei Zuordnen, Lesen und Entfernen 0 Verbindungen (Positivkontrolle: gezielter Aufbau wird gezählt). (US-3; Integration, Akzeptanztest für die Socket-Probe)
- [ ] **K7** Gegeben `kd` mit dem Repository-Text `Marke-XY ssh://host/kanbanD` und der Zuordnung zu `gitnas`, wenn ein Agent mit API-Key die Liste der Anwendungen und `kd` einzeln liest, dann enthält die Antwort `kuerzel`, `name`, `klonAdresse` und `remotes` (je `remote`, `pfad`, `adresse`, `klonenVon`) und das Markenwort `Marke-XY` steht nirgends in der Antwort, kein Feld `repository`; liest der Superadmin mit Sitzung dieselben Wege, steht `repository` mit dem Text da und die übrigen Felder sind unverändert (Positivkontrolle). Heute rot: der Key bekommt 403 bzw. würde `repository` mitbekommen. (US-1; Akzeptanztest API mit Key und mit Sitzung)

## Betroffene Verzeichnisstruktur
- Migration `Source/KanbanE.BL/Migrationen/00xx_anwendung_remote.sql` (Nummer beim Bau; mit der von R00056 zusammen, wenn beide in einer Karte gebaut werden).
- Logik in `Source/KanbanE.BL/Anwendungsregister/` (Lesestelle `Anwendungsauskunft`, Entfernen) und `Anwendungsregister/Remotes/` (Regeln, Zuordnungen).
- Wege in `Source/KanbanE.Web/Anwendungsregister/Anwendungsendpunkt.cs` und `Remoteendpunkt.cs`.
- Tests spiegeln die Themenordner.

## Technische Überlegungen

### Ablauf
1. **Zuordnungen setzen** — `PUT /api/anwendungen/{kuerzel}/remotes` mit `{remotes: [{remote, pfad, klonenVon}]}`
   - 1.1 Sitzung, Superadmin; Körper ≤ 16 KiB, Typen streng (`klonenVon` boolesch)
   - 1.2 `Zuordnungsliste` und je Eintrag `Remotepfad` (rein)
   - 1.3 Transaktion: Anwendungszeile sperren (dieselbe Sperre wie Herkunft und Entfernen aus `karte/108`), Remote-Kürzel → Ids auflösen und Remote-Zeilen aufsteigend nach Id sperren; fehlt eines → 400 `anwendung.remote-unbekannt`
   - 1.4 Liste löschen und neu einfügen, Antwort in derselben Transaktion lesen
   - 1.5 Protokollzeile `anwendung.remotes-gesetzt kuerzel=… anzahl=…`
2. **Lesen** — eine Abfrage `Anwendung LEFT JOIN AnwendungRemote JOIN GitRemote`, `Klonadresse.Bilde` im Speicher; Einzelabruf aus derselben Lesestelle
3. **Remote entfernen** — Remote sperren → Zuordnungen zählen → > 0: 409 mit Zahl → sonst löschen; 547 → 409 mit neu gelesener Zahl
4. **Anwendung entfernen** — Herkunft prüfen (#108) → Zuordnungen löschen → Anwendung löschen, eine Transaktion

### Grobentwurf (Vorplanung)

| Bubble | Eingabe → Ausgabe | Aufwand |
|---|---|---|
| B0658 Regeln der Zuordnungen und Klon-Adresse | Liste → gültig oder Code; Basis + Pfad → Adresse | 2 |
| B0659 Zuordnungen speichern | Anwendungs-Id + Liste → Zeilen in `dbo.AnwendungRemote` | 2-4 |
| B0660 Anwendungen mit Zuordnungen in einer Abfrage lesen | Verbindung → `Anwendungsliste` mit Zuordnungen, Remoteliste mit Zahl | 2-4 |
| B0661 Remote nur ohne Zuordnungen entfernen | Remote-Id → entfernt oder verwendet (Zahl) | 2-4 |
| B0662 Zuordnungen setzen | Benutzer + Kürzel + Liste → Ergebnis | 2 |
| B0663 Anwendung samt Zuordnungen entfernen | Kürzel → Herkunft → Zuordnungen → Anwendung | 2 |
| B0664 Wege der Zuordnungen und Lesen mit Key | HTTP → Interactors → JSON | 2 |
| B0665 Treiber, Testfälle und Wächter | Bausteine, Key, Socket → API-Treiber | 2-4 |

**Wichtige Einstiegsstellen:** `Anwendungsendpunkt.Bilde` (`.AuchMitKey()` an beiden Lesewegen, neuer Einzelabruf, Unterweg `/remotes`); `Anwendungsauskunft.LiesAsync` bleibt die eine Lesestelle für I0078, I0108, I0122; `AnwendungRepository.EntfernenAsync`.

**Klassen-Entwurf** (Vorschlag):
- `Remotepfad` (Kalkulator, pure) — `string? Pruefe(string text)`
- `Zuordnungsliste` (Kalkulator, pure) — `string? Pruefe(IReadOnlyList<Zuordnungseingabe> liste)`
- `Klonadresse` (Kalkulator, pure) — `string Bilde(string basis, string pfad)`
- `Zuordnung` (DTO, immutable) — Remote-Kürzel, Pfad, Adresse, klonen von.
- `Zuordnungen` (benannte Collection) — `string? Klonadresse()`
- `ZuordnungRepository` (Operation, Ressource) — Liste ersetzen unter Sperre.
- `ZuordnungenSetzen` (Interactor) — Recht, Regeln, Transaktion, Protokoll.

### Änderungen an bestehenden Klassen
- `Anwendung` bzw. Leseform: `klonAdresse`, `remotes`.
- `Anwendungsauskunft`: Join auf Zuordnungen und Remotes.
- `AnwendungRepository.EntfernenAsync`: Zuordnungen in derselben Transaktion löschen (Zusammenführung mit `karte/108`, siehe Notizen).
- Entfernen eines Remotes (R00056): Gebrauchsprüfung unter Sperre.
- Remoteliste (R00056): Zahl der Anwendungen je Remote.

## Tests
**Unit:** `Remotepfad` (17 Pfad-Fälle aus ADR-0050), `Zuordnungsliste`, `Klonadresse` (3 Zusammensetzungen).
**Integration (echte Datenbank):** Ersetzen, gefilterter Index, Lesen mit Abfragezähler, Gebrauchsschutz mit Wettlauf-Haken (20 Wiederholungen, Positivkontrolle), Umbenennen gegen Zuordnen, Entfernen der Anwendung.
**Akzeptanz (API):** Abnahme-Probe der Karte, Key-Abtastung aller Wege, Antwort an den Key ohne `repository` (K7), Körpergrenze (`Content-Length: 16385`, chunked 1 MiB), Socket-Probe. Kein Browser-Test.

## Abhängigkeiten
- Abhängig von: R00056 Git-Remotes der Instanz pflegen (I0202, neu), R00032 Register der Anwendungen (I0024, grün), R00034 API-Key anlegen (I0028, grün)
- Blockiert: R00058 (I0204, I0205 Masken)
- Berührt: R00047 Herkunft (I0108, `karte/108`) beim Entfernen der Anwendung; #212 (I0201 Kürzel einer Anwendung ändern) unberührt

## Offene Fragen
- fachspezialist: Glossar „Anwendung“, „Zuordnung“, „Klon-Adresse“.

Entschieden (product-owner, `AI-Team/po-entscheidungen.md`, Zeilen vom 2026-12-03 zu #203): je Remote höchstens ein Pfad je Anwendung (ADR-0050 Frage 2); der Repository-Text bleibt als freie Notiz neben den Zuordnungen und geht nicht an Keys (Frage 3, Angriffsmatrix E1); Zuordnungen pflegt nur der Superadmin, Lesen für jeden Angemeldeten, auch mit Key (Frage 5).

## Manuelle Vorbereitungstätigkeiten
- Angriffsmatrix durch den security-reviewer vor dem Bau (Kandidaten 4–10 der Übergabe des architekt: Pfadausbruch, Unicode, keine Verbindung, Zugriff, Wettläufe Entfernen ↔ Zuordnen und Umbenennen ↔ Zuordnen, Körperform, Darstellung).

## Manuelle Nachbereitungstätigkeiten
- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Der Agent braucht am Anfang einer Karte genau eine Zeichenkette: woher er klont. Heute findet er bestenfalls einen freien Repository-Text, und selbst den darf er mit seinem Key nicht lesen, weil der Lesepfad nur Sitzungen zulässt. Mit Zuordnungen hängt an jeder Anwendung, auf welchem Remote ihr Repository unter welchem Pfad liegt; kanbanE setzt daraus beim Lesen die Adresse zusammen, so dass ein Umzug des Remotes ohne weiteres Zutun bei allen Anwendungen ankommt. Die Markierung „klonen von“ nimmt dem Agenten die Wahl zwischen Spiegeln ab, und das Öffnen des Lesewegs für Keys macht die Adresse dort sichtbar, wo der Agent fragt. Der Gebrauchsschutz verhindert, dass der Superadmin einem arbeitenden Agenten die Quelle wegnimmt; er ist der Hebel gegen „Adresse plötzlich leer“.

## Missing-Docs
- Keine Projektdokumentation, wie Agenten der Software Factory die Klon-Adresse verwenden sollen (`git clone -- <klonAdresse>`, eigener Schlüssel); die API-Beschreibung trägt den Satz, eine Anleitung für Agenten fehlt.

## Notizen
- **Umfang**: 8 Bubbles (I0203), gezählt in der WBS, Aufwand je Bubble 2 oder 2-4.
- **Zusammenführung mit #108**: wer zweiter auf `main` kommt, baut „Anwendung entfernen“ zusammen (Herkunft prüfen → Zuordnungen löschen → Anwendung löschen, eine Transaktion) und bringt den Test aus K6.
- **#212 (I0201)**: Zuordnungen hängen an der Anwendungs-Id; die Folgenwarnung beim Ändern eines Anwendungskürzels muss sie nicht nennen.
- **Verworfene Alternativen** (ADR-0050): *volle Adresse je Zuordnung speichern* — zwei Wahrheiten, Umzug als Massenänderung; *Klonquelle als Spalte an der Anwendung mit Fremdschlüssel im Kreis* — drei Wege statt einem, Zwischenzustände; *Zuordnungen als JSON* — kein Fremdschlüssel, verletzt die Regel „Verweise per Primärschlüssel“.
