---
id: R00087
status: Neu
datum: 2026-12-05
---

# R00087: Erledigte Teilaufgaben ausblenden und gesammelt entfernen

## Beschreibung

Wer im Aufgabenfenster mit einer langen Teilaufgabenliste arbeitet, kann die erledigten Teilaufgaben dieser Aufgabe ausblenden, um nur noch zu sehen, was offen ist. Der Zähler „erledigt/gesamt“ zählt weiter alle, und ein Hinweis nennt, wie viele ausgeblendet sind, mit „Einblenden“. Die Wahl gilt je Aufgabe in diesem Browser und braucht kein Schreibrecht (Betreiber-Auftrag 2026-12-04, Karte #233; PO #233). Wer `bearbeiten` hat, entfernt außerdem alle erledigten Teilaufgaben einer Aufgabe auf einmal: eine Anfrage, alles oder nichts, ohne Rückfrage, mit einem Hinweis „Rückgängig“, der sie mit denselben Kennungen wiederherstellt.

Diese Anforderung deckt Karte #233 (I0228) ab: F0026 „Erledigte Teilaufgaben ausblenden“ und F0027 „Erledigte Teilaufgaben gesammelt entfernen“. F0027 baut die Oberfläche auf dem Kern aus I0198 „Teilaufgabe entfernen“ (Karte #211), der nach ADR-0055 gleich mengenfähig gebaut wird (Mengenweg, Wiederherstellen aus der Historie). Die Kriterien K6 bis K8 sind der Vertrag dieses Kerns, so wie F0027 ihn braucht; gebaut und als Test geführt werden sie mit I0198.

Nicht Teil (Zielknoten in der WBS): Ausblenden je Benutzer über Geräte hinweg (I0163), eine Oberfläche für ältere Entfernungen oder einen Papierkorb (PO #233: nicht beauftragt), eine einzelne Teilaufgabe entfernen (I0198), Teilaufgaben in eine neue Aufgabe ausgliedern (#234), die erste offene Teilaufgabe auf der Karte (I0053), Filter über Teilaufgaben (I0066).

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 (Weboberfläche und REST-API gleichberechtigt, jede Änderung sofort in allen offenen Sichten), Zielbild 4 (jede Aktion eine Transaktion, unveränderliche Historie), Zielbild 7 (vollständig per Tastatur, barrierefrei), Leitplanke 3 (Gestaltung vor dem Bau freigegeben), 6 (Mensch und Agent gleichberechtigt), 7 (Integrität) und 11 (nie Inhalte von Aufgaben im Protokoll). Kein Widerspruch zur Vision; das Ausblenden je Browser statt je Benutzer ist eine bewusste Zwischenstufe bis I0163 (PO #233, Zeile 214).

### Domänenbezug
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md), [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md), [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md), [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md), [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)
- [Historie](../Dokumentation/Domaenenwissen/D00015-historie.md), [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md), [Protokoll](../Dokumentation/Domaenenwissen/D00023-protokoll.md), [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)

„Teilaufgabe“ hat noch keinen Glossareintrag (WBS, Offene Fragen „Begriff „Teilaufgabe““).

## User Stories

„Eingerichtete Instanz“ wie in R00051: Superadmin `sa`, `mi` („Mira Imhof“) mit `bearbeiten` auf „Entwicklung“ und ohne Recht auf „Personal“, `jb` („Jonas Bauer“) auf „Entwicklung“ eingeladen. `entwicklung#1` „Login reparieren“ liegt auf „Entwicklung“ und „Personal“, „Gehalt prüfen“ nur auf „Personal“; `entwicklung#2` „Logout prüfen“ liegt auf „Entwicklung“. „Stand“ ist die Zahl `version` einer Teilaufgabe (R00051). Der Zähler „n/m“ ist erledigt/gesamt. „Langsamer Server“ heißt: jede Antwort kommt nach 2 s.

### US-1

**Erledigte ausblenden**

Als Mitarbeiterin `mi` möchte ich die erledigten Teilaufgaben einer Aufgabe ausblenden, damit ich in einer langen Liste nur sehe, was noch zu tun ist, ohne etwas zu löschen.

**Szenario: Ausblenden**
- **Gegeben** das Fenster von `entwicklung#1` mit „A“ offen und „B“, „C“ erledigt
- **Wenn** `mi` „Erledigte ausblenden“ wählt
- **Dann** steht nur „A“ da, der Zähler zeigt „2/3“, und ein Hinweis nennt „2 erledigte ausgeblendet“ mit „Einblenden“
- **Und** an den Server geht dafür keine Anfrage

**Szenario: Gilt für diese Aufgabe und bleibt**
- **Gegeben** `mi` hat an `entwicklung#1` die erledigten ausgeblendet
- **Wenn** sie die Seite neu lädt und danach `entwicklung#2` mit dem erledigten „G“ öffnet
- **Dann** sind an `entwicklung#1` weiter nur die offenen zu sehen, an `entwicklung#2` steht „G“

**Szenario: Lesen genügt**
- **Gegeben** `jb` ist auf „Entwicklung“ eingeladen, `entwicklung#1` hat „A“ offen und „B“, „C“ erledigt
- **Wenn** `jb` im Fenster von `entwicklung#1` „Erledigte ausblenden“ wählt
- **Dann** sieht `jb` nur „A“

**Szenario: Unlesbarer Speicher**
- **Gegeben** der Browser hält unter dem Merkschlüssel einen Wert, der keine Liste von Aufgabenkennungen ist
- **Wenn** `mi` das Fenster von `entwicklung#1` öffnet
- **Dann** sind alle Teilaufgaben zu sehen, und das Fenster arbeitet normal

### US-2

**Weiterarbeiten, während erledigte ausgeblendet sind**

Als Mitarbeiterin `mi` möchte ich bei ausgeblendeten erledigten weiter abhaken und ordnen, damit die Liste beim Arbeiten von selbst kürzer wird.

**Szenario: Abhaken lässt die Zeile verschwinden**
- **Gegeben** das Fenster von `entwicklung#1` mit „A“, „B“, „C“ offen, erledigte ausgeblendet, der Fokus am Kästchen von „B“
- **Wenn** `mi` „B“ mit der Leertaste abhakt
- **Dann** verschwindet „B“, der Fokus liegt am Kästchen von „C“, und eine Ansage nennt „B erledigt, ausgeblendet“
- **Und** der Zähler zeigt „1/3“, „Einblenden“ zeigt „B“ wieder

**Szenario: Ordnen zählt sichtbare Zeilen**
- **Gegeben** „A“ offen, „X“ erledigt, „B“ offen, erledigte ausgeblendet
- **Wenn** `mi` „B“ mit Alt+↑ am Griff nach oben schiebt
- **Dann** stehen sichtbar „B“, „A“, die Ansage nennt „B an Stelle 1 von 2“, und nach „Einblenden“ stehen „B“, „A“, „X“

**Szenario: Alles erledigt**
- **Gegeben** das Fenster von `entwicklung#1` mit „A“, „B“, „C“, alle erledigt
- **Wenn** `mi` die erledigten ausblendet
- **Dann** zeigt der Abschnitt keine Zeile, aber „3 erledigte ausgeblendet“ mit „Einblenden“, und eine neue Teilaufgabe lässt sich anlegen

### US-3

**Erledigte auf einmal entfernen**

Als Mitarbeiterin `mi` möchte ich alle erledigten Teilaufgaben einer Aufgabe mit einer Handlung entfernen und das bei Bedarf zurücknehmen, damit ich aufräume, ohne jede einzeln zu entfernen und ohne Angst, etwas zu verlieren.

**Szenario: Entfernen**
- **Gegeben** das Fenster von `entwicklung#1` mit „A“, „B“ (erledigt), „C“ (erledigt) und „D“
- **Wenn** `mi` „Erledigte entfernen (2)“ wählt
- **Dann** stehen „A“ und „D“, und der Hinweis „2 Teilaufgaben entfernt.“ bietet „Rückgängig“
- **Und** die Historie nennt beide Entfernungen mit Text

**Szenario: Rückgängig**
- **Gegeben** `mi` hat „B“ und „C“ eben gesammelt entfernt
- **Wenn** `mi` „Rückgängig“ wählt
- **Dann** stehen „A“, „B“ (erledigt), „C“ (erledigt), „D“ in dieser Reihenfolge, mit denselben Kennungen wie vorher

**Szenario: Die Zahl nennt auch ausgeblendete**
- **Gegeben** das Fenster von `entwicklung#1` mit „A“, „B“ (erledigt), „C“ (erledigt) und „D“
- **Wenn** `mi` die erledigten ausblendet
- **Dann** steht weiter die Handlung „Erledigte entfernen (2)“

**Szenario: Ohne Recht**
- **Gegeben** `jb` ist auf „Entwicklung“ eingeladen, `entwicklung#1` hat „A“ und „B“ (erledigt)
- **Wenn** `jb` das Fenster von `entwicklung#1` öffnet
- **Dann** gibt es für `jb` kein „Erledigte entfernen“, und ein Entfernen über die API wird mit „Recht fehlt“ abgewiesen

### US-4

**Aufräumen, während andere arbeiten**

Als Agent der Software Factory, der mit der Sitzung von `mi` arbeitet, möchte ich mehrere Teilaufgaben in einer Anfrage entfernen und sicher sein, dass nichts entfernt wird, was inzwischen jemand anders geändert hat, damit Menschen und Agenten an derselben Aufgabe nichts verlieren.

**Szenario: Inzwischen wieder geöffnet**
- **Gegeben** `mi` hat „B“ und „C“ erledigt gelesen, und der Superadmin hat „B“ danach wieder geöffnet
- **Wenn** `mi` „B“ und „C“ mit den gelesenen Ständen entfernt
- **Dann** wird das als veraltet abgewiesen, und „A“, „B“, „C“, „D“ bleiben

**Szenario: Andere Sitzung sieht es sofort**
- **Gegeben** der Superadmin hat das Fenster von `entwicklung#1` offen und schreibt an einem Text-Entwurf an „A“
- **Wenn** `mi` die erledigten gesammelt entfernt und danach „Rückgängig“ wählt
- **Dann** sieht der Superadmin beides ohne Neuladen, und sein Entwurf bleibt Zeichen für Zeichen

## Funktionale Anforderungen

- Ausblenden: ein Schalter „Erledigte ausblenden“ im Abschnitt „Teilaufgaben“ für jeden, der die Aufgabe sieht; er wirkt nur auf die offene Aufgabe und gilt in diesem Browser auch nach Neuladen (PO #233, Zeilen 214, 215).
- Merken: im Browserspeicher unter `kanbanE.teilaufgaben.ausgeblendet` als Liste von Aufgabenkennungen, höchstens 200 (die älteste fällt heraus), nur über `Teilaufgabenlage.lade/speichere`; Überlänge, kein JSON, falscher Typ oder ein Eintrag, der keine Aufgabenkennung ist → alle sichtbar; ohne nutzbaren Speicher wirkt der Schalter für die offene Sicht. Kein Weg, kein Ereignis, kein Schema (ADR-0055 Entscheidung 1).
- Anzeige bei aktivem Ausblenden: Zähler „erledigt/gesamt“ über alle; Hinweis „n erledigte ausgeblendet“ mit „Einblenden“, nur wenn n > 0; „Einblenden“ schaltet den Schalter aus; abgewiesene Anlagen bleiben sichtbar; eine Zeile mit offenem Text-Entwurf bleibt sichtbar, bis der Entwurf endet.
- Abhaken bei aktivem Ausblenden: die Zeile verschwindet sofort; Fokus auf die nächste sichtbare Zeile, sonst die vorige, sonst den Schalter, nie `BODY`; Ansage „<Text> erledigt, ausgeblendet“ (PO #233, Zeile 217). Wird der Haken abgewiesen, steht die Zeile wieder offen mit ihrer Meldung da.
- Ordnen bei aktivem Ausblenden: Alt+↑/Alt+↓, Ordnenmenü und Ziehen wirken über die sichtbaren Zeilen; ↑ setzt die Zeile unmittelbar vor die vorige sichtbare, ↓ unmittelbar hinter die nächste sichtbare; `nach` bleibt eine Kennung; die Ansage „<Text> an Stelle n von m“ zählt sichtbare Zeilen.
- Fremde Änderungen bei aktivem Ausblenden: eine fremd abgehakte Zeile verschwindet ohne Ansage (PO #70), liegt der Fokus auf ihr, wandert er nach der Regel des Abhakens.
- Sammelentfernen: Knopf „Erledigte entfernen (n)“ nur mit Recht zum Pflegen und nur bei n > 0, n = alle erledigten der Aufgabe, auch ausgeblendete (PO #233, Zeile 218); er legt genau eine Aktion in die Schreibreihe des Abschnitts (R00051), die Menge der Kennungen steht beim Druck fest, die Stände werden beim Senden genommen; während des Sendens ist er `aria-disabled`; danach liegt der Fokus im Feld „Neue Teilaufgabe“.
- Sammelhinweis: genau ein Hinweis „n Teilaufgaben entfernt.“ (bei n = 1 der Einzelwortlaut aus I0198) mit „Rückgängig“ und „Hinweis schließen“, ohne Ablaufzeit, als Status angesagt ohne den Fokus zu nehmen; ein neues Entfernen (gesammelt oder einzeln) ersetzt ihn (PO #233, Zeile 216); „Rückgängig“ stellt über eine Anfrage alle Entfernten dieses Hinweises wieder her; der Fokus geht auf die erste wiederhergestellte Zeile, bei aktivem Ausblenden auf „Einblenden“ (wiederhergestellte erledigte bleiben ausgeblendet).
- Abweisungen: veraltet oder inzwischen fremd entfernt → nichts entfernt, Fenster liest nach, Meldung „Die Teilaufgaben wurden inzwischen geändert. Es wurde nichts entfernt.“ (vorläufig, Offene Fragen); kein Recht mehr → „Du darfst Teilaufgaben dieser Aufgabe nicht mehr ändern.“ (R00051); unbestätigter Ausgang (5xx, Netz, Frist) → die Reihe hält mit „Erneut versuchen“ (R00051).
- Kern aus I0198, den F0027 braucht (ADR-0055 Entscheidungen 2 und 3): `POST /api/aufgaben/{guid}/teilaufgaben/entfernen` mit `{teilaufgaben: [{id, version}]}` (1 bis 100, ohne Doppelte) in einer Transaktion, alles oder nichts, Antwort 200 `{entfernt: [{id, text, erledigt, version}]}`; `POST …/teilaufgaben/wiederherstellen` mit `{teilaufgaben: [<Kennung>…]}` aus dem jüngsten `teilaufgabe.entfernt` derselben Aufgabe, unter derselben Kennung, Stand alt + 1, hinter dem früheren Vorgänger, sonst am Ende; je Teilaufgabe eine Zeile `teilaufgabe.entfernt` bzw. `teilaufgabe.wiederhergestellt`; nach dem Commit genau eine Meldung `aufgabe.geaendert` je Board; eine entfernte Kennung bleibt für das Anlegen vergeben.

## Nicht-funktionale Anforderungen

- Sicherheit (F0027): neue zerstörende Schreibwege mit Kennungen im Körper an der Grenze Aufgabe ↔ Teilaufgabe und ein Schreibweg, der aus der Historie liest; vor dem Bau des Kerns entsteht `Dokumentation/Sicherheit/Angriffsmatrix-I0198.md` (security-reviewer, zusammen mit #211): Rechte vor Kennungsprüfung, fremde Kennungen, Wiederherstellen fremder Aufgabenkennung, Text aus der Historie wieder durch die Textregel, Doppelanlage nach Entfernen, Mengen- und Körpergrenze. F0026 hat keinen Weg; Sicherheit dort nur die Fremdwertprüfung beim Lesen des Speichers.
- Arbeit begrenzt: höchstens 100 Kennungen je Anfrage, Körper höchstens 16 KiB (bestehende Grenze der Teilaufgabenwege), höchstens 200 gemerkte Aufgaben im Browser; Meldungen am Meldeort gezählt (eine je Board und Anfrage, unabhängig von der Zahl der Entfernten).
- Protokoll: je Entfernen bzw. Wiederherstellen Aufgabe, Anzahl und Benutzer, nie der Text (Leitplanke 11).
- Datenmodell: Verweise nur per Kennung (Primärschlüssel), auch in den Ereigniswerten (`teilaufgabeId`, `nach`), nie per Position (ADR-0049).
- Darstellung: per Tastatur vollständig bedienbar; Fokus bleibt im Fenster, nie auf `BODY`; Zielgrößen wie R00051 (24 px, bei Touch 44 px; Knöpfe bei Touch 48 px); hell, dunkel, 360 und 320 px ohne waagerechtes Scrollen; Wortlaute und Gestalt aus dem Artboard D0011, Abschnitt „Teilaufgaben“, nach Ergänzung durch den gestalter und Freigabe durch den product-owner; Material 3 nur als Lesart.

## Akzeptanzkriterien

In Klammern steht die vorgeschlagene Testebene; die endgültige nennt der entwickler im Bericht. Browser für Browser-Eigenes (Speicher, Fokus, Ansage, Tastatur, zweite Sitzung) und den Weg, den der Mensch geht; die Kriterien des Kerns als Integrationstest gegen den Interactor und über den API-Treiber. Heute rot (am Code von `karte/233`, 69164893, gelesen, nicht gefahren): das Teilaufgabenmodul `aufgabe-teilaufgaben.js` kennt weder Ausblenden noch Entfernen, es gibt kein `teilaufgaben-lage.js`, `Teilaufgabenendpunkt` nimmt keine Teilaufgabe weg („405 bis I0198“), und keine Ereignisart `teilaufgabe.entfernt` existiert.

### Erledigte ausblenden (F0026)

- [ ] **K1** Gegeben das Fenster von `entwicklung#1` bei `mi` mit „A“ offen und „B“, „C“ erledigt, wenn `mi` „Erledigte ausblenden“ wählt, dann steht nur „A“ da, der Zähler zeigt „2/3“ (2 erledigte von 3, ausgeblendete zählen mit), der Hinweis nennt „2 erledigte ausgeblendet“ mit „Einblenden“, und es geht keine Anfrage an den Server und keine Meldung in den Strom (Fetch-Zähler unverändert; Positivkontrolle: ein Haken erhöht ihn um eins); nach Neuladen gilt es weiter, ebenso nach Abmelden und Anmelden als `sa` im selben Browser (je Browser, nicht je Benutzer, PO #233); an `entwicklung#2` steht das erledigte „G“; `jb` (eingeladen) kann an `entwicklung#1` ebenso ausblenden; „Einblenden“ zeigt „A“, „B“, „C“, der Hinweis ist fort. (Browser)
- [ ] **K2** Gegeben unter `kanbanE.teilaufgaben.ausgeblendet` einzeln ein Text von 1 MB, „kein json“, `{}`, `[1, null]` und eine Liste mit „abc“, wenn `mi` das Fenster von `entwicklung#1` öffnet, dann sind jeweils alle Teilaufgaben sichtbar, die Konsole zeigt keinen Fehler, und das Ausblenden funktioniert danach; mit einem Speicher, der beim Schreiben wirft, wirkt das Ausblenden für die offene Sicht; nach dem Ausblenden an 201 Aufgaben ist die zuerst gewählte wieder eingeblendet, die übrigen 200 bleiben ausgeblendet. (Browser; die Grenze von 201 über den Speicher vorbelegt)
- [ ] **K3** Gegeben „A“, „B“, „C“ offen bei aktivem Ausblenden und der Fokus am Kästchen von „B“, wenn `mi` „B“ mit der Leertaste abhakt, dann verschwindet „B“ sofort, der Fokus liegt am Kästchen von „C“, die Ansage nennt „B erledigt, ausgeblendet“, der Zähler zeigt „1/3“, und genau ein Haken ging an den Server; beim Abhaken der letzten sichtbaren Zeile liegt der Fokus auf der vorigen, ohne sichtbare Zeile auf dem Schalter, nie auf `BODY`; wird der Haken mit 403 abgewiesen, steht „B“ wieder offen mit seiner Meldung da. Gegeben „A“ offen, „X“ erledigt, „B“ offen bei aktivem Ausblenden, dann ergibt Alt+↑ an „B“ sichtbar „B“, „A“ mit der Ansage „B an Stelle 1 von 2“ und nach „Einblenden“ „B“, „A“, „X“ (B kommt unmittelbar vor A); Alt+↓ an „A“ ergibt sichtbar „B“, „A“ und eingeblendet „X“, „B“, „A“ (A kommt unmittelbar hinter B); hakt der Superadmin in einer zweiten Sitzung „A“ ab, während der Fokus von `mi` am Kästchen von „A“ liegt, verschwindet „A“ ohne Neuladen, der Fokus wandert nach derselben Regel, und es gibt keine Ansage; ein offener Text-Entwurf von `mi` an „A“ hält „A“ sichtbar und bleibt Zeichen für Zeichen. (Browser, zwei Sitzungen)

### Erledigte gesammelt entfernen (F0027)

- [x] **K4** Gegeben das Fenster von `entwicklung#1` (auf „Entwicklung“ und „Personal“) bei `mi` mit „A“, „B“ (Stand 2, erledigt), „C“ (Stand 2, erledigt) und „D“, wenn `mi` „Erledigte entfernen (2)“ wählt, dann geht genau eine Anfrage an den Server, es stehen „A“ und „D“, die Historie hat genau zwei Zeilen „entfernt“ mit den Texten „B“ und „C“, an „Entwicklung“ und „Personal“ geht je genau eine Meldung (zwei Entfernte × zwei Boards ergeben zwei Meldungen, nicht vier), der Hinweis „2 Teilaufgaben entfernt.“ mit „Rückgängig“ wird angesagt und der Fokus liegt im Feld „Neue Teilaufgabe“; „Rückgängig“ ergibt mit genau einer weiteren Anfrage „A“, „B“ (erledigt), „C“ (erledigt), „D“ mit denselben Kennungen in Stand 3 (Stand 2 + 1), zwei Zeilen „wiederhergestellt“ und wieder je Board eine Meldung. Bei aktivem Ausblenden heißt die Handlung ebenso „Erledigte entfernen (2)“, und nach „Rückgängig“ bleiben „B“ und „C“ ausgeblendet mit dem Hinweis „2 erledigte ausgeblendet“; ein zweites Entfernen ersetzt den ersten Hinweis; bei einer einzigen erledigten nennt der Hinweis „Teilaufgabe „B“ entfernt.“ (Wortlaut aus I0198); ohne erledigte gibt es die Handlung nicht. (Browser für Bedienung, Hinweis, Fokus; Integrationstest für Historie und Meldungen)
- [x] **K5** Gegeben „A“, „B“ (erledigt), „C“ (erledigt), „D“ und `mi` hat das Fenster mit diesem Stand, wenn der Superadmin in einer zweiten Sitzung „B“ wieder öffnet und `mi` danach „Erledigte entfernen (2)“ wählt, dann wird nichts entfernt (Antwort 409 `teilaufgabe.veraltet`), es gibt keine Historienzeile und keine Meldung, das Fenster zeigt nach dem Nachlesen „A“, „B“ (offen), „C“ (erledigt), „D“, die Handlung „Erledigte entfernen (1)“ und die Meldung „Die Teilaufgaben wurden inzwischen geändert. Es wurde nichts entfernt.“; ein erneuter Druck entfernt genau „C“. Hat die zweite Sitzung „C“ vorher entfernt, gilt dasselbe mit 404 `teilaufgabe.nicht-gefunden`. Scheitert das Speichern nach der zweiten von drei Teilaufgaben (Haken im Test), steht der Ausgangsstand ohne Historienzeile (Positivkontrolle ohne Haken: alle drei entfernt). Ein noch ausstehender Haken an „D“ bei langsamem Server geht vor dem Entfernen an den Server, und entfernt werden „B“, „C“, „D“. (Browser mit verzögertem Server, zwei Sitzungen; Integrationstest für alles oder nichts)
- [x] **K6** Gegeben „A“, „B“ (erledigt) an `entwicklung#1`, wenn `jb` (eingeladen) entfernen oder wiederherstellen will, dann bekommt `jb` je 403 `recht.fehlt` und sieht im Fenster keine Handlung „Erledigte entfernen“; ohne Sitzung 401, mit API-Key 403 `anmeldung.sitzung-erforderlich`, mit fremdem `Origin` 403; `mi` an „Gehalt prüfen“ und an einer unbekannten Aufgabe je 404 `aufgabe.nicht-gefunden` mit gleichem Körper, gleichen Köpfen (außer Datum) und gleicher Länge, in jeder Körpervariante; die Kennung einer Teilaufgabe von „Gehalt prüfen“ im Körper für `entwicklung#1` ergibt dieselbe 404 `teilaufgabe.nicht-gefunden` wie eine unbekannte Kennung; danach ist nichts verändert. (Akzeptanztest über den API-Treiber; Kern I0198)
- [x] **K7** Gegeben `mi` hat „B“ (Stand 2, erledigt, hinter „A“) und „C“ gesammelt entfernt, wenn `mi` „B“ und „C“ nach Neuladen, nach einem Neustart der Instanz oder nach zwei weiteren Änderungen an der Aufgabe wiederherstellt, dann stehen sie mit denselben Kennungen, ihrem Text und Haken in Stand 3 hinter „A“; ein zweites Wiederherstellen derselben Kennungen antwortet 200 ohne Änderung; ist „A“ inzwischen entfernt, steht „B“ am Ende; eine Kennung, die an einer anderen Aufgabe steht, ergibt 409 `teilaufgabe.kennung-vergeben`, eine Kennung ohne Entfernen an dieser Aufgabe 404 `teilaufgabe.nicht-gefunden`; eine Anlage mit der Kennung von „B“, solange „B“ entfernt ist, ergibt 409 `teilaufgabe.kennung-vergeben`. (Integrationstest gegen SQL Server; Akzeptanztest über den API-Treiber; Kern I0198)
- [x] **K8** Gegeben `entwicklung#1` mit Teilaufgaben, wenn `mi` eine Entfernen-Anfrage mit 101 Einträgen, mit einer doppelten Kennung, mit „abc“ als Kennung, mit Stand „zwei“, mit leerer Liste oder mit Content-Length 16 385 (und gleich groß per chunked) sendet, dann antwortet der Server 400 (bzw. 413 `anfrage.zu-gross` vor dem Puffern) ohne Lesen der Datenbank und ohne Änderung; Positivkontrolle: 100 gültige Einträge werden angenommen; die Ereigniswerte von „entfernt“ und „wiederhergestellt“ tragen nur Kennungen, Zahlen und den Text (Abtasttest ADR-0049 Festlegung 5 grün), und das Protokoll nennt Aufgabe und Anzahl, nie den Text (Markenwort im Text; Positivkontrolle: die Marke steht im gesendeten Körper). (Akzeptanztest über den API-Treiber mit rohem Körper; Integrationstest; Kern I0198)
- [x] **K9** Gegeben der Superadmin hat das Fenster von `entwicklung#1` in einer zweiten Sitzung offen und einen Text-Entwurf an „A“, wenn `mi` 40 erledigte gesammelt entfernt und danach „Rückgängig“ wählt, dann sieht der Superadmin beides ohne Neuladen, sein Entwurf bleibt Zeichen für Zeichen, und je Handlung geht höchstens eine Meldung je Board (40 Entfernte, eine Meldung). (Browser, zwei Sitzungen; Meldungen am Meldeort gezählt)

## Betroffene Verzeichnisstruktur

Schnitt nach ADR-0055, A00103, A00100:

- Oberfläche: `Source/KanbanE.Web/wwwroot/aufgabe-teilaufgaben.js` (+ `.css`) um Schalter, sichtbare Zeilen, Knopf und Sammelhinweis; neues `Source/KanbanE.Web/wwwroot/teilaufgaben-lage.js` nach dem Muster `info-lage.js`, Eintrag in `index.html`.
- Kern (mit I0198, Karte #211): `Source/KanbanE.BL/Aufgaben/Teilaufgaben/` (Entfernen und Wiederherstellen als Interactors in `Teilaufgabentransaktion`), `Source/KanbanE.Web/Aufgaben/Teilaufgabenendpunkt.cs` (Wege).
- Tests: `Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/` (neue Testklassen für K1–K5, K9) samt Testsprache und Treiber des Teilaufgabenabschnitts; Kern-Tests mit I0198 unter `Source/KanbanE.BL.IntegrationTests/Aufgaben/Teilaufgaben/`; neue Browser-Testklassen in `Werkzeuge/Testauswahl/zuordnung.toml`.
- Wireframe: [D0011](../Dokumentation/Wireframes/D0011.dc.html), Abschnitt „Teilaufgaben“ — Schalter „Erledigte ausblenden“, Zustand „n erledigte ausgeblendet“ mit „Einblenden“, leere sichtbare Liste, Knopf „Erledigte entfernen (n)“ und Sammelhinweis fehlen noch (gestalter vor dem Bau der Oberfläche, Freigabe product-owner).
- Sicherheit: `Dokumentation/Sicherheit/Angriffsmatrix-I0198.md` (vor dem Bau des Kerns, zusammen mit #211).

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (F0026: B0841–B0847, F0027: B0848–B0852); welche Bubbles es beim Bauen werden, entscheidet der entwickler.

1. **Erledigte Teilaufgaben ausblenden** (F0026, Braucht I0104 auf `main`)
   - 1.1 Ausblenden je Aufgabe merken (B0841): `localStorage` + Aufgabenkennung ↔ ausgeblendet ja/nein
   - 1.2 Sichtbare Zeilen, Zähler und Ausblendehinweis (B0842): Zeilen + ausgeblendet → sichtbare Zeilen + Zahl der ausgeblendeten
   - 1.3 Schalter (B0843): Bedienung → `Teilaufgabenlage.speichere` + Neuzeichnen
   - 1.4 Abhaken bei aktivem Ausblenden (B0844): Haken + Lage → Fokusziel + Ansage
   - 1.5 Ordnen über sichtbare Zeilen (B0845): sichtbare Zeilen + Richtung → `nach` + Ansage
   - 1.6 Fremde Änderungen (B0846): Meldung + Lage → neue sichtbare Liste + Fokusziel
   - 1.7 Testsprache, Treiber, Testfälle K1–K3 (B0847)
2. **Erledigte Teilaufgaben gesammelt entfernen** (F0027, Braucht I0198 mit Mengenweg und F0026)
   - 2.1 Knopf mit Zahl (B0848): Zeilen + Recht → Knopf
   - 2.2 Sammelentfernen in der Schreibreihe (B0849): Knopf + Zeilen → eine Aktion → Liste ohne die Entfernten
   - 2.3 Sammelhinweis mit „Rückgängig“ (B0850): Antwort `entfernt` → Hinweis; „Rückgängig“ → eine Aktion
   - 2.4 Abweisungen (B0851): Antwort ≠ 200 → Meldung + nachgelesene Liste
   - 2.5 Testsprache, Treiber, Testfälle K4–K9 (B0852)

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** das Teilaufgabenmodul `aufgabe-teilaufgaben.js` (`zeichne`, Schreibreihe `arbeiteAb`/`sende`, Fokusziel); der neue Merker `teilaufgaben-lage.js` neben `info-lage.js`; der Mengenweg und das Wiederherstellen aus I0198.

- `kanbanE.teilaufgabenlage` (Modul, Operation) — `lade(aufgabenkennung) → boolean`, `speichere(aufgabenkennung, ausgeblendet)`; prüft Länge vor `JSON.parse`, Form und Kennungen; höchstens 200 Einträge.
- Sichtbarkeitsregel im Teilaufgabenmodul (Operation, pur) — Zeilen + ausgeblendet + Zeile mit offenem Entwurf → sichtbare Zeilen und Zahl der ausgeblendeten.
- Ordnenregel über sichtbare Zeilen (Operation, pur) — sichtbare Nachbarn → `nach` als Kennung in der vollen Liste.
- Sammelaktion in der Schreibreihe (Integration) — Kennungen beim Druck, Stände beim Senden; Antwort → Liste, Hinweis, Fokus.
- Kern aus I0198 (A00103): `TeilaufgabenEntfernen.AusfuehrenAsync(AngemeldeterBenutzer, Aufgabenkennung, Liste{Teilaufgabenkennung, Version?}, ct)`, `TeilaufgabenWiederherstellen.AusfuehrenAsync(…, Liste{Teilaufgabenkennung}, ct)`.

### Änderungen an bestehenden Klassen

- `aufgabe-teilaufgaben.js`: `zeichne` zeichnet nur sichtbare Zeilen und den Hinweis; Fokusziel nach Haken und fremder Änderung; Ordnenwege rechnen über sichtbare Nachbarn; die Schreibreihe nimmt eine Aktion über mehrere Zeilen.
- `Teilaufgabenendpunkt`: zwei Mengenwege und `DELETE` statt 405 (mit I0198).

## Tests

Nach Skill `test-pyramide`: die Regeln des Ausblendens (Sichtbarkeit, Ordnen über sichtbare Nachbarn, Fokusziel) sind pure Funktionen und werden im Browser-Test über den Treiber geprüft, weil das Projekt JavaScript nur im Browser testet; Integration gegen SQL Server für den Kern (alles oder nichts, Historie, Meldungszahl, Wiederherstellen nach Neustart) mit I0198; Akzeptanz über den API-Treiber für K6–K8; Browser für K1–K5 und K9 (Speicher, Fokus, Ansage, verzögerter Server, zweite Sitzung). Jeder neue Test war einmal rot; Abwesenheit (keine Anfrage, keine Meldung, keine Historienzeile) wird gezählt, mit Positivkontrolle.

## Abhängigkeiten

- Abhängig von: R00051 (I0104 Teilaufgaben pflegen; auf `main`, gruen) für F0026; I0198 Teilaufgabe entfernen (Karte #211, rot, noch ohne Anforderung; mengenfähig nach ADR-0055) und F0026 für F0027.
- Blockiert: —

## Offene Fragen

- **Director / architekt (Planung #211)**: wird I0198 mengenfähig geschnitten (Mengenweg, `DELETE` mit `version` als derselbe Kern, Wiederherstellen aus der Historie, Angriffsmatrix-I0198)? Empfehlung: ja, nach ADR-0055 Entscheidungen 2 und 3; K6–K8 gehen dort in die Anforderung. Bis zur Antwort gilt die Empfehlung; sonst wächst F0027 um die Kern-Bubbles (WBS, Offene Fragen „Mengenfähiger Kern in I0198“).
- **gestalter / product-owner**: Wortlaut nach abgewiesenem Sammelentfernen „Die Teilaufgaben wurden inzwischen geändert. Es wurde nichts entfernt.“? Bis zur Antwort gilt der Vorschlag.
- **gestalter**: Fokus nach dem Entfernen ins Feld „Neue Teilaufgabe“, nach „Einblenden“ auf den Schalter, nach „Rückgängig“ auf die erste wiederhergestellte Zeile bzw. „Einblenden“? Bis zur Antwort gilt die Empfehlung.
- **product-owner**: eine erledigte Zeile mit offenem Text-Entwurf bleibt bei aktivem Ausblenden sichtbar, bis der Entwurf endet? Empfehlung: ja. Bis zur Antwort gilt die Empfehlung.
- **fachspezialist**: Glossareintrag „Teilaufgabe“ (WBS, Offene Fragen).

## Manuelle Vorbereitungstätigkeiten

- Artboard D0011, Abschnitt „Teilaufgaben“, um Schalter, Ausblendehinweis, leere sichtbare Liste, Knopf und Sammelhinweis ergänzen (gestalter) und freigeben (product-owner), bevor die Oberfläche gebaut wird.

## Warum löst diese Anforderung das Problem? (Pflicht)

Der Betreiber arbeitet mit Aufgaben, an denen Agenten viele Teilaufgaben anlegen und abhaken; nach einigen Runden steht das Offene zwischen lauter Erledigtem, und es gibt nur den Weg, jede einzeln zu entfernen — den es noch nicht einmal gibt. Wenn das Fenster erledigte je Aufgabe ausblendet, dann sieht er sofort, was offen ist, ohne Daten zu ändern, ohne Recht und ohne Anfrage, und der Zähler sagt weiter ehrlich, wie viel erledigt ist. Wenn er aufräumen will, entfernt eine einzige Anfrage genau die erledigten, die er gezählt sah, alles oder nichts; eine fremde Änderung dazwischen verhindert stillen Verlust, und „Rückgängig“ holt aus der Historie dieselben Kennungen zurück, sodass die Entscheidung ohne Rückfrage sicher bleibt. Der Hebel liegt im Fenster und am Kern von I0198 und nicht in einem Filter (I0066) oder einer Vorliebe je Benutzer (I0163), weil der Auftrag genau diese zwei Handgriffe an der offenen Liste nennt und beide später ohne Änderung der Oberfläche auf den Benutzer umgestellt werden können.

## Missing-Docs

- Glossar: Teilaufgabe.
- Ordnen über eine gefilterte Liste (welche Stelle meint ↑ bei verborgenen Nachbarn): kein Vorbild im Projekt; die Regel „unmittelbar vor bzw. hinter dem sichtbaren Nachbarn“ ist hier gesetzt.

## Notizen

**Verworfene Alternativen** (Optionen nach Skill `optionen-vor-entscheidung`, Schnitt der WBS):

- *F-a als Ausbaustufe von I0104 und F-b als Feature von I0198*: verworfen — Ausblenden und Sammelentfernen sind neues Verhalten (neue Handlung an der Systemgrenze), keine reifere Form von Pflegen bzw. Einzelentfernen; I0104 ist grün, I0198 gehört Karte #211.
- *Zwei Interactions (Ausblenden, Sammelentfernen)*: verworfen als Empfehlung — der Auftrag nennt beides zusammen, die Wechselwirkung (Knopf zählt ausgeblendete, Wiederhergestelltes bleibt ausgeblendet) gehört in ein Arbeitspaket; wird F0026 als eigene Karte vorgezogen, bleibt das Requirement eines, die Abnahme prüft je Karte die Gruppe ihres Features.
- *Gewählt: eine Interaction I0228 mit zwei Features*, F0026 sofort baubar, F0027 nach dem Kern.
- *Entfernen mit Rückfrage statt „Rückgängig“*, *Server wählt „alle erledigten“ selbst*, *Ausblenden je Benutzer in der Datenbank*: verworfen durch ADR-0055 und PO #233 (Zeilen 214–218).

**Gegenbeispiele (Drei Amigos, ohne Dialog nach Empfehlung):** genau eine erledigte aufgenommen (K4, Einzelwortlaut); keine erledigte aufgenommen (K4, keine Handlung); alle erledigt bei Ausblenden aufgenommen (US-2, leere sichtbare Liste); 101 und 100 Einträge aufgenommen (K8); 201. gemerkte Aufgabe aufgenommen (K2); ausstehender Haken vor dem Sammeln aufgenommen (K5); abgewiesener Haken bei Ausblenden aufgenommen (K3); Wiederherstellen nach entferntem Vorgänger aufgenommen (K7); fremd entfernte Zeile mit offenem Entwurf als offene Frage an #211 (I0198); anderer Benutzer im selben Browser aufgenommen als „gilt weiter“ (K1, je Browser nach PO #233).

**Abnahme-Proben der Architektur** (Übergabe arch-233, P1–P10): P1 → K1, K2; P2 → K3; P3 → K4; P4 → K5; P5 → K6; P6, P9 → K7; P7, P8 → K8; P10 → K9.

**Ergänzung 2026-12-07 (PO #233, Detailplanung F0027, Vermerk; Funktionale Anforderungen und Kriterien unverändert):**
- Menge und Zahl des Sammelknopfs: Eine erledigte Zeile mit eigenem offenem Text-Entwurf gehört nicht dazu (wie `darfEntfernen` in #242); „n = alle erledigten“ meint alle entfernbaren. Mit dem Ende des Entwurfs zählt die Zeile wieder.
- Bleibt das Sammelentfernen unbestätigt (5xx, Netz), stehen Meldung und „Erneut versuchen“ am Sammelknopf, Wortlaut wie beim Einzelentfernen: „Das Entfernen konnte nicht bestätigt werden. Die Sendereihe ist angehalten.“
- Wortlaut bei 404 nach der Wiederholung im Sammelfall: „Die Teilaufgaben wurden inzwischen entfernt.“
