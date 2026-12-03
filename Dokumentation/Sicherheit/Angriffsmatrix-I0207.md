# Angriffsmatrix I0207 — Ungültiges Unicode an der JSON-Tür abweisen

**Karte**: #208 · **Anforderung**: [R00060](../../Anforderungen/R00060-ungueltiges-unicode-an-der-json-tuer-abweisen.md) (K1–K6) · **Grundlage**: [ADR-0052](../ADRs/0052-texteingaben-haerten-json-tuer-weist-ungueltiges-unicode-vor-jedem-feldzugriff-ab-eine-einzeilerregel-im-topic-fremdtext-abtastung-ueber-jeden-weg-mit-koerper.md) Teil 1, [X00014](../Architektur/Aspekte/X00014-texteingaben-an-der-grenze.md), WBS I0207 B0682–B0688, PO-Entscheidungen 2026-12-03 (`AI-Team/po-entscheidungen.md`, Zeilen 143–147)
**Stand**: `karte/208` @ `942948d` (vor dem Bau) · **Verfasst**: security-reviewer, Lauf 208-security-reviewer-1, 2026-12-03
**Zweck**: Abnahme für den Bau. Jede Zeile ist ein Test, den der entwickler zuerst baut (Gegeben → Anfrage → Erwartet). Die Zeilen decken die **Klasse** ab: Wo eine Zeile „je Variante“ oder „je Weg“ sagt, ist die ganze Liste ein Testfall mit Aufzählung, kein Beispiel.

## Schutzziel

1. **Verfügbarkeit und Aussagekraft**: Fremdtext erzeugt nie 5xx. Jede Ausnahme aus `System.Text.Json` wegen ungültigen Unicodes ist an der Tür ausgeschlossen, bevor ein Feld gelesen wird. Ein 500 im Protokoll bedeutet danach wieder einen Programmfehler.
2. **Integrität**: Ein Körper mit ungültigem Unicode verändert nichts, egal an welcher Stelle der Text kaputt ist (Wert, Liste, Feldname, ungelesenes Feld, Tiefe, Doppelfeld). Heute legt kanbanE in fünf geprobten Varianten trotzdem eine Aufgabe an (Zeilen B3, B5, B6, B7, B8).
3. **Keine Arbeit vor dem Recht, kein Orakel**: Die Tür läuft nach 401, 403 (Herkunft, Sitzungspflicht, Passwortpflicht), 415 und 413. Ihr Urteil hängt nur an den Bytes des Körpers und nie an Board, Recht oder Bestand.
4. **Protokoll ohne Fremdtext** (Leitplanke 11): Die Abweisung erzeugt `anfrage.abgewiesen` mit Status und Grund, nie mit dem Text.
5. **Rückwärtsverträglichkeit**: Gültiger Text (Emoji maskiert und roh, Kombinationszeichen, NFD, U+0000 mit Feldcode) antwortet wie heute, und die Lesesicht ist byte-gleich.

## Akteure

| Kürzel | Wer | Zugang |
|---|---|---|
| A0 | ohne Sitzung und ohne Key; auch für `POST /api/sitzung` (anonym) und `POST /api/einrichtung/*` (nur während der Einrichtung anonym) | — |
| A1 | Agent mit Key eines Benutzers **ohne** Recht auf das Ziel-Board (niedrigste Rolle) | Key |
| A3 | Agent mit Key bzw. Benutzer mit Sitzung und Recht `bearbeiten` auf `<slug>` | Key oder Sitzung |
| SA | Superadmin mit Sitzung (Kontrolle; Wege, die nur er nutzen darf) | Sitzung |

## Linien

- **L1 Einheit**: `Jsonanfrage.LiesObjekt(byte[])` bzw. `Jsonanfrage.IstTextgueltig(ReadOnlySpan<byte>)`, ohne Provider. Erwartet wird `null` bzw. `false` (ungültig) oder ein Dokument bzw. `true` (gültig).
- **L2 Instanz**: HTTP über den API-Treiber der Akzeptanztests mit **rohem Körper** (Bytes, nicht über einen JSON-Serialisierer, der Surrogate selbst ersetzen oder werfen würde). Der echte Einstieg samt Middleware-Kette (Herkunft, Anmeldepflicht, Fehlerprotokoll, Anfragekontext) wird durchlaufen.
- **L3 Proxy**: nicht im Projekt (Kestrel direkt), daher nicht abgedeckt.

**heute** = am 2026-12-03 an einer eigenen Instanz geprobt: Stand `942948d`, eigener Build, eigene Test-Datenbank, Port frei. Nie gegen `kanbanE_Demo`. Ausnahmen sind ausdrücklich als „Bibliothek“ (Probe von `System.Text.Json`, SDK 10.0.100) oder „begründet“ (aus dem Code) markiert.

**Kontrollpaar** (vor jeder Gruppe, heute und danach gleich): A3 `POST /api/aufgaben` mit `{"titel":"t","board":"<slug>"}` → **201**, Aufgabenzahl +1 (heute 201). Wer die Tür so baut, dass auch diese Zeile 400 wird, misst nichts.

Für die Bestandsprüfung gilt in allen Zeilen: Bei „Bestand gleich“ ist die Lesesicht des Wegs vor und nach der Anfrage gleich (Aufgabenzahl bzw. `GET` des Objekts samt Version), und es entsteht keine Historienzeile.

## A — Varianten der Ungültigkeit (Klasse: kein gültiges Unicode)

Muss. Ein Testfall je Linie, der über die ganze Liste aufzählt. In L1 steht die Variante als Wert `{"t":"…"}` und als Feldname `{"…":1,"t":"a"}`. In L2 steht sie in `titel` von `POST /api/aufgaben` (A3, `board` gültig).

| # | Variante (escaped = `\uXXXX` im JSON, roh = Bytes) | L1 | L2 danach | L2 heute (Titel) |
|---|---|---|---|---|
| A1 | escaped hoher Teil allein `\ud800`, `\ud83d` | ungültig | 400 `anfrage.ungueltig`, Bestand gleich | 400 `titel.ungueltig` |
| A2 | escaped niedriger Teil allein `\udc00`, `\ude00` | ungültig | 400 `anfrage.ungueltig` | `titel.ungueltig` (Bibliothek: wirft) |
| A3 | vertauschtes Paar `\ude00\ud83d` | ungültig | 400 `anfrage.ungueltig` | wie A2 |
| A4 | hoher Teil + Nicht-Surrogat `\ud83dA`; hoher Teil am Ende `a\ud83d` | ungültig | 400 `anfrage.ungueltig` | wie A2 |
| A5 | gemischt: escaped `\ud83d` + roh `ED B8 80` (CESU-Hälfte) | ungültig | 400 `anfrage.ungueltig` | wie A2 |
| A6 | roh `ED A0 80` (Surrogat als UTF-8) | ungültig | 400 `anfrage.ungueltig` | 400 `titel.ungueltig` |
| A7 | roh CESU-8-Paar `ED A0 BD ED B8 80` (😀 als zwei Surrogate) | ungültig | 400 `anfrage.ungueltig` | 400 `titel.ungueltig` |
| A8 | überlang `C0 AF`, `E0 80 AF` | ungültig | 400 `anfrage.ungueltig` | 400 `titel.ungueltig` (C0 AF) |
| A9 | abgeschnitten `F0 9F 98` (Emoji ohne letztes Byte) | ungültig | 400 `anfrage.ungueltig` | 400 `titel.ungueltig` |
| A10 | einzelnes `FF`; über U+10FFFF `F4 90 80 80` | ungültig | 400 `anfrage.ungueltig` | wie A2 (Bibliothek: Parse nimmt an, Zugriff wirft) |
| A11 | ungültiges Byte **außerhalb** einer Zeichenkette (`{"t":"a"FF}`) | ungültig | 400 `anfrage.ungueltig` | 400 (Parse scheitert schon heute) — Regression |

Bibliothek (Probe `srev-208/probe/probe.cs`): `JsonDocument.Parse` nimmt A1–A10 **ohne Fehler** an, erst `GetString`/`Name` werfen. Die Tür muss deshalb jedes String- **und** Namens-Token transkodieren bzw. prüfen; ein reines „Parse gelingt“ reicht nicht. `Utf8.IsValid` über den ganzen Körper allein reicht auch nicht: Es meldet A1–A4 (escaped, ASCII-rein) als gültig.

## B — Ort im Körper (Klasse: jede Stelle, auch ungelesene)

Muss. L2 an `POST /api/aufgaben` (A3), Surrogat jeweils `\ud800` bzw. `\ud83d`; danach **jede** Zeile 400 `anfrage.ungueltig` und Aufgabenzahl gleich.

| # | Stelle | Körper | heute |
|---|---|---|---|
| B1 | Wert eines gelesenen Felds | `{"titel":"\ud800","board":"<slug>"}` | 400 `titel.ungueltig` |
| B2 | Listeneintrag | `{"titel":"t","board":"<slug>","zustaendige":["\ud800"]}` und `["mi\ud800"]` | **500** `server.fehler` |
| B3 | Feldname **vor** den gesuchten Feldern | `{"\ud83d":"a","titel":"t","board":"<slug>"}` | **201, Aufgabe angelegt** |
| B4 | Feldname **hinter** den gesuchten Feldern | `{"titel":"t","board":"<slug>","\ud83d":"a"}` | **500** |
| B5 | Feldname roh `ED A0 80` | `{"<ED A0 80>":1,"titel":"t","board":"<slug>"}` | **201, Aufgabe angelegt** |
| B6 | Feld, das der Weg nicht liest | `{"titel":"t","board":"<slug>","x":"\ud800"}` | **201, Aufgabe angelegt** |
| B7 | tief verschachtelt, ungelesen (Tiefe 63, Array und Objekt gemischt) | `"x":[[…[{"y":["\ud800"]}]…]]` | **201, Aufgabe angelegt** (Tiefe 63 geprobt) |
| B8 | Doppelfeld, ungültige Fassung zuerst | `{"titel":"\ud800","titel":"t","board":"<slug>"}` | **201, Aufgabe angelegt** (`TryGetProperty` nimmt die letzte) |
| B9 | Doppelfeld, ungültige Fassung zuletzt | `{"titel":"t","titel":"\ud800","board":"<slug>"}` | 400 `titel.ungueltig` (begründet) |
| B10 | Surrogat in einem Feldnamen **und** U+0000 in einem anderen Wert | `{"\ud83d":1,"titel":"a\u0000","board":"<slug>"}` | — → **`anfrage.ungueltig` gewinnt** (die Tür läuft vor jeder Feldregel) |

B3–B8 sind die eigentliche Klasse. Heute schützt nur, wer das Feld liest. Danach entscheidet allein die Tür, und B3, B5, B6, B7, B8 werden von 201 zu 400 (Integrität, Schutzziel 2).

## C — Strukturgrenzen (Klasse: Tür und Parser sehen dasselbe)

Muss (C1–C4), Sollte (C5). Die Tür nutzt dieselben `JsonReaderOptions` wie `JsonDocument.Parse` (Vorgabe: Tiefe 64, keine Kommentare, kein Komma am Ende).

| # | Gegeben → Anfrage | L1 | L2 danach | heute |
|---|---|---|---|---|
| C1 | gültiger Körper mit Tiefe genau 64 (ungelesenes Feld `x`), sonst gültig | gültig | 201 wie Kontrolle | (Bibliothek: Parse nimmt an) |
| C2 | derselbe Körper mit Tiefe 65 | ungültig | 400 `anfrage.ungueltig` | 400 `anfrage.ungueltig` — Regression |
| C3 | Kommentar `/* \ud800 */` bzw. Komma am Ende `{"titel":"t",}` | ungültig | 400 `anfrage.ungueltig` | 400 (begründet: Parse-Vorgabe) — Regression |
| C4 | UTF-8-BOM `EF BB BF` vor `{` | ungültig | 400 `anfrage.ungueltig` | 400 `anfrage.ungueltig` — Regression (Verhalten bleibt) |
| C5 | Wurzel kein Objekt: `["\ud800"]`, `"\ud800"` | ungültig | 400 `anfrage.ungueltig` | 400 (begründet) — Regression |

Mutant **C-M**: Die Tür mit eigener `MaxDepth` (z. B. 4 wie `Stufeneingabe`, oder 1000) macht C1 bzw. C2 rot.

## D — Reihenfolge: keine Arbeit vor dem Recht, kein Orakel

Muss. Körper jeweils `{"titel":"\ud800","board":"<slug>","zustaendige":["\ud800"]}`, sofern nicht anders genannt. „Danach“ heißt: Die Antwort ist dieselbe wie heute, also kommt die Tür nicht vor diese Stufe.

| # | Gegeben → Anfrage | danach | heute |
|---|---|---|---|
| D1 | A0 `POST /api/aufgaben` | 401 `anmeldung.erforderlich` | 401 |
| D2 | A3 mit `Content-Type: text/plain` | 415 `anfrage.kein-json` | 415 |
| D3 | A3 mit `application/json; charset=utf-16` | 415 | 415 |
| D4 | A3 mit `Content-Length` 16 401 (Surrogat vorn) | 413 `anfrage.zu-gross` | 413 |
| D5 | A3 **chunked**, Nutzlast über 16 KiB, Surrogat im ersten Chunk | 413 | 413 (begründet: `LiesBegrenztAsync` liest bis Grenze + 1) |
| D6 | A3 **chunked**, Nutzlast klein | 400 `anfrage.ungueltig` | **500** |
| D7 | Key des Superadmins an `POST /api/wer/keys` (Weg nur mit Sitzung) | 403 `anmeldung.sitzung-erforderlich` | 403 |
| D8 | Sitzung mit fremdem `Origin` (cross-site) an `POST /api/aufgaben` | 403 `herkunft.unzulaessig` | 403 (begründet: `Herkunftspruefung` vor `UseRouting`, `Start/Webanwendung.cs:104`) |
| D9 | Benutzer mit Passwortpflicht an einem Weg ohne `AuchBeiPasswortpflicht` | 403 Passwortpflicht | 403 (begründet: `Anmeldepflicht.cs:54`) |
| D10 | Einrichtung abgeschlossen, A0 `POST /api/einrichtung/superadmin` mit `{"passwort":"\ud800"}` | 401 | 401 |
| D11 | **Kein Orakel**: A1 (kein Recht) mit `board` = `<slug>`, = fremdes Board, = `gibt-es-nicht` | jeweils **400 `anfrage.ungueltig`**, gleicher Körper der Antwort | 500 (`gibt-es-nicht` geprobt) |
| D11-K | Kontrolle zu D11 mit gültigem Körper | 403 `recht.fehlt` bzw. 404 `board.nicht-gefunden` wie heute | wie heute |

D11 legt fest: Die Tür steht **vor** dem Fachrecht (403/404 aus dem Interactor). Das ist erlaubt, weil ihr Urteil nur an den Bytes hängt. Die Abnahme ist der Vergleich der drei Antworten auf Byte-Gleichheit (Status und Körper).

## E — Jeder Weg (Allquantor, K4)

Muss. Abtastung über die Beispieltabelle der Beschreibungsprüfung (`Beschreibungspruefung.Pflichtfelder.cs`, 21 Wege) im Zustand, in dem der Beispielkörper angenommen wird. Je Weg laufen (a) ein zusätzliches Feld `"\ud800":1` **am Ende** und (a′) **am Anfang** (B3/B4 zeigen, dass die Lage entscheidet), (b) jeder Zeichenkettenwert einzeln durch `"\ud800"` ersetzt, auch jeder Listeneintrag, und (c) der erste Zeichenkettenwert als roh `ED A0 80`. Danach ist **jede** Antwort 400 `anfrage.ungueltig`, nie 2xx, nie 5xx, und die Lesesicht ist gleich. Dazu kommt **0 Zeilen `anfrage.fehlgeschlagen`** im Protokollmitschnitt des ganzen Laufs (Positivkontrolle: Derselbe Mitschnitt enthält je Variante eine Zeile `anfrage.abgewiesen`).

heute, geprobt (Auszug; die nicht geprobten zeigt der Test zuerst):

| Weg | (a) Feldname | (b) Wert | heute auffällig |
|---|---|---|---|
| `POST /api/aufgaben` | vorn 201, hinten **500** | `titel` 400 `titel.ungueltig`, `zustaendige` **500** | ja |
| `POST /api/wer/keys` | **500** (`feld.Name`) | 400 `anfrage.ungueltig` | ja |
| `POST /api/boards` | **500** | 400 `anfrage.ungueltig` | ja |
| `PUT /api/boards/{slug}/info` | — | 400 `info.text-ungueltig` | Feldcode → `anfrage.ungueltig` |
| `PATCH /api/aufgaben/{guid}` | 400 `anfrage.ungueltig` | `titel.ungueltig`, `labels.ungueltig` (Klasse, Fälligkeit, Beschreibung: Feldcodes laut #102) | Feldcodes → `anfrage.ungueltig` |
| `POST /api/boards/{slug}/bewegen` | — | 400 **`aufgabe.ungueltig`** | Feldcode → `anfrage.ungueltig` (R00060 nennt ihn nicht, K4 verlangt ihn) |
| `PUT /api/boards/{slug}/rechte/{kuerzel}` | 400 `anfrage.ungueltig` | 400 `anfrage.ungueltig` | nein |
| `POST /api/sitzung` (A0) | 401 `anmeldung.fehlgeschlagen` (Feldname hinten) | 400 `anfrage.ungueltig` | (a) → 400; auch roh im `passwort` heute 400 |
| `POST /api/personen`, `/api/benutzer`, `/api/klassen`, `/api/signale`, `/api/anwendungen`, `PUT /api/ablage`, `PUT /api/wer/passwort` | Personen 400, übrige nicht geprobt | 400 `anfrage.ungueltig` | nein |

| # | Zeile | Erwartet |
|---|---|---|
| E1 | (a), (a′), (b), (c) je Weg wie oben, A3 bzw. SA | 400 `anfrage.ungueltig`, Lesesicht gleich, 0 × `anfrage.fehlgeschlagen` |
| E2 | Anonyme Wege mit A0: `POST /api/sitzung` immer, `POST /api/einrichtung/superadmin` und `/ablage` **während** der Einrichtung (eigene Instanz im Zustand „offen“) | 400 `anfrage.ungueltig`; bei der Anmeldung **kein** Fehlversuch in der Bremse gezählt (die nächste gültige Anmeldung gelingt ohne `anmeldung.warten`) |
| E3 | Feldart je Zeichenkettenfeld jedes `requestBody`-Schemas (`einzeilig`, `mehrzeilig`, `geheim`, `form`) | ein Feld ohne Art oder eine Art ohne Schemafeld → Test rot |
| E4 | Mutant: ein Weg aus der Tabelle gestrichen | Test rot („Weg ohne Beispiel“), so wie die Beschreibungsprüfung es heute erzwingt |

## F — Eigene Leser (Klasse: Wege, die nicht über `Textfeld` lesen)

Muss.

| # | Weg und Leser | Anfrage | danach | heute |
|---|---|---|---|---|
| F1 | `Keyendpunkt.LiesName` (`EnumerateObject`, `Name`, `NameEquals`) | SA-Sitzung `POST /api/wer/keys` `{"\ud83d":"a","name":"x"}` und `{"name":"x","\ud83d":"a"}` | 400 `anfrage.ungueltig`, Keyzahl gleich | **500** |
| F2 | `Stufeneingabe` (eigener `Utf8JsonReader`, Tiefe 4) | `PUT …/rechte/{kuerzel}` `{"stufe":"\ud800"}`, `{"\ud83d":"eingeladen"}`, roh `ED A0 80` | 400 `anfrage.ungueltig`, Recht gleich | 400 (eigener `catch`) |
| F3 | `Aenderungsanfrageleser` (#102) | `PATCH` mit `\ud83d` je in `titel`, `labels:["\ud83d"]`, `klasse`, `faellig`, `beschreibung`, als Feldname | 400 `anfrage.ungueltig`, Stand 1, keine Historienzeile | Feldcodes bzw. 400 `anfrage.ungueltig` |
| F4 | Kontrolle U+0000 | `PATCH` `{"beschreibung":"a\u0000"}`; Info `{"text":"a\u0000"}` | 400 `beschreibung.ungueltig` bzw. `info.text-ungueltig` (unverändert) | dasselbe — Regression |

F2 ist doppelt geschützt (Tür und eigener `catch`). Der Mutant „Aufruf von `IstTextgueltig` vor `Stufeneingabe.Lies` entfernt“ **überlebt** deshalb die Abtastung. Abnahme ist der **Doppelmutant**: `IstTextgueltig` entfernt **und** den `InvalidOperationException`-`catch` in `Stufeneingabe` entfernt → F2 rot. Nur der `catch` entfernt → F2 grün; das beweist, dass die Tür schützt.

## G — Rückwärtsverträglichkeit (Kontrollen, heute = danach)

Muss. A3 `POST /api/aufgaben` bzw. `PATCH`, Lesesicht byte-gleich wie heute.

| # | Text | heute (geprobt) = danach |
|---|---|---|
| G1 | Titel `😀` maskiert `😀` und roh `F0 9F 98 80` | je 201, Titel `U+1F600` (2 Aufgaben) |
| G2 | Titel NFD `é` | 201, Titel `é` (U+00E9, NFC wie heute durch die Titelregel) |
| G3 | Titel `ä́` (zwei Kombinationszeichen) | 201, Titel `ä́` |
| G4 | Beschreibung `é 😀` per `PATCH` | 200, Beschreibung **unverändert NFD** `é \U0001F600` |
| G5 | Nichtzeichen `a￿` im Titel | 201 (Entscheidung E1 unten) |
| G6 | Emoji-Folge mit ZWJ `👨‍👩‍👧` und Variationsselektor `❤️` im Titel | 201 wie heute (Regeln für ZWJ erst in R00061/I0208) |
| G7 | Tür L1 über alle G-Texte | gültig |

Mutant **G-M**: Die Tür normalisiert oder ersetzt (`EnumerateRunes`, `Encoding.UTF8.GetString` mit Ersatzzeichen, `Normalize`) → G2 bzw. G4 rot, A1–A10 werden 201.

## H — Protokoll (K6, Leitplanke 11)

Muss.

| # | Gegeben → Anfrage | Erwartet | heute |
|---|---|---|---|
| H1 | A3 `POST /api/aufgaben` `{"titel":"Zwiebelkuchen\ud800","board":"<slug>"}`; dazu `{"Zwiebelkuchen\ud800":1,"titel":"t","board":"<slug>"}` (Markenwort im **Feldnamen**) | Zeile `anfrage.abgewiesen status=400 grund=anfrage.ungueltig` dieser Anfrage vorhanden (Positivkontrolle), „Zwiebelkuchen“ **nirgends** im Mitschnitt (Datei-Log und Konsole) | Wort fehlt (geprobt, Titel-Fall), Grund `titel.ungueltig` |
| H2 | jede Abweisung der Abtastung E1 | 0 Zeilen `anfrage.fehlgeschlagen` mit `ausnahme=InvalidOperationException` | heute je 500 eine Zeile `anfrage.fehlgeschlagen … ausnahme=InvalidOperationException` (geprobt an `/api/aufgaben`, `/api/wer/keys`, `/api/boards`) |
| H3 | Die Antwort nennt nur den Code | Körper exakt `{"fehler":"anfrage.ungueltig"}`, kein Echo des Texts oder des Feldnamens | dasselbe für 400 — Regression |

## I — Arbeit begrenzen

| # | Muss/Sollte | Zeile | Erwartet |
|---|---|---|---|
| I1 | Muss | Die Tür läuft nur über Bytes, die `LiesBegrenztAsync` geliefert hat (≤ Wegegrenze 16 / 128 / 256 KiB) | durch D4/D5 abgedeckt; Mutant „Tür vor `LiesBegrenztAsync`“ bzw. „Tür auf ungekürztem Strom“ → D4/D5 rot |
| I2 | Muss | ein Durchlauf je Anfrage: `LiesObjekt` prüft einmal, `Textfeld`/`EnumerateObject` danach prüfen nicht erneut | Einheitstest: Zähler am einzigen Prüfort (Testhaken oder Zählung über eine interne Prüffunktion) = 1 je `LiesObjekt` für Körper mit 1, 10, 30 Feldern; Arbeit ≤ k × Körperlänge (kein Durchlauf je Feldzugriff) |
| I3 | Sollte | Prüfung ohne Zeichenkette je Token (z. B. `CopyString` in gemieteten Puffer bzw. `ValueIsEscaped` + `Utf8.IsValid` auf `ValueSpan`, Escapes gezielt) | gemessen mit `GetString` je Token: 256 KiB aus ~26 000 kurzen Werten 16,8 ms und 819 KiB Allokation je Durchlauf; ein langer Wert 0,7 ms. Lastbeobachtung, kein Gate |

## Mutanten (Gate muss rot werden)

| Mutant | wird rot in |
|---|---|
| M1 Tür abgeschaltet (`LiesObjekt` wie heute) | A, B, E1, H2 |
| M2 Tür prüft nur `String`, nicht `PropertyName` | B3, B4, B5, E1 (a/a′), F1 |
| M3 Tür prüft nur `PropertyName` | B1, B2, B6–B8, E1 (b) |
| M4 Tür prüft nur escaped (`ValueIsEscaped`), nicht roh | A5–A10, B5, E1 (c) |
| M5 Tür prüft nur roh (`Utf8.IsValid` über den Körper) | A1–A4, B1–B4, E1 (a/b) |
| M6 Tür prüft nur die Wurzelebene (kein Abstieg in Arrays/Objekte) | B2, B7 |
| M7 Tür bricht nach dem ersten Fund eines gesuchten Felds ab | B3/B6/B7 |
| M8 andere `MaxDepth` als das Parsen | C1 bzw. C2 |
| M9 Tür vor 415/413 | D2–D5 |
| M10 Tür wirft statt `null` | alle B → 500 |
| M11 Abweisung protokolliert Körper oder Feldnamen | H1 |
| M12 ein Endpunkt liest selbst (`JsonDocument.Parse`, `ParseAsync`, `ParseValue`, `JsonElement.ParseValue`, `JsonNode.Parse`, `new Utf8JsonReader`, `JsonSerializer.Deserialize*`, `ReadFromJsonAsync`, `Request.Body`/`BodyReader`/`ReadFormAsync`/`Request.Form` außerhalb `Jsonanfrage.cs`) | R10 mit Datei und Zeile (K5) |
| M13 neuer Weg mit **impliziter Körperbindung** (`app.MapPost(p, (Eingabe e) => …)` bzw. `[FromBody]`), ohne Textmuster aus M12 | R10 sieht ihn nicht. Er muss trotzdem rot werden: Laufzeitprüfung über die Endpunkt-Metadaten (kein Parameter mit Bindungsquelle Body) **oder** Beschreibungsprüfung „Weg mit Körper ohne Beispiel“. Der entwickler zeigt den Mutant rot |
| M14 `IstTextgueltig` vor `Stufeneingabe` entfernt **und** `catch` dort entfernt | F2 (Doppelmutant, siehe F) |
| Kontrolle: nur `Textfeld`-`catch` entfernt | bleibt **grün** — die Tür ist der Schutz, nicht der `catch` (ADR-0052 „zählt nicht als Schutz“) |

## Entscheidungen offen

- **E1 Nichtzeichen** (U+FFFE, U+FFFF, U+FDD0–U+FDEF, U+nFFFE/F): I-JSON (RFC 7493 §2.1), auf das R00060 sich stützt, schließt neben Surrogaten auch Nichtzeichen aus. Heute wird `a￿` als Titel angenommen (G5). **Empfehlung**: Die Tür prüft nur die Wohlgeformtheit (Skalarwerte), Nichtzeichen gehen durch, und die Abweichung von I-JSON steht in ADR-0052. Ob einzeilige Felder sie verbieten, entscheidet die Einzeilerregel (R00061). Grund: Nichtzeichen sind gültige Skalarwerte, laufen ohne Ausnahme durch .NET und SQL und erzeugen kein 500. → product-owner / architekt.
- **E2 Tür vor Fachrecht** (D11): **Empfehlung**: so lassen. Grund: Das Urteil ist inhaltsunabhängig und verrät weder Board noch Recht, und 415/413 stehen heute schon vor 403/404.

## Nicht abgedeckt

- **L3**: Es gibt keinen vorgelagerten Proxy oder Webserver.
- **M5, M6, M8–M10 der Übergabe** (Zeichenklassen, ZWJ-Ausnahme, Eindeutigkeit, NFC-Kollision, Altwerte) gehören zu R00061/I0208 und zu einer eigenen Matrix.
- **M7 Pfad und Abfrage**: außerhalb von R00060. Heute geprobt: `GET /api/boards/%ED%A0%80` → 404, `GET /api/benutzer-suche?q=%ED%A0%80` → 200 leer, `PUT …/rechte/%ED%A0%80` → 404. Kein 500, also keine Zeile.
- **Langsames Tröpfeln, Abbruch mitten im Körper**: Die Tür ändert das Lesen nicht (`LiesBegrenztAsync` bleibt). Bestehende Matrizen decken es ab.
- **Formulare**: Kein Weg liest `ReadFormAsync`/`Request.Form` (Suche ohne Treffer). M12 hält das fest.

## Hinweise an den planer (aus der Probe)

- R00060 **K2** nennt `POST /api/keys`. Der Weg heißt **`POST /api/wer/keys`**, `/api/keys` antwortet heute 404. Wörtlich gebaut würde der Test nie grün.
- R00060 K2 „heute 500“ stimmt nur für den Feldnamen **hinter** den gesuchten Feldern (B4). Davor antwortet heute **201 und legt eine Aufgabe an** (B3). Die rohen Bytes im Titel antworten heute 400 `titel.ungueltig`, nicht 500.
