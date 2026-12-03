---
id: R00058
status: Neu
datum: 2026-12-03
---

# R00058: Git-Remotes und Zuordnungen in den Einstellungen pflegen

## Beschreibung

Der Superadmin pflegt die Git-Remotes und die Zuordnungen der Anwendungen in den Einstellungen der Instanz, ohne die API zu kennen. Im neuen Abschnitt „Git-Remotes“ sieht er die Remotes mit der Zahl der Anwendungen, legt an, ändert mit einem Hinweis auf die Folgen und entfernt mit Bestätigung. Im Abschnitt „Anwendungen“ sieht er je Anwendung die Klon-Adresse zum Kopieren und legt ihre Zuordnungen fest, mit einer Vorschau der Adresse vor dem Speichern. Jede Abweisung des Servers steht in Worten an dem Feld, das sie betrifft.

Auslöser ist der Auftrag des Betreibers vom 2026-12-02 (Karte #203): Register „Superadmin, Instanz-Einstellungen, Artboard D0004 neuer Abschnitt“ und Zuordnungen „im Abschnitt ‚Anwendungen‘ (#24) pflegbar“. R00056 und R00057 bringen dieselben Fähigkeiten über die API; diese Anforderung gibt sie dem Menschen.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 (Weboberfläche und REST-API gleichberechtigt) und Leitlinie „Oberfläche spricht nur über die REST-API, genau wie die Agenten“; jede Gestaltung wird vor dem Bau freigegeben.

Die Anforderung klammert **I0204** „Git-Remotes in der Maske pflegen“ und **I0205** „Zuordnungen in der Maske pflegen“ (beide D0004 Superadmin: Einstellungen der Instanz). Sie haben ein gemeinsames Ziel (der Mensch pflegt, was der Agent liest) und dasselbe Artboard; gebaut werden sie parallel.

### Domänenbezug
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md), [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)

Die Begriffe „Git-Remote“, „Anwendung“, „Zuordnung“ und „Klon-Adresse“ fehlen im Glossar (offene Frage an den fachspezialist).

## User Stories

Gegeben in allen Szenarien: der Superadmin ist angemeldet und hat die Einstellungen der Instanz offen; Remotes `github` = `git@github.com:organisation/` und `gitnas` = `ssh://gitnas/srv/git/`; Anwendungen `kd` „kanbanD“ mit der Zuordnung `gitnas` + `kanbanD.git` (klonen von) und `gw` „gitreviewA“ ohne Zuordnung. Herstellbar über R00056 und R00057.

### US-1
**Remotes sehen und anlegen**

Als Superadmin möchte ich die Git-Remotes in den Einstellungen sehen und neue anlegen, damit ich nicht über die API gehen muss.

**Szenario: Liste und Anlegen**
- **Gegeben** die beiden Remotes
- **Wenn** der Superadmin den Abschnitt „Git-Remotes“ öffnet und `gitlab` „GitLab“ mit `git@gitlab.com:team/` anlegt
- **Dann** zeigt die Liste `github` (0 Anwendungen), `gitlab` (0) und `gitnas` (1) mit Name und Basis

**Szenario: Zugangsdaten**
- **Gegeben** der Dialog zum Anlegen
- **Wenn** der Superadmin als Basis `https://user:pass@github.com/o/` einträgt und speichert
- **Dann** steht am Feld Basis der Satz „Diese Adresse enthält Zugangsdaten. kanbanE speichert keine Passwörter oder Token; Agenten verwenden ihre eigenen Schlüssel. Trage die Adresse ohne Passwort oder Token ein.“ und seine Eingaben bleiben

### US-2
**Folgen vor dem Ändern sehen**

Als Superadmin möchte ich vor dem Speichern sehen, wie viele Anwendungen eine Änderung der Basis trifft, damit ich keinen Agenten unbemerkt umleite.

**Szenario: Basis ändern**
- **Gegeben** `gitnas` mit 1 Anwendung
- **Wenn** der Superadmin die Basis von `gitnas` auf `ssh://gitnas2/git/` ändert
- **Dann** steht vor dem Speichern der Hinweis, dass die Änderung auf 1 Anwendung wirkt
- **Und** nach dem Speichern zeigt die Liste die neue Basis

### US-3
**Entfernen mit Schutz**

Als Superadmin möchte ich einen Remote nur nach Bestätigung entfernen und erfahren, warum ein verwendeter bleibt.

**Szenario: Verwendet**
- **Gegeben** `gitnas` mit 1 Anwendung
- **Wenn** der Superadmin `gitnas` entfernen will und bestätigt
- **Dann** steht in der Zeile, dass `gitnas` von 1 Anwendung verwendet wird, und `gitnas` bleibt

### US-4
**Klon-Adresse sehen und Zuordnungen festlegen**

Als Superadmin möchte ich je Anwendung die Klon-Adresse sehen und ihre Remotes mit Pfad festlegen, damit ich prüfe, was Agenten bekommen, bevor sie es bekommen.

**Szenario: Zuordnen mit Vorschau**
- **Gegeben** `gw` ohne Zuordnung
- **Wenn** der Superadmin für `gw` `github` + `gitreviewA.git` als „klonen von“ und `gitnas` + `gitreviewA.git` zuordnet
- **Dann** hat die Vorschau vor dem Speichern `git@github.com:organisation/gitreviewA.git` gezeigt
- **Und** die Liste der Anwendungen zeigt bei `gw` diese Klon-Adresse als Text mit „Kopieren“

**Szenario: Fehler am Feld**
- **Gegeben** der Dialog der Zuordnungen von `gw`
- **Wenn** der Superadmin den Pfad `../x` einträgt und speichert
- **Dann** steht der Fehler des Servers an diesem Pfad, und alle Eingaben bleiben

## Funktionale Anforderungen
- Abschnitt „Git-Remotes“ in den Einstellungen der Instanz: Liste mit Kürzel, Name, Basis und Zahl der Anwendungen; Zustände leer, lädt, Ladefehler.
- Anlegen und Ändern (Kürzel, Name, Basis) mit Hilfetext zu den zulässigen Formen und „keine Zugangsdaten“; beim Ändern von Basis oder Kürzel eines verwendeten Remotes vor dem Speichern der Folgenhinweis (siehe unten).
- Folgenhinweis (Wortlaut bindend, PO 2026-12-03): eine Hinweiszeile (`status`) im Dialog „Ändern“, kein Bestätigungsschritt; sie erscheint, sobald Basis oder Kürzel vom gespeicherten Wert abweichen und N ≥ 1 ist, nicht bei Änderung des Namens allein und nicht bei N = 0; N kommt aus der Zahl `anwendungen` der Liste; setzt der Benutzer den Wert zurück, verschwindet sie.
  - Basis geändert: N = 1 „Diese Änderung wirkt auf 1 Anwendung: Agenten erhalten sofort die neue Klon-Adresse.“, N ≥ 2 „Diese Änderung wirkt auf N Anwendungen: Agenten erhalten sofort die neuen Klon-Adressen.“
  - Kürzel geändert: N = 1 „Diese Änderung wirkt auf 1 Anwendung: Agenten sehen sofort das neue Kürzel.“, N ≥ 2 „Diese Änderung wirkt auf N Anwendungen: Agenten sehen sofort das neue Kürzel.“
  - beides geändert: N = 1 „Diese Änderung wirkt auf 1 Anwendung: Agenten erhalten sofort die neue Klon-Adresse und sehen das neue Kürzel.“, N ≥ 2 „Diese Änderung wirkt auf N Anwendungen: Agenten erhalten sofort die neuen Klon-Adressen und sehen das neue Kürzel.“
- Dauerhafte Feldhilfe unter Basis: „Keine Zugangsdaten — Agenten verwenden ihre eigenen Schlüssel.“ Abweisung `remote.basis-zugangsdaten` am Feld Basis (`alert`, die Eingabe bleibt): „Diese Adresse enthält Zugangsdaten. kanbanE speichert keine Passwörter oder Token; Agenten verwenden ihre eigenen Schlüssel. Trage die Adresse ohne Passwort oder Token ein.“ `remote.basis-ungueltig` behält einen eigenen, allgemeinen Satz zur Form; beide Sätze werden nicht gemischt.
- Entfernen mit Bestätigung: „Git-Remote „<kürzel>“ entfernen?“ / „Der Remote wird aus dem Register entfernt.“, Abbrechen zuerst fokussiert. 409 `remote.verwendet` steht in der Zeile (N aus der Serverantwort): N = 1 „Der Remote „<kürzel>“ wird von 1 Anwendung verwendet. Entferne zuerst die Zuordnung.“, N ≥ 2 „Der Remote „<kürzel>“ wird von N Anwendungen verwendet. Entferne zuerst die Zuordnungen.“
- Abschnitt „Anwendungen“: Klon-Adresse je Anwendung als Text mit „Kopieren“; Zuordnungen mit Remote-Auswahl (aus der Liste der Remotes), Pfad, „klonen von“ als Radiogruppe, Vorschau, Zeile hinzufügen und entfernen; Speichern sendet die ganze Liste. Die Zuordnungen stehen im eigenen Dialog „Remotes · <Name> (<Kürzel>)“, geöffnet über die Zeilenaktion „Remotes“; „Ändern“ enthält Name und Notiz; jeder Dialog speichert nur seinen Umfang.
- Der Repository-Text heißt in der Maske „Notiz“.
- Der Browser prüft keine Adresse; die Vorschau ist reine Verkettung, jede Abweisung kommt vom Server und steht am betroffenen Feld.
- Wortlaute (PO 2026-12-03, bindend wie im Artboard D0004):
  - Git-Remotes: Leerhinweis „Noch keine Git-Remotes eingetragen.“; Ladefehler „Die Git-Remotes konnten nicht geladen werden.“ mit „Erneut versuchen“; `remote.basis-ungueltig` „Die Basis hat keine zulässige Form. Verwende eine der unten gezeigten Formen.“; „Dieses Kürzel ist bereits vergeben.“; „Dieser Name ist bereits vergeben.“; 404 „Der Remote „<kürzel>“ wurde inzwischen entfernt.“ mit „Neu laden“.
  - Dialog „Remotes“: Einleitung „Lege je Remote höchstens einen Pfad fest. Sobald mindestens eine Zeile vorhanden ist, wähle genau eine Klonquelle.“; „Zeile hinzufügen“; „Zeile entfernen“; „Vorschau der Klon-Adresse“, ohne Klonquelle „Wähle zuerst „klonen von“.“; Radiogruppe ohne Wahl „Wähle genau eine Zeile als Klonquelle.“; `anwendung.pfad-ungueltig` „Trage einen relativen Git-Pfad ohne „..“ ein.“; `anwendung.remote-unbekannt` „Dieser Remote ist nicht mehr verfügbar.“ mit „Neu laden“ (der entfernte Remote ist nicht mehr wählbar, der Pfad bleibt); Senden „Zuordnungen werden gespeichert …“; „Keine Notiz.“
  - Liste der Anwendungen: „Klon-Adresse“; „Keine Klon-Adresse.“; „Kopieren“ (nur bei vorhandener Klon-Adresse); „Kopiert.“

## Nicht-funktionale Anforderungen
- Sicherheit: Name, Basis, Pfad, Vorschau und Klon-Adresse nur als Text (`textContent`), nie als Link, `src` oder Markup; „Kopieren“ ist keine Navigation.
- Benutzerfreundlichkeit: Punkte der Prüfliste Oberfläche aus `AI-Team/entwickler.md` (veraltete Antworten, Fokus, Senden einmal, Fehlermeldungen je Feld und als `alert`); hell, dunkel, 360 px; Radiogruppe per Tastatur.

## Akzeptanzkriterien

In Klammern die vorgeschlagene Testebene; die endgültige nennt der entwickler im Bericht. Die Fähigkeiten selbst sind in R00056 und R00057 auf Interactor-Ebene abgenommen; hier zählt, was der Mensch im Browser sieht (Browser-Eigenes). Kein Hot Path.

### Git-Remotes in der Maske pflegen (I0204)
- [ ] **K1** Gegeben `github` (0 Anwendungen) und `gitnas` (1), wenn der Superadmin den Abschnitt „Git-Remotes“ öffnet und `gitlab` „GitLab“ mit `git@gitlab.com:team/` anlegt, dann zeigt die Liste `github` 0, `gitlab` 0, `gitnas` 1 mit Name und Basis, der Fokus steht auf `gitlab`; ohne Remote steht der Leerhinweis; ein Name `<img src=x onerror=alert(1)>` erscheint als Text, und der Abschnitt enthält kein `<a>` mit Name oder Basis. Heute rot: den Abschnitt gibt es nicht. (US-1; Browser)
- [ ] **K2** Gegeben `gitnas` mit 1 Anwendung und `github` mit 0, wenn der Superadmin die Basis von `gitnas` ändert, dann steht vor dem Speichern „Diese Änderung wirkt auf 1 Anwendung: Agenten erhalten sofort die neue Klon-Adresse.“ (Hinweiszeile, kein Bestätigungsschritt) und nach dem Speichern die neue Basis in der Liste; bei `github` (0 Anwendungen) und bei einer Änderung des Namens allein steht kein solcher Hinweis, und setzt der Benutzer die Basis zurück, verschwindet er; eine Basis mit Zugangsdaten (auch `ssh://ghp_abc@github.com/o/`) zeigt am Feld Basis als `alert` den Satz „Diese Adresse enthält Zugangsdaten. kanbanE speichert keine Passwörter oder Token; Agenten verwenden ihre eigenen Schlüssel. Trage die Adresse ohne Passwort oder Token ein.“, `ext::sh -c x` den allgemeinen Satz zur Form, unter dem Feld steht dauerhaft „Keine Zugangsdaten — Agenten verwenden ihre eigenen Schlüssel.“, die Eingaben bleiben, Doppelklick sendet einmal. (US-1, US-2; Browser mit verzögertem Fake)
- [ ] **K3** Gegeben `gitnas` mit 1 Anwendung und `github` mit 0, wenn der Superadmin `github` nach Bestätigung entfernt, dann fehlt die Zeile; entfernt er `gitnas`, steht in der Zeile „von 1 Anwendung verwendet“ (bei 2 Anwendungen „von 2 Anwendungen verwendet“, „Entferne zuerst die Zuordnungen.“), und `gitnas` bleibt; Abbrechen sendet nichts (Anfragezähler 0); wurde `github` in einem zweiten Tab entfernt, zeigt Ändern oder Entfernen den Hinweis mit dem Ausweg „neu laden“, und nach dem Neuladen fehlt die Zeile. (US-3; Browser mit zwei Sitzungen)

### Zuordnungen in der Maske pflegen (I0205)
- [ ] **K4** Gegeben `gw` ohne Zuordnung, wenn der Superadmin für `gw` `github` + `gitreviewA.git` als „klonen von“ und `gitnas` + `gitreviewA.git` zuordnet, dann zeigt die Vorschau vor dem Speichern `git@github.com:organisation/gitreviewA.git`, das Speichern sendet die Liste genau einmal, und die Liste der Anwendungen zeigt bei `gw` diese Klon-Adresse als Text; „Kopieren“ legt genau sie in die Zwischenablage und meldet „Kopiert.“; eine Anwendung ohne Zuordnung bietet kein „Kopieren“. (US-4; Browser)
- [ ] **K5** Gegeben der Dialog der Zuordnungen von `gw`, wenn der Superadmin den Pfad `../x` speichert, dann steht `anwendung.pfad-ungueltig` in Worten am Pfad dieser Zeile; zwei Klonquellen sind über die Radiogruppe nicht wählbar, keine Klonquelle bei zwei Zeilen zeigt den Fehler an der Radiogruppe; wurde `gitnas` in einem zweiten Tab entfernt, zeigt das Speichern mit `gitnas` den Fehler `anwendung.remote-unbekannt` mit dem Ausweg „neu laden“, danach bietet die Auswahl `gitnas` nicht mehr an; die Eingaben bleiben jeweils. (US-4; Browser mit zwei Sitzungen)
- [ ] **K6** Gegeben `kd` mit dem Repository-Text `ssh://host/kanbanD` und der Zuordnung zu `gitnas`, wenn der Superadmin die Zuordnungen von `kd` öffnet, dann steht der Repository-Text als „Notiz“ unverändert daneben, die Radiogruppe wechselt per Pfeiltasten, der Fokus bleibt im Dialog, und Vorschau und Klon-Adresse sind Text ohne `<a>`, `href` oder `src`; hell, dunkel und 360 px ohne waagrechtes Scrollen. (US-4; Browser)

## Betroffene Verzeichnisstruktur
- Oberfläche in `Source/KanbanE.Web/wwwroot/` im Rahmen der Einstellungen der Instanz (#22): neuer Baustein für den Abschnitt „Git-Remotes“, Erweiterung des Abschnitts „Anwendungen“ (#24).
- Browser-Tests in `Source/KanbanE.AcceptanceTests/Testfaelle/Anwendungsregister/`.

## Technische Überlegungen

### Ablauf
1. **Git-Remotes** — Abschnitt lädt `GET /api/git-remotes` → Liste; Dialog Anlegen/Ändern → `POST`/`PUT` → Liste neu, Fokus auf die Zeile; Hinweis aus der Zahl `anwendungen` der Liste; Entfernen → Bestätigung → `DELETE` → 204 oder 409 in der Zeile
2. **Anwendungen** — Liste aus `GET /api/anwendungen` mit `klonAdresse`; Dialog der Zuordnungen lädt `GET /api/git-remotes` für die Auswahl; Vorschau = Basis + Pfad; Speichern → `PUT /api/anwendungen/{kuerzel}/remotes`; Fehlercode → Feld

### Grobentwurf (Vorplanung)

| Bubble | Eingabe → Ausgabe | Aufwand |
|---|---|---|
| B0666 Abschnitt Git-Remotes lesend | Ansicht → `GET /api/git-remotes` → Liste | 2 |
| B0667 Anlegen und Ändern mit Folgenhinweis | Dialog → `POST`/`PUT` → Liste, Fehlertext je Code | 2-4 |
| B0668 Entfernen mit Bestätigung und Fehlerpfaden | Zeilenaktion → `DELETE` → Liste bzw. Meldung | 2 |
| B0669 Testfälle „Git-Remotes in der Maske“ | Bausteine → Browser-Treiber | 2 |
| B0670 Klon-Adresse in der Liste der Anwendungen | Liste → Klon-Adresse je Zeile, Kopieren | 2 |
| B0671 Zuordnungen bearbeiten | Dialog → Liste → `PUT …/remotes` | 2-4 |
| B0672 Fehler des Servers an der Zuordnung | Antwort → Fehlertext am Feld | 2 |
| B0673 Testfälle „Zuordnungen in der Maske“ | Bausteine → Browser-Treiber | 2 |

**Wichtige Einstiegsstellen:** Rahmen der Einstellungen (#22, `Signaleendpunkt`-Muster auf der Oberfläche), Abschnitt „Anwendungen“ aus B0376; Kopieren-Baustein aus der Key-Maske (D0004/D0005 „Kopiert.“).

### Hinweise für den gestalter (Artboard D0004)
- **Neuer Abschnitt „Git-Remotes“** nach dem Abschnitt „Anwendungen“ (oder davor, Wahl des gestalter), Zustände: Liste, leer, lädt, Ladefehler, Anlegen, Ändern mit Hinweis „wirkt auf N Anwendungen“ (N = 1 und N = 0), Abweisung Zugangsdaten (eigener Satz), Abweisung Form, 409 vergeben (Kürzel, Name), Bestätigung Entfernen, 409 „von N Anwendungen verwendet“ in der Zeile, 404 nach fremdem Entfernen mit „neu laden“, Fremdtext im Namen.
- **Hilfetext** zur Basis: die drei Formen mit Beispiel (`ssh://gitnas/srv/git/`, `git@github.com:organisation/`, `https://github.com/organisation/`), „endet auf `/` (bzw. `:`)“, und dauerhaft, wörtlich: „Keine Zugangsdaten — Agenten verwenden ihre eigenen Schlüssel.“
- **Folgenhinweis** (Wortlaute siehe Funktionale Anforderungen): eine `status`-Zeile im Dialog „Ändern“, keine Bremse, kein Bestätigungsschritt; zu zeichnen: Basis geändert N = 1 und N ≥ 2, Kürzel geändert, beides geändert, ohne Hinweis bei N = 0 und bei Name allein, Hinweis verschwindet beim Zurücksetzen.
- **Abschnitt „Anwendungen“**: Spalte bzw. Zeile Klon-Adresse in Festschrift als Text mit „Kopieren“ und „Kopiert.“; Zuordnungen im eigenen Dialog „Remotes“ (entschieden, PO #203; Wahl erledigt): Zeilen mit Remote-Auswahl, Pfad, „klonen von“ als Radiogruppe, Vorschau der Adresse, „Zeile hinzufügen“, „Zeile entfernen“; Zustände leer (keine Zuordnung), eine, zwei, Fehler am Pfad, Fehler an der Radiogruppe, Remote unbekannt mit „neu laden“, sendet.
- Der Repository-Text heißt „Notiz“ und steht unter den Zuordnungen.
- Jeder Zustand hell, dunkel und 360 px; die Wortlaute gibt der product-owner frei.
- Artboard freigegeben (PO #203, `AI-Team/po-entscheidungen.md` Z. 153, mit Änderung nur im Wortlaut „in Gebrauch“ bei N ≥ 2, Commit 4822e61): die Voraussetzung für B0666 und B0670 ist erfüllt. Die Alternative `#anwendung-remotes-alternative` entfällt und wird nicht gebaut.

## Tests
**Unit:** keine — die Oberfläche hat keine eigene Regel (keine Adressprüfung im Browser).
**Integration:** abgedeckt durch R00056 und R00057.
**E2E (Browser):** K1–K6 mit verzögertem Fake für Senden und veraltete Antworten, zwei Sitzungen für fremdes Entfernen, Fremdtext, Tastatur, Darstellung.

## Abhängigkeiten
- Abhängig von: R00056 (I0202), R00057 (I0203), Artboard D0004 mit den Abschnitten oben (gestalter; Freigabe product-owner erteilt 2026-12-03)
- Blockiert: —

## Offene Fragen
- Entschieden (PO #203, `AI-Team/po-entscheidungen.md` Z. 152): eigener Dialog „Remotes“.
- fachspezialist: Glossar „Git-Remote“, „Zuordnung“, „Klon-Adresse“.

## Manuelle Vorbereitungstätigkeiten
- Artboard D0004 ergänzen (gestalter), Freigabe durch den product-owner vor B0666 und B0670 — erledigt 2026-12-03.

## Manuelle Nachbereitungstätigkeiten
- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Der Betreiber pflegt die Remotes und Zuordnungen nicht über rohe API-Aufrufe, sondern dort, wo er schon die Anwendungen pflegt. Ohne Maske bliebe das Register leer, und Agenten fänden keine Klon-Adresse. Der Folgenhinweis vor dem Ändern der Basis ist der Hebel gegen den teuersten Fehler dieses Registers: eine Änderung, die still alle Agenten umleitet. Die Vorschau zeigt vor dem Speichern genau die Zeichenkette, die ein Agent später ausführt, und „Kopieren“ lässt den Menschen sie selbst prüfen. Dass jede Abweisung vom Server kommt und am Feld steht, hält die Regel an einer Stelle; Browser und Server können nicht auseinanderlaufen.

## Missing-Docs
- Keine.

## Notizen
- **Umfang**: 8 Bubbles (I0204: 4, I0205: 4), gezählt in der WBS, Aufwand je Bubble 2 oder 2-4.
- **Verworfene Alternativen**: *Prüfung der Adresse auch im Browser* — zwei Sprachen derselben Regel, Grenzwerte driften (Lehre „Regel in zwei Sprachen“); *Masken mit der API zusammen bauen* (Muster I0022) — die API wäre bis zur Freigabe des Artboards aufgehalten; zulässig, falls das Artboard vor dem Bau steht.
