---
id: R00081
status: Neu
datum: 2026-12-03
---

# R00081: Hangul-Füller und Braille-Leerzeichen in einzeiligen Feldern als nicht sichtbar

## Beschreibung

Die Einzeilerregel (R00061) verlangt in jedem einzeiligen Namen, Titel und jeder Bezeichnung mindestens ein sichtbares Zeichen und entfernt Leerraum am Rand. Fünf Zeichen werden heute als sichtbar gezählt, obwohl sie leer dargestellt werden: die Hangul-Füller U+115F, U+1160, U+3164, U+FFA0 und das Braille-Leerzeichen U+2800. Deshalb entsteht heute eine Person, deren Name nur aus `"\u3164"` besteht (in der Liste eine leere Zeile), und neben der Klasse „Alpha“ eine zweite Klasse `"Alpha\u3164"`, die genauso aussieht. Künftig zählen diese fünf Zeichen als nicht sichtbar: Ein Wert nur daraus wird wie ein leerer Wert mit dem Code des Felds abgewiesen. Am Rand werden sie wie Leerraum entfernt, sodass `"Alpha\u3164"` zu „Alpha“ wird und an die Eindeutigkeit stößt (409). In der Mitte bleiben sie erlaubt (PO-Entscheidung #193, `AI-Team/po-entscheidungen.md` Zeile 165). Dazu ist ein Kombinationszeichen einer zweiten festen Liste ohne tragendes Zeichen davor verboten, damit es neben einem Füllzeichen den Trim nicht aufhält (PO Zeile 171).

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 2 „Benutzer mit Rechten je Board“: ein Name, der leer aussieht oder einem anderen gleicht, verschleiert, wer was getan hat; Zielbild 1: eine Regel, gleich für Weboberfläche und REST-API.

**Feste Liste, eine Stelle.** Die fünf Zeichen stehen als feste Liste im Topic Fremdtext (`KanbanE.BL/Fremdtext/`, ADR-0052 Teil 2). Eine allgemeine Default_Ignorable-Regel gilt ausdrücklich nicht (PO Zeile 165). Steuer-, Zeilentrenner- und Formatzeichen bleiben verboten wie in R00061, und die ZWJ/ZWNJ-Ausnahme bleibt bestehen. Längen, Eindeutigkeit und Fehlercodes der Felder ändern sich nicht. Es gibt keinen neuen Code und keinen neuen Wortlaut. Die zweite feste Liste an derselben Stelle sind die ignorierbaren Kombinationszeichen U+034F, U+17B4, U+17B5, U+180B–U+180D, U+180F, U+FE00–U+FE0F und U+E0100–U+E01EF. Tragend ist ein Zeichen, das weder Leerraum noch Füllzeichen noch Verbinder (ZWJ/ZWNJ) noch selbst ein Kombinationszeichen der Liste ist; so bleibt ein Variationsselektor hinter einem Emoji oder Buchstaben erlaubt. Bindend (PO Zeile 184, Beispielzeichen hier in `\uXXXX`-Schreibweise): „Ein Kombinationszeichen der Liste gehört, wenn es unmittelbar auf ein tragendes Zeichen folgt, zu dessen sichtbarer Einheit; ein Verbinder (ZWJ/ZWNJ) unmittelbar dahinter zählt als ‚zwischen zwei sichtbaren Zeichen‘, sofern danach ein sichtbares Zeichen folgt. K8 trifft nur ein Kombinationszeichen der Liste ohne tragendes Zeichen unmittelbar davor: am Anfang, nach Leerraum, nach einem Füllzeichen, nach einem Verbinder oder nach einem anderen Kombinationszeichen der Liste (auch wenn davor ein tragendes Zeichen steht; je tragendem Zeichen höchstens ein Kombinationszeichen der Liste in Folge, so bleibt `"Alpha\u034F\u034F"` ungültig).“ Ein solches Kombinationszeichen ohne Träger macht den ganzen Wert ungültig, mit dem Code des Felds; ein Verbinder dahinter ist damit ohnehin ungültig. Gültig bleiben so die Emoji-Folge `"\u2764\uFE0F\u200D\U0001F525"` und `"\u2764\uFE0F"`. Geprüft wird am Rohtext vor dem Trim (PO Zeilen 171 und 184, Angriffsmatrix-F0020 C1).

### Domänenbezug
- [Person](../Dokumentation/Domaenenwissen/D00040-person.md)
- [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)

## User Stories

Die fünf Zeichen stehen hier in der Schreibweise `\uXXXX`; gemeint ist jeweils das eine Zeichen.

### US-1
**Kein Name, der leer aussieht**

Als Superadmin möchte ich, dass ein Name, der nur aus Hangul-Füllern oder Braille-Leerzeichen besteht, wie ein leerer Name abgewiesen wird, damit in Personenliste, Zuständigen und Historie niemand ohne lesbaren Namen auftaucht.

**Szenario: Person nur aus Füllzeichen**
- **Gegeben** der Superadmin auf der Seite „Personen“ und 12 Personen
- **Wenn** er eine Person mit dem Namen `"\u3164"` oder `"\u2800\u2800"` anlegt
- **Dann** steht am Feld „Name“ derselbe Fehler wie bei einem leeren Namen, und es gibt weiter 12 Personen
- **Und** mit „Alpha“ entsteht die Person (13)

### US-2
**Ein Füllzeichen am Rand macht keinen zweiten Eintrag**

Als Superadmin möchte ich, dass `"Alpha\u3164"` als „Alpha“ gilt, damit neben der Klasse „Alpha“ keine zweite Klasse entsteht, die genauso aussieht.

**Szenario: Klasse mit Füllzeichen am Rand**
- **Gegeben** der Superadmin in der Klassenvorgabe mit der Klasse `alpha` „Alpha“ und 5 Klassen
- **Wenn** er die Klasse `alpha2` mit der Bezeichnung `"Alpha\u3164"` anlegt
- **Dann** steht am Feld „Bezeichnung“ „Die Bezeichnung ist schon vergeben. Groß- und Kleinschreibung zählt nicht.“, und es bleiben 5 Klassen
- **Und** mit `"Beta\u2800"` entsteht die Klasse `alpha2` mit der Bezeichnung „Beta“ (6 Klassen)

### US-3
**Koreanische und Braille-Texte bleiben möglich**

Als `mi` möchte ich Titel mit Hangul-Füllern oder Braille-Leerzeichen zwischen sichtbaren Zeichen eintragen, damit die Regel nur leere und doppelte Namen verhindert, nicht das Schreiben.

**Szenario: Füllzeichen in der Mitte**
- **Gegeben** das Board „Entwicklung“
- **Wenn** `mi` eine Aufgabe `"⠁\u2800⠃ Blindenschrift"` anlegt
- **Dann** entsteht sie, und der Titel wird Zeichen für Zeichen so gelesen, wie er gesendet wurde

### US-4
**Ein Altwert bleibt lesbar und wird beim Ändern bereinigt**

Als Superadmin möchte ich, dass eine Klasse aus der Zeit vor dieser Regel, deren Bezeichnung ein Füllzeichen trägt, unverändert angezeigt wird und ich beim nächsten Ändern erfahre, was zu korrigieren ist, damit nichts still verschwindet und kein Doppel entsteht.

**Szenario: Altwert stößt beim Ändern an die Eindeutigkeit**
- **Gegeben** die Klassen `alpha` „Alpha“ und `alt` `"Alpha\u3164"` mit Farbe „amber“ aus der Vorversion
- **Wenn** der Superadmin die Klassenvorgabe öffnet und bei `alt` nur die Farbe auf „blue“ ändert
- **Dann** steht die Bezeichnung von `alt` in der Liste unverändert, das Speichern zeigt „Die Bezeichnung ist schon vergeben. Groß- und Kleinschreibung zählt nicht.“ am Feld „Bezeichnung“, und die Farbe bleibt „amber“
- **Und** mit der Bezeichnung „Alpha alt“ gelingt das Speichern

## Funktionale Anforderungen

- Füllzeichen sind genau U+115F, U+1160, U+3164, U+FFA0 und U+2800 (feste Liste, keine Unicode-Eigenschaft).
- Ein Füllzeichen ist kein sichtbares Zeichen: ein Wert, der nach dem Trim kein anderes sichtbares Zeichen trägt, ist ungültig, mit dem Code des Felds, und hat denselben Wortlaut wie bei leerem Wert.
- Der Trim entfernt am Anfang und am Ende Leerraum und Füllzeichen in beliebiger Mischung, bis ein anderes Zeichen kommt (`" \u3164 Alpha \u2800 "` → „Alpha“).
- Zwischen zwei anderen Zeichen bleiben Füllzeichen unverändert erhalten.
- Ein Füllzeichen trägt die ZWJ/ZWNJ-Ausnahme nicht: ZWJ oder ZWNJ neben einem Füllzeichen ist verboten wie neben einem Leerzeichen. Sonst würde aus `"\u3164\u200DAlpha"` nach dem Trim ein ZWJ am Rand.
- Ein Kombinationszeichen der zweiten Liste (U+034F, U+17B4, U+17B5, U+180B–U+180D, U+180F, U+FE00–U+FE0F und U+E0100–U+E01EF) ohne tragendes Zeichen unmittelbar davor macht den Wert ungültig, mit dem Code des Felds: am Anfang, nach Leerraum, nach einem Füllzeichen, nach einem Verbinder oder nach einem anderen Zeichen dieser Liste. Folgt es unmittelbar auf ein tragendes Zeichen, gehört es zu dessen sichtbarer Einheit, und ein Verbinder dahinter gilt als zwischen zwei sichtbaren Zeichen, sofern danach ein sichtbares Zeichen folgt (PO Zeile 184: `"\u2764\uFE0F\u200D\U0001F525"` gültig). Geprüft wird über den Rohtext vor dem Trim. Sonst hielte `"Zeta\u3164\u034F"` den Trim am Kombinationszeichen auf und wäre neben „Zeta“ ein zweiter Eintrag.
- Gilt für dieselben einzeiligen Felder wie R00061: Aufgabe `titel` und `labels`, Board `titel`, Klassen- und Signal-`bezeichnung`, Anwendung `name`, Person- und Benutzer-`name` und Key-`name`. `repository` bleibt ohne Sichtbarkeitsprüfung und ohne Trim (Verweis, nicht Anzeige; R00061).
- Eindeutigkeit prüft den getrimmten Wert. Damit treffen Klassen- und Signalbezeichnung, Anwendungsname und Key-Name (je Benutzer) mit Füllzeichen am Rand auf 409 mit dem bestehenden Code `*-vergeben`. Labels einer Aufgabe fasst der Faltschlüssel zusammen (`["ui", "ui\u3164"]` → ein Label „ui“).
- Gespeicherte Altwerte werden nicht migriert, beim Lesen nicht geprüft und unverändert als Text angezeigt. Werden sie unverändert erneut gesendet (PUT von Klasse, Signal oder Anwendung; PATCH `labels` mit der ganzen Liste), gelten sie als neuer Wert. Nur Füllzeichen ergeben 400 mit dem Feldcode. Füllzeichen am Rand werden entfernt und können dabei 409 auslösen. Ohne Kollision wird der gekürzte Wert gespeichert.
- Die Regel steht an genau einer Stelle (`Fremdtext/`, R11). Der Architekturtest R11 erkennt eine eigene Liste der Füllzeichen oder der Kombinationszeichen außerhalb von `Fremdtext/` an ihren Literalen in `\uXXXX`- und Hex-Schreibweise (Angriffsmatrix-F0020 I1). Mehrzeilige Texte und Geheimnisse bleiben unberührt.

## Nicht-funktionale Anforderungen

- Sicherheit: kein Weg nimmt in einem einzeiligen Feld außer `repository` einen Wert an, der nur aus Füllzeichen und Leerraum besteht oder ein Kombinationszeichen der Liste ohne tragendes Zeichen davor enthält. Belegt wird das durch eine Abtastung über alle Wege. Abweisungen protokollieren die Ursache, nie den Text (Leitplanke 11).
- Benutzerfreundlichkeit: jede Abweisung steht am Feld, und die Eingabe bleibt stehen. Die Wortlaute bleiben wie gebaut.
- Performance: eine Liste von fünf Zeichen je Codepunkt, keine messbare Wirkung (Leitplanke 12).

## Akzeptanzkriterien

Je Kriterium steht die vorgeschlagene Testebene in Klammern; der entwickler nennt die gewählte im Bericht. Die Angaben „heute …“ sind aus `Einzeiler.cs` und `Zeichenklasse.cs` (Stand `karte/222` = `main` 1e349250) und aus einer Kollationsprobe des planer begründet: In `Latin1_General_100_CI_AS_SC`, `CI_AI_SC` und `BIN2` sind `"Alpha"` + jedes der fünf Zeichen und `"Al\u3164pha"` von „Alpha“ verschieden, ein eindeutiger Index weist sie also heute nicht ab. Am Programm hat sie der security-reviewer nachgeprobt (Angriffsmatrix-F0020, Stand 6fd05738); die Angaben „heute“ zu K2 (Boardtitel), K4 („Fällig“) und K8 stammen von dort. Der Test zuerst zeigt sie rot.

### Zeichentabelle (Regel)

| Zeichen | allein `"X"` | Rand `"AlphaX"`, `"XAlpha"`, `" X Alpha X "` | Mitte `"AlXpha"` |
|---|---|---|---|
| U+115F Hangul Choseong Filler | ungültig (heute gültig) | „Alpha“ (heute unverändert) | unverändert |
| U+1160 Hangul Jungseong Filler | ungültig | „Alpha“ | unverändert |
| U+3164 Hangul Filler | ungültig | „Alpha“ | unverändert |
| U+FFA0 Halfwidth Hangul Filler | ungültig | „Alpha“ | unverändert |
| U+2800 Braille Pattern Blank | ungültig | „Alpha“ | unverändert |

- [x] **K1** Gegeben die Zeichentabelle, wenn die Einzeilerregel jede Zelle prüft, dann ist das Ergebnis wie in der Tabelle; außerdem ist `"\u115F\u1160\u3164\uFFA0\u2800"` ungültig, `" \u3164 "` ungültig, `"\u3164\u200DAlpha"`, `"Alpha\u200D\u3164"` und `"Al\u3164\u200Dpha"` sind ungültig (Füllzeichen trägt keinen Verbinder), und `"Alpha"`, `"👨\u200D👩"`, `"می\u200Cخواهم"` sowie `"\u1100\u1161"` (ein Jamo-Paar ohne Füller) bleiben wie in R00061. Mutant „Füllzeichen wieder sichtbar“ → Zeile „allein“ rot; Mutant „Trim nur `string.Trim`“ → Spalte „Rand“ rot. (Einheitstest der Regel) Beleg (karte/222): `EinzeilerFuellzeichenTests` A1–A5, A9, B1–B4 (Tabelle, Eigenschaft über 299 592 Folgen B2); Mutanten M1, M2, M3a/b, M4, M5 rot (`bau3-mutanten-unit.log`).

### Nur Füllzeichen
- [x] **K2** Gegeben der Superadmin mit 12 Personen und `mi` mit `entwicklung#1` „Login reparieren“ und 2 Boards, wenn der Personenname `"\u3164"`, der Name des eigenen Keys `"\u2800"`, der Aufgabentitel `"\uFFA0"` (beim Anlegen und beim Ändern), das Label `"\u115F"`, der Boardtitel `"\u1160"` oder die Klassen-, Signal- bzw. Anwendungsbezeichnung `"\u3164\u3164"` gesendet wird, dann kommt je 400 mit dem Code des Felds (`name.ungueltig`, `titel.ungueltig`, `labels.ungueltig`, `board.titel-ungueltig`, `klasse.bezeichnung-ungueltig`, `signal.bezeichnung-ungueltig`, `anwendung.name-ungueltig`), heute je 2xx, nur der Boardtitel heute 400 `board.titel-ohne-adresse` (Matrix E4). `board.titel-leer` bleibt dem leeren oder nur aus Leerraum bestehenden Titel (PO Zeile 172). Es bleiben 12 Personen und 2 Boards, die Zahl der Keys, Klassen, Signale und Anwendungen ist unverändert, und `entwicklung#1` heißt weiter „Login reparieren“. Mit „Probe“ wird jedes Feld angenommen. (API-Akzeptanz) Beleg: `FuellzeichenFelderTests.E_Wenn_in_ein_einzeiliges_Feld_nur_Fuellzeichen_gesendet_werden…` (15 Wege, sechs Werte, Körper `{"fehler":"<code>"}`, Zahlen und Lesesichten unverändert), F6; Mutanten M1, M11, M13b, M14 rot.
- [x] **K3** Gegeben die Beispieltabelle der Beschreibungsprüfung mit jedem Zeichenkettenfeld der Art `einzeilig` an jedem Weg mit Körper, wenn ein Feld außer `repository` `"\u3164"`, `"\u2800"`, `"\uFFA0"` oder `"\u115F\u1160"` trägt, dann ist jede Antwort 400 mit einem Code `*.ungueltig` dieses Felds, nie 2xx, nie 5xx. Gezählt wird „jedes Feld geprobt“, und `repository` steht als benannte Ausnahme mit Grund in der Abtastung. Mutant „Füllzeichen wieder sichtbar“ → rot. (Akzeptanz-Abtastung, erweitert die Abtastung (d) aus R00061 K5) Beleg: `BeschreibungspruefungTests.Wenn_ein_Agent_in_irgendein_einzeiliges_Feld…` (Abtastung (d) mit vier Füllwerten und zwei K8-Werten, `repository` als benannte Ausnahme mit Grund, Protokoll-Positivkontrolle), `FuellzeichenFelderTests.E10`; Mutanten M1, M11, M17, E11a, E11b, M12 rot.

### Rand und Eindeutigkeit
- [x] **K4** Gegeben der Superadmin mit der Klasse „Alpha“, dem Signal „Alpha“, der Anwendung „Alpha“ und einem eigenen Key „Alpha“, wenn er eine Klasse `"Alpha\u3164"`, ein Signal `"\u2800Alpha"`, eine Anwendung `"Alpha\uFFA0"` bzw. einen Key `"Alpha\u115F"` anlegt oder eine zweite Klasse „Beta“ in `"Alpha\u1160"` umbenennt, dann kommt je 409 `klasse.bezeichnung-vergeben`, `signal.bezeichnung-vergeben`, `anwendung.name-vergeben` bzw. `key.name-vergeben`, heute je 2xx und ein zweiter, gleich aussehender Eintrag. Die Zahl der Einträge bleibt, und „Beta“ heißt weiter „Beta“. Ebenso das eingebaute Signal „Fällig“: `"Fällig\u3164"`, `"\u2800Fällig"` und `"FÄLLIG\uFFA0"` ergeben je 409 `signal.bezeichnung-vergeben` (Kontrolle „Fällig“ → 409); heute entsteht mit `"Fällig\u3164"` und `"Fällig\u2800"` ein zweites Signal „Fällig“ (201, Matrix D4). (API-Akzeptanz) Beleg: `FuellzeichenEindeutigkeitTests` D1 (5 Zeichen × 3 Formen × 4 Felder), D2, D3, D4 (Fällig), D5, D6 (Wettlauf), D9, D10, D11, D7; Mutanten M8, M9, M10 rot.
- [x] **K5** Gegeben der Superadmin und `mi`, wenn der Personenname `"Alpha\u2800"`, der Aufgabentitel `" \u3164Login reparieren\u3164 "` und die Labels `["ui", "ui\u3164"]` gesendet werden, dann entstehen sie und werden als „Alpha“, „Login reparieren“ und genau ein Label „ui“ gelesen (5 Codepunkte, 16, 1 Label). (API-Akzeptanz) Beleg: `FuellzeichenFelderTests.K5_…` (Person durch SA und mi, Titel 16 Zeichen, Labels → ein Label).

### Mitte
- [x] **K6** Gegeben die Klasse „Alpha“, wenn der Superadmin eine Klasse `"Al\u3164pha"` und `mi` die Aufgabe `"⠁\u2800⠃ Blindenschrift"` anlegt, dann entstehen beide (201) und werden Zeichen für Zeichen unverändert gelesen; die Klasse „Alpha“ bleibt daneben bestehen (2 Klassen mit diesen Bezeichnungen). (API-Akzeptanz) Beleg: `FuellzeichenFelderTests.K6_…` (Al…pha neben Alpha, Blindenschrift, Kontrollpaar), `FuellzeichenEindeutigkeitTests.D8`.

### Altwerte
- [x] **K7** Gegeben die Klassen `alpha` „Alpha“, `alt` `"Alpha\u3164"` (Farbe „amber“) und `leer` `"\u3164"` (Farbe „amber“) aus der Vorversion (im Test per SQL in der Test-Datenbank gesetzt), wenn der Superadmin die Klassenvorgabe liest, dann kommen beide Bezeichnungen Zeichen für Zeichen unverändert und werden als Text angezeigt. Speichert er `alt` mit unveränderter Bezeichnung und Farbe „blue“, kommt 409 `klasse.bezeichnung-vergeben`. Bei `leer` kommt 400 `klasse.bezeichnung-ungueltig`. Die Maske zeigt den Fehler je am Feld „Bezeichnung“, und die Farbe bleibt „amber“. Mit „Alpha alt“ bzw. „Leer“ gelingt es. Eine Klasse `beta` `"Beta\u2800"` ohne Kollision wird mit Farbe „blue“ gespeichert und danach als „Beta“ gelesen. (Integration gegen die echte Test-Datenbank für Lesen und Ändern; Browser für den Fehler am Feld, Fehlerpfad durch die Oberfläche) Beleg: `FuellzeichenAltwerteTests` G1–G8, `KlassenpflegeBrowserTests.Wenn_Altwerte_mit_Fuellzeichen_nur_in_der_Farbe_geaendert_werden…` (hell 1120 px, dunkel 360 px); Mutanten M13a, M13b rot.

### Kombinationszeichen ohne Träger

Je Zeile steht ein Vertreter; geprüft wird jedes Zeichen der Liste (263 Zeichen: U+034F 1 + U+17B4/U+17B5 2 + U+180B–U+180D und U+180F 4 + U+FE00–U+FE0F 16 + U+E0100–U+E01EF 240).

| Zeichen `Y` | allein `"Y"` | Anfang `"YAlpha"` | nach Leerraum `"Alpha Y"` | nach Füllzeichen `"Alpha\u3164Y"` | hinter „Alpha“ `"AlphaY"` | hinter Emoji `"\u2764Y"` |
|---|---|---|---|---|---|---|
| U+034F Combining Grapheme Joiner | ungültig | ungültig | ungültig | ungültig | unverändert | unverändert |
| U+17B4 Khmer Vowel Inherent AQ (ebenso U+17B5) | ungültig | ungültig | ungültig | ungültig | unverändert | unverändert |
| U+180B Mongolian Free Variation Selector One (ebenso U+180C, U+180D, U+180F) | ungültig | ungültig | ungültig | ungültig | unverändert | unverändert |
| U+FE0F Variation Selector-16 (ebenso U+FE00–U+FE0E) | ungültig | ungültig | ungültig | ungültig | unverändert | unverändert |
| U+E0100 Variation Selector-17 (ebenso bis U+E01EF) | ungültig | ungültig | ungültig | ungültig | unverändert | unverändert |

Folgen mit Verbinder und mehreren Kombinationszeichen (PO Zeile 184):

| Eingabe | Ergebnis | Grund |
|---|---|---|
| `"\u2764\uFE0F\u200D\U0001F525"` (Herz, VS16, ZWJ, Feuer) | gültig, unverändert (heute gültig, Bestandstest `EinzeilerTests` zu R00061 K4) | VS16 gehört zur Einheit des Herzens, der ZWJ steht zwischen zwei sichtbaren Zeichen |
| `"\u2764\uFE0F"` (Herz, VS16) | gültig, unverändert | VS16 unmittelbar hinter einem tragenden Zeichen |
| `"x\u200D\u034F"` (x, ZWJ, CGJ) | ungültig | CGJ nach einem Verbinder, ohne tragendes Zeichen unmittelbar davor (Matrix C1) |
| `"Alpha\u034F\u034F"` (Alpha, CGJ, CGJ) | ungültig | zweites Kombinationszeichen der Liste in Folge |
| `"\uFE0F\u200D\U0001F525"` (VS16, ZWJ, Feuer) | ungültig | VS16 am Anfang, ohne tragendes Zeichen |

- [x] **K8** Gegeben die beiden Tabellen, wenn die Einzeilerregel jede Zelle der ersten Tabelle für jedes Zeichen der Liste und jede Folge der zweiten Tabelle prüft, dann ist das Ergebnis wie in den Tabellen; außerdem bleibt `"\u1820\u180B"` gültig und unverändert (Matrix C2). Über die API: Gegeben die Klasse „Zeta“, wenn der Superadmin eine Klasse `"Zeta\u3164\u034F"` oder `"\u034F\u3164Zeta"` anlegt, dann kommt je 400 `klasse.bezeichnung-ungueltig` statt eines zweiten Eintrags (heute je 201, Matrix C1), und die Zahl der Klassen bleibt. Die Abtastung (K3) trägt zusätzlich `"Alpha\u3164\u034F"` und `"\u17B4\u3164Alpha"` je Feld außer `repository` mit 400 `*.ungueltig`. Bewusst außerhalb bleibt ein Zeichen der Liste hinter einem tragenden Zeichen (`"Alpha\u17B4"` neben „Alpha“, Matrix C4). Mutant „Verbotsregel für Kombinationszeichen entfernt“ (M17) → Spalten „Anfang“, „nach Leerraum“ und „nach Füllzeichen“ rot; Mutant „Verbinder nur hinter einem tragenden Zeichen, nie hinter dessen Kombinationszeichen“ → Zeile Herz, VS16, ZWJ, Feuer rot; Mutant „beliebig viele Kombinationszeichen der Liste hinter einem Träger“ → Zeile Alpha, CGJ, CGJ rot. (Einheitstest der Regel; API-Akzeptanz für die Klasse; Abtastung) Beleg: `EinzeilerFuellzeichenTests` K8 (263 Zeichen × 6 Zellen, Folgen-Tabelle), C1, C2, `FuellzeichenFelderTests.K8_…` (6 + 1 Fälle über die API), Abtastung; Mutanten M17, K8a, K8b rot.

## Betroffene Verzeichnisstruktur

- Regel: `Source/KanbanE.BL/Fremdtext/` (`Zeichenklasse.cs`: feste Listen der Füllzeichen und der Kombinationszeichen, Sichtbarkeit; `Einzeiler.cs`: Trim, Träger der Verbinder-Ausnahme und der Kombinationszeichen).
- Feldregeln: unverändert, sie delegieren schon an den Einzeiler (Titel, Labels, Boardtitel, Klasse, Signal, Anwendung, Person, Benutzer, Key).
- Oberfläche: unverändert, die Feldcodes sind abgebildet (`klassen.js`, `signale.js`, `anwendungen.js`, `api-keys.js`, `board-anlegen.js`).
- Tests: Einheit `KanbanE.BL.Tests/Fremdtext/` (`EinzeilerTests`), Akzeptanz `KanbanE.AcceptanceTests/Testfaelle/Api/` (`EinzeilerregelFelderTests`, `EinzeilerregelAufgabenTests`, Abtastung in `BeschreibungspruefungTests`), Browser `KlassenpflegeBrowserTests`, Architektur `KanbanE.BL.Tests/Architektur/ZeichenklassenTests` (R11).
- Keine Migration.

## Technische Überlegungen

### Ablauf

Vorplanung; welche Bubbles es am Ende werden, entscheidet der entwickler.

1. **Zeichenklasse**
   - 1.1 `IstFuellzeichen(Rune)`: feste Liste U+115F, U+1160, U+3164, U+FFA0, U+2800
   - 1.2 `IstSichtbar` liefert für Füllzeichen `false`
   - 1.3 feste Liste der Kombinationszeichen U+034F, U+17B4, U+17B5, U+180B–U+180D, U+180F, U+FE00–U+FE0F und U+E0100–U+E01EF (Name entscheidet der entwickler)
2. **Einzeiler** `Pruefe(string? roh)`, Reihenfolge wie gebaut
   - 2.1 Zerlegen je `Rune` mit Status (unverändert)
   - 2.2 Verbotsprüfung über den Rohtext; `IstTraeger` schließt Füllzeichen und Kombinationszeichen der Liste aus; ein Kombinationszeichen der Liste ohne tragendes Zeichen unmittelbar davor ist verboten (K8); ein Verbinder hinter einem tragenden Zeichen samt höchstens einem Kombinationszeichen der Liste gilt als getragen (PO Zeile 184)
   - 2.3 NFC (NFC verändert die fünf Zeichen nicht; geprobt mit Unicode 15.1: auch `"\u1100\u1160"` und `"\u115F\u1161"` bleiben unverändert)
   - 2.4 Trim: am Rand Leerraum (`Rune.IsWhiteSpace`) und Füllzeichen entfernen, bis ein anderes Zeichen kommt (ersetzt `string.Trim`)
   - 2.5 mindestens ein sichtbares Zeichen
3. **Feldregeln, Eindeutigkeit, Oberfläche**: unverändert; die getrimmte Speicherform erreicht den eindeutigen Index und meldet dort `*-vergeben`

Datenfluss der WBS (F0020, Vorplanung):

- B0799 Füllzeichen und Kombinationszeichen in der Zeichenregel: Rohtext → gültiger Text oder ungültig (2-4)
- B0800 Einzeilige Felder mit Füllzeichen über die API (2)
- B0801 Eindeutigkeit nach dem Trim (2)
- B0802 Abtastung (d) um Füllzeichen und Kombinationszeichen erweitert (2)
- B0803 Altwerte mit Füllzeichen lesen und ändern (2-4)
- B0804 Zählprobe der Füllzeichen-Altwerte auf der Demo-Datenbank, vom Director ausgeführt (2)
- B0805 R11-Wächter kennt Füllzeichen und Kombinationszeichen (2)

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** nur `Fremdtext/`. Alle einzeiligen Felder delegieren schon dorthin (R00061, R11).

- `Zeichenklasse` (statische Klasse, Operation, pur) — bekommt die festen Listen der Füllzeichen und der Kombinationszeichen.
  - `bool IstFuellzeichen(Rune zeichen)` (nur innerhalb von `Fremdtext/` nötig; öffentlich nur, wenn ein Test es braucht)
- `Einzeiler` (statische Klasse, Operation, pur) — Signatur unverändert, `string? Pruefe(string? roh)`.

### Änderungen an bestehenden Klassen

- `Zeichenklasse.IstSichtbar`: `false` für die fünf Füllzeichen.
- `Einzeiler.Pruefe`: eigener Rand-Trim statt `string.Trim()` (das kennt nur `char.IsWhiteSpace`, die fünf Zeichen sind `Lo` bzw. `So`); `IstTraeger`: kein Füllzeichen und kein Kombinationszeichen der Liste; links vom Verbinder zählt ein tragendes Zeichen auch mit einem Kombinationszeichen der Liste dahinter (`"\u2764\uFE0F\u200D\U0001F525"` bleibt gültig, PO Zeile 184); dazu die Verbotsprüfung „Kombinationszeichen ohne Träger“ neben der Verbinderprüfung.
- `Kommentarpruefung` (mehrzeilig) bleibt unverändert; Füllzeichen in Kommentaren sind nicht Teil dieser Anforderung.

## Tests

Nach der Test-Pyramide. Die Einheitstests der Regel tragen K1 (die Tabelle als datengetriebener Test, je Zeile ein Fall). Die Akzeptanztests über den API-Treiber tragen K2 bis K6. Die Abtastung trägt K3. Ein Integrationstest gegen die echte Test-Datenbank trägt K7. Ein Browsertest deckt nur K7 ab, also den Fehler am Feld für den Altwert (Fehlerpfad durch die Oberfläche, nicht Hot Path). K8 tragen der Einheitstest (Tabelle, je Zeichen der Liste), ein Akzeptanztest der Klasse und die Abtastung. Der Architekturtest R11 (`ZeichenklassenTests`) bekommt je Zeichen der Füllzeichen-Liste und je Bereich der Kombinationszeichen-Liste einen Fall in `R11_die_Pruefung_erkennt_eine_eigene_Zeichenklasse` (B0805).

**Kandidaten für Unit Tests (pure Logik nach IOSP):**
- `Einzeiler`, `Zeichenklasse` — Text rein, Urteil raus; die Tabelle K1 vollständig, dazu die Verbinder-Fälle und Kontrollen.

**Integration:** Lesen und Ändern der Altwerte `alt`, `leer`, `beta` gegen die echte Test-Datenbank (K7). Der eindeutige Index unter `Latin1_General_100_CI_AS_SC` ist der Ort, an dem 409 entsteht; er ist nur dort echt prüfbar.
**E2E:** Klassenvorgabe mit dem Altwert `alt` (409 am Feld) und `leer` (400 am Feld), Farbe bleibt.

## Abhängigkeiten

- Abhängig von: F0019 Zeichenregel nach Unicode-Kategorien (R00061, gruen, auf `main`).
- Blockiert: nichts. Offene Zweige mit eigenen einzeiligen Feldern (`karte/104` R00051, `karte/108` Herkunft) erben die Regel beim Rebase über R11.

## Offene Fragen

Keine. Der product-owner hat die drei Fragen der Detailplanung wie empfohlen entschieden (`AI-Team/po-entscheidungen.md` Zeilen 166–168: Altwert am Rand still gekürzt, `repository` ohne Prüfung und ohne Trim, kein eigener Wortlaut), dazu die Matrixfragen Q1 (Zeile 171, K8) und Q4 (Zeile 172, K2).

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- **Vor dem Merge**: Zählprobe auf `kanbanE_Demo`, vom Director ausgeführt (der entwickler liefert nur die Abfrage bzw. das Zählwerkzeug und fasst die Demo nie an; PO Zeile 169), nur lesend, je Tabelle und Spalte der einzeiligen Felder, geurteilt mit derselben Regel (B0804). Gezählt werden drei Gruppen: Werte nur aus Füllzeichen und Leerraum (künftig 400 beim Ändern), Werte mit Füllzeichen am Rand (künftig gekürzt) und davon die, die nach dem Kürzen mit einem anderen Eintrag zusammenfallen (künftig 409). Die Gruppe (c) wird mit der Kollation des Index gezählt (parametrisierter `SELECT … WHERE <Spalte> = @gekuerzt`, der gekürzte Wert aus dem Einzeiler), Labels nach dem Faltschlüssel innerhalb einer Aufgabe, Keys je Benutzer und nur aktive (Matrix G10). Im Bericht stehen nur Zahlen, nie ein Wert. Alle drei 0 → Merge. Sonst geht ein Bericht an den product-owner vor dem Merge. Kein Löschen, keine Migration.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser ist der Härtungsbefund des security-reviewer an #193: R00061 zählt „sichtbar“ nach Unicode-Kategorien, und die Hangul-Füller (`Lo`) und das Braille-Leerzeichen (`So`) fallen als Buchstabe bzw. Symbol durch, obwohl sie leer dargestellt werden. Dadurch kommt ein leer aussehender Name an der Sichtbarkeitsprüfung vorbei. `"Alpha\u3164"` übersteht zudem den Trim, der nur `char.IsWhiteSpace` kennt, und ist für den eindeutigen Index ein anderer Wert als „Alpha“, sodass ein Doppelgänger entsteht. Wenn die Einzeilerregel diese fünf Zeichen als nicht sichtbar und am Rand als Leerraum behandelt, dann greifen die drei vorhandenen Schranken (Sichtbarkeit → 400, Trim → gleiche Speicherform, eindeutiger Index → 409) ohne neuen Code an den Feldern. Weil alle einzeiligen Felder an die eine Regel delegieren, wirkt die Änderung an einer Datei überall. Die Abtastung über die Feldart zeigt, dass kein Weg ausgelassen ist. Die feste Liste statt Default_Ignorable hält die Regel auf leer dargestellte Buchstaben und Symbole begrenzt. Kombinationszeichen und Variationsselektoren hinter einem tragenden Zeichen (Emoji-Folgen, mongolische Schrift) bleiben deshalb unberührt. Ein Kombinationszeichen der zweiten Liste ohne Träger hielte dagegen den Trim auf und öffnete den Doppelgänger wieder (`"Zeta\u3164\u034F"`); K8 schließt diesen Weg nach derselben Linie wie beim Verbinder.

## Missing-Docs

- Ob die Laufzeit (.NET 10, ICU) die fünf Zeichen bei NFC unverändert lässt, ist hier mit Python `unicodedata` 15.1 geprobt, nicht mit der Laufzeit; der Einheitstest K1 belegt es am Programm.

## Notizen

- Umfang: Hangul-Füller und Braille-Leerzeichen als nicht sichtbar (F0020) = 7 Bubbles: 5 Standard (~2h), 2 unklar (2–4h). Rest: 10h klar + 4–8h unklar · Hypothesen-Zählung (ungemessen).
- Verworfene Alternativen (PO Zeile 165): allgemeine Default_Ignorable-Regel (träfe Variationsselektoren und Kombinationszeichen in Emoji-Folgen und bräuchte eine Unicode-Tabelle außerhalb der Laufzeit); die fünf Zeichen verbieten (träfe legitime Hangul-Jamo-Folgen und Braille-Text in der Mitte).
- Weiche (#222): R00061 ist gebaut, und alle sechs Kriterien sind abgehakt; der PO bestätigt, dass R00061 wörtlich eingehalten ist (Zeile 165). Deshalb ist das kein `aus-bug`. Es ist auch kein `abschliessen` an R00061, denn die Frage stand dort nicht offen, und ein neues, offenes K7 in einer gebauten Anforderung vermischt Gebautes und Neues. Dasselbe Verhalten wird genauer: Ausbaustufe 2 (F0020) derselben Interaction I0208, Anforderung über `aus-slice`.
- Bewusst außerhalb: weitere leer dargestellte Zeichen außerhalb beider Listen (z. B. U+FFF0–U+FFF8, Private Use) und ein Kombinationszeichen der Liste hinter einem tragenden Zeichen (`"Alpha\u17B4"` neben „Alpha“) — Restrisiko C4/C5 der Angriffsmatrix (PO Zeile 171); mehrzeilige Texte (Kommentar, Beschreibung, Info-Text); Suchtexte der `GET`-Parameter.
- Herkunft: Karte #222 aus PO-Entscheidung #193 (Härtung im Bericht 193-security-reviewer-1); Label `sicherheit` (Täuschung über leer dargestellte Zeichen, Eindeutigkeit). Der security-reviewer schreibt vor dem Bau die Angriffsmatrix; ihre Fälle werden Akzeptanzkriterien.
