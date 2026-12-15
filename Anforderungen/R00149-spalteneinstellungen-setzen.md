---
id: R00149
status: Neu
datum: 2026-12-15
---

# R00149: Spalteneinstellungen setzen — WIP-Grenze, Notiz, Hintergrundfarbe, Eigentümer und Datums-Trenner

## Beschreibung

Ein Administrator eines Boards (oder der Superadmin) setzt je Spalte fünf Einstellungen: eine WIP-Grenze, eine kurze Notiz, eine Hintergrundfarbe aus der Palette, den Eigentümer `human` und die Datums-Trenner. Er tut das über die API oder auf der Seite „Einrichten · Spalten“; wer das Board sieht, liest die Werte mit dem Board. Eine Kopie des Boards trägt die Werte mit, und eine Spalte mit Einstellungen bleibt entfernbar. Die Werte sind die Grundlage, auf der später die Regeln für Agenten (WIP-Grenze I0044, Menschen-Spalte I0045) und das Zeichnen im Spaltenkopf (I0059) arbeiten.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 2 (Agenten unterliegen WIP-Grenze, Menschen-Spalten und dem Verbot, Board-Einstellungen zu ändern), Zielbild 7 (Kontrast 4,5:1 hell und dunkel), Leitplanke 7 (jede Aktion eine Transaktion, Historie unveränderlich).

Nicht Umfang (ADR-0103, PO #76): das Zeichnen der Werte im Spaltenkopf, im Spaltengrund und als Trenner zwischen Karten (I0059, Artboard D0007); die Regeln, die WIP-Grenze und Eigentümer gegen Agenten durchsetzen (I0044, I0045); freie Farben außerhalb der 16 Palettennamen; eine Version oder ein Schutz vor dem Überschreiben desselben Felds.

### Domänenbezug
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Spalte](../Dokumentation/Domaenenwissen/D00003-spalte.md)
- [Karte](../Dokumentation/Domaenenwissen/D00007-karte.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Administrator eines Boards](../Dokumentation/Domaenenwissen/D00009-administrator-eines-boards.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [entfernt (Spalte)](../Dokumentation/Domaenenwissen/D00058-entfernt-spalte.md)

Die Begriffe „WIP-Grenze“, „Eigentümer (Spalte)“ und „Datums-Trenner“ stehen nur als Bestandteile in D00003 Spalte und D00018 Agent, nicht als eigene Einträge — Vorschlag an den fachspezialisten (Offene Fragen).

## User Stories

Personen und Daten: Board `entwicklung` „Entwicklung“ mit den Spalten „Zu erledigen“, „In Arbeit“ (3 Karten), „Erledigt“ und der leeren Spalte „Blockiert“; `mi` Mira Imhof (Administratorin von „Entwicklung“, mit Sitzung und mit einem API-Key), `tk` Tom Kraus (bearbeiten), `jb` Jonas Bauer (eingeladen), dazu der Superadmin ohne eigenes Recht auf dem Board.

### US-1

**Einstellungen einer Spalte über die API setzen und lesen** (F0120)

Als Administratorin eines Boards möchte ich WIP-Grenze, Notiz, Hintergrundfarbe, Eigentümer und Datums-Trenner einer Spalte über die API setzen, damit meine Agenten und Skripte dieselben Regeln lesen wie die Weboberfläche und ich das Board ohne Klicken einrichten kann.

**Szenario: Alle fünf Werte setzen**
- **Gegeben** „In Arbeit“ ohne Einstellungen
- **Wenn** `mi` mit ihrer Sitzung an „In Arbeit“ WIP-Grenze 3, Notiz „nur Fertiges“, Farbe `green`, Eigentümer `human` und Datums-Trenner an setzt
- **Dann** antwortet die API 200 mit genau diesen fünf Werten
- **Und** das Board nennt beim Lesen dieselben Werte an „In Arbeit“ und an den anderen Spalten keine Grenze, keine Notiz, keine Farbe, keinen Eigentümer und Trenner aus, und die Historie des Boards hat genau ein Ereignis „Spalte eingestellt“, das die Notiz nicht im Wortlaut enthält

**Szenario: Ein Feld zurücksetzen lässt die anderen stehen**
- **Gegeben** „In Arbeit“ mit den fünf Werten aus dem vorigen Szenario
- **Wenn** `mi` nur die Notiz auf „keine“ (`null`) setzt
- **Dann** hat „In Arbeit“ keine Notiz mehr, WIP-Grenze 3, Farbe `green`, Eigentümer `human` und Trenner an bleiben

**Szenario: Ungültige Werte**
- **Gegeben** „In Arbeit“ mit WIP-Grenze 3
- **Wenn** `mi` die WIP-Grenze 0 oder 10000, eine Notiz aus 201 Zeichen oder die Farbe `Green` setzen will
- **Dann** antwortet die API 400 mit dem Grund des Felds, und „In Arbeit“ hat weiter WIP-Grenze 3

**Szenario: Kein Recht**
- **Gegeben** „In Arbeit“ ohne Einstellungen
- **Wenn** `tk` (bearbeiten) mit Sitzung oder mit seinem Key eine WIP-Grenze setzen will
- **Dann** antwortet die API 403 `recht.fehlt`, und „In Arbeit“ hat keine Grenze

**Szenario: Key als eigene Person** (F0122, ADR-0101, R00147)
- **Gegeben** „In Arbeit“ ohne Einstellungen
- **Wenn** der Key von `mi` ohne Agentenkopf WIP-Grenze 4 setzt und danach derselbe Key mit dem Kopf eines Agenten WIP-Grenze 7
- **Dann** antwortet die API zuerst 200 und das Ereignis nennt `mi`, dann 403 `agent.einstellung-gesperrt`, und „In Arbeit“ hat WIP-Grenze 4

**Szenario: Kopie und Entfernen**
- **Gegeben** „In Arbeit“ mit den fünf Werten und „Blockiert“ leer mit Farbe `red`
- **Wenn** `mi` „Entwicklung“ dupliziert und danach „Blockiert“ entfernt
- **Dann** trägt die Kopie an „In Arbeit“ dieselben fünf Werte, und „Blockiert“ ist entfernt (204)

### US-2

**Einstellungen auf der Seite „Einrichten · Spalten“ setzen** (F0121)

Als Administratorin eines Boards möchte ich die fünf Einstellungen jeder Spalte auf der Seite „Einrichten · Spalten“ sehen und ändern, damit ich das Board ohne API einrichten kann und sofort sehe, was gilt.

**Szenario: Werte setzen und behalten**
- **Gegeben** „In Arbeit“ ohne Einstellungen und `mi` auf „Einrichten · Spalten“
- **Wenn** sie bei „In Arbeit“ WIP-Grenze 3, Notiz „nur Fertiges“, Farbe „Grün“, Eigentümer „human“ und Datums-Trenner setzt
- **Dann** zeigt die Seite nach der Antwort und nach dem Neuladen genau diese Werte

**Szenario: Grenze vor dem Senden**
- **Gegeben** `mi` auf „Einrichten · Spalten“
- **Wenn** sie bei „In Arbeit“ WIP-Grenze 10000 oder eine Notiz aus 201 Emoji eingibt
- **Dann** nennt die Seite den Fehler am Feld, und keine Anfrage geht hinaus

**Szenario: Zweites Fenster**
- **Gegeben** `mi` hat „Einrichten · Spalten“ in zwei Fenstern offen und tippt im zweiten eine Notiz an „Erledigt“, ohne zu senden
- **Wenn** sie im ersten Fenster die Farbe von „In Arbeit“ auf „Grün“ setzt
- **Dann** zeigt das zweite Fenster „Grün“ an „In Arbeit“ ohne Neuladen, und die begonnene Notiz an „Erledigt“ steht noch da

**Szenario: Spalte inzwischen entfernt**
- **Gegeben** `mi` hat „Einrichten · Spalten“ offen, und eine andere Administratorin hat „Blockiert“ entfernt
- **Wenn** `mi` an „Blockiert“ eine Farbe setzt
- **Dann** sagt die Seite, dass die Spalte entfernt ist, und zeigt die Spalten ohne „Blockiert“

## Funktionale Anforderungen
- Jede Spalte hat fünf Einstellungen: WIP-Grenze (ganze Zahl 1–9999 oder keine), Notiz (eine Zeile, 1–200 Codepunkte, oder keine), Hintergrundfarbe (einer der 16 Palettennamen oder keine), Eigentümer (`human` oder keiner), Datums-Trenner (an oder aus, Vorgabe aus).
- Eine Handlung ändert nur die gesendeten Einstellungen; ein nicht gesendetes Feld bleibt, „keine“ (`null`) setzt zurück; Datums-Trenner kennt kein „keine“.
- Eine WIP-Grenze unter der heutigen Kartenzahl der Spalte ist erlaubt (PO #76 (4)).
- Setzen dürfen nur Administratoren des Boards und der Superadmin, mit Sitzung oder mit ihrem Key als eigene Person, nie ein Agent (ADR-0101); lesen darf jeder, der das Board sieht.
- Das Lesen des Boards trägt die Einstellungen jeder Spalte mit, immer vorhanden.
- Je geänderter Handlung genau ein Ereignis „Spalte eingestellt“ mit den geänderten Feldern (alt, neu); die Notiz erscheint darin nur als Marke, nie im Wortlaut.
- Eine Kopie des Boards trägt die Einstellungen an der entsprechenden Spalte; Einstellungen halten eine Spalte nie vom Entfernen ab.
- Offene Sichten des Boards und die Seite „Einrichten · Spalten“ zeigen eine Änderung ohne Neuladen.

## Nicht-funktionale Anforderungen
- Performance: das Lesen eines Boards bleibt eine Datenbankabfrage mit höchstens Spalten × (Seite + 1) Zeilen (Bestandstests); die Bytes der Lesung bei 50 Spalten mit 200-Codepunkte-Notizen werden beobachtet und berichtet, nicht im Gate geprüft.
- Sicherheit: Körper höchstens 4096 Byte, geprüft vor dem Puffern; Notiz in Oberfläche und Board nur als Text; Werte in Protokoll und Weckruf nie im Wortlaut (Feldnamen und Id); ein Agent ändert die Werte nie (Wirkung Board-Administrator, ADR-0101).
- Benutzerfreundlichkeit: jede der 16 Farben hält in hell und dunkel 4,5:1 zum Text des Spaltenkopfs; Seite bei 360 px ohne waagrechtes Scrollen, Ziele ≥ 44 px, vollständig per Tastatur.
- Endpunkte-Beschreibung: Kurzform ≤ 24 576 B, Vollform ≤ 49 152 B, vorher/nachher gemessen, nie angehoben.

## Akzeptanzkriterien

Vorgeschlagene Testebene je Kriterium in Klammern; die endgültige Ebene nennt der entwickler im Bericht. Kriterien laufen gegen den Interactor (Integration gegen SQL Server, Uhr und Verteiler ersetzt) bzw. über den API-Treiber; Browser nur für die Seite und Browser-Eigenes. Spalten einrichten ist kein Hot Path.

### Spalteneinstellungen über die API setzen und lesen (F0120)

Fertig-Kriterium (wörtlich): Gegeben „Entwicklung“ mit „Zu erledigen“, „In Arbeit“ (3 Karten), „Erledigt“ und der leeren Spalte „Blockiert“, wenn Administratorin `mi` mit Sitzung an „In Arbeit“ WIP-Grenze 3, Notiz „nur Fertiges“, Farbe `green`, Eigentümer `human` und Datums-Trenner an setzt, dann antwortet die API 200 mit genau diesen fünf Werten, das Boardlesen nennt sie an „In Arbeit“ und die Vorgabe (keine Grenze, keine Notiz, keine Farbe, kein Eigentümer, Trenner aus) an den anderen Spalten, es entsteht genau ein Ereignis „Spalte eingestellt“ ohne den Notiztext und nach dem Commit ein Weckruf; ein zweites Setzen nur der Notiz auf `null` lässt die übrigen vier Werte stehen, dasselbe Setzen noch einmal schreibt nichts; eine Kopie von „Entwicklung“ trägt die fünf Werte an „In Arbeit“; „Blockiert“ mit Farbe `red` lässt sich entfernen (204); WIP 0 oder 10000, eine Notiz aus 201 Codepunkten, Farbe `Green`, `tk` (bearbeiten), der Key von `mi` mit Agentenkopf und ein Körper von 4097 Byte werden mit 400, 400, 400, 403 `recht.fehlt`, 403 `agent.einstellung-gesperrt` und 413 abgewiesen, und keine Abweisung schreibt eine Zeile.

- [x] **Erster Test** (Integration, aus A00158): Gegeben „In Arbeit“ mit 3 Karten, wenn `mi` `{"wipGrenze":3,"notiz":"nur Fertiges","farbe":"green","eigentuemer":"human","datumstrenner":true}` setzt, dann antwortet die API 200 mit genau diesen Werten, das Board nennt sie an „In Arbeit“ und die Vorgabe `null, null, null, null, false` an „Zu erledigen“, „Erledigt“, „Blockiert“, es gibt genau ein Ereignis „Spalte eingestellt“ mit `wipGrenze [null,3]`, `farbe [null,"green"]`, `eigentuemer [null,"human"]`, `datumstrenner [false,true]` und `notiz: true` (die Zeichenkette „nur Fertiges“ steht nicht darin), und nach dem Commit genau einen Weckruf.
- [x] Gegeben „In Arbeit“ mit den fünf Werten, wenn `mi` `{"notiz":null}` setzt, dann hat sie keine Notiz, und WIP-Grenze 3, `green`, `human`, Trenner an bleiben; wenn sie `{"farbe":"teal"}` setzt, bleibt die Notiz unberührt. (Integration)
- [x] Gegeben „In Arbeit“ mit WIP-Grenze 3, wenn `mi` noch einmal `{"wipGrenze":3}` setzt, dann 200, kein Ereignis, kein Weckruf, und die Zeit der letzten Änderung der Spalte bleibt gleich. (Integration)
- [x] Gegeben „In Arbeit“ mit 3 Karten, wenn `mi` WIP-Grenze 2 setzt, dann 200 (Grenze unter der Kartenzahl erlaubt, kein 409). (Integration)
- [x] Gegeben die WIP-Grenze 0, 1, 9999, 10000, `3.0`, `"3"`, `true`, `-1`, dann 400 `spalte.wip-ungueltig`, 200, 200, 400, 400, 400, 400, 400; Rechenbeispiel der Spanne: 9999 − 1 + 1 = 9999 gültige Werte, die Ränder 1 und 9999 gelten, 0 und 10000 nicht. (Unit für die Regel, die Ränder über den API-Treiber)
- [x] Gegeben eine Notiz aus 200 Emoji, dann 200; aus 201 Emoji 400 `spalte.notiz-zu-lang`; nur Leerzeichen 400 `spalte.notiz-leer`; mit Zeilenumbruch oder Bidi-Steuerzeichen 400 `spalte.notiz-ungueltig`; „ nur Fertiges “ wird als „nur Fertiges“ gespeichert. (Unit für die Regel, ein Fall je Grund über den API-Treiber)
- [x] Gegeben jeder der 16 Palettennamen, dann 200; `Green`, `#00aa00` und ein 17. Name 400 `spalte.farbe-ungueltig`; Eigentümer `Human` 400 `spalte.eigentuemer-ungueltig`; Datums-Trenner `null`, `"true"` oder `1` 400 `spalte.datumstrenner-ungueltig`. (Unit, Abtastung über die 16 Namen gegen die Menge der Datenbank)
- [x] Gegeben ein leerer Körper `{}`, ein unbekanntes Feld `wip` oder ein doppeltes Feld `farbe`, dann 400 `anfrage.ungueltig`, nichts geschrieben. (API-Treiber)
- [x] **Wettlauf** (Integration, Haken zwischen Lesen und Schreiben): Gegeben „In Arbeit“ ohne Grenze, wenn zwei Sitzungen gleichzeitig 3 und 5 setzen, dann nennen die beiden Ereignisse `[null,3]` und `[3,5]` (oder `[null,5]` und `[5,3]`), nie zweimal `null` als alten Wert; setzen sie verschiedene Felder (Farbe und Notiz), dann stehen beide Werte, in beiden Reihenfolgen. Der Mutant „Lesen ohne Sperre“ macht die Probe rot.
- [x] Gegeben `tk` (bearbeiten), `jb` (eingeladen), ein Benutzer ohne Recht, eine Spalten-Id eines anderen Boards, eine unbekannte und eine entfernte Id und die Id „abc“, wenn sie eine WIP-Grenze setzen, dann 403 `recht.fehlt`, 403 `recht.fehlt`, 404 `board.nicht-gefunden`, 404 `spalte.nicht-gefunden` (byte-gleich für fremd, unbekannt und entfernt), 400 `spalte.ungueltig`; die Zeilenzahl aller Tabellen ist vorher und nachher gleich, kein Weckruf. (API-Treiber)
- [x] **Key als eigene Person** (F0122, ADR-0101, R00147): Gegeben der Key von `mi` ohne Agentenkopf, wenn er an „In Arbeit“ WIP-Grenze 4 setzt, dann 200, das Board nennt an „In Arbeit“ WIP-Grenze 4, und das Ereignis „Spalte eingestellt“ nennt `mi`; der Key von `tk` (bearbeiten) bekommt 403 `recht.fehlt`, der Key von `xa` (sieht das Board nicht) 404 `board.nicht-gefunden` byte-gleich zur Antwort an den Key von `tk` auf den unbekannten Slug `gibt-es-nicht`; sendet der Key von `mi` den Kopf eines Agenten, dann 403 `agent.einstellung-gesperrt` byte-gleich für „Entwicklung“, den unbekannten Slug und die Id „abc“, mit gültigem, kaputtem und fehlendem Körper; keine Abweisung schreibt eine Zeile, kein Weckruf. (API-Treiber; die Sperre über alle Einstellungswege prüft die Abtastung aus R00147)
- [x] Gegeben der Superadmin ohne eigenes Recht, wenn er die Farbe setzt, dann 200. (API-Treiber)
- [x] Gegeben ein Körper von 4096 Byte (gültig, mit Leerraum aufgefüllt) per Content-Length und per chunked, dann 200 und der Wert gilt; von 4097 Byte auf beiden Wegen 413 `anfrage.zu-gross`, nichts geschrieben; ohne JSON-Inhaltstyp 415. (API-Treiber)
- [x] Gegeben `jb` (eingeladen) und der Key von `mi`, wenn sie das Board lesen, dann sehen sie die fünf Werte an „In Arbeit“; die Zahl der Datenbankabfragen beim Lesen des Boards bleibt 1, und die Bestandstests des Leseaufwands sind ohne Änderung grün. (Integration)
- [x] Gegeben „In Arbeit“ mit den fünf Werten, wenn `mi` „Entwicklung“ dupliziert, dann trägt „In Arbeit“ der Kopie dieselben fünf Werte; ändert sie dort die Farbe, bleibt die Vorlage `green`; eine Spalte der Vorlage ohne Einstellungen ist in der Kopie ohne. (Integration)
- [x] Gegeben eine neue Spalte der Spaltentabelle, die weder als kopiert noch als ersetzt benannt ist, dann ist der Wächter der Board-Teile rot; mit den fünf Einstellungen als kopiert grün. (Integration gegen die migrierte Testdatenbank)
- [x] Gegeben „Blockiert“ ohne Karten mit Notiz und Farbe `red`, wenn `mi` sie entfernt, dann 204; das Register der Spaltenverweise ist unverändert. (Integration)
- [x] Gegeben eine Notiz „Geheimprojekt X“, dann enthalten weder der Weckruf noch die Protokollzeile die Zeichenkette „Geheimprojekt“; der Weckruf trägt die Id der Spalte, die Protokollzeile nennt `felder=notiz`. (Integration)
- [x] Gegeben die Abtastungen der Zugangsgrenze und der Wirkung, dann führen sie den neuen Weg als „auch Key“ und „Board-Administrator“, ohne dass der Test geändert wird. (Integration)
- [x] Gegeben die Endpunkte-Beschreibung vor und nach dem Weg, dann liegt die Kurzform bei ≤ 24 576 Byte und die Vollform bei ≤ 49 152 Byte, beide Werte stehen im Bericht. (Integration) Gemessen im Lauf 76-entwickler-2: Kurzform 18 013 Byte (Grenze 24 576), Vollform 43 983 Byte (Grenze 49 152); Lesung bei 50 Spalten mit 200 Zeichen Notiz: ASCII 19 402 Byte, Emoji 129 402 Byte.

### Spalteneinstellungen auf der Seite „Einrichten · Spalten“ (F0121)

Fertig-Kriterium (wörtlich): Gegeben „Entwicklung“ mit „Zu erledigen“, „In Arbeit“, „Erledigt“, wenn Administratorin `mi` auf „Einrichten · Spalten“ bei „In Arbeit“ WIP-Grenze 3, Notiz „nur Fertiges“, Farbe „Grün“, Eigentümer „human“ und Datums-Trenner setzt, dann zeigt die Seite nach der Antwort und nach Neuladen genau diese Werte, und eine zweite offene Seite von `mi` zeigt sie ohne Neuladen, ohne einen dort begonnenen Entwurf zu verlieren; WIP 0 oder 10000 und eine Notiz aus 201 Zeichen (auch Emoji) meldet die Seite am Feld, ohne zu senden; die Farbwahl nennt jede der 16 Farben mit Namen, und jede Farbe hält hell und dunkel 4,5:1 zum Text; eine Notiz `<img src=x onerror=alert(1)>` erscheint als Text; ist die Spalte inzwischen entfernt, sagt die Seite es und lädt die Spalten neu; bei 360 px, hell und dunkel ist alles per Tastatur bedienbar mit Zielen ≥ 44 px.

- [x] Gegeben „In Arbeit“ mit den fünf Werten und „Erledigt“ ohne, wenn `mi` die Seite öffnet, dann zeigt „In Arbeit“ 3, „nur Fertiges“, „Grün“, Eigentümer „Mensch“ (Wert `human`), Trenner „An“ und „Erledigt“ keine Grenze, keine Notiz, Farbe „keine“, Eigentümer „–“, Trenner „Aus“ (Wortlaut Artboard D0008, PO #76). (Browser)
- [x] Gegeben `mi` ändert nur die Farbe von „In Arbeit“, dann geht genau eine Anfrage mit genau dem Feld Farbe hinaus; leert sie die Notiz, wird „keine Notiz“ gesendet; die Seite zeigt danach den Stand der Antwort. (Modultest, verzögert antwortender Fake)
- [x] Gegeben die Antwort 400 zur Notiz, dann steht die Meldung in Worten am Notizfeld und der eingegebene Text bleibt; bei 403 wird die Seite zur Meldung „kein Recht“ mit Weg zurück zum Board; bei 404 sagt die Seite „Spalte inzwischen entfernt“ und zeigt die Spalten neu. (Modultest, verzögert antwortender Fake)
- [x] Gegeben die Werte 0, 1, 9999, 10000 für die WIP-Grenze und 200 bzw. 201 Emoji für die Notiz, dann urteilen Seite und Server gleich (ungültig, gültig, gültig, ungültig bzw. gültig, ungültig; gültig ist 1–9999, 0 und 10000 nicht, PO #76); ein ungültiger Wert wird nicht gesendet. (Modultest mit Abtastung gegen den Server)
- [x] Gegeben `mi` auf „Einrichten · Spalten“ mit den vier Spalten von „Entwicklung“ (leer und gesetzt), dann steht an jeder Spalte unter „WIP-Grenze“ der Hinweis „So viele Karten sollen höchstens in der Spalte liegen. Leer = keine Grenze.“, unter „Eigentümer“ „Mensch: Agenten nehmen keine Karten aus dieser Spalte. – = kein Eigentümer.“ und unter „Datums-Trenner“ „An: zwischen den Karten stehen Heute, Gestern oder das Datum.“; jedes der drei Felder nennt seinen Hinweis als zugängliche Beschreibung (`aria-describedby`, Beschreibungstext gleich dem Hinweis), der Hinweis steht in der Schrift des Feldhinweises; bei 360 px bricht jeder Hinweis um, ohne waagrechtes Scrollen und ohne abgeschnittenen Text. Abtastung über alle Spalten × drei Felder (4 × 3 = 12 Paare), Gegenprobe am heutigen Stand: der Satz „So viele Karten sollen höchstens“ fehlt. (Browser; PO #76 Artboard-Freigabe (1)–(3))
- [x] Gegeben die Antwort 400 `spalte.datumstrenner-ungueltig`, dann steht am Feld „Datums-Trenner“ die Meldung „Schalte den Datums-Trenner ein oder aus.“ (Singular wie die Beschriftung), und die Pluralform „Schalte die Datums-Trenner ein oder aus.“ steht nirgends auf der Seite. (Modultest, verzögert antwortender Fake; PO #76 Artboard-Freigabe (4))
- [x] Gegeben die Farbwahl, dann nennt sie genau die 16 Farben mit deutschem Namen und Farbfeld; je Thema hält jede der 16 Flächen 4,5:1 zum Text und zur gedämpften Schrift des Spaltenkopfs (32 Paare je Textfarbe). (Test über die Tokens)
- [x] Gegeben `mi` in zwei Fenstern mit einem nicht gesendeten Notiz-Entwurf an „Erledigt“ im zweiten, wenn sie im ersten die Farbe von „In Arbeit“ setzt, dann zeigt das zweite Fenster die Farbe ohne Neuladen, und der Entwurf bleibt; eine offene Board-Sicht von `tk` lädt die Spaltenstruktur genau einmal nach. (Browser)
- [x] Gegeben eine Notiz `<img src=x onerror=alert(1)>`, dann erscheint sie auf der Seite als Text, kein Skript läuft. (Browser)
- [x] Gegeben 360 px Breite und breit, hell und dunkel, dann ist die Seite ohne waagrechtes Scrollen bedienbar, alle fünf Felder je Spalte sind per Tastatur erreichbar und bedienbar, Ziele ≥ 44 px. (Browser)

## Betroffene Verzeichnisstruktur
Logik im Themenordner `Source/KanbanE.BL/Boards/Spalten/` (neben den vier Spaltenhandlungen aus R00117: Interactor, Wertregeln, Repository); Boardlesen in `Source/KanbanE.BL/Boards/Ansicht/`; Kopie in `Source/KanbanE.BL/Boardkopie/`; Migration unter `Source/KanbanE.BL/Migrationen/`; Web-Adapter `Source/KanbanE.Web/Boards/Spaltenendpunkt.cs` und `Boardsichtantwort.cs`; Seite `Source/KanbanE.Web/wwwroot/board-spalten.js` mit Tokens in `kd-tokens.css`; Tests spiegeln die Themenordner in `KanbanE.BL.Tests`, `KanbanE.BL.IntegrationTests`, dem Akzeptanztest-Projekt und den Browser-Tests.

## Technische Überlegungen

### Ablauf
1. **Setzen ist eine Transaktion** (ADR-0103 Entscheidungen 2, 4, 6)
   - 1.1 Abweisungsfolge: 401 → Agent 403 `agent.einstellung-gesperrt` (vor Pfad, Körper und Board; der Key als eigene Person geht weiter, ADR-0101) → Pfad 400 `spalte.ungueltig` → Board 404 → Recht 403 → 415 → 413 (4096 Byte, vor dem Puffern) → Körper 400 `anfrage.ungueltig` → Werte 400 `spalte.…` in der Reihenfolge `wipGrenze`, `notiz`, `farbe`, `eigentuemer`, `datumstrenner` → Spalte 404 `spalte.nicht-gefunden`
   - 1.2 Boardzeile `UPDLOCK, ROWLOCK` (im vorhandenen Zugang) → Spaltenzeile `UPDLOCK, ROWLOCK` lesen → nichts geändert: 200 ohne Schreiben → `UPDATE` nur der gesendeten Spalten → Ereignis `spalte.eingestellt` → Commit → Weckruf
2. **Lesen**: die fünf Spalten in derselben Abfrage des Boardlesens wie Name und Zahl
3. **Kopie**: dieselbe `INSERT … SELECT`-Anweisung der Spalten nimmt die fünf Werte mit
4. **Seite**: Felder je Spalte aus dem Boardlesen; Senden nur geänderter Felder; Antwortstand übernehmen; Weckruf `spalte.eingestellt` lädt die Spaltenstruktur (Entwurf bleibt)

### Grobentwurf

**Wichtige Einstiegsstellen:** Weg `PATCH /api/boards/{slug}/spalten/{id}/einstellungen` (Wirkung `BoardAdministrator`, auch Key, F0122); `GET /api/boards/{slug}` (Feld `einstellungen` je Spalte); Migration `0050` nach heutigem Stand (höchste auf `main` und allen `karte/*` ist `0048`, `0049` ist für #39 geplant — beim Bau erneut prüfen); Seite „Einrichten · Spalten“; Strom-Weckruf `spalte.eingestellt`.

**Vorplanung** (Bubbles der WBS, B1525–B1539 — welche es am Ende werden, entscheidet der entwickler):
- F0120: Migration fünf Spalten (B1525) · JSON-Körper → Änderung je Feld fehlt/`null`/Wert (B1526) · Änderung → geprüfte Änderung oder Grund (B1527) · Spaltenzeile sperren, nur gesendete Felder schreiben (B1528) · `SpalteEinstellen` mit Ereignis und Wettlauf (B1529) · Endpunkt mit Beschreibung und Grenzprobe (B1530) · Boardlesen mit `einstellungen` (B1531) · Kopie und Entfernen (B1532) · Weckruf und Protokoll ohne Werte (B1533)
- F0121: Felder je Spalte zeigen (B1534) · nur Geändertes senden, Antwort übernehmen (B1535) · Grenzen gleich dem Server (B1536) · Farbwahl mit Kontrastprobe (B1537) · Nachladen bei Weckruf (B1538) · Darstellung, Tastatur, Fremdtext (B1539)

Klassen nach A00158 (nur öffentliche Form):
- `SpalteEinstellen` (Interactor) — `Ergebnis Einstelle(Spaltenzugang zugang, SpalteId id, Spalteneinstellungsaenderung aenderung)` mit den Fällen `Eingestellt`, `Unveraendert`, `WipAbgewiesen`, `NotizAbgewiesen`, `FarbeAbgewiesen`, `EigentuemerAbgewiesen`, `DatumstrennerAbgewiesen`, `SpalteUnbekannt` (Zugangsfälle aus dem vorhandenen Zugang).
- `Spalteneinstellungsaenderung` (DTO, immutable) — je Feld „fehlt“, „keine“ oder Wert.
- `Spalteneinstellung` (DTO, immutable) — der ganze Stand der fünf Werte.
- Wertregel (Operation, pur) — prüft die Änderung in fester Reihenfolge.
- `SpaltenRepository` (Ressourcenzugriff, vorhanden) — neu: Spaltenzeile gesperrt lesen, gesendete Felder schreiben.

Artboard: `Dokumentation/Wireframes/D0008.dc.html`, Abschnitt `#spalten` — gilt für die Zeile je Spalte (Felder, Zustände leer, gesetzt, Fehler, sendet, 403, 404, live, 360 px, hell und dunkel); die Einstellungsfelder fehlen dort heute und werden vom gestalter vor F0121 gezeichnet.

### Änderungen an bestehenden Klassen
- `BoardleseRepository.LiesSpaltenMitErsterSeite` und `Boardsichtantwort` (Feld `einstellungen`), `Boardteile` und `BoardRepository.KopiereAktiveSpalten` (fünf Spalten kopiert), `Strommeldung.ZusatzfelderJeArt` (`spalte.eingestellt`), `strom.js` bzw. Board-Sicht (Nachladen der Struktur auch bei `spalte.eingestellt`; der Bestandstest „kein anderer Weckruf lädt nach“ aus ADR-0078 Entscheidung 6 wird angepasst), `board-spalten.js`, Endpunkte-Beschreibung.

## Tests
Nach Skill `test-pyramide`: Unit für Körperleser und Wertregeln (Spannen und Abtastung der 16 Namen); Integration gegen SQL Server für Migration, Repository, Interactor mit Wettlauf und Mutanten, Boardlesen, Kopie, Entfernen, Weckruf; Akzeptanz über den API-Treiber für Abweisungsfolge, Körpergrenze und Abtastungen; Browser nur für die Seite (Darstellung, Tastatur, zweites Fenster, Fremdtext); Modultests mit verzögert antwortendem Fake für Senden und Fehlerpfade.

## Abhängigkeiten
- Abhängig von: I0075 Spalten anlegen, umbenennen, ordnen und entfernen (grün, R00117: `Spaltenzugang`, `SpaltenRepository`, Seite „Einrichten · Spalten“); I0084 Board duplizieren (grün, R00105: `Boardteile`, Wächter); innerhalb: F0121 braucht F0120.
- Vor dem Bau von F0121: Artboard D0008 `#spalten-einstellungen-*` mit den Einstellungsfeldern — gezeichnet (f521dd21), freigegeben mit Änderung (PO #76, 077d3919): drei Hinweistexte und die Singular-Meldung gelten ohne neue Zeichnung, der Bau setzt sie um und zieht den Artboard-Text nach.
- Nach dem Bau: security-reviewer (Label `sicherheit`), ohne Angriffsmatrix vor dem Bau (ADR-0103).
- Blockiert: I0044 WIP-Grenze für Agenten, I0045 Spalten mit Eigentümer Mensch, I0059 Spaltenkopf und Datums-Trenner zeigen (alle „Braucht I0076“). F0122 Key als eigene Person braucht I0046 (R00147, auf `main`) und ist mit #76 gebaut.

## Offene Fragen
- Alle sechs Fragen des architekt sind entschieden (PO #76, `AI-Team/po-entscheidungen.md`, Zeilen „#76 I0076“): DoD-Zeile 409 entfällt, Lesart „Board zeigt sie“, Notiz 1–200 Codepunkte, WIP 1–9999 auch unter der Kartenzahl, Key erst nach ADR-0101, Farbe nur Palette.
- Glossar: „WIP-Grenze“, „Eigentümer (Spalte)“ und „Datums-Trenner“ als eigene Einträge? Vorschlag an den fachspezialisten; die Anforderung hält den Bau nicht auf.

## Manuelle Vorbereitungstätigkeiten
- keine

## Manuelle Nachbereitungstätigkeiten
- keine

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute trägt eine Spalte nur Name und Stelle; die Vision verlangt aber, dass Agenten an WIP-Grenzen und Menschen-Spalten gebunden sind, und ohne gespeicherte Grenze und gespeicherten Eigentümer haben I0044 und I0045 nichts, wogegen sie prüfen könnten. Wenn die fünf Werte als Eigenschaften der Spaltenzeile gespeichert und mit dem Board gelesen werden, dann lesen Weboberfläche, Agenten und die späteren Regeln dieselbe Zeile, die die Karten-Schreiber ohnehin sperren — die Regel kann so ohne zweite Abfrage und ohne Wettlauf greifen. Weil nur Administratoren (mit Sitzung oder eigenem Key) setzen dürfen und die Wirkung Board-Administrator Agenten ausschließt, kann kein Agent seine eigene Grenze aufheben, und I0044 behält seinen Wert. Gerade diese Änderung ist der Hebel, weil sie die Daten liefert, auf denen drei Folge-Interactions aufbauen, ohne deren Verhalten vorwegzunehmen; das Zeichnen (I0059) und Durchsetzen (I0044, I0045) bleibt dort, wo es geprüft wird.

## Missing-Docs
- Ob ein `UPDATE` mit wechselnder Menge gesendeter Spalten ohne dynamisch zusammengesetztes SQL am klarsten als feste Anweisung mit Schaltern (`CASE WHEN @setzeX = 1`) oder als je Feld vorbereitete Anweisung zu bauen ist, belegt der Bestand nicht (unklare Bubble B1528).
- Die Mischregel von `--kd-spalte-anteil` mit `--kd-surface` für eine ganze Fläche ist bisher nicht gebraucht und nicht dokumentiert (unklare Bubble B1537).

## Notizen

**Verworfene Alternativen** (ADR-0103):
- eigene 1:1-Tabelle der Einstellungen — wäre ein Verweis auf die Spalte, eine Spalte mit Notiz wäre nicht mehr entfernbar (409), zweite Zeile zu sperren;
- JSON-Dokument in der Spaltentabelle — die Datenbank prüft weder Grenzen noch Farbmenge, I0044/I0045 müssten JSON in der Sperre lesen;
- ein Weg je Feld oder ein `PUT` mit Version — fünf Wege und fünf Ereignisarten für eine Zeile bzw. unnötige 409 bei unabhängigen Feldern;
- freie Hex-Farbe — bräuchte eine Kontrastprobe auf dem Server und eine eigene Senke für `style`.

**Eine oder zwei Anforderungen:** eine für F0120 und F0121 — beide tragen dasselbe Fertig-Kriterium von I0076 („liest die API zurück, und das Board zeigt sie“); Entwicklertest und Abnahme hängen am Requirement der Interaction (Vorbild R00117 für F0078–F0081). F0122 bekommt keine Klammer hier: es ist bis zur Antwort auf ADR-0101 nicht herstellbar und bekommt eine eigene Anforderung, wenn I0046 grün ist.

Umfang (Zählung aus der WBS, Untergrenze je Bubble 2): F0120 9 Bubbles (6 mit Aufwand `2`, 3 mit `2-4`), F0121 6 Bubbles (4 mit `2`, 2 mit `2-4`) — 15 Bubbles, Rest 20 h klar + 10–20 h unklar (Richtwerte, ungemessen); F0122 nur bis Feature geplant, nicht enthalten.

**Nachtrag #76 (2026-12-15, Director-Entscheidung):** ADR-0101 und R00147 (#46) stehen auf `main`; F0122 ist mit #76 gebaut, und die Stellen zum Key sind nachgezogen (Szenario „Key als eigene Person“, Kriterium „Key als eigene Person“, Abweisungsfolge, Zugangsgrenze „auch Key“). Das frühere Kriterium „Key → 403 `anmeldung.sitzung-erforderlich`“ ist überholt. Das Fertig-Kriterium von F0120 ist in der WBS und hier nach ADR-0101 gefasst (Key mit Agentenkopf → 403 `agent.einstellung-gesperrt`), und F0122 trägt die Klammer R00149. Die Absätze „Eine oder zwei Anforderungen“ und „Umfang“ beschreiben den Stand der Planung vor F0122.
