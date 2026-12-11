---
id: R00117
status: Neu
datum: 2026-12-11
---

# R00117: Spalten einrichten — anlegen, umbenennen, ordnen und entfernen

## Beschreibung

Ein Administrator eines Boards (oder der Superadmin) richtet die Spalten seines Boards selbst ein: er legt Spalten an, benennt sie um, ordnet sie und entfernt leere. Eine Spalte behält dabei ihre Identität — was früher nach „Prüfung“ wechselte, zählt nach dem Umbenennen zu „Review“. Eine Spalte mit Karten lässt sich nicht entfernen, keine Karte verliert ihren Ort, und jede offene Sicht des Boards zeigt die neue Struktur ohne Neuladen.

Zahlt ein auf: [Vision](R00000-vision.md) — das Board bildet den eigenen Ablauf ab (Spalten frei einrichtbar), Leitplanke 6 (nichts geht verloren, Historie vollständig), Leitplanke 4 (Berichte über frühere Zeiträume bleiben richtig), Leitplanke 12 (Rechte an einer Stelle).

Nicht Umfang (ADR-0078): Spalten ziehen; Spalteneinstellungen wie WIP-Grenze, Farbe, Eigentümer (I0076); „Erledigt heißt“ (I0080); Menüeinträge „Spalte nach links/rechts“ und „Spalten einrichten“ im Spaltenmenü (I0243); Spalten mit API-Key einrichten (I0046 entscheidet später); entfernte Spalten zurückholen.

### Domänenbezug
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Spalte](../Dokumentation/Domaenenwissen/D00003-spalte.md)
- [Abschlussspalte](../Dokumentation/Domaenenwissen/D00004-abschlussspalte.md)
- [Karte](../Dokumentation/Domaenenwissen/D00007-karte.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Administrator eines Boards](../Dokumentation/Domaenenwissen/D00009-administrator-eines-boards.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Spaltenwechsel](../Dokumentation/Domaenenwissen/D00045-spaltenwechsel.md)

Die Handlungen heißen nach der Sprachregel PO #62 „ordnen“ (Spalten), nicht „sortieren“. Der Begriff „entfernt (Spalte)“ fehlt im Glossar (weich entfernt, Historie bleibt; abzugrenzen von „archiviert“) — Eintrag durch den fachspezialisten.

## User Stories

Personen und Daten: Board `entwicklung` „Entwicklung“ mit den Spalten „Zu erledigen“, „Prüfung“, „Erledigt“; 2 Karten liegen in „Prüfung“, und es gibt 2 Spaltenwechsel nach „Prüfung“; `mi` Mira Imhof (Administratorin von „Entwicklung“), `tk` Tom Kraus (bearbeiten), `jb` Jonas Bauer (eingeladen), `ab` Anna Berg (kein Recht), dazu der Superadmin ohne eigenes Recht auf dem Board. `mi` hat außerdem einen API-Key.

### US-1

**Anlegen und umbenennen, ohne die Geschichte zu verlieren** (F0078)

Als Administratorin eines Boards möchte ich Spalten anlegen und umbenennen, damit das Board meinen Ablauf mit meinen Wörtern abbildet, ohne dass frühere Wechsel und Auswertungen ihren Bezug verlieren.

**Szenario: Umbenennen behält die Identität**
- **Gegeben** „Prüfung“ mit 2 Karten und 2 Spaltenwechseln nach „Prüfung“
- **Wenn** `mi` mit ihrer Sitzung „Prüfung“ in „Review“ umbenennt
- **Dann** antwortet die API 200, die Spalte heißt auf dem Board „Review“ und hat dieselbe Id wie vorher
- **Und** beide Spaltenwechsel nennen beim Lesen „Review“, die 2 Karten liegen weiter darin, und es gibt genau ein Ereignis „Spalte umbenannt“ (alt „Prüfung“, neu „Review“)

**Szenario: Anlegen am Ende**
- **Gegeben** „Zu erledigen“, „Review“, „Erledigt“
- **Wenn** `mi` die Spalte „Blockiert“ anlegt
- **Dann** antwortet die API 201, „Blockiert“ steht an vierter Stelle und ist damit die Abschlussspalte

**Szenario: Name schon vergeben**
- **Gegeben** „Zu erledigen“, „Review“, „Erledigt“, „Blockiert“
- **Wenn** `mi` eine Spalte „review“ anlegt oder „Blockiert“ in „REVIEW“ umbenennt
- **Dann** antwortet die API 409 `spalte.name-vergeben`, und nichts ändert sich

**Szenario: Obergrenze**
- **Gegeben** ein Board mit 50 aktiven Spalten
- **Wenn** `mi` eine 51. anlegt
- **Dann** antwortet die API 409 `spalte.zu-viele`, und nichts ändert sich

**Szenario: kein Recht**
- **Gegeben** „Entwicklung“
- **Wenn** `tk` eine Spalte anlegt, `mi` mit ihrem API-Key umbenennt oder `ab` umbenennt
- **Dann** antwortet die API 403 `recht.fehlt`, 403 `anmeldung.sitzung-erforderlich` bzw. 404 `board.nicht-gefunden`, und keine Zeile wird geschrieben

### US-2

**Ordnen** (F0079)

Als Administratorin eines Boards möchte ich Spalten in eine neue Reihenfolge bringen, damit das Board den Ablauf von links nach rechts zeigt.

**Szenario: an eine Stelle und ans Ende**
- **Gegeben** „Zu erledigen“, „Review“, „Erledigt“, „Blockiert“
- **Wenn** `mi` „Blockiert“ an Stelle 0 ordnet und danach „Zu erledigen“ an Stelle 9
- **Dann** lautet die Folge auf dem Board „Blockiert“, „Review“, „Erledigt“, „Zu erledigen“
- **Und** je Ordnen gibt es genau ein Ereignis „Spalten geordnet“ mit der Folge vorher und nachher

Rechenweg: Die Stelle zählt die Spalten ohne die bewegte, beginnend bei 0. Ohne „Blockiert“ bleibt [Zu erledigen, Review, Erledigt]; Stelle 0 ergibt [Blockiert, Zu erledigen, Review, Erledigt]. Ohne „Zu erledigen“ bleibt [Blockiert, Review, Erledigt] mit 3 Spalten; Stelle 9 > 3 heißt „ans Ende“.

**Szenario: neue Spalte vor „Erledigt“**
- **Gegeben** „Zu erledigen“, „Review“, „Erledigt“
- **Wenn** `mi` „QA“ an Stelle 2 anlegt
- **Dann** lautet die Folge „Zu erledigen“, „Review“, „QA“, „Erledigt“, und „Erledigt“ bleibt die Abschlussspalte

**Szenario: ungültige Stelle**
- **Gegeben** „Zu erledigen“, „Review“, „Erledigt“
- **Wenn** `mi` „Review“ an Stelle −1 ordnet
- **Dann** antwortet die API 400 `spalte.index-ungueltig`, und die Folge bleibt

### US-3

**Leere Spalten entfernen** (F0080)

Als Administratorin eines Boards möchte ich Spalten entfernen, die niemand mehr braucht, damit das Board übersichtlich bleibt — ohne dass dabei eine Karte ihren Ort verliert.

**Szenario: Spalte mit Karten**
- **Gegeben** „Review“ mit 2 Karten
- **Wenn** `mi` „Review“ entfernen will
- **Dann** antwortet die API 409 `spalte.nicht-leer` mit `karten: 2`, und nichts ändert sich

**Szenario: leere Spalte**
- **Gegeben** „Zu erledigen“, „Review“, „Erledigt“, „Blockiert“ ohne Karten in „Blockiert“
- **Wenn** `mi` „Blockiert“ entfernt
- **Dann** antwortet die API 204, „Blockiert“ fehlt auf dem Board, „Erledigt“ ist wieder die Abschlussspalte
- **Und** ein zweites Entfernen derselben Spalte antwortet 404 `spalte.nicht-gefunden`

**Szenario: letzte Spalte**
- **Gegeben** ein Board mit nur der leeren Spalte „Offen“
- **Wenn** `mi` „Offen“ entfernen will
- **Dann** antwortet die API 409 `spalte.letzte`

**Szenario: gleichzeitig eine Karte hinein**
- **Gegeben** die leere Spalte „Blockiert“
- **Wenn** `mi` „Blockiert“ entfernt und im selben Moment `tk` eine Karte nach „Blockiert“ bewegt (oder dort anlegt, eine Teilaufgabe dorthin ausgliedert oder „als neue Aufgabe“ dorthin übernimmt)
- **Dann** gelingt genau eine der beiden Handlungen, die andere wird abgewiesen, und keine Karte liegt in einer entfernten Spalte

### US-4

**Spalten auf einer Seite einrichten** (F0081)

Als Administratorin eines Boards möchte ich alle Spalten auf einer Seite sehen und dort einrichten, damit ich die Struktur meines Boards an einem Ort pflege und alle, die das Board offen haben, sofort denselben Stand sehen.

**Szenario: Seite zeigt die Spalten**
- **Gegeben** „Zu erledigen“, „In Arbeit“, „Erledigt“ mit 3 Karten in „Erledigt“
- **Wenn** `mi` „Einrichten · Spalten“ öffnet
- **Dann** sieht sie die drei Spalten in dieser Reihenfolge mit der Zahl ihrer Karten und welche die Abschlussspalte ist

**Szenario: Ordnen per Tastatur, andere sehen es sofort**
- **Gegeben** `tk` hat „Entwicklung“ in einem zweiten Fenster offen
- **Wenn** `mi` „Zu erledigen“ per Tastatur eine Stelle nach unten ordnet
- **Dann** zeigen die Seite und die Board-Sicht von `tk` die Folge „In Arbeit“, „Zu erledigen“, „Erledigt“ ohne Neuladen

**Szenario: Entfernen einer Spalte mit Karten**
- **Gegeben** 3 Karten in „Erledigt“
- **Wenn** `mi` „Erledigt“ entfernen will und bestätigt
- **Dann** nennt die Seite „3 Karten“, und die Spalte bleibt

**Szenario: Abschlussspalte wechselt**
- **Gegeben** „Zu erledigen“, „In Arbeit“, „Erledigt“
- **Wenn** `mi` „Erledigt“ eine Stelle nach oben ordnen will
- **Dann** sagt die Seite vorher, dass danach „In Arbeit“ die Abschlussspalte ist

**Szenario: ohne Recht**
- **Gegeben** `tk` (bearbeiten)
- **Wenn** `tk` „Einrichten“ öffnet oder die Adresse der Seite direkt aufruft
- **Dann** sieht er keinen Zugang zu „Spalten“ bzw. die Meldung „kein Recht“ mit einem Weg zurück zum Board

## Funktionale Anforderungen
- Vier Handlungen, je eine an der API: anlegen (mit optionaler Stelle), umbenennen, ordnen (Stelle), entfernen. Die Stelle ist eine ganze Zahl ab 0; eine Stelle über der Zahl der übrigen Spalten heißt „ans Ende“, beim Anlegen auch das Fehlen der Stelle.
- Nur der Administrator des Boards und der Superadmin, nur mit Sitzung.
- Die Spalte behält ihre Id; Umbenennen, Ordnen und Entfernen ändern nur Name, Stelle bzw. „entfernt“.
- Name: eine Zeile, 1–100 Zeichen, unter den aktiven Spalten eines Boards eindeutig ohne Beachtung der Groß-/Kleinschreibung (Vergleich nach Unicode-Normalform NFC ohne Groß/Klein Zeichen für Zeichen; „ß“ und „SS“ bleiben verschieden).
- Höchstens 50, mindestens 1 aktive Spalte je Board.
- Entfernen nur ohne Karten (archivierte zählen mit) und ohne Verweis einer Einstellung; die Spalte bleibt für die Historie erhalten.
- Jede Handlung, die etwas ändert, ist genau ein Ereignis und ein Weckruf ohne Spaltennamen; eine Handlung ohne Änderung schreibt nichts.
- Offene Sichten des Boards laden bei jedem Spalten-Weckruf die Spaltenstruktur nach.

## Nicht-funktionale Anforderungen
- Performance: Ordnen, Anlegen, Entfernen und Boardlesen kosten bei 3 und bei 50 Spalten gleich viele Datenbankanweisungen (Mechanismus im Gate); Boardlesen bei 50 Spalten mit je 20 Karten im Median unter 1 s (Messung im Bericht, nicht im Gate; `rollen/planer/zeitkriterien.md`).
- Sicherheit: Reihenfolge der Abweisung 401 → 403 Sitzung (Key, vor Pfad und Board) → 400 Pfad → 404 Board → 403 Recht → 415 → 413 → 400 → 404 Spalte → 409; ein Key erfährt nichts über die Existenz von Board und Spalte; Spalte eines anderen Boards byte-gleich zu „unbekannt“; Körper höchstens 2 KiB vor dem Puffern; Namen nur als Text dargestellt; keine Abweisung schreibt eine Zeile. Angriffsmatrix des security-reviewer vor dem Bau von F0078.
- Benutzerfreundlichkeit: Seite bei 360 px ohne waagrechtes Scrollen, hell und dunkel mit Kontrast ≥ 4,5:1, Ordnen per Tastatur mit Ansage der neuen Stelle.

## Akzeptanzkriterien

Vorgeschlagene Testebene je Kriterium in Klammern; die endgültige Ebene nennt der entwickler im Bericht. Kriterien laufen gegen den Interactor (Integration gegen SQL Server, Uhr und Verteiler ersetzt) bzw. über den API-Treiber; Browser nur für die Seite und Browser-Eigenes. Spalten einrichten ist kein Hot Path.

### Spalten über die API anlegen und umbenennen (F0078)

Fertig-Kriterium (wörtlich): Gegeben „Entwicklung“ mit „Zu erledigen“, „Prüfung“, „Erledigt“, 2 Karten in „Prüfung“ und 2 Spaltenwechseln nach „Prüfung“, wenn Administratorin `mi` mit Sitzung „Prüfung“ in „Review“ umbenennt und die Spalte „Blockiert“ anlegt, dann antwortet die API 200 bzw. 201, „Review“ trägt die Id der früheren „Prüfung“, beide Wechsel zählen beim Lesen zu „Review“, „Blockiert“ steht am Ende (und ist damit die Abschlussspalte), und je Handlung entsteht genau ein Ereignis und nach dem Commit ein Weckruf ohne Namen; „review“ als weiterer Name ist 409 `spalte.name-vergeben`, die 51. aktive Spalte 409 `spalte.zu-viele`, ein leerer oder 101 Zeichen langer Name 400, `tk` (bearbeiten) 403 `recht.fehlt`, der Key von `mi` 403 `anmeldung.sitzung-erforderlich`, eine Spalte eines anderen Boards 404 byte-gleich zu einer unbekannten, und keine Abweisung schreibt eine Zeile.

- [x] **Erster Test** (Integration, aus A00127, Teil Umbenennen): Gegeben „Prüfung“ mit 2 Karten und 2 Wechseln, wenn `mi` sie in „Review“ umbenennt, dann ist die Id gleich, die Zeilen der Spaltenwechsel, Plätze und früheren Ereignisse sind vorher und nachher gleich, die Wechsel nennen beim Lesen „Review“, es gibt genau ein Ereignis „Spalte umbenannt“ (alt „Prüfung“, neu „Review“) und nach dem Commit genau einen Weckruf ohne Namen.
- [x] Gegeben „Review“, wenn `mi` sie in „Review“ umbenennt, dann antwortet die API 200, und es entsteht kein Ereignis und kein Weckruf; wenn in „review“, dann heißt sie „review“. (Integration)
- [x] Gegeben „Zu erledigen“, „Review“, „Erledigt“, wenn `mi` „Blockiert“ anlegt, dann steht sie an vierter Stelle, ist Abschlussspalte, und es gibt ein Ereignis „Spalte angelegt“. (Integration)
- [x] Gegeben die aktiven Spalten „Review“ und die entfernte „QA“, wenn `mi` „review“ anlegt, dann 409 `spalte.name-vergeben`; wenn „qa“, dann 201. (Integration)
- [x] Gegeben 50 aktive Spalten, wenn `mi` eine 51. anlegt, dann 409 `spalte.zu-viele`; Gegeben 49 aktive und 3 entfernte, dann 201. (Integration)
- [x] Gegeben ein Name aus 100 Zeichen (auch 100 Emoji), dann 201; aus 101 Zeichen 400 `spalte.name-zu-lang`; nur Leerzeichen 400 `spalte.name-leer`; mit Zeilenumbruch 400 `spalte.name-ungueltig`; „ Review “ wird als „Review“ gespeichert. (Unit für die Regel, ein Fall je Grund über den API-Treiber)
- [x] Gegeben die aktive Spalte „Straße“, wenn `mi` „STRASSE“ anlegt, dann 201; wenn „STRAßE“, dann 409 `spalte.name-vergeben`; Gegeben „Café“ mit é als ein Zeichen, wenn `mi` „Café“ aus e und Akzentzeichen anlegt, dann 409 `spalte.name-vergeben`. (Unit für den Vergleich, ein Fall über die Integration)
- [x] Gegeben zwei gleichzeitige Anlegen „QA“, dann eines 201, eines 409 `spalte.name-vergeben`, und es gibt genau eine „QA“. (Integration)
- [x] Gegeben `tk` (bearbeiten), `jb` (eingeladen), `ab` (kein Recht), der Key von `mi`, eine Spalten-Id eines anderen Boards, eine unbekannte Id und die Id „abc“, wenn sie anlegen bzw. umbenennen, dann 403 `recht.fehlt`, 403 `recht.fehlt`, 404 `board.nicht-gefunden`, 403 `anmeldung.sitzung-erforderlich`, 404 `spalte.nicht-gefunden` (byte-gleich für fremd und unbekannt), 400 `spalte.ungueltig`; die Zeilenzahl aller Tabellen ist vorher und nachher gleich, kein Weckruf. (API-Treiber)
- [x] Gegeben der Key von `mi`, wenn er mit einem unbekannten Slug, mit dem Slug eines archivierten Boards oder mit der Id „abc“ anlegt bzw. umbenennt, dann jedes Mal 403 `anmeldung.sitzung-erforderlich` byte-gleich zur Antwort auf „Entwicklung“. (API-Treiber)
- [x] Gegeben der Superadmin ohne eigenes Recht, wenn er umbenennt, dann 200. (API-Treiber)
- [x] Gegeben ein Körper von 2049 Byte per Content-Length und per chunked, dann 413 `anfrage.zu-gross`, nichts geschrieben; ohne JSON-Inhaltstyp 415. (API-Treiber)
- [x] Gegeben ein Umbenennen in „Geheimprojekt X“, dann enthält der Weckruf die Zeichenkette „Geheimprojekt“ nicht, aber die Id der Spalte. (Integration)
- [x] Gegeben die Abtastung der Zugangsgrenze, dann führt sie die neuen Wege als „nur Sitzung“. (Integration)
- [x] Gegeben 3 und 50 aktive Spalten, wenn das Board gelesen wird, dann ist die Zahl der Datenbankanweisungen gleich. (Integration, Befehls-Zähler)

### Spalten über die API ordnen (F0079)

Fertig-Kriterium (wörtlich): Gegeben „Zu erledigen“, „Review“, „Erledigt“, „Blockiert“, wenn `mi` „Blockiert“ an Stelle 0 und danach „Zu erledigen“ an Stelle 9 ordnet, dann lautet die Folge auf dem Board „Blockiert“, „Review“, „Erledigt“, „Zu erledigen“ (Stelle 9 > 3 übrige Spalten heißt „ans Ende“), die Positionen sind dicht 1…4, je Ordnen entsteht genau ein Ereignis mit der vollen Folge vorher und nachher und ein Weckruf; ein zweites Ordnen von „Zu erledigen“ an Stelle 9 antwortet 200 und schreibt nichts, Stelle −1 oder 1,5 ist 400 `spalte.index-ungueltig`, eine neue Spalte „QA“ mit Stelle 2 steht vor „Erledigt“, und Ordnen kostet bei 3 und bei 50 Spalten gleich viele Anweisungen.

- [x] **Erster Test** (Integration gegen SQL Server, Probe (a) aus ADR-0078): Gegeben 4 Spalten, wenn die vierte an Stelle 0 und danach die erste ans Ende geordnet wird, dann gelingt jedes Ordnen ohne Verletzung der Eindeutigkeit der Positionen, und die Positionen sind dicht 1…4; Gegeben 50 Spalten und 100 Zufallsfolgen, dann ist jede Folge danach dicht 1…50. Scheitert eine einzige Anweisung, gilt der zweistufige Ersatz aus ADR-0078 ohne neue Entscheidung.
- [x] Gegeben [Zu erledigen, Review, Erledigt, Blockiert], wenn „Blockiert“ an 0 und „Zu erledigen“ an 9, dann [Blockiert, Review, Erledigt, Zu erledigen], zwei Ereignisse „Spalten geordnet“ mit der Folge vorher und nachher, zwei Weckrufe. (Integration)
- [x] Gegeben [Blockiert, Review, Erledigt, Zu erledigen], wenn „Zu erledigen“ an 3 oder an 9, dann 200, kein Ereignis, kein Weckruf. (Integration)
- [x] Gegeben die Stelle fehlt beim Ordnen oder ist −1, `1.0`, `1.5`, `1e2`, `null`, der Text `"1"`, `true`, `9e999` oder `2147483648`, beim Ordnen wie beim Anlegen, dann 400 `spalte.index-ungueltig`, nichts geschrieben, kein Weckruf. (API-Treiber)
- [x] Gegeben [Zu erledigen, Review, Erledigt], wenn `mi` „Zu erledigen“ an Stelle 2147483647 ordnet, dann 200 und [Review, Erledigt, Zu erledigen]; wenn sie „QA“ mit Stelle 2147483647 anlegt, dann 201 und „QA“ am Ende. (API-Treiber)
- [x] Gegeben [Zu erledigen, Review, Erledigt], wenn „QA“ mit Stelle 2 angelegt wird, dann [Zu erledigen, Review, QA, Erledigt], Abschlussspalte „Erledigt“; ohne Stelle ans Ende. (Integration)
- [x] Gegeben 3 und 50 Spalten, wenn eine Spalte geordnet wird, dann ist die Zahl der Datenbankanweisungen gleich. (Integration, Befehls-Zähler)
- [x] Gegeben `tk`, der Key von `mi`, eine fremde Spalten-Id, dann 403 `recht.fehlt`, 403 `anmeldung.sitzung-erforderlich`, 404 `spalte.nicht-gefunden`, nichts geschrieben. (API-Treiber)

### Spalten über die API entfernen (F0080)

Fertig-Kriterium (wörtlich): Gegeben „Review“ mit 2 Karten und die leere Spalte „Blockiert“, wenn `mi` „Review“ entfernen will, dann antwortet die API 409 `spalte.nicht-leer` mit `karten: 2` und nichts ändert sich; entfernt sie „Blockiert“, dann antwortet die API 204, die Spalte fehlt auf dem Board, die übrigen stehen dicht, ihre früheren Wechsel und Ereignisse bleiben lesbar, ein zweites Entfernen ist 404 `spalte.nicht-gefunden`, die letzte aktive Spalte ist 409 `spalte.letzte`; läuft das Entfernen gleichzeitig mit Bewegen, Anlegen, Ausgliedern oder „als neue Aufgabe“ einer Karte in diese Spalte, wird genau eine der beiden Handlungen abgewiesen und kein Platz zeigt auf eine entfernte Spalte — in beiden Haken-Reihenfolgen (Haken im Karten-Schreiber nach dem Lesen der Spalte; Haken im Entfernen nach der Zählung), je 50 Läufe, 0 Verklemmungen (1205), und der Mutant `XLOCK` → `UPDLOCK` an der Spaltenzeile des Entfernens macht die Probe rot.

- [x] **Erster Test** (Integration, aus A00127, Teil Entfernen): Gegeben „Review“ mit 2 Karten, wenn `mi` sie entfernen will, dann 409 `spalte.nicht-leer` mit `karten: 2`, Zeilenzahl aller Tabellen gleich; Gegeben eine leere vierte Spalte, dann 204, die Spalte ist als entfernt markiert und bleibt erhalten, die übrigen Positionen sind dicht, ein Ereignis „Spalte entfernt“, ein Weckruf.
- [x] Gegeben eine entfernte Spalte mit einem früheren Spaltenwechsel, wenn die Historie der Karte gelesen wird, dann nennt sie den Namen der Spalte. (Integration)
- [x] Gegeben eine schon entfernte Spalte, wenn sie noch einmal entfernt wird, dann 404 `spalte.nicht-gefunden`; Gegeben nur eine aktive Spalte, dann 409 `spalte.letzte`. (Integration)
- [x] Gegeben ein Verweis einer Einstellung auf die Spalte (Testeintrag im Register der Spaltenverweise), dann 409 `spalte.in-verwendung`. (Integration)
- [x] **Wettlauf** (Integration, Haken): Gegeben die leere Spalte „Blockiert“, wenn Entfernen gegen „Karte nach ‚Blockiert‘ bewegen“, „Aufgabe in ‚Blockiert‘ anlegen“, „Teilaufgabe nach ‚Blockiert‘ ausgliedern“ und „als neue Aufgabe nach ‚Blockiert‘“ läuft, je in beiden Haken-Reihenfolgen — (a) Haken im Karten-Schreiber nach dem Lesen der Spalte, das Entfernen läuft bis zur Sperre der Spaltenzeile, dann Haken frei ⇒ Entfernen 409 `spalte.nicht-leer` mit `karten: 1`; (b) Haken im Entfernen nach der Zählung, der Karten-Schreiber läuft ⇒ 400 `spalte.ungueltig` —, je 50 Läufe, dann wird je Lauf genau eine Handlung abgewiesen, nach jedem Lauf liegen 0 Karten in Spalten mit „entfernt“, und es tritt keine Verklemmung auf (0× Fehler 1205, auch mit einer Karte in einer späteren Spalte, die nachrückt); Rot-Beleg: der Mutant `XLOCK` → `UPDLOCK` an der Spaltenzeile des Entfernens macht (a) und (b) rot.
- [x] Gegeben die Quelltexte, wenn der Architekturtest läuft, dann liest jede Stelle, die eine Karte in eine Spalte legt, die Spalte vorher gesperrt; Positivkontrolle: mindestens die heutigen Stellen (Bewegen, Anlegen, Ausgliedern, „als neue Aufgabe“); und die Anweisung des Entfernens, die die Spaltenzeile sperrt, trägt `XLOCK` (Rot-Beleg mit `UPDLOCK`). (Architekturtest)
- [x] Gegeben eine Tabelle mit Spaltenverweis ohne Eintrag im Register der Spaltenverweise, dann ist der Schemawächter rot; mit dem Bestand grün. (Integration gegen die migrierte Testdatenbank)
- [x] Gegeben `tk`, der Key von `mi`, eine fremde Spalten-Id, dann 403 `recht.fehlt`, 403 `anmeldung.sitzung-erforderlich`, 404 `spalte.nicht-gefunden` byte-gleich zu unbekannt, nichts geschrieben; die Abtastung der Zugangsgrenze führt alle vier Wege als „nur Sitzung“. (API-Treiber)

Archivierte Karten zählen mit (PO-Frage 3): herstellbar erst, wenn I0111 Archivieren baut — die Akzeptanzzeile steht dort (Notiz in der WBS).

### Seite „Einrichten · Spalten“ und Nachladen offener Sichten (F0081)

Fertig-Kriterium (wörtlich): Gegeben „Entwicklung“ mit „Zu erledigen“, „In Arbeit“, „Erledigt“ und 3 Karten in „Erledigt“, wenn Administratorin `mi` „Einrichten · Spalten“ öffnet, dann sieht sie die drei Spalten in Reihenfolge mit der Zahl ihrer Karten und welche die Abschlussspalte ist; ordnet sie „Zu erledigen“ per Tastatur eine Stelle nach unten, dann zeigen die Seite und eine offene Board-Sicht von `tk` in einem zweiten Fenster die neue Folge ohne Neuladen; will sie „Erledigt“ entfernen, nennt die Seite „3 Karten“ und die Spalte bleibt; wechselt durch Ordnen oder Anlegen die Abschlussspalte, sagt die Seite es vorher; `tk` (bearbeiten) sieht keinen Zugang zur Seite und bekommt beim direkten Aufruf „kein Recht“; die Seite ist bei 360 px, hell und dunkel bedienbar.

- [x] Gegeben `mi` öffnet die Seite, dann sieht sie „Zu erledigen“ (0), „In Arbeit“ (0), „Erledigt“ (3) und „Erledigt“ als Abschlussspalte benannt. (Browser)
- [x] Gegeben `tk` im zweiten Fenster, wenn `mi` „Zu erledigen“ per Tastatur eine Stelle nach unten ordnet, dann hören Hilfstechniken „Zu erledigen an Stelle 2 von 3“, der Fokus bleibt bei „Zu erledigen“, und beide Fenster zeigen „In Arbeit“, „Zu erledigen“, „Erledigt“ ohne Neuladen. (Browser)
- [x] Gegeben `tk` im zweiten Fenster, wenn `mi` „In Arbeit“ in „Bau“ umbenennt, dann zeigt `tk`s Board „Bau“ ohne Neuladen; ein Weckruf „Spalte archiviert“ lädt die Spaltenstruktur nicht nach (gezählt, Positivkontrolle mit „Spalten geordnet“). (Browser)
- [x] Gegeben „Erledigt“ mit 3 Karten, wenn `mi` entfernen wählt und bestätigt, dann steht „3 Karten (auch archivierte)“ und die Zeile bleibt; bricht sie die Rückfrage ab, geht keine Anfrage hinaus. (Browser bzw. Modultest mit verzögertem Fake)
- [x] Gegeben „Zu erledigen“, „In Arbeit“, „Erledigt“, wenn `mi` „Erledigt“ nach oben ordnen will, dann sagt die Seite vorher, dass danach „In Arbeit“ die Abschlussspalte ist; Gegeben die erste Spalte, dann ist „nach oben“ nicht bedienbar, bei der letzten „nach unten“. (Browser)
- [x] Gegeben eine Spalte heißt „Review“, wenn `mi` eine weitere „review“ anlegt, dann erscheint die Meldung zum vergebenen Namen an der Eingabe und der eingegebene Name bleibt stehen; dasselbe für „zu viele Spalten“. (Modultest, verzögert antwortender Fake)
- [x] Gegeben ein Spaltenname `<img src=x onerror=alert(1)>`, dann erscheint er als Text auf der Seite und im Board, kein Skript läuft. (Browser)
- [x] Gegeben `tk` (bearbeiten), wenn er „Einrichten“ öffnet, dann gibt es keinen Zugang „Spalten“; ruft er die Adresse direkt auf, dann steht „kein Recht“ mit einem Weg zurück zum Board. (Browser)
- [x] Gegeben 360 px Breite, hell und dunkel, dann ist die Seite ohne waagrechtes Scrollen bedienbar, Ziele ≥ 44 px, Kontrast ≥ 4,5:1. (Browser)

## Betroffene Verzeichnisstruktur
Logik im Themenordner `Source/KanbanE.BL/Boards/Spalten/` (A00127: je Handlung ein Interactor, gemeinsamer Zugang, Repository, Register der Spaltenverweise); Web-Adapter `Source/KanbanE.Web/Boards/Spaltenendpunkt.cs`; Seite unter `Source/KanbanE.Web/wwwroot/` (A00128) neben „Einrichten · Allgemein“, Strom-Anschluss in `strom.js`; Tests spiegeln die Themenordner. Keine Migration.

## Technische Überlegungen

### Ablauf
1. **Jede Handlung eine Transaktion** (ADR-0078 Entscheidungen 4, 8)
   - 1.1 Sitzung: Key → 403 `anmeldung.sitzung-erforderlich` in der Middleware, vor Pfad und Board (auch bei unbekanntem Slug, archiviertem Board, ungültiger Id); `Spaltenzugang` weist `Zugangsart.Key` zusätzlich ab, ohne `dbo.Board` zu lesen
   - 1.2 Pfad prüfen (Spalten-Id als Text, 400 `spalte.ungueltig`)
   - 1.3 Boardzeile `UPDLOCK, ROWLOCK` sperren; nicht sichtbar, gelöscht, archiviert → 404; Recht Administrator/Superadmin → sonst 403 `recht.fehlt`. Abweisungsfolge gesamt (ADR-0078 Entscheidung 8, revidiert): 401 → 403 Sitzung (Key, vor Pfad und Board) → 400 Pfad → 404 Board → 403 Recht → Körper (415 → 413 → 400) → 404 Spalte → 409
   - 1.4 Körper (415, 413 vor dem Puffern, 400); `index` nur als ganze JSON-Zahl im `int`-Bereich, sonst 400 `spalte.index-ungueltig`; Zielindex mit `Math.Min(index, übrige)` begrenzt, kein `index + 1` in `int`
   - 1.5 Spalte dieses Boards suchen → sonst 404 byte-gleich
   - 1.6 Regeln in der Sperre (Name, Eindeutigkeit, Obergrenze, Leere, letzte) → 409; Namensvergleich in C# (NFC + `OrdinalIgnoreCase`), nie über die Kollation der Datenbank, kein eindeutiger Index auf `Name`
   - 1.7 schreiben, ein Ereignis, Commit, Weckruf
2. **Entfernen** zusätzlich: Spaltenzeile `XLOCK, ROWLOCK, HOLDLOCK` (X verträgt die Lesesperre S der Karten-Schreiber nicht; `UPDLOCK` täte es) → Zählung je Eintrag im Register `Spaltenverweise` mit `READCOMMITTEDLOCK` → `EntferntAm` → Positionen dicht; Sperrfolge Board → Spalte → Platz, Spaltenschreiber schreiben die Boardzeile nie (ADR-0078 Entscheidung 5, revidiert)
3. **Ordnen**: Zielfolge rechnen (pur) → ein mengenorientiertes `UPDATE` über `ROW_NUMBER()` (Probe (a); Ersatz zweistufig)

### Grobentwurf

**Wichtige Einstiegsstellen:** vier Wege `POST /api/boards/{slug}/spalten`, `PUT …/spalten/{id}/name`, `PUT …/spalten/{id}/stelle`, `DELETE …/spalten/{id}` (ADR-0078 Entscheidung 1); Reiter „Spalten“ unter „Einrichten“ (D0008); Strom-Weckrufe `spalte.angelegt|umbenannt|geordnet|entfernt`.

**Vorplanung** (Bubbles der WBS, B1189–B1215 — welche es am Ende werden, entscheidet der entwickler):
- F0078: Rohtext → `Spaltenname` (B1189) · BoardId → aktive Spalten; Name → Spaltenzeile (B1190) · Sitzung, Slug, Id → `Spaltenzugang` (B1191) · `SpalteAnlegen` (B1192) · `SpalteUmbenennen` (B1193) · Endpunkte (B1194) · Strommeldung ohne Namen (B1195) · Boardlesen bei 50 Spalten (B1196)
- F0079: Probe (a) (B1197) · Folge, Spalte, Index → neue Folge (B1198) · `SpalteOrdnen` (B1199) · `index` beim Anlegen (B1200) · Endpunkt `…/stelle` (B1201) · Index-Form (B1215)
- F0080: Register und Schemawächter (B1202) · Entfernen im Repository (B1203) · `SpalteEntfernen` (B1204) · Wettlaufprobe mit Haken (B1205) · Architekturtest `HOLDLOCK` (B1206) · Architekturtest `XLOCK` (B1213) · Kommentar am Anlageort (B1214) · Endpunkt `DELETE` (B1207)
- F0081: Reiter und Liste (B1208) · Anlegen/Umbenennen (B1209) · Ordnen (B1210) · Entfernen (B1211) · Nachladen bei Weckruf (B1212)

Klassen nach A00127/ADR-0078 Entscheidung 10:
- `Spaltenzugang` (Integration) — Sperre der Boardzeile, Recht, Zustand, Spalte des Boards.
- `SpalteAnlegen`, `SpalteUmbenennen`, `SpalteOrdnen`, `SpalteEntfernen` (Interactor je Handlung) — Ergebnis als geschlossene Menge von Fällen (`Angelegt | NameVergeben | ZuViele | …`).
- `Spaltenname` (DTO, immutable) und Namensregel (Operation, pur).
- `Spaltenfolge` (benannte Collection) — `Spaltenfolge Verschiebe(SpalteId, int index)`.
- `SpaltenRepository` (Ressourcenzugriff) — einzige Änderungsstelle von `dbo.Spalte` nach dem Anlegen eines Boards.
- `Spaltenverweise` (Register) — je Tabelle mit Spaltenverweis eine Zählanweisung.

Artboard: `Dokumentation/Wireframes/D0008.dc.html` — Reiter „Spalten“ ist heute deaktivierter Platzhalter; die Zustände der Seite zeichnet der gestalter vor dem Bau von F0081.

### Änderungen an bestehenden Klassen
- `Strommeldung` (Feld `spalte` für vier Arten), Fehlerform X00004 (Zusatzfeld `karten`), `strom.js` (Nachladen der Spaltenstruktur), Abtastung der Zugangsgrenze (A00063), R4-Liste der Schreibstellen, Test von B1036 (Größe 50).

## Tests
Nach Skill `test-pyramide`: Unit für Namensregel und Zielfolge; Integration gegen SQL Server für die vier Interactors, Probe (a), Wettlauf, Schemawächter, Anweisungszählung; Akzeptanz über den API-Treiber für Wege, Reihenfolge der Abweisung, Körpergrenze; Browser nur für die Seite (Tastatur, zweites Fenster, Darstellung, Fremdtext).

## Abhängigkeiten
- Abhängig von: I0050 Board ansehen (grün); innerhalb: F0079 und F0080 brauchen F0078, F0081 braucht F0078, F0079, F0080.
- Vor dem Bau von F0078: Angriffsmatrix (security-reviewer).
- Vor dem Bau von F0081: Artboard D0008 „Einrichten · Spalten“ (gestalter, Freigabe product-owner).
- Blockiert: I0243 (braucht F0079, F0081), I0076 (braucht I0075), I0046 (braucht I0075); I0076, I0080, I0081 tragen ihren Verweis ins Register `Spaltenverweise` ein.

## Offene Fragen
Fragen an den product-owner (ADR-0078, ohne Antwort gilt die Empfehlung; die Kriterien oben folgen ihr):
1. Obergrenze 50 aktive Spalten je Board — Empfehlung ja.
2. Spaltennamen je Board eindeutig ohne Groß/Klein — Empfehlung ja.
3. Archivierte Karten zählen für „Spalte hat Karten“ — Empfehlung ja.
4. Wechsel der Abschlussspalte durch Ordnen oder Anlegen: nur Hinweis — Empfehlung ja, keine Sperre bis I0080.
5. Namenslänge 1–100 Zeichen — Empfehlung ja.

## Manuelle Vorbereitungstätigkeiten
- keine

## Manuelle Nachbereitungstätigkeiten
- keine

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute entstehen Spalten nur mit dem Board (drei Standardspalten oder als Kopie), und wer seinen Ablauf ändert, muss ein neues Board anlegen und verliert damit die Historie und die Auswertungen. Weil die Spalte beim Umbenennen und Ordnen ihre Id behält und Berichte den Namen erst beim Lesen über die Id auflösen, gilt eine Umbenennung „Prüfung → Review“ rückwirkend für alle früheren Wechsel, ohne dass eine Zeile umgeschrieben wird. Weil Entfernen nur ohne Karten geht und unter der Sperre der Spaltenzeile zählt, kann keine Karte ihren Ort verlieren — auch nicht im Wettlauf mit einem gleichzeitigen Bewegen. Der Hebel liegt bei den vier Wegen und nicht bei der Seite: das Spaltenmenü (I0243) und spätere Agentenregeln (I0046) nutzen dieselben Wege, und jede Einstellung, die auf eine Spalte zeigt (I0076, I0080, I0081), wird über das Register vom Entfernen geschützt.

## Missing-Docs
- Ob SQL Server die Eindeutigkeit eines gefilterten Index innerhalb eines mengenorientierten `UPDATE` erst am Ende der Anweisung prüft, ist für diesen Plan nicht belegt — Probe (a) entscheidet.

## Notizen

**Verworfene Alternativen** (ADR-0078 Entscheidungen 1, 3):
- ein Weg mit der ganzen Spaltenliste — Entfernen wäre implizit, ein veralteter Stand löscht oder legt an, was ein anderer tat;
- `PATCH` mit Name und Stelle — Teilerfolg nicht vermeidbar;
- Reihenfolge als Raster mit Lücken oder verkettete Liste — für ≤ 50 Zeilen kein Gewinn, Leser müssten umgebaut werden.

Umfang (Zählung aus der WBS, Untergrenze je Bubble 2): F0078 8 Bubbles, F0079 6, F0080 8, F0081 5 — 27 Bubbles, davon 8 mit Aufwand `2`, 19 mit `2-4` (gezählt; Bandbreite 54–92 Einheiten, Hypothese über die Bubble-Größe, kein Urteil).

**Review 2026-12-11** (planer #75, Lauf 75-planer-2, nach der Revision von ADR-0078 durch Lauf 75-architekt-2 auf Muss 1 der Angriffsmatrix I0075): Abweisungsfolge mit Key vor Pfad und Board; Entfernen sperrt die Spaltenzeile mit `XLOCK` statt `UPDLOCK`; Wettlauf in beiden Haken-Reihenfolgen gegen vier Karten-Schreiber, 0 Verklemmungen, Mutant; Index-Form und Überlauf; Namensvergleich NFC ohne Groß/Klein in C#; Bubbles B1213–B1215 neu.
