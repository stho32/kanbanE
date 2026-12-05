---
id: R00092
status: Neu
datum: 2026-12-05
---

# R00092: Fokus beim Senden auf weiteren Sendewegen

## Beschreibung

Wer die Instanz einrichtet, sich an- oder abmeldet, den Ablageordner ändert, den Info-Text eines Boards speichert oder sich selbst das Recht an einem Board entzieht, behält beim Senden seinen Platz. Heute wird auf diesen Wegen der gedrückte Knopf für die Dauer der Anfrage `disabled`, und der Browser wirft den Fokus auf die Seite selbst (`BODY`). Künftig bleibt der Fokus am gedrückten Knopf bzw. im Feld, aus dem gesendet wurde. Er wird als „nicht verfügbar“ angesagt, und bis zur Antwort bewirkt keine weitere Bedienung etwas. Nach der Antwort liegt der Fokus dort, wo die Anforderung der Maske ihn hinlegt, nie auf `BODY`.

Die Anforderung setzt [R00080](R00080-fokus-und-ansage-beim-senden-in-masken.md) fort. R00080 hat die Liste der Sendewege mit Nr. 18 abgeschlossen und die weiteren Wege an Karte #224 verwiesen (PO #223, `AI-Team/po-entscheidungen.md` Zeile 166). Diese Anforderung führt die Liste ab Nr. 19 weiter. R00080 selbst bleibt unverändert. Alle Wege nutzen den Baustein `kanbanE.maskenbausteine.sperreBeimSenden` aus R00080 (A00105). Server, API und Datenbank ändern sich nicht.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 7 (vollständig per Tastatur, barrierefrei).

### Domänenbezug
- [Einrichtung](../Dokumentation/Domaenenwissen/D00012-einrichtung.md) und [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md) und [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md), [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md) und [Administrator (eines Boards)](../Dokumentation/Domaenenwissen/D00009-administrator-eines-boards.md)

### Sendewege (Fortsetzung von R00080)

Über diese Menge wird abgenommen, und sie ist abgeschlossen. Die Nummern schließen an R00080 an. „Bereich“ ist das Element, das der Baustein sperrt.

| Nr | Maske | Sendeweg (Auslöser) | Bereich | Enter-Weg | Fokus nach Antwort 500 | Tab beim Senden | heute: Fokus beim Senden | Beleg |
|---|---|---|---|---|---|---|---|---|
| 19 | Einrichtung | „Superadmin anlegen“ (`#anlegen`), `POST /api/einrichtung/superadmin` | `#einrichtung` | Enter in „Wiederholung“ (`#wiederholung`) | Feld „Passwort“ (`#passwort`) mit Meldung `#festlegemeldung` | gesperrt | `BODY` bei Klick | `einrichtung.js:156` |
| 20 | Ablageordner festlegen (nach der Einrichtung) | „Speichern und loslegen“ (`#ablage-speichern`), `POST /api/einrichtung/ablage` | `#ablage-formular` | Enter im Pfadfeld (`#ablagepfad`) | Pfadfeld `#ablagepfad` | gesperrt | `BODY` bei Klick | `ablage.js:115`, Wache `knopf.disabled` Z. 51 |
| 21 | Anmelden | „Anmelden“ (`#anmelden-knopf`), `POST /api/sitzung` | `#anmeldung` | Enter in „Passwort“ (`#passwort-anmeldung`) | Feld „Passwort“ mit Meldung `#anmeldemeldung` | gesperrt | `BODY` bei Klick | `anmeldung.js:316` |
| 22 | Einstellungen der Instanz, Ablageordner | „Ordner ändern“ (`#ablageordner-senden`), `PUT /api/ablage` | `#ablageordner-formular` | Enter im Feld „Neuer Ordner“ (`#ablageordner-neuer-pfad`) | Feld bzw. Formularmeldung `#ablageordner-formular-meldung` | gesperrt | `BODY` bei Klick; „Abbrechen“ `disabled` | `ablage-einstellungen.js:299`, `:306` |
| 23 | Info-Bereich des Boards | „Speichern“ (`#info-speichern`), `PUT /api/boards/<slug>/info` | `#info-editor` (kein Formular) | keiner (Mehrzeilenfeld) | Meldung `#info-schreibmeldung` | **frei** (PO #224 Z. 224) | `BODY`; alle vier Knöpfe `disabled` | `info-bereich.js:402` |
| 23b | Info-Bereich, Konflikt | „Meine Fassung speichern“ (`#info-meine-fassung`), Lesen und `PUT` | `#info-editor` | keiner | Meldung `#info-schreibmeldung` | frei | `BODY` | `info-bereich.js:402`; PO #224 Z. 226 |
| 23c | Info-Bereich, Konflikt | „Neuen Text laden“ (`#info-neuen-text`), `GET /api/boards/<slug>/info` | `#info-editor` | keiner | Meldung `#info-schreibmeldung` | frei | `BODY` | `info-bereich.js:402` (gleiche Schleife), `ladeNeuenText` |
| 24 | Rechte des Boards | „Entziehen“ im Dialog „Eigenes Recht entziehen“ (`#rechte-selbst-entziehen`), `DELETE /api/boards/<slug>/rechte/<kürzel>` | `#rechte-selbst-dialog` (Modaldialog, kein Formular) | keiner | Dialog zu, Zeilenfehler sichtbar, Fokus auf „Entziehen“ der eigenen Zeile | gesperrt | `BODY` | `board-rechte.js:526`, Wache `.disabled` Z. 522, `disabled = false` Z. 501 |
| 25 | Abmeldefehler | „Erneut versuchen“ (`#abmelden-erneut`), `DELETE /api/sitzung` | `#abmeldefehler` | keiner | „Erneut versuchen“ | gesperrt | `BODY` bei Klick | `anmeldung.js:532`; PO #224 Z. 225 |
| 26 | Passwortpflicht, Kopfzeile | „Abmelden“ (`#pflicht-abmelden`), `DELETE /api/sitzung` | `#pflichtkopf` | keiner | „Erneut versuchen“ der Abmeldemeldung | gesperrt | `BODY` bei Klick | `anmeldung.js:533`; PO #224 Z. 225 |

Die Ursache ist dieselbe wie in R00080: `disabled` am fokussierten Auslöser. Die Mechanik hat der architekt am Browser geprobt (Google Chrome 154, Nachbildung der Setzzeilen, Lauf 224-architekt-1): ein fokussierter Knopf, der `disabled` wird, wirft den Fokus im Formular, im Modaldialog und im Info-Editor auf `BODY`; Enter in einem `readOnly`-Feld bleibt im Feld; `aria-disabled` bleibt am Knopf, auch im Dialog. Am laufenden Programm ist keiner der Wege geprobt. Das heutige Rot belegt der erste Test (B0898). Weg 23c ist der vierte Knopf derselben Schleife und wird nach der Begründung von PO #224 Zeile 226 mitgeprüft: jeder Auslöser der Maske bekommt eine eigene Probe (siehe „Offene Fragen“).

## User Stories

„Verzögert“ heißt: der Test hält die Anfrage 1,5 s an, bevor der Server antwortet. `mi` („Mira Imhof“) ist Administratorin des Boards „Entwicklung“, `ab` ist dort zweiter Administrator; `jb` („Jonas Bauer“) hat ein Passwort, das `sa` ihm vergeben hat (Passwortpflicht, R00039). „Eingerichtete Instanz“ heißt: Superadmin `sa` und Ablageordner festgelegt.

### US-1

**Einrichten, ohne den Platz zu verlieren**

Als Superadmin `sa`, der eine frische Instanz per Tastatur und Bildschirmleser einrichtet, möchte ich nach dem Absenden am selben Knopf bzw. im selben Feld bleiben, damit ich nach einer Abweisung ohne Suchen weitermache.

**Szenario: Superadmin anlegen per Enter**
- **Gegeben** eine leere Instanz, `sa` hat Anmeldename, Passwort und Wiederholung eingegeben, die Antwort ist verzögert
- **Wenn** er in „Wiederholung“ Enter drückt
- **Dann** bleibt der Fokus nach 100 ms und nach 1,2 s in „Wiederholung“, alle Felder sind schreibgeschützt, und „Superadmin anlegen“ ist als nicht verfügbar gekennzeichnet

**Szenario: Ablageordner prüfen lassen, Server scheitert**
- **Gegeben** die Instanz mit Superadmin `sa` ohne Ablageordner, im Pfadfeld steht `/srv/kanbane/ablage`, die Antwort ist verzögert und lautet 500
- **Wenn** er „Speichern und loslegen“ wählt und nach 300 ms noch einmal klickt
- **Dann** geht genau eine Anfrage hinaus, der Fokus liegt bis zur Antwort auf „Speichern und loslegen“, das Pfadfeld behält `/srv/kanbane/ablage`
- **Und** nach der 500 liegt der Fokus im Pfadfeld mit der Meldung, nie auf der Seite selbst

### US-2

**An- und Abmelden mit Tastatur**

Als `mi`, die sich per Tastatur an- und abmeldet, möchte ich während des Sendens am Auslöser bleiben, damit ich nach einem Fehler sofort weiß, wo ich stehe.

**Szenario: Anmelden mit Klick, Server scheitert**
- **Gegeben** die eingerichtete Instanz, `mi` ist abgemeldet und hat Anmeldename und Passwort eingegeben, die Antwort ist verzögert und lautet 500
- **Wenn** sie „Anmelden“ wählt und danach Tab und Umschalt+Tab drückt
- **Dann** bleibt der Fokus nach 100 ms und nach 1,2 s auf „Anmelden“, als nicht verfügbar gekennzeichnet
- **Und** nach der 500 liegt der Fokus im Feld „Passwort“ mit der Anmeldemeldung

**Szenario: Abmelden erneut versuchen**
- **Gegeben** `mi` ist angemeldet, ihr Abmelden ist einmal gescheitert, „Abmelden hat nicht geklappt.“ steht mit „Erneut versuchen“, die nächste Antwort ist verzögert und lautet 500
- **Wenn** sie „Erneut versuchen“ wählt
- **Dann** bleibt der Fokus während des Sendens auf „Erneut versuchen“, und nach der 500 liegt er wieder dort

**Szenario: Abmelden aus der Passwortpflicht**
- **Gegeben** `jb` meldet sich mit dem vergebenen Passwort an und steht in der Passwortpflicht, die Antwort auf das Abmelden ist verzögert
- **Wenn** er in der Kopfzeile „Abmelden“ wählt
- **Dann** bleibt der Fokus während des Sendens auf „Abmelden“, als nicht verfügbar gekennzeichnet

### US-3

**Den Ablageordner ändern**

Als Superadmin `sa`, der in den Einstellungen der Instanz den Ablageordner wechselt, möchte ich, dass „Abbrechen“ und das Feld während der Prüfung nichts tun, damit ich nicht mitten in der Prüfung eine halbe Änderung zurücklasse.

**Szenario: Abbrechen während der Prüfung**
- **Gegeben** die eingerichtete Instanz, `sa` hat in „Ordner ändern“ `/srv/kanbane/neu` eingegeben und gesendet, die Antwort ist verzögert
- **Wenn** er „Abbrechen“ wählt und in das Feld tippt
- **Dann** bleibt das Formular offen, das Feld behält `/srv/kanbane/neu`, es geht genau eine Anfrage hinaus, und der Fokus liegt weiter auf „Ordner ändern“

### US-4

**Info-Text speichern und dabei weiterarbeiten**

Als `mi`, die den Info-Text des Boards „Entwicklung“ bearbeitet, möchte ich während des Speicherns den Info-Bereich per Tab verlassen können, ohne dass das Speichern abbricht, damit ich nicht bis zu 15 s im Panel festsitze.

**Szenario: Speichern, nichts sonst**
- **Gegeben** `mi` hat im Info-Editor „Sprint 12 startet am Montag.“ geschrieben, die Antwort ist verzögert
- **Wenn** sie „Speichern“ wählt und danach noch einmal „Speichern“, dann „Abbrechen“ wählt, in das Feld tippt und Esc drückt
- **Dann** geht genau ein Speichern hinaus, der Editor bleibt offen, der Text bleibt „Sprint 12 startet am Montag.“, und der Fokus liegt nach 100 ms und nach 1,2 s auf „Speichern“, als nicht verfügbar gekennzeichnet

**Szenario: Tab verlässt den Editor**
- **Gegeben** dieselbe Lage, die Antwort ist verzögert und lautet 500
- **Wenn** sie nach 300 ms Tab drückt
- **Dann** liegt der Fokus auf einem Element der Seite außerhalb des Editors, nie auf `BODY`
- **Und** nach der 500 bleibt der Fokus dort, wohin sie getabbt hat; die Meldung steht im Editor

**Szenario: Meine Fassung im Konflikt**
- **Gegeben** `mi` bearbeitet den Info-Text, `sa` setzt inzwischen über die API „Planung verschoben.“, ihr Speichern meldet den Konflikt, die nächste Antwort ist verzögert
- **Wenn** sie „Meine Fassung speichern“ wählt und nach 300 ms noch einmal klickt
- **Dann** geht genau ein Speichern hinaus, der Fokus liegt bis zur Antwort auf „Meine Fassung speichern“, Feld und „Abbrechen“ bewirken nichts

### US-5

**Sich selbst das Recht entziehen**

Als `mi`, Administratorin von „Entwicklung“, die ihr eigenes Recht abgibt, möchte ich, dass der Dialog während des Sendens offen bleibt und nach einem Fehler wieder zu meiner Zeile führt, damit ich nicht im Leeren stehe.

**Szenario: Entziehen scheitert**
- **Gegeben** `mi` hat auf der Rechte-Seite von „Entwicklung“ ihre eigene Zeile gewählt, der Dialog „Du verlierst den Zugriff auf dieses Board.“ ist offen, die Antwort ist verzögert und lautet 500
- **Wenn** sie „Entziehen“ wählt und danach Esc drückt, „Abbrechen“ wählt und Tab drückt
- **Dann** bleibt der Dialog offen, es geht genau eine Anfrage hinaus, und der Fokus bleibt auf „Entziehen“, als nicht verfügbar gekennzeichnet
- **Und** nach der 500 ist der Dialog zu, die Zeile von `mi` zeigt den Fehler, und der Fokus liegt auf „Entziehen“ in ihrer Zeile, nie auf der Seite selbst

## Funktionale Anforderungen

- Auf jedem Weg aus „Sendewege“ ruft die Maske `sperreBeimSenden` für ihren Bereich; nichts im Bereich ist während des Sendens `disabled`.
- Während des Sendens bleibt der Fokus am Auslöser bzw. im sendenden Feld; bis zur Antwort bewirkt im Bereich kein Klick, keine Taste und keine Eingabe etwas, und je Absenden geht genau eine Anfrage hinaus.
- Tab und Umschalt+Tab halten den Fokus während des Sendens im Bereich, außer im Info-Editor (Wege 23, 23b, 23c): dort verlassen sie ihn, und der Fokus landet nie auf `BODY` (PO #224 Zeile 224).
- Im Info-Editor holt die Antwort den Fokus nur zurück, wenn er noch im Editor oder auf `BODY` liegt.
- Esc bewirkt während des Sendens im Dialog „Eigenes Recht entziehen“ und im Info-Editor nichts.
- Nach der Antwort liegt der Fokus wie in der Spalte „Fokus nach Antwort 500“ bzw. wie die Anforderung der Maske es festlegt, nie auf `BODY`.
- Zustände ohne Senden (Einrichtung abgeschlossen, Ablage ohne Recht, „+ Neu“ der API-Keys, Haken-Freigabe im Kürzel-Dialog, Stufenauswahl des letzten Administrators, Seitenwähler, Herkunftsauswahl) bleiben `disabled`.

## Nicht-funktionale Anforderungen

- Benutzerfreundlichkeit: WCAG 2.2, 2.4.3 (Fokusreihenfolge), 2.1.2 (keine Tastaturfalle im nichtmodalen Info-Editor), 4.1.3 (Statusmeldungen); Fokusregel PO #101.
- Performance, Sicherheit: nicht berührt. Es gibt keine neue Anfrage und keinen neuen Weg; Anmeldedaten gehen unverändert hinaus, Passwortfelder werden nur schreibgeschützt.

## Akzeptanzkriterien

### Fokus beim Senden (I0231)
- [ ] Gegeben jeder der Sendewege 19–26 mit 23b und 23c mit gültiger Eingabe und einer Antwort, die erst nach 1,5 s kommt, wenn per Klick bzw. mit Enter im Feld des Enter-Wegs gesendet wird, dann liegt der Fokus nach 100 ms und nach 1,2 s am Auslöser (mit `aria-disabled="true"`, nicht `disabled`) bzw. im Feld, nie auf `BODY`, und nach einer Antwort 500 dort, wo die Spalte „Fokus nach Antwort 500“ es nennt; auf Weg 24 ist danach eine Fehlermeldung in der Zeile sichtbar, auf allen anderen Wegen ein Alert. (Browser, Abtastung über die Liste; heute rot: `BODY` beim Klick auf allen Wegen)
- [ ] Gegeben eine verzögerte Antwort, wenn auf einem dieser Wege nach 300 ms ein zweites Mal geklickt bzw. Enter gedrückt wird, dann geht genau eine Anfrage hinaus (bei 23b genau ein Speichern). (Browser, in derselben Abtastung)
- [ ] Gegeben eine verzögerte Antwort auf einem dieser Wege außer 23, 23b und 23c, wenn nach 300 ms Tab, Umschalt+Tab, Tab gedrückt wird, dann bleibt der Fokus am Auslöser bzw. im Feld. (Browser, in derselben Abtastung)
- [ ] Gegeben `mi` speichert den Info-Text und die Antwort 500 kommt erst nach 1,5 s, wenn sie nach 300 ms Tab drückt, dann liegt der Fokus auf einem Element der Seite außerhalb des Info-Editors, nie auf `BODY`, und nach der 500 liegt er weiter dort; ohne Tab liegt er nach der 500 auf der Meldung. (Browser; Tab im Info-Editor frei, im Dialog „Eigenes Recht entziehen“ gesperrt, PO #224 Zeile 224)
- [ ] Gegeben eine verzögerte Antwort, wenn während des Sendens die Nebenbedienung des Wegs versucht wird, dann bleibt alles, wie es war, und es geht genau eine Anfrage hinaus: Weg 20 Tippen ins Pfadfeld (Pfad unverändert), Weg 22 „Abbrechen“ und Tippen (Formular offen, Pfad unverändert), Wege 23, 23b und 23c „Abbrechen“, Tippen ins Feld und Esc (Editor offen, Text unverändert), Weg 24 „Abbrechen“ und Esc (Dialog offen). (Browser; heute rot: Weg 24 schließt bei Esc und „Abbrechen“)
- [ ] Gegeben `mi` entzieht sich selbst das Recht und die Antwort 500 kommt erst nach 1,5 s, wenn sie antwortet, dann ist der Dialog zu, die eigene Zeile zeigt den Fehler, und der Fokus liegt auf „Entziehen“ der eigenen Zeile. (Browser)
- [ ] Gegeben die Browser-Tests der Sendewege 1–18 aus R00080, wenn diese Anforderung gebaut ist, dann sind sie unverändert grün. (Browser, `SendefokusBrowserTests` als Regression)
- [ ] Gegeben alle Skripte der Oberfläche, wenn jede Zuweisung `.disabled =` gesucht wird, dann steht jede auf einer Positivliste der Zustände ohne Senden, und keine sperrt einen Weg aus „Sendewege“ oder aus R00080. Die Liste nach dem Umbau (gezählt auf `b7e8f312`) umfasst Seitenwähler `maske-bausteine.js:26`, Herkunftsauswahl `aufgabe-herkunft.js:501`, Kürzel-Dialog Haken-Freigabe (`kuerzel-aendern.js` 5 Stellen), API-Keys „+ Neu“ und „Grenze erreicht“ (`api-keys.js` 4 Stellen), Stufenauswahl des letzten Administrators `board-rechte.js:350`, Ablage beim Öffnen und ohne Recht (`ablage.js:45`, `:128`, `:129`), Einrichtung nach dem Abschluss (`einrichtung.js:207`, `:210`) und, bis zur Antwort auf die offene Frage zum Kontomenü, `anmeldung.js:530`. Eine neue Zuweisung macht die Probe rot. (Quellprobe ohne Browser; Mutant `knopf.disabled = sendet` in `ablage.js` rot)

## Betroffene Verzeichnisstruktur

Oberfläche: `Source/KanbanE.Web/wwwroot/`. Die sechs Masken-Skripte `einrichtung.js`, `ablage.js`, `anmeldung.js`, `ablage-einstellungen.js`, `info-bereich.js` und `board-rechte.js` rufen den Baustein in `maske-bausteine.js`; der Baustein selbst ändert sich nicht. Tests: `Source/KanbanE.AcceptanceTests/Testfaelle/Oberflaeche/` neben `SendefokusBrowserTests`, Treiber unter `Treiber/` (neben `Sendemaske.cs`, Zugang über `Einrichtungsseite.cs`, `Ablageansicht.cs`, `Boardinfo.cs`, `Rechtemaske.cs`). Die Testauswahl steht in `Werkzeuge/Testauswahl/zuordnung.toml`. Kein Code in `KanbanE.BL`, kein Weg in `KanbanE.Web/Api`.

## Technische Überlegungen

### Ablauf
1. **Absenden** (Formular-`submit`, Klick auf den Auslöser)
   - 1.1 Wache der Maske: läuft schon eine Anfrage, nichts tun. Die Wache liest ein Flag, nie `disabled` (`ablage.js:51`, `board-rechte.js:522`).
   - 1.2 `kanbanE.maskenbausteine.sperreBeimSenden(bereich, true, tabVerlaesstErlaubt)`; `tabVerlaesstErlaubt` ist nur im Info-Editor `true`
   - 1.3 Anfrage wie heute
2. **Antwort**
   - 2.1 `sperreBeimSenden(bereich, false)`, im Dialog vor `schliesseDialog`
   - 2.2 Ausgang der Maske wie heute (Meldung, Fokus ins Feld); im Info-Editor nur dann Fokus auf die Meldung, wenn der Fokus noch im Editor oder auf `BODY` liegt

### Grobentwurf (Vorplanung, die Bubbles entscheidet der entwickler)

**Wichtige Einstiegsstellen:** die Sperrfunktion je Maske (`zeigeSendend` in `einrichtung.js`, `ablage.js`, `ablage-einstellungen.js`; `zeigeAnmeldungLaeuft`, `zeigeAbmeldenLaeuft` in `anmeldung.js`; `zeichneEditor` in `info-bereich.js`; `bestaetigeSelbstentzug` in `board-rechte.js`) ruft den Baustein, statt selbst `disabled` zu setzen.

Datenfluss der Bubbles (I0231, Vorplanung): Treiber der weiteren Wege (B0897) → Abtastung rot (B0898) → Umbau je Maskengruppe, untereinander parallel (B0899 Einrichtung und Ablage, B0900 Anmelden und Abmelden, B0901 Ordner ändern, B0902 Info-Text, B0903 Selbstentzug) → Rückfallschutz und Testauswahl (B0904).

### Änderungen an bestehenden Klassen
- `einrichtung.js` `zeigeSendend` (Z. 153-166): Baustein für `#einrichtung`; `setAttribute("aria-busy", …)` entfällt (setzt der Baustein). `knopf.disabled = true` nach dem Abschluss (Z. 207-210) bleibt.
- `ablage.js` `zeigeSendend` (Z. 112-123): Baustein für `#ablage-formular`; `feld.readOnly` und `aria-busy` entfallen; die Wache Z. 51 liest ein Flag `sendet`, weil `knopf.disabled` dort auch das dauerhafte „kein Recht“ ist (Z. 128-129).
- `anmeldung.js` `zeigeAnmeldungLaeuft` (Z. 313-327): Baustein für `#anmeldung`, `aria-busy` entfällt; `seite.sage` und der Zustand `anmelden-sendet` bleiben. `zeigeAbmeldenLaeuft` (Z. 527-538): Baustein für `#abmeldefehler` und `#pflichtkopf` statt `disabled` an `#abmelden-erneut` und `#pflicht-abmelden`. Der Kommentar zu `fokussiereDasPasswortfeldMitDerMeldung` („Knopf war gesperrt, Fokus ging verloren“) wird nachgezogen.
- `ablage-einstellungen.js` `zeigeSendend` (Z. 296-308): Baustein für `#ablageordner-formular`; `readOnly` und `disabled` an „Abbrechen“ entfallen.
- `info-bereich.js` `zeichneEditor` (Z. 397-411): ruft den Baustein idempotent mit `entwurf.speichert` und `tabVerlaesstErlaubt = true`; `feld.readOnly = entwurf.speichert` und die Schleife `knopf.disabled` entfallen. Entsperrt wird über `speichert = false` im `finally`. Esc („Info-Bearbeitung abbrechen“, Tastenregister Z. 439) prüft `entwurf.speichert` und tut dann nichts. `zeigeSchreibmeldung` fokussiert die Meldung nur, wenn der Fokus im Editor oder auf `BODY` liegt.
- `board-rechte.js` `bestaetigeSelbstentzug` (Z. 519-535): Baustein für `#rechte-selbst-dialog`, Wache über ein Flag statt `.disabled`; `disabled = false` beim Öffnen (Z. 501) entfällt; `cancel` und „Abbrechen“ (`brichSelbstentzugAb`) tun während des Sendens nichts; entsperrt wird vor `schliesseDialog` und in `verwirf()`. Nach einem Fehler geht der Fokus an „Entziehen“ der eigenen Zeile. Wird die Liste dabei neu gezeichnet, ist das die neue Aktion derselben Zeile.
- `Werkzeuge/Testauswahl/zuordnung.toml`: die sechs Masken-Skripte ziehen die neuen Sendefokus-Tests direkt.

### Artboard
Kein Artboard nötig. Die Anforderung ändert nur Fokus und Sperre; gesperrte Knöpfe sehen aus wie heute (`aria-disabled`-Stile aus R00080).

## Tests

Nach `~/.claude/skills/test-pyramide/SKILL.md`. Fokus, Tastatur und Sperre sind Browser-Eigenes (`gemeinsam/regeln.md`, „Interactor je Interaction, E2E nur für den Hot Path“). Darum laufen die Kriterien als Browser-Tests gegen das echte Programm, mit Verzögerung per Playwright-Route (Vorbild `Treiber/Sendemaske.cs`, `SendefokusBrowserTests`). Es gibt keinen Interactor und keinen Server-Test, weil kein Server-Verhalten neu ist.

**Unit:** die Quellprobe über `wwwroot/*.js` (Positivliste der `.disabled =`-Zuweisungen), ohne Browser.
**Integration:** keine.
**E2E:** je Kriterium oben. Die Abtastung ist ein Allquantor über die Liste „Sendewege“ im Test. Weil die Wege verschiedene Ausgangszustände brauchen, gruppiert der Treiber sie danach: leere Instanz (19), Superadmin ohne Ablageordner (20), abgemeldet (21), eingerichtete Instanz als `sa` (22), Info-Editor offen ohne und mit Konflikt (23, 23b, 23c), Rechte-Seite mit eigenem Recht und zweitem Administrator (24), gescheitertes Abmelden (25), Passwortpflicht (26). Die Fehlerprüfung erwartet je Weg ihr eigenes Ziel; auf Weg 24 gibt es kein Alert im Dialog, sondern einen Zeilenfehler auf der Seite.

**Mutanten** (jeder macht mindestens einen Fall rot, mit dem Namen des Wegs):
- Baustein setzt `disabled` statt `aria-disabled`
- Wache im Baustein entfernt (zweiter Klick → zwei Anfragen)
- Esc-Unterdrückung in Weg 24 entfernt (Dialog schließt)
- `tabVerlaesstErlaubt` im Info-Editor auf `false` (Tab-Probe 23 rot)
- `knopf.disabled = sendet` in `ablage.js` (Quellprobe rot)

## Abhängigkeiten
- Abhängig von: I0224 / R00080 (Baustein `sperreBeimSenden`, Abtastung `SendefokusBrowserTests`), Status Erledigt, auf `main`. Die Masken stehen auf `main` (R00003, R00005, R00022, R00028, R00039, R00040, R00041).
- Blockiert: nichts.

## Offene Fragen
- Weg 23c „Neuen Text laden“: Der PO hat 23b als eigenen Weg entschieden mit der Begründung, sonst bliebe ein Auslöser derselben Maske ungeprüft (PO #224 Zeile 226). „Neuen Text laden“ ist der vierte Knopf derselben Schleife (`info-bereich.js:402`) und wäre sonst genau dieser ungeprüfte Auslöser. Empfehlung: als 23c in derselben Konflikt-Probe mitprüfen (eine Zeile der Abtastung). Bis zur Antwort gilt die Empfehlung; Bestätigung durch den product-owner.
- Esc im Info-Editor während des Speicherns: Esc ist der Tastenweg von „Abbrechen“ („Info-Bearbeitung abbrechen“), und „Abbrechen“ ist beim Speichern wirkungslos (PO #224 Zeile 224). Der Baustein lässt Esc bewusst durch (A00105), das Tastenregister würde den Entwurf beenden. Empfehlung: Esc beim Speichern wirkungslos, wie im Dialog „Eigenes Recht entziehen“. Bis zur Antwort gilt die Empfehlung.
- „Abmelden“ im Kontomenü (`#abmelden`) ist kein Weg dieser Liste: dort schließt das Menü beim Senden (`schliesseKontomenue`), und der Fokus geht mit dem verborgenen Eintrag verloren, egal ob `disabled` oder nicht. Das Muster ist ein anderes und ungeprobt. Empfehlung: nicht in #224; der entwicklertester probt es beim Entwicklertest mit verzögertem `DELETE /api/sitzung`, bei `BODY` wird es eine eigene Befundkarte (Fokus auf den Kontoknopf wie bei Esc, `anmeldung.js:450`).
- Fokus nach einer 500 auf Weg 24: R00040 legt ihn nicht fest. Gewählt ist „Entziehen“ der eigenen Zeile, also dieselbe Rückkehr wie bei „Abbrechen“ (`brichSelbstentzugAb`). Damit steht der Fokus an der Zeile, die den Fehler zeigt. Nicht richtungsweisend.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser ist die Muster-Suche aus der Detailplanung #223: Sechs weitere Wege setzen beim Senden den fokussierten Auslöser `disabled`, und der Browser wirft den Fokus dann auf `BODY`. Das hat der architekt an einer Nachbildung für Formular, Modaldialog und Info-Editor geprobt, und zwei Abmeldewege kamen hinzu. Wer per Tastatur einrichtet, sich anmeldet oder sich selbst ein Recht entzieht, steht damit genau an den Stellen nirgends, an denen R00080 den Platz schon hält. Ruft jeder dieser Wege den Baustein aus R00080, bleibt der Fokus am Auslöser, die Hilfstechnik sagt „nicht verfügbar“ an, und die Wache des Bausteins verhindert das Doppelsenden, das heute `disabled` verhindert. Der Hebel ist der vorhandene Baustein und keine neue Regel je Maske. Die Abtastung wächst um eine Zeile je Weg, und die Quellprobe macht jeden künftigen Sendeweg mit `disabled` sofort rot. So bleibt die Liste der Sendewege nicht wieder unvollständig.

## Missing-Docs
- Wie ein Bildschirmleser `aria-disabled` an einem fokussierten Knopf im Modaldialog ansagt, ist hier nur über Attribut und Rolle im Zugänglichkeitsbaum prüfbar, nicht über eine echte Ansage (wie R00080).

## Notizen

- Umfang: I0231 Senden hält den Fokus auf weiteren Sendewegen = 8 Bubbles, davon 4 Standard (~2 h) und 4 unklar (2–4 h). Rest: 8 h klar + 8–16 h unklar. Das sind Richtwerte aus der Hypothesen-Zählung, nicht gemessen.
- Herkunft: Karte #224 (aus Detailplanung #223, R00080 „Offene Fragen“ 1, PO #223 Zeile 166); Architektur 224-architekt-1 mit A00105 (Commit `da46e50c`); PO #224 Zeilen 224–226 (Commit `b7e8f312`).
- Weiche nach `rollen/planer/befunde-einplanen.md`: **fehlt**. R00080 hat die Liste ausdrücklich abgeschlossen; für diese Wege sagt keine Anforderung einen Fokus beim Senden zu. Darum gibt es eine neue Interaction unter D0018 statt eines `aus-bug` und keinen Eingriff in R00080, das Erledigt ist und nur von der Anforderungsfamilie geändert wird.

### Verworfene Alternativen
- **R00080 erweitern** (Wortlaut der Karte „Liste in R00080 erweitert“): R00080 ist Erledigt und abgenommen. Neue Kriterien darin würden eine abgenommene Anforderung wieder öffnen.
- **Je Weg lokal `aria-disabled`**: Kopien derselben Regel, die auseinanderlaufen. Das hat R00080 schon verworfen (A00105, Variante B).
- **Baustein um Sonderfälle erweitern** (Info-Panel, Dialog ohne Formular): nicht nötig, weil der Baustein auf jedem umschließenden Element arbeitet (A00105, Variante C).
- **Je Weg ein Feature**: ein Schnitt nach Dateien ohne eigenes Kriterium, weil das Verhalten über alle Wege dasselbe ist (wie I0224).
