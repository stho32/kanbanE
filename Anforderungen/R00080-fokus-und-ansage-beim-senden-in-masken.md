---
id: R00080
status: Erledigt
datum: 2026-12-03
---

# R00080: Fokus und Ansage beim Senden in Anlege- und Ändern-Masken

## Beschreibung

Wer in einer Anlege- oder Ändern-Maske sendet, verliert dabei nicht mehr seinen Platz. Heute sperrt jede dieser Masken den gedrückten Knopf für die Dauer der Anfrage so, dass der Browser den Fokus auf die Seite selbst (`BODY`) wirft. Wer per Tastatur oder mit Hilfstechnik arbeitet, steht dann bis zur Antwort nirgends, hört nicht, dass gesendet wird, und muss sich nach einer Abweisung erst zurück in die Maske tasten. Künftig bleibt der Fokus während des Sendens am gedrückten Knopf bzw. im Feld, aus dem gesendet wurde. Er wird als „nicht verfügbar“ angesagt, und bis zur Antwort bewirkt keine weitere Bedienung etwas. Dazu sagt die Hilfstechnik in „Neue Aufgabe“ und „Passwort ändern“ die Meldung am Feld sofort an, wie es alle anderen Masken schon tun.

Die Anforderung deckt die Befundkarte #223 ab (Härtung aus dem Nachtest 202-entwicklertester-2: verzögerter POST „Benutzer anlegen“, Fokus auf `BODY`, nach der 409 am Kürzelfeld; Kommentar des Directors aus 193-entwickler-2: Feldmeldungen ohne Alert). Sie überträgt die Fokusregel des PO für das Aufgabenfenster (PO #101, `AI-Team/po-entscheidungen.md`: „während des Sendens bleibt er am gedrückten Knopf (`aria-disabled`, nicht `disabled`)“, nie `BODY`) auf die Masken aus „Sendewege“. Server, API und Datenbank ändern sich nicht.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 7 (vollständig per Tastatur, barrierefrei).

### Domänenbezug
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md) und [Person](../Dokumentation/Domaenenwissen/D00040-person.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md) und [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md)
- [Kürzel](../Dokumentation/Domaenenwissen/D00041-kuerzel.md)
- [Erstpasswort](../Dokumentation/Domaenenwissen/D00043-erstpasswort.md)

### Sendewege

Die Menge, über die abgenommen wird. Sie ist abgeschlossen: weitere Masken kommen nur über eine eigene Karte dazu (#224 „Senden hält den Fokus — weitere Wege“).

| Nr | Maske | Sendeweg (Auslöser) | heute: Fokus beim Senden | Beleg |
|---|---|---|---|---|
| 1 | Benutzerverwaltung | Benutzer anlegen („Anlegen“) | `BODY` | `benutzer.js:579` `disabled` am Knopf; Nachtest #202 |
| 2 | Benutzerverwaltung | Passwort neu setzen („Passwort setzen“) | `BODY` | `benutzer-passwort.js:182` |
| 3 | Personen | Person anlegen („Anlegen“) | `BODY` | `personen.js:584` |
| 4 | Eigene API-Keys | API-Key anlegen („Anlegen“, auch Enter im Namensfeld) | `BODY` bei Klick und bei Enter | `api-keys.js:364-365` (auch das Namensfeld `disabled`) |
| 5–7 | Klassen-Vorgabe | Klasse anlegen, ändern, entfernen | `BODY` | `klassen.js:365-367` (Knöpfe, Auswahlknöpfe, Farbwahl) |
| 8–10 | Signale | Signal anlegen, ändern, entfernen | `BODY` | `signale.js:367-369` |
| 11–13 | Anwendungen | Anwendung anlegen, ändern, entfernen | `BODY` | `anwendungen.js:268` |
| 14 | Board-Umschalter | Board anlegen („Anlegen“) | `BODY` | `board-anlegen.js:139-140` |
| 15 | Neue Aufgabe | „Anlegen“, „Anlegen und nächste“, Strg+Enter | `BODY` bei Klick; im Feld bleibt er (Feld nur `readOnly`) | `aufgabe-neu.js:257-259` |
| 16 | Passwort ändern | „Passwort ändern“ | `BODY` bei Klick | `passwort-aendern.js:160` |
| 17 | Passwortpflicht | „Passwort ändern“ | `BODY` bei Klick | `passwortpflicht.js:191` |
| 18 | Kürzel-Dialog (Personen und Benutzerverwaltung) | „Folgen prüfen“ (auch Enter im Feld „Neues Kürzel“), danach „Kürzel ändern“ | Statuszeile statt Auslöser, bei Klick und bei Enter; Knöpfe und Haken `disabled` | `kuerzel-aendern.js:300-311`, `index.html:680` (`tabindex="-1"`); PO #223 |
| — | Benutzerverwaltung | Benutzer löschen | kein Befund: `aria-disabled` | `benutzer-loeschen.js:139-145` |

Auf allen Wegen außer 4 und 18 bleibt der Fokus beim Enter in einem Textfeld erhalten (soweit der Weg ein Textfeld hat), weil die Felder änderbar oder nur schreibgeschützt bleiben. Betroffen ist dort der Klick, beim API-Key auch das Enter. Weg 18 legt den Fokus heute nicht auf `BODY`, sondern bei Klick und Enter bewusst auf die Statuszeile; das widerspricht PO #101 („am gedrückten Knopf“), darum gehört er dazu (PO #223, `AI-Team/po-entscheidungen.md` Zeile 166). Die Mechanik ist am Browser der Tests geprobt (Chrome for Testing 159, je Fall eine eigene Seite, zweimal): fokussierter Knopf `disabled` → `BODY`, `aria-disabled` → bleibt am Knopf, fokussiertes Feld `disabled` → `BODY`, `readOnly` → bleibt im Feld. Die Zuordnung je Maske folgt aus dem Code (Spalte Beleg). Am laufenden Programm geprobt ist nur Weg 1 (Nachtest #202); Weg 18 folgt aus dem Code (`setzeSendend` fokussiert die Statuszeile).

## User Stories

„Eingerichtete Instanz“ heißt: Superadmin `sa` und Ablageordner festgelegt (zentrale Hilfe der Testsprache). `mi` („Mira Imhof“) hat `bearbeiten` auf „Entwicklung“. „Verzögert“ heißt: der Test hält die Anfrage 1,5 s an, bevor der Server antwortet.

### US-1

**Beim Senden den Platz behalten**

Als Superadmin `sa`, der mit Tastatur und Bildschirmleser Benutzer anlegt, möchte ich nach dem Absenden am selben Knopf bleiben und hören, dass gesendet wird, damit ich nach einer Abweisung ohne Suchen weiterarbeiten kann.

**Szenario: Benutzer anlegen mit vergebenem Kürzel** (Herkunftsprobe Nachtest #202)
- **Gegeben** die eingerichtete Instanz mit Benutzer `jb`, `sa` in „Benutzer anlegen“ mit Anmeldename `jb2`, Kürzel `jb`, Name „Jonas Bauer“ und einem gültigen Startpasswort, die Antwort ist verzögert
- **Wenn** er „Anlegen“ wählt
- **Dann** liegt der Fokus nach 100 ms und nach 1,2 s auf „Anlegen“, der Knopf wird als nicht verfügbar angesagt, und „Benutzer wird angelegt …“ steht in der Statuszeile
- **Und** nach der Antwort „Kürzel vergeben“ liegt der Fokus im Feld „Kürzel“ mit der Meldung, nie auf der Seite selbst

**Szenario: Zweimal senden**
- **Gegeben** dieselbe Lage, die Antwort ist verzögert
- **Wenn** `sa` „Anlegen“ wählt und nach 300 ms noch einmal klickt bzw. Enter drückt
- **Dann** geht genau eine Anfrage an den Server, und der Fokus bleibt auf „Anlegen“

**Szenario: Mit Enter aus dem Feld**
- **Gegeben** `mi` auf „Eigene API-Keys“ mit dem Namen „Laptop“ im Namensfeld, die Antwort ist verzögert
- **Wenn** sie im Namensfeld Enter drückt
- **Dann** bleibt der Fokus während des Sendens im Namensfeld, das Feld ist schreibgeschützt, und nach dem Erfolg liegt der Fokus dort, wo R00034 ihn hinlegt

### US-2

**Jede Anlege- und Ändern-Maske verhält sich gleich**

Als `mi` bzw. `sa`, die nacheinander Personen, Klassen, Signale und Anwendungen pflegt, möchte ich, dass jede Maske beim Senden gleich reagiert, damit ich mich nicht je Maske neu orientieren muss.

**Szenario: Jeder Sendeweg**
- **Gegeben** die eingerichtete Instanz mit je einer Klasse, einem Signal und einer Anwendung, alle Antworten verzögert
- **Wenn** `sa` nacheinander jeden der 18 Sendewege aus „Sendewege“ mit gültiger Eingabe auslöst (per Klick und, wo ein Textfeld sendet, mit Enter)
- **Dann** liegt der Fokus bei jedem Weg während des Sendens am Auslöser bzw. im Feld, nie auf der Seite selbst
- **Und** eine Antwort 500 lässt den Fokus ebenfalls in der Maske

**Szenario: Nebenbedienung während des Sendens**
- **Gegeben** `sa` hat in „Klasse anlegen“ die Farbe „Grün“ gewählt und gesendet, die Antwort ist verzögert
- **Wenn** er während des Sendens eine andere Farbe anklickt, mit den Pfeiltasten wechselt oder „Abbrechen“ wählt
- **Dann** bleibt „Grün“ gewählt, die Maske bleibt offen, und es geht genau eine Anfrage hinaus
- **Und** in „Neue Aufgabe“ bewirkt „Abbrechen“, in „Passwort ändern“ „Passwort anzeigen“ und in „Benutzer anlegen“ „Vorschlag erzeugen“ während des Sendens ebenso nichts

**Szenario: Kürzel ändern in zwei Schritten**
- **Gegeben** der Agent `pk` „Prüfagent“, `sa` im Dialog „Kürzel ändern“ mit dem neuen Kürzel `pko`, beide Antworten verzögert
- **Wenn** er „Folgen prüfen“ wählt und nach der Warnung den Haken setzt und „Kürzel ändern“ wählt
- **Dann** liegt der Fokus während jeder Anfrage auf dem gewählten Knopf, als nicht verfügbar angesagt, und die Statuszeile sagt „Folgen werden geprüft …“ bzw. „Kürzel wird geändert …“ an, ohne den Fokus zu nehmen
- **Und** nach der Prüfung liegt der Fokus auf der Überschrift der Folgen, nach dem Wechsel auf der Zeilenaktion von `pko`, wie R00052 es festlegt

### US-3

**Meldungen am Feld sofort hören**

Als `mi`, die mit Bildschirmleser eine Aufgabe anlegt oder ihr Passwort ändert, möchte ich eine Abweisung sofort hören, damit ich weiß, welches Feld ich korrigieren muss.

**Szenario: Titel aus Leerzeichen**
- **Gegeben** `mi` auf dem Board „Entwicklung“ in „Neue Aufgabe“ mit dem Titel aus drei Leerzeichen
- **Wenn** sie mit Strg+Enter anlegt
- **Dann** sagt die Hilfstechnik „Der Titel braucht 1 bis 200 Zeichen.“ sofort an, die Meldung ist dem Titel zugeordnet, und der Fokus liegt im Titel

**Szenario: Unbekanntes Kürzel**
- **Gegeben** `mi` in „Neue Aufgabe“ mit Titel „Login reparieren“ und Zuständige `zz`
- **Wenn** sie anlegt
- **Dann** wird „Mindestens ein Kürzel ist unbekannt.“ sofort angesagt, dem Feld „Zuständige“ zugeordnet

**Szenario: Wiederholung ungleich, genau eine Ansage**
- **Gegeben** `mi` auf „Passwort ändern“ mit einer Wiederholung, die vom neuen Passwort abweicht
- **Wenn** sie sendet
- **Dann** wird „Die Wiederholung stimmt nicht mit dem neuen Passwort überein.“ genau einmal angesagt, dem Feld „Neues Passwort wiederholen“ zugeordnet
- **Und** mit falschem bisherigen Passwort wird „Das bisherige Passwort stimmt nicht. Bitte prüfe es.“ ebenso angesagt

## Funktionale Anforderungen

- Während des Sendens bleibt der Fokus am Auslöser bzw. im sendenden Feld; der Auslöser ist als nicht verfügbar gekennzeichnet (`aria-disabled`), Textfelder sind schreibgeschützt, nichts in der Maske ist `disabled`.
- Bis zur Antwort bewirkt in der sendenden Maske kein Klick, keine Taste und keine Auswahl etwas; je Absenden geht genau eine Anfrage hinaus.
- Nach der Antwort bleibt der Fokus, wo die Anforderung der Maske ihn hinlegt (Feld mit Meldung, Meldung, Auslöser, Ziel nach dem Erfolg), nie auf `BODY`.
- Gesperrte Knöpfe sehen hell und dunkel aus wie heute.
- Das Sperren beim Senden steht an genau einer Stelle der Oberfläche, und jede Maske aus „Sendewege“ nutzt sie.
- Jede Feldmeldung im ausgelieferten Markup der Oberfläche (`index.html`) ist ein Alert und dem Feld zugeordnet; in „Passwort ändern“ wird eine Feldmeldung genau einmal angesagt.

## Nicht-funktionale Anforderungen

- Benutzerfreundlichkeit: WCAG 2.2, 2.4.3 (Fokusreihenfolge), 4.1.3 (Statusmeldungen); Fokusregel PO #101 sinngemäß für alle Masken aus „Sendewege“.
- Performance, Sicherheit: nicht berührt (keine neue Anfrage, kein neuer Weg).

## Akzeptanzkriterien

### Fokus beim Senden (I0224)
- [x] Gegeben `sa` legt den Benutzer `jb2` mit dem vergebenen Kürzel `jb` an und die Antwort kommt erst nach 1,5 s, wenn er „Anlegen“ wählt, dann liegt der Fokus nach 100 ms und nach 1,2 s auf „Anlegen“, das als nicht verfügbar gekennzeichnet ist, und nach der Abweisung im Feld „Kürzel“. (Browser; heute rot: `BODY`) — Beleg: `BenutzerverwaltungBrowserTests.Wenn_das_Kuerzel_vergeben_ist_…` (Klick, Enter, echte 409; rot vorher: `BODY` bzw. kein Sperrattribut).
- [x] Gegeben jeder der 18 Sendewege mit gültiger Eingabe und verzögerter Antwort, wenn per Klick bzw. mit Enter im Textfeld gesendet wird, dann liegt der Fokus nach 100 ms und nach 1,2 s am Auslöser bzw. im Feld und nach einer Antwort 500 in der Maske, bei keinem Weg auf `BODY` oder einer Statuszeile; die Positivkontrolle „Benutzer löschen“ besteht dieselbe Probe schon heute. (Browser, Abtastung über die Liste; heute rot für alle 18 Wege, Weg 18 mit Fokus auf der Statuszeile) — Beleg: `SendefokusBrowserTests`: 37 Fehlerfälle einschließlich aller 18 Wege und der Positivkontrolle; 100/1.200 ms, danach 500.
- [x] Gegeben eine verzögerte Antwort, wenn auf einem der 18 Wege nach 300 ms ein zweites Mal geklickt bzw. Enter gedrückt wird, dann geht genau eine Anfrage hinaus. (Browser, in derselben Abtastung) — Beleg: `SendefokusBrowserTests` zählt die zum jeweiligen Weg gehörenden Anfragen nach dem zweiten Bedienversuch bei 300 ms.
- [x] Gegeben „Klasse anlegen“ mit gewählter Farbe „Grün“ während des Sendens, wenn eine andere Farbe angeklickt, per Pfeiltaste gewechselt oder „Abbrechen“ gewählt wird, dann bleibt „Grün“, die Maske bleibt offen, und es geht genau eine Anfrage hinaus; ebenso „Abbrechen“ in „Neue Aufgabe“, „Passwort anzeigen“ in „Passwort ändern“ und „Vorschlag erzeugen“ in „Benutzer anlegen“. (Browser) — Beleg: `SendefokusBrowserTests.Wenn_eine_Klasse_sendet_…` (Klick, Pfeiltaste, Abbrechen); Aufgaben- und Passwortvarianten der Abtastung; Vorschlagsprobe in `BenutzerverwaltungBrowserTests`. Mutant ohne Wache rot: Grün bleibt nicht gewählt.
- [x] Gegeben `sa` ändert das Kürzel `pk` „Prüfagent“ in `pko` und beide Antworten kommen erst nach 1,5 s, wenn er „Folgen prüfen“ (Klick oder Enter im Feld) und nach dem Haken „Kürzel ändern“ wählt, dann liegt der Fokus nach 100 ms und nach 1,2 s auf dem gewählten Knopf (nicht verfügbar gekennzeichnet) bzw. im Feld, nie auf der Statuszeile; Haken, „Folgen prüfen“, „Abbrechen“ und Esc bewirken bis zur Antwort nichts (genau eine Prüf- und eine Wechselanfrage); nach der Antwort liegt der Fokus, wo R00052 ihn hinlegt (Überschrift der Folgen, Feld mit Meldung, Dialogmeldung, nach dem Erfolg Zeilenaktion bzw. Suchfeld), nie auf `BODY`, und die bestehenden Browser-Tests zu R00052 bleiben grün. (Browser, Personen und Benutzerverwaltung; heute rot: Fokus auf der Statuszeile) — Beleg: `SendefokusBrowserTests.Wenn_das_Kuerzel_in_zwei_Schritten_wechselt_…` für beide Einstiege; `KuerzelAendernImBrowserTests`, `KuerzelFokusNachListenwechselBrowserTests` und `KuerzelInDerBenutzerverwaltungImBrowserTests` als Regression.
- [x] Gegeben ein gesperrter und ein freier Knopf derselben Art, wenn beide hell und dunkel dargestellt werden, dann gleichen Hintergrund, Schriftfarbe und Zeiger des gesperrten Knopfs denen von heute (`:disabled`). (Browser, berechnete Stile) — Beleg: `SendefokusBrowserTests.Wenn_eine_Klasse_sendet_…` vergleicht Hintergrund, Schriftfarbe und Zeiger mit einem nativ deaktivierten und einem freien Knopf in beiden Farbschemata.

### Ansage der Feldmeldungen (I0225)
- [x] Gegeben das ausgelieferte Markup der Oberfläche (`index.html`), wenn jede Feldmeldung darin geprüft wird (jedes Element mit einer Kennung auf `-fehler`, auf das ein Feld verweist, oder mit den Klassen der Feldmeldungen `fehlertext`, `fehler-text`, `signal-feldfehler`), dann ist jede ein Alert. (Abtastung über das Markup; heute rot mit genau `aufgabe-titel-fehler`, `aufgabe-zustaendige-fehler`, `passwort-bisheriges-fehler`, `passwort-neues-fehler`, `passwort-wiederholung-fehler`) — Beleg: `FeldansageBrowserTests.Wenn_die_Oberflaeche_ausgeliefert_wird_…`: vorher genau fünf fehlende Alerts; Mutant ohne `role` an `klasse-farbe-fehler` rot.
- [x] Gegeben `mi` legt in „Neue Aufgabe“ den Titel aus drei Leerzeichen bzw. die Zuständige `zz` an, wenn der Server abweist, dann steht genau ein Alert mit „Der Titel braucht 1 bis 200 Zeichen.“ bzw. „Mindestens ein Kürzel ist unbekannt.“, dem Feld zugeordnet, und der Fokus liegt im Feld. (Browser; heute 0 Alerts) — Beleg: `FeldansageBrowserTests.Wenn_eine_neue_Aufgabe_abgewiesen_wird_…`: zwei Varianten, vorher 0 Alerts.
- [x] Gegeben `mi` auf „Passwort ändern“ mit abweichender Wiederholung bzw. falschem bisherigen Passwort, wenn sie sendet (auch mit dem Fokus in der Kopfzeile), dann steht die Meldung genau einmal in einem Alert am Feld und nicht zusätzlich in der Sendeansage. (Browser; heute 0 Alerts) — Beleg: `FeldansageBrowserTests.Wenn_ein_Passwort_abgewiesen_wird_…` und Feldfehler in `EigenesPasswortImBehaelterBrowserTests`: Alert am Feld ohne zusätzliche Sendeansage, Kopffokus bleibt erhalten.

Worktree-Gate auf `c83dee0b`: Warnungsbuild ohne Fehler/Warnungen, 1774 Unit-, 212 Akzeptanz- und 34 Testauswahl-Tests grün (Lauf `223-entwickler-1`).

## Betroffene Verzeichnisstruktur

Oberfläche: `Source/KanbanE.Web/wwwroot/` — der Baustein in `maske-bausteine.js`, die Aufrufe in den Masken-Skripten aus „Sendewege“, die Stile neben den bestehenden `:disabled`-Regeln, die Alerts in `index.html`. Tests: `Source/KanbanE.AcceptanceTests/Testfaelle/Oberflaeche/` für die zwei Abtastungen, die Fälle je Maske neben deren bestehenden Browser-Tests (`Benutzerverwaltung/`, `Aufgaben/`, `Benutzer/`, `Personen/`), Treiber unter `Treiber/`. Kein Code in `KanbanE.BL`, kein Weg in `KanbanE.Web/Api`.

## Technische Überlegungen

### Ablauf
1. **Absenden** (Formular-`submit` bzw. Klick auf einen Zusatzauslöser wie „Anlegen und nächste“)
   - 1.1 Wache der Maske: läuft schon eine Anfrage, nichts tun (bestehend, je Maske `sendet` bzw. `anfrageLaeuft`)
   - 1.2 `kanbanE.maskenbausteine.sperreBeimSenden(formular, true)`
   - 1.3 Anfrage wie heute
2. **Antwort**
   - 2.1 `sperreBeimSenden(formular, false)`
   - 2.2 Ausgang der Maske wie heute (Meldung, Fokus ins Feld, Schließen mit Rückgabe des Fokus an den Auslöser)

### Grobentwurf (Vorplanung, die Bubbles entscheidet der entwickler)

**Wichtige Einstiegsstellen:** die Sperrfunktion je Maske (`setzeSendend`, `zeigeSendend`, `zeigeLaufendeAnfrage`, `zeigeSenden`, `zeigeSendet`, Zeilen in „Sendewege“) ruft den Baustein, statt selbst `disabled` zu setzen.

- `kanbanE.maskenbausteine.sperreBeimSenden(formularDomElement, istGesperrt)` (Operation, DOM) — setzt `aria-busy`, an `button`, `input[type=radio|checkbox|color]` und `select` `aria-disabled`, an Text-, Passwort- und Mehrzeilenfeldern `readOnly`. Dauerhaft schreibgeschützte Felder (Schlüssel beim Ändern) merkt sich der Baustein beim Sperren und gibt beim Entsperren nur frei, was er selbst geschützt hat. Eine Wache in der Capture-Phase des Formulars schluckt bei gesperrtem Formular `click`, `keydown` (Leertaste, Enter, Pfeiltasten an Auswahlknöpfen) und `change` an gesperrten Elementen, `preventDefault` und `stopImmediatePropagation`.
- `baueVorschlagsfeld(...).sperre` — Erzeugen und Kopieren über `aria-disabled` statt `disabled` (`maske-bausteine.js:132-133`); die eigene Wache `istGesperrt` besteht schon.
- CSS — `.btn[aria-disabled="true"]`, `.btn-sicht[aria-disabled="true"]`, `.textknopf[aria-disabled="true"]` wie die `:disabled`-Regeln in `einrichtung.css:54-56` und `aufgabe-neu.css:19`.

Datenfluss der Bubbles (I0224): Testfall Benutzer anlegen (B0787) → Baustein (B0789) → je Maskengruppe der Umbau (B0790 Benutzerverwaltung, B0791 Personen und Keys, B0792 Klassen/Signale/Anwendungen, B0793 Board und Neue Aufgabe, B0794 Passwort und Passwortpflicht, B0798 Kürzel-Dialog) → Abtastung über die 18 Wege (B0788). I0225: Abtastung des Markups (B0795), Neue Aufgabe (B0796), Passwort ändern (B0797).

### Änderungen an bestehenden Klassen
- Masken-Skripte aus „Sendewege“: die Sperrfunktion ruft den Baustein; ihre Wachen gegen Doppelsenden bleiben.
- `kuerzel-aendern.js` `setzeSendend` (Z. 300-311): ruft den Baustein, `element("kuerzel-status").focus()` entfällt, die Statuszeile sagt nur an. Die Haken-Freigabe von „Kürzel ändern“ (`gibAendernFrei`, außerhalb des Sendens) bleibt Sache des Dialogs; das Entsperren des Bausteins darf sie nicht überschreiben.
- `passwort-aendern.js` `setzeAusgangsfokus` (Z. 112-119): für Feldmeldungen keine zusätzliche Statusansage mehr, sonst wird doppelt angesagt; für die allgemeine Meldung bleibt sie.
- `index.html`: `role="alert"` an den fünf Feldmeldungen (Z. 248, 255, 261, 625, 628).
- Das Aufgabenfenster (sieben Stellen mit eigenem `aria-disabled`) wird hier nicht umgezogen: es erfüllt die Regel schon, und es umzuziehen wäre eine Umbaukarte.

### Artboard
Kein Artboard nötig: die Anforderung ändert nur Fokus und Ansage. Der gesperrte Knopf sieht aus wie heute, und kein Zustand kommt dazu.

## Tests

Nach `~/.claude/skills/test-pyramide/SKILL.md`. Fokus, Ansage und Darstellung sind Browser-Eigenes (`gemeinsam/regeln.md`, „Interactor je Interaction, E2E nur für den Hot Path“). Darum laufen alle Kriterien als Browser-Tests gegen das echte Programm, mit Verzögerung per Playwright-Route (Vorbild `Treiber/Herkunftsabschnitt.cs:240`, `Treiber/Ablageansicht.cs:208-209`). Es gibt keinen Interactor und keinen Server-Test, weil kein Server-Verhalten neu ist.

**Unit:** keine. Der Baustein ist DOM-Code ohne reine Logik.
**Integration:** keine.
**E2E:** je Kriterium oben. Die zwei Abtastungen sind Allquantoren über eine Liste im Test (18 Wege) bzw. über das Markup und werden mit Mutanten gegengeprobt: „Baustein setzt `disabled`“, „Wache entfernt“, „Alert an `klasse-farbe-fehler` entfernt“.

## Abhängigkeiten
- Abhängig von: keine offenen Slices. Die Masken aus „Sendewege“ stehen auf `main` (R00006, R00008, R00009, R00030–R00032, R00034–R00036, R00038, R00039, R00052).
- Blockiert: nichts.

## Offene Fragen
- Weitere Sendewege mit demselben Muster außerhalb der Karte (Befund aus dem Code, nicht geprobt): Einrichtung „Superadmin anlegen“ (`einrichtung.js:156`), „Speichern und loslegen“ (`ablage.js:115`), „Anmelden“ (`anmeldung.js:316`), „Ordner ändern“ (`ablage-einstellungen.js:299-306`), Info-Text speichern (`info-bereich.js:391`), Rechte selbst entziehen (`board-rechte.js:526`). Empfehlung: eigene Karte, die die Liste in „Sendewege“ um diese Wege erweitert. Der Baustein ist dann schon da, und die Abtastung wächst um je eine Zeile. · Entschieden (PO #223, `AI-Team/po-entscheidungen.md` Zeile 166): eigene Karte, angelegt als #224 „Senden hält den Fokus — weitere Wege“.
- Gilt die Fokusregel PO #101 („am gedrückten Knopf“) auch für Masken, die den Fokus beim Senden bewusst auf eine Statuszeile legen (Kürzel ändern)? Empfehlung: ja, als zulässige Ausnahme, weil der Fokus nicht auf `BODY` fällt und die Statuszeile das Senden ansagt. Kein Umbau. · Entschieden (PO #223, `AI-Team/po-entscheidungen.md` Zeile 166, abweichend von der Empfehlung): keine Ausnahme. „Kürzel ändern“ ist Weg 18 in „Sendewege“, der Fokus bleibt am gedrückten Knopf, die Statuszeile sagt nur an (B0798).

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser ist der Nachtest #202: Beim verzögerten Anlegen eines Benutzers lag der Fokus auf der Seite selbst, und die Muster-Suche zeigt dasselbe in jeder Anlege- und Ändern-Maske. Die Ursache ist eine Zeile je Maske: der gedrückte Knopf wird `disabled`, und der Browser wirft den Fokus dann auf `BODY` (geprobt). Ersetzt man das durch `aria-disabled` und Schreibschutz, bleibt der Fokus, wo er war. Der Bildschirmleser sagt „nicht verfügbar“ an, die Statuszeile meldet das Senden, und nach einer Abweisung führt die Maske den Fokus ohne Sprung ins Feld. Ohne `disabled` blockiert der Browser aber keine Klicks mehr. Deshalb gehört die Wache gegen Klick, Taste und Auswahl in denselben Baustein, sonst entstünde ein Doppelsenden, das heute nicht möglich ist. Der Hebel sitzt in einem Baustein statt in 18 Wegen: die nächste Maske erbt die Regel. Die zwei Abtastungen machen jeden Rückfall in `disabled` oder eine Feldmeldung ohne Alert sofort rot.

## Missing-Docs
- Verhalten des Bildschirmlesers bei `aria-disabled` an einem fokussierten Senden-Knopf (Ansage „nicht verfügbar“) ist in diesem Projekt nur über die Rolle im Zugänglichkeitsbaum prüfbar, nicht über eine echte Ansage. Die Tests prüfen Attribut und Rolle.

## Notizen

- Umfang: I0224 Senden hält den Fokus in Anlege- und Ändern-Masken = 9 Bubbles, davon 5 Standard (~2 h) und 4 unklar (2–4 h); I0225 Feldmeldungen in „Neue Aufgabe“ und „Passwort ändern“ werden angesagt = 3 Bubbles, alle Standard (~2 h). Rest: 16 h klar + 8–16 h unklar. Das sind Richtwerte aus der Hypothesen-Zählung, nicht gemessen.

### Verworfene Alternativen
- **Je Maske lokal auf `aria-disabled` umstellen** (wie im Aufgabenfenster): 18 Kopien derselben Regel samt Wache, die auseinanderlaufen. Die sieben Stellen im Aufgabenfenster zeigen, dass das schon begonnen hat.
- **`disabled` behalten und den Fokus beim Senden auf die Statuszeile lenken** (wie bisher Kürzel ändern, das deshalb mit umgebaut wird, PO #223): der Fokus springt vom Knopf weg, das widerspricht PO #101 („am gedrückten Knopf“), und nach der Antwort müsste jede Maske ihn zurückführen.
- **`inert` am Formular während des Sendens**: `inert` macht den fokussierten Knopf selbst unfokussierbar, und der Fokus fällt wieder auf `BODY` (geprobt wie oben).

### Herkunft und Weiche
- Weiche nach `rollen/planer/befunde-einplanen.md`: **fehlt**, nicht falsch gebaut. Keine Anforderung der Masken sagt einen Fokus während des Sendens oder eine Ansage der Feldmeldungen zu. Nur R00045 sagt das für das Aufgabenfenster zu, und das ist erfüllt. Darum zwei neue Interactions unter D0018 (Querschnitt Bedienqualität) statt eines `aus-bug` je Maske.
- Keine Abnahme-Probe der prüfenden Rolle beigelegt (Härtung im Nachtest #202, Muster-Suche im Bau #193). Die Proben oben hat der planer aus Code und Mechanik-Probe ausformuliert und gegen den heutigen Stand geprüft (negativ: `disabled` → `BODY`; positiv: `aria-disabled` → bleibt).
