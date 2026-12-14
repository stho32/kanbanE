# ADR-0096: Tastenkürzel ein- und ausschalten — Spalte je Benutzer, Wirkung einmal im Tastenregister und aus der Kombination abgeleitet, `PATCH` mit mehreren typisierten Feldern, Schalter in „Anzeige“ und in der Kürzelhilfe

**Status**: Akzeptiert — getragen vom Bestand am Quelltext von `karte/298` (= `main` 2d5f3691) und von ADR-0060, ADR-0093, ADR-0094; gebaut und gemessen ist nichts. Keine Annahme braucht eine Wegwerf-Probe.
**Datum**: 2026-12-14
**Entscheider**: Claude (autonom, architekt, Karte #298, Lauf 298-architekt-1)
**Kontext-Anforderung**: — (WBS I0254, D0018, kein Requirement; PO 2026-12-14 #161 (2) und #162 (2) in `AI-Team/po-entscheidungen.md`)
**Erprobt durch**: —
**Ergänzt**: ADR-0060 (Anzeige-Vorlieben: „eine weitere Vorliebe ist eine Spalte“), ADR-0093 (Tastenregister, Ort `*`, Folgen), ADR-0094 (Kürzelhilfe, Entscheidung 6: Schalterzeile im Fußbereich)

## Kontext

WCAG 2.1.4 „Character Key Shortcuts“ (Level A; https://www.w3.org/WAI/WCAG21/Understanding/character-key-shortcuts.html) verlangt für ein Kürzel aus nur einem Zeichen (Buchstabe, Ziffer, Satzzeichen, Symbol) Abschalten, Umbelegen oder Wirkung nur bei Fokus. PO #161 (2) hat Abschalten gewählt: je Benutzer, Vorgabe an, Schalter unter „Anzeige“ im Kontomenü und als Zeile in der Kürzelhilfe, „aus“ heißt: keine einzelne Taste und keine Folge `g …`; Kombinationen mit Strg/Alt sowie Tab, Esc, Enter in Elementen bleiben. PO #162 (2): bei „aus“ ist der Kontomenü-Eintrag „Tastenkürzel“ der einzige Zugang zur Hilfe, weil `?` selbst ein Ein-Zeichen-Kürzel ist.

Bestand (am Code von `karte/298` gelesen):

- **Ein Hörer für alle registrierten Kürzel**: `wwwroot/tasten.js:171-177` (`document.addEventListener("keydown", beiTaste)`), Entscheidung in `verarbeiteTaste` (Z. 127-150) und `findeEintrag`. Registriert wird nur über `kanbanE.tasten.registriere`: `aufgabe-neu.js:392-395` (`n`, `Strg+Enter`, `Umschalt+Strg+Enter`), `navigation.js:15` (`b`, `g b`, `g p`, `g e`), `kuerzelhilfe.js:74` (`?`), `aufgabe-fenster.js:740` (Fensterkürzel `e b s k m` über `abschnitt({kuerzel})`; ein früheres `d` entfällt (PO #162 (3), Freigabe #298)), `board-anlegen.js:234`, `karte-ziehen.js:250`, `info-bereich.js:494-506`, `board-wechsel.js:272-276` (Esc, Pfeile, Enter, Home/End).
- **Alle anderen `keydown`-Hörer** hängen an einem Element mit Fokus (Menü, Feld, Reiterliste, Griff, Fenster: `menue.js:104`, `aufgabe-fenster.js:295/869-888`, `board-spalten.js:300…`, …); `grep keydown wwwroot/*.js` findet außerhalb von `tasten.js` keinen Hörer am Dokument. Diese Tasten wirken nur bei Fokus am Bedienelement und sind nach 2.1.4 ausgenommen („nur bei Fokus“).
- **Vorlieben**: `dbo.Benutzervorliebe(BenutzerId, Thema, GeaendertAm)` (Migration `0031_benutzervorliebe.sql`), `VorliebenRepository` (ein Upsert mit `UPDLOCK, HOLDLOCK`), `VorliebenSetzen` nimmt **genau ein** Feld `thema` als Text (`felder is [{ Name: "thema", Text: not null }]`), `Vorliebenantwort(string Thema)`, `PATCH /api/wer/vorlieben` (`Vorliebenendpunkt.cs`), Lesen in `GET /api/wer` (`vorlieben`). Der Browser: `vorlieben.js` hält **einen** Zustand (`bestaetigt`, `aktuell`, `offen`, Zähler) für das Thema; `anzeige.js` zeigt „Nicht gespeichert“ und den Streifen; `anmeldung.js:367` ruft `vorlieben.anwenden(wer.inhalt.vorlieben)` nach jedem `GET /api/wer`.
- **„Signale oben“ (I0069) ist nicht gebaut**: keine Spalte, kein Feld (`grep SignaleOben` trifft nur Tests). I0254 und I0069 ergänzen unabhängig je eine Spalte und ein Feld; wer später auf `main` kommt, nummeriert die Migration neu und führt den Körper zusammen.
- Höchste Migration über `main` und alle `karte/*`: `0045_aufgabe_commit.sql`; höchste ADR: 0095; höchste Baustein-ID: A00150; höchster Aspekt: X00015 (am 2026-12-14 geprüft).

Qualitätsszenarien:

1. **Kein Treffer von außen** — `mi` schaltet aus, dann löst in keinem Browser, auf keiner Seite und in keinem Fenster eine einzelne Taste oder eine Folge etwas aus; Maß: Abtastung über **alle** registrierten Einträge (jede Seite, jedes Fenster) — keiner mit einem Ein-Zeichen-Teil löst aus.
2. **Wächst mit** — ein Modul, das in einem Jahr ein Kürzel `x` registriert, ist ohne weiteres Zutun vom Schalter erfasst; Maß: derselbe Abtasttest, ohne dass eine Liste gepflegt wird.
3. **Gleiches an jedem Gerät** — wie das Thema (ADR-0060, Szenario 1): anderer Browser, gleiche Wahl nach der Anmeldung.
4. **Nicht eingesperrt** — bei „aus“ bleibt die Hilfe und damit der Schalter ohne Zeichentaste erreichbar; Maß: Kontomenü → „Tastenkürzel“ → Fokus auf dem Schalter, nur mit Tab, Enter, Esc.
5. **Ehrliche Rücknahme** — scheitert das Sichern, springt der Schalter zurück und es steht „Nicht gespeichert“ (wie das Thema).

## Optionen

### Entscheidung 1: Wo liegt die Vorliebe

| | **A Spalte `Tastenkuerzel BIT NOT NULL DEFAULT 1` an `dbo.Benutzervorliebe`** | B nur Gerätespeicher (`localStorage`) | C JSON-Spalte „Einstellungen“ (`NVARCHAR(MAX)`) |
|---|---|---|---|
| Szenario 3 | ja | **nein** (Kriterium „in einem anderen Browser ebenso“ verletzt) | ja |
| Datenhoheit | Topic Vorlieben (A00107) | — | Topic Vorlieben |
| Schwäche | Migration je weitere Vorliebe | Barriere hängt an der Person, nicht am Gerät (Sprachsteuerung, Hilfstechnik) | ungeprüfter Schlüsselraum, `CHECK` je Schlüssel unmöglich — von ADR-0060 verworfen |

Gewählt **A**: ADR-0060 Entscheidung 1 gilt unverändert („weitere Vorliebe = Spalte“). Vorgabe 1 (an); bestehende Zeilen bekommen 1 durch die Vorgabe der Spalte, keine Zeile heißt weiter „Vorgabe“. Migration `0046_benutzervorliebe_tastenkuerzel.sql` (Nummer = höchste über `main` und alle `karte/*` plus eins, **beim Bau erneut prüfen**: I0069 legt ebenfalls eine Spalte an).

### Entscheidung 2: Wo und wie wirkt „aus“ (die Kernfrage)

| | **A einmal im Register `tasten.js`: ein Eintrag ist „Zeichenkürzel“, wenn ein Teil seiner Kombination ohne Strg/Alt/Meta aus einem einzelnen Zeichen besteht; das Register verwirft ihn bei „aus“** | B jedes Modul fragt in `angeboten` selbst nach der Vorliebe | C das Register hängt Einträge bei „aus“ aus und bei „an“ wieder ein |
|---|---|---|---|
| Szenario 1, 2 | ja, ohne Pflege | nur wenn jedes Modul daran denkt (heute 6 Stellen, jede künftige eine mehr) | ja, aber Reihenfolge und Folgezustand fehleranfällig (Einträge entstehen und vergehen mit Seiten) |
| Schnitt | eine Funktion, ein Zustand | Vorlieben-Wissen in jedem Modul | Register wird zustandsbehaftet |
| Schwäche | Eigenschaft wird **abgeleitet**, nicht erklärt: ein falsch erkanntes Kürzel hängt am Parser | vergessene Stelle bleibt wirksam, ohne dass es auffällt | Rennen zwischen An-/Abmelden und Seitenaufbau |

Gewählt **A**. Regel (am Register, ein Ort):

- Ein Eintrag ist Zeichenkürzel, wenn **mindestens ein Teil** seiner `kombination` (Teile durch Leerzeichen getrennt, `g p` hat zwei) weder `Strg+` noch `Alt+` noch Meta trägt und dessen Taste genau ein Zeichen lang ist (`key.length === 1`; `"?"`, `"b"`, `"g"`, `"+"`). `Umschalt+` allein macht ein Zeichen nicht zum Nicht-Zeichen. Benannte Tasten (`Escape`, `Enter`, `ArrowDown`, `Home`, `Tab`) sind keine Zeichenkürzel.
- Das Register berechnet die Eigenschaft einmal beim `registriere` (Feld am Eintrag, nicht von Modulen gesetzt) und kennt einen Schalter `tasten.setzeZeichenkuerzel(an)`; er gilt in `verarbeiteTaste` **vor** dem Folgenstart (`g` startet bei „aus“ keine Folge, keine Marke „g …“) und in `findeEintrag`. Wird der Schalter während einer Folge umgelegt, ruft das Register `verwirfFolge()`.
- Die Vorgabe des Registers ist **an**; gesetzt wird der Schalter von `vorlieben.js` nach jedem `GET /api/wer` und nach jeder Wahl (Entscheidung 5). Vor der Anmeldung gibt es kein registriertes Kürzel, das etwas auslöst (`b`/`?` sind bis zur Anmeldung nicht „angeboten“, `navigation.js` `aktiv`), also kein Fenster zwischen Seitenstart und Serverantwort.
- Kein Modul ruft `addEventListener('keydown')` am Dokument (Grenze bleibt, A00034); Tasten an einem Bedienelement mit Fokus sind ausgenommen und nicht Teil der Regel.

Verworfen: **B** (Wunsch statt Mechanismus), **C**.

### Entscheidung 3: Was bei „aus“ wirkt und was nicht

| bleibt wirksam | geht aus |
|---|---|
| `Strg+Enter`, `Umschalt+Strg+Enter` (Neue Aufgabe), jede Kombination mit Strg/Alt/Meta | `b`, `n`, `g b`, `g p`, `g e`, die Fensterkürzel `e b s k m` (`d` entfällt, PO #162 (3), Freigabe #298) im Aufgabenfenster, `?` |
| `Escape` (Boards schließen, Bewegen abbrechen, Info-Bearbeitung abbrechen, Lagemenü schließen), `Enter`, Pfeile, `Home`, `End` an Registereinträgen (Boardwechsel, Info-Griff, Lagemenü) | jedes künftige Ein-Zeichen-Kürzel und jede Folge, die mit einem beginnt |
| Tab, Enter und Pfeile an Bedienelementen (Browser, Menü, Dialog, Fokusfalle), Esc in Fenstern, Enter in Feldern (Hörer am Element) | — |

Begründung: Esc, Enter, Tab, Pfeile sind benannte Tasten ohne Zeichen und keine Zeichenkürzel im Sinn von 2.1.4; Strg-Kombinationen sind ausgenommen (Modifikator). `?` ist ein Zeichenkürzel (PO #162 (2)); die Hilfe bleibt über den Eintrag „Tastenkürzel“ im Kontomenü erreichbar (ADR-0094 Entscheidung 4). Folge `g p`: schon der erste Teil `g` ist ein Zeichen, die ganze Folge fällt.

### Entscheidung 4: Lese- und Schreibweg

- **Lesen**: `GET /api/wer` → `vorlieben: { thema, tastenkuerzel }`; `tastenkuerzel` ist ein Wahrheitswert. Fehlende Zeile liefert `{ "system", true }`. Der Browser deutet ein fehlendes Feld (alter Server, neuer Browser) als `true`.
- **Schreiben**: `PATCH /api/wer/vorlieben` nimmt `{ "thema"?: text, "tastenkuerzel"?: true|false }`, **mindestens ein bekanntes Feld, jedes höchstens einmal, nur bekannte Felder**. Der Typ ist streng: `thema` nur als Text, `tastenkuerzel` nur als `true`/`false` (nicht `"true"`, nicht `1`, nicht `null`). Form-Fehler (leer, unbekanntes Feld, doppeltes Feld, falscher JSON-Typ für das Feld) → 400 `anfrage.ungueltig`; gültiger Typ mit nicht erlaubtem Wert (`thema` außerhalb der drei Wörter) → 400 `vorlieben.ungueltig`. Teilweises Ändern bleibt: ein gesendetes Feld ändert nur seine Spalte (zwei Browser mit altem Stand setzen sich nicht gegenseitig das andere Feld zurück); letzter Schreiber gewinnt je Feld.
- `Vorliebenfeld` trägt neben `Text` einen Wahrheitswert (`bool?`) und die Art des Werts; `VorliebenSetzen` prüft Form und Typ **vor** jedem Zugriff (heutige Eigenschaft: eine abgewiesene Änderung rührt die Datenbank nicht an). `IVorliebenzugriff.SetzeThemaAsync` wird zu einem Setzen mit Teiländerung `{ Thema?, Tastenkuerzel? }`; das Upsert (`UPDLOCK, HOLDLOCK`, Angriffsmatrix I0163 G1) ändert nur die gesendeten Spalten und legt eine neue Zeile mit den Vorgaben der anderen an.
- Antwort 200 mit dem **vollständigen** Satz; Auth, Sitzungspflicht (Key → 403 `anmeldung.sitzung-erforderlich`), Körpergrenze (`Jsonanfrage.LiesBegrenztAsync`, 16 KiB, 413 `anfrage.zu-gross`, vor dem Puffern), kein Ereignis, keine Historie: **unverändert** (ADR-0060 Entscheidung 4). Protokollzeile `vorlieben.gesetzt benutzer=<id> felder=<namen>` nennt jetzt die tatsächlich gesendeten Feldnamen (heute fest `thema`), nie den Wert.

### Entscheidung 5: „Nicht gespeichert“ und Zurückspringen im Browser

`vorlieben.js` führt den Zustand der Vorlieben **je Feld** (bestätigter Wert, aktueller Wert, jüngste offene Wahl, Zähler) statt einmal fürs Thema; jedes Feld hat seine eigene Reihe (eine Anfrage zur Zeit je Feld, die jüngste Wahl gewinnt) und sendet einen `PATCH` mit nur diesem Feld. Das Muster der Anzeige-Vorlieben bleibt Zug um Zug: sofort anwenden, sichern, bei Fehler (nicht 200, Antwort stimmt nicht) auf den letzten bestätigten Serverstand zurück und Ereignis `nicht-gespeichert` — jetzt mit `feld`; eine abgelaufene Sitzung nimmt die Antwort nicht mehr an (`sitzung`-Zähler), 401 zeigt „Sitzung abgelaufen“. Der Beobachter (`beobachte`) bekommt `{ art, feld, … }`; **zwei Schalter** (Anzeige-Fläche, Kürzelhilfe) hören denselben Beobachter und zeigen immer denselben Stand (eine Quelle der Wahrheit: `kanbanE.vorlieben.tastenkuerzel()`). Beim Rücksprung zieht `vorlieben.js` auch `tasten.setzeZeichenkuerzel` nach.

Kein Gerätespiegel für den Schalter (anders als das Thema): Das Thema braucht ihn für den ersten Zug vor dem ersten Zeichnen, der Schalter nicht (Entscheidung 2: vor der Anmeldung löst nichts etwas aus). `thema-start.js` und `liesSpiegel` bleiben unberührt. Folge: ein **zweiter Tab** desselben Browsers übernimmt die Änderung erst beim nächsten Seitenstart oder Anmelden (akzeptierte Schwäche 1).

### Entscheidung 6: Kürzelhilfe nennt den Schalter und fokussiert ihn

| | **A Schalterzeile im Fußbereich der Hilfe; `kuerzelhilfe.oeffne({ aufSchalter: true })` vom Kontomenü-Eintrag, `?` öffnet mit Fokus auf der Überschrift** | B Fokus immer auf den Schalter | C Schalter nur in „Anzeige“, die Hilfe verweist nur |
|---|---|---|---|
| PO #161 (2) „in der Kürzelhilfe als Zeile mit Fokus auf dem Schalter“ | ja, über den Weg ohne Taste | ja | **nein** |
| ADR-0094 Entscheidung 6 (Fokus Überschrift beim Öffnen per `?`) | gewahrt | gebrochen (Dialogname wird nicht vorgelesen) | gewahrt |
| Schwäche | Fokus hängt vom Weg ab, ein Test je Weg | Überschrift ohne Fokus | nicht erfüllt |

Gewählt **A**. Dass bei „aus“ nur der Menü-Weg bleibt (`?` ist aus), fällt mit dem Fokus auf dem Schalter zusammen. Die Liste der Hilfe zeigt bei „aus“ **weiter alle Kürzel** (ADR-0094 Entscheidung 6); die Zeichenkürzel tragen den Zusatz „aus“ (Eintrag `ausgeschaltet`, abgeleitet aus Entscheidung 2, kein zweiter Wahrheitsstand), Strg-Kombinationen und benannte Tasten nicht. Die Fläche der Zeile (Schalter, Text, Meldung „Nicht gespeichert“ im Dialog, weil der Dialog modal ist und der Streifen der Anzeige dahinter nicht erreichbar bleibt) zeichnet der gestalter (Artboard).

Der Schalter in „Anzeige“ ist eine zweite Gruppe neben „Thema“ (`anzeige.js`); die Meldung „Nicht gespeichert“ nennt das Feld (Text je Feld, der Kopf „Nicht gespeichert“ bleibt wörtlich).

### Entscheidung 7: Sicherheit und Oberfläche

- **Sicherheit**: kein neuer Weg, keine neue Berechtigung, kein neuer Datenträger; berührt ist die Eingabeverarbeitung eines bestehenden Weges (Typstrenge, doppelte Felder). Der Schalter ist eine Bedienhilfe der Anzeige, **kein Schutz**: nichts wird durch „an“ oder „aus“ erlaubt oder verboten (Rechte bleiben am Server, X00002). Die Angriffsmatrix I0163 wird um die Zeilen der Eingabeform ergänzt (Auflage, siehe Konsequenzen).
- **Oberfläche**: **ja, Artboard nötig** — D0018 `#anzeige` bekommt die Gruppe „Tastenkürzel“ (Schalter, an/aus ohne Farbe lesbar, „Nicht gespeichert“, 1120 und 360 px, hell und dunkel); `#kuerzelhilfe` bekommt die gefüllte Schalterzeile im Fußbereich (an, aus, Zustand „Nicht gespeichert“, Kennzeichnung „aus“ an den Zeichenkürzeln). Wortlaute sind Vorschläge bis zur Freigabe durch den product-owner.

## Entscheidung

Entscheidungen 1–7 wie gewählt. Bausteine: [A00034 Tastenregister](../Architektur/A00034-tastenregister.md) (Ableitung und Schalter), [A00107 Vorlieben](../Architektur/A00107-vorlieben.md) (Spalte, Weg), [A00108 Anzeige-Vorlieben der Oberfläche](../Architektur/A00108-anzeige-vorlieben-der-oberflaeche.md) (Zustand je Feld, Schalter), [A00149 Kürzelhilfe](../Architektur/A00149-kuerzelhilfe-der-oberflaeche.md) (Schalterzeile, Fokus); Aspekt [X00016 Ein-Zeichen-Kürzel](../Architektur/Aspekte/X00016-ein-zeichen-kuerzel.md).

### Test zuerst (je einmal rot gewesen)

- **Einheit, Register (ohne Browser, `Tastenprobe`)**: Einträge `n` (Ort `board`), `b`, `g p`, `?` (Ort `*`), `Strg+Enter`, `Umschalt+Strg+Enter`, `Escape`, `ArrowDown` und `Enter` (Eintrag mit `imEingabefeld`); „aus“: `b`, `n`, `?` und `g`,`p` lösen nichts aus, `g` zeigt keine Folgemarke; `Strg+Enter`, `Escape`, `Enter` lösen aus; „an“: alle wie vorher; Umlegen mitten in der Folge verwirft sie. Mutant: Regel ohne Prüfung des Folgenpräfixes → `g p` löst bei „aus“ aus → rot. Positivkontrolle: dieselbe Probe mit „an“.
- **Abtasttest (Allquantor)** im Programm: alle Seiten und Fenster der gebauten Oberfläche durchgehen (Board, Aufgabenfenster mit offenem Reiter, Benutzer, Alle Boards, Einrichten, Neue Aufgabe), `tasten.registrierte()` (nur zum Prüfen) liefert jeden Eintrag; je Eintrag mit Ein-Zeichen-Teil: bei „aus“ löst die echte Taste nichts aus (Positivkontrolle: bei „an“ die Mehrheit schon). Ein neues Kürzel eines späteren Moduls fällt hier automatisch hinein.
- **Integration (echte Datenbank)**: `PATCH {tastenkuerzel:false}` → `GET /api/wer` zeigt `false` und unverändertes Thema; zweite Sitzung von `mi` sieht es, `jb` nicht (Mutant `WHERE BenutzerId` entfernt); Key → 403; ohne Sitzung → 401; `{"tastenkuerzel":"false"}`, `1`, `null`, `{"tastenkuerzel":true,"tastenkuerzel":false}`, `{}`, `{"andere":1}` → 400 `anfrage.ungueltig`; `{"thema":"x"}` → 400 `vorlieben.ungueltig`; `{"thema":"dunkel","tastenkuerzel":false}` setzt beide; zwei gleichzeitige erste `PATCH` auf verschiedene Felder → eine Zeile, beide 200, beide Werte erhalten (Rennprobe über die Sperre des Upserts); 413 mit Content-Length und chunked; Migration auf Bestandsdaten: vorhandene Zeile bekommt `true`.
- **Browser (Kriterium)**: `mi` schaltet in „Anzeige“ aus → `b`, `n`, `g p` wirkungslos; neuer Browserkontext, Anmeldung → ebenso; `Strg+Enter` im Neue-Aufgabe-Dialog, Tab, Esc, Enter in Elementen wirken; Hilfe über „Tastenkürzel“ im Kontomenü hat den Fokus auf dem Schalter, der „aus“ nennt; Schalter in der Hilfe umlegen, Anzeige-Fläche zeigt dasselbe; `PATCH` mit 500 (Route abfangen) → Schalter springt zurück, „Nicht gespeichert“ steht sichtbar und im Dialog; verzögerter Fake (Gelerntes „UI-Tests mit verzögert antwortendem Fake“): zwei schnelle Wahlen, letzter Stand gewinnt.

### Betrieb

Keine Konfiguration. Migration `0046_…` (Nummer beim Bau prüfen), idempotent im Rahmen der vorhandenen Einspielung, rückwärtsverträglich für einen Release-Schritt (neue Spalte mit Vorgabe, alter Code liest sie nicht). Fehlerpfad: Datenbank nicht erreichbar → Lesen wie die übrige Anmeldung, Schreiben 503 `vorlieben.ueberlastet`, der Schalter springt zurück. Beobachtbarkeit: Protokollzeile `vorlieben.gesetzt` mit Feldnamen; Gesundheit unverändert.

## Konsequenzen

- WCAG 2.1.4 ist mit „aus“ (und dem Zugang ohne Taste) erfüllt; „Umbelegen“ bleibt ein späterer Ausbau (die Ableitung der Zeichenkürzel im Register ist dafür der Ansatzpunkt).
- Der Körper des `PATCH` wird mehrfeldig und typisiert. I0069 (`signaleOben`, Wahrheitswert) hängt sich an dieselbe Stelle; wer später auf `main` kommt, führt zusammen (Feldliste, Antwort, Migration) — kein Strukturbruch.
- `vorlieben.js` wird von „ein Zustand“ auf „Zustand je Feld“ umgebaut; das Thema darf dabei nicht regredieren (die vorhandenen Themaproben `Thema*BrowserTests` bleiben der Wächter).
- **Durchsetzung (Makro, X00016)**: der Abtasttest über alle registrierten Einträge und der Registertest mit Mutant; kein Linter. Ein Ein-Zeichen-Kürzel an einem Element mit Fokus (nicht im Register) bleibt außerhalb und ist nach 2.1.4 zulässig; ein **Hörer am Dokument außerhalb von `tasten.js`** wäre eine Abweichung — Review-Punkt der Rolle `architektur-reviewer` und eine Zählprobe (`grep` in einem Testlauf über `wwwroot/*.js`: `document.addEventListener("keydown"` nur in `tasten.js`).
- **Auflage Angriffsmatrix**: `Dokumentation/Sicherheit/Angriffsmatrix-I0163.md` wird für I0254 um die Zeilen der Eingabeform ergänzt (Typstrenge, doppelte Felder, Teilfeld-Rennen); der security-reviewer prüft sie bei der Karte.
- `aria-keyshortcuts` an Auslösern von Ein-Zeichen-Kürzeln (`b` am Umschalter, `?` am Menü-Eintrag) werden bei „aus“ entfernt (sonst kündigt die Hilfstechnik ein Kürzel an, das nicht wirkt); die sichtbare `<kbd>`-Beschriftung bleibt (Sollte, ein Wächter in der Browserprobe: kein `aria-keyshortcuts` mit Ein-Zeichen-Wert bei „aus“).

## Akzeptierte Schwächen

1. Ein zweiter Tab desselben Browsers folgt dem Schalter erst beim nächsten Seitenstart oder Anmelden (kein Gerätespiegel, kein Benutzerstrom — ADR-0060 Entscheidung 6 gilt weiter).
2. „Zeichenkürzel“ wird aus der Kombination **abgeleitet**: eine ungewöhnliche Schreibweise (`"Shift+a"` statt `"Umschalt+a"`) würde falsch erkannt; die Abtastung über alle registrierten Einträge und die Prüfung beim `registriere` (nur bekannte Namen der Modifikatoren) fangen das.
3. Bei „aus“ zeigt die Hilfe alle Kürzel; ein Mensch kann `b` lesen und es nicht benutzen können — die Kennzeichnung „aus“ hält das fest.
4. Der Schalter ist je Benutzer, nicht je Gerät: wer ein Gerät mit Sprachsteuerung und eines ohne hat, schaltet für beide.

## Pre-Mortem

| Wie scheitert es | Frühzeichen | Gegenmaßnahme |
|---|---|---|
| Ein künftiges Modul registriert ein Kürzel in einer Schreibweise, die die Ableitung nicht erkennt, und es bleibt bei „aus“ wirksam | Abtasttest rot; Registrierung wirft bei unbekanntem Modifikator | Abtasttest über alle Einträge ohne Pflege; `registriere` weist unbekannte Modifikatoren ab |
| Rücksprung nach Fehlschlag zieht das Register nicht mit (Schalter zeigt „an“, Register „aus“) | Browser-Probe mit 500 auf `PATCH` rot | `vorlieben.js` setzt Anzeige, Register und Beobachter an **einer** Stelle (`zeige`); Probe prüft nach dem Rücksprung ein Kürzel |
| `vorlieben.js` je Feld bricht das Thema (gemeinsame Zähler, Spiegel, `storage`) | `Thema*BrowserTests` rot | Thema behält Spiegel und `storage`; neue Felder nutzen nur die Reihe je Feld; Themaproben als Wächter |
| `PATCH` mit zwei Feldern verliert eines im Upsert (nur eine Spalte im `UPDATE`) | Integrationstest „beide gesetzt“ rot | Teiländerung als Wertobjekt; ein `UPDATE` mit nur den gesendeten Spalten; Mutant: eine Spalte weggelassen |
| Nutzer schaltet aus und findet den Weg zurück nicht (Hilfe unerreichbar) | Browser-Probe „nur Tab/Enter/Esc“ rot | Kontomenü-Eintrag ist unabhängig vom Schalter (ADR-0094 E4); Fokus auf dem Schalter |

## Fragen an den PO (mit Empfehlung; keine blockiert)

1. Zeigt die Hilfe bei „aus“ die Zeichenkürzel weiter (Empfehlung, ADR-0094 E6: ja, mit Zusatz „aus“) oder blendet sie sie aus? Ohne Antwort gilt die Empfehlung.
2. Soll der Fokus der Hilfe **immer** auf den Schalter gehen, auch beim Öffnen per `?` (PO #161 (2) wörtlich), oder nur beim Öffnen über den Kontomenü-Eintrag (Empfehlung, wahrt ADR-0094 E6: Überschrift beim Öffnen per `?`; bei „aus“ ist der Menü-Weg ohnehin der einzige)? Ohne Antwort gilt die Empfehlung; das Kriterium „fokussiert ihn“ wird über den Menü-Weg abgenommen.

## Quellen / Bezuege

- WBS `Dokumentation/Planung/kanbane.md` I0254 (Z. 1565), I0161, I0162, I0163, I0069; PO 2026-12-14 #161 (2), #162 (2) in `AI-Team/po-entscheidungen.md` (Z. 523, 535)
- [ADR-0060](0060-anzeige-vorlieben-je-benutzer-eigene-tabelle-mit-typisierten-spalten-lesen-in-get-api-wer-aendern-per-patch-nur-mit-sitzung-thema-vor-dem-ersten-zeichnen-aus-geraetespiegel-server-gewinnt.md), [ADR-0093](0093-hauptnavigation-und-seitenkuerzel-seiten-melden-ihr-ziel-selbst-an-nur-gebautes-und-erlaubtes-wird-angeboten-menue-mehr-und-g-folgen-aus-einer-liste-folgezustand-und-seitenweiter-ort-im-tastenregister-rechte-nur-als-anzeige.md), [ADR-0094](0094-kuerzelhilfe-eigener-baustein-liest-die-liste-des-tastenregisters-fensterstapel-und-hilfe-in-jedem-register-fenster-zugang-auch-ohne-taste-fensterkuerzel-melden-die-abschnitte-an.md)
- [A00034](../Architektur/A00034-tastenregister.md), [A00107](../Architektur/A00107-vorlieben.md), [A00108](../Architektur/A00108-anzeige-vorlieben-der-oberflaeche.md), [A00149](../Architektur/A00149-kuerzelhilfe-der-oberflaeche.md), [X00016](../Architektur/Aspekte/X00016-ein-zeichen-kuerzel.md)
- Beleg im Code: `Source/KanbanE.Web/wwwroot/{tasten.js:127-177, vorlieben.js, anzeige.js, kuerzelhilfe.js:74, navigation.js:15, aufgabe-neu.js:392-395, aufgabe-fenster.js:740, anmeldung.js:367/720}`, `Source/KanbanE.Web/Vorlieben/{Vorliebenendpunkt.cs, Vorliebenantwort.cs}`, `Source/KanbanE.BL/Vorlieben/{VorliebenSetzen.cs, VorliebenRepository.cs, Vorliebenfeld.cs, IVorliebenzugriff.cs}`, `Source/KanbanE.BL/Migrationen/0031_benutzervorliebe.sql`; W3C, Understanding SC 2.1.4 Character Key Shortcuts (https://www.w3.org/WAI/WCAG21/Understanding/character-key-shortcuts.html, nicht neu abgerufen; Inhalt aus PO #161 (2) und dem Gedächtnis, kein Zitat)
