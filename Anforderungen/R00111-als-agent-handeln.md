---
id: R00111
status: Erledigt
datum: 2026-12-11
---

# R00111: Als Agent handeln — Wer-Kopf am Key, handelnde Person neben dem Benutzer, Historie nennt beides

## Beschreibung

Eine Factory arbeitet mit **einem** API-Key ihres Menschen und rund zehn Rollen. Mit dem Kopf `X-KanbanE-Wer: <kürzel>` sagt jede Rolle bei jedem Aufruf, als welche Agenten-Person sie handelt. kanbanE prüft den Kopf, bevor ein Endpunkt etwas tut. Jede Spur der Handlung nennt danach die handelnde Person **und** den Benutzer des Keys, also Historie, Kommentar, Teilaufgabe, Fortschritt, Board-Info und Protokoll. Leser sehen „entw · über Key von st“. Rechte, Sichtbarkeit und Eigentum bleiben dabei allein beim Benutzer des Keys. Ein Kopf erweitert nie etwas.

Erlaubt sind die eigene Person des Key-Benutzers und jede aktive Person der Art Agent, nie ein anderer Mensch. Ein Fehler im Kopf (falsche Schreibweise, leer, doppelt, unbekannt, stillgelegt, umbenannt) bricht den Aufruf mit eigenem Code ab. Er gilt nie still als „ohne Kopf“, und ein umbenanntes Kürzel wird nie umgeleitet.

Nicht Teil: Agentenregeln, die an der Art der handelnden Person hängen (WIP, Spalten `human`, Board-Einstellungen: I0044–I0046), Reservierung (I0037), `ueber` im Verlauf der Aufgabe (I0113) und beim Lesen der Spaltenwechsel (I0043, je mit ihrer Karte), eine Zuordnung Agent ↔ Benutzer (PO-Frage 1, Variante C), der Kopf bei einer Browser-Sitzung (wird nicht gelesen, PO-Frage 4).

**Ersetzt für Key-Wege: R00103 K14** — der Satz „ein Kopf `X-KanbanE-Wer: entw` ändert nichts an der Antwort oder der Historie (handelnde Person bleibt `mi`, bis I0032)“ gilt ab dieser Anforderung **nur noch für die Sitzung**. Mit Key gelten K1–K9 dieser Anforderung. Ebenso werden die Matrix-Zeilen „Kopf ohne Wirkung“ an Key-Wegen zu Zeilen „Kopf wirkt“, für die Sitzung bleiben sie bestehen (I0102 B9, I0104 B6, I0105 B9, I0106 A9, I0199 A7 und gleichartige). R00103 selbst wird nicht geändert.

Zahlt ein auf: [Vision](R00000-vision.md): Menschen und Agenten arbeiten an denselben Boards, die Historie zeigt, wer gehandelt hat (Zielbild 1). Leitplanken 6 (Mensch und Agent gleichberechtigt über die API), 7 (Zurechenbarkeit), 11 (Protokoll ohne Kopfwert), 2 (eine Abfrage mehr je Aufruf mit Kopf). Kein Widerspruch zur Vision.

### Domänenbezug
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md), [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md), [Person](../Dokumentation/Domaenenwissen/D00040-person.md), [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md), [Kürzel](../Dokumentation/Domaenenwissen/D00041-kuerzel.md), [Abgelöstes Kürzel](../Dokumentation/Domaenenwissen/D00056-abgeloestes-kuerzel.md)
- [Historie](../Dokumentation/Domaenenwissen/D00015-historie.md), [Protokoll](../Dokumentation/Domaenenwissen/D00023-protokoll.md), [Protokollzeile](../Dokumentation/Domaenenwissen/D00024-protokollzeile.md)

## User Stories

Gegeben für alle Stories: die eingerichtete Instanz (Superadmin `sa`, Ablageordner festgelegt). `st` ist Benutzer und Mensch mit Recht `bearbeiten` auf Board „Entwicklung“, `mi` ist ein weiterer Mensch mit Leserecht auf „Entwicklung“. `st` hat mit seiner Sitzung den Key „factory“ angelegt (R00034) und die Agenten-Personen `entw` und `alt` angelegt (R00033). Alles Gegebene entsteht über die API.

### US-1
**Mit dem Key als Agent auftreten und es nachprüfen**

Als Rolle `entw` der Factory von `st` möchte ich mit „factory“ und `X-KanbanE-Wer: entw` fragen, als wer ich handle, damit ich vor dem ersten Schreiben weiß, dass mein Kürzel gilt.

**Szenario: Kopf mit Agent**
- **Gegeben** „factory“ von `st` und der aktive Agent `entw`
- **Wenn** `GET /api/wer` mit „factory“ und `X-KanbanE-Wer: entw` gerufen wird
- **Dann** nennt die Antwort den Benutzer `st` (flache Felder wie bisher) und `person` `{kuerzel: "entw", name: "Entwickler", art: "agent"}` mit `ueberKey: true`

**Szenario: Ohne Kopf handelt der Eigentümer**
- **Gegeben** „factory“ von `st`
- **Wenn** `GET /api/wer` ohne Kopf gerufen wird
- **Dann** nennt `person` `st` mit `ueberKey: false`

### US-2
**Ein falscher Kopf wird laut**

Als `st` möchte ich, dass meine Factory mit einem falschen oder leeren Kürzel sofort abgewiesen wird, damit sie nie unbemerkt unter meinem Namen schreibt.

**Szenario: Fremder Mensch**
- **Gegeben** „factory“ von `st` und der Mensch `mi`
- **Wenn** eine Aufgabe auf „Entwicklung“ mit `X-KanbanE-Wer: mi` angelegt wird
- **Dann** antwortet kanbanE 403 `{"fehler":"wer.keine-vertretung"}`, und „Entwicklung“ hat keine neue Aufgabe

**Szenario: Leere Skriptvariable**
- **Gegeben** „factory“ von `st`
- **Wenn** `GET /api/wer` mit `X-KanbanE-Wer:` (leerer Wert) gerufen wird
- **Dann** antwortet kanbanE 400 `{"fehler":"wer.ungueltig"}`

### US-3
**Die Historie nennt beides**

Als `mi` möchte ich in der Historie sehen, welcher Agent gehandelt hat und über wessen Key, damit ich Arbeit der Factory der richtigen Rolle und dem verantwortlichen Menschen zuordne.

**Szenario: Aufgabe als Agent anlegen**
- **Gegeben** „factory“ von `st` und der Agent `entw`
- **Wenn** die Aufgabe „Release prüfen“ auf „Entwicklung“ mit `X-KanbanE-Wer: entw` angelegt wird
- **Dann** nennt die Historie der Aufgabe `entw` als handelnde Person und `st` als Benutzer des Keys

**Szenario: Kopf erweitert keine Rechte**
- **Gegeben** „factory“ von `st`, `st` hat kein Recht auf Board „Personal“
- **Wenn** eine Aufgabe auf „Personal“ mit `X-KanbanE-Wer: entw` angelegt wird
- **Dann** antwortet kanbanE wie ohne Kopf (404 `board.nicht-gefunden`), und „Personal“ ist unverändert

### US-4
**Umbenannte und stillgelegte Agenten handeln nicht weiter**

Als `st` möchte ich, dass ein Agent nach Umbenennen oder Stilllegen mit dem alten Stand nicht weiterarbeitet, damit eine vergessene Konfiguration nicht unter falschem Namen schreibt.

**Szenario: Umbenannt (#202)**
- **Gegeben** der Agent `pk` wurde in `pko` umbenannt
- **Wenn** ein Key mit `X-KanbanE-Wer: pk` eine Aufgabe anlegt
- **Dann** wird er abgewiesen (eigener Fehlercode, nie Umleitung auf `pko`), und mit `pko` gelingt es

**Szenario: Stillgelegt und zurückgeholt**
- **Gegeben** `st` hat `alt` stillgelegt
- **Wenn** „factory“ mit `X-KanbanE-Wer: alt` `GET /api/wer` ruft, und nach dem Zurückholen von `alt` erneut
- **Dann** kommt zuerst 403 `wer.stillgelegt`, danach 200 mit `person` `alt`, ohne Neustart

### US-5
**Lesen, über wessen Key gehandelt wurde**

Als `mi` möchte ich bei Kommentar und Fortschritt einer Aufgabe sehen „entw · über Key von st“, damit ich ohne Historie erkenne, dass ein Agent über den Key eines Menschen schrieb.

**Szenario: Kommentar und Fortschritt eines Agenten**
- **Gegeben** `entw` hat mit „factory“ die Aufgabe „Release prüfen“ kommentiert („Build grün“) und den Fortschritt „Tests laufen“ gesetzt
- **Wenn** `mi` die Aufgabe im Aufgabenfenster öffnet
- **Dann** stehen beim Kommentar und beim Fortschritt „entw · über Key von st“

**Szenario: Eigene Handlung ohne Zusatz**
- **Gegeben** `st` hat mit „factory“ ohne Kopf kommentiert („Freigabe“)
- **Wenn** `mi` die Aufgabe öffnet
- **Dann** steht beim Kommentar nur `st`, ohne „über Key von“

### US-6
**Sehen, als wer ein Key zuletzt handelte**

Als `st` möchte ich in meiner Key-Liste sehen, als welche Person „factory“ zuletzt handelte, damit ich unerwartete Rollen erkenne.

**Szenario: Erster Aufruf der Minute**
- **Gegeben** „factory“ wurde seit über einer Minute nicht benutzt
- **Wenn** in derselben Minute zuerst `entw`, dann `alt` und dann `st` mit „factory“ rufen und `st` danach seine Key-Liste liest
- **Dann** steht bei „factory“ unter „Handelte zuletzt als“ `entw`

## Funktionale Anforderungen

- Der Kopf `X-KanbanE-Wer` wird nur bei Zugang mit Key an Wegen mit Key-Freigabe gelesen, und zwar bei jedem solchen Aufruf, lesend wie schreibend. Bei einer Sitzung und an anonymen Wegen wird er weder gelesen noch geprüft (ADR-0072 Frage 5 A).
- Reihenfolge der Prüfungen: 401 (Ausweis) → 403 `anmeldung.sitzung-erforderlich` → 403 `passwort.wechsel-erforderlich` → Kopf → Endpunkt. Ohne gültigen Ausweis erfährt niemand etwas über den Kopf.
- Form: Name ohne Rücksicht auf Groß-/Kleinschreibung. Der Wert muss die Kürzelregel erfüllen (1–8 Zeichen aus `a–z0–9`), ordinal und exakt verglichen. Der Kopf darf höchstens einmal kommen. Leer, Leerraum, Großbuchstaben, fremde Zeichen, Komma oder ein zweites Mal ergeben 400 `wer.ungueltig`. Ausnahme Rand-Leerraum (`entw `, ` entw`): 400 in der Auflösung und über HTTP/2; über HTTP/1.1 schneidet Kestrel ihn vor der Anwendung ab, der Wert gilt als `entw` (PO 6, 2026-12-11; ADR-0072 Frage 2).
- Auflösung: Form → Person mit diesem Kürzel → bei Fehlen das Kürzelregister. Die eigene Person ist erlaubt und gleichwertig mit „ohne Kopf“. Ein aktiver Agent ist erlaubt. Ein anderer Mensch, auch ohne Benutzer, ergibt 403 `wer.keine-vertretung`. Ein stillgelegter Agent ergibt 403 `wer.stillgelegt`. Ein abgelöstes Kürzel ergibt 403 `wer.umbenannt`, ein unbekanntes 403 `wer.unbekannt`. Kein Zwischenspeicher.
- Jede Abweisung ist `{"fehler":"<code>"}`, byte-gleich je Code. Der Körper nennt weder den Kopfwert noch das neue Kürzel.
- Die handelnde Person steht in jeder Zeile mit Personenspalte, die ein Aufruf schreibt. Der Benutzer des Keys steht überall dort, wo er heute steht. Neu ist die Spalte `AufgabeFortschritt.GesetztVonPersonId`, gefüllt aus dem Bestand. Sonst gibt es keine Schemaänderung (ADR-0072 Frage 7).
- Rechte, Sichtbarkeit, Mandant und `Instanzrecht` lesen nie die handelnde Person.
- `GET /api/wer` bekommt additiv `person {kuerzel, name, art}` und `ueberKey`. Kommentare, Fortschritt und Board-Info bekommen additiv `ueber {kuerzel, name}` (Person des Key-Benutzers) bzw. `null`, wenn beide dieselbe Person sind. Das gilt für alle mit Leserecht, nie mit Anmeldename.
- Das Aufgabenfenster zeigt an Kommentar und Fortschritt „<kürzel> · über Key von <kürzel>“, wenn `ueber` gesetzt ist.
- Nutzungsvermerk (A00110, PO 7): der Zeitpunkt „zuletzt benutzt“ wird nach gültigem Key vermerkt, auch wenn Freigabe, Passwortpflicht oder Kopf abweisen; der Vermerk steht, bevor die Abweisung geschickt wird. „Handelte zuletzt als“ ändert nur ein zugelassener Aufruf, eine Abweisung lässt die Person stehen. Geschrieben wird nur, wenn `ZuletztBenutztAm` vor der aktuellen Minute liegt, also höchstens einmal je Key und Minute in jeder Mischung aus zugelassenen und abgewiesenen Aufrufen. „Handelte zuletzt als“ ist die Person des ersten Aufrufs der letzten Minute, wenn dieser zugelassen war; war er abgewiesen, bleibt die Person einer früheren Minute stehen (PO 5 und 7, ADR-0072 Frage 8).
- Protokoll: `api.endpunkt` trägt bei Zugang Key das Feld `handelnde` (Person-Id). Abweisungen tragen den Code als `grund`. Der Kopfwert steht in keiner Zeile.
- API-Beschreibung: `X-KanbanE-Wer` erscheint als Parameter `in: header` an jedem Weg mit `auch-key`, dazu 400/403. Der Kopf `ausweis` in `GET /api/endpunkte` und die Seite `GET /api` nennen Form, Regeln, die fünf Codes und ein Beispiel.

## Nicht-funktionale Anforderungen

- Sicherheit: Identität und Vertretung sind eine Grenze. Die **Angriffsmatrix des security-reviewer liegt vor dem Bau vor**, und ihre Zeilen werden Testfälle. Ziele stehen in ADR-0072 „Konsequenzen“.
- Last: höchstens eine zusätzliche Abfrage je Aufruf mit Kopf (zwei bei unbekanntem Kürzel), keine ohne Kopf. Der Vermerk wird höchstens einmal je Key und Minute geschrieben und als **Zähler** geprüft, nicht über die Wanduhr.
- Größe (ADR-0024): `openapi.json` ≤ 327 680 Byte, `endpunkte` ≤ 32 768 Byte. Beides wird vor und nach dem Bau gemessen und steht im Bericht. Wird eine Grenze erreicht, geht eine Frage an den PO.

## Akzeptanzkriterien

In Klammern steht die vorgeschlagene Testebene, die endgültige nennt der entwickler. Zugriffsgrenzen laufen als Akzeptanztest über den API-Treiber gegen das echte Programm, denn die Prüfung sitzt in der `Anmeldepflicht` vor dem Endpunkt. Die reine Auflösung (Form, Vertretung) läuft als Einheitstest gegen den Interactor `Handelndenaufloesung`. Ein Browser-Test kommt nur für die Darstellung im Aufgabenfenster (K14, Browser-Eigenes). Heute rot (be6b98d2): der Kopf wird nirgends gelesen, `GET /api/wer` hat kein `person`, die Historie nennt bei Kopf `entw` die Person `st`.

Fertig-Kriterium von I0032 im Wortlaut: „Gegeben ein Key von `st` und die Agenten-Person `entw`, wenn eine Aufgabe mit `X-KanbanE-Wer: entw` angelegt wird, dann nennt die Historie `entw` als handelnde Person und `st` als Benutzer des Keys; ohne Wer-Header handelt `st`, mit dem Kürzel eines anderen Menschen kommt 403, und `GET /api/wer` nennt Benutzer und Person.“ K1, K2 und K6 prüfen es. Kriterium aus #202 (I0199, ADR-0049) im Wortlaut: „Gegeben der Agent `pk` wurde in `pko` umbenannt, wenn ein Key mit `X-KanbanE-Wer: pk` eine Aufgabe anlegt, dann wird er abgewiesen (eigener Fehlercode, nie Umleitung auf `pko`), und mit `pko` gelingt es.“ K10 prüft es.

### Kopf auflösen und „wer bin ich“ (F0063)

- [x] **K1** Gegeben „factory“ von `st` und der aktive Agent `entw`, wenn `GET /api/wer` mit `X-KanbanE-Wer: entw` gerufen wird, dann nennen `anmeldename` und `kuerzel` `st`, die Rechte-Felder sind gleich der Antwort ohne Kopf, `person` ist `{kuerzel: "entw", name: "Entwickler", art: "agent"}` und `ueberKey` `true`. Ohne Kopf, mit `X-KanbanE-Wer: st` und mit der **Sitzung** von `st` samt Kopf `entw` ist `person` `st` und `ueberKey` `false`. (Akzeptanz)
- [x] **K2** Gegeben „factory“ von `st`, wenn `GET /api/wer` und `POST /api/aufgaben` (auf „Entwicklung“) je mit `X-KanbanE-Wer: mi` bzw. `xyz` gerufen werden, dann kommt 403 `{"fehler":"wer.keine-vertretung"}` bzw. 403 `{"fehler":"wer.unbekannt"}`, je Code an beiden Wegen byte-gleich, und „Entwicklung“ hat keine neue Aufgabe. Ein abgebildeter Mensch `lb` ohne Benutzer ergibt ebenfalls `wer.keine-vertretung`. (Akzeptanz)
- [x] **K3** Gegeben „factory“ von `st`, wenn `GET /api/wer` mit Kopfwert `ENTW`, leer, `entw,entw`, zwei Kopfzeilen `entw`, 9 Zeichen `entwickle`, `%65ntw` oder `ént` gerufen wird, dann antwortet jeder Aufruf 400 `{"fehler":"wer.ungueltig"}`, über HTTP/1.1 wie über HTTP/2. Rand-Leerraum ist protokollabhängig (PO 6, 2026-12-11): `entw ` (Leerzeichen am Ende) und ` entw` ergeben 400 `wer.ungueltig` in der Einheit und über HTTP/2; über HTTP/1.1 schneidet Kestrel den Rand ab, und `GET /api/wer` nennt `person` `entw` mit `ueberKey: true`. Mutant „leerer Wert = kein Kopf“ → rot. (Einheit für die Form samt Rand-Leerraum; Akzeptanz für drei Werte, darunter leer und doppelt; Rand-Leerraum nie über HTTP/1.1 auf 400 prüfen, sondern nur in der Einheit und in einem HTTP/2-Test)
- [x] **K4** Gegeben ein nie vergebener Key passender Form bzw. ein Key, dessen Benutzer das Passwort wechseln muss, wenn mit Kopf `mi` gerufen wird, dann kommt 401 `anmeldung.erforderlich` bzw. 403 `passwort.wechsel-erforderlich` und nie ein Code `wer.…`. An `POST /api/wer/keys` (nur Sitzung) mit „factory“ und Kopf `xyz` kommt 403 `anmeldung.sitzung-erforderlich`. An den anonymen Wegen (`GET /api/instanz`) ändert der Kopf `xyz` nichts. (Akzeptanz)
- [x] **K5** Gegeben die Aufrufe aus K1–K3, wenn das Protokoll gelesen wird, dann trägt jede Zeile `api.endpunkt` mit Key das Feld `handelnde` (Id von `entw` bzw. `st`), jede Abweisung `anfrage.abgewiesen` den Code als `grund`, und keine Zeile enthält den Kopfwert (Positivkontrolle: Kopfwert `zzmarke1` gesendet, Text `zzmarke1` in keiner Zeile, die Abweisung selbst steht). `openapi.json` nennt `X-KanbanE-Wer` an jedem Weg mit `auch-key` als Parameter `in: header` samt 400 und 403. `GET /api/endpunkte` nennt unter `ausweis` den Kopf mit Form, den fünf Codes und einem Beispiel. Beide Größen bleiben unter der Grenze, gemessen vorher/nachher. (Akzeptanz)

### Die Handlung trägt die Person (F0064)

- [x] **K6** Gegeben „factory“ von `st` und `entw`, wenn die Aufgabe „Release prüfen“ auf „Entwicklung“ mit `X-KanbanE-Wer: entw` angelegt wird, dann nennt `GET /api/aufgaben/{guid}` in der Historie `entw` als handelnde Person und `st` als Benutzer des Keys. Ohne Kopf nennt sie `st` als beides. (Akzeptanz)
- [x] **K7** Allquantor: Gegeben jeder Schreibweg der festen Key-Liste (`FalscheMethode.Keys.cs`, am Stand be6b98d2 gezählt 21: 19 aus I0031, 2 Fortschritt aus I0239), wenn er mit „factory“ und `X-KanbanE-Wer: entw` gelingt, dann steht in **jeder** Zeile mit Personenspalte, die der Aufruf schreibt (Historie, Spaltenwechsel, Board-Ereignis, Kommentar, Teilaufgabe, Board-Info, Fortschritt), `entw` und in keiner `st`, und jede Benutzerspalte nennt `st`. Positivkontrolle: Zahl der gefahrenen Wege = Zahl der Schreibwege der Liste, und je Weg ist mindestens eine Zeile gelesen. Kommt ein Schreibweg hinzu, schlägt der Test fehl, bis er abgetastet ist. Der Mutant „`KommentarRepository` liest wieder `b.PersonId`“ → rot. (Akzeptanz)
- [x] **K8** Gegeben „factory“ von `st` (bearbeiten auf „Entwicklung“, kein Recht auf „Personal“, `eingeladen` auf „Lesen“), wenn jeder Schreibweg der Liste mit und ohne `X-KanbanE-Wer: entw` an „Personal“, „Lesen“ und „Entwicklung“ gerufen wird, dann ist der Statuscode mit und ohne Kopf derselbe (404, 403 `recht.fehlt` bzw. Erfolg). Architekturtest: kein Zugriff auf `Handelnde` in `Rechte`, `Instanzrecht` und Sichtbarkeit, Mutant „Rechteprüfung liest `Handelnde`“ → rot. (Akzeptanz und Architektur)
- [x] **K9** Gegeben der Quelltext von `KanbanE.BL`, wenn der Architekturtest ihn abtastet, dann leitet außerhalb von `Benutzer`, `Benutzerverwaltung` und `Personen` keine Schreibanweisung die Person aus `dbo.Benutzer` ab (`b.PersonId`, `EigenePersonId`). Ausnahmen stehen als benannte Liste, der Mutant „`b.PersonId` in einem `INSERT`“ → rot. Die Migration füllt `AufgabeFortschritt.GesetztVonPersonId` für Bestandszeilen aus der Person des Benutzers (Fortschritt von `st` vor der Migration → „von `st`“ danach). (Architektur, Integration)

### Stillgelegt und umbenannt (F0065)

- [x] **K10** #202 wörtlich: Gegeben der Agent `pk` wurde in `pko` umbenannt, wenn ein Key mit `X-KanbanE-Wer: pk` eine Aufgabe anlegt, dann wird er abgewiesen (eigener Fehlercode, nie Umleitung auf `pko`), und mit `pko` gelingt es. Prüfbar heißt: 403 `{"fehler":"wer.umbenannt"}`, der Körper enthält `pko` nicht, „Entwicklung“ hat danach genau die eine Aufgabe von `pko`. (Akzeptanz)
- [x] **K11** Gegeben `st` legt `alt` mit seiner Sitzung still, wenn „factory“ gleich danach mit `X-KanbanE-Wer: alt` `GET /api/wer` ruft, dann kommt 403 `{"fehler":"wer.stillgelegt"}`. Nach dem Zurückholen gelingt der nächste Aufruf ohne Neustart mit `person` `alt` (kein Zwischenspeicher). (Akzeptanz)

### Zeigen und vermerken (F0066)

- [x] **K12** Gegeben `entw` hat mit „factory“ die Aufgabe „Release prüfen“ kommentiert („Build grün“), ihren Fortschritt gesetzt („Tests laufen“) und den Info-Text von „Entwicklung“ gesetzt („Factory läuft“), wenn `mi` Kommentare, Aufgabe und Board-Info liest, dann nennt jede Angabe `entw` mit `ueber` `{kuerzel: "st", name: …}`, und kein Feld nennt den Anmeldenamen von `st`. (Akzeptanz)
- [x] **K13** Gegeben `st` hat mit „factory“ ohne Kopf kommentiert („Freigabe“) und mit Sitzung den Fortschritt gesetzt, wenn `mi` liest, dann ist `ueber` je `null`. (Akzeptanz)
- [x] **K14** Gegeben die Lage aus K12 und K13, wenn `mi` die Aufgabe im Aufgabenfenster öffnet, dann steht bei „Build grün“ und beim Fortschritt „entw · über Key von st“, bei „Freigabe“ nur `st`. Ein Agentenname `<b>x</b>` erscheint als Text. Bei 360 px Breite gibt es kein waagerechtes Scrollen. (Browser: Darstellung und DOM-Sicherheit)
- [x] **K15** Gegeben „factory“ wurde seit über einer Minute nicht benutzt (gestellte Uhr), wenn in derselben Minute nacheinander `entw`, `alt`, `st` und sieben weitere Agenten mit „factory“ rufen, dann schreibt der Vermerk genau einmal (Zähler der Schreibungen = 1), und die Key-Liste von `st` nennt „Handelte zuletzt als“ `entw`. In der nächsten Minute ruft `alt`, danach nennt sie `alt`. Nach gültigem Key wird der Zeitpunkt „zuletzt benutzt“ auch bei abgewiesenem Kopf, abgewiesener Freigabe und Passwortpflicht vermerkt; „Handelte zuletzt als“ ändert nur ein zugelassener Aufruf (PO 7, 2026-12-11). Die Fälle beginnen je in einer neuen Minute mit „Handelte zuletzt als“ `alt`:
  - (a) der erste Aufruf der Minute trägt den abgewiesenen Kopf `mi` (403 `wer.keine-vertretung`) ⇒ „zuletzt benutzt“ ist diese Minute, „Handelte zuletzt als“ bleibt `alt`, Zähler 1;
  - (b) nach (a) ruft in derselben Minute `entw` zugelassen ⇒ Zähler bleibt 1, „Handelte zuletzt als“ bleibt `alt`;
  - (c) der erste Aufruf der Minute ist `entw` zugelassen ⇒ Zeitpunkt diese Minute und „Handelte zuletzt als“ `entw`, Zähler 1;
  - (d) der erste Aufruf der Minute wird von der Freigabe (`POST /api/wer/keys` mit „factory“, 403 `anmeldung.sitzung-erforderlich`) bzw. der Passwortpflicht abgewiesen ⇒ wie (a).

  In jeder Mischung aus zugelassenen und abgewiesenen Aufrufen höchstens 1 `UPDATE` je Key und Minute. Der Herzschlag eines offenen Ereignisstroms schreibt über mehrere Takte 0 Mal. Mutanten → rot: „alte Bedingung `ZuletztAlsPersonId <> @PersonId`“ (Zähler 10), „Vermerk hinter dem Kopf“ (Fall (a): Zeitpunkt bleibt in der Vorminute). (Integration und Akzeptanz)

### Bestandstests, die sich ändern (vorher benannt)

Diese Tests werden bewusst umgestellt, nicht gelöscht, und der Diff jedes Tests nennt das Kriterium. Der Kopf-Teil von R00103 K14 („`X-KanbanE-Wer: entw` ändert nichts“) läuft künftig mit **Sitzung**, mit Key gilt K6. Die Abtastliste `FalscheMethode.Keys.cs` bleibt unverändert, weil keine neuen Wege dazukommen. Dazu kommen Tests mit fester Feldmenge von `GET /api/wer` und der Endpunktliste (`ausweis`) sowie die Tests von R00102 zum Vermerk: ihre Zählererwartung bei Personenwechsel wird auf höchstens 1 `UPDATE` je Key und Minute angeglichen (neue Bedingung, K15), die Mischfälle aus zugelassenen und abgewiesenen Aufrufen folgen K15 (a)–(d). Neu kommt ein Reihenfolge-Test „Vermerk vor Abweisung“: ein nach gültigem Key abgewiesener Aufruf (Kopf, Freigabe, Passwortpflicht) hat den Zeitpunkt vermerkt, wenn die Abweisung beim Aufrufer ankommt, und die Person ist unverändert. Welche Dateien das genau sind, nennt der entwickler im Bericht.

## Betroffene Verzeichnisstruktur

Auflösung unter `Source/KanbanE.BL/Benutzer/Handelnde/`, Lesefragen unter `Source/KanbanE.BL/Personen/`, Wert an `Source/KanbanE.BL/Benutzer/AngemeldeterBenutzer.cs`. Prüfung in `Source/KanbanE.Web/Anmeldung/Anmeldepflicht.cs`, `GET /api/wer` in `Anmeldeendpunkt.cs`. Schreibstellen unter `Source/KanbanE.BL/Ereignisse/`, `Aufgaben/Kommentare/`, `Aufgaben/Teilaufgaben/`, `Aufgaben/Fortschritt/`, `Boards/Info/`, Vermerk unter `Source/KanbanE.BL/Keys/`, Migration unter `Migrationen/`. Oberfläche in `Source/KanbanE.Web/wwwroot/` (Aufgabenfenster, `aufgabe-fortschritt.js`), Beschreibung unter `Source/KanbanE.Web/Api/`. Tests unter `Source/KanbanE.AcceptanceTests/Testfaelle/Keys/`.

## Technische Überlegungen

### Ablauf

1. **F0063 Kopf auflösen** (B1106–B1113): Form, Person lesen, Vertretung, `Handelnde` am Benutzer mit Umbenennung `EigenePersonId`, Auflösung in der Anmeldepflicht, `GET /api/wer`, Beschreibung, Testfälle K1–K5.
2. **F0064 Handlung trägt die Person** (B1114–B1119): Schreibstellen aus dem Wert, vier SQL-Stellen mit Parameter, Migration Fortschritt, zwei Architekturtests, Allquantor K6–K9.
3. **F0065 Stillgelegt und umbenannt** (B1120–B1122): abgelöstes Kürzel lesen, Auflösung erweitern, K10–K11. Kann parallel zu F0064 laufen.
4. **F0066 Zeigen und vermerken** (B1123–B1127): `ueber` an Kommentaren, Fortschritt und Board-Info, Aufgabenfenster, Vermerk nach der Kopfauflösung und vor der Abweisung, K12–K15.

Die Bubbles sind **Vorplanung** (WBS F0063–F0066, B1106–B1127). Welche es am Ende werden, entscheidet der entwickler.

### Grobentwurf

- `Handelndenaufloesung` (Interactor, A00120): `AufloesenAsync(AngemeldeterBenutzer key, StringValues kopf, ct)` → `Handelnder | Abweisung(code)`, Nähte `LiesPersonZuKuerzel`, `LiesAbgeloestes`.
- `Handelnder` (Wert): `PersonId`, `Kuerzel`, `Name`, `Art`, `IstEigene`.
- `AngemeldeterBenutzer`: neu `Handelnde`, `PersonId` → `EigenePersonId`.
- `Schluesselaufloesung`: Auflösung ohne Vermerk, neu `VermerkeNutzung(key, personId?)`, genau einmal je Aufruf nach gültigem Key; `personId` nur bei zugelassenem Aufruf, sonst `null` (`COALESCE` hält die Person).

### Artboard

`Dokumentation/Wireframes/D0011.dc.html` (Aufgabenfenster): Bereich Kommentare und Fortschritt, Zustand „über Key von“. Nachgezeichnet vom gestalter (Commit cba99aed, dazu D0005 „Handelte zuletzt als entw“ mit „Agent“ und Minutenhinweis), freigegeben vom product-owner am 2026-12-11 ohne Änderung (PO 11). Wortlaut: „<Person> · über Key von <Eigentümer>“.

## Tests

Nach `test-pyramide`: Einheit für Form und Vertretung (Interactor mit Nähten, ohne Datenbank), Integration gegen SQL Server für Lesefragen, Schreibstellen, Migration und Vermerk, Akzeptanz über den API-Treiber für alle Zugriffsgrenzen und den Allquantor, Architekturtests für die Invarianten 2 und 3 aus A00120. Browser nur für K14. Jeder neue Test war einmal rot (Stand be6b98d2 oder Mutant).

## Abhängigkeiten

- Abhängig von: I0031 Mit API-Key aufrufen (R00103, grün), I0133 Person anlegen (R00033, grün). Genutzter Bestand: I0199 Kürzelregister (#202), I0134 Stilllegen, I0030 letzte Nutzung (R00102), I0239 Fortschritt (R00106).
- Reihenfolge innerhalb: F0063 → F0064 → F0066, F0065 nach F0063 (parallel zu F0064).
- Blockiert: I0037 (Reservierung), I0044–I0046 (Agentenregeln lesen `Handelnde.Art`), I0113 (Verlauf mit `ueber`).

## Offene Fragen

Keine. Alle Fragen hat der product-owner am 2026-12-11 entschieden (`AI-Team/po-entscheidungen.md`, Zeilen „#32 I0032 (1)–(11)“, ADR-0072):
1. Wen darf ein Key vertreten? Entschieden: die eigene Person und jeden aktiven Agenten der Instanz, nie einen anderen Menschen (wie empfohlen).
2. Wer sieht „über Key von …“? Entschieden: alle mit Leserecht, nur Kürzel und Name (wie empfohlen).
3. Nennt `wer.umbenannt` das neue Kürzel? Entschieden: nein (wie empfohlen).
4. Kopf bei Sitzung? Entschieden: nicht lesen, nicht prüfen (wie empfohlen).
5. „Handelte zuletzt als“ = Person des ersten Aufrufs der letzten Minute? Entschieden: ja, ergänzt durch 7.
6. Rand-Leerraum im Kopf über HTTP/1.1? Entschieden: K3 protokollabhängig, eingearbeitet in Funktionale Anforderungen und K3.
7. Zeitpunkt auch bei Abweisung nach gültigem Key? Entschieden: ja, eine Schreibung je Key und Minute, die Person ändert nur ein zugelassener Aufruf; eingearbeitet in Funktionale Anforderungen, K15 und die Bestandstests.
8. bis 10. (Kopf an `GET /api/wer` bei Passwortpflicht, offener Strom eines stillgelegten Agenten, `wer.umbenannt` verrät ein früheres Kürzel) gelten wie empfohlen und stehen in der Angriffsmatrix (E3–E5).
11. Nachzeichnung D0011 und D0005 freigegeben (siehe Artboard).

## Manuelle Vorbereitungstätigkeiten

- Angriffsmatrix des security-reviewer vor dem Bau (Pflicht, Ziele in ADR-0072 „Konsequenzen“). Ihre Zeilen werden Testfälle dieser Anforderung.
- Nachzeichnung D0011 durch den gestalter, Freigabe product-owner (vor F0066): erledigt, freigegeben am 2026-12-11 (PO 11).

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser: Heute schreibt jede Rolle einer Factory, die mit dem Key von `st` arbeitet, als `st`. Der Kopf `X-KanbanE-Wer` wird nirgends gelesen (ADR-0064), und vier SQL-Stellen leiten die Person aus `dbo.Benutzer` ab. Wenn die `Anmeldepflicht` den Kopf an einer Stelle für jeden Key-Aufruf auflöst und als eigenen Wert `Handelnde` neben den Benutzer legt, dann erbt jeder Weg die Auswertung, auch ein künftiger. Weil `PersonId` umbenannt wird, muss der Compiler jede Lesestelle einordnen. Weil zwei Architekturtests die Ableitung aus dem Benutzer und den Weg in die Rechte sperren, kann keine Schreibstelle still `st` schreiben, und kein Agent darf mehr als sein Eigentümer. Weil Fehler im Kopf eigene Codes bekommen und nie als „ohne Kopf“ gelten, merkt eine falsch konfigurierte Rolle es beim ersten Aufruf und schreibt nicht unter fremdem Namen. So nennt die Historie, wer gehandelt hat und wer haftet.

## Notizen

Verworfene Alternativen (ADR-0072): Auswertung nur an Schreibmethoden oder je Endpunkt, die Person-Id statt des Kürzels, Großschreibung verzeihen, nur selbst angelegte Agenten oder eine Zuordnungstabelle, 400 bei Sitzung mit Kopf, `PersonId` umdeuten, ein Parameter an jedem Schreiber.

Gegenbeispiele (Drei Amigos, ohne Dialog nach Empfehlung entschieden):
- K3: Unicode-Kürzel und URL-kodierter Wert sind aufgenommen.
- K7: ein Schreibweg ohne Personenspalte (`POST /api/personen` schreibt nur `AngelegtVonBenutzerId` und ein Ereignis) wird abgetastet. Fehlt eine Zeile mit Personenspalte, zählt die Ereigniszeile, sonst steht die Begründung im Test.
- K15: zwei Aufrufe genau an der Minutengrenze wurden verworfen, weil die gestellte Uhr sie deterministisch macht.

Umfang (gezählt aus der WBS, Richtwerte ungemessen):
- F0063: 8 Bubbles, 5 klar, 3 unklar
- F0064: 6 Bubbles, 3 klar, 3 unklar
- F0065: 3 Bubbles, 3 klar
- F0066: 5 Bubbles, 3 klar, 2 unklar
- zusammen 22 Bubbles, 14 klar (je 2 h), 8 unklar (je 2–4 h)

## Ergänzung 2026-12-13 (PO #80)

Anlass: Mit den drei Wegen der Berichtsbasis (I0080) misst `endpunkte` 33 422 Byte; die Grenze von 32 768 Byte war überschritten. Der Text oben bleibt stehen; ab diesem Datum gilt (Protokoll: `AI-Team/po-entscheidungen.md`, Zeile 478; ADR-0024, Ergänzung 2026-12-13):

- **Grenze**: `endpunkte` höchstens 40 960 Byte — in „Nicht-funktionale Anforderungen“ (Größe) gilt dieser Wert statt 32 768 Byte; gemessen wird weiter vor und nach dem Bau. `openapi.json` bleibt bei 327 680 Byte.
- **Schwelle**: ab 36 864 Byte (90 %) im Bericht des entwicklers kommt die Karte „Endpunkte-Beschreibung als Kurzform“ vor die nächste Karte, die einen Weg bringt. Wird 40 960 Byte erreicht, geht eine Frage an den PO; die Grenze wird nicht still angehoben.
