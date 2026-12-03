---
id: R00060
status: Neu
datum: 2026-12-03
---

# R00060: Ungültiges Unicode an der JSON-Tür abweisen

## Beschreibung

Ein Aufrufer der API — meist ein Agent, dessen Bibliothek ein Emoji mitten im Ersatzzeichenpaar abgeschnitten hat — schickt einen JSON-Körper, in dem ein einzelnes Ersatzzeichen (Surrogat) steht: als Wert, in einer Liste, als Feldname oder als rohe UTF-8-Bytes. Heute antwortet kanbanE darauf je nach Weg mit 500 `server.fehler`, mit einem Feldcode oder mit 400 `anfrage.ungueltig`. Künftig gilt an jedem Weg mit Körper dasselbe: 400 `anfrage.ungueltig`, nichts wird geschrieben, und ein neuer Weg, der seinen Körper an der gemeinsamen Lesestelle vorbei liest, macht das Gate rot.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 „Weboberfläche und REST-API gleichberechtigt“ und Leitplanke 6 „Mensch und Agent arbeiten gleichberechtigt“: Agenten schreiben über dieselbe API, fremde Bibliotheken und abgeschnittene Texte sind dort erwartbar; Leitplanke 7 (keine halbe Schreibaktion) und Leitplanke 11 (Abweisung mit Ursache, nie mit Inhalt).

**Der Körper ist kein Text, nicht ein Feld ist falsch.** Ein einzelnes Ersatzzeichen macht den ganzen Körper ungültig (RFC 7493 I-JSON §2.1) — nur für Ersatzzeichen; Nichtzeichen lässt die Tür durch (PO 2026-12-03, ADR-0052) —, so wie unlesbares JSON. Deshalb gibt es dafür keinen Feldcode mehr — auch nicht in den Feldern, die bisher einen nannten (`titel.ungueltig`, `info.text-ungueltig`, `beschreibung.ungueltig`). Entschieden vom product-owner am 2026-12-03 (`AI-Team/po-entscheidungen.md`, Zeile 143). Die Oberfläche kann einen solchen Text nie erzeugen; betroffen sind nur API-Clients.

### Domänenbezug
- [Weg (API)](../Dokumentation/Domaenenwissen/D00052-weg-api.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)
- [Protokollzeile](../Dokumentation/Domaenenwissen/D00024-protokollzeile.md)
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md)

## User Stories

### US-1
**Ein abgeschnittenes Emoji legt nichts halb an**

Als Agent `entw`, der sich als `st` anmeldet (Sitzung) und Aufgaben auf „Entwicklung“ anlegt, möchte ich bei einem kaputten Text eine klare Abweisung statt eines Serverfehlers, damit ich den Fehler bei mir suche und sicher bin, dass nichts halb angelegt ist.

**Szenario: Ersatzzeichen in der Liste der Zuständigen**
- **Gegeben** das Board „Entwicklung“ mit 3 Aufgaben und `entw` mit Sitzung von `st`, der das Recht „bearbeiten“ hat
- **Wenn** `entw` eine Aufgabe mit dem Titel „t“ und den Zuständigen `["\ud800"]` anlegt
- **Dann** antwortet kanbanE 400 `anfrage.ungueltig`
- **Und** „Entwicklung“ hat weiter 3 Aufgaben; mit `["mi\ud800"]` ebenso

**Szenario: Ersatzzeichen im Titel**
- **Gegeben** dasselbe Board und dieselbe Sitzung
- **Wenn** `entw` eine Aufgabe mit dem Titel `"\ud800"` anlegt
- **Dann** antwortet kanbanE 400 `anfrage.ungueltig` (bisher `titel.ungueltig`), und es bleiben 3 Aufgaben

**Szenario: Ganzes Emoji geht durch**
- **Gegeben** dasselbe Board und dieselbe Sitzung
- **Wenn** `entw` eine Aufgabe mit dem Titel „😀“ anlegt, einmal maskiert als `"😀"`, einmal roh
- **Dann** entstehen zwei Aufgaben mit dem Titel „😀“

### US-2
**Ein kaputter Feldname bringt den Server nicht aus dem Tritt**

Als Agent `entw` möchte ich, dass auch ein Feldname mit einzelnem Ersatzzeichen oder ein Körper mit rohen ungültigen Bytes abgewiesen wird, damit kein Weg mit 500 antwortet, egal an welcher Stelle der Text kaputt ist.

**Szenario: Feldname vor und hinter dem gesuchten Feld**
- **Gegeben** das Board „Entwicklung“ mit 3 Aufgaben und `entw` mit Sitzung von `st`
- **Wenn** `entw` `{"\ud83d":"a","titel":"t","board":"entwicklung"}` bzw. `{"titel":"t","board":"entwicklung","\ud83d":"a"}` sendet
- **Dann** antwortet kanbanE beide Male 400 `anfrage.ungueltig`, und es bleiben 3 Aufgaben

**Szenario: Eigenen Key mit kaputtem Feldnamen anlegen**
- **Gegeben** `st` hat 2 Keys und ist mit Sitzung angemeldet (der Weg ist nicht key-freigegeben)
- **Wenn** `st` einen Key mit `{"\ud83d":"a","name":"x"}` anlegt
- **Dann** antwortet kanbanE 400 `anfrage.ungueltig` (bisher 500), und `st` hat weiter 2 Keys

### US-3
**Ein neuer Weg fällt auf, bevor er ausgeliefert wird**

Als Betreiber der Instanz möchte ich, dass jeder Weg mit Körper automatisch gegen kaputten Text geprüft wird, damit ein später hinzugefügter Weg nicht wieder mit 500 antwortet und ein 500 im Protokoll weiter einen echten Programmfehler bedeutet.

**Szenario: Weg ohne gemeinsame Lesestelle**
- **Gegeben** ein Weg, der seinen Körper selbst parst, statt die gemeinsame Lesestelle zu nutzen (Mutant)
- **Wenn** das Gate läuft
- **Dann** ist es rot und nennt Datei und Zeile

## Funktionale Anforderungen

- Jeder Weg mit JSON-Körper weist einen Körper, in dem eine Zeichenkette oder ein Feldname kein gültiges Unicode ist (einzelnes Ersatzzeichen maskiert oder als UTF-8-Bytes, vertauschtes Paar, überlanges oder abgeschnittenes UTF-8), mit 400 `anfrage.ungueltig` ab — vor jeder Fachlogik und vor jedem Schreiben.
- Das gilt auch für Felder, die der Weg gar nicht liest, für Listeneinträge und für tief geschachtelte Werte (bis zur Schachtelungsgrenze 64).
- Die bisherigen Feldcodes für ein einzelnes Ersatzzeichen (`titel.ungueltig`, `labels.ungueltig`, `klasse.unbekannt`/`faellig.ungueltig` im PATCH-Weg, `info.text-ungueltig`, `beschreibung.ungueltig`, `aufgabe.ungueltig` der Bewegung) entfallen dafür; für alle übrigen Verstöße gültigen Texts gelten sie unverändert (U+0000 bleibt `info.text-ungueltig` bzw. `beschreibung.ungueltig`).
- Gültige Ersatzzeichenpaare (Zeichen außerhalb der Grundebene wie „😀“) werden maskiert und roh angenommen.
- Zugangsweg der Szenarien: Sitzung. `POST /api/aufgaben`, `PATCH /api/aufgaben/{guid}` und `POST /api/wer/keys` sind nicht key-freigegeben (Key: 403 `anmeldung.sitzung-erforderlich`, `Keyfreigabe.cs`); die Freigabe ändert diese Anforderung nicht. Ein Key kommt nur an Wegen mit Key-Freigabe vor (z. B. `GET /api/wer`, `GET /api/personen`); die Tür prüft jeden Körper gleich, wer ihn schickt.
- Die Abweisung schreibt die Protokollzeile `anfrage.abgewiesen` mit Ursache, nie mit dem Text (Leitplanke 11).
- Jeder Weg, der einen JSON-Körper liest, nutzt die gemeinsame Lesestelle; Ausnahmen sind benannt und begründet (Leser eigener Dokumente aus Programm oder Datenbank).

## Nicht-funktionale Anforderungen

- Sicherheit: kein 5xx aus Fremdtext über alle Wege mit Körper und alle Varianten; Abweisung vor jeder Fachlogik; die Antwort nennt nur den Code, nie den empfangenen Text.
- Performance: ein zusätzlicher Durchlauf über den Körper, begrenzt durch die schon geltende Körpergrenze (16 KiB, Info 128 KiB, Beschreibung 256 KiB) — Arbeit höchstens proportional zur Körpergröße; Leitplanke 12 (API p95 < 300 ms) bleibt.
- Wartbarkeit: die Regel steht an einer Stelle; neue Wege werden durch Architekturtest und Abtastung erfasst, nicht durch Disziplin.

## Akzeptanzkriterien

Je Kriterium steht in Klammern die vorgeschlagene Testebene; der entwickler nennt die gewählte im Bericht. Die Abnahme-Proben des architekt (Übergabe `arch-208/uebergabe-planer.md`) stehen wörtlich in K1 bis K3; sie sind auf Stand 7d33bbc rot. Die Angaben „heute …“ stammen aus der Bestandstabelle der ADR-0052 (Quelltext `main` 4408caf) und aus den Proben von security-reviewer (#201) und architekt; in der Detailplanung nicht am Programm nachgeprobt — der Test zuerst zeigt sie rot.

### Ersatzzeichen im Wert
- [x] **K1** Gegeben das Board `<slug>` mit 3 Aufgaben, wenn `mi` mit Sitzung `POST /api/aufgaben` mit `{"titel":"t","board":"<slug>","zustaendige":["\ud800"]}` bzw. `["mi\ud800"]` sendet, dann 400 `anfrage.ungueltig` (heute 500) und die Aufgabenzahl bleibt 3; mit `{"titel":"\ud800","board":"<slug>"}` 400 `anfrage.ungueltig` (heute `titel.ungueltig`); mit `{"titel":"😀","board":"<slug>"}` maskiert und roh je 201 (3 + 2 = 5 Aufgaben). (API-Akzeptanz; Einheitstest der Tür) Beleg: Akzeptanz `JsontuerTests.Wenn_ein_Agent_ein_abgeschnittenes_Emoji_in_Zustaendigen_oder_Titel_sendet_…`, `…_ein_ganzes_Emoji_maskiert_und_roh_sendet_…`; Einheit `JsonkoerperTests`.

### Ersatzzeichen im Feldnamen und rohe Bytes
- [x] **K2** Gegeben dasselbe Board und `mi` mit Sitzung und 2 Keys, wenn `mi` `{"\ud83d":"a","titel":"t","board":"<slug>"}` oder `{"titel":"t","board":"<slug>","\ud83d":"a"}` an `POST /api/aufgaben` bzw. `{"\ud83d":"a","name":"x"}` an `POST /api/wer/keys` sendet, dann je 400 `anfrage.ungueltig` (heute: Feldname hinter den gesuchten Feldern 500, davor 201 mit angelegter Aufgabe; an `POST /api/wer/keys` 500), die Aufgabenzahl bleibt 3 und `mi` hat 2 Keys; ebenso, wenn der Titel als rohe Bytes `ED A0 80`, überlang `C0 AF` oder abgeschnitten `F0 9F 98` kommt (heute 400 `titel.ungueltig`, Soll `anfrage.ungueltig`). (API-Akzeptanz mit rohem Körper; Einheitstest der Tür) Beleg: `JsontuerTests.Wenn_das_Ersatzzeichen_an_irgendeiner_Stelle_des_Koerpers_steht_…` (B1–B10, roh), `JsontuerEigeneLeserTests.Wenn_mi_einen_Key_mit_kaputtem_Feldnamen_…`.

### Bisherige Feldcodes
- [x] **K3** Gegeben `entwicklung#1` in Stand 1 und das Board mit Info-Text „Hallo“, wenn `mi` mit Sitzung per `PATCH` `titel`, `labels: ["\ud83d"]`, `klasse`, `faellig` oder `beschreibung` mit einem einzelnen `\ud83d` bzw. einen Feldnamen `"\ud83d"` sendet und `st` (Sitzung) den Info-Text `"\ud83d"` setzt, dann je 400 `anfrage.ungueltig` (heute Feldcodes), `entwicklung#1` bleibt in Stand 1 ohne neue Historienzeile und der Info-Text bleibt „Hallo“; U+0000 in Beschreibung bzw. Info-Text bleibt 400 `beschreibung.ungueltig` bzw. `info.text-ungueltig`. (API-Akzeptanz) Beleg: `JsontuerEigeneLeserTests.Wenn_mi_eine_Aufgabe_mit_Ersatzzeichen_…`, `…_Info_Text_…`; Bestandstests `FelderAendernTests`, `BeschreibungAendernTests`, `BoardInfoApiTests` auf `anfrage.ungueltig`.

### Jeder Weg
- [x] **K4** Gegeben jeder Weg mit Körper, den `openapi.json` nennt (21 auf Stand 7d33bbc, gezählt in der Beispieltabelle der Beschreibungsprüfung), im Zustand, in dem sein Beispielkörper angenommen wird, wenn der Körper (a) ein zusätzliches Feld `"\ud800":1`, (b) einen seiner Zeichenkettenwerte (auch einen Listeneintrag) einzeln durch `"\ud800"` ersetzt oder (c) den ersten Zeichenkettenwert als rohe Bytes `ED A0 80` trägt, dann ist jede Antwort 400 `anfrage.ungueltig`, nie 2xx, nie 5xx, und die Lesesicht des Wegs ist unverändert; jedes Zeichenkettenfeld jedes Körperschemas trägt in der Tabelle eine Art (`einzeilig`, `mehrzeilig`, `geheim`, `form`), ein Weg ohne Tabellenzeile oder ein Feld ohne Art macht den Test rot. (Akzeptanztest, Abtastung über alle Wege und alle Zeichenkettenfelder) Beleg: `BeschreibungspruefungTests.Wenn_ein_Agent_an_irgendeinen_Weg_mit_Koerper_ungueltiges_Unicode_sendet_…` (Abtastung über die Beispieltabelle), `…_hat_jedes_Zeichenkettenfeld_eine_Feldart`.

### Neue Wege fallen auf
- [x] **K5** Gegeben der Stand nach dieser Anforderung, wenn ein Endpunkt seinen Körper mit `JsonDocument.Parse`, `Utf8JsonReader`, `JsonNode.Parse`, `JsonSerializer.Deserialize` oder `ReadFromJsonAsync` selbst liest (Mutant) bzw. die Tür abgeschaltet wird (Mutant), dann ist das Gate rot — im ersten Fall der Architekturtest R10 mit Datei und Zeile, im zweiten die Abtastung aus K4. (Architekturtest; Mutationsprobe) Beleg: Architekturtest `JsonleserTests.R10_…` (Mutant „Endpunkt parst selbst“ rot mit Datei und Zeile); Mutant „Tür abgeschaltet“ macht die Abtastung rot (Mutantenprotokoll Lauf 208-entwickler-1).

### Protokoll
- [x] **K6** Gegeben das Board `<slug>`, wenn `mi` eine Aufgabe mit dem Titel `"Zwiebelkuchen\ud800"` anlegt, dann steht im Protokoll eine Zeile `anfrage.abgewiesen` mit Status 400 und Ursache, und das Wort „Zwiebelkuchen“ steht nirgends im Protokoll (Positivkontrolle: derselbe Mitschnitt enthält die Zeile `anfrage.abgewiesen` dieser Anfrage, die Suche läuft also über das richtige Protokoll). (API-Akzeptanz mit Protokollmitschnitt) Beleg: `JsontuerTests.Wenn_Zwiebelkuchen_mit_Ersatzzeichen_im_Titel_oder_Feldnamen_kommt_…`.

## Betroffene Verzeichnisstruktur

- Tür: `Source/KanbanE.Web/Jsonanfrage.cs` (`LiesObjekt`, neu `IstTextgueltig`).
- Wege mit eigenem Leser: `Source/KanbanE.Web/Benutzer/Keyendpunkt.cs`, `Source/KanbanE.Web/Aufgaben/Aenderungsanfrageleser.cs`, `Source/KanbanE.BL/Boards/Rechte/Verwaltung/Stufeneingabe.cs`.
- Architekturtest: `Source/KanbanE.BL.Tests/Architektur/ArchitekturTests.cs` (R10).
- Abtastung: `Source/KanbanE.AcceptanceTests/Testsprache/Api/Beschreibungspruefung.Pflichtfelder.cs` (Feldart), Testfall unter `Source/KanbanE.AcceptanceTests/Testfaelle/Api/`.
- Keine Migration, keine Oberfläche.

## Technische Überlegungen

### Ablauf

Vorplanung nach ADR-0052 Teil 1 (Option 1A) — welche Bubbles es am Ende werden, entscheidet der entwickler.

1. **Körper lesen** `Jsonanfrage.LiesBegrenztAsync` (Grenze unverändert)
2. **Tür** `Jsonanfrage.LiesObjekt(byte[])`
   - 2.1 ein Durchlauf mit `Utf8JsonReader` und denselben `JsonReaderOptions` wie das Parsen; jedes String- und Namens-Token transkodiert
   - 2.2 scheitert eines → `null` → 400 `anfrage.ungueltig`
   - 2.3 sonst `JsonDocument` wie bisher; `GetString`, `Name`, `NameEquals`, `TryGetProperty` können danach nicht mehr werfen
3. **Leser mit eigenem `Utf8JsonReader`** (`Stufeneingabe`): Endpunkt ruft vorher `Jsonanfrage.IstTextgueltig(ReadOnlySpan<byte>)`
4. **Durchsetzung**: R10 (Quelltext), Abtastung (a)–(c) über die Beispieltabelle

Datenfluss der WBS (I0207, Vorplanung):

- B0682 Prüfdurchlauf der Tür: Körper → gültig/ungültig (2-4)
- B0683 `LiesObjekt` geht durch die Tür: Körper-Bytes → `JsonDocument` oder `null` (2)
- B0684 Eigene Leser durch die Tür: `Keyendpunkt`, `Stufeneingabe`, `Aenderungsanfrageleser` (2-4)
- B0685 Architekturtest R10 (2)
- B0686 Feldart je Zeichenkettenfeld in der Beispieltabelle (2)
- B0687 Abtastung (a)–(c) über jeden Weg mit Körper (2-4)
- B0688 Bestandstests auf `anfrage.ungueltig` (2)

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** `Jsonanfrage.LiesObjekt` (alle Wege über die gemeinsame Lesestelle, auf 7d33bbc 21 Aufrufstellen außerhalb der Tests, gezählt per Suche); `Keyendpunkt.LiesName`; der Rechte-Endpunkt vor `Stufeneingabe`; `Aenderungsanfrageleser`.

- `Jsonanfrage` (statische Klasse, Operation, bestehend) — einzige JSON-Tür.
  - `JsonDocument? LiesObjekt(byte[] inhalt)` — Vertrag erweitert: `null` auch bei ungültigem Unicode
  - `bool IstTextgueltig(ReadOnlySpan<byte> inhalt)` — neu, für Leser mit eigenem `Utf8JsonReader`
- Architekturtest R10 (Quelltextregel) — Liste der benannten Ausnahmen mit Grund je Datei.
- Feldart (Aufzählung in der Testsprache) — `einzeilig`, `mehrzeilig`, `geheim`, `form`.

### Änderungen an bestehenden Klassen

- `Aenderungsanfrageleser`: der eigene Schutz für Namen und Werte mit Surrogat (#102) entfällt; Feldcodes nur noch für Verstöße gültigen Texts.
- `Keyendpunkt`: liest über die Tür (heute `feld.Name`, `NameEquals` ungeschützt).
- `Stufeneingabe`: wird erst nach `IstTextgueltig` gerufen; der eigene `catch` darf bleiben, zählt aber nicht als Schutz.
- `Jsonanfrage.Textfeld`: Vertrag unverändert, `catch` bleibt als zweite Schranke.

## Tests

Nach der Test-Pyramide: Einheitstest der Tür ohne Provider (Varianten aus B0682), Akzeptanztests über den API-Treiber mit rohem Körper (K1–K4, K6), Architekturtest (K5). Kein Browsertest: die Oberfläche kann ungültiges Unicode nicht senden.

**Kandidaten für Unit Tests (pure Logik nach IOSP):**
- Prüfdurchlauf der Tür — Bytes rein, Urteil raus, ohne Datenbank und ohne HTTP.

**Integration:** keine eigene; die Tür liegt im Adapter `KanbanE.Web`, den die Testprojekte nicht referenzieren (R2) — daher Akzeptanztest über HTTP.
**E2E:** keiner im Browser.

## Abhängigkeiten

- Abhängig von: I0033 API-Beschreibung lesen (gruen, R00016) — Beispieltabelle der Beschreibungsprüfung.
- Blockiert: I0208 Eine Zeichenregel für einzeilige Namen, Titel und Bezeichnungen (R00061) — braucht die Feldart aus B0686.

## Offene Fragen

- Keine, die den Bau aufhält. Die vier Fragen der ADR-0052 hat der product-owner am 2026-12-03 entschieden (`AI-Team/po-entscheidungen.md`, Zeilen 143–146).

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- Angriffsmatrizen I0101 (C4) und I0176 (C3): die Erwartung „400 mit Feldcode“ für ein einzelnes Ersatzzeichen auf `anfrage.ungueltig` umschreiben (Ablage über den Director).
- Offene Zweige mit Surrogat-Proben (`karte/104`, `karte/105`, `karte/110`, `karte/203`) erwarten nach dem Merge `anfrage.ungueltig` (Bauhinweis an diese Karten).

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser ist ein am echten Programm geprobter 500 bei `POST /api/aufgaben` mit `"zustaendige":["\ud800"]` (Security-Review #201) und dieselbe Lücke für Feldnamen (Code-Review #102). Die Ursache ist nicht ein Feld, sondern die Bibliothek: `GetString`, `Name`, `NameEquals` und `TryGetProperty` werfen bei jedem ungültigen Text, und `TryGetProperty` sucht über alle Feldnamen — ein einziger kaputter Feldname bricht also jede Suche, auch nach einem vorhandenen Feld. Wenn der Körper einmal an der Tür geprüft wird, bevor irgendein Feld gelesen wird, dann kann kein späterer Zugriff mehr werfen, und jeder heutige Weg ist ohne eigene Änderung geschützt — das ersetzt fünf verstreute, unvollständige Fänge durch einen Ort. Weil R10 und die Abtastung neue Wege von selbst erfassen, bleibt der Schutz auch für Wege, die nach dieser Karte entstehen; ein 500 im Protokoll bedeutet dann wieder einen Programmfehler und nicht einen kaputten Agenten-Text.

## Missing-Docs

- Verhalten von `System.Text.Json` bei ungepaarten Ersatzzeichen ist nur durch die Bibliotheksprobe des architekt (SDK 10.0.100, ADR-0052 „Erprobt“) belegt, nicht durch die offizielle Dokumentation.

## Notizen

- Umfang: Ungültiges Unicode an der JSON-Tür abweisen (I0207) = 7 Bubbles: 4 Standard (~2h), 3 unklar (2–4h). Rest: 8h klar + 6–12h unklar · Richtwerte (ungemessen).
- Verworfene Alternativen (ADR-0052): sichere Lesefunktionen je Zugriff (jede Suche bricht, sobald irgendein Name ein Surrogat trägt); Ausnahme in der Middleware übersetzen (`InvalidOperationException` mehrdeutig, kann nach Teilen der Fachlogik fliegen); typisierte Anfragen über `JsonSerializer` (verliert fehlt/`null`/Doppelfeld, Umbau aller Wege).
- Bewusst außerhalb: Nichtzeichen (U+FFFE, U+FFFF, U+FDD0–U+FDEF, U+nFFFE/F): kein Fehler an der Tür; ein Körper mit `a￿` in einem Feld, das sonst gültig ist, wird angenommen (kein 400 `anfrage.ungueltig`, kein 500). Die Abtastung (K4) führt sie nicht als Abweisfall. Zeichenregel für einzeilige Felder (Bidi, unsichtbare Zeichen) — R00061; Ersatzzeichen in Adresse oder Abfrageparameter (Matrix-Kandidat M7, ASP.NET dekodiert zu U+FFFD — Vermutung).
- Berichtigung Karte #208 (Lauf 208-planer-3, `anforderung_falsch` aus dem Entwicklertest): Zugangsweg der Szenarien US-1 und US-2 von „Key“ auf „Sitzung“ gestellt; Kriterien und Erwartungswerte unverändert, Key-Freigabe unverändert.
- Herkunft: Karte #208; Labels `sicherheit` (Eingabe von außen, 500 durch jeden Key-Inhaber erreichbar), `fehlerpfad` (neuer 400-Pfad statt 500, Protokollzeile `anfrage.abgewiesen`), `architektur` (Durchsetzungsregel R10, einzige Lesestelle in A00003).
