# ADR-0090: Endpunkte als Kurzform — `GET /api/endpunkte` nennt je Weg nur Identität und Zugang (kein Freitext), `?weg=<Pfad>` liefert die Einzelheiten eines Wegs aus dem einmal gebauten Dokument, `?format=voll` die bisherige Liste; eigene Grenzen je Form

**Status**: Akzeptiert — die Fragen 1 bis 3 unten gelten nach Empfehlung bis zur Antwort des PO
**Datum**: 2026-12-13
**Entscheider**: Claude (autonom, architekt, Auftrag Director, Karte #287, Lauf 287-architekt-1)
**Kontext-Anforderung**: — (Karte #287 „Endpunkte-Beschreibung als Kurzform“; PO #80 `AI-Team/po-entscheidungen.md` Zeile 478: Grenze 40 960 Byte, Schwelle 36 864 Byte, Kurzform statt Anheben; R00016 „API-Beschreibung lesen“; ADR-0024 Entscheidung 6 und Ergänzung 2026-12-13; Vision, Agenten als Nutzer)
**Erprobt durch**: nichts gebaut (Auftrag: kein Build). Gemessen an der laufenden Demo-Instanz (Stand vor #81, 111 Wege, nur lesende Aufrufe von `GET /api/endpunkte` und `GET /api/openapi.json`) und umgerechnet in Python: Vollform 34 373 Byte; dieselbe Liste ohne `zusammenfassung` 11 925 Byte (34,7 %); größte Einzelheiten-Scheibe eines Pfads (Zusammenfassung, Fehlercodes, Körperschema eine Ebene aufgelöst, Abfragen) 2 730 Byte bei 80 Pfaden. Vermutung, die der erste Bau prüft: auf `main` (35 007 Byte, rund 12 Wege mehr) und mit den Feldern von I0089 (rund +3,4 KB je Form) bleibt das Verhältnis bei 35 bis 45 %; die Serialisierung in C# ist dieselbe wie heute (gleiche `\uXXXX`-Folgen für Umlaute), daher gleiche Byte-Verhältnisse.
**Ergänzt**: ADR-0024 (Entscheidung 6 und Ergänzung 2026-12-13: die Grenzen dort gelten ab dem Bau für die Vollform bzw. die Kurzform wie unten), ADR-0073 (Handler lesen Abfragen von Hand), ADR-0053 / X00015 (Abfrageparameter über `Abfragewert`), ADR-0088 (Felder `wirkung`, `mindeststufe` je Weg)

## Kontext

Belege:

- `GET /api/endpunkte` liefert `{ausweis, endpunkte: [{methode, pfad, anonym, zugangsgrenze, zusammenfassung}]}` (`Source/KanbanE.Web/Api/Wegliste.cs`, einmal gebaut in `ApiBeschreibung.BaueSichtenAsync`, als Bytes ausgeliefert). Der Weg ist anonym (`Anonym()`, Art `immer`), auch während die Einrichtung offen ist (R00016; `AnmeldenUndAbmeldenTests.cs:250` „GET /api/endpunkte immer“).
- Größe: 34 373 Byte (Demo, Stand #80), 34 987 mit #80, 35 007 mit #81 (`.factory/laeufe/81-entwickler-*.md`), rund 35 600 mit #78; Schwelle 36 864, Grenze 40 960 (PO #80). #89 „Eingeladen heißt nur sehen“ bringt Felder je Weg: +2,7 KB ohne, +6 KB mit `null`-Feldern (`.factory/laeufe/89-planer-2.md`, Abschnitt 4) — über der Schwelle, mit `null` über der Grenze.
- **Wachstumstreiber ist der Freitext.** Die Zusammenfassung hat im Mittel 170 Zeichen (Maximum 1 027) und macht 68 % der Einträge aus; der Rest eines Eintrags sind im Mittel 96 Byte. Der Rest trägt, was ein Agent zum Finden braucht.
- **Prämisse des Fertig-Kriteriums stimmt nur zur Hälfte.** Die Liste trägt heute weder Fehlercodes noch Körperschema; beides steht nur in `openapi.json` (235 256 Byte; `Wegtransformer.cs`, Antworten und `RequestBody`). `?weg=` ist deshalb nicht nur eine Auswahl der Vollform, sondern ein neuer, kleiner Inhalt aus dem Dokument. Ohne ihn müsste ein Agent für Fehlercodes und Körper das 235-KB-Dokument lesen.
- Der Hinweis „wie ein Agent seinen Key sendet“ (`ausweis`, ADR-0072 Festlegung 8) ist der Einstieg eines Agenten ohne Vorwissen (`BeschreibungspruefungTests` K6/K8, `AlsAgentBeschreibungTests`); er bleibt in der Kurzform.
- Wer die Liste liest (gesucht in `Source/`, `Werkzeuge/`, `AI-Team/`, `Auslieferung/` des Projekts und lesend in `werkzeuge/`, `rollen/`, `.claude/` der Factory): ausschließlich Akzeptanztests (Treiber `SignalApi`, `KlassenApi`, `ApiKeyApi`, `StammzertifikatTreiber`, `AnwendungsregisterApi`, `BeschreibungApi`, Testsprache `AlsAgent.Handlung`, `Remotepflege`, `EigeneKeys.*`, `KeyAufrufe.*`, `Beschreibungspruefung.*`, `FalscheMethode.Orakel`). Sie lesen `methode`, `pfad`, `zugangsgrenze` und `ausweis`. **`zusammenfassung` liest nur `Beschreibungspruefung.cs:242–244`** (und dort die Prüfung auf genau fünf Felder und auf die Wurzel `{ausweis, endpunkte}` in Zeile 256). Die Beschreibungsseite (`GET /api`) wird aus dem Dokument gerendert, nicht aus der Liste; die Oberfläche (`wwwroot`) liest die Liste nicht. Die Werkzeuge der Factory (`werkzeuge/board.py` u. a.) lesen `/api/endpunkte` nicht (kein Treffer). Offen: ob ein Agent außerhalb dieser Repositories die Liste liest (Lücke, nicht prüfbar).
- Die drei Qualitätsszenarien der ADR-0024 gelten weiter (Drift ausgeschlossen, Agent liest in einem Aufruf, anonym und billig); dieser Eingriff darf keines verschlechtern.

Qualitätsszenarien, die den Schnitt treiben:

1. **Agent findet den Weg mit Maß** — Ein Agent ohne Vorwissen liest `GET /api/endpunkte` (höchstens 24 KiB, höchstens die Hälfte der Vollform), findet darin den Weg samt Zugang und Recht und holt die Einzelheiten dieses einen Wegs in einem zweiten Aufruf (höchstens 16 KiB). Typisch zusammen unter einem Zehntel des Dokuments, höchstens 40 KiB.
2. **Wachstum ohne Alarm je Karte** — Ein Weg kostet in der Kurzform rund 100 Byte statt rund 300; die Schwelle der Kurzform (90 %) löst erst nach etwa 60 bis 90 weiteren Wegen eine Karte aus (je nach I0089), nicht nach etwa 10.
3. **Drift ausgeschlossen** (ADR-0024) — jeder Weg der Routentabelle steht in Kurzform, Vollform, `?weg=`, Dokument und Seite; ein Freitext in der Kurzform macht ein Gate rot, bevor er auf `main` landet.
4. **Anonym und billig** (ADR-0024) — keine Arbeit je Aufruf: alles wird beim einen Bau erzeugt, ein Aufruf schlägt in einer Tabelle nach.

## Optionen

### Entscheidung 1: Wo und wie wird die Kurzform gewählt?

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| **A** Dieselbe Adresse, Standard ist die Kurzform; `?format=voll` liefert die bisherige Liste, `?weg=<Pfad>` die Einzelheiten eines Wegs | Kein neuer Weg: die Routentabelle, die Zeilen `api.endpunkt`, die Pfadwertregeln (R00119) und die Liste selbst wachsen nicht; ein Agent ohne Vorwissen bekommt ohne Parameter das Schmale; erfüllt das Fertig-Kriterium wörtlich | Verhaltensänderung des Standards für jeden Leser, der `zusammenfassung` erwartet (heute nur ein Test); die Wahl steckt in der Abfrage, die ein Agent kennen muss — dafür der Hinweis `mehr` in der Antwort | Suche der Leser (siehe Kontext): ein Test ändert sich |
| B Standard bleibt die Vollform; die Kurzform kommt mit `?format=kurz` | Kein Bruch für irgendeinen Leser | Der Agent ohne Vorwissen liest weiter die Vollform; das Wachstum ist nur versteckt, die Schwelle bleibt ein Treiber für Karten; verfehlt das Fertig-Kriterium („ohne Parameter höchstens halb so groß“) | — |
| C Eigene Wege `GET /api/endpunkte/kurz` und `GET /api/endpunkte/{pfad}` | Im Stil von REST; Pfad statt Abfrage | Jeder neue Weg steht selbst in jeder Sicht und im Orakel, die Pfadwertregeln brauchen eine Zeile, und `{pfad}` trägt Schrägstriche (Kodierung, Routing); wächst die Liste, die wir verkleinern wollen | — |
| D Aushandlung über `Accept` | Kein Parameter | In ADR-0024 (offene Frage 3) abgelehnt; Agenten steuern Kopfzeilen schlechter als eine Adresse; Caches und Werkzeuge unterscheiden die Antworten nicht | — |
| E Zusammenfassungen auf einen Satz kürzen, Form bleibt | Kein Bruch der Form | PO #80 (5): keine Verstümmelung um der Grenze willen; ADR-0024 Ergänzung; bei 170 Zeichen im Mittel und einem Weg mit 1 027 sind Sätze der Inhalt | — |

### Entscheidung 2: Was trägt die Kurzform je Weg?

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| **A** Identität und Zugang: `methode`, `pfad`, `anonym`, `zugangsgrenze`, dazu die Felder des Rechts, soweit der Weg sie trägt (ab I0089: `wirkung`, `mindeststufe`, `nachtragsstufe`, nur wo belegt). **Regel: nur Felder mit endlichem Wertevorrat, nie Freitext** | Ein Agent findet den Weg und weiß, ob er ihn mit Key, nur mit Sitzung oder anonym und mit welchem Recht nutzen darf — ohne zweiten Aufruf je Weg; der Test „Eingeladener schreibt nie“ (ADR-0088) liest seine Menge aus dieser Liste; die Regel macht jedes künftige Feld zu einer bewussten Wahl | Ein Agent, der wissen will, *was* ein Weg tut, braucht den zweiten Aufruf (`?weg=`); die Wortwahl „Recht“ der Karte ist ausgelegt (Frage 3) | Messung: 11 925 Byte von 34 373 (34,7 %) |
| B Nur `methode` und `pfad` | Kleinste Liste (rund 7 KB) | Zugang und Recht fehlen; ein Agent müsste je Weg nachfragen oder 235 KB lesen; der Test von ADR-0088 verlöre seine Quelle | — |
| C Wie A, dazu die Zusammenfassung auf 60 Zeichen gekürzt | Ein Hinweis, was der Weg tut | Verstümmelt (PO #80 (5)); ein abgeschnittener Satz irreführt mehr als keiner; trägt die Kurzform über 50 % | — |
| D Wie A, aber kompakt kodiert (gruppiert nach Pfad: 5 914 Byte; Zeilentexte `"GET /api/x nein auch-key"`: 6 375 Byte) | Kleinste maschinenlesbare Form | Bricht jeden Leser der Objektform; die Bewachung (Feldmengen je Eintrag) verliert ihre Grundlage; heute nicht nötig | als **Reserve** unten benannt |

### Entscheidung 3: Was liefert `?weg=<Pfad>`?

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| **A** Eine Scheibe aus dem einmal gebauten Dokument: je Methode des Pfads die Felder der Vollform plus `fehler` (Status → Codes, wie in den Antworten des Dokuments, ohne 2xx), `koerper` (Schemaname und das Schema aus `components`, eine Ebene aufgelöst; tiefere Verweise bleiben Verweise auf `openapi.json`) und `abfragen` (Name, Text) | Erfüllt das Kriterium („Zusammenfassung, Fehlercodes und Körperschema nur über `?weg=`“); enthält nichts, was das anonyme Dokument nicht schon enthält; größte Scheibe 2,7 KB | Eine Zwischenform, die der Test mit dem Dokument abgleichen muss; Verweise tieferer Ebenen zeigen ins Dokument | Messung: höchstens 2 730 Byte; Abgleich je Pfad (siehe Wächter) |
| B Nur Verweis: `?weg=` antwortet mit dem JSON-Zeiger in `openapi.json` | Kein neuer Inhalt | Der Agent muss doch das 235-KB-Dokument lesen; Szenario 1 verfehlt | — |
| C Die rohe Operation des Dokuments mit allen `$ref` | Keine eigene Form | Unaufgelöste Verweise ohne `components` sind für einen Agenten unlesbar; löst man sie ganz auf, wächst die Scheibe mit der Schachtelung | — |

### Entscheidung 4: Wie werden Wachstum und Form bewacht?

| Variante | Stärke | Schwäche | Gegenprobe |
|---|---|---|---|
| **A** Eigene Grenze je Form (Kurzform 24 576, Vollform 49 152, Scheibe 16 384 Byte), Kurzform höchstens halb so groß wie die Vollform, **Feld-Positivliste** der Kurzform im Test, Abtastung über die ganze Menge M, Mutanten (unten) | Ein Freitext in der Kurzform und ein vergessener Weg werden rot, nicht erst im Bericht des entwicklers bemerkt | Die Positivliste ist eine zweite Liste (eine Zeile je Feld, bewusst) | Mutanten M1 bis M6 |
| B Nur die Grenzen | Weniger Test | Die Kurzform wächst durch Felder statt durch Wege; ein Freitext fiele erst bei 24 KiB auf | — |
| C Wie A, die Positivliste aus dem Programm gelesen | Keine zweite Liste | Der Test prüft das Programm gegen sich selbst | — |

## Entscheidung

1. **Form** (Entscheidung 1 A): `GET /api/endpunkte` ohne Parameter liefert die **Kurzform**. `?format=voll` liefert die **Vollform**, Byte für Byte die bisherige Liste samt allen Feldern, die I0089 dazubringt. `?format=kurz` ist ausdrücklich zulässig und gleich dem Standard. `?weg=<Pfad>` liefert die **Einzelheiten** eines Wegs. Kein neuer Weg, kein Wechsel über Kopfzeilen; kein weiterer Parameter.
2. **Kurzform** (Entscheidung 2 A): Wurzel `{ausweis, mehr, endpunkte}`. `ausweis` unverändert (ein Agent ohne Vorwissen findet darin seinen Einstieg). `mehr` ist ein kleines Objekt mit drei kurzen Sätzen: `weg` (`GET /api/endpunkte?weg=<Pfad>`, Pfad wie in der Liste mit `{…}`, liefert Zusammenfassung, Fehlercodes, Körperschema, Abfragen), `voll` (`GET /api/endpunkte?format=voll`, alle Zusammenfassungen), `dokument` (`/api/openapi.json`). Je Weg `methode`, `pfad`, `anonym`, `zugangsgrenze` und, **wo belegt**, die Felder des Rechts aus ADR-0088 (`wirkung`, `mindeststufe`, `nachtragsstufe`). Reihenfolge wie bisher (Pfad, dann Methode, ordinal). **Regel für jedes künftige Feld:** gehört es in die Kurzform, nur wenn es einen endlichen Wertevorrat hat (Aufzählung, Zahl, Ja/Nein) und einem Agenten beim Finden oder Entscheiden hilft; Freitext steht nur in Vollform und `?weg=`. Kein `null`: ein Feld fehlt, wo es nicht belegt ist.
3. **Vollform**: Wurzel `{ausweis, endpunkte}` wie heute, je Weg die Felder der Kurzform plus `zusammenfassung`. Dadurch laufen alle Prüfungen der heutigen Form gegen `?format=voll` unverändert.
4. **Einzelheiten** (Entscheidung 3 A): Antwort `{pfad, operationen: [{methode, anonym, zugangsgrenze, [Recht], zusammenfassung, fehler, koerper?, abfragen?}]}`. `fehler` ist ein Objekt Status → Codes (Texte der Antworten im Dokument ohne 2xx), `koerper` fehlt an Wegen ohne Körper, `abfragen` fehlt, wo es keine gibt. Quelle ist ausschließlich das einmal gebaute Dokument (`Beschreibungssichten`), erzeugt im selben Bau wie die anderen Sichten, abgelegt als Tabelle Pfad → Bytes (ordinal).
5. **Abfrage lesen** (nach ADR-0053 / X00015, `Abfragewert.Aus`): `weg` und `format` höchstens je einmal; Mehrfachwert, leerer Wert, `weg` länger als 256 Zeichen, `format` außerhalb von `kurz` und `voll`, `weg` zusammen mit `format` ⇒ **400 `anfrage.ungueltig`**; ein Pfad, der in der Tabelle nicht steht (Schreibweise, Groß-/Kleinschreibung und Schrägstrich ordinal wie in der Liste) ⇒ **404 `weg.unbekannt`**. Beide Antworten haben die Fehlerform `{fehler}` ohne Wiedergabe des Eingabewerts. Unbekannte Parameternamen werden wie bisher ignoriert (ein Zwischenspeicher-Zusatz bricht keinen Agenten). Die Abfragen und beiden Codes stehen im Dokument am Weg (`.Abfrage("weg", …)`, `.Abfrage("format", …)`, `.Fehler(400, …)`, `.Fehler(404, …)`).
6. **Zugang bleibt, wie er ist**: alle Formen anonym (`immer`), auch bei offener Einrichtung; kein Weg wird je nach Aufrufer ausgelassen. `?weg=` zeigt nichts, was `openapi.json` nicht schon jedem zeigt (Invariante: Scheibe ⊆ Dokument). Antworten aller Formen sind für gleiche Abfrage Byte für Byte gleich, unabhängig von Anmeldung, Key und `Host`-Kopf; `Cache-Control: no-store` und `X-Content-Type-Options: nosniff` wie bisher.
7. **Grenzen** (Entscheidung 4 A):

   | Antwort | Grenze | Schwelle (90 %) | Beim Erreichen |
   |---|---|---|---|
   | Kurzform (Standard) | **24 576 Byte** und höchstens die Hälfte der Vollform | 22 118 Byte | Schwelle: Karte „Kurzform kompakter“ (Reserve D unten) vor die nächste Karte mit neuem Weg; Grenze: Frage an den PO, nie still anheben |
   | Vollform (`?format=voll`) | **49 152 Byte** (bisher 40 960) | keine | Frage an den PO |
   | Scheibe (`?weg=`) | **16 384 Byte** je Pfad | keine | Test rot; der entwickler nennt die Messung, anheben nur über den PO |

   Die Vollform ist nicht mehr die Antwort, die ein Agent ohne Vorwissen liest; ihre alte Schwelle (36 864 Byte) entfällt, sonst löste jede Karte die Kurzform-Karte erneut aus. Die Grenze der Vollform steigt auf 49 152, weil #89 sie ohnehin auf rund 38 bis 41 KB bringt; die Regel „erreichen heißt Frage an den PO“ bleibt. Jeder Bericht des entwicklers nennt die Messung beider Formen (Byte vorher → nachher).
8. **Wächter** (Durchsetzung, Test zuerst, siehe „Konsequenzen“): Abtastung über M, Feld-Positivliste der Kurzform, Größen, Scheibenabgleich mit dem Dokument, Abfragefehler, Aufruferunabhängigkeit, „genau ein Bau“, unveränderte Zeilen `api.endpunkt`.
9. **Aufsetzen von I0089**: die Felder `wirkung`, `mindeststufe`, `nachtragsstufe` kommen in Kurzform, Vollform und Scheibe, nur wo belegt, nie `null` (R00133 verlangt das schon); die Positivliste im Test bekommt dafür je Feld eine Zeile mit dem Wertevorrat; I0089 misst beide Formen; die Grenzen aus 7 ersetzen dort „unter 40 960 Byte“.

## Konsequenzen

**Gewinn.** Der Agent ohne Vorwissen liest im Standard rund 12,5 KB (nach #89 rund 16 KB) statt 35 KB (nach #89 rund 38 KB); ein Weg kostet rund 100 statt rund 300 Byte; Fehlercodes und Körperschema eines Wegs gibt es in 0,2 bis 2,7 KB statt 235 KB. Kein neuer Weg, kein neues Paket, kein neuer Zustand: dieselbe einmalige Erzeugung, drei Sichten mehr in `Beschreibungssichten`.

**Preis, bewusst in Kauf genommen.**

- Der Standard ändert sich: Wer `zusammenfassung` aus dem Standard liest, bekommt sie nicht mehr. Im Repository ist das ein Test; bei Fremdlesern ist es eine Lücke. Gegenmittel: der Hinweis `mehr` im Standard, `?format=voll` mit der alten Form.
- Ein Agent braucht für „was tut der Weg?“ einen zweiten Aufruf.
- Die Positivliste im Test ist eine zweite Liste, eine Zeile je Feld.
- Die Vollform darf größer werden (49 152 statt 40 960): das ist eine Anhebung gegenüber PO #80 und nur gerechtfertigt, weil die Vollform nicht mehr der Standard ist (Frage 2).

**Sicherheit (Beleg: kein neues Leck).** Die Beschreibung ist heute **für jeden** ohne Anmeldung lesbar, nicht nur für Angemeldete (R00016; `Anonym()`; Test „GET /api/endpunkte immer“); sie nennt alle Wege samt Zugang und Fehlercodes, auch die, die der Aufrufer nicht nutzen darf — das ist gewollt (ein Agent erkundet eine frische Instanz). `?weg=` ist eine Projektion desselben Dokuments und schreibt, rechnet und liest nichts anderes: Der Eingabewert wird nur als Schlüssel einer Tabelle im Speicher benutzt (kein Dateisystem, keine Datenbank, kein Muster, kein Teilstring), nie zurückgegeben (kein Spiegeln in die Fehlerantwort), seine Länge ist begrenzt, ein Mehrfachwert ist 400. Die Arbeit je Aufruf ist konstant (eine Nachschlage- und eine Kopierarbeit der Byte-Folge); die Anonymität verstärkt nichts. Grenzen der Antwort: kein Körper wird gelesen (kein 413-Fall). Wer die Beschreibung je nach Aufrufer filtern wollte, brächte die Byte-Gleichheit und den Einmal-Bau um, ohne etwas zu verbergen (das Dokument zeigt alles); das ist nicht gewollt.

**Durchsetzung** (Akzeptanztests in `Testfaelle/Api` und `Testsprache/Api`, Prüfmenge M = Zeilen `api.endpunkt` ohne Fangweg, wie in A00063). Je Punkt ein Test, der vor dem Bau rot ist:

- **T1 Kurzform = M, ohne Freitext** (Allquantor): Menge der Einträge gleich M in beide Richtungen; jeder Eintrag hat `methode`, `pfad`, `anonym`, `zugangsgrenze` und nur Felder aus der Positivliste (`methode`, `pfad`, `anonym`, `zugangsgrenze`, `wirkung`, `mindeststufe`, `nachtragsstufe`); jeder Wert außer `pfad` höchstens 32 Zeichen; kein Wert `null`; Wurzel genau `{ausweis, mehr, endpunkte}`; `ausweis` gleich dem der Vollform; Reihenfolge ordinal.
- **T2 Vollform wie bisher**: `PruefeWeglisteAsync` und die Wurzelprüfung laufen unverändert in der Sache gegen `?format=voll` (genau die fünf Felder, Zusammenfassung gleich dem Dokument, Wurzel `{ausweis, endpunkte}`); zusätzlich: je Weg Vollform = Kurzform + `zusammenfassung`, sonst feldgleich.
- **T3 Größen**: Kurzform ≤ 24 576, Vollform ≤ 49 152, `2 × Kurzform ≤ Vollform`; Positivkontrolle Vollform > Kurzform; eine Messzeile je Form im Testprotokoll (der entwickler übernimmt sie in den Bericht). Die Größen stehen **einmal** als Konstanten der Testsprache (heute zwei Stellen: `AlsAgentBeschreibungTests.cs` Zeile 16 und `Beschreibungspruefung.cs` um Zeile 397).
- **T4 `?weg=` über ganz M**: je Pfad 200; Methodenmenge der Antwort gleich den Methoden des Pfads in M; je Operation `zusammenfassung` gleich `summary` im Dokument, `fehler` gleich den Antworten ohne 2xx, `koerper` mit dem Namen des Schemas im `requestBody` (fehlt genau dann nicht, wenn der Weg einen Körper hat), `abfragen` gleich den Abfrageparametern; Größe ≤ 16 384; eine rohe Ablage der Antwort enthält keinen Pfad, der nicht in M steht.
- **T5 Abfragefehler**: unbekannter Pfad, falsche Groß-/Kleinschreibung, nachgestellter Schrägstrich ⇒ 404 `weg.unbekannt`; leer, doppelt (`weg=a&weg=b`), 257 Zeichen, `format=xml`, `format=`, `weg` mit `format` ⇒ 400 `anfrage.ungueltig`; `?weg=<script>x</script>` und ein Wert mit `%00`: die Antwort enthält den Wert nicht (Positivkontrolle: die Antwort ist die Fehlerform); unbekannter Parametername ⇒ wie ohne; die Schreibweise mit rohen `{`/`}` und mit `%7B`/`%7D` gibt dieselbe Antwort.
- **T6 Aufruferunabhängig**: dieselbe Abfrage ohne Anmeldung, mit Sitzung und mit Key sowie mit `Host: evil.example` ist Byte für Byte gleich und enthält den fremden Host nicht; `no-store`, `nosniff` wie SichtAsync.
- **T7 Genau ein Bau**: die 200 gemischten Aufrufe der Beschreibungsprüfung enthalten Kurzform, `?format=voll`, `?weg=` und Fehlerfälle; danach genau eine Zeile `api.beschreibung-gebaut` mit `anzahl` gleich der Zahl der Wege.
- **T8 Kein neuer Weg**: diese Karte fügt keinen Weg hinzu: die Zeilen `api.endpunkt` und die Menge M sind vor und nach dem Bau gleich (Positivkontrolle: das Orakel enthält `GET /api/endpunkte` genau einmal).
- **T9 Agent ohne Vorwissen** (`AlsAgentBeschreibungTests`): liest Standard (Kurzform), findet einen Weg, holt `?weg=` und baut daraus seinen Aufruf; zusammen unter 30 KB.
- **Mutanten**: M1 Kurzform trägt `zusammenfassung` ⇒ T1 und T3 rot; M2 ein Weg fehlt in der Kurzform (Filter) ⇒ T1 rot; M3 `?weg=` lässt `fehler` oder `koerper` aus ⇒ T4 rot; M4 `?format=voll` ohne `zusammenfassung` ⇒ T2 rot; M5 `?weg=` baut je Aufruf neu ⇒ T7 rot; M6 die Fehlerantwort gibt den Wert zurück ⇒ T5 rot; M7 ein neues Feld mit Freitext in der Kurzform ⇒ T1 rot.

**Reserve D (vorab entschieden, nicht gebaut).** Erreicht die Kurzform 22 118 Byte, ist der nächste Schritt die Kodierung nach Pfad gruppiert (`{pfad, wege: [{methode, anonym, zugangsgrenze, …}]}`, gemessen rund 50 % der Objektform) mit neuer Wurzelkennung; das bricht jeden Leser der Objektform und braucht eine eigene Karte und eine eigene ADR.

**Verträglichkeit mit Lesern.** Tests: Felder, die sie lesen, sind in der Kurzform; geändert werden in `Beschreibungspruefung.cs` nur die Zeilen 242–244 und 256 (sie fragen ausdrücklich die Vollform und stellen daneben die Kurzform auf), in `BeschreibungApi.cs` kommt eine Abfrage für `?format=voll` hinzu; nichts wird gelockert. Werkzeuge: kein Leser in `Werkzeuge/` des Projekts, in `werkzeuge/`, `rollen/`, `.claude/` der Factory (gesucht, kein Treffer). Anforderungen: R00016 nennt in Z. 69 und Z. 102 noch vier Felder (schon seit I0031 überholt) und Z. 77 die alte Grenze; die Ergänzung ist Sache des planers (siehe Berichtsvorschläge).

**Modell.** A00062 (API-Beschreibung) bekommt Schnittstellen, Abhängigkeit zu `Abfragen` (A00102) und diese ADR; A00063 (Beschreibungsprüfung) die Prüfungen T1 bis T9.

## Pre-Mortem

Angenommen, ein halbes Jahr später gilt diese Entscheidung als Fehler — warum?

1. **… ein Agent las die Kurzform, fand keine Zusammenfassung und riet.** Früh-Indikator: ein Agent-Bericht „Weg X geraten“. Gegenmaßnahme: `mehr` steht in der Antwort selbst, im Dokument am Weg (`.Abfrage`), im `ausweis`-Text nicht nötig; T9 beweist den Zwei-Schritt-Weg; Rückfall: Standard auf Vollform setzen, eine Konstante.
2. **… die Kurzform wuchs durch Felder.** Früh-Indikator: Messzeile über 18 KB bei wenigen neuen Wegen. Gegenmaßnahme: Positivliste und Wertelänge (T1), Schwelle 90 %, Reserve D.
3. **… die Scheibe wich vom Dokument ab** (z. B. zusammengelegte Fehlertexte). Früh-Indikator: T4 rot. Gegenmaßnahme: Abgleich je Pfad gegen das Dokument; die Scheibe wird im selben Bau aus demselben `JsonElement` erzeugt, keine zweite Quelle.
4. **… die Scheiben füllten den Speicher** (Schemas je Pfad vervielfacht). Früh-Indikator: Messzeile des Baus. Gegenmaßnahme: Grenze 16 384 je Scheibe (gemessen 2 730), Summe bei 80 bis 130 Pfaden unter 1 MB; ein Test rechnet die Summe.
5. **… `?weg=` wurde als Suche missverstanden und um Präfix oder Teilstring erweitert.** Früh-Indikator: ein Antrag auf Muster. Gegenmaßnahme: ordinal und exakt ist Teil dieser Entscheidung; eine Suche wäre eine eigene ADR.
6. **… die Vollform wuchs ungebremst, weil ihre Schwelle fiel.** Früh-Indikator: Messzeile über 45 KB. Gegenmaßnahme: die Grenze bleibt (Frage an den PO); Vollform ist ein Ausnahmeweg, ihr Wachstum betrifft keinen Standardleser.

## Fragen an den PO — mit Empfehlung (ohne Antwort gilt die Empfehlung)

1. **Prämisse des Fertig-Kriteriums**: Fehlercodes und Körperschema stehen heute in keiner Form der Liste, nur im Dokument. `?weg=` ist deshalb neuer Inhalt (Entscheidung 3 oben). Empfehlung: so bauen; sonst entfiele `?weg=` auf Zusammenfassung allein und der Agent müsste für Fehler das 235-KB-Dokument lesen.
2. **Grenzen**: die Regeln (2) und (3) aus PO #80 (Schwelle 90 %, nie still anheben) gehen von der Vollform auf die **Kurzform** über (Grenze 24 576, Schwelle 22 118); die Vollform bekommt die eigene Grenze 49 152 ohne Schwelle (Fertig-Kriterium: „oder bekommt eine eigene, dokumentierte Grenze“). Empfehlung: so; Anhebung 40 960 → 49 152 ist umkehrbar und betrifft nur den Ausnahmeweg.
3. **Wortlaut „Recht“**: die Karte nennt „Methode, Pfad, Recht und Zugangsart“. Im Bestand gibt es je Weg `anonym` (Anmeldepflicht) und `zugangsgrenze` (Zugangsart: `anonym`, `sitzung`, `auch-key`); ein „Recht“ je Weg (Rolle am Board) kommt erst mit I0089 als `wirkung`/`mindeststufe`/`nachtragsstufe`. Empfehlung: „Recht“ heißt diese Felder; die Kurzform trägt sie ab I0089, vorher `anonym` und `zugangsgrenze`.
4. **Standard ändern** (Verhaltensänderung für Agenten, vom Kriterium verlangt): Empfehlung ja, mit Hinweis `mehr`; kein Übergang mit beiden Standards. Offen und nicht prüfbar: Leser außerhalb dieser Repositories.

## Betroffen für den planer (WBS und Anforderung ändert der planer)

- R00016: Ergänzungszeile (Kurzform, `?weg=`, `?format=voll`, Grenzen aus Entscheidung 7; die vier Felder in Z. 69/102 sind überholt).
- R00133 und WBS I0089: Kriterium „GET /api/endpunkte misst unter 40 960 Byte“ ersetzen durch „Kurzform unter 24 576, Vollform unter 49 152; die Felder stehen in beiden und in `?weg=`; der Bericht nennt beide Messungen“; Reihenfolge: #287 vor #89.
- Neue Interaction für #287 ist nicht nötig (kein neuer Weg); Zuordnung zu I0033 als Ausbaustufe, falls der planer sie führen will.

## Quellen / Bezüge

- ADR-0024 (Entscheidung 6, Ergänzungen 2026-12-07 und 2026-12-13), ADR-0053 / X00015 (Abfrage lesen), ADR-0073 (Handlersignaturen), ADR-0072 Festlegung 8 (`ausweis.wer`), ADR-0088 (Wirkung und Mindeststufe, Zweig `karte/89`), A00062, A00063, A00102.
- `Source/KanbanE.Web/ApiBeschreibung.cs`, `Api/Wegliste.cs`, `Api/Wegtransformer.cs`, `Api/Ausweisangabe.cs`, `ApiWege.cs`; `Source/KanbanE.AcceptanceTests/Testsprache/Api/Beschreibungspruefung.cs` (Z. 232–300, 395–400), `Treiber/BeschreibungApi.cs`, `Testfaelle/Agenten/AlsAgentBeschreibungTests.cs`.
- `AI-Team/po-entscheidungen.md` Zeile 478; `.factory/laeufe/89-planer-2.md` Abschnitt 4; `.factory/laeufe/81-entwickler-*.md` (Messung 35 007 Byte); Anforderung R00016, R00133 (Zweig `karte/89`).
- Messung an der Demo-Instanz (lesend, ohne Anmeldung), Umrechnung in Python; Ablage nicht aufbewahrt (Zahlen stehen oben). Skills `optionen-vor-entscheidung`, `verstaerken-und-pre-mortem`, `adr-vorlage`.
