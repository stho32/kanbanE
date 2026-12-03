---
id: R00081
status: Neu
datum: 2026-12-03
---

# R00081: Hangul-Füller und Braille-Leerzeichen in einzeiligen Feldern als nicht sichtbar

## Beschreibung

Die Einzeilerregel (R00061) verlangt in jedem einzeiligen Namen, Titel und jeder Bezeichnung mindestens ein sichtbares Zeichen und entfernt Leerraum am Rand. Fünf Zeichen werden heute als sichtbar gezählt, obwohl sie leer dargestellt werden: die Hangul-Füller U+115F, U+1160, U+3164, U+FFA0 und das Braille-Leerzeichen U+2800. Deshalb entsteht heute eine Person, deren Name nur aus `"\u3164"` besteht (in der Liste eine leere Zeile), und neben der Klasse „Alpha“ eine zweite Klasse `"Alpha\u3164"`, die genauso aussieht. Künftig zählen diese fünf Zeichen als nicht sichtbar: Ein Wert nur daraus wird wie ein leerer Wert mit dem Code des Felds abgewiesen. Am Rand werden sie wie Leerraum entfernt, sodass `"Alpha\u3164"` zu „Alpha“ wird und an die Eindeutigkeit stößt (409). In der Mitte bleiben sie erlaubt (PO-Entscheidung #193, `AI-Team/po-entscheidungen.md` Zeile 165).

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 2 „Benutzer mit Rechten je Board“: ein Name, der leer aussieht oder einem anderen gleicht, verschleiert, wer was getan hat; Zielbild 1: eine Regel, gleich für Weboberfläche und REST-API.

**Feste Liste, eine Stelle.** Die fünf Zeichen stehen als feste Liste im Topic Fremdtext (`KanbanE.BL/Fremdtext/`, ADR-0052 Teil 2). Eine allgemeine Default_Ignorable-Regel gilt ausdrücklich nicht (PO Zeile 165). Steuer-, Zeilentrenner- und Formatzeichen bleiben verboten wie in R00061, und die ZWJ/ZWNJ-Ausnahme bleibt bestehen. Längen, Eindeutigkeit und Fehlercodes der Felder ändern sich nicht. Es gibt keinen neuen Code und keinen neuen Wortlaut.

### Domänenbezug
- [Person](../Dokumentation/Domaenenwissen/D00040-person.md)
- [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)

## User Stories

Die fünf Zeichen stehen hier in der Schreibweise `\uXXXX`; gemeint ist jeweils das eine Zeichen. „ㅤ“ im Fließtext ist U+3164.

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

Als Superadmin möchte ich, dass „Alphaㅤ“ als „Alpha“ gilt, damit neben der Klasse „Alpha“ keine zweite Klasse entsteht, die genauso aussieht.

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
- Gilt für dieselben einzeiligen Felder wie R00061: Aufgabe `titel` und `labels`, Board `titel`, Klassen- und Signal-`bezeichnung`, Anwendung `name`, Person- und Benutzer-`name` und Key-`name`. `repository` bleibt ohne Sichtbarkeitsprüfung und ohne Trim (Verweis, nicht Anzeige; R00061).
- Eindeutigkeit prüft den getrimmten Wert. Damit treffen Klassen- und Signalbezeichnung, Anwendungsname und Key-Name (je Benutzer) mit Füllzeichen am Rand auf 409 mit dem bestehenden Code `*-vergeben`. Labels einer Aufgabe fasst der Faltschlüssel zusammen (`["ui", "ui\u3164"]` → ein Label „ui“).
- Gespeicherte Altwerte werden nicht migriert, beim Lesen nicht geprüft und unverändert als Text angezeigt. Werden sie unverändert erneut gesendet (PUT von Klasse, Signal oder Anwendung; PATCH `labels` mit der ganzen Liste), gelten sie als neuer Wert. Nur Füllzeichen ergeben 400 mit dem Feldcode. Füllzeichen am Rand werden entfernt und können dabei 409 auslösen. Ohne Kollision wird der gekürzte Wert gespeichert.
- Die Regel steht an genau einer Stelle (`Fremdtext/`, R11). Mehrzeilige Texte und Geheimnisse bleiben unberührt.

## Nicht-funktionale Anforderungen

- Sicherheit: kein Weg nimmt in einem einzeiligen Feld außer `repository` einen Wert an, der nur aus Füllzeichen und Leerraum besteht. Belegt wird das durch eine Abtastung über alle Wege. Abweisungen protokollieren die Ursache, nie den Text (Leitplanke 11).
- Benutzerfreundlichkeit: jede Abweisung steht am Feld, und die Eingabe bleibt stehen. Die Wortlaute bleiben wie gebaut.
- Performance: eine Liste von fünf Zeichen je Codepunkt, keine messbare Wirkung (Leitplanke 12).

## Akzeptanzkriterien

Je Kriterium steht die vorgeschlagene Testebene in Klammern; der entwickler nennt die gewählte im Bericht. Die Angaben „heute …“ sind aus `Einzeiler.cs` und `Zeichenklasse.cs` (Stand `karte/222` = `main` 1e349250) und aus einer Kollationsprobe des planer begründet: In `Latin1_General_100_CI_AS_SC`, `CI_AI_SC` und `BIN2` sind `"Alpha"` + jedes der fünf Zeichen und `"Al\u3164pha"` von „Alpha“ verschieden, ein eindeutiger Index weist sie also heute nicht ab. Am Programm sind sie nicht nachgeprobt; der Test zuerst zeigt sie rot.

### Zeichentabelle (Regel)

| Zeichen | allein `"X"` | Rand `"AlphaX"`, `"XAlpha"`, `" X Alpha X "` | Mitte `"AlXpha"` |
|---|---|---|---|
| U+115F Hangul Choseong Filler | ungültig (heute gültig) | „Alpha“ (heute unverändert) | unverändert |
| U+1160 Hangul Jungseong Filler | ungültig | „Alpha“ | unverändert |
| U+3164 Hangul Filler | ungültig | „Alpha“ | unverändert |
| U+FFA0 Halfwidth Hangul Filler | ungültig | „Alpha“ | unverändert |
| U+2800 Braille Pattern Blank | ungültig | „Alpha“ | unverändert |

- [ ] **K1** Gegeben die Zeichentabelle, wenn die Einzeilerregel jede Zelle prüft, dann ist das Ergebnis wie in der Tabelle; außerdem ist `"\u115F\u1160\u3164\uFFA0\u2800"` ungültig, `" \u3164 "` ungültig, `"\u3164\u200DAlpha"`, `"Alpha\u200D\u3164"` und `"Al\u3164\u200Dpha"` sind ungültig (Füllzeichen trägt keinen Verbinder), und `"Alpha"`, `"👨\u200D👩"`, `"می\u200Cخواهم"` sowie `"\u1100\u1161"` (ein Jamo-Paar ohne Füller) bleiben wie in R00061. Mutant „Füllzeichen wieder sichtbar“ → Zeile „allein“ rot; Mutant „Trim nur `string.Trim`“ → Spalte „Rand“ rot. (Einheitstest der Regel)

### Nur Füllzeichen
- [ ] **K2** Gegeben der Superadmin mit 12 Personen und `mi` mit `entwicklung#1` „Login reparieren“ und 2 Boards, wenn der Personenname `"\u3164"`, der Name des eigenen Keys `"\u2800"`, der Aufgabentitel `"\uFFA0"` (beim Anlegen und beim Ändern), das Label `"\u115F"`, der Boardtitel `"\u1160"` oder die Klassen-, Signal- bzw. Anwendungsbezeichnung `"\u3164\u3164"` gesendet wird, dann kommt je 400 mit dem Code des Felds (`name.ungueltig`, `titel.ungueltig`, `labels.ungueltig`, `board.titel-ungueltig`, `klasse.bezeichnung-ungueltig`, `signal.bezeichnung-ungueltig`, `anwendung.name-ungueltig`), heute je 2xx. Es bleiben 12 Personen und 2 Boards, die Zahl der Keys, Klassen, Signale und Anwendungen ist unverändert, und `entwicklung#1` heißt weiter „Login reparieren“. Mit „Probe“ wird jedes Feld angenommen. (API-Akzeptanz)
- [ ] **K3** Gegeben die Beispieltabelle der Beschreibungsprüfung mit jedem Zeichenkettenfeld der Art `einzeilig` an jedem Weg mit Körper, wenn ein Feld außer `repository` `"\u3164"`, `"\u2800"`, `"\uFFA0"` oder `"\u115F\u1160"` trägt, dann ist jede Antwort 400 mit einem Code `*.ungueltig` dieses Felds, nie 2xx, nie 5xx. Gezählt wird „jedes Feld geprobt“, und `repository` steht als benannte Ausnahme mit Grund in der Abtastung. Mutant „Füllzeichen wieder sichtbar“ → rot. (Akzeptanz-Abtastung, erweitert die Abtastung (d) aus R00061 K5)

### Rand und Eindeutigkeit
- [ ] **K4** Gegeben der Superadmin mit der Klasse „Alpha“, dem Signal „Alpha“, der Anwendung „Alpha“ und einem eigenen Key „Alpha“, wenn er eine Klasse `"Alpha\u3164"`, ein Signal `"\u2800Alpha"`, eine Anwendung `"Alpha\uFFA0"` bzw. einen Key `"Alpha\u115F"` anlegt oder eine zweite Klasse „Beta“ in `"Alpha\u1160"` umbenennt, dann kommt je 409 `klasse.bezeichnung-vergeben`, `signal.bezeichnung-vergeben`, `anwendung.name-vergeben` bzw. `key.name-vergeben`, heute je 2xx und ein zweiter, gleich aussehender Eintrag. Die Zahl der Einträge bleibt, und „Beta“ heißt weiter „Beta“. (API-Akzeptanz)
- [ ] **K5** Gegeben der Superadmin und `mi`, wenn der Personenname `"Alpha\u2800"`, der Aufgabentitel `" \u3164Login reparieren\u3164 "` und die Labels `["ui", "ui\u3164"]` gesendet werden, dann entstehen sie und werden als „Alpha“, „Login reparieren“ und genau ein Label „ui“ gelesen (5 Codepunkte, 16, 1 Label). (API-Akzeptanz)

### Mitte
- [ ] **K6** Gegeben die Klasse „Alpha“, wenn der Superadmin eine Klasse `"Al\u3164pha"` und `mi` die Aufgabe `"⠁\u2800⠃ Blindenschrift"` anlegt, dann entstehen beide (201) und werden Zeichen für Zeichen unverändert gelesen; die Klasse „Alpha“ bleibt daneben bestehen (2 Klassen mit diesen Bezeichnungen). (API-Akzeptanz)

### Altwerte
- [ ] **K7** Gegeben die Klassen `alpha` „Alpha“, `alt` `"Alpha\u3164"` (Farbe „amber“) und `leer` `"\u3164"` (Farbe „amber“) aus der Vorversion (im Test per SQL in der Test-Datenbank gesetzt), wenn der Superadmin die Klassenvorgabe liest, dann kommen beide Bezeichnungen Zeichen für Zeichen unverändert und werden als Text angezeigt. Speichert er `alt` mit unveränderter Bezeichnung und Farbe „blue“, kommt 409 `klasse.bezeichnung-vergeben`. Bei `leer` kommt 400 `klasse.bezeichnung-ungueltig`. Die Maske zeigt den Fehler je am Feld „Bezeichnung“, und die Farbe bleibt „amber“. Mit „Alpha alt“ bzw. „Leer“ gelingt es. Eine Klasse `beta` `"Beta\u2800"` ohne Kollision wird mit Farbe „blue“ gespeichert und danach als „Beta“ gelesen. (Integration gegen die echte Test-Datenbank für Lesen und Ändern; Browser für den Fehler am Feld, Fehlerpfad durch die Oberfläche)

## Betroffene Verzeichnisstruktur

- Regel: `Source/KanbanE.BL/Fremdtext/` (`Zeichenklasse.cs`: feste Liste, Sichtbarkeit; `Einzeiler.cs`: Trim, Träger der Verbinder-Ausnahme).
- Feldregeln: unverändert, sie delegieren schon an den Einzeiler (Titel, Labels, Boardtitel, Klasse, Signal, Anwendung, Person, Benutzer, Key).
- Oberfläche: unverändert, die Feldcodes sind abgebildet (`klassen.js`, `signale.js`, `anwendungen.js`, `api-keys.js`, `board-anlegen.js`).
- Tests: Einheit `KanbanE.BL.Tests/Fremdtext/` (`EinzeilerTests`), Akzeptanz `KanbanE.AcceptanceTests/Testfaelle/Api/` (`EinzeilerregelFelderTests`, `EinzeilerregelAufgabenTests`, Abtastung in `BeschreibungspruefungTests`), Browser `KlassenpflegeBrowserTests`.
- Keine Migration.

## Technische Überlegungen

### Ablauf

Vorplanung; welche Bubbles es am Ende werden, entscheidet der entwickler.

1. **Zeichenklasse**
   - 1.1 `IstFuellzeichen(Rune)`: feste Liste U+115F, U+1160, U+3164, U+FFA0, U+2800
   - 1.2 `IstSichtbar` liefert für Füllzeichen `false`
2. **Einzeiler** `Pruefe(string? roh)`, Reihenfolge wie gebaut
   - 2.1 Zerlegen je `Rune` mit Status (unverändert)
   - 2.2 Verbotsprüfung über den Rohtext; `IstTraeger` schließt Füllzeichen aus
   - 2.3 NFC (NFC verändert die fünf Zeichen nicht; geprobt mit Unicode 15.1: auch `"\u1100\u1160"` und `"\u115F\u1161"` bleiben unverändert)
   - 2.4 Trim: am Rand Leerraum (`Rune.IsWhiteSpace`) und Füllzeichen entfernen, bis ein anderes Zeichen kommt (ersetzt `string.Trim`)
   - 2.5 mindestens ein sichtbares Zeichen
3. **Feldregeln, Eindeutigkeit, Oberfläche**: unverändert; die getrimmte Speicherform erreicht den eindeutigen Index und meldet dort `*-vergeben`

Datenfluss der WBS (F0020, Vorplanung):

- B0799 Füllzeichen in der Zeichenregel: Rohtext → gültiger Text oder ungültig (2-4)
- B0800 Einzeilige Felder mit Füllzeichen über die API (2)
- B0801 Eindeutigkeit nach dem Trim (2)
- B0802 Abtastung (d) um die Füllzeichen erweitert (2)
- B0803 Altwerte mit Füllzeichen lesen und ändern (2-4)
- B0804 Zählprobe der Füllzeichen-Altwerte auf der Demo-Datenbank (2)

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** nur `Fremdtext/`. Alle einzeiligen Felder delegieren schon dorthin (R00061, R11).

- `Zeichenklasse` (statische Klasse, Operation, pur) — bekommt die feste Liste der Füllzeichen.
  - `bool IstFuellzeichen(Rune zeichen)` (nur innerhalb von `Fremdtext/` nötig; öffentlich nur, wenn ein Test es braucht)
- `Einzeiler` (statische Klasse, Operation, pur) — Signatur unverändert, `string? Pruefe(string? roh)`.

### Änderungen an bestehenden Klassen

- `Zeichenklasse.IstSichtbar`: `false` für die fünf Füllzeichen.
- `Einzeiler.Pruefe`: eigener Rand-Trim statt `string.Trim()` (das kennt nur `char.IsWhiteSpace`, die fünf Zeichen sind `Lo` bzw. `So`); `IstTraeger`: kein Füllzeichen.
- `Kommentarpruefung` (mehrzeilig) bleibt unverändert; Füllzeichen in Kommentaren sind nicht Teil dieser Anforderung.

## Tests

Nach der Test-Pyramide. Die Einheitstests der Regel tragen K1 (die Tabelle als datengetriebener Test, je Zeile ein Fall). Die Akzeptanztests über den API-Treiber tragen K2 bis K6. Die Abtastung trägt K3. Ein Integrationstest gegen die echte Test-Datenbank trägt K7. Ein Browsertest deckt nur K7 ab, also den Fehler am Feld für den Altwert (Fehlerpfad durch die Oberfläche, nicht Hot Path).

**Kandidaten für Unit Tests (pure Logik nach IOSP):**
- `Einzeiler`, `Zeichenklasse` — Text rein, Urteil raus; die Tabelle K1 vollständig, dazu die Verbinder-Fälle und Kontrollen.

**Integration:** Lesen und Ändern der Altwerte `alt`, `leer`, `beta` gegen die echte Test-Datenbank (K7). Der eindeutige Index unter `Latin1_General_100_CI_AS_SC` ist der Ort, an dem 409 entsteht; er ist nur dort echt prüfbar.
**E2E:** Klassenvorgabe mit dem Altwert `alt` (409 am Feld) und `leer` (400 am Feld), Farbe bleibt.

## Abhängigkeiten

- Abhängig von: F0019 Zeichenregel nach Unicode-Kategorien (R00061, gruen, auf `main`).
- Blockiert: nichts. Offene Zweige mit eigenen einzeiligen Feldern (`karte/104` R00051, `karte/108` Herkunft) erben die Regel beim Rebase über R11.

## Offene Fragen

Keine Frage hält den Bau auf; bis zur Antwort des product-owner gilt jeweils die Empfehlung (WBS, Abschnitt „Offene Fragen“, F0020).

- Altwert mit Füllzeichen am Rand ohne Kollision wird beim nächsten Speichern still gekürzt (`"Beta\u2800"` → „Beta“, K7). Empfehlung: so lassen, wie Leerzeichen am Rand heute.
- `repository` bleibt ohne Sichtbarkeitsprüfung (`"\u3164"` als Repository bleibt möglich). Empfehlung: ja, Verweis statt Anzeige wie in R00061.
- Wortlaute: kein eigener Text für „nur Füllzeichen“, es bleibt beim bestehenden Feldwortlaut. Empfehlung: ja, PO Zeile 165 sagt „Feldcode wie bei leerem Wert“.

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- **Vor dem Merge**: Zählprobe auf `kanbanE_Demo`, nur lesend, je Tabelle und Spalte der einzeiligen Felder, geurteilt mit derselben Regel (B0804). Gezählt werden drei Gruppen: Werte nur aus Füllzeichen und Leerraum (künftig 400 beim Ändern), Werte mit Füllzeichen am Rand (künftig gekürzt) und davon die, die nach dem Kürzen mit einem anderen Eintrag zusammenfallen (künftig 409). Alle drei 0 → Merge. Sonst geht ein Bericht an den product-owner vor dem Merge. Kein Löschen, keine Migration.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser ist der Härtungsbefund des security-reviewer an #193: R00061 zählt „sichtbar“ nach Unicode-Kategorien, und die Hangul-Füller (`Lo`) und das Braille-Leerzeichen (`So`) fallen als Buchstabe bzw. Symbol durch, obwohl sie leer dargestellt werden. Dadurch kommt ein leer aussehender Name an der Sichtbarkeitsprüfung vorbei. „Alphaㅤ“ übersteht zudem den Trim, der nur `char.IsWhiteSpace` kennt, und ist für den eindeutigen Index ein anderer Wert als „Alpha“, sodass ein Doppelgänger entsteht. Wenn die Einzeilerregel diese fünf Zeichen als nicht sichtbar und am Rand als Leerraum behandelt, dann greifen die drei vorhandenen Schranken (Sichtbarkeit → 400, Trim → gleiche Speicherform, eindeutiger Index → 409) ohne neuen Code an den Feldern. Weil alle einzeiligen Felder an die eine Regel delegieren, wirkt die Änderung an einer Datei überall. Die Abtastung über die Feldart zeigt, dass kein Weg ausgelassen ist. Die feste Liste statt Default_Ignorable hält die Regel auf leer dargestellte Buchstaben und Symbole begrenzt. Kombinationszeichen und Variationsselektoren in Emoji-Folgen bleiben deshalb unberührt.

## Missing-Docs

- Ob die Laufzeit (.NET 10, ICU) die fünf Zeichen bei NFC unverändert lässt, ist hier mit Python `unicodedata` 15.1 geprobt, nicht mit der Laufzeit; der Einheitstest K1 belegt es am Programm.

## Notizen

- Umfang: Hangul-Füller und Braille-Leerzeichen als nicht sichtbar (F0020) = 6 Bubbles: 4 Standard (~2h), 2 unklar (2–4h). Rest: 8h klar + 4–8h unklar · Hypothesen-Zählung (ungemessen).
- Verworfene Alternativen (PO Zeile 165): allgemeine Default_Ignorable-Regel (träfe Variationsselektoren und Kombinationszeichen in Emoji-Folgen und bräuchte eine Unicode-Tabelle außerhalb der Laufzeit); die fünf Zeichen verbieten (träfe legitime Hangul-Jamo-Folgen und Braille-Text in der Mitte).
- Weiche (#222): R00061 ist gebaut, und alle sechs Kriterien sind abgehakt; der PO bestätigt, dass R00061 wörtlich eingehalten ist (Zeile 165). Deshalb ist das kein `aus-bug`. Es ist auch kein `abschliessen` an R00061, denn die Frage stand dort nicht offen, und ein neues, offenes K7 in einer gebauten Anforderung vermischt Gebautes und Neues. Dasselbe Verhalten wird genauer: Ausbaustufe 2 (F0020) derselben Interaction I0208, Anforderung über `aus-slice`.
- Bewusst außerhalb: weitere leer dargestellte Zeichen außerhalb der Liste (z. B. U+034F, U+17B4/U+17B5, Variationsselektoren am Rand) — Restrisiko für die Angriffsmatrix; mehrzeilige Texte (Kommentar, Beschreibung, Info-Text); Suchtexte der `GET`-Parameter.
- Herkunft: Karte #222 aus PO-Entscheidung #193 (Härtung im Bericht 193-security-reviewer-1); Label `sicherheit` (Täuschung über leer dargestellte Zeichen, Eindeutigkeit). Der security-reviewer schreibt vor dem Bau die Angriffsmatrix; ihre Fälle werden Akzeptanzkriterien.
