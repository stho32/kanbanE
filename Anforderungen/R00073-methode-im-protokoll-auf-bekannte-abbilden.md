---
id: R00073
status: Neu
datum: 2026-12-03
ursprung: Bug-Report
ursprungslauf: R00010
---

# R00073: Behebung der ungekappten HTTP-Methode im Protokoll

## Beschreibung

Die HTTP-Methode einer Anfrage landet im Wortlaut im Protokoll. Ein anonymer Aufrufer kann eine Methode aus 6 000 Zeichen schicken. Sie steht dann vollständig in `anfrage.abgewiesen` (Stufe Information) und in `anfrage.beantwortet` (Stufe Debug). Den Pfad derselben Anfrage kappt kanbanE dagegen auf 200 Zeichen. Gefunden mit Angriffsmatrix #195 (Lauf 195-security-reviewer-1, geprobt), als Befundkarte #217.

Erwartet: Im Protokoll steht die Methode nur als eine der neun bekannten Methoden (`GET`, `HEAD`, `POST`, `PUT`, `PATCH`, `DELETE`, `OPTIONS`, `TRACE`, `CONNECT`) oder als `andere`. Wie lang eine Zeile wird, hängt damit nicht mehr von der Methode ab, die der Aufrufer schickt.

Zahlt ein auf: [Vision](R00000-vision.md) — Leitplanke 11 (Logging: nie Inhalte im Protokoll, abgewiesene Anfragen nur mit Ursache).

Die Anforderung bricht keine neue Zusage. Sie hält eine bestehende ein: R00010, Nicht-funktionale Anforderungen, „Eingaben erscheinen höchstens als Länge oder Kennung“. Die Methode ist eine Eingabe des Aufrufers. Die Nacharbeit zu I0006 (92fbad9) hat nur den Pfad gekappt. Diese Anforderung klammert die Bubble **B0756** „Methode im Protokoll auf bekannte Methoden abbilden“ unter I0006 der WBS.

### Domänenbezug
- [Protokoll](../Dokumentation/Domaenenwissen/D00023-protokoll.md), [Protokollzeile](../Dokumentation/Domaenenwissen/D00024-protokollzeile.md), [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)

## User Stories

### US-1
**Überlange Methode eines anonymen Aufrufers**

Als Betreiber, der das Protokoll nach einem Vorfall liest und weitergibt, möchte ich, dass ein Angreifer die Zeilen über die Methode weder aufblähen noch mit eigenem Text füllen kann, damit die Datei klein und lesbar bleibt und nichts weitergibt, was der Angreifer hineingeschrieben hat.

**Szenario: Methode aus 6 000 Zeichen**
- **Gegeben** eine eingerichtete Instanz mit `log-stufe` `Debug`
- **Wenn** ohne Anmeldung eine Anfrage an `/api/boards` mit der Methode `MARKEMETHODE217` und 5 985 × `X` kommt (6 000 Zeichen)
- **Dann** wird sie abgewiesen, und ihre Zeilen `anfrage.abgewiesen` und `anfrage.beantwortet` tragen `methode` `andere`
- **Und** „MARKEMETHODE217“ steht in keiner Zeile von Konsole und Datei

**Szenario: bekannte Methode in anderer Schreibweise**
- **Gegeben** dieselbe Instanz
- **Wenn** ohne Anmeldung `post /api/boards` kommt
- **Dann** trägt die Zeile `anfrage.abgewiesen` `methode` `POST`

## Ursachenanalyse

### Root Cause
Jede Protokollzeile, die eine Methode trägt, übergibt `HttpRequest.Method` ungeprüft:
- `Source/KanbanE.Web/Protokoll/Anfragekontext.cs:46` (`anfrage.beantwortet`), `:54` (`anfrage.langsam`), `:63–64` (`anfrage.abgewiesen`)
- `Source/KanbanE.Web/Fehlerprotokoll.cs:30–31` (`anfrage.fehlgeschlagen`)
- `Source/KanbanE.Web/Anmeldung/Herkunftspruefung.cs:27` (`herkunft.abgewiesen`)

Für den Pfad gibt es eine Stelle, die ihn begrenzt (`Pfadfeld.Standard`/`Kappe`, `Pfadfeld.cs:98–120`, 200 Zeichen). Für die Methode gibt es keine. Kestrel nimmt eine Methode aus Token-Zeichen an, solange die Anfragezeile unter ihrer Grenze bleibt (8 KB). Eine Methode aus 6 000 Zeichen erreicht deshalb die Middleware. Das hat der security-reviewer an einer laufenden Instanz geprobt (Bericht 195-security-reviewer-1, Härtung).

Ausgeschlossen:
- `api.endpunkt` (`ApiWege.cs:27`) schreibt Methoden aus den Metadaten der Endpunkte. Die legt der Server fest, keine Eingabe.
- `anfrage.langsam` lässt nur `GET`, `POST` und `PUT` durch (Vergleich ohne Groß/Klein). Die Zeile kann also höchstens drei bis vier Zeichen Methode tragen. Sie nimmt trotzdem dieselbe Abbildung, damit es nur einen Weg gibt.

### Betroffene Komponenten
- `KanbanE.Web/Protokoll/Anfragekontext.cs`, `KanbanE.Web/Fehlerprotokoll.cs`, `KanbanE.Web/Anmeldung/Herkunftspruefung.cs`
- neu: eine pure Abbildung „Methode → Protokollwert“ neben `Pfadfeld`

## Lösungsvorschlag

### Langfristige Lösung
**Option A**: Eine pure Abbildung bildet die Methode ohne Rücksicht auf Groß/Klein auf eine der neun bekannten Methoden ab, in Großbuchstaben. Jede andere Methode wird `andere`. Alle fünf Protokollstellen nehmen nur diese Abbildung. Dann bleibt die Zeile immer gleich groß, und kein Text des Aufrufers erreicht das Feld. Die Abbildung folgt der Regel aus R00010 und ADR-0017 (Eingaben nur als Länge oder Kennung). Antworten und Routing bleiben unverändert. Groß/Klein wie `Herkunftsregel` (`OrdinalIgnoreCase`): Das Routing bedient `post` wie `POST`, deshalb ist `POST` im Protokoll die wahre Aussage.

| Option | Komplexität | Testbarkeit | Reversibilität | Risiko |
|---|---|---|---|---|
| **A** Abbildung auf neun bekannte, sonst `andere` | gering: eine pure Funktion, fünf Aufrufstellen | Unit-Test mit Tabelle, Akzeptanztest mit Marke | voll | gering; unbekannte, aber gültige Methoden (`QUERY`, `PROPFIND`) erscheinen als `andere` |
| B Kappen auf 16 Zeichen plus Feld `methode_laenge` (wie `Pfadfeld`) | gering | gut | voll | der Text des Aufrufers steht weiter im Wortlaut im Protokoll (16 Zeichen Marke), entgegen „nur Länge oder Kennung“ |
| C Unbekannte Methoden vor der Kette abweisen (501) | mittel: neue Antwort, Wechselwirkung mit 405 aus R00066 | gut | mittel | ändert das Antwortverhalten der API für ein Protokollproblem; das Feld braucht trotzdem eine Grenze |

### Alternative Ansätze
- B verworfen: Eine Kappung lässt den Wortlaut des Aufrufers stehen. Bei der Methode gibt es keinen Grund dafür, weil es nur neun gültige Bedeutungen gibt.
- C verworfen: Ein Protokollproblem wird damit über die API-Antwort gelöst. Das trifft Wege, die R00066 gerade auf 405 mit `Allow` festlegt.

## Test-Strategie

### Unit Test zur Bug-Reproduktion
Akzeptanztest am echten Programm, nach dem Muster von `ProtokollSchreibenTests.Wenn_der_pfad_sehr_lang_ist_…`: Die Methode `MARKEMETHODE217` + 5 985 × `X` geht ohne Anmeldung an `/api/boards`. Erwartet wird `methode` `andere`, die Marke 0-mal und jede Zeile unter 1 024 Zeichen. Ohne Fix ist der Test rot, weil `methode` die 6 000 Zeichen trägt. Der Treiber kann beliebige Methoden schicken (`WennMitFremderHerkunftGesendetWirdAsync(methode, pfad)`, `new HttpMethod(...)`). Für die Variante ohne Herkunft braucht er höchstens einen Baustein mit freier Methode.

### Code-Extraktion für isoliertes Testing
Die Abbildung ist eine pure Funktion `string → string`. Empfehlung: sie dort ablegen, wo ein Unit-Test sie erreicht. Beispiele sind ein Ort in `KanbanE.BL` wie `Herkunftsregel` oder ein Testprojekt mit Zugriff auf `KanbanE.Web`. Den Ort entscheidet der entwickler.

### Regressionstests
- Die bestehenden Tests in `ProtokollSchreibenTests` bleiben grün: `methode` `POST` in der Abweisungszeile, Abtastung aller Abweiser, Pfadkappung.
- Mutanten, die der entwickler im Bericht nennt:
  1. eine der fünf Stellen wieder mit `Request.Method` → K1, K2 oder K4 rot (jede Stelle einzeln);
  2. Abbildung mit Groß/Klein-Unterschied → K3 rot bei `get`;
  3. Abbildung kappt statt abzubilden (erste 16 Zeichen) → K1 rot, weil die Marke vorne steht;
  4. Abbildung gibt immer `andere` zurück → K3 und K5 rot.

## Akzeptanzkriterien

Die vorgeschlagene Testebene steht je Kriterium in Klammern. Die endgültige Ebene nennt der entwickler im Bericht. Das Protokoll ist ein Adapter ohne Interactor (ADR-0017). Deshalb steht das Hauptkriterium am Programm, wie in R00010.

- [ ] **K1** Gegeben eine eingerichtete Instanz mit `log-stufe` `Debug`, wenn ohne Anmeldung eine Anfrage an `/api/boards` mit der Methode `MARKEMETHODE217` + 5 985 × `X` (6 000 Zeichen) kommt, dann wird sie abgewiesen. In Konsole wie Datei tragen ihre Zeilen `anfrage.abgewiesen` und `anfrage.beantwortet` je `methode` `andere`. Keine Zeile enthält „MARKEMETHODE217“. Jede Zeile dieser Anfrage ist kürzer als 1 024 Zeichen. Positivkontrolle: Die gesendete Methode hatte 6 000 Zeichen, und beide Zeilen sind da. Heute rot: `methode` trägt die 6 000 Zeichen. (Akzeptanztest, echtes Programm; die Grenze 1 024 übernimmt der Bestandstest zur Pfadkappung)
- [ ] **K2** Gegeben dieselbe Instanz, wenn dieselbe Methode mit fremder Herkunft an `/api/boards` kommt, dann antwortet kanbanE 403 `herkunft.unzulaessig`. Die Zeilen `herkunft.abgewiesen` und `anfrage.abgewiesen` tragen `methode` `andere`, und „MARKEMETHODE217“ steht in keiner Zeile. (Akzeptanztest, echtes Programm)
- [ ] **K3** Gegeben die Abbildung der Methode, wenn sie `GET`, `get`, `PoSt`, `HEAD`, `PUT`, `PATCH`, `DELETE`, `OPTIONS`, `TRACE`, `CONNECT`, `QUERY`, `GETX`, `PROPFIND`, eine leere Methode und 6 000 × `X` bekommt, dann liefert sie `GET`, `GET`, `POST`, `HEAD`, `PUT`, `PATCH`, `DELETE`, `OPTIONS`, `TRACE`, `CONNECT` und fünfmal `andere`. Das sind 15 Eingaben: 10 ergeben eine der neun bekannten Methoden in Großbuchstaben, 5 ergeben `andere`. (Unit-Test, pure Funktion)
- [ ] **K4** Gegeben alle Protokollzeilen, die die Methode der Anfrage tragen (`anfrage.abgewiesen`, `anfrage.beantwortet`, `anfrage.langsam`, `anfrage.fehlgeschlagen`, `herkunft.abgewiesen`), wenn der Quelltext von `KanbanE.Web` abgetastet wird, dann gibt keine Protokollzeile die Methode der Anfrage unmittelbar weiter, sondern jede über die Abbildung aus K3. Positivkontrolle: Die Abtastung findet mindestens diese fünf Stellen. Mutant: `Fehlerprotokoll` wieder mit `Request.Method` → rot. (Architekturtest wie `KanbanE.BL.Tests/Architektur/HtmlSenkenTests`; `anfrage.fehlgeschlagen` ist nur über künstliche Fehler erreichbar, deshalb hier und nicht am Programm)
- [ ] **K5** Gegeben die Kriterien von R00010, wenn ohne Anmeldung `POST /api/boards` und `post /api/boards` kommen, dann trägt die Zeile `anfrage.abgewiesen` beide Male `methode` `POST`. Die Bestandstests von R00010 bleiben unverändert grün: Abweisung ohne Geheimnisse, Abtastung über alle Abweiser, Pfadkappung. (Akzeptanztest, echtes Programm; Bestand)

## Implementierungshinweise

- Die Abbildung steht neben `Pfadfeld` als `Methodenfeld` (oder ähnlich benannt) mit einer Methode `Standard(string? methode)`. Die bekannten Methoden stehen als feste Liste. `HttpMethods.GetCanonicalizedValue` darf helfen, ist aber nicht die Regel: Die Liste der neun ist die Zusage.
- Kein neues Feld in der Zeile. Feldname und Ereignisnamen bleiben (`methode`). Die Zeilenform aus R00010 ändert sich nicht.
- Zum Bestand: Auf `karte/195` (R00066, 405 mit `Allow`) können neue Abweisungsstellen entstehen. Sie schreiben über `Anfragekontext` und sind damit mit abgedeckt. Kommt dort eine eigene Zeile mit `methode` hinzu, findet die Abtastung aus K4 sie.

## Offene Fragen
- Keine an den Betreiber. Nach Empfehlung entschieden: Option A. Groß/Klein wird nicht unterschieden. `QUERY` und andere gültige, aber nicht gelistete Methoden erscheinen als `andere`. Kein Feld `methode_laenge`.

## Warum löst diese Anforderung das Problem? (Pflicht)

Der Auslöser ist die Probe des security-reviewers: Eine anonyme Methode aus 6 000 Zeichen steht vollständig in `anfrage.abgewiesen`. Ein Angreifer kann also mit jeder Anfrage bis zu etwa 8 KB eigenen Text in jede Zeile schreiben, auf der Standardstufe Information. Das bläht die Datei auf, die der Betreiber nach einem Vorfall liest und weitergibt, und füllt sie mit fremdem Text. Wenn alle fünf Stellen die Methode nur noch über eine Abbildung auf zehn mögliche Werte schreiben, ist das Feld höchstens sieben Zeichen lang (`OPTIONS`, `CONNECT`) und trägt nie Text des Aufrufers. Die Zeile bleibt so klein wie bei einer gewöhnlichen Anfrage. Der Hebel sitzt an der Abbildung und nicht an Kestrel oder an der Antwort, weil der Fehler im Protokoll liegt: Die API darf weiter abweisen, wie sie es heute tut. Die Abtastung aus K4 verhindert, dass eine sechste Stelle den Weg wieder umgeht.

## Notizen
- Priorität: Mittel. Die Lücke ist anonym über das Netz erreichbar, legt aber keine Geheimnisse offen. Sie betrifft Größe und Inhalt des Protokolls.
- Label `sicherheit`: Ein anonymer Aufrufer steuert Größe und Inhalt einer Zeile auf Stufe Information (Leitplanke 11).
- Betroffene Nutzer/Systeme: der Betreiber und jede Weitergabe der Protokolldatei.
- Workaround: keiner. Die Rotation (I0007) begrenzt nur die Dateigröße, nicht die Zeile.
- Verworfene Alternativen: B und C (siehe „Alternative Ansätze“).
- Außerhalb dieser Anforderung: #218 „Langsamer Anfragekörper ergibt 500 statt 408“, eigene Planung.
