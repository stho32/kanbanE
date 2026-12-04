---
id: R00083
status: Erledigt
datum: 2026-12-04
---

# R00083: Klasse im Kopf des Aufgabenfensters — Bezeichnung und Farbe in jedem Reiter

## Beschreibung

Das Aufgabenfenster zeigt die Klasse einer Aufgabe dort, wo man beim Öffnen zuerst hinsieht: im Kopf, vor dem Titel, mit Bezeichnung und Farbe, und den Kopf selbst in der Farbe der Klasse. So ist die Klasse in jedem Reiter und bei gescrolltem Inhalt erkennbar, auch für Personen, die die Aufgabe nur lesen dürfen. Ohne Klasse bleibt der Kopf neutral, eine Klasse, die das Board nicht mehr führt, steht als Schlüssel ohne Farbe. Wechselt die Klasse, durch die eigene Wahl oder durch jemand anderen, folgt der Kopf ohne Neuladen.

Heute zeigt das Fenster die Klasse nur als kleinen Chip in der Felder-Spalte (R00045 K5, D0011 `#felder-gesetzt`); der Betreiber hat sie dort nicht bemerkt (Karte #231, 2026-12-04). Die Felder-Zeile bleibt, wie sie ist (Ausbaustufe 1); diese Anforderung ist Ausbaustufe 2 derselben Anzeige. Die Karte auf dem Board (I0052, R00053, Karte #52) ist nicht Teil, nutzt aber dieselbe Farbregel.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 7 (vollständig per Tastatur, barrierefrei, hell und dunkel, auf Desktop, Tablet und Handy), Leitplanke 3 (Gestaltung vor dem Bau freigegeben).

### Domänenbezug
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md) und [Karte](../Dokumentation/Domaenenwissen/D00007-karte.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md), [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md) und [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md)

„Klasse“ hat noch keinen Glossareintrag (Offene Fragen, wie schon in R00045).

## User Stories

„Eingerichtete Instanz“ wie in R00045: Superadmin `sa`, `mi` („Mira Imhof“) mit `bearbeiten` auf „Entwicklung“, `jb` („Jonas Bauer“) auf „Entwicklung“ eingeladen (nur lesen). Die Vorgabe der Instanz führt `bug` („Fehler“, Palettenfarbe `red`) und `feature` („Funktion“, Palettenfarbe `green`). `entwicklung#1` „Login reparieren“ trägt die Klasse `bug`, `entwicklung#2` „Logo tauschen“ trägt keine Klasse. Alles wird über die Wege der Anwendung hergestellt (Vorgabe I0023, `PATCH` R00045).

### US-1
**Die Klasse beim Öffnen sehen, ohne zu suchen**

Als Mitarbeiterin `mi` möchte ich beim Öffnen einer Aufgabe sofort sehen, welche Klasse sie hat, egal welchen Reiter ich gerade offen habe, damit ich einen Fehler nicht für eine Funktion halte, bevor ich die Felder lese.

**Szenario: Bekannte Klasse**
- **Gegeben** `entwicklung#1` mit der Klasse `bug`
- **Wenn** `mi` das Fenster von `entwicklung#1` öffnet
- **Dann** steht im Kopf vor dem Titel „Fehler“ mit einem Farbfeld in Rot, der Kopf liegt auf dem roten Grund der Klasse, und ein Streifen in der roten Linienfarbe schließt das Fenster oben ab
- **Und** wechselt sie auf einen anderen Reiter oder scrollt den Inhalt, steht „Fehler“ unverändert im Kopf

**Szenario: Keine Klasse**
- **Gegeben** `entwicklung#2` ohne Klasse
- **Wenn** `mi` das Fenster öffnet
- **Dann** steht im Kopf keine Klasse, Kopf und Streifen sind neutral, und die Felder nennen „Keine Klasse“

### US-2
**Eine Klasse erkennen, die das Board nicht mehr führt**

Als Mitarbeiterin `mi` möchte ich auch eine Klasse erkennen, die die Vorgabe inzwischen nicht mehr führt, damit ich weiß, dass die Aufgabe noch eingeordnet ist, nur nicht mehr in eine gepflegte Klasse.

**Szenario: Fremde Klasse**
- **Gegeben** der Superadmin hat `bug` aus der Vorgabe entfernt, `entwicklung#1` trägt weiter `bug`
- **Wenn** `mi` das Fenster öffnet
- **Dann** steht im Kopf `bug` als Text ohne Farbe, gestrichelt umrandet, ein Bildschirmleser liest „Klasse bug“, Kopf und Streifen sind neutral

### US-3
**Die eigene Wahl sofort im Kopf sehen**

Als Mitarbeiterin `mi` möchte ich, dass der Kopf die Klasse zeigt, die ich gerade gewählt habe, damit Kopf und Felder nie Verschiedenes sagen.

**Szenario: Klasse wechseln**
- **Gegeben** das Fenster von `entwicklung#1` (`bug`) ist offen
- **Wenn** `mi` in den Feldern `feature` wählt und die Antwort eintrifft
- **Dann** zeigt der Kopf „Funktion“ in Grün, im selben Moment wie die Felder, ohne Neuladen

**Szenario: Klasse entfernen**
- **Gegeben** dasselbe Fenster
- **Wenn** `mi` „keine Klasse“ wählt
- **Dann** steht im Kopf keine Klasse mehr, Kopf und Streifen sind neutral

### US-4
**Eine fremde Änderung im offenen Fenster sehen**

Als Mitarbeiterin `mi`, die eine Aufgabe offen hat, möchte ich sehen, wenn jemand anderes ihre Klasse ändert, damit ich nicht nach einem veralteten Stand handle.

**Szenario: Der Superadmin ändert die Klasse**
- **Gegeben** `mi` hat das Fenster von `entwicklung#1` (`bug`) offen und tippt gerade einen neuen Titel, ohne ihn zu speichern
- **Wenn** der Superadmin in seiner Sitzung `entwicklung#1` auf `feature` setzt
- **Dann** zeigt das Fenster von `mi` im Kopf „Funktion“ in Grün, ohne Neuladen
- **Und** ihr Titel-Entwurf steht Zeichen für Zeichen weiter da

### US-5
**Die Klasse lesen dürfen, ohne sie ändern zu dürfen**

Als eingeladener Mitarbeiter `jb` möchte ich die Klasse genauso sehen wie alle anderen, damit ich ohne Bearbeitungsrecht nicht weniger erfahre.

**Szenario: Nur lesen**
- **Gegeben** `jb` ist auf „Entwicklung“ eingeladen
- **Wenn** `jb` das Fenster von `entwicklung#1` öffnet
- **Dann** sieht `jb` denselben Kopf wie `mi` („Fehler“, roter Grund, roter Streifen), und die Klasse im Kopf ist kein Bedienelement

## Funktionale Anforderungen
- Der Kopf des Fensters zeigt die Klasse der Aufgabe in drei Teilen aus einer Farbe: Streifen oben in der Linienfarbe, Kopf auf dem Grund der Klasse, Chip mit Farbfeld und Bezeichnung hinter der Nummer (PO-Entscheidung #231, `AI-Team/po-entscheidungen.md` Z. 179–180).
- Bei bekannter Klasse steht die Bezeichnung, nie der Schlüssel; bei fremder Klasse der Schlüssel ohne Farbe; ohne Klasse kein Chip (PO-Entscheidung #52/#231, Z. 182).
- Die Klasse wird nie nur über Farbe gezeigt: der Chip trägt den Text, Streifen und Kopfgrund verstärken nur.
- Grund- und Linienfarbe kommen aus derselben Regel wie die Felder-Zeile, die Vorschau in den Einstellungen der Instanz und die Karte (#52) — gleiche Klasse, gleiche Farbe überall.
- Die Felder-Zeile „Klasse“ bleibt unverändert.
- Kopf, Felder und Karte zeigen nach jeder Änderung der Klasse denselben Stand.

## Nicht-funktionale Anforderungen
- Barrierefreiheit: Text im Kopf mindestens 4,5:1 gegen den Kopfgrund, Rand des Farbfelds und Fokusring der Bedienelemente im Kopf mindestens 3:1, in beiden Themen und für jede wählbare Klassenfarbe.
- Darstellung: hell und dunkel; 1120 px und 360 px, bei 320 und 360 px kein waagerechtes Scrollen.
- Live: die fremde Änderung erscheint auf die Meldung hin; das Ziel „Live unter 1 s“ der Leitplanke 12 gilt, wird aber nicht als fester Wanduhr-Wert im Test geprüft (Zeitkriterien: Mechanismus und Endzustand im Gate).
- Sicherheit: Bezeichnung und Schlüssel sind fremder Text und stehen nur als Text, nie als Markup.

## Akzeptanzkriterien

Im Ausgangsstand waren alle Kriterien rot: der Kopf zeigte nur Nummer und Titel und hatte keinen 4-px-Klassenstreifen. Ebene je Kriterium: Browser (Darstellung, Live und Kontrast sind Browser-Eigenes; kein Server-Bau, die Leseantwort nennt `klasse` mit Bezeichnung und Farbe seit R00045).

### Anzeige beim Öffnen
- [x] **K1** Gegeben `entwicklung#1` mit `bug` („Fehler“, `red`), wenn `mi` das Fenster öffnet, dann steht im Kopf genau eine Klasse „Fehler“ mit Farbfeld vor dem Titel, der Kopf hat den Grund von `red`, der Streifen oben die Linienfarbe von `red` (beide gleich den berechneten Farben der Felder-Zeile derselben Aufgabe); in den Reitern „Inhalt“ und „Zeiten“ und nach Scrollen des Inhalts ist „Fehler“ im Kopf sichtbar; eine Bezeichnung `<img src=x onerror="window.__x=1">` steht als Text, `window.__x` bleibt ungesetzt.
- [x] **K2** Gegeben `entwicklung#2` ohne Klasse, wenn `mi` das Fenster öffnet, dann steht im Kopf keine Klasse, Kopf und Streifen tragen die neutralen Farben des Fensters, die Felder nennen „Keine Klasse“.
- [x] **K3** Gegeben der Superadmin hat `bug` aus der Vorgabe entfernt und `entwicklung#1` trägt `bug`, wenn `mi` das Fenster öffnet, dann steht im Kopf `bug` als Text ohne Farbfeld und ohne Farbe, gestrichelt umrandet, mit dem zugänglichen Namen „Klasse bug“, Kopf und Streifen neutral; legt der Superadmin `bug` wieder an, zeigt das neu geöffnete Fenster wieder „Fehler“ in Rot.
- [x] **K4** Gegeben `jb` (eingeladen auf „Entwicklung“), wenn `jb` das Fenster von `entwicklung#1` öffnet, dann sind Klasse, Kopfgrund und Streifen dieselben wie bei `mi` (berechnete Farben gleich), und die Klasse im Kopf ist kein Bedienelement (nicht fokussierbar, keine Rolle `button`).

### Wechsel
- [x] **K5** Gegeben das Fenster von `entwicklung#1` (`bug`) bei `mi` und eine Antwort, die 2 s verzögert ist, wenn `mi` in den Feldern `feature` wählt, dann zeigt der Kopf mit dem Eintreffen der Antwort „Funktion“ in Grün im selben Zug wie die Felder-Zeile, zu keinem Messpunkt (vor, während, nach der Antwort) zwei Klassen oder ein Kopf ohne Klasse; wählt sie danach „keine Klasse“, sind Kopf und Streifen neutral und kein Chip steht im Kopf.
- [x] **K6** Gegeben `mi` hat das Fenster von `entwicklung#1` (`bug`) offen und einen ungespeicherten Titel-Entwurf „Login absichern“, wenn der Superadmin in einer zweiten Sitzung `entwicklung#1` auf `feature` setzt, dann zeigt das Fenster von `mi` nach der Meldung über die Änderung „Funktion“ in Grün im Kopf, ohne Neuladen, und der Titel-Entwurf steht Zeichen für Zeichen; Positivkontrolle: dasselbe Fenster nach Neuladen zeigt „Funktion“.
- [x] **K7** Gegeben `mi` hat das Fenster von `entwicklung#1` (`bug`) offen, wenn sie zu `entwicklung#2` (ohne Klasse) wechselt, dann steht im Kopf keine Klasse, Kopf und Streifen sind neutral; zurück zu `entwicklung#1` steht wieder „Fehler“ in Rot.

### Darstellung und Kontrast
- [x] **K8** Gegeben je eine Aufgabe in jeder der 16 Palettenfarben und in den eigenen Farben `#000000` und `#ffffff`, im hellen und im dunklen Thema (36 Fälle), wenn das Fenster öffnet, dann ist jeder Text im Kopf (Nummer, Titel, Bezeichnung) mindestens 4,5:1 gegen den Kopfgrund, der Rand des Farbfelds und der Fokusring jedes Bedienelements im Kopf mindestens 3:1; bei 360 px steht die Klasse in eigener Zeile über dem Titel und der Titel behält die volle Breite, bei 320 und 360 px scrollt nichts waagerecht, auch mit einer Bezeichnung aus 40 Zeichen ohne Leerzeichen. Rechenbeispiel aus den heutigen Farbwerten (`kd-tokens.css`, gerechnet, nicht gefahren): dunkles Thema, Grund von `#ffffff` = 30 % `#ffffff` + 70 % Fläche; Text 4,68:1 (besteht), Fokusring 3,63:1 (besteht), Nummer im heutigen gedämpften Ton 2,57:1 (fällt durch, die Nummer braucht im Kopf auf Klassengrund den vollen Textton).

## Betroffene Verzeichnisstruktur
- Oberfläche: `Source/KanbanE.Web/wwwroot/aufgabe-fenster.js` und `aufgabe-fenster.css` (der Rahmen besitzt den Kopf), `aufgabe-felder.js` (gibt den neuen Stand an den Rahmen), `klassen.js` (Farbregel, unverändert).
- Tests: `Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/` (neue Browser-Testklasse neben `FelderImBrowserTests`), Treiber unter `Treiber/`.

## Technische Überlegungen

### Ablauf
1. **Öffnen**: `zeigeAufgabe` → `zeigeKopf(aufgabe)` zeichnet Nummer, Titel und die Klasse.
   - 1.1 `klasse` leer → Kopf neutral, kein Chip.
   - 1.2 `klasse` ohne `bezeichnung` → fremd: Chip mit dem Schlüssel, ohne Farbe.
   - 1.3 sonst → `kanbanE.klassen.setzeFarbe(<Rahmen>, klasse.farbe)`; Streifen, Kopfgrund und Farbfeld lesen `--klasse-grund` und `--klasse-linie`.
2. **Neuer Stand**: jede eigene Antwort und jede Meldung `aufgabe.geaendert` endet in `gibDenStandWeiter` bzw. `uebernimmStand`; dort zeichnet der Rahmen die Klasse des Kopfs neu.
   - 2.1 Die Felder melden ihren Stand heute nur als Titel (`uebernimmStandOhneEntwurf` → `setzeTitel`); sie geben ihn künftig ganz an den Rahmen (Vorschlag: `uebernimmStand`, der Rückweg in `beiNeuemStand` endet bei gleichem Stand).
3. **Schließen und Wechsel**: `leere()` nimmt Klasse, Farbe und Chip mit.

### Grobentwurf

**Wichtige Einstiegsstellen:** `aufgabe-fenster.js` `zeigeKopf`, `gibDenStandWeiter`, `uebernimmStand`, `leere`; `aufgabe-felder.js` `uebernimmStandOhneEntwurf`; `index.html` Kopf des Dialogs `#aufgabe-fenster`.

Vorplanung als Bubbles (welche es am Ende werden, entscheidet der entwickler), WBS F0021:
- B0820 Klasse im Kopf zeichnen: Leseantwort `klasse` → Streifen, Kopfgrund, Chip (`2-4`)
- B0821 Kopf folgt jedem neuen Stand: eigene Antwort, `uebernimmStand`, Meldung → Kopf neu (`2-4`)
- B0822 Kopf schmal und Kontrast über alle Klassenfarben: Farbe × Thema × Breite → Kontraste, Lage (`2`)
- B0823 Testsprache, Treiber und Testfälle (`2`)

Artboard: `Dokumentation/Wireframes/D0011.dc.html`, Nachtrag „Kopf mit Klasse“ (gestalter, Hinweise unten); er zeigt die Zustände dieser Anforderung, die Kriterien stehen hier.

### Änderungen an bestehenden Klassen
- `aufgabe-fenster.js`: `zeigeKopf` um die Klasse, `gibDenStandWeiter` zeichnet den Kopf, `leere` räumt sie ab.
- `aufgabe-fenster.css`: Streifen, Kopfgrund, Chip, schmale Darstellung; Nummer im Kopf auf Klassengrund im vollen Textton.
- `aufgabe-felder.js`: Stand an den Rahmen statt nur den Titel.

## Tests
Nach Skill `test-pyramide`: keine Server-Logik, keine Integrationstests. Browser für K1–K8 (Darstellung, Live, Tastatur und Kontrast sind Browser-Eigenes): zwei Sitzungen als eigene Browser-Kontexte (K6), verzögerter Fake (K5), Abtastung der 36 Farbfälle aus der Palette erzeugt (K8, Messhilfe wie `Signalabschnitt.KontrasteAsync`), Mutant „Nummer im gedämpften Ton“ für K8 und Mutant „Kopf nicht neu gezeichnet“ für K5/K6. Jeder Test zuerst rot.

**Nachweis (2026-12-04):** `dotnet test Source/KanbanE.AcceptanceTests --no-build --artifacts-path <eigenes Build-Ziel> --filter FullyQualifiedName~KlasseImAufgabenfensterTests` bzw. dieselbe Testklasse im Worktree-Gate. K1–K8: 12 Fälle am Ausgangsstand `8dab4acc` rot (fehlender Chip oder neutraler 4-px-Streifen); 14 Fälle einschließlich zweier Stand-Regressionen am gebauten Stand `96e6ed39` grün. K8 misst 36 Farben-Themen-Kombinationen und 320/360 px im Browser.

## Abhängigkeiten
- Abhängig von: R00045 (I0101, F0005 und F0006 grün: Leseantwort mit Klasse, Felder-Zeile, Klassenwahl), R00031 (I0023 Klassen-Vorgabe und Kontrastprobe, grün), Strom `aufgabe.geaendert` (R00043, grün); Artboard-Nachtrag D0011 (gestalter, Freigabe product-owner).
- Blockiert: nichts. Parallel: R00053 (I0052 Karte zeigen, Karte #52) nutzt dieselbe Farbregel; keine Reihenfolge nötig.

## Offene Fragen
- **product-owner** (Empfehlung gilt bis zur Antwort): Gehört die Klasse in die Überschrift, die das Fenster benennt? 1. Ja, Chip in der Überschrift hinter der Nummer mit dem zugänglichen Vorspann „Klasse:“, der Bildschirmleser sagt beim Öffnen „entwicklung#1 Klasse: Fehler Login reparieren“ (Empfehlung: die Klasse ist beim Öffnen sofort bekannt, auch ohne Farbe; gleiche Lesart wie die Karte in #52). 2. Nein, Chip neben der Überschrift, der Name des Fensters bleibt Nummer und Titel.
- **product-owner** (Empfehlung gilt bis zur Antwort): Ändert der Superadmin Bezeichnung oder Farbe einer Klasse oder entfernt er sie aus der Vorgabe, geht heute keine Meldung an offene Fenster (keine `aufgabe.geaendert`, kein eigenes Ereignis). 1. Ein offenes Fenster zeigt den neuen Stand beim nächsten Öffnen oder nach der nächsten Änderung der Aufgabe (Empfehlung: seltener Vorgang des Superadmins, gilt heute ebenso für die Felder-Zeile und für die Karte in #52; kein neuer Umfang). 2. Eigene Karte „Vorgabe live in offenen Sichten“ (mit I0070 Änderungen live in anderen Sichten).
- **fachspezialist**: Glossareintrag „Klasse“ (Schlüssel, Bezeichnung, Farbe, Vorgabe, fremde Klasse) fehlt weiter.

## Manuelle Vorbereitungstätigkeiten
- Keine.

## Manuelle Nachbereitungstätigkeiten
- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Der Betreiber hat eine Aufgabe geöffnet und nicht erkannt, welche Klasse sie trägt: die Klasse stand nur als kleiner Chip in der Felder-Spalte, die bei 360 px unter Titel und Beschreibung liegt und in anderen Reitern gar nicht zu sehen ist. Wenn der Kopf, der in jedem Reiter stehen bleibt, die Klasse mit Bezeichnung trägt und in ihrer Farbe liegt, dann erkennt man sie beim Öffnen auf den ersten Blick, und wer keine Farben unterscheidet, liest sie als Text. Weil Kopf, Felder und Karte aus derselben Farbregel zeichnen und der Kopf jedem neuen Stand folgt, zeigen alle Stellen dieselbe Klasse, und niemand handelt nach einem veralteten Stand. Der Hebel sitzt im Kopf und nicht in einer größeren Felder-Zeile, weil nur der Kopf in allen Reitern und bei gescrolltem Inhalt sichtbar bleibt.

## Missing-Docs
- Glossar: Klasse (siehe Offene Fragen).

## Notizen

**Umfang** (gezählt aus der WBS, `/planung zaehlen F0021`): 4 Bubbles (B0820 `2-4`, B0821 `2-4`, B0822 `2`, B0823 `2`), Summe 8–12 Aufwandseinheiten; kein Server-Bau.

**Verworfene Alternativen** (Optionen nach Skill `optionen-vor-entscheidung`, entschieden vom product-owner, Z. 179):
- *Nur die Felder-Zeile* (heute): verworfen, sie ist in anderen Reitern und bei 360 px nicht sichtbar, der Betreiber hat sie nicht bemerkt.
- *Nur ein Chip im Kopf ohne Fläche*: verworfen, zu leise neben Nummer, Titel und Aktionen.
- *Neue Interaction unter D0011*: verworfen, Anfrage und Antwort bleiben dieselben (Weiche „reifer“), daher Ausbaustufe von I0101.

**Gegenbeispiele (Drei Amigos, ohne Dialog nach Empfehlung):** fremde Klasse (K3) und keine Klasse (K2) aufgenommen; Aufgabenwechsel ohne Rest (K7) aufgenommen; lange Bezeichnung bei 320 px (K8) aufgenommen; hellste und dunkelste eigene Farbe (`#ffffff`, `#000000`) als Grenzwerte der Hexfarben aufgenommen (K8); Änderung der Vorgabe bei offenem Fenster als offene Frage an den product-owner.

**Hinweise für den gestalter** (Nachtrag D0011 „Kopf mit Klasse“, nach PO Z. 179–182; Material 3 nur als Lesart, Assist chip):
- Zustände: bekannte Klasse, ohne Klasse, fremde Klasse, nur lesen (`jb`, Felder lesend), nach Wechsel (eigene Wahl, fremde Änderung mit Titel-Entwurf), langer Titel mit Klasse; je hell und dunkel, 1120 und 360 px.
- Kopf mit den drei Teilen: Streifen 4 px oben, Kopf auf Klassengrund, Chip hinter der Nummer (Farbfeld 10 px, 1 px Rand im Textton, Bezeichnung); bei 360 px Chip in eigener Zeile über dem Titel.
- Nummer im Kopf auf Klassengrund im vollen Textton (gerechnet: der gedämpfte Ton fällt im dunklen Thema auf dem Grund von `#ffffff` auf 2,57:1).
- Kontrasttabelle 16 Palettenfarben + `#000000` + `#ffffff` × hell und dunkel für Text, Farbfeld-Rand und Fokusring (Titelstift, „Aktionen“, Schließen) auf dem Kopfgrund; gerechnete Mindestwerte: Text 4,68:1, Fokusring 3,63:1 (beide dunkel, `#ffffff`).
- Lage des Chips zur Überschrift nach der Antwort des product-owner (Offene Fragen, Empfehlung 1).
