---
id: R00089
status: Neu
datum: 2026-12-05
---

# R00089: Teilaufgabe entfernen und wiederherstellen

## Beschreibung

Wer `bearbeiten` an einer Aufgabe hat, entfernt im Aufgabenfenster eine Teilaufgabe ohne Rückfrage; ein Hinweis „Teilaufgabe „<Text>“ entfernt.“ bietet „Rückgängig“, das dieselbe Teilaufgabe mit Kennung, Text und Haken an ihre Stelle zurückholt (PO #104, Zeile 205). Über die API entfernt ein Mensch oder Agent eine oder mehrere Teilaufgaben in einer Anfrage, alles oder nichts, und stellt sie aus der Historie unter derselben Kennung wieder her; die Historie nennt jedes Entfernen mit dem Text.

Diese Anforderung deckt Karte #211 (I0198) ab: F0031 „Teilaufgaben über die API entfernen und wiederherstellen“ und F0032 „Teilaufgabe im Fenster entfernen“. Der Kern ist nach ADR-0055 gleich mengenfähig gebaut, weil #233 (I0228, F0027 „Erledigte gesammelt entfernen“) und #234 (I0229, F0028 „Teilaufgabe als Aufgabe ausgliedern“) ihn brauchen. Die Kriterien K6 bis K8 von R00087 („Kern I0198“) sind hier enthalten und werden hier gebaut und als Test geführt: R00087 K6 in K5, R00087 K7 in K2, K6 und K7, R00087 K8 in K8 und K9 (R00087 bleibt unverändert).

Nicht Teil (Zielknoten in der WBS): Erledigte ausblenden und gesammelt entfernen in der Oberfläche (I0228, #233), Ausgliedern mit `neueAufgabeId` im Ereigniswert und `409 teilaufgabe.ausgegliedert` beim Wiederherstellen (I0229, #234), eine Oberfläche für ältere Entfernungen oder einen Papierkorb (PO #233 Zeile 216: nicht beauftragt), die Anzeige im Verlauf (I0113), Teilaufgaben beim endgültigen Löschen einer Aufgabe (I0112), Entfernen mit API-Key (I0031).

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 (Weboberfläche und REST-API gleichberechtigt, jede Änderung sofort in allen offenen Sichten), Zielbild 4 (jede Aktion eine Transaktion, unveränderliche Historie), Zielbild 7 (vollständig per Tastatur, barrierefrei), Leitplanken 6 (Mensch und Agent gleichberechtigt), 7 (Integrität) und 11 (nie Inhalte von Aufgaben im Protokoll). Kein Widerspruch zur Vision.

### Domänenbezug
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md), [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md), [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md), [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md), [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)
- [Historie](../Dokumentation/Domaenenwissen/D00015-historie.md), [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md), [Protokoll](../Dokumentation/Domaenenwissen/D00023-protokoll.md), [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)

„Teilaufgabe“ hat noch keinen Glossareintrag (WBS, Offene Fragen „Begriff „Teilaufgabe““).

## User Stories

„Eingerichtete Instanz“ wie in R00051: Superadmin `sa`, `mi` („Mira Imhof“) mit `bearbeiten` auf „Entwicklung“ und ohne Recht auf „Personal“, `jb` („Jonas Bauer“) auf „Entwicklung“ eingeladen. `entwicklung#1` „Login reparieren“ liegt auf „Entwicklung“ und „Personal“, „Gehalt prüfen“ nur auf „Personal“; `entwicklung#2` „Logout prüfen“ liegt auf „Entwicklung“. „Stand“ ist die Zahl `version` einer Teilaufgabe (R00051). „Langsamer Server“ heißt: jede Antwort kommt nach 2 s.

### US-1

**Eine Teilaufgabe entfernen und zurückholen**

Als Mitarbeiterin `mi` möchte ich eine nicht mehr gewollte Teilaufgabe mit einer Handlung entfernen und das sofort zurücknehmen können, damit die Liste nur enthält, was zu tun ist, ohne dass ein Fehlgriff etwas kostet.

**Szenario: Entfernen**
- **Gegeben** das Fenster von `entwicklung#1` mit „A“, „B“, „C“ und ein langsamer Server
- **Wenn** `mi` an „B“ „Entfernen“ wählt
- **Dann** ist „B“ sofort fort, ohne Rückfrage, und der Hinweis „Teilaufgabe „B“ entfernt.“ bietet „Rückgängig“ und „Hinweis schließen“
- **Und** die Historie nennt das Entfernen mit dem Text „B“

**Szenario: Rückgängig**
- **Gegeben** `mi` hat eben „B“ aus „A“, „B“, „C“ entfernt
- **Wenn** `mi` „Rückgängig“ wählt
- **Dann** stehen „A“, „B“, „C“ in dieser Reihenfolge, „B“ mit derselben Kennung, demselben Text und Haken, und der Fokus liegt auf dem Kästchen von „B“

**Szenario: Endgültig in der Oberfläche**
- **Gegeben** `mi` hat „B“ entfernt, der Hinweis steht
- **Wenn** `mi` „Hinweis schließen“ wählt oder die Seite neu lädt
- **Dann** gibt es im Fenster kein „Rückgängig“ mehr, „A“, „C“ bleiben

**Szenario: Ohne Recht**
- **Gegeben** `jb` ist auf „Entwicklung“ eingeladen
- **Wenn** `jb` das Fenster von `entwicklung#1` öffnet
- **Dann** bietet es `jb` kein „Entfernen“, und ein Entfernen über die API wird mit „Recht fehlt“ abgewiesen

### US-2

**Entfernen und Wiederherstellen über die API**

Als Agent der Software Factory, der mit der Sitzung von `mi` arbeitet, möchte ich eine oder mehrere Teilaufgaben in einer Anfrage entfernen und später aus der Historie wiederherstellen, damit ich aufräumen kann, ohne etwas zu verlieren, was inzwischen jemand anders geändert hat.

**Szenario: Alles oder nichts**
- **Gegeben** „A“, „B“ (erledigt), „C“ (erledigt), „D“, und der Superadmin hat „B“ wieder geöffnet, nachdem der Agent die Stände gelesen hat
- **Wenn** der Agent „B“ und „C“ mit den gelesenen Ständen in einer Anfrage entfernt
- **Dann** wird die Anfrage als veraltet abgewiesen, und „A“, „B“, „C“, „D“ bleiben

**Szenario: Wiederherstellen an derselben Stelle**
- **Gegeben** der Agent hat „B“ und „C“ aus „A“, „B“, „C“, „D“ entfernt, und die Instanz wurde seither neu gestartet
- **Wenn** der Agent „C“ wiederherstellt
- **Dann** stehen „A“, „C“, „D“, und nach dem Wiederherstellen von „B“ stehen „A“, „B“, „C“, „D“ mit denselben Kennungen

**Szenario: Entfernte Kennung bleibt vergeben**
- **Gegeben** „B“ ist entfernt
- **Wenn** der Agent eine Teilaufgabe mit der Kennung von „B“ anlegen will
- **Dann** wird das als „Kennung vergeben“ abgewiesen; zurück kommt „B“ nur über das Wiederherstellen

### US-3

**Andere Sitzungen sehen es sofort**

Als Superadmin `sa`, der dieselbe Aufgabe offen hat, möchte ich ein fremdes Entfernen und Wiederherstellen ohne Neuladen sehen, damit ich nicht an einer Teilaufgabe weiterarbeite, die es nicht mehr gibt, und mein Entwurf dabei nicht verloren geht.

**Szenario: Entwurf an einer anderen Zeile**
- **Gegeben** `sa` hat das Fenster von `entwicklung#1` offen und schreibt an einem Text-Entwurf an „A“
- **Wenn** `mi` „B“ entfernt und danach „Rückgängig“ wählt
- **Dann** sieht `sa` „A“, „C“ und danach „A“, „B“, „C“, ohne Neuladen, und sein Entwurf bleibt Zeichen für Zeichen

**Szenario: Entwurf an der entfernten Zeile**
- **Gegeben** `sa` schreibt an einem Text-Entwurf an „B“
- **Wenn** `mi` „B“ entfernt
- **Dann** bleibt der Entwurf von `sa` stehen mit „Diese Teilaufgabe wurde inzwischen entfernt.“ und „Verwerfen“, Speichern ist nicht möglich

## Funktionale Anforderungen

- Entfernen über die API (ADR-0055 Entscheidung 2): `DELETE /api/aufgaben/{guid}/teilaufgaben/{id}?version=n` (eine, `version` freiwillig, kein Körper) und `POST /api/aufgaben/{guid}/teilaufgaben/entfernen` mit `{teilaufgaben: [{id, version}]}` (1 bis 100, ohne Doppelte, `version` Pflicht) sind derselbe Kern: eine Transaktion, alles oder nichts, Antwort 200 `{entfernt: [{id, text, erledigt, version}]}` in der Reihenfolge der Aufgabe.
- Reihenfolge der Prüfungen: Form und Grenzen vor der Datenbank (400, 413, 415) → Aufgabe sichtbar (sonst 404 `aufgabe.nicht-gefunden`) → Recht (403 `recht.fehlt`) → jede Kennung gehört dieser Aufgabe (sonst 404 `teilaufgabe.nicht-gefunden`, alle Kennungen vor jedem Stand) → jeder genannte Stand stimmt (sonst 409 `teilaufgabe.veraltet`).
- Historie: je entfernte Teilaufgabe eine Zeile `teilaufgabe.entfernt` mit altem Wert `{teilaufgabeId, text, erledigt, version, nach}`; `nach` ist die Kennung des nächsten Vorgängers, der nicht mit entfernt wird, `null` am Anfang; keine Position; die Zeilen einer Anfrage in der Reihenfolge der Aufgabe.
- Wiederherstellen (ADR-0055 Entscheidung 3): `POST …/teilaufgaben/wiederherstellen` mit `{teilaufgaben: [<Kennung>…]}` (1 bis 100) liest je Kennung mit einer Abfrage die jüngste Entfernung derselben Aufgabe und legt die Teilaufgabe unter derselben Kennung mit Text und Haken und Stand alt + 1 wieder an, absteigend nach der Folge der Entfernungen jeweils hinter `nach`, fehlt `nach`, am Ende; eine Kennung, die an dieser Aufgabe steht, bleibt unverändert (200); je Teilaufgabe eine Zeile `teilaufgabe.wiederhergestellt` (neuer Wert mit denselben Feldern).
- Abweisungen beim Wiederherstellen: Kennung an einer anderen Aufgabe → 409 `teilaufgabe.kennung-vergeben`; keine Entfernung an dieser Aufgabe → 404 `teilaufgabe.nicht-gefunden`; Text verletzt die heutige Textregel → 400 `teilaufgabe.ungueltig`; Bestand plus Neue über 100 → 400 `teilaufgabe.zu-viele`; jeweils nichts geschrieben.
- Eine entfernte Kennung bleibt für `POST …/teilaufgaben` vergeben (409 `teilaufgabe.kennung-vergeben`), wenn es sie nirgends gibt, im Verlauf dieser Aufgabe aber eine Entfernung mit ihr steht; der Verlauf fremder Aufgaben wird nie gefragt.
- Meldungen: nach dem Commit genau eine `aufgabe.geaendert` je Board der Aufgabe und Anfrage, unabhängig von der Zahl der Teilaufgaben; keine bei einer Abweisung oder einem unveränderten Wiederherstellen. Der Stand der Aufgabe bleibt (ADR-0048 Festlegung 4).
- Wege nur mit Sitzung (kein API-Key bis I0031), Origin-Prüfung auch am `DELETE`; `/api/endpunkte` und die API-Beschreibung nennen die drei Wege.
- Fenster: an jeder Zeile mit Recht „Entfernen“, ohne Rückfrage, als Aktion in der Schreibreihe des Abschnitts (R00051), Kennung beim Wählen, Stand beim Senden; nicht angeboten an einer Zeile mit eigenem offenem Text-Entwurf; danach Fokus im Feld „Neue Teilaufgabe“ (PO #233 Zeile 223).
- Hinweis: genau einer, „Teilaufgabe „<Text>“ entfernt.“ (bei mehreren Kennungen „n Teilaufgaben entfernt.“, für #233) mit „Rückgängig“ und „Hinweis schließen“, ohne Ablaufzeit, als Status angesagt ohne den Fokus zu nehmen; ein neues Entfernen ersetzt ihn; „Hinweis schließen“, Esc im Hinweis, Aufgabenwechsel, Schließen des Fensters und Neuladen beenden ihn (PO #108 Zeile 144, PO #104 Zeile 205); der Text ohne Markdown-Zeichen, über 60 Codepunkte gekürzt auf die ersten 60 und „…“, der zugängliche Name voll (Empfehlung, Offene Fragen).
- „Rückgängig“: eine Aktion `wiederherstellen` mit den Kennungen des Hinweises, danach Fokus auf dem Kästchen der ersten wiederhergestellten Zeile; abgewiesen → Hinweis bleibt mit „Die Teilaufgaben ließen sich nicht wiederherstellen.“ (PO #233 Zeile 220, vorläufig).
- Abgewiesenes Entfernen im Fenster: 409 und 404 → nachlesen, „Die Teilaufgabe wurde inzwischen geändert. Es wurde nichts entfernt.“ (vorläufig); 403 → „Du darfst Teilaufgaben dieser Aufgabe nicht mehr ändern.“ (R00051); unbestätigt → die Reihe hält mit „Erneut versuchen“ (R00051).

## Nicht-funktionale Anforderungen

- Sicherheit: neue zerstörende Schreibwege mit Kennungen im Pfad und im Körper an der Grenze Aufgabe ↔ Teilaufgabe und ein Schreibweg, der aus der Historie liest; vor dem Bau entsteht `Dokumentation/Sicherheit/Angriffsmatrix-I0198.md` (security-reviewer): Recht vor Kennungsprüfung, fremde und gleiche Kennungen, Text aus der Historie wieder durch die Textregel, Doppelanlage nach Entfernen, Mengen- und Körpergrenze, Last (100 Kennungen eine Abfrage unter der Aufgabensperre), zeitlich unbegrenztes Wiederherstellen (Recht und Sichtbarkeit gelten jedes Mal), CSRF am `DELETE`.
- Arbeit begrenzt: höchstens 100 Kennungen je Anfrage, Körper höchstens 16 KiB (bestehende Grenze `Teilaufgabenendpunkt.HoechstgroesseInByte`) vor dem Puffern, der `DELETE` liest keinen Körper; die Verlaufssuche ist eine Abfrage je Anfrage, gezählt am Lesestrom.
- Leistung (Messung, kein Gate): Suche der jüngsten Entfernungen für 100 Kennungen bei 5000 Ereignissen der Aufgabe unter 50 ms (Probe P6b; Erprobung des architekt: etwa 8 ms bei 2857 Ereignissen); reißt sie, kommt der Index `(AufgabeId, Art, Nr)` als eigene Migration.
- Protokoll: `teilaufgabe.entfernt` bzw. `teilaufgabe.wiederhergestellt` mit Aufgabe, Anzahl und Benutzer, Abweisungen mit Grund, nie der Text (Leitplanke 11).
- Datenmodell: Verweise nur per Kennung (Primärschlüssel), auch in den Ereigniswerten (`teilaufgabeId`, `nach`), nie per Position (ADR-0049); keine Migration.
- Darstellung: per Tastatur vollständig bedienbar; Fokus bleibt im Fenster, nie auf `BODY`; Zielgrößen wie R00051; hell, dunkel, 360 und 320 px ohne waagerechtes Scrollen; Wortlaute und Gestalt aus dem Artboard D0011, Abschnitt „Teilaufgaben“.

## Akzeptanzkriterien

In Klammern die vorgeschlagene Testebene; die endgültige nennt der entwickler im Bericht. Die Kriterien der API laufen als Integrationstest gegen die Interactoren `TeilaufgabenEntfernen` und `TeilaufgabenWiederherstellen` und über den API-Treiber; Browser nur für Browser-Eigenes (Bedienung, Tastatur, Fokus, Ansage, Hinweis, zweite Sitzung). Kein Ablauf dieser Anforderung steht im Hot Path der Projekt-Konfiguration. P1–P10 sind die Abnahme-Proben der Architektur-Übergabe #211. Heute rot (am Code von `karte/211`, ad904d1b, gelesen, nicht gefahren): `Teilaufgabenendpunkt` antwortet auf `DELETE` mit 405 („Kein Weg löscht eine Teilaufgabe“), es gibt keine Wege `…/entfernen` und `…/wiederherstellen`, keine Ereignisart `teilaufgabe.entfernt`, und `aufgabe-teilaufgaben.js` kennt kein Entfernen.

### Über die API entfernen und wiederherstellen (F0031)

- [ ] **K1** (P1) Gegeben `entwicklung#1` (auf „Entwicklung“ und „Personal“) mit „A“, „B“ (Stand 1), „C“, wenn `mi` `DELETE …/teilaufgaben/<B>?version=1` sendet, dann antwortet kanbanE 200 mit „B“, die Aufgabe hat „A“, „C“ an den Stellen 1 und 2, die Historie hat genau eine Zeile `teilaufgabe.entfernt` mit Text „B“ und `nach` = Kennung von „A“ und ohne Schlüssel `position`, `index` oder `kuerzel`, „Entwicklung“ und „Personal“ bekommen je genau eine Meldung, und der Stand der Aufgabe ist unverändert; ohne `version` wird ebenso entfernt. (Integrationstest gegen SQL Server; Akzeptanztest über den API-Treiber)
- [ ] **K2** (P2) Gegeben `mi` hat „B“ (Stand 1, offen) aus „A“, „B“, „C“ entfernt, wenn `mi` `POST …/teilaufgaben/wiederherstellen` mit der Kennung von „B“ sendet — gleich danach, nach Neuladen, nach einem Neustart der Instanz oder nach zwei weiteren Änderungen an der Aufgabe —, dann stehen „A“, „B“, „C“, „B“ mit derselben Kennung, demselben Text, offen, in Stand 2 (1 + 1), die Historie hat eine Zeile `teilaufgabe.wiederhergestellt`, und je Board geht eine Meldung; ein zweites Wiederherstellen antwortet 200 ohne Änderung, ohne Historienzeile und ohne Meldung. (Integrationstest gegen SQL Server; Akzeptanztest)
- [ ] **K3** (P3) Gegeben „A“, „B“ (erledigt, Stand 2), „C“ (erledigt, Stand 2), „D“, wenn `mi` „C“ und „B“ in dieser Reihenfolge in einer Anfrage `POST …/teilaufgaben/entfernen` sendet, dann ist das eine Transaktion, es stehen „A“, „D“, die Historie hat zwei Zeilen in der Reihenfolge „B“, „C“ (Reihenfolge der Aufgabe), und je Board geht genau eine Meldung (zwei Entfernte × zwei Boards ergeben zwei Meldungen, nicht vier); Wiederherstellen von „B“ und „C“ ergibt „A“, „B“, „C“, „D“, beide erledigt in Stand 3; Wiederherstellen nur von „C“ ergibt „A“, „C“, „D“ („C“ hinter „A“, nicht am Ende); dasselbe an einer Aufgabe mit 100 Teilaufgaben, von denen alle 100 in einer Anfrage entfernt und wiederhergestellt werden, ergibt die alte Reihenfolge. (Integrationstest gegen SQL Server)
- [ ] **K4** (P4) Gegeben „A“, „B“ (Stand 1), „C“, wenn der Superadmin „B“ abhakt (Stand 2) und `mi` danach „B“ und „C“ mit Stand 1 entfernt, dann antwortet kanbanE 409 `teilaufgabe.veraltet`, nichts ist entfernt, es gibt keine Historienzeile und keine Meldung; ein Haken, der nach dem Löschen der zweiten von drei Zeilen wirft, hinterlässt den Ausgangsstand ohne Historienzeile (Positivkontrolle ohne Haken: alle drei entfernt); hat der Superadmin „B“ vorher entfernt, antwortet kanbanE 404 `teilaufgabe.nicht-gefunden` (404 vor 409, auch wenn ein Stand zusätzlich veraltet ist), und die Wiederholung eines gelungenen Entfernens antwortet ebenso 404. (Integrationstest gegen SQL Server; Akzeptanztest)
- [ ] **K5** (P5; R00087 K6) Gegeben „A“, „B“ an `entwicklung#1`, wenn `jb` (eingeladen) über `DELETE`, `…/entfernen` oder `…/wiederherstellen` entfernen bzw. wiederherstellen will, dann bekommt `jb` je 403 `recht.fehlt`, auch mit der Kennung einer Teilaufgabe von „Gehalt prüfen“ (Recht vor Kennung); ohne Sitzung 401, mit API-Key 403 `anmeldung.sitzung-erforderlich`, mit fremdem `Origin` 403 (auch am `DELETE`); `mi` an „Gehalt prüfen“ und an einer unbekannten Aufgabe bekommt je 404 `aufgabe.nicht-gefunden` mit gleichem Körper, gleichen Köpfen (außer Datum) und gleicher Länge, in jeder Körpervariante (gültig, ungültig, unbekannte Kennung); die Kennung einer Teilaufgabe von „Gehalt prüfen“ im Körper für `entwicklung#1` ergibt dieselbe 404 `teilaufgabe.nicht-gefunden` wie eine unbekannte Kennung; danach ist nichts verändert. (Akzeptanztest über den API-Treiber)
- [ ] **K6** (P6; R00087 K7) Gegeben `entwicklung#1` hatte 100 Teilaufgaben, `mi` hat zwei davon entfernt und eine neue angelegt (99), wenn `mi` die zwei wiederherstellt, dann antwortet kanbanE 400 `teilaufgabe.zu-viele` (99 + 2 = 101 > 100) und stellt keine wieder her; ist die Kennung von „B“ inzwischen an „Logout prüfen“ angelegt, ergibt Wiederherstellen von „B“ an `entwicklung#1` 409 `teilaufgabe.kennung-vergeben`; eine Kennung, die an `entwicklung#1` nie entfernt wurde (auch: nur an einer anderen Aufgabe), ergibt 404 `teilaufgabe.nicht-gefunden`; ist „A“ inzwischen entfernt, steht ein wiederhergestelltes „B“ am Ende; ein Text aus der Historie, den die heutige Textregel abweist, ergibt 400 `teilaufgabe.ungueltig`; jeweils ist nichts geschrieben. (Integrationstest gegen SQL Server; der Fall mit altem Text nur über die Testumgebung herstellbar; Akzeptanztest für die übrigen)
- [ ] **K7** (P7; R00087 K7) Gegeben „B“ ist an `entwicklung#1` entfernt, wenn `mi` `POST …/teilaufgaben` mit der Kennung von „B“ und dem Text „B“ sendet, dann antwortet kanbanE 409 `teilaufgabe.kennung-vergeben` und legt nichts an; mit einer Kennung, die nur an „Logout prüfen“ entfernt wurde, antwortet es 201; nach dem Wiederherstellen von „B“ antwortet dieselbe Anlage 200 unverändert wie heute. (Integrationstest; Akzeptanztest)
- [ ] **K8** (P8; R00087 K8) Gegeben `entwicklung#1` mit Teilaufgaben, wenn `mi` eine Entfernen-Anfrage mit 101 Einträgen, einer doppelten Kennung, „abc“ als Kennung, Stand „zwei“, fehlendem Stand, leerer Liste oder ungültigem Unicode sendet, dann antwortet kanbanE 400 (`anfrage.ungueltig`, `teilaufgabe.kennung-ungueltig` bzw. `version.ungueltig`) ohne Lesen der Datenbank und ohne Änderung; mit Content-Length 16 385 oder 1 MiB per chunked an `…/entfernen` und `…/wiederherstellen` antwortet es 413 `anfrage.zu-gross`, bevor mehr als 16 KiB gelesen sind; ein `DELETE` mit 1 MB Körper bekommt die normale Antwort, ohne dass der Körper gelesen wird; Positivkontrolle: 100 gültige Einträge werden angenommen. (Akzeptanztest über den API-Treiber mit rohem Körper)
- [ ] **K9** (P9; R00087 K8) Gegeben die neuen Ereignisarten, wenn der Abtasttest der Ereigniswerte (ADR-0049 Festlegung 5) läuft, dann erzeugt er `teilaufgabe.entfernt` und `teilaufgabe.wiederhergestellt` und findet nur Kennungen, Zahlen, Wahrheitswerte und den Text (Mutant mit `position` → rot); ein Text mit `","teilaufgabeId":"<Kennung von C>"` wird beim Wiederherstellen nicht zur Kennung von „C“; das Protokoll nennt Aufgabe und Anzahl, nie den Text (Markenwort im Text; Positivkontrolle: die Marke steht im gesendeten Körper); `/api/endpunkte` und die API-Beschreibung nennen die drei Wege (Prüfung der Beschreibung grün). (Integrationstest; Akzeptanztest)

### Im Fenster entfernen (F0032)

- [ ] **K10** (P10) Gegeben das Fenster von `entwicklung#1` bei `mi` mit „A“, „B“, „C“ und langsamem Server, wenn `mi` an „B“ „Entfernen“ wählt (per Maus und ebenso per Tastatur), dann kommt keine Rückfrage, „B“ ist sofort fort, genau eine Anfrage geht an den Server, der Hinweis „Teilaufgabe „B“ entfernt.“ mit „Rückgängig“ und „Hinweis schließen“ wird als Status angesagt, ohne den Fokus zu nehmen, und der Fokus liegt im Feld „Neue Teilaufgabe“; nach 60 s gestellter Zeit steht der Hinweis noch; ein zweites Entfernen ersetzt ihn; „Hinweis schließen“ und Esc im Hinweis schließen nur ihn; ein Text von 61 Codepunkten steht im Hinweis als die ersten 60 und „…“, einer von 60 vollständig, der zugängliche Name nennt beide voll; `<img src=x onerror="window.__x=1">` steht als Text; `jb` (eingeladen) sieht kein „Entfernen“. (Browser mit verzögertem Server)
- [ ] **K11** (P2, P10) Gegeben `mi` hat eben „B“ entfernt, wenn `mi` „Rückgängig“ wählt, dann geht genau eine Anfrage an den Server, es stehen „A“, „B“, „C“ mit derselben Kennung, dem Text und Haken von „B“, der Hinweis ist fort und der Fokus liegt auf dem Kästchen von „B“; nach „Hinweis schließen“ oder Neuladen gibt es kein „Rückgängig“ mehr; ist „B“ inzwischen nicht wiederherstellbar (Kennung vergeben), bleibt der Hinweis mit „Die Teilaufgaben ließen sich nicht wiederherstellen.“ und der Fokus am „Rückgängig“; antwortet der Server auf ein Entfernen mit zwei Einträgen, nennt der Hinweis „2 Teilaufgaben entfernt.“ und „Rückgängig“ stellt beide wieder her. (Browser; der Fall mit zwei Einträgen über einen Fake)
- [ ] **K12** (P4, P10) Gegeben das Fenster von `mi` zeigt „B“ in Stand 1, wenn der Superadmin „B“ abhakt oder entfernt, bevor das Entfernen von `mi` gesendet ist, dann wird nichts entfernt, das Fenster zeigt den Stand des Servers ohne Entfernt-Hinweis und die Meldung „Die Teilaufgabe wurde inzwischen geändert. Es wurde nichts entfernt.“; verliert `mi` vorher das Recht, steht „B“ wieder da mit „Du darfst Teilaufgaben dieser Aufgabe nicht mehr ändern.“; bei einem unbestätigten Ausgang (5xx, Netz, Frist) hält die Schreibreihe mit „Erneut versuchen“; eine noch ausstehende Anlage lässt sich entfernen, das Entfernen geht nach ihr an den Server; der Fokus liegt nie auf `BODY`. (Browser mit verzögertem Server, zwei Sitzungen)
- [ ] **K13** (P10) Gegeben der Superadmin hat das Fenster von `entwicklung#1` in einer zweiten Sitzung offen und einen Text-Entwurf an „A“, wenn `mi` „B“ entfernt und danach „Rückgängig“ wählt, dann sieht der Superadmin „A“, „C“ und danach „A“, „B“, „C“ ohne Neuladen und ohne eigenen Hinweis, und sein Entwurf bleibt Zeichen für Zeichen; hat er den Entwurf an „B“, bleibt der Entwurf nach dem Entfernen mit „Diese Teilaufgabe wurde inzwischen entfernt.“ und „Verwerfen“ stehen, und Speichern ist nicht möglich; je Handlung geht genau eine Meldung je Board. (Browser, zwei Sitzungen; Meldungen am Meldeort gezählt)

## Betroffene Verzeichnisstruktur

Schnitt nach ADR-0055, A00103, A00100:

- Logik: `Source/KanbanE.BL/Aufgaben/Teilaufgaben/` — `Entfernungsplan`, Wiederherstellungsplan, Entfernen-Schritt, Interactoren `TeilaufgabenEntfernen` und `TeilaufgabenWiederherstellen`, Änderung an `TeilaufgabeAnlegen`, Erweiterung von `TeilaufgabenRepository`.
- Wege: `Source/KanbanE.Web/Aufgaben/Teilaufgabenendpunkt.cs` (drei Wege, `DELETE` statt 405) und die Anfrageleser daneben; API-Beschreibung.
- Oberfläche: `Source/KanbanE.Web/wwwroot/aufgabe-teilaufgaben.js` (+ `.css`) um Bedienung, Hinweis und „Rückgängig“.
- Tests: `Source/KanbanE.BL.Tests/` (Pläne), `Source/KanbanE.BL.IntegrationTests/Aufgaben/Teilaufgaben/` und `…/Ereignisse/EreignisinhalteTests.cs`, `Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/` und `Testfaelle/Oberflaeche/` samt Testsprache und Treibern; neue Testklassen in `Werkzeuge/Testauswahl/zuordnung.toml`.
- Wireframe: [D0011](../Dokumentation/Wireframes/D0011.dc.html), Abschnitt „Teilaufgaben“ — Skizze `#teilaufgaben-entfernen-skizze` (Hinweis) bestätigen oder nachzeichnen, Ort der Bedienung „Entfernen“ an der Zeile, Abweisungen und die Meldung an einer fremd entfernten Zeile mit Entwurf ergänzen (gestalter auf dem Artboard-Stand von #236, Freigabe product-owner).
- Sicherheit: `Dokumentation/Sicherheit/Angriffsmatrix-I0198.md` (vor dem Bau).

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (F0031: B0870–B0880, F0032: B0881–B0886); welche Bubbles es beim Bauen werden, entscheidet der entwickler. Reihenfolge nach der Übergabe des architekt: Angriffsmatrix, dann 1., danach 2.

1. **Teilaufgaben über die API entfernen und wiederherstellen** (F0031, Braucht F0015 auf `main`)
   - 1.1 Entfernungsplan (B0870): Zeilen + Liste {Kennung, Stand?} → Plan mit `nach` oder Abweisung
   - 1.2 Wiederherstellungsplan (B0871): jüngste Entfernungen + Bestand → Einfügefolge oder Abweisung
   - 1.3 Löschen und verdichten (B0872): Transaktion + Kennungen → Positionen 1…n
   - 1.4 Verlaufssuche (B0873): Kennungen → jüngste Entfernung je Kennung, eine Abfrage; Kennung → entfernt ja/nein
   - 1.5 Entfernen (B0874): Sperre → Sichtbarkeit vor Recht → 1.1 → Entfernen-Schritt (1.3, Ereignisse) → Commit → eine Meldung je Board
   - 1.6 Wiederherstellen (B0875): Sperre → Recht → 1.4 → 1.2 → Einfügen hinter `nach` → Ereignisse → Commit → Meldungen
   - 1.7 Anlage-Sperre (B0876): Anlage mit Kennung → 1.4 (Frage) → 409 oder wie bisher
   - 1.8 Anfragen lesen (B0877), Wege und Beschreibung (B0878), Abtasttest und Protokoll (B0879)
   - 1.9 Testsprache, Treiber, Testfälle K1–K9 (B0880)
2. **Teilaufgabe im Fenster entfernen** (F0032, Braucht F0031 und F0016)
   - 2.1 Entfernen an der Zeile (B0881): Bedienung → Aktion in der Schreibreihe
   - 2.2 Entfernt-Hinweis, listenfähig (B0882): Antwort `entfernt` → Hinweis
   - 2.3 Rückgängig (B0883): Hinweis → Aktion `wiederherstellen`
   - 2.4 Abgewiesenes Entfernen (B0884): Antwort ≠ 200 → Meldung, nachgelesene Liste
   - 2.5 Fremdes Entfernen und Wiederherstellen (B0885): Meldung → abgeglichene Liste, Entwurf bleibt
   - 2.6 Testsprache, Treiber, Testfälle K10–K13 (B0886)

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** `Teilaufgabentransaktion` (Sperre, Sichtbarkeit vor Recht an einer Stelle), `TeilaufgabenRepository` (`FuegeEinAsync`, `NummeriereAsync`), `TeilaufgabeAnlegen` (Anlage mit Kennung), `Teilaufgabenendpunkt` (`DELETE` heute 405), `EreignisinhalteTests` (Setup), das Teilaufgabenmodul `aufgabe-teilaufgaben.js` (Schreibreihe, Fokusziel, Hinweisort) und als Muster `aufgabe-herkunft.js` (Hinweis mit „Rückgängig“).

- `Entfernungsplan` (Operation, pur, Vorbild `Aenderungsplan`) — rechnet aus den Zeilen der Aufgabe und der Liste die zu löschenden Zeilen in Aufgabenreihenfolge, je `nach` und die Ereigniswerte, oder die Abweisung.
- Wiederherstellungsplan (Operation, pur) — rechnet aus den jüngsten Entfernungen und dem Bestand die Einfügefolge oder die Abweisung (zu viele, Text ungültig).
- `TeilaufgabenRepository` (Ressourcenzugriff) — zusätzlich Löschen und Verdichten, jüngste Entfernungen je Kennung (eine Abfrage, `JSON_VALUE`), „im Verlauf dieser Aufgabe entfernt?“.
- Entfernen-Schritt (intern, nimmt `SqlTransaktion` und die Zeilen, ohne Sperre und Rechteprüfung) — für `TeilaufgabenEntfernen` und #234.
- `TeilaufgabenEntfernen` (Interactor, Integration) — `AusfuehrenAsync(AngemeldeterBenutzer, Aufgabenkennung, Liste{Teilaufgabenkennung, Version?}, ct)` → `Entfernt(Liste)`, `StandVeraltet`, `TeilaufgabeNichtGefunden`, `AufgabeNichtGefunden`, `OhneBearbeitungsrecht`.
- `TeilaufgabenWiederherstellen` (Interactor, Integration) — `AusfuehrenAsync(AngemeldeterBenutzer, Aufgabenkennung, Liste{Teilaufgabenkennung}, ct)` → `Wiederhergestellt(Liste)`, `KennungVergeben`, `TeilaufgabeNichtGefunden`, `TextUngueltig`, `ZuVieleTeilaufgaben`, `AufgabeNichtGefunden`, `OhneBearbeitungsrecht`.

### Änderungen an bestehenden Klassen

- `TeilaufgabeAnlegen`: Kennung, die es nirgends gibt, im Verlauf dieser Aufgabe aber als entfernt steht → `KennungVergeben`.
- `Teilaufgabenendpunkt`: `DELETE` statt 405, zwei Mengenwege, Fehlerabbildung; Probe „`DELETE` → 405“ aus B0603 umstellen.
- `EreignisinhalteTests`: Setup erzeugt beide neuen Arten.
- `aufgabe-teilaufgaben.js`: Bedienung „Entfernen“, Aktionen `entfernen` und `wiederherstellen` in der Schreibreihe, Hinweis, Fokusziele, Abgleich bei fremdem Entfernen.

## Tests

Nach Skill `test-pyramide`: Unit für die beiden Pläne (pure Logik, Reihenfolge und `nach`); Integration gegen SQL Server für Repository, Verlaufssuche, Interactoren (alles oder nichts über einen Haken, Meldungszahl am Meldeort, Wiederherstellen nach Neustart) und den Abtasttest; Akzeptanz über den API-Treiber für Wege, Rechte, Grenzen und Fehlercodes; Browser für K10–K13 (Bedienung, Tastatur, Fokus, Ansage, verzögerter Server, zweite Sitzung). Jeder neue Test war einmal rot; Abwesenheit (keine Rückfrage, keine Meldung, keine Historienzeile, kein gelesener Körper) wird gezählt, mit Positivkontrolle. P6b ist eine Messung, kein Assert im Gate.

## Abhängigkeiten

- Abhängig von: R00051 (I0104 Teilaufgaben pflegen, F0015 und F0016, gruen auf `main`); Angriffsmatrix-I0198 vor dem Bau; Artboard D0011 nach dem Merge von #236 vor dem Bau von F0032.
- Blockiert: R00087 (F0027 „Erledigte Teilaufgaben gesammelt entfernen“, Karte #233) und R00088 (F0028 „Teilaufgabe über die API ausgliedern“, Karte #234).

## Umfang

`/planung zaehlen` (gezählt aus der WBS, Richtwerte ungemessen):

- F0031 Teilaufgaben über die API entfernen und wiederherstellen = 11 Bubbles: 6 Standard (~2h), 5 unklar (2–4h). Rest: 12h klar + 10–20h unklar · Richtwerte (ungemessen).
- F0032 Teilaufgabe im Fenster entfernen = 6 Bubbles: 4 Standard (~2h), 2 unklar (2–4h). Rest: 8h klar + 4–8h unklar · Richtwerte (ungemessen).
- Nicht enthalten: Angriffsmatrix-I0198 (security-reviewer) und Artboard D0011 (gestalter) — keine Bubbles.

## Offene Fragen

- **product-owner** (nicht blockierend): langer Text im Entfernt-Hinweis — Empfehlung: die ersten 60 Codepunkte und „…“, der zugängliche Name voll, ohne Markdown-Zeichen. Bis zur Antwort gilt die Empfehlung.
- **gestalter**: Ort der Bedienung „Entfernen“ — Empfehlung: im Zeilenmenü, das #234 für „Als Aufgabe ausgliedern“ vorsieht (heute Ordnenmenü `#teilaufgaben-ordnenmenue`), nicht angeboten an einer Zeile mit eigenem offenem Entwurf; Einzahl der Abweisung „Die Teilaufgabe wurde inzwischen geändert. Es wurde nichts entfernt.“; Meldung „Diese Teilaufgabe wurde inzwischen entfernt.“ mit „Verwerfen“ an einer fremd entfernten Zeile mit Entwurf; Wortlaut der Abweisung von „Rückgängig“ (PO #233 Zeile 220). Bis zur Antwort gelten die Empfehlungen.
- **fachspezialist**: Glossareintrag „Teilaufgabe“ (WBS, Offene Fragen).

## Manuelle Vorbereitungstätigkeiten

- Angriffsmatrix-I0198 (security-reviewer) vor dem Bau von F0031.
- Artboard D0011, Abschnitt „Teilaufgaben“: Skizze `#teilaufgaben-entfernen-skizze` bestätigen oder nachzeichnen und um Bedienung und Abweisungen ergänzen (gestalter, nach dem Merge von #236) und freigeben (product-owner), bevor F0032 gebaut wird.

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute lässt sich eine Teilaufgabe, die nicht mehr gewollt ist, nur abhaken oder umschreiben: `DELETE` antwortet 405, und die Liste füllt sich mit Schritten, die niemand mehr tun will — das Offene steht zwischen Unsinn. Wenn das Fenster eine Teilaufgabe mit einer Handlung ohne Rückfrage entfernt und ein stehender Hinweis „Rückgängig“ anbietet, bleibt das Tippen im Fluss, und ein Fehlgriff kostet einen Klick statt einer neu getippten Zeile. Weil die Historie Kennung, Text, Haken und den Vorgänger jedes Entfernens trägt, kann „Rückgängig“ (und jeder Agent über die API) genau dieselbe Teilaufgabe an derselben Stelle zurückholen, auch nach Neuladen oder Neustart, ohne zweiten Speicher. Der Hebel liegt im mengenfähigen Kern statt in einem Einzelweg, weil das gesammelte Entfernen (#233) und das Ausgliedern (#234) sonst jeweils eigene, zweite Löschwege mit eigener Rechteprüfung bauen müssten; ein Kern mit einer Transaktion, einer Rechteprüfung und einer Versionsprüfung je Teilaufgabe verhindert stillen Verlust, wenn Mensch und Agent gleichzeitig an derselben Liste arbeiten.

## Missing-Docs

- Glossar: Teilaufgabe.
- Wiederherstellen aus einem unveränderlichen Ereignisverlauf (Stelle über `nach` und Nr statt Position): kein früheres Vorbild im Projekt außer ADR-0055.

## Notizen

**Verworfene Alternativen** (Optionen nach Skill `optionen-vor-entscheidung`, Schnitt der WBS):

- *Einzelweg in #211, Mengenweg in #233*: verworfen (ADR-0055 Konsequenzen) — kostet einen Umbau von Hinweis und Wiederherstellen von „eins“ auf „viele“.
- *Drei Features (Entfernen über die API, Wiederherstellen über die API, Fenster)*: verworfen — Wiederherstellen braucht Entfernen, und Entfernen ohne „Rückgängig“ ist nach PO #104 nicht auslieferbar; die zwei API-Features wären nur nacheinander baubar.
- *Gewählt: eine Interaction I0198 mit zwei Features*, F0031 ohne Artboard sofort baubar (nach der Angriffsmatrix), F0032 nach F0031 und dem Artboard.
- *Rückfrage vor dem Entfernen*, *Client hält den Inhalt für „Rückgängig“*, *weiches Löschen*, *Grabstein-Tabelle für entfernte Kennungen*: verworfen durch PO #104 und ADR-0055 (Entscheidung 3, Bericht 211-architekt-1).

**Gegenbeispiele (Drei Amigos, ohne Dialog nach Empfehlung):** Reihenfolge der Anfrage gegen Reihenfolge der Aufgabe aufgenommen (K3: „C“, „B“ gesendet, Historie „B“, „C“); Teil-Wiederherstellen aufgenommen (K3); Vorgänger inzwischen entfernt aufgenommen (K6); 99 + 2 aufgenommen (K6); 100 und 101 Einträge aufgenommen (K8); Wiederholung eines gelungenen Entfernens aufgenommen (K4, 404); Text mit 60 und 61 Codepunkten im Hinweis aufgenommen (K10); Entfernen einer noch ausstehenden Anlage aufgenommen (K12); fremd entfernte Zeile mit offenem Entwurf aufgenommen (K13, Empfehlung aus der WBS-Frage von #233); Entfernen an einer Zeile mit eigenem Entwurf als offene Frage an den gestalter (Empfehlung: nicht angeboten).

**Abnahme-Proben der Architektur** (Übergabe arch-211, P1–P10): P1 → K1; P2 → K2, K11; P3 → K3; P4 → K4, K12; P5 → K5; P6 → K6 (P6b als Messung unter „Nicht-funktionale Anforderungen“); P7 → K7; P8 → K8; P9 → K9; P10 → K10–K13.

**Fragen anderer Karten, hier beantwortet:** R00087 „Mengenfähiger Kern in I0198“ — ja, K6–K8 von R00087 stehen hier (siehe Beschreibung). R00088 „nimmt I0198 den Entfernen-Schritt mit `SqlTransaktion` und optionaler `neueAufgabeId` und die Weigerung beim Wiederherstellen auf?“ — den Schritt ja (B0874); `neueAufgabeId` und `409 teilaufgabe.ausgegliedert` baut #234 selbst (B0859), nach ADR-0055 „Änderungen durch #211“, Punkt 5.
