---
id: R00056
status: Neu
datum: 2026-12-03
---

# R00056: Git-Remotes der Instanz pflegen

## Beschreibung

Der Superadmin führt ein Register der Git-Remotes der Instanz. Jeder Remote hat ein Kürzel, einen Namen und eine Basis-Adresse, etwa `github` „GitHub“ mit `git@github.com:organisation/` und `gitnas` „GitNAS“ mit `ssh://gitnas/srv/git/`. Er legt Remotes an, ändert Kürzel, Name und Basis und entfernt sie. Jeder Angemeldete liest das Register, auch ein Agent mit API-Key. kanbanE nimmt nur Adressen in drei sicheren Formen an, weist Adressen mit Zugangsdaten mit eigenem Grund ab und ruft keinen Remote je auf.

Auslöser ist der Auftrag des Betreibers vom 2026-12-02 (Karte #203): „man legt zwei zentrale git remotes an, github und gitnas, und bei jeder Anwendung steht dann, ob sie zu dem einen oder dem anderen Remote gehört und was sein Pfad oder Slug ist … wenn ein KI-Agent die sieht, kann er dann das richtige Repo automatisch klonen.“ Diese Anforderung baut das Register; die Zuordnung zu Anwendungen und die Klon-Adresse bringt R00057, die Masken bringt R00058.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 (ein Kanban für Menschen und Agenten, REST-API gleichberechtigt) und Leitplanke 6 (ein Agent darf nie mehr als sein Benutzer). Kein Widerspruch zu „Kein Git-Client“: kanbanE speichert und prüft Adressen, ruft sie aber nie auf.

Die Anforderung klammert **I0202** „Git-Remotes der Instanz pflegen“ (D0004 Superadmin: Einstellungen der Instanz). Entscheidungen: [ADR-0050](../Dokumentation/ADRs/0050-git-remotes-register-mit-id-zuordnungen-je-anwendung-klon-adresse-aus-basis-und-pfad-beim-lesen-keine-zugangsdaten-lesen-mit-key.md), Baustein [A00089 Anwendungsregister](../Dokumentation/Architektur/A00089-anwendungsregister.md).

### Domänenbezug
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md), [Instanzrecht](../Dokumentation/Domaenenwissen/D00044-instanzrecht.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md), [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Kürzel](../Dokumentation/Domaenenwissen/D00041-kuerzel.md) — dort das Kürzel einer Person; das Kürzel eines Remotes ist ein eigener Namensraum
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md), [Protokollzeile](../Dokumentation/Domaenenwissen/D00024-protokollzeile.md)
- [Weg (API)](../Dokumentation/Domaenenwissen/D00052-weg-api.md), [API-Beschreibung](../Dokumentation/Domaenenwissen/D00053-api-beschreibung.md)

Die Begriffe „Git-Remote“, „Basis-Adresse“ und „Anwendung“ fehlen im Glossar (offene Frage an den fachspezialist).

## User Stories

„Eingerichtete Instanz“ heißt: Superadmin und Ablageordner festgelegt (Testhilfe aus #13), leeres Register der Remotes; `mi` ist ein Benutzer ohne Superadmin-Recht; „Agent“ heißt ein Aufruf mit einem API-Key.

### US-1
**Remotes eintragen, Agenten lesen sie**

Als Superadmin möchte ich die zentralen Git-Remotes einmal eintragen, damit jeder Agent die Orte der Repositories aus kanbanE liest, statt sie in jeder Konfiguration zu wiederholen.

**Szenario: Eintragen und mit Key lesen**
- **Gegeben** eine eingerichtete Instanz
- **Wenn** der Superadmin `gitnas` „GitNAS“ mit `ssh://gitnas/srv/git/` und danach `github` „GitHub“ mit `git@github.com:organisation/` einträgt
- **Dann** liest ein Agent mit API-Key `github` und `gitnas` in dieser Reihenfolge (nach Kürzel), je mit Name und Basis
- **Und** `mi` liest dasselbe

**Szenario: Leeres Register**
- **Gegeben** eine eingerichtete Instanz ohne Remote
- **Wenn** ein Agent das Register liest
- **Dann** bekommt er eine leere Liste, keinen Fehler

### US-2
**Umzug eines Remotes an einer Stelle**

Als Superadmin möchte ich Basis, Name und Kürzel eines Remotes ändern, damit ein Umzug des Git-Servers eine Änderung ist.

**Szenario: Basis und Kürzel ändern**
- **Gegeben** `gitnas` mit `ssh://gitnas/srv/git/`
- **Wenn** der Superadmin die Basis auf `ssh://gitnas2/git/` und das Kürzel auf `nas` ändert
- **Dann** nennt das Register `nas` „GitNAS“ mit `ssh://gitnas2/git/`, und `gitnas` ist unbekannt

### US-3
**Keine Geheimnisse, keine gefährlichen Adressen**

Als Superadmin möchte ich, dass kanbanE eine Adresse mit Passwort oder Token gar nicht erst annimmt, damit kein Geheimnis an jeden Key ausgeliefert wird; als Agent möchte ich nur Adressen bekommen, die ich gefahrlos in `git clone --` einsetzen kann.

**Szenario: Zugangsdaten**
- **Gegeben** eine eingerichtete Instanz
- **Wenn** der Superadmin `github` mit `https://user:pass@github.com/o/` eintragen will
- **Dann** wird das mit 400 `remote.basis-zugangsdaten` und der Meldung „Diese Adresse enthält Zugangsdaten. kanbanE speichert keine Passwörter oder Token; Agenten verwenden ihre eigenen Schlüssel. Trage die Adresse ohne Passwort oder Token ein.“ abgewiesen, nichts ist gespeichert, und der Wert steht in keiner Antwort und keiner Protokollzeile
- **Und** dasselbe gilt für `ssh://ghp_abc@github.com/o/` und `glpat-abc@gitlab.com:o/` (Benutzer mit Token-Präfix)

**Szenario: Fremder Transport**
- **Gegeben** eine eingerichtete Instanz
- **Wenn** der Superadmin `x` mit `ext::sh -c x` oder mit `http://gitnas/git/` eintragen will
- **Dann** wird das mit 400 `remote.basis-ungueltig` abgewiesen

### US-4
**Nur der Superadmin pflegt**

Als `mi` sehe ich die Remotes, kann sie aber nicht ändern, damit nur jemand mit dem Überblick über die Instanz bestimmt, woher Agenten klonen.

**Szenario: Kein Recht**
- **Gegeben** `gitnas` und `mi` mit Sitzung, dazu ein API-Key des Superadmin
- **Wenn** `mi` oder der Key `gitnas` ändern oder entfernen oder einen Remote anlegen will
- **Dann** antwortet kanbanE `mi` mit 403 `recht.fehlt` und dem Key mit 403 `anmeldung.sitzung-erforderlich`, und `gitnas` bleibt unverändert

## Funktionale Anforderungen
- Jeder Remote hat Kürzel (1–8 Kleinbuchstaben oder Ziffern, eindeutig), Namen (getrimmt 1–60 Codepunkte, eindeutig ohne Groß-/Kleinschreibung) und Basis (1–500 ASCII-Zeichen).
- Gültige Basis-Formen: `ssh://[benutzer@]host[:port]/[segment/]*`, `https://host[:port]/[segment/]*` ohne Benutzerangabe, `benutzer@host:[segment/]*`; die Grammatik steht in ADR-0050, Entscheidung 4-A.
- Eine Basis mit Benutzerangabe bei `https://` oder mit `…:…@` vor dem ersten `/` wird mit `remote.basis-zugangsdaten` abgewiesen; ebenso ein Benutzer, der mit `ghp_`, `gho_`, `ghu_`, `ghs_`, `ghr_`, `github_pat_` oder `glpat-` beginnt, ohne Beachtung der Groß-/Kleinschreibung (bei `ssh://benutzer@…` und `benutzer@host:`). Für Pfadsegmente gibt es keine Erkennung, nur den Hinweistext der Maske. Jede andere nicht passende Basis ergibt `remote.basis-ungueltig`.
- Die Meldung zu `remote.basis-zugangsdaten` lautet in der API und in der Maske gleich und nennt nie den eingegebenen Wert: „Diese Adresse enthält Zugangsdaten. kanbanE speichert keine Passwörter oder Token; Agenten verwenden ihre eigenen Schlüssel. Trage die Adresse ohne Passwort oder Token ein.“ `remote.basis-ungueltig` behält einen eigenen, allgemeinen Satz zur Form.
- Das Kürzel eines Remotes ist änderbar; alle Verweise hängen an der Id (ADR-0049).
- Höchstens 20 Remotes je Instanz (409 `remote.zu-viele`).
- Lesen mit Sitzung oder API-Key für jeden Angemeldeten; Anlegen, Ändern und Entfernen nur der Superadmin mit Sitzung.
- Entfernen hier ohne Gebrauchsprüfung; das 409 `remote.verwendet` kommt mit R00057.

## Nicht-funktionale Anforderungen
- Sicherheit: kanbanE baut zu keiner Basis eine Verbindung auf, löst keinen Namen auf und startet keinen Prozess; das Topic nutzt kein `System.Net.*`, `System.Diagnostics.Process`, `System.IO`. Protokollzeilen nennen Kürzel und Code, abgewiesene Werte nur als Länge. Körpergrenze 16 KiB vor dem Puffern (413 `anfrage.zu-gross`, Projektregel). Angriffsmatrix durch den security-reviewer vor dem Bau.
- Performance: kein eigenes Leistungsziel; höchstens 20 Zeilen.

## Akzeptanzkriterien

In Klammern die vorgeschlagene Testebene; die endgültige nennt der entwickler im Bericht. Kein Hot Path, kein Browser in dieser Anforderung.

### Git-Remotes der Instanz pflegen (I0202)
- [x] **K1** Gegeben eine eingerichtete Instanz, wenn der Superadmin `gitnas` „GitNAS“ mit `ssh://gitnas/srv/git/` und `github` „GitHub“ mit `git@github.com:organisation/` anlegt, dann liest ein Agent mit API-Key genau `github`, `gitnas` in dieser Reihenfolge mit Name und Basis, `mi` liest dasselbe, ohne Anmeldung kommt 401; ohne Remote ist die Liste leer. Heute rot: den Weg gibt es nicht. (US-1; Integration über den Interactor, API für Key und 401)
- [x] **K2** Gegeben `gitnas` mit `ssh://gitnas/srv/git/`, wenn der Superadmin die Basis auf `ssh://gitnas2/git/` und das Kürzel auf `nas` ändert, dann nennt der nächste Abruf `nas` „GitNAS“ mit `ssh://gitnas2/git/`, ein Ändern von `gitnas` bekommt 404 `remote.unbekannt`, und geschrieben wurde genau eine Zeile. (US-2; Integration gegen eine echte Datenbank)
- [x] **K3** Gegeben eine eingerichtete Instanz, wenn der Superadmin eine Basis `https://user:pass@github.com/o/`, `https://ghp_token@github.com/o/`, `ssh://git:geheim@gitnas/git/` oder `git:geheim@github.com:o/` einträgt, und ebenso `ssh://ghp_abc@github.com/o/`, `ghp_abc@github.com:o/`, `glpat-abc@gitlab.com:o/` oder `github_pat_x@github.com:o/` (Benutzer mit Token-Präfix, auch in Großschreibung), dann kommt 400 `remote.basis-zugangsdaten` mit der Meldung „Diese Adresse enthält Zugangsdaten. kanbanE speichert keine Passwörter oder Token; Agenten verwenden ihre eigenen Schlüssel. Trage die Adresse ohne Passwort oder Token ein.“ (ohne den eingegebenen Wert), das Register bleibt leer, und ein Markenwort im Wert steht in keiner Antwort und keiner Protokollzeile (Positivkontrolle: ein gezielt protokolliertes Markenwort wird gefunden). (US-3; Unit mit der Grammatik-Tabelle aus ADR-0050 „Erprobt“, 38 Fälle, zuzüglich der vier Token-Präfix-Fälle, zuerst rot gegen eine Regel ohne Zugangsdaten-Prüfung und gegen eine ohne Token-Präfix; Integration für das Protokoll)
- [x] **K4** Gegeben eine eingerichtete Instanz, wenn der Superadmin `ext::sh -c x`, `http://gitnas/git/`, `file:///srv/git/`, `ssh://-oProxyCommand=touch/`, `ssh://gitnas/srv/git` (ohne End-`/`) oder `ssh://gitnäs/git/` einträgt, dann kommt 400 `remote.basis-ungueltig`; Grenze: eine gültige Basis mit genau 500 Zeichen wird angenommen, mit 501 abgewiesen; ein zweites `gitnas` bekommt 409 `remote.kuerzel-vergeben`, der 21. Remote 409 `remote.zu-viele`. (US-3; Unit für die Grammatik, Integration für 409 samt Wettlauf zweier Anlegungen mit Haken zwischen Zählen und Einfügen)
- [x] **K5** Gegeben `gitnas`, `mi` mit Sitzung und ein API-Key des Superadmin, wenn `mi` oder der Key einen Remote anlegen, `gitnas` ändern oder entfernen will, dann bekommt `mi` 403 `recht.fehlt` und der Key 403 `anmeldung.sitzung-erforderlich`, `gitnas` bleibt unverändert; abgenommen über eine Abtastung aller Wege unter `/api/git-remotes` aus der Routentabelle (Key: jedes Lesen 200, jedes Pflegen 403). Positivkontrolle: derselbe Aufruf gelingt dem Superadmin mit Sitzung. (US-4; API)
- [x] **K6** Gegeben ein lauschender Socket auf `127.0.0.1:<freier Port>`, wenn der Superadmin `lokal` mit `ssh://127.0.0.1:<Port>/git/` anlegt, ändert, ein Agent liest und der Superadmin `lokal` entfernt, dann hat der Socket 0 Verbindungen gesehen, und nach dem Entfernen (204) fehlt `lokal` in der Liste; Positivkontrolle: ein gezielter Verbindungsaufbau zum Socket wird gezählt. (US-1, US-3; Akzeptanztest gegen das echte Programm)

## Betroffene Verzeichnisstruktur
- Migration `Source/KanbanE.BL/Migrationen/00xx_git_remote.sql`; Nummer beim Bau über alle Zweige (heute `0021` auf `karte/108` die höchste).
- Logik im Themenordner `Source/KanbanE.BL/Anwendungsregister/Remotes/` (Regeln, Repository, Interactors, Auskunft).
- Weg `Source/KanbanE.Web/Anwendungsregister/Remoteendpunkt.cs`.
- Tests spiegeln die Themenordner in `KanbanE.BL.Tests`, `KanbanE.BL.IntegrationTests`, `KanbanE.AcceptanceTests/Testfaelle/Anwendungsregister/`.

## Technische Überlegungen

### Ablauf
1. **Anlegen / Ändern** — `POST /api/git-remotes`, `PUT /api/git-remotes/{kuerzel}` mit `{kuerzel, name, basis}`
   - 1.1 Sitzung, Superadmin; sonst 401/403
   - 1.2 Körper ≤ 16 KiB, JSON, keine unbekannten Felder; sonst 413/415/400
   - 1.3 Regeln: Kürzel, Name, Basis (Länge/ASCII → Zugangsdaten → Form)
   - 1.4 Transaktion: beim Anlegen Zählen unter Sperre; 2627 → `remote.kuerzel-vergeben`, 2601 → `remote.name-vergeben`
   - 1.5 Protokollzeile `remote.angelegt|geaendert kuerzel=… benutzer=…`
2. **Entfernen** — `DELETE /api/git-remotes/{kuerzel}` → 204 bzw. 404 (Gebrauchsprüfung ab R00057)
3. **Lesen** — `GET /api/git-remotes` mit Sitzung oder Key → `{remotes: [{kuerzel, name, basis}]}` nach Kürzel; `anwendungen` je Remote ergänzt R00057

### Grobentwurf (Vorplanung)

Die Bubbles der WBS als Datenfluss. Es ist Vorplanung; welche es am Ende werden, entscheidet der entwickler beim Bauen.

| Bubble | Eingabe → Ausgabe | Aufwand |
|---|---|---|
| B0653 Wertregeln der Remotes | Kürzel, Name, Basis → gültige Werte oder Abweisungscode | 2-4 |
| B0654 Remotes speichern | `GitRemote` bzw. Id → Zeile in `dbo.GitRemote` oder Ausgang | 2-4 |
| B0655 Remotes pflegen und lesen | Benutzer + Eingabe → Recht → Regeln → Speichern → Protokoll → Ergebnis | 2 |
| B0656 Endpunkte `/api/git-remotes` | HTTP → B0655 → JSON bzw. Fehler | 2 |
| B0657 Treiber, Testfälle und Wächter | Bausteine, lauschender Socket → API-Treiber | 2-4 |

**Wichtige Einstiegsstellen:** neue Migration (`dbo.GitRemote` nach ADR-0050 „Datenmodell“); neuer Endpunkt in der Routentabelle neben `Anwendungsendpunkt`; `Instanzrecht` für das Pflegerecht.

**Klassen-Entwurf** (Vorschlag):
- `Remotebasis` (Kalkulator, pure) — prüft die Basis nach der Grammatik.
  - `string? Pruefe(string text)` — `null` oder Abweisungscode
- `Remotekuerzel`, `Remotename` (Kalkulatoren, pure) — wie `Anwendungskuerzel`, `Anwendungsname`.
- `GitRemote` (DTO, immutable) — Id, Kürzel, Name, Basis.
- `GitRemoteRepository` (Operation, Ressource) — Anlegen, Ändern, Entfernen, Lesen.
- `RemoteregisterPflegen` (Interactor) — je Operation Recht, Regeln, Transaktion, Protokoll.
- `Remoteauskunft` (Interactor Lesen) — Liste nach Kürzel.

### Änderungen an bestehenden Klassen
- `Instanzrecht`: Pflegerecht für Remotes (wie `DarfAnwendungsregisterPflegen`).
- Abhängigkeitstest des Topics `Anwendungsregister`: schließt `Remotes/` ein.

## Tests
**Unit:** `Remotebasis` mit der Grammatik-Tabelle aus ADR-0050 (38 Basis-Fälle) und den vier Token-Präfix-Fällen aus K3, `Remotekuerzel`, `Remotename`.
**Integration (echte Datenbank):** Repository mit Eindeutigkeit, Obergrenze und Wettlauf beim Anlegen; Interactors mit Recht und Protokoll.
**Akzeptanz (API, echtes Programm):** Wege, Key-Abtastung, Körpergrenze, Socket-Probe. Kein Browser-Test.

## Abhängigkeiten
- Abhängig von: R00032 Register der Anwendungen pflegen (I0024, grün auf `main`), R00034 API-Key anlegen (I0028, grün)
- Blockiert: R00057 (I0203 Zuordnen und Klon-Adresse), R00058 (I0204, I0205 Masken)

## Offene Fragen
- fachspezialist: Glossar „Git-Remote“, „Basis-Adresse“.

Entschieden (product-owner, `AI-Team/po-entscheidungen.md`, Zeilen vom 2026-12-03 zu #203): Kürzel eines Remotes änderbar (ADR-0050 Frage 1); nur ASCII, kein `http://`, kein `git://` (Frage 4); Benutzer mit bekanntem Token-Präfix wird als Zugangsdaten abgewiesen (Angriffsmatrix E2); Wortlaut der Meldung zu Zugangsdaten wie oben.

## Manuelle Vorbereitungstätigkeiten
- Angriffsmatrix durch den security-reviewer vor dem Bau (Kandidaten 1–7 und 9 der Übergabe des architekt: Zugangsdaten in allen Schreibweisen, Option-Injektion, fremde Transporte, Pfadausbruch, Unicode, keine Verbindung, Zugriff, Körpergrenze).

## Manuelle Nachbereitungstätigkeiten
- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute steht der Ort eines Repositories, wenn überhaupt, als freier Repository-Text an der Anwendung; ein Agent kann ihn nicht verlässlich verwenden, und ein Umzug des Git-Servers hieße, jeden Text einzeln zu ändern. Ein Register der Remotes legt den Teil der Adresse, den viele Anwendungen teilen, an genau eine Stelle: ändert der Superadmin die Basis von `gitnas`, ist das eine Zeile. Weil Agenten die Adresse ungesehen in `git clone` einsetzen, entscheidet die Prüfung beim Eintragen über die Sicherheit fremder Rechner: die Positivliste schließt Transporte wie `ext::`, Optionen mit `-` und Adressen mit Passwort oder Token aus, bevor sie gespeichert werden. Das Register ist der Hebel, weil die Zuordnung zu Anwendungen (R00057) und jede Klon-Adresse auf ihm aufbauen; ohne es gäbe es nur wieder Text.

## Missing-Docs
- Die Grammatik der Basis ist aus `git help clone` (Abschnitt GIT URLS) abgeleitet und mit `git ls-remote` und einer `ssh`-Attrappe erprobt (ADR-0050 „Erprobt“); eine Projektdokumentation der zulässigen Formen für Menschen fehlt — der Hilfetext der Maske (R00058) sollte sie tragen.

## Notizen
- **Umfang**: 5 Bubbles (I0202), gezählt in der WBS, Aufwand je Bubble 2 oder 2-4.
- **Schnitt**: nach Schnittstellen — API vor Maske. I0202 ist ohne Artboard baubar und für Agenten schon nützlich; die Maske folgt in I0204.
- **Verworfene Alternativen** (ADR-0050): *freier Text wie der Repository-Text* — Token und `ext::` gingen an jeden Key; *Basis in Felder zerlegt* — fünf Eingaben für eine Adresse, die Menschen als eine kennen; *Remotes als Einstellungszeilen* — kein Fremdschlüssel, kein 409.
