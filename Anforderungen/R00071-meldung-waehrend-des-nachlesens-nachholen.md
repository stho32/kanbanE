---
id: R00071
status: Erledigt
datum: 2026-12-03
ursprung: Bug-Report
ursprungslauf: R00043
---

# R00071: Behebung verworfener Meldungen, während das Aufgabenfenster nachliest

## Beschreibung

Kommen zwei fremde Änderungen an einer offenen Aufgabe kurz hintereinander, zeigt das Aufgabenfenster nur die erste. Das liegt am Fenster: Wenn eine zweite Meldung „aufgabe.geaendert“ ankommt, während es nach der ersten noch nachliest, verwirft es die zweite Meldung. Die Antwort des Nachlesens enthält deren Änderung noch nicht, und es kommt keine weitere Meldung, die ein neues Nachlesen auslöst. Das Fenster zeigt einen veralteten Stand, bis jemand die Aufgabe noch einmal ändert oder die Seite neu lädt. Gefunden mit Befundkarte #215, Lauf 215-planer-1 (Probe auf `main` 2eb561e + ec3d4d2).

Erwartet: Nach jeder Folge fremder Änderungen zeigt das offene Fenster den Stand nach der letzten Änderung, ohne dass jemand neu lädt.

Zahlt ein auf: [Vision](R00000-vision.md) — Menschen und Agenten arbeiten gleichberechtigt an denselben Aufgaben; was ein Agent ändert, sieht der Mensch im offenen Fenster.

Die Anforderung klammert die Bubble **B0753** „Meldung während des Nachlesens nachholen“ unter F0008/I0108 der WBS. Sie bricht die Zusage aus R00047 K6 („setzt der Superadmin in einer zweiten Sitzung `gw:9`, zeigt das Fenster von `mi` beide Herkünfte“), sobald zwei Änderungen schnell aufeinander folgen. Auf dieselbe Weise betrifft sie die Meldungen an Beschreibung (R00043) und Feldern (R00045), weil alle drei Abschnitte dasselbe Nachlesen des Fensters nutzen.

### Domänenbezug
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md), [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md), [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md), [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)

## User Stories

### US-1
**Zwei fremde Änderungen kurz hintereinander**

Als `mi` mit offenem Fenster von `entwicklung#1` möchte ich jede Änderung sehen, die ein Agent oder der Superadmin an der Aufgabe macht, auch wenn er zwei kurz hintereinander macht, damit ich nicht auf einen veralteten Stand hin entscheide oder weiterschreibe.

**Szenario: zweite Meldung kommt, während das Fenster nachliest**
- **Gegeben** das Fenster von `entwicklung#1` mit der Herkunft `kd:R00014` bei `mi`, der Ereignisstrom ist offen, und das Nachlesen der Aufgabe braucht 1 500 ms
- **Wenn** der Superadmin `gw:9` setzt und gleich danach `kd:I0007`
- **Dann** zeigt das Fenster von `mi` `gw:9`, `kd:I0007` und `kd:R00014`, ohne Neuladen
- **Und** das Fenster liest dafür genau zweimal (einmal für die erste Meldung, einmal für alles, was während dieses Nachlesens kam)

**Szenario: fünf Meldungen während eines Nachlesens**
- **Gegeben** dasselbe Fenster, und das Nachlesen wird gehalten, bis der Superadmin fünf Herkünfte gesetzt hat
- **Wenn** das gehaltene Nachlesen ankommt
- **Dann** folgt genau ein weiteres Nachlesen, und das Fenster zeigt alle fünf Herkünfte und `kd:R00014`

## Ursachenanalyse

### Root Cause
`Source/KanbanE.Web/wwwroot/aufgabe-fenster.js:283` (`beiAenderung`): Solange `auftrag.liestNach` gesetzt ist, kehrt die Funktion ohne Merker zurück, d. h. die Meldung wird verworfen. Das laufende Nachlesen (`:288`) kann einen Stand lesen, der vor der verworfenen Änderung liegt. Kommt diese Antwort an, übernimmt `beiNeuemStand` in `aufgabe-herkunft.js:765` sie, oder ignoriert sie bei gleichem Stand (`aufgabe.version === zustand.version`). In beiden Fällen holt niemand die verworfene Änderung nach.

Belegt durch eine Probe in einer Kopie von `karte/215` (ec3d4d2): Das Fenster-Fetch der Aufgabe wurde im Browser 1 500 ms verzögert ausgeliefert, danach hat der Superadmin `gw:9` und `kd:I0007` gesetzt. Ergebnis: rot mit `['gw:9', 'kd:R00014']`. Das Protokoll zeigt genau eine Lesung, deren Antwort nur `gw:9` enthält. Ohne Verzögerung ist der Test grün. Mit einem Merker „nochmals“ im Fenster (Muster aus `info-bereich.js` `liesStandAsync`) wurde dieselbe Probe 2/2 grün. Probe und Treiber-Ergänzungen liegen in der Factory-Ablage `gemeinsam/scratchpad/plan-215/` (`HerkunftWacklerProbe.cs`, `probe.diff`).

Ausgeschlossen: Der Server verliert keine Meldung. Mit offenem Strom und ohne Verzögerung kommen beide an (Probe grün). Er abonniert, bevor er antwortet (`KanbanE.Web/Strom/EreignisstromEndpunkt.cs:40`).

Nicht Teil dieser Anforderung: Meldungen, die vor dem Öffnen des Stroms oder während eines Abrisses kommen, holt das Fenster nicht nach. Das gehört zu I0071 „Verbindung mit Herzschlag“ (Nachladen nach dem Wiederverbinden).

### Betroffene Komponenten
- `aufgabe-fenster.js` `beiAenderung` (Rahmen des Aufgabenfensters, R00042/R00043)
- mittelbar alle Abschnitte mit `beiNeuemStand`: Herkunft, Beschreibung, Felder

## Lösungsvorschlag

### Langfristige Lösung
Option A, lokal im Rahmen: Eine Meldung während eines laufenden Nachlesens setzt einen Merker `nochmals`. Nach der Antwort liest das Fenster noch einmal, solange der Merker gesetzt ist und die Ansicht dieselbe ist. Erst der letzte Stand geht an die Abschnitte. Das ist dasselbe Muster wie im Info-Bereich (`liesStandAsync`) und ändert keine Schnittstelle. Die Arbeit ist begrenzt: Meldungen während eines Nachlesens lösen zusammen genau ein weiteres aus.

### Alternative Ansätze
- B: Jede Meldung startet ein eigenes Nachlesen, und der höchste Stand gewinnt. Verworfen, weil n Meldungen n Lesungen kosten und Antworten in falscher Reihenfolge eigens behandelt werden müssten.
- C: Die Meldung trägt den neuen Stand (`version`), und das Fenster liest nur, wenn er höher ist. Verworfen, weil das den Vertrag des Stroms ändert (Server, Beschreibung der API, Agenten) und die Lücke während eines laufenden Nachlesens trotzdem bleibt.

## Test-Strategie

### Unit Test zur Bug-Reproduktion
Ein JS-Unit-Test-Gerüst gibt es im Projekt nicht, und das Fenster existiert nur als Browser-Modul. Reproduziert wird darum im Akzeptanztest auf Browser-Ebene (`HerkunftImBrowserTests`): Der Treiber hält das Nachlesen von `GET /api/aufgaben/<kennung>` im Browser fest (echte Antwort, verzögert ausgeliefert, oder gehalten bis zu einem Signal des Tests) und zählt die Lesungen. Ohne den Fix ist der Test rot mit `['gw:9', 'kd:R00014']`.

### Code-Extraktion für isoliertes Testing
Nicht nötig. Der Fix bleibt in `beiAenderung`, ohne neue Schnittstelle.

### Regressionstests
Die vorhandenen Tests zur fremden Änderung bleiben grün, ohne Änderung an ihren Erwartungen: Herkunft K6_B0545, K6-Titel und M2, Beschreibung (K-Fälle mit „Die Aufgabe wurde inzwischen geändert“) und Felder.

## Akzeptanzkriterien
- [ ] **K1** Gegeben das Fenster von `entwicklung#1` mit `kd:R00014` bei `mi`, offener Strom und ein Nachlesen, das 1 500 ms verzögert ankommt, wenn der Superadmin `gw:9` und gleich danach `kd:I0007` setzt, dann zeigt das Fenster `gw:9`, `kd:I0007` und `kd:R00014` (heute rot: `['gw:9', 'kd:R00014']`). (Browser, verzögertes Nachlesen)
- [ ] **K2** Gegeben dasselbe Fenster und ein Nachlesen, das gehalten wird, bis der Superadmin 2 bzw. 5 Herkünfte gesetzt hat, wenn es ankommt, dann folgt genau ein weiteres Nachlesen (zusammen genau 2 Lesungen), und das Fenster zeigt alle gesetzten Herkünfte. Ohne Halten gibt es nie mehr Lesungen als Meldungen. (Browser, Zähler im Treiber)
- [ ] **K3** Gegeben das Fenster wird geschlossen oder zeigt eine andere Aufgabe, während ein nachgeholtes Nachlesen läuft, wenn dessen Antwort ankommt, dann zeigt das Fenster nichts davon und liest nicht weiter. (Browser)
- [ ] Der Reproduktionstest ist ohne Fix rot und mit Fix grün.
- [ ] Keine neuen Fehler: die Auswahl des Gates und die Klassen `HerkunftImBrowserTests`, `BeschreibungImBrowserTests` und die Browser-Tests der Felder sind grün.

## Implementierungshinweise
- Den Merker an `auftrag` hängen, nicht global, damit ein Wechsel der Aufgabe ihn verwirft (`offen === auftrag && auftrag.lauf === lauf`, wie heute).
- Der Zeitraum von 15 s je Lesung bleibt. Scheitert eine Lesung (Status ≠ 200), gilt dasselbe wie heute: keine Übernahme. Steht der Merker, wird trotzdem noch einmal gelesen.
- Unter gestellter Uhr (`Clock.InstallAsync`) bricht `FastForward` eine laufende Lesung über ihren 15-s-Zeitgeber ab. Tests, die vorspulen, sollten das nur tun, wenn keine Lesung läuft.

## Offene Fragen
- keine (Wahl der Option A nach Empfehlung, Lauf 215-planer-1)

## Warum löst diese Anforderung das Problem? (Pflicht)
Auslöser ist ein Fenster, das nach zwei schnellen fremden Änderungen still einen alten Stand zeigt. Im Gate hat dasselbe Bild einen Test rot gemacht. Die Ursache ist eine verworfene Meldung: Sie ist die einzige Nachricht, dass sich etwas geändert hat. Wenn das Fenster sie verwirft, fragt niemand mehr nach. Merkt sich das Fenster stattdessen, dass während des Lesens etwas kam, und liest danach noch einmal, dann ist der zuletzt übernommene Stand nie älter als die letzte Meldung. So zeigt das Fenster jede fremde Änderung, und zwar mit höchstens einer zusätzlichen Lesung je Lesevorgang. Der Hebel liegt im Rahmen und nicht im Abschnitt „Herkunft“, weil alle Abschnitte ihren Stand aus diesem einen Nachlesen bekommen.

## Notizen
- Priorität: Hoch (Zusage R00047 K6 im normalen Betrieb gebrochen; Agenten ändern oft mehrere Dinge kurz hintereinander)
- Betroffene Nutzer/Systeme: jede Person mit offenem Aufgabenfenster, wenn ein anderer, ein Agent oder sie selbst in einer zweiten Sitzung schnell nacheinander ändert
- Workaround: Seite neu laden
- Verworfene Alternativen: siehe „Alternative Ansätze“ (B mehr Lesungen ohne Gewinn, C Vertragsänderung ohne die Lücke zu schließen)
