---
id: R00061
status: Neu
datum: 2026-12-03
---

# R00061: Eine Zeichenregel für einzeilige Namen, Titel und Bezeichnungen

## Beschreibung

Namen von Personen, Benutzern und Keys, Aufgabentitel, Labels, Boardtitel und die Bezeichnungen von Klassen, Signalen und Anwendungen sind einzeilige Texte, die andere Menschen lesen. Heute prüft jedes dieser Felder Zeichen auf seine eigene Weise — der Boardtitel gar nicht —, und unsichtbare oder richtungsumschaltende Zeichen (U+200B, U+202E, LRM) kommen durch. Künftig gilt für alle dieselbe Regel: kein Steuerzeichen, kein Zeilen- oder Absatztrenner, kein Richtungs- oder unsichtbares Formatzeichen; einzige Ausnahme ZWJ/ZWNJ zwischen zwei sichtbaren Zeichen, damit Emoji-Folgen und persische oder indische Namen möglich bleiben. Ein Verstoß ist 400 mit dem Code des Felds, und die Oberfläche zeigt ihn am Feld.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 „Weboberfläche und REST-API gleichberechtigt“ (eine Regel, gleich für Mensch und Agent) und Zielbild 2 „Benutzer mit Rechten je Board“: ein Name, der einen anderen vortäuscht (`"Al\u202Epha"` erscheint als „Alahp“), untergräbt, wer was getan hat.

**Eine Regel an einer Stelle, Länge und Code beim Feld.** Die Zeichenregel steht im Topic Fremdtext ([A00101](../Dokumentation/Architektur/A00101-fremdtext.md), ADR-0052 Teil 2); jedes Feld behält seine Längengrenze, seine Eindeutigkeit und seinen Fehlercode. Neu ist nur der Code `board.titel-ungueltig`. Gespeicherte Altwerte mit jetzt verbotenen Zeichen werden weder umgeschrieben noch beim Lesen geprüft; wer sie unverändert erneut sendet, bekommt den Feldcode und korrigiert am Feld (PO 2026-12-03, `AI-Team/po-entscheidungen.md` Zeilen 144–147).

### Domänenbezug
- [Person](../Dokumentation/Domaenenwissen/D00040-person.md)
- [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)

## User Stories

Unsichtbare Zeichen stehen hier in der Schreibweise `\uXXXX`, damit sie lesbar sind; gemeint ist jeweils das eine Zeichen.

### US-1
**Kein Name täuscht einen anderen vor**

Als Superadmin möchte ich, dass ein Name mit unsichtbarem oder richtungsumschaltendem Zeichen abgewiesen wird, damit in Personenliste, Zuständigen und Historie niemand unter einem Namen erscheint, der anders aussieht, als er geschrieben ist.

**Szenario: Person mit unsichtbarem Zeichen**
- **Gegeben** der Superadmin auf der Seite „Personen“ und 12 Personen
- **Wenn** er eine Person mit dem Namen `"Alpha\u200B"` oder `"\u202Eabc"` anlegt
- **Dann** steht am Feld „Name“ „Gib einen Namen mit 1 bis 200 Zeichen ohne Steuerzeichen ein.“, und es gibt weiter 12 Personen
- **Und** mit „Alpha“ entsteht die Person

**Szenario: Klassenbezeichnung mit Richtungsumschalter**
- **Gegeben** der Superadmin in der Klassenvorgabe
- **Wenn** er die Klasse `probe` mit der Bezeichnung `"a\u202Eb"` anlegt
- **Dann** steht der Fehler am Feld „Bezeichnung“, und die Klasse entsteht nicht

### US-2
**Emoji-Folgen und persische Namen bleiben möglich**

Als `mi` möchte ich Titel mit Emoji-Folgen und Kolleginnen mit persischem Namen eintragen, damit die Regel nur das Täuschen verhindert, nicht das Schreiben.

**Szenario: Emoji-Folge und ZWNJ**
- **Gegeben** das Board „Entwicklung“
- **Wenn** `mi` eine Aufgabe `"👨\u200D👩 Familienansicht"` anlegt und der Superadmin eine Person `"می\u200Cخواهم"` (mit ZWNJ) anlegt
- **Dann** entstehen beide, und Titel und Name werden Zeichen für Zeichen so gelesen, wie sie gesendet wurden

**Szenario: ZWJ am Rand**
- **Gegeben** der Superadmin
- **Wenn** er eine Person `"\u200DAlpha"` anlegt
- **Dann** wird sie mit `name.ungueltig` abgewiesen

### US-3
**Ein Boardtitel mit Steuerzeichen wird am Feld abgewiesen**

Als `mi` möchte ich beim Anlegen eines Boards sehen, warum mein (eingefügter) Titel nicht angenommen wird, damit ich ihn korrigiere, statt ein Board mit unsichtbarem Zeichen im Titel zu bekommen.

**Szenario: Boardtitel mit Richtungsumschalter**
- **Gegeben** `mi` öffnet „Board anlegen“
- **Wenn** sie den Titel `"A\u202EB"` einsetzt und anlegt
- **Dann** steht am Feld „Titel“ „Gib einen Titel mit 1 bis 100 Zeichen ohne Steuerzeichen ein.“, der Titel bleibt stehen, der Fokus liegt im Feld, und kein Board entsteht
- **Und** mit „Entwicklung 2“ wird das Board angelegt

### US-4
**Ein Altwert bleibt lesbar und wird beim Ändern korrigiert**

Als Superadmin möchte ich, dass eine Klasse, deren Bezeichnung aus der Zeit vor dieser Regel ein jetzt verbotenes Zeichen trägt, unverändert angezeigt wird und ich beim nächsten Ändern erfahre, was zu korrigieren ist, damit nichts still umgeschrieben wird.

**Szenario: Altwert ändern**
- **Gegeben** die Klasse `alt` mit der Bezeichnung `"Alt\u202Ewert"` und Farbe „amber“ aus der Vorversion
- **Wenn** der Superadmin die Klassenvorgabe öffnet und bei `alt` nur die Farbe auf „blue“ ändert
- **Dann** steht die Bezeichnung in der Liste unverändert als Text, das Speichern zeigt den Fehler am Feld „Bezeichnung“, und die Farbe bleibt „amber“
- **Und** mit der Bezeichnung „Altwert“ gelingt das Speichern

## Funktionale Anforderungen

- Einzeilige Felder: Aufgabe `titel` und `labels`, Board `titel`, Klassen- und Signal-`bezeichnung`, Anwendung `name` und `repository`, Person- und Benutzer-`name`, Key-`name`.
- Verboten in jedem einzeiligen Feld: Steuerzeichen (Kategorie `Cc`, auch Tab und U+0085), Zeilen- und Absatztrenner (`Zl`, `Zp`), Formatzeichen (`Cf`: U+200B, LRM/RLM U+200E/U+200F, ALM U+061C, U+202A–U+202E, U+2066–U+2069, U+2060–U+2064, U+FEFF, U+00AD, U+FFF9–U+FFFB, Tags U+E0001 und U+E0020–U+E007F).
- Einzige Ausnahme: U+200C (ZWNJ) und U+200D (ZWJ), wenn unmittelbar davor und danach ein Zeichen steht, das weder Leerzeichen noch verboten noch selbst ZWJ/ZWNJ ist. Erlaubt bleiben Kombinationszeichen (Akzente, Variationsselektor U+FE0F), private Zeichen und noch nicht zugewiesene Zeichen (dazu zählen die Nichtzeichen U+FFFE, U+FFFF, U+FDD0–U+FDEF und U+nFFFE/F; sie sind in einzeiligen Feldern erlaubt).
- Ein gültiger Wert wird in NFC gespeichert und getrimmt (neu für Klasse, Signal, Anwendungsname, Person, Benutzer und Key) und trägt mindestens ein sichtbares Zeichen (Buchstabe, Ziffer, Satzzeichen, Symbol). `repository` wird nur auf verbotene Zeichen geprüft, ohne NFC und Trim (Verweis, nicht Anzeige).
- Längengrenzen und -einheiten bleiben, wie sie sind (Titel 200, Label 50, Boardtitel 100, Anwendungsname 60 Codepunkte; Klasse und Signal 60, Person und Benutzer 200, Key 64 UTF-16-Einheiten).
- Codes: `titel.ungueltig`, `labels.ungueltig`, neu `board.titel-ungueltig`, `klasse.bezeichnung-ungueltig`, `signal.bezeichnung-ungueltig`, `anwendung.name-ungueltig`, `anwendung.repository-ungueltig`, `name.ungueltig` (Person, Benutzer, Key); die API-Beschreibung nennt `board.titel-ungueltig` am Weg „Board anlegen“.
- Die Oberfläche zeigt `board.titel-ungueltig` in „Board anlegen“ am Feld „Titel“ mit dem Wortlaut „Gib einen Titel mit 1 bis 100 Zeichen ohne Steuerzeichen ein.“ (PO Zeile 147); alle übrigen Feldmeldungen bleiben wörtlich wie gebaut.
- Gespeicherte Altwerte werden nicht migriert, nicht beim Lesen geprüft und unverändert als Text angezeigt; unverändert erneut gesendet (PUT von Klasse, Signal, Anwendung; PATCH `labels` mit der ganzen Liste) gelten sie als neuer Wert.
- Die Zeichenregel steht an genau einer Stelle; eine eigene Zeichenprüfung eines Felds außerhalb davon macht das Gate rot.

## Nicht-funktionale Anforderungen

- Sicherheit: kein Weg nimmt in einem einzeiligen Feld ein verbotenes Zeichen an (Abtastung über alle Wege); Abweisungen protokollieren die Ursache, nie den Text (Leitplanke 11).
- Benutzerfreundlichkeit: jede Abweisung steht am Feld, die Eingabe bleibt stehen; Wortlaute wie gebaut bzw. vom PO freigegeben.
- Performance: die Regel läuft je Feld einmal über höchstens einige hundert Zeichen; keine messbare Wirkung auf Leitplanke 12.

## Akzeptanzkriterien

Je Kriterium steht in Klammern die vorgeschlagene Testebene; der entwickler nennt die gewählte im Bericht. Die Abnahme-Proben der Karte #193 und des architekt (`arch-208/uebergabe-planer.md`) stehen wörtlich in K1 bis K4, in der Schreibweise `\uXXXX`; sie sind auf main rot. Die Angaben „heute …“ stammen aus der Bestandstabelle der ADR-0052 (Quelltext `main` 4408caf) und aus den Proben von security-reviewer (#201) und architekt; in der Detailplanung nicht am Programm nachgeprobt — der Test zuerst zeigt sie rot.

### Namen
- [x] **K1** Gegeben der Superadmin und 12 Personen, wenn er eine Person `"Alpha\u200B"` oder `"\u202Eabc"` anlegt, dann 400 `name.ungueltig` (heute 201) und es bleiben 12 Personen; ebenso für einen Benutzer und für einen eigenen Key `"Alpha\u200B"` (Key-Zahl unverändert); „Alpha“ als Person wird angelegt (12 + 1 = 13). (Interactor bzw. API-Akzeptanz; Einheitstest der Regel) Beleg (Ebene: API-Akzeptanz und Einheit): `EinzeilerregelFelderTests.Wenn_der_Superadmin_Person_Benutzer_oder_Key_mit_…` (Zahlen von Personen, Benutzern, Keys unverändert, „Alpha“ +1); Einheit `EinzeilerTests`, `PersonenangabenregelTests`, `KeynameTests`.

### Titel und Bezeichnungen
- [x] **K2** Gegeben der Superadmin bzw. `mi` mit `entwicklung#1` „Login reparieren“, wenn die Klassenbezeichnung `"a\u202Eb"`, die Signalbezeichnung `"a\u200Bb"`, der Anwendungsname `"kanban\u2066E"`, das Repository `"git@x:\u202Ey"`, der Aufgabentitel `"Login\u200Ereparieren"` (LRM, beim Anlegen und beim Ändern) oder das Label `"ui\u200F"` (RLM) gesendet wird, dann je 400 mit dem Code des Felds (`klasse.bezeichnung-ungueltig` — heute 2xx —, `signal.bezeichnung-ungueltig`, `anwendung.name-ungueltig`, `anwendung.repository-ungueltig`, `titel.ungueltig`, `labels.ungueltig`), nichts entsteht und `entwicklung#1` heißt weiter „Login reparieren“; „Probe“ wird je Feld angenommen. (API-Akzeptanz; Einheitstest der Feldregeln) Beleg (API-Akzeptanz und Einheit): `EinzeilerregelFelderTests.Wenn_der_Superadmin_Klasse_Signal_oder_Anwendung_mit_…` (POST und PUT, Lesesicht gleich), `EinzeilerregelAufgabenTests` (Titel anlegen und ändern, Label); Einheit `KlassenwertTests`, `SignalwertTests`, `AnwendungswertTests`, `AufgabeneingabepruefungTests`, `FeldregelnTests`.

### Boardtitel
- [x] **K3** Gegeben `mi` mit 2 Boards, wenn sie ein Board mit dem Titel `"A\nB"` über die API bzw. `"A\u202EB"` in „Board anlegen“ anlegt, dann 400 `board.titel-ungueltig` (heute 201), es bleiben 2 Boards, und in „Board anlegen“ steht am Feld „Titel“ „Gib einen Titel mit 1 bis 100 Zeichen ohne Steuerzeichen ein.“, der Titel bleibt stehen und der Fokus liegt im Feld; „Entwicklung 2“ wird angelegt (3 Boards). (API-Akzeptanz; Browser für den Fehler am Feld — Fehlerpfad durch die Oberfläche) Beleg (API-Akzeptanz und Browser): `BoardAnlegenTests.Wenn_mi_ein_Board_mit_Steuer_Richtungs_oder_Nullbreitenzeichen_anlegt_…` (2 → 2 → 3 Boards), `BoardAnlegenImBrowserTests.Wenn_mi_einen_Titel_mit_Richtungsumschalter_einsetzt_…`; Beschreibung `BeschreibungspruefungTests.Wenn_ein_Agent_Board_Anlegen_nachliest_…`; Einheit `BoardtitelpruefungTests`.

### Ausnahme und Speicherform
- [x] **K4** Gegeben `mi` und der Superadmin, wenn der Aufgabentitel `"👨\u200D👩"` und der Personenname `"می\u200Cخواهم"` gesendet werden, dann je 201 und beide werden unverändert gelesen; `"\u200DAlpha"` (Rand), `"Al\u200D\u200Dpha"` (doppelt) und `"Al \u200Dpha"` (neben Leerzeichen) als Personenname → je 400 `name.ungueltig`; der Personenname `"Rene\u0301"` (5 UTF-16-Einheiten) wird als „René“ mit U+00E9 gelesen (4 Einheiten). (Einheitstest der Regel; API-Akzeptanz für je einen Fall) Beleg (Einheit und API-Akzeptanz): `EinzeilerTests`, `PersonenangabenregelTests.Wenn_der_Name_ZWNJ_…`, `EinzeilerregelAufgabenTests.Wenn_mi_eine_Aufgabe_mit_LRM_…` (Familienansicht), `EinzeilerregelFelderTests` (persischer Name, „René“ mit 4 Einheiten, ZWJ am Rand, doppelt, neben Leerzeichen).

### Jedes einzeilige Feld
- [x] **K5** Gegeben jedes Zeichenkettenfeld, das die Beispieltabelle der Beschreibungsprüfung als `einzeilig` führt (R00060 K4), an jedem Weg mit Körper, wenn es `"Al\u202Epha"`, `"Alpha\u200B"`, `"Al\u2028pha"` oder `"Al\u0007pha"` trägt, dann ist jede Antwort 400 mit einem Code `*.ungueltig` dieses Felds, nie 2xx, nie 5xx; Mutant „`Keyname` ohne die gemeinsame Regel“ → diese Abtastung rot; Mutant „`Personenname` prüft wieder selbst `char.IsControl`“ → Architekturtest R11 rot mit Datei und Zeile. (Akzeptanztest, Abtastung über alle einzeiligen Felder; Architekturtest) Beleg (Akzeptanz-Abtastung und Architekturtest): `BeschreibungspruefungTests.Wenn_ein_Agent_in_irgendein_einzeiliges_Feld_…` über alle Felder der Art `einzeilig` (auch `repository`), mit Zählung „jedes Feld geprobt“; `ZeichenklassenTests.R11_…`; Mutanten „Keyname ohne Einzeiler“ und „Personenname prüft wieder selbst char.IsControl“ rot (Bericht 193-entwickler-1).

### Altwerte
- [x] **K6** Gegeben die Klasse `alt` mit der Bezeichnung `"Alt\u202Ewert"` und Farbe „amber“ aus der Vorversion (im Test per SQL in der Test-Datenbank gesetzt), wenn der Superadmin die Klassenvorgabe liest, dann kommt die Bezeichnung Zeichen für Zeichen unverändert und wird als Text angezeigt; speichert er `alt` mit unveränderter Bezeichnung und Farbe „blue“, dann 400 `klasse.bezeichnung-ungueltig`, die Maske zeigt den Fehler am Feld „Bezeichnung“ und die Farbe bleibt „amber“; mit „Altwert“ gelingt es. (Integrationstest für Lesen und Ändern; Browser für den Fehler am Feld) Beleg (API-Akzeptanz gegen die echte Test-Datenbank und Browser): `KlassenpflegeBrowserTests.Wenn_eine_Bezeichnung_aus_der_Vorversion_einen_Richtungsumschalter_traegt_…` (Altwert per SQL, Lesen unverändert, PUT 400, Fehler am Feld, Farbe amber, „Altwert“ gelingt).

## Betroffene Verzeichnisstruktur

- Regel: neues Topic `Source/KanbanE.BL/Fremdtext/` (`Einzeiler`, Zeichenklasse); `Source/KanbanE.BL/Aufgaben/Einzeilertext.cs` wandert dorthin.
- Feldregeln: `KanbanE.BL/Aufgaben/` (Titel, `Labelregel.cs`), `KanbanE.BL/Boards/Boardtitelpruefung.cs`, `KanbanE.BL/Klassenvorgabe/Klassenwerte.cs`, `KanbanE.BL/Signale/Signalwerte.cs`, `KanbanE.BL/Anwendungsregister/Wertregeln.cs`, `KanbanE.BL/Personen/Personenname.cs`, `KanbanE.BL/Benutzer/Keys/Keyname.cs`; `Ablagepfad` nutzt nur die Zeichenklasse.
- Adapter: `KanbanE.Web/Boards/Boardendpunkt.cs` (Code und Beschreibung), `KanbanE.Web/wwwroot/board-anlegen.js` (Meldung am Feld).
- Tests: Einheit `KanbanE.BL.Tests/Fremdtext/`, Architekturtest R11 in `KanbanE.BL.Tests/Architektur/`, Akzeptanz `KanbanE.AcceptanceTests/Testfaelle/Api/` (Abtastung d) und die Testfälle der Felder.
- Keine Migration.

## Technische Überlegungen

### Ablauf

Vorplanung nach ADR-0052 Teil 2 (Option 2A) — welche Bubbles es am Ende werden, entscheidet der entwickler.

1. **Einzeiler** `Fremdtext.Einzeiler.Pruefe(string? roh)`
   - 1.1 je `Rune` über `Rune.DecodeFromUtf16` mit Status (Status ≠ `Done` → ungültig; nie `EnumerateRunes`, das ersetzt still durch U+FFFD)
   - 1.2 NFC → Trim
   - 1.3 verbotene Klassen; Ausnahme ZWJ/ZWNJ zwischen zwei erlaubten, nicht leeren Zeichen
   - 1.4 mindestens ein sichtbares Zeichen (`L*`, `N*`, `P*`, `S*`)
2. **Feldregel** je Feld: Einzeiler → Länge in der Einheit des Felds → Eindeutigkeit (wo es sie gibt) → Wert oder Feldcode
3. **Boardtitel**: neuer `Titelgrund.Ungueltig` → `board.titel-ungueltig`; Oberfläche bildet ihn am Feld ab
4. **Durchsetzung**: R11 (Quelltext), Abtastung (d) über die Feldart `einzeilig` aus R00060

Datenfluss der WBS (I0208, Vorplanung):

- B0689 Einzeiler im Topic Fremdtext: Rohtext → gültiger Text oder ungültig (2-4)
- B0690 Aufgabentitel und Labels über den Einzeiler (2)
- B0691 Boardtitel über den Einzeiler, Code `board.titel-ungueltig` (2)
- B0692 Boardtitel-Fehler in „Board anlegen“ (2)
- B0693 Klassen-, Signal- und Anwendungswerte über den Einzeiler (2-4)
- B0694 Personen-, Benutzer- und Keynamen über den Einzeiler (2)
- B0695 Architekturtest R11 (2)
- B0696 Abtastung (d) über jedes einzeilige Feld (2)
- B0697 Zählprobe der Altwerte auf der Demo-Datenbank (2)

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** die Feldregeln der Liste oben; `Boardendpunkt` (`.Fehler(400, …)` und Abbildung `Titelgrund`); `board-anlegen.js` (`titelFehler`).

- `Einzeiler` (statische Klasse, Operation, pur) — bringt einzeiligen Fremdtext in die Speicherform oder weist ihn ab, ohne Wurf.
  - `Einzeilerergebnis Pruefe(string? roh)`
- `Einzeilerergebnis` (DTO, immutable) — gültiger Text oder „ungültig“.
- `Zeichenklasse` (statische Klasse, Operation, pur) — Prüfung einer Zeichenfolge ohne NFC und Trim für Felder mit eigener Form (Repository, Ablagepfad).
  - `bool IstVerboten(Rune zeichen)`
- Architekturtest R11 (Quelltextregel) mit benannten Ausnahmen (Suchtextregeln der `GET`-Parameter, `Startausgang`).

### Änderungen an bestehenden Klassen

- `Titelregel`, `Labelregel` (eigene `char`-Prüfung entfällt), `Boardtitelpruefung` (neu mit Zeichenprüfung), `Klassenwerte`, `Signalwerte`, `Wertregeln` (Anwendung), `Personenname`, `Keyname`: delegieren an `Einzeiler`; `Ablagepfad` nutzt `Zeichenklasse`.
- `Boardendpunkt`: Code `board.titel-ungueltig` in der Fehlerliste und der Abbildung.

## Tests

Nach der Test-Pyramide: Einheitstests der Regel und der Feldregeln ohne Provider (K1, K2, K4), Akzeptanztests über den API-Treiber (K1–K5), Architekturtest R11 (K5), Integrationstest für den Altwert (K6), Browser nur für die Fehler am Feld (K3 Boardtitel, K6 Klassenbezeichnung) — Fehlerpfad durch die Oberfläche, nicht Hot Path.

**Kandidaten für Unit Tests (pure Logik nach IOSP):**
- `Einzeiler`, `Zeichenklasse` — Text rein, Urteil raus.
- Jede Feldregel — Einzeiler plus Länge, ohne Datenbank.

**Integration:** Lesen und Ändern des Altwerts gegen die echte Test-Datenbank (K6).
**E2E:** „Board anlegen“ mit `"A\u202EB"`; Klassenvorgabe mit Altwert.

## Abhängigkeiten

- Abhängig von: I0207 Ungültiges Unicode an der JSON-Tür abweisen (rot, R00060) — Feldart `einzeilig` in der Beispieltabelle; ohne sie hat die Abtastung K5 keine Menge.
- Blockiert: Teilaufgaben-Text (`karte/104`, R00051) und Herkunft (`karte/108`) — beide prüfen Zeichen selbst und stellen beim Rebase auf die gemeinsame Regel um (R11).

## Offene Fragen

- Keine, die den Bau aufhält. ZWJ/ZWNJ-Ausnahme, LRM/RLM/ALM-Verbot, Altwerte und Wortlaut `board.titel-ungueltig` hat der product-owner am 2026-12-03 entschieden (Zeilen 144–147).
- Eindeutigkeit bei optisch gleichen Namen: `"Al\u200Dpha"` ist nach der Ausnahme erlaubt und kann neben „Alpha“ stehen (ADR-0052 nimmt das bewusst in Kauf, Matrix-Kandidat M8); kanonisch gleiche Schreibweisen fallen durch NFC zusammen (M9). Ob die Eindeutigkeitsprüfung beide trennt, hält die Angriffsmatrix des security-reviewer fest; eine Änderung der Eindeutigkeit ist nicht Teil dieser Anforderung.

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- **Vor dem Merge**: Zählprobe der Altwerte auf `kanbanE_Demo`, nur lesend, je Tabelle und Spalte der einzeiligen Felder, geurteilt mit derselben Regel (B0697). Treffer 0 → Merge; Treffer > 0 → Bericht an den product-owner vor dem Merge; bei echten Nutzerdaten geht die Folge an den Auftraggeber. Kein Löschen, keine Migration.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser sind drei Befunde derselben Lücke: Personen- und Benutzernamen nehmen U+200B und U+202E an (#193, Security-Review #24), die Klassenbezeichnung nimmt Richtungsumschalter an (#207, Matrix I0101), und der Boardtitel hat gar keine Zeichenprüfung (Befund des architekt). Ursache ist nicht ein vergessenes Zeichen, sondern fünf Fassungen derselben Regel, zwei davon je `char` statt je Codepunkt — jede Karte hat ihre eigene Lücke hinterlassen. Wenn alle einzeiligen Felder an eine Regel delegieren, dann schließt eine Änderung an einer Datei die Lücke überall, und R11 sorgt dafür, dass keine sechste Fassung entsteht; die Abtastung über die Feldart erfasst jedes neue einzeilige Feld von selbst. Die ZWJ/ZWNJ-Ausnahme hält die Regel auf das Täuschen begrenzt, sodass sie keine Namen und Emoji-Folgen kostet, die Menschen wirklich schreiben.

## Missing-Docs

- Welche Zeichen `Rune.GetUnicodeCategory` in .NET 10 als `Format` meldet, ist durch die Probe des architekt (ADR-0052 „Erprobt“) belegt, nicht gegen die Unicode-Version der Laufzeit dokumentiert.

## Notizen

- Umfang: Eine Zeichenregel für einzeilige Namen, Titel und Bezeichnungen (I0208) = 9 Bubbles: 7 Standard (~2h), 2 unklar (2–4h). Rest: 14h klar + 4–8h unklar · Richtwerte (ungemessen).
- Verworfene Alternativen (ADR-0052): nur eine gemeinsame Zeichentabelle (der Ablauf — je `char`, NFC, Sichtbarkeit — bliebe verteilt); pauschal an der JSON-Tür (nur `anfrage.ungueltig`, kein Fehler am Feld).
- Bewusst außerhalb: Längen einheitlich in Codepunkten (braucht Schemaverbreiterung, eigene Entscheidung); mehrzeilige Texte (`beschreibung`, Info-`text`) und Geheimnisse (`passwort`) — für sie gilt nur die JSON-Tür (R00060); Kürzel, Schlüssel, Anmeldename, Farbe, Art, Stufe, Fälligkeit (ASCII-Form oder Liste).
- Bau: auf eigenem Zweig von `main`, nachdem Karte #208 (R00060) gemerged ist. #207 geht in dieser Anforderung auf; ihr Titel-Teil ist auf `main` erledigt (`f2b4e2a`).
- Herkunft: Karten #193 und #207; Labels `sicherheit` (Täuschung über Richtungs- und unsichtbare Zeichen), `fehlerpfad` (neuer Code `board.titel-ungueltig`, Altwerte werden beim Ändern abgewiesen), `oberflaeche` (neue Meldung am Feld „Titel“ in „Board anlegen“), `text` (neuer Wortlaut, API-Beschreibung), `architektur` (neues Topic Fremdtext A00101, Regel R11).
