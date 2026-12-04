---
id: R00079
status: Neu
datum: 2026-12-03
---

# R00079: Key-Maskentest prüft Antwortstatus und Dialog statt Seitentext

## Beschreibung

Der Browser-Testfall „Name ungültig oder vergeben“ der Seite „Eigene API-Keys“ prüft künftig den Status 409 an der Antwort der Anlage. Ob kein Code sichtbar ist, prüft er nur im Text des Dialogs. Heute sucht er „409“ im Text der ganzen Seite. Dort steht in der Kopfzeile die Adresse der Testinstanz (`127.0.0.1:<port>`), und auf einem Port, der „409“ enthält, wird der Testfall rot, ohne dass am Produkt etwas falsch ist. Am Produkt ändert sich nichts.

Zahlt ein auf: [Vision](R00000-vision.md) — keinen Zielbild-Punkt. Die Anforderung ist Entwicklungs-Infrastruktur (Dialog D0019 „Entwicklung und Gate“). Sie hält das Gate frei von Zufallsrot, damit ein echtes Rot nicht im Rauschen untergeht.

### Domänenbezug
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md) — der Testfall legt einen Key mit vergebenem Namen an

Begriffe, die das Glossar nicht führt (es führt nur Produktbegriffe):
- **Testport**: der Port, den `FreierPort.Ermittle` einer Testinstanz zufällig aus 20000–29999 zuteilt.
- **Codefreiheit**: im Dialog steht weder ein Fehlercode (`key.name-vergeben`, `name.ungueltig`) noch ein HTTP-Statuscode.

## User Stories

### US-1
**Der Testfall hängt nicht am Testport**

Als entwickler, der eine Karte durch das Gate bringt, möchte ich, dass der Testfall „Name ungültig oder vergeben“ auf jedem Testport dasselbe Ergebnis hat. Sonst muss ich ein Rot nachfahren und bewerten, das nichts mit meiner Änderung zu tun hat.

**Szenario: Port mit „409“**
- **Gegeben** `mi` hat den Key „factory“, und die Testinstanz läuft auf Port 22409
- **Wenn** `mi` im Dialog „Key anlegen“ den Namen „  factory  “ anlegt
- **Dann** ist der Testfall grün
- **Und** in der Kopfzeile steht weiter `127.0.0.1:22409`

### US-2
**Ein falscher Status oder ein sichtbarer Code macht ihn rot**

Als code-reviewer, der den Testfall gegen Mutanten fährt, möchte ich, dass er rot wird, wenn der Server den vergebenen Namen mit einem anderen Status abweist oder der Dialog einen Statuscode zeigt, gleich auf welchem Port. Dann schützt er, was R00034 zusagt: ein vergebener Name erscheint als Meldung in Worten.

**Szenario: Server antwortet mit 400**
- **Gegeben** eine Kopie des Standes, in der der Server auf den vergebenen Namen mit 400 `key.name-vergeben` antwortet
- **Wenn** der Testfall läuft, einmal auf einem zufälligen Port und einmal auf Port 22409
- **Dann** ist er beide Male rot

**Szenario: Code im Dialog**
- **Gegeben** eine Kopie des Standes, in der der Dialogtitel nach dem vergebenen Namen „ (409)“ anhängt
- **Wenn** der Testfall läuft, einmal auf einem zufälligen Port und einmal auf Port 22409
- **Dann** ist er beide Male rot

## Funktionale Anforderungen

- Der Testfall liest den Status der Antwort auf die Anlage mit dem vergebenen Namen und erwartet 409.
- Die Prüfung auf Codefreiheit liest nur den Text des Dialogs. Sie verbietet die Fehlercodes `key.name-vergeben` und `name.ungueltig` und jede Zahl von 100 bis 599 als ganzes Wort.
- Die bestehenden Prüfungen bleiben: Meldung am Feld im Wortlaut, Fokus, Eingabe bleibt, Dialogmeldung verborgen, danach legt „sensor“ an.
- Den Pfad der Anlage kennt nur der Treiber `Keymaske`, nicht der Testfall.

## Nicht-funktionale Anforderungen

- Am Produkt ändert sich nichts: weder Oberfläche noch API noch Datenbank.
- Keine feste Portnaht im Testprojekt. Den Port 22409 erzwingt nur die Mutantenprobe in einer Kopie.
- Keine neue Abhängigkeit.

## Akzeptanzkriterien

In Klammern steht die vorgeschlagene Testebene, die endgültige nennt der entwickler im Bericht. Es bleibt bei Browser-E2E, weil der Testfall Browser-Eigenes prüft (Meldung am Feld, Fokus, Eingabe bleibt). Die API-Zusage 409 `key.name-vergeben` prüft `ApiKeyAnlegenTests` schon ohne Browser. Mutanten laufen nur auf committetem Stand in einer eigenen Kopie.

### Unabhängig vom Testport

- [x] **K1 Port mit „409“** (Browser-E2E; Probe in einer Kopie)
  - Gegeben `mi` hat den Key „factory“ und die Testinstanz läuft auf Port 22409 (in der Kopie `FreierPort.Ermittle` mit den Kandidaten `[22409]` statt der Mischung), wenn `mi` „  factory  “ anlegt, dann ist der Testfall grün.
  - Heute rot (Probe des planer 2026-12-03, Variante V1): `Expected: … not String containing "409"`, `But was: "kanbanE⏎127.0.0.1:22409⏎…"`. Auf zufälligem Port heute grün (V0). Mit der Probe-Fassung unten grün auf 22409 (V4) und auf zufälligem Port (V7).
  - Zählung: 20 der 10 000 Testports 20000–29999 enthalten „409“ (22409, 24090–24099, …), also wird heute etwa jeder 500. Lauf dieses Testfalls zufällig rot. Gezählt, nicht gemessen.

### Rot bei falschem Status oder sichtbarem Code

- [x] **K2 Status am Antwortobjekt** (Browser-E2E; Mutant in einer Kopie)
  - Gegeben die Kopie mit dem Mutanten „`Keyanlegeausgang.NameVergeben` → `Status400BadRequest`“ in `Keyendpunkt.cs`, wenn der Testfall läuft, dann ist er rot, auf zufälligem Port und auf Port 22409.
  - Fehlfall: Antwortet der Server mit 409, aber einem anderen Code, bleibt das Sache der Feldmeldung (die Oberfläche zeigt dann „Das Anlegen konnte nicht bestätigt werden …“), K2 deckt den Status.
  - Heute: der Mutant ist auf zufälligem Port schon rot, aber nur über die Feldmeldung (V2). K2 verlangt die Prüfung am Antwortobjekt zusätzlich. Mit der Probe-Fassung auf 22409 rot am Antwortobjekt: `Expected: 409`, `But was: 400` (V5).
- [x] **K3 Codefreiheit im Dialog** (Browser-E2E; Mutant in einer Kopie)
  - Gegeben die Kopie mit dem Mutanten „nach dem vergebenen Namen hängt der Dialogtitel ‚ (409)‘ an“ in `api-keys.js`, wenn der Testfall läuft, dann ist er rot, auf zufälligem Port und auf Port 22409.
  - Grenze: der Dialog enthält „1 bis 64 Zeichen“; zwei Ziffern und 64 sind kein Statuscode, der Testfall bleibt grün.
  - Heute rot über den Seitentext (V3), aber aus dem falschen Grund mitgeprüft. Mit der Probe-Fassung auf 22409 rot am Dialog: `But was: "Key anlegen (409)…` (V6).

**Baubeleg (2026-12-04):** `EigeneApiKeysImBrowserTests.Wenn_der_name_ungueltig_oder_vergeben_ist_dann_steht_die_meldung_am_feld_und_die_eingabe_bleibt`, gezielt mit `dotnet test --filter` in einer Kopie ausgeführt. V1 (`edc04cca`) scheitert am Seitentext mit `127.0.0.1:22409`. Auf `8d3be4ff` sind V4 (22409, mit Positivkontrolle der weiterhin sichtbaren Instanzadresse) und V7 (zufälliger Port) grün, Exit 0. M1 ist bei beiden Portvarianten rot (V5/V8: `Expected: 409`, `But was: 400`); M2 ist bei beiden rot (V6/V9: `But was: "Key anlegen (409)…`). Alle Mutanten lieferten Exit 1.

## Proben des planer

Am 2026-12-03 auf `1e349250` in einer eigenen Kopie, je Variante gebaut und nur dieser Testfall gefahren. P = Port 22409 erzwungen, M1 = Server antwortet auf den vergebenen Namen mit 400, M2 = Dialogtitel + „ (409)“, F = Probe-Fassung aus „Grobentwurf“.

| Variante | Ergebnis |
|---|---|
| V0 heute, zufälliger Port | grün |
| V1 heute + P | rot (Seitentext enthält `127.0.0.1:22409`) |
| V2 heute + M1, zufälliger Port | rot (Feldmeldung) |
| V3 heute + M2, zufälliger Port | rot (Seitentext) |
| V4 F + P | grün |
| V5 F + P + M1 | rot (`Expected: 409`, `But was: 400`) |
| V6 F + P + M2 | rot (Dialogtext) |
| V7 F, zufälliger Port | grün |

Nicht gefahren: F + M1 und F + M2 auf zufälligem Port; die Prüfungen der Fassung F lesen den Port nicht, der Bau fährt sie mit.

## Musterprüfung

Gesucht über alle Testprojekte am 2026-12-03 auf `1e349250`: Prüfungen, die Statuscodes oder Zahlen im Text der ganzen Seite oder einer ganzen Antwort suchen (`document.body.innerText`, `Locator("body")`, `outerHTML`, `Does.Not.Contain`/`Does.Not.Match` mit Ziffern).

| Stelle | Prüfung | Urteil |
|---|---|---|
| `Keys/EigeneApiKeysImBrowserTests.cs:352` | ganzer Seitentext ohne „409“ | **Befund** dieser Anforderung |
| `Keys/EigeneApiKeysImBrowserTests.cs:375`, `:426` | ganzer Seitentext ohne `key.zu-viele`, `anfrage.`, `datenbank.`, `key.unbekannt` | keine Ziffern, die Adresse kann nicht treffen |
| `Benutzer/SuperadminFestlegenImBrowserTests.cs:88` | ganzer Seitentext ohne `I\d{4}` | die Einrichtung zeigt in der Kopfzeile „erster Start“ statt der Adresse, Pfade stehen nur in Eingabefeldern (nicht im `innerText`), und eine Adresse enthielte kein „I“; kein Zufallsrot |
| `Boards/BoardAnsehenTests.cs:57` | API-Antwort ohne `"30"` und `:30` | deterministisch: frische Testdatenbank, Kennungen, Nummern und Anzahlen bleiben klein; kann erst bei einer Zahl 30… in der Antwort rot werden, nicht zufällig — Hinweis, kein Befund |
| `Ablage/AblageordnerVerwaltenImBrowserTests.cs:118` | Seitentext ohne `Marke-Ablage-4711` | Marke mit Buchstaben, kein Zufallstreffer |
| `Treiber/Keymaske.cs`, `Rechtemaske.cs`, `Benutzermaske.cs` (`outerHTML`) | Schlüssel, Anmeldename, Passwort, Marken | Zeichenfolgen, keine Zahlen |

## Betroffene Verzeichnisstruktur

- `Source/KanbanE.AcceptanceTests/Testfaelle/Keys/EigeneApiKeysImBrowserTests.cs`: der Testfall `Wenn_der_name_ungueltig_oder_vergeben_…` (Zeilen 324–359) und gegebenenfalls der Helfer `Alltext` (Zeile 580).
- `Source/KanbanE.AcceptanceTests/Treiber/Keymaske.cs`: eine Methode, die die Anlage auslöst und den Status der Antwort liefert. `Keypfad` besteht schon.

## Technische Überlegungen

### Ablauf

Die Bubbles B0785 und B0786 aus der WBS sind Vorplanung. Welche es beim Bauen wirklich werden, entscheidet der entwickler.

1. **Status am Antwortobjekt** (B0785): K2 zuerst mit dem Mutanten rot, dann die Treiber-Methode
   - 1.1 `Keymaske`: Anlage auslösen und die Antwort auf `POST` an `Keypfad` abwarten (Playwright `RunAndWaitForResponseAsync`), Status liefern
   - 1.2 Testfall: erwartet 409 vor der Prüfung der Feldmeldung
2. **Codefreiheit im Dialog** (B0786): K1 auf Port 22409 rot, dann grün
   - 2.1 Prüfung liest `Keymaske.Dialog` statt `document.body`
   - 2.2 Muster für Statuscodes als ganzes Wort, 100–599
3. **Mutantenprobe** in einer Kopie: K1, K2, K3 auf zufälligem Port und auf 22409

Kein Artboard: D0019 hat keinen Bildschirm.

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** der Testfall in `EigeneApiKeysImBrowserTests`; der Treiber `Keymaske` als einziger Ort für Selektoren und Pfade der Seite.

- `Keymaske` (Treiber, bestehend): neue Methode, die den Klick auf „Anlegen“ auslöst und den Status der Antwort liefert. Den Namen wählt der entwickler.
  - `Task<int> …(…)`

Probe des planer (Inline-Fassung im Testfall, nur zum Prüfen der Kriterien, nicht als Vorlage für den Ort):

```csharp
var antwort = await maske.Seite.Page.RunAndWaitForResponseAsync(() => maske.AnlegenKnopf.ClickAsync(),
    r => r.Request.Method == "POST" && r.Url.EndsWith("/api/wer/keys", StringComparison.Ordinal));
Assert.That(antwort.Status, Is.EqualTo(409), "Status am Antwortobjekt");
…
Assert.That(await maske.Dialog.InnerTextAsync(), Does.Not.Contain("key.name-vergeben").And.Not.Contain("name.ungueltig").And.Not.Match(@"\b[1-5][0-9][0-9]\b"));
```

### Änderungen an bestehenden Klassen

- `EigeneApiKeysImBrowserTests`: der eine Testfall wie oben; `Alltext` in den Zeilen 375 und 426 darf bleiben (keine Ziffern) oder ebenfalls auf den Dialog begrenzt werden.

## Tests

Nach dem Skill `test-pyramide`. „Interactor je Interaction“ greift nicht, weil es keine Fachlogik gibt.

**Kandidaten für Unit Tests (pure Logik nach IOSP):** keine.
**Integration:** keine.
**E2E:** der bestehende Browser-Testfall (K1–K3); Mutantenprobe in einer Kopie mit erzwungenem Port.

## Abhängigkeiten

- Abhängig von: nichts.
- Blockiert: nichts.

## Offene Fragen

- **Beschreibung der Karte** (Director): Die Karte nennt den Test „zufällig grün“. Die Probe zeigt: er ist zufällig **rot** (Port mit „409“), und der Mutant „Statuscode falsch“ ist heute schon rot (über die Feldmeldung). Empfehlung: K1–K3 wie oben; vorläufig gilt die Empfehlung.

## Manuelle Vorbereitungstätigkeiten

- keine

## Manuelle Nachbereitungstätigkeiten

- keine

## Warum löst diese Anforderung das Problem? (Pflicht)

Den Anlass gab der Bau #193: der Testfall suchte „409“ im Text der ganzen Seite, und die Kopfzeile zeigt die Adresse der Testinstanz mit ihrem zufälligen Port. Enthält der Port „409“, wird der Testfall rot, obwohl die Oberfläche keinen Code zeigt; das kostet im Gate einen Nachlauf und lässt ein echtes Rot im Rauschen untergehen. Wenn die Prüfung nur den Dialog liest, kann die Adresse nicht mehr treffen, und ein Code im Dialog fällt weiter auf. Wenn der Testfall den Status am Antwortobjekt liest, prüft er die Abweisung dort, wo sie entsteht, statt sie aus dem Fehlen einer Zahl im Seitentext zu schließen. Hebel ist der Ort der Prüfung, nicht der Port: einen Port ohne „409“ zu erzwingen, ließe den Testfall weiter an etwas hängen, das er nicht prüfen will.

## Missing-Docs

- keine

## Notizen

- Umfang: I0223 Key-Maskentest prüft Antwortstatus und Dialog statt Seitentext = 2 Bubbles, beide klar (Richtwert je 1 h, ungemessen). Gezählt aus der WBS.
- Verworfene Alternativen:
  - Testports ohne „409“ zuteilen: behandelt das Symptom, und die nächste Zahl im Seitentext trifft wieder.
  - Adresse in der Kopfzeile im Test ausblenden: ändert, was geprüft wird, statt die Prüfung zu begrenzen.
  - Eigene Interaction-Bubble an I0028: I0028 ist grün und Produktumfang; die Änderung betrifft nur das Testgerüst.
