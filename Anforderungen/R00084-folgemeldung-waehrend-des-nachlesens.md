---
id: R00084
status: Erledigt
datum: 2026-12-04
ursprung: Bug-Report
ursprungslauf: R00043
---

# R00084: Behebung von „Meldung während des Nachlesens geht verloren, das Aufgabenfenster bleibt auf einem alten Stand“

## Beschreibung

Das Aufgabenfenster liest nach jeder Meldung `aufgabe.geaendert` zur offenen [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md) nach. Trifft eine zweite Meldung ein, während dieses Nachlesen noch läuft, wird sie verworfen. Lieferte das laufende Nachlesen noch den Stand vor der zweiten Änderung, bleibt das Fenster auf diesem alten Stand stehen, bis irgendwann eine weitere Meldung kommt: der neue Text erscheint nicht, und mit Entwurf fehlt der Hinweis „geändert“.

Reproduktion (Probe 229-planer-1, eigene Kopie, Browser-Test `K7_I6_…` mit einer Testzeile, die im Browser die Antwort des Nachlesens nach dem Abruf 3 s festhält): Fenster von `entwicklung#1` bei `mi` ohne Entwurf in Stand 5; der Superadmin speichert „Ohne Entwurf von sa“ (Stand 6) und 0,8 s später „Dritte von sa“ (Stand 7). Erwartet: Stand 7 mit „Dritte von sa“. Beobachtet: nach 20 s weiter Stand 6, genau ein Nachlesen. Kontrolle mit nur einer Speicherung unter derselben Haltezeit: Stand 6 erscheint (grün). Ohne künstliche Verzögerung trat derselbe Fehler einmal von selbst auf (Last ~6, `K7_I6_…` Zeile 399: der Hinweis „geändert“ erschien nach der eigenen Speicherung von `mi` und einer folgenden Speicherung des Superadmins nicht).

Eingetreten (belegt mit der Probe oben); latent für jeden Abschnitt, der seinen Stand über das Nachlesen des Fensters bekommt (Felder, Herkunft, Signale, Ansichten).

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 „jede Änderung sofort in allen offenen Sichten“.

### Domänenbezug

[Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md), [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md), [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md)

## User Stories

### US-1
**Zwei schnelle Änderungen eines anderen sehen**

Als Mitarbeiterin `mi`, die das Fenster einer Aufgabe offen hat, möchte ich nach zwei kurz aufeinander folgenden Änderungen eines anderen den letzten Stand sehen, damit ich nicht auf einem veralteten Text weiterarbeite.

**Szenario: zweite Meldung während des Nachlesens**
- **Gegeben** das Fenster von `entwicklung#1` ist bei `mi` offen, ohne Entwurf, Beschreibung „Neu von sa“ in Stand 5, und das Nachlesen dauert 3 s
- **Wenn** der Superadmin „Ohne Entwurf von sa“ speichert und 0,8 s später „Dritte von sa“
- **Dann** zeigt das Fenster ohne Neuladen „Dritte von sa“ in Stand 7
- **Und** es hat dafür genau zweimal nachgelesen

**Szenario: Hinweis „geändert“ trotz laufendem Nachlesen**
- **Gegeben** `mi` hat gerade „Meine Fassung speichern“ gewählt (Stand 4), das Nachlesen auf die Meldung ihrer eigenen Speicherung läuft noch, und sie beginnt einen neuen Entwurf „Zweiter Entwurf“
- **Wenn** der Superadmin währenddessen „Neu von sa“ speichert (Stand 5)
- **Dann** erscheint bei `mi` der Hinweis „Die Beschreibung wurde inzwischen geändert. Dein Entwurf bleibt erhalten.“
- **Und** der Entwurf steht Zeichen für Zeichen

## Ursachenanalyse

### Root Cause

`Source/KanbanE.Web/wwwroot/aufgabe-fenster.js:489–506`, `beiAenderung`: Zeile 492 kehrt zurück, wenn `auftrag.liestNach` gesetzt ist (`if (!betrifftDieOffeneAufgabe || auftrag.liestNach) { return; }`). Die Meldung wird nicht gemerkt; nach dem laufenden Lesen (Zeile 497) gibt das Fenster nur dessen Antwort weiter (Zeile 505). Die Meldung trägt nur die Kennung (R00043, Funktionale Anforderungen), das Fenster kann den verpassten Stand also nicht anders erfahren.

Ausgeschlossen: Strom und Server. In der Probe erreichte die zweite Speicherung den Server (Stand 7 in der Antwort des Superadmins), und das Fenster las genau einmal (Zähler im Browser = 1). Die Kontrolle mit derselben Haltezeit und einer Speicherung zeigt Stand 6, die Haltezeit allein ist also nicht die Ursache.

Das Vorbild im selben Projekt ist richtig gebaut: `aufgabe-kommentare.js:121–124` merkt eine Folgemeldung (`nachlesenAusstehend`) und liest danach einmal nach (Angriffsmatrix I0105 F6).

### Betroffene Komponenten

- `aufgabe-fenster.js`, `beiAenderung` (einziger Aufrufer: `info-bereich.js:38` über `strom.js:42`)
- alle Abschnitte und Ansichten, die über `gibDenStandWeiter` ihren Stand bekommen (Beschreibung, Felder, Herkunft, Signale, Ansichten)

## Lösungsvorschlag

### Langfristige Lösung

Lokaler Fix nach dem Vorbild der Kommentare: Eine Meldung, die während eines Nachlesens eintrifft, setzt „Nachlesen ausstehend“. Ist das laufende Lesen fertig, wird seine Antwort weitergegeben und, falls etwas aussteht, genau einmal neu gelesen; mehrere Meldungen während eines Lesens werden zu diesem einen Lesen zusammengefasst. Wechsel der Aufgabe oder Schließen (neuer `lauf`) verwirft das Ausstehende. Ein gescheitertes Lesen verwirft das Ausstehende nicht, weil die gemeldete Änderung trotzdem stattgefunden hat.

### Alternative Ansätze

- **Jede Meldung liest sofort, veraltete Antworten werden über `version` verworfen**: verworfen, weil eine Meldungsflut beliebig viele Lesungen auslöst (Arbeit nicht begrenzt, Angriffsmatrix I0105 F6).
- **Meldung trägt den Stand**: verworfen, weil R00043 die Meldung ausdrücklich auf die Kennung beschränkt und der Strom eine eigene Anforderung mit Sicherheitsprüfung bräuchte.

## Test-Strategie

### Unit Test zur Bug-Reproduktion

Browser-Test, weil das Zusammenspiel von Strom, Nachlesen und Zeichnen Browser-Eigenes ist (gemeinsame Regeln, „E2E nur für den Hot Path“ und Browser-Eigenes); verzögert antwortender Fake nach dem gemeinsamen Gelernten: eine Treibermethode hält im Browser die Antwort von `GET /api/aufgaben/<guid>` nach dem Abruf 3 s fest und zählt die Lesungen. Ablauf wie US-1, Szenario 1. Heute rot (Stand 6, eine Lesung), mit Fix grün (Stand 7, zwei Lesungen).

### Code-Extraktion für isoliertes Testing

Keine; die Regel ist zwei Zustandsfelder in `beiAenderung`. Eine Extraktion lohnt erst, wenn ein weiterer Abschnitt dieselbe Regel braucht (dann gemeinsam mit `aufgabe-kommentare.js`).

### Regressionstests

- Bestehende Browser-Tests zu R00042, R00043, R00045, R00047, R00048 bleiben grün, besonders B0480 (späte Antwort einer vorigen Aufgabe zeichnet nichts) und B0550 (Ansicht bleibt nach dem Nachlesen gewählt).
- Mutanten: „Folgemeldung verworfen“ (heutiger Code) → rot; „jede Meldung liest sofort“ → Zähler 3 bei drei Meldungen → rot; „Ausstehendes nach Aufgabenwechsel nicht verworfen“ → Lesung für #1 nach dem Wechsel → rot.

## Akzeptanzkriterien

- [x] Der Reproduktionstest ist ohne Fix rot und mit Fix grün
- [x] **K1** Gegeben das Fenster von `entwicklung#1` bei `mi` ohne Entwurf in Stand 5 und ein Nachlesen, das 3 s dauert, wenn der Superadmin zweimal im Abstand von 0,8 s speichert („Ohne Entwurf von sa“, „Dritte von sa“), dann zeigt das Fenster „Dritte von sa“ in Stand 7 ohne Neuladen (Browser)
- [x] **K2** Gegeben dasselbe, wenn während des ersten Nachlesens drei Meldungen eintreffen, dann liest das Fenster insgesamt genau zweimal (1 laufendes + 1 zusammengefasstes) und zeigt den letzten Stand (Browser)
- [x] **K3** Gegeben `mi` hat einen Entwurf, und das Nachlesen auf die Meldung ihrer eigenen Speicherung läuft noch, wenn der Superadmin speichert, dann erscheint der Hinweis „geändert“ und der Entwurf bleibt Zeichen für Zeichen (Browser, Szenario 2)
- [x] **K4** Gegeben eine Meldung zu `#1` trifft während eines Nachlesens ein, wenn `mi` vor dessen Ende zu `#2` wechselt, dann liest das Fenster `#1` nicht mehr nach und zeigt nur `#2` (Browser, Grenze)
- [x] **K5** Gegeben das erste Nachlesen antwortet 500 und währenddessen traf eine zweite Meldung ein, wenn es endet, dann liest das Fenster einmal nach und zeigt den neuen Stand (Browser, Fehlerfall)
- [x] Der ursprüngliche Fehler tritt im Szenario von US-1 nicht mehr auf; `K7_I6_…` läuft im Rahmen von I0226 10-mal in Folge grün
- [ ] Keine neuen Fehler: alle Tests aller Ebenen grün

## Implementierungshinweise

- Ort: `aufgabe-fenster.js`, `beiAenderung`; Vorbild `aufgabe-kommentare.js:121–140`.
- Der Zähler und die Haltezeit gehören in den Browser-Treiber des Aufgabenfensters (einziger Ort für Pfade); keine Wanduhr-Annahme im Test: der Test wartet auf Stand und Zähler, nicht auf Zeit, mit der Lesefrist aus I0226 als Obergrenze.
- Prüfliste Oberfläche aus `AI-Team/entwickler.md` (veraltete Antworten) beachten.

## Offene Fragen

- keine; die Entscheidungen (zusammenfassen statt jede Meldung, Ausstehendes überlebt ein gescheitertes Lesen) stehen im Bericht 229-planer-1 mit Empfehlung.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser war der Wackler `K7_I6_…` aus dem Gate #226 und der Folgefehler in der Probe: eine Meldung kam an, während das Fenster noch nachlas, und wurde verworfen. Wenn das Fenster eine solche Meldung merkt und nach dem laufenden Lesen genau einmal neu liest, dann bekommt es den Stand nach der letzten Änderung, auch wenn das erste Lesen noch den Stand davor lieferte, und zeigt den neuen Text bzw. den Hinweis „geändert“. Der Hebel liegt im Fenster und nicht im Strom, weil der Strom jede Meldung zuverlässig liefert (Probe: Kontrolle grün) und die Meldung nach R00043 bewusst nur die Kennung trägt. Durch das Zusammenfassen bleibt die Arbeit begrenzt: höchstens ein Lesen läuft, höchstens eins steht aus.

## Notizen

- 2026-12-04, #229: durch #104 erledigt. Auf `main` (`c13da0e0`) bestehen K7_I6 mit erzwungener Überlappung und vier Varianten zu Folgemeldungen, Fehlerantwort und Aufgabenwechsel (Browser-Probe `r00084-main`, Lauf 229-entwickler-1). Die Probe hält die erste Antwort bis zur Zustellung der Folgemeldungen zurück, statt die Überlappung über die Uhr herzustellen. Für B0812 ist kein zweiter Produktfix nötig.
- 2026-12-05, #229 Nacharbeit 1: Code-Review B1 — die Browser-Proben waren nicht eingecheckt (K7_I6 erzwang die Überlappung nicht). Jetzt bestehen `R00084_K2_…` (3 Fälle: eine/drei Folgemeldungen, erste Antwort 500), `R00084_K4_…` (Wechsel zu #2) und `R00084_K3_…` (eigener Entwurf) in `BeschreibungImBrowserTests.cs`; Mutant „Vormerken entfernt“ (`liestNochmal = true` gelöscht) → 4 von 5 rot. K4 prüft das Verfallen beim Wechsel und wird vom Mutanten „Vormerken entfernt“ nicht rot, weil dann nichts vorgemerkt ist.
- Priorität: Hoch — trifft jede gemeinsam bearbeitete Aufgabe bei zwei Änderungen kurz nacheinander (Mensch und Agent), und der Test `K7_I6_…` bleibt ohne den Fix ein Wackler.
- Betroffene Nutzer/Systeme: alle, die ein Aufgabenfenster offen haben, während andere (auch Agenten über die API) die Aufgabe ändern.
- Workaround: Fenster schließen und neu öffnen oder die Seite neu laden.
